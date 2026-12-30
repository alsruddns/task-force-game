using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class SandboxPreset
    {
        [Serializable]
        internal struct Supply
        {
            public int slot, quantity;
            public string id;
        }

        public Vector3 position;
        public float yaw;
        public MatchCameraPose camera;
        public double health, energy, stamina;
        public bool affected;
        // Presets saved before weather support omit this field and default to None.
        public WeatherKind weather;
        public Supply[] supplies;
        public SandboxCreatureCheckpoint creature;

        internal bool Valid
        {
            get
            {
                if (!CheckpointNumber.Vector(position) || !float.IsFinite(yaw) || !camera.Usable ||
                    (camera.hasYaw && !float.IsFinite(camera.yaw)) ||
                    !CheckpointNumber.Time(health) || !CheckpointNumber.Time(energy) || !CheckpointNumber.Time(stamina) ||
                    weather is not (WeatherKind.None or WeatherKind.Snow) ||
                    supplies == null || supplies.Length > UnitInventory.GeneralSlots || !creature.Valid) return false;
                int occupied = 0;
                foreach (var item in supplies)
                {
                    if ((uint)item.slot >= UnitInventory.GeneralSlots || item.quantity <= 0 ||
                        string.IsNullOrWhiteSpace(item.id) || (occupied & (1 << item.slot)) != 0) return false;
                    occupied |= 1 << item.slot;
                }
                return true;
            }
        }
    }

    internal enum SandboxPresetResult { Saved, Copied, Loaded, Deleted, InvalidName, DuplicateName, Unavailable, Full }

    internal sealed class SandboxPresetLibrary
    {
        internal const string Key = "taskforce.sandbox-presets.v1";
        internal const int NameLimit = 32;
        private const int Capacity = 32;
        private const int Version = 1;

        [Serializable]
        internal sealed class Entry
        {
            public string name;
            public SandboxPreset settings;
        }

        [Serializable]
        private sealed class FileData
        {
            public int version;
            public Entry[] entries;
        }

        private readonly List<Entry> entries = new();
        private readonly Action<string> persist;
        internal IReadOnlyList<Entry> Entries => entries;
        internal bool Available { get; private set; } = true;

        internal SandboxPresetLibrary(string json = "", Action<string> persist = null)
        {
            this.persist = persist;
            if (json == "") return;
            try
            {
                var file = JsonUtility.FromJson<FileData>(json);
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (file?.version == Version && file.entries != null && file.entries.Length <= Capacity)
                {
                    foreach (var entry in file.entries)
                    {
                        if (entry == null || !ValidName(entry.name) || !names.Add(entry.name) || entry.settings?.Valid != true)
                        {
                            Available = false;
                            return;
                        }
                    }
                    entries.AddRange(file.entries);
                    return;
                }
            }
            catch (ArgumentException) { }
            Available = false;
        }

        internal SandboxPresetResult Add(string name, SandboxPreset settings)
        {
            name = name?.Trim();
            if (!ValidName(name)) return SandboxPresetResult.InvalidName;
            if (!Available || settings?.Valid != true) return SandboxPresetResult.Unavailable;
            if (entries.Exists(entry => StringComparer.OrdinalIgnoreCase.Equals(entry.name, name)))
                return SandboxPresetResult.DuplicateName;
            if (entries.Count >= Capacity) return SandboxPresetResult.Full;
            var next = new List<Entry>(entries) { new() { name = name, settings = settings } };
            return Commit(next) ? SandboxPresetResult.Saved : SandboxPresetResult.Unavailable;
        }

        internal SandboxPresetResult Delete(int index)
        {
            if (!Available || (uint)index >= entries.Count) return SandboxPresetResult.Unavailable;
            var next = new List<Entry>(entries);
            next.RemoveAt(index);
            return Commit(next) ? SandboxPresetResult.Deleted : SandboxPresetResult.Unavailable;
        }

        private bool Commit(List<Entry> next)
        {
            try
            {
                persist?.Invoke(JsonUtility.ToJson(new FileData { version = Version, entries = next.ToArray() }));
            }
            catch (PlayerPrefsException) { return false; }
            entries.Clear();
            entries.AddRange(next);
            return true;
        }

        private static bool ValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > NameLimit || name != name.Trim()) return false;
            foreach (char character in name)
                if (char.IsControl(character)) return false;
            return true;
        }
    }
}
