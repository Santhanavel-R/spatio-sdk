using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Interface for interactables (levers, valves, pull-push levers) that support optional verification in Evaluation mode.
    /// If verification is enabled, the interactable checks whether user manipulation is correct for the active task step
    /// before invoking completion events. If wrong, it deducts a life and restores state without invoking the event.
    /// If verification is disabled (default), events are invoked directly.
    /// </summary>
    public interface IVerifiableInteractable
    {
        /// <summary>
        /// If true, interaction correctness will be checked before invoking events in Evaluation mode.
        /// </summary>
        bool NeedVerification { get; set; }

        /// <summary>
        /// Sets whether verification is required for this interactable.
        /// </summary>
        void SetVerification(bool enable);

        /// <summary>
        /// Enables verification for this interactable.
        /// </summary>
        void EnableVerification();

        /// <summary>
        /// Disables verification for this interactable.
        /// </summary>
        void DisableVerification();

        /// <summary>
        /// Whether this interactable has been activated by VREvaluationManager to dynamically toggle states.
        /// </summary>
        bool IsEvaluationActivated { get; set; }

        /// <summary>
        /// Activates this interactable for dynamic evaluation interaction (allows realistic open <-> close toggling).
        /// </summary>
        void ActivateForEvaluation();
    }
}
