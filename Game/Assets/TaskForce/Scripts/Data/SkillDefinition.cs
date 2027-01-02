using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum GameEffectCategory { Unclassified, Burst }
    internal enum SkillDelivery { Instant, VisualTravel, Delayed, Sustained }
    internal enum SniperSpecialMode { Off, Slow, Secondary, Area }
    internal enum EngineerCompanionRole { None, Repair, Cargo }
    internal enum SkillTargetKind { Self, Point, Ally, Support, Corpse, Placement, Installation, MapPoint, Monster }
    internal enum SkillResult { None, Queued, Moving, Preparing, Active, Applied, Cancelled, Unsupported, Locked, Blocked, Energy, Cooldown, InvalidTarget, NoPath, NoBenefit, NoLoot, Silenced }

    internal readonly struct InstallationPreviewRules
    {
        internal readonly int SimultaneousLimit, ResourceCeiling;
        internal readonly bool PersistsUntilRemoved;

        internal InstallationPreviewRules(int simultaneousLimit, int resourceCeiling, bool persistsUntilRemoved)
        {
            SimultaneousLimit = simultaneousLimit;
            ResourceCeiling = resourceCeiling;
            PersistsUntilRemoved = persistsUntilRemoved;
        }
    }

    internal struct SkillRankData
    {
        internal readonly int VirtualInventoryUnits, AreaEventCount, ShieldCapacity, ManaReduction;
        internal readonly BioProtectionTuning BioProtection;
        internal readonly InstallationPreviewRules? InstallationPreview;
        internal readonly int Energy, Charges, Healing, RevivalPercent, InstallationHealth, HealthRecovery, ContactHealthLoss, AreaHealthLoss, DirectHealthLoss;
        internal readonly double Cooldown, Preparation, Delay, Tick;
        internal double Duration { get; private set; }
        internal readonly double AccuracyBonus, CriticalChanceBonus, CriticalDamageBonus, HealthVulnerability, SecondaryHealthFraction, PassiveEffectBonus;
        internal readonly double CreatureActionSpeedBonus, ActionSpeedBonus, AreaRadiusBonus, CooldownProgressBonus;
        internal readonly float AreaWidth, AreaAngle, AreaSpacing;
        internal float Range { get; private set; }
        internal readonly float VisualSpeed, MovementBonus, IntervalReduction, CooldownReduction, AttackBonus, SlowFraction;
        internal float AreaRadius { get; private set; }

        internal SkillRankData WithAreaMultiplier(double multiplier)
        {
            var result = this;
            result.AreaRadius *= (float)multiplier;
            return result;
        }

        internal SkillRankData WithAdditionalDuration(double additional)
        {
            var result = this;
            result.Duration += additional;
            return result;
        }

        internal SkillRankData WithAdditionalRange(float additional)
        {
            var result = this;
            result.Range += additional;
            return result;
        }

        internal SkillRankData(int energy, double cooldown, int charges = 1, float range = 0, double preparation = 0,
            double delay = 0, double duration = 0, double tick = 0, float visualSpeed = 0,
            int healing = 0, float movementBonus = 0, float intervalReduction = 0, int revivalPercent = 0, float areaRadius = 0, float cooldownReduction = 0, float attackBonus = 0, int installationHealth = 0,
            double accuracyBonus = 0, double criticalChanceBonus = 0, double criticalDamageBonus = 0, int healthRecovery = 0, int contactHealthLoss = 0, double healthVulnerability = 0, int areaHealthLoss = 0,
            double secondaryHealthFraction = 0, int directHealthLoss = 0, float slowFraction = 0, double passiveEffectBonus = 0,
            int virtualInventoryUnits = 0, int areaEventCount = 0, InstallationPreviewRules? installationPreview = null,
            int shieldCapacity = 0, BioProtectionTuning bioProtection = default, int manaReduction = 0,
            double creatureActionSpeedBonus = 0, float areaWidth = 0, float areaAngle = 0, double actionSpeedBonus = 0,
            double areaRadiusBonus = 0, double cooldownProgressBonus = 0, float areaSpacing = 0)
        {
            Energy = energy;
            VirtualInventoryUnits = virtualInventoryUnits;
            AreaEventCount = areaEventCount;
            ShieldCapacity = shieldCapacity;
            BioProtection = bioProtection;
            ManaReduction = manaReduction;
            CreatureActionSpeedBonus = creatureActionSpeedBonus;
            ActionSpeedBonus = actionSpeedBonus;
            AreaRadiusBonus = areaRadiusBonus;
            CooldownProgressBonus = cooldownProgressBonus;
            AreaWidth = areaWidth;
            AreaAngle = areaAngle;
            AreaSpacing = areaSpacing;
            InstallationPreview = installationPreview;
            Cooldown = cooldown;
            Charges = charges;
            Range = range;
            Preparation = preparation;
            Delay = delay;
            Duration = duration;
            Tick = tick;
            VisualSpeed = visualSpeed;
            Healing = healing;
            HealthRecovery = healthRecovery;
            ContactHealthLoss = contactHealthLoss;
            AreaHealthLoss = areaHealthLoss;
            DirectHealthLoss = directHealthLoss;
            SlowFraction = slowFraction;
            PassiveEffectBonus = passiveEffectBonus;
            HealthVulnerability = healthVulnerability;
            SecondaryHealthFraction = secondaryHealthFraction;
            MovementBonus = movementBonus;
            IntervalReduction = intervalReduction;
            RevivalPercent = revivalPercent;
            AreaRadius = areaRadius;
            CooldownReduction = cooldownReduction;
            AttackBonus = attackBonus;
            InstallationHealth = installationHealth;
            AccuracyBonus = accuracyBonus;
            CriticalChanceBonus = criticalChanceBonus;
            CriticalDamageBonus = criticalDamageBonus;
        }
    }

    internal readonly struct SkillTarget
    {
        internal readonly Vector3 Point;
        internal readonly Combatant Ally, Monster;
        internal readonly float Yaw;
        internal readonly Vector3 SupplyRequestedPoint;
        internal readonly LogisticsSupplyBundle[] SupplyBundles;
        internal readonly SupplyBundleQuantities.Entry[] SupplyQuantities;
        internal readonly InstalledStructure Structure;
        internal readonly string PlacementMarkerId;
        internal readonly EngineerCompanionRole CompanionRole;
        internal readonly SniperSpecialMode SpecialMode;
        private readonly int lifeGeneration;
        internal int CapturedLifeGeneration => lifeGeneration;

        internal SkillTarget(Vector3 point, Combatant ally = null, float yaw = 0, InstalledStructure structure = null,
            Combatant monster = null, EngineerCompanionRole companionRole = EngineerCompanionRole.None,
            SniperSpecialMode specialMode = SniperSpecialMode.Off, Vector3 supplyRequestedPoint = default,
            LogisticsSupplyBundle[] supplyBundles = null, SupplyBundleQuantities.Entry[] supplyQuantities = null,
            string placementMarkerId = null)
        {
            Point = point;
            CompanionRole = companionRole;
            SpecialMode = specialMode;
            Ally = ally;
            Yaw = yaw;
            SupplyRequestedPoint = supplyRequestedPoint;
            SupplyBundles = supplyBundles;
            SupplyQuantities = supplyQuantities;
            Structure = structure;
            PlacementMarkerId = placementMarkerId;
            Monster = monster;
            lifeGeneration = monster != null ? monster.LifeGeneration : ally != null ? ally.LifeGeneration : 0;
        }

        internal bool IsCurrent(Combatant caster) => caster.IsValidSupportTarget(Ally) && Ally.LifeGeneration == lifeGeneration;

        internal bool Resolve(SkillTargetKind kind, Combatant caster, out Vector3 point)
        {
            point = kind is SkillTargetKind.Point or SkillTargetKind.Placement or SkillTargetKind.MapPoint ? Point : caster.transform.position;
            if (kind == SkillTargetKind.Monster)
            {
                if (!caster.IsValidMonsterStatusTarget(Monster) || Monster.LifeGeneration != lifeGeneration) return false;
                point = Monster.transform.position;
            }
            if (kind == SkillTargetKind.Installation)
            {
                if (Structure == null || !Structure.Active) return false;
                point = Structure.transform.position;
            }
            if (kind == SkillTargetKind.Self && !ReferenceEquals(Ally, null) && Ally != caster) return false;
            if (kind is SkillTargetKind.Ally or SkillTargetKind.Corpse ||
                (kind == SkillTargetKind.Support && !ReferenceEquals(Ally, null)))
            {
                if (!IsCurrent(caster) || !(kind == SkillTargetKind.Corpse ? Ally.IsSquadCorpse : Ally.Alive)) return false;
                point = Ally.transform.position;
            }
            return float.IsFinite(point.x) && float.IsFinite(point.y) && float.IsFinite(point.z);
        }
    }

    internal sealed class SkillDefinition
    {
        internal readonly string Id, LabelKey;
        internal readonly Sprite Icon;
        internal readonly GrowthSkill Investment;
        internal readonly int RequiredRank;
        internal readonly SkillDelivery Delivery;
        internal readonly SkillTargetKind Target;
        internal readonly Func<Combatant, SkillTarget, SkillRankData, bool> HasBenefit;
        internal readonly Action<Combatant, SkillTarget, SkillRankData> Apply;
        internal readonly Func<Combatant, SkillTarget, SkillRankData, bool> TryCommit, ApplyPresentedSupport;
        internal bool RequiresContact => Target is SkillTargetKind.Support or SkillTargetKind.Corpse ||
            Id is SurvivalObjectiveRules.RescueAidSkillId or ClassSkills.MarkerRecoveryId;
        internal readonly bool Passive, IsMarksmanship, Implemented, StopsOnMovement;
        internal bool IsHealing { get; }
        internal bool DetailsOnlyPreview { get; }
        internal double UseLock { get; }
        private readonly SkillRankData[] ranks;
        internal GameEffectCategory PassiveEffectCategory { get; }
        internal GameDamageClassification DamageClassification { get; }

        internal SkillDefinition(string id, GrowthSkill investment, int requiredRank, SkillDelivery delivery,
            SkillTargetKind target, SkillRankData[] ranks, Action<Combatant, SkillTarget, SkillRankData> apply,
            Func<Combatant, SkillTarget, SkillRankData, bool> hasBenefit = null, bool passive = false, string labelKey = null,
            Func<Combatant, SkillTarget, SkillRankData, bool> tryCommit = null, Sprite icon = null, bool marksmanship = false,
            bool implemented = true, Func<Combatant, SkillTarget, SkillRankData, bool> applyPresentedSupport = null,
            bool stopsOnMovement = false, double useLock = 0, GameEffectCategory passiveEffectCategory = GameEffectCategory.Unclassified,
            bool detailsOnlyPreview = false, GameDamageClassification? damageClassification = null)
        {
            if (string.IsNullOrWhiteSpace(id) || requiredRank is < 1 or > 4 || ranks.Length is < 1 or > 4)
                throw new ArgumentException("Invalid skill definition.");
            if (!Valid(useLock)) throw new ArgumentException("Invalid skill use lock.");
            if (detailsOnlyPreview && (implemented || target != SkillTargetKind.Self || apply != null || tryCommit != null))
                throw new ArgumentException("Skill details previews cannot execute a match effect.");
            if (!Enum.IsDefined(typeof(GameEffectCategory), passiveEffectCategory) ||
                (passiveEffectCategory != GameEffectCategory.Unclassified && !passive))
                throw new ArgumentException("Invalid passive game effect category.");
            if (marksmanship && (!passive || ranks.Length != GrowthInvestment.Limit))
                throw new ArgumentException("Marksmanship requires four passive ranks.");
            foreach (var rank in ranks)
            {
                if (rank.InstallationPreview is { } preview &&
                    ((!detailsOnlyPreview && target != SkillTargetKind.Placement) || preview.SimultaneousLimit <= 0 || preview.ResourceCeiling <= 0))
                    throw new ArgumentException("Invalid installation preview metadata.");
                if (rank.Energy < 0 || rank.VirtualInventoryUnits < 0 || rank.AreaEventCount < 0 || rank.ShieldCapacity < 0 || rank.ManaReduction < 0 || rank.Charges < 1 || !Valid(rank.Cooldown) || !Valid(rank.Preparation) ||
                    !Valid(rank.Range) || !Valid(rank.Delay) || !Valid(rank.Duration) || !Valid(rank.Tick) ||
                    !Valid(rank.CreatureActionSpeedBonus) || !Valid(rank.ActionSpeedBonus) ||
                    !Valid(rank.AreaRadiusBonus) || !Valid(rank.CooldownProgressBonus) ||
                    !Valid(rank.VisualSpeed) || rank.Healing < 0 || rank.HealthRecovery < 0 || rank.ContactHealthLoss < 0 || rank.AreaHealthLoss < 0 || rank.DirectHealthLoss < 0 || rank.InstallationHealth < 0 || !Valid(rank.MovementBonus) ||
                    !Valid(rank.IntervalReduction) || rank.RevivalPercent is < 0 or > 100 ||
                    !Valid(rank.AreaRadius) || !Valid(rank.AreaSpacing) || !Valid(rank.AreaWidth) || !Valid(rank.AreaAngle) || rank.AreaAngle > 360 ||
                    !Valid(rank.HealthVulnerability) || rank.HealthVulnerability > 1 ||
                    !Valid(rank.SecondaryHealthFraction) || rank.SecondaryHealthFraction > 1 ||
                    !Valid(rank.SlowFraction) || rank.SlowFraction > 1 ||
                    !Valid(rank.PassiveEffectBonus) ||
                    (rank.PassiveEffectBonus > 0 && passiveEffectCategory == GameEffectCategory.Unclassified) ||
                    !Valid(rank.CooldownReduction) || rank.CooldownReduction > 1 || !Valid(rank.AttackBonus) ||
                    !Valid(rank.AccuracyBonus) || rank.AccuracyBonus > 1 ||
                    !Valid(rank.CriticalChanceBonus) || rank.CriticalChanceBonus > 1 || !Valid(rank.CriticalDamageBonus) ||
                    (marksmanship && (rank.Energy != 0 || rank.Cooldown != 0 || rank.Charges != 1)) ||
                    (rank.Charges > 1 && rank.Cooldown == 0) ||
                    (delivery == SkillDelivery.VisualTravel && rank.VisualSpeed == 0) ||
                    (delivery == SkillDelivery.Sustained && (rank.Tick <= 0 || rank.Duration < rank.Tick)))
                    throw new ArgumentException("Invalid skill rank timing or cost.");
            }
            Id = id;
            LabelKey = labelKey;
            Icon = icon;
            Investment = investment;
            RequiredRank = requiredRank;
            Delivery = delivery;
            StopsOnMovement = stopsOnMovement;
            UseLock = useLock;
            Target = target;
            this.ranks = (SkillRankData[])ranks.Clone();
            if (tryCommit != null && delivery != SkillDelivery.Instant) throw new ArgumentException("Commit must be immediate.");
            if (applyPresentedSupport != null && delivery != SkillDelivery.Instant)
                throw new ArgumentException("Presented support must apply immediately after preparation.");
            if (implemented && !passive && apply == null && tryCommit == null && applyPresentedSupport == null)
                throw new ArgumentNullException(nameof(apply));
            ApplyPresentedSupport = applyPresentedSupport;
            Apply = applyPresentedSupport == null ? apply : (actor, target, rank) => applyPresentedSupport(actor, target, rank);
            TryCommit = tryCommit;
            HasBenefit = hasBenefit;
            Passive = passive;
            PassiveEffectCategory = passiveEffectCategory;
            IsMarksmanship = marksmanship;
            Implemented = implemented;
            DetailsOnlyPreview = detailsOnlyPreview;
            DamageClassification = damageClassification ?? (Array.Exists(ranks, rank => rank.ContactHealthLoss > 0 ||
                rank.AreaHealthLoss > 0 || rank.DirectHealthLoss > 0 || rank.SecondaryHealthFraction > 0)
                ? new GameDamageClassification(null, GameDamageSource.Skill) : GameDamageClassification.NonDamaging);
            IsHealing = Array.Exists(ranks, rank => rank.Healing > 0 || rank.HealthRecovery > 0);
        }

        private SkillDefinition(SkillDefinition definition, GrowthSkill investment, int requiredRank)
        {
            if (requiredRank is < 1 or > 4) throw new ArgumentException("Invalid skill definition.");

            Id = definition.Id;
            LabelKey = definition.LabelKey;
            Icon = definition.Icon;
            Investment = investment;
            RequiredRank = requiredRank;
            Delivery = definition.Delivery;
            StopsOnMovement = definition.StopsOnMovement;
            UseLock = definition.UseLock;
            Target = definition.Target;
            ranks = definition.ranks;
            HasBenefit = definition.HasBenefit;
            Apply = definition.Apply;
            TryCommit = definition.TryCommit;
            ApplyPresentedSupport = definition.ApplyPresentedSupport;
            Passive = definition.Passive;
            PassiveEffectCategory = definition.PassiveEffectCategory;
            IsMarksmanship = definition.IsMarksmanship;
            Implemented = definition.Implemented;
            DetailsOnlyPreview = definition.DetailsOnlyPreview;
            DamageClassification = definition.DamageClassification;
            IsHealing = definition.IsHealing;
        }

        internal SkillDefinition ForBinding(GrowthSkill investment, int requiredRank) =>
            investment == Investment && requiredRank == RequiredRank ? this :
                new SkillDefinition(this, investment, requiredRank);

        internal bool TryRank(UnitProgression progress, out SkillRankData data)
        {
            int rank = Id switch
            {
                SurvivalObjectiveRules.RescueAidSkillId => SurvivalObjectiveRules.RescueAidLevel,
                ClassSkills.MarkerRecoveryId => 1,
                _ => progress?.SkillRank(Investment) ?? 0
            };
            if (Investment == GrowthSkill.R && rank >= RequiredRank &&
                progress.Level < progress.RequiredLevel(GrowthSkill.R, rank - 1))
            {
                data = default;
                return false;
            }
            if (!TryGetRank(rank, out data, progress?.SkillRank(GrowthSkill.Training) ?? 0)) return false;
            if (Id == ClassSkills.PyroBurnTrainingId)
                data = data.WithAdditionalDuration(ClassSkills.PyroBurnTrainingExtension(progress.SkillRank(GrowthSkill.Training)));
            if (Id == ClassSkills.GrenadierSlowAreaId && progress.SkillRank(GrowthSkill.Training) >= ClassSkills.AreaSupportMasteryRank)
                data = data.WithAdditionalDuration(SkillCatalog.AreaRoleTraining.grenadierSmokeSeconds);
            if (ClassSkills.UsesMortarRadius(Id))
                data = data.WithAreaMultiplier(1 + ClassSkills.MortarRadiusBonus(progress.SkillRank(GrowthSkill.Q)));
            return true;
        }

        internal bool TryGetRank(int rank, out SkillRankData data, int trainingRank = 0)
        {
            data = default;
            if (rank < RequiredRank) return false;
            data = ranks[Math.Min(rank - 1, ranks.Length - 1)];
            if (Id == ClassSkills.InfiltrationFloorMoveId && trainingRank >= ClassSkills.WireMasteryRank)
                data = data.WithAdditionalRange(SkillCatalog.InfiltrationWireRangeBonus);
            return true;
        }

        internal double PassiveEffectMultiplier(GameEffectCategory category, int rank) =>
            category != GameEffectCategory.Unclassified && category == PassiveEffectCategory && TryGetRank(rank, out var data)
                ? 1 + data.PassiveEffectBonus
                : 1;

        private static bool Valid(double number) => double.IsFinite(number) && number >= 0;
    }

    internal static class SkillCatalog
    {
        internal const string LoadoutsPath = "Skills/RoleSkillLoadouts";
        private static readonly Lazy<RoleSkillLoadoutsAsset> Loadouts = new(Load);
        private static readonly Lazy<SkillRegistry> Catalog = new(() => Loadouts.Value.Build());
        internal static RoleSkillLoadoutsAsset.AreaRoleTrainingRules AreaRoleTraining => Loadouts.Value.AreaRoleTraining;
        internal static RoleSkillLoadoutsAsset.DemolitionTrainingRules DemolitionTraining => Loadouts.Value.DemolitionTraining;
        internal static RoleSkillLoadoutsAsset.ResonanceRules Resonance => Loadouts.Value.Resonance;
        internal static SupplyShareRules SupplySharing => Loadouts.Value.SupplySharing;
        internal static (float Range, float Distance, double Cooldown) CloseContact => Loadouts.Value.CloseContact;
        internal static LogisticsGearWeights LogisticsGearWeights => Loadouts.Value.LogisticsGearWeights;
        internal static float InfiltrationWireRangeBonus => Loadouts.Value.InfiltrationWireRangeBonus;
        internal static float OverchargeTrainingCooldownReduction => Loadouts.Value.OverchargeTrainingCooldownReduction;
        internal static int PyroTrainingActionSpeedPoints => Loadouts.Value.PyroTrainingActionSpeedPoints;
        internal static float PyroTrainingBurnSeconds => Loadouts.Value.PyroTrainingBurnSeconds;
        internal static int PyroBurnMaximumStacks => Loadouts.Value.PyroBurnMaximumStacks;
        internal static (float Range, double Critical) MarksmanTraining => Loadouts.Value.MarksmanTraining;
        internal static float MutationFrenzyTrainingCooldownReduction => Loadouts.Value.MutationFrenzyTrainingCooldownReduction;
        internal static SkillDefinition SelfAid => Find("self-aid");
        internal const string GroupFirstAidId = "group-first-aid";
        internal static SkillDefinition Find(string id) => Catalog.Value.Find(id);

        private static RoleSkillLoadoutsAsset Load()
        {
            var asset = Resources.Load<RoleSkillLoadoutsAsset>(LoadoutsPath);
            if (asset == null) throw new InvalidOperationException("Role skill loadouts resource is missing.");
            return asset;
        }

        internal static SkillDefinition Assigned(string role, string id)
        {
            var registered = Find(id);
            if (registered == null) return null;
            for (var slot = GrowthSkill.Q; slot <= GrowthSkill.R; slot++)
            {
                var main = Resolve(role, slot, false);
                if (main?.Id == registered.Id) return main;
                var auxiliary = Resolve(role, slot, true);
                if (auxiliary?.Id == registered.Id) return auxiliary;
            }
            return null;
        }

        internal static SkillDefinition Resolve(string role, GrowthSkill slot, bool auxiliary)
        {
            if (!auxiliary) return ClassSkills.IsolatedSupportSkill(role, slot) ?? Catalog.Value.Resolve(role, slot, false);
            if (slot == GrowthSkill.E && ClassSkills.HasMarkerRecovery(role)) return ClassSkills.MarkerRecovery;
            if (role == DevelopmentRoleCatalog.LogisticsRoleId && slot == GrowthSkill.W) return ClassSkills.LogisticsSupplyShare;
            if (role == MatchCoreRules.InfiltrationSpecialistId && slot == GrowthSkill.W) return ClassSkills.ReconStealth;
            if (role == DevelopmentRoleCatalog.MarksmanRoleId && slot == GrowthSkill.E) return ClassSkills.TrainingBinoculars;
            if (slot == GrowthSkill.Q && DevelopmentRoleCatalog.Find(role)?.CommonSelfAid == true) return SelfAid;
            return Catalog.Value.Resolve(role, slot, true);
        }
    }
}
