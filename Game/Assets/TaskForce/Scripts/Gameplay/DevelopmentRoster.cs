using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRoster
    {
        private readonly Dictionary<int, DevelopmentRosterMember> states = new();

        private readonly float baseStamina;
        internal SquadFormation Formation { get; }
        internal bool ExpandedRoster { get; }
        internal StaminaPolicy Stamina { get; }
        private readonly MatchGrowthPolicy matchGrowth;
        internal IReadOnlyList<FormationSettings.Role> Roles { get; }
        internal DevelopmentRosterMember Selected { get; private set; }
        internal bool Started { get; private set; }
        internal List<SupplyCrate> TrainingSupplies { get; } = new();
        internal List<SupplyCrate> FixedSupplies { get; } = new();
        internal List<SupplyCrate> ScheduledSupplies { get; } = new();
        internal List<SupplyCrate> DroppedGear { get; } = new();
        internal DevelopmentSupplySchedule SupplySchedule { get; set; }
        internal bool FixedSuppliesPopulated { get; set; }
        internal UnitInventory Locker { get; private set; } = UnitInventory.CreateStorage();
        internal UnityEngine.Vector3? LockerPoint { get; set; }
        internal FlareVision Reveals { get; } = new();
        internal HashSet<string> DiscoveredRegions { get; } = new(StringComparer.Ordinal);
        internal DevelopmentBurnExercise BurnExercise { get; private set; } = new();
        internal DevelopmentBioExercises BioExercises { get; private set; } = new();
        internal double Clock { get; private set; }
        internal DevelopmentEnvironment Environment { get; set; }
        internal DevelopmentExpedition Expedition { get; set; }

        internal DevelopmentRoster(FormationSettings normal, float baseStamina, bool expandedRoster = false,
            MatchGrowthPolicy? growth = null, StaminaPolicy? stamina = null)
        {
            Stamina = stamina ?? new StaminaPolicy
            {
                capacity = baseStamina, drainPerSecond = StaminaPolicy.DefaultDrain, recoveryPerSecond = StaminaPolicy.DefaultRecovery
            };
            this.baseStamina = Stamina.capacity;
            ExpandedRoster = expandedRoster;
            matchGrowth = growth?.Copy() ?? MatchGrowthPolicy.Default;
            var catalog = FormationCatalog(normal, expandedRoster);
            Formation = new SquadFormation(catalog, developmentTraits: true) { TeamName = expandedRoster ? "QA21 Source" : "QA16" };
            Roles = Array.AsReadOnly(catalog.roles);
        }

        internal static FormationSettings FormationCatalog(FormationSettings normal, bool expandedRoster, bool testSelection = false)
        {
            var developmentRoles = expandedRoster ? DevelopmentRoleCatalog.Roles : MatchCoreRules.PreReleaseRoles;
            var existing = testSelection ? normal.roles.Select(role => new FormationSettings.Role
            {
                id = role.id, label = role.label, defaultName = role.defaultName, baseRank = role.baseRank,
                limit = role.limit, buttonName = role.buttonName
            }) : normal.roles;
            return new FormationSettings
            {
                maxSquadSize = normal.maxSquadSize,
                maxNameLength = normal.maxNameLength,
                roles = existing.Concat(developmentRoles.Select(role => new FormationSettings.Role
                {
                    id = role.Id, label = role.Korean, defaultName = role.Korean, limit = normal.maxSquadSize
                })).ToArray()
            };
        }

        internal DevelopmentRole Design(string id)
        {
            var role = MatchCoreRules.FindPreReleaseRole(id);
            return role?.Qa21SourceOnly == true && !ExpandedRoster ? null : role;
        }

        internal FormationIssue Add(string role, int? presetId = null)
        {
            if (Started) return FormationIssue.MapFull;
            var result = Formation.TryAdd(role, presetId);
            if (result != FormationIssue.None) return result;
            var member = Formation.Members[^1];
            states.Add(member.Id, new DevelopmentRosterMember(member, Design(role), baseStamina, matchGrowth));
            if (Formation.Leader == null) Formation.SetLeader(member);
            Select(member);
            return result;
        }

        internal void Select(SquadFormation.Member member)
        {
            if (member != null && Formation.Members.Contains(member)) Selected = states[member.Id];
        }

        internal void RemoveSelected()
        {
            if (Started || Selected == null) return;
            var member = Selected.Member;
            Formation.Remove(member);
            states.Remove(member.Id);
            Selected = null;
            if (Formation.Members.Count == 0) return;
            if (Formation.Leader == null) Formation.SetLeader(Formation.Members[0]);
            Select(Formation.Members[0]);
        }

        internal FormationIssue Start()
        {
            var result = Formation.ValidateRoster();
            if (result == FormationIssue.None) Started = true;
            return result;
        }

        internal DevelopmentRosterMember StateFor(SquadFormation.Member member) =>
            member != null && states.TryGetValue(member.Id, out var value) && value.Member == member ? value : null;

        internal void ReturnToFormation() => Started = false;

        internal void Advance(double seconds)
        {
            if (!Started || !double.IsFinite(seconds) || seconds <= 0) return;
            if (Expedition != null)
            {
                seconds = Expedition.Rescue.Advance(seconds);
                if (seconds <= 0) return;
            }
            Clock += seconds;
            AdvanceMemberResources(seconds);
            if (Environment != null) SupplySchedule?.Advance(Environment.Elapsed, ScheduledSupplies);
            Reveals.RemoveExpired(Clock);
            BurnExercise.Advance(seconds);
            BioExercises.Advance(seconds);
            Expedition?.Resolve(this);
        }

        private void AdvanceMemberResources(double remaining)
        {
            // Normal frames are already short. An accelerated advance must not charge several
            // minutes of exposure against a single capped recovery update.
            double now = Clock - remaining;
            while (remaining > 0)
            {
                ExpireEnvironmentInstallations(now);
                FinishExpiredUavSupport(now);
                bool snow = Environment?.Weather.ActiveKind == WeatherKind.Snow;
                double seconds = EnvironmentInstallationStep(Environment?.ResourceStep(remaining) ?? remaining, now);
                if (ExpandedRoster) seconds = UavSupportStep(now, seconds);
                if (seconds <= 0) break;
                var exposure = Environment?.Advance(seconds) ?? default;
                foreach (var state in states.Values)
                {
                    if (Expedition?.HasBoarded(state.Member.Id) == true) continue;
                    state.Advance(seconds, UavSupportRecoveryAt(state, now));
                    state.ApplyWeatherExposure(exposure.HealthLoss, exposure.EnergyLoss);
                    state.ApplySupportInstallationRecovery(this, seconds, snow);
                }
                AdvanceEnvironmentInstallations(now, seconds);
                remaining -= seconds;
                now += seconds;
            }
            ExpireEnvironmentInstallations(Clock);
            FinishExpiredUavSupport(Clock);
        }
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private DevelopmentLogistics logistics;
        private DevelopmentVitals vitals;
        private DevelopmentSupportState support;
        private DevelopmentDemolition demolition;
        private readonly MatchCoreRules.RoleStats baseline;
        private readonly float baseStamina;
        private double clock;
        private UnitNavigation navigation;
        private float lastWalkSpeed, lastStaminaCapacity;

        internal SquadFormation.Member Member { get; }
        internal DevelopmentRole Design { get; }
        internal UnitInventory Inventory { get; private set; }
        internal Queue<UnityEngine.Vector3> QueuedMoves { get; } = new();
        internal UnitProgression Progression { get; private set; }
        internal DevelopmentLogistics Logistics => logistics;
        internal double Clock => clock;
        internal SkillRankData? SkillPreview(GrowthSkill slot) =>
            demolition?.Preview(slot)?.Rank ?? support?.SkillPreview(slot) ?? logistics?.SupplyPreview(slot) ??
            (slot == GrowthSkill.R ? vitals?.UltimatePreview() : null);
        internal int MaximumHealth => demolition?.MaximumHealth ?? vitals?.MaximumHealth ?? support?.MaximumHealth ?? logistics?.MaximumHealth ??
            (baseline.Health + Progression.CapacityBonus(GrowthAttribute.Health) + TraitHealthCapacity +
                (UsesBasicResources && healthUntil > clock ? (int)HealthEnhancer.Magnitude : 0));
        internal int MaximumEnergy => demolition?.MaximumEnergy ?? vitals?.MaximumEnergy ?? support?.MaximumEnergy ?? logistics?.MaximumEnergy ??
            (baseline.Energy + Progression.CapacityBonus(GrowthAttribute.Energy) + TraitEnergyCapacity + (UsesBasicResources
                ? Inventory.EnergyPackBonuses.Capacity +
                    ClassSkills.TrainingEnergyCapacity(Member.RoleId, Progression.SkillRank(GrowthSkill.Training)) : 0));
        internal double Health => demolition?.Health ?? vitals?.Health ?? support?.Health ?? logistics?.Health ?? legacyHealth ?? MaximumHealth;
        internal double Energy => demolition?.Energy ?? vitals?.Energy ?? support?.Energy ?? logistics?.Energy ?? legacyEnergy ?? MaximumEnergy;
        internal float Move => UnitInventory.ApplyLoad(MovementWithMedicSupport +
            (mobilityUntil > clock ? MobilityEnhancer.Magnitude : 0) + EquippedArmorMove + MovementPracticeBonus,
            Inventory.ReserveCount, DevelopmentFallInjuryRemaining > 0 ? InjuryRules.LegSpeed : 1,
            blocked: false, reserveLimit: Inventory.ReserveLimit);
        private float MovementWithMedicSupport
        {
            get
            {
                float bonus = DevelopmentMedicMovement.Bonus + DevelopmentLeaderAura.Movement + DevelopmentTraitValue(CommonTrait.Physical, 1) + LastStandMove;
                return vitals?.MoveWithBonus(bonus) ?? ((demolition?.Move ?? support?.Move ??
                    (baseline.MoveStat + Progression.MovementBonus + VeteranMove + (ActiveQa21TrainingBonus?.move ?? 0))) + bonus);
            }
        }
        internal float StaminaCapacity => (Design?.Resources?.stamina ?? baseStamina) + (ActiveQa21TrainingBonus?.stamina ?? 0) + (developmentTraits?.StaminaCapacityBonus ?? 0) + (vitals?.StaminaBonus ?? support?.StaminaBonus ??
            (logistics != null ? (float?)logistics.VeteranBonus.Stamina : null) ??
            (ClassSkills.HasEliteTraining(Member.RoleId, Progression.SkillRank(GrowthSkill.Training)) ? ClassSkills.EliteStaminaBonus : 0f));
        internal float Stamina => navigation != null ? navigation.CheckpointStamina : StaminaCapacity;
        internal bool SupportsAttribute(GrowthAttribute attribute) => demolition != null ||
            ((vitals == null && support == null && logistics == null) && attribute is GrowthAttribute.Health or GrowthAttribute.Energy or GrowthAttribute.Mobility) ||
            (logistics != null && attribute is GrowthAttribute.Health or GrowthAttribute.Mobility);
        private float VeteranMove => logistics?.VeteranBonus.Move ??
            (ClassSkills.HasEliteTraining(Member.RoleId, Progression.SkillRank(GrowthSkill.Training)) ? ClassSkills.EliteMoveBonus : 0);

        internal DevelopmentRosterMember(SquadFormation.Member member, DevelopmentRole design, float baseStamina,
            MatchGrowthPolicy? growth = null)
        {
            Member = member;
            Design = design;
            this.baseStamina = baseStamina;
            Progression = MatchCoreRules.NewProgression(growth);
            switch (member.RoleId)
            {
                case DevelopmentRoleCatalog.LogisticsRoleId: logistics = new DevelopmentLogistics(Progression); break;
                case "pyro-specialist":
                case "bio-enhanced-operative": vitals = new DevelopmentVitals(member.RoleId, Progression, 0); break;
                case "designated-marksman":
                case "advanced-weapons-specialist":
                case "infiltration-specialist": support = new DevelopmentSupportState(member.RoleId, Progression, 0); break;
                case DevelopmentDemolition.RoleId: demolition = new DevelopmentDemolition(Progression, 0); break;
            }
            baseline = design?.TrainingBaseStats ?? MatchCoreRules.ForRole(member.RoleId);
            SetTrainingInventory(logistics?.Inventory ?? UnitInventory.CreateDevelopmentPack(member.RoleId));
        }

        private DevelopmentTrainingBonus ActiveQa21TrainingBonus => Design?.TrainingBonusAt(Progression.SkillRank(GrowthSkill.Training));

        private AutoGrowth autoGrowth;
        internal AutoGrowth Growth => autoGrowth ??= CreateGrowth(null);

        private AutoGrowth CreateGrowth(GrowthPlan plan, bool[] spentAp = null, bool[] spentSp = null) =>
            new(plan, Progression, (skill, choice) => skill ? InvestSkill((GrowthSkill)choice) : InvestAttribute((GrowthAttribute)choice),
                spentAp, spentSp, (skill, choice) => skill
                    ? CheckSkillInvestment((GrowthSkill)choice)
                    : SupportsAttribute((GrowthAttribute)choice)
                        ? Progression.CheckAttribute((GrowthAttribute)choice, Progression.AttributeRank((GrowthAttribute)choice))
                        : InvestmentResult.Inactive);

        internal InvestmentResult Invest(GrowthAttribute attribute)
        {
            var result = InvestAttribute(attribute);
            if (result == InvestmentResult.Applied) Growth.RecordManual(false, (int)attribute);
            return result;
        }

        internal InvestmentResult Invest(GrowthSkill slot)
        {
            var result = InvestSkill(slot);
            if (result == InvestmentResult.Applied) Growth.RecordManual(true, (int)slot);
            return result;
        }

        private InvestmentResult InvestAttribute(GrowthAttribute attribute)
        {
            if (!SupportsAttribute(attribute)) return InvestmentResult.Inactive;
            int rank = Progression.AttributeRank(attribute);
            if (demolition != null) return demolition.InvestAttribute(attribute, rank, clock);
            var result = Progression.InvestAttribute(attribute, rank);
            if (result == InvestmentResult.Applied)
            {
                if (attribute == GrowthAttribute.Health)
                {
                    logistics?.ApplyHealthInvestment();
                    if (UsesBasicResources && legacyHealth is > 0)
                        RestoreDevelopmentHealth(Progression.AttributeGrowth.healthCapacityPerRank);
                }
                if (attribute == GrowthAttribute.Energy && UsesBasicResources && legacyEnergy.HasValue)
                    RestoreDevelopmentEnergy(Progression.AttributeGrowth.energyCapacityPerRank);
                Progression.PublishInvestment();
            }
            return result;
        }

        internal InvestmentResult CheckSkillInvestment(GrowthSkill slot)
        {
            if (!SupportsSkillInvestment(slot)) return InvestmentResult.Inactive;
            return Progression.CheckSkill(slot, Progression.SkillRank(slot));
        }

        private bool SupportsSkillInvestment(GrowthSkill slot) => Design?.Qa21SourceOnly != true ||
            (Design.SupportsQa21Slot(slot) &&
                (slot != GrowthSkill.Training || Progression.SkillRank(slot) < Design.Qa21TrainingRankLimit));

        private InvestmentResult InvestSkill(GrowthSkill slot)
        {
            if (!SupportsSkillInvestment(slot)) return InvestmentResult.Inactive;
            int rank = Progression.SkillRank(slot);
            var result = demolition != null ? demolition.InvestSkill(slot, rank, clock) : Progression.InvestSkill(slot, rank);
            if (result == InvestmentResult.Applied && slot == GrowthSkill.Training && ShieldCapacityBonus > 0)
                RefreshDevelopmentEquipment();
            return result;
        }

        internal void Advance(double seconds, double uavRecovery = 0)
        {
            double next = clock + seconds;
            if (healthUntil > clock && healthUntil <= next)
            {
                AdvanceResources(healthUntil - clock, uavRecovery);
                healthUntil = 0;
                SetHealthEnhancement(0);
            }
            AdvanceResources(next - clock, uavRecovery);
            if (Inventory.IsUsing) ItemUseResult = Inventory.FinishDevelopmentUse(clock, ApplyDevelopmentItem);
            ApplyNavigationStats();
        }

        private void AdvanceResources(double seconds, double uavRecovery)
        {
            double medicalRecovery = medicalWindow.RecoveryDuring(clock, clock + seconds, medicalRecoveryTuning.duration, medicalRecoveryTuning.rate);
            var aura = DevelopmentLeaderAura;
            double supportRecovery = MedicRecoveryThrough(seconds) + LastStandRecovery(seconds) +
                (aura.HealthRecovery + DevelopmentTraitValue(CommonTrait.SteelHeart, 2)) * seconds;
            AdvanceSourceBuff(seconds);
            clock += seconds;
            double auraRecovery = Math.Max(aura.EnergyRecovery, uavRecovery);
            AdvanceLegacySupport(seconds, auraRecovery + DevelopmentTraitValue(CommonTrait.EnergyCirculation, 0));
            logistics?.RecoverResources(seconds, auraRecovery);
            vitals?.AdvanceTo(clock, auraRecovery);
            support?.AdvanceTo(clock, auraRecovery);
            demolition?.AdvanceTo(clock, auraRecovery);
            if (Health > 0 && (medicalRecovery > 0 || supportRecovery > 0))
                RestoreDevelopmentHealth(medicalRecovery + supportRecovery);
            if (Health > 0 && armorShield.Current < armorShield.Maximum) armorShield.Recover(clock, seconds);
            AdvanceDevelopmentInjuries();
            if (Health <= 0) ClearReceivedMedicEffects();
            ObserveDevelopmentTraitHealth();
        }

        internal void BindNavigation(UnitNavigation value)
        {
            navigation = value;
            lastWalkSpeed = lastStaminaCapacity = float.NaN;
            ApplyNavigationStats();
        }

        internal void ApplyNavigationStats()
        {
            if (navigation == null) return;
            navigation.SetDevelopmentActionLocked(DevelopmentActionLocked);
            navigation.DevelopmentStaminaRecovery = DevelopmentTraitValue(CommonTrait.LongMarch, 1);
            navigation.DevelopmentWeatherResistance = developmentTraits?.WeatherResistance ?? 0;
            float speed = Move * Map01Layout.MetersPerSecondPerStat;
            if (speed != lastWalkSpeed)
            {
                navigation.SetWalkSpeed(speed);
                lastWalkSpeed = speed;
            }
            float maximum = StaminaCapacity;
            if (maximum != lastStaminaCapacity)
            {
                navigation.SetStaminaBonus(maximum - baseStamina);
                lastStaminaCapacity = maximum;
            }
        }

    }
}
