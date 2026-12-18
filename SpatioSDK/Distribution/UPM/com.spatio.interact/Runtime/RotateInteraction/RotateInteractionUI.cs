using UnityEngine;
using TMPro;

namespace Spatio.Interact
{
    public enum LeverType
    {
        TLTTruck,
        LICTruck,
        Plant
    }

    /// <summary>
    /// Enum representing lever/valve names for TLT Truck.
    /// Modify this enum to add/remove lever names for TLT Truck.
    /// </summary>
    public enum TLTTruckLeverName
    {
        V_70,
        V_40,
        V_43,
        V_42,
        V_79,
        V_58,
        V_55,
        V_53,
        C_48,
        C_49,
        C_50,
        V_48_LT_Series,
        PSOV3,
        Hand_Wheel,
        Sling_Valve,
        V_76,
        V_52
    }

    /// <summary>
    /// Enum representing lever/valve names for LIC Truck.
    /// Modify this enum to add/remove lever names for LIC Truck.
    /// </summary>
    public enum LICTruckLeverName
    {
        [InspectorName("V10-A")]
        V10_A,
        [InspectorName("V10-C")]
        V10_C,
        [InspectorName("V21")]
        V21,
        [InspectorName("V23")]
        V23,
        [InspectorName("V9-B")]
        V9_B,
        [InspectorName("V14-A")]
        V14_A,
        [InspectorName("V14-C")]
        V14_C
    }

    /// <summary>
    /// Enum representing lever/valve names for Plant Levers.
    /// Modify this enum to add/remove lever names for Plant Levers.
    /// </summary>
    public enum PlantLeverName
    {
        Main_LCO2_Line_Valve,
        Main_GCO2_Line_Valve,
        Liquid_CO2_Vent_Line_Valve,
        Gas_CO2_Vent_Line_Valve
    }

    /// <summary>
    /// Updates a single TextMeshPro component with the correct valve tag and name based on the selected enum value.
    /// Works in both the Editor (Edit Mode) and Runtime (Play Mode) using [ExecuteAlways].
    /// </summary>
    [ExecuteAlways]
    public class RotateInteractionUI : MonoBehaviour
    {
        [Header("Lever Category")]
        [SerializeField] private LeverType leverType;

        [Header("Lever Selection")]
        [SerializeField] private TLTTruckLeverName tltTruckLever;
        [SerializeField] private LICTruckLeverName licTruckLever;
        [SerializeField] private PlantLeverName plantLever;

        [Header("UI Text Reference")]
        [Tooltip("The TextMeshPro component displaying the lever tag and name.")]
        [SerializeField] private TMP_Text nameText;

        [Header("Font Settings")]
        [SerializeField] private float fontSize = 2f;

        private void OnValidate()
        {
            UpdateUI();
        }

        private void Start()
        {
            UpdateUI();
        }

        /// <summary>
        /// Updates the referenced text component based on the selected enum value and font size.
        /// </summary>
        public void UpdateUI()
        {
            if (nameText == null) return;

            string selectedId = "";
            switch (leverType)
            {
                case LeverType.TLTTruck:
                    selectedId = tltTruckLever.ToString();
                    break;
                case LeverType.LICTruck:
                    selectedId = licTruckLever.ToString();
                    break;
                case LeverType.Plant:
                    selectedId = plantLever.ToString();
                    break;
            }

            GetLeverDetails(selectedId, out string tagStr, out string nameStr);

            // Combine tag and name onto two lines
            nameText.text = string.IsNullOrEmpty(nameStr) ? tagStr : $"{tagStr}\n{nameStr}";
            nameText.fontSize = fontSize;
        }

        /// <summary>
        /// Maps a lever ID string to its formatted Tag and Display Name.
        /// To add or modify descriptions, edit the cases in this method.
        /// </summary>
        private void GetLeverDetails(string leverId, out string tagStr, out string nameStr)
        {
            tagStr = "";
            nameStr = "";

            switch (leverId)
            {
                // T/LT Valves (TLT Truck)
                case "V_70":
                    tagStr = "V-70";
                    nameStr = "Main Liquid CO<sub>2</sub> Valve\n(Tank Belly Valve)";
                    break;
                case "V_40":
                    tagStr = "V-40";
                    nameStr = "pump suction valve";
                    break;
                case "V_43":
                    tagStr = "V-43";
                    nameStr = "3-inch Main Liquid CO<sub>2</sub>";
                    break;
                case "V_42":
                    tagStr = "V-42";
                    nameStr = "2-inch Main Gas CO<sub>2</sub>";
                    break;
                case "V_79":
                    tagStr = "V-79";
                    nameStr = "2-inch Main Gas CO<sub>2</sub>";
                    break;
                case "V_58":
                    tagStr = "V-58";
                    nameStr = "Bypass Valve";
                    break;
                case "V_55":
                    tagStr = "V-55";
                    nameStr = "Liquid CO<sub>2</sub> Vent Valve";
                    break;
                case "V_53":
                    tagStr = "V-53";
                    nameStr = "Gas CO<sub>2</sub> Vent Valve";
                    break;
                case "C_48":
                    tagStr = "C-48";
                    nameStr = "1½-inch Gas CO<sub>2</sub> Hose";
                    break;
                case "C_49":
                    tagStr = "C-49";
                    nameStr = "2-inch Liquid CO<sub>2</sub> Pump";
                    break;
                case "C_50":
                    tagStr = "C-50";
                    nameStr = "3-inch Liquid CO<sub>2</sub> Hose";
                    break;
                case "V_48_LT_Series":
                    tagStr = "V-48 (LT Series)";
                    nameStr = "Top Fill Valve (Main Valve)";
                    break;
                case "PSOV3":
                    tagStr = "PSOV 3";
                    nameStr = "";
                    break;
                case "Hand_Wheel":
                    tagStr = "V-70";
                    nameStr = "Hand Wheel";
                    break;
                case "Sling_Valve":
                    tagStr = "V-70";
                    nameStr = "Sling Valve";
                    break;
                case "V_76":
                    tagStr = "V-76";
                    nameStr = "Purity Test Valve";
                    break;
                case "V_52":
                    tagStr = "V-52";
                    nameStr = "Full Trycok";
                    break;

                // LIC Valves (LIC Truck)
                case "V10_A":
                case "V10-A":
                    tagStr = "V10-A";
                    nameStr = "ESOV Bottom Valve";
                    break;
                case "V10_C":
                case "V10-C":
                    tagStr = "V10-C";
                    nameStr = "Loading Valve";
                    break;
                case "V21":
                    tagStr = "V21";
                    nameStr = "Gas Balance Valve";
                    break;
                case "V23":
                    tagStr = "V23";
                    nameStr = "Cross Over Valve";
                    break;
                case "V9_B":
                case "V9-B":
                    tagStr = "V9-B";
                    nameStr = "Bypass Valve";
                    break;
                case "V14_A":
                case "V14-A":
                    tagStr = "V14-A";
                    nameStr = "Drain Valve";
                    break;
                case "V14_C":
                case "V14-C":
                    tagStr = "V14-C";
                    nameStr = "Drain Valve";
                    break;

                // Plant Levers (Plant Side)
                case "Main_LCO2_Line_Valve":
                    tagStr = "Main LCO<sub>2</sub> Line Valve";
                    nameStr = "(Truck Fill Automatic Valve)";
                    break;
                case "Main_GCO2_Line_Valve":
                    tagStr = "Main GCO<sub>2</sub> Line Valve";
                    nameStr = "";
                    break;
                case "Liquid_CO2_Vent_Line_Valve":
                    tagStr = "Liquid CO<sub>2</sub> Vent Line Valve";
                    nameStr = "";
                    break;
                case "Gas_CO2_Vent_Line_Valve":
                    tagStr = "Gas CO<sub>2</sub> Vent Line Valve";
                    nameStr = "";
                    break;

                default:
                    // Automatic formatting fallback (e.g. V_99 -> v-99)
                    tagStr = leverId.ToLower().Replace('_', '-');
                    nameStr = "";
                    break;
            }
        }

        #region Public Getters / Setters

        public LeverType SelectedType
        {
            get => leverType;
            set
            {
                leverType = value;
                UpdateUI();
            }
        }

        public TLTTruckLeverName TLTTruckLever
        {
            get => tltTruckLever;
            set
            {
                tltTruckLever = value;
                UpdateUI();
            }
        }

        public LICTruckLeverName LICTruckLever
        {
            get => licTruckLever;
            set
            {
                licTruckLever = value;
                UpdateUI();
            }
        }

        public PlantLeverName PlantLever
        {
            get => plantLever;
            set
            {
                plantLever = value;
                UpdateUI();
            }
        }

        public float FontSize
        {
            get => fontSize;
            set
            {
                fontSize = value;
                UpdateUI();
            }
        }

        #endregion
    }
}
