using Oculus.Interaction.Input;
using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Computes object-size-aware grip adaptation parameters (Small / Medium / Large)
    /// from an object's collider bounds and adjusts finger curl without overwriting presets.
    /// </summary>
    public static class HandPoseObjectAdapter
    {
        public enum ObjectSizeCategory
        {
            Small,
            Medium,
            Large
        }

        public struct AdaptationProfile
        {
            public ObjectSizeCategory SizeCategory;
            public float ObjectDiameter;
            public float CurlScale;
        }

        /// <summary>
        /// Evaluates object bounds to determine Small (&lt; 0.06m), Medium (0.06m–0.18m), or Large (&gt; 0.18m)
        /// and calculates a non-destructive curl scale factor.
        /// </summary>
        public static AdaptationProfile EvaluateObject(GameObject targetObject)
        {
            float diameter = 0.1f;

            if (targetObject != null)
            {
                Collider[] colliders = targetObject.GetComponentsInChildren<Collider>(true);
                if (colliders.Length > 0)
                {
                    Bounds combined = colliders[0].bounds;
                    for (int i = 1; i < colliders.Length; i++)
                    {
                        if (colliders[i] != null)
                        {
                            combined.Encapsulate(colliders[i].bounds);
                        }
                    }
                    // Use the smallest two axes average as grip span (handles long pens/handles vs wide boxes)
                    Vector3 size = combined.size;
                    float min1 = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
                    float max1 = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                    float mid = (size.x + size.y + size.z) - min1 - max1;
                    diameter = (min1 + mid) * 0.5f;
                }
            }

            ObjectSizeCategory category;
            float curlScale;

            if (diameter < 0.06f)
            {
                category = ObjectSizeCategory.Small;
                curlScale = 1.08f; // Slightly tighter curl for small objects (pens, knobs)
            }
            else if (diameter <= 0.18f)
            {
                category = ObjectSizeCategory.Medium;
                curlScale = 1.0f; // Neutral reference curl (bottles, cups, handles)
            }
            else
            {
                category = ObjectSizeCategory.Large;
                curlScale = 0.78f; // More open grip for large objects (boxes, panels)
            }

            return new AdaptationProfile
            {
                SizeCategory = category,
                ObjectDiameter = diameter,
                CurlScale = curlScale
            };
        }

        /// <summary>
        /// Scales a joint rotation's angular magnitude around its local axis based on AdaptationProfile.
        /// </summary>
        public static Quaternion AdaptJointRotation(
            int jointIndex,
            Quaternion baseRotation,
            UniversalPoseType poseType,
            AdaptationProfile profile)
        {
            if (Mathf.Approximately(profile.CurlScale, 1.0f))
            {
                return baseRotation;
            }

            // Keep thumb base (index 0) stable; scale finger flexion joints proportionally
            if (jointIndex == 0)
            {
                return baseRotation;
            }

            // For Universal Rotate, keep thumb & index precision joints (indices 1-6) closer to preset
            float weight = (poseType == UniversalPoseType.UniversalRotate && jointIndex <= 6) ? 0.4f : 1.0f;
            float effectiveScale = Mathf.Lerp(1.0f, profile.CurlScale, weight);

            baseRotation.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f) angle -= 360f;
            if (axis.sqrMagnitude < 1e-6f) return baseRotation;

            return Quaternion.AngleAxis(Mathf.Clamp(angle * effectiveScale, -160f, 160f), axis);
        }
    }
}
