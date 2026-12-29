namespace TaskForce.Rts
{
    public enum SupportActionPhase { Approaching, Preparing, Interrupted, Completed }

    // Pure presentation data. Only Completed should start a success effect.
    public readonly struct SupportActionPresentation
    {
        public string ActionId { get; }
        public string SkillId { get; }
        public string SourceUnitId { get; }
        public string TargetUnitId { get; }
        public SupportActionPhase Phase { get; }
        public double PreparationSeconds { get; }
        public double RemainingSeconds { get; }

        internal SupportActionPresentation(string actionId, string skillId, string sourceUnitId, string targetUnitId,
            SupportActionPhase phase, double preparationSeconds, double remainingSeconds)
        {
            ActionId = actionId;
            SkillId = skillId;
            SourceUnitId = sourceUnitId;
            TargetUnitId = targetUnitId;
            Phase = phase;
            PreparationSeconds = preparationSeconds;
            RemainingSeconds = remainingSeconds;
        }

        internal SupportActionPresentation At(SupportActionPhase phase, double remainingSeconds) =>
            new(ActionId, SkillId, SourceUnitId, TargetUnitId, phase, PreparationSeconds, remainingSeconds);
    }
}
