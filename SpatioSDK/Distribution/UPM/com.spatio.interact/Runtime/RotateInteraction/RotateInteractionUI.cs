using TMPro;
using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Generic instruction/name UI shared by State-Based and Continuous RotateInteractable modes.
    /// </summary>
    [ExecuteAlways]
    [AddComponentMenu("Spatio/Interact/Rotate Interaction UI")]
    public class RotateInteractionUI : MonoBehaviour
    {
        [SerializeField] private GameObject uiRoot;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] [Min(0.1f)] private float fontSize = 2f;
        [SerializeField] private string defaultText = "Lever";

        public string DefaultText => defaultText;
        public float FontSize => fontSize;

        private void Awake()
        {
            if (uiRoot == null) uiRoot = gameObject;
            if (nameText == null) nameText = GetComponentInChildren<TMP_Text>(true);
        }

        private void OnValidate()
        {
            ApplyVisuals();
        }

        public void SetLabelAndSize(string text, float size)
        {
            defaultText = text ?? string.Empty;
            fontSize = Mathf.Max(0.1f, size);
            ApplyVisuals();
        }

        public void Show(string instruction = null)
        {
            if (uiRoot == null) uiRoot = gameObject;
            if (nameText == null) nameText = GetComponentInChildren<TMP_Text>(true);
            uiRoot.SetActive(true);
            if (nameText != null)
            {
                nameText.text = string.IsNullOrEmpty(instruction) ? defaultText : instruction;
                nameText.fontSize = fontSize;
                nameText.ForceMeshUpdate();
            }
        }

        public void Hide()
        {
            if (uiRoot == null) uiRoot = gameObject;
            if (uiRoot != null) uiRoot.SetActive(false);
        }

        public void ApplyVisuals()
        {
            if (nameText == null) nameText = GetComponentInChildren<TMP_Text>(true);
            if (nameText != null)
            {
                if (nameText.font != null && nameText.fontSharedMaterial == null)
                {
                    nameText.fontSharedMaterial = nameText.font.material;
                }
                nameText.text = defaultText ?? string.Empty;
                nameText.fontSize = fontSize;
                nameText.ForceMeshUpdate();
            }
        }
    }
}
