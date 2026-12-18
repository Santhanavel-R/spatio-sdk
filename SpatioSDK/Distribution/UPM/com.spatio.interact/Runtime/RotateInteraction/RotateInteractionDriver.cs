using Oculus.Interaction;
using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Shared rotation infrastructure wrapping Meta's OneGrabRotateTransformer.
    /// Supports both constrained (State-Based) and multi-turn / unlimited (Continuous) rotation
    /// with unwrapped cumulative angle tracking.
    /// </summary>
    [DisallowMultipleComponent]
    public class RotateInteractionDriver : MonoBehaviour
    {
        public enum RotationAxis
        {
            X = 0,
            Y = 1,
            Z = 2
        }

        public enum RotationRange
        {
            Quarter,
            Half,
            Full,
            Custom
        }

        public enum RotationDirection
        {
            Clockwise,
            CounterClockwise,
            Both
        }

        [Header("References")]
        [SerializeField] private Transform lever;
        [SerializeField] private OneGrabRotateTransformer rotateTransformer;

        public OneGrabRotateTransformer RotateTransformer => rotateTransformer;
        public Transform LeverTransform => lever != null ? lever : transform;

        [Header("Rotation Settings")]
        [SerializeField] private RotationAxis axis = RotationAxis.Z;
        [SerializeField] private RotationRange rotationRange = RotationRange.Quarter;
        [SerializeField] [Range(1, 360)] private float customRotation = 120f;
        [SerializeField] private RotationDirection direction = RotationDirection.Clockwise;

        public float CurrentAngle { get; private set; }
        public float CumulativeAngle { get; private set; }
        public float Normalized { get; private set; }
        public float NormalizedProgress => Normalized;

        public RotationAxis Axis => axis;
        public RotationRange Range => rotationRange;
        public RotationDirection Direction => direction;

        private float _lastRawAngle;
        private bool _hasLastRawAngle;
        private static System.Reflection.FieldInfo s_pivotField;
        private static bool s_pivotFieldResolved;
        private static System.Reflection.FieldInfo s_relativeAngleField;
        private static System.Reflection.FieldInfo s_constrainedAngleField;
        private static bool s_angleFieldsResolved;

        public float MaxAngle
        {
            get
            {
                return rotationRange switch
                {
                    RotationRange.Quarter => 90f,
                    RotationRange.Half => 180f,
                    RotationRange.Full => 360f,
                    _ => customRotation
                };
            }
        }

        private void Awake()
        {
            if (lever == null) lever = transform;
            if (rotateTransformer == null) rotateTransformer = GetComponent<OneGrabRotateTransformer>();

            ApplyRotationConstraints();
            InitializeAngleTracking();
        }

        private void Start()
        {
            ApplyRotationConstraints();
        }

        public void InitializeAngleTracking()
        {
            _lastRawAngle = GetRawSignedAngle();
            _hasLastRawAngle = true;
            CurrentAngle = GetAngle();
            Normalized = MaxAngle > 0f ? Mathf.Clamp01(CurrentAngle / MaxAngle) : 0f;

            float initialTransformerAngle = _lastRawAngle;
            UpdateTransformerAngle(initialTransformerAngle);
        }

        public void ResetCumulativeAngle()
        {
            CumulativeAngle = 0f;
            _lastRawAngle = GetRawSignedAngle();
            _hasLastRawAngle = true;
        }

        private void ApplyRotationConstraints()
        {
            if (rotateTransformer == null) return;

            ClearSelfPivotTransform();
            rotateTransformer.InjectOptionalRotationAxis((OneGrabRotateTransformer.Axis)(int)axis);

            float max = MaxAngle;
            rotateTransformer.Constraints.MinAngle.Constrain = true;
            rotateTransformer.Constraints.MaxAngle.Constrain = true;

            if (direction == RotationDirection.CounterClockwise)
            {
                rotateTransformer.Constraints.MinAngle.Value = -max;
                rotateTransformer.Constraints.MaxAngle.Value = 0f;
            }
            else if (direction == RotationDirection.Both)
            {
                rotateTransformer.Constraints.MinAngle.Value = -max;
                rotateTransformer.Constraints.MaxAngle.Value = max;
            }
            else
            {
                rotateTransformer.Constraints.MinAngle.Value = 0f;
                rotateTransformer.Constraints.MaxAngle.Value = max;
            }
        }

        /// <summary>
        /// Configures transformer constraints for a Continuous operation starting from the current transformer angle.
        /// Allows rotation in the requested direction up to requiredAngle without Euler wrap limits.
        /// </summary>
        public void ConfigureContinuousConstraints(RotationDirection requiredDirection, float requiredAngle)
        {
            if (rotateTransformer == null) return;

            ClearSelfPivotTransform();
            rotateTransformer.InjectOptionalRotationAxis((OneGrabRotateTransformer.Axis)(int)axis);

            // Use unconstrained transformer for multi-turn continuous rotation or large angles
            // while RotateInteractable enforces net directed progress.
            rotateTransformer.Constraints.MinAngle.Constrain = false;
            rotateTransformer.Constraints.MaxAngle.Constrain = false;
        }

        private void ClearSelfPivotTransform()
        {
            try
            {
                if (!s_pivotFieldResolved)
                {
                    s_pivotField = rotateTransformer.GetType().GetField("_pivotTransform", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    s_pivotFieldResolved = true;
                }

                if (s_pivotField != null)
                {
                    var pivotVal = s_pivotField.GetValue(rotateTransformer) as Transform;
                    if (pivotVal == transform || (lever != null && pivotVal == lever))
                    {
                        rotateTransformer.InjectOptionalPivotTransform(null);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[RotateInteractionDriver] Failed to verify pivot transform: {e.Message}");
            }
        }

        public void Refresh()
        {
            float rawAngle = GetRawSignedAngle();
            if (!_hasLastRawAngle)
            {
                _lastRawAngle = rawAngle;
                _hasLastRawAngle = true;
            }
            else
            {
                float delta = Mathf.DeltaAngle(_lastRawAngle, rawAngle);
                CumulativeAngle += delta;
                _lastRawAngle = rawAngle;
            }

            CurrentAngle = GetAngle();
            Normalized = MaxAngle > 0f ? Mathf.Clamp01(CurrentAngle / MaxAngle) : 0f;
        }

        private float GetRawSignedAngle()
        {
            Transform t = LeverTransform;
            if (t == null) return 0f;

            float angle = axis switch
            {
                RotationAxis.X => t.localEulerAngles.x,
                RotationAxis.Y => t.localEulerAngles.y,
                _ => t.localEulerAngles.z
            };
            if (angle > 180f) angle -= 360f;
            return angle;
        }

        private float GetAngle()
        {
            float angle = GetRawSignedAngle();

            if (direction == RotationDirection.CounterClockwise)
            {
                angle = -angle;
            }
            else if (direction == RotationDirection.Both)
            {
                angle = Mathf.Abs(angle);
            }

            return Mathf.Clamp(angle, 0f, MaxAngle);
        }

        private void UpdateTransformerAngle(float angle)
        {
            if (rotateTransformer == null) return;

            try
            {
                if (!s_angleFieldsResolved)
                {
                    var type = rotateTransformer.GetType();
                    s_relativeAngleField = type.GetField("_relativeAngle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    s_constrainedAngleField = type.GetField("_constrainedRelativeAngle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    s_angleFieldsResolved = true;
                }

                s_relativeAngleField?.SetValue(rotateTransformer, angle);
                s_constrainedAngleField?.SetValue(rotateTransformer, angle);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[RotateInteractionDriver] Failed to synchronize transformer angle: {e.Message}");
            }
        }

        public void SetAngle(float angle)
        {
            Transform t = LeverTransform;
            if (t == null) return;

            angle = Mathf.Clamp(angle, 0f, MaxAngle);

            float appliedAngle = direction == RotationDirection.CounterClockwise ? -angle : angle;

            Vector3 rot = t.localEulerAngles;
            switch (axis)
            {
                case RotationAxis.X: rot.x = appliedAngle; break;
                case RotationAxis.Y: rot.y = appliedAngle; break;
                case RotationAxis.Z: rot.z = appliedAngle; break;
            }
            t.localEulerAngles = rot;

            _lastRawAngle = GetRawSignedAngle();
            _hasLastRawAngle = true;
            UpdateTransformerAngle(appliedAngle);
            CurrentAngle = GetAngle();
            Normalized = MaxAngle > 0f ? Mathf.Clamp01(CurrentAngle / MaxAngle) : 0f;
        }

        public void SetNormalized(float value)
        {
            SetAngle(Mathf.Clamp01(value) * MaxAngle);
        }

        public void SetDirection(bool reverse)
        {
            direction = reverse ? RotationDirection.CounterClockwise : RotationDirection.Clockwise;
            ApplyRotationConstraints();
        }

        public void SetRange(RotationRange range)
        {
            rotationRange = range;
            ApplyRotationConstraints();
        }

        public void SetCustomRange(float value)
        {
            customRotation = Mathf.Clamp(value, 1f, 360f);
            ApplyRotationConstraints();
        }

        public void ResetRotation()
        {
            CumulativeAngle = 0f;
            SetAngle(0f);
        }

        /// <summary>
        /// Sets dynamic min and max allowed angle constraints on the rotate transformer.
        /// </summary>
        public void SetAllowedAngleRange(float minAngle, float maxAngle)
        {
            if (rotateTransformer == null) return;

            minAngle = Mathf.Clamp(minAngle, 0f, MaxAngle);
            maxAngle = Mathf.Clamp(maxAngle, 0f, MaxAngle);

            float tMin = minAngle;
            float tMax = maxAngle;

            if (direction == RotationDirection.CounterClockwise)
            {
                tMin = -maxAngle;
                tMax = -minAngle;
            }
            else if (direction == RotationDirection.Both)
            {
                tMin = -maxAngle;
                tMax = maxAngle;
            }

            rotateTransformer.Constraints.MinAngle.Constrain = true;
            rotateTransformer.Constraints.MaxAngle.Constrain = true;
            rotateTransformer.Constraints.MinAngle.Value = tMin;
            rotateTransformer.Constraints.MaxAngle.Value = tMax;
        }

        /// <summary>
        /// Resets constraints to the full configured range.
        /// </summary>
        public void ResetConstraintsToFullRange()
        {
            ApplyRotationConstraints();
        }
    }
}
