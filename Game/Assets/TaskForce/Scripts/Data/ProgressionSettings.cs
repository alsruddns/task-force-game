using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class ProgressionSettings
    {
        [Serializable]
        public struct LevelStep
        {
            [Min(1)] public int requiredXp;
            [Min(0)] public int skillPoints;
            [Min(0)] public int attributePoints;
        }

        // Entry 0 advances level 1 to 2. The final entry repeats in the prototype.
        [Min(0.01f)] public float sharingRadius;
        internal bool finiteMatch;
        public LevelStep[] steps = Array.Empty<LevelStep>();

        internal LevelStep[] ValidateAndCopy()
        {
            if (steps == null || steps.Length == 0)
                throw new ArgumentException("At least one progression step is required.");

            foreach (var step in steps)
                if (step.requiredXp <= 0 || step.skillPoints < 0 || step.attributePoints < 0)
                    throw new ArgumentException("Progression requires positive XP costs and nonnegative point awards.");

            return (LevelStep[])steps.Clone();
        }
    }
}
