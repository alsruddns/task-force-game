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
        }

        [SerializeField] private Grade[] grades;
        [SerializeField] private Entry[] entries;

        internal MonsterCatalog Build() => new(grades, entries);
    }

    internal sealed class MonsterDefinition
    {
        internal readonly string Id, SizeTypeId, DefenseTypeId, LabelKey;
        internal readonly MonsterHabitat Habitat;
        internal readonly int Grade, Health;
        internal readonly float MovementStat, AttackInterval;
        internal readonly int? Defense;
        internal readonly float? CriticalDefense;
        internal readonly AttackProfile? Attack;
        internal readonly decimal Experience;
        internal readonly double InjuryChance;
        internal bool CanSpawn => Habitat == MonsterHabitat.Ground && Attack.HasValue;
        internal float Speed => MovementStat * Map01Layout.MetersPerSecondPerStat;

        internal MonsterDefinition(MonsterCatalogAsset.Entry entry, MonsterCatalogAsset.Grade grade)
        {
            Id = entry.id;
            LabelKey = "Monster." + Id;
            SizeTypeId = string.IsNullOrWhiteSpace(entry.sizeTypeId) ? null : entry.sizeTypeId;
            DefenseTypeId = string.IsNullOrWhiteSpace(entry.defenseTypeId) ? null : entry.defenseTypeId;
            Habitat = entry.habitat;
            Grade = grade.level;
            Health = entry.health;
            MovementStat = entry.movementStat;
            AttackInterval = grade.attackInterval;
            InjuryChance = grade.injuryPercent / 100d;
            Experience = grade.xpHundredths / 100m;
            if (Habitat == MonsterHabitat.Ground)
            {
                Defense = entry.defense;
                CriticalDefense = entry.criticalDefensePercent / 100f;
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
        internal static MonsterCatalog Live => Source.Value;
        internal IEnumerable<MonsterDefinition> Definitions => byId.Values;
        internal MonsterDefinition Find(string id) => id != null && byId.TryGetValue(id, out var value) ? value : null;

        internal MonsterCatalog(MonsterCatalogAsset.Grade[] grades, MonsterCatalogAsset.Entry[] entries)
        {
            if (grades == null || grades.Length == 0 || entries == null || entries.Length == 0)
                throw new InvalidOperationException("Monster grades and definitions are required.");
            var byGrade = new Dictionary<int, MonsterCatalogAsset.Grade>();
            foreach (var grade in grades)
                if (!grade.Valid || !byGrade.TryAdd(grade.level, grade))
                    throw new InvalidOperationException($"Invalid or duplicate monster grade {grade.level}.");

            foreach (var entry in entries)
            {
                if (!ValidId(entry.id) || !ValidOptionalId(entry.sizeTypeId) || !ValidOptionalId(entry.defenseTypeId) ||
                    entry.health <= 0 || !float.IsFinite(entry.movementStat) || entry.movementStat <= 0 ||
                    entry.habitat is not (MonsterHabitat.Ground or MonsterHabitat.Air) ||
                    !byGrade.TryGetValue(entry.grade, out var grade) ||
                    (entry.habitat == MonsterHabitat.Ground && (entry.attackMin <= 0 || entry.attackMax < entry.attackMin ||
                        entry.defense < 0 || entry.criticalDefensePercent is < 0 or > 100)) ||
                    !byId.TryAdd(entry.id, new MonsterDefinition(entry, grade)))
                    throw new InvalidOperationException($"Invalid or duplicate monster definition '{entry.id}'.");
            }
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
