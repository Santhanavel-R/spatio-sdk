using System.Collections;
#if HIGHLIGHT_PLUS
using HighlightPlus;
#endif
using UnityEngine;
using UnityEngine.Events;

namespace Spatio.Interact
{
    /// <summary>
    /// Represents a placement destination target where a GrabPickable object can be snapped and placed.
    /// Manages highlight state, snap positioning, and placement events.
    /// Supports multiple targets for a single pickable object.
    /// </summary>
    [AddComponentMenu("Spatio/Interact/Grab Place Target")]
    public class GrabPlaceTarget : MonoBehaviour
    {
        #region Inspector Fields

        [Header("Target Snap Point")]
        [Tooltip("Transform where the placed object will snap to. If left empty, uses this GameObject's transform.")]
        [SerializeField] private Transform snapPoint;

        [Header("Highlight Reference")]
        [Tooltip("If true, suppresses highlight and ghost preview visuals (e.g. during evaluation mode).")]
        [SerializeField] private bool suppressHighlightVisuals = false;
#if HIGHLIGHT_PLUS
        [Tooltip("HighlightEffect for this target. Auto-detected if null.")]
        [SerializeField] private HighlightEffect highlightEffect;
#endif

        [Header("Visual Feedback (Optional)")]
        [Tooltip("Optional ghost / hologram preview model that can show where to place the object.")]
        [SerializeField] private GameObject ghostPreviewObject;

        [Header("Detection Settings")]
        [Tooltip("Maximum distance from snapPoint where a pickable object is considered within snap range.")]
        [SerializeField] private float snapRadius = 0.25f;

        [Tooltip("Optional Trigger Collider on this target used for physics-based proximity detection.")]
        [SerializeField] private Collider placementTrigger;

        [Header("Restrictions")]
        [Tooltip("Optional: Only allow this specific pickable object. If left empty, accepts any GrabPickable.")]
        [SerializeField] private GrabPickable specificPickable;

        [Header("Events")]
        public UnityEvent<GrabPickable> OnObjectPlaced;
        public UnityEvent<GrabPickable> OnObjectRemoved;

        #endregion

        #region Private Fields

        private GrabPickable currentlyPlacedObject = null;

        #endregion

        #region Properties

        public Transform SnapTransform => snapPoint != null ? snapPoint : transform;
        public float SnapRadius => snapRadius;
        public bool IsOccupied => currentlyPlacedObject != null;
        public GrabPickable PlacedObject => currentlyPlacedObject;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (snapPoint == null)
                snapPoint = transform;

#if HIGHLIGHT_PLUS
            if (highlightEffect == null)
                highlightEffect = GetComponentInChildren<HighlightEffect>(true);
#endif

            if (placementTrigger == null)
                placementTrigger = GetComponentInChildren<Collider>(true);

            SetHighlight(false);
            SetGhostPreview(false);
        }

        private void OnValidate()
        {
            if (placementTrigger == null)
                placementTrigger = GetComponentInChildren<Collider>(true);
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Enables or disables the target's highlight effect.
        /// </summary>
        public void SetHighlight(bool enable)
        {
            if (IsOccupied)
            {
                enable = false;
            }

            bool visualsEnabled = !suppressHighlightVisuals;
#if HIGHLIGHT_PLUS
            if (highlightEffect == null)
                highlightEffect = GetComponentInChildren<HighlightEffect>(true);

            if (highlightEffect != null)
            {
                highlightEffect.highlighted = enable && visualsEnabled;
            }
#endif

            SetGhostPreview(enable && visualsEnabled);
        }

        /// <summary>
        /// Enables or disables ghost/hologram placement preview.
        /// </summary>
        public void SetGhostPreview(bool enable)
        {
            bool visualsEnabled = !suppressHighlightVisuals;

            if (ghostPreviewObject != null)
            {
                ghostPreviewObject.SetActive(enable && visualsEnabled);
            }
        }

        /// <summary>
        /// Checks whether the given world position is within snap range of this target.
        /// </summary>
        public bool IsInSnapRange(Vector3 position)
        {
            return Vector3.Distance(position, SnapTransform.position) <= snapRadius;
        }

        /// <summary>
        /// Validates if the given pickable object can be placed on this target.
        /// </summary>
        public bool CanAccept(GrabPickable pickable)
        {
            if (pickable == null) return false;
            if (specificPickable != null && specificPickable != pickable) return false;
            return true;
        }

        public GrabPickable SpecificPickable
        {
            get => specificPickable;
            set => specificPickable = value;
        }

        public void ClearSpecificPickable()
        {
            specificPickable = null;
        }

        public void SetSnapRadius(float newRadius)
        {
            snapRadius = newRadius;
        }

        /// <summary>
        /// Called when a GrabPickable is successfully placed on this target.
        /// </summary>
        public void NotifyPlaced(GrabPickable placedObject)
        {
            currentlyPlacedObject = placedObject;
            SetHighlight(false);
            SetGhostPreview(false);

            OnObjectPlaced?.Invoke(placedObject);
        }

        /// <summary>
        /// Clears the currently placed object (e.g. if picked up again or reset).
        /// </summary>
        public void NotifyRemoved()
        {
            if (currentlyPlacedObject != null)
            {
                var removed = currentlyPlacedObject;
                currentlyPlacedObject = null;
                OnObjectRemoved?.Invoke(removed);
            }
        }

        #endregion

        #region Gizmos

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 center = snapPoint != null ? snapPoint.position : transform.position;
            Gizmos.DrawWireSphere(center, snapRadius);
        }

        #endregion
    }
}
