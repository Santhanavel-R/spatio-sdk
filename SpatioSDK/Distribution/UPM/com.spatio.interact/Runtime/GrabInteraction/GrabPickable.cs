using System.Collections;
using System.Collections.Generic;
#if HIGHLIGHT_PLUS
using HighlightPlus;
#endif
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.HandGrab.Visuals;
using UnityEngine;
using UnityEngine.Events;

namespace Spatio.Interact
{
    public enum PickableState
    {
        Disabled,
        ReadyToPick,
        Grabbed,
        Placed
    }

    /// <summary>
    /// Pickable object script supporting Meta Quest Interaction SDK (Grabbable / HandGrabInteractable).
    /// Manages highlights, grab lifecycle, runtime target switching, and snapping to multiple GrabPlaceTargets.
    /// </summary>
    [AddComponentMenu("Spatio/Interact/Grab Pickable")]
    [RequireComponent(typeof(Rigidbody))]
    public class GrabPickable : MonoBehaviour, IVerifiableInteractable
    {
        public enum SnapMode
        {
            [Tooltip("Snaps position and rotation exactly to the target's snap point.")]
            SnapToSnapPoint,

            [Tooltip("Places the object at the release position (clamped inside target radius), aligning rotation and snapping Y to target plane.")]
            PlaceAnywhereInTargetZone,

            [Tooltip("Leaves the object exactly where released, without snapping transform.")]
            KeepReleaseTransform
        }

        public enum GrabType
        {
            [Tooltip("Free-hand grab without a fixed hand pose.")]
            NormalGrab,

            [Tooltip("Uses a HandGrabPose on the pickable to position and pose the hand on grab.")]
            GrabPose
        }

        public enum GrabHandedness
        {
            Left,
            Right
        }

        public enum HighlightLifecycleMode
        {
            [Tooltip("Keeps target hidden until the pickable is grabbed, then hides pickable highlight and shows target.")]
            ShowTargetOnGrab,

            [Tooltip("Shows both pickable and target highlights on StartInteraction until the pickable reaches the target.")]
            AlwaysShowTarget
        }

        #region Inspector Fields

        [Header("State")]
        [SerializeField] private PickableState currentState = PickableState.Disabled;

        [Header("Target Destination")]
        [Tooltip("Active placement target destination. Can be changed dynamically at runtime.")]
        [SerializeField] private GrabPlaceTarget currentTarget;

        [Header("Multiple Placement Targets")]
        [Tooltip("Optional list of valid targets where this object can be placed. If populated, the object can be placed in any unoccupied target from this list.")]
        [SerializeField] private List<GrabPlaceTarget> candidateTargets = new List<GrabPlaceTarget>();

        [Tooltip("Snap mode when placed on a target.")]
        [SerializeField] private SnapMode snapMode = SnapMode.SnapToSnapPoint;

        [Tooltip("Selects between normal free-hand grab and a posed HandGrabPose grab.")]
        [SerializeField] private GrabType grabType = GrabType.NormalGrab;

        [Tooltip("Database of hand pose prefabs selectable when GrabType is GrabPose.")]
        [SerializeField] private SpatioHandPoseDatabase handPoseDatabase;

        [Tooltip("Selected pose index in HandPoseDatabase.")]
        [SerializeField] private int selectedPoseIndex = -1;

        [Tooltip("Which hand (Left or Right) the pose applies to.")]
        [SerializeField] private GrabHandedness handSide = GrabHandedness.Right;

        [Tooltip("Parent transform where selected pose prefabs are spawned (defaults to 'Grab Pos' child).")]
        [SerializeField] private Transform grabPoseContainer;

        [Tooltip("Currently spawned hand pose prefab instance inside Grab Pos.")]
        [SerializeField] private GameObject spawnedPoseInstance;

        [Tooltip("Universal hand pose type (Universal Grab or Universal Rotate).")]
        [SerializeField] private UniversalPoseType poseType = UniversalPoseType.UniversalGrab;

        [Tooltip("Automatically adapts finger curl to small, medium, or large object bounds.")]
        [SerializeField] private bool objectAdaptation = true;

        [Tooltip("True when the developer has manually customized joint settings so automatic presets do not overwrite them.")]
        [SerializeField] private bool isCustomPoseOverride = false;

        [Tooltip("Controls when the target object and highlight become visible.")]
        [SerializeField] private HighlightLifecycleMode highlightLifecycle = HighlightLifecycleMode.ShowTargetOnGrab;

        [Tooltip("HandGrabPose reference used when GrabType is set to GrabPose.")]
        [SerializeField] private HandGrabPose grabPose;

        [Header("Target Object Activation")]
        [Tooltip("Optional explicit target GameObject to turn on/off. If left empty, currentTarget.gameObject is used automatically.")]
        [SerializeField] private GameObject targetObject;

        [Tooltip("If true, automatically turns ON the target GameObject when ActivatePick() is called, and turns it OFF when snap is complete.")]
        [SerializeField] private bool autoToggleTargetObject = true;

        [Tooltip("If true, automatically turns OFF the target GameObject on Start if autoEnableOnStart is false.")]
        [SerializeField] private bool turnOffTargetOnStart = true;

        [Header("Highlight Reference")]
        [Tooltip("If true, suppresses highlight visuals (e.g. during evaluation mode).")]
        [SerializeField] private bool suppressHighlightVisuals = false;
#if HIGHLIGHT_PLUS
        [Tooltip("HighlightEffect component for this pickable object.")]
        [SerializeField] private HighlightEffect highlightEffect;
#endif

        [Header("Meta Interaction References")]
        [Tooltip("Grabbable component from Meta Interaction SDK.")]
        [SerializeField] private Grabbable grabbable;

        [Tooltip("HandGrabInteractable components from Meta Interaction SDK.")]
        [SerializeField] private List<HandGrabInteractable> handGrabInteractables = new List<HandGrabInteractable>();

        [Tooltip("GrabInteractable components (Controller grab).")]
        [SerializeField] private List<GrabInteractable> grabInteractables = new List<GrabInteractable>();

        [Tooltip("Any other Meta interaction scripts to enable/disable during pick lifecycle.")]
        [SerializeField] private List<MonoBehaviour> extraMetaScripts = new List<MonoBehaviour>();

        [Header("Placement & Snapping")]
        [Tooltip("Maximum distance to target snapPoint to trigger placement when released.")]
        [SerializeField] private float snapDistance = 0.3f;

        [Tooltip("If true, smoothly animates the object to the target snap point.")]
        [SerializeField] private bool smoothSnap = false;

        [Tooltip("Snap animation duration in seconds.")]
        [SerializeField] private float snapDuration = 0f;

        [Tooltip("Automatically activate pickability on Start.")]
        [SerializeField] private bool autoEnableOnStart = false;

        [Header("Physics Settings")]
        [Tooltip("If true, the object will use gravity and physics when active or dropped. If false, it remains kinematic.")]
        [SerializeField] private bool usePhysics = false;

        [Header("Evaluation Verification")]
        [Tooltip("If true, verifies whether the placement is correct for the active task step in Evaluation mode. If false (default), failure checks and strikes are completely disabled for this pickable object.")]
        [SerializeField] private bool needVerification = false;

        [Header("Events")]
        public UnityEvent OnPickActivated;
        public UnityEvent OnGrabbed;
        public UnityEvent OnDropped;
        public UnityEvent<GrabPlaceTarget> OnPlaced;

        #endregion

        #region Evaluation Verification Properties

        public bool NeedVerification
        {
            get => needVerification;
            set => needVerification = value;
        }

        public void SetVerification(bool value)
        {
            needVerification = value;
        }

        public void EnableVerification()
        {
            needVerification = true;
        }

        public void DisableVerification()
        {
            needVerification = false;
        }

        private bool isEvaluationActivated = false;

        public bool IsEvaluationActivated
        {
            get => isEvaluationActivated;
            set => isEvaluationActivated = value;
        }

        public void ActivateForEvaluation()
        {
            isEvaluationActivated = true;
            ActivatePick();
        }

        #endregion

        #region Private Fields

        private Rigidbody rb;
        private Collider[] colliders;
        private bool isCurrentlyGrabbed = false;
        private Coroutine snapCoroutine = null;
        private Coroutine restoreCoroutine = null;
        private GrabPlaceTarget lastHighlightedCandidateTarget = null;

        // Pre-grab state restoration for evaluation mode
        private Vector3 preGrabPosition;
        private Quaternion preGrabRotation;
        private Transform preGrabParent;
        private bool hasRecordedPreGrabState = false;

        #endregion

        #region Properties

        public GrabType CurrentGrabType => grabType;
        public SpatioHandPoseDatabase HandPoseDatabase { get => handPoseDatabase; set => handPoseDatabase = value; }
        public int SelectedPoseIndex { get => selectedPoseIndex; set => selectedPoseIndex = value; }
        public Transform GrabPoseContainer => GetOrCreateGrabPoseContainer();
        public GameObject SpawnedPoseInstance { get => spawnedPoseInstance; set => spawnedPoseInstance = value; }
        public UniversalPoseType PoseType => poseType;
        public GrabHandedness HandSide => handSide;
        public bool ObjectAdaptation => objectAdaptation;
        public bool IsCustomPoseOverride { get => isCustomPoseOverride; set => isCustomPoseOverride = value; }
        public HandGrabPose GrabPose => grabPose;
        public PickableState CurrentState => currentState;
        public GrabPlaceTarget CurrentTarget => currentTarget;
        public List<GrabPlaceTarget> CandidateTargets => candidateTargets;
        public SnapMode PlacementSnapMode { get => snapMode; set => snapMode = value; }
        public float SnapDistance { get => snapDistance; set => snapDistance = value; }
        public bool SmoothSnap { get => smoothSnap; set => smoothSnap = value; }
        public float SnapDuration { get => snapDuration; set => snapDuration = value; }
        public bool UsePhysics { get => usePhysics; set => usePhysics = value; }
        public bool IsGrabbed => isCurrentlyGrabbed;
        public bool IsPlaced => currentState == PickableState.Placed;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>(true);

            preGrabPosition = transform.position;
            preGrabRotation = transform.rotation;
            preGrabParent = transform.parent;

            AutoDetectComponents();
        }

        private void Start()
        {
            if (autoEnableOnStart)
            {
                StartInteraction();
            }
            else if (currentState == PickableState.Disabled)
            {
                SetMetaScriptsEnabled(false);
                SetCollidersEnabled(false);
                SetHighlight(false);

                if (turnOffTargetOnStart)
                {
                    SetTargetObjectActive(false);
                }
            }
        }

        private void OnEnable()
        {
            SubscribeGrabEvents();
        }

        private void OnDisable()
        {
            UnsubscribeGrabEvents();
        }

        private void Update()
        {
            // Polling fallback check for Meta Grabbable selection state
            if (currentState == PickableState.ReadyToPick || currentState == PickableState.Grabbed)
            {
                CheckGrabStateFallback();
            }

            // Real-time target highlight updates while grabbed
            if (currentState == PickableState.Grabbed && candidateTargets != null && candidateTargets.Count > 0)
            {
                UpdateRealtimeCandidateHighlights();
            }
        }

        private void UpdateRealtimeCandidateHighlights()
        {
            GrabPlaceTarget nearest = GetNearestValidTarget();
            if (nearest != null)
            {
                currentTarget = nearest;
            }

            if (nearest == lastHighlightedCandidateTarget) return;
            lastHighlightedCandidateTarget = nearest;

            for (int i = 0; i < candidateTargets.Count; i++)
            {
                var t = candidateTargets[i];
                if (t == null) continue;

                bool shouldHighlight = (!t.IsOccupied || t.PlacedObject == this) && t.CanAccept(this);
                t.SetHighlight(shouldHighlight);
            }
        }

        #endregion

        #region Setup & Auto-Detection

        private void AutoDetectComponents()
        {
#if HIGHLIGHT_PLUS
            if (highlightEffect == null)
                highlightEffect = GetComponentInChildren<HighlightEffect>(true);
#endif

            if (grabbable == null)
                grabbable = GetComponent<Grabbable>();

            if (handGrabInteractables == null || handGrabInteractables.Count == 0)
            {
                handGrabInteractables = new List<HandGrabInteractable>(GetComponentsInChildren<HandGrabInteractable>(true));
            }

            if (grabInteractables == null || grabInteractables.Count == 0)
            {
                grabInteractables = new List<GrabInteractable>(GetComponentsInChildren<GrabInteractable>(true));
            }

            if (grabPose == null)
            {
                grabPose = GetComponentInChildren<HandGrabPose>(true);
            }

            ApplyGrabPose();
        }

        public Transform GetOrCreateGrabPoseContainer()
        {
            if (grabPoseContainer == null)
            {
                Transform existing = transform.Find("Grab Pos") ?? transform.Find("HandGrabPose");
                if (existing != null)
                {
                    grabPoseContainer = existing;
                }
                else
                {
                    GameObject containerGo = new GameObject("Grab Pos");
                    containerGo.transform.SetParent(transform, false);
                    grabPoseContainer = containerGo.transform;
                }
            }
            return grabPoseContainer;
        }

        /// <summary>
        /// Connects the given HandGrabPose (or spawnedPoseInstance's HandGrabPose) to this pickable's
        /// Transform (RelativeTo) and all HandGrabInteractables.
        /// </summary>
        public void ConnectPoseToMetaScripts(HandGrabPose pose)
        {
            if (handGrabInteractables == null || handGrabInteractables.Count == 0)
            {
                handGrabInteractables = new List<HandGrabInteractable>(GetComponentsInChildren<HandGrabInteractable>(true));
            }

            grabPose = pose;
            if (grabPose == null) return;

            grabPose.gameObject.SetActive(true);
            grabPose.enabled = true;
            grabPose.InjectRelativeTo(transform);

            var targetHandedness = handSide == GrabHandedness.Left
                ? Oculus.Interaction.Input.Handedness.Left
                : Oculus.Interaction.Input.Handedness.Right;

            if (grabPose.HandPose != null)
            {
                grabPose.HandPose.Handedness = targetHandedness;
            }

            if (handGrabInteractables != null)
            {
                for (int i = 0; i < handGrabInteractables.Count; i++)
                {
                    var hg = handGrabInteractables[i];
                    if (hg == null) continue;

                    if (hg.HandGrabPoses == null)
                    {
                        hg.InjectOptionalHandGrabPoses(new List<HandGrabPose> { grabPose });
                    }
                    else
                    {
                        hg.HandGrabPoses.Clear();
                        hg.HandGrabPoses.Add(grabPose);
                    }
                }
            }
        }

        public void ClearSpawnedPose()
        {
            if (spawnedPoseInstance != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(spawnedPoseInstance);
                }
                else
                {
                    DestroyImmediate(spawnedPoseInstance);
                }
                spawnedPoseInstance = null;
            }
        }

        public void RestoreDefaultPosePreset()
        {
            isCustomPoseOverride = false;
            ApplyGrabPose(true);
        }

        public void ApplyGrabPose(bool forceApplyPreset = false)
        {
            if (handGrabInteractables == null || handGrabInteractables.Count == 0)
            {
                handGrabInteractables = new List<HandGrabInteractable>(GetComponentsInChildren<HandGrabInteractable>(true));
            }
            if (handGrabInteractables == null) return;

            if (grabType == GrabType.NormalGrab)
            {
                if (grabPose != null)
                {
                    grabPose.enabled = false;
                }

                for (int i = 0; i < handGrabInteractables.Count; i++)
                {
                    var hg = handGrabInteractables[i];
                    if (hg != null && hg.HandGrabPoses != null)
                    {
                        hg.HandGrabPoses.Clear();
                    }
                }
                return;
            }

            if (grabPose == null && spawnedPoseInstance != null)
            {
                grabPose = spawnedPoseInstance.GetComponentInChildren<HandGrabPose>(true);
            }

            if (grabPose == null) return;

            ConnectPoseToMetaScripts(grabPose);
        }

        private void SubscribeGrabEvents()
        {
            if (grabbable != null)
            {
                grabbable.WhenPointerEventRaised += HandlePointerEvent;
            }
        }

        private void UnsubscribeGrabEvents()
        {
            if (grabbable != null)
            {
                grabbable.WhenPointerEventRaised -= HandlePointerEvent;
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Starts the pick-and-place interaction: enables colliders and grab scripts, turns ON pickable highlight,
        /// and keeps the target object hidden until grab begins.
        /// </summary>
        [ContextMenu("Start Interaction")]
        public void StartInteraction()
        {
            if (snapCoroutine != null)
            {
                StopCoroutine(snapCoroutine);
                snapCoroutine = null;
            }

            currentState = PickableState.ReadyToPick;
            isCurrentlyGrabbed = false;
            lastHighlightedCandidateTarget = null;

            // Enable Colliders and Meta Interaction components
            SetCollidersEnabled(true);
            SetMetaScriptsEnabled(true);

            if (rb != null)
            {
                rb.isKinematic = !usePhysics;
                rb.useGravity = usePhysics;
            }

            // Turn ON Pick object highlight
            SetHighlight(true);

            if (highlightLifecycle == HighlightLifecycleMode.AlwaysShowTarget)
            {
                SetTargetObjectActive(true);
                SetTargetHighlights(true);
            }
            else
            {
                // Keep Target highlights and Target GameObject OFF until grab begins
                SetTargetHighlights(false);
                SetTargetObjectActive(false);
            }

            OnPickActivated?.Invoke();
        }

        /// <summary>
        /// Alias for StartInteraction().
        /// </summary>
        public void ActivatePick() => StartInteraction();

        /// <summary>
        /// Dynamically changes the active target at runtime.
        /// If the object is currently held, immediately transfers highlight to the new target.
        /// </summary>
        public void SetTarget(GrabPlaceTarget newTarget)
        {
            if (currentTarget == newTarget) return;

            // Turn OFF old target highlight and object if actively picked
            if (currentTarget != null)
            {
                currentTarget.SetHighlight(false);
                if (autoToggleTargetObject && targetObject == null && (currentState == PickableState.ReadyToPick || currentState == PickableState.Grabbed))
                {
                    currentTarget.gameObject.SetActive(false);
                }
            }

            currentTarget = newTarget;

            if (currentState == PickableState.ReadyToPick || currentState == PickableState.Grabbed)
            {
                SetTargetObjectActive(true);
            }

            // If player is currently holding the object, highlight the new target
            if (currentState == PickableState.Grabbed && currentTarget != null)
            {
                currentTarget.SetHighlight(true);
            }
        }

        /// <summary>
        /// Sets a list of candidate targets for multi-target placement.
        /// </summary>
        public void SetCandidateTargets(IEnumerable<GrabPlaceTarget> targets)
        {
            candidateTargets.Clear();
            if (targets != null)
            {
                foreach (var t in targets)
                {
                    if (t != null && !candidateTargets.Contains(t))
                    {
                        candidateTargets.Add(t);
                    }
                }
            }
            if (currentTarget == null && candidateTargets.Count > 0)
            {
                currentTarget = candidateTargets[0];
            }
        }

        public void AddCandidateTarget(GrabPlaceTarget target)
        {
            if (target != null && !candidateTargets.Contains(target))
            {
                candidateTargets.Add(target);
            }
        }

        public void ClearCandidateTargets()
        {
            candidateTargets.Clear();
        }

        public GrabPlaceTarget GetNearestValidTarget()
        {
            if (candidateTargets != null && candidateTargets.Count > 0)
            {
                GrabPlaceTarget nearest = null;
                float minDist = float.MaxValue;

                for (int i = 0; i < candidateTargets.Count; i++)
                {
                    var t = candidateTargets[i];
                    if (t == null) continue;
                    if (t.IsOccupied && t.PlacedObject != this) continue;
                    if (!t.CanAccept(this)) continue;

                    float d = Vector3.Distance(transform.position, t.SnapTransform.position);
                    if (d < minDist)
                    {
                        minDist = d;
                        nearest = t;
                    }
                }

                return nearest;
            }

            return currentTarget;
        }

        /// <summary>
        /// Manually forces placement onto the specified target (or currentTarget).
        /// </summary>
        public void PlaceAt(GrabPlaceTarget target = null)
        {
            GrabPlaceTarget targetToUse = target != null ? target : currentTarget;
            if (targetToUse == null)
            {
                Debug.LogWarning("[GrabPickable] Cannot place: No GrabPlaceTarget assigned!", this);
                return;
            }

            ExecutePlacement(targetToUse);
        }

        /// <summary>
        /// Resets the pickable back to disabled/idle state.
        /// </summary>
        public void ResetPickable()
        {
            if (snapCoroutine != null)
            {
                StopCoroutine(snapCoroutine);
                snapCoroutine = null;
            }

            currentState = PickableState.Disabled;
            isCurrentlyGrabbed = false;
            lastHighlightedCandidateTarget = null;

            SetMetaScriptsEnabled(false);
            SetCollidersEnabled(false);
            SetHighlight(false);
            SetTargetHighlights(false);
            SetTargetObjectActive(false);
        }

        #endregion

        #region Meta Interaction Handling

        private void HandlePointerEvent(PointerEvent evt)
        {
            if (currentState == PickableState.Disabled || currentState == PickableState.Placed)
                return;

            switch (evt.Type)
            {
                case PointerEventType.Select:
                    HandleGrabbed();
                    break;

                case PointerEventType.Unselect:
                case PointerEventType.Cancel:
                    HandleReleased();
                    break;
            }
        }

        private void CheckGrabStateFallback()
        {
            if (grabbable == null) return;

            bool grabbed = grabbable.SelectingPointsCount > 0;

            if (grabbed && !isCurrentlyGrabbed)
            {
                HandleGrabbed();
            }
            else if (!grabbed && isCurrentlyGrabbed)
            {
                HandleReleased();
            }
        }

        private void HandleGrabbed()
        {
            if (isCurrentlyGrabbed) return;

            if (!hasRecordedPreGrabState)
            {
                preGrabPosition = transform.position;
                preGrabRotation = transform.rotation;
                preGrabParent = transform.parent;
                hasRecordedPreGrabState = true;
            }

            isCurrentlyGrabbed = true;
            currentState = PickableState.Grabbed;

            // If this object was previously occupying a target, notify the target that it was removed
            if (currentTarget != null && currentTarget.PlacedObject == this)
            {
                currentTarget.NotifyRemoved();
            }

            // Turn OFF Pick object highlight
            SetHighlight(false);

            // Turn ON Target GameObject and Target highlight(s)
            SetTargetObjectActive(true);
            SetTargetHighlights(true);

            OnGrabbed?.Invoke();
        }

        private void HandleReleased()
        {
            if (!isCurrentlyGrabbed) return;

            isCurrentlyGrabbed = false;

            GrabPlaceTarget targetToPlace = null;

            if (candidateTargets != null && candidateTargets.Count > 0)
            {
                GrabPlaceTarget nearest = GetNearestValidTarget();
                if (nearest != null && IsNearTarget(nearest))
                {
                    targetToPlace = nearest;
                }
            }
            else if (currentTarget != null && IsNearTarget(currentTarget))
            {
                targetToPlace = currentTarget;
            }

            if (targetToPlace != null)
            {
                ExecutePlacement(targetToPlace);
            }
            else
            {
                // Dropped before reaching target -> revert highlights
                currentState = PickableState.ReadyToPick;

                if (rb != null)
                {
                    rb.isKinematic = !usePhysics;
                    rb.useGravity = usePhysics;
                }

                // Turn ON Pick object highlight
                SetHighlight(true);

                lastHighlightedCandidateTarget = null;
                if (highlightLifecycle == HighlightLifecycleMode.ShowTargetOnGrab)
                {
                    // Turn OFF Target highlights and Target GameObject so it does not affect other objects
                    SetTargetHighlights(false);
                    SetTargetObjectActive(false);
                }
                else
                {
                    SetTargetObjectActive(true);
                    SetTargetHighlights(true);
                }

                OnDropped?.Invoke();
            }
        }

        private bool IsNearTarget(GrabPlaceTarget target)
        {
            if (target == null) return false;
            if (!target.CanAccept(this)) return false;
            if (target.IsOccupied && target.PlacedObject != this) return false;

            float dist = Vector3.Distance(transform.position, target.SnapTransform.position);
            float effectiveRadius = Mathf.Max(snapDistance, target.SnapRadius);

            return dist <= effectiveRadius;
        }

        #endregion

        #region Placement Execution

        private void ExecutePlacement(GrabPlaceTarget target)
        {
            currentState = PickableState.Placed;
            isCurrentlyGrabbed = false;
            currentTarget = target;

            // 1. Safely defer disabling Meta Grab Scripts by 1 frame to avoid mid-event teardown crashes
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(DisableMetaScriptsNextFrame());
            }
            else
            {
                SetMetaScriptsEnabled(false);
            }

            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            // 2. Turn OFF all highlights
            lastHighlightedCandidateTarget = null;
            SetHighlight(false);
            SetTargetHighlights(false, target);

            // 3. Snap Position & Rotation, then disable colliders and target object
            if (smoothSnap && gameObject.activeInHierarchy && snapMode == SnapMode.SnapToSnapPoint)
            {
                if (snapCoroutine != null) StopCoroutine(snapCoroutine);
                snapCoroutine = StartCoroutine(AnimateSnapToTarget(target));
            }
            else
            {
                ApplyDirectSnap(target);
                SetCollidersEnabled(false);
                SetTargetObjectActive(false, target);
            }

            // 4. Notify Target & Invoke Events
            if (target != null)
            {
                target.NotifyPlaced(this);
            }

            OnPlaced?.Invoke(target);
        }

        private void ApplyDirectSnap(GrabPlaceTarget target)
        {
            if (target == null) return;

            switch (snapMode)
            {
                case SnapMode.SnapToSnapPoint:
                    transform.position = target.SnapTransform.position;
                    transform.rotation = target.SnapTransform.rotation;
                    break;

                case SnapMode.PlaceAnywhereInTargetZone:
                    Vector3 releasePos = transform.position;
                    Vector3 targetCenter = target.SnapTransform.position;
                    Vector2 offset = new Vector2(releasePos.x - targetCenter.x, releasePos.z - targetCenter.z);
                    float dist = offset.magnitude;
                    float maxR = Mathf.Max(snapDistance, target.SnapRadius);
                    if (dist > maxR && dist > 0.0001f)
                    {
                        offset = offset.normalized * maxR;
                    }
                    transform.position = new Vector3(targetCenter.x + offset.x, targetCenter.y, targetCenter.z + offset.y);
                    transform.rotation = target.SnapTransform.rotation;
                    break;

                case SnapMode.KeepReleaseTransform:
                    break;
            }
        }

        private IEnumerator AnimateSnapToTarget(GrabPlaceTarget target)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;

            Vector3 endPos = target.SnapTransform.position;
            Quaternion endRot = target.SnapTransform.rotation;

            float elapsed = 0f;
            while (elapsed < snapDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / snapDuration);
                t = Mathf.SmoothStep(0f, 1f, t);

                transform.position = Vector3.Lerp(startPos, endPos, t);
                transform.rotation = Quaternion.Slerp(startRot, endRot, t);

                yield return null;
            }

            ApplyDirectSnap(target);
            snapCoroutine = null;

            // Snap animation complete: disable colliders and turn OFF the target GameObject
            SetCollidersEnabled(false);
            SetTargetObjectActive(false, target);
        }

        /// <summary>
        /// Controls the active state of the assigned target GameObject.
        /// </summary>
        public void SetTargetObjectActive(bool active, GrabPlaceTarget specificTarget = null)
        {
            if (!autoToggleTargetObject) return;

            if (targetObject != null)
            {
                ToggleSingleTargetObject(targetObject, active);
                return;
            }

            if (specificTarget != null)
            {
                ToggleSingleTargetObject(specificTarget.gameObject, active);
                return;
            }

            if (candidateTargets != null && candidateTargets.Count > 0)
            {
                for (int i = 0; i < candidateTargets.Count; i++)
                {
                    var t = candidateTargets[i];
                    if (t != null)
                    {
                        ToggleSingleTargetObject(t.gameObject, active);
                    }
                }
                return;
            }

            if (currentTarget != null)
            {
                ToggleSingleTargetObject(currentTarget.gameObject, active);
            }
        }

        private void ToggleSingleTargetObject(GameObject targetGo, bool active)
        {
            if (targetGo == null || targetGo == gameObject) return;
            targetGo.SetActive(active);
        }

        /// <summary>
        /// Restores the pickable back to its pre-grab position, rotation, and parent.
        /// Used by VREvaluationManager when a wrong object was placed or moved.
        /// </summary>
        public void RestorePreviousState(bool animate = true)
        {
            if (!needVerification) return;

            if (snapCoroutine != null)
            {
                StopCoroutine(snapCoroutine);
                snapCoroutine = null;
            }
            if (restoreCoroutine != null)
            {
                StopCoroutine(restoreCoroutine);
                restoreCoroutine = null;
            }

            if (currentTarget != null && currentTarget.PlacedObject == this)
            {
                currentTarget.NotifyRemoved();
            }

            if (animate && gameObject.activeInHierarchy)
            {
                restoreCoroutine = StartCoroutine(AnimateRestoration());
            }
            else
            {
                ApplyRestorationImmediate();
            }
        }

        private IEnumerator AnimateRestoration(float duration = 0.5f)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;
            float elapsed = 0f;

            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                transform.position = Vector3.Lerp(startPos, preGrabPosition, t);
                transform.rotation = Quaternion.Slerp(startRot, preGrabRotation, t);
                yield return null;
            }

            ApplyRestorationImmediate();
            restoreCoroutine = null;
        }

        private void ApplyRestorationImmediate()
        {
            transform.position = preGrabPosition;
            transform.rotation = preGrabRotation;

            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = !usePhysics;
                rb.useGravity = usePhysics;
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
            }

            currentState = PickableState.ReadyToPick;
            isCurrentlyGrabbed = false;
            hasRecordedPreGrabState = false;

            SetMetaScriptsEnabled(true);
            SetHighlight(true);
        }

        #endregion

        #region Helper Methods

        private IEnumerator DisableMetaScriptsNextFrame()
        {
            yield return null;
            if (currentState == PickableState.Placed)
            {
                SetMetaScriptsEnabled(false);
            }
        }

        private void SetMetaScriptsEnabled(bool enable)
        {
            if (grabbable != null)
                grabbable.enabled = enable;

            if (handGrabInteractables != null)
            {
                foreach (var hg in handGrabInteractables)
                {
                    if (hg != null) hg.enabled = enable;
                }
            }

            if (grabInteractables != null)
            {
                foreach (var g in grabInteractables)
                {
                    if (g != null) g.enabled = enable;
                }
            }

            if (extraMetaScripts != null)
            {
                foreach (var script in extraMetaScripts)
                {
                    if (script != null) script.enabled = enable;
                }
            }
        }

        private void SetCollidersEnabled(bool enable)
        {
            if (colliders == null || colliders.Length == 0)
            {
                colliders = GetComponentsInChildren<Collider>(true);
            }

            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = enable;
                }
            }
        }

        private void SetTargetHighlights(bool enable, GrabPlaceTarget fallbackTarget = null)
        {
            if (candidateTargets != null && candidateTargets.Count > 0)
            {
                for (int i = 0; i < candidateTargets.Count; i++)
                {
                    var t = candidateTargets[i];
                    if (t == null) continue;

                    bool shouldHighlight = enable && (!t.IsOccupied || t.PlacedObject == this) && t.CanAccept(this);
                    t.SetHighlight(shouldHighlight);
                }
            }
            else
            {
                GrabPlaceTarget targetToUse = fallbackTarget != null ? fallbackTarget : currentTarget;
                if (targetToUse != null)
                {
                    targetToUse.SetHighlight(enable);
                }
            }
        }

        public void SetHighlight(bool enable)
        {
            bool visualsEnabled = !suppressHighlightVisuals;
#if HIGHLIGHT_PLUS
            if (highlightEffect == null)
                highlightEffect = GetComponentInChildren<HighlightEffect>(true);

            if (highlightEffect != null)
            {
                highlightEffect.highlighted = enable && visualsEnabled;
            }
#endif
        }

        #endregion
    }
}
