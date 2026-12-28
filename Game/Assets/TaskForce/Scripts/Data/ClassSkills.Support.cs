namespace TaskForce.Rts
{
    internal static partial class ClassSkills
    {
        private static readonly SkillDefinition RadioTraining = new("radio-marksmanship", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) }, null,
            passive: true, labelKey: "SkillMarksmanship");

        internal static readonly SkillDefinition GroupFirstAid = new("group-first-aid", GrowthSkill.Training, 4,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(60, 90, healing: 40, areaRadius: 30) },
            (actor, _, rank) => actor.ApplyGroupAid(rank.AreaRadius, rank.Healing),
            (actor, _, rank) => actor.HasGroupAidTarget(rank.AreaRadius), labelKey: "SkillGroupAid");

        internal static readonly SkillDefinition RadioNetwork = new("radio-network", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new SkillRankData[]
            {
                new(30, 60, duration: 30, areaRadius: 60, cooldownReduction: .1f),
                new(30, 60, duration: 30, areaRadius: 90, cooldownReduction: .1f),
                new(30, 60, duration: 30, areaRadius: 120, cooldownReduction: .1f),
                new(30, 60, duration: 30, areaRadius: 150, cooldownReduction: .1f)
            }, (actor, _, rank) => actor.ApplyRadioNetwork(rank, UnityEngine.Time.timeAsDouble),
            labelKey: "SkillRadioNetwork");

        internal static readonly SkillDefinition TrainingFlare = new("training-flare", GrowthSkill.Training, 2,
            SkillDelivery.Instant, SkillTargetKind.Point, new[] { new SkillRankData(20, 40, range: 300, duration: 20, areaRadius: 300) },
            null, (actor, target, _) => actor.CanPlaceTrainingFlare(target.Point), labelKey: "SkillTrainingFlare",
            tryCommit: (actor, target, rank) => actor.PlaceTrainingFlare(target.Point, rank));
    }
}
