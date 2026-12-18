using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Matches the rotation of a target transform along selected/changeable axes.
    /// Supports local and world space, custom offsets, smoothing, and runtime modification of parameters.
    /// </summary>
    [AddComponentMenu("Spatio/Interact/Grab Rotation Matcher")]
    public class GrabRotationMatcher : MonoBehaviour
    {
        public enum RotationAxis
        {
            All,
            X,
            Y,
            Z,
            Custom
        }

        public enum RotationDirection
        {
            Same,
            Opposite
        }

        [Header("Target References")]
        [Tooltip("The target transform to match rotation with.")]
        [SerializeField] private Transform targetObject;

        [Tooltip("The transform to rotate. If left null, rotates this GameObject's transform.")]
        [SerializeField] private Transform objectToRotate;

        [Header("Axis Configuration")]
        [Tooltip("Which axis/axes of rotation to match from the target.")]
        [SerializeField] private RotationAxis matchAxis = RotationAxis.All;

        [Tooltip("Custom axis direction if matchAxis is set to Custom.")]
        [SerializeField] private Vector3 customAxis = Vector3.up;

        [Header("Matching Configuration")]
        [Tooltip("Match rotation in Local Space instead of World Space.")]
        [SerializeField] private bool useLocalSpace = true;

        [Tooltip("If true, retains the initial rotation difference as a permanent offset.")]
        [SerializeField] private bool keepInitialOffset = true;

        [Tooltip("Whether to rotate in the same direction or opposite direction as the target.")]
        [SerializeField] private RotationDirection rotationDirection = RotationDirection.Same;

        [Header("Smoothing")]
        [Tooltip("If true, smoothly interpolates towards the target rotation.")]
        [SerializeField] private bool smoothRotate = false;

        [Tooltip("Speed of the smooth rotation interpolation.")]
        [SerializeField] private float smoothSpeed = 10f;

        // Private caching
        private Quaternion initialTargetRotation = Quaternion.identity;
        private Quaternion initialObjectRotation = Quaternion.identity;
        private Transform activeObjectToRotate;

        #region Public Properties (Runtime Changeable)

        public Transform TargetObject
        {
            get => targetObject;
            set
            {
                targetObject = value;
                RecalculateOffset();
            }
        }

        public Transform ObjectToRotate
        {
            get => objectToRotate;
            set
            {
                objectToRotate = value;
                activeObjectToRotate = objectToRotate != null ? objectToRotate : transform;
                RecalculateOffset();
            }
        }

        public RotationAxis MatchAxis
        {
            get => matchAxis;
            set => matchAxis = value;
        }

        public Vector3 CustomAxis
        {
            get => customAxis;
            set => customAxis = value.normalized;
        }

        public bool UseLocalSpace
        {
            get => useLocalSpace;
            set
            {
                useLocalSpace = value;
                RecalculateOffset();
            }
        }

        public bool KeepInitialOffset
        {
            get => keepInitialOffset;
            set
            {
                keepInitialOffset = value;
                RecalculateOffset();
            }
        }

        public RotationDirection Direction
        {
            get => rotationDirection;
            set => rotationDirection = value;
        }

        public bool SmoothRotate
        {
            get => smoothRotate;
            set => smoothRotate = value;
        }

        public float SmoothSpeed
        {
            get => smoothSpeed;
            set => smoothSpeed = value;
        }

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            activeObjectToRotate = objectToRotate != null ? objectToRotate : transform;
            RecalculateOffset();
        }

        private void LateUpdate()
        {
            if (targetObject == null || activeObjectToRotate == null) return;

            // Get target and current rotations
            Quaternion currentRot = useLocalSpace ? activeObjectToRotate.localRotation : activeObjectToRotate.rotation;
            Quaternion rawTargetRot = useLocalSpace ? targetObject.localRotation : targetObject.rotation;

            Quaternion targetRot;

            if (keepInitialOffset)
            {
                // Calculate the relative change in target rotation from its initial rotation
                Quaternion relativeTargetRot = Quaternion.Inverse(initialTargetRotation) * rawTargetRot;

                if (rotationDirection == RotationDirection.Opposite)
                {
                    relativeTargetRot = Quaternion.Inverse(relativeTargetRot);
                }

                // Apply the relative change to the object's initial rotation
                targetRot = initialObjectRotation * relativeTargetRot;
            }
            else
            {
                if (rotationDirection == RotationDirection.Opposite)
                {
                    targetRot = Quaternion.Inverse(rawTargetRot);
                }
                else
                {
                    targetRot = rawTargetRot;
                }
            }

            // Constrain rotation to the selected axis/axes
            Quaternion finalRotation = GetConstrainedRotation(currentRot, targetRot);

            // Apply the rotation
            if (useLocalSpace)
            {
                if (smoothRotate)
                {
                    activeObjectToRotate.localRotation = Quaternion.Slerp(activeObjectToRotate.localRotation, finalRotation, smoothSpeed * Time.deltaTime);
                }
                else
                {
                    activeObjectToRotate.localRotation = finalRotation;
                }
            }
            else
            {
                if (smoothRotate)
                {
                    activeObjectToRotate.rotation = Quaternion.Slerp(activeObjectToRotate.rotation, finalRotation, smoothSpeed * Time.deltaTime);
                }
                else
                {
                    activeObjectToRotate.rotation = finalRotation;
                }
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Recalculates the rotation offset between the target and the object to rotate.
        /// </summary>
        [ContextMenu("Recalculate Offset")]
        public void RecalculateOffset()
        {
            if (targetObject == null) return;
            if (activeObjectToRotate == null) activeObjectToRotate = objectToRotate != null ? objectToRotate : transform;

            if (useLocalSpace)
            {
                initialTargetRotation = targetObject.localRotation;
                initialObjectRotation = activeObjectToRotate.localRotation;
            }
            else
            {
                initialTargetRotation = targetObject.rotation;
                initialObjectRotation = activeObjectToRotate.rotation;
            }
        }

        /// <summary>
        /// Filters the target rotation based on the selected matchAxis.
        /// </summary>
        private Quaternion GetConstrainedRotation(Quaternion currentRot, Quaternion targetRot)
        {
            if (matchAxis == RotationAxis.All)
            {
                return targetRot;
            }

            Vector3 currentEuler = currentRot.eulerAngles;
            Vector3 targetEuler = targetRot.eulerAngles;

            switch (matchAxis)
            {
                case RotationAxis.X:
                    return Quaternion.Euler(targetEuler.x, currentEuler.y, currentEuler.z);

                case RotationAxis.Y:
                    return Quaternion.Euler(currentEuler.x, targetEuler.y, currentEuler.z);

                case RotationAxis.Z:
                    return Quaternion.Euler(currentEuler.x, currentEuler.y, targetEuler.z);

                case RotationAxis.Custom:
                    // Project the rotation onto a custom axis using angle-axis representation
                    Vector3 normAxis = customAxis.normalized;
                    
                    // Get angle around the custom axis
                    targetRot.ToAngleAxis(out float targetAngle, out Vector3 targetAxis);
                    float projection = Vector3.Dot(targetAxis, normAxis);
                    
                    // Reconstruct rotation only around custom axis
                    return Quaternion.AngleAxis(targetAngle * projection, normAxis);

                default:
                    return targetRot;
            }
        }

        #endregion
    }
}
