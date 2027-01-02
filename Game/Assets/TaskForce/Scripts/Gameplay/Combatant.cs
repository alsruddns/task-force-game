using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public enum Order { Stop, Hold, Attack, Hunt, Move }

    public sealed partial class Combatant : MonoBehaviour
    {
        public int Maximum => MaximumWithHealthEnhancement(Buff(ItemEffect.HealthUp));
        private int MaximumWithHealthEnhancement(float healthBonus) => roleStats.HasValue
            ? VitalMaximum(roleStats.Value.Health, GrowthAttribute.Health,
                externalHealth + (traits?.HealthCapacityBonus ?? 0) + (int)(healthBonus + Passive(ItemEffect.VitalModule)), 1)
            : miniBossHealth > 0 ? miniBossHealth : Monster != null ? creatureHealthMaximum : stats.health;
        public int MaximumEnergy => roleStats.HasValue
            ? VitalMaximum(roleStats.Value.Energy, GrowthAttribute.Energy,
                externalEnergy + (traits?.EnergyCapacityBonus ?? 0) + (int)Passive(ItemEffect.VitalModule) +
                    (squadMember?.Inventory?.EnergyPackBonuses.Capacity ?? 0) +
                    (squadMember?.Inventory?.CatalogPassives.EnergyCapacity ?? 0) +
                    MatchCoreRules.RuntimeTrainingEnergyCapacity(ClassRole, ClassRank(GrowthSkill.Q), ClassRank(GrowthSkill.Training)), 0) : 0;
        private UnitProgression progression;
        private int externalHealth, externalEnergy;

        private int VitalMaximum(int baseline, GrowthAttribute attribute, int external, int minimum) =>
            (int)System.Math.Clamp((long)baseline + (progression?.CapacityBonus(attribute) ?? 0) + external,
                minimum, int.MaxValue);

        private int AttributeRank(GrowthAttribute attribute) => progression?.AttributeRank(attribute) ?? 0;
        private (double HealthRecovery, double EnergyRecovery, float Move, int EnergyCapacity) RolePassives =>
            MatchCoreRules.RolePassiveStats(ClassRole, ClassRank(GrowthSkill.Q), ClassRank(GrowthSkill.Training));

        private double IsolatedTrainingEnergyRecovery =>
            ClassRole == DevelopmentRoleCatalog.ElectronicWarfareRoleId && encounter?.IsolatedRoleRoster == true
                ? MatchCoreRules.ElectronicWarfareEnergyRecovery(ClassRank(GrowthSkill.Training)) : 0;

        internal LeaderAura ActiveLeaderAura => roleStats.HasValue && EligibleForSupport ? encounter.AuraFor(this) : default;
        internal double LeaderCriticalChanceStatBonus => ActiveLeaderAura.CriticalChanceStatBonus;
        internal int LeaderMagazineCapacityStatBonus => ActiveLeaderAura.MagazineCapacityStatBonus;
        internal int VirtualMagazineCapacityStat => InventoryDisplayCapacity + LeaderMagazineCapacityStatBonus;
        internal double LeadershipSkillDamageMultiplier => 1d + ActiveLeaderAura.SkillDamage;

        internal double ReceivedEnergyAuraAt(double now) => EligibleForSupport && isActiveAndEnabled
            ? System.Math.Max(ActiveLeaderAura.EnergyRecovery, encounter.StaticSupportEnergyRecoveryAt(squadMember, now)) : 0;

        internal bool NaturalEnergyRecoveryBlocked => encounter?.SuppressesNaturalEnergyRecoveryForRepair(this) == true;

        internal double RecoveryRate(GrowthAttribute attribute, double? through = null)
        {
            if (attribute == GrowthAttribute.Energy && NaturalEnergyRecoveryBlocked) return 0;
            if (attribute != GrowthAttribute.Health)
                return RecoveryRateWithoutMedicalKit(attribute) + ReceivedEnergyAuraAt(through ?? Time.timeAsDouble);
            double now = Time.timeAsDouble;
            double bio = bioRecoveryWindow.IsActive(now) ? bioRecoveryRate : 0;
            return NaturalHealthRecoveryBlocked ? bio :
                bio + RecoveryRateWithoutMedicalKit(attribute) + MedicRecoveryAt(now).Rate + MedicalKitRecoveryAt(now) +
                (encounter?.CampfireRecoveryAt(transform.position, now) ?? 0) + (traits?.LastStandRecoveryRate(now) ?? 0);
        }

        private double RecoveryRateWithoutMedicalKit(GrowthAttribute attribute, float? infirmaryRate = null) =>
            (encounter?.MatchNaturalRecovery.PerSecond(attribute) ?? MatchCoreRules.RecoveryPerSecond) +
            (progression?.RecoveryBonus(attribute) ?? 0) +
            (attribute == GrowthAttribute.Energy
                ? (squadMember?.Inventory?.EnergyPackBonuses.Recovery ?? 0) +
                    (squadMember?.Inventory?.CatalogPassives.EnergyRecovery ?? 0) +
                    ClassSkills.RecoveryBonus(ClassRole, ClassRank(GrowthSkill.Training)) +
                    RolePassives.EnergyRecovery + IsolatedTrainingEnergyRecovery +
                    (traits?.EquippedBalanceValue(CommonTrait.EnergyCirculation, 0) ?? 0)
                : ActiveLeaderAura.HealthRecovery + RolePassives.HealthRecovery +
                    (traits?.EquippedBalanceValue(CommonTrait.SteelHeart, 2) ?? 0) +
                    (infirmaryRate ?? encounter?.InstallationRecoveryAt(InstallationKind.FieldInfirmary, transform.position, Time.timeAsDouble) ?? 0));

        internal float RestSiteRecovery => CanReceiveMatchEffects
            ? encounter?.InstallationRecoveryAt(InstallationKind.RestSite, transform.position, Time.timeAsDouble) ?? 0 : 0;

        public double Shield => shield.Current;
        public double MaximumShield => shield.Maximum;
        internal MonsterDefinition Monster { get; private set; }
        private MonsterMana monsterMana;
        private int creatureHealthMaximum;
        internal (double Current, int Maximum) MonsterManaStatus => Alive && Enemy
            ? (monsterMana.Current, monsterMana.Profile.Maximum) : default;

        internal void AdvanceMonsterMana(double gameSeconds)
        {
            if (Enemy && CanReceiveMatchEffects && Time.timeScale > 0) monsterMana.Recover(gameSeconds);
        }

        internal bool TryReduceMonsterMana(double amount) =>
            Enemy && Monster != null && CanReceiveMatchEffects && monsterMana.TryReduce(amount);

        internal bool CanSpendMonsterMana => monsterMana.CanSpend;
        internal bool TrySpendMonsterMana() => monsterMana.TrySpend();
        internal string SizeTypeId => Monster == null ? stats.sizeTypeId : Monster.SizeTypeId;
        internal string DefenseTypeId => Monster == null ? stats.defenseTypeId : Monster.DefenseTypeId;
        private float EnemySpeed => Monster?.Speed ?? encounter.Config.speed;
        private CombatArmor armor;
        private CombatShield shield;

        private ItemDefinition EquippedArmor => squadMember?.Inventory?.At(UnitInventory.ArmorSlot)?.Definition;
        internal bool ReceivesLeaderDefense(LeaderAura aura) =>
            aura.Defense > 0 && aura.Defense >= Buff(ItemEffect.Guard);

        internal double Defense => roleStats.HasValue
            ? GrowthInvestment.BaseDefense + AttributeRank(GrowthAttribute.Defense) * GrowthInvestment.DefensePerRank +
                (EquippedArmor?.Armor.Defense ?? 0) + Mathf.Max(Buff(ItemEffect.Guard), ActiveLeaderAura.Defense) : Monster?.Defense ?? armor?.defense ?? 0;
        internal float CriticalDefense => roleStats.HasValue ? EquippedArmor?.Armor.CriticalDefense ?? 0 : Monster?.CriticalDefense ?? armor?.criticalDefense ?? 0;
        private float FixedAreaReduction => roleStats.HasValue
            ? EquippedArmor?.Armor.FixedAreaReduction ?? 0 : armor?.fixedAreaReduction ?? 0;

        internal (double Accuracy, double Critical, double CriticalDamage) MarksmanshipBonuses =>
            ClassSkills.Marksmanship(ClassRole, ClassRank(GrowthSkill.Q));
        internal int MarksmanshipRank => ClassRank(GrowthSkill.Q);
        internal bool AtNight => encounter?.PlayerCombatAtNight == true;
        internal double NightVisionCriticalBonus =>
            Passive(ItemEffect.NightVision) > 0 ? EquipmentContent.NightVisionCritical : 0;

        internal float SquadObjectivePowerMultiplier => roleStats.HasValue && EligibleForSupport
            ? encounter.ResearchPowerMultiplier : 1;

        internal AttackProfile AttackProfile
        {
            get
            {
                var attack = Monster?.Attack ?? stats.Attack;
                var weapon = PrimaryItem?.Definition.Weapon;
                var training = roleStats.HasValue ? MarksmanshipBonuses : default;
                var aura = ActiveLeaderAura;
                float instinct = traits?.CombatInstinctBonus(Time.timeAsDouble) ?? 0;
                float multiplier = (1 + Mathf.Max(ActiveFirepowerBonus, Mathf.Max(aura.BasicDamage, instinct))) *
                    SquadObjectivePowerMultiplier;
                return !roleStats.HasValue ? attack : new AttackProfile((weapon?.Minimum ?? attack.Minimum) * multiplier,
                    (weapon?.Maximum ?? attack.Maximum) * multiplier,
                    GrowthInvestment.AccuracyAt(AttributeRank(GrowthAttribute.Accuracy), AtNight) + training.Accuracy - AccuracyPenalty +
                        (encounter.Weather?.Accuracy ?? 0),
                    EffectiveCriticalChanceAt(Time.timeAsDouble),
                    GrowthInvestment.CriticalDamageAt(AttributeRank(GrowthAttribute.CriticalDamage)) + training.CriticalDamage + aura.CriticalDamage);
            }
        }

        internal double EffectiveCriticalChanceAt(double now) => System.Math.Clamp(
            GrowthInvestment.CriticalChanceAt(AttributeRank(GrowthAttribute.CriticalChance)) +
            (PrimaryItem?.PartBonuses.Critical ?? 0) + MarksmanshipBonuses.Critical +
            ActiveLeaderAura.CriticalChance + NightVisionCriticalBonus + MarksmanMastery.Critical +
            (traits?.EquippedBalanceValue(CommonTrait.Marksman, 0) ?? 0) / 100d +
            ReceivedMarksmanAuraAt(now), 0, 1);

        internal double BasicAttackStatBonus
        {
            get
            {
                var passive = ClassSkills.Resolve(ClassRole, GrowthSkill.Q);
                return passive?.Passive == true && passive.TryGetRank(ClassRank(GrowthSkill.Q), out var rank)
                    ? rank.AttackBonus : 0;
            }
        }

        internal (double Minimum, double Maximum) BasicAttackStat
        {
            get
            {
                var profile = AttackProfile;
                double multiplier = 1 + BasicAttackStatBonus;
                return (profile.Minimum * multiplier, profile.Maximum * multiplier);
            }
        }

        internal float StatusReduction => AttributeRank(GrowthAttribute.Defense) * GrowthInvestment.StatusReductionPerRank;

        internal float WalkSpeed => CalculateWalkSpeed(0);
        internal float WalkSpeedAfterMobilityInvestment(float increase) => CalculateWalkSpeed(0, increase);

        internal float WalkSpeedIntoWind(float normalSpeed, Vector3 travel)
        {
            if (squadMember == null || !CanReceiveMatchEffects) return normalSpeed;
            float penalty = encounter?.Wind?.MovementPenalty(travel) ?? 0;
            return penalty == 0 ? normalSpeed : normalSpeed + (CalculateWalkSpeed(penalty) - WalkSpeed);
        }

        private float CalculateWalkSpeed(float penalty, float increase = 0) => UnitInventory.ApplyLoad(
            roleStats.GetValueOrDefault().MoveStat +
                (progression?.MovementBonus ?? 0) + increase +
                VeteranMoveBonus + RolePassives.Move + isolatedLeaderMovement +
                (EquippedArmor?.Armor.MoveStat ?? 0) + (squadMember?.Inventory?.FrameMovementBonus ?? 0) +
                (EquippedCatalogStats?.Move ?? 0) + Buff(ItemEffect.Mobility) + stimulant.MovementBonus +
                (traits?.EquippedBalanceValue(CommonTrait.Physical, 1) ?? 0) +
                (traits?.LastStandMove(Time.timeAsDouble) ?? 0) +
                MapEnvironmentTime.MovementAdjustment(encounter?.Weather?.Movement ?? 0, penalty,
                    traits?.WeatherResistance ?? 0) -
                (titanSlowUntil > 0 ? Map01MonsterDesignCatalog.TitanSlowPenalty : 0),
            squadMember?.Inventory?.ReserveCount ?? 0, (HasInjury(Injury.LegFracture) ? InjuryRules.LegSpeed : 1) *
                (BioProtectionActive ? ActiveBioProtection.moveMultiplier : 1), ActionBlocked,
            squadMember?.Inventory?.ReserveLimit ?? UnitInventory.StandardReserveLimit) *
            MovementStatConversion * (1 - terrainContaminationSlow);
        internal float MovementStatConversion => encounter?.WalkingMetersPerSecondPerStat ?? Map01Layout.MetersPerSecondPerStat;
        internal float SprintCost => HasInjury(Injury.Minor) ? InjuryRules.MinorSprintCost : 1;
        internal bool ActionBlocked => HasInjury(Injury.Critical) || GameActionLockRemaining(Time.timeAsDouble) > 0;
        internal bool CanSprintOrJump => !ActionBlocked && navigation?.OccupiedStation == null && !HasInjury(Injury.LegFracture);
        internal bool CanReceiveMatchEffects => Alive && squadMember?.HasExtracted != true && encounter?.MatchEnded != true;
        internal bool CanUseSkill => CanReceiveMatchEffects && !ActionBlocked;
        internal bool ActiveSkillSuppressed => encounter?.ActiveSkillSuppressedAt(transform.position) == true;
        private float carriedNightVision;
        internal float NightVisionSightBonus => AtNight && !HasInjury(Injury.Concussion) ? Passive(ItemEffect.NightVision) : 0;
        internal float SightRange(float baseline, bool nightExploration = false) =>
            HasInjury(Injury.Concussion) ? InjuryRules.ConcussionVisionMeters :
                Mathf.Max(0, baseline + ActiveLeaderAura.Sight + NightVisionSightBonus +
                    (nightExploration ? traits?.NightExplorationSight ?? 0 : 0));
        private float AccuracyPenalty => (HasInjury(Injury.ArmFracture) ? InjuryRules.ArmAccuracyPenalty : 0) +
            (HasInjury(Injury.Concussion) ? InjuryRules.ConcussionAccuracyPenalty : 0);
        internal float AttackInterval => Mathf.Max(.1f, ((PrimaryItem?.Definition.Weapon?.Interval ?? Monster?.AttackInterval ?? stats.interval) -
            stimulant.IntervalReduction) * (HasInjury(Injury.ArmFracture) ? InjuryRules.ArmInterval : 1));

        private bool CanInvest => Alive && progression != null && squadMember?.IsTemporaryRescueMember != true &&
            encounter.WaveDemo?.Status.Phase != WavePhase.Cleared && !GetComponent<SquadUnit>().HasExtracted;

        internal InvestmentResult CheckSkillInvestment(GrowthSkill skill, int expectedRank)
        {
            if (!CanInvest) return InvestmentResult.Inactive;
            return ClassSkills.CanInvestSlot(ClassRole, skill)
                ? progression.CheckSkill(skill, expectedRank) : InvestmentResult.InvalidTarget;
        }

        internal AutoGrowth CreateAutoGrowth(GrowthPlan plan, SquadMemberCheckpoint restored = null) =>
            new(plan, progression, (skill, choice) => skill
                ? InvestSkill((GrowthSkill)choice, progression.SkillRank((GrowthSkill)choice))
                : InvestAttribute((GrowthAttribute)choice, progression.AttributeRank((GrowthAttribute)choice)),
                restored?.spentAp, restored?.spentSp, (skill, choice) => skill
                    ? CheckSkillInvestment((GrowthSkill)choice, progression.SkillRank((GrowthSkill)choice))
                    : progression.CheckAttribute((GrowthAttribute)choice,
                        progression.AttributeRank((GrowthAttribute)choice)));

        internal InvestmentResult InvestSkill(GrowthSkill skill, int expectedRank)
        {
            var availability = CheckSkillInvestment(skill, expectedRank);
            if (availability != InvestmentResult.Applied) return availability;
            var result = progression.InvestSkill(skill, expectedRank);
            if (result == InvestmentResult.Applied && skill == GrowthSkill.Q && ClassRole == MatchCoreRules.InfiltrationSpecialistId)
                navigation.SetWalkSpeed(WalkSpeed);
            return result;
        }

        internal InvestmentResult InvestAttribute(GrowthAttribute attribute, int expectedRank)
        {
            if (!CanInvest) return InvestmentResult.Inactive;
            var result = progression.InvestAttribute(attribute, expectedRank);
            if (result != InvestmentResult.Applied) return result;
            switch (attribute)
            {
                case GrowthAttribute.Health:
                    health = System.Math.Min(Maximum, health + progression.AttributeGrowth.CapacityPerRank(attribute));
                    break;
                case GrowthAttribute.Energy:
                    Energy = System.Math.Min(MaximumEnergy, Energy + progression.AttributeGrowth.CapacityPerRank(attribute));
                    break;
                case GrowthAttribute.Mobility:
                    navigation.SetWalkSpeed(WalkSpeed);
                    break;
            }
            progression.PublishInvestment();
            if (attribute == GrowthAttribute.Health || attribute == GrowthAttribute.Energy) HealthChanged?.Invoke();
            return result;
        }

        internal void SetExternalVitalModifiers(int maximumHealth, int maximumEnergy)
        {
            if (!roleStats.HasValue) return;
            externalHealth = maximumHealth;
            externalEnergy = maximumEnergy;
            health = System.Math.Min(Maximum, health);
            Energy = System.Math.Min(MaximumEnergy, Energy);
            HealthChanged?.Invoke();
        }
        public double CurrentHealth => health;
        public double Energy { get; private set; }
        internal int MonsterGrade => Monster?.Grade ?? stats.monsterGrade;
        private MatchCoreRules.RoleStats? roleStats;
        private double health;
        public bool IsMiniBoss => miniBossHealth > 0;
        private int miniBossHealth;
        public int Health => (int)System.Math.Ceiling(health);
        public Combatant Target { get; private set; }
        public Order Current { get; private set; }
        private bool explicitlyStopped;

        internal static bool IsExplicitStopAfterOrder(Order order, bool wasExplicitlyStopped, bool playerIssued) =>
            order == Order.Stop && (playerIssued || wasExplicitlyStopped);

        internal static bool AllowsDefaultActionForOrder(Order order, bool stopped, bool ordinaryActionAvailable) =>
            !stopped && (order == Order.Hold || (ordinaryActionAvailable && order != Order.Attack));
        public bool Enemy => navigation == null;
        public bool Alive => Health > 0 && isActiveAndEnabled;
        public int Requests { get; private set; }
        public bool IsProne { get; private set; }
        private const float PrototypeAttackMetersPerUnit = 10;
        public float AttackRange
        {
            get
            {
                var range = encounter.Config.riflemanRange;
                float baseline = PrimaryItem?.Definition.Weapon is WeaponStats weapon
                    ? weapon.Range + (hasRiflemanRange && IsProne ? range.proneBonus * PrototypeAttackMetersPerUnit : 0)
                    : range.Resolve(hasRiflemanRange, IsProne, stats.range);
                return Mathf.Max(0, baseline + ((MountedPart(PartClass.Optic)?.Range ?? 0) -
                    (HasInjury(Injury.ArmFracture) ? InjuryRules.ArmRangePenaltyMeters : 0)) /
                    (roleStats.HasValue || Monster != null ? 1 : PrototypeAttackMetersPerUnit));
            }
        }
        private bool hasRiflemanRange;

        internal event System.Action HealthChanged;
        internal event System.Action InfectionChanged;
        private InfectionState infection;
        private bool wasInfected;
        private InjuryState injuries;
        private SquadUnit squadMember;
        internal bool UsesInjuries => injuries != null;
        internal bool HasInjury(Injury injury) => injuries?.Has(injury) == true;
        internal double InjuryRemaining(Injury injury) => injuries?.Remaining(injury, Time.timeAsDouble) ?? 0;
        internal bool IsInfected => Alive && (UsesInjuries
            ? (HasInjury(Injury.Infection) || HasInjury(Injury.AdvancedInfection)) : infection.ActiveAt(Time.timeAsDouble));
        internal event System.Action<Combatant, int> Defeated;
        private readonly DefeatReward reward = new();

        private Encounter encounter;
        private UnitNavigation navigation;
        private NavMeshAgent agent;
        private CombatSettings.Stats stats;
        internal bool UsesDirectCreatureMovement => Monster?.CanSpawnDirectWave == true;
        private CreatureNavigation creatureNavigation;
        private float nextHit, nextPath, nextHoldScan;
        private int generation, targetGeneration;
        private int obstacles;

        internal void Initialize(Encounter owner, UnitNavigation movement, int bossHealth = 0, MonsterDefinition monster = null,
            bool restoringAutomaticRecovery = false, bool isolatedRoleFixture = false)
        {
            if (isolatedRoleFixture && !owner.AllowsIsolatedRoleFixtures)
                throw new System.InvalidOperationException("Pre-release roles require an isolated test match.");
            encounter = owner;
            obstacles = LayerMask.GetMask("Obstacle");
            navigation = movement;
            agent = GetComponent<NavMeshAgent>();
            stats = Enemy ? owner.Config.infected : owner.Config.soldier;
            Monster = Enemy ? monster : null;
            creatureHealthMaximum = Monster?.Health ?? 0;
            monsterMana = new MonsterMana(Monster?.ManaProfile ?? default);
            StealthDetectionRadius = Enemy ? Monster?.ConcealmentRevealRadius ?? stats.stealthDetectionRadius : 0;
            creatureNavigation = Enemy ? GetComponent<CreatureNavigation>() : null;
            squadMember = Enemy ? null : GetComponent<SquadUnit>();
            roleStats = !Enemy && owner.CoreMatch
                ? MatchCoreRules.ForRuntimeRole(squadMember.DeploymentMember?.RoleId, isolatedRoleFixture) : null;
            progression = roleStats.HasValue ? squadMember.Progression : null;
            var deployment = squadMember?.DeploymentMember;
            traits = roleStats.HasValue
                ? new TraitRun(deployment?.TraitAt(0) ?? CommonTrait.None, deployment?.TraitAt(1) ?? CommonTrait.None)
                : null;
            ApplyTraitProgressionBonuses();
            trainingRank = ClassRank(GrowthSkill.Training);
            isolatedLeaderMovement = 0;
            if (roleStats.HasValue)
            {
                if (owner.IsolatedRoleRoster && !ClassSkills.HasMapAreaTraining(ClassRole) &&
                    MatchCoreRules.FindPreReleaseRole(ClassRole) is { ElitePrerequisitePending: true } design)
                    progression.SetTrainingInvestmentLimit(design.Qa21TrainingRankLimit);
                squadMember.InitializeSkills(this);
                progression.Changed += RefreshTrainingStats;
                navigation.SetStaminaPolicy(owner.MatchStamina);
                RefreshStaminaCapacity();
                navigation.ResetStamina();
            }
            injuries = roleStats.HasValue ? new InjuryState() : null;
            if (navigation != null) navigation.BindCombatant(this);
            externalHealth = externalEnergy = 0;
            itemBuffs.Clear();
            ClearStimulant();
            ClearIsolatedVitalEffects();
            medicRecovery = null;
            ClearRadioNetwork();
            ClearCombatPassives();
            ClearReconStealth();
            itemRadarEnabled = machineSecondaryHealthEnabled = false;
            if (roleStats.HasValue) navigation.SetWalkSpeed(WalkSpeed);
            hasRiflemanRange = !Enemy && owner.Config.riflemanRange.AppliesTo(GetComponent<SquadUnit>().DeploymentMember?.RoleId);
            infection.Clear();
            wasInfected = false;
            IsProne = false;
            generation++;
            ClearRoaming();
            ClearWavePursuit();
            creatureLeapReadyAt = creatureLeapRetryAt = 0;
            if (Enemy)
            {
                WorldEntityId = System.Guid.NewGuid();
                SpawnWave = 0;
                SpawnPointId = null;
                SilenceEventSequence = 0;
                HiveSummonOwnerId = System.Guid.Empty;
                HiveSummonDueAt = null;
                reward.BeginLife(generation);
            }
            miniBossHealth = Enemy ? bossHealth : 0;
            health = Maximum;
            Energy = MaximumEnergy;
            armor = roleStats.HasValue || Monster != null ? null : stats.armor;
            shield.Reset(roleStats.HasValue ? TrainedShieldCapacity : armor?.shield ?? 0);
            if (roleStats.HasValue && squadMember.Inventory != null)
            {
                carriedNightVision = Passive(ItemEffect.NightVision);
                squadMember.Inventory.EquipmentChanged += RefreshEquipment;
                squadMember.Inventory.Changed += OnSquadInventoryChanged;
            }
            nextHit = nextPath = Requests = 0;
            explicitlyStopped = false;
            ApplyOrder(Enemy && !UsesDirectCreatureMovement && Monster?.CanSpawnSpecialEvent != true &&
                Monster?.CanSpawnFixedTree != true ? Order.Hunt : Order.Stop,
                null, replaceSkillOrders: true,
                preserveAutomaticRecovery: restoringAutomaticRecovery);
            InitializeCreatureVisibility(Time.timeAsDouble);
        }

        private void OnSquadInventoryChanged()
        {
            float sight = Passive(ItemEffect.NightVision);
            if (sight != carriedNightVision)
            {
                carriedNightVision = sight;
                if (AtNight) encounter.InvalidateCarriedSight();
            }
            RefreshInventoryWalkSpeed();
            if (Energy > MaximumEnergy)
            {
                Energy = MaximumEnergy;
                HealthChanged?.Invoke();
            }
            encounter.ObserveEncyclopediaInventory(squadMember.Inventory);
        }

        internal bool ToggleProne()
        {
            if (Enemy || !Alive || ActionBlocked) return false;
            IsProne = !IsProne;
            if (IsProne) navigation.CancelSprint();
            return true;
        }

        internal void ToggleSprint()
        {
            if (!Enemy && Alive && !IsProne && CanSprintOrJump) navigation.ToggleSprint();
        }

        private void Halt()
        {
            if (navigation != null) navigation.Stop();
            else if (UsesDirectCreatureMovement) creatureNavigation.StopDirect();
            else if (agent != null && agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
        }

        public void SetOrder(Order order, Combatant target = null) => ApplyOrder(order, target, replaceSkillOrders: true);

        internal bool OrdinaryTravelInProgress => Current == Order.Move &&
            squadMember?.Navigation is { HasDestination: true, AutomaticPickupTravel: true };

        internal void ApplyOrder(Order order, Combatant target, bool replaceSkillOrders = false,
            bool preserveAutomaticRecovery = false, bool ordinaryTravel = false, bool playerIssued = false)
        {
            if (!Alive || (squadMember?.IsTemporaryRescueMember == true && order is not (Order.Stop or Order.Move)) ||
                (order != Order.Stop && (!CanUseSkill || Monster?.CanSpawnFixedTree == true ||
                (UsesDirectCreatureMovement && (order != Order.Hunt || SpawnWave <= 0)))) ||
                (Monster?.CanSpawnSpecialEvent == true && order is not (Order.Stop or Order.Move))) return;
            if (!Enemy && order == Order.Attack &&
                (target == null || !target.Enemy || !target.Alive || !InRange(target) || !encounter.IsSpotted(target)))
                return;
            squadMember?.SkillOrders?.MarkManualOrder();
            if (replaceSkillOrders)
            {
                squadMember?.SkillOrders?.Cancel(preserveSelfAid: ordinaryTravel);
                if (!Enemy)
                {
                    if (!ordinaryTravel) CancelMagazineAction();
                    encounter.CancelInstallationOrder(this, stopApproach: false);
                }
            }
            var inventory = squadMember?.Inventory;
            if (!preserveAutomaticRecovery || inventory?.AutomaticRecoveryPending == RecoveryItem.None)
                inventory?.CancelUse();
            if (order != Order.Move) Halt();
            else if (!ordinaryTravel) CancelMagazineAction();
            Current = order;
            explicitlyStopped = IsExplicitStopAfterOrder(order, explicitlyStopped, playerIssued);
            if (order != Order.Stop) RecordCreatureActivity(Time.timeAsDouble);
            Target = target;
            targetGeneration = target != null ? target.generation : 0;
            nextPath = 0;
            nextHoldScan = 0;
        }

        internal bool TryCureInfection(Combatant source = null)
        {
            if (!IsInfected) return false;
            if (UsesInjuries) return TreatInjuries(InjuryTreatment.InfectionCure, source);
            ClearInfection();
            return true;
        }

        internal void ReceiveEnemyHit(int amount)
        {
            if (!Enemy && amount > 0)
                ReceiveAttack(new AttackProfile(amount, amount), 1, 0, 0, 1, UnityEngine.Random.value, true);
        }

        private void Strike(Combatant target) =>
            Strike(target, UnityEngine.Random.value, UnityEngine.Random.value, UnityEngine.Random.value,
                UnityEngine.Random.value, UnityEngine.Random.value, Enemy ? 1 : UnityEngine.Random.value);

        internal DamageResult Strike(Combatant target, double hitRoll, double damageRoll, double criticalRoll,
            double statusRoll, double injuryDraw, double malfunctionRoll = 1)
        {
            double now = Time.timeAsDouble;
            if (!CanReceiveMatchEffects || target?.CanReceiveMatchEffects != true ||
                !TrySpendBasicAttackRound(malfunctionRoll, now)) return default;
            if (!Enemy && ClassRole == ClassSkills.Scout) lastReconAttack = Time.timeAsDouble;
            double affinity = Monster == null ? stats.AffinityAgainst(target.SizeTypeId, target.DefenseTypeId) : 1;
            var result = target.ReceiveAttack(AttackProfile, affinity, hitRoll, damageRoll, criticalRoll, statusRoll,
                Enemy && !target.Enemy, MonsterGrade, Monster == null ? stats.injuries : null, injuryDraw, Monster?.InjuryChance, source: this);
            ApplyRoleHitTraits(target, result, now);
            if (!Enemy && LoadedRounds == 0) BeginMagazineAction(MagazineAction.Reload, now, manual: false);
            return result;
        }

        internal DamageResult ReceiveAttack(AttackProfile attack, double affinity, double hitRoll, double damageRoll,
            double criticalRoll, double statusRoll, bool carriesInfection = false, int monsterGrade = 1,
            InjuryProfile injuryProfile = null, double injuryDraw = 0, double? gradeChance = null, Combatant source = null)
        {
            if (!CanReceiveMatchEffects) return default;
            var result = CombatDamage.Attack(attack, hitRoll, damageRoll, criticalRoll, affinity,
                Defense, CriticalDefense, Shield + TemporaryShield, health);
            result = ApplyDamage(result, source: source?.squadMember, origin: MatchDamageOrigin.Actor,
                primaryBasicResult: true);
            if (carriesInfection && result.HealthLoss > 0 && Alive && !Enemy)
            {
                if (UsesInjuries)
                {
                    var injury = encounter.RollInjury(monsterGrade, injuryProfile, statusRoll, injuryDraw, StatusReduction, gradeChance);
                    if (injury.HasValue) TryApplyInjury(injury.Value, Time.timeAsDouble);
                }
                else if (infection.TryApply(encounter.InfectionSettings, Time.timeAsDouble, statusRoll, StatusReduction))
                {
                    wasInfected = true;
                    InfectionChanged?.Invoke();
                }
            }
            ObserveTraitHealth(Time.timeAsDouble);
            return result;
        }

        internal bool TryApplyInjury(Injury injury, double now)
        {
            if (!CanReceiveMatchEffects || !UsesInjuries ||
                ((injury is Injury.Infection or Injury.AdvancedInfection) && ImmuneToGameInfection) ||
                !injuries.CanApply(injury) || traits?.TrySpend(CommonTrait.SurvivalInstinct, now) == true || !injuries.Apply(injury, now)) return false;
            RefreshInjuries();
            if (injury == Injury.Critical) encounter?.AnnounceAllyCritical(this);
            return true;
        }

        internal void ReceiveTornadoDamage(double amount)
        {
            if (!CanReceiveMatchEffects) return;
            var result = CombatDamage.Route(DamageKind.FixedArea, amount, Shield + TemporaryShield, health);
            ApplyDamage(result, classification: WeatherCycle.DamageClassification(WeatherKind.Tornado));
            ObserveTraitHealth(Time.timeAsDouble);
        }

        internal DamageResult ReceiveFixedAreaDamage(double amount, InstalledStructure installation = null)
        {
            if (!CanReceiveMatchEffects) return default;
            var result = CombatDamage.Route(DamageKind.FixedArea, amount, Shield + TemporaryShield, health,
                fixedAreaReduction: FixedAreaReduction);
            result = ApplyDamage(result, source: installation?.Owner, origin: installation != null
                ? MatchDamageOrigin.Installation : MatchDamageOrigin.Environment);
            ObserveTraitHealth(Time.timeAsDouble);
            return result;
        }

        private void RefreshEquipment()
        {
            CancelMagazineActionIfEquipmentChanged();
            shield.SetMaximum(TrainedShieldCapacity, Time.timeAsDouble);
            navigation.SetWalkSpeed(WalkSpeed);
            HealthChanged?.Invoke();
        }

        private void RefreshInventoryWalkSpeed()
        {
            health = System.Math.Min(health, Maximum);
            Energy = System.Math.Min(Energy, MaximumEnergy);
            navigation.SetWalkSpeed(WalkSpeed);
            HealthChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (progression != null) progression.Changed -= RefreshTrainingStats;
            if (squadMember != null && squadMember.Inventory != null)
            {
                squadMember.Inventory.EquipmentChanged -= RefreshEquipment;
                squadMember.Inventory.Changed -= OnSquadInventoryChanged;
            }
        }

        private void OnDisable()
        {
            ResetCreatureVisibility();
            ghillieRecovery = default;
            RestoreCreatureDisruption(default, 0);
            stunnedUntil = 0;
            healthVulnerability = healthVulnerabilityUntil = 0;
            traits?.ClearCombatInstinct();
            CancelMagazineAction();
            squadMember?.Inventory?.CancelUse();
            if (squadMember != null) encounter.CancelInstallationOrder(this);
            injuries?.Clear();
            ClearStimulant();
            ClearIsolatedVitalEffects();
            medicRecovery = null;
            ClearRadioNetwork();
            ClearCombatPassives();
            ClearReconStealth();
            itemRadarEnabled = machineSecondaryHealthEnabled = false;
            ClearInfection();
        }

        internal bool CanTreat(InjuryTreatment treatment) => Alive && injuries?.CanTreat(treatment) == true;

        internal bool TreatInjuries(InjuryTreatment treatment, Combatant source = null)
        {
            if (!CanReceiveMatchEffects || injuries == null) return false;
            int before = injuries.ActiveCount;
            if (!injuries.Treat(treatment)) return false;
            encounter.Statistics?.Support((source ?? this).squadMember, squadMember, conditions: before - injuries.ActiveCount);
            RefreshInjuries();
            return true;
        }

        private void RefreshInjuries()
        {
            navigation.SetWalkSpeed(WalkSpeed);
            if (!CanSprintOrJump) navigation.CancelSprint();
            if (ActionBlocked) SetOrder(Order.Stop);
            InfectionChanged?.Invoke();
        }

        internal void AdvanceInjuries(double now)
        {
            if (!Alive || injuries?.HasAny != true) return;
            var result = injuries.Advance(now);
            if (result.ExpiredCritical)
                ReceiveDirectHealthDamage(health, allowLastStand: false, origin: MatchDamageOrigin.Status);
            else
            {
                ReceiveDirectHealthDamage(result.Damage, origin: MatchDamageOrigin.Status, classification: result.Classification);
                if (Alive && result.Changed) RefreshInjuries();
            }
        }

        private void ClearInfection()
        {
            infection.Clear();
            if (!wasInfected) return;
            wasInfected = false;
            InfectionChanged?.Invoke();
        }

        internal bool TryHeal(int amount, Combatant source = null)
        {
            if (!CanReceiveMatchEffects || amount <= 0 || health >= Maximum) return false;
            double before = health;
            health = System.Math.Min(Maximum, health + amount);
            encounter.Statistics?.Support((source ?? this).squadMember, squadMember, hp: health - before);
            HealthChanged?.Invoke();
            return true;
        }

        public void Damage(int amount) => ReceiveDirectHealthDamage(amount);

        internal void ReceiveDirectHealthDamage(double amount, bool allowLastStand = true,
            MatchDamageOrigin origin = MatchDamageOrigin.Environment, GameDamageClassification classification = default,
            Combatant statusSource = null)
        {
            if (!CanReceiveMatchEffects) return;
            bool publishResonance = origin == MatchDamageOrigin.Status && statusSource != null &&
                statusSource.IsValidMonsterStatusTarget(this);
            var primaryId = WorldEntityId;
            var primaryPoint = transform.position;
            double beforeHealth = health;
            ApplyDamage(CombatDamage.Route(DamageKind.DirectHealth, amount, Shield, health), allowLastStand,
                origin: origin, classification: classification, bypassBioProtection: true);
            ObserveTraitHealth(Time.timeAsDouble);
            if (publishResonance)
                statusSource.ApplyResonanceHealthResult(primaryId, primaryPoint, beforeHealth - Health);
        }

        private void ApplyTraitProgressionBonuses() =>
            progression?.SetRookieExperience(traits?.RookieExperienceBonus ?? 0, traits?.RookieExperienceLastLevel ?? 0);

        private DamageResult ApplyDamage(DamageResult result, bool allowLastStand = true, SquadUnit source = null,
            MatchDamageOrigin origin = MatchDamageOrigin.Environment, GameDamageClassification classification = default,
            bool bypassBioProtection = false, bool primaryBasicResult = false)
        {
            if (IsBuriedAbyssWorm)
            {
                if (classification.Type != GameDamageType.Explosive) return default;
                if (result.HealthLoss > 0)
                {
                    double hpLoss = (result.Amount - result.ShieldLoss) * Map01MonsterDesignCatalog.AbyssWormUndergroundExplosiveFactor;
                    result = new DamageResult(result.Hit, result.Critical, result.ShieldLoss + hpLoss,
                        result.ShieldLoss, System.Math.Min(health, hpLoss));
                }
            }
            // Forced expiry of a critical state uses the existing unmitigated path.
            if (allowLastStand && traits?.RookieDamageFactor is double rookieFactor && rookieFactor < 1 && result.Hit)
                result = CombatDamage.Route(result.Kind, result.Amount * rookieFactor, Shield + TemporaryShield,
                    health, result.Critical);
            if (result.ShieldLoss <= 0 && result.HealthLoss <= 0) return result;
            double beforeHp = health, beforeShield = Shield + TemporaryShield;
            SpendProtection(result.ShieldLoss);
            double now = Time.timeAsDouble;
            double incomingHealthLoss = result.HealthLoss;
            if (incomingHealthLoss > 0 && Monster?.HealthLossReduction > 0 &&
                beforeHp <= Maximum * Monster.HealthLossReductionThreshold)
            {
                // Route clamps HealthLoss to current HP. Apply the passive before that clamp.
                incomingHealthLoss = System.Math.Min(health,
                    (result.Amount - result.ShieldLoss) * (1 - Monster.HealthLossReduction));
            }
            if (incomingHealthLoss > 0 && BioProtectionActive && !bypassBioProtection)
            {
                // The incoming result caps HP loss to current HP. Reduce the eligible overflow before clamping.
                double reduction = ActiveBioProtection.reduction;
                incomingHealthLoss = System.Math.Min(beforeHp, (result.Amount - result.ShieldLoss) * (1 - reduction));
                result = new DamageResult(result.Hit, result.Critical, result.Amount, result.ShieldLoss, incomingHealthLoss);
            }
            // Recovery may have crossed the threshold earlier this frame, before the next trait observation.
            if (incomingHealthLoss > 0 && traits?.Equipped(CommonTrait.Escape) == true && !AtEscapeHealthThreshold(beforeHp))
                traits.ResetHealthThreshold();
            health -= ApplyHealthVulnerability(incomingHealthLoss, now);
            if (health > 0 && health < beforeHp)
            {
                RecordCreatureActivity(now);
                TryActivateAlphaFrenzyAfterHealthLoss(now, beforeHp);
            }
            if (health > 0 && health < beforeHp && Monster?.HealthLossMoveDuration > 0)
            {
                healthLossMoveUntil = now + Monster.HealthLossMoveDuration;
                RefreshEnemyMovementSpeed(now);
            }
            if (health <= 0 && allowLastStand && squadMember?.HasExtracted == false && traits?.TrySaveLife(now) == true)
            {
                health = TraitRun.LastStandSurvivalHealth;
                navigation.SetWalkSpeed(WalkSpeed);
            }
            encounter.Statistics?.Damage(source, squadMember, Enemy, MonsterGrade, origin,
                System.Math.Max(0, beforeHp - health), System.Math.Max(0, beforeShield - Shield - TemporaryShield),
                Health <= 0, encounter.StatisticsTime, classification);
            double healthDelta = System.Math.Max(0, health) - beforeHp;
            double shieldDelta = Shield + TemporaryShield - beforeShield;
            if (healthDelta < 0 || shieldDelta < 0) RecordGhillieDamage(now);
            if (Enemy && source != null && origin == MatchDamageOrigin.Actor)
            {
                if (primaryBasicResult && result.Hit && (healthDelta < 0 || shieldDelta < 0))
                    encounter.PublishBasicCreatureHealthChange(this, source, healthDelta, result.Critical, shieldDelta);
                else if (!primaryBasicResult && result.Critical && healthDelta < 0)
                    encounter.PublishHealthEffectResult(source.UnitId, WorldEntityId.ToString("N"), null,
                        GameDamageClassification.BasicPhysical, healthDelta, critical: true);
            }
            HealthChanged?.Invoke();
            if (Health > 0) return result;
            traits?.ClearLastStandBuff();
            squadMember?.SkillOrders?.Cancel();
            Halt();
            Target = null;
            gameObject.SetActive(false);
            if (Enemy)
            {
                Defeated?.Invoke(this, generation);
                encounter.Recycle(this);
            }
            else encounter.ResolveMapEvacuation();
            return result;
        }

        internal bool TryClaimDefeat(int defeatedGeneration) =>
            Enemy && Health == 0 && reward.TryClaim(defeatedGeneration);

        private bool HasEnemyAttackLine(Combatant other) =>
            !Physics.Linecast(transform.position + Vector3.up, other.transform.position + Vector3.up, obstacles);

        internal void RefreshWeatherMovement() => navigation.SetWalkSpeed(WalkSpeed);

        internal void ApplyWeatherExposure(double healthLoss, double energyLoss)
        {
            if (healthLoss > 0) ReceiveDirectHealthDamage(healthLoss,
                classification: WeatherCycle.DamageClassification(WeatherKind.Snow));
            if (!Alive || energyLoss <= 0 || Energy <= 0) return;
            TrySpendEnergy(System.Math.Min(Energy, energyLoss));
        }

        internal void RecordUse(string id, bool skill) => encounter.Statistics?.CountUse(squadMember, id, skill);

        internal bool TrySpendEnergy(double amount)
        {
            if (!CanReceiveMatchEffects || !double.IsFinite(amount) || amount <= 0 || amount > Energy) return false;
            Energy -= amount;
            if (Energy == 0) StopEnergyUpkeep();
            HealthChanged?.Invoke();
            return true;
        }

        internal bool NaturalHealthRecoveryBlocked => HasInjury(Injury.AdvancedInfection);

        private float isolatedLeaderMovement;

        internal void RefreshIsolatedLeaderMovement()
        {
            if (encounter?.IsolatedRoleRoster != true || !roleStats.HasValue) return;
            float movement = ActiveLeaderAura.Movement;
            if (isolatedLeaderMovement == movement) return;
            isolatedLeaderMovement = movement;
            navigation.SetWalkSpeed(WalkSpeed);
        }

        internal void AdvanceRecoveryFrame(double now, float seconds)
        {
            RefreshIsolatedLeaderMovement();
            if (roleStats.HasValue && itemBuffs.Count > 0) AdvanceItemEffects(now, now - seconds);
            if (plasmaWindow.ExpiresAt > 0 && !plasmaWindow.IsActive(now))
            {
                plasmaWindow = default;
                plasmaShield = 0;
                HealthChanged?.Invoke();
            }
            Recover(seconds, now);
            if (traits?.ExpireLastStand(now) == true) navigation.SetWalkSpeed(WalkSpeed);
        }

        internal void Recover(float seconds, double? through = null)
        {
            if (!CanReceiveMatchEffects || !float.IsFinite(seconds) || seconds <= 0) return;
            double now = through ?? Time.timeAsDouble;
            if (!BioProtectionActive && health >= Maximum && Energy >= MaximumEnergy && Shield >= MaximumShield) return;
            int visibleHealth = Health;
            int visibleEnergy = (int)System.Math.Ceiling(Energy);
            double visibleShield = System.Math.Ceiling(Shield);
            double bioRecoveryDelta = 0, medicRecoveryDelta = 0, infirmaryRecoveryDelta = 0;
            bool protectionExpired = false;
            if (roleStats.HasValue)
            {
                double beforeHealth = health, beforeEnergy = Energy;
                if (!NaturalHealthRecoveryBlocked)
                {
                    var infirmary = encounter.InstallationRecoverySourceAt(InstallationKind.FieldInfirmary,
                        transform.position, Time.timeAsDouble);
                    double ordinary = seconds * RecoveryRateWithoutMedicalKit(GrowthAttribute.Health, infirmaryRate: 0) +
                        encounter.CampfireRecoveryDuring(transform.position, now - seconds, now, frameTimed: through.HasValue);
                    double kit = MedicalKitRecoveryDuring(now - seconds, now);
                    double lastStand = traits?.LastStandRecoveryDuring(now - seconds, now) ?? 0;
                    health = System.Math.Min(Maximum, health + ordinary + kit + lastStand);

                    double beforeInfirmary = health;
                    health = System.Math.Min(Maximum, health + seconds * (double)infirmary.Rate);
                    infirmaryRecoveryDelta = health - beforeInfirmary;
                    if (infirmaryRecoveryDelta > 0)
                        encounter.Statistics?.Support(infirmary.Owner, squadMember, hp: infirmaryRecoveryDelta, installation: true);

                    medicRecoveryDelta = RecoverFromMedic(now - seconds, now);
                }
                double beforeBioRecovery = health;
                health = System.Math.Min(Maximum, health + bioRecoveryWindow.RecoveryDuring(now - seconds, now,
                    bioRecoveryDuration, bioRecoveryRate));
                bioRecoveryDelta = health - beforeBioRecovery;
                double energySpent = RecoverEnergy(now - seconds, now, out protectionExpired);
                encounter.Statistics?.NaturalRecovery(squadMember,
                    System.Math.Max(0, health - beforeHealth - medicRecoveryDelta - bioRecoveryDelta - infirmaryRecoveryDelta),
                    System.Math.Max(0, Energy - beforeEnergy + energySpent));
            }
            if (Shield < MaximumShield) shield.Recover(now, seconds);
            if (protectionExpired) SetBioProtection(default);
            else if (Health != visibleHealth || (int)System.Math.Ceiling(Energy) != visibleEnergy ||
                System.Math.Ceiling(Shield) != visibleShield)
                HealthChanged?.Invoke();
            var recovery = GameDamageClassification.SustainedSkillRecovery;
            if (bioRecoveryDelta > 0)
                encounter.PublishHealthEffectResult(squadMember.UnitId, squadMember.UnitId, ClassSkills.BioRegenerationId,
                    recovery, bioRecoveryDelta);
        }

        private double RecoverEnergy(double start, double end, out bool protectionExpired)
        {
            bool blocked = NaturalEnergyRecoveryBlocked;
            double baseRate = blocked ? 0 : RecoveryRateWithoutMedicalKit(GrowthAttribute.Energy);
            bool receivesAura = !blocked && EligibleForSupport && isActiveAndEnabled;
            double leaderRate = receivesAura ? ActiveLeaderAura.EnergyRecovery : 0;
            double spent = 0;
            protectionExpired = false;
            while (start < end)
            {
                var support = receivesAura ?
                    encounter.StaticSupportEnergyEffectAt(squadMember, start, includeExpiredThisFrame: true) : default;
                double until = support.Rate > leaderRate ? System.Math.Min(end, start + support.Remaining) : end;
                double duration = until - start;
                double rate = baseRate + System.Math.Max(leaderRate, support.Rate);
                if (BioProtectionActive && !protectionExpired)
                {
                    double drain = ActiveBioProtection.upkeep;
                    var upkeep = EnergyUpkeep.Advance(Energy, MaximumEnergy, rate, drain, duration, active: true);
                    double activeSeconds = upkeep.Active ? duration : Energy > 0 ? Energy / (drain - rate) : 0;
                    spent += drain * activeSeconds;
                    Energy = upkeep.Energy;
                    protectionExpired = !upkeep.Active;
                }
                else Energy = System.Math.Min(MaximumEnergy, Energy + duration * rate);
                start = until;
            }
            return spent;
        }

        private void Update()
        {
            if (!CanReceiveMatchEffects || Time.timeScale <= 0) return;
            if (encounter != null && encounter.WaveDemo?.Status.Phase != WavePhase.Cleared)
            {
                if (Enemy)
                {
                    double movementNow = Time.timeAsDouble;
                    AdvanceMonsterMana(Time.deltaTime);
                    AdvanceAutomaticCreatureMovementEffects(movementNow);
                    AdvanceEnemyMovementStatuses(movementNow);
                    AdvanceCreatureVisibility(movementNow);
                }
                AdvanceRecoveryFrame(Time.timeAsDouble, Time.deltaTime);
                if (roleStats.HasValue) AdvanceClassSkills(Time.timeAsDouble, Time.deltaTime);
                if (UsesInjuries) AdvanceInjuries(Time.timeAsDouble);
                else if (wasInfected)
                {
                    if (!IsInfected) ClearInfection();
                    else ReceiveDirectHealthDamage(infection.Tick(Time.timeAsDouble), origin: MatchDamageOrigin.Status,
                        classification: InjuryRules.DamageClassification(Injury.Infection));
                }
                squadMember?.Inventory?.AdvanceUse(this, Time.timeAsDouble);
                if (Time.deltaTime > 0)
                {
                    ObserveTraitHealth(Time.timeAsDouble);
                    AdvanceMagazineAction(Time.timeAsDouble);
                    squadMember?.SkillOrders?.Advance(Time.timeAsDouble);
                }
            }
            if (Monster?.CanSpawnSpecialEvent == true || Monster?.CanSpawnFixedTree == true) return;
            if (Enemy && Time.deltaTime > 0 && encounter?.WaveDemo?.Status.Phase != WavePhase.Cleared &&
                AdvanceDisruptedCreatureContact(Time.timeAsDouble)) return;
            if (UsesDirectCreatureMovement)
            {
                if (!ActionBlocked && !IsStunned(Time.timeAsDouble))
                    AdvanceDirectWaveMovement(Time.timeAsDouble);
                return;
            }
            if (Time.deltaTime > 0 && TryAdvanceCreatureLeap(Time.timeAsDouble)) return;
            if (!Alive || ActionBlocked || Time.deltaTime <= 0) return;
            if (!Enemy)
            {
                bool ordinaryActionAvailable = encounter.IsProductionSurvival &&
                    squadMember is { IsTemporaryRescueMember: false } &&
                    squadMember.Inventory?.IsUsing != true && navigation?.OccupiedStation == null &&
                    squadMember.SkillOrders?.HasNonMovementInteraction != true;
                bool automatic = AllowsDefaultActionForOrder(Current, explicitlyStopped, ordinaryActionAvailable);
                if (automatic || Current == Order.Attack || (!encounter.IsProductionSurvival && Current == Order.Hunt))
                    UpdatePlayerAttack(automatic);
                return;
            }
            if (Current is Order.Stop or Order.Move) return;
            double now = Time.timeAsDouble;
            if (IsStunned(now)) return;
            bool wavePursuit = SpawnWave > 0 && Current == Order.Hunt;
            bool mapPursuit = Current == Order.Hunt && (wavePursuit || IsRoaming);
            if (mapPursuit)
            {
                if (!RefreshMapPursuit(now, wavePursuit))
                {
                    if (installationDestination == null) AdvanceRoamingPatrol(now);
                    return;
                }
            }
            else if (Target == null || !Target.Alive || Target.generation != targetGeneration ||
                !encounter.CanEnemyTarget(Target, now))
            {
                if (Current == Order.Attack)
                {
                    SetOrder(Order.Stop);
                    return;
                }
                if (Target != null && IsRoaming) Halt();
                Target = null;
                float best = Mathf.Max(encounter.Config.detection, StealthDetectionRadius);
                foreach (var other in encounter.SquadCombatants)
                {
                    if (!other.Alive) continue;
                    float distance = Vector3.Distance(transform.position, other.transform.position);
                    if (distance > best || !encounter.CanEnemyTarget(other, now)) continue;
                    best = distance;
                    Target = other;
                    targetGeneration = other.generation;
                }
                if (Target == null)
                {
                    if (AdvanceRoamingPatrol(now)) return;
                    if (agent.hasPath || agent.pathPending) Halt();
                    return;
                }
                nextPath = 0;
            }

            if (InRange(Target) && HasEnemyAttackLine(Target))
            {
                if (agent.hasPath || agent.pathPending) Halt();
                if (Time.time >= nextHit)
                {
                    nextHit = Time.time + AttackInterval;
                    Strike(Target);
                }
            }
            else if (Current != Order.Hold && agent.isOnNavMesh && !agent.pathPending)
            {
                Vector3 goal = Target.transform.position;
                if (Time.time >= nextPath)
                {
                    nextPath = Time.time + encounter.Config.repath;
                    agent.isStopped = false;
                    if (mapPursuit) RequestWaveDestination(now);
                    else if (IsAbyssWorm) agent.SetDestination(goal);
                    else creatureNavigation.SetMovingGroundDestination(goal);
                    Requests++;
                }
                else if (!IsAbyssWorm && creatureNavigation.TryRefreshMovingGroundGoal(goal, Time.time, nextPath))
                    Requests++;
            }
        }

        private void UpdatePlayerAttack(bool automatic)
        {
            if (Time.time < nextHit || CurrentMagazineAction != MagazineAction.None) return;

            if (Target == null || !Target.Alive || Target.generation != targetGeneration ||
                !InRange(Target) || !encounter.IsSpotted(Target))
            {
                Target = null;
                if (Current == Order.Attack)
                {
                    SetOrder(Order.Stop);
                    return;
                }
            }

            if (automatic && Target == null)
            {
                if (Time.time < nextHoldScan) return;
                nextHoldScan = Time.time + encounter.VisionSettings.scanInterval;
                FindHoldTarget();
            }

            if (Target == null) return;
            nextHit = Time.time + AttackInterval;
            Strike(Target);
        }

        private void FindHoldTarget()
        {
            Target = null;
            float best = AttackRange * AttackRange;
            foreach (var candidate in encounter.Actors)
            {
                if (!candidate.Enemy || !candidate.Alive) continue;
                float distance = (transform.position - candidate.transform.position).sqrMagnitude;
                if (distance > best || !encounter.IsSpotted(candidate)) continue;
                best = distance;
                Target = candidate;
                targetGeneration = candidate.generation;
            }
        }

        private bool InRange(Combatant other)
        {
            float range = AttackRange;
            return (transform.position - other.transform.position).sqrMagnitude <= range * range;
        }
    }
}
