namespace TaskForce.Rts
{
    public enum GrowthAttribute { Health, Energy, Mobility, Defense, Accuracy, CriticalChance, CriticalDamage, Mastery }
    public enum GrowthSkill { Q, W, E, R, Training }
    public enum InvestmentResult { Applied, Inactive, InvalidTarget, StaleRank, MaximumRank, InsufficientPoints, LevelLocked }

    internal static class GrowthInvestment
    {
        internal const int Limit = 4;
        internal const int AttributeCount = 8;
        internal const int SkillCount = 5;
        internal const int VitalPerRank = 25;
        internal const float RecoveryPerRank = .25f;
        internal const float MovementStatPerRank = .05f;
        internal const int DefensePerRank = 10;
        internal const int BaseDefense = 5;
        internal const float StatusReductionPerRank = .025f;
        internal const float Accuracy = .85f, AccuracyPerRank = .025f;
        internal const float CriticalChance = .10f, CriticalChancePerRank = .05f;
        internal const float CriticalDamage = 2f, CriticalDamagePerRank = .25f;
        internal const float MasteryPerRank = .05f;

        internal static float AccuracyAt(int rank) => Accuracy + rank * AccuracyPerRank;
        internal static float CriticalChanceAt(int rank) => CriticalChance + rank * CriticalChancePerRank;
        internal static float CriticalDamageAt(int rank) => CriticalDamage + rank * CriticalDamagePerRank;
        internal static float CooldownReductionAt(int rank) => rank * MasteryPerRank;

        private static readonly int[] UltimateLevels = { 6, 11, 16, 20 };

        internal static int RequiredLevel(GrowthSkill skill, int currentRank) =>
            skill == GrowthSkill.R && currentRank < Limit ? UltimateLevels[currentRank] : 1;
    }
}
