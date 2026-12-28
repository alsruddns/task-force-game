using System;
using UnityEngine;

namespace TaskForce.Rts
{
    public enum AppearanceSlot { Skin, Armor, HeldItem }

    [CreateAssetMenu(menuName = "Task Force/Equipment Appearance Catalog")]
    public sealed class EquipmentAppearanceCatalog : ScriptableObject
    {
        [Serializable]
        internal struct Entry
        {
            public AppearanceSlot slot;
            public string id;
            public Mesh mesh;
            public Material material;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        internal bool TryResolve(AppearanceSlot slot, string id, out Entry resolved)
        {
            resolved = default;
            if (string.IsNullOrEmpty(id) || entries == null) return false;
            bool found = false;
            foreach (var entry in entries)
            {
                if (entry.slot != slot || !string.Equals(entry.id, id, StringComparison.Ordinal)) continue;
                if (found || entry.mesh == null || entry.mesh.subMeshCount != 1 || entry.material == null)
                    return false;
                found = true;
                resolved = entry;
            }
            return found;
        }
    }
}
