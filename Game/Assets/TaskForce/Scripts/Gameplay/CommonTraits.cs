using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum CommonTrait { None, LastStand, Escape, QuickHands, EnergyCycle, SurvivalInstinct, ResourceRecovery }

    internal sealed class CommonTraitDefinition
    {
        internal readonly CommonTrait Trait;
        internal readonly string Id, LabelKey;
        internal readonly int UnlockExperience;
        internal readonly double Cooldown;

        internal CommonTraitDefinition(CommonTrait trait, string id, int experience, double cooldown = 0)
        {
            Trait = trait;
            Id = id;
            LabelKey = "Trait" + trait;
            UnlockExperience = experience;
            Cooldown = cooldown;
        }
    }

    internal static class CommonTraits
    {
        internal const int Slots = 2;
        internal static readonly System.Collections.Generic.IReadOnlyList<CommonTraitDefinition> Definitions =
            Array.AsReadOnly(new[]
            {
                new CommonTraitDefinition(CommonTrait.LastStand, "last-stand", 250),
                new CommonTraitDefinition(CommonTrait.Escape, "escape", 150, 120),
                new CommonTraitDefinition(CommonTrait.QuickHands, "quick-hands", 150, 60),
                new CommonTraitDefinition(CommonTrait.EnergyCycle, "energy-cycle", 200, 60),
                new CommonTraitDefinition(CommonTrait.SurvivalInstinct, "survival-instinct", 200, 90),
                new CommonTraitDefinition(CommonTrait.ResourceRecovery, "resource-recovery", 100)
            });

        internal static CommonTraitDefinition Find(CommonTrait trait)
        {
            foreach (var definition in Definitions)
                if (definition.Trait == trait) return definition;
            return null;
        }

        internal static string Id(CommonTrait trait) => Find(trait)?.Id ?? "";

        internal static bool TryParse(string text, out CommonTrait trait)
        {
            trait = CommonTrait.None;
            if (string.IsNullOrEmpty(text)) return true;
            foreach (var definition in Definitions)
            {
                if (definition.Id != text) continue;
                trait = definition.Trait;
                return true;
            }
            return false;
        }
    }

    internal sealed class TraitProfile
    {
        internal const string SaveKey = "taskforce.account-common-traits";
        private const int Version = 1;
        private readonly System.Collections.Generic.HashSet<CommonTrait> unlocked = new();
        private bool persist;
        internal int Experience { get; private set; }
        internal bool CanSave { get; private set; } = true;

        [Serializable]
        private sealed class Data
        {
            public int version;
            public int experience;
            public string[] unlocked;
        }

        internal TraitProfile(int experience = 0) => Experience = Math.Max(0, experience);

        internal bool IsUnlocked(CommonTrait trait) => unlocked.Contains(trait);

        internal bool TryPurchase(CommonTrait trait)
        {
            int cost = CommonTraits.Find(trait)?.UnlockExperience ?? 0;
            if (!CanSave || cost <= 0 || Experience < cost || IsUnlocked(trait)) return false;
            Experience -= cost;
            unlocked.Add(trait);
            if (persist)
            {
                PlayerPrefs.SetString(SaveKey, Encode());
                PlayerPrefs.Save();
            }
            return true;
        }

        internal string Encode()
        {
            var ids = new System.Collections.Generic.List<string>();
            foreach (var definition in CommonTraits.Definitions)
                if (IsUnlocked(definition.Trait)) ids.Add(definition.Id);
            return JsonUtility.ToJson(new Data { version = Version, experience = Experience, unlocked = ids.ToArray() });
        }

        internal static TraitProfile Decode(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<Data>(json);
                if (data?.version != Version || data.experience < 0 || data.unlocked == null) return null;
                var profile = new TraitProfile(data.experience);
                foreach (string id in data.unlocked)
                {
                    if (!CommonTraits.TryParse(id, out var trait) || trait == CommonTrait.None || profile.IsUnlocked(trait)) return null;
                    profile.unlocked.Add(trait);
                }
                return profile;
            }
            catch (ArgumentException) { return null; }
        }

        internal static TraitProfile Load()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return new TraitProfile { persist = true };
            return Decode(PlayerPrefs.GetString(SaveKey)) is TraitProfile profile
                ? profile.EnablePersistence() : new TraitProfile { CanSave = false };
        }

        private TraitProfile EnablePersistence()
        {
            persist = true;
            return this;
        }
    }

    internal sealed class TraitRun
    {
        private readonly CommonTrait first, second;
        private readonly System.Collections.Generic.Dictionary<CommonTrait, double> ready = new();
        private bool savedLife;
        private bool wasLow;

        internal TraitRun(CommonTrait first, CommonTrait second)
        {
            this.first = first;
            this.second = second;
        }

        internal bool Equipped(CommonTrait trait) => trait != CommonTrait.None && (trait == first || trait == second);
        internal bool Ready(CommonTrait trait, double now) => Equipped(trait) && Seconds(trait, now) == 0;
        internal double Seconds(CommonTrait trait, double now) =>
            ready.TryGetValue(trait, out double remainingAt) ? Math.Max(0, remainingAt - now) : 0;
        internal bool LastStandUsed => savedLife;

        internal bool TrySpend(CommonTrait trait, double now)
        {
            double cooldown = CommonTraits.Find(trait)?.Cooldown ?? 0;
            if (cooldown <= 0 || !Ready(trait, now)) return false;
            ready[trait] = now + cooldown;
            return true;
        }

        internal bool TrySaveLife()
        {
            if (!Equipped(CommonTrait.LastStand) || savedLife) return false;
            savedLife = true;
            return true;
        }

        internal bool ObserveLowHealth(bool low, bool canRestore, double now)
        {
            bool crossed = low && !wasLow;
            wasLow = low;
            return crossed && canRestore && TrySpend(CommonTrait.Escape, now);
        }

        internal void ResetHealthThreshold() => wasLow = false;
    }
}
