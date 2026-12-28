using System;
using UnityEngine;

namespace TaskForce.Art.Preview
{
    // Artwork-only data: never defines character stats or weapon behavior.
    [CreateAssetMenu(menuName = "Task Force/Art/Visual item catalog")]
    public sealed class ArtVisualCatalog : ScriptableObject
    {
        public enum Slot { Armor, Held }
        [Serializable] public sealed class Entry
        {
            public string id, rendererPrefix;
            public Slot slot;
        }
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        public void Configure(Entry[] source) { entries = source; }
        public bool TryResolve(string id, Slot slot, out string prefix)
        {
            prefix = null;
            if (string.IsNullOrEmpty(id)) return true;
            foreach (var entry in entries)
                if (entry.id == id && entry.slot == slot) { prefix = entry.rendererPrefix; return !string.IsNullOrEmpty(prefix); }
            return false;
        }
    }
}
