using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class CheckpointNumber
    {
        internal static double Remaining(double at, double now) => double.IsFinite(at) ? Math.Max(0, at - now) : 0;
        internal static double Deadline(double remaining, double now) => remaining > 0 ? now + remaining : 0;
        internal static bool Time(double value) => double.IsFinite(value) && value >= 0;
        internal static bool Vector(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        internal static string Xp(decimal value) => value.ToString(CultureInfo.InvariantCulture);
        internal static bool Xp(string text, out decimal value) =>
            decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value >= 0;
    }

    [Serializable]
    internal sealed class SquadCheckpoint
    {
        internal const int CurrentVersion = 1;
        public int version;
        public string teamName;
        public string[] selection;
        public SquadMemberCheckpoint[] members;
        public SquadMemberCheckpoint[] temporaryMembers;
        internal SquadMemberCheckpoint TemporaryMember => temporaryMembers is { Length: 1 } ? temporaryMembers[0] : null;
        internal IEnumerable<SquadMemberCheckpoint> AllMembers => TemporaryMember is { } member ? members.Append(member) : members;
        public SquadGroupCheckpoint[] groups;
        internal bool StructurallyValid => ValidForRoster(isolatedRoster: false);

        internal bool ValidForRoster(bool isolatedRoster) => version == CurrentVersion && teamName != null && !teamName.Any(char.IsControl) &&
            selection != null && selection.Distinct(StringComparer.Ordinal).Count() == selection.Length &&
            members is { Length: > 0 and <= 8 } &&
            members.All(member => member?.ValidForRuntimeRole(isolatedRoster) == true) &&
            (temporaryMembers == null || temporaryMembers.Length == 0 ||
                (TemporaryMember is { } temporary && temporary.ValidForRuntimeRole(isolatedRoster, temporaryRescue: true) &&
                    !members.Any(member => member.memberId == temporary.memberId || member.unitId == temporary.unitId))) &&
            members.Select(member => member.unitId).Distinct(StringComparer.Ordinal).Count() == members.Length &&
            members.Select(member => member.memberId).Distinct().Count() == members.Length &&
            members.Count(member => member.leader) <= 1 &&
            selection.All(id => AllMembers.Any(member => member.unitId == id && member.life == SquadLife.Active)) &&
            ValidGroups() && UniqueItems() &&
            AllMembers.SelectMany(member => member.effects).All(effect => string.IsNullOrEmpty(effect.recoverySourceUnitId) ||
                AllMembers.Any(member => member.unitId == effect.recoverySourceUnitId && member.role == ClassSkills.Medic));

        private bool ValidGroups() => groups == null || (groups.All(group => group != null &&
            group.slot is >= 0 and < 10 && group.members is { Length: > 0 } &&
            group.members.Distinct(StringComparer.Ordinal).Count() == group.members.Length &&
            group.members.All(id => AllMembers.Any(member => member.unitId == id))) &&
            groups.Select(group => group.slot).Distinct().Count() == groups.Length);

        private bool UniqueItems() => RegisterItemIds(new HashSet<Guid>());

        internal bool RegisterItemIds(HashSet<Guid> ids)
        {
            foreach (var member in AllMembers)
            {
                if (member.StartingItemRecord != null && !ItemCheckpoint.RegisterIds(member.StartingItemRecord, ids)) return false;
                if (member.inventory.slots?.Length != UnitInventory.SlotCount ||
                    member.inventory.displayEquipment is { Length: > 1 }) return false;
                if (member.inventory.displayEquipment is { Length: 1 } &&
                    !ItemCheckpoint.RegisterIds(member.inventory.displayEquipment[0], ids)) return false;
                foreach (var slot in member.inventory.slots)
                {
                    if (slot?.items == null) return false;
                    foreach (var item in slot.items)
                        if (!ItemCheckpoint.RegisterIds(item, ids)) return false;
                }
            }
            return true;
        }
    }

    [Serializable]
    internal sealed class SquadGroupCheckpoint
    {
        public int slot;
        public string[] members;
    }

    internal enum SquadLife { Active, Dead, Extracted }

    [Serializable]
    internal sealed class SquadMemberCheckpoint
    {
        private const int FirstIsolatedRosterBalanceRevision = 3;
        internal const int CatalogPassiveBalanceRevision = 4;
        private const int RoleBaselineBalanceRevision = 5;
        internal const int CurrentBalanceRevision = RoleBaselineBalanceRevision;
        public int balanceRevision;
        public int baseRoleHealth, baseRoleEnergy;
        public float baseRoleMove;

        // Earlier files resolve the catalog baseline, including the legacy production migrations.
        private bool HasRoleBaseline => balanceRevision >= RoleBaselineBalanceRevision &&
            !MatchCoreRules.HasRole(role) && role != SurvivalObjectiveRules.RescueRoleId;

        internal MatchCoreRules.RoleStats ReadRoleBaseline(bool isolatedFixture) => HasRoleBaseline
            ? new MatchCoreRules.RoleStats(baseRoleHealth, baseRoleEnergy, baseRoleMove)
            : MatchCoreRules.ForRuntimeRole(role, isolatedFixture);
        public int memberId, generation, floor;
        public string unitId, role, label, name;
        public Rank rank;
        public bool leader;
        public AutoMedicalSkill autoMedicalSkills;
        public MedicalReserve autoMedicalReserve;
        public bool automaticFacilityRepair;
        public AutomaticRecoveryItems automaticRecoveryItems;
        public AutomaticPickupPreference automaticPickup;
        public SquadLife life;
        public Vector3 position, facing, destination;
        public bool hasDestination, prone, sprint, itemRadar, stealth, automaticPickupTravel;
        public bool machineSecondaryHealth, marksmanRearEffect;
        public SniperSpecialMode sniperMode;
        public Order order;
        public bool explicitlyStopped;
        public double health, energy, shield, maximumHealth, maximumEnergy, maximumShield, shieldDelay;
        public int externalHealth, externalEnergy;
        public float stamina, staminaCapacity;
        public SupplyShareCheckpoint supplyShare;
        public BioProtectionTuning bioProtectionTuning;
        public MarksmanTimedBonus marksmanFocus, marksmanAura;
        public TimedStatFraction grenadierAcceleration, mortarRecovery;
        public bool resonance;
        public double plasmaShield, plasmaRemaining, bioRecoveryRate, bioRecoveryRemaining, bioRecoveryDuration;
        public ShieldSupportTuning plasmaTuning;
        public bool bioProtection;
        public double gameActionLockRemaining, closeContactRemaining;
        public ProgressCheckpoint progress;
        public GrowthPlan plan;
        public bool[] spentAp, spentSp;
        public TraitCheckpoint traits;
        public RechargeCheckpoint[] skills;
        public PendingSquadAction[] deferred;
        internal PendingSquadAction[] DeferredOrders => deferred ?? Array.Empty<PendingSquadAction>();
        public InjuryCheckpoint[] injuries;
        public double infection, infectionTick, infectionPeriod;
        public int infectionDamage;
        public TimedSquadEffect[] effects;
        public MagazineAction magazineAction;
        public string magazineItem, targetUnit, worldTargetId;
        public int magazineCapacity, targetGeneration;
        public bool worldTarget;
        public Vector3 targetPoint;
        public double magazineRemaining, attackRemaining, stealthRecovery, generalJumpRemaining;
        [System.Runtime.Serialization.OptionalField] public double ghillieRecovery;
        public RunStaminaState runStamina;
        public InventoryCheckpoint inventory;
        public ItemCheckpoint[] startingItemRecords;
        internal ItemCheckpoint StartingItemRecord => startingItemRecords is { Length: 1 } ? startingItemRecords[0] : null;

        internal bool Valid => ValidForRuntimeRole(isolatedFixture: false);

        internal bool ValidForRuntimeRole(bool isolatedFixture, bool temporaryRescue = false) =>
            balanceRevision is >= 0 and <= CurrentBalanceRevision && memberId > 0 && generation > 0 && floor > 0 && !string.IsNullOrWhiteSpace(unitId) &&
            !unitId.Any(char.IsControl) && !string.IsNullOrWhiteSpace(role) &&
            (temporaryRescue ? role == SurvivalObjectiveRules.RescueRoleId && !leader :
                MatchCoreRules.HasRole(role) || (isolatedFixture && balanceRevision >= FirstIsolatedRosterBalanceRevision &&
                    MatchCoreRules.FindPreReleaseRole(role)?.ApprovedBaseStats.HasValue == true)) &&
            (!HasRoleBaseline || (baseRoleHealth > 0 && baseRoleEnergy >= 0 && float.IsFinite(baseRoleMove) && baseRoleMove > 0)) &&
            !string.IsNullOrWhiteSpace(label) &&
            (autoMedicalSkills & ~AutoMedicalSkill.All) == 0 && Enum.IsDefined(typeof(MedicalReserve), autoMedicalReserve) &&
            (!automaticFacilityRepair || role == ClassSkills.Engineer) && automaticRecoveryItems.Valid && automaticPickup.Valid &&
            !string.IsNullOrWhiteSpace(name) && Enum.IsDefined(typeof(SquadLife), life) && Enum.IsDefined(typeof(Rank), rank) &&
            Enum.IsDefined(typeof(Order), order) && (!explicitlyStopped || order == Order.Stop) &&
            Enum.IsDefined(typeof(MagazineAction), magazineAction) &&
            (life == SquadLife.Dead ? health == 0 : health > 0) && CheckpointNumber.Vector(position) &&
            CheckpointNumber.Vector(facing) && CheckpointNumber.Vector(destination) && CheckpointNumber.Vector(targetPoint) &&
            (!automaticPickupTravel || hasDestination) &&
            maximumHealth > 0 && CheckpointNumber.Time(maximumHealth) && CheckpointNumber.Time(health) && health <= maximumHealth &&
            CheckpointNumber.Time(maximumEnergy) && CheckpointNumber.Time(energy) && energy <= maximumEnergy &&
            CheckpointNumber.Time(maximumShield) && CheckpointNumber.Time(shield) && shield <= maximumShield &&
            CheckpointNumber.Time(generalJumpRemaining) && generalJumpRemaining <= UnitNavigation.GeneralJumpCooldownSeconds &&
            CheckpointNumber.Time(shieldDelay) && staminaCapacity > 0 && CheckpointNumber.Time(staminaCapacity) &&
            CheckpointNumber.Time(stamina) && stamina <= staminaCapacity && runStamina.Valid &&
            CheckpointNumber.Time(infection) && CheckpointNumber.Time(infectionTick) && CheckpointNumber.Time(infectionPeriod) &&
            infectionDamage >= 0 && (infection == 0 || infectionPeriod > 0) &&
            CheckpointNumber.Time(magazineRemaining) && CheckpointNumber.Time(attackRemaining) &&
            CheckpointNumber.Time(stealthRecovery) && CheckpointNumber.Time(ghillieRecovery) &&
            (ghillieRecovery == 0 || (role == ClassSkills.Sniper && life == SquadLife.Active &&
                ghillieRecovery <= ClassSkills.SniperGhillieRecoverySeconds &&
                progress?.skills is { Length: > (int)GrowthSkill.Training } &&
                progress.skills[(int)GrowthSkill.Training] >= ClassSkills.SniperGhillieRank)) &&
            progress != null && plan?.IsValid == true &&
            spentAp?.Length == GrowthPlan.Levels && spentSp?.Length == GrowthPlan.Levels &&
            effects != null && effects.All(effect => effect.Valid) && effects.Select(effect => effect.id).Distinct().Count() == effects.Length &&
            traits != null && skills != null && injuries != null && inventory != null &&
            (startingItemRecords == null || startingItemRecords.Length == 0 ||
                (isolatedFixture && !MatchCoreRules.HasRole(role) && StartingItemRecord != null)) &&
            DeferredOrders.All(request => request?.Valid == true);
    }

    [Serializable]
    internal sealed class ProgressCheckpoint
    {
        public long level, sp, ap;
        public string xp, postCap, total;
        public int[] attributes, skills;
    }

    [Serializable]
    internal struct PassiveTraitCheckpoint
    {
        public string id;
        public float[] values;
    }

    [Serializable]
    internal sealed class TraitCheckpoint
    {
        public string[] equipped;
        public double[] cooldowns;
        public bool lastStand, wasLow;
        public int instinctStacks;
        public double instinctRemaining;
        // Retain the serialized name used before this duration was shared with the regular match.
        [System.Runtime.Serialization.OptionalField] public double developmentLastStandRemaining;
        [System.Runtime.Serialization.OptionalField] public LastStandTuning lastStandTuning;
        [System.Runtime.Serialization.OptionalField] public double[] cooldownDurations;
        [System.Runtime.Serialization.OptionalField] public PassiveTraitCheckpoint[] passiveValues;
    }

    [Serializable]
    internal sealed class RechargeCheckpoint
    {
        public string id;
        public int count, maximum;
        public double remaining, useLockRemaining;
    }

    [Serializable]
    internal sealed class PendingSquadAction
    {
        public string kind, skill, targetUnit, targetWorld, supportActionId, targetObjective;
        public int targetRevision, preparedRank;
        public Vector3 point, effectOrigin, effectDestination, approachAnchor;
        public double approachAge;
        public float approachDistance;
        public float yaw;
        public Vector3 supplyRequestedPoint;
        public LogisticsSupplyBundle[] supplyBundles;
        [System.Runtime.Serialization.OptionalField] public SupplyBundleQuantities.Entry[] supplyQuantities;
        public int stage, targetGeneration;
        public double remaining, effectAge, nextTick, effectEnd;
        internal bool Valid => kind is "skill" or "world" or "move" or "recovery" or "boarding" or "objective" or "clear-supply" &&
            (kind != "clear-supply" || (Guid.TryParseExact(targetWorld, "N", out var supplyId) && supplyId != Guid.Empty &&
                targetRevision >= 0 && stage <= 1 && string.IsNullOrEmpty(skill) && string.IsNullOrEmpty(targetUnit))) &&
            (kind == "objective" ? SurvivalObjectiveRules.IsPlayable(targetObjective) && stage <= 1 :
                string.IsNullOrEmpty(targetObjective)) &&
            (kind != "skill" || (!string.IsNullOrEmpty(skill) && SkillCatalog.Find(skill) != null)) &&
            (skill != ClassSkills.MarkerRecoveryId || (kind == "skill" && stage <= 1 &&
                string.IsNullOrEmpty(targetUnit) && Guid.TryParseExact(targetWorld, "N", out var markerId) && markerId != Guid.Empty)) &&
            (skill != ClassSkills.SniperVulnerabilityId || (kind == "skill" && stage == 0 && targetGeneration > 0 &&
                string.IsNullOrEmpty(targetUnit) && Guid.TryParseExact(targetWorld, "N", out var monsterId) && monsterId != Guid.Empty)) &&
            (string.IsNullOrEmpty(supportActionId) ||
                (kind == "skill" && UnitSkillOrders.HasSupportPresentation(skill) &&
                 Guid.TryParseExact(supportActionId, "N", out var actionId) && actionId != Guid.Empty)) &&
            (ClassSkills.IsLogisticsSupply(skill)
                ? kind == "skill" && stage is 0 or 2 && CheckpointNumber.Vector(supplyRequestedPoint) &&
                    remaining <= ClassSkills.LogisticsSupplyDelay && LogisticsSupplyBundle.Valid(
                        skill == ClassSkills.LogisticsBasicSupplyId ? GrowthSkill.W :
                            skill == ClassSkills.LogisticsSpecialSupplyId ? GrowthSkill.E : GrowthSkill.R, supplyBundles, supplyQuantities)
                : (supplyQuantities == null || supplyQuantities.Length == 0) &&
                  (skill == ClassSkills.RadioSupplyId
                      ? kind == "skill" && stage is 0 or 2 && RadioSupplyManifest.AllowsLegacy(supplyBundles, training: false)
                      : supplyBundles == null || supplyBundles.Length == 0)) &&
            stage is >= 0 and <= 3 && CheckpointNumber.Vector(point) && float.IsFinite(yaw) &&
            CheckpointNumber.Vector(effectOrigin) && CheckpointNumber.Vector(effectDestination) && targetGeneration >= 0 &&
            CheckpointNumber.Vector(approachAnchor) && CheckpointNumber.Time(approachAge) &&
            float.IsFinite(approachDistance) && approachDistance >= -1 &&
            CheckpointNumber.Time(remaining) && CheckpointNumber.Time(effectAge) &&
            CheckpointNumber.Time(nextTick) && CheckpointNumber.Time(effectEnd);
    }

    [Serializable]
    internal struct InjuryCheckpoint
    {
        public Injury kind;
        public double remaining, nextTick;
    }

    [Serializable]
    internal struct TimedSquadEffect
    {
        // The format without recoveryDuration was written with a 60-second kit at 3 HP/s.
        private static readonly RecoveryTuning LegacyMedicalKitTuning = new(60, 3);

        public string id;
        public double remaining;
        public float magnitude, secondary;
        public double recoveryDuration;
        public string recoverySourceUnitId;
        internal bool Valid => !string.IsNullOrEmpty(id) && CheckpointNumber.Time(remaining) &&
            float.IsFinite(magnitude) && float.IsFinite(secondary) &&
            RecoveryValid() &&
            (id != Combatant.TitanSlowEffectId || (magnitude == Map01MonsterDesignCatalog.TitanSlowPenalty &&
                remaining > 0 && remaining <= Map01MonsterDesignCatalog.TitanSlowDuration + .000001 && secondary == 0));

        private bool RecoveryValid()
        {
            int index = MedicRecoveryEffect.IndexOf(id);
            if (index < 0)
                return string.IsNullOrEmpty(recoverySourceUnitId) &&
                    (id == "item:Medical" ? TryMedicalKitTuning(out _) : recoveryDuration == 0);
            var tuning = MedicTuning(index);
            return secondary == 0 && tuning.rate == magnitude && MedicRecoveryEffect.Valid(tuning, remaining);
        }

        internal bool TryMedicalKitTuning(out RecoveryTuning tuning)
        {
            tuning = new RecoveryTuning(recoveryDuration, magnitude);
            if (secondary != 0) return false;
            if (recoveryDuration != 0) return tuning.ValidFor(remaining);

            tuning = LegacyMedicalKitTuning;
            return magnitude == tuning.rate && CheckpointNumber.Time(remaining) && remaining <= tuning.duration + .000001;
        }

        internal RecoveryTuning MedicTuning(int index) => recoveryDuration == 0 ? MedicRecoveryEffect.LegacyTuning(index) :
            new RecoveryTuning(recoveryDuration, magnitude);
    }

    // Rehydrated in isolation: no agents, callbacks, accounts, or world targets are attached.
    internal sealed class RestoredSquadMember
    {
        internal readonly SquadMemberCheckpoint State;
        internal readonly MatchCoreRules.RoleStats? RoleBaseline;
        internal readonly UnitInventory Inventory;
        internal readonly UnitProgression Progress;
        internal readonly TraitRun Traits;
        internal readonly CombatShield Shield;
        internal readonly InjuryState Injuries;
        internal readonly InfectionState Infection;
        internal readonly IReadOnlyDictionary<string, SkillRecharge> Skills;

        internal RestoredSquadMember(SquadMemberCheckpoint state, UnitInventory inventory, UnitProgression progress,
            TraitRun traits, CombatShield shield, InjuryState injuries, InfectionState infection,
            Dictionary<string, SkillRecharge> skills, MatchCoreRules.RoleStats? roleBaseline = null)
        {
            State = state;
            RoleBaseline = roleBaseline;
            Inventory = inventory;
            Progress = progress;
            Traits = traits;
            Shield = shield;
            Injuries = injuries;
            Infection = infection;
            Skills = skills;
        }
    }
}
