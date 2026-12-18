using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.HandGrab.Visuals;
using Oculus.Interaction.Input;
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
        private const string IconsDir = "Packages/com.spatio.interact/Editor/GrabInteraction/Icons/";
        private const string DefaultDatabasePath = "Packages/com.spatio.interact/Runtime/HandPoses/HandPoseDatabase.asset";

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

            AssignIcons(root);
            SetupPlayModeBar(root, pickable);
            SetupCollapsibleCards(root);
            BindPlacementSettings(root);
            BindGrabAndHighlightSettings(root);
            BindReferencedObjects(root);
            SetupHandPoseSection(root, pickable);

            return root;
        }

        private static void AssignIcons(VisualElement root)
        {
            SetIcon(root, "icon-section-placement", "icon_crosshair.png");
            SetIcon(root, "icon-target", "icon_target.png");
            SetIcon(root, "icon-candidates", "icon_layers.png");
            SetIcon(root, "icon-snap-mode", "icon_magnet.png");
            SetIcon(root, "icon-distance", "icon_ruler.png");
            SetIcon(root, "icon-smooth", "icon_wave.png");
            SetIcon(root, "icon-duration", "icon_stopwatch.png");

            SetIcon(root, "icon-section-grab", "icon_hand.png");
            SetIcon(root, "icon-grab", "icon_hand.png");
            SetIcon(root, "icon-highlight", "icon_sparkle.png");

            SetIcon(root, "icon-section-hand-pose", "icon_hand.png");
            SetIcon(root, "icon-database", "icon_database.png");
            SetIcon(root, "icon-pose", "icon_gesture.png");
            SetIcon(root, "icon-hand", "icon_direction.png");
            SetIcon(root, "icon-spawn", "icon_play.png");
            SetIcon(root, "icon-edit", "icon_pencil.png");

            SetIcon(root, "icon-section-refs", "icon_layers.png");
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
                if (type != GrabPickable.GrabType.GrabPose)
                {
                    ((GrabPickable)target).ApplyGrabPose();
                }
                else
                {
                    GrabPickable p = (GrabPickable)target;
                    p.ApplyGrabPose();
                    MarkMetaReferencesDirty(p);
                }
            }
            RefreshGrabType();
            grabTypeField.RegisterValueChangeCallback(_ => RefreshGrabType());

            root.Q<PropertyField>("prop-highlight-lifecycle").BindProperty(serializedObject.FindProperty("highlightLifecycle"));
        }

        private void SetupHandPoseSection(VisualElement root, GrabPickable pickable)
        {
            SerializedProperty dbProp = serializedObject.FindProperty("handPoseDatabase");
            SerializedProperty indexProp = serializedObject.FindProperty("selectedPoseIndex");
            SerializedProperty handSideProp = serializedObject.FindProperty("handSide");

            if (dbProp.objectReferenceValue == null)
            {
                SpatioHandPoseDatabase defaultDb = AssetDatabase.LoadAssetAtPath<SpatioHandPoseDatabase>(DefaultDatabasePath);
                if (defaultDb != null)
                {
                    serializedObject.Update();
                    dbProp.objectReferenceValue = defaultDb;
                    serializedObject.ApplyModifiedProperties();
                }
            }

            PropertyField dbField = root.Q<PropertyField>("prop-pose-database");
            dbField.BindProperty(dbProp);

            PropertyField handSideField = root.Q<PropertyField>("prop-hand-side");
            handSideField.BindProperty(handSideProp);

            VisualElement dropdownSlot = root.Q<VisualElement>("pose-dropdown-slot");
            Label emptyLabel = root.Q<Label>("label-pose-empty");
            Button spawnBtn = root.Q<Button>("btn-respawn-pose");
            Button selectBtn = root.Q<Button>("btn-select-pose");

            void RebuildPoseDropdown()
            {
                dropdownSlot.Clear();
                SpatioHandPoseDatabase db = dbProp.objectReferenceValue as SpatioHandPoseDatabase;
                var entries = db != null ? db.Entries : null;

                bool hasEntries = entries != null && entries.Count > 0;
                emptyLabel.EnableInClassList("spatio-hidden", hasEntries);
                spawnBtn.SetEnabled(hasEntries);

                if (!hasEntries) return;

                var names = new System.Collections.Generic.List<string>(entries.Count);
                for (int i = 0; i < entries.Count; i++)
                {
                    string name = entries[i] != null && !string.IsNullOrEmpty(entries[i].poseName)
                        ? entries[i].poseName
                        : $"Pose {i}";
                    names.Add(name);
                }

                int currentIndex = Mathf.Clamp(indexProp.intValue, 0, names.Count - 1);
                PopupField<string> popup = new PopupField<string>("Pose", names, currentIndex);
                popup.RegisterValueChangedCallback(evt =>
                {
                    int newIdx = names.IndexOf(evt.newValue);
                    if (newIdx >= 0)
                    {
                        serializedObject.Update();
                        indexProp.intValue = newIdx;
                        serializedObject.ApplyModifiedProperties();
                        SpawnPoseIntoGrabPos(pickable, db.GetEntry(newIdx)?.posePrefab);
                    }
                });
                dropdownSlot.Add(popup);
            }

            dbField.RegisterValueChangeCallback(_ => RebuildPoseDropdown());
            handSideField.RegisterValueChangeCallback(_ =>
            {
                pickable.ApplyGrabPose();
                MarkMetaReferencesDirty(pickable);
            });

            spawnBtn.clicked += () =>
            {
                SpatioHandPoseDatabase db = dbProp.objectReferenceValue as SpatioHandPoseDatabase;
                var entry = db != null ? db.GetEntry(indexProp.intValue) : null;
                SpawnPoseIntoGrabPos(pickable, entry?.posePrefab);
            };

            selectBtn.clicked += () =>
            {
                if (pickable.SpawnedPoseInstance != null)
                {
                    Selection.activeGameObject = pickable.SpawnedPoseInstance;
                    EditorGUIUtility.PingObject(pickable.SpawnedPoseInstance);
                }
                else if (pickable.GrabPose != null)
                {
                    Selection.activeGameObject = pickable.GrabPose.gameObject;
                    EditorGUIUtility.PingObject(pickable.GrabPose.gameObject);
                }
            };

            RebuildPoseDropdown();
        }

        private void SpawnPoseIntoGrabPos(GrabPickable pickable, GameObject posePrefab)
        {
            if (pickable == null || posePrefab == null) return;

            Undo.RecordObject(pickable, "Spawn Hand Pose");
            Transform container = pickable.GrabPoseContainer;

            if (pickable.SpawnedPoseInstance != null)
            {
                Undo.DestroyObjectImmediate(pickable.SpawnedPoseInstance);
                pickable.SpawnedPoseInstance = null;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(posePrefab, container) as GameObject;
            if (instance == null)
            {
                instance = Instantiate(posePrefab, container);
            }

            Undo.RegisterCreatedObjectUndo(instance, "Spawn Hand Pose");
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            pickable.SpawnedPoseInstance = instance;

            HandGrabPose pose = instance.GetComponentInChildren<HandGrabPose>(true);
            pickable.ConnectPoseToMetaScripts(pose);
            MarkMetaReferencesDirty(pickable);
            serializedObject.Update();
            SceneView.RepaintAll();
        }

        private static void MarkMetaReferencesDirty(GrabPickable pickable)
        {
            if (pickable == null) return;
            EditorUtility.SetDirty(pickable);
            if (pickable.GrabPose != null)
            {
                EditorUtility.SetDirty(pickable.GrabPose);
                PrefabUtility.RecordPrefabInstancePropertyModifications(pickable.GrabPose);
            }

            foreach (var hg in pickable.GetComponentsInChildren<HandGrabInteractable>(true))
            {
                if (hg != null)
                {
                    EditorUtility.SetDirty(hg);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(hg);
                }
            }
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
