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
        internal const double Accuracy = .90, AccuracyPerRank = .025, NightAccuracyPenalty = .05;
        internal const double CriticalChance = .05, CriticalChancePerRank = .05;
        internal const double CriticalDamage = 1.5, CriticalDamagePerRank = .25;
        internal const float MasteryPerRank = .05f;

        internal static double AccuracyAt(int rank, bool atNight = false) =>
            Accuracy + rank * AccuracyPerRank - (atNight ? NightAccuracyPenalty : 0);
        internal static double CriticalChanceAt(int rank) => CriticalChance + rank * CriticalChancePerRank;
        internal static double CriticalDamageAt(int rank) => CriticalDamage + rank * CriticalDamagePerRank;
        internal static float CooldownReductionAt(int rank) => rank * MasteryPerRank;

        internal static double SkillCooldownFactor(int masteryRank, float communications, float radioNetwork, float leaderAura) =>
            System.Math.Clamp(1d - communications - System.Math.Max(radioNetwork, leaderAura) -
                CooldownReductionAt(masteryRank), 0, 1);

        private static readonly int[] UltimateLevels = { 6, 11, 16, 20 };

        internal static int RequiredLevel(GrowthSkill skill, int currentRank) =>
            skill == GrowthSkill.R && currentRank < Limit ? UltimateLevels[currentRank] : 1;
    }
}
