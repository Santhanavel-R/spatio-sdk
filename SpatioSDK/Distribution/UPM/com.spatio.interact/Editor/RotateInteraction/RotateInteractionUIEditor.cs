using UnityEditor;
using UnityEngine;

namespace Spatio.Interact.Editor
{
    [CustomEditor(typeof(RotateInteractionUI))]
    public class RotateInteractionUIEditor : UnityEditor.Editor
    {
        private SerializedProperty leverTypeProp;
        private SerializedProperty tltTruckLeverProp;
        private SerializedProperty licTruckLeverProp;
        private SerializedProperty plantLeverProp;
        private SerializedProperty nameTextProp;
        private SerializedProperty fontSizeProp;

        private void OnEnable()
        {
            leverTypeProp = serializedObject.FindProperty("leverType");
            tltTruckLeverProp = serializedObject.FindProperty("tltTruckLever");
            licTruckLeverProp = serializedObject.FindProperty("licTruckLever");
            plantLeverProp = serializedObject.FindProperty("plantLever");
            nameTextProp = serializedObject.FindProperty("nameText");
            fontSizeProp = serializedObject.FindProperty("fontSize");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            RotateInteractionUI ui = (RotateInteractionUI)target;

            // Draw Lever Category selection
            EditorGUILayout.PropertyField(leverTypeProp);

            EditorGUILayout.Space(5);
            EditorGUILayout.LabelField("Lever Selection", EditorStyles.boldLabel);

            // Dynamically display ONLY the dropdown for the selected lever type
            LeverType selectedType = (LeverType)leverTypeProp.enumValueIndex;
            switch (selectedType)
            {
                case LeverType.TLTTruck:
                    EditorGUILayout.PropertyField(tltTruckLeverProp, new GUIContent("TLT Truck Lever"));
                    break;
                case LeverType.LICTruck:
                    EditorGUILayout.PropertyField(licTruckLeverProp, new GUIContent("LIC Truck Lever"));
                    break;
                case LeverType.Plant:
                    EditorGUILayout.PropertyField(plantLeverProp, new GUIContent("Plant Lever"));
                    break;
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("UI References & Styles", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(nameTextProp);
            EditorGUILayout.PropertyField(fontSizeProp);

            if (serializedObject.ApplyModifiedProperties())
            {
                ui.UpdateUI();
            }
        }
    }
}
