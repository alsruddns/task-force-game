using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class CombatSettings
    {
        [Serializable]
        public class Stats
        {
            public string id;
            public int health, damage;
            [Min(0)] public float minimumDamage, maximumDamage;
            [Range(0, 1)] public float accuracy = 1, criticalChance;
            [Min(1)] public float criticalMultiplier = 2;
            public string sizeTypeId, defenseTypeId;
            public DamageAffinity[] sizeAffinities, defenseAffinities;
            public CombatArmor armor = new();
            public InjuryProfile injuries = new();

            internal AttackProfile Attack => new(minimumDamage == 0 && maximumDamage == 0 ? damage : minimumDamage,
                maximumDamage == 0 ? damage : maximumDamage, accuracy, criticalChance,
                criticalMultiplier == 0 ? 2 : criticalMultiplier);

            internal double AffinityAgainst(Stats target) =>
                AffinityAgainst(target.sizeTypeId, target.defenseTypeId);

            internal double AffinityAgainst(string sizeType, string defenseType) =>
                DamageAffinity.Lookup(sizeAffinities, sizeType) * DamageAffinity.Lookup(defenseAffinities, defenseType);
            [Range(1, 4)] public int monsterGrade = 1;
            [Min(0)] public int experienceReward;
            [Min(0)] public float stealthDetectionRadius;
            public float range, interval;

            public void Validate()
            {
                if (string.IsNullOrWhiteSpace(id) || health <= 0 || damage <= 0 || experienceReward < 0 || monsterGrade < 1 || monsterGrade > 4 || !(range > 0 && interval > 0))
                    throw new InvalidOperationException("Invalid combat stats");
                if (!(minimumDamage >= 0 && Attack.Maximum >= Attack.Minimum) ||
                    !float.IsFinite(maximumDamage + minimumDamage + criticalMultiplier) ||
                    !(accuracy >= 0 && accuracy <= 1 && criticalChance >= 0 && criticalChance <= 1) ||
                    (criticalMultiplier != 0 && criticalMultiplier < 1))
                    throw new InvalidOperationException("Invalid attack profile.");
                if (!float.IsFinite(stealthDetectionRadius) || stealthDetectionRadius < 0)
                    throw new InvalidOperationException("Invalid stealth detection radius.");
                armor?.Validate();
                injuries?.Validate();
                DamageAffinity.Validate(sizeAffinities);
                DamageAffinity.Validate(defenseAffinities);
            }
        }

        [Serializable]
        public sealed class RiflemanRange
        {
            public string roleId = "rifleman";
            [Min(0.01f)] public float singleShot = 25f;
            [Min(0)] public float proneBonus = 5f;

            // The original four-soldier squad uses the rifleman profile.
            internal bool AppliesTo(string deployedRoleId) => deployedRoleId == null || deployedRoleId == roleId;
            internal float Resolve(bool isRifleman, bool isProne, float fallback) =>
                isRifleman ? singleShot + (isProne ? proneBonus : 0) : fallback;

            internal void Validate()
            {
                if (string.IsNullOrWhiteSpace(roleId) || !float.IsFinite(singleShot + proneBonus) ||
                    singleShot <= 0 || proneBonus < 0)
                    throw new InvalidOperationException("Invalid rifleman range configuration");
            }
        }

        public RiflemanRange riflemanRange = new();
        public Stats soldier = new() { id = "soldier", health = 100, damage = 12, range = 7, interval = .6f };
        public Stats infected = new() { id = "infected.lv1", health = 48, damage = 5, range = 1.6f, interval = 1,
            sizeTypeId = CombatTypeId.Medium, defenseTypeId = CombatTypeId.Standard };
        public CombatArmor coreStartingArmor = new() { defense = 40, shield = 40 };
        public int count = 3;
        public Vector3 origin = new(-6, 0, -3);
        public int columns = 2;
        public float spacing = 2, speed = 1.6f, detection = 15, repath = .4f;

        public void Validate()
        {
            riflemanRange.Validate();
            soldier.Validate();
            infected.Validate();
            coreStartingArmor?.Validate();
            if (count < 0 || columns < 1 || !(spacing > 0 && speed > 0 && detection >= infected.range && repath > 0))
                throw new InvalidOperationException("Invalid infected settings");
        }
    }
}
