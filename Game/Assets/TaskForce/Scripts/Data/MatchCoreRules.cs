using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal static class MatchCoreRules
    {
        internal const string DefaultRoleId = "rifleman";
        internal readonly struct RoleStats
        {
            internal readonly int Health;
            internal readonly int Energy;
            internal readonly float MoveStat;
            internal float WalkSpeed => MoveStat * Map01Layout.MetersPerSecondPerStat;

            internal RoleStats(int health, int energy, float moveStat)
            {
                Health = health;
                Energy = energy;
                MoveStat = moveStat;
            }
        }

        internal const string EnergySpecialistId = "advanced-weapons-specialist";
        internal const string InfiltrationSpecialistId = "infiltration-specialist";
        internal const string BioEnhancedOperativeId = "bio-enhanced-operative";
        internal const string PyroSpecialistId = "pyro-specialist";
        internal const float RecoveryPerSecond = .5f;

        internal static bool HasGameInfectionImmunity(string role, int qRank, bool vaccine) =>
            vaccine || (role == BioEnhancedOperativeId && qRank > 0);

        internal static double GameActionLockDuration(string role, int trainingRank,
            double duration = DevelopmentSupportState.TrainingActionLockSeconds) =>
            duration * (role == BioEnhancedOperativeId && trainingRank >= 1 ? .5 : 1);

        // This lookup supplies stat modifiers only. Playable roles are registered separately.
        internal static (double HealthRecovery, double EnergyRecovery, float Move, int EnergyCapacity)
            RolePassiveStats(string role, int rank, int trainingRank)
        {
            rank = Math.Clamp(rank, 0, GrowthInvestment.Limit);
            switch (role)
            {
                case EnergySpecialistId:
                    return (0, .5 * rank, 0, 0);
                case InfiltrationSpecialistId:
                    return (0, 0, ClassSkills.InfiltrationMovement.TryGetRank(rank, out var move) ? move.MovementBonus : 0, 0);
                case BioEnhancedOperativeId:
                    double recovery = rank switch { 1 => .5, 2 => .75, 3 => 1, 4 => 1.5, _ => 0 };
                    return trainingRank >= ClassSkills.BioStabilizationTrainingRank ? (recovery, .5, 0, 50) : (recovery, 0, 0, 0);
                case DevelopmentDemolition.RoleId:
                    var energy = SkillCatalog.DemolitionTraining.EnergyBonusesAt(trainingRank);
                    return (0, energy.Recovery, 0, energy.Capacity);
                default:
                    return default;
            }
        }
        internal const float SharingRadius = MatchExperienceSharingPolicy.DefaultRadius;
        internal const float GroundVision = 200f;
        internal const float NightGroundVision = 150f;
        internal const float MidnightExplorationVision = 100f;
        internal const float PermanentNightExplorationVision = 100f;
        internal const float VisionPerFloor = 50f;
        private static readonly Dictionary<string, RoleStats> Roles = new(StringComparer.Ordinal)
        {
            ["rifleman"] = new(300, 200, 3f),
            ["medic"] = new(280, 250, 3f),
            ["scout"] = new(260, 220, 3.2f),
            ["radio-operator"] = new(280, 280, 3f),
            ["machine-gunner"] = new(350, 180, 2.8f),
            ["javelin"] = new(320, 250, 2.8f),
            ["engineer"] = new(320, 250, 2.9f),
            ["riot-control"] = new(330, 200, 3.1f),
            ["sniper"] = new(250, 200, 2.9f)
        };

        private static readonly decimal[] DefeatXp = { .5m, 4m, 12m, 30m };
        internal static int RoleCount => Roles.Count;
        internal static bool HasRole(string id) => Roles.ContainsKey(id);
        internal static RoleStats ForRole(string roleId) => Roles[roleId ?? DefaultRoleId];

        internal static RoleStats ForRuntimeRole(string roleId, bool isolatedFixture) =>
            roleId == SurvivalObjectiveRules.RescueRoleId ? SurvivalObjectiveRules.RescueMemberStats :
                isolatedFixture && FindPreReleaseRole(roleId)?.ApprovedBaseStats is { } approved ? approved : ForRole(roleId);

        internal static double ElectronicWarfareEnergyRecovery(int trainingRank) =>
            FindPreReleaseRole(DevelopmentRoleCatalog.ElectronicWarfareRoleId)?.TrainingBonusAt(trainingRank)?.energyRecovery ?? 0;

        internal static int EnergyShieldTrainingBonus(string roleId, int trainingRank) =>
            roleId == EnergySpecialistId && trainingRank >= 2 ? 50 : 0;

        internal static float RuntimeShieldCapacity(string roleId, int trainingRank, float armorShield) =>
            armorShield + (roleId == ClassSkills.Riot && trainingRank >= 2 ? ClassSkills.GuardShieldBonus : 0) +
                EnergyShieldTrainingBonus(roleId, trainingRank);

        internal static int RuntimeTrainingEnergyCapacity(string roleId, int qRank, int trainingRank) =>
            ClassSkills.TrainingEnergyCapacity(roleId, trainingRank) + RolePassiveStats(roleId, qRank, trainingRank).EnergyCapacity;
        internal static IReadOnlyList<DevelopmentRole> PreReleaseRoles => DevelopmentRoleCatalog.Qa16Roles;
        internal static DevelopmentRole FindPreReleaseRole(string id) => DevelopmentRoleCatalog.Find(id);
        internal static decimal Reward(int grade) => DefeatXp[grade - 1];
        internal static UnitProgression NewProgression(MatchGrowthPolicy? policy = null) =>
            new(policy ?? MatchGrowthPolicy.Default);

        internal static VisionSettings ForMapVision(VisionSettings original) => new()
        {
            groundFloorRange = GroundVision,
            nightGroundFloorRange = NightGroundVision,
            extraRangePerFloor = VisionPerFloor,
            scanInterval = original.scanInterval,
            testFlare = original.testFlare
        };
    }
}
