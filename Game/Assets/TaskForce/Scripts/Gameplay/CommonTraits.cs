using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum CommonTrait
    {
        None, LastStand, Escape, QuickHands, EnergyCycle, SurvivalInstinct, ResourceRecovery,
        CombatInstinct, HealingCharges, Bandolier, RiotStun, JavelinEfficiency, EfficientRadar,
        FocusRecharge, EngineerRebuild, RadioSupportEnergy,
        Vaccine, CartridgeCapacity, Physical, EnergyStorage, EnergyCirculation, LongMarch, NightOwl, WeatherAdaptation,
        SteelHeart, CombatSense, GiantSlayer, CoolJudgment, FieldMedic, SupplyManagement, ExplosiveAffinity,
        Adrenaline, Marksman, LuckyDraw, AirborneTraining, InitialSupplies, Rookie
    }

    internal enum TraitClearDifficulty { Unspecified, Hell }

    internal readonly struct TraitClearResult
    {
        internal readonly string Role;
        internal readonly TraitClearDifficulty Difficulty;
        internal readonly bool Cleared;

        internal TraitClearResult(string role, TraitClearDifficulty difficulty, bool cleared)
        {
            Role = role;
            Difficulty = difficulty;
            Cleared = cleared;
        }
    }

    internal readonly struct SupportChargeOverride
    {
        private readonly int minimum;
        private readonly string skillId;

        internal SupportChargeOverride(int minimum, string skillId = null)
        {
            this.minimum = minimum;
            this.skillId = skillId;
        }

        internal int Apply(SkillDefinition skill, int charges) =>
            minimum > 0 && skill?.IsHealing == true && (skillId == null || skill.Id == skillId)
                ? Math.Max(charges, minimum) : charges;
    }

    internal sealed class CommonTraitDefinition
    {
        internal readonly CommonTrait Trait;
        internal readonly string Id, LabelKey, RequiredRole;
        internal readonly bool RuntimeAvailable;
        internal readonly SupportChargeOverride SupportCharges;
        internal bool RequiresHellClear => RequiredRole != null;
        internal bool Fits(string role) => RequiredRole == null || RequiredRole == role;
        internal readonly int UnlockExperience;
        private readonly double cooldown;
        internal double Cooldown => Trait switch
        {
            CommonTrait.Escape => ApprovedCommonTraits.Value(Trait, 2),
            CommonTrait.EnergyCycle => ApprovedCommonTraits.Value(Trait, 1),
            _ => cooldown
        };

        internal CommonTraitDefinition(CommonTrait trait, string id, int experience = 0, double cooldown = 0,
            string requiredRole = null, bool runtimeAvailable = true, SupportChargeOverride supportCharges = default)
        {
            Trait = trait;
            Id = id;
            LabelKey = "Trait" + trait;
            UnlockExperience = experience;
            this.cooldown = cooldown;
            RequiredRole = requiredRole;
            RuntimeAvailable = runtimeAvailable;
            SupportCharges = supportCharges;
        }
    }

    internal static class CommonTraits
    {
        internal const int Slots = 2;
        internal const int PanelRows = 7;
        internal const int FocusDefeatRechargeReductionSeconds = 10;
        internal const int RadioSupportRecovery = 15;
        internal static readonly System.Collections.Generic.IReadOnlyList<CommonTraitDefinition> Definitions =
            Array.AsReadOnly(new[]
            {
                new CommonTraitDefinition(CommonTrait.Rookie, "rookie"),
                new CommonTraitDefinition(CommonTrait.LastStand, "last-stand", 250),
                new CommonTraitDefinition(CommonTrait.Escape, "escape", 150),
                new CommonTraitDefinition(CommonTrait.QuickHands, "quick-hands", 150, 60),
                new CommonTraitDefinition(CommonTrait.EnergyCycle, "energy-cycle", 200),
                new CommonTraitDefinition(CommonTrait.SurvivalInstinct, "survival-instinct", 200, 90),
                new CommonTraitDefinition(CommonTrait.ResourceRecovery, "resource-recovery", 100),
                new CommonTraitDefinition(CommonTrait.CombatInstinct, "rifle-combat-instinct", requiredRole: ClassSkills.Rifleman),
                new CommonTraitDefinition(CommonTrait.HealingCharges, "medic-healing-charges", requiredRole: ClassSkills.Medic,
                    supportCharges: new SupportChargeOverride(2)),
                new CommonTraitDefinition(CommonTrait.Bandolier, "machine-bandolier", requiredRole: ClassSkills.MachineGunner),
                new CommonTraitDefinition(CommonTrait.RiotStun, "riot-stun", requiredRole: ClassSkills.Riot),
                new CommonTraitDefinition(CommonTrait.JavelinEfficiency, "javelin-efficiency", requiredRole: "javelin"),
                new CommonTraitDefinition(CommonTrait.EfficientRadar, "scout-efficient-radar", requiredRole: ClassSkills.Scout),
                new CommonTraitDefinition(CommonTrait.FocusRecharge, "sniper-focus-recharge", requiredRole: ClassSkills.Sniper, runtimeAvailable: false),
                new CommonTraitDefinition(CommonTrait.EngineerRebuild, "engineer-rebuild", requiredRole: ClassSkills.Engineer),
                new CommonTraitDefinition(CommonTrait.RadioSupportEnergy, "radio-support-energy", requiredRole: ClassSkills.Radio, runtimeAvailable: false)
            });

        private static readonly Lazy<System.Collections.Generic.Dictionary<CommonTrait, CommonTraitDefinition>> DevelopmentCatalog =
            new(() =>
            {
                var result = new System.Collections.Generic.Dictionary<CommonTrait, CommonTraitDefinition>();
                foreach (var entry in ApprovedCommonTraits.Entries)
                {
                    var legacy = FindLegacy(entry.Trait);
                    if (legacy != null && legacy.Id != entry.id)
                        throw new InvalidOperationException("An approved trait changed its stable ID: " + entry.id);
                    foreach (var definition in Definitions)
                        if (definition.Id == entry.id && definition.Trait != entry.Trait)
                            throw new InvalidOperationException("Duplicate trait ID: " + entry.id);
                    result.Add(entry.Trait, legacy ?? new CommonTraitDefinition(entry.Trait, entry.id, runtimeAvailable: false));
                }
                return result;
            });

        private static CommonTraitDefinition FindLegacy(CommonTrait trait)
        {
            foreach (var definition in Definitions)
                if (definition.Trait == trait) return definition;
            return null;
        }

        internal static CommonTraitDefinition Find(CommonTrait trait) => FindLegacy(trait) ??
            (trait != CommonTrait.None && DevelopmentCatalog.Value.TryGetValue(trait, out var definition) ? definition : null);

        internal static int CopyTraitPage(System.Collections.Generic.IReadOnlyList<CommonTraitDefinition> definitions,
            string role, int page, CommonTraitDefinition[] rows)
        {
            Array.Clear(rows, 0, rows.Length);
            int count = 0;
            int start = page * rows.Length;
            foreach (var definition in definitions)
            {
                if (!definition.Fits(role)) continue;
                int row = count++ - start;
                if ((uint)row < rows.Length) rows[row] = definition;
            }
            return Math.Max(1, (count + rows.Length - 1) / rows.Length);
        }

        internal static bool ValidLoadout(string role, CommonTrait first, CommonTrait second, bool development = false)
        {
            if (first != CommonTrait.None && first == second) return false;
            var firstDefinition = Find(first);
            var secondDefinition = Find(second);
            return Available(first, firstDefinition) && Available(second, secondDefinition) &&
                (firstDefinition?.RequiredRole == null || secondDefinition?.RequiredRole == null);

            bool Available(CommonTrait trait, CommonTraitDefinition definition) => trait == CommonTrait.None ||
                (definition?.Fits(role) == true && (definition.RuntimeAvailable ||
                    (development && ApprovedCommonTraits.Find(trait)?.active == true)));
        }

        internal static bool IsIsolatedMatchTrait(CommonTrait trait) => trait is
            CommonTrait.WeatherAdaptation or CommonTrait.NightOwl or CommonTrait.SupplyManagement or CommonTrait.Physical or
            CommonTrait.EnergyCirculation or CommonTrait.LongMarch or CommonTrait.SteelHeart or CommonTrait.Vaccine or
            CommonTrait.CoolJudgment or CommonTrait.InitialSupplies or CommonTrait.FieldMedic or CommonTrait.AirborneTraining or
            CommonTrait.LastStand or CommonTrait.Escape or CommonTrait.EnergyCycle or CommonTrait.ExplosiveAffinity or
            CommonTrait.GiantSlayer or CommonTrait.LuckyDraw or CommonTrait.CartridgeCapacity or CommonTrait.Marksman or
            CommonTrait.Rookie;

        internal static string Id(CommonTrait trait) => Find(trait)?.Id ?? "";

        internal static bool TryParse(string text, out CommonTrait trait, bool development = false)
        {
            trait = CommonTrait.None;
            if (string.IsNullOrEmpty(text)) return true;
            foreach (var definition in Definitions)
            {
                if (definition.Id != text) continue;
                trait = definition.Trait;
                return true;
            }
            if (development)
                foreach (var definition in DevelopmentCatalog.Value.Values)
                {
                    if (definition.Id != text) continue;
                    trait = definition.Trait;
                    return true;
                }
            return false;
        }
    }

    internal sealed partial class TraitProfile
    {
        internal const string SaveKey = "taskforce.account-common-traits";
        internal const int UnlockGoalLimit = 3;
        internal const string RoleGoalPrefix = "role:", TraitGoalPrefix = "trait:", SkinGoalPrefix = "skin:";
        private readonly System.Collections.Generic.List<string> unlockGoals = new(UnlockGoalLimit);
        internal System.Collections.Generic.IReadOnlyList<string> UnlockGoals => unlockGoals;
        private const int Version = 2;
        private readonly System.Collections.Generic.HashSet<CommonTrait> unlocked = new();
        private readonly System.Collections.Generic.HashSet<string> unlockedRoles = new(StringComparer.Ordinal);
        private string persistenceKey;
        internal bool IsRegularProfile => persistenceKey == SaveKey;
        internal int Experience { get; private set; }
        internal bool CanSave { get; private set; } = true;

        [Serializable]
        private sealed class Data
        {
            public int version;
            public int experience;
            public string[] unlocked;
            public string[] unlockedRoles;
            public string[] unlockGoals;
            public long fractionalExperience;
            public SurvivalSettlement[] matchHistory;
        }

        internal TraitProfile(int experience = 0) => Experience = Math.Max(0, experience);

        internal bool HasRole(FormationSettings.Role role) => role != null &&
            (role.unlockExperience == 0 || unlockedRoles.Contains(role.id));

        internal bool TryPurchaseRole(FormationSettings.Role role)
        {
            if (!CanSave || role == null || role.unlockExperience <= 0 || Experience < role.unlockExperience ||
                !MatchCoreRules.HasRole(role.id) || !unlockedRoles.Add(role.id)) return false;
            Experience -= role.unlockExperience;
            SaveIfPersistent();
            return true;
        }

        internal bool IsUnlocked(CommonTrait trait) => trait == CommonTrait.Rookie || unlocked.Contains(trait);

        internal bool PinRoleGoal(FormationSettings.Role role) =>
            role != null && role.unlockExperience > 0 && MatchCoreRules.HasRole(role.id) &&
            PinUnlockGoal(RoleGoalPrefix + role.id);

        internal bool PinTraitGoal(CommonTrait trait)
        {
            var definition = CommonTraits.Find(trait);
            return definition != null && (definition.RequiresHellClear || definition.UnlockExperience > 0) &&
                PinUnlockGoal(TraitGoalPrefix + definition.Id);
        }

        private bool PinUnlockGoal(string id)
        {
            if (!CanSave || unlockGoals.Count >= UnlockGoalLimit || unlockGoals.Contains(id)) return false;
            unlockGoals.Add(id);
            SaveIfPersistent();
            return true;
        }

        internal bool RemoveUnlockGoal(string id)
        {
            if (!CanSave || !unlockGoals.Remove(id)) return false;
            SaveIfPersistent();
            return true;
        }

        private void RestoreUnlockGoals(string[] saved)
        {
            foreach (string id in saved ?? Array.Empty<string>())
            {
                if (unlockGoals.Count == UnlockGoalLimit) return;
                if (string.IsNullOrWhiteSpace(id) || id.Length > 80 || unlockGoals.Contains(id)) continue;
                int separator = id.IndexOf(':');
                if (separator < 0 || separator == id.Length - 1 ||
                    id.Substring(0, separator + 1) is not (RoleGoalPrefix or TraitGoalPrefix or SkinGoalPrefix)) continue;
                unlockGoals.Add(id);
            }
        }

        internal bool TryPurchase(CommonTrait trait)
        {
            int cost = CommonTraits.Find(trait)?.UnlockExperience ?? 0;
            if (!CanSave || cost <= 0 || Experience < cost || IsUnlocked(trait)) return false;
            Experience -= cost;
            unlocked.Add(trait);
            SaveIfPersistent();
            return true;
        }

        internal bool RecordRoleClear(TraitClearResult result)
        {
            if (!TryRecordRoleClear(result, out _)) return false;
            SaveIfPersistent();
            return true;
        }

        private bool TryRecordRoleClear(TraitClearResult result, out CommonTrait unlockedTrait)
        {
            unlockedTrait = CommonTrait.None;
            if (!CanSave || !result.Cleared || result.Difficulty != TraitClearDifficulty.Hell ||
                string.IsNullOrWhiteSpace(result.Role)) return false;
            foreach (var definition in CommonTraits.Definitions)
            {
                if (definition.RequiredRole != result.Role || !unlocked.Add(definition.Trait)) continue;
                unlockedTrait = definition.Trait;
                return true;
            }
            return false;
        }

        private void SaveIfPersistent()
        {
            if (persistenceKey == null) return;
            PlayerPrefs.SetString(persistenceKey, Encode());
            PlayerPrefs.Save();
        }

        internal string Encode()
        {
            var ids = new System.Collections.Generic.List<string>();
            foreach (var definition in CommonTraits.Definitions)
                if (unlocked.Contains(definition.Trait)) ids.Add(definition.Id);
            return JsonUtility.ToJson(new Data
            {
                version = Version, experience = Experience, unlocked = ids.ToArray(),
                unlockedRoles = new System.Collections.Generic.List<string>(unlockedRoles).ToArray(),
                fractionalExperience = fractionalExperience, matchHistory = history.ToArray(),
                unlockGoals = unlockGoals.ToArray()
            });
        }

        internal static TraitProfile Decode(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<Data>(json);
                if (data == null || data.version is not (1 or Version) || data.experience < 0 || data.unlocked == null) return null;
                var profile = new TraitProfile(data.experience);
                foreach (string id in data.unlocked)
                {
                    if (!CommonTraits.TryParse(id, out var trait) || trait == CommonTrait.None ||
                        !profile.unlocked.Add(trait)) return null;
                }
                if (data.version == Version)
                {
                    foreach (string role in data.unlockedRoles ?? Array.Empty<string>())
                        if (string.IsNullOrEmpty(role) || !MatchCoreRules.HasRole(role) || !profile.unlockedRoles.Add(role)) return null;
                    if (data.fractionalExperience < 0 || data.fractionalExperience >= SurvivalRewards.UnitsPerExperience ||
                        !profile.RestoreSettlements(data.matchHistory)) return null;
                    profile.fractionalExperience = data.fractionalExperience;
                    profile.RestoreUnlockGoals(data.unlockGoals);
                }
                return profile;
            }
            catch (ArgumentException) { return null; }
        }

        internal static TraitProfile Load(string key = SaveKey)
        {
            if (!PlayerPrefs.HasKey(key)) return new TraitProfile { persistenceKey = key };
            var profile = Decode(PlayerPrefs.GetString(key));
            if (profile == null) return new TraitProfile { CanSave = false };
            profile.persistenceKey = key;
            return profile;
        }
    }

    internal readonly struct SupportEnergyQuote
    {
        private readonly TraitRun discountedRun;
        private readonly double now;
        internal int Cost { get; }

        internal SupportEnergyQuote(int cost, TraitRun run = null, double now = 0)
        {
            this.now = now;
            discountedRun = cost > 0 && run?.Ready(CommonTrait.EnergyCycle, now) == true ? run : null;
            Cost = discountedRun == null ? cost :
                (int)Math.Ceiling(cost * (double)ApprovedCommonTraits.Value(CommonTrait.EnergyCycle, 0) / 100);
        }

        internal void Commit() => discountedRun?.TrySpend(CommonTrait.EnergyCycle, now);
    }

    internal sealed class TraitRun
    {
        private readonly CommonTrait first, second;
        private readonly System.Collections.Generic.Dictionary<CommonTrait, (double ReadyAt, double Duration)> ready = new();
        private bool savedLife;
        private SupportEffectWindow lastStandBuff;
        private LastStandTuning lastStandTuning;
        internal static double LastStandSurvivalHealth => ApprovedCommonTraits.Value(CommonTrait.LastStand, 0);
        private int combatInstinctStacks;
        private double combatInstinctExpires;
        private bool wasLow;

        private readonly float[][] passiveValues = new float[CommonTraits.Slots][];

        internal float EquippedBalanceValue(CommonTrait trait, int index)
        {
            if (!Equipped(trait)) return 0;
            var values = passiveValues[trait == first ? 0 : 1];
            return values != null ? values[index] : ApprovedCommonTraits.Value(trait, index);
        }

        internal string PassiveDescription(int slot, bool korean)
        {
            var trait = At(slot);
            return passiveValues[slot] != null || trait is CommonTrait.AirborneTraining or CommonTrait.Vaccine
                ? ApprovedCommonTraits.Find(trait).Details(korean, passiveValues[slot]) : null;
        }

        private static int PassiveValueCount(CommonTrait trait) => trait switch
        {
            CommonTrait.WeatherAdaptation or CommonTrait.SupplyManagement => 1,
            CommonTrait.Physical or CommonTrait.EnergyCirculation or CommonTrait.LongMarch => 2,
            CommonTrait.SteelHeart or CommonTrait.Rookie => 3,
            CommonTrait.FieldMedic => 4,
            _ => 0
        };

        // These values predate per-member passive snapshots.
        private static float[] LegacyPassiveValues(CommonTrait trait) => trait switch
        {
            CommonTrait.WeatherAdaptation => new[] { 100f },
            CommonTrait.SupplyManagement => new[] { 1f },
            CommonTrait.Physical => new[] { 50f, .075f },
            CommonTrait.EnergyCirculation => new[] { .5f, 100f },
            CommonTrait.LongMarch => new[] { 30f, .5f },
            CommonTrait.SteelHeart => new[] { 30f, 30f, .5f },
            CommonTrait.FieldMedic => new[] { 25f, 50f, 20f, 30f },
            CommonTrait.Rookie => (float[])ApprovedCommonTraits.Find(CommonTrait.Rookie).values.Clone(),
            _ => null
        };

        private static bool ValidPassiveValues(CommonTrait trait, float[] values)
        {
            int count = PassiveValueCount(trait);
            if (count == 0 || values?.Length != count ||
                values.Any(value => !float.IsFinite(value) || value < 0 || value > int.MaxValue / 4)) return false;
            return trait switch
            {
                CommonTrait.WeatherAdaptation => values[0] <= 100,
                CommonTrait.Rookie => values[1] >= 1 && values[1] == MathF.Truncate(values[1]) && values[2] <= 100,
                CommonTrait.EnergyCirculation or CommonTrait.SteelHeart or CommonTrait.FieldMedic =>
                    values[1] == MathF.Truncate(values[1]),
                CommonTrait.Physical or CommonTrait.SupplyManagement => values[0] == MathF.Truncate(values[0]),
                _ => true
            };
        }

        private bool RestorePassiveValues(PassiveTraitCheckpoint[] saved)
        {
            if (saved == null || saved.Length == 0)
            {
                for (int slot = 0; slot < CommonTraits.Slots; slot++)
                    passiveValues[slot] = LegacyPassiveValues(At(slot));
                return true;
            }
            int index = 0;
            for (int slot = 0; slot < CommonTraits.Slots; slot++)
            {
                var trait = At(slot);
                if (passiveValues[slot] == null) continue;
                string id = CommonTraits.Id(trait);
                if (index == saved.Length || saved[index].id != id)
                {
                    // Older saves can contain other passive rows without a Field Medic snapshot.
                    if (trait != CommonTrait.FieldMedic) return false;
                    passiveValues[slot] = LegacyPassiveValues(trait);
                    continue;
                }
                var row = saved[index++];
                if (!ValidPassiveValues(trait, row.values)) return false;
                passiveValues[slot] = (float[])row.values.Clone();
            }
            return index == saved.Length;
        }

        internal decimal RookieExperienceBonus => (decimal)EquippedBalanceValue(CommonTrait.Rookie, 0) / 100m;
        internal int RookieExperienceLastLevel => (int)EquippedBalanceValue(CommonTrait.Rookie, 1);
        internal double RookieDamageFactor => 1 - EquippedBalanceValue(CommonTrait.Rookie, 2) / 100d;

        internal float WeatherResistance => EquippedBalanceValue(CommonTrait.WeatherAdaptation, 0) / 100;
        internal float NightExplorationSight => EquippedBalanceValue(CommonTrait.NightOwl, 0);
        internal int HealthCapacityBonus => (int)(EquippedBalanceValue(CommonTrait.Physical, 0) +
            EquippedBalanceValue(CommonTrait.SteelHeart, 1));
        internal int EnergyCapacityBonus => (int)EquippedBalanceValue(CommonTrait.EnergyCirculation, 1);
        internal float ShieldCapacityBonus => EquippedBalanceValue(CommonTrait.SteelHeart, 0);
        internal float StaminaCapacityBonus => EquippedBalanceValue(CommonTrait.LongMarch, 0);
        internal int SupplyStackBonus => (int)EquippedBalanceValue(CommonTrait.SupplyManagement, 0);
        internal double SupportCooldownMultiplier => 1 - EquippedBalanceValue(CommonTrait.CoolJudgment, 0) / 100d;

        internal int SupportChargesFor(string role, SkillDefinition skill, int charges)
        {
            if (skill?.IsHealing != true) return charges;
            for (int slot = 0; slot < CommonTraits.Slots; slot++)
            {
                var definition = CommonTraits.Find(At(slot));
                if (definition?.RuntimeAvailable == true && definition.Fits(role))
                    charges = definition.SupportCharges.Apply(skill, charges);
            }
            return charges;
        }

        internal TraitRun(CommonTrait first, CommonTrait second)
        {
            this.first = first;
            this.second = second;
            for (int slot = 0; slot < CommonTraits.Slots; slot++)
            {
                var trait = At(slot);
                if (PassiveValueCount(trait) == 0) continue;
                var values = ApprovedCommonTraits.Find(trait).values;
                if (!ValidPassiveValues(trait, values))
                    throw new InvalidOperationException($"Invalid passive trait balance: {trait}.");
                passiveValues[slot] = (float[])values.Clone();
            }
        }

        internal TraitCheckpoint CaptureTraits(double now) => new()
        {
            equipped = new[] { CommonTraits.Id(first), CommonTraits.Id(second) },
            cooldowns = new[] { Seconds(first, now), Seconds(second, now) },
            passiveValues = Enumerable.Range(0, CommonTraits.Slots).Where(slot => passiveValues[slot] != null)
                .Select(slot => new PassiveTraitCheckpoint
                {
                    id = CommonTraits.Id(At(slot)), values = (float[])passiveValues[slot].Clone()
                }).ToArray(),
            cooldownDurations = new[] { ActiveCooldownDuration(first, now), ActiveCooldownDuration(second, now) },
            lastStand = savedLife, wasLow = wasLow,
            instinctStacks = now < combatInstinctExpires ? combatInstinctStacks : 0,
            instinctRemaining = CheckpointNumber.Remaining(combatInstinctExpires, now),
            developmentLastStandRemaining = lastStandBuff.Remaining(now),
            lastStandTuning = lastStandBuff.IsActive(now) ? lastStandTuning : default
        };

        internal static TraitRun FromCheckpoint(TraitCheckpoint saved, string role, double now, bool development = false)
        {
            if (saved?.equipped?.Length != CommonTraits.Slots || saved.cooldowns?.Length != CommonTraits.Slots ||
                !CommonTraits.TryParse(saved.equipped[0], out var first, development) ||
                !CommonTraits.TryParse(saved.equipped[1], out var second, development) ||
                !CommonTraits.ValidLoadout(role, first, second, development) || saved.instinctStacks is < 0 or > 50 ||
                !CheckpointNumber.Time(saved.instinctRemaining) ||
                !CheckpointNumber.Time(saved.developmentLastStandRemaining) ||
                (saved.cooldownDurations != null && saved.cooldownDurations.Length != CommonTraits.Slots)) return null;
            double lastStandRemaining = saved.developmentLastStandRemaining;
            var tuning = saved.lastStandTuning.Present ? saved.lastStandTuning : LastStandTuning.Legacy;
            if (lastStandRemaining > 0 ? !saved.lastStand || !tuning.ValidFor(lastStandRemaining) : saved.lastStandTuning.Present)
                return null;
            var run = new TraitRun(first, second);
            if (!run.RestorePassiveValues(saved.passiveValues)) return null;
            if ((saved.lastStand && !run.Equipped(CommonTrait.LastStand)) ||
                (saved.instinctStacks != 0 && !run.Equipped(CommonTrait.CombatInstinct))) return null;
            for (int slot = 0; slot < CommonTraits.Slots; slot++)
            {
                var trait = slot == 0 ? first : second;
                var definition = CommonTraits.Find(trait);
                double cd = saved.cooldowns[slot];
                double limit = definition?.Cooldown ?? 0;
                bool configurable = trait is CommonTrait.Escape or CommonTrait.EnergyCycle;
                double legacyMinimum = trait == CommonTrait.Escape ? 120 : trait == CommonTrait.EnergyCycle ? 60 : 0;
                double duration = saved.cooldownDurations?[slot] ?? (cd > 0 ? Math.Max(limit, legacyMinimum) : 0);
                if (!CheckpointNumber.Time(cd) || !CheckpointNumber.Time(duration) || cd > duration + .000001 ||
                    (cd == 0 && duration != 0) || (!configurable && duration > limit)) return null;
                if (cd > 0) run.ready[trait] = (now + cd, duration);
            }
            run.savedLife = saved.lastStand;
            run.lastStandBuff = SupportEffectWindow.Restore(now, lastStandRemaining);
            run.lastStandTuning = lastStandRemaining > 0 ? tuning : default;
            run.wasLow = saved.wasLow;
            run.combatInstinctStacks = saved.instinctStacks;
            run.combatInstinctExpires = CheckpointNumber.Deadline(saved.instinctRemaining, now);
            return run;
        }

        internal CommonTrait At(int slot) => slot == 0 ? first : second;

        internal bool Equipped(CommonTrait trait) => trait != CommonTrait.None && (trait == first || trait == second);
        internal bool Ready(CommonTrait trait, double now) => Equipped(trait) && Seconds(trait, now) == 0;
        internal double Seconds(CommonTrait trait, double now) =>
            ready.TryGetValue(trait, out var cooldown) ? Math.Max(0, cooldown.ReadyAt - now) : 0;

        private double ActiveCooldownDuration(CommonTrait trait, double now) =>
            ready.TryGetValue(trait, out var cooldown) && now < cooldown.ReadyAt ? cooldown.Duration : 0;
        internal bool LastStandUsed => savedLife;
        internal double LastStandRemaining(double now) => lastStandBuff.Remaining(now);

        internal bool TrySpend(CommonTrait trait, double now)
        {
            double cooldown = CommonTraits.Find(trait)?.Cooldown ?? 0;
            if (cooldown <= 0 || !Ready(trait, now)) return false;
            ready[trait] = (now + cooldown, cooldown);
            return true;
        }

        internal bool TrySaveLife(double now)
        {
            if (!Equipped(CommonTrait.LastStand) || savedLife) return false;
            savedLife = true;
            lastStandTuning = ApprovedCommonTraits.LastStandEffect;
            lastStandBuff = SupportEffectWindow.Start(now, lastStandTuning.duration);
            return true;
        }

        internal float LastStandMove(double now) =>
            lastStandBuff.IsActive(now) ? lastStandTuning.movement : 0;

        internal double LastStandRecoveryRate(double now) =>
            lastStandBuff.IsActive(now) ? lastStandTuning.recovery : 0;

        internal double LastStandRecoveryDuring(double start, double end) =>
            lastStandBuff.ExpiresAt > 0 && lastStandBuff.ExpiresAt > start
            ? lastStandBuff.RecoveryDuring(start, end, lastStandTuning.duration, lastStandTuning.recovery)
            : 0;

        internal bool ExpireLastStand(double now)
        {
            if (lastStandBuff.ExpiresAt == 0 || lastStandBuff.IsActive(now)) return false;
            ClearLastStandBuff();
            return true;
        }

        internal void ClearLastStandBuff()
        {
            lastStandBuff = default;
            lastStandTuning = default;
        }

        internal bool ObserveLowHealth(bool low, bool canRestore, double now)
        {
            bool crossed = low && !wasLow;
            wasLow = low;
            return crossed && canRestore && TrySpend(CommonTrait.Escape, now);
        }

        internal void ResetHealthThreshold() => wasLow = false;

        internal void RecordCombatInstinctDefeat(double now)
        {
            if (!Equipped(CommonTrait.CombatInstinct)) return;
            combatInstinctStacks = Math.Min(50, now >= combatInstinctExpires ? 1 : combatInstinctStacks + 1);
            combatInstinctExpires = now + 60;
        }

        internal float CombatInstinctBonus(double now) => now < combatInstinctExpires ? combatInstinctStacks * .01f : 0;
        internal void ClearCombatInstinct() => combatInstinctExpires = 0;
    }
}
