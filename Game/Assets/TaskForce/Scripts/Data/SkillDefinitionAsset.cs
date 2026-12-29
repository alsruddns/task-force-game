using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [CreateAssetMenu(menuName = "Task Force/Skills/Definition")]
    public sealed class SkillDefinitionAsset : ScriptableObject
    {
        private enum Effect { Unspecified, SelfAid, Marksmanship, GroupFirstAid, MedicFirstAid, MedicRecovery, MedicRevival }

        [Serializable]
        internal struct Rank
        {
            public int energy;
            public float cooldown;
            public int charges;
            public float preparation, duration;
            public int revivalPercent, healthRecovery;
            public int healing;
            public float range, areaRadius;
            public int accuracyPoints, criticalChancePoints, criticalDamagePoints;

            internal SkillRankData ToRuntime() =>
                new(energy, cooldown, charges: charges, range: range, preparation: preparation, duration: duration,
                    healing: healing, revivalPercent: revivalPercent, areaRadius: areaRadius, healthRecovery: healthRecovery,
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
                    SkillTargetKind.Support, data, null,
                    (actor, target, _) => (target.Ally ?? actor).NeedsSkillTreatment(InjuryTreatment.MedicAid), labelKey: labelKey,
                    icon: icon, applyPresentedSupport: (actor, target, rank) =>
                        actor.ApplySkillTreatment(target.Ally ?? actor, InjuryTreatment.MedicAid, rank.Healing)),
                Effect.MedicRecovery => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Support, data,
                    (actor, target, rank) => actor.ApplyMedicRecovery(target.Ally ?? actor, rank, Time.timeAsDouble),
                    (actor, target, rank) => (target.Ally ?? actor).CanReceiveMedicRecovery(rank, Time.timeAsDouble),
                    labelKey: labelKey, icon: icon),
                Effect.MedicRevival => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Corpse, data, null, (_, target, _) => target.Ally.CanRevive, labelKey: labelKey,
                    tryCommit: (actor, target, rank) => target.Ally.Revive(rank.RevivalPercent, actor), icon: icon),
                _ => throw new InvalidOperationException($"Skill asset '{name}' has no supported effect.")
            };
        }
    }
}
