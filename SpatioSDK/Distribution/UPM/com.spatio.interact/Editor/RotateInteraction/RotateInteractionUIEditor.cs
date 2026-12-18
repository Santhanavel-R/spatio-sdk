using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spatio.Interact.Editor
{
    [CustomEditor(typeof(RotateInteractionUI))]
    public class RotateInteractionUIEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Packages/com.spatio.interact/Editor/RotateInteraction/RotateInteractionUIEditor.uxml";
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

            SetIcon(root, "icon-section-ui", "icon_sparkle.png");
            SetIcon(root, "icon-ui-text", "icon_pencil.png");
            SetIcon(root, "icon-font-size", "icon_ruler.png");

            BindReadOnly(root, "prop-default-text", "defaultText");
            BindReadOnly(root, "prop-font-size", "fontSize");
            BindReadOnly(root, "prop-ref-root", "uiRoot");
            BindReadOnly(root, "prop-ref-tmp", "nameText");

            return root;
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
