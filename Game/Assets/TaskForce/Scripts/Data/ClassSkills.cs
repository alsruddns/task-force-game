namespace TaskForce.Rts
{
    internal static partial class ClassSkills
    {
        internal const string Rifleman = "rifleman", Medic = "medic", Scout = "scout", Radio = "radio-operator";
        internal const double RadarEnergyPerSecond = 1;
        internal const double MedicRecovery = .5;
        internal const int MedicalKnowledgeEnergy = 100, EnergyTrainingRank = 3;

        internal static int TrainingEnergyCapacity(string role, int trainingRank) =>
            role == Medic && trainingRank >= EnergyTrainingRank ? MedicalKnowledgeEnergy : 0;
        internal const float MedicContactRange = 1;

        internal static (double Accuracy, double Critical, double CriticalDamage) Marksmanship(string role, int rank)
        {
            var skill = Resolve(role, GrowthSkill.Q);
            return skill?.IsMarksmanship == true && skill.TryGetRank(rank, out var data)
                ? (data.AccuracyBonus, data.CriticalChanceBonus, data.CriticalDamageBonus) : default;
        }

        internal static float RadarRadius(int rank) => ItemRadar.TryGetRank(rank, out var data) ? data.AreaRadius : 0;

        internal static double HealingMultiplier(string role, int trainingRank) =>
            role == Medic && trainingRank >= 2 ? 1.2 : 1;

        internal static RecoveryTuning MedicRecoveryTuning(string role, int trainingRank, SkillRankData rank) =>
            new(rank.Duration, (float)(rank.HealthRecovery * HealingMultiplier(role, trainingRank)));

        internal static double RecoveryBonus(string role, int trainingRank) =>
            trainingRank < EnergyTrainingRank ? 0 : role switch
            {
                Medic => MedicRecovery,
                Radio => .5,
                _ => 0
            };

        internal static readonly SkillDefinition RifleFocus = new("rifle-focus-preview", GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.Monster, new SkillRankData[]
            {
                new(50, 160, virtualInventoryUnits: 1),
                new(60, 140, virtualInventoryUnits: 1),
                new(70, 120, virtualInventoryUnits: 2),
                new(80, 90, virtualInventoryUnits: 2)
            }, null, (actor, target, rank) => actor.CanApplyRifleFocus(target.Monster, rank),
            labelKey: "SkillRifleFocus",
            tryCommit: (actor, target, rank) => actor.TryApplyRifleFocus(target.Monster, rank),
            damageClassification: new(GameDamageType.Physical, GameDamageSource.Skill, GameDamageApplication.Unspecified,
                GameDamageShape.Single, GameDamagePolicy.DirectHealth));

        internal static readonly SkillDefinition RifleAreaStatus = new("rifle-area-status", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(60, 25, areaRadius: 15, areaHealthLoss: 500),
                new(70, 25, areaRadius: 15, areaHealthLoss: 600),
                new(80, 25, areaRadius: 15, areaHealthLoss: 700),
                new(90, 25, areaRadius: 15, areaHealthLoss: 800)
            }, null, labelKey: "SkillRifleAreaStatus",
            tryCommit: (actor, target, rank) => actor.TryApplyMonsterAreaHealthStatus(target.Point, rank),
            damageClassification: ExplosiveAreaClassification);

        private static readonly SkillRankData[] StimulantRanks =
        {
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .05f, intervalReduction: .05f),
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .1f, intervalReduction: .075f),
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .15f, intervalReduction: .1f),
            new(30, 45, range: MedicContactRange, duration: 7, movementBonus: .2f, intervalReduction: .15f)
        };

        internal const string RifleStimulantId = "rifle-stimulant";
        private static readonly SkillDefinition RifleStimulant = Stimulant(RifleStimulantId, "SkillStimulant", SkillTargetKind.Self,
            RifleStimulantRanks());

        internal static float StimulantIntervalReference(int rank) =>
            RifleStimulant.TryGetRank(rank, out var data) ? data.IntervalReduction : 0;
        internal const string MedicStimulantId = "medic-stimulant";
        private static readonly SkillDefinition MedicStimulant = new(MedicStimulantId, GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Support, StimulantRanks, null,
            (actor, target, rank) => (target.Ally ?? actor).CanApplyStimulant(rank), labelKey: "SkillMedicStimulant",
            applyPresentedSupport: (actor, target, rank) =>
                (target.Ally ?? actor).ApplyStimulant(rank, UnityEngine.Time.timeAsDouble));

        internal const string FirstAidId = "medic-first-aid";
        internal static SkillDefinition FirstAid => SkillCatalog.Find(FirstAidId);

        internal const string InfectionTreatmentId = "medic-infection-aid";
        internal static SkillDefinition InfectionTreatment => SkillCatalog.Find(InfectionTreatmentId);

        internal static readonly SkillDefinition ItemRadar = new("scout-item-radar", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new SkillRankData[]
            {
                new(0, 0, areaRadius: 250), new(0, 0, areaRadius: 300),
                new(0, 0, areaRadius: 350), new(0, 0, areaRadius: 400)
            },
            (actor, _, _) => actor.ToggleItemRadar(), (actor, _, _) => actor.ItemRadarActive || actor.Energy > 0,
            labelKey: "SkillItemRadar");

        internal const string ResurrectionId = "medic-resurrection";
        internal static SkillDefinition Resurrection => SkillCatalog.Find(ResurrectionId);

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
                RifleAreaStatus, RifleStimulant, RifleFocus, MedicStimulant, PyroMovement, RescueAid, BioAdaptation, InfiltrationFloorMove, LogisticsBasicSupply, LogisticsSpecialSupply, LogisticsGearSupply, LogisticsLoadTraining, LogisticsSupplyShare,
                ReconRadar, ItemRadar, ReconLeap, RadioNetwork, RadioSurvey, RadioAreaSequence, SupplyScan, EnergyRecoveryTraining, SurveyFacility, SurveyEnergyTraining, ManaPractice, CreatureDisruption, DemolitionAreaTraining, DemolitionPlacementW.Value, DemolitionPlacementE.Value, MarkerRecovery, CreatureLink, TankSupportProtection, TankSupportSummon, TankSupportRepair, TankSpecialization, StaticSupport, StaticSupportDurationTraining, StaticSupportSpecialization,
                MachineIncendiary, MarksmanRearEffect, Firepower, MachineTimedArea, RiotTraining, RiotAreaStatus, RiotStunArea, RiotBreakthrough, SniperVulnerability, SniperModeSelector, SniperFocusedStatus, EngineerBarricade, EngineerAirInstallation, EngineerGroundInstallation, EngineerCompanion, JavelinExplosiveTraining, JavelinAirAreaStatus, JavelinAreaRocket, JavelinHeavyAreaStatus,
                TrainingFlare, TrainingBinoculars, ReconStealth, InstallationRepair, RadioSupply, GrenadierBasicTraining, GrenadierAcceleration.Value, ResonanceDefinition.Value, MortarRadius.Value, MortarRecovery.Value
            };

        internal static SkillDefinition Resolve(string role, GrowthSkill slot) => SkillCatalog.Resolve(role, slot, auxiliary: false);

        internal static bool CanInvestSlot(string role, GrowthSkill slot) =>
            slot == GrowthSkill.Training || Resolve(role, slot)?.Implemented == true;
    }
}
