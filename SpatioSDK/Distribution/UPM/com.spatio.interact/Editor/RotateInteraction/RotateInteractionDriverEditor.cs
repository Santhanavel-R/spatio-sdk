using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spatio.Interact.Editor
{
    [CustomEditor(typeof(RotateInteractionDriver))]
    public class RotateInteractionDriverEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Packages/com.spatio.interact/Editor/RotateInteraction/RotateInteractionDriverEditor.uxml";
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

            AssignIcons(root);

            BindReadOnly(root, "prop-axis", "axis");
            BindReadOnly(root, "prop-range", "rotationRange");
            BindReadOnly(root, "prop-custom-angle", "customRotation");
            BindReadOnly(root, "prop-direction", "direction");
            BindReadOnly(root, "prop-ref-lever", "lever");
            BindReadOnly(root, "prop-ref-transformer", "rotateTransformer");

            SerializedProperty rangeProp = serializedObject.FindProperty("rotationRange");
            VisualElement customRow = root.Q<VisualElement>("row-custom-angle");
            bool isCustom = rangeProp != null && (RotateInteractionDriver.RotationRange)rangeProp.enumValueIndex == RotateInteractionDriver.RotationRange.Custom;
            customRow?.EnableInClassList("spatio-hidden", !isCustom);

            return root;
        }

        private static void AssignIcons(VisualElement root)
        {
            SetIcon(root, "icon-section-driver", "icon_crosshair.png");
            SetIcon(root, "icon-axis", "icon_direction.png");
            SetIcon(root, "icon-range", "icon_ruler.png");
            SetIcon(root, "icon-custom", "icon_ruler.png");
            SetIcon(root, "icon-direction", "icon_wave.png");
        }

        private static void SetIcon(VisualElement root, string elementName, string fileName)
        {
            Image img = root.Q<Image>(elementName);
            if (img == null) return;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsDir + fileName);
            if (tex != null) img.image = tex;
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
