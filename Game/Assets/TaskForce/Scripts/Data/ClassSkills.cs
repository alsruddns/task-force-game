namespace TaskForce.Rts
{
    internal static partial class ClassSkills
    {
        internal const string Rifleman = "rifleman", Medic = "medic", Scout = "scout", Radio = "radio-operator";
        private static readonly float[] RadarRadii = { 0, 250, 300, 350, 400 };

        internal const double RadarEnergyPerSecond = 1;
        internal const double MedicRecovery = .5;
        internal const int MedicalKnowledgeEnergy = 100;

        internal static int TrainingEnergyCapacity(string role, int trainingRank) =>
            role == Medic && trainingRank >= 3 ? MedicalKnowledgeEnergy : 0;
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
                new(60, 20, range: MedicContactRange, healing: 150), new(70, 20, range: MedicContactRange, healing: 200),
                new(80, 20, range: MedicContactRange, healing: 250), new(90, 20, range: MedicContactRange, healing: 300)
            }, (actor, target, rank) => actor.ApplySkillTreatment(target.Ally ?? actor, InjuryTreatment.MedicAid, rank.Healing),
            (actor, target, _) => (target.Ally ?? actor).NeedsSkillTreatment(InjuryTreatment.MedicAid), labelKey: "SkillMedicAid");

        internal static readonly SkillDefinition InfectionTreatment = new("medic-infection-aid", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Support, new SkillRankData[]
            {
                new(60, 25, range: MedicContactRange, duration: 60, healthRecovery: 2),
                new(70, 25, range: MedicContactRange, duration: 70, healthRecovery: 3),
                new(80, 25, range: MedicContactRange, duration: 80, healthRecovery: 4),
                new(90, 25, range: MedicContactRange, duration: 90, healthRecovery: 5)
            }, (actor, target, rank) => actor.ApplyMedicRecovery(target.Ally ?? actor, rank, UnityEngine.Time.timeAsDouble),
            (actor, target, rank) => (target.Ally ?? actor).CanReceiveMedicRecovery(rank, UnityEngine.Time.timeAsDouble),
            labelKey: "SkillMedicInfection");

        internal static readonly SkillDefinition ItemRadar = new("scout-item-radar", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) },
            (actor, _, _) => actor.ToggleItemRadar(), (actor, _, _) => actor.ItemRadarActive || actor.Energy > 0,
            labelKey: "SkillItemRadar");

        internal static readonly SkillDefinition Resurrection = new("medic-resurrection", GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.Corpse, new SkillRankData[]
            {
                new(80, 180, range: MedicContactRange, preparation: 4, revivalPercent: 25),
                new(90, 160, range: MedicContactRange, preparation: 3, revivalPercent: 40),
                new(100, 120, range: MedicContactRange, preparation: 2, revivalPercent: 55),
                new(110, 90, range: MedicContactRange, preparation: 1.5, revivalPercent: 70)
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
                GroupFirstAid, TrainingFlare, TrainingBinoculars, ReconStealth, InstallationRepair, RadioSupply
            };

        internal static SkillDefinition Resolve(string role, GrowthSkill slot) => SkillCatalog.Resolve(role, slot, auxiliary: false);
    }
}
