using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [CreateAssetMenu(menuName = "Task Force/Skills/Definition")]
    public sealed class SkillDefinitionAsset : ScriptableObject
    {
        private enum Effect { Unspecified, SelfAid, Marksmanship, GroupFirstAid, MedicFirstAid }

        [Serializable]
        internal struct Rank
        {
            public int energy;
            public float cooldown;
            public int charges;
            public float preparation;
            public int healing;
            public float range, areaRadius;
            public int accuracyPoints, criticalChancePoints, criticalDamagePoints;

            internal SkillRankData ToRuntime() =>
                new(energy, cooldown, charges: charges, range: range, preparation: preparation, healing: healing, areaRadius: areaRadius,
                    accuracyBonus: accuracyPoints / 100d, criticalChanceBonus: criticalChancePoints / 100d,
                    criticalDamageBonus: criticalDamagePoints / 100d);
        }

        [SerializeField] private string id;
        [SerializeField] private string labelKey;
        [SerializeField] private Sprite icon;
        [SerializeField] private Effect effect;
        [SerializeField] private GrowthSkill investment;
        [SerializeField] private int requiredRank = 1;
        [SerializeField] private Rank[] ranks;

        internal SkillDefinition Build()
        {
            if (string.IsNullOrWhiteSpace(labelKey) || ranks == null)
                throw new InvalidOperationException($"Skill asset '{name}' is missing its label or rank data.");

            var data = Array.ConvertAll(ranks, rank => rank.ToRuntime());
            return effect switch
            {
                Effect.SelfAid => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data,
                    (actor, _, rank) => actor.ApplySkillTreatment(actor, InjuryTreatment.SelfAid, rank.Healing),
                    (actor, _, _) => actor.NeedsSkillTreatment(InjuryTreatment.SelfAid), labelKey: labelKey, icon: icon),
                Effect.Marksmanship => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data, null, passive: true, labelKey: labelKey, icon: icon, marksmanship: true),
                Effect.GroupFirstAid => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data,
                    (actor, _, rank) => actor.ApplyGroupAid(rank.AreaRadius, rank.Healing),
                    (actor, _, rank) => actor.HasGroupAidTarget(rank.AreaRadius), labelKey: labelKey, icon: icon),
                Effect.MedicFirstAid => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Support, data,
                    (actor, target, rank) => actor.ApplySkillTreatment(target.Ally ?? actor, InjuryTreatment.MedicAid, rank.Healing),
                    (actor, target, _) => (target.Ally ?? actor).NeedsSkillTreatment(InjuryTreatment.MedicAid), labelKey: labelKey, icon: icon),
                _ => throw new InvalidOperationException($"Skill asset '{name}' has no supported effect.")
            };
        }
    }
}
