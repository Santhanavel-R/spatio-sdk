namespace Spatio.Interact
{
    /// <summary>
    /// Universal hand pose categories supported by Spatio Interact.
    /// </summary>
    public enum UniversalPoseType
    {
        /// <summary>
        /// Natural closed-hand gripping pose for small, medium, and large objects.
        /// </summary>
        UniversalGrab = 0,

        /// <summary>
        /// Precision thumb-and-index grip suitable for knobs, dials, valves, and rotation.
        /// </summary>
        UniversalRotate = 1
    }
}
