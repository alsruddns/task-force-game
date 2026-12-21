using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class InfectionSettings
    {
        [Range(0, 1)] public float hitChance = .2f;
        [Min(.01f)] public float durationSeconds = 120;
        [Min(.01f)] public float tickSeconds = 5;
        [Min(1)] public int tickDamage = 1;

        internal void Validate()
        {
            if (!(hitChance >= 0 && hitChance <= 1) || !float.IsFinite(durationSeconds) || durationSeconds <= 0 ||
                !float.IsFinite(tickSeconds) || tickSeconds <= 0 || tickDamage <= 0)
                throw new ArgumentException("Invalid prototype infection settings.");
        }
    }
}
