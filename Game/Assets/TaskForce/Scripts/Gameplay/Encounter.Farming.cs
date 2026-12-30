using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        private Map01Layout farmLayout;
        private MapSupplyPlacement farmPositions;
        private SupplySettings farmSupplies;
        private ItemDefinition[] farmEquipment;
        private CheckpointRandom positionRandom;
        private double farmStarted;
        private int fixedGenerators;

        internal FarmSession Farming { get; private set; }

        private void PrepareFarm(Map01Layout layout, SupplySettings supplies)
        {
            if (!CoreMatch || layout == null || supplies?.IsValid != true) return;
            farmLayout = layout;
            farmPositions = new MapSupplyPlacement(layout);
            farmSupplies = supplies;
            farmEquipment = InventoryCatalog.FarmEquipment.Append(InventoryCatalog.StartingArmor(Config.coreStartingArmor)).ToArray();
        }

        private void StartFarm(bool deferPopulation, bool scheduledLootQa, bool scheduledGearQa)
        {
            if (farmPositions == null) return;
            var policy = farmLayout.farming ?? new FarmPolicy();
            if (!policy.ValidFor(farmLayout.regions.Length))
            {
                Debug.LogWarning("Map01 farming disabled because its policy is invalid.");
                return;
            }
            positionRandom = new CheckpointRandom(matchSeed ^ FarmPositionSeedSalt);
            Farming = new FarmSession(policy, farmLayout.regions.Length, matchSeed, fixedGenerators,
                approvedBasicSupply: !scheduledLootQa,
                installationVersion: scheduledLootQa ? FarmInstallationVersion.Legacy : FarmInstallationVersion.OccupiedStation,
                otherGearVersion: scheduledLootQa ? FarmOtherGearVersion.Legacy : FarmOtherGearVersion.Enhancement,
                specialSupplyVersion: scheduledLootQa ? FarmSpecialSupplyVersion.Legacy : FarmSpecialSupplyVersion.InventoryOnlyItems,
                equipmentVersion: scheduledLootQa ? FarmEquipmentVersion.Legacy : FarmEquipmentVersion.CloseAndSupportDisplay,
                partsVersion: scheduledLootQa ? FarmPartsVersion.Legacy : FarmPartsVersion.ShotgunAmmoPart);
            if (!scheduledLootQa)
            {
                var fixedCrates = supplyCrates.Where(crate => crate.Source == SupplySource.Fixed && crate.ItemCount > 0);
                Farming.BeginLootLedger(!deferPopulation, fixedCrates.Count(), fixedCrates.Sum(crate => (long)crate.ItemCount));
            }
            farmStarted = Time.timeAsDouble;
            if (scheduledLootQa) PrepareScheduledLoot(policy, scheduledGearQa);
            if (!deferPopulation) AdvanceFarm(0);
        }

        private static int ReadMatchSeed()
        {
            string[] args = Environment.GetCommandLineArgs();
            int argument = Array.IndexOf(args, "-tfFarmSeed");
            return argument >= 0 && argument + 1 < args.Length && int.TryParse(args[argument + 1], out int seed)
                ? seed : Environment.TickCount;
        }

        internal void AdvanceFarm(double elapsed)
        {
            if (MatchEnded) return;
            if (ScheduledLoot != null) ScheduledLoot.Advance(elapsed, PlaceScheduledLoot);
            else Farming?.Advance(elapsed, ResolveFarmItem, PlaceFarmItem, PlaceProductionSupport);
        }

        private FarmSession.Candidate? ResolveFarmItem(FarmSession.Roll roll, int maximumLevel, Random random)
        {
            ItemDefinition definition;
            switch (roll.Category)
            {
                case "aid":
                case "treatment": definition = ItemDefinition.ForSupply(farmSupplies.treatment); break;
                case "cure":
                case "infection-cure": definition = ItemDefinition.ForSupply(farmSupplies.infectionCure); break;
                // These definitions are only eligible through the versioned special supply table.
                case EquipmentContent.GrenadeId:
                case EquipmentContent.MineId: return null;
                case "ammo.common": definition = ItemDefinition.Magazine; break;
                case "ammo.box": definition = ItemDefinition.MagazineBox; break;
                case "passive-gear":
                    // Split one sample into the tier ticket and the uniform draw within that tier.
                    // Preserve the legacy RNG draw count for subsequent categories.
                    double ticket = random.NextDouble() * 100;
                    int tierTicket = (int)ticket;
                    int tier = ScheduledLootSession.TierAt(roll.Seconds, tierTicket);
                    definition = EquipmentContent.ProductionCarriedGear(tier, maximumLevel, ticket - tierTicket);
                    if (definition == null) return null;
                    break;
                case "stock-frame":
                    // Old sessions used the same frame ID in their LV2 legacy table.
                    if (maximumLevel < 2) return null;
                    random.Next(1);
                    return new FarmSession.Candidate(EquipmentContent.Find(EquipmentContent.LightFrameId), 2);
                case "armor.basic": definition = InventoryCatalog.StartingArmor(Config.coreStartingArmor); break;
                case "primary":
                case "armor":
                    var kind = roll.Category == "primary" ? ItemKind.Primary : ItemKind.Armor;
                    var primaryClass = kind == ItemKind.Primary ? EquipmentContent.RollPrimaryClass(random.Next(100)) : PrimaryClass.None;
                    var eligible = farmEquipment.Where(item => item.Kind == kind && item.Level <= maximumLevel &&
                        (kind != ItemKind.Primary || item.Category == primaryClass)).ToArray();
                    if (eligible.Length == 0) return null;
                    definition = eligible[random.Next(eligible.Length)];
                    break;
                default:
                    definition = roll.Group == FarmSession.ApprovedArmorGroup ? InventoryCatalog.FindPickup(roll.Category) :
                        EquipmentContent.Find(roll.Category);
                    if (definition == null)
                    {
                        var candidates = EquipmentContent.Candidates(roll.Category).Where(item => item.Level <= maximumLevel).ToArray();
                        if (candidates.Length == 0) return null;
                        definition = candidates[random.Next(candidates.Length)];
                    }
                    break;
            }
            if (roll.Group == "installation" && definition.Installation.HasValue)
                return new FarmSession.Candidate(definition, 1);
            return definition.Level > 0 ? new FarmSession.Candidate(definition, definition.Level) : null;
        }

        private FarmPlacement PlaceFarmItem(FarmSession.Roll roll, FarmSession.Candidate candidate) =>
            PlaceFarmBundle(roll.Region, candidate.Definition, roll.Quantity, SupplySource.Farm);

        private int PlaceProductionSupport(int seconds)
        {
            // Use the approved installation tickets without reallocating the other outcomes.
            var choices = new CheckpointRandom(unchecked((matchSeed ^ 0x38a31) + seconds));
            var positions = new CheckpointRandom(unchecked((matchSeed ^ 0x38a32) + seconds));
            int placed = 0;
            for (int i = 0; i < ScheduledLootSession.SlotCount(LootGroup.Installation, seconds); i++)
            {
                var item = ProductionSupportForTicket(choices.Next(100));
                var outcome = item == null ? FarmPlacement.Unsupported : PlaceFarmBundle(-1, item, 1, SupplySource.Farm, positions);
                Farming.RecordLegacySupport(outcome);
                if (outcome == FarmPlacement.Spawned) placed++;
            }
            return placed;
        }

        private FarmPlacement PlaceFarmBundle(int region, ItemDefinition definition, int quantity, SupplySource source,
            Random positions = null)
        {
            Rect area = farmLayout.Bounds;
            if (region >= 0)
            {
                Vector2 center = farmLayout.regions[region].center;
                float radius = farmLayout.farmingRegionRadius;
                area = Rect.MinMaxRect(Mathf.Max(area.xMin, center.x - radius), Mathf.Max(area.yMin, center.y - radius),
                    Mathf.Min(area.xMax, center.x + radius), Mathf.Min(area.yMax, center.y + radius));
            }

            positions ??= positionRandom;
            for (int attempt = 0; attempt < 100; attempt++)
            {
                var proposed = new Vector3(Mathf.Lerp(area.xMin, area.xMax, (float)positions.NextDouble()), 0,
                    Mathf.Lerp(area.yMin, area.yMax, (float)positions.NextDouble()));
                if (!farmPositions.TryResolve(proposed, 1, out var point) ||
                    (point - farmLayout.formationStart).sqrMagnitude < 100 ||
                    supplyCrates.Any(crate => !crate.IsEmpty && (crate.Position - point).sqrMagnitude < 16)) continue;
                AddInventoryCrate(point, definition, quantity, source);
                return FarmPlacement.Spawned;
            }
            return FarmPlacement.NoPosition;
        }

        private void AddInventoryCrate(Vector3 point, ItemDefinition definition, int quantity, SupplySource source = SupplySource.Fixed)
        {
            if (definition.Kind is ItemKind.Primary or ItemKind.Armor)
            {
                supplyCrates.Add(new SupplyCrate(point, new ItemInstance(definition), equipmentPickupDistance, source));
                return;
            }

            var items = new ItemInstance[SupplyCrate.BundleUnits(definition, quantity)];
            for (int i = 0; i < items.Length; i++) items[i] = new ItemInstance(definition);
            supplyCrates.Add(new SupplyCrate(point, items, equipmentPickupDistance, source));
        }

        private bool ResolveFixedSupply(Vector3 requested, int floor, out Vector3 point) => farmPositions != null
            ? farmPositions.TryResolve(requested, floor, out point) : TryResolveSpawnPoint(requested, out point);

        internal const float InventoryLightRange = 300;

        internal bool PlaceInventoryLight(Vector3 origin, Vector3 point, ItemDefinition item)
        {
            var position = new Vector2(point.x, point.z);
            var offset = position - new Vector2(origin.x, origin.z);
            if (item.Effect is not (ItemEffect.Flare or ItemEffect.FlareTool) ||
                squadVision == null || farmLayout == null ||
                !float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z) ||
                !farmLayout.Bounds.Contains(position) || offset.sqrMagnitude > InventoryLightRange * InventoryLightRange)
                return false;

            AddPlanarReveal(point, item.Magnitude, item.Duration, RevealSource.InventoryIllumination);
            return true;
        }

        private bool VisibleSupply(SupplyCrate crate) => squadVision == null ||
            CanExploreMapPoint(crate.Position);

        internal bool DetectsSupplyWithRadar(SupplyCrate crate)
        {
            if (crate == null || crate.IsEmpty) return false;
            foreach (var unit in squad)
                if (unit != null && unit.TryGetComponent<Combatant>(out var actor) && actor.DetectsItem(crate.Position))
                    return true;
            return false;
        }

        private bool OnSameSupplyFloor(Vector3 member, Vector3 supply) => farmPositions == null ||
            (farmPositions.FindFloor(member, out int a) && farmPositions.FindFloor(supply, out int b) && a == b);
    }
}
