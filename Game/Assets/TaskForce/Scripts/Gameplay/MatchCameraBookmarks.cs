using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    [Serializable]
    internal struct MatchCameraBookmark
    {
        public string name;
        public MatchCameraPose pose;
    }

    internal enum CameraBookmarkResult { Added, Renamed, Updated, Deleted, InvalidName, Duplicate, Full, Unavailable }

    internal sealed class MatchCameraBookmarks
    {
        internal const int Capacity = 5, NameLimit = 24;
        private readonly List<MatchCameraBookmark> entries = new();
        internal IReadOnlyList<MatchCameraBookmark> Entries => entries;

        internal MatchCameraBookmark[] Capture() => entries.ToArray();

        internal void Restore(MatchCameraBookmark[] saved)
        {
            entries.Clear();
            if (saved != null) entries.AddRange(saved);
        }

        internal static bool Valid(MatchCameraBookmark[] saved)
        {
            if (saved == null) return true;
            if (saved.Length > Capacity) return false;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in saved)
                if (!ValidName(entry.name) || !ValidPose(entry.pose) || !names.Add(entry.name)) return false;
            return true;
        }

        internal CameraBookmarkResult Add(string name, MatchCameraPose pose)
        {
            if (entries.Count == Capacity) return CameraBookmarkResult.Full;
            return Set(entries.Count, name, pose, adding: true);
        }

        internal CameraBookmarkResult Rename(int index, string name) => Contains(index)
            ? Set(index, name, entries[index].pose, adding: false) : CameraBookmarkResult.Unavailable;

        internal CameraBookmarkResult UpdatePose(int index, MatchCameraPose pose)
        {
            if (!Contains(index) || !ValidPose(pose)) return CameraBookmarkResult.Unavailable;
            entries[index] = new MatchCameraBookmark { name = entries[index].name, pose = pose };
            return CameraBookmarkResult.Updated;
        }

        internal CameraBookmarkResult Delete(int index)
        {
            if (!Contains(index)) return CameraBookmarkResult.Unavailable;
            entries.RemoveAt(index);
            return CameraBookmarkResult.Deleted;
        }

        private CameraBookmarkResult Set(int index, string name, MatchCameraPose pose, bool adding)
        {
            name = name?.Trim();
            if (!ValidName(name)) return CameraBookmarkResult.InvalidName;
            if (!ValidPose(pose)) return CameraBookmarkResult.Unavailable;
            for (int i = 0; i < entries.Count; i++)
                if (i != index && string.Equals(entries[i].name, name, StringComparison.OrdinalIgnoreCase))
                    return CameraBookmarkResult.Duplicate;
            var entry = new MatchCameraBookmark { name = name, pose = pose };
            if (adding) entries.Add(entry);
            else entries[index] = entry;
            return adding ? CameraBookmarkResult.Added : CameraBookmarkResult.Renamed;
        }

        private bool Contains(int index) => index >= 0 && index < entries.Count;

        private static bool ValidName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > NameLimit || name != name.Trim()) return false;
            foreach (char character in name)
                if (char.IsControl(character)) return false;
            return true;
        }

        private static bool ValidPose(MatchCameraPose pose) => pose.Usable && pose.hasYaw && float.IsFinite(pose.yaw);
    }

    public sealed partial class Encounter
    {
        internal MatchCameraBookmarks CameraBookmarks { get; } = new();
    }
}
