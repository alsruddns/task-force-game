using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Combatant
    {
        private SupportEffectWindow plasmaWindow, bioRecoveryWindow;
        private double plasmaShield, bioRecoveryRate, bioRecoveryDuration;
        private ShieldSupportTuning plasmaTuning;
        internal BioProtectionTuning ActiveBioProtection { get; private set; }
        internal bool BioProtectionActive => ActiveBioProtection.Present;
        private double gameActionLockUntil;
        internal double GameActionLockRemaining(double now) => CheckpointNumber.Remaining(gameActionLockUntil, now);
        internal double BioAdaptationRecovery => ClassRole == MatchCoreRules.BioEnhancedOperativeId ? RolePassives.HealthRecovery : 0;
        internal bool ImmuneToGameInfection => MatchCoreRules.HasGameInfectionImmunity(
            ClassRole, ClassRank(GrowthSkill.Q), traits?.Equipped(CommonTrait.Vaccine) == true);

        internal bool TryApplyIsolatedGameActionLock(double now)
        {
            if (encounter?.IsolatedRoleRoster != true || !CanReceiveMatchEffects ||
                !CheckpointNumber.Time(now) || HasInjury(Injury.Critical) || navigation.OccupiedStation != null) return false;

            double duration = MatchCoreRules.GameActionLockDuration(ClassRole, ClassRank(GrowthSkill.Training));
            if (now + duration <= gameActionLockUntil) return false;
            gameActionLockUntil = now + duration;
            SetOrder(Order.Stop);
            navigation.CancelSprint();
            return true;
        }

        internal bool CanToggleBioProtection => CanUseIsolatedVitalSkill(MatchCoreRules.BioEnhancedOperativeId) &&
            ClassRank(GrowthSkill.E) > 0 && (BioProtectionActive || Energy > 0);

        internal void ToggleBioProtection(BioProtectionTuning tuning)
        {
            if (CanToggleBioProtection) SetBioProtection(BioProtectionActive ? default : tuning);
        }

        private void SetBioProtection(BioProtectionTuning tuning)
        {
            if (BioProtectionActive == tuning.Present) return;
            ActiveBioProtection = tuning;
            RefreshInventoryWalkSpeed();
        }

        internal bool CanUseIsolatedVitalSkill(string role) =>
            encounter?.IsolatedRoleRoster == true && ClassRole == role && CanUseSkill;

        internal bool TryPlanInfiltrationMove(Vector3 point, float range, out Vector3 destination,
            out UnityEngine.AI.NavMeshPath path)
        {
            destination = default;
            path = null;
            return CanUseIsolatedVitalSkill(MatchCoreRules.InfiltrationSpecialistId) &&
                navigation.TryPlanAuthoredFloorMove(encounter.PlacementFloors, point, range, out destination, out path);
        }

        internal bool TryStartInfiltrationMove(Vector3 point, float range) =>
            TryPlanInfiltrationMove(point, range, out var destination, out var path) &&
            navigation.TryApply(destination, path, fromQueue: true);

        internal bool CanStartBioRegeneration => CanUseIsolatedVitalSkill(MatchCoreRules.BioEnhancedOperativeId) &&
            !bioRecoveryWindow.IsActive(Time.timeAsDouble) && health < Maximum;

        internal int BioRegenerationTotal(SkillRankData rank) =>
            ClassSkills.BioRecoveryTotal(rank, ClassRank(GrowthSkill.Training) >= ClassSkills.BioRecoveryTrainingRank);

        internal (double Rate, double Remaining) ActiveBioRegenerationAt(double now) =>
            bioRecoveryWindow.IsActive(now) ? (bioRecoveryRate, bioRecoveryWindow.Remaining(now)) : default;

        internal void ApplyPlasmaProtection(SkillRankData rank, double now)
        {
            if (!CanUseIsolatedVitalSkill(MatchCoreRules.PyroSpecialistId)) return;
            plasmaTuning = new ShieldSupportTuning(rank.ShieldCapacity, rank.Duration);
            plasmaShield = plasmaTuning.capacity;
            plasmaWindow = SupportEffectWindow.Start(now, plasmaTuning.duration);
            HealthChanged?.Invoke();
        }

        internal void ApplyBioRegeneration(SkillRankData rank, double now)
        {
            if (!CanStartBioRegeneration) return;
            bioRecoveryDuration = rank.Duration;
            bioRecoveryRate = BioRegenerationTotal(rank) / bioRecoveryDuration;
            bioRecoveryWindow = SupportEffectWindow.Start(now, bioRecoveryDuration);
        }

        private double PlasmaShieldAt(double now) => plasmaWindow.IsActive(now) ? plasmaShield : 0;

        internal (double Shield, double Remaining) ActivePlasmaProtectionAt(double now) =>
            (PlasmaShieldAt(now), plasmaWindow.Remaining(now));

        private static ShieldSupportTuning SavedPlasmaTuning(SquadMemberCheckpoint saved, int rank) =>
            saved.plasmaTuning.Present ? saved.plasmaTuning :
                new ShieldSupportTuning(ClassSkills.LegacyPlasmaCapacity(rank), ClassSkills.LegacyPlasmaDuration);

        internal bool TryPlanGrenadierSequence(Vector3 anchor, SkillRankData rank, out Vector3[] centers, out int floor)
        {
            centers = null;
            floor = 0;
            return CanUseIsolatedVitalSkill(ClassSkills.GrenadierRole) && WithinStatusSkillRange(anchor, rank) &&
                encounter.TryPlanIndependentAreaSequence(transform.position, anchor, rank, out centers, out floor);
        }

        internal bool TryStartGrenadierSequence(Vector3 anchor, SkillRankData rank) =>
            TryPlanGrenadierSequence(anchor, rank, out var centers, out int floor) &&
            encounter.QueueIndependentAreaSequence(ClassSkills.GrenadierSequenceId, this, centers, floor, rank, Time.timeAsDouble);

        internal bool TryPlanRadioAreaSequence(Vector3 anchor, SkillRankData rank, out Vector3[] centers, out int floor)
        {
            centers = null;
            floor = 0;
            return CanUseIsolatedVitalSkill(ClassSkills.Radio) &&
                encounter.TryPlanIndependentAreaSequence(transform.position, anchor, rank, out centers, out floor);
        }

        internal bool TryStartRadioAreaSequence(Vector3 anchor, SkillRankData rank) =>
            TryPlanRadioAreaSequence(anchor, rank, out var centers, out int floor) &&
            encounter.QueueIndependentAreaSequence(ClassSkills.RadioAreaSequenceId, this, centers, floor, rank, Time.timeAsDouble);

        internal bool CanApplyMortarPulse(Vector3 point, SkillRankData rank) =>
            CanUseIsolatedVitalSkill(ClassSkills.MortarRole) && WithinStatusSkillRange(point, rank) && CanApplyMonsterAreaStatus(point);

        private bool HasAreaEquipmentTraining => encounter?.IsolatedRoleRoster == true &&
            ClassRank(GrowthSkill.Training) >= ClassSkills.AreaEquipmentTrainingRank;
        internal float MortarTrainingWaitSeconds => HasAreaEquipmentTraining && ClassRole == ClassSkills.MortarRole
            ? SkillCatalog.AreaRoleTraining.mortarWaitSeconds : 0;
        internal float GrenadierTrainingRadiusBonus => HasAreaEquipmentTraining && ClassRole == ClassSkills.GrenadierRole
            ? SkillCatalog.AreaRoleTraining.grenadierRadiusBonus : 0;

        internal double MortarExplosiveBonus(GameDamageClassification classification) =>
            encounter?.IsolatedRoleRoster == true && ClassRole == ClassSkills.MortarRole &&
            ClassRank(GrowthSkill.Training) >= ClassSkills.AreaSupportMasteryRank && classification.Type == GameDamageType.Explosive
                ? SkillCatalog.AreaRoleTraining.mortarExplosiveBonus : 0;

        private double ExplosiveAffinityBonus(GameDamageClassification classification) =>
            encounter?.IsolatedRoleRoster == true && classification.Type == GameDamageType.Explosive
                ? (traits?.EquippedBalanceValue(CommonTrait.ExplosiveAffinity, 0) ?? 0) / 100d : 0;

        internal double TypedSkillHpBonus(GameDamageClassification classification) =>
            ActiveLeaderAura.TypedHpEffectBonus(classification.Type) + MortarExplosiveBonus(classification) +
            ExplosiveAffinityBonus(classification);

        internal double CreatureLinkAreaHpBonus()
        {
            if (encounter?.IsolatedRoleRoster != true || ClassRole != DevelopmentDemolition.RoleId) return 0;
            double training = ClassSkills.DemolitionAreaTraining.PassiveEffectMultiplier(GameEffectCategory.Burst,
                ClassRank(GrowthSkill.Q)) - 1;
            return TypedSkillHpBonus(ClassSkills.CreatureLink.DamageClassification) + training;
        }

        internal int PlacementMarkerBaseHp(SkillRankData rank) => rank.AreaHealthLoss +
            SkillCatalog.DemolitionTraining.InstallationBonusAt(ClassRank(GrowthSkill.Training));

        internal CreatureGradeHpTuning GiantSlayerTuning()
        {
            if (encounter?.IsolatedRoleRoster != true) return default;
            const CommonTrait trait = CommonTrait.GiantSlayer;
            double fraction = (traits?.EquippedBalanceValue(trait, 0) ?? 0) / 100d;
            if (fraction <= 0) return default;
            var tuning = new CreatureGradeHpTuning
            {
                fraction = fraction, firstGrade = (int)ApprovedCommonTraits.Value(trait, 1),
                secondGrade = (int)ApprovedCommonTraits.Value(trait, 2)
            };
            return tuning.Valid ? tuning : default;
        }

        internal bool TryApplyMortarPulse(Vector3 point, SkillRankData rank)
        {
            if (!CanApplyMortarPulse(point, rank) || !encounter.PlacementFloors.TryResolveAreaFloor(point, out int floor))
                return false;
            var classification = ClassSkills.MortarAreaStatus;
            ApplyMonsterAreaHealthStatus(point, floor, rank.AreaRadius, rank.AreaHealthLoss, classification,
                resultEffectId: ClassSkills.MortarPulseId, gradeBonus: GiantSlayerTuning(), typedBonus: TypedSkillHpBonus(classification));
            return true;
        }

        private TimedStatFraction mortarRecovery;
        private SupportEffectWindow mortarRecoveryWindow;
        private double mortarRecoveryObservedAt;

        internal TimedStatFraction MortarRecoveryAt(double now) =>
            CanReceiveMatchEffects ? mortarRecovery.Capture(mortarRecoveryWindow, now) : default;

        internal bool TryApplyMortarRecovery(SkillRankData rank)
        {
            if (!CanUseIsolatedVitalSkill(ClassSkills.MortarRole)) return false;
            var effect = new TimedStatFraction { duration = rank.Duration, remaining = rank.Duration, fraction = rank.CooldownProgressBonus };
            if (!effect.Valid) return false;
            double now = Time.timeAsDouble;
            mortarRecovery = effect;
            mortarRecoveryWindow = SupportEffectWindow.Start(now, effect.duration);
            mortarRecoveryObservedAt = now;
            return true;
        }

        internal double TakeMortarRecoveryProgress(double now)
        {
            if (!mortarRecovery.Present || now <= mortarRecoveryObservedAt) return 0;
            double extra = mortarRecoveryWindow.RecoveryDuring(mortarRecoveryObservedAt, now,
                mortarRecovery.duration, mortarRecovery.fraction);
            mortarRecoveryObservedAt = now;
            return extra;
        }

        private TimedStatFraction grenadierAcceleration;
        private SupportEffectWindow grenadierAccelerationWindow;

        internal TimedStatFraction GrenadierAccelerationAt(double now) =>
            CanReceiveMatchEffects ? grenadierAcceleration.Capture(grenadierAccelerationWindow, now) : default;

        internal bool TryApplyGrenadierAcceleration(SkillRankData rank)
        {
            if (!CanUseIsolatedVitalSkill(ClassSkills.GrenadierRole)) return false;
            var effect = new TimedStatFraction { duration = rank.Duration, remaining = rank.Duration, fraction = rank.ActionSpeedBonus };
            if (!effect.Valid) return false;
            grenadierAcceleration = effect;
            grenadierAccelerationWindow = SupportEffectWindow.Start(Time.timeAsDouble, effect.duration);
            return true;
        }

        private void ClearIsolatedVitalEffects()
        {
            ActiveBioProtection = default;
            resonanceRequested = marksmanRearEffectRequested = false;
            grenadierAcceleration = mortarRecovery = default;
            grenadierAccelerationWindow = mortarRecoveryWindow = default;
            supplyShare = default;
            marksmanFocus = marksmanAura = default;
            marksmanFocusWindow = marksmanAuraWindow = default;
            gameActionLockUntil = closeContactReadyAt = 0;
            plasmaShield = bioRecoveryRate = bioRecoveryDuration = 0;
            plasmaTuning = default;
            plasmaWindow = bioRecoveryWindow = default;
        }

        internal static bool ValidIsolatedVitalEffects(SquadMemberCheckpoint saved, UnitProgression progress,
            bool isolatedFixture)
        {
            if (!ValidMarksmanBonuses(saved, progress, isolatedFixture)) return false;
            if (saved.marksmanRearEffect && (!isolatedFixture || saved.life != SquadLife.Active ||
                saved.role != DevelopmentRoleCatalog.MarksmanRoleId || progress.SkillRank(GrowthSkill.W) <= 0 ||
                saved.energy <= 0)) return false;
            if (!CheckpointNumber.Time(saved.closeContactRemaining) || (saved.closeContactRemaining > 0 &&
                (!isolatedFixture || saved.life != SquadLife.Active ||
                 !HasCloseContactTraining(saved.role, progress.SkillRank(GrowthSkill.Training)) ||
                 saved.closeContactRemaining > SkillCatalog.CloseContact.Cooldown + .000001))) return false;
            if (saved.mortarRecovery.Present && (!isolatedFixture || saved.life != SquadLife.Active ||
                saved.role != ClassSkills.MortarRole || progress.SkillRank(GrowthSkill.E) == 0 || !saved.mortarRecovery.Valid)) return false;
            if (saved.resonance && (!isolatedFixture || saved.life != SquadLife.Active ||
                saved.role != MatchCoreRules.EnergySpecialistId || progress.SkillRank(GrowthSkill.W) == 0 || saved.energy <= 0)) return false;
            if (saved.grenadierAcceleration.Present && (!isolatedFixture || saved.life != SquadLife.Active ||
                saved.role != ClassSkills.GrenadierRole || progress.SkillRank(GrowthSkill.E) < 1 ||
                !saved.grenadierAcceleration.Valid)) return false;
            if (!CheckpointNumber.Time(saved.plasmaShield) || !CheckpointNumber.Time(saved.plasmaRemaining) ||
                !CheckpointNumber.Time(saved.bioRecoveryRate) || !CheckpointNumber.Time(saved.bioRecoveryRemaining)) return false;
            if (!CheckpointNumber.Time(saved.gameActionLockRemaining) ||
                (saved.gameActionLockRemaining > 0 && (!isolatedFixture || saved.life != SquadLife.Active ||
                    saved.gameActionLockRemaining > DevelopmentSupportState.TrainingActionLockSeconds + .000001 ||
                    saved.order != Order.Stop || saved.hasDestination || saved.sprint || saved.DeferredOrders.Length != 0)))
                return false;
            if (!saved.bioProtection && saved.bioProtectionTuning.Present) return false;
            if (saved.bioProtection && (!isolatedFixture || saved.life != SquadLife.Active ||
                saved.role != MatchCoreRules.BioEnhancedOperativeId || saved.energy <= 0 || progress.SkillRank(GrowthSkill.E) < 1 ||
                (saved.bioProtectionTuning.Present && !saved.bioProtectionTuning.Valid))) return false;
            if (saved.plasmaRemaining > 0 || saved.plasmaShield > 0 || saved.plasmaTuning.Present)
            {
                int learned = progress.SkillRank(GrowthSkill.W);
                if (!isolatedFixture || saved.life != SquadLife.Active || saved.role != MatchCoreRules.PyroSpecialistId ||
                    learned < 1 || !SavedPlasmaTuning(saved, learned).ValidFor(saved.plasmaRemaining, saved.plasmaShield))
                    return false;
            }
            if (saved.bioRecoveryRemaining == 0) return saved.bioRecoveryRate == 0 && saved.bioRecoveryDuration == 0;
            if (!isolatedFixture || saved.life != SquadLife.Active || saved.role != MatchCoreRules.BioEnhancedOperativeId ||
                progress.SkillRank(GrowthSkill.W) < 1) return false;
            if (saved.bioRecoveryDuration != 0)
                return new RecoveryTuning(saved.bioRecoveryDuration, saved.bioRecoveryRate).ValidFor(saved.bioRecoveryRemaining);
            if (saved.bioRecoveryRemaining > ClassSkills.LegacyBioRecoveryDuration) return false;
            for (int level = 1; level <= progress.SkillRank(GrowthSkill.W); level++)
                if (saved.bioRecoveryRate == ClassSkills.LegacyBioRecoveryRate(level, false) ||
                    (progress.SkillRank(GrowthSkill.Training) >= 3 &&
                        saved.bioRecoveryRate == ClassSkills.LegacyBioRecoveryRate(level, true))) return true;
            return false;
        }

        private SupportEffectWindow stimulantWindow;
        private SkillRankData stimulant;
        private bool itemRadarEnabled, stealthRequested, machineSecondaryHealthEnabled;
        private SupportEffectWindow ghillieRecovery;

        private bool HasGhillieTraining => ClassRole == ClassSkills.Sniper &&
            ClassRank(GrowthSkill.Training) >= ClassSkills.SniperGhillieRank;

        internal bool GhillieSuitActive(double now) => CanReceiveMatchEffects && HasGhillieTraining &&
            IsProne && !ghillieRecovery.IsActive(now);

        internal double GhillieRecoveryRemaining(double now) => CanReceiveMatchEffects && HasGhillieTraining
            ? ghillieRecovery.Remaining(now) : 0;

        private void RecordGhillieDamage(double now)
        {
            if (HasGhillieTraining)
                ghillieRecovery = SupportEffectWindow.Start(now, ClassSkills.SniperGhillieRecoverySeconds);
        }
        private MedicRecoveryEffect[] medicRecovery;

        internal RecoveryTuning MedicRecoveryTuning(SkillRankData rank) =>
            ClassSkills.MedicRecoveryTuning(ClassRole, ClassRank(GrowthSkill.Training), rank);

        internal bool CanGrantMedicRecovery(Combatant recipient, SkillRankData rank, double now) =>
            recipient != null && recipient.CanReceiveMedicRecovery(ClassRank(GrowthSkill.W) - 1, MedicRecoveryTuning(rank), now);

        private bool CanReceiveMedicRecovery(int index, RecoveryTuning tuning, double now) =>
            EligibleForSupport && (uint)index < GrowthInvestment.Limit &&
            MedicRecoveryEffect.Valid(tuning, tuning.duration) &&
            (CanTreat(InjuryTreatment.InfectionCure) || (medicRecovery?[index].CanRefresh(tuning, now) ?? true));

        internal bool ApplyMedicRecovery(Combatant recipient, SkillRankData rank, double now) =>
            ApplyMedicRecovery(recipient, ClassRank(GrowthSkill.W), rank, now);

        internal bool ApplyMedicRecovery(Combatant recipient, int learnedRank, SkillRankData rank, double now)
        {
            int index = learnedRank - 1;
            var tuning = MedicRecoveryTuning(rank);
            if (!EligibleForSupport || !CanUseSkill || recipient == null || !recipient.CanReceiveMedicRecovery(index, tuning, now))
                return false;
            recipient.TreatInjuries(InjuryTreatment.InfectionCure, this);
            recipient.medicRecovery ??= new MedicRecoveryEffect[GrowthInvestment.Limit];
            MedicRecoveryEffect.Refresh(recipient.medicRecovery, index, tuning, now, squadMember?.UnitId);
            return true;
        }

        internal (double Rate, double Remaining) MedicRecoveryAt(double now) =>
            EligibleForSupport ? MedicRecoveryEffect.StrongestAt(medicRecovery, now) : default;
        private double RecoverFromMedic(double start, double end)
        {
            if (!EligibleForSupport || medicRecovery == null) return 0;
            double before = health;
            int maximum = Maximum;
            while (start < end && health < maximum)
            {
                var effect = MedicRecoveryEffect.ReadInterval(medicRecovery, start, end, out double next);
                double amount = Math.Min(maximum - health, effect.Rate * (next - start));
                if (amount > 0)
                {
                    health += amount;
                    encounter.PublishHealthEffectResult(effect.SourceUnitId, squadMember.UnitId,
                        ClassSkills.InfectionTreatmentId, GameDamageClassification.SustainedSkillRecovery, amount);
                }
                start = next;
            }
            return health - before;
        }

        private double lastReconAttack = double.NegativeInfinity;

        internal bool StealthEnabled => stealthRequested && EligibleForSupport && CanUseSkill && Energy > 0;
        internal bool IsConcealed(double now) => GhillieSuitActive(now) ||
            (StealthEnabled && now >= lastReconAttack + ClassSkills.ReconStealthRecoverySeconds);
        internal bool IsStealthDetected(double now) => IsConcealed(now) && encounter.EnemiesDetect(transform.position);
        internal float StealthDetectionRadius { get; private set; }

        internal void ToggleReconStealth()
        {
            if (stealthRequested) stealthRequested = false;
            else if (EligibleForSupport && CanUseSkill && Energy > 0 &&
                ClassSkills.SupportsReconStealth(ClassRole, encounter?.IsolatedRoleRoster == true) &&
                ClassRank(GrowthSkill.Training) >= ClassSkills.ReconStealthTrainingRank)
                stealthRequested = true;
        }

        private void ClearReconStealth()
        {
            stealthRequested = false;
            lastReconAttack = double.NegativeInfinity;
        }

        internal bool CanPlaceReconRadar(Vector3 point) => encounter.CanPlaceReconRadar(this, point);

        internal bool InstallReconRadar(Vector3 point, float yaw, SkillRankData rank) =>
            encounter.PlaceReconRadar(this, point, yaw, rank);

        internal bool CanStartReconLeap(Vector3 point, float range) => CanSprintOrJump &&
            (point - transform.position).sqrMagnitude <= range * range;

        internal bool CanLandReconLeap(Vector3 point, float range) =>
            encounter.TryResolveReconLeapLanding(squadMember, point, range, out _, out _);

        private double healthVulnerability, healthVulnerabilityUntil;

        internal bool IsValidMonsterStatusTarget(Combatant target) => target != null && target.encounter == encounter &&
            target.Enemy && target.Monster != null && target.CanReceiveMatchEffects;

        internal bool TrySniperVulnerability(Combatant target, SkillRankData rank)
        {
            if (ClassRole != ClassSkills.Sniper || !CanUseSkill || !IsValidMonsterStatusTarget(target) ||
                !WithinStatusSkillRange(target.transform.position, rank) || !encounter.IsSpotted(target)) return false;

            double now = Time.timeAsDouble;
            if (rank.HealthVulnerability > target.healthVulnerability || now >= target.healthVulnerabilityUntil)
                target.healthVulnerability = rank.HealthVulnerability;
            target.healthVulnerabilityUntil = now + rank.Duration;
            return true;
        }

        internal SniperSpecialMode SniperMode { get; private set; }

        internal bool SelectSniperSpecialMode(SniperSpecialMode mode)
        {
            if (ClassRole != ClassSkills.Sniper || !CanUseSkill || ClassRank(GrowthSkill.E) == 0 ||
                !Enum.IsDefined(typeof(SniperSpecialMode), mode)) return false;
            SniperMode = mode;
            return true;
        }

        internal bool TryApplySniperModeResult(Combatant target, double resolvedHealthLoss, int reservedEnergy = 0)
        {
            if (SniperMode != SniperSpecialMode.Slow || !CanUseSkill || !double.IsFinite(resolvedHealthLoss) ||
                resolvedHealthLoss <= 0 || !IsValidMonsterStatusTarget(target) ||
                reservedEnergy < 0 || Energy - reservedEnergy < ClassSkills.SniperModeEventMP ||
                !ClassSkills.SniperModeSelector.TryRank(progression, out var rank) ||
                !target.TryApplyMoveSlow(rank.SlowFraction, Time.timeAsDouble, rank.Duration)) return false;

            return TrySpendEnergy(ClassSkills.SniperModeEventMP);
        }

        internal bool TryApplySniperFocusedStatus(Combatant target, SkillRankData rank)
        {
            if (ClassRole != ClassSkills.Sniper || !CanUseSkill || !CanSelectMonsterWithinGameRange(target))
                return false;

            double health = target.Health;
            target.ReceiveDirectHealthDamage(rank.DirectHealthLoss, origin: MatchDamageOrigin.Status);
            TryApplySniperModeResult(target, health - target.Health, SkillEnergyCost(rank.Energy, Time.timeAsDouble));
            return true;
        }

        internal bool CanApplyRifleFocus(Combatant target, SkillRankData rank) =>
            ClassRole == ClassSkills.Rifleman && CanUseSkill && GameMagazineCapacity > 0 &&
            squadMember?.Inventory.CanConsumeReserve(rank.VirtualInventoryUnits) == true &&
            CanSelectMonsterWithinGameRange(target);

        internal bool TryApplyRifleFocus(Combatant target, SkillRankData rank)
        {
            if (!CanApplyRifleFocus(target, rank)) return false;

            var attack = BasicAttackStat;
            double amount = (attack.Minimum + (attack.Maximum - attack.Minimum) * UnityEngine.Random.value) *
                GameMagazineCapacity * rank.VirtualInventoryUnits;
            if (!double.IsFinite(amount) || amount <= 0 ||
                !squadMember.Inventory.TryConsumeReserve(rank.VirtualInventoryUnits)) return false;

            target.ReceiveDirectHealthDamage(amount, origin: MatchDamageOrigin.Status,
                classification: ClassSkills.RifleFocus.DamageClassification);
            return true;
        }

        internal bool CanSelectMonsterWithinGameRange(Combatant target)
        {
            if (!IsValidMonsterStatusTarget(target)) return false;

            Vector3 point = target.transform.position;
            float range = AttackRange;
            return (point - transform.position).sqrMagnitude <= range * range &&
                encounter.SameSupportFloor(transform.position, point) && encounter.IsSpotted(target);
        }

        private bool WithinStatusSkillRange(Vector3 point, SkillRankData rank) =>
            (point - transform.position).sqrMagnitude <= rank.Range * rank.Range;

        private double ApplyHealthVulnerability(double healthLoss, double now) =>
            now < healthVulnerabilityUntil ? Math.Min(health, healthLoss * (1 + healthVulnerability)) : healthLoss;

        internal bool CanApplyMonsterAreaStatus(Vector3 center) =>
            encounter.PlacementFloors?.TryResolveAreaFloor(center, out _) == true;

        internal double AreaHealthStatusAmount(SkillRankData rank, GameEffectCategory category)
        {
            if (category == GameEffectCategory.Unclassified) return rank.AreaHealthLoss;

            var passive = ClassSkills.Resolve(ClassRole, GrowthSkill.Q);
            double multiplier = passive?.Implemented == true
                ? passive.PassiveEffectMultiplier(category, ClassRank(GrowthSkill.Q))
                : 1;
            return rank.AreaHealthLoss * multiplier;
        }

        internal bool CanApplyInfiltrationPhase(Vector3 point, SkillRankData rank) =>
            CanUseIsolatedVitalSkill(MatchCoreRules.InfiltrationSpecialistId) &&
            WithinStatusSkillRange(point, rank) && CanApplyMonsterAreaStatus(point);

        internal bool TryApplyInfiltrationPhase(Vector3 point, SkillRankData rank) =>
            CanUseIsolatedVitalSkill(MatchCoreRules.InfiltrationSpecialistId) &&
            TryApplyMonsterAreaHealthStatus(point, rank, actionLockSeconds: rank.Duration,
                classification: ClassSkills.EnergyAreaStatus, resultEffectId: ClassSkills.InfiltrationPhaseId);

        internal bool CanApplyMutationFrenzy(SkillRankData rank) =>
            CanUseIsolatedVitalSkill(MatchCoreRules.BioEnhancedOperativeId) && MutationFrenzyCandidates(rank).Any();

        internal bool TryApplyMutationFrenzy(SkillRankData rank)
        {
            if (!CanUseIsolatedVitalSkill(MatchCoreRules.BioEnhancedOperativeId)) return false;

            // OrderByDescending keeps the existing encounter order for creatures of the same grade.
            var ids = new System.Collections.Generic.HashSet<Guid>();
            var recipients = MutationFrenzyCandidates(rank).OrderByDescending(creature => creature.MonsterGrade)
                .Where(creature => ids.Add(creature.WorldEntityId)).Take(rank.AreaEventCount).ToArray();
            if (recipients.Length == 0) return false;

            Guid activationId = Guid.NewGuid();
            var classification = ClassSkills.MutationFrenzyStatus;
            var gradeBonus = GiantSlayerTuning();
            int remaining = rank.AreaEventCount;
            while (remaining > 0)
            {
                int beforePass = remaining;
                foreach (var creature in recipients)
                {
                    if (!IsValidMonsterStatusTarget(creature)) continue;
                    encounter.ApplyCreatureSkillHealthResult(creature, squadMember.UnitId, ClassSkills.MutationFrenzyId,
                        classification, rank.AreaHealthLoss, 0, gradeBonus.AtGrade(creature.MonsterGrade), activationId);
                    if (--remaining == 0) return true;
                }
                if (remaining == beforePass) break;
            }
            return remaining < rank.AreaEventCount;
        }


        private System.Collections.Generic.IEnumerable<Combatant> MutationFrenzyCandidates(SkillRankData rank) =>
            ValidGroundAreaRecipients(transform.position, rank.AreaRadius);

        private System.Collections.Generic.IEnumerable<Combatant> ValidGroundAreaRecipients(Vector3 origin, float radius)
        {
            var center = MapRoute.Flat(origin);
            float radiusSquared = radius * radius;
            foreach (var creature in encounter.Actors)
            {
                if (!IsValidMonsterStatusTarget(creature) || creature.WorldEntityId == Guid.Empty ||
                    creature.MonsterGrade is < 1 or > 4) continue;
                Vector3 point = creature.transform.position;
                if ((MapRoute.Flat(point) - center).sqrMagnitude <= radiusSquared && encounter.SameSupportFloor(origin, point))
                    yield return creature;
            }
        }

        internal int PyroTrainingActionSpeedPoints =>
            encounter?.IsolatedRoleRoster == true && ClassRole == MatchCoreRules.PyroSpecialistId
                ? ClassSkills.PyroAdaptationPoints(ClassRank(GrowthSkill.Training)) : 0;

        internal void ConsumePyroBurnResult(HealthEffectResult result, Vector3 point)
        {
            if (!result.IsPrimaryBasicHealthLoss || result.SourceEntityId != squadMember?.UnitId ||
                !CanUseIsolatedVitalSkill(MatchCoreRules.PyroSpecialistId) ||
                !ClassSkills.PyroBurnTraining.TryRank(progression, out var burn)) return;

            double now = Time.timeAsDouble;
            double typedBonus = TypedSkillHpBonus(Encounter.PyroFireStatus);
            var grades = GiantSlayerTuning();
            foreach (var target in ValidGroundAreaRecipients(point, burn.AreaRadius))
                encounter.ApplyPyroBurn(target, squadMember, burn, typedBonus, now, grades.AtGrade(target.MonsterGrade),
                    stacksToAdd: 1);
        }

        internal bool CanApplyPyroRelease(SkillRankData rank) =>
            CanUseIsolatedVitalSkill(MatchCoreRules.PyroSpecialistId) &&
            ClassSkills.PyroBurnTraining.TryRank(progression, out _) &&
            PyroReleaseArea(rank) is { } includes && PyroReleaseRecipients(includes).Any();

        internal bool TryApplyPyroRelease(SkillRankData rank)
        {
            if (!CanUseIsolatedVitalSkill(MatchCoreRules.PyroSpecialistId) ||
                !ClassSkills.PyroBurnTraining.TryRank(progression, out var burnRank) ||
                PyroReleaseArea(rank) is not { } includes) return false;
            var recipients = PyroReleaseRecipients(includes).ToArray();
            if (recipients.Length == 0) return false;

            encounter.ApplyFantasyGroundSupplyArea(rank.AreaHealthLoss, includes);
            double now = Time.timeAsDouble;
            double bonus = TypedSkillHpBonus(Encounter.PyroFireStatus);
            var grades = GiantSlayerTuning();
            Guid activationId = Guid.NewGuid();
            foreach (var creature in recipients)
            {
                double gradeBonus = grades.AtGrade(creature.MonsterGrade);
                encounter.ApplyCreatureSkillHealthResult(creature, squadMember.UnitId, ClassSkills.PyroReleaseId,
                    Encounter.PyroFireStatus, rank.AreaHealthLoss, bonus, gradeBonus, activationId);
                if (creature.Alive)
                    encounter.ApplyPyroBurn(creature, squadMember, burnRank, bonus, now, gradeBonus);
            }
            return true;
        }

        private Func<Vector3, bool> PyroReleaseArea(SkillRankData rank)
        {
            Vector3 origin = transform.position;
            Vector2 flatOrigin = MapRoute.Flat(origin);
            Vector2 direction = MapRoute.Flat(transform.forward).normalized;
            if (direction == Vector2.zero || encounter.PlacementFloors == null) return null;
            float minimumDot = Mathf.Cos(rank.AreaAngle * .5f * Mathf.Deg2Rad);
            float radiusSquared = rank.Range * rank.Range;

            return point =>
            {
                var offset = MapRoute.Flat(point) - flatOrigin;
                return offset.sqrMagnitude <= radiusSquared &&
                    Vector2.Dot(direction, offset) >= minimumDot * offset.magnitude &&
                    encounter.SameSupportFloor(origin, point);
            };
        }

        private System.Collections.Generic.IEnumerable<Combatant> PyroReleaseRecipients(Func<Vector3, bool> includes) =>
            encounter.Actors.Where(creature => IsValidMonsterStatusTarget(creature) && includes(creature.transform.position));

        internal bool CanApplyOvercharge(Vector3 point, SkillRankData rank) =>
            TryGetOverchargeArea(point, rank, out _, out _, out _);

        private bool TryGetOverchargeArea(Vector3 point, SkillRankData rank, out int floor,
            out Vector3 end, out Vector3 side)
        {
            floor = 0;
            end = side = default;
            Vector3 origin = transform.position;
            var floors = encounter.PlacementFloors;
            return CanUseIsolatedVitalSkill(MatchCoreRules.EnergySpecialistId) && floors != null &&
                WithinStatusSkillRange(point, rank) && floors.TryResolveAreaFloor(point, out floor) &&
                floors.FloorAt(origin) == floor &&
                MapRoute.TryAreaCorridor(origin, point, rank.Range, rank.AreaWidth, out end, out side);
        }

        internal bool TryApplyOvercharge(Vector3 point, SkillRankData rank)
        {
            if (!TryGetOverchargeArea(point, rank, out int floor, out var end, out var side)) return false;

            var origin = MapRoute.Flat(transform.position);
            var segment = MapRoute.Flat(end) - origin;
            float lengthSquared = segment.sqrMagnitude;
            float halfWidthSquared = side.sqrMagnitude;
            var floors = encounter.PlacementFloors;
            var classification = ClassSkills.EnergyAreaStatus;
            var grades = GiantSlayerTuning();
            encounter.ApplyFantasyGroundSupplyArea(rank.AreaHealthLoss, Includes);
            Guid activationId = Guid.NewGuid();
            foreach (var creature in encounter.Actors.ToArray())
            {
                if (!IsValidMonsterStatusTarget(creature) || !Includes(creature.transform.position)) continue;
                encounter.ApplyCreatureSkillHealthResult(creature, squadMember.UnitId, ClassSkills.OverchargeId,
                    classification, rank.AreaHealthLoss, 0, grades.AtGrade(creature.MonsterGrade), activationId);
            }
            return true;

            bool Includes(Vector3 position)
            {
                var offset = MapRoute.Flat(position) - origin;
                float along = Vector2.Dot(offset, segment) / lengthSquared;
                return along >= 0 && along <= 1 && (offset - along * segment).sqrMagnitude <= halfWidthSquared &&
                    floors.FloorAt(position) == floor;
            }
        }

        internal bool CanStartTimedCreatureArea(string skillId, Vector3 point, SkillRankData rank) =>
            TryGetTimedCreatureAreaFloor(skillId, point, rank, out int floor) &&
            (skillId == ClassSkills.GrenadierSlowAreaId ||
                encounter.CanPlaceTimedCreatureArea(this, point, floor, rank.AreaRadius, Time.timeAsDouble));

        internal bool TryStartTimedCreatureArea(string skillId, Vector3 point, SkillRankData rank) =>
            TryGetTimedCreatureAreaFloor(skillId, point, rank, out int floor) &&
            encounter.PlaceTimedCreatureArea(skillId, this, point, floor, rank, Time.timeAsDouble);

        private bool TryGetTimedCreatureAreaFloor(string skillId, Vector3 point, SkillRankData rank, out int floor)
        {
            floor = 0;
            var role = ClassSkills.TimedCreatureAreaRole(skillId);
            return role != null && CanUseIsolatedVitalSkill(role) &&
                WithinStatusSkillRange(point, rank) && encounter.PlacementFloors?.TryResolveAreaFloor(point, out floor) == true;
        }

        internal bool TryApplyMonsterAreaHealthStatus(Vector3 center, SkillRankData rank,
            GameEffectCategory category = GameEffectCategory.Unclassified, MonsterHabitat? habitat = null,
            double actionLockSeconds = 0, GameDamageClassification classification = default, string resultEffectId = null)
        {
            var floors = encounter.PlacementFloors;
            if (floors == null || (rank.Range > 0 && !WithinStatusSkillRange(center, rank)) ||
                !floors.TryResolveAreaFloor(center, out int floor)) return false;

            var activeSkill = squadMember?.SkillOrders?.CurrentSkill;
            ApplyMonsterAreaHealthStatus(center, floor, rank.AreaRadius, AreaHealthStatusAmount(rank, category),
                classification, habitat, actionLockSeconds, resultEffectId: resultEffectId,
                gradeBonus: ClassSkills.UsesGiantSlayer(resultEffectId) ? GiantSlayerTuning() : default,
                readout: activeSkill == null ? null : (activeSkill.Id, activeSkill.DamageClassification));
            return true;
        }

        internal void ApplyMonsterAreaHealthStatus(Vector3 center, int floor, float radius, double amount,
            GameDamageClassification classification, MonsterHabitat? habitat = null, double actionLockSeconds = 0,
            Func<Vector3, bool> blocked = null, string resultEffectId = null,
            CreatureGradeHpTuning gradeBonus = default, double typedBonus = 0, bool periodic = false,
            (string EffectId, GameDamageClassification Classification)? readout = null)
        {
            var floors = encounter.PlacementFloors;
            var point = MapRoute.Flat(center);
            float radiusSquared = radius * radius;
            if (resultEffectId is ClassSkills.InfiltrationPhaseId or ClassSkills.InfiltrationFieldId or ClassSkills.PlasmaStormId)
                encounter.ApplyFantasyGroundSupplyArea(point, floor, radiusSquared, amount, blocked);
            if (periodic || readout?.Classification.Source != GameDamageSource.Skill ||
                readout?.Classification.Application == GameDamageApplication.Sustained) readout = null;
            Guid? activationId = !periodic && (resultEffectId != null || readout.HasValue) ? Guid.NewGuid() : null;
            // A status tick can remove a creature from the encounter.
            foreach (var creature in encounter.Actors.ToArray())
            {
                if (!IsValidMonsterStatusTarget(creature)) continue;
                // Category-specific areas use the creature's map anchor for layer checks.
                var position = habitat.HasValue && creature.UsesDirectCreatureMovement
                    ? creature.GetComponent<CreatureNavigation>().Snapshot.anchor : creature.transform.position;
                if (!IncludesMonsterAreaStatus(creature.Monster, habitat, (MapRoute.Flat(position) - point).sqrMagnitude,
                        radiusSquared) || floors.FloorAt(position) != floor || blocked?.Invoke(position) == true) continue;
                if (resultEffectId != null)
                    encounter.ApplyCreatureSkillHealthResult(creature, squadMember.UnitId, resultEffectId,
                        classification, amount, typedBonus, gradeBonus.AtGrade(creature.MonsterGrade), activationId, periodic);
                else
                {
                    double before = creature.CurrentHealth;
                    creature.ReceiveDirectHealthDamage(amount, origin: MatchDamageOrigin.Status, classification: classification);
                    if (readout is { } source)
                        encounter.ReportCreatureSkillHealthChange(creature, squadMember.UnitId, source.EffectId,
                            source.Classification, before, amount, activationId);
                }
                if (actionLockSeconds > 0 && creature.Alive)
                    creature.ApplyGameStun(Time.timeAsDouble, actionLockSeconds);
            }
            if (amount > 0) encounter.PublishAreaHealthOutcome(center, radius, floor, classification.Type);
        }

        internal static bool IncludesMonsterAreaStatus(MonsterDefinition monster, MonsterHabitat? habitat,
            float distanceSquared, float radiusSquared) =>
            monster != null && (!habitat.HasValue || monster.Habitat == habitat.Value) &&
            distanceSquared <= radiusSquared;

        internal bool TryRiotStunArea(Vector3 center, SkillRankData rank)
        {
            var floors = encounter.PlacementFloors;
            if (ClassRole != ClassSkills.Riot || !CanUseSkill || floors == null ||
                !WithinStatusSkillRange(center, rank) || !floors.TryResolveAreaFloor(center, out int floor)) return false;

            ApplyMonsterAreaStun(center, floor, rank.AreaRadius, rank.Duration, Time.timeAsDouble);
            return true;
        }

        private void ApplyMonsterAreaStun(Vector3 center, int floor, float radius, double duration, double now)
        {
            var floors = encounter.PlacementFloors;
            var point = MapRoute.Flat(center);
            float radiusSquared = radius * radius;
            foreach (var creature in encounter.Actors)
            {
                if (creature == null || !creature.Enemy || creature.Monster == null || !creature.CanReceiveMatchEffects)
                    continue;

                var position = creature.transform.position;
                if ((MapRoute.Flat(position) - point).sqrMagnitude <= radiusSquared && floors.FloorAt(position) == floor)
                    creature.ApplyGameStun(now, duration);
            }
        }

        internal bool TryRiotBreakthrough(Vector3 directionPoint, SkillRankData rank)
        {
            var floorRules = encounter.PlacementFloors;
            var origin = transform.position;
            if (!CanSprintOrJump || floorRules == null ||
                !floorRules.TryRiotBreakthrough(navigation, directionPoint, rank.Range)) return false;

            var start = MapRoute.Flat(origin);
            var segment = MapRoute.Flat(transform.position) - start;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared == 0) return true;

            int floor = floorRules.FloorAt(origin);
            double now = Time.timeAsDouble;
            float halfWidth = ClassSkills.RiotBreakthroughWidth * .5f;
            var right = new Vector2(segment.y, -segment.x).normalized;
            var contacted = new System.Collections.Generic.HashSet<Guid>();
            foreach (var creature in encounter.Actors.ToArray())
            {
                if (creature == null || !creature.Enemy || creature.Monster == null || !creature.CanReceiveMatchEffects)
                    continue;

                var point = creature.transform.position;
                var offset = MapRoute.Flat(point) - start;
                float along = Vector2.Dot(offset, segment) / lengthSquared;
                if (along < 0 || along > 1 || (offset - along * segment).sqrMagnitude > halfWidth * halfWidth ||
                    floorRules.FloorAt(point) != floor || !contacted.Add(creature.WorldEntityId)) continue;

                creature.ApplyDamage(CombatDamage.Route(DamageKind.DirectHealth, rank.ContactHealthLoss,
                    creature.Shield, creature.health), source: squadMember, origin: MatchDamageOrigin.Actor);
                if (!creature.Alive) continue;
                creature.ApplyGameStun(now, ClassSkills.RiotBreakthroughStun);
                // An exact centerline contact consistently goes to the caster's right.
                floorRules.TryPushRiotContact(creature.agent, Vector2.Dot(offset, right) < 0 ? -right : right, floor);
            }
            return true;
        }

        internal bool TryReconLeap(Vector3 point, float range) =>
            CanStartReconLeap(point, range) && encounter.TryLandReconLeap(squadMember, point, range);
        internal SquadUnit InstallationOwner => squadMember;
        internal bool CanRepairInstallations => ClassRole == ClassSkills.Engineer && ClassRank(GrowthSkill.Training) >= 2;
        internal double InstallationHealthMultiplier => ClassRole == ClassSkills.Engineer && ClassRank(GrowthSkill.Training) >= 3
            ? ClassSkills.EngineerInstallationHealthMultiplier : 1;

        internal void ReceiveInstallationEnergy(double amount, SquadUnit owner = null)
        {
            double previous = Energy;
            Energy = Math.Min(MaximumEnergy, Energy + amount);
            encounter.Statistics?.Support(owner, squadMember, mp: Energy - previous, installation: true);
            if (amount > 0) HealthChanged?.Invoke();
        }

        internal bool CanPlaceEngineerFacility(InstallationKind kind, Vector3 point, SkillRankData rank) =>
            encounter.CanPlaceEngineerFacility(this, kind, point, rank);

        internal bool PlaceEngineerFacility(InstallationKind kind, Vector3 point, float yaw, SkillRankData rank) =>
            encounter.PlaceEngineerFacility(this, kind, point, yaw, rank);

        internal bool HasActiveCreatureLink => encounter?.HasCreatureLink(squadMember) == true;

        internal bool CanMarkCreature(Combatant target) =>
            CanUseIsolatedVitalSkill(DevelopmentDemolition.RoleId) &&
            !encounter.HasCreatureLink(squadMember) && IsValidMonsterStatusTarget(target) &&
            encounter.SameSupportFloor(transform.position, target.CreatureMarkerPosition) &&
            encounter.IsCreaturePresented(target);

        internal bool TryMarkCreature(Combatant target) =>
            CanMarkCreature(target) && encounter.TryAddCreatureLink(this, target, ClassRank(GrowthSkill.R));

        internal bool CanRecoverDemolitionMarker(SkillTarget target) =>
            CanUseIsolatedVitalSkill(ClassRole) && ClassSkills.HasMarkerRecovery(ClassRole) &&
            encounter.CanRecoverDemolitionMarker(this, target);

        internal bool TryRecoverDemolitionMarker(SkillTarget target) =>
            CanRecoverDemolitionMarker(target) && encounter.TryRecoverDemolitionMarker(this, target);

        internal bool TryPlaceDemolitionMarker(string skillId, Vector3 point, float yaw) =>
            CanUseIsolatedVitalSkill(DevelopmentDemolition.RoleId) &&
            encounter.TryPlaceDemolitionMarker(this, skillId, point, yaw);

        internal bool CanPlaceSkillBarricade(Vector3 point, float yaw) => encounter.CanPlaceSkillBarricade(this, point, yaw);
        internal bool PlaceSkillBarricade(Vector3 point, float yaw, int life) => encounter.PlaceSkillBarricade(this, point, yaw, life);
        internal bool PlaceRadioSurvey(Vector3 point, SkillRankData rank) =>
            ClassRole == ClassSkills.Radio && CanUseSkill && encounter.PlaceRadioSurvey(InstallationOwner, point, rank);

        internal bool StartInstallationRepair(InstalledStructure target) => encounter.BeginRepair(this, target);

        internal bool CanTargetFacilitySkill(SkillDefinition skill, SkillTarget target, double now) =>
            skill == ClassSkills.InstallationRepair ? encounter.CanTargetManualRepair(this, target.Structure)
                : encounter.CanTargetInstallation(this, target.Point, UnitCommand.PlacementKind(skill), target.Yaw, now);

        internal float FacilityWorkReach => encounter?.PlacementFloors?.FacilityWorkReach ?? Encounter.PlacementReach;

        internal bool CanWorkOnFacilitySkill(SkillDefinition skill, SkillTarget target) =>
            skill == ClassSkills.InstallationRepair ? encounter.CanWorkOnRepair(this, target.Structure)
                : encounter.CanWorkAtInstallation(transform.position, target.Point, UnitCommand.PlacementKind(skill), target.Yaw);

        internal string ClassRole => squadMember?.DeploymentMember?.RoleId ?? MatchCoreRules.DefaultRoleId;
        private int ClassRank(GrowthSkill skill) => progression?.SkillRank(skill) ?? 0;

        internal bool StimulantActive => stimulantWindow.IsActive(Time.timeAsDouble);

        internal (float Bonus, double Remaining) StimulantMovementAt(double now) =>
            EligibleForSupport && stimulantWindow.IsActive(now) ? (stimulant.MovementBonus, stimulantWindow.Remaining(now)) : default;

        private bool EligibleForSupport => Alive && !Enemy && squadMember != null && !squadMember.HasExtracted;
        internal bool ItemRadarActive => itemRadarEnabled && EligibleForSupport && CanUseSkill &&
            ClassRole == ClassSkills.Scout && ClassRank(GrowthSkill.E) > 0 && Energy > 0;

        internal bool NeedsSkillTreatment(InjuryTreatment treatment) => EligibleForSupport &&
            (CanTreat(treatment) || (treatment != InjuryTreatment.InfectionCure && CurrentHealth < Maximum));

        private (InjuryTreatment Treatment, int? Healing) SelfAidEffect =>
            ApprovedCommonTraits.SelfAid(traits);

        internal InjuryTreatment SelfAidTreatment => SelfAidEffect.Treatment;
        internal int? SelfAidHealingOverride => SelfAidEffect.Healing;

        internal int SkillTreatmentHealing(int baseHealing) =>
            (int)Math.Round(baseHealing * ClassSkills.HealingMultiplier(ClassRole, ClassRank(GrowthSkill.Training)));

        internal int SelfAidHealing(int baseHealing) => SelfAidHealingOverride ?? SkillTreatmentHealing(baseHealing);

        internal bool ApplySelfAid(int healing) =>
            ApplySkillTreatment(this, SelfAidTreatment, SelfAidHealing(healing), applyTrainingMultiplier: false);

        // The effect supports valid allies; the skill command owns the approved targeting/range restriction.
        internal bool ApplySkillTreatment(Combatant recipient, InjuryTreatment treatment, int healing,
            bool applyTrainingMultiplier = true)
        {
            if (!EligibleForSupport || !CanUseSkill || recipient == null || !recipient.NeedsSkillTreatment(treatment))
                return false;
            int amount = applyTrainingMultiplier ? SkillTreatmentHealing(healing) : healing;
            bool changed = recipient.TryHeal(amount, this);
            return recipient.TreatInjuries(treatment, this) || changed;
        }

        internal bool CanApplyStimulant(SkillRankData rank, double? at = null) => EligibleForSupport &&
            (!stimulantWindow.IsActive(at ?? Time.timeAsDouble) ||
                (rank.MovementBonus >= stimulant.MovementBonus && rank.IntervalReduction >= stimulant.IntervalReduction));

        internal bool ApplyStimulant(SkillRankData rank, double now)
        {
            if (!CanApplyStimulant(rank, now)) return false;
            stimulant = rank;
            stimulantWindow = SupportEffectWindow.Start(now, rank.Duration);
            RefreshInventoryWalkSpeed();
            return true;
        }

        internal bool CanCreateEngineerCompanion(EngineerCompanionRole role) =>
            encounter.CanCreateSupportCompanion(InstallationOwner, role);

        internal bool CreateEngineerCompanion(EngineerCompanionRole role) =>
            encounter.CreateSupportCompanion(InstallationOwner, role);

        private bool CanEnableMachineSecondaryHealth => EligibleForSupport && CanUseSkill &&
            ClassRole == ClassSkills.MachineGunner && ClassRank(GrowthSkill.W) > 0 && Energy > 0;

        internal bool MachineSecondaryHealthActive => machineSecondaryHealthEnabled && CanEnableMachineSecondaryHealth;
        internal bool CanToggleMachineSecondaryHealth => machineSecondaryHealthEnabled || CanEnableMachineSecondaryHealth;

        internal void ToggleMachineSecondaryHealth()
        {
            if (CanToggleMachineSecondaryHealth) machineSecondaryHealthEnabled = !machineSecondaryHealthEnabled;
        }

        internal void ConsumeMachineSecondaryHealthResult(HealthEffectResult result, Combatant primary)
        {
            if (!result.IsPrimaryBasicHealthLoss || result.SourceEntityId != squadMember?.UnitId ||
                primary == null || !Guid.TryParseExact(result.TargetEntityId, "N", out var primaryId) ||
                primaryId != primary.WorldEntityId) return;

            ApplyMachineSecondaryHealthResult(primary, -result.HealthDelta, result.EventId);
        }

        internal int ApplyMachineSecondaryHealthResult(Combatant primary, double resolvedHealthLoss,
            Guid? primaryEventId = null)
        {
            if (!MachineSecondaryHealthActive || !double.IsFinite(resolvedHealthLoss) || resolvedHealthLoss <= 0 ||
                primary == null || primary.encounter != encounter || !primary.Enemy || primary.Monster == null ||
                !ClassSkills.MachineIncendiary.TryRank(progression, out var rank)) return 0;

            Vector3 center = primary.transform.position;
            Vector2 point = MapRoute.Flat(center);
            float radiusSquared = rank.AreaRadius * rank.AreaRadius;
            double change = resolvedHealthLoss * rank.SecondaryHealthFraction;
            int affected = 0;
            foreach (var creature in encounter.Actors.ToArray())
            {
                if (creature == primary || !IsValidMonsterStatusTarget(creature)) continue;
                Vector3 position = creature.transform.position;
                if ((MapRoute.Flat(position) - point).sqrMagnitude > radiusSquared ||
                    !encounter.SameSupportFloor(center, position)) continue;
                double before = creature.Health;
                Guid id = creature.WorldEntityId;
                creature.ReceiveDirectHealthDamage(change, origin: MatchDamageOrigin.Status);
                if (primaryEventId.HasValue)
                    encounter.PublishHealthEffectResult(squadMember.UnitId, id.ToString("N"),
                        ClassSkills.MachineIncendiary.Id, ClassSkills.MachineIncendiary.DamageClassification,
                        creature.Health - before, primaryEventId: primaryEventId, activationId: primaryEventId);
                affected++;
            }
            return affected;
        }

        internal void ToggleItemRadar()
        {
            if (itemRadarEnabled) itemRadarEnabled = false;
            else if (EligibleForSupport && CanUseSkill && ClassRole == ClassSkills.Scout &&
                ClassRank(GrowthSkill.E) > 0 && Energy > 0)
                itemRadarEnabled = true;
        }

        internal float ItemRadarRadius => ClassSkills.RadarRadius(ClassRank(GrowthSkill.E));

        internal bool DetectsItem(Vector3 point) => ItemRadarActive &&
            (transform.position - point).sqrMagnitude <= Mathf.Pow(ItemRadarRadius, 2);

        private double closeContactReadyAt;

        private static bool HasCloseContactTraining(string role, int rank) =>
            rank >= 4 && role is ClassSkills.Rifleman or ClassSkills.MachineGunner or ClassSkills.Riot;

        private void AdvanceCloseContact(double now)
        {
            if (encounter?.IsolatedRoleRoster != true || now < closeContactReadyAt || !CanUseSkill ||
                !HasCloseContactTraining(ClassRole, ClassRank(GrowthSkill.Training)) ||
                encounter.PlacementFloors is not MapFloorRules floors) return;

            var rules = SkillCatalog.CloseContact;
            Vector3 origin = transform.position;
            int? floor = null;
            Combatant closest = null;
            float closestDistance = rules.Range * rules.Range;
            foreach (var creature in encounter.Actors)
            {
                if (creature == null || !creature.CanReceiveMatchEffects ||
                    creature.Monster is not { Habitat: MonsterHabitat.Ground, Grade: 1 or 2 }) continue;
                var point = creature.transform.position;
                float distance = (origin - point).sqrMagnitude;
                if (distance > closestDistance || (closest != null && distance == closestDistance) ||
                    floors.FloorAt(point) != (floor ??= floors.FloorAt(origin)) ||
                    !encounter.HasNpcMovementSight(origin, point)) continue;
                closest = creature;
                closestDistance = distance;
            }
            if (closest == null) return;

            Vector2 away = MapRoute.Flat(closest.transform.position) - MapRoute.Flat(origin);
            if (away == Vector2.zero) away = MapRoute.Flat(transform.forward);
            if (floors.TryPushAlongFloor(closest.agent, away.normalized, floor.GetValueOrDefault(), rules.Distance))
                closeContactReadyAt = now + rules.Cooldown;
        }

        internal void AdvanceClassSkills(double now, float delta)
        {
            if (delta > 0) AdvanceCloseContact(now);
            if (stimulantWindow.ExpiresAt > 0 && (!EligibleForSupport || !stimulantWindow.IsActive(now)))
            {
                ClearStimulant();
                RefreshInventoryWalkSpeed();
            }
            if (titanSlowUntil > 0 && now >= titanSlowUntil)
            {
                titanSlowUntil = 0;
                RefreshInventoryWalkSpeed();
            }
            if (!ItemRadarActive) itemRadarEnabled = false;
            if (!StealthEnabled) stealthRequested = false;
            if (!MachineSecondaryHealthActive) machineSecondaryHealthEnabled = false;
            if (!MarksmanRearEffectActive) marksmanRearEffectRequested = false;
            if (!ResonanceEnabled) resonanceRequested = false;
            if (delta <= 0 || (!itemRadarEnabled && !stealthRequested && !machineSecondaryHealthEnabled &&
                !marksmanRearEffectRequested && !resonanceRequested)) return;
            double drain = (itemRadarEnabled ? ItemRadarEnergyRate : 0) +
                (stealthRequested ? ClassSkills.ReconStealthEnergyPerSecond : 0) +
                (machineSecondaryHealthEnabled ? ClassSkills.MachineSecondaryHealthEnergyPerSecond : 0) +
                (marksmanRearEffectRequested ? ClassSkills.MarksmanRearEffectEnergyPerSecond : 0) +
                (resonanceRequested ? SkillCatalog.Resonance.upkeep : 0);
            double visibleEnergy = Math.Ceiling(Energy);
            // Match recovery is already applied in AdvanceRecoveryFrame.
            var upkeep = EnergyUpkeep.Advance(Energy, MaximumEnergy, 0, drain, delta, active: true);
            Energy = upkeep.Energy;
            if (!upkeep.Active) StopEnergyUpkeep();
            if (Math.Ceiling(Energy) != visibleEnergy) HealthChanged?.Invoke();
        }

        private void StopEnergyUpkeep()
        {
            itemRadarEnabled = stealthRequested = machineSecondaryHealthEnabled = marksmanRearEffectRequested = resonanceRequested = false;
            SetBioProtection(default);
        }

        private void ClearStimulant()
        {
            stimulantWindow = default;
            stimulant = default;
        }
    }
}
