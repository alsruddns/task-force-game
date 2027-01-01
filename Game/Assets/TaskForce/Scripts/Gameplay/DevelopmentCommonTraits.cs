using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class LuckyDrawReward
    {
        private const int TierTwo = 2, TierThree = 3;
        private const int SeedSalt = 0x4C445257;

        internal const string ExclusiveSavePrefix = "lucky-draw-record/";
        private static readonly IReadOnlyDictionary<string, ItemDefinition> ExclusiveRecords = ApprovedEquipmentCatalog.Entries
            .Where(entry => entry.Status == EquipmentCatalogStatus.LuckyDrawOnly)
            .ToDictionary(entry => entry.Id, ItemDefinition.ForTrainingSupplyRecord, StringComparer.Ordinal);

        internal static ItemDefinition ResolveExclusiveRecord(string key) =>
            key != null && key.StartsWith(ExclusiveSavePrefix, StringComparison.Ordinal) &&
            ExclusiveRecords.TryGetValue(key.Substring(ExclusiveSavePrefix.Length), out var item) ? item : null;

        internal static bool IsExclusiveRecord(ItemDefinition item) =>
            item?.Kind == ItemKind.InventoryOnly && ExclusiveRecords.TryGetValue(item.Id, out var saved) && item == saved;

        // A single catalog ID can have a distinct definition for each saved reward source.
        internal static bool IsSeparateSupplyRecord(ItemDefinition first, ItemDefinition second) =>
            (IsExclusiveRecord(first) && DevelopmentSupplySchedule.IsCatalogSupplyRecord(second)) ||
            (IsExclusiveRecord(second) && DevelopmentSupplySchedule.IsCatalogSupplyRecord(first));

        internal static IEnumerable<EquipmentCatalogEntry> Candidates(string role, int tier) =>
            ApprovedEquipmentCatalog.Entries.Where(entry => entry.Tier == tier && !entry.IsPart &&
                (entry.Status is EquipmentCatalogStatus.FarmDisplay or EquipmentCatalogStatus.LuckyDrawOnly) &&
                entry.LuckyDrawRoleIds.Contains(role));

        internal static string UnavailableReason(string role) =>
            Candidates(role, TierTwo).Any() ? null : "LuckyDrawMissingTierTwo";

        internal static EquipmentCatalogEntry? SelectCandidate(IReadOnlyList<EquipmentCatalogEntry> tierTwo,
            IReadOnlyList<EquipmentCatalogEntry> tierThree, System.Random random)
        {
            if (tierTwo.Count == 0) return null;
            var candidates = TierForTicket(random.Next(100)) == TierThree && tierThree.Count > 0 ? tierThree : tierTwo;
            return candidates[random.Next(candidates.Count)];
        }

        internal static int TierForTicket(int ticket) =>
            ticket < ApprovedCommonTraits.Value(CommonTrait.LuckyDraw, 0) ? TierTwo : TierThree;

        internal static Guid ItemId(Guid run, int memberId)
        {
            var bytes = run.ToByteArray();
            // Namespace this reward separately from run IDs and keep each roster member's grant distinct.
            bytes[8] ^= 0x4C;
            for (int offset = 0; offset < sizeof(int); offset++)
                bytes[12 + offset] ^= (byte)(memberId >> (offset * 8));
            return new Guid(bytes);
        }

        internal static SupplyCrate Create(string runId, int matchSeed, SquadFormation.Member member,
            Vector3 position, float pickupDistance)
        {
            if (member == null || !Guid.TryParseExact(runId, "N", out var run)) return null;
            var random = new System.Random(unchecked(matchSeed ^ SeedSalt ^ (member.Id * 397)));
            if (SelectCandidate(Candidates(member.RoleId, TierTwo).ToArray(),
                Candidates(member.RoleId, TierThree).ToArray(), random) is not { } candidate) return null;
            var definition = ExclusiveRecords.GetValueOrDefault(candidate.Id) ??
                DevelopmentSupplySchedule.CatalogSupplyRecord(candidate.Id);
            var item = new ItemInstance(definition, restoredId: ItemId(run, member.Id));
            return new SupplyCrate(position, new[] { item }, pickupDistance, SupplySource.LuckyDrawQa);
        }

        internal static bool ValidCrate(string runId, SupplyCheckpoint crate, ItemInstance[] items,
            IEnumerable<RestoredSquadMember> members)
        {
            if (crate.storage != SupplyStorage.Loose || crate.generatedQuantity != 1 || crate.revision != 0 ||
                items.Length != 1 || !Guid.TryParseExact(runId, "N", out var run)) return false;
            var item = items[0];
            return (IsExclusiveRecord(item.Definition) || DevelopmentSupplySchedule.IsCatalogSupplyRecord(item.Definition)) &&
                item.Definition.Level is TierTwo or TierThree && members.Any(member =>
                    member.Traits.Equipped(CommonTrait.LuckyDraw) &&
                    item.InstanceId == ItemId(run, member.State.memberId) &&
                    Candidates(member.State.role, item.Definition.Level).Any(entry => entry.Id == item.Definition.Id));
        }
    }


    internal static class InitialSupplyReward
    {
        // These IDs resolve through the same catalog used by pickup and checkpoint restore.
        private static readonly (string Id, int QuantityIndex)[] InitialSupplyItems =
        {
            ("ammo.box", 0), ("treatment", 2), ("infection-cure", 3),
            ("flare", 4), ("energy", 5), ("barricade", 6)
        };

        private static int InitialSupplyQuantity(int index) =>
            (int)ApprovedCommonTraits.Value(CommonTrait.InitialSupplies, index);
        private static int InitialSupplyBoxCount => InitialSupplyQuantity(1);

        internal static SupplyCrate[] Create(UnityEngine.Vector3 position, System.Func<string, ItemDefinition> resolve, float pickupDistance)
        {
            var crates = new SupplyCrate[InitialSupplyItems.Length];
            for (int i = 0; i < crates.Length; i++)
            {
                var (id, quantityIndex) = InitialSupplyItems[i];
                var definition = resolve(id) ??
                    throw new System.InvalidOperationException("Missing initial-supply item: " + id);
                var crate = SupplyCrate.CreateBundle(position, definition, InitialSupplyQuantity(quantityIndex),
                    pickupDistance, SupplySource.InitialSuppliesQa);
                if (definition.Kind == ItemKind.MagazineBox) crate.FillInitialSupplyBoxes(InitialSupplyBoxCount);
                crates[i] = crate;
            }
            return crates;
        }

        internal static bool ValidCrate(SupplyCheckpoint crate, ItemInstance[] items)
        {
            if (crate.storage != SupplyStorage.Loose) return false;
            string id = items[0].Definition.Id;
            foreach (var (candidate, quantityIndex) in InitialSupplyItems)
                if (candidate == id)
                    return crate.MatchesGeneratedBundleSize(crate.generatedQuantity > 0
                        ? crate.generatedQuantity : InitialSupplyQuantity(quantityIndex)) &&
                        (id != "ammo.box" || System.Linq.Enumerable.All(items, item => item.BoxCount ==
                            (crate.initialBoxCount > 0 ? crate.initialBoxCount : InitialSupplyBoxCount)));
            return false;
        }

    }

    internal sealed partial class DevelopmentRoster
    {
        internal bool CanEditDevelopmentTraits => !Started && Environment == null;
        private bool initialDeploymentPrepared;

        internal void PrepareInitialDeployment(System.Collections.Generic.IReadOnlyList<SquadUnit> units,
            System.Func<string, ItemDefinition> resolve, float pickupDistance)
        {
            if (initialDeploymentPrepared) return;
            initialDeploymentPrepared = true;
            foreach (var unit in units)
            {
                var member = StateFor(unit.DeploymentMember);
                member.FillStartingResources();
                if (member.HasDevelopmentTrait(CommonTrait.InitialSupplies))
                    TrainingSupplies.AddRange(InitialSupplyReward.Create(unit.transform.position, resolve, pickupDistance));
            }
        }

        internal bool SetDevelopmentTrait(DevelopmentRosterMember member, int slot, CommonTrait trait) =>
            CanEditDevelopmentTraits && member != null && StateFor(member.Member) == member &&
            member.SetDevelopmentTrait(slot, trait);
    }

    internal sealed partial class DevelopmentRosterMember
    {
        private TraitRun developmentTraits;

        internal static bool IsDevelopmentTrait(CommonTrait trait) =>
            trait == CommonTrait.SurvivalInstinct || ApprovedCommonTraits.Find(trait)?.active == true;

        internal bool HasDevelopmentTrait(CommonTrait trait) => developmentTraits?.Equipped(trait) == true;
        internal static bool HasDevelopmentTraitEffect(CommonTrait trait) => trait is
            CommonTrait.LastStand or CommonTrait.Escape or CommonTrait.EnergyCycle or CommonTrait.SurvivalInstinct or CommonTrait.Vaccine or
            CommonTrait.Physical or CommonTrait.EnergyCirculation or CommonTrait.LongMarch or CommonTrait.NightOwl or
            CommonTrait.WeatherAdaptation or CommonTrait.SteelHeart or CommonTrait.CoolJudgment or CommonTrait.FieldMedic or
            CommonTrait.SupplyManagement or CommonTrait.AirborneTraining or CommonTrait.InitialSupplies;
        internal float DevelopmentTraitValue(CommonTrait trait, int index) =>
            developmentTraits?.EquippedBalanceValue(trait, index) ?? 0;

        private int TraitHealthCapacity => developmentTraits?.HealthCapacityBonus ?? 0;
        private int TraitEnergyCapacity => developmentTraits?.EnergyCapacityBonus ?? 0;
        private int TraitStackBonus => developmentTraits?.SupplyStackBonus ?? 0;

        internal SupportEnergyQuote QuoteDevelopmentSupport(int cost) => new(cost, developmentTraits, clock);
        private void SpendDevelopmentSupport(int normalCost)
        {
            var quote = QuoteDevelopmentSupport(normalCost);
            RestoreDevelopmentEnergy(-quote.Cost);
            quote.Commit();
        }

        internal CommonTrait DevelopmentTraitAt(int slot) => Member.TraitAt(slot);
        internal bool CanSetDevelopmentTrait(int slot, CommonTrait trait) =>
            (trait == CommonTrait.None || IsDevelopmentTrait(trait)) && Member.CanSetTraitSelection(slot, trait);
        internal TraitRun DevelopmentRunTraits => developmentTraits;
        internal double DevelopmentTraitCooldown(CommonTrait trait) => developmentTraits?.Seconds(trait, clock) ?? 0;

        internal bool SetDevelopmentTrait(int slot, CommonTrait trait)
        {
            if ((trait != CommonTrait.None && !IsDevelopmentTrait(trait)) ||
                !Member.TrySetTraitSelection(slot, trait)) return false;

            var first = DevelopmentTraitAt(0);
            var second = DevelopmentTraitAt(1);
            developmentTraits = first == CommonTrait.None && second == CommonTrait.None ? null : new TraitRun(first, second);
            Inventory.DevelopmentStackBonus = TraitStackBonus;
            SetHealthEnhancement(healthUntil > clock ? (int)HealthEnhancer.Magnitude : 0);
            RefreshDevelopmentEquipment();
            return true;
        }

        private float LastStandMove => developmentTraits?.LastStandMove(clock) ?? 0;
        private double LastStandRecovery(double seconds) =>
            developmentTraits?.LastStandRecoveryDuring(clock, clock + seconds) ?? 0;

        private double PreserveLastStandHealth(double healthLoss)
        {
            if (healthLoss < Health || developmentTraits?.TrySaveLife(clock) != true) return healthLoss;
            return System.Math.Max(0, Health - TraitRun.LastStandSurvivalHealth);
        }

        private TraitCheckpoint CaptureDevelopmentTraits() => developmentTraits?.CaptureTraits(clock);

        private bool RestoreDevelopmentTraits(TraitCheckpoint saved)
        {
            if (saved == null) return true;
            if (saved.instinctStacks != 0 || saved.instinctRemaining != 0) return false;
            var restored = TraitRun.FromCheckpoint(saved, Member.RoleId, clock, development: true);
            if (restored == null ||
                (restored.At(0) != CommonTrait.None && !IsDevelopmentTrait(restored.At(0))) ||
                (restored.At(1) != CommonTrait.None && !IsDevelopmentTrait(restored.At(1))) ||
                !Member.TryRestoreTraits(restored)) return false;
            developmentTraits = restored;
            return true;
        }

        private void ObserveDevelopmentTraitHealth()
        {
            if (developmentTraits == null || navigation == null || Health <= 0 || PracticeInactive) return;
            if (developmentTraits.ObserveLowHealth(Health <= MaximumHealth * ApprovedCommonTraits.Value(CommonTrait.Escape, 0) / 100d,
                !developmentInjuries.Has(Injury.Critical) && !DevelopmentActionLocked && navigation.CanRestoreStamina, clock))
                navigation.RestoreStamina(navigation.StaminaCapacity * ApprovedCommonTraits.Value(CommonTrait.Escape, 1) / 100);
        }
    }
}
