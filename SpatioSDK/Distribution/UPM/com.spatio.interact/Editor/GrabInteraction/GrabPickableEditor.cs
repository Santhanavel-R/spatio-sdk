using UnityEditor;
using UnityEngine;

namespace Spatio.Interact.Editor
{
    [CustomEditor(typeof(GrabPickable))]
    public class GrabPickableEditor : UnityEditor.Editor
    {
        private static GUIStyle bannerTitleStyle;
        private static GUIStyle bannerSubStyle;
        private UnityEditor.Editor cachedHandPoseEditor;

        private SerializedProperty currentStateProp;
        private SerializedProperty currentTargetProp;
        private SerializedProperty candidateTargetsProp;
        private SerializedProperty snapModeProp;
        private SerializedProperty grabTypeProp;
        private SerializedProperty highlightLifecycleProp;
        private SerializedProperty grabPoseProp;
        private SerializedProperty snapDistanceProp;
        private SerializedProperty smoothSnapProp;
        private SerializedProperty snapDurationProp;
        private SerializedProperty reparentOnPlaceProp;

        private SerializedProperty grabbableProp;
        private SerializedProperty handGrabInteractablesProp;
        private SerializedProperty grabInteractablesProp;

        private void OnEnable()
        {
            currentStateProp = serializedObject.FindProperty("currentState");
            currentTargetProp = serializedObject.FindProperty("currentTarget");
            candidateTargetsProp = serializedObject.FindProperty("candidateTargets");
            snapModeProp = serializedObject.FindProperty("snapMode");
            grabTypeProp = serializedObject.FindProperty("grabType");
            highlightLifecycleProp = serializedObject.FindProperty("highlightLifecycle");
            grabPoseProp = serializedObject.FindProperty("grabPose");
            snapDistanceProp = serializedObject.FindProperty("snapDistance");
            smoothSnapProp = serializedObject.FindProperty("smoothSnap");
            snapDurationProp = serializedObject.FindProperty("snapDuration");
            reparentOnPlaceProp = serializedObject.FindProperty("reparentOnPlace");

            grabbableProp = serializedObject.FindProperty("grabbable");
            handGrabInteractablesProp = serializedObject.FindProperty("handGrabInteractables");
            grabInteractablesProp = serializedObject.FindProperty("grabInteractables");
        }

        private void OnDisable()
        {
            if (cachedHandPoseEditor != null)
            {
                DestroyImmediate(cachedHandPoseEditor);
                cachedHandPoseEditor = null;
            }
        }

        private void InitStyles()
        {
            if (bannerTitleStyle == null)
            {
                bannerTitleStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 13,
                    normal = { textColor = Color.white }
                };
            }

            if (bannerSubStyle == null)
            {
                bannerSubStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    normal = { textColor = new Color(0.85f, 0.9f, 1f) }
                };
            }
        }

        public override void OnInspectorGUI()
        {
            InitStyles();
            serializedObject.Update();

            GrabPickable pickable = (GrabPickable)target;

            // 1. Header Banner with Read-Only State
            DrawBanner(pickable);
            GUILayout.Space(8);

            // 2. Play Mode Quick Controls
            if (Application.isPlaying)
            {
                DrawPlayModeControls(pickable);
                GUILayout.Space(8);
            }

            // 3. Placement & Snap Settings
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Placement & Snap Settings", EditorStyles.boldLabel);
            GUILayout.Space(4);

            EditorGUILayout.PropertyField(currentTargetProp, new GUIContent("Primary Target"));
            EditorGUILayout.PropertyField(candidateTargetsProp, new GUIContent("Candidate Targets"), true);

            GUILayout.Space(4);
            EditorGUILayout.PropertyField(snapModeProp, new GUIContent("Snap Mode"));
            DrawSnapModeHint((GrabPickable.SnapMode)snapModeProp.enumValueIndex);

            snapDistanceProp.floatValue = EditorGUILayout.Slider(
                new GUIContent("Snap Distance (m)", snapDistanceProp.tooltip),
                snapDistanceProp.floatValue,
                0.05f,
                2.0f);

            EditorGUILayout.PropertyField(smoothSnapProp, new GUIContent("Smooth Snap"));
            if (smoothSnapProp.boolValue)
            {
                EditorGUI.indentLevel++;
                snapDurationProp.floatValue = EditorGUILayout.Slider(
                    new GUIContent("Snap Duration (s)", snapDurationProp.tooltip),
                    snapDurationProp.floatValue,
                    0.05f,
                    2.0f);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.PropertyField(reparentOnPlaceProp, new GUIContent("Reparent On Place"));
            EditorGUILayout.EndVertical();

            GUILayout.Space(6);

            // 4. Grab Mode & Highlight Lifecycle
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Grab & Highlight Settings", EditorStyles.boldLabel);
            GUILayout.Space(4);

            EditorGUILayout.PropertyField(grabTypeProp, new GUIContent("Grab Type"));
            GrabPickable.GrabType currentGrabType = (GrabPickable.GrabType)grabTypeProp.enumValueIndex;
            DrawGrabTypeHint(currentGrabType);

            EditorGUILayout.PropertyField(highlightLifecycleProp, new GUIContent("Highlight Lifecycle"));
            DrawHighlightLifecycleHint((GrabPickable.HighlightLifecycleMode)highlightLifecycleProp.enumValueIndex);

            if (currentGrabType == GrabPickable.GrabType.GrabPose)
            {
                GUILayout.Space(4);
                DrawHandGrabPoseSection(pickable);
            }
            EditorGUILayout.EndVertical();

            GUILayout.Space(6);

            // 5. Referenced Objects (Read-Only)
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Referenced Objects (Read-Only)", EditorStyles.boldLabel);
            GUILayout.Space(4);

            EditorGUI.BeginDisabledGroup(true);
            EditorGUILayout.PropertyField(grabbableProp, new GUIContent("Grabbable"));
            EditorGUILayout.PropertyField(handGrabInteractablesProp, new GUIContent("Hand Grab Interactables"), true);
            EditorGUILayout.PropertyField(grabInteractablesProp, new GUIContent("Grab Interactables"), true);
            EditorGUILayout.PropertyField(grabPoseProp, new GUIContent("Grab Pose"));
            EditorGUI.EndDisabledGroup();
            EditorGUILayout.EndVertical();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawHandGrabPoseSection(GrabPickable pickable)
        {
            Object pose = grabPoseProp.objectReferenceValue;
            if (pose == null)
            {
                EditorGUILayout.HelpBox("No HandGrabPose assigned yet. Create one to configure the hand pose on this pickable.", MessageType.Info);
                if (GUILayout.Button("Create HandGrabPose on Pickable", GUILayout.Height(24)))
                {
                    Undo.RecordObject(pickable, "Create HandGrabPose");
                    pickable.ApplyGrabPose();
                    EditorUtility.SetDirty(pickable);
                    serializedObject.Update();
                }
                return;
            }

            EditorGUILayout.LabelField("Hand Pose Configuration", EditorStyles.miniBoldLabel);
            CreateCachedEditor(pose, null, ref cachedHandPoseEditor);
            if (cachedHandPoseEditor != null)
            {
                EditorGUI.indentLevel++;
                cachedHandPoseEditor.OnInspectorGUI();
                EditorGUI.indentLevel--;
            }
        }

        private void DrawBanner(GrabPickable pickable)
        {
            Rect rect = EditorGUILayout.GetControlRect(false, 46);
            EditorGUI.DrawRect(rect, new Color(0.14f, 0.22f, 0.34f));

            PickableState state = (PickableState)currentStateProp.enumValueIndex;
            Color stateColor = state switch
            {
                PickableState.ReadyToPick => new Color(0.25f, 0.75f, 0.45f),
                PickableState.Grabbed => new Color(0.95f, 0.72f, 0.2f),
                PickableState.Placed => new Color(0.3f, 0.65f, 0.95f),
                _ => new Color(0.55f, 0.58f, 0.62f)
            };

            Rect accentRect = new Rect(rect.x, rect.y, 4, rect.height);
            EditorGUI.DrawRect(accentRect, stateColor);

            Rect titleRect = new Rect(rect.x + 12, rect.y + 6, rect.width - 130, 18);
            GUI.Label(titleRect, "Spatio Grab Interaction", bannerTitleStyle);

            Rect subRect = new Rect(rect.x + 12, rect.y + 24, rect.width - 130, 16);
            GUI.Label(subRect, $"State: {state} (Read-Only)", bannerSubStyle);

            Rect badgeRect = new Rect(rect.xMax - 110, rect.y + 13, 98, 20);
            EditorGUI.DrawRect(badgeRect, stateColor);
            GUIStyle badgeStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                normal = { textColor = Color.black }
            };
            GUI.Label(badgeRect, state.ToString().ToUpperInvariant(), badgeStyle);
        }

        private void DrawPlayModeControls(GrabPickable pickable)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Play Mode Testing", EditorStyles.boldLabel);
            GUILayout.Space(4);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Start Interaction", GUILayout.Height(24)))
            {
                pickable.StartInteraction();
            }
            if (GUILayout.Button("Place At Target", GUILayout.Height(24)))
            {
                pickable.PlaceAt();
            }
            if (GUILayout.Button("Reset", GUILayout.Height(24)))
            {
                pickable.ResetPickable();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawSnapModeHint(GrabPickable.SnapMode mode)
        {
            string hint = mode switch
            {
                GrabPickable.SnapMode.SnapToSnapPoint => "Snaps position and rotation exactly to the target SnapPoint.",
                GrabPickable.SnapMode.PlaceAnywhereInTargetZone => "Places within the target radius at release position, aligning rotation.",
                GrabPickable.SnapMode.KeepReleaseTransform => "Leaves the object at its release transform without snapping.",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(hint))
            {
                EditorGUILayout.HelpBox(hint, MessageType.None);
            }
        }

        private void DrawGrabTypeHint(GrabPickable.GrabType type)
        {
            string hint = type switch
            {
                GrabPickable.GrabType.NormalGrab => "Free-hand grab without locking to a HandGrabPose.",
                GrabPickable.GrabType.GrabPose => "Uses the HandGrabPose below to pose and snap the hand when grabbed.",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(hint))
            {
                EditorGUILayout.HelpBox(hint, MessageType.None);
            }
        }

        private void DrawHighlightLifecycleHint(GrabPickable.HighlightLifecycleMode mode)
        {
            string hint = mode switch
            {
                GrabPickable.HighlightLifecycleMode.ShowTargetOnGrab => "Pickable highlights on Start; Target turns ON only when grabbed.",
                GrabPickable.HighlightLifecycleMode.AlwaysShowTarget => "Both Pickable and Target turn ON on Start until snapped.",
                _ => string.Empty
            };

            if (!string.IsNullOrEmpty(hint))
            {
                EditorGUILayout.HelpBox(hint, MessageType.None);
            }
        }
    }
}
