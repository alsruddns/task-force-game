namespace TaskForce.Rts
{
    internal static partial class ClassSkills
    {
        internal const string Engineer = "engineer";
        // Previous rank tables remain a compatibility boundary for effects saved without tuning.
        internal const double LegacyPlasmaDuration = 8, LegacyBioRecoveryDuration = 3;
        private static readonly int[] LegacyPlasmaCapacities = { 500, 700, 900, 1200 };
        internal static int LegacyPlasmaCapacity(int rank) => LegacyPlasmaCapacities[rank - 1];
        internal static double LegacyBioRecoveryRate(int rank, bool trained) =>
            (100 + rank * 100) * (trained ? 120 : 100) / 100 / LegacyBioRecoveryDuration;
        internal const int BioStabilizationTrainingRank = 2, BioRecoveryTrainingRank = 3, MutationMasteryRank = 4;
        internal const string MarksmanFocusId = "marksman-focus-stance", MarksmanAuraId = "marksman-squad-aura";
        internal const int MarksmanMasteryRank = 4;
        internal static readonly GameDamageClassification MutationFrenzyStatus =
            new(GameDamageType.Physical, GameDamageSource.Skill, shape: GameDamageShape.Area);
        internal static readonly GameDamageClassification EnergyAreaStatus =
            new(GameDamageType.Energy, GameDamageSource.Skill, shape: GameDamageShape.Area);
        internal const string MutationFrenzyId = "bio-mutation-frenzy";
        internal static SkillDefinition MutationFrenzy => SkillCatalog.Find(MutationFrenzyId);
        internal const int BioRecoveryTrainingBonusPercent = 20;

        internal static SkillDefinition PlasmaProtection => SkillCatalog.Find("pyro-plasma-protection");

        internal const string PyroMovementId = "pyro-movement-support";
        private static readonly System.Lazy<SkillDefinition> IsolatedPyroMovement = new(() =>
            new SkillDefinition(PyroMovementId, GrowthSkill.E, 1, SkillDelivery.Instant, SkillTargetKind.Self,
                PyroMovementRanks(), (actor, _, rank) => actor.ApplyStimulant(rank, UnityEngine.Time.timeAsDouble),
                (actor, _, rank) => actor.CanUseIsolatedVitalSkill(MatchCoreRules.PyroSpecialistId) && actor.CanApplyStimulant(rank),
                labelKey: "SkillPyroStimulant"));
        internal static SkillDefinition PyroMovement => IsolatedPyroMovement.Value;

        internal static readonly SkillDefinition BioAdaptation = new("bio-adaptation", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[]
            {
                new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0)
            }, null, passive: true, labelKey: "SkillBioAdaptation");

        internal const string BioRegenerationId = "bio-self-regeneration";
        internal static SkillDefinition BioRegeneration => SkillCatalog.Find(BioRegenerationId);

        internal static SkillDefinition BioProtection => SkillCatalog.Find("bio-mutation-protection");

        internal static SkillDefinition InfiltrationMovement => SkillCatalog.Find("infiltration-movement-training");

        internal const string InfiltrationPhaseId = "infiltration-phase";
        internal static SkillDefinition InfiltrationPhase => SkillCatalog.Find(InfiltrationPhaseId);
        internal const string InfiltrationFieldId = "infiltration-energy-field";
        internal static SkillDefinition InfiltrationField => SkillCatalog.Find(InfiltrationFieldId);
        internal const int PyroAdaptationRank = 2, PyroEliteRank = 3, PyroHeatControlRank = 4;
        internal static int PyroAdaptationPoints(int training) =>
            training >= PyroAdaptationRank ? SkillCatalog.PyroTrainingActionSpeedPoints : 0;
        internal static float PyroBurnTrainingExtension(int training) =>
            training >= PyroHeatControlRank ? SkillCatalog.PyroTrainingBurnSeconds : 0;

        internal const string PyroBurnTrainingId = "pyro-burn-training";
        internal const string PyroReleaseId = "pyro-release";
        internal static SkillDefinition PyroBurnTraining => SkillCatalog.Find(PyroBurnTrainingId);
        internal static SkillDefinition PyroRelease => SkillCatalog.Find(PyroReleaseId);

        internal const string OverchargeId = "energy-overcharge";
        internal const int OverchargeTrainingRank = 3;
        internal const string ResonanceId = "energy-resonance";
        internal const int ResonanceMasteryRank = 4;
        private static readonly System.Lazy<SkillDefinition> ResonanceDefinition = new(() =>
            new SkillDefinition(ResonanceId, GrowthSkill.W, 1, SkillDelivery.Instant, SkillTargetKind.Self,
                System.Array.ConvertAll(SkillCatalog.Resonance.jumps, count => new SkillRankData(0, 0, areaEventCount: count)),
                null, (actor, _, _) => actor.CanToggleResonance, labelKey: "SkillResonance",
                tryCommit: (actor, _, _) => actor.TryToggleResonance()));
        internal static SkillDefinition Overcharge => SkillCatalog.Find(OverchargeId);

        internal const string PlasmaStormId = "plasma-storm";
        internal static SkillDefinition PlasmaStorm => SkillCatalog.Find(PlasmaStormId);

        internal const string MortarRole = "mortar-specialist";
        internal const string MortarPulseId = "mortar-area-pulse", MortarFieldId = "mortar-area-field";
        internal const string MortarRadiusId = "mortar-area-radius", MortarRecoveryId = "mortar-cooldown-recovery";
        private static DevelopmentSourceBuffRules MortarRules => DevelopmentRoleCatalog.Find(MortarRole).SourceBuff;

        internal static double MortarRadiusBonus(int rank) => rank > 0 ? MortarRules.qReference[rank - 1] / 100d : 0;
        internal static bool UsesMortarRadius(string id) => id is MortarPulseId or MortarFieldId;
        internal static bool UsesGiantSlayer(string id) => id is MutationFrenzyId or InfiltrationPhaseId or InfiltrationFieldId
            or OverchargeId or PlasmaStormId or PyroReleaseId or PyroBurnTrainingId or MortarPulseId or MortarFieldId;

        private static readonly System.Lazy<SkillDefinition> MortarRadius = new(() =>
            new SkillDefinition(MortarRadiusId, GrowthSkill.Q, 1, SkillDelivery.Instant, SkillTargetKind.Self,
                System.Array.ConvertAll(MortarRules.qReference, points => new SkillRankData(0, 0, areaRadiusBonus: points / 100d)),
                null, passive: true, labelKey: "SkillMortarRadius"));

        private static readonly System.Lazy<SkillDefinition> MortarRecovery = new(() =>
            new SkillDefinition(MortarRecoveryId, GrowthSkill.E, 1, SkillDelivery.Instant, SkillTargetKind.Self,
                System.Array.ConvertAll(MortarRules.values, points => new SkillRankData(MortarRules.cost, MortarRules.cooldown,
                    duration: MortarRules.duration, cooldownProgressBonus: points / 100d)),
                null, (actor, _, _) => actor.CanUseIsolatedVitalSkill(MortarRole), labelKey: "SkillMortarRecovery",
                tryCommit: (actor, _, rank) => actor.TryApplyMortarRecovery(rank)));

        internal const string GrenadierRole = "grenadier", GrenadierSequenceId = "grenadier-area-sequence";
        internal static readonly SkillDefinition GrenadierBasicTraining = new("grenadier-basic-training", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[]
            {
                new SkillRankData(0, 0, attackBonus: .05f), new SkillRankData(0, 0, attackBonus: .10f),
                new SkillRankData(0, 0, attackBonus: .15f), new SkillRankData(0, 0, attackBonus: .20f)
            }, null, passive: true, labelKey: "SkillGrenadierBasicTraining");

        internal const int AreaEquipmentTrainingRank = 2, AreaSupportMasteryRank = 4;
        internal static bool HasMapAreaTraining(string role) => role is MortarRole or GrenadierRole;
        internal static readonly GameDamageClassification MortarAreaStatus =
            new(GameDamageType.Explosive, GameDamageSource.Skill, shape: GameDamageShape.Area);
        internal const string GrenadierSlowAreaId = "grenadier-slow-area", GrenadierAccelerationId = "grenadier-tactical-acceleration";

        private static SkillDefinition CreateGrenadierAcceleration()
        {
            var rules = DevelopmentRoleCatalog.Find(GrenadierRole).SourceBuff;
            var ranks = System.Array.ConvertAll(rules.values, points => new SkillRankData(rules.cost, rules.cooldown,
                duration: rules.duration, actionSpeedBonus: points / 100d));
            return new SkillDefinition(GrenadierAccelerationId, GrowthSkill.E, 1, SkillDelivery.Instant,
                SkillTargetKind.Self, ranks, null, (actor, _, _) => actor.CanUseIsolatedVitalSkill(GrenadierRole),
                labelKey: "SkillGrenadierAcceleration", tryCommit: (actor, _, rank) => actor.TryApplyGrenadierAcceleration(rank));
        }

        private static readonly System.Lazy<SkillDefinition> GrenadierAcceleration = new(CreateGrenadierAcceleration);

        internal static GrowthSkill TimedCreatureAreaSlot(string skillId) =>
            skillId == GrenadierSlowAreaId ? GrowthSkill.W : GrowthSkill.R;

        internal static string TimedCreatureAreaRole(string skillId) => skillId switch
        {
            GrenadierSlowAreaId or GrenadierSequenceId => GrenadierRole,
            RadioAreaSequenceId => Radio,
            MortarFieldId => MortarRole,
            InfiltrationFieldId => MatchCoreRules.InfiltrationSpecialistId,
            PlasmaStormId => MatchCoreRules.EnergySpecialistId,
            _ => null
        };

        internal const string InfiltrationFloorMoveId = "infiltration-floor-move";
        internal const int WireMasteryRank = 4;
        internal static readonly SkillDefinition InfiltrationFloorMove = new(InfiltrationFloorMoveId, GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new[]
            {
                new SkillRankData(40, 45, range: 150), new SkillRankData(40, 45, range: 200),
                new SkillRankData(40, 45, range: 250), new SkillRankData(40, 45, range: 300)
            }, null, (actor, target, rank) => actor.TryPlanInfiltrationMove(target.Point, rank.Range, out _, out _),
            labelKey: "SkillInfiltrationFloorMove",
            tryCommit: (actor, target, rank) => actor.TryStartInfiltrationMove(target.Point, rank.Range));

        internal static readonly SkillDefinition RescueAid = new(SurvivalObjectiveRules.RescueAidSkillId, GrowthSkill.Q,
            SurvivalObjectiveRules.RescueAidLevel, SkillDelivery.Instant, SkillTargetKind.Ally,
            new[] { new SkillRankData(SurvivalObjectiveRules.RescueAidEnergy, SurvivalObjectiveRules.RescueAidCooldown,
                range: SurvivalObjectiveRules.RescueAidRange, healing: SurvivalObjectiveRules.RescueAidHealth) },
            (actor, target, rank) => target.Ally.TryHeal(rank.Healing, actor),
            (_, target, _) => target.Ally is { CanReceiveMatchEffects: true } ally && ally.CurrentHealth < ally.Maximum,
            labelKey: "SkillRescueAid");

        internal static SkillDefinition IsolatedSupportSkill(string role, GrowthSkill slot) => (role, slot) switch
        {
            (SurvivalObjectiveRules.RescueRoleId, GrowthSkill.Q) => RescueAid,
            (MatchCoreRules.PyroSpecialistId, GrowthSkill.Q) => PyroBurnTraining,
            (MatchCoreRules.PyroSpecialistId, GrowthSkill.W) => PlasmaProtection,
            (MatchCoreRules.PyroSpecialistId, GrowthSkill.E) => PyroMovement,
            (MatchCoreRules.PyroSpecialistId, GrowthSkill.R) => PyroRelease,
            (MatchCoreRules.BioEnhancedOperativeId, GrowthSkill.Q) => BioAdaptation,
            (MatchCoreRules.BioEnhancedOperativeId, GrowthSkill.W) => BioRegeneration,
            (MatchCoreRules.BioEnhancedOperativeId, GrowthSkill.E) => BioProtection,
            (MatchCoreRules.BioEnhancedOperativeId, GrowthSkill.R) => MutationFrenzy,
            (MortarRole, GrowthSkill.Q) => MortarRadius.Value,
            (MortarRole, GrowthSkill.W) => SkillCatalog.Find(MortarPulseId),
            (MortarRole, GrowthSkill.E) => MortarRecovery.Value,
            (MortarRole, GrowthSkill.R) => SkillCatalog.Find(MortarFieldId),
            (GrenadierRole, GrowthSkill.Q) => GrenadierBasicTraining,
            (GrenadierRole, GrowthSkill.W) => SkillCatalog.Find(GrenadierSlowAreaId),
            (GrenadierRole, GrowthSkill.E) => GrenadierAcceleration.Value,
            (GrenadierRole, GrowthSkill.R) => SkillCatalog.Find(GrenadierSequenceId),
            (DevelopmentRoleCatalog.MarksmanRoleId, GrowthSkill.Q) => SkillCatalog.Find("rifle-marksmanship"),
            (DevelopmentRoleCatalog.MarksmanRoleId, GrowthSkill.W) => MarksmanRearEffect,
            (DevelopmentRoleCatalog.MarksmanRoleId, GrowthSkill.E) => SkillCatalog.Find(MarksmanFocusId),
            (DevelopmentRoleCatalog.MarksmanRoleId, GrowthSkill.R) => SkillCatalog.Find(MarksmanAuraId),
            (MatchCoreRules.InfiltrationSpecialistId, GrowthSkill.Q) => InfiltrationMovement,
            (MatchCoreRules.InfiltrationSpecialistId, GrowthSkill.W) => InfiltrationPhase,
            (MatchCoreRules.InfiltrationSpecialistId, GrowthSkill.E) => InfiltrationFloorMove,
            (MatchCoreRules.InfiltrationSpecialistId, GrowthSkill.R) => InfiltrationField,
            (DevelopmentRoleCatalog.LogisticsRoleId, GrowthSkill.Q) => LogisticsLoadTraining,
            (DevelopmentRoleCatalog.LogisticsRoleId, GrowthSkill.W) => LogisticsBasicSupply,
            (DevelopmentRoleCatalog.LogisticsRoleId, GrowthSkill.E) => LogisticsSpecialSupply,
            (DevelopmentRoleCatalog.LogisticsRoleId, GrowthSkill.R) => LogisticsGearSupply,
            (DevelopmentRoleCatalog.SupplyScanRoleId, GrowthSkill.E) => SupplyScan,
            (DevelopmentRoleCatalog.SupplyScanRoleId, GrowthSkill.W) => StaticSupport,
            (DevelopmentRoleCatalog.SupplyScanRoleId, GrowthSkill.Q) => StaticSupportDurationTraining,
            (DevelopmentRoleCatalog.SupplyScanRoleId, GrowthSkill.R) => StaticSupportSpecialization,
            (DevelopmentRoleCatalog.ElectronicWarfareRoleId, GrowthSkill.W) => SurveyFacility,
            (DevelopmentRoleCatalog.ElectronicWarfareRoleId, GrowthSkill.Q) => SurveyEnergyTraining,
            (DevelopmentRoleCatalog.ElectronicWarfareRoleId, GrowthSkill.E) => ManaPractice,
            (DevelopmentRoleCatalog.ElectronicWarfareRoleId, GrowthSkill.R) => CreatureDisruption,
            (DevelopmentDemolition.RoleId, GrowthSkill.Q) => DemolitionAreaTraining,
            (DevelopmentDemolition.RoleId, GrowthSkill.W) => DemolitionPlacementW.Value,
            (DevelopmentDemolition.RoleId, GrowthSkill.E) => DemolitionPlacementE.Value,
            (DevelopmentDemolition.RoleId, GrowthSkill.R) => CreatureLink,
            (DevelopmentRoleCatalog.TankSupportRoleId, GrowthSkill.Q) => TankSupportProtection,
            (DevelopmentRoleCatalog.TankSupportRoleId, GrowthSkill.W) => TankSupportSummon,
            (DevelopmentRoleCatalog.TankSupportRoleId, GrowthSkill.E) => TankSupportRepair,
            (DevelopmentRoleCatalog.TankSupportRoleId, GrowthSkill.R) => TankSpecialization,
            (MatchCoreRules.EnergySpecialistId, GrowthSkill.Q) => EnergyRecoveryTraining,
            (MatchCoreRules.EnergySpecialistId, GrowthSkill.W) => ResonanceDefinition.Value,
            (MatchCoreRules.EnergySpecialistId, GrowthSkill.E) => Overcharge,
            (MatchCoreRules.EnergySpecialistId, GrowthSkill.R) => PlasmaStorm,
            _ => null
        };

        internal static int BioRecoveryTotal(SkillRankData rank, bool trained) =>
            rank.Healing * (trained ? 100 + BioRecoveryTrainingBonusPercent : 100) / 100;

        private static SkillRankData[] PyroMovementRanks()
        {
            var ranks = RifleStimulantRanks();
            for (int i = 0; i < ranks.Length; i++)
            {
                var rank = ranks[i];
                ranks[i] = new SkillRankData(rank.Energy, rank.Cooldown, duration: rank.Duration,
                    movementBonus: rank.MovementBonus);
            }
            return ranks;
        }

        private static GameDamageClassification ExplosiveAreaClassification => new(GameDamageType.Explosive,
            GameDamageSource.Skill, GameDamageApplication.Instant, GameDamageShape.Area, GameDamagePolicy.DirectHealth);

        internal const int EngineerFacilityHealth = 300, EngineerFacilityEnergy = 300;
        internal const float EngineerFacilityIdleRecovery = 1;
        internal static readonly SkillDefinition EngineerAirInstallation =
            EngineerInstallation("engineer-air-installation-preview", GrowthSkill.W, "SkillEngineerAirInstallation",
                InstallationKind.EngineerAirFacility);
        internal static readonly SkillDefinition EngineerGroundInstallation =
            EngineerInstallation("engineer-ground-installation-preview", GrowthSkill.E, "SkillEngineerGroundInstallation",
                InstallationKind.EngineerGroundFacility);

        private static SkillDefinition EngineerInstallation(string id, GrowthSkill slot, string label, InstallationKind kind) =>
            new(id, slot, 1, SkillDelivery.Instant, SkillTargetKind.Placement,
                new[] { EngineerInstallationRank(1), EngineerInstallationRank(2), EngineerInstallationRank(3),
                    EngineerInstallationRank(4) }, null,
                (actor, target, rank) => actor.CanPlaceEngineerFacility(kind, target.Point, rank), labelKey: label,
                tryCommit: (actor, target, rank) => actor.PlaceEngineerFacility(kind, target.Point, target.Yaw, rank),
                damageClassification: new(GameDamageType.Explosive, GameDamageSource.Installation));

        private static SkillRankData EngineerInstallationRank(int limit) =>
            new(40, 60, range: Encounter.PlacementReach, preparation: 1.5, installationHealth: EngineerFacilityHealth,
                installationPreview: new InstallationPreviewRules(limit, EngineerFacilityEnergy, persistsUntilRemoved: true));

        internal static SkillDefinition EngineerFacilitySkill(InstallationKind kind) => kind switch
        {
            InstallationKind.EngineerAirFacility => EngineerAirInstallation,
            InstallationKind.EngineerGroundFacility => EngineerGroundInstallation,
            _ => null
        };

        internal static readonly SkillDefinition EngineerBarricade = new("engineer-barricade", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Placement, new[]
            {
                new SkillRankData(40, 15, preparation: 1.5, installationHealth: 500),
                new SkillRankData(40, 15, preparation: 1.5, installationHealth: 750),
                new SkillRankData(40, 15, preparation: 1.5, installationHealth: 1000),
                new SkillRankData(40, 15, preparation: 1.5, installationHealth: 1250)
            }, null, (actor, target, _) => actor.CanPlaceSkillBarricade(target.Point, target.Yaw), labelKey: "SkillBarricade",
            tryCommit: (actor, target, rank) => actor.PlaceSkillBarricade(target.Point, target.Yaw, rank.InstallationHealth));

        internal const string EngineerCompanionId = "engineer-support-companion";
        internal static readonly SkillDefinition EngineerCompanion = new(EngineerCompanionId, GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(40, 30, charges: 2) },
            null, (actor, target, _) => actor.CanCreateEngineerCompanion(target.CompanionRole), labelKey: "SkillEngineerCompanion",
            tryCommit: (actor, target, _) => actor.CreateEngineerCompanion(target.CompanionRole));

        internal const double EngineerInstallationHealthMultiplier = 1.2;
        internal const float DefensivePositionRadius = 60;
        internal const double DefensivePositionReduction = .15;

        internal static readonly SkillDefinition InstallationRepair = new("engineer-repair", GrowthSkill.Training, 2,
            SkillDelivery.Instant, SkillTargetKind.Installation, new[] { new SkillRankData(0, 0) },
            null, labelKey: "SkillInstallationRepair", tryCommit: (actor, target, _) => actor.StartInstallationRepair(target.Structure));

        internal const string MachineGunner = "machine-gunner", Sniper = "sniper", Riot = "riot-control";
        internal static readonly SkillDefinition MachineTimedArea = new("machine-timed-area", GrowthSkill.R, 1,
            SkillDelivery.Sustained, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(60, 90, duration: 4, tick: 1, areaRadius: 50, areaHealthLoss: 300),
                new(70, 90, duration: 5, tick: 1, areaRadius: 50, areaHealthLoss: 400),
                new(80, 90, duration: 6, tick: 1, areaRadius: 50, areaHealthLoss: 500),
                new(90, 90, duration: 7, tick: 1, areaRadius: 50, areaHealthLoss: 600)
            }, (actor, target, rank) => actor.TryApplyMonsterAreaHealthStatus(target.Point, rank),
            (actor, target, _) => actor.CanApplyMonsterAreaStatus(target.Point),
            labelKey: "SkillMachineTimedArea", stopsOnMovement: true,
            damageClassification: new(GameDamageType.Physical, GameDamageSource.Skill, GameDamageApplication.Sustained,
                GameDamageShape.Area, GameDamagePolicy.DirectHealth));

        internal const double SuppressionSeconds = 2;
        internal const float EliteStaminaBonus = 20, EliteMoveBonus = .1f, GuardShieldBonus = 20;
        internal const int RiotGuardTrainingRank = 2;
        internal const float VeteranReloadReduction = .3f;

        internal static float SuppressionFraction(string role, int rank) => role switch
        {
            Riot when rank > 0 => .05f * (rank + 1),
            _ => 0
        };

        internal static double SuppressionDuration(int monsterGrade) => SuppressionSeconds * (monsterGrade switch
        {
            3 => .5,
            4 => .25,
            _ => 1
        });

        internal const string Javelin = "javelin";
        internal const int HeavyEquipmentTrainingRank = 4, HeavyEquipmentEnergyReductionPercent = 10;

        internal static int TrainingSkillEnergyCost(string role, int trainingRank, int cost) =>
            role == Javelin && trainingRank >= HeavyEquipmentTrainingRank
                ? (int)System.Math.Ceiling(cost * (100d - HeavyEquipmentEnergyReductionPercent) / 100d)
                : cost;

        internal static int EliteTrainingRank(string role) => role switch
        {
            Rifleman or MachineGunner or Riot or "javelin" or DevelopmentRoleCatalog.MarksmanRoleId or MortarRole or GrenadierRole => 3,
            MatchCoreRules.PyroSpecialistId => PyroEliteRank,
            Scout => 4,
            _ => 0
        };

        internal static bool HasEliteTraining(string role, int rank)
        {
            int required = EliteTrainingRank(role);
            return required > 0 && rank >= required;
        }

        private static SkillDefinition CombatPassive(string id, GrowthSkill slot, string label) =>
            new(id, slot, 1, SkillDelivery.Instant, SkillTargetKind.Self,
                new[] { new SkillRankData(0, 0) }, null, passive: true, labelKey: label);

        internal const double MarksmanRearEffectEnergyPerSecond = 1;
        internal static readonly SkillDefinition MarksmanRearEffect = new("marksman-rear-effect", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new SkillRankData[]
            {
                new(0, 0, range: 3, areaWidth: 1, secondaryHealthFraction: .50),
                new(0, 0, range: 3, areaWidth: 1, secondaryHealthFraction: .60),
                new(0, 0, range: 3, areaWidth: 1, secondaryHealthFraction: .70),
                new(0, 0, range: 3, areaWidth: 1, secondaryHealthFraction: .80)
            }, (actor, _, _) => actor.ToggleMarksmanRearEffect(),
            (actor, _, _) => actor.CanToggleMarksmanRearEffect, labelKey: "SkillMarksmanRearEffect",
            damageClassification: new(GameDamageType.Physical, GameDamageSource.Skill, shape: GameDamageShape.Area));

        internal const double MachineSecondaryHealthEnergyPerSecond = 1;
        internal static readonly SkillDefinition MachineIncendiary = new("machine-incendiary", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new SkillRankData[]
            {
                new(0, 0, areaRadius: 1, secondaryHealthFraction: .40),
                new(0, 0, areaRadius: 1, secondaryHealthFraction: .50),
                new(0, 0, areaRadius: 1, secondaryHealthFraction: .60),
                new(0, 0, areaRadius: 1, secondaryHealthFraction: .70)
            }, (actor, _, _) => actor.ToggleMachineSecondaryHealth(),
            (actor, _, _) => actor.CanToggleMachineSecondaryHealth, labelKey: "SkillMachineIncendiary",
            damageClassification: new(GameDamageType.Fire, GameDamageSource.Skill));

        private static readonly SkillDefinition JavelinExplosiveTraining = new("javelin-explosive-training", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[]
            {
                new SkillRankData(0, 0, passiveEffectBonus: .05), new SkillRankData(0, 0, passiveEffectBonus: .10),
                new SkillRankData(0, 0, passiveEffectBonus: .15), new SkillRankData(0, 0, passiveEffectBonus: .20)
            }, null, passive: true, labelKey: "SkillJavelinExplosiveTraining",
            passiveEffectCategory: GameEffectCategory.Burst);

        internal static readonly SkillDefinition JavelinAirAreaStatus = new("javelin-air-area-status", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 1250),
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 1750),
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 2000),
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 2500)
            }, null, labelKey: "SkillJavelinAirAreaStatus",
            tryCommit: (actor, target, rank) => actor.TryApplyMonsterAreaHealthStatus(
                target.Point, rank, GameEffectCategory.Burst, MonsterHabitat.Air),
            damageClassification: ExplosiveAreaClassification);

        internal static readonly SkillDefinition JavelinAreaRocket = new("javelin-area-rocket", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 2000),
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 3000),
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 4000),
                new(40, 30, range: 600, areaRadius: 60, areaHealthLoss: 5000)
            }, null, labelKey: "SkillJavelinAreaRocket",
            tryCommit: (actor, target, rank) => actor.TryApplyMonsterAreaHealthStatus(target.Point, rank, GameEffectCategory.Burst),
            damageClassification: ExplosiveAreaClassification);
        internal static readonly SkillDefinition JavelinHeavyAreaStatus = new("javelin-heavy-area-status", GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(60, 30, range: 900, areaRadius: 15, areaHealthLoss: 5000),
                new(70, 30, range: 900, areaRadius: 15, areaHealthLoss: 6000),
                new(80, 30, range: 900, areaRadius: 15, areaHealthLoss: 7000),
                new(90, 30, range: 900, areaRadius: 15, areaHealthLoss: 8000)
            }, null, labelKey: "SkillJavelinHeavyAreaStatus",
            tryCommit: (actor, target, rank) => actor.TryApplyMonsterAreaHealthStatus(target.Point, rank, GameEffectCategory.Burst),
            damageClassification: ExplosiveAreaClassification);

        private static readonly SkillDefinition RiotTraining = CombatPassive("riot-suppression", GrowthSkill.Q, "SkillRiotTraining");

        internal static readonly SkillDefinition Firepower = new("machine-firepower", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new[]
            {
                new SkillRankData(40, 60, duration: 10, attackBonus: .1f),
                new SkillRankData(40, 60, duration: 10, attackBonus: .2f),
                new SkillRankData(40, 60, duration: 10, attackBonus: .3f),
                new SkillRankData(40, 60, duration: 10, attackBonus: .4f)
            }, (actor, _, rank) => actor.ApplyFirepower(rank, UnityEngine.Time.timeAsDouble), labelKey: "SkillFirepower");

        internal static readonly SkillDefinition TrainingBinoculars = Binoculars(2);
        internal static SkillDefinition ReconBinoculars => SkillCatalog.Resolve(Scout, GrowthSkill.E, true);

        private static SkillDefinition Binoculars(int trainingRank) =>
            new("training-binoculars", GrowthSkill.Training, trainingRank,
                SkillDelivery.Instant, SkillTargetKind.Point, new[] { new SkillRankData(20, 20, range: 600, duration: 5, areaRadius: 100) },
                null, (actor, target, _) => actor.CanPlaceTrainingFlare(target.Point), labelKey: "SkillTrainingBinoculars",
                tryCommit: (actor, target, rank) => actor.PlaceTrainingFlare(target.Point, rank));

        internal const int ReconStealthTrainingRank = 2;

        internal static bool SupportsReconStealth(string role, bool isolatedRoster) =>
            role == Scout || (isolatedRoster && role == MatchCoreRules.InfiltrationSpecialistId);

        internal const double ReconStealthEnergyPerSecond = 1;
        internal const double ReconStealthRecoverySeconds = 1;

        internal static readonly SkillDefinition ReconStealth = new("recon-stealth", GrowthSkill.Training, ReconStealthTrainingRank,
            SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) },
            (actor, _, _) => actor.ToggleReconStealth(), (actor, _, _) => actor.StealthEnabled || actor.Energy > 0,
            labelKey: "SkillReconStealth");

        internal const string ReconRadarId = "recon-radar";
        internal static readonly SkillDefinition ReconRadar = new(ReconRadarId, GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Placement, new[]
            {
                new SkillRankData(30, 60, range: 1, duration: 120, areaRadius: 300, installationHealth: 150),
                new SkillRankData(30, 60, range: 1, duration: 130, areaRadius: 400, installationHealth: 150),
                new SkillRankData(30, 60, range: 1, duration: 150, areaRadius: 500, installationHealth: 150),
                new SkillRankData(30, 60, range: 1, duration: 180, areaRadius: 600, installationHealth: 150)
            }, null, (actor, target, _) => actor.CanPlaceReconRadar(target.Point), labelKey: "SkillReconRadar",
            tryCommit: (actor, target, rank) => actor.InstallReconRadar(target.Point, target.Yaw, rank));

        internal const string SniperVulnerabilityId = "sniper-vulnerability";
        internal const double SniperVulnerabilityDuration = 30;
        internal const float SniperVulnerabilityRange = 600;
        internal static readonly SkillDefinition SniperVulnerability = new(SniperVulnerabilityId, GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Monster, new SkillRankData[]
            {
                new(50, 60, range: SniperVulnerabilityRange, duration: SniperVulnerabilityDuration, healthVulnerability: .15),
                new(50, 60, range: SniperVulnerabilityRange, duration: SniperVulnerabilityDuration, healthVulnerability: .20),
                new(50, 60, range: SniperVulnerabilityRange, duration: SniperVulnerabilityDuration, healthVulnerability: .25),
                new(50, 60, range: SniperVulnerabilityRange, duration: SniperVulnerabilityDuration, healthVulnerability: .30)
            }, null, labelKey: "SkillSniperVulnerability",
            tryCommit: (actor, target, rank) => actor.TrySniperVulnerability(target.Monster, rank));

        internal const int SniperModeEventMP = 5;
        internal static readonly SkillDefinition SniperModeSelector = new("sniper-mode-selector", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.Self, new SkillRankData[]
            {
                new(0, 0, duration: 3, secondaryHealthFraction: .50, slowFraction: .10f),
                new(0, 0, duration: 3, secondaryHealthFraction: .50, slowFraction: .15f),
                new(0, 0, duration: 3, secondaryHealthFraction: .50, slowFraction: .20f),
                new(0, 0, duration: 3, secondaryHealthFraction: .50, slowFraction: .25f)
            }, null, labelKey: "SkillSniperModeSelector",
            tryCommit: (actor, target, _) => actor.SelectSniperSpecialMode(target.SpecialMode),
            damageClassification: new(GameDamageType.Physical, GameDamageSource.Skill));

        internal static string SniperModeLabel(SniperSpecialMode mode) => mode switch
        {
            SniperSpecialMode.Slow => "SniperModeSlow",
            SniperSpecialMode.Secondary => "SniperModeSecondary",
            SniperSpecialMode.Area => "SniperModeArea",
            _ => "SkillRadarOff"
        };

        internal const int SniperGhillieRank = 3;
        internal const double SniperGhillieRecoverySeconds = 5;
        internal const int SniperMasteryRank = 4, SniperMasteryAdditionalCharges = 1;
        internal const double SniperMasteryRechargeReduction = 10;

        internal static int AdditionalTrainingCharges(SkillDefinition skill, int trainingRank) =>
            skill == SniperFocusedStatus && trainingRank >= SniperMasteryRank ? SniperMasteryAdditionalCharges : 0;

        internal static double SniperMasteryRecharge(double seconds) => System.Math.Max(1, seconds - SniperMasteryRechargeReduction);

        internal static readonly SkillDefinition SniperFocusedStatus = new("sniper-focused-status", GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.Monster, new SkillRankData[]
            {
                new(30, 40, charges: 4, directHealthLoss: 4000),
                new(35, 40, charges: 4, directHealthLoss: 6000),
                new(40, 40, charges: 4, directHealthLoss: 7000),
                new(45, 40, charges: 4, directHealthLoss: 8000)
            }, null, labelKey: "SkillSniperFocusedStatus",
            tryCommit: (actor, target, rank) => actor.TryApplySniperFocusedStatus(target.Monster, rank), useLock: .1,
            damageClassification: new(GameDamageType.Physical, GameDamageSource.Skill, GameDamageApplication.Instant,
                GameDamageShape.Single, GameDamagePolicy.DirectHealth));

        internal static bool IsSniperVulnerabilityFraction(double fraction)
        {
            for (int level = 1; level <= GrowthInvestment.Limit; level++)
                if (SniperVulnerability.TryGetRank(level, out var rank) && rank.HealthVulnerability == fraction) return true;
            return false;
        }

        internal static readonly SkillDefinition RiotAreaStatus = new("riot-area-status", GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(30, 25, range: 400, areaRadius: 15, areaHealthLoss: 400),
                new(30, 25, range: 400, areaRadius: 15, areaHealthLoss: 550),
                new(30, 25, range: 400, areaRadius: 15, areaHealthLoss: 700),
                new(30, 25, range: 400, areaRadius: 15, areaHealthLoss: 850)
            }, null, labelKey: "SkillRiotAreaStatus",
            tryCommit: (actor, target, rank) => actor.TryApplyMonsterAreaHealthStatus(target.Point, rank),
            damageClassification: ExplosiveAreaClassification);

        internal const string RiotStunAreaId = "riot-stun-area";
        internal const float RiotStunAreaRange = 200;
        internal static readonly SkillDefinition RiotStunArea = new(RiotStunAreaId, GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(30, 45, range: RiotStunAreaRange, duration: 2, areaRadius: 50),
                new(30, 45, range: RiotStunAreaRange, duration: 3, areaRadius: 50),
                new(30, 45, range: RiotStunAreaRange, duration: 4, areaRadius: 50),
                new(30, 45, range: RiotStunAreaRange, duration: 5, areaRadius: 50)
            }, null, labelKey: "SkillRiotStunArea",
            tryCommit: (actor, target, rank) => actor.TryRiotStunArea(target.Point, rank));

        internal const string RiotBreakthroughId = "riot-breakthrough";
        internal const float RiotBreakthroughDistance = 100, RiotBreakthroughWidth = 3, RiotBreakthroughPush = 3;
        internal const double RiotBreakthroughStun = 2;
        internal static readonly SkillDefinition RiotBreakthrough = new(RiotBreakthroughId, GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(50, 60, range: RiotBreakthroughDistance, contactHealthLoss: 300),
                new(60, 60, range: RiotBreakthroughDistance, contactHealthLoss: 450),
                new(70, 60, range: RiotBreakthroughDistance, contactHealthLoss: 600),
                new(80, 60, range: RiotBreakthroughDistance, contactHealthLoss: 800)
            }, null, labelKey: "SkillRiotBreakthrough",
            tryCommit: (actor, target, rank) => actor.TryRiotBreakthrough(target.Point, rank),
            damageClassification: new(GameDamageType.Physical, GameDamageSource.Skill));

        internal const string ReconLeapId = "recon-leap";
        internal static readonly SkillDefinition ReconLeap = new(ReconLeapId, GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.Point, new[]
            {
                new SkillRankData(40, 45, range: 50),
                new SkillRankData(40, 45, range: 60),
                new SkillRankData(40, 45, range: 70),
                new SkillRankData(40, 45, range: 80)
            }, null, (actor, target, rank) => actor.CanStartReconLeap(target.Point, rank.Range), labelKey: "SkillReconLeap",
            tryCommit: (actor, target, rank) => actor.TryReconLeap(target.Point, rank.Range));

        internal const string RadioNetworkId = "radio-network";
        internal const int RadioNetworkHealth = 250;
        internal const double RadioNetworkPreparation = 1.5;
        internal static readonly SkillDefinition RadioNetwork = new(RadioNetworkId, GrowthSkill.W, 1,
            SkillDelivery.Instant, SkillTargetKind.Placement, new SkillRankData[]
            {
                new(30, 60, range: Encounter.PlacementReach, preparation: RadioNetworkPreparation, duration: 30, areaRadius: 60, cooldownReduction: .1f, installationHealth: RadioNetworkHealth),
                new(30, 60, range: Encounter.PlacementReach, preparation: RadioNetworkPreparation, duration: 40, areaRadius: 90, cooldownReduction: .1f, installationHealth: RadioNetworkHealth),
                new(30, 60, range: Encounter.PlacementReach, preparation: RadioNetworkPreparation, duration: 50, areaRadius: 120, cooldownReduction: .1f, installationHealth: RadioNetworkHealth),
                new(30, 60, range: Encounter.PlacementReach, preparation: RadioNetworkPreparation, duration: 60, areaRadius: 150, cooldownReduction: .1f, installationHealth: RadioNetworkHealth)
            }, null, (actor, target, _) => actor.CanPlaceRadioNetwork(target.Point),
            labelKey: "SkillRadioNetwork", tryCommit: (actor, target, _) => actor.PlaceRadioNetwork(target.Point));

        internal static readonly SkillDefinition EnergyRecoveryTraining = new("energy-recovery-training", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self,
            new[] { new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0) },
            null, passive: true, labelKey: "SkillEnergyRecoveryTraining");

        internal const string SupplyScanId = "field-supply-scan";
        internal static DevelopmentSupplyScanRules SupplyScanRules =>
            DevelopmentRoleCatalog.Find(DevelopmentRoleCatalog.SupplyScanRoleId).SupplyScan;
        internal static SkillDefinition SupplyScan => SupplyScanDefinition.Value;

        private static class SupplyScanDefinition
        {
            internal static readonly SkillDefinition Value = Create();

            private static SkillDefinition Create()
            {
                var rules = SupplyScanRules;
                var ranks = System.Array.ConvertAll(rules.radius, radius =>
                    new SkillRankData(rules.energy, rules.cooldown, duration: rules.duration, areaRadius: radius));
                return new SkillDefinition(SupplyScanId, GrowthSkill.E, 1, SkillDelivery.Instant, SkillTargetKind.Self,
                    ranks, null, labelKey: "SkillSupplyScan",
                    tryCommit: (actor, _, rank) => actor.StartSupplyScan(rank));
            }
        }

        internal static readonly SkillDefinition SurveyEnergyTraining = new("survey-energy-training", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self,
            new[] { new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0) },
            null, passive: true, labelKey: "SkillSurveyEnergyTraining");

        internal const string ManaPracticeId = "neutral-mana-practice";
        internal static SkillDefinition ManaPractice => ManaPracticeDefinition.Value;

        private static class ManaPracticeDefinition
        {
            private static readonly DevelopmentManaExerciseRules Rules = SurveyFacilityRules.manaExercise;
            internal static readonly SkillDefinition Value = new(ManaPracticeId, GrowthSkill.E, 1,
                SkillDelivery.Instant, SkillTargetKind.Self,
                System.Array.ConvertAll(Rules.drain, amount => new SkillRankData(Rules.energy, Rules.cooldown,
                    areaRadius: Rules.radius, manaReduction: amount)), null,
                (actor, _, data) => actor.CanUseManaReduction(data.AreaRadius), labelKey: "SkillManaPractice",
                tryCommit: (actor, _, data) => actor.UseManaReduction(data));
        }

        internal const string CreatureDisruptionId = "creature-disruption";
        internal static DevelopmentDisruptionPreview CreatureDisruptionRules => SurveyFacilityRules.disruptionPreview;
        internal static SkillDefinition CreatureDisruption => CreatureDisruptionDefinition.Value;

        private static class CreatureDisruptionDefinition
        {
            internal static readonly SkillDefinition Value = Create();

            private static SkillDefinition Create()
            {
                var rules = CreatureDisruptionRules;
                var ranks = new SkillRankData[GrowthInvestment.Limit];
                for (int i = 0; i < ranks.Length; i++)
                    ranks[i] = new SkillRankData(rules.energy, rules.cooldown, areaRadius: rules.radius,
                        duration: rules.duration[i], creatureActionSpeedBonus: rules.speedPercent[i] / 100d);
                return new SkillDefinition(CreatureDisruptionId, GrowthSkill.R, 1,
                    SkillDelivery.Instant, SkillTargetKind.Self, ranks, null,
                    (actor, _, rank) => actor.CanDisruptCreatures(rank), labelKey: "SkillCreatureDisruption",
                    tryCommit: (actor, _, rank) => actor.DisruptCreatures(rank));
            }
        }

        internal const string SurveyFacilityId = "field-survey-facility";
        internal static DevelopmentSignalRules SurveyFacilityRules =>
            DevelopmentRoleCatalog.Find(DevelopmentRoleCatalog.ElectronicWarfareRoleId).Signal;
        internal static SkillDefinition SurveyFacility => SurveyFacilityDefinition.Value;

        private static class SurveyFacilityDefinition
        {
            internal static readonly SkillDefinition Value = Create();

            private static SkillDefinition Create()
            {
                var rules = SurveyFacilityRules;
                var ranks = System.Array.ConvertAll(rules.radius, radius => new SkillRankData(rules.energy, rules.cooldown,
                    range: rules.reach, areaRadius: radius, preparation: rules.preparation, duration: rules.duration,
                    installationHealth: (int)rules.health));
                return new SkillDefinition(SurveyFacilityId, GrowthSkill.W, 1, SkillDelivery.Instant,
                    SkillTargetKind.Placement, ranks, null,
                    (actor, target, _) => actor.CanPlaceSurveyFacility(target.Point),
                    labelKey: "SkillSurveyFacility",
                    tryCommit: (actor, target, data) => actor.PlaceSurveyFacility(target.Point, target.Yaw, data));
            }
        }

        private static readonly System.Lazy<SkillDefinition> DemolitionAreaDefinition = new(() => new SkillDefinition(
            "demolition-area-training", GrowthSkill.Q, 1, SkillDelivery.Instant, SkillTargetKind.Self,
            System.Array.ConvertAll(SkillCatalog.DemolitionTraining.areaPercent,
                percent => new SkillRankData(0, 0, passiveEffectBonus: percent / 100d)), null,
            passive: true, labelKey: "SkillDemolitionAreaTraining",
            passiveEffectCategory: GameEffectCategory.Burst));
        internal static SkillDefinition DemolitionAreaTraining => DemolitionAreaDefinition.Value;

        internal const string DemolitionPlacementWId = "demolition-placement-w", DemolitionPlacementEId = "demolition-placement-e";
        internal const string CreatureLinkId = "demolition-creature-link";
        internal static readonly SkillDefinition CreatureLink = new(CreatureLinkId, GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.Monster, new SkillRankData[]
            {
                new(100, 300, areaRadius: 70, areaHealthLoss: 9000),
                new(100, 300, areaRadius: 70, areaHealthLoss: 12000),
                new(100, 300, areaRadius: 70, areaHealthLoss: 15000),
                new(100, 300, areaRadius: 70, areaHealthLoss: 17000)
            }, null, (actor, target, _) => actor.CanMarkCreature(target.Monster), labelKey: "SkillCreatureLink",
            tryCommit: (actor, target, _) => actor.TryMarkCreature(target.Monster),
            damageClassification: ExplosiveAreaClassification);

        internal const string MarkerRecoveryId = "placement-marker-recovery";
        internal const float MarkerRecoveryReach = 1;
        internal static bool HasMarkerRecovery(string role) => role is Engineer or DevelopmentDemolition.RoleId;
        internal static readonly SkillDefinition MarkerRecovery = new(MarkerRecoveryId, GrowthSkill.Training, 1,
            SkillDelivery.Instant, SkillTargetKind.Point, new[] { new SkillRankData(0, 0, range: MarkerRecoveryReach) },
            null, (actor, target, _) => actor.CanRecoverDemolitionMarker(target), labelKey: "SkillMarkerRecovery",
            tryCommit: (actor, target, _) => actor.TryRecoverDemolitionMarker(target));

        internal static bool IsDemolitionPlacement(string id) => id is DemolitionPlacementWId or DemolitionPlacementEId;
        internal static GrowthSkill DemolitionPlacementSlot(string id) =>
            id == DemolitionPlacementWId ? GrowthSkill.W : GrowthSkill.E;
        internal static readonly System.Lazy<SkillDefinition> DemolitionPlacementW =
            new(() => CreateDemolitionPlacement(DemolitionPlacementWId, "SkillDemolitionPlacementW"));
        internal static readonly System.Lazy<SkillDefinition> DemolitionPlacementE =
            new(() => CreateDemolitionPlacement(DemolitionPlacementEId, "SkillDemolitionPlacementE"));

        private static SkillDefinition CreateDemolitionPlacement(string id, string label)
        {
            bool overlap = id == DemolitionPlacementWId;
            float radius = overlap ? 20 : 25;
            int[] health = overlap ? new[] { 2000, 2500, 3000, 3500 } : new[] { 1500, 2000, 2500, 3000 };
            var ranks = System.Array.ConvertAll(health, amount => new SkillRankData(40,
                SkillCatalog.DemolitionTraining.RechargeAt(0), charges: 2, areaRadius: radius, areaHealthLoss: amount));
            return new SkillDefinition(id, DemolitionPlacementSlot(id), 1, SkillDelivery.Instant, SkillTargetKind.Placement,
                ranks, null, labelKey: label, tryCommit: (actor, target, _) =>
                    actor.TryPlaceDemolitionMarker(id, target.Point, target.Yaw), damageClassification: ExplosiveAreaClassification);
        }

        internal const string TankSupportSummonId = "tank-support-summon", TankSupportRepairId = "tank-support-repair";
        internal static DevelopmentTankSupportRules TankSupportRules =>
            DevelopmentRoleCatalog.Find(DevelopmentRoleCatalog.TankSupportRoleId).TankSupport;
        internal static SkillDefinition TankSupportProtection => TankSupportDefinitions.Protection;
        internal static SkillDefinition TankSupportSummon => TankSupportDefinitions.Summon;
        internal static SkillDefinition TankSupportRepair => TankSupportDefinitions.Repair;
        internal static SkillDefinition TankSpecialization => TankSupportDefinitions.Specialization;

        private static class TankSupportDefinitions
        {
            private static readonly DevelopmentTankSupportRules Rules = TankSupportRules;
            internal static readonly SkillDefinition Protection = new("tank-support-protection", GrowthSkill.Q, 1,
                SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) },
                null, passive: true, labelKey: "SkillTankSupportProtection");
            internal static readonly SkillDefinition Summon = new(TankSupportSummonId, GrowthSkill.W, 1,
                SkillDelivery.Instant, SkillTargetKind.Self,
                new[] { new SkillRankData(Rules.summonCost, Rules.summonCooldown, installationHealth: Rules.health) }, null,
                (actor, _, _) => actor.CanSummonTankSupport(), labelKey: "SkillTankSupportSummon",
                tryCommit: (actor, _, _) => actor.SummonTankSupport());
            internal static readonly SkillDefinition Repair = new(TankSupportRepairId, GrowthSkill.E, 1,
                SkillDelivery.Instant, SkillTargetKind.Self,
                new[] { new SkillRankData(Rules.repairCost, Rules.repairCooldown, duration: Rules.repairDuration) }, null,
                (actor, _, _) => actor.CanRepairTankSupport(), labelKey: "SkillTankSupportRepair",
                tryCommit: (actor, _, _) => actor.RepairTankSupport());
            internal static readonly SkillDefinition Specialization = new("tank-specialization", GrowthSkill.R, 1,
                SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) },
                null, passive: true, labelKey: "SkillTankSpecialization");
        }

        internal const string StaticSupportId = "static-recon-support";
        internal static DevelopmentUavSupportRules StaticSupportRules =>
            DevelopmentRoleCatalog.Find(DevelopmentRoleCatalog.SupplyScanRoleId).UavSupport;
        internal static SkillDefinition StaticSupport => StaticSupportDefinitions.Marker;
        internal static SkillDefinition StaticSupportDurationTraining => StaticSupportDefinitions.Training;
        internal static SkillDefinition StaticSupportSpecialization => StaticSupportDefinitions.Specialization;

        private static class StaticSupportDefinitions
        {
            private static readonly DevelopmentUavSupportRules Rules = StaticSupportRules;
            internal static readonly SkillDefinition Marker = new(StaticSupportId, GrowthSkill.W, 1,
                SkillDelivery.Instant, SkillTargetKind.Self, System.Array.ConvertAll(Rules.radius,
                    radius => new SkillRankData(Rules.cost, Rules.cooldown, areaRadius: radius)), null,
                labelKey: "SkillStaticSupport", tryCommit: (actor, _, rank) => actor.PlaceStaticSupport(rank));
            internal static readonly SkillDefinition Training = new("static-support-duration", GrowthSkill.Q, 1,
                SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) }, null,
                passive: true, labelKey: "SkillStaticSupportTraining");
            internal static readonly SkillDefinition Specialization = new("static-support-specialization", GrowthSkill.R, 1,
                SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) }, null,
                passive: true, labelKey: "SkillStaticSupportSpecialization");
        }

        internal const double RadioSurveyDuration = 30;
        internal static readonly SkillDefinition RadioSurvey = new("radio-map-survey", GrowthSkill.E, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                new(40, 60, duration: RadioSurveyDuration, areaRadius: 500),
                new(40, 60, duration: RadioSurveyDuration, areaRadius: 600),
                new(40, 60, duration: RadioSurveyDuration, areaRadius: 700),
                new(40, 60, duration: RadioSurveyDuration, areaRadius: 800)
            }, null, labelKey: "SkillRadioSurvey",
            tryCommit: (actor, target, rank) => actor.PlaceRadioSurvey(target.Point, rank));

        internal const string RadioAreaSequenceId = "radio-area-sequence-preview";
        private const float RadioAreaSpacing = 30;
        private const double RadioAreaInterval = .5;

        internal static bool IsIndependentAreaSequence(string id) => id is GrenadierSequenceId or RadioAreaSequenceId;

        internal static readonly SkillDefinition RadioAreaSequence = new(RadioAreaSequenceId, GrowthSkill.R, 1,
            SkillDelivery.Instant, SkillTargetKind.MapPoint, new SkillRankData[]
            {
                RadioAreaRank(60, 2000, 1),
                RadioAreaRank(70, 2500, 2),
                RadioAreaRank(80, 3000, 3),
                RadioAreaRank(90, 4000, 4)
            }, null, (actor, target, rank) => actor.TryPlanRadioAreaSequence(target.Point, rank, out _, out _),
            labelKey: "SkillRadioAreaSequence",
            tryCommit: (actor, target, rank) => actor.TryStartRadioAreaSequence(target.Point, rank),
            damageClassification: ExplosiveAreaClassification);

        private static SkillRankData RadioAreaRank(int energy, int healthLoss, int count) =>
            new(energy, 120, duration: RadioAreaInterval, tick: RadioAreaInterval, areaRadius: 50,
                areaHealthLoss: healthLoss, areaEventCount: count, areaSpacing: RadioAreaSpacing);

        internal const string LogisticsBasicSupplyId = "logistics-basic-supply", LogisticsSpecialSupplyId = "logistics-special-supply",
            LogisticsGearSupplyId = "logistics-gear-supply";
        internal const double LogisticsSupplyDelay = 5, LogisticsTrainedCooldownFactor = .85;
        internal const int LogisticsCooldownTrainingRank = 4;
        internal const float LogisticsSupplyRange = 300;

        internal static readonly SkillDefinition LogisticsBasicSupply = LogisticsSupply(LogisticsBasicSupplyId,
            GrowthSkill.W, "SkillLogisticsBasicSupply", 60);
        internal static readonly SkillDefinition LogisticsSpecialSupply = LogisticsSupply(LogisticsSpecialSupplyId,
            GrowthSkill.E, "SkillLogisticsSpecialSupply", 70);
        internal static readonly SkillDefinition LogisticsGearSupply = LogisticsSupply(LogisticsGearSupplyId,
            GrowthSkill.R, "SkillLogisticsGearSupply", 100, baseCooldown: 300);

        internal static readonly SkillDefinition LogisticsSupplyShare = new("logistics-supply-share", GrowthSkill.Training,
            SupplyShareRules.RequiredRank, SkillDelivery.Instant, SkillTargetKind.Self, new[] { new SkillRankData(0, 0) },
            null, (actor, _, _) => actor.CanToggleSupplyShare, labelKey: "SkillLogisticsShare",
            tryCommit: (actor, _, _) => actor.ToggleSupplyShare(UnityEngine.Time.timeAsDouble));

        internal static readonly SkillDefinition LogisticsLoadTraining = new("logistics-load-training", GrowthSkill.Q, 1,
            SkillDelivery.Instant, SkillTargetKind.Self,
            new[] { new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0), new SkillRankData(0, 0) },
            null, passive: true, labelKey: "SkillLogisticsLoadTraining");

        private static SkillDefinition LogisticsSupply(string id, GrowthSkill slot, string label, int energy, int baseCooldown = 180)
        {
            var ranks = new SkillRankData[GrowthInvestment.Limit];
            for (int i = 0; i < ranks.Length; i++)
                ranks[i] = new SkillRankData(energy, baseCooldown - i * 20, range: LogisticsSupplyRange,
                    preparation: LogisticsSupplyDelay, delay: LogisticsSupplyDelay);
            return new SkillDefinition(id, slot, 1, SkillDelivery.Instant, SkillTargetKind.MapPoint, ranks, null,
                (actor, target, _) => actor.CanCommitLogisticsSupply(target), labelKey: label,
                tryCommit: (actor, target, _) => actor.DeliverLogisticsSupplies(slot, target));
        }

        internal static bool IsLogisticsConsumable(string id) => id is LogisticsBasicSupplyId or LogisticsSpecialSupplyId;
        internal static bool IsLogisticsSupply(string id) => IsLogisticsConsumable(id) || id == LogisticsGearSupplyId;
        internal static bool IsSupplyDelivery(string id) => id == RadioSupplyId || IsLogisticsSupply(id);

        internal const string RadioSupplyId = "training-supply-support";
        internal static readonly SkillDefinition RadioSupply = new(RadioSupplyId, GrowthSkill.Training, 4,
            SkillDelivery.Instant, SkillTargetKind.Point, new[] { new SkillRankData(50, 120, preparation: 5) },
            null, labelKey: "SkillRadioSupply",
            tryCommit: (actor, target, _) => actor.DeliverRadioSupplies(target));

        internal static readonly SkillDefinition TrainingFlare = new("training-flare", GrowthSkill.Training, 2,
            SkillDelivery.Instant, SkillTargetKind.Point, new[] { new SkillRankData(20, 40, range: 300, duration: 20, areaRadius: 300) },
            null, (actor, target, _) => actor.CanPlaceTrainingFlare(target.Point), labelKey: "SkillTrainingFlare",
            tryCommit: (actor, target, rank) => actor.PlaceTrainingFlare(target.Point, rank));
    }
}
