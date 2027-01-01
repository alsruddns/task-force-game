using System;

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
        internal bool Blocked { get; }

        internal HealthEffectResult(Guid eventId, Guid? primaryEventId, string sourceEntityId, string targetEntityId,
            string effectId, GameDamageClassification classification, double healthDelta, bool blocked)
        {
            EventId = eventId;
            PrimaryEventId = primaryEventId;
            SourceEntityId = sourceEntityId;
            TargetEntityId = targetEntityId;
            EffectId = effectId;
            Classification = classification;
            HealthDelta = healthDelta;
            Blocked = blocked;
        }
    }

    public sealed partial class Encounter
    {
        internal event Action<HealthEffectResult> HealthEffectResolved;

        internal void PublishHealthEffectResult(string sourceEntityId, string targetEntityId, string effectId,
            GameDamageClassification classification, double healthDelta, bool blocked = false, Guid? primaryEventId = null)
        {
            if (healthDelta == 0 && !blocked) return;
            var result = new HealthEffectResult(Guid.NewGuid(), primaryEventId, sourceEntityId,
                targetEntityId, effectId, classification, healthDelta, blocked);
            Statistics?.RecordHealthEffect(result);
            HealthEffectResolved?.Invoke(result);
        }
    }
}
