using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal enum DevelopmentAction
    {
        Unavailable, Passive, SelfAid, PyroShield, PyroMovement, BioRecovery, BioProtection,
        EnergyToggle, Concealment, MarksmanFocus, SupplyRequest, SupplyTransfer, MarksmanAura, Binoculars, FloorMove, BioExercise, PhaseExercise, StormExercise, PyroExercise, InfiltrationExercise, OverchargeExercise, MedicAid, Revival, RadioNetwork, RadioSupply, MedicRecovery, MedicMovement, Barricade, ScoutMarker, ScoutLeap, RifleMovement, SupplyScan, TrainingSignal, ManaExercise, TankSupportSummon, TankSupportRepair, UavSurvey, SourceBuff
    }

    internal readonly struct DevelopmentSkillStatus
    {
        internal readonly DevelopmentAction Action;
        internal readonly double Cooldown;
        internal readonly bool Active;
        internal readonly SkillResult Block;

        internal DevelopmentSkillStatus(DevelopmentAction action, SkillResult block,
            double cooldown = 0, bool active = false)
        {
            Action = action;
            Block = block;
            Cooldown = cooldown;
            Active = active;
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        internal bool CanExerciseRecovery => vitals != null || support != null || demolition != null || logistics != null || Design?.Qa21SourceOnly == true;
        internal double Shield => vitals?.Shield ?? 0;
        internal int ShieldCapacityBonus => support?.ShieldCapacityBonus ?? 0;
        internal int HeavyEquipmentAdaptation => vitals?.HeavyEquipmentAdaptation ?? 0;
        internal bool ImmuneToGameInfection => HasDevelopmentTrait(CommonTrait.Vaccine) || vitals?.ImmuneToGameInfection == true;
        internal bool Concealed => support?.Concealed ?? false;
        internal double? EnergyRecovery => (vitals?.EnergyRecovery ?? support?.EnergyRecovery ?? demolition?.EnergyRecovery ??
            logistics?.EnergyRecovery ?? (UsesBasicResources ? (double?)LegacyEnergyRecovery : null)) +
            DevelopmentLeaderAura.EnergyRecovery;
        internal double? HealthRecovery => CanExerciseRecovery || UsesBasicResources
            ? (vitals?.HealthRecovery ?? demolition?.HealthRecovery ?? logistics?.HealthRecovery ?? (UsesBasicResources ? LegacyHealthRecovery : MatchCoreRules.RecoveryPerSecond)) +
                (MedicalRemaining > 0 ? medicalRecoveryTuning.rate : 0) + DevelopmentMedicRecovery.Rate + DevelopmentLeaderAura.HealthRecovery
            : null;
        internal int FocusRange => support?.RangeBonus ?? 0;
        internal float FocusActionRate => support?.ActionRateBonus ?? 0;
        private double floorMoveReadyAt;
        internal float FloorMoveRange => support?.SkillPreview(GrowthSkill.E)?.Range ?? 0;
        internal double AuraAt(UnityEngine.Vector3 source, UnityEngine.Vector3 target) => support?.AuraBonusAt(source, target) ?? 0;
        internal double BaseCriticalChance => GrowthInvestment.CriticalChanceAt(Progression.AttributeRank(GrowthAttribute.CriticalChance)) +
            (Member.RoleId == "designated-marksman"
                ? ClassSkills.Marksmanship(ClassSkills.Rifleman, Progression.SkillRank(GrowthSkill.Q)).Critical +
                    (Progression.SkillRank(GrowthSkill.Training) >= 4 ? .05 : 0)
                : 0);

        internal bool UseBinoculars(UnityEngine.Vector3 origin, UnityEngine.Vector3 point, FlareVision reveals, double worldClock)
        {
            if (ReadSkill(GrowthSkill.Training).Block != SkillResult.None ||
                !BinocularSkill.TryRank(Progression, out var definition)) return false;
            if (Member.RoleId == ClassSkills.Scout)
            {
                if ((MapRoute.Flat(point) - MapRoute.Flat(origin)).sqrMagnitude > definition.Range * definition.Range)
                    return false;
                SpendLegacySupport(definition);
            }
            else if (support?.TryBinoculars(origin, point, clock) != true) return false;
            reveals.Add(point, worldClock, new VisionSettings.FlareSettings
            {
                radius = definition.AreaRadius, durationSeconds = (float)definition.Duration
            }, planar: true);
            return true;
        }

        internal bool UseFloorMove(Func<bool> move)
        {
            if (Member.RoleId != "infiltration-specialist" || ReadSkill(GrowthSkill.E).Block != SkillResult.None ||
                support?.SkillPreview(GrowthSkill.E) is not SkillRankData definition ||
                !support.TryUseMovement(clock, definition, move)) return false;
            floorMoveReadyAt = clock + definition.Cooldown * SupportCooldownFactor;
            return true;
        }

        internal (int Charges, int Maximum, int EnergyCost, double Recharge, double Remaining, SkillResult Block)? ResourceExerciseStatus =>
            demolition?.ResourceExerciseStatus;

        internal SkillResult UseResourceExercise() => DevelopmentActionLocked ? SkillResult.Blocked :
            demolition?.TryResourceExercise() ?? SkillResult.Unsupported;

        internal int PyroExerciseCharges => vitals?.PyroExerciseCharges ?? 0;
        internal double PyroExerciseRemaining => vitals?.PyroExerciseRemaining ?? 0;
        internal bool CommitPyroExercise() => vitals?.CommitPyroExercise(clock) == true;
        internal bool CommitBioExercise() => vitals?.CommitBioExercise(clock) == true;
        internal bool CommitOvercharge() => support?.CommitOvercharge(clock) == true;
        internal bool CommitAreaExercise(GrowthSkill slot) => support?.CommitAreaExercise(slot, clock) == true;

        internal bool ExerciseRecovery()
        {
            if ((!CanExerciseRecovery && !UsesBasicResources) || Health <= 1) return false;
            double loss = Math.Min(100, Health - 1);
            if (UsesBasicResources) RestoreDevelopmentHealth(-loss);
            vitals?.ApplyResolvedHealthLoss(loss, clock);
            support?.ApplyResolvedHealthLoss(loss, clock);
            demolition?.ApplyResolvedHealthLoss(loss, clock);
            logistics?.ApplyResolvedHealthLoss(loss);
            ObserveDevelopmentTraitHealth();
            return true;
        }

        internal void ApplyWeatherExposure(double healthLoss, double energyLoss)
        {
            if (Design == null || Health <= 0 || (healthLoss <= 0 && energyLoss <= 0)) return;
            ApplyDevelopmentDirectHealthLoss(healthLoss, WeatherCycle.DamageClassification(WeatherKind.Snow));
            if (Health > 0 && energyLoss > 0 && Energy > 0)
                RestoreDevelopmentEnergy(-Math.Min(Energy, energyLoss));
            ApplyNavigationStats();
        }

        private List<ClassifiedHealthLoss> classifiedHealthLoss;
        internal IReadOnlyList<ClassifiedHealthLoss> HealthLossByType => classifiedHealthLoss;

        private void ApplyDevelopmentDirectHealthLoss(double healthLoss, GameDamageClassification classification = default)
        {
            double before = Health;
            double directLoss = CombatDamage.Route(DamageKind.DirectHealth, healthLoss, Shield, Health).HealthLoss;
            if (directLoss <= 0) return;
            directLoss = PreserveLastStandHealth(directLoss);
            if (UsesBasicResources) RestoreDevelopmentHealth(-directLoss);
            vitals?.ApplyDirectHealthLoss(directLoss);
            support?.ApplyResolvedHealthLoss(directLoss, clock);
            demolition?.ApplyResolvedHealthLoss(directLoss, clock);
            logistics?.ApplyResolvedHealthLoss(directLoss);
            if (Health <= 0)
            {
                developmentTraits?.ClearLastStandBuff();
            }
            ObserveDevelopmentTraitHealth();
            ClassifiedHealthLoss.Add(ref classifiedHealthLoss, classification, before - Health);
        }

        internal bool NewSkillsSuppressed => navigation?.TrainingSkillsSuppressed == true;

        internal DevelopmentSkillStatus ReadSkill(GrowthSkill slot, bool selfAid = false)
        {
            var action = ActionFor(slot, selfAid);
            if (action is DevelopmentAction.ScoutMarker or DevelopmentAction.ScoutLeap) return ReadScoutSupport(slot, action);
            if (action == DevelopmentAction.Barricade) return ReadBarricadeSkill();
            if (action == DevelopmentAction.SupplyScan) return ReadSupplyScan();
            if (action == DevelopmentAction.TrainingSignal) return ReadTrainingSignal();
            if (action == DevelopmentAction.ManaExercise) return ReadManaExercise();
            if (action == DevelopmentAction.UavSurvey) return ReadUavSurvey();
            if (action == DevelopmentAction.SourceBuff) return ReadSourceBuff();
            if (action is DevelopmentAction.TankSupportSummon or DevelopmentAction.TankSupportRepair)
                return ReadTankSupportSkill(slot, action);
            if (action is DevelopmentAction.RadioNetwork or DevelopmentAction.RadioSupply)
                return ReadRadioSkill(slot, action);
            int required = action == DevelopmentAction.Binoculars ? BinocularSkill.RequiredRank :
                action is DevelopmentAction.Concealment or DevelopmentAction.SupplyTransfer ? 2 : 1;
            if (action == DevelopmentAction.Unavailable) return new(action, SkillResult.Unsupported);
            if (Progression.SkillRank(slot) < required) return new(action, SkillResult.Locked);
            if (action == DevelopmentAction.PyroExercise && Progression.SkillRank(GrowthSkill.Q) == 0)
                return new(action, SkillResult.Locked);
            if (action == DevelopmentAction.Passive) return new(action, SkillResult.Unsupported);
            if (Health <= 0 || DevelopmentActionLocked || ((action == DevelopmentAction.RifleMovement ||
                (action == DevelopmentAction.SelfAid && HasBasicSelfAid)) && Inventory.DevelopmentManualItemPending)) return new(action, SkillResult.Blocked);
            if ((action == DevelopmentAction.BioRecovery && DevelopmentMedicRecovery.Rate > 0) ||
                (action == DevelopmentAction.PyroMovement && DevelopmentMedicMovement.Remaining > 0) ||
                (action == DevelopmentAction.RifleMovement && RifleMovementOverlapPending))
                return new(action, SkillResult.Blocked);
            if (RevivalTarget.HasValue) return new(action, action == DevelopmentAction.Revival ? SkillResult.Preparing : SkillResult.Blocked);
            if (action == DevelopmentAction.Revival && !ClassSkills.Resurrection.TryRank(Progression, out _))
                return new(action, SkillResult.Locked);
            if (action == DevelopmentAction.SupplyRequest)
            {
                double cooldown = logistics.SupplyCooldown(slot, clock);
                return new(action, logistics.SupplyPending ? SkillResult.Preparing :
                    NewSkillsSuppressed ? SkillResult.Silenced :
                    cooldown > 0 ? SkillResult.Cooldown : Energy < QuoteDevelopmentSupport(DevelopmentLogistics.SupplyCost(slot)).Cost
                    ? SkillResult.Energy : SkillResult.None, cooldown);
            }
            var (cost, remaining, active) = ActionResources(action);
            double available = action == DevelopmentAction.SelfAid && logistics != null ? logistics.SpendableEnergy : Energy;
            var block = remaining > 0 ? SkillResult.Cooldown : available < cost ? SkillResult.Energy :
                (action is DevelopmentAction.SelfAid or DevelopmentAction.BioRecovery) && Health >= MaximumHealth &&
                    !(action == DevelopmentAction.SelfAid && developmentInjuries.CanTreat(SelfAidTreatment))
                    ? SkillResult.NoBenefit : SkillResult.None;
            if (!active && Energy <= 0 &&
                action is DevelopmentAction.BioProtection or DevelopmentAction.EnergyToggle or DevelopmentAction.Concealment)
                block = SkillResult.Energy;
            bool turningOff = active && action is (DevelopmentAction.BioProtection or DevelopmentAction.EnergyToggle or
                DevelopmentAction.Concealment or DevelopmentAction.SupplyTransfer);
            return new(action, NewSkillsSuppressed && !turningOff ? SkillResult.Silenced : block, remaining, active);
        }

        internal SkillResult UseSkill(GrowthSkill slot, bool selfAid = false)
        {
            var status = ReadSkill(slot, selfAid);
            if (status.Block != SkillResult.None) return status.Block;
            bool used = status.Action switch
            {
                DevelopmentAction.SelfAid => UseDevelopmentSelfAid(),
                DevelopmentAction.RifleMovement => UseRifleMovement(),
                DevelopmentAction.PyroShield or DevelopmentAction.BioRecovery => vitals.TryUseW(clock),
                DevelopmentAction.PyroMovement or DevelopmentAction.BioProtection => vitals.TryUseE(clock),
                DevelopmentAction.EnergyToggle or DevelopmentAction.Concealment => support.Toggle(clock),
                DevelopmentAction.MarksmanFocus => support.TryFocus(clock),
                DevelopmentAction.MarksmanAura => support.TryAura(clock),
                DevelopmentAction.SupplyTransfer => logistics.SetAutoTransfer(!logistics.AutoTransferEnabled, clock),
                _ => false
            };
            if (used)
            {
                Inventory.CancelAutomaticRecovery();
                ApplyNavigationStats();
            }
            return used ? SkillResult.Applied : SkillResult.Blocked;
        }

        private bool UseDevelopmentSelfAid()
        {
            if (HasBasicSelfAid) return UseLegacySelfAid();
            var treatment = SelfAidTreatment;
            int? healing = SelfAidHealingOverride;
            bool clearsStatus = developmentInjuries.CanTreat(treatment);
            bool used = vitals?.TryUseSelfAid(clock, clearsStatus, healing) ?? support?.TrySelfAid(clock, clearsStatus, healing) ??
                demolition?.TrySelfAid(clock, clearsStatus, healing) ?? logistics?.TrySelfAid(clock, clearsStatus, healing) ?? false;
            if (used && clearsStatus) developmentInjuries.Treat(treatment);
            return used;
        }

        private DevelopmentAction ActionFor(GrowthSkill slot, bool selfAid)
        {
            if (Design?.Qa21SourceOnly == true)
                return slot switch
                {
                    GrowthSkill.Training => DevelopmentAction.SelfAid,
                    GrowthSkill.E when Design.SupplyScan != null => DevelopmentAction.SupplyScan,
                    GrowthSkill.E when Design.Signal?.manaExercise != null => DevelopmentAction.ManaExercise,
                    GrowthSkill.Q when Design.Signal != null || Design.UavSupport != null => DevelopmentAction.Passive,
                    GrowthSkill.W when Design.UavSupport != null => DevelopmentAction.UavSurvey,
                    GrowthSkill.W when Design.Signal != null => DevelopmentAction.TrainingSignal,
                    GrowthSkill.W when Design.TankSupport != null => DevelopmentAction.TankSupportSummon,
                    GrowthSkill.E when Design.TankSupport != null => DevelopmentAction.TankSupportRepair,
                    GrowthSkill.E when Design.SourceBuff != null => DevelopmentAction.SourceBuff,
                    _ => DevelopmentAction.Unavailable
                };
            string role = Member.RoleId;
            if (Design == null) return (role, slot) switch
            {
                (ClassSkills.Rifleman, GrowthSkill.E) => DevelopmentAction.RifleMovement,
                (ClassSkills.Medic, GrowthSkill.Q) => DevelopmentAction.MedicAid,
                (ClassSkills.Engineer, GrowthSkill.Q) => DevelopmentAction.Barricade,
                (ClassSkills.Medic, GrowthSkill.W) => DevelopmentAction.MedicRecovery,
                (ClassSkills.Medic, GrowthSkill.E) => DevelopmentAction.MedicMovement,
                (ClassSkills.Medic, GrowthSkill.R) => DevelopmentAction.Revival,
                (ClassSkills.Radio, GrowthSkill.W) => DevelopmentAction.RadioNetwork,
                (_, GrowthSkill.Training) when selfAid && HasBasicSelfAid => DevelopmentAction.SelfAid,
                (ClassSkills.Radio, GrowthSkill.Training) => DevelopmentAction.RadioSupply,
                (ClassSkills.Scout, GrowthSkill.W) => DevelopmentAction.ScoutMarker,
                (ClassSkills.Scout, GrowthSkill.R) => DevelopmentAction.ScoutLeap,
                (ClassSkills.Scout, GrowthSkill.Training) => DevelopmentAction.Binoculars,
                (_, GrowthSkill.Training) when HasBasicSelfAid => DevelopmentAction.SelfAid,
                _ => DevelopmentAction.Unavailable
            };
            if (slot == GrowthSkill.Training)
            {
                if (logistics != null) return !selfAid && Progression.SkillRank(slot) >= 2
                    ? DevelopmentAction.SupplyTransfer : DevelopmentAction.SelfAid;
                if (!selfAid && role == "designated-marksman" && Progression.SkillRank(slot) >= 2)
                    return DevelopmentAction.Binoculars;
                if (!selfAid && role == "infiltration-specialist" && Progression.SkillRank(slot) >= 2)
                    return DevelopmentAction.Concealment;
                if (role != "bio-enhanced-operative" && (vitals != null || support != null || demolition != null))
                    return DevelopmentAction.SelfAid;
                return DevelopmentAction.Passive;
            }
            if (slot == GrowthSkill.Q) return DevelopmentAction.Passive;
            if (logistics != null && DevelopmentLogistics.IsSupplySkill(slot)) return DevelopmentAction.SupplyRequest;
            return (role, slot) switch
            {
                ("pyro-specialist", GrowthSkill.W) => DevelopmentAction.PyroShield,
                ("pyro-specialist", GrowthSkill.E) => DevelopmentAction.PyroMovement,
                ("pyro-specialist", GrowthSkill.R) => DevelopmentAction.PyroExercise,
                ("bio-enhanced-operative", GrowthSkill.W) => DevelopmentAction.BioRecovery,
                ("bio-enhanced-operative", GrowthSkill.E) => DevelopmentAction.BioProtection,
                ("bio-enhanced-operative", GrowthSkill.R) => DevelopmentAction.BioExercise,
                ("advanced-weapons-specialist", GrowthSkill.W) => DevelopmentAction.EnergyToggle,
                ("advanced-weapons-specialist", GrowthSkill.E) => DevelopmentAction.OverchargeExercise,
                ("designated-marksman", GrowthSkill.E) => DevelopmentAction.MarksmanFocus,
                ("designated-marksman", GrowthSkill.R) => DevelopmentAction.MarksmanAura,
                ("infiltration-specialist", GrowthSkill.E) => DevelopmentAction.FloorMove,
                ("infiltration-specialist", GrowthSkill.W) => DevelopmentAction.PhaseExercise,
                ("infiltration-specialist", GrowthSkill.R) => DevelopmentAction.InfiltrationExercise,
                ("advanced-weapons-specialist", GrowthSkill.R) => DevelopmentAction.StormExercise,
                _ => DevelopmentAction.Unavailable
            };
        }

        internal (int Energy, double Cooldown, double Duration, int Shield, int Recovery)? VitalWPreview => vitals?.WPreview;
        internal SkillRankData? VitalMovementPreview => vitals?.MovementPreview;
        internal (double Reduction, double Drain, float MoveMultiplier)? VitalProtectionPreview => vitals?.ProtectionPreview;
        internal (int Energy, int Cooldown, double Duration, int RangeBonus, float ActionBonus)? FocusPreview => support?.FocusPreview;
        internal (int Energy, int Cooldown, double Duration, float Radius, double CriticalBonus)? AuraPreview => support?.AuraPreview;
        internal double HealthTrainingBonus => vitals?.HealthTrainingBonus ?? 0;
        internal double EnergyTrainingBonus => support?.EnergyTrainingBonus ?? 0;
        internal float MovementTrainingBonus => support?.MovementTrainingBonus ?? 0;

        internal double DevelopmentSkillEnergyCost(GrowthSkill slot)
        {
            var action = ActionFor(slot, selfAid: false);
            if (action is DevelopmentAction.RadioNetwork or DevelopmentAction.RadioSupply &&
                RadioSkill(slot).TryRank(Progression, out var radio)) return QuoteDevelopmentSupport(radio.Energy).Cost;
            if (action == DevelopmentAction.ScoutMarker && ScoutSupportSkill(slot).TryRank(Progression, out var marker))
                return QuoteDevelopmentSupport(marker.Energy).Cost;
            if (action == DevelopmentAction.SupplyScan) return QuoteDevelopmentSupport(Design.SupplyScan.energy).Cost;
            if (action == DevelopmentAction.TrainingSignal) return QuoteDevelopmentSupport(SignalBaseEnergy).Cost;
            if (action == DevelopmentAction.ManaExercise) return QuoteDevelopmentSupport(ManaExerciseBaseEnergy).Cost;
            if (action == DevelopmentAction.UavSurvey) return QuoteDevelopmentSupport(Design.UavSupport.cost).Cost;
            if (action == DevelopmentAction.SourceBuff) return QuoteDevelopmentSupport(Design.SourceBuff.cost).Cost;
            if (action is DevelopmentAction.TankSupportSummon or DevelopmentAction.TankSupportRepair)
                return QuoteDevelopmentSupport(TankSupportCost(slot)).Cost;
            return action == DevelopmentAction.SupplyRequest
                ? QuoteDevelopmentSupport(DevelopmentLogistics.SupplyCost(slot)).Cost : ActionResources(action).Cost;
        }

        private (double Cost, double Cooldown, bool Active) ActionResources(DevelopmentAction action)
        {
            var result = BaseActionResources(action);
            if (action is DevelopmentAction.PyroShield or DevelopmentAction.PyroMovement or DevelopmentAction.BioRecovery or
                DevelopmentAction.SelfAid or DevelopmentAction.MedicAid or DevelopmentAction.MedicRecovery or
                DevelopmentAction.MedicMovement or DevelopmentAction.RifleMovement or DevelopmentAction.Revival or
                DevelopmentAction.Binoculars)
                result.Cost = QuoteDevelopmentSupport((int)result.Cost).Cost;
            return result;
        }

        private (double Cost, double Cooldown, bool Active) BaseActionResources(DevelopmentAction action) => action switch
        {
            DevelopmentAction.PyroShield => (VitalWPreview?.Energy ?? 0, vitals.WRemaining, Shield > 0),
            DevelopmentAction.PyroMovement => (VitalMovementPreview?.Energy ?? 0, vitals.ERemaining, vitals.MovementActive),
            DevelopmentAction.BioRecovery => (VitalWPreview?.Energy ?? 0, vitals.WRemaining, vitals.RecoveryActive),
            DevelopmentAction.BioProtection => (0, 0, vitals.ProtectionActive),
            DevelopmentAction.PyroExercise => (vitals.UltimatePreview()?.Energy ?? 0,
                PyroExerciseCharges == 0 ? PyroExerciseRemaining : 0, false),
            DevelopmentAction.InfiltrationExercise => (support.SkillPreview(GrowthSkill.R)?.Energy ?? 0,
                support.InfiltrationExerciseRemaining, false),
            DevelopmentAction.BioExercise => (vitals.UltimatePreview()?.Energy ?? 0, vitals.BioExerciseRemaining, false),
            DevelopmentAction.PhaseExercise => (support.SkillPreview(GrowthSkill.W)?.Energy ?? 0, support.AreaExerciseRemaining, false),
            DevelopmentAction.OverchargeExercise => (support.SkillPreview(GrowthSkill.E)?.Energy ?? 0,
                support.OverchargeRemaining, false),
            DevelopmentAction.StormExercise => (support.SkillPreview(GrowthSkill.R)?.Energy ?? 0, support.AreaExerciseRemaining, false),
            DevelopmentAction.EnergyToggle or DevelopmentAction.Concealment => (0, 0, support.ToggleActive),
            DevelopmentAction.MarksmanFocus => (FocusPreview?.Energy ?? 0, support.FocusRemaining, FocusActionRate > 0),
            DevelopmentAction.MarksmanAura => (AuraPreview?.Energy ?? 0, support.AuraRemaining, support.AuraActive),
            DevelopmentAction.Binoculars => (BinocularSkill.TryRank(Progression, out var binocular)
                ? binocular.Energy : 0, support?.BinocularRemaining ?? LegacySupportCooldown, support?.BinocularArea.HasValue == true),
            DevelopmentAction.Revival => (ClassSkills.Resurrection.TryRank(Progression, out var revival)
                ? revival.Energy : 0, RevivalCooldown, false),
            DevelopmentAction.MedicRecovery => (MedicSupportSkill(GrowthSkill.W).TryRank(Progression, out var recovery)
                ? recovery.Energy : 0, MedicRecoveryCooldown, false),
            DevelopmentAction.MedicMovement => (MedicSupportSkill(GrowthSkill.E).TryRank(Progression, out var movement)
                ? movement.Energy : 0, MedicMovementCooldown, false),
            DevelopmentAction.MedicAid => (ClassSkills.FirstAid.TryRank(Progression, out var aidRank)
                ? aidRank.Energy : 0, LegacySupportCooldown, false),
            DevelopmentAction.FloorMove => (support.SkillPreview(GrowthSkill.E)?.Energy ?? 0,
                CheckpointNumber.Remaining(floorMoveReadyAt, clock), false),
            DevelopmentAction.SupplyTransfer => (0, 0, logistics.AutoTransferEnabled),
            DevelopmentAction.RifleMovement => (RifleMovementSkill.TryRank(Progression, out var rifle) ? rifle.Energy : 0,
                RifleMovementCooldown, DevelopmentMedicMovement.Remaining > 0),
            DevelopmentAction.SelfAid => (SkillCatalog.SelfAid.TryRank(Progression, out var aid) ? aid.Energy : 0,
                vitals?.SelfAidRemaining ?? support?.SelfAidRemaining ?? demolition?.SelfAidRemaining ?? logistics?.SelfAidRemaining(clock) ?? LegacySelfAidRemaining, false),
            _ => default
        };
    }
}
