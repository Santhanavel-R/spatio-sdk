using System;
using Oculus.Interaction.Input;
using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Serializable preset data for a universal or custom hand pose.
    /// Stores OpenXR joint rotations in FingersMetadata.HAND_JOINT_IDS order.
    /// </summary>
    [CreateAssetMenu(fileName = "SpatioHandPosePreset", menuName = "Spatio/Interact/Hand Pose Preset")]
    public class SpatioHandPosePreset : ScriptableObject
    {
        [SerializeField] private UniversalPoseType poseType = UniversalPoseType.UniversalGrab;
        [SerializeField] private Handedness sourceHandedness = Handedness.Right;
        [SerializeField] private JointFreedom[] fingersFreedom = FingersMetadata.DefaultFingersFreedom();
        [SerializeField] private Quaternion[] jointRotations = new Quaternion[FingersMetadata.HAND_JOINT_IDS.Length];

        public UniversalPoseType PoseType => poseType;
        public Handedness SourceHandedness => sourceHandedness;
        public JointFreedom[] FingersFreedom => fingersFreedom;
        public Quaternion[] JointRotations => jointRotations;

        public void Initialize(
            UniversalPoseType type,
            Handedness handedness,
            JointFreedom[] freedom,
            Quaternion[] rotations)
        {
            poseType = type;
            sourceHandedness = handedness;

            fingersFreedom = new JointFreedom[Constants.NUM_FINGERS];
            if (freedom != null)
            {
                Array.Copy(freedom, fingersFreedom, Math.Min(freedom.Length, Constants.NUM_FINGERS));
            }

            jointRotations = new Quaternion[FingersMetadata.HAND_JOINT_IDS.Length];
            if (rotations != null)
            {
                Array.Copy(rotations, jointRotations, Math.Min(rotations.Length, FingersMetadata.HAND_JOINT_IDS.Length));
            }
        }
    }
}
