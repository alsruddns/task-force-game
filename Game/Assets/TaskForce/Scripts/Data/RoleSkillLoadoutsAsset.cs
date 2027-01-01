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

        [SerializeField] private SupplyShareRules supplySharing;
        [SerializeField] private LogisticsGearWeights logisticsGearWeights;
        [SerializeField, Min(0)] private float infiltrationWireRangeBonus;
        [SerializeField, Min(0)] private float overchargeTrainingCooldownReduction;
        [SerializeField, Min(1)] private int pyroBurnMaximumStacks = 9;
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
