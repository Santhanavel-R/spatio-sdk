using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spatio.Interact.Editor
{
    [CustomEditor(typeof(GrabPickable))]
    public class GrabPickableEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Packages/com.spatio.interact/Editor/GrabInteraction/GrabPickableEditor.uxml";
        private const string UssPath = "Packages/com.spatio.interact/Editor/GrabInteraction/GrabPickableEditor.uss";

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

            GrabPickable pickable = (GrabPickable)target;

            SetupPlayModeBar(root, pickable);
            SetupCollapsibleCards(root);
            BindPlacementSettings(root);
            BindGrabAndHighlightSettings(root);
            BindReferencedObjects(root);
            SetupHandPoseSection(root, pickable);

            return root;
        }

        private void SetupPlayModeBar(VisualElement root, GrabPickable pickable)
        {
            VisualElement playBar = root.Q<VisualElement>("play-bar");
            playBar.EnableInClassList("spatio-hidden", !Application.isPlaying);

            if (!Application.isPlaying) return;

            root.Q<Button>("btn-start-interaction").clicked += () => pickable.StartInteraction();
            root.Q<Button>("btn-place-target").clicked += () => pickable.PlaceAt();
            root.Q<Button>("btn-reset").clicked += () => pickable.ResetPickable();
        }

        private void SetupCollapsibleCards(VisualElement root)
        {
            WireCollapsible(root, "header-placement", "body-placement", "chevron-placement", true);
            WireCollapsible(root, "header-grab", "body-grab", "chevron-grab", true);
            WireCollapsible(root, "header-hand-pose", "body-hand-pose", "chevron-hand-pose", true);
            WireCollapsible(root, "header-refs", "body-refs", "chevron-refs", false);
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

        private void BindPlacementSettings(VisualElement root)
        {
            root.Q<PropertyField>("prop-current-target").BindProperty(serializedObject.FindProperty("currentTarget"));
            root.Q<PropertyField>("prop-candidate-targets").BindProperty(serializedObject.FindProperty("candidateTargets"));

            root.Q<PropertyField>("prop-snap-mode").BindProperty(serializedObject.FindProperty("snapMode"));

            BindSliderWithFloatField(
                root,
                "slider-snap-distance",
                "field-snap-distance",
                serializedObject.FindProperty("snapDistance"),
                0.05f,
                2.0f);

            SerializedProperty smoothSnapProp = serializedObject.FindProperty("smoothSnap");
            PropertyField smoothSnapField = root.Q<PropertyField>("prop-smooth-snap");
            smoothSnapField.BindProperty(smoothSnapProp);

            VisualElement snapDurationRow = root.Q<VisualElement>("row-snap-duration");
            void RefreshSmoothSnap() => snapDurationRow.EnableInClassList("spatio-hidden", !smoothSnapProp.boolValue);
            RefreshSmoothSnap();
            smoothSnapField.RegisterValueChangeCallback(_ => RefreshSmoothSnap());

            BindSliderWithFloatField(
                root,
                "slider-snap-duration",
                "field-snap-duration",
                serializedObject.FindProperty("snapDuration"),
                0.05f,
                2.0f);

            root.Q<PropertyField>("prop-reparent").BindProperty(serializedObject.FindProperty("reparentOnPlace"));
        }

        private void BindSliderWithFloatField(VisualElement root, string sliderName, string fieldName, SerializedProperty prop, float min, float max)
        {
            Slider slider = root.Q<Slider>(sliderName);
            FloatField floatField = root.Q<FloatField>(fieldName);
            if (slider == null || floatField == null || prop == null) return;

            slider.lowValue = min;
            slider.highValue = max;
            slider.SetValueWithoutNotify(Mathf.Clamp(prop.floatValue, min, max));
            floatField.SetValueWithoutNotify(prop.floatValue);

            slider.RegisterValueChangedCallback(evt =>
            {
                serializedObject.Update();
                prop.floatValue = evt.newValue;
                serializedObject.ApplyModifiedProperties();
                floatField.SetValueWithoutNotify(evt.newValue);
            });

            floatField.RegisterValueChangedCallback(evt =>
            {
                float clamped = Mathf.Clamp(evt.newValue, min, max);
                serializedObject.Update();
                prop.floatValue = clamped;
                serializedObject.ApplyModifiedProperties();
                slider.SetValueWithoutNotify(clamped);
            });
        }

        private void BindGrabAndHighlightSettings(VisualElement root)
        {
            SerializedProperty grabTypeProp = serializedObject.FindProperty("grabType");
            PropertyField grabTypeField = root.Q<PropertyField>("prop-grab-type");
            grabTypeField.BindProperty(grabTypeProp);

            VisualElement handPoseCard = root.Q<VisualElement>("card-hand-pose");
            void RefreshGrabType()
            {
                GrabPickable.GrabType type = (GrabPickable.GrabType)grabTypeProp.enumValueIndex;
                handPoseCard.EnableInClassList("spatio-hidden", type != GrabPickable.GrabType.GrabPose);
            }
            RefreshGrabType();
            grabTypeField.RegisterValueChangeCallback(_ => RefreshGrabType());

            root.Q<PropertyField>("prop-highlight-lifecycle").BindProperty(serializedObject.FindProperty("highlightLifecycle"));
        }

        private void SetupHandPoseSection(VisualElement root, GrabPickable pickable)
        {
            PropertyField handSideField = root.Q<PropertyField>("prop-hand-side");
            PropertyField handPosePresetField = root.Q<PropertyField>("prop-hand-pose-preset");

            handSideField.BindProperty(serializedObject.FindProperty("handSide"));
            handPosePresetField.BindProperty(serializedObject.FindProperty("handPosePreset"));

            handSideField.RegisterValueChangeCallback(_ => pickable.ApplyGrabPose());
            handPosePresetField.RegisterValueChangeCallback(_ => pickable.ApplyGrabPose());
        }

        private void BindReferencedObjects(VisualElement root)
        {
            BindReadOnly(root, "prop-ref-grabbable", "grabbable");
            BindReadOnly(root, "prop-ref-hand-grabs", "handGrabInteractables");
            BindReadOnly(root, "prop-ref-grabs", "grabInteractables");
            BindReadOnly(root, "prop-ref-grab-pose", "grabPose");
        }

        private static void BindOptionalProperty(VisualElement root, string elementName, SerializedProperty property, bool enabled = true)
        {
            PropertyField field = root.Q<PropertyField>(elementName);
            if (field == null) return;

            if (property == null)
            {
                field.EnableInClassList("spatio-hidden", true);
                return;
            }

            field.EnableInClassList("spatio-hidden", false);
            field.BindProperty(property);
            field.SetEnabled(enabled);
        }

        private void BindReadOnly(VisualElement root, string elementName, string propertyName)
        {
            BindOptionalProperty(root, elementName, serializedObject.FindProperty(propertyName), false);
        }
    }
}
