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
            [Range(1, 4)] public int monsterGrade = 1;
            [Min(0)] public int experienceReward;
            public float range, interval;

            public void Validate()
            {
                if (string.IsNullOrWhiteSpace(id) || health <= 0 || damage <= 0 || experienceReward < 0 || monsterGrade < 1 || monsterGrade > 4 || !(range > 0 && interval > 0))
                    throw new InvalidOperationException("Invalid combat stats");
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
        public Stats infected = new() { id = "infected.lv1", health = 48, damage = 5, range = 1.6f, interval = 1 };
        public int count = 3;
        public Vector3 origin = new(-6, 0, -3);
        public int columns = 2;
        public float spacing = 2, speed = 1.6f, detection = 15, repath = .4f;

        public void Validate()
        {
            riflemanRange.Validate();
            soldier.Validate();
            infected.Validate();
            if (count < 0 || columns < 1 || !(spacing > 0 && speed > 0 && detection >= infected.range && repath > 0))
                throw new InvalidOperationException("Invalid infected settings");
        }
    }
}
