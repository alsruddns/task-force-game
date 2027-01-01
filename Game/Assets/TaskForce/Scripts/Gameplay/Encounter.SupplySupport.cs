using UnityEngine;

namespace TaskForce.Rts
{
    [System.Serializable]
    internal struct LogisticsSupplyBundle
    {
        public string id;
        public int quantity;

        private static FarmPolicy.Entry[] Pool(GrowthSkill slot) =>
            slot == GrowthSkill.W ? FarmPolicy.ApprovedBasicSupplies : FarmPolicy.ApprovedSpecialSupplies;

        internal static int Count(GrowthSkill slot) => slot == GrowthSkill.W ? 3 : 2;

        private static SupplyBundleQuantities Quantities(FarmPolicy.Entry[] pool) =>
            new(System.Linq.Enumerable.Select(pool, entry => (entry.id, entry.quantity)));

        internal static SupplyBundleQuantities.Entry[] CaptureQuantities(GrowthSkill slot) => Quantities(Pool(slot)).Capture();

        internal static LogisticsSupplyBundle[] Roll(GrowthSkill slot, System.Random random,
            out SupplyBundleQuantities.Entry[] savedQuantities, FarmPolicy.Entry[] basicSupplies = null)
        {
            var pool = slot == GrowthSkill.W && basicSupplies != null ? basicSupplies : Pool(slot);
            var quantities = Quantities(pool);
            savedQuantities = quantities.Capture();
            var contents = new LogisticsSupplyBundle[Count(slot)];
            for (int i = 0; i < contents.Length; i++)
            {
                var entry = FarmSession.Pick(pool, random);
                contents[i] = new LogisticsSupplyBundle { id = entry.id, quantity = quantities.Get(entry.id) };
            }
            return contents;
        }

        internal static bool Valid(GrowthSkill slot, LogisticsSupplyBundle[] contents, SupplyBundleQuantities.Entry[] saved)
        {
            if (slot == GrowthSkill.R)
                return contents is { Length: 1 } && contents[0].quantity == 1 &&
                    DevelopmentSupplySchedule.RequestTier(contents[0].id, expandedCatalog: true) > 0 && (saved == null || saved.Length == 0);
            if (slot is not (GrowthSkill.W or GrowthSkill.E) || contents?.Length != Count(slot)) return false;
            var quantities = Quantities(Pool(slot)).Restore(saved);
            if (quantities == null && slot == GrowthSkill.E && saved?.Length == FarmPolicy.LegacySpecialSupplies.Length)
                quantities = new SupplyBundleQuantities(System.Linq.Enumerable.Select(FarmPolicy.LegacySpecialSupplies,
                    entry => (entry.id, entry.quantity))).Restore(saved);
            if (quantities == null) return false;
            foreach (var bundle in contents)
                if (string.IsNullOrEmpty(bundle.id) || bundle.quantity <= 0 || quantities.Get(bundle.id) != bundle.quantity)
                    return false;
            return true;
        }
    }

    internal static class RadioSupplyManifest
    {
        private static readonly string[] ItemIds = { "ammo.common", "treatment", "infection-cure" };

        internal static LogisticsSupplyBundle[] Capture(FarmPolicy policy, bool training,
            string treatmentId = "treatment", string cureId = "infection-cure")
        {
            var bundles = new[]
            {
                new LogisticsSupplyBundle { id = ItemIds[0], quantity = policy?.radioReserveQuantity ?? FarmPolicy.DefaultRadioReserveQuantity },
                new LogisticsSupplyBundle { id = treatmentId, quantity = policy?.radioTreatmentQuantity ?? FarmPolicy.DefaultRadioRecoveryQuantity },
                new LogisticsSupplyBundle { id = cureId, quantity = policy?.radioInfectionCureQuantity ?? FarmPolicy.DefaultRadioRecoveryQuantity }
            };
            if (training) bundles = bundles[1..];
            return Valid(bundles, training) ? bundles : null;
        }

        internal static bool Valid(LogisticsSupplyBundle[] bundles, bool training)
        {
            if (bundles?.Length != (training ? 2 : 3)) return false;
            for (int i = 0; i < bundles.Length; i++)
                if (string.IsNullOrEmpty(bundles[i].id) || bundles[i].quantity is < 1 or > 100) return false;
            return training ? bundles[0].id == ItemIds[1] && bundles[1].id == ItemIds[2] :
                bundles[0].id == ItemIds[0] && bundles[1].id != bundles[0].id &&
                bundles[2].id != bundles[0].id && bundles[2].id != bundles[1].id;
        }

        internal static bool AllowsLegacy(LogisticsSupplyBundle[] bundles, bool training) =>
            bundles == null || bundles.Length == 0 || Valid(bundles, training);

        internal static LogisticsSupplyBundle[] Restore(LogisticsSupplyBundle[] bundles, bool training) =>
            bundles is { Length: > 0 } ? (LogisticsSupplyBundle[])bundles.Clone() : Capture(null, training);
    }

    [System.Serializable]
    internal struct SupplyShareRules
    {
        internal const int RequiredRank = 2, VeteranRank = 3;
        public float radius, veteranMove;
        public double interval;
        public int donorMinimum, recipientMaximum, veteranStamina;

        internal bool Valid => float.IsFinite(radius) && radius > 0 &&
            CheckpointNumber.Time(interval) && interval > 0 && donorMinimum >= 0 && recipientMaximum > 0 &&
            veteranStamina >= 0 && float.IsFinite(veteranMove) && veteranMove >= 0;

        // Candidates arrive in initial formation order, with later additions at the end.
        internal bool Transfer(UnitInventory donor, Vector3 origin, int floor,
            System.Collections.Generic.IReadOnlyList<(UnitInventory Inventory, Vector3 Position, int Floor)> allies)
        {
            if (donor.ReserveCount <= donorMinimum || donor.IsUsing) return false;
            UnitInventory recipient = null;
            int lowestCount = recipientMaximum;
            foreach (var ally in allies)
            {
                var inventory = ally.Inventory;
                if (inventory == null || inventory == donor || inventory.ReserveCount >= lowestCount ||
                    ally.Floor != floor || (origin - ally.Position).sqrMagnitude > radius * radius ||
                    !donor.CanTransferTo(inventory, UnitInventory.ReserveSlot, 1)) continue;
                recipient = inventory;
                lowestCount = inventory.ReserveCount;
            }
            return recipient != null && donor.TransferLooseMagazineTo(recipient);
        }
    }

    [System.Serializable]
    internal struct SupplyShareCheckpoint
    {
        public bool enabled;
        public double remaining, interval;

        internal bool Valid => enabled
            ? CheckpointNumber.Time(interval) && interval > 0 && CheckpointNumber.Time(remaining) && remaining <= interval
            : remaining == 0 && interval == 0;
    }

    internal struct SupplyShareTimer
    {
        private double next, interval;
        internal bool Enabled => interval > 0;

        internal void Set(bool enabled, double now)
        {
            if (Enabled == enabled) return;
            interval = enabled ? SkillCatalog.SupplySharing.interval : 0;
            next = enabled ? now + interval : 0;
        }

        internal bool Advance(double now)
        {
            if (!Enabled || !double.IsFinite(now) || now < next) return false;
            interval = SkillCatalog.SupplySharing.interval;
            next = now + interval;
            return true;
        }

        internal SupplyShareCheckpoint Capture(double now) => new()
        {
            enabled = Enabled, interval = interval, remaining = CheckpointNumber.Remaining(next, now)
        };

        internal static SupplyShareTimer Restore(SupplyShareCheckpoint state, double now) => new()
        {
            interval = state.interval, next = state.enabled ? now + state.remaining : 0
        };
    }

    public sealed partial class Encounter
    {
        private const int SupplyGustMetersPerLevel = 15;

        internal static int SupplyGustDistance(WeatherCycle.WeatherEvent weather) =>
            weather.Kind == WeatherKind.Gust && weather.Level is >= 1 and <= 4 ? SupplyGustMetersPerLevel * weather.Level : 0;

        internal static Vector3 SupplyGustOffset(int matchSeed, WeatherCycle.WeatherEvent weather, Vector3 point, float yaw)
        {
            int distance = SupplyGustDistance(weather);
            if (distance == 0) return Vector3.zero;

            int seed = unchecked(matchSeed ^ weather.PathSeed ^ (System.BitConverter.SingleToInt32Bits(point.x) * 397)
                ^ System.BitConverter.SingleToInt32Bits(point.z));
            Vector3 direction = new System.Random(seed).Next(4) switch
            {
                0 => Vector3.forward,
                1 => Vector3.back,
                2 => Vector3.left,
                _ => Vector3.right
            };
            return Quaternion.Euler(0, yaw, 0) * direction * distance;
        }

        private void AdvanceSupplySharing(double now)
        {
            if (!IsolatedRoleRoster || supportFloors == null) return;
            System.Collections.Generic.List<(UnitInventory Inventory, Vector3 Position, int Floor)> allies = null;
            foreach (var source in squadCombatants)
            {
                if (source == null || !source.SupplyShareDue(now) || !CanHandleInventory(source.InstallationOwner)) continue;
                if (allies == null)
                {
                    allies = new(squadCombatants.Count);
                    foreach (var ally in squadCombatants)
                    {
                        if (ally == null || !ally.isActiveAndEnabled || !CanHandleInventory(ally.InstallationOwner)) continue;
                        var point = ally.transform.position;
                        allies.Add((ally.InstallationOwner.Inventory, point, supportFloors.FloorAt(point)));
                    }
                }
                var origin = source.transform.position;
                SkillCatalog.SupplySharing.Transfer(source.InstallationOwner.Inventory, origin, supportFloors.FloorAt(origin), allies);
            }
        }

        internal bool TryAimSupply(SkillTarget target, out SkillTarget landing)
        {
            landing = default;
            if (farmPositions == null || Weather == null || !float.IsFinite(target.Yaw) ||
                !float.IsFinite(target.Point.x) || !float.IsFinite(target.Point.y) || !float.IsFinite(target.Point.z) ||
                !farmPositions.FindFloor(target.Point, out int floor) ||
                !farmPositions.TryResolve(target.Point, floor, out _)) return false;

            int orderSeed = matchSeed ^ System.BitConverter.SingleToInt32Bits((float)(Evacuation?.Elapsed ?? 0));
            var destination = target.Point + SupplyGustOffset(orderSeed, Weather.Active, target.Point, target.Yaw);
            if (!farmPositions.TryResolve(destination, floor, out var point)) return false;
            landing = new SkillTarget(point);
            return true;
        }

        internal bool TryPlanLogisticsSupply(SquadUnit source, SkillDefinition skill, SkillTarget requested,
            SkillRankData rank, out SkillTarget order, bool recordMissingCandidate = false)
        {
            order = default;
            if (!IsolatedRoleRoster || source.DeploymentMember?.RoleId != DevelopmentRoleCatalog.LogisticsRoleId ||
                (source.transform.position - requested.Point).sqrMagnitude > rank.Range * rank.Range ||
                !TryAimSupply(requested, out var landing)) return false;

            var point = requested.Point;
            int seed = unchecked(matchSeed ^ System.BitConverter.SingleToInt32Bits((float)Evacuation.Elapsed) ^
                System.BitConverter.SingleToInt32Bits(point.x) * 397 ^
                System.BitConverter.SingleToInt32Bits(point.z) ^ source.DeploymentMember.Id ^ (int)skill.Investment);
            var random = new System.Random(seed);
            SupplyBundleQuantities.Entry[] quantities = null;
            LogisticsSupplyBundle[] bundles;
            if (skill.Investment == GrowthSkill.R)
            {
                if (Farming == null || Evacuation == null) return false;
                var tiers = ScheduledLoot?.TierPolicy ?? Farming.TierPolicy;
                string id = DevelopmentSupplySchedule.RollGearRequest(SkillCatalog.LogisticsGearWeights.Roll(random),
                    Evacuation.Elapsed, random, GearRequestCapped, tiers, Farming.CatalogWeights, out var bucket, out int tier);
                if (id == null)
                {
                    if (recordMissingCandidate)
                        Farming.RecordEquipmentLoot(SupplySource.LogisticsGear, bucket, tier, FarmPlacement.NoCandidate);
                    return false;
                }
                bundles = new[] { new LogisticsSupplyBundle { id = id, quantity = 1 } };
            }
            else bundles = LogisticsSupplyBundle.Roll(skill.Investment, random, out quantities, Farming?.BasicSupplies);
            order = new SkillTarget(landing.Point, supplyRequestedPoint: point, supplyBundles: bundles, supplyQuantities: quantities);
            return true;
        }

        internal bool DeliverLogisticsSupplies(GrowthSkill slot, SkillTarget target) =>
            IsolatedRoleRoster && LogisticsSupplyBundle.Valid(slot, target.SupplyBundles, target.SupplyQuantities) &&
            (slot == GrowthSkill.R
                ? DeliverGearRequest(target.Point, target.SupplyBundles[0].id)
                : DeliverConsumableSupply(target.Point, target.SupplyBundles));

        private bool GearRequestCapped(string id) =>
            (ScheduledLoot?.CombinedTierThree(id) ?? Farming.CombinedGearTierThree(id)) >= ScheduledLootSession.TierThreePerId;

        private bool DeliverGearRequest(Vector3 landing, string id)
        {
            if (Farming == null || Evacuation == null || farmPositions == null) return false;
            var tiers = ScheduledLoot?.TierPolicy ?? Farming.TierPolicy;
            var definition = DevelopmentSupplySchedule.CatalogSupplyRecord(id) ?? CheckpointItemLookup()(id);
            if (definition == null ||
                !DevelopmentSupplySchedule.AllowsGearRequest(id, Evacuation.Elapsed, tiers, Farming.CatalogWeights.HasValue))
                return Record(false, FarmPlacement.Unsupported);
            if (!farmPositions.FindFloor(landing, out int floor) || !farmPositions.TryResolve(landing, floor, out var point))
                return Record(false, FarmPlacement.NoPosition);
            bool placed = definition.Level != 3 ? Publish()
                : ScheduledLoot?.TryDeliverTierThree(id, Publish) ?? Farming.TryDeliverGearTierThree(id, Publish);
            return Record(placed, placed ? FarmPlacement.Spawned :
                GearRequestCapped(id) ? FarmPlacement.Capped : FarmPlacement.Unsupported);

            bool Record(bool success, FarmPlacement result)
            {
                Farming.RecordEquipmentLoot(SupplySource.LogisticsGear,
                    definition == null ? FarmEquipmentBucket.Unknown : FarmEquipmentLootRow.BucketFor(definition),
                    definition?.Level ?? 0, result);
                return success;
            }

            bool Publish()
            {
                AddInventoryCrate(point, definition, 1, SupplySource.LogisticsGear);
                return true;
            }
        }

        internal LogisticsSupplyBundle[] CaptureRadioSupplies(bool legacy) =>
            farmSupplies?.treatment is { IsValid: true } treatment && farmSupplies.infectionCure is { IsValid: true } cure
                ? RadioSupplyManifest.Capture(legacy ? null : supportMap?.farming, training: false, treatment.id, cure.id) : null;

        internal bool MatchesRadioSupplies(LogisticsSupplyBundle[] bundles) =>
            RadioSupplyManifest.Valid(bundles, training: false) && farmSupplies?.treatment is { IsValid: true } treatment &&
            farmSupplies.infectionCure is { IsValid: true } cure && bundles[1].id == treatment.id && bundles[2].id == cure.id;

        internal bool TryPlanRadioSupply(SkillTarget target, out SkillTarget order)
        {
            order = default;
            if (!TryAimSupply(target, out var landing) ||
                CaptureRadioSupplies(legacy: false) is not { } bundles) return false;
            order = new SkillTarget(landing.Point, supplyBundles: bundles);
            return true;
        }

        internal bool DeliverRadioSupplies(SkillTarget target) =>
            MatchesRadioSupplies(target.SupplyBundles) && DeliverConsumableSupply(target.Point, target.SupplyBundles);

        private bool DeliverConsumableSupply(Vector3 landing, LogisticsSupplyBundle[] bundles)
        {
            if (farmPositions == null || !farmPositions.FindFloor(landing, out int floor) ||
                !farmPositions.TryResolve(landing, floor, out var point)) return false;
            var resolve = CheckpointItemLookup();
            var crates = new System.Collections.Generic.List<SupplyCrate>(bundles.Length);
            foreach (var bundle in bundles)
            {
                var definition = resolve(bundle.id);
                if (definition == null) return false;
                crates.Add(SupplyCrate.CreateBundle(point, definition, bundle.quantity, equipmentPickupDistance, SupplySource.RadioSupport));
            }
            supplyCrates.AddRange(crates);
            return true;
        }

    }
}
