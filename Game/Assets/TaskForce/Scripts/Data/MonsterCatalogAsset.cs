using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum MonsterHabitat { Ground, Air, Underground }

    [CreateAssetMenu(menuName = "Task Force/Monsters/Catalog")]
    public sealed class MonsterCatalogAsset : ScriptableObject
    {
        [Serializable]
        internal struct Grade
        {
            public int level;
            public float attackInterval;
            public int accuracyPercent, criticalPercent, criticalDamagePercent, injuryPercent, xpHundredths;

            internal bool Valid => level >= 1 && float.IsFinite(attackInterval) && attackInterval > 0 &&
                accuracyPercent is >= 0 and <= 100 && criticalPercent is >= 0 and <= 100 &&
                criticalDamagePercent >= 100 && injuryPercent is >= 0 and <= 100 && xpHundredths >= 0;
        }

        [Serializable]
        internal struct Entry
        {
            public string id, sizeTypeId, defenseTypeId;
            public MonsterHabitat habitat;
            public int grade, health, attackMin, attackMax, defense, criticalDefensePercent;
            public float movementStat;
            public bool useMap01Design;
            // Serialized flag from when the expanded roster was limited to new regular waves.
            public bool regularWaveOnly;
            public int legacyCheckpointHealth;
        }

        [SerializeField] private Grade[] grades;
        [SerializeField] private Entry[] entries;

        internal MonsterCatalog Build() => new(grades, entries);
    }

    internal sealed class MonsterDefinition
    {
        internal readonly string Id, SizeTypeId, DefenseTypeId, LabelKey;
        internal readonly MonsterHabitat Habitat;
        internal readonly MonsterManaProfile ManaProfile;
        internal readonly int Grade, Health;
        private readonly int legacyCheckpointHealth;
        internal readonly float MovementStat, AttackInterval, HealthLossMoveBonus;
        internal readonly double HealthLossMoveDuration, HealthLossReduction, HealthLossReductionThreshold;
        internal readonly MonsterAura NearbyAura;
        internal readonly MonsterDefeatEffect DefeatEffect;
        internal readonly double IdleConcealmentDelay;
        internal readonly float IlluminationSuppressionRadius, ConcealmentRevealRadius;
        internal readonly int SummonCount;
        internal readonly double SummonInterval;
        internal readonly int? Defense;
        internal readonly float? BodyLengthMeters;
        internal readonly float? CriticalDefense;
        internal readonly AttackProfile? Attack;
        internal readonly decimal Experience;
        internal readonly double InjuryChance;
        internal readonly bool ExcludedFromLegacyPools;
        internal bool CanSpawn => Habitat == MonsterHabitat.Ground && Attack.HasValue;
        internal bool CanSpawnRegularWave => CanSpawn || CanSpawnDirectWave;
        internal bool CanSpawnSpecialEvent => Id == Map01MonsterDesignCatalog.SilenceId;
        internal bool CanSpawnFixedTree => Id == Map01MonsterDesignCatalog.InfectedTreeId;
        internal bool HasEncyclopediaStats => CanSpawnRegularWave || CanSpawnSpecialEvent || CanSpawnFixedTree;
        private static readonly Lazy<MonsterDefinition> SilenceEvent = new(() =>
        {
            var design = Map01MonsterDesignCatalog.Silence;
            return CreateExclusiveCreature(design, MonsterCatalog.Live.GradeDefaults(design.Grade).xpHundredths);
        });
        internal static MonsterDefinition SilenceEventCreature => SilenceEvent.Value;
        internal static readonly MonsterDefinition FixedTreeCreature =
            CreateExclusiveCreature(Map01MonsterDesignCatalog.Find(Map01MonsterDesignCatalog.InfectedTreeId));

        private static MonsterDefinition CreateExclusiveCreature(Map01MonsterDesign design, int defaultXpHundredths = 0)
        {
            var entry = new MonsterCatalogAsset.Entry
            {
                id = design.Id, habitat = design.Habitat, grade = design.Grade,
                health = design.Health, movementStat = design.MovementStat.Value,
                sizeTypeId = design.SizeTypeId, defenseTypeId = design.DefenseTypeId
            };
            return new MonsterDefinition(entry, new MonsterCatalogAsset.Grade
            {
                level = design.Grade, xpHundredths = design.Experience is int xp ? xp * 100 : defaultXpHundredths
            }, design);
        }
        internal bool CanSpawnDirectWave => MovementStat > 0 && (Habitat, Grade, Id) is
            (MonsterHabitat.Air, 1, "infected-crow") or (MonsterHabitat.Air, 2, "mutant-bat") or
            (MonsterHabitat.Air, 3, "flying-experiment") or (MonsterHabitat.Air, 4, "storm-wyvern") or
            (MonsterHabitat.Underground, 4, "abyss-worm");
        internal float Speed => MovementStat * Map01Layout.MetersPerSecondPerStat;

        internal bool AcceptsCheckpointMaximum(double maximum) =>
            maximum == Health || (legacyCheckpointHealth > 0 && maximum == legacyCheckpointHealth);

        internal MonsterDefinition(MonsterCatalogAsset.Entry entry, MonsterCatalogAsset.Grade grade,
            Map01MonsterDesign design)
        {
            Id = entry.id;
            LabelKey = "Monster." + Id;
            ManaProfile = MonsterManaProfile.For(Id);
            SizeTypeId = string.IsNullOrWhiteSpace(entry.sizeTypeId) ? null : entry.sizeTypeId;
            DefenseTypeId = string.IsNullOrWhiteSpace(entry.defenseTypeId) ? null : entry.defenseTypeId;
            Habitat = entry.habitat;
            BodyLengthMeters = design?.BodyLengthMeters;
            Grade = grade.level;
            ExcludedFromLegacyPools = entry.regularWaveOnly;
            Health = entry.health;
            MovementStat = entry.movementStat;
            HealthLossMoveBonus = design?.HealthLossMoveBonus ?? 0;
            HealthLossMoveDuration = design?.HealthLossMoveDuration ?? 0;
            HealthLossReduction = design?.HealthLossReduction ?? 0;
            HealthLossReductionThreshold = design?.HealthLossReductionThreshold ?? 1;
            NearbyAura = design?.NearbyAura ?? default;
            DefeatEffect = design?.DefeatEffect ?? default;
            IdleConcealmentDelay = design?.IdleConcealmentDelay ?? 0;
            IlluminationSuppressionRadius = design?.IlluminationSuppressionRadius ?? 0;
            ConcealmentRevealRadius = design?.ConcealmentRevealRadius ?? 0;
            SummonCount = design?.SummonCount ?? 0;
            SummonInterval = design?.SummonInterval ?? 0;
            // The worm's approved interval is display data until its emergence event exists.
            AttackInterval = Id == Map01MonsterDesignCatalog.AbyssWormId
                ? grade.attackInterval : design?.AttackInterval ?? grade.attackInterval;
            legacyCheckpointHealth = entry.legacyCheckpointHealth;
            InjuryChance = grade.injuryPercent / 100d;
            Experience = grade.xpHundredths / 100m;
            Defense = design != null ? design.Defense : Habitat == MonsterHabitat.Ground ? (int?)entry.defense : null;
            CriticalDefense = design != null ? design.CriticalDefensePercent / 100f :
                Habitat == MonsterHabitat.Ground ? (float?)entry.criticalDefensePercent / 100f : null;
            if (Habitat == MonsterHabitat.Ground && !CanSpawnSpecialEvent && !CanSpawnFixedTree)
            {
                Attack = new AttackProfile(entry.attackMin, entry.attackMax, grade.accuracyPercent / 100d,
                    grade.criticalPercent / 100d, grade.criticalDamagePercent / 100d);
            }
        }
    }

    internal sealed class MonsterCatalog
    {
        private static readonly Lazy<MonsterCatalog> Source = new(() =>
        {
            var asset = Resources.Load<MonsterCatalogAsset>("MonsterCatalog");
            if (asset == null) throw new InvalidOperationException("Monster catalog asset is missing.");
            return asset.Build();
        });

        private readonly Dictionary<string, MonsterDefinition> byId = new(StringComparer.Ordinal);
        private readonly Dictionary<int, MonsterCatalogAsset.Grade> byGrade = new();
        internal static MonsterCatalog Live => Source.Value;
        internal IEnumerable<MonsterDefinition> Definitions => byId.Values;
        internal double InjuryChanceForGrade(int grade) => byGrade[grade].injuryPercent / 100d;
        internal MonsterCatalogAsset.Grade GradeDefaults(int grade) => byGrade[grade];
        internal decimal ExperienceForGrade(int grade) => GradeDefaults(grade).xpHundredths / 100m;
        internal MonsterDefinition Find(string id) => id != null && byId.TryGetValue(id, out var value) ? value : null;

        internal MonsterDefinition FindEncounterDefinition(string id) => id switch
        {
            Map01MonsterDesignCatalog.InfectedTreeId => MonsterDefinition.FixedTreeCreature,
            Map01MonsterDesignCatalog.SilenceId => MonsterDefinition.SilenceEventCreature,
            _ => Find(id)
        };

        // Discovery includes authored encounter types that are deliberately outside the wave pool.
        internal IEnumerable<MonsterDefinition> EncyclopediaDefinitions()
        {
            foreach (var definition in Definitions)
                if (!definition.CanSpawnFixedTree && !definition.CanSpawnSpecialEvent) yield return definition;
            yield return MonsterDefinition.FixedTreeCreature;
            yield return MonsterDefinition.SilenceEventCreature;
        }

        internal MonsterCatalog(MonsterCatalogAsset.Grade[] grades, MonsterCatalogAsset.Entry[] entries)
        {
            if (grades == null || grades.Length == 0 || entries == null || entries.Length == 0)
                throw new InvalidOperationException("Monster grades and definitions are required.");
            foreach (var grade in grades)
                if (!grade.Valid || !byGrade.TryAdd(grade.level, grade))
                    throw new InvalidOperationException($"Invalid or duplicate monster grade {grade.level}.");

            foreach (var registered in entries)
            {
                var entry = registered;
                if (!byGrade.TryGetValue(entry.grade, out var grade))
                    throw new InvalidOperationException($"Unknown grade for monster definition '{entry.id}'.");

                var design = entry.useMap01Design ? ApplyMap01Design(ref entry) : null;
                if (!ValidId(entry.id) || !ValidOptionalId(entry.sizeTypeId) || !ValidOptionalId(entry.defenseTypeId) ||
                    entry.health <= 0 || !float.IsFinite(entry.movementStat) || entry.movementStat <= 0 ||
                    entry.habitat is not (MonsterHabitat.Ground or MonsterHabitat.Air or MonsterHabitat.Underground) ||
                    (entry.habitat == MonsterHabitat.Ground && (entry.attackMin <= 0 || entry.attackMax < entry.attackMin ||
                        entry.defense < 0 || entry.criticalDefensePercent is < 0 or > 100)) ||
                    !byId.TryAdd(entry.id, new MonsterDefinition(entry, grade, design)))
                    throw new InvalidOperationException($"Invalid or duplicate monster definition '{entry.id}'.");
            }
        }

        private static Map01MonsterDesign ApplyMap01Design(ref MonsterCatalogAsset.Entry entry)
        {
            var design = Map01MonsterDesignCatalog.Find(entry.id);
            if (design == null || design.Habitat != entry.habitat || design.Grade != entry.grade ||
                design.Stationary || design.ProvisionalHealth || !design.MovementStat.HasValue ||
                (entry.habitat == MonsterHabitat.Ground && (!design.Defense.HasValue ||
                    !design.CriticalDefensePercent.HasValue || !design.AttackMin.HasValue ||
                    !design.AttackMax.HasValue || !design.AttackInterval.HasValue)) ||
                entry.legacyCheckpointHealth < 0 || entry.legacyCheckpointHealth > design.Health)
                throw new InvalidOperationException($"Incomplete or incompatible Map01 design for monster '{entry.id}'.");

            entry.health = design.Health;
            entry.movementStat = design.MovementStat.Value;
            if (entry.habitat == MonsterHabitat.Ground)
            {
                entry.defense = design.Defense.Value;
                entry.criticalDefensePercent = design.CriticalDefensePercent.Value;
                entry.attackMin = design.AttackMin.Value;
                entry.attackMax = design.AttackMax.Value;
            }
            entry.sizeTypeId = design.SizeTypeId;
            entry.defenseTypeId = design.DefenseTypeId;
            return design;
        }

        private static bool ValidOptionalId(string id) => string.IsNullOrEmpty(id) || ValidId(id);
        internal static bool ValidId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (char c in id)
                if (c is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '-')) return false;
            return true;
        }
    }
}
