using System;

namespace TaskForce.Rts
{
    public sealed class UnitProgression
    {
        private readonly ProgressionSettings.LevelStep[] steps;
        private readonly bool finiteMatch;
        private readonly int[] ultimateLevels;
        internal MatchAttributeGrowth AttributeGrowth { get; } = MatchAttributeGrowth.Default;
        internal int CapacityBonus(GrowthAttribute attribute) => AttributeRank(attribute) * AttributeGrowth.CapacityPerRank(attribute);
        internal double RecoveryBonus(GrowthAttribute attribute) => AttributeRank(attribute) * AttributeGrowth.RecoveryPerRank(attribute);
        internal float MovementBonus => AttributeRank(GrowthAttribute.Mobility) * AttributeGrowth.movementStatPerRank;
        private readonly int[] attributes = new int[GrowthInvestment.AttributeCount];
        private readonly int[] skills = new int[GrowthInvestment.SkillCount];
        private int trainingInvestmentLimit = GrowthInvestment.Limit;

        internal void SetTrainingInvestmentLimit(int limit) => trainingInvestmentLimit = limit;

        public int AttributeRank(GrowthAttribute attribute) => Rank(attributes, (int)attribute);
        public int SkillRank(GrowthSkill skill) => Rank(skills, (int)skill);

        internal InvestmentResult CheckAttribute(GrowthAttribute attribute, int expectedRank) =>
            Check(attributes, (int)attribute, expectedRank, AttributePoints, 1);

        internal InvestmentResult CheckSkill(GrowthSkill skill, int expectedRank)
        {
            int rank = SkillRank(skill);
            int requiredLevel = RequiredLevel(skill, rank);
            var result = Check(skills, (int)skill, expectedRank, SkillPoints, requiredLevel);
            return (result is InvestmentResult.Applied or InvestmentResult.InsufficientPoints) &&
                skill == GrowthSkill.Training && rank >= trainingInvestmentLimit
                ? InvestmentResult.PrerequisiteUnavailable : result;
        }

        internal int RequiredLevel(GrowthSkill skill, int currentRank) => ultimateLevels == null
            ? MatchGrowthPolicy.DefaultRequiredLevel(skill, currentRank)
            : MatchGrowthPolicy.RequiredLevel(ultimateLevels, skill, currentRank);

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

        internal UnitProgression(MatchGrowthPolicy policy)
        {
            if (!policy.Valid) throw new ArgumentException("Invalid match growth policy.", nameof(policy));
            steps = (ProgressionSettings.LevelStep[])policy.steps.Clone();
            ultimateLevels = (int[])policy.ultimateLevels.Clone();
            AttributeGrowth = policy.attributeGrowth.Restore();
            finiteMatch = true;
            AttributePoints = policy.initialAp;
            SkillPoints = policy.initialSp;
        }

        internal ProgressCheckpoint CaptureProgress() => new()
        {
            level = Level, xp = CheckpointNumber.Xp(Experience), postCap = CheckpointNumber.Xp(PostCapExperience),
            total = CheckpointNumber.Xp(TotalEarnedExperience), sp = SkillPoints, ap = AttributePoints,
            attributes = (int[])attributes.Clone(), skills = (int[])skills.Clone()
        };

        internal static UnitProgression FromCheckpoint(ProgressCheckpoint data, MatchGrowthPolicy? policy = null)
        {
            var progress = MatchCoreRules.NewProgression(policy);
            if (data == null || data.level < 1 || data.level > progress.steps.Length + 1 || data.ap < 0 || data.sp < 0 ||
                data.attributes?.Length != progress.attributes.Length || data.skills?.Length != progress.skills.Length ||
                !CheckpointNumber.Xp(data.xp, out decimal xp) || !CheckpointNumber.Xp(data.postCap, out decimal postCap) ||
                !CheckpointNumber.Xp(data.total, out decimal total)) return null;
            long ap = progress.AttributePoints, sp = progress.SkillPoints;
            decimal required = 0;
            for (int i = 0; i < data.level - 1; i++)
            {
                var step = progress.steps[i];
                required += step.requiredXp;
                ap += step.attributePoints;
                sp += step.skillPoints;
            }
            for (int i = 0; i < data.attributes.Length; i++)
            {
                if (data.attributes[i] is < 0 or > GrowthInvestment.Limit) return null;
                ap -= data.attributes[i];
            }
            for (int i = 0; i < data.skills.Length; i++)
            {
                int rank = data.skills[i];
                if (rank is < 0 or > GrowthInvestment.Limit ||
                    (rank > 0 && data.level < progress.RequiredLevel((GrowthSkill)i, rank - 1))) return null;
                sp -= rank;
            }
            bool capped = data.level > progress.steps.Length;
            if (ap != data.ap || sp != data.sp || xp > total || postCap > total - xp || total - xp - postCap != required ||
                (capped ? xp != 0 : postCap != 0 || xp >= progress.steps[data.level - 1].requiredXp)) return null;
            progress.Level = data.level;
            progress.SkillPoints = sp;
            progress.AttributePoints = ap;
            progress.Experience = xp;
            progress.PostCapExperience = postCap;
            progress.TotalEarnedExperience = total;
            Array.Copy(data.attributes, progress.attributes, data.attributes.Length);
            Array.Copy(data.skills, progress.skills, data.skills.Length);
            return progress;
        }

        private decimal rookieExperienceBonus;
        private int rookieExperienceLastLevel;

        internal void SetRookieExperience(decimal bonus, int lastLevel)
        {
            rookieExperienceBonus = bonus;
            rookieExperienceLastLevel = lastLevel;
        }

        internal void AwardMatchExperience(decimal amount) =>
            AwardExperience(Level <= rookieExperienceLastLevel ? amount * (1 + rookieExperienceBonus) : amount);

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
