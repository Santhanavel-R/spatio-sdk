using System.Collections.Generic;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;
using UnityEngine;
using UnityEngine.Events;
#if HIGHLIGHT_PLUS
using HighlightPlus;
#endif

namespace Spatio.Interact
{
    public enum LeverState
    {
        Closed,
        Moving,
        Opened
    }

    public enum RotationBehaviorMode
    {
        [Tooltip("Command-driven Open and Close between two defined angles (levers, doors, gates, lids).")]
        StateBased = 0,

        [Tooltip("Command-driven multi-turn rotation within configured constraints (valves, knobs, wheels, caps).")]
        Continuous = 1
    }

    /// <summary>
    /// Command-driven rotation interactable sharing RotateInteractionDriver for both
    /// State-Based (Open/Close) and Continuous (multi-turn) interactions.
    /// </summary>
    [AddComponentMenu("Spatio/Interact/Rotate Interactable")]
    public class RotateInteractable : MonoBehaviour
    {
        private enum ActiveOperation
        {
            None,
            Open,
            Close
        }

        [Header("General")]
        [SerializeField] private RotationBehaviorMode behaviorMode = RotationBehaviorMode.StateBased;
        [SerializeField] private bool showUI = true;
        [SerializeField] private string uiText = "Lever";
        [SerializeField] [Min(0.1f)] private float uiFontSize = 2f;
        [SerializeField] private GrabPickable.HighlightLifecycleMode highlightLifecycle = GrabPickable.HighlightLifecycleMode.ShowTargetOnGrab;

        [Header("State-Based Settings")]
        [SerializeField] private bool startsOpened = false;
        [SerializeField] private float closedAngle = 0f;
        [SerializeField] private float openedAngle = 90f;
        [SerializeField] [Range(0.5f, 10f)] private float tolerance = 2f;

        [Header("Continuous Settings")]
        [SerializeField] private RotateInteractionDriver.RotationDirection rotationDirection = RotateInteractionDriver.RotationDirection.Clockwise;
        [SerializeField] [Min(0.1f)] private float rotationCount = 3f;

        [Header("Visual Feedback")]
        [SerializeField] private GameObject openGuideObject;
        [SerializeField] private GameObject closeGuideObject;
        [SerializeField] private GameObject directionArrow;
        [SerializeField] private Animator guideAnimator;
        [SerializeField] private string openAnimName = "Arrow Open";
        [SerializeField] private string closeAnimName = "Arrow Close";
        [SerializeField] private bool useArrowAnimation = true;
        [SerializeField] private RotateInteractionUI interactionUI;

        [Header("References")]
        [SerializeField] private RotateInteractionDriver rotation;
        [SerializeField] private Grabbable grabbable;
        [SerializeField] private HandGrabInteractable handGrab;
        [SerializeField] private Collider[] interactionColliders;
#if HIGHLIGHT_PLUS
        [SerializeField] private HighlightEffect highlightEffect;
#endif

        [Header("Events")]
        public UnityEvent OnOpened;
        public UnityEvent OnClosed;
        public UnityEvent<float> OnRotationProgressChanged;
        public UnityEvent OnTargetReached;
        public UnityEvent OnInteractionStarted;
        public UnityEvent OnInteractionReleased;
        public UnityEvent OnInteractionCancelled;

        /// <summary>True when an Open or Close operation is currently active and the user can grab/rotate the object.</summary>
        public bool IsInteractable => !interactionLocked;

        /// <summary>True while the interactable is actively being grabbed or in motion between states.</summary>
        public bool IsMoving => isGrabbed || CurrentState == LeverState.Moving;

        /// <summary>
        /// State-Based: true when at Opened state.
        /// Continuous: true when the most recently completed operation was Open.
        /// </summary>
        public bool IsOpen { get; private set; }

        /// <summary>Current normalized progress (0 to 1) of the active or most recent operation.</summary>
        public float RotationProgress { get; private set; }

        /// <summary>Current net completed rotation turns in the active direction.</summary>
        public float CurrentRotationCount { get; private set; }

        /// <summary>Configured number of turns required for Continuous Open and Close.</summary>
        public float RequiredRotationCount => rotationCount;

        public RotationBehaviorMode BehaviorMode => behaviorMode;
        public LeverState CurrentState { get; private set; }
        public float CurrentAngle => rotation != null ? rotation.CurrentAngle : 0f;
        public float CumulativeAngle => rotation != null ? rotation.CumulativeAngle : 0f;
        public float RequiredAngle => Mathf.Max(0.1f, rotationCount) * 360f;
        public float EffectiveTolerance => Mathf.Max(tolerance, 0.5f);

        private bool interactionLocked = true;
        private bool isGrabbed;
        private LeverState lastLatchedState;
        private ActiveOperation activeOperation = ActiveOperation.None;
        private float operationAnchorCumulative;
        private float lastReportedProgress = -1f;
        private bool isInitialized;
        private Quaternion initialLocalRotation;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnValidate()
        {
            ApplyShowUIInEditor();
        }

        private RotateInteractionUI FindInteractionUI()
        {
            var ui = GetComponentInChildren<RotateInteractionUI>(true);
            if (ui == null && transform.parent != null)
            {
                ui = transform.parent.GetComponentInChildren<RotateInteractionUI>(true);
            }
            return ui;
        }

        public void ApplyShowUIInEditor()
        {
            if (interactionUI == null) interactionUI = FindInteractionUI();
            if (interactionUI != null)
            {
                interactionUI.SetLabelAndSize(uiText, uiFontSize);
                interactionUI.gameObject.SetActive(showUI);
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

        private void EnsureInitialized()
        {
            if (isInitialized) return;
            isInitialized = true;

            if (rotation == null) rotation = GetComponent<RotateInteractionDriver>();
            if (grabbable == null) grabbable = GetComponent<Grabbable>();
            if (handGrab == null) handGrab = GetComponentInChildren<HandGrabInteractable>(true);
            if (interactionUI == null) interactionUI = FindInteractionUI();

            CacheInteractionColliders();

#if HIGHLIGHT_PLUS
            if (highlightEffect == null || IsGuideChild(highlightEffect.transform))
            {
                foreach (var h in GetComponentsInChildren<HighlightEffect>(true))
                {
                    if (h != null && !IsGuideChild(h.transform))
                    {
                        highlightEffect = h;
                        break;
                    }
                }
            }
#endif

            if (rotation != null && rotation.LeverTransform != null)
            {
                initialLocalRotation = rotation.LeverTransform.localRotation;
            }

            isGrabbed = false;
            interactionLocked = true;
            activeOperation = ActiveOperation.None;
            SetGrabComponentsEnabled(false);
            SetInteractionCollidersEnabled(false);

            if (behaviorMode == RotationBehaviorMode.StateBased)
            {
                float initialAngle = startsOpened ? openedAngle : closedAngle;

                CurrentState = startsOpened ? LeverState.Opened : LeverState.Closed;
                lastLatchedState = CurrentState;
                IsOpen = startsOpened;
                RotationProgress = startsOpened ? 1f : 0f;

                if (rotation != null)
                {
                    rotation.SetAngle(initialAngle);
                    rotation.SetAllowedAngleRange(initialAngle, initialAngle);
                }
            }
            else
            {
                CurrentState = LeverState.Closed;
                IsOpen = false;
                RotationProgress = 0f;
                CurrentRotationCount = 0f;
                rotation?.InitializeAngleTracking();
            }

            UpdateVisuals();
        }

        private void CacheInteractionColliders()
        {
            if (interactionColliders != null && interactionColliders.Length > 0) return;

            var found = new List<Collider>();
            if (handGrab != null)
            {
                foreach (var col in handGrab.GetComponentsInChildren<Collider>(true))
                {
                    if (col != null && !found.Contains(col)) found.Add(col);
                }
            }

            // Fallback: look for a child named "Collider" if HandGrabInteractable has none directly
            if (found.Count == 0)
            {
                Transform colChild = transform.Find("Collider");
                if (colChild != null)
                {
                    foreach (var col in colChild.GetComponentsInChildren<Collider>(true))
                    {
                        if (col != null && !found.Contains(col)) found.Add(col);
                    }
                }
            }

            interactionColliders = found.ToArray();
        }

        private bool IsGuideChild(Transform t)
        {
            if (t == null) return false;
            if (openGuideObject != null && (t.gameObject == openGuideObject || t.IsChildOf(openGuideObject.transform))) return true;
            if (closeGuideObject != null && (t.gameObject == closeGuideObject || t.IsChildOf(closeGuideObject.transform))) return true;
            if (directionArrow != null && (t.gameObject == directionArrow || t.IsChildOf(directionArrow.transform))) return true;
            return false;
        }

        private void Update()
        {
            if (interactionLocked) return;

            CheckGrabStateFallback();
            if (!isGrabbed || rotation == null) return;

            rotation.Refresh();

            if (behaviorMode == RotationBehaviorMode.StateBased)
            {
                EvaluateStateBasedRotation();
            }
            else
            {
                EvaluateContinuousRotation();
            }
        }

        #region Public API

        /// <summary>Activates the Open operation.</summary>
        [ContextMenu("Open")]
        public void Open()
        {
            EnsureInitialized();
            ActivateOperation(ActiveOperation.Open);
        }

        /// <summary>Activates the Close operation.</summary>
        [ContextMenu("Close")]
        public void Close()
        {
            EnsureInitialized();
            ActivateOperation(ActiveOperation.Close);
        }

        /// <summary>Stops the active operation without snapping or resetting the object's physical rotation.</summary>
        [ContextMenu("Cancel Interaction")]
        public void CancelInteraction()
        {
            EnsureInitialized();
            if (interactionLocked && activeOperation == ActiveOperation.None) return;

            interactionLocked = true;
            isGrabbed = false;
            activeOperation = ActiveOperation.None;
            if (CurrentState == LeverState.Moving)
            {
                CurrentState = lastLatchedState;
            }

            SetGrabComponentsEnabled(false);
            SetInteractionCollidersEnabled(false);
            UpdateVisuals();
            OnInteractionCancelled?.Invoke();
        }

        /// <summary>Explicitly restores the initial rotation/state, resets progress, and hides visuals.</summary>
        [ContextMenu("Reset Interaction")]
        public void ResetInteraction()
        {
            EnsureInitialized();

            interactionLocked = true;
            isGrabbed = false;
            activeOperation = ActiveOperation.None;
            CurrentRotationCount = 0f;
            lastReportedProgress = -1f;

            SetGrabComponentsEnabled(false);
            SetInteractionCollidersEnabled(false);

            if (behaviorMode == RotationBehaviorMode.StateBased)
            {
                float initialAngle = startsOpened ? openedAngle : closedAngle;
                CurrentState = startsOpened ? LeverState.Opened : LeverState.Closed;
                lastLatchedState = CurrentState;
                IsOpen = startsOpened;
                RotationProgress = startsOpened ? 1f : 0f;

                if (rotation != null)
                {
                    rotation.ResetCumulativeAngle();
                    rotation.SetAngle(initialAngle);
                    rotation.SetAllowedAngleRange(initialAngle, initialAngle);
                }
            }
            else
            {
                CurrentState = LeverState.Closed;
                IsOpen = false;
                RotationProgress = 0f;

                if (rotation != null)
                {
                    if (rotation.LeverTransform != null)
                    {
                        rotation.LeverTransform.localRotation = initialLocalRotation;
                    }
                    rotation.ResetCumulativeAngle();
                    rotation.InitializeAngleTracking();
                }
            }

            operationAnchorCumulative = rotation != null ? rotation.CumulativeAngle : 0f;
            UpdateVisuals();
        }

        // Compatibility aliases
        public void StartOpenInteraction() => Open();
        public void StartCloseInteraction() => Close();
        public void Lock() => CancelInteraction();

        #endregion

        #region Operation Activation & Evaluation

        private void ActivateOperation(ActiveOperation requested)
        {
            // Idempotent if the same operation is already active
            if (!interactionLocked && activeOperation == requested)
            {
                return;
            }

            bool switchingOperation = activeOperation != requested;
            activeOperation = requested;
            interactionLocked = false;

            if (behaviorMode == RotationBehaviorMode.StateBased)
            {
                rotation?.ResetConstraintsToFullRange();
            }
            else
            {
                if (switchingOperation)
                {
                    // Anchor at current physical rotation when starting a new/opposite operation
                    operationAnchorCumulative = rotation != null ? rotation.CumulativeAngle : 0f;
                    CurrentRotationCount = 0f;
                    RotationProgress = 0f;
                    lastReportedProgress = -1f;
                }

                var dir = GetContinuousDirection(requested);
                rotation?.ConfigureContinuousConstraints(dir, RequiredAngle);
            }

            SetInteractionCollidersEnabled(true);
            SetGrabComponentsEnabled(true);
            UpdateVisuals();
            OnInteractionStarted?.Invoke();
        }

        private RotateInteractionDriver.RotationDirection GetContinuousDirection(ActiveOperation op)
        {
            if (op == ActiveOperation.Open) return rotationDirection;
            return rotationDirection == RotateInteractionDriver.RotationDirection.CounterClockwise
                ? RotateInteractionDriver.RotationDirection.Clockwise
                : RotateInteractionDriver.RotationDirection.CounterClockwise;
        }

        private void EvaluateStateBasedRotation()
        {
            float angle = rotation.CurrentAngle;
            float effTol = EffectiveTolerance;
            float openTarget = openedAngle;
            float closeTarget = closedAngle;

            float totalSpan = Mathf.Abs(openTarget - closeTarget);
            if (totalSpan > 0.001f)
            {
                float progress = Mathf.Clamp01(Mathf.Abs(angle - closeTarget) / totalSpan);
                UpdateProgress(progress);
            }

            if (activeOperation == ActiveOperation.Open && Mathf.Abs(angle - openTarget) <= effTol)
            {
                CompleteStateBased(LeverState.Opened, openTarget);
            }
            else if (activeOperation == ActiveOperation.Close && Mathf.Abs(angle - closeTarget) <= effTol)
            {
                CompleteStateBased(LeverState.Closed, closeTarget);
            }
            else
            {
                CurrentState = LeverState.Moving;
            }
        }

        private void CompleteStateBased(LeverState targetState, float snapAngle)
        {
            ActiveOperation completedOp = activeOperation;
            activeOperation = ActiveOperation.None;
            interactionLocked = true;
            isGrabbed = false;
            CurrentState = targetState;
            lastLatchedState = targetState;
            IsOpen = targetState == LeverState.Opened;
            UpdateProgress(IsOpen ? 1f : 0f);

            rotation.SetAngle(snapAngle);
            rotation.SetAllowedAngleRange(snapAngle, snapAngle);

            SetGrabComponentsEnabled(false);
            SetInteractionCollidersEnabled(false);
            UpdateVisuals();

            if (completedOp == ActiveOperation.Open && targetState == LeverState.Opened)
            {
                OnOpened?.Invoke();
            }
            else if (completedOp == ActiveOperation.Close && targetState == LeverState.Closed)
            {
                OnClosed?.Invoke();
            }
        }

        private void EvaluateContinuousRotation()
        {
            var dir = GetContinuousDirection(activeOperation);
            float dirSign = dir == RotateInteractionDriver.RotationDirection.CounterClockwise ? -1f : 1f;

            float netDirectedAngle = (rotation.CumulativeAngle - operationAnchorCumulative) * dirSign;
            float clampedAngle = Mathf.Max(0f, netDirectedAngle);
            float reqAngle = RequiredAngle;

            CurrentRotationCount = clampedAngle / 360f;
            float progress = reqAngle > 0f ? Mathf.Clamp01(clampedAngle / reqAngle) : 0f;
            UpdateProgress(progress);

            if (clampedAngle >= reqAngle - EffectiveTolerance)
            {
                CompleteContinuous();
            }
        }

        private void CompleteContinuous()
        {
            ActiveOperation completedOp = activeOperation;
            activeOperation = ActiveOperation.None;
            interactionLocked = true;
            isGrabbed = false;
            IsOpen = completedOp == ActiveOperation.Open;
            CurrentRotationCount = rotationCount;
            UpdateProgress(1f);

            SetGrabComponentsEnabled(false);
            SetInteractionCollidersEnabled(false);
            UpdateVisuals();

            OnTargetReached?.Invoke();
            if (completedOp == ActiveOperation.Open) OnOpened?.Invoke();
            else if (completedOp == ActiveOperation.Close) OnClosed?.Invoke();
        }

        private void UpdateProgress(float progress)
        {
            RotationProgress = progress;
            if (!Mathf.Approximately(progress, lastReportedProgress))
            {
                lastReportedProgress = progress;
                OnRotationProgressChanged?.Invoke(progress);
            }
        }

        #endregion

        #region Meta Grab Handling & Visuals

        private void HandlePointerEvent(PointerEvent evt)
        {
            if (interactionLocked) return;

            switch (evt.Type)
            {
                case PointerEventType.Select:
                    OnGrabStarted();
                    break;
                case PointerEventType.Unselect:
                case PointerEventType.Cancel:
                    OnGrabEnded();
                    break;
            }
        }

        private void CheckGrabStateFallback()
        {
            if (grabbable == null) return;
            bool grabbedNow = grabbable.SelectingPointsCount > 0;
            if (grabbedNow && !isGrabbed) OnGrabStarted();
            else if (!grabbedNow && isGrabbed) OnGrabEnded();
        }

        private void OnGrabStarted()
        {
            if (isGrabbed || interactionLocked) return;
            isGrabbed = true;
            UpdateVisuals();
        }

        private void OnGrabEnded()
        {
            if (!isGrabbed) return;
            isGrabbed = false;

            if (rotation != null)
            {
                rotation.Refresh();
                if (!interactionLocked)
                {
                    if (behaviorMode == RotationBehaviorMode.StateBased) EvaluateStateBasedRotation();
                    else EvaluateContinuousRotation();
                }
            }

            UpdateVisuals();
            OnInteractionReleased?.Invoke();
        }

        private void SetGrabComponentsEnabled(bool enable)
        {
            if (grabbable != null) grabbable.enabled = enable;
            if (handGrab != null) handGrab.enabled = enable;
        }

        private void SetInteractionCollidersEnabled(bool enable)
        {
            if (interactionColliders == null) return;
            for (int i = 0; i < interactionColliders.Length; i++)
            {
                if (interactionColliders[i] != null)
                {
                    interactionColliders[i].enabled = enable;
                }
            }
        }

        private void UpdateVisuals()
        {
            bool opActive = !interactionLocked && activeOperation != ActiveOperation.None;

            // 1. Rotatable object highlight (same in both modes: ON when active & not grabbed, OFF when grabbed or idle)
#if HIGHLIGHT_PLUS
            if (highlightEffect != null)
            {
                highlightEffect.SetHighlighted(opActive && !isGrabbed);
            }
#endif

            // 2. State-Based Open/Close target highlights (follow HighlightLifecycleMode like Grab Interaction)
            bool showStateTarget = opActive && behaviorMode == RotationBehaviorMode.StateBased &&
                (highlightLifecycle == GrabPickable.HighlightLifecycleMode.AlwaysShowTarget || isGrabbed);

            bool showOpenHighlight = showStateTarget && activeOperation == ActiveOperation.Open;
            bool showCloseHighlight = showStateTarget && activeOperation == ActiveOperation.Close;

            if (openGuideObject != null) openGuideObject.SetActive(showOpenHighlight);
            if (closeGuideObject != null) closeGuideObject.SetActive(showCloseHighlight);

            // 3. Continuous Directional Arrow & Animation (active when Continuous op requested, hidden while grabbed)
            bool showContArrow = opActive && !isGrabbed && behaviorMode == RotationBehaviorMode.Continuous;
            if (directionArrow != null)
            {
                directionArrow.SetActive(showContArrow);
                if (showContArrow)
                {
                    var dir = GetContinuousDirection(activeOperation);
                    Vector3 scale = directionArrow.transform.localScale;
                    scale.x = Mathf.Abs(scale.x) * (dir == RotateInteractionDriver.RotationDirection.CounterClockwise ? -1f : 1f);
                    directionArrow.transform.localScale = scale;
                }
            }

            if (guideAnimator != null)
            {
                bool showAnim = useArrowAnimation && showContArrow;
                guideAnimator.gameObject.SetActive(showAnim);
                if (showAnim)
                {
                    string anim = activeOperation == ActiveOperation.Open ? openAnimName : closeAnimName;
                    if (!string.IsNullOrEmpty(anim)) guideAnimator.Play(anim);
                }
            }

            // 4. Object Name UI (controlled by showUI toggle)
            if (interactionUI != null)
            {
                interactionUI.gameObject.SetActive(showUI);
            }
        }

        #endregion
    }
}
