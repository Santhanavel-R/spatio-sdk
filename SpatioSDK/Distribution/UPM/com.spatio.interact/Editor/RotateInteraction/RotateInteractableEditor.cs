using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Spatio.Interact.Editor
{
    [CustomEditor(typeof(RotateInteractable))]
    public class RotateInteractableEditor : UnityEditor.Editor
    {
        private const string UxmlPath = "Packages/com.spatio.interact/Editor/RotateInteraction/RotateInteractableEditor.uxml";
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

            RotateInteractable interactable = (RotateInteractable)target;

            AssignIcons(root);
            SetupPlayModeBar(root, interactable);
            WireCollapsible(root, "header-general", "body-general", "chevron-general", true);
            WireCollapsible(root, "header-state-based", "body-state-based", "chevron-state-based", true);
            WireCollapsible(root, "header-continuous", "body-continuous", "chevron-continuous", true);
            WireCollapsible(root, "header-refs", "body-refs", "chevron-refs", false);

            BindGeneralAndModes(root, interactable);
            BindDriverSettingsInMainInspector(root, interactable);
            BindReferences(root);

            return root;
        }

        private void BindDriverSettingsInMainInspector(VisualElement root, RotateInteractable interactable)
        {
            VisualElement group = root.Q<VisualElement>("group-driver-settings");
            SerializedProperty driverProp = serializedObject.FindProperty("rotation");
            RotateInteractionDriver driver = driverProp?.objectReferenceValue as RotateInteractionDriver;

            if (driver == null)
            {
                driver = interactable.GetComponent<RotateInteractionDriver>();
            }

            if (driver == null)
            {
                group?.EnableInClassList("spatio-hidden", true);
                return;
            }

            group?.EnableInClassList("spatio-hidden", false);
            SerializedObject driverSo = new SerializedObject(driver);

            SerializedProperty axisProp = driverSo.FindProperty("axis");
            SerializedProperty rangeProp = driverSo.FindProperty("rotationRange");
            SerializedProperty customProp = driverSo.FindProperty("customRotation");
            SerializedProperty dirProp = driverSo.FindProperty("direction");

            root.Q<PropertyField>("prop-drv-axis").BindProperty(axisProp);
            PropertyField rangeField = root.Q<PropertyField>("prop-drv-range");
            rangeField.BindProperty(rangeProp);
            root.Q<PropertyField>("prop-drv-direction").BindProperty(dirProp);

            VisualElement rangeRow = root.Q<PropertyField>("prop-drv-range")?.parent;
            VisualElement customRow = root.Q<VisualElement>("row-drv-custom");
            PropertyField modeField = root.Q<PropertyField>("prop-behavior-mode");
            SerializedProperty modeProp = serializedObject.FindProperty("behaviorMode");

            void RefreshDriverVisibility()
            {
                bool isContinuous = (RotationBehaviorMode)modeProp.enumValueIndex == RotationBehaviorMode.Continuous;
                rangeRow?.EnableInClassList("spatio-hidden", isContinuous);
                bool isCustom = !isContinuous && (RotateInteractionDriver.RotationRange)rangeProp.enumValueIndex == RotateInteractionDriver.RotationRange.Custom;
                customRow?.EnableInClassList("spatio-hidden", !isCustom);
            }
            RefreshDriverVisibility();
            rangeField.RegisterValueChangeCallback(_ => RefreshDriverVisibility());
            modeField?.RegisterValueChangeCallback(_ => RefreshDriverVisibility());

            Slider slider = root.Q<Slider>("slider-drv-custom");
            FloatField floatField = root.Q<FloatField>("field-drv-custom");
            if (slider != null && floatField != null && customProp != null)
            {
                slider.lowValue = 1f;
                slider.highValue = 360f;
                slider.SetValueWithoutNotify(Mathf.Clamp(customProp.floatValue, 1f, 360f));
                floatField.SetValueWithoutNotify(customProp.floatValue);

                slider.RegisterValueChangedCallback(evt =>
                {
                    driverSo.Update();
                    customProp.floatValue = evt.newValue;
                    driverSo.ApplyModifiedProperties();
                    floatField.SetValueWithoutNotify(evt.newValue);
                });

                floatField.RegisterValueChangedCallback(evt =>
                {
                    float clamped = Mathf.Clamp(evt.newValue, 1f, 360f);
                    driverSo.Update();
                    customProp.floatValue = clamped;
                    driverSo.ApplyModifiedProperties();
                    slider.SetValueWithoutNotify(clamped);
                });
            }
        }

        private static void AssignIcons(VisualElement root)
        {
            SetIcon(root, "icon-section-general", "icon_crosshair.png");
            SetIcon(root, "icon-mode", "icon_gesture.png");
            SetIcon(root, "icon-show-ui", "icon_sparkle.png");
            SetIcon(root, "icon-ui-text", "icon_pencil.png");
            SetIcon(root, "icon-ui-size", "icon_ruler.png");
            SetIcon(root, "icon-drv-axis", "icon_direction.png");
            SetIcon(root, "icon-drv-range", "icon_ruler.png");
            SetIcon(root, "icon-drv-custom", "icon_ruler.png");
            SetIcon(root, "icon-drv-dir", "icon_wave.png");

            SetIcon(root, "icon-section-state", "icon_target.png");
            SetIcon(root, "icon-open-angle", "icon_ruler.png");
            SetIcon(root, "icon-closed-angle", "icon_ruler.png");
            SetIcon(root, "icon-tolerance", "icon_target.png");
            SetIcon(root, "icon-starts-opened", "icon_play.png");
            SetIcon(root, "icon-hl-mode", "icon_sparkle.png");
            SetIcon(root, "icon-sb-hl", "icon_sparkle.png");
            SetIcon(root, "icon-open-hl", "icon_sparkle.png");
            SetIcon(root, "icon-close-hl", "icon_sparkle.png");

            SetIcon(root, "icon-section-continuous", "icon_wave.png");
            SetIcon(root, "icon-cont-dir", "icon_direction.png");
            SetIcon(root, "icon-cont-count", "icon_stopwatch.png");
            SetIcon(root, "icon-cont-tol", "icon_target.png");
            SetIcon(root, "icon-cont-hl", "icon_sparkle.png");
            SetIcon(root, "icon-cont-arrow", "icon_play.png");
            SetIcon(root, "icon-use-anim", "icon_play.png");
            SetIcon(root, "icon-anim-cont", "icon_wave.png");
            SetIcon(root, "icon-open-anim", "icon_pencil.png");
            SetIcon(root, "icon-close-anim", "icon_pencil.png");

            SetIcon(root, "icon-section-refs", "icon_layers.png");
        }

        private static void SetIcon(VisualElement root, string elementName, string fileName)
        {
            Image img = root.Q<Image>(elementName);
            if (img == null) return;

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconsDir + fileName);
            if (tex != null) img.image = tex;
        }

        private static void SetupPlayModeBar(VisualElement root, RotateInteractable interactable)
        {
            VisualElement playBar = root.Q<VisualElement>("play-bar");
            playBar.EnableInClassList("spatio-hidden", !Application.isPlaying);
            if (!Application.isPlaying) return;

            root.Q<Button>("btn-open").clicked += () => interactable.Open();
            root.Q<Button>("btn-close").clicked += () => interactable.Close();
            root.Q<Button>("btn-cancel").clicked += () => interactable.CancelInteraction();
            root.Q<Button>("btn-reset").clicked += () => interactable.ResetInteraction();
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

        private void BindGeneralAndModes(VisualElement root, RotateInteractable interactable)
        {
            SerializedProperty modeProp = serializedObject.FindProperty("behaviorMode");
            PropertyField modeField = root.Q<PropertyField>("prop-behavior-mode");
            modeField.BindProperty(modeProp);

            SerializedProperty showUiProp = serializedObject.FindProperty("showUI");
            PropertyField showUiField = root.Q<PropertyField>("prop-show-ui");
            showUiField.BindProperty(showUiProp);

            PropertyField uiTextField = root.Q<PropertyField>("prop-ui-text");
            PropertyField uiSizeField = root.Q<PropertyField>("prop-ui-size");
            uiTextField.BindProperty(serializedObject.FindProperty("uiText"));
            uiSizeField.BindProperty(serializedObject.FindProperty("uiFontSize"));

            VisualElement uiTextRow = root.Q<VisualElement>("row-ui-text");
            VisualElement uiSizeRow = root.Q<VisualElement>("row-ui-size");
            void RefreshUIOptions()
            {
                bool hideUi = !showUiProp.boolValue;
                uiTextRow?.EnableInClassList("spatio-hidden", hideUi);
                uiSizeRow?.EnableInClassList("spatio-hidden", hideUi);
                interactable.ApplyShowUIInEditor();
                var uiComp = interactable.GetComponentInChildren<RotateInteractionUI>(true)
                    ?? (interactable.transform.parent != null
                        ? interactable.transform.parent.GetComponentInChildren<RotateInteractionUI>(true)
                        : null);
                if (uiComp != null)
                {
                    EditorUtility.SetDirty(uiComp);
                    EditorUtility.SetDirty(uiComp.gameObject);
                    SceneView.RepaintAll();
                }
            }
            RefreshUIOptions();
            showUiField.RegisterValueChangeCallback(_ => RefreshUIOptions());
            uiTextField.RegisterValueChangeCallback(_ => RefreshUIOptions());
            uiSizeField.RegisterValueChangeCallback(_ => RefreshUIOptions());

            VisualElement stateCard = root.Q<VisualElement>("card-state-based");
            VisualElement contCard = root.Q<VisualElement>("card-continuous");

            void RefreshMode()
            {
                bool isContinuous = (RotationBehaviorMode)modeProp.enumValueIndex == RotationBehaviorMode.Continuous;
                stateCard.EnableInClassList("spatio-hidden", isContinuous);
                contCard.EnableInClassList("spatio-hidden", !isContinuous);
            }
            RefreshMode();
            modeField.RegisterValueChangeCallback(_ => RefreshMode());

            // State-Based bindings
            root.Q<PropertyField>("prop-opened-angle").BindProperty(serializedObject.FindProperty("openedAngle"));
            root.Q<PropertyField>("prop-closed-angle").BindProperty(serializedObject.FindProperty("closedAngle"));
            root.Q<PropertyField>("prop-tolerance").BindProperty(serializedObject.FindProperty("tolerance"));
            root.Q<PropertyField>("prop-starts-opened").BindProperty(serializedObject.FindProperty("startsOpened"));
            root.Q<PropertyField>("prop-hl-lifecycle").BindProperty(serializedObject.FindProperty("highlightLifecycle"));
            BindReadOnly(root, "prop-open-guide", "openGuideObject");
            BindReadOnly(root, "prop-close-guide", "closeGuideObject");

            // Continuous bindings
            root.Q<PropertyField>("prop-cont-direction").BindProperty(serializedObject.FindProperty("rotationDirection"));
            root.Q<PropertyField>("prop-cont-count").BindProperty(serializedObject.FindProperty("rotationCount"));
            root.Q<PropertyField>("prop-cont-tolerance").BindProperty(serializedObject.FindProperty("tolerance"));
            BindReadOnly(root, "prop-direction-arrow", "directionArrow");

            SerializedProperty useAnimProp = serializedObject.FindProperty("useArrowAnimation");
            PropertyField useAnimField = root.Q<PropertyField>("prop-use-anim");
            useAnimField.BindProperty(useAnimProp);

            VisualElement animContRow = root.Q<VisualElement>("row-anim-cont");
            VisualElement openAnimRow = root.Q<VisualElement>("row-open-anim");
            VisualElement closeAnimRow = root.Q<VisualElement>("row-close-anim");

            void RefreshAnim()
            {
                bool hideAnim = !useAnimProp.boolValue;
                animContRow?.EnableInClassList("spatio-hidden", hideAnim);
                openAnimRow?.EnableInClassList("spatio-hidden", hideAnim);
                closeAnimRow?.EnableInClassList("spatio-hidden", hideAnim);
            }
            RefreshAnim();
            useAnimField.RegisterValueChangeCallback(_ => RefreshAnim());

            BindReadOnly(root, "prop-animator-cont", "guideAnimator");
            BindReadOnly(root, "prop-open-anim", "openAnimName");
            BindReadOnly(root, "prop-close-anim", "closeAnimName");

            // HighlightEffect (shared in both modes if HIGHLIGHT_PLUS is active, read-only in place)
            SerializedProperty highlightProp = serializedObject.FindProperty("highlightEffect");
            VisualElement sbHlRow = root.Q<VisualElement>("row-sb-highlight");
            VisualElement contHlRow = root.Q<VisualElement>("row-cont-highlight");
            if (highlightProp == null)
            {
                sbHlRow?.EnableInClassList("spatio-hidden", true);
                contHlRow?.EnableInClassList("spatio-hidden", true);
            }
            else
            {
                sbHlRow?.EnableInClassList("spatio-hidden", false);
                contHlRow?.EnableInClassList("spatio-hidden", false);
                BindReadOnly(root, "prop-sb-highlight", "highlightEffect");
                BindReadOnly(root, "prop-cont-highlight", "highlightEffect");
            }
        }

        private void BindReferences(VisualElement root)
        {
            BindReadOnly(root, "prop-ref-driver", "rotation");
            BindReadOnly(root, "prop-ref-grabbable", "grabbable");
            BindReadOnly(root, "prop-ref-hand-grab", "handGrab");
            BindReadOnly(root, "prop-ref-colliders", "interactionColliders");
            BindReadOnly(root, "prop-ref-ui", "interactionUI");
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
