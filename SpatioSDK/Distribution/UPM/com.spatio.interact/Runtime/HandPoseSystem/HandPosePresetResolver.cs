using System;
using Oculus.Interaction.HandGrab;
using Oculus.Interaction.Input;
using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Centralized resolver for Universal Hand Pose presets.
    /// Applies verified OpenXR joint rotations and uses Meta HandMirroring
    /// for mathematically accurate Left/Right handedness conversion.
    /// </summary>
    public static class HandPosePresetResolver
    {
        // Verified OpenXR joint rotations from Meta Interaction SDK Torch sample (Left Hand, 19 joints)
        private static readonly Quaternion[] UniversalGrabLeftRotations = new Quaternion[]
        {
            new Quaternion(0.100293115f, 0.41208524f, -0.6619038f, 0.61807f),
            new Quaternion(-0.1973789f, 0.0523804f, -0.08199526f, -0.975487f),
            new Quaternion(0.34246868f, 0.03062285f, -0.07844711f, 0.9357476f),
            new Quaternion(0f, 0f, 0f, 1f),
            new Quaternion(-0.48449975f, 0.00005715113f, 0.040353462f, -0.87386024f),
            new Quaternion(0.63654923f, 0.010843963f, 0.023293974f, 0.7708081f),
            new Quaternion(-0.32014728f, 0.01939438f, -0.017154137f, -0.94701403f),
            new Quaternion(0f, 0f, 0f, 1f),
            new Quaternion(-0.57409996f, 0.043818142f, -0.062190797f, -0.81524336f),
            new Quaternion(0.6478911f, 0.0039048637f, 0.012798565f, 0.76161563f),
            new Quaternion(0.34027955f, 0.014340466f, 0.07433759f, 0.9372717f),
            new Quaternion(0f, 0f, 0f, 1f),
            new Quaternion(-0.50663173f, 0.056076217f, -0.07220613f, -0.8573017f),
            new Quaternion(0.6306796f, 0.018390778f, 0.04241183f, 0.77466536f),
            new Quaternion(0.36767668f, 0.03022005f, 0.01782228f, 0.9292918f),
            new Quaternion(0.03493435f, 0.14521988f, -0.19680549f, -0.96899873f),
            new Quaternion(0.41105992f, 0.022083811f, -0.17237884f, 0.89488983f),
            new Quaternion(-0.49810204f, 0.018654997f, -0.07931519f, -0.86328185f),
            new Quaternion(0.47313467f, 0.045185596f, -0.008315616f, 0.8797914f)
        };

        // Verified OpenXR joint rotations from Meta Interaction SDK Key sample (Right Hand, 19 joints)
        private static readonly Quaternion[] UniversalRotateRightRotations = new Quaternion[]
        {
            new Quaternion(0.01435271f, 0.40762725f, -0.5995831f, -0.6885741f),
            new Quaternion(0.2983479f, 0.04336536f, -0.085663654f, 0.94961566f),
            new Quaternion(0.36532685f, -0.028049657f, 0.07495167f, 0.927433f),
            new Quaternion(0f, 0f, 0f, 1f),
            new Quaternion(0.29574436f, 0.03121636f, 0.018879365f, 0.95457035f),
            new Quaternion(0.66911805f, -0.012174034f, -0.02247325f, 0.7427166f),
            new Quaternion(0.32900882f, 0.016616438f, -0.013105047f, 0.9440898f),
            new Quaternion(0f, 0f, 0f, 1f),
            new Quaternion(0.5874709f, 0.075635135f, -0.057793807f, 0.8036276f),
            new Quaternion(-0.7367156f, 0.0053364234f, 0.012343759f, -0.6760692f),
            new Quaternion(0.5357882f, -0.02293185f, -0.08925548f, 0.8393085f),
            new Quaternion(0f, 0f, 0f, 1f),
            new Quaternion(0.65936357f, 0.06627173f, -0.116291486f, 0.7398137f),
            new Quaternion(-0.7087445f, 0.0216501f, 0.04151526f, -0.7039098f),
            new Quaternion(0.55772907f, -0.02690204f, -0.030024195f, 0.8290436f),
            new Quaternion(0.018311786f, 0.14034282f, -0.207036f, 0.9680417f),
            new Quaternion(0.6646412f, 0.020210806f, 0.07268515f, 0.7433441f),
            new Quaternion(0.64303035f, 0.0073546255f, -0.08603767f, 0.760957f),
            new Quaternion(0.49613473f, -0.042328548f, 0.0023430279f, 0.86721003f)
        };

        private static readonly JointFreedom[] UniversalGrabFreedom = new JointFreedom[]
        {
            JointFreedom.Constrained, // Thumb
            JointFreedom.Constrained, // Index
            JointFreedom.Constrained, // Middle
            JointFreedom.Constrained, // Ring
            JointFreedom.Constrained  // Pinky
        };

        private static readonly JointFreedom[] UniversalRotateFreedom = new JointFreedom[]
        {
            JointFreedom.Constrained, // Thumb (precision)
            JointFreedom.Constrained, // Index (precision)
            JointFreedom.Free,        // Middle (support)
            JointFreedom.Free,        // Ring (support)
            JointFreedom.Free         // Pinky (support)
        };

        /// <summary>
        /// Resolves the preset name for display in the Inspector.
        /// </summary>
        public static string GetPresetDisplayName(UniversalPoseType poseType, Handedness handedness)
        {
            string side = handedness == Handedness.Left ? "Left" : "Right";
            string type = poseType == UniversalPoseType.UniversalGrab ? "Universal Grab" : "Universal Rotate";
            return $"{side} {type} Preset";
        }

        /// <summary>
        /// Applies a built-in universal preset (or custom preset asset) to the target HandGrabPose,
        /// automatically mirroring joint rotations if target handedness differs from source handedness.
        /// </summary>
        public static void ApplyPreset(
            HandGrabPose targetGrabPose,
            UniversalPoseType poseType,
            Handedness targetHandedness,
            SpatioHandPosePreset customPreset = null,
            HandPoseObjectAdapter.AdaptationProfile? adaptation = null)
        {
            if (targetGrabPose == null || targetGrabPose.HandPose == null) return;

            HandPose pose = targetGrabPose.HandPose;
            pose.Handedness = targetHandedness;

            Handedness sourceHandedness;
            Quaternion[] sourceRotations;
            JointFreedom[] sourceFreedom;

            if (customPreset != null &&
                customPreset.JointRotations != null &&
                customPreset.JointRotations.Length == FingersMetadata.HAND_JOINT_IDS.Length)
            {
                sourceHandedness = customPreset.SourceHandedness;
                sourceRotations = customPreset.JointRotations;
                sourceFreedom = customPreset.FingersFreedom;
            }
            else if (poseType == UniversalPoseType.UniversalRotate)
            {
                sourceHandedness = Handedness.Right;
                sourceRotations = UniversalRotateRightRotations;
                sourceFreedom = UniversalRotateFreedom;
            }
            else
            {
                sourceHandedness = Handedness.Left;
                sourceRotations = UniversalGrabLeftRotations;
                sourceFreedom = UniversalGrabFreedom;
            }

            // Apply finger freedom
            if (sourceFreedom != null)
            {
                int count = Math.Min(sourceFreedom.Length, pose.FingersFreedom.Length);
                for (int i = 0; i < count; i++)
                {
                    pose.FingersFreedom[i] = sourceFreedom[i];
                }
            }

            // Apply joint rotations with mathematically correct HandMirroring if handedness differs
            bool needsMirror = sourceHandedness != targetHandedness;
            HandMirroring.HandSpace fromSpace = sourceHandedness == Handedness.Left
                ? HandMirroring.LeftHandSpace
                : HandMirroring.RightHandSpace;
            HandMirroring.HandSpace toSpace = targetHandedness == Handedness.Left
                ? HandMirroring.LeftHandSpace
                : HandMirroring.RightHandSpace;

            int jointCount = Math.Min(sourceRotations.Length, pose.JointRotations.Length);
            for (int i = 0; i < jointCount; i++)
            {
                Quaternion rot = sourceRotations[i];
                if (needsMirror)
                {
                    rot = HandMirroring.TransformRotation(rot, fromSpace, toSpace);
                }

                if (adaptation.HasValue)
                {
                    rot = HandPoseObjectAdapter.AdaptJointRotation(i, rot, poseType, adaptation.Value);
                }

                pose.JointRotations[i] = rot;
            }
        }
    }
}
