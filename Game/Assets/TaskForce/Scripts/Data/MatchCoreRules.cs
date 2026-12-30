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

        internal const float RecoveryPerSecond = .5f;
        internal const float SharingRadius = 300f;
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
        private static readonly decimal[] Share = { 1m, .95m, .90m, .85m, .80m, .75m, .70m, .65m };
        private static readonly int[] Costs =
        {
            100, 150, 200, 250, 300, 350, 450, 550, 650, 800,
            950, 1100, 1300, 1550, 1850, 2200, 2700, 3300, 4000
        };
        private static readonly ProgressionSettings Curve = new()
        {
            sharingRadius = SharingRadius,
            finiteMatch = true,
            steps = Array.ConvertAll(Costs, cost => new ProgressionSettings.LevelStep
            {
                requiredXp = cost, skillPoints = 1, attributePoints = 1
            })
        };

        internal static int RoleCount => Roles.Count;
        internal static bool HasRole(string id) => Roles.ContainsKey(id);
        internal static RoleStats ForRole(string roleId) => Roles[roleId ?? DefaultRoleId];
        internal static decimal Reward(int grade) => DefeatXp[grade - 1];
        internal static decimal Multiplier(int growing) => Share[Math.Clamp(growing - 1, 0, Share.Length - 1)];
        internal static UnitProgression NewProgression() => new(Curve);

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
