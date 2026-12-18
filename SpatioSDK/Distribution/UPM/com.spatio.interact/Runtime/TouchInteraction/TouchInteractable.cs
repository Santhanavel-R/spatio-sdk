using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.Grab;
using Oculus.Interaction.Input;
#if HIGHLIGHT_PLUS
using HighlightPlus;
#endif

namespace Spatio.Interact
{
    public enum GrabInteractionMode
    {
        [Tooltip("Trigger by physical touch, close-range hover, or pointer select.")]
        Touch,

        [Tooltip("Pinch the object with index finger and thumb to trigger.")]
        Pinch,

        [Tooltip("Grab the object with palm/fist to trigger.")]
        Grab,

        [Tooltip("Triggers with either pinch or palm grab.")]
        PinchOrGrab
    }

    /// <summary>
    /// Checks for a Touch (proximity touch / physical touch / close hover), Pinch, or Grab interaction using Meta Quest Interaction SDK,
    /// turns off highlight, disables the interactable to prevent object movement, and invokes an event.
    /// Supports repeating the check multiple times via StartGrabInteraction().
    /// </summary>
    [AddComponentMenu("VR Interaction/VR Grab Interactable")]
    public class TouchInteractable : MonoBehaviour
    {
        [Header("Interaction Mode")]
        [Tooltip("Touch = Physical touch or close pointer hover.\nPinch = Pinch with index and thumb.\nGrab = Palm / fist grab.\nPinchOrGrab = Either pinch or grab.")]
        [SerializeField] private GrabInteractionMode interactionMode = GrabInteractionMode.Grab;

        [Header("Touch Settings")]
        [Tooltip("Distance in meters from the hand, finger, or controller to the collider surface to register a touch.")]
        [SerializeField] private float touchRadius = 0.15f;

        [Tooltip("Maximum player head distance (from Camera.main to interactable) allowed for a pointer hover or close touch to complete the step.")]
        [SerializeField] private float maxPlayerDistanceForHover = 1.35f;

        [Tooltip("Hand proximity distance threshold when pointer hover occurs while standing near the object.")]
        [SerializeField] private float closeHoverHandDistance = 0.35f;

        [Header("References")]
        [Tooltip("The Grabbable component from Meta Interaction SDK. If null, attempts to find it on this GameObject.")]
        [SerializeField] private Grabbable grabbable;

        [Tooltip("The HandGrabInteractable component from Meta Interaction SDK. If null, attempts to find it on this GameObject or children.")]
        [SerializeField] private HandGrabInteractable handGrab;

        [Tooltip("If true, suppresses highlight visuals (e.g. during evaluation mode).")]
        [SerializeField] private bool suppressHighlightVisuals = false;
#if HIGHLIGHT_PLUS
        [Tooltip("HighlightEffect component for this object. If null, attempts to find it on this GameObject.")]
        [SerializeField] private HighlightEffect highlightEffect;
#endif

        [Header("Settings")]
        [Tooltip("Automatically activate grab checking on Start.")]
        [SerializeField] private bool autoEnableOnStart = false;

        [Header("Events")]
        public UnityEvent OnGrabbed;

        public GrabInteractionMode Mode
        {
            get => interactionMode;
            set
            {
                interactionMode = value;
                ApplyInteractionMode();
            }
        }

        public float TouchRadius
        {
            get => touchRadius;
            set => touchRadius = value;
        }

        public float MaxPlayerDistanceForHover
        {
            get => maxPlayerDistanceForHover;
            set => maxPlayerDistanceForHover = value;
        }

        private bool interactionLocked = true;
        private bool _isInitialized = false;

        private Collider[] _interactableColliders;
        private readonly List<IHand> _activeHands = new List<IHand>();
        private readonly List<Transform> _handTransforms = new List<Transform>();
        private readonly List<Vector3> _tempPositions = new List<Vector3>();

        private void Awake()
        {
            EnsureInitialized();
            if (autoEnableOnStart)
            {
                StartGrabInteraction();
            }
            else
            {
                Lock();
            }
        }

        private void OnEnable()
        {
            if (grabbable != null)
            {
                grabbable.WhenPointerEventRaised += HandlePointerEvent;
            }
        }

        private void OnDisable()
        {
            if (grabbable != null)
            {
                grabbable.WhenPointerEventRaised -= HandlePointerEvent;
            }
        }

        private void Update()
        {
            if (interactionLocked || interactionMode != GrabInteractionMode.Touch) return;

            // Player must be within arm's reach of the interactable
            if (Camera.main != null)
            {
                float headDist = Vector3.Distance(Camera.main.transform.position, transform.position);
                if (headDist > maxPlayerDistanceForHover) return;
            }

            // Ensure hand sources are populated
            if (_handTransforms.Count == 0 && _activeHands.Count == 0)
            {
                CollectHandSources();
            }

            _tempPositions.Clear();
            GetCurrentHandPositions(_tempPositions);

            if (_interactableColliders == null || _interactableColliders.Length == 0)
            {
                _interactableColliders = GetComponentsInChildren<Collider>(true);
            }

            for (int i = 0; i < _tempPositions.Count; i++)
            {
                if (IsPointTouching(_tempPositions[i]))
                {
                    TriggerGrabbed();
                    return;
                }
            }
        }

        private void EnsureInitialized()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            if (grabbable == null)
            {
                grabbable = GetComponent<Grabbable>();
            }

            if (grabbable != null)
            {
                grabbable.MaxGrabPoints = 1;
            }

            if (handGrab == null)
            {
                handGrab = GetComponentInChildren<HandGrabInteractable>(true);
            }

#if HIGHLIGHT_PLUS
            if (highlightEffect == null)
            {
                highlightEffect = GetComponent<HighlightEffect>();
            }
#endif

            // Setup colliders, expand flat 0-thickness colliders, and attach physics proxies
            _interactableColliders = GetComponentsInChildren<Collider>(true);
            foreach (var col in _interactableColliders)
            {
                if (col is BoxCollider box)
                {
                    Vector3 size = box.size;
                    bool modified = false;
                    if (size.x <= 0.001f) { size.x = 0.05f; modified = true; }
                    if (size.y <= 0.001f) { size.y = 0.05f; modified = true; }
                    if (size.z <= 0.001f) { size.z = 0.05f; modified = true; }
                    if (modified) box.size = size;
                }

                if (col.gameObject != gameObject && col.GetComponent<VRTouchProxy>() == null)
                {
                    var proxy = col.gameObject.AddComponent<VRTouchProxy>();
                    proxy.parentInteractable = this;
                }
            }

            ApplyInteractionMode();
            CollectHandSources();
        }

        private void CollectHandSources()
        {
            _handTransforms.Clear();
            _activeHands.Clear();

            // 1. Tracked hands (IHand)
            var monoBehaviours = FindObjectsByType<MonoBehaviour>();
            foreach (var mb in monoBehaviours)
            {
                if (mb is IHand hand)
                {
                    _activeHands.Add(hand);
                }
            }

            // 2. Search player rig for hand / controller anchors and interactors
            if (Camera.main != null)
            {
                Transform root = Camera.main.transform.root;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    string n = child.name.ToLower();
                    if (n.Contains("handanchor") || n.Contains("controlleranchor") || n.Contains("handgrabinteractor") || n.Contains("touchcontroller"))
                    {
                        _handTransforms.Add(child);
                    }
                }
            }
        }

        private void GetCurrentHandPositions(List<Vector3> positions)
        {
            // From IHand joint poses
            for (int i = 0; i < _activeHands.Count; i++)
            {
                var hand = _activeHands[i];
                if (hand != null && hand.IsConnected)
                {
                    if (hand.GetJointPose(HandJointId.HandIndexTip, out Pose indexPose))
                        positions.Add(indexPose.position);
                    if (hand.GetJointPose(HandJointId.HandThumbTip, out Pose thumbPose))
                        positions.Add(thumbPose.position);
                    if (hand.GetJointPose(HandJointId.HandWristRoot, out Pose wristPose))
                        positions.Add(wristPose.position);
                }
            }

            // From cached transforms
            for (int i = 0; i < _handTransforms.Count; i++)
            {
                var t = _handTransforms[i];
                if (t != null && t.gameObject.activeInHierarchy)
                {
                    positions.Add(t.position);
                }
            }
        }

        private bool IsPointTouching(Vector3 point)
        {
            if (_interactableColliders != null && _interactableColliders.Length > 0)
            {
                for (int i = 0; i < _interactableColliders.Length; i++)
                {
                    Collider col = _interactableColliders[i];
                    if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;

                    if (col.bounds.Contains(point)) return true;

                    Vector3 closest = col.ClosestPoint(point);
                    if (Vector3.Distance(closest, point) <= touchRadius)
                    {
                        return true;
                    }
                }
                return false;
            }

            return Vector3.Distance(transform.position, point) <= touchRadius;
        }

        private float GetMinHandDistanceToInteractable()
        {
            _tempPositions.Clear();
            GetCurrentHandPositions(_tempPositions);

            if (_tempPositions.Count == 0) return float.MaxValue;

            float minDist = float.MaxValue;
            for (int i = 0; i < _tempPositions.Count; i++)
            {
                Vector3 point = _tempPositions[i];
                if (_interactableColliders != null && _interactableColliders.Length > 0)
                {
                    for (int c = 0; c < _interactableColliders.Length; c++)
                    {
                        Collider col = _interactableColliders[c];
                        if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
                        if (col.bounds.Contains(point)) return 0f;
                        float d = Vector3.Distance(col.ClosestPoint(point), point);
                        if (d < minDist) minDist = d;
                    }
                }
                else
                {
                    float d = Vector3.Distance(transform.position, point);
                    if (d < minDist) minDist = d;
                }
            }
            return minDist;
        }

        private void ApplyInteractionMode()
        {
            if (handGrab != null)
            {
                switch (interactionMode)
                {
                    case GrabInteractionMode.Pinch:
                        handGrab.InjectSupportedGrabTypes(GrabTypeFlags.Pinch);
                        break;
                    case GrabInteractionMode.Grab:
                        handGrab.InjectSupportedGrabTypes(GrabTypeFlags.Palm);
                        break;
                    case GrabInteractionMode.Touch:
                    case GrabInteractionMode.PinchOrGrab:
                    default:
                        handGrab.InjectSupportedGrabTypes(GrabTypeFlags.All);
                        break;
                }
            }
        }

        private void HandlePointerEvent(PointerEvent evt)
        {
            if (interactionLocked) return;

            // Intentional Select action (trigger button click, pinch gesture, or poke select)
            if (evt.Type == PointerEventType.Select)
            {
                TriggerGrabbed();
                return;
            }

            // Close-range hover in Touch mode
            if (evt.Type == PointerEventType.Hover && interactionMode == GrabInteractionMode.Touch)
            {
                if (Camera.main != null)
                {
                    float headDist = Vector3.Distance(Camera.main.transform.position, transform.position);

                    // If player is far away across the room/yard, ignore distant raycast hover!
                    if (headDist > maxPlayerDistanceForHover) return;

                    // If player is standing close (< 1.35m), check if hand is near the object or player is right in front (< 0.85m)
                    float minHandDist = GetMinHandDistanceToInteractable();
                    if (minHandDist <= closeHoverHandDistance || headDist <= 0.85f)
                    {
                        TriggerGrabbed();
                    }
                }
                else
                {
                    TriggerGrabbed();
                }
            }
        }

        /// <summary>
        /// Called when a physics collider enters a trigger or collision on this object or any child proxy.
        /// </summary>
        public void HandlePhysicalTouch(Collider other)
        {
            if (interactionLocked || interactionMode != GrabInteractionMode.Touch) return;

            if (IsHandOrControllerCollider(other))
            {
                TriggerGrabbed();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            HandlePhysicalTouch(other);
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandlePhysicalTouch(collision.collider);
        }

        private bool IsHandOrControllerCollider(Collider other)
        {
            if (other == null) return false;
            if (other.GetComponentInParent<HandGrabInteractor>() != null ||
                other.GetComponentInParent<IHand>() != null)
            {
                return true;
            }

            string name = other.name.ToLower();
            return name.Contains("hand") || name.Contains("finger") || name.Contains("palm") || name.Contains("controller");
        }

        /// <summary>
        /// Activates the grab interaction check, enabling Meta grab scripts and turning ON the highlight.
        /// </summary>
        [ContextMenu("Start Grab Interaction")]
        public void StartGrabInteraction()
        {
            EnsureInitialized();
            interactionLocked = false;

            ApplyInteractionMode();

            if (grabbable != null) grabbable.enabled = true;
            if (handGrab != null) handGrab.enabled = true;

            UpdateHighlight();
        }

        /// <summary>
        /// Locks/Disables the grab interaction and turns off the highlight.
        /// </summary>
        [ContextMenu("Lock")]
        public void Lock()
        {
            EnsureInitialized();
            interactionLocked = true;

            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(SafeDisableRoutine());
            }
            else
            {
                if (grabbable != null) grabbable.enabled = false;
                if (handGrab != null) handGrab.enabled = false;
            }

            UpdateHighlight();
        }

        private System.Collections.IEnumerator SafeDisableRoutine()
        {
            yield return new WaitForEndOfFrame();
            if (interactionLocked)
            {
                if (grabbable != null) grabbable.enabled = false;
                if (handGrab != null) handGrab.enabled = false;
            }
        }

        private void TriggerGrabbed()
        {
            Debug.Log($"[TouchInteractable] {gameObject.name}: Completed ({interactionMode} mode)");

            // Lock/disable grab interaction so the object doesn't move and cannot be grabbed again
            Lock();

            // Invoke event
            OnGrabbed?.Invoke();
        }

        private void UpdateHighlight()
        {
            bool visualsEnabled = !suppressHighlightVisuals;
#if HIGHLIGHT_PLUS
            if (highlightEffect != null)
            {
                highlightEffect.SetHighlighted(visualsEnabled && !interactionLocked);
            }
#endif
        }
    }

    /// <summary>
    /// Helper component attached to child colliders to forward physics collisions/triggers to the parent TouchInteractable.
    /// </summary>
    public class VRTouchProxy : MonoBehaviour
    {
        public TouchInteractable parentInteractable;

        private void OnTriggerEnter(Collider other)
        {
            if (parentInteractable != null) parentInteractable.HandlePhysicalTouch(other);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (parentInteractable != null) parentInteractable.HandlePhysicalTouch(collision.collider);
        }
    }
}
