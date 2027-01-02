using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [CreateAssetMenu(menuName = "Task Force/Skills/Definition")]
    public sealed class SkillDefinitionAsset : ScriptableObject
    {
        private enum Effect { Unspecified, SelfAid, Marksmanship, GroupFirstAid, MedicFirstAid, MedicRecovery, MedicRevival,
            PlasmaProtection, BioRegeneration, InfiltrationMovement, BioProtection, InfiltrationPhase, TimedCreatureArea, Overcharge, PyroBurnTraining, PyroRelease, MutationFrenzy, MarksmanFocus, MarksmanAura, MortarPulse, IndependentAreaSequence }

        [Serializable]
        internal struct Rank
        {
            public int energy;
            public float cooldown;
            public int charges;
            public float preparation, duration;
            public int revivalPercent, healthRecovery;
            public int healing, shieldCapacity, areaHealthLoss, directHealthLoss, areaEventCount;
            public float tick;
            public float range, areaRadius, areaWidth, areaAngle, movementBonus, slowFraction, areaSpacing;
            public double protectionReduction, protectionUpkeep;
            public float protectionMoveMultiplier;

            internal BioProtectionTuning Protection => new(protectionReduction, protectionUpkeep, protectionMoveMultiplier);
            public int accuracyPoints, criticalChancePoints, criticalDamagePoints, actionSpeedPoints;

            internal SkillRankData ToRuntime() =>
                new(energy, cooldown, charges: charges, range: range, preparation: preparation, duration: duration, tick: tick,
                    healing: healing, revivalPercent: revivalPercent, areaRadius: areaRadius, healthRecovery: healthRecovery,
                    shieldCapacity: shieldCapacity, movementBonus: movementBonus, areaHealthLoss: areaHealthLoss,
                    directHealthLoss: directHealthLoss, areaEventCount: areaEventCount, areaWidth: areaWidth, areaAngle: areaAngle,
                    accuracyBonus: accuracyPoints / 100d, criticalChanceBonus: criticalChancePoints / 100d,
                    criticalDamageBonus: criticalDamagePoints / 100d, areaSpacing: areaSpacing, bioProtection: Protection, slowFraction: slowFraction, actionSpeedBonus: actionSpeedPoints / 100d);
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

            if (effect is Effect.PlasmaProtection or Effect.BioRegeneration)
            {
                bool plasma = effect == Effect.PlasmaProtection;
                if (investment != GrowthSkill.W || requiredRank != 1 || ranks.Length != GrowthInvestment.Limit ||
                    Array.Exists(ranks, rank => rank.duration <= 0 || rank.charges != 1 ||
                        (plasma ? rank.shieldCapacity <= 0 : rank.healing <= 0)))
                    throw new InvalidOperationException($"Skill asset '{name}' requires four valid support ranks.");
            }
            if (effect == Effect.InfiltrationMovement && (investment != GrowthSkill.Q || requiredRank != 1 ||
                ranks.Length != GrowthInvestment.Limit ||
                Array.Exists(ranks, rank => rank.energy != 0 || rank.cooldown != 0 || rank.charges != 1)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four passive movement ranks.");

            if (effect == Effect.BioProtection && (investment != GrowthSkill.E || requiredRank != 1 ||
                ranks.Length != GrowthInvestment.Limit || Array.Exists(ranks, rank => !rank.Protection.Valid ||
                    rank.energy != 0 || rank.cooldown != 0 || rank.charges != 1)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid protection ranks.");

            if (effect == Effect.InfiltrationPhase && (investment != GrowthSkill.W || requiredRank != 1 ||
                ranks.Length != GrowthInvestment.Limit || Array.Exists(ranks, rank =>
                    rank.duration <= 0 || rank.range <= 0 || rank.areaRadius <= 0 || rank.areaHealthLoss <= 0 ||
                    rank.charges != 1 || rank.preparation != 0)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid phase status ranks.");

            var data = Array.ConvertAll(ranks, rank => rank.ToRuntime());
            if (effect == Effect.TimedCreatureArea && (investment != ClassSkills.TimedCreatureAreaSlot(id) || requiredRank != 1 ||
                ClassSkills.TimedCreatureAreaRole(id) == null || data.Length != GrowthInvestment.Limit ||
                Array.Exists(data, rank => rank.Range <= 0 || rank.Charges != 1 || rank.Preparation != 0 ||
                    !new TimedCreatureAreaTuning(rank).ValidFor(id))))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid timed area ranks.");
            if (effect == Effect.IndependentAreaSequence && (id != ClassSkills.GrenadierSequenceId ||
                investment != GrowthSkill.R || requiredRank != 1 || data.Length != GrowthInvestment.Limit ||
                Array.Exists(data, rank => rank.Range <= 0 || rank.AreaSpacing <= 0 || rank.Charges != 1 ||
                    rank.Preparation != 0 || !new TimedCreatureAreaTuning(rank).ValidFor(id))))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid area-sequence ranks.");

            if (effect == Effect.MortarPulse && (investment != GrowthSkill.W || requiredRank != 1 ||
                data.Length != GrowthInvestment.Limit || Array.Exists(data, rank => rank.Range <= 0 ||
                    rank.AreaRadius <= 0 || rank.AreaHealthLoss <= 0 || rank.Charges != 1 || rank.Preparation != 0)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid pulse ranks.");
            if (effect == Effect.Overcharge && (investment != GrowthSkill.E || requiredRank != 1 ||
                data.Length != GrowthInvestment.Limit || Array.Exists(data, rank =>
                    rank.Range <= 0 || rank.AreaWidth <= 0 || rank.AreaHealthLoss <= 0 ||
                    rank.Charges != 1 || rank.Preparation != 0)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid rectangular area ranks.");

            if (effect == Effect.PyroBurnTraining && (investment != GrowthSkill.Q || requiredRank != 1 ||
                data.Length != GrowthInvestment.Limit || Array.Exists(data, rank =>
                    rank.Duration < 1 || rank.AreaRadius <= 0 || rank.AreaHealthLoss <= 0 || rank.Energy != 0 || rank.Cooldown != 0)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four passive burn ranks.");
            if (effect == Effect.PyroRelease && (investment != GrowthSkill.R || requiredRank != 1 ||
                data.Length != GrowthInvestment.Limit || Array.Exists(data, rank =>
                    rank.Range <= 0 || rank.AreaAngle <= 0 || rank.AreaHealthLoss <= 0 || rank.Preparation != 0)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid fan area ranks.");

            if (effect == Effect.MutationFrenzy && (investment != GrowthSkill.R || requiredRank != 1 ||
                data.Length != GrowthInvestment.Limit || Array.Exists(data, rank =>
                    rank.AreaRadius <= 0 || rank.AreaHealthLoss <= 0 || rank.AreaEventCount <= 0 ||
                    rank.Charges != 1 || rank.Preparation != 0)))
                throw new InvalidOperationException($"Skill asset '{name}' requires four valid mutation frenzy ranks.");

            if (effect is Effect.MarksmanFocus or Effect.MarksmanAura)
            {
                bool focus = effect == Effect.MarksmanFocus;
                if (investment != (focus ? GrowthSkill.E : GrowthSkill.R) || requiredRank != 1 ||
                    data.Length != GrowthInvestment.Limit || Array.Exists(data, rank => rank.Charges != 1 ||
                        rank.Preparation != 0 || !MarksmanTimedBonus.FromRank(rank, focus).Valid))
                    throw new InvalidOperationException($"Skill asset '{name}' requires four valid marksman support ranks.");
                return new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant, SkillTargetKind.Self, data,
                    null, (actor, _, _) => actor.CanUseIsolatedVitalSkill(DevelopmentRoleCatalog.MarksmanRoleId),
                    labelKey: labelKey, icon: icon, tryCommit: (actor, _, rank) => actor.TryApplyMarksmanBonus(rank, focus));
            }

            return effect switch
            {
                Effect.SelfAid => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data,
                    (actor, _, rank) => actor.ApplySelfAid(rank.Healing),
                    (actor, _, _) => actor.NeedsSkillTreatment(actor.SelfAidTreatment), labelKey: labelKey, icon: icon),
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
                    (actor, target, rank) => actor.CanGrantMedicRecovery(target.Ally ?? actor, rank, Time.timeAsDouble),
                    labelKey: labelKey, icon: icon, damageClassification: GameDamageClassification.SustainedSkillRecovery),
                Effect.MedicRevival => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Corpse, data, null, (_, target, _) => target.Ally.CanRevive, labelKey: labelKey,
                    tryCommit: (actor, target, rank) => target.Ally.Revive(rank.RevivalPercent, actor), icon: icon),
                Effect.PlasmaProtection => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data,
                    (actor, _, rank) => actor.ApplyPlasmaProtection(rank, Time.timeAsDouble),
                    (actor, _, _) => actor.CanUseIsolatedVitalSkill(MatchCoreRules.PyroSpecialistId), labelKey: labelKey, icon: icon),
                Effect.BioRegeneration => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data,
                    (actor, _, rank) => actor.ApplyBioRegeneration(rank, Time.timeAsDouble),
                    (actor, _, _) => actor.CanStartBioRegeneration, labelKey: labelKey, icon: icon,
                    damageClassification: GameDamageClassification.SustainedSkillRecovery),
                Effect.InfiltrationMovement => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data, null, passive: true, labelKey: labelKey, icon: icon),
                Effect.BioProtection => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data, (actor, _, rank) => actor.ToggleBioProtection(rank.BioProtection),
                    (actor, _, _) => actor.CanToggleBioProtection, labelKey: labelKey, icon: icon),
                Effect.InfiltrationPhase => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.MapPoint, data, null,
                    (actor, target, rank) => actor.CanApplyInfiltrationPhase(target.Point, rank), labelKey: labelKey, icon: icon,
                    tryCommit: (actor, target, rank) => actor.TryApplyInfiltrationPhase(target.Point, rank),
                    damageClassification: ClassSkills.EnergyAreaStatus),
                Effect.TimedCreatureArea => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.MapPoint, data, null,
                    (actor, target, rank) => actor.CanStartTimedCreatureArea(id, target.Point, rank), labelKey: labelKey, icon: icon,
                    tryCommit: (actor, target, rank) => actor.TryStartTimedCreatureArea(id, target.Point, rank),
                    damageClassification: id switch
                    {
                        ClassSkills.MortarFieldId => ClassSkills.MortarAreaStatus,
                        ClassSkills.InfiltrationFieldId or ClassSkills.PlasmaStormId => ClassSkills.EnergyAreaStatus,
                        _ => null
                    }),
                Effect.IndependentAreaSequence => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.MapPoint, data, null,
                    (actor, target, rank) => actor.TryPlanGrenadierSequence(target.Point, rank, out _, out _),
                    labelKey: labelKey, icon: icon,
                    tryCommit: (actor, target, rank) => actor.TryStartGrenadierSequence(target.Point, rank)),
                Effect.MortarPulse => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.MapPoint, data, null,
                    (actor, target, rank) => actor.CanApplyMortarPulse(target.Point, rank), labelKey: labelKey, icon: icon,
                    tryCommit: (actor, target, rank) => actor.TryApplyMortarPulse(target.Point, rank),
                    damageClassification: ClassSkills.MortarAreaStatus),
                Effect.Overcharge => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.MapPoint, data, null,
                    (actor, target, rank) => actor.CanApplyOvercharge(target.Point, rank), labelKey: labelKey, icon: icon,
                    tryCommit: (actor, target, rank) => actor.TryApplyOvercharge(target.Point, rank),
                    damageClassification: ClassSkills.EnergyAreaStatus),
                Effect.PyroBurnTraining => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data, null, passive: true, labelKey: labelKey, icon: icon,
                    damageClassification: Encounter.PyroFireStatus),
                Effect.PyroRelease => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data, null,
                    (actor, _, rank) => actor.CanApplyPyroRelease(rank), labelKey: labelKey, icon: icon,
                    tryCommit: (actor, _, rank) => actor.TryApplyPyroRelease(rank), damageClassification: Encounter.PyroFireStatus),
                Effect.MutationFrenzy => new SkillDefinition(id, investment, requiredRank, SkillDelivery.Instant,
                    SkillTargetKind.Self, data, null,
                    (actor, _, rank) => actor.CanApplyMutationFrenzy(rank), labelKey: labelKey, icon: icon,
                    tryCommit: (actor, _, rank) => actor.TryApplyMutationFrenzy(rank),
                    damageClassification: ClassSkills.MutationFrenzyStatus),
                _ => throw new InvalidOperationException($"Skill asset '{name}' has no supported effect.")
            };
        }
    }
}
