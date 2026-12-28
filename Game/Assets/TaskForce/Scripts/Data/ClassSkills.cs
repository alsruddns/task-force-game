namespace TaskForce.Rts
{
    internal static partial class ClassSkills
    {
        internal const string Rifleman = "rifleman", Medic = "medic", Scout = "scout", Radio = "radio-operator";
        private static readonly float[] RadarRadii = { 0, 250, 300, 350, 400 };

        internal const double RadarEnergyPerSecond = 1;
        internal const double MedicRecovery = .5;
        internal const float MedicContactRange = 1;

        internal static (double Accuracy, double Critical, double CriticalDamage) Marksmanship(string role, int rank)
        {
            var skill = Resolve(role, GrowthSkill.Q);
            return skill?.IsMarksmanship == true && skill.TryGetRank(rank, out var data)
                ? (data.AccuracyBonus, data.CriticalChanceBonus, data.CriticalDamageBonus) : default;
        }

        internal static float RadarRadius(int rank) => RadarRadii[rank];

        internal static double HealingMultiplier(string role, int trainingRank) =>
            role == Medic && trainingRank >= 2 ? 1.2 : 1;

        internal static double RecoveryBonus(string role, int trainingRank) =>
            trainingRank < 3 ? 0 : role switch
            {
                Medic => MedicRecovery,
                Radio => .5,
                _ => 0
            };

        private static readonly SkillRankData[] StimulantRanks =
        {
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .05f, intervalReduction: .05f),
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .1f, intervalReduction: .075f),
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .15f, intervalReduction: .1f),
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .2f, intervalReduction: .15f)
        };

        private static readonly SkillDefinition RifleStimulant = Stimulant("rifle-stimulant", "SkillStimulant", SkillTargetKind.Self,
            RifleStimulantRanks());
        private static readonly SkillDefinition MedicStimulant = Stimulant("medic-stimulant", "SkillMedicStimulant", SkillTargetKind.Support);

        internal static readonly SkillDefinition FirstAid = new("medic-first-aid", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Support, new SkillRankData[]
            {
                new(30, 20, range: MedicContactRange, healing: 60), new(35, 20, range: MedicContactRange, healing: 90),
                new(40, 20, range: MedicContactRange, healing: 120), new(45, 20, range: MedicContactRange, healing: 150)
            }, (actor, target, rank) => actor.ApplySkillTreatment(target.Ally ?? actor, InjuryTreatment.MedicAid, rank.Healing),
            (actor, target, _) => (target.Ally ?? actor).NeedsSkillTreatment(InjuryTreatment.MedicAid), labelKey: "SkillMedicAid");

        internal static readonly SkillDefinition InfectionTreatment = new("medic-infection-aid", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Support, new SkillRankData[]
            {
                new(25, 25, range: MedicContactRange, healing: 10), new(30, 25, range: MedicContactRange, healing: 20),
                new(35, 25, range: MedicContactRange, healing: 30), new(40, 25, range: MedicContactRange, healing: 40)
            }, (actor, target, rank) => actor.ApplySkillTreatment(target.Ally ?? actor, InjuryTreatment.InfectionCure, rank.Healing),
            (actor, target, _) => (target.Ally ?? actor).NeedsSkillTreatment(InjuryTreatment.InfectionCure), labelKey: "SkillMedicInfection");

        internal static readonly SkillDefinition ItemRadar = new("scout-item-radar", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) },
            (actor, _, _) => actor.ToggleItemRadar(), (actor, _, _) => actor.ItemRadarActive || actor.Energy > 0,
            labelKey: "SkillItemRadar");

        internal static readonly SkillDefinition Resurrection = new("medic-resurrection", GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.Corpse, new SkillRankData[]
            {
                new(80, 180, range: MedicContactRange, revivalPercent: 25), new(90, 180, range: MedicContactRange, revivalPercent: 40),
                new(100, 180, range: MedicContactRange, revivalPercent: 55), new(110, 180, range: MedicContactRange, revivalPercent: 70)
            }, null, (actor, target, rank) => target.Ally.CanRevive, labelKey: "SkillResurrection",
            tryCommit: (actor, target, rank) => target.Ally.Revive(rank.RevivalPercent, actor));

        private static SkillRankData[] RifleStimulantRanks()
        {
            var ranks = new SkillRankData[StimulantRanks.Length];
            for (int index = 0; index < ranks.Length; index++)
            {
                var rank = StimulantRanks[index];
                ranks[index] = new SkillRankData(80 + index * 10, rank.Cooldown, range: rank.Range, duration: rank.Duration,
                    movementBonus: rank.MovementBonus, intervalReduction: rank.IntervalReduction);
            }
            return ranks;
        }

        private static SkillDefinition Stimulant(string id, string label, SkillTargetKind targetKind, SkillRankData[] ranks = null) => new(id, GrowthSkill.E, 1,
            SkillDelivery.Instant, targetKind, ranks ?? StimulantRanks,
            (actor, target, rank) => (target.Ally ?? actor).ApplyStimulant(rank, UnityEngine.Time.timeAsDouble),
            (actor, target, rank) => (target.Ally ?? actor).CanApplyStimulant(rank), labelKey: label);

        internal static System.Collections.Generic.IEnumerable<SkillDefinition> BuiltInDefinitions =>
            new[]
            {
                RifleStimulant, FirstAid, InfectionTreatment, MedicStimulant, Resurrection,
                ReconRadar, ItemRadar, ReconLeap, RadioNetwork,
                MachineIncendiary, Firepower, RiotTraining, EngineerBarricade, JavelinExplosiveTraining, JavelinAreaRocket,
                GroupFirstAid, TrainingFlare, TrainingBinoculars, ReconStealth, InstallationRepair
            };

        internal static SkillDefinition Resolve(string role, GrowthSkill slot) => SkillCatalog.Resolve(role, slot, auxiliary: false);
    }
}
