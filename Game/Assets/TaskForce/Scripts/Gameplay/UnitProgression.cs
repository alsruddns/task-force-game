using System;

namespace TaskForce.Rts
{
    public sealed class UnitProgression
    {
        private readonly ProgressionSettings.LevelStep[] steps;
        private readonly bool finiteMatch;
        private readonly int[] attributes = new int[GrowthInvestment.AttributeCount];
        private readonly int[] skills = new int[GrowthInvestment.SkillCount];

        public int AttributeRank(GrowthAttribute attribute) => Rank(attributes, (int)attribute);
        public int SkillRank(GrowthSkill skill) => Rank(skills, (int)skill);

        internal InvestmentResult CheckAttribute(GrowthAttribute attribute, int expectedRank) =>
            Check(attributes, (int)attribute, expectedRank, AttributePoints, 1);

        internal InvestmentResult CheckSkill(GrowthSkill skill, int expectedRank)
        {
            int rank = SkillRank(skill);
            int requiredLevel = rank < 0 ? 1 : GrowthInvestment.RequiredLevel(skill, rank);
            return Check(skills, (int)skill, expectedRank, SkillPoints, requiredLevel);
        }

        internal InvestmentResult InvestAttribute(GrowthAttribute attribute, int expectedRank)
        {
            var result = CheckAttribute(attribute, expectedRank);
            if (result != InvestmentResult.Applied) return result;
            attributes[(int)attribute]++;
            AttributePoints--;
            return result;
        }

        internal InvestmentResult InvestSkill(GrowthSkill skill, int expectedRank)
        {
            var result = CheckSkill(skill, expectedRank);
            if (result != InvestmentResult.Applied) return result;
            skills[(int)skill]++;
            SkillPoints--;
            PublishInvestment();
            return result;
        }

        internal void PublishInvestment() => Changed?.Invoke();

        private InvestmentResult Check(int[] ranks, int index, int expectedRank, long points, int requiredLevel)
        {
            if (!finiteMatch) return InvestmentResult.Inactive;
            int rank = Rank(ranks, index);
            if (rank < 0) return InvestmentResult.InvalidTarget;
            if (rank != expectedRank) return InvestmentResult.StaleRank;
            if (rank >= GrowthInvestment.Limit) return InvestmentResult.MaximumRank;
            if (Level < requiredLevel) return InvestmentResult.LevelLocked;
            return points > 0 ? InvestmentResult.Applied : InvestmentResult.InsufficientPoints;
        }

        private static int Rank(int[] ranks, int index) =>
            (uint)index < ranks.Length ? ranks[index] : -1;

        public long Level { get; private set; } = 1;
        public decimal Experience { get; private set; }
        public decimal PostCapExperience { get; private set; }
        internal decimal TotalEarnedExperience { get; private set; }
        public long SkillPoints { get; private set; }
        public long AttributePoints { get; private set; }
        public bool AtMaximumLevel => finiteMatch && Level > steps.Length;
        public int NextLevelExperience => AtMaximumLevel ? 0 : steps[Math.Min(Level - 1, steps.Length - 1)].requiredXp;

        public event Action Changed;
        internal event Action LevelAdvanced;

        public UnitProgression(ProgressionSettings settings)
        {
            steps = settings.ValidateAndCopy();
            finiteMatch = settings.finiteMatch;
            if (finiteMatch) SkillPoints = AttributePoints = 1;
        }

        internal void AwardExperience(decimal amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));

            TotalEarnedExperience += amount;
            long previousLevel = Level;
            decimal remaining = Experience + amount;
            while (Level <= steps.Length && remaining >= NextLevelExperience)
            {
                var step = steps[Level - 1];
                remaining -= step.requiredXp;
                Level++;
                SkillPoints += step.skillPoints;
                AttributePoints += step.attributePoints;
            }

            if (AtMaximumLevel)
            {
                PostCapExperience += remaining;
                remaining = 0;
            }
            else if (Level > steps.Length)
            {
                var step = steps[steps.Length - 1];
                long levelsGained = (long)(remaining / step.requiredXp);
                remaining %= step.requiredXp;
                Level += levelsGained;
                SkillPoints += levelsGained * step.skillPoints;
                AttributePoints += levelsGained * step.attributePoints;
            }

            Experience = remaining;
            if (Level != previousLevel) LevelAdvanced?.Invoke();
            Changed?.Invoke();
        }
    }
}
