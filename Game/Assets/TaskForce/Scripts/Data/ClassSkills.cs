namespace TaskForce.Rts
{
    internal static class ClassSkills
    {
        internal const string Rifleman = "rifleman", Medic = "medic", Scout = "scout";
        private static readonly float[] AccuracyBonus = { 0, .02f, .04f, .06f, .08f };
        private static readonly float[] RifleCritical = { 0, .05f, .10f, .15f, .20f };
        private static readonly float[] ScoutCritical = { 0, .03f, .06f, .09f, .12f };
        private static readonly float[] RifleCriticalDamage = { 0, .5f, 1, 1.5f, 2 };
        private static readonly float[] RadarRadii = { 0, 250, 300, 350, 400 };

        internal const double RadarEnergyPerSecond = 1;
        internal const double MedicRecovery = .5;

        internal static (float Accuracy, float Critical, float CriticalDamage) Marksmanship(string role, int rank) =>
            role switch
            {
                Rifleman => (AccuracyBonus[rank], RifleCritical[rank], RifleCriticalDamage[rank]),
                Scout => (AccuracyBonus[rank], ScoutCritical[rank], 0),
                _ => default
            };

        internal static float RadarRadius(int rank) => RadarRadii[rank];

        internal static double HealingMultiplier(string role, int trainingRank) =>
            role == Medic && trainingRank >= 2 ? 1.2 : 1;

        internal static double RecoveryBonus(string role, int trainingRank) =>
            role == Medic && trainingRank >= 3 ? MedicRecovery : 0;

        private static readonly SkillRankData[] StimulantRanks =
        {
            new(30, 45, duration: 7, movementBonus: .05f, intervalReduction: .05f),
            new(30, 45, duration: 7, movementBonus: .1f, intervalReduction: .075f),
            new(30, 45, duration: 7, movementBonus: .15f, intervalReduction: .1f),
            new(30, 45, duration: 7, movementBonus: .2f, intervalReduction: .15f)
        };

        private static readonly SkillDefinition RifleTraining = new("rifle-marksmanship", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) }, null,
            passive: true, labelKey: "SkillMarksmanship");

        private static readonly SkillDefinition ScoutTraining = new("scout-marksmanship", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) }, null,
            passive: true, labelKey: "SkillMarksmanship");

        private static readonly SkillDefinition RifleStimulant = Stimulant("rifle-stimulant", "SkillStimulant");
        private static readonly SkillDefinition MedicStimulant = Stimulant("medic-stimulant", "SkillMedicStimulant");

        internal static readonly SkillDefinition FirstAid = new("medic-first-aid", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new SkillRankData[]
            {
                new(30, 20, healing: 60), new(35, 20, healing: 90), new(40, 20, healing: 120), new(45, 20, healing: 150)
            }, (actor, target, rank) => actor.ApplySkillTreatment(target.Ally ?? actor, InjuryTreatment.MedicAid, rank.Healing),
            (actor, target, _) => (target.Ally ?? actor).NeedsSkillTreatment(InjuryTreatment.MedicAid), labelKey: "SkillMedicAid");

        internal static readonly SkillDefinition InfectionTreatment = new("medic-infection-aid", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new SkillRankData[]
            {
                new(25, 25, healing: 10), new(30, 25, healing: 20), new(35, 25, healing: 30), new(40, 25, healing: 40)
            }, (actor, target, rank) => actor.ApplySkillTreatment(target.Ally ?? actor, InjuryTreatment.InfectionCure, rank.Healing),
            (actor, target, _) => (target.Ally ?? actor).NeedsSkillTreatment(InjuryTreatment.InfectionCure), labelKey: "SkillMedicInfection");

        internal static readonly SkillDefinition ItemRadar = new("scout-item-radar", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) },
            (actor, _, _) => actor.ToggleItemRadar(), (actor, _, _) => actor.ItemRadarActive || actor.Energy > 0,
            labelKey: "SkillItemRadar");

        private static SkillDefinition Stimulant(string id, string label) => new(id, GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, StimulantRanks,
            (actor, target, rank) => (target.Ally ?? actor).ApplyStimulant(rank, UnityEngine.Time.timeAsDouble),
            (actor, target, rank) => (target.Ally ?? actor).CanApplyStimulant(rank), labelKey: label);

        internal static SkillDefinition Resolve(string role, GrowthSkill slot) => (role, slot) switch
        {
            (Rifleman, GrowthSkill.Q) => RifleTraining,
            (Rifleman, GrowthSkill.E) => RifleStimulant,
            (Medic, GrowthSkill.Q) => FirstAid,
            (Medic, GrowthSkill.W) => InfectionTreatment,
            (Medic, GrowthSkill.E) => MedicStimulant,
            (Scout, GrowthSkill.Q) => ScoutTraining,
            (Scout, GrowthSkill.E) => ItemRadar,
            _ => null
        };
    }
}
