using System;
using System.Collections.Generic;
using UnityEngine;

namespace Spatio.Interact
{
    /// <summary>
    /// Database of reusable Hand Pose prefabs (each containing a Meta HandGrabPose).
    /// Add your own pose names and prefabs here to make them selectable in GrabPickable.
    /// </summary>
    [CreateAssetMenu(fileName = "HandPoseDatabase", menuName = "Spatio/Interact/Hand Pose Database")]
    public class SpatioHandPoseDatabase : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [Tooltip("Display name shown in the GrabPickable Hand Pose dropdown.")]
            public string poseName = "New Hand Pose";

            [Tooltip("Prefab containing a HandGrabPose (and optional HandGhost/visuals) to spawn inside Grab Pos.")]
            public GameObject posePrefab;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public Entry GetEntry(int index)
        {
            if (entries == null || index < 0 || index >= entries.Count) return null;
            return entries[index];
        }

        public int IndexOf(string poseName)
        {
            if (entries == null || string.IsNullOrEmpty(poseName)) return -1;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].poseName == poseName)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
