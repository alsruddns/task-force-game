using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [CreateAssetMenu(menuName = "Task Force/Skills/Role Loadouts")]
    public sealed class RoleSkillLoadoutsAsset : ScriptableObject
    {
        [Serializable]
        internal sealed class Role
        {
            public string id;
            public Binding[] bindings;
        }

        [Serializable]
        internal struct Binding
        {
            public bool auxiliary;
            public GrowthSkill slot;
            public string definitionId;
            public GrowthSkill investment;
            public int requiredRank;
        }

        [Serializable]
        internal struct Alias
        {
            public string legacyId;
            public string definitionId;
        }

        [Serializable]
        internal sealed class ResonanceRules
        {
            public int[] jumps;
            public double upkeep, baseFraction, trainedFraction;
            public float radius;

            internal bool Valid => jumps?.Length == GrowthInvestment.Limit &&
                Array.TrueForAll(jumps, count => count > 0) &&
                double.IsFinite(upkeep) && upkeep > 0 && float.IsFinite(radius) && radius > 0 &&
                baseFraction is > 0 and <= 1 && trainedFraction >= baseFraction && trainedFraction <= 1;

            internal double FractionAt(int training) => training >= ClassSkills.ResonanceMasteryRank ? trainedFraction : baseFraction;
        }

        [SerializeField, Min(0)] private float closeContactRange, closeContactDistance, closeContactCooldown;

        internal (float Range, float Distance, double Cooldown) CloseContact =>
            float.IsFinite(closeContactRange) && closeContactRange > 0 &&
            float.IsFinite(closeContactDistance) && closeContactDistance > 0 &&
            float.IsFinite(closeContactCooldown) && closeContactCooldown > 0
                ? (closeContactRange, closeContactDistance, closeContactCooldown)
                : throw new InvalidOperationException($"Skill loadouts '{name}' have invalid close contact rules.");

        [SerializeField] private ResonanceRules resonance;
        internal ResonanceRules Resonance => resonance?.Valid == true ? resonance :
            throw new InvalidOperationException($"Skill loadouts '{name}' have invalid resonance rules.");

        [Serializable]
        internal sealed class AreaRoleTrainingRules
        {
            public float mortarWaitSeconds, grenadierRadiusBonus, grenadierSmokeSeconds;
            public double mortarExplosiveBonus;

            internal bool Valid => float.IsFinite(mortarWaitSeconds) && mortarWaitSeconds >= 0 &&
                float.IsFinite(grenadierRadiusBonus) && grenadierRadiusBonus >= 0 &&
                float.IsFinite(grenadierSmokeSeconds) && grenadierSmokeSeconds >= 0 &&
                double.IsFinite(mortarExplosiveBonus) && mortarExplosiveBonus >= 0;
        }

        [SerializeField] private AreaRoleTrainingRules areaRoleTraining;
        internal AreaRoleTrainingRules AreaRoleTraining => areaRoleTraining?.Valid == true ? areaRoleTraining :
            throw new InvalidOperationException($"Skill loadouts '{name}' have invalid area role training rules.");

        [Serializable]
        internal sealed class DemolitionTrainingRules
        {
            public double baseRechargeSeconds, trainedRechargeSeconds, energyRecoveryBonus;
            public int installationHealthLossBonus, energyCapacityBonus;
            public float[] areaPercent;

            internal bool Valid => double.IsFinite(baseRechargeSeconds) && baseRechargeSeconds > 0 &&
                double.IsFinite(trainedRechargeSeconds) && trainedRechargeSeconds > 0 && trainedRechargeSeconds <= baseRechargeSeconds &&
                installationHealthLossBonus >= 0 && energyCapacityBonus >= 0 &&
                double.IsFinite(energyRecoveryBonus) && energyRecoveryBonus >= 0 &&
                areaPercent?.Length == GrowthInvestment.Limit &&
                Array.TrueForAll(areaPercent, percent => float.IsFinite(percent) && percent is >= 0 and <= 100);

            internal double AreaPercentAt(int rank) => rank is >= 1 and <= GrowthInvestment.Limit ? areaPercent[rank - 1] : 0;
            internal double RechargeAt(int rank) => rank >= 2 ? trainedRechargeSeconds : baseRechargeSeconds;
            internal int InstallationBonusAt(int rank) => rank >= 3 ? installationHealthLossBonus : 0;
            internal (int Capacity, double Recovery) EnergyBonusesAt(int rank) =>
                rank >= 4 ? (energyCapacityBonus, energyRecoveryBonus) : default;
        }

        [SerializeField] private DemolitionTrainingRules demolitionTraining;
        internal DemolitionTrainingRules DemolitionTraining => demolitionTraining?.Valid == true ? demolitionTraining :
            throw new InvalidOperationException($"Skill loadouts '{name}' have invalid demolition training rules.");

        [SerializeField] private SupplyShareRules supplySharing;
        [SerializeField] private LogisticsGearWeights logisticsGearWeights;
        [SerializeField, Min(0)] private float infiltrationWireRangeBonus;
        [SerializeField, Min(0)] private float overchargeTrainingCooldownReduction;
        [SerializeField, Range(0, 100)] private int pyroTrainingActionSpeedPoints;
        [SerializeField, Min(0)] private float pyroTrainingBurnSeconds;
        [SerializeField, Min(1)] private int pyroBurnMaximumStacks = 9;

        internal int PyroTrainingActionSpeedPoints => pyroTrainingActionSpeedPoints is >= 0 and <= 100
            ? pyroTrainingActionSpeedPoints : throw new InvalidOperationException($"Skill loadouts '{name}' have invalid pyro action speed.");

        internal float PyroTrainingBurnSeconds => float.IsFinite(pyroTrainingBurnSeconds) && pyroTrainingBurnSeconds >= 0
            ? pyroTrainingBurnSeconds : throw new InvalidOperationException($"Skill loadouts '{name}' have an invalid pyro burn duration bonus.");
        [SerializeField, Min(0)] private float mutationFrenzyTrainingCooldownReduction;

        [SerializeField, Min(0)] private float marksmanTrainingRangeBonus;
        [SerializeField, Range(0, 100)] private int marksmanTrainingCriticalPoints;

        internal (float Range, double Critical) MarksmanTraining =>
            float.IsFinite(marksmanTrainingRangeBonus) && marksmanTrainingRangeBonus >= 0 &&
            marksmanTrainingCriticalPoints is >= 0 and <= 100
                ? (marksmanTrainingRangeBonus, marksmanTrainingCriticalPoints / 100d)
                : throw new InvalidOperationException($"Skill loadouts '{name}' have invalid marksman training bonuses.");

        internal float InfiltrationWireRangeBonus => float.IsFinite(infiltrationWireRangeBonus) && infiltrationWireRangeBonus >= 0
            ? infiltrationWireRangeBonus : throw new InvalidOperationException($"Skill loadouts '{name}' have an invalid wire range bonus.");

        internal float OverchargeTrainingCooldownReduction =>
            float.IsFinite(overchargeTrainingCooldownReduction) && overchargeTrainingCooldownReduction >= 0
                ? overchargeTrainingCooldownReduction
                : throw new InvalidOperationException($"Skill loadouts '{name}' have an invalid overcharge cooldown reduction.");

        internal int PyroBurnMaximumStacks => pyroBurnMaximumStacks > 0 ? pyroBurnMaximumStacks :
            throw new InvalidOperationException($"Skill loadouts '{name}' have an invalid burn stack limit.");

        internal float MutationFrenzyTrainingCooldownReduction =>
            float.IsFinite(mutationFrenzyTrainingCooldownReduction) && mutationFrenzyTrainingCooldownReduction >= 0
                ? mutationFrenzyTrainingCooldownReduction
                : throw new InvalidOperationException($"Skill loadouts '{name}' have an invalid mutation frenzy cooldown reduction.");

        internal LogisticsGearWeights LogisticsGearWeights => logisticsGearWeights.Valid ? logisticsGearWeights :
            throw new InvalidOperationException($"Skill loadouts '{name}' have invalid gear request weights.");

        internal SupplyShareRules SupplySharing => supplySharing.Valid ? supplySharing :
            throw new InvalidOperationException($"Skill loadouts '{name}' have invalid supply sharing rules.");

        [SerializeField] private SkillDefinitionAsset[] definitions;
        [SerializeField] private Alias[] aliases;
        [SerializeField] private Role[] roles;

        internal SkillRegistry Build()
        {
            if (definitions == null || Array.Exists(definitions, definition => definition == null))
                throw new InvalidOperationException($"Skill loadouts '{name}' have a missing definition asset.");

            var assetDefinitions = Array.ConvertAll(definitions, definition => definition.Build());
            return new SkillRegistry(ClassSkills.BuiltInDefinitions, assetDefinitions, roles, aliases);
        }
    }
}
