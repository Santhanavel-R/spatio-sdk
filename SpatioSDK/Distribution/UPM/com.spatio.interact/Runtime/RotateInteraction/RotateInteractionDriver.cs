using Oculus.Interaction;
using UnityEngine;

namespace Spatio.Interact
{
    [DisallowMultipleComponent]
    public class RotateInteractionDriver : MonoBehaviour
    {
        public enum RotationAxis
        {
            X,
            Y,
            Z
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
        public float Normalized { get; private set; }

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
            ApplyRotationConstraints();
            Refresh();
            
            float initialAngle = CurrentAngle;
            if (direction == RotationDirection.CounterClockwise)
                initialAngle = -initialAngle;
            UpdateTransformerAngle(initialAngle);
        }

        private void Start()
        {
            ApplyRotationConstraints();
        }

        private static System.Reflection.FieldInfo s_pivotField;
        private static bool s_pivotFieldResolved = false;

        private void ApplyRotationConstraints()
        {
            if (rotateTransformer == null)
            {
                Debug.LogWarning($"[RotateInteractionDriver] {gameObject.name}: rotateTransformer is null! Constraints cannot be applied.", this);
                return;
            }

            // Clear pivot transform if it is set to the target transform itself, to prevent the pivot rotating with the target and bypassing constraints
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
                    if (pivotVal == this.transform || (lever != null && pivotVal == lever))
                    {
                        rotateTransformer.InjectOptionalPivotTransform(null);
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to verify/clear pivot transform: {e.Message}");
            }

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

        public void Refresh()
        {
            CurrentAngle = GetAngle();
            Normalized = Mathf.Clamp01(CurrentAngle / MaxAngle);
        }

        private float GetAngle()
        {
            if (lever == null) return 0f;

            float angle = axis switch
            {
                RotationAxis.X => lever.localEulerAngles.x,
                RotationAxis.Y => lever.localEulerAngles.y,
                _ => lever.localEulerAngles.z
            };

            // Map angle from [0, 360] to [-180, 180]
            if (angle > 180f)
                angle -= 360f;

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
                var type = rotateTransformer.GetType();
                var relativeAngleField = type.GetField("_relativeAngle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var constrainedRelativeAngleField = type.GetField("_constrainedRelativeAngle", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (relativeAngleField != null)
                    relativeAngleField.SetValue(rotateTransformer, angle);

                if (constrainedRelativeAngleField != null)
                    constrainedRelativeAngleField.SetValue(rotateTransformer, angle);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to synchronize transformer angle: {e.Message}");
            }
        }

        public void SetAngle(float angle)
        {
            angle = Mathf.Clamp(angle, 0f, MaxAngle);

            float transformerAngle = angle;
            if (direction == RotationDirection.CounterClockwise)
            {
                angle = -angle;
                transformerAngle = angle;
            }
            else if (direction == RotationDirection.Both)
            {
                transformerAngle = angle;
            }

            Vector3 rot = lever.localEulerAngles;
            switch (axis)
            {
                case RotationAxis.X: rot.x = angle; break;
                case RotationAxis.Y: rot.y = angle; break;
                case RotationAxis.Z: rot.z = angle; break;
            }
            lever.localEulerAngles = rot;

            UpdateTransformerAngle(transformerAngle);
            Refresh();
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
        /// Resets constraints to the full configured range [0, MaxAngle].
        /// </summary>
        public void ResetConstraintsToFullRange()
        {
            ApplyRotationConstraints();
        }
    }
}