using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spatio.Interact.Editor
{
    [CustomEditor(typeof(GrabPlaceTarget))]
    public class GrabPlaceTargetEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Packages/com.spatio.interact/Editor/GrabInteraction/GrabPlaceTargetEditor.uxml";
        private const string UssPath = "Packages/com.spatio.interact/Editor/GrabInteraction/GrabPickableEditor.uss";
        private const string IconsDir = "Packages/com.spatio.interact/Editor/GrabInteraction/Icons/";

        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = new VisualElement();

            VisualTreeAsset uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (uxml == null)
            {
                root.Add(new HelpBox($"Missing UXML at {UxmlPath}", HelpBoxMessageType.Error));
                return root;
            }

            uxml.CloneTree(root);

            StyleSheet uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(UssPath);
            if (uss != null)
            {
                root.styleSheets.Add(uss);
            }

            GrabPlaceTarget placeTarget = (GrabPlaceTarget)target;

            AssignIcons(root);
            WireCollapsible(root, "header-snap", "body-snap", "chevron-snap", true);
            WireCollapsible(root, "header-refs", "body-refs", "chevron-refs", false);

            BindSnapRadius(root);
            BindReadOnlyReferences(root, placeTarget);

            return root;
        }

        private static void AssignIcons(VisualElement root)
        {
            SetIcon(root, "icon-section-snap", "icon_crosshair.png");
            SetIcon(root, "icon-radius", "icon_ruler.png");
            SetIcon(root, "icon-section-refs", "icon_layers.png");
            SetIcon(root, "icon-snap-point", "icon_target.png");
            SetIcon(root, "icon-collider", "icon_layers.png");
            SetIcon(root, "icon-pickable", "icon_hand.png");
        }

        private static void SetIcon(VisualElement root, string elementName, string fileName)
        {
            Image img = root.Q<Image>(elementName);
            if (img == null) return;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsDir + fileName);
            if (tex != null)
            {
                img.image = tex;
            }
        }

        private static void WireCollapsible(VisualElement root, string headerName, string bodyName, string chevronName, bool startExpanded)
        {
            VisualElement header = root.Q<VisualElement>(headerName);
            VisualElement body = root.Q<VisualElement>(bodyName);
            Label chevron = root.Q<Label>(chevronName);

            bool expanded = startExpanded;
            body.EnableInClassList("spatio-hidden", !expanded);
            chevron.text = expanded ? "v" : ">";

            header.RegisterCallback<ClickEvent>(_ =>
            {
                expanded = !expanded;
                body.EnableInClassList("spatio-hidden", !expanded);
                chevron.text = expanded ? "v" : ">";
            });
        }

        private void BindSnapRadius(VisualElement root)
        {
            SerializedProperty radiusProp = serializedObject.FindProperty("snapRadius");
            Slider slider = root.Q<Slider>("slider-snap-radius");
            FloatField floatField = root.Q<FloatField>("field-snap-radius");
            if (slider == null || floatField == null || radiusProp == null) return;

            slider.lowValue = 0.05f;
            slider.highValue = 2.0f;
            slider.SetValueWithoutNotify(Mathf.Clamp(radiusProp.floatValue, 0.05f, 2.0f));
            floatField.SetValueWithoutNotify(radiusProp.floatValue);

            slider.RegisterValueChangedCallback(evt =>
            {
                serializedObject.Update();
                radiusProp.floatValue = evt.newValue;
                serializedObject.ApplyModifiedProperties();
                floatField.SetValueWithoutNotify(evt.newValue);
            });

            floatField.RegisterValueChangedCallback(evt =>
            {
                float clamped = Mathf.Clamp(evt.newValue, 0.05f, 2.0f);
                serializedObject.Update();
                radiusProp.floatValue = clamped;
                serializedObject.ApplyModifiedProperties();
                slider.SetValueWithoutNotify(clamped);
            });
        }

        private void BindReadOnlyReferences(VisualElement root, GrabPlaceTarget placeTarget)
        {
            Label occupiedLabel = root.Q<Label>("label-occupied-status");
            if (occupiedLabel != null)
            {
                occupiedLabel.text = placeTarget.IsOccupied && placeTarget.PlacedObject != null
                    ? $"Occupied: {placeTarget.PlacedObject.name}"
                    : "Occupied: No";
            }

            BindReadOnly(root, "prop-snap-point", "snapPoint");
            BindReadOnly(root, "prop-placement-trigger", "placementTrigger");
            BindReadOnly(root, "prop-specific-pickable", "specificPickable");
        }

        private void BindReadOnly(VisualElement root, string elementName, string propertyName)
        {
            PropertyField field = root.Q<PropertyField>(elementName);
            SerializedProperty prop = serializedObject.FindProperty(propertyName);
            if (field == null || prop == null) return;

            field.BindProperty(prop);
            field.SetEnabled(false);
        }
    }
}
