using UnityEditor;
using UnityEngine;
using Spatio.Interact;

[CustomEditor(typeof(TouchInteractable))]
public class TouchInteractableEditor : Editor
{
    private static GUIStyle bannerTitleStyle;
    private static GUIStyle bannerSubStyle;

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

        TouchInteractable grabInteractable = (TouchInteractable)target;

        // 1. Header Banner
        DrawBanner(grabInteractable);
        GUILayout.Space(10);

        // 2. Play Mode Controls
        if (Application.isPlaying)
        {
            DrawPlayModeControls(grabInteractable);
            GUILayout.Space(10);
        }

        // 3. Interaction Mode Section
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("🎯 Interaction Mode", EditorStyles.boldLabel);
        GUILayout.Space(4);

        SerializedProperty modeProp = serializedObject.FindProperty("interactionMode");
        EditorGUILayout.PropertyField(modeProp, new GUIContent("Trigger Mode"));

        GrabInteractionMode currentMode = (GrabInteractionMode)modeProp.enumValueIndex;
        string modeDesc = currentMode switch
        {
            GrabInteractionMode.Touch => "👆 Touch: Triggers when clicked/selected with pointer or touched with hand/finger.",
            GrabInteractionMode.Pinch => "🤏 Pinch: Triggers when the user pinches the object with index finger and thumb.",
            GrabInteractionMode.Grab => "✊ Grab: Triggers when the user grabs the object with a palm/fist grasp.",
            GrabInteractionMode.PinchOrGrab => "🤲 Pinch or Grab: Triggers with either pinch or palm grab.",
            _ => ""
        };

        EditorGUILayout.HelpBox(modeDesc, MessageType.Info);

        if (currentMode == GrabInteractionMode.Touch)
        {
            GUILayout.Space(6);
            EditorGUILayout.LabelField("Proximity Touch Settings", EditorStyles.boldLabel);
            SerializedProperty touchRadiusProp = serializedObject.FindProperty("touchRadius");
            SerializedProperty maxPlayerDistProp = serializedObject.FindProperty("maxPlayerDistanceForHover");
            SerializedProperty closeHoverHandDistProp = serializedObject.FindProperty("closeHoverHandDistance");

            if (touchRadiusProp != null) EditorGUILayout.PropertyField(touchRadiusProp, new GUIContent("Touch Radius (m)"));
            if (maxPlayerDistProp != null) EditorGUILayout.PropertyField(maxPlayerDistProp, new GUIContent("Max Player Distance (m)"));
            if (closeHoverHandDistProp != null) EditorGUILayout.PropertyField(closeHoverHandDistProp, new GUIContent("Close Hover Hand Dist (m)"));
        }

        EditorGUILayout.EndVertical();

        GUILayout.Space(10);

        // 4. References Section
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("📦 References", EditorStyles.boldLabel);
        GUILayout.Space(4);

        SerializedProperty grabbableProp = serializedObject.FindProperty("grabbable");
        SerializedProperty handGrabProp = serializedObject.FindProperty("handGrab");
        SerializedProperty highlightProp = serializedObject.FindProperty("highlightEffect");

        EditorGUILayout.PropertyField(grabbableProp, new GUIContent("Grabbable"));
        EditorGUILayout.PropertyField(handGrabProp, new GUIContent("Hand Grab Interactable"));
        EditorGUILayout.PropertyField(highlightProp, new GUIContent("Highlight Effect"));
        EditorGUILayout.EndVertical();

        GUILayout.Space(10);

        // 5. Settings Section
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("⚙️ Settings", EditorStyles.boldLabel);
        GUILayout.Space(4);

        SerializedProperty autoEnableProp = serializedObject.FindProperty("autoEnableOnStart");
        EditorGUILayout.PropertyField(autoEnableProp, new GUIContent("Auto Enable On Start"));
        EditorGUILayout.EndVertical();

        GUILayout.Space(10);

        // 6. Events Section
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("⚡ Events", EditorStyles.boldLabel);
        GUILayout.Space(4);

        SerializedProperty onGrabbedProp = serializedObject.FindProperty("OnGrabbed");
        EditorGUILayout.PropertyField(onGrabbedProp, new GUIContent("On Triggered (Grabbed/Touched)"));
        EditorGUILayout.EndVertical();

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawBanner(TouchInteractable interactable)
    {
        Rect rect = GUILayoutUtility.GetRect(10, 44);
        Color bgColor = new Color(0.18f, 0.24f, 0.35f, 1f); // Royal Slate
        EditorGUI.DrawRect(rect, bgColor);

        // Left accent bar
        Rect accentRect = new Rect(rect.x, rect.y, 4f, rect.height);
        EditorGUI.DrawRect(accentRect, new Color(0.35f, 0.7f, 1f));

        Rect titleRect = new Rect(rect.x + 12f, rect.y + 4f, rect.width - 24f, 18f);
        Rect subRect = new Rect(rect.x + 12f, rect.y + 22f, rect.width - 24f, 16f);

        EditorGUI.LabelField(titleRect, "🖐️ VR GRAB / TOUCH INTERACTABLE", bannerTitleStyle);
        EditorGUI.LabelField(subRect, $"Active Mode: {interactable.Mode}", bannerSubStyle);
    }

    private void DrawPlayModeControls(TouchInteractable interactable)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        GUIStyle liveHeaderStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 11,
            normal = { textColor = new Color(0.3f, 0.9f, 0.6f) }
        };

        EditorGUILayout.LabelField("🎮 Live Testing Controls", liveHeaderStyle);
        GUILayout.Space(4);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("▶ Start Interaction", GUILayout.Height(26)))
        {
            interactable.StartGrabInteraction();
        }
        if (GUILayout.Button("🔒 Lock", GUILayout.Height(26)))
        {
            interactable.Lock();
        }
        if (GUILayout.Button("⚡ Trigger Action", GUILayout.Height(26)))
        {
            interactable.OnGrabbed?.Invoke();
            interactable.Lock();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }
}
