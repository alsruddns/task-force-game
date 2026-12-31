using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed class EncyclopediaKnowledge
    {
        [Serializable]
        private sealed class Saved
        {
            public int version;
            public string[] items, monsters;
        }

        private const int Version = 1;
        private readonly HashSet<string> items = new(StringComparer.Ordinal);
        private readonly HashSet<string> monsters = new(StringComparer.Ordinal);
        private string key;
        private bool dirty;

        internal bool KnowsItem(string id) => items.Contains(id);
        internal bool KnowsMonster(string id) => monsters.Contains(id);
        internal void DiscoverItem(string id)
        {
            if (!string.IsNullOrEmpty(id)) dirty |= items.Add(id);
        }

        internal void DiscoverMonster(string id)
        {
            if (!monsters.Contains(id) && MonsterCatalog.Live.FindEncounterDefinition(id)?.HasEncyclopediaStats == true)
                dirty |= monsters.Add(id);
        }

        internal void Flush()
        {
            if (!dirty) return;
            dirty = false;
            if (key == null) return;
            PlayerPrefs.SetString(key, JsonUtility.ToJson(new Saved
            {
                version = Version,
                items = items.OrderBy(id => id, StringComparer.Ordinal).ToArray(),
                monsters = monsters.OrderBy(id => id, StringComparer.Ordinal).ToArray()
            }));
            PlayerPrefs.Save();
        }

        internal static EncyclopediaKnowledge Open(string key)
        {
            var knowledge = new EncyclopediaKnowledge();
            if (key == null) return knowledge;
            if (PlayerPrefs.HasKey(key))
            {
                Saved saved;
                try { saved = JsonUtility.FromJson<Saved>(PlayerPrefs.GetString(key)); }
                catch (ArgumentException) { return knowledge; }
                if (saved?.version != Version || saved.items == null || saved.monsters == null ||
                    saved.items.Any(string.IsNullOrEmpty) || saved.monsters.Any(string.IsNullOrEmpty)) return knowledge;
                knowledge.items.UnionWith(saved.items);
                knowledge.monsters.UnionWith(saved.monsters);
            }
            knowledge.key = key;
            return knowledge;
        }
    }

    internal sealed partial class TraitProfile
    {
        private EncyclopediaKnowledge encyclopedia;
        internal EncyclopediaKnowledge Encyclopedia =>
            encyclopedia ??= EncyclopediaKnowledge.Open(persistenceKey == null ? null : persistenceKey + ".encyclopedia");
    }

    public sealed partial class Encounter
    {
        private EncyclopediaKnowledge encyclopedia;
        private string encyclopediaAid, encyclopediaCure;

        internal void AttachEncyclopedia(TraitProfile profile, SupplySettings supplies)
        {
            if (profile == null) return;
            encyclopedia = profile.Encyclopedia;
            encyclopediaAid = supplies?.treatment?.id;
            encyclopediaCure = supplies?.infectionCure?.id;
            foreach (var unit in squad)
                TrackEncyclopediaInventory(unit.Inventory);
            encyclopedia.Flush();
        }

        internal void ObserveEncyclopediaInventory(UnitInventory inventory)
        {
            TrackEncyclopediaInventory(inventory);
            encyclopedia?.Flush();
        }

        private void TrackEncyclopediaInventory(UnitInventory inventory)
        {
            if (encyclopedia == null || inventory == null) return;
            foreach (string id in inventory.EncyclopediaItemIds())
                if (id == encyclopediaAid || id == encyclopediaCure || id == "armor.basic" ||
                    InventoryCatalog.FindPickup(id) != null) encyclopedia.DiscoverItem(id);
        }
    }
}
