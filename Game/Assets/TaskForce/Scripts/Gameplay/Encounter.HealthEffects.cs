using System;
using UnityEngine;

namespace TaskForce.Rts
{
    // Results are live notifications. Checkpoints retain the effect state, not published results.
    internal readonly struct HealthEffectResult
    {
        internal Guid EventId { get; }
        internal Guid? PrimaryEventId { get; }
        internal bool IsSecondary => PrimaryEventId.HasValue;
        internal string SourceEntityId { get; }
        internal string TargetEntityId { get; }
        internal string EffectId { get; }
        internal GameDamageClassification Classification { get; }
        internal double HealthDelta { get; }
        internal double ShieldDelta { get; }
        internal bool Blocked { get; }
        internal Guid? ActivationId { get; }
        internal bool IsPeriodic { get; }
        internal bool IsCritical { get; }
        private bool IsPrimaryBasicResult => EventId != Guid.Empty && !IsSecondary && !Blocked && !IsPeriodic &&
            Classification.Source == GameDamageSource.BasicAttack;
        internal bool IsPrimaryBasicHealthLoss => IsPrimaryBasicResult && double.IsFinite(HealthDelta) && HealthDelta < 0;
        internal bool IsPrimaryBasicResourceLoss => IsPrimaryBasicHealthLoss ||
            (IsPrimaryBasicResult && double.IsFinite(ShieldDelta) && ShieldDelta < 0);

        internal HealthEffectResult(Guid eventId, Guid? primaryEventId, string sourceEntityId, string targetEntityId,
            string effectId, GameDamageClassification classification, double healthDelta, bool blocked,
            Guid? activationId = null, bool periodic = false, bool critical = false, double shieldDelta = 0)
        {
            EventId = eventId;
            PrimaryEventId = primaryEventId;
            SourceEntityId = sourceEntityId;
            TargetEntityId = targetEntityId;
            EffectId = effectId;
            Classification = classification;
            HealthDelta = healthDelta;
            ShieldDelta = shieldDelta;
            Blocked = blocked;
            ActivationId = activationId;
            IsPeriodic = periodic;
            IsCritical = critical;
        }
    }

    [Serializable]
    internal struct CreatureGradeHpTuning
    {
        public int firstGrade, secondGrade;
        public double fraction;

        internal bool Valid => CheckpointNumber.Time(fraction) && (fraction == 0
            ? firstGrade == 0 && secondGrade == 0
            : firstGrade is >= 1 and <= 4 && secondGrade is >= 1 and <= 4);

        internal double AtGrade(int grade) => grade == firstGrade || grade == secondGrade ? fraction : 0;
    }

    public sealed partial class Encounter
    {
        internal static double SkillHealthAmount(double amount, double typedBonus, double gradeBonus) =>
            amount * (1 + typedBonus + gradeBonus);

        internal void ApplyCreatureSkillHealthResult(Combatant creature, string sourceId, string effectId,
            GameDamageClassification classification, double amount, double typedBonus, double gradeBonus,
            Guid? activationId = null, bool periodic = false)
        {
            double before = creature.CurrentHealth;
            creature.ReceiveDirectHealthDamage(SkillHealthAmount(amount, typedBonus, gradeBonus),
                origin: MatchDamageOrigin.Status, classification: classification);
            ReportCreatureSkillHealthChange(creature, sourceId, effectId, classification, before, amount, activationId, periodic);
        }

        internal void ReportCreatureSkillHealthChange(Combatant creature, string sourceId, string effectId,
            GameDamageClassification classification, double before, double amount, Guid? activationId, bool periodic = false)
        {
            double delta = creature.CurrentHealth - before;
            PublishHealthEffectResult(sourceId, creature.WorldEntityId.ToString("N"), effectId,
                classification, delta, blocked: delta == 0 && amount > 0, activationId: activationId, periodic: periodic);
        }
        internal event Action<HealthEffectResult> HealthEffectResolved;
        private readonly DamageReadouts damageReadouts = new();

        internal void PublishBasicCreatureHealthChange(Combatant creature, SquadUnit owner, double delta, bool critical,
            double shieldDelta = 0)
        {
            var creatureId = creature.WorldEntityId;
            var point = creature.transform.position;
            var result = PublishHealthEffectResult(owner.UnitId, creatureId.ToString("N"), null,
                GameDamageClassification.BasicPhysical, delta, critical: critical, shieldDelta: shieldDelta);
            if (!result.IsPrimaryBasicResourceLoss || !owner.TryGetComponent(out Combatant actor)) return;
            actor.ConsumeRiotSuppressionResult(result, creature);
            if (!result.IsPrimaryBasicHealthLoss) return;
            actor.ConsumeResonanceResult(result, creatureId, point);
            actor.ConsumePyroBurnResult(result, point);
            actor.ConsumeMachineSecondaryHealthResult(result, creature);
            actor.ConsumeMarksmanRearEffect(result, creatureId, point);
        }

        internal HealthEffectResult PublishHealthEffectResult(string sourceEntityId, string targetEntityId, string effectId,
            GameDamageClassification classification, double healthDelta, bool blocked = false, Guid? primaryEventId = null,
            Guid? activationId = null, bool periodic = false, bool critical = false, double shieldDelta = 0)
        {
            if (healthDelta == 0 && shieldDelta == 0 && !blocked) return default;
            var result = new HealthEffectResult(Guid.NewGuid(), primaryEventId, sourceEntityId,
                targetEntityId, effectId, classification, healthDelta, blocked, activationId, periodic, critical, shieldDelta);
            Statistics?.RecordHealthEffect(result);
            if (IsProductionSurvival) damageReadouts.Record(result, Time.timeAsDouble);
            HealthEffectResolved?.Invoke(result);
            return result;
        }
    }
}
