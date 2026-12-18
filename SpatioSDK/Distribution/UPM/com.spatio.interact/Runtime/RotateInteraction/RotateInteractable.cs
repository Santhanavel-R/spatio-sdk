using System.Collections;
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

    public class RotateInteractable : MonoBehaviour, IVerifiableInteractable
    {
        private enum ActiveInteraction
        {
            None,
            Open,
            Close,
            Check
        }

        [Header("References")]
        [SerializeField] private RotateInteractionDriver rotation;
        [SerializeField] private Grabbable grabbable;
        [SerializeField] private HandGrabInteractable handGrab;
#if HIGHLIGHT_PLUS
        [SerializeField] private HighlightEffect highlightEffect;
#endif

        [Header("Helper Guides")]
        [SerializeField] private GameObject openGuideObject;
        [SerializeField] private GameObject closeGuideObject;
        [SerializeField] private Animator guideAnimator;
        [SerializeField] private string openAnimName = "Arrow Open";
        [SerializeField] private string closeAnimName = "Arrow Close";
        [SerializeField] private bool useArrowAnimation = true;

        [Header("Lever Settings")]
        [Tooltip("If true, the lever starts in Opened position instead of Closed.")]
        [SerializeField] private bool startsOpened = false;

        [SerializeField] private float closedAngle = 0f;
        [SerializeField] private float openedAngle = 90f;
        [SerializeField] [Range(0.5f, 10f)] private float tolerance = 2f;
        [SerializeField] private bool reversed;

        [Header("Evaluation Verification")]
        [Tooltip("If true, verifies whether the interaction is correct for the active task step in Evaluation mode before invoking events. If wrong, deducts life and restores state without invoking the event.")]
        [SerializeField] private bool needVerification = false;

        [Header("Events")]
        public UnityEvent OnOpened;
        public UnityEvent OnClosed;
        public UnityEvent OnChecked;

        public LeverState CurrentState { get; private set; }
        public bool IsOpen => CurrentState == LeverState.Opened;
        public bool IsClosed => CurrentState == LeverState.Closed;
        public bool IsMoving => CurrentState == LeverState.Moving;
        public float CurrentAngle => rotation != null ? rotation.CurrentAngle : 0f;
        public bool IsEvaluationMode { get; set; } = false;
        public bool IsAssignedInEvaluationManager { get; set; } = false;
        public float StateChangeDelay { get; set; } = 0f;
        public System.Func<GameObject, IVerifiableInteractable, bool> CustomVerifier { get; set; }
        public float EffectiveTolerance => Mathf.Max(tolerance, 2.0f);
        private float GetEffectiveTolerance() => Mathf.Max(tolerance, 2.0f);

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

        public bool IsEvaluationActivated
        {
            get => isEvaluationActivated;
            set => isEvaluationActivated = value;
        }

        public void ActivateForEvaluation()
        {
            EnsureInitialized();
            isEvaluationActivated = true;
            ActivateBasedOnCurrentState();
        }

        private bool CheckInteractionValid()
        {
            if (!IsEvaluationMode || !needVerification)
            {
                return true;
            }

            if (CustomVerifier != null)
            {
                return CustomVerifier(gameObject, this);
            }

            return true;
        }

        private bool isEvaluationActivated = false;
        private bool interactionLocked;
        private bool isGrabbed;
        private LeverState lastLatchedState;
        private ActiveInteraction activeInteraction = ActiveInteraction.None;
        private bool isExpectingOpenInCheck = false;
        private bool _isInitialized = false;

        private Coroutine restoreRoutine = null;
        private Coroutine unlockCooldownRoutine = null;
        private LeverState preGrabState = LeverState.Closed;
        private float preGrabAngle = 0f;
        private Vector3 preGrabLocalPosition;
        private Quaternion preGrabLocalRotation;
        private Quaternion preGrabHandleLocalRotation;

        public bool IsGrabbed => isGrabbed;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void Start()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            if (grabbable == null) grabbable = GetComponent<Grabbable>() ?? GetComponentInChildren<Grabbable>(true);
            if (handGrab == null) handGrab = GetComponent<HandGrabInteractable>() ?? GetComponentInChildren<HandGrabInteractable>(true);
            if (rotation == null) rotation = GetComponent<RotateInteractionDriver>() ?? GetComponentInChildren<RotateInteractionDriver>(true);

            preGrabLocalPosition = transform.localPosition;
            preGrabLocalRotation = transform.localRotation;

            if (rotation != null)
            {
                if (rotation.LeverTransform != null)
                {
                    preGrabHandleLocalRotation = rotation.LeverTransform.localRotation;
                }

                // Auto-detect initial position if placed open in scene
                if (!startsOpened)
                {
                    float currentSceneAngle = rotation.CurrentAngle;
                    float distToOpen = Mathf.Abs(currentSceneAngle - openedAngle);
                    float distToClose = Mathf.Abs(currentSceneAngle - closedAngle);
                    if (distToOpen < distToClose && distToOpen <= tolerance * 2f)
                    {
                        startsOpened = true;
                    }
                }

                // Auto-adjust openedAngle if it's left at default 90 but the rotation max angle is different
                if (openedAngle == 90f && rotation.MaxAngle != 90f)
                {
                    openedAngle = rotation.MaxAngle;
                }
                rotation.Refresh();

                // Auto-inject transformer into grabbable
                if (grabbable != null)
                {
                    var transformer = rotation.RotateTransformer;
                    if (transformer != null)
                    {
                        transformer.enabled = true;
                        grabbable.InjectOptionalOneGrabTransformer(transformer);
                    }
                    grabbable.MaxGrabPoints = 1;
                }
            }

            if (openGuideObject == null && transform.parent != null)
            {
                Transform openedChild = transform.parent.Find("Opened Highlight") ?? transform.parent.Find("Open Highlight");
                if (openedChild != null) openGuideObject = openedChild.gameObject;
            }
            if (closeGuideObject == null && transform.parent != null)
            {
                Transform closedChild = transform.parent.Find("Closed Highlight") ?? transform.parent.Find("Close Highlight");
                if (closedChild != null) closeGuideObject = closedChild.gameObject;
            }
            if (guideAnimator == null && transform.parent != null)
            {
                Transform arrowHolder = transform.parent.Find("Arrow Holder") ?? transform.parent.Find("Arrow Animation");
                if (arrowHolder != null) guideAnimator = arrowHolder.GetComponent<Animator>() ?? arrowHolder.GetComponentInChildren<Animator>(true);
            }

#if HIGHLIGHT_PLUS
            if (highlightEffect == null || 
                (openGuideObject != null && (highlightEffect.gameObject == openGuideObject || highlightEffect.transform.IsChildOf(openGuideObject.transform))) ||
                (closeGuideObject != null && (highlightEffect.gameObject == closeGuideObject || highlightEffect.transform.IsChildOf(closeGuideObject.transform))))
            {
                HighlightEffect[] allHighlights = GetComponentsInChildren<HighlightEffect>(true);
                foreach (var h in allHighlights)
                {
                    if (h == null) continue;
                    if (openGuideObject != null && (h.gameObject == openGuideObject || h.transform.IsChildOf(openGuideObject.transform))) continue;
                    if (closeGuideObject != null && (h.gameObject == closeGuideObject || h.transform.IsChildOf(closeGuideObject.transform))) continue;
                    highlightEffect = h;
                    break;
                }
            }
#endif

            if (guideAnimator != null)
            {
                useArrowAnimation = true;
            }

            isGrabbed = false;
            CurrentState = startsOpened ? LeverState.Opened : LeverState.Closed;
            lastLatchedState = CurrentState;
            preGrabState = CurrentState;
            activeInteraction = ActiveInteraction.None;

            float initialAngle = (lastLatchedState == LeverState.Opened) 
                ? (reversed ? closedAngle : openedAngle) 
                : (reversed ? openedAngle : closedAngle);

            preGrabAngle = initialAngle;

            if (rotation != null)
            {
                rotation.SetAngle(initialAngle);
            }

            Lock();
        }

        private void Update()
        {
            if (isGrabbed && !CheckIsPhysicallyGrabbed())
            {
                EndTracking();
            }
        }

        private bool CheckIsPhysicallyGrabbed()
        {
            if (interactionLocked) return false;

            if (grabbable != null && grabbable.isActiveAndEnabled && grabbable.SelectingPointsCount > 0) return true;
            if (handGrab != null && handGrab.isActiveAndEnabled && handGrab.State == InteractableState.Select) return true;

            foreach (var g in GetComponentsInChildren<Grabbable>())
            {
                if (g != null && g.isActiveAndEnabled && g.SelectingPointsCount > 0) return true;
            }
            foreach (var hg in GetComponentsInChildren<HandGrabInteractable>())
            {
                if (hg != null && hg.isActiveAndEnabled && hg.State == InteractableState.Select) return true;
            }

            return false;
        }

        private void OnDisable()
        {
            CancelPendingStateChange();
        }

        private void CancelPendingStateChange()
        {
            if (unlockCooldownRoutine != null)
            {
                StopCoroutine(unlockCooldownRoutine);
                unlockCooldownRoutine = null;
            }
        }

        private void ConfirmStateChange(LeverState targetState)
        {
            if (targetState == LeverState.Opened)
            {
                CurrentState = LeverState.Opened;

                // Stop interactable at open target
                float targetAngle = reversed ? closedAngle : openedAngle;
                if (rotation != null)
                {
                    rotation.SetAngle(targetAngle);
                }

                if (activeInteraction == ActiveInteraction.Check && isExpectingOpenInCheck)
                {
                    lastLatchedState = LeverState.Opened;
                    if (!CheckInteractionValid()) return;
                    OnChecked?.Invoke();
                    if (IsEvaluationMode && IsAssignedInEvaluationManager)
                    {
                        // In Evaluation mode, only assigned interactables automatically transition to be ready for Close
                        activeInteraction = ActiveInteraction.Close;
                        if (rotation != null) rotation.ResetConstraintsToFullRange();
                        interactionLocked = false;
                        EnableGrabComponents();
                    }
                    else
                    {
                        activeInteraction = ActiveInteraction.None;
                        if (rotation != null) rotation.SetAllowedAngleRange(targetAngle, targetAngle);
                        Lock();
                    }
                    return;
                }
                else
                {
                    // Latch state transition check: only fire Opened if it was previously Closed or actively opened
                    bool wasTransition = (lastLatchedState == LeverState.Closed || activeInteraction == ActiveInteraction.Open);
                    if (wasTransition)
                    {
                        lastLatchedState = LeverState.Opened;
                        if (!CheckInteractionValid()) return;
                        OnOpened?.Invoke();
                    }

                    if (activeInteraction != ActiveInteraction.None)
                    {
                        if (IsEvaluationMode && IsAssignedInEvaluationManager)
                        {
                            // In Evaluation mode, only assigned interactables automatically transition to be ready for Close
                            activeInteraction = ActiveInteraction.Close;
                            if (rotation != null) rotation.ResetConstraintsToFullRange();
                            interactionLocked = false;
                            EnableGrabComponents();
                        }
                        else
                        {
                            // Unassigned interactable: lock at opened target angle and stay on current state until StartCloseInteraction is called
                            activeInteraction = ActiveInteraction.None;
                            if (rotation != null) rotation.SetAllowedAngleRange(targetAngle, targetAngle);
                            Lock();
                        }
                    }
                    else
                    {
                        if (IsEvaluationMode && IsAssignedInEvaluationManager)
                        {
                            if (rotation != null) rotation.ResetConstraintsToFullRange();
                            interactionLocked = false;
                            EnableGrabComponents();
                        }
                        else
                        {
                            activeInteraction = ActiveInteraction.None;
                            if (rotation != null) rotation.SetAllowedAngleRange(targetAngle, targetAngle);
                            Lock();
                        }
                    }
                }
            }
            else if (targetState == LeverState.Closed)
            {
                CurrentState = LeverState.Closed;

                // Stop interactable at close target
                float targetAngle = reversed ? openedAngle : closedAngle;
                if (rotation != null)
                {
                    rotation.SetAngle(targetAngle);
                }

                if (activeInteraction == ActiveInteraction.Check && !isExpectingOpenInCheck)
                {
                    lastLatchedState = LeverState.Closed;
                    if (!CheckInteractionValid()) return;
                    OnChecked?.Invoke();
                    if (IsEvaluationMode && IsAssignedInEvaluationManager)
                    {
                        // In Evaluation mode, only assigned interactables automatically transition to be ready for Open
                        activeInteraction = ActiveInteraction.Open;
                        if (rotation != null) rotation.ResetConstraintsToFullRange();
                        interactionLocked = false;
                        EnableGrabComponents();
                    }
                    else
                    {
                        activeInteraction = ActiveInteraction.None;
                        if (rotation != null) rotation.SetAllowedAngleRange(targetAngle, targetAngle);
                        Lock();
                    }
                    return;
                }
                else
                {
                    // Latch state transition check: only fire Closed if it was previously Opened or actively closed
                    bool wasTransition = (lastLatchedState == LeverState.Opened || activeInteraction == ActiveInteraction.Close);
                    if (wasTransition)
                    {
                        lastLatchedState = LeverState.Closed;
                        if (!CheckInteractionValid()) return;
                        OnClosed?.Invoke();
                    }

                    if (activeInteraction != ActiveInteraction.None)
                    {
                        if (IsEvaluationMode && IsAssignedInEvaluationManager)
                        {
                            // In Evaluation mode, only assigned interactables automatically transition to be ready for Open
                            activeInteraction = ActiveInteraction.Open;
                            if (rotation != null) rotation.ResetConstraintsToFullRange();
                            interactionLocked = false;
                            EnableGrabComponents();
                        }
                        else
                        {
                            // Unassigned interactable: lock at closed target angle and stay on current state until StartOpenInteraction is called
                            activeInteraction = ActiveInteraction.None;
                            if (rotation != null) rotation.SetAllowedAngleRange(targetAngle, targetAngle);
                            Lock();
                        }
                    }
                    else
                    {
                        if (IsEvaluationMode && IsAssignedInEvaluationManager)
                        {
                            if (rotation != null) rotation.ResetConstraintsToFullRange();
                            interactionLocked = false;
                            EnableGrabComponents();
                        }
                        else
                        {
                            activeInteraction = ActiveInteraction.None;
                            if (rotation != null) rotation.SetAllowedAngleRange(targetAngle, targetAngle);
                            Lock();
                        }
                    }
                }
            }
        }

        private void UpdateState()
        {
            if (rotation == null) return;

            float angle = rotation.CurrentAngle;
            float closeTarget = reversed ? openedAngle : closedAngle;
            float openTarget = reversed ? closedAngle : openedAngle;
            float effectiveTolerance = GetEffectiveTolerance();

            // Handle Close target completion
            if (Mathf.Abs(angle - closeTarget) <= effectiveTolerance)
            {
                bool isCloseCompletion = (activeInteraction == ActiveInteraction.Close) ||
                                        (activeInteraction == ActiveInteraction.Check && !isExpectingOpenInCheck) ||
                                        (activeInteraction == ActiveInteraction.None && lastLatchedState == LeverState.Opened);

                if (isCloseCompletion)
                {
                    CancelPendingStateChange();
                    ConfirmStateChange(LeverState.Closed);
                    return;
                }
                else
                {
                    CancelPendingStateChange();
                    CurrentState = LeverState.Closed;
                    return;
                }
            }

            // Handle Open target completion
            if (Mathf.Abs(angle - openTarget) <= effectiveTolerance)
            {
                bool isOpenCompletion = (activeInteraction == ActiveInteraction.Open) ||
                                       (activeInteraction == ActiveInteraction.Check && isExpectingOpenInCheck) ||
                                       (activeInteraction == ActiveInteraction.None && lastLatchedState == LeverState.Closed);

                if (isOpenCompletion)
                {
                    CancelPendingStateChange();
                    ConfirmStateChange(LeverState.Opened);
                    return;
                }
                else
                {
                    CancelPendingStateChange();
                    CurrentState = LeverState.Opened;
                    return;
                }
            }

            // In between open and close
            CancelPendingStateChange();

            if (CurrentState != LeverState.Moving)
            {
                CurrentState = LeverState.Moving;
            }
        }

        private void UpdateHighlight()
        {
            if (IsEvaluationMode)
            {
#if HIGHLIGHT_PLUS
                if (highlightEffect != null) highlightEffect.SetHighlighted(false);
#endif
                if (openGuideObject != null)
                {
                    openGuideObject.SetActive(false);
#if HIGHLIGHT_PLUS
                    var h = openGuideObject.GetComponent<HighlightEffect>();
                    if (h != null) h.SetHighlighted(false);
#endif
                }
                if (closeGuideObject != null)
                {
                    closeGuideObject.SetActive(false);
#if HIGHLIGHT_PLUS
                    var h = closeGuideObject.GetComponent<HighlightEffect>();
                    if (h != null) h.SetHighlighted(false);
#endif
                }
                if (guideAnimator != null) guideAnimator.gameObject.SetActive(false);
                return;
            }

            // In Learning Mode: 100% EXACT original highlight behavior
            bool visualsEnabled = true;
            bool shouldHighlightLever = visualsEnabled && !interactionLocked && !isGrabbed;
#if HIGHLIGHT_PLUS
            if (highlightEffect != null)
            {
                highlightEffect.SetHighlighted(shouldHighlightLever);
            }
#endif

            // 2. Guide GameObjects visibility:
            bool isIdleOpen = visualsEnabled && !interactionLocked && isGrabbed && (activeInteraction == ActiveInteraction.Open || (activeInteraction == ActiveInteraction.Check && isExpectingOpenInCheck && lastLatchedState == LeverState.Closed));
            bool isIdleClose = visualsEnabled && !interactionLocked && isGrabbed && (activeInteraction == ActiveInteraction.Close || (activeInteraction == ActiveInteraction.Check && !isExpectingOpenInCheck && lastLatchedState == LeverState.Opened));

            // Toggle individual target guide objects
            if (openGuideObject != null)
            {
                openGuideObject.SetActive(isIdleOpen);
#if HIGHLIGHT_PLUS
                var h = openGuideObject.GetComponent<HighlightEffect>();
                if (h != null) h.SetHighlighted(isIdleOpen);
#endif
            }
            if (closeGuideObject != null)
            {
                closeGuideObject.SetActive(isIdleClose);
#if HIGHLIGHT_PLUS
                var h = closeGuideObject.GetComponent<HighlightEffect>();
                if (h != null) h.SetHighlighted(isIdleClose);
#endif
            }

            // Toggle the animation parent (Animator's GameObject) and play animation
            if (guideAnimator != null)
            {
                bool allowArrow = useArrowAnimation || (guideAnimator != null);
                bool showParent = allowArrow && shouldHighlightLever && (
                    activeInteraction == ActiveInteraction.Open || 
                    activeInteraction == ActiveInteraction.Close || 
                    (activeInteraction == ActiveInteraction.Check && !isExpectingOpenInCheck && lastLatchedState == LeverState.Opened) ||
                    (activeInteraction == ActiveInteraction.Check && isExpectingOpenInCheck && lastLatchedState == LeverState.Closed)
                );
                guideAnimator.gameObject.SetActive(showParent);

                if (showParent)
                {
                    if (activeInteraction == ActiveInteraction.Open || (activeInteraction == ActiveInteraction.Check && isExpectingOpenInCheck && lastLatchedState == LeverState.Closed))
                        guideAnimator.Play(openAnimName);
                    else if (activeInteraction == ActiveInteraction.Close || (activeInteraction == ActiveInteraction.Check && !isExpectingOpenInCheck && lastLatchedState == LeverState.Opened))
                        guideAnimator.Play(closeAnimName);
                }
            }
        }

        #region Public API

        private void DisableGrabComponents()
        {
            isGrabbed = false;
            if (grabbable != null) grabbable.enabled = false;
            foreach (var g in GetComponentsInChildren<Grabbable>(true))
            {
                if (g != null) g.enabled = false;
            }

            if (handGrab != null) handGrab.enabled = false;
            foreach (var hg in GetComponentsInChildren<HandGrabInteractable>(true))
            {
                if (hg != null) hg.enabled = false;
            }

            foreach (var gi in GetComponentsInChildren<GrabInteractable>(true))
            {
                if (gi != null) gi.enabled = false;
            }
        }

        private void EnableGrabComponents()
        {
            isGrabbed = false;
            if (grabbable != null) grabbable.enabled = true;
            foreach (var g in GetComponentsInChildren<Grabbable>(true))
            {
                if (g != null) g.enabled = true;
            }

            if (handGrab != null) handGrab.enabled = true;
            foreach (var hg in GetComponentsInChildren<HandGrabInteractable>(true))
            {
                if (hg != null) hg.enabled = true;
            }

            foreach (var gi in GetComponentsInChildren<GrabInteractable>(true))
            {
                if (gi != null) gi.enabled = true;
            }
        }

        /// <summary>
        /// Unlocks the lever for free, realistic interaction (can open if closed, can close if opened).
        /// </summary>
        public void UnlockFreeInteraction()
        {
            EnsureInitialized();
            interactionLocked = false;
            activeInteraction = ActiveInteraction.None;
            isGrabbed = false;

            if (rotation != null)
            {
                rotation.ResetConstraintsToFullRange();
            }

            EnableGrabComponents();
            UpdateHighlight();
        }

        /// <summary>
        /// Activates the lever based on its current state.
        /// If currently opened, primes it ready to be closed.
        /// If currently closed, primes it ready to be opened.
        /// </summary>
        public void ActivateBasedOnCurrentState()
        {
            EnsureInitialized();
            isEvaluationActivated = IsEvaluationMode;
            isGrabbed = false;
            if (CurrentState == LeverState.Opened || lastLatchedState == LeverState.Opened)
            {
                StartCloseInteraction();
            }
            else
            {
                StartOpenInteraction();
            }
        }

        public void ActivateForOpen()
        {
            EnsureInitialized();
            StartOpenInteraction();
        }

        public void ActivateForClose()
        {
            EnsureInitialized();
            StartCloseInteraction();
        }

        public void StartOpenInteraction()
        {
            EnsureInitialized();
            interactionLocked = false;
            activeInteraction = ActiveInteraction.Open;
            isGrabbed = false;

            if (rotation != null)
            {
                rotation.ResetConstraintsToFullRange();
            }

            // Prime latched state for open interaction if not already opened
            float openTarget = reversed ? closedAngle : openedAngle;
            if (rotation != null && Mathf.Abs(rotation.CurrentAngle - openTarget) > GetEffectiveTolerance())
            {
                lastLatchedState = LeverState.Closed;
                if (CurrentState == LeverState.Opened)
                {
                    CurrentState = LeverState.Closed;
                }
            }

            EnableGrabComponents();
            UpdateHighlight();
            UpdateState();
        }

        public void StartCloseInteraction()
        {
            EnsureInitialized();
            interactionLocked = false;
            activeInteraction = ActiveInteraction.Close;
            isGrabbed = false;

            if (rotation != null)
            {
                rotation.ResetConstraintsToFullRange();
            }

            // Prime latched state for close interaction if not already closed
            float closeTarget = reversed ? openedAngle : closedAngle;
            if (rotation != null && Mathf.Abs(rotation.CurrentAngle - closeTarget) > GetEffectiveTolerance())
            {
                lastLatchedState = LeverState.Opened;
                if (CurrentState == LeverState.Closed)
                {
                    CurrentState = LeverState.Opened;
                }
            }

            EnableGrabComponents();
            UpdateHighlight();
            UpdateState();
        }

        public void CheckOpened(bool expectOpen = false)
        {
            EnsureInitialized();
            interactionLocked = false;
            activeInteraction = ActiveInteraction.Check;
            isExpectingOpenInCheck = expectOpen;
            isGrabbed = false;

            if (rotation != null)
            {
                if (expectOpen)
                {
                    float openTarget = reversed ? closedAngle : openedAngle;
                    if (lastLatchedState == LeverState.Opened)
                    {
                        // If already opened and expected to stay open, lock rotation at open angle so user cannot pull it closed
                        rotation.SetAngle(openTarget);
                        rotation.SetAllowedAngleRange(openTarget, openTarget);
                    }
                    else
                    {
                        rotation.ResetConstraintsToFullRange();
                    }
                }
                else
                {
                    float closeTarget = reversed ? openedAngle : closedAngle;
                    if (lastLatchedState == LeverState.Closed)
                    {
                        // If already closed, lock rotation at closed angle so user cannot pull it open
                        rotation.SetAngle(closeTarget);
                        rotation.SetAllowedAngleRange(closeTarget, closeTarget);
                    }
                    else
                    {
                        rotation.ResetConstraintsToFullRange();
                    }
                }
            }

            EnableGrabComponents();
            UpdateHighlight();
        }

        public void Lock()
        {
            CancelPendingStateChange();
            interactionLocked = true;
            activeInteraction = ActiveInteraction.None;
            isEvaluationActivated = false;
            isGrabbed = false;

            if (rotation != null)
            {
                float targetAngle = (lastLatchedState == LeverState.Opened) 
                    ? (reversed ? closedAngle : openedAngle) 
                    : (reversed ? openedAngle : closedAngle);
                rotation.SetAngle(targetAngle);
                rotation.SetAllowedAngleRange(targetAngle, targetAngle);
            }

            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(SafeDisableGrabRoutine());
            }
            else
            {
                DisableGrabComponents();
            }

            UpdateHighlight();
        }

        private IEnumerator SafeDisableGrabRoutine()
        {
            yield return new WaitForEndOfFrame();
            if (interactionLocked)
            {
                isGrabbed = false;
                DisableGrabComponents();
                UpdateHighlight();
            }
        }

        public void SetReverse(bool value)
        {
            reversed = value;
        }

        public void Open()
        {
            if (rotation == null) return;
            CancelPendingStateChange();
            rotation.ResetConstraintsToFullRange();
            rotation.SetAngle(reversed ? closedAngle : openedAngle);
            ConfirmStateChange(LeverState.Opened);
        }

        public void Close()
        {
            if (rotation == null) return;
            CancelPendingStateChange();
            rotation.ResetConstraintsToFullRange();
            rotation.SetAngle(reversed ? openedAngle : closedAngle);
            ConfirmStateChange(LeverState.Closed);
        }

        #endregion

        #region Meta XR Grab Tracking

        public void BeginTracking()
        {
            OnGrabStarted();
        }

        public void OnGrabStarted()
        {
            if (interactionLocked)
            {
                isGrabbed = false;
                return;
            }

            isGrabbed = true;
            preGrabState = lastLatchedState;
            preGrabAngle = (rotation != null) ? rotation.CurrentAngle : 0f;
            preGrabLocalPosition = transform.localPosition;
            preGrabLocalRotation = transform.localRotation;
            if (rotation != null && rotation.LeverTransform != null)
            {
                preGrabHandleLocalRotation = rotation.LeverTransform.localRotation;
            }

            if (activeInteraction == ActiveInteraction.Check)
            {
                if (isExpectingOpenInCheck && lastLatchedState == LeverState.Opened)
                {
                    if (!CheckInteractionValid()) return;
                    OnChecked?.Invoke();
                    if (isEvaluationActivated && IsEvaluationMode && IsAssignedInEvaluationManager)
                    {
                        activeInteraction = ActiveInteraction.Close;
                        if (rotation != null) rotation.ResetConstraintsToFullRange();
                        interactionLocked = false;
                        EnableGrabComponents();
                    }
                    else
                    {
                        Lock();
                    }
                    return;
                }
                else if (!isExpectingOpenInCheck && lastLatchedState == LeverState.Closed)
                {
                    if (!CheckInteractionValid()) return;
                    OnChecked?.Invoke();
                    if (isEvaluationActivated && IsEvaluationMode && IsAssignedInEvaluationManager)
                    {
                        activeInteraction = ActiveInteraction.Open;
                        if (rotation != null) rotation.ResetConstraintsToFullRange();
                        interactionLocked = false;
                        EnableGrabComponents();
                    }
                    else
                    {
                        Lock();
                    }
                    return;
                }
            }

            UpdateHighlight();
        }

        /// <summary>
        /// Restores the lever to its pre-grab state and angle (used when user makes a wrong interaction in Evaluation).
        /// </summary>
        public void RestorePreviousState(bool animate = true)
        {
            if (rotation == null) return;
            CancelPendingStateChange();
            isGrabbed = false;

            if (restoreRoutine != null)
            {
                StopCoroutine(restoreRoutine);
                restoreRoutine = null;
            }

            // Restore exact pre-grab position & rotation of lever object and handle
            transform.localPosition = preGrabLocalPosition;
            transform.localRotation = preGrabLocalRotation;
            if (rotation.LeverTransform != null)
            {
                rotation.LeverTransform.localRotation = preGrabHandleLocalRotation;
            }

            CurrentState = preGrabState;
            lastLatchedState = preGrabState;

            float targetAngle = (preGrabState == LeverState.Opened)
                ? (reversed ? closedAngle : openedAngle)
                : (reversed ? openedAngle : closedAngle);

            if (animate && gameObject.activeInHierarchy)
            {
                restoreRoutine = StartCoroutine(AnimateLeverRestore(targetAngle));
            }
            else
            {
                rotation.SetAngle(targetAngle);
                rotation.SetAllowedAngleRange(targetAngle, targetAngle);
                if (isEvaluationActivated && IsEvaluationMode && IsAssignedInEvaluationManager)
                {
                    interactionLocked = false;
                    rotation.ResetConstraintsToFullRange();
                    EnableGrabComponents();
                }
                else
                {
                    Lock();
                }
            }
        }

        private System.Collections.IEnumerator AnimateLeverRestore(float targetAngle)
        {
            float startAngle = rotation.CurrentAngle;
            float elapsed = 0f;
            float duration = 0.35f;

            rotation.ResetConstraintsToFullRange();

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                float angle = Mathf.Lerp(startAngle, targetAngle, t);
                rotation.SetAngle(angle);
                yield return null;
            }

            rotation.SetAngle(targetAngle);
            rotation.SetAllowedAngleRange(targetAngle, targetAngle);
            if (isEvaluationActivated && IsEvaluationMode && IsAssignedInEvaluationManager)
            {
                interactionLocked = false;
                rotation.ResetConstraintsToFullRange();
                EnableGrabComponents();
            }
            else
            {
                Lock();
            }
            restoreRoutine = null;
        }

        public void Track()
        {
            if (interactionLocked || !isGrabbed || rotation == null || restoreRoutine != null)
                return;

            rotation.Refresh();

            // If we are in Check mode and expecting open, and lever is already open, prevent closing
            if (activeInteraction == ActiveInteraction.Check && isExpectingOpenInCheck && lastLatchedState == LeverState.Opened)
            {
                float openTarget = reversed ? closedAngle : openedAngle;
                rotation.SetAngle(openTarget);
                return;
            }

            // If we are in Check mode (expecting closed) and the lever is already closed, prevent opening
            float closeTarget = reversed ? openedAngle : closedAngle;
            if (activeInteraction == ActiveInteraction.Check && !isExpectingOpenInCheck && lastLatchedState == LeverState.Closed)
            {
                rotation.SetAngle(closeTarget);
                return;
            }

            UpdateState();
        }

        public void EndTracking()
        {
            if (!isGrabbed) return;

            Track();

            isGrabbed = false;

            if (rotation != null)
            {
                rotation.Refresh();
            }
            UpdateState();
            UpdateHighlight();

            // If interaction was locked while grabbed, disable components now that it is safely released
            if (interactionLocked)
            {
                DisableGrabComponents();
            }
        }

        #endregion
    }
}
