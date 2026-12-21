using System;

namespace TaskForce.Rts
{
    public sealed class UnitProgression
    {
        private readonly ProgressionSettings.LevelStep[] steps;

        public long Level { get; private set; } = 1;
        public int Experience { get; private set; }
        public long SkillPoints { get; private set; }
        public long AttributePoints { get; private set; }
        public int NextLevelExperience => steps[Math.Min(Level - 1, steps.Length - 1)].requiredXp;

        public event Action Changed;

        public UnitProgression(ProgressionSettings settings) => steps = settings.ValidateAndCopy();

        internal void AwardExperience(int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));

            long remaining = (long)Experience + amount;
            long level = Level;
            long skillPoints = SkillPoints;
            long attributePoints = AttributePoints;
            while (level < steps.Length && remaining >= steps[level - 1].requiredXp)
            {
                var step = steps[level - 1];
                remaining -= step.requiredXp;
                level++;
                skillPoints += step.skillPoints;
                attributePoints += step.attributePoints;
            }

            if (level >= steps.Length)
            {
                var step = steps[steps.Length - 1];
                long levelsGained = remaining / step.requiredXp;
                remaining %= step.requiredXp;
                level += levelsGained;
                skillPoints += levelsGained * step.skillPoints;
                attributePoints += levelsGained * step.attributePoints;
            }

            Level = level;
            Experience = (int)remaining;
            SkillPoints = skillPoints;
            AttributePoints = attributePoints;
            Changed?.Invoke();
        }
    }
}
