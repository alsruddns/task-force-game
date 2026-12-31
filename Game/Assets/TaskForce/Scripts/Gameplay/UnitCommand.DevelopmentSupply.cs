using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private (DevelopmentRosterMember Owner, GrowthSkill Slot, string GearId, DevelopmentGearGroup? GearGroup)? supplyAim;
        internal bool DevelopmentGearRollUnavailable { get; private set; }
        private MapFloorRules ownedDevelopmentSupplyFloors;
        private MapSupplyPlacement developmentSupplyPlacement;
        private MapFloorRules DevelopmentSupplyFloors => FloorRules ?? ownedDevelopmentSupplyFloors;
        internal bool DevelopmentSupplySurfaceDisplayed(Vector3 point) =>
            DevelopmentSupplyFloors?.IsExplorationFloorDisplayed(point) ?? true;
        private readonly System.Random trainingSupplyRandom = new();
        internal bool DevelopmentSupplyAiming => supplyAim.HasValue && supplyAim.Value.Owner == DevelopmentSkillMember;
        internal bool DevelopmentGearRequestChoosing => DevelopmentSupplyAiming &&
            supplyAim.Value.Slot == GrowthSkill.R && supplyAim.Value.GearId == null && !supplyAim.Value.GearGroup.HasValue;
        internal DevelopmentGearGroup? DevelopmentGearRequestGroup => DevelopmentSupplyAiming ? supplyAim.Value.GearGroup : null;

        internal IReadOnlyList<SupplyCrate> DevelopmentSupplies => trainingRoster?.TrainingSupplies as IReadOnlyList<SupplyCrate>
            ?? Array.Empty<SupplyCrate>();
        internal SupplyActionResult? DevelopmentPickupResult { get; private set; }

        private void InitializeDevelopmentSupply()
        {
            DevelopmentPickupResult = null;
            developmentSupplyPlacement = new MapSupplyPlacement(mapPreview);
            if (FloorRules != null) return;
            ownedDevelopmentSupplyFloors = gameObject.AddComponent<MapFloorRules>();
            ownedDevelopmentSupplyFloors.BindLayout(mapPreview, selection);
        }

        private void StopDevelopmentSupply()
        {
            ClearDevelopmentPointAim();
            DevelopmentPickupResult = null;
            developmentSupplyPlacement = null;
            if (ownedDevelopmentSupplyFloors == null) return;
            ownedDevelopmentSupplyFloors.enabled = false;
            Destroy(ownedDevelopmentSupplyFloors);
            ownedDevelopmentSupplyFloors = null;
        }

        internal bool BeginDevelopmentSupply(GrowthSkill slot)
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member == null) return false;
            var status = member.ReadSkill(slot);
            if (status.Block != SkillResult.None ||
                status.Action is not (DevelopmentAction.SupplyRequest or DevelopmentAction.RadioSupply)) return false;
            ClearDevelopmentPointAim();
            DevelopmentGearRollUnavailable = false;
            member.Inventory.CancelAutomaticRecovery();
            supplyAim = (member, slot, null, null);
            return true;
        }

        internal bool SelectDevelopmentGearRequest(string id)
        {
            if (DevelopmentTrainingPaused || !DevelopmentGearRequestChoosing || DevelopmentSupplySchedule.CatalogSupplyRecord(id) != null ||
                !DevelopmentSupplySchedule.AllowsGearRequest(id, TrainingEnvironment.Elapsed, trainingRoster.SupplySchedule.TierPolicy) || GearRequestCapped(id)) return false;
            supplyAim = (supplyAim.Value.Owner, GrowthSkill.R, id, null);
            return true;
        }

        internal bool SelectDevelopmentGearRequestGroup(DevelopmentGearGroup group)
        {
            if (DevelopmentTrainingPaused || !DevelopmentGearRequestChoosing || !DevelopmentSupplySchedule.IsGearRequestGroup(group))
                return false;
            supplyAim = (supplyAim.Value.Owner, GrowthSkill.R, null, group);
            return true;
        }

        internal bool ConfirmDevelopmentSupply(Vector3 point, System.Random random = null, float yaw = 0)
        {
            if (!DevelopmentSupplyAiming || DevelopmentGearRequestChoosing || DevelopmentTrainingPaused) return false;
            DevelopmentGearRollUnavailable = false;
            var (member, slot, gearId, gearGroup) = supplyAim.Value;
            if (member.ReadSkill(slot).Block != SkillResult.None) return false;
            var unit = selection.Selected[0];
            var environment = TrainingEnvironment;
            if (slot == GrowthSkill.Training)
            {
                var landing = ResolveWeatherAdjustedDevelopmentSupplyLanding(unit, point, environment, yaw);
                if (!landing.HasValue || !member.BeginRadioPreparation(slot, landing.Value, environment.Map?.farming)) return false;
                unit.Navigation.Stop();
                unit.Navigation.CancelSprint();
                supplyAim = null;
                return true;
            }
            if (!member.Logistics.TryScheduleSupply(slot, unit.transform.position, point, member.Clock,
                requested => ResolveWeatherAdjustedDevelopmentSupplyLanding(unit, requested, environment, yaw),
                random ?? trainingSupplyRandom, gearId, environment.Elapsed, gearGroup, GearRequestCapped,
                trainingRoster.SupplySchedule.TierPolicy))
            {
                DevelopmentGearRollUnavailable = member.Logistics.GearRollUnavailable;
                return false;
            }
            supplyAim = null;
            return true;
        }

        private bool GearRequestCapped(string id) => DevelopmentSupplySchedule.RequestTier(id) == 3 &&
            trainingRoster.SupplySchedule.GeneratedTierThree(id) + trainingRoster.Formation.Members.Count(member =>
                trainingRoster.StateFor(member)?.Logistics?.PendingGearId == id) >= ScheduledLootSession.TierThreePerId;

        private Vector3? ResolveWeatherAdjustedDevelopmentSupplyLanding(SquadUnit unit, Vector3 point,
            DevelopmentEnvironment environment, float yaw)
        {
            var floors = DevelopmentSupplyFloors;
            var landing = ResolveDevelopmentSupplyLanding(unit, point);
            if (!landing.HasValue || !float.IsFinite(yaw)) return null;
            var weather = environment.Weather.Active;
            if (weather.Kind != WeatherKind.Gust || weather.Level is < 1 or > 4) return landing;
            int orderSeed = environment.Capture().Seed ^ BitConverter.SingleToInt32Bits((float)environment.Elapsed);
            var offset = Encounter.SupplyGustOffset(orderSeed, weather, point, yaw);
            var shifted = ResolveDevelopmentSupplyLanding(unit, point + offset);
            return shifted.HasValue && floors.FloorAt(landing.Value) == floors.FloorAt(shifted.Value) ? shifted : null;
        }

        private Vector3? ResolveDevelopmentSupplyLanding(SquadUnit unit, Vector3 point)
        {
            var floors = DevelopmentSupplyFloors;
            if (floors == null || !floors.TryResolveAreaFloor(point, out _) ||
                !unit.Navigation.TrySpawnPosition(point, settings.MovementSettings.sampleRadius, out var landing) ||
                !floors.AllowsMoveSnap(point, landing) ||
                developmentSupplyPlacement?.TryResolveLanding(landing, out _) != true) return null;
            return landing;
        }

        internal bool CancelDevelopmentSupply()
        {
            if (!DevelopmentTrainingActive) return false;
            if (DevelopmentSupplyAiming)
            {
                supplyAim = null;
                return true;
            }
            if (DevelopmentSkillMember is { PendingRadioSlot: GrowthSkill.Training } radio)
                return radio.CancelRadioPreparation();
            var logistics = DevelopmentSkillMember?.Logistics;
            if (logistics?.SupplyPending != true) return false;
            logistics.CancelSupply();
            return true;
        }

        internal void AdvanceDevelopmentSupply()
        {
            var floors = DevelopmentSupplyFloors;
            if (!DevelopmentTrainingActive || DevelopmentTrainingPaused || floors == null) return;
            if (supplyAim.HasValue && !DevelopmentSupplyAiming) supplyAim = null;
            var active = trainingUnits.Where(unit => !unit.HasExtracted).ToArray();
            var allies = active.Where(CanHandleDevelopmentInventory).Select(unit => (Inventory: unit.Inventory,
                Position: unit.transform.position, Floor: floors.FloorAt(unit.transform.position))).ToArray();
            for (int i = 0; i < active.Length; i++)
            {
                var unit = active[i];
                int floor = floors.FloorAt(unit.transform.position);
                if (unit.SightFloor != floor) unit.SetSightFloor(floor);
                var member = trainingRoster.StateFor(unit.DeploymentMember);
                if (member.Logistics is not { } logistics) continue;
                logistics.AdvanceSupply(member.Clock, AddDevelopmentSupply);
                if (CanHandleDevelopmentInventory(unit))
                    logistics.AdvanceAutoTransfer(member.Clock, unit.transform.position, floor, allies);
            }
        }

        private bool AddDevelopmentSupply(Vector3 landing, IReadOnlyList<(string Id, int Quantity)> contents)
        {
            if (developmentSupplyPlacement?.TryResolveLanding(landing, out _) != true) return false;
            var crates = new List<SupplyCrate>(contents.Count);
            string tierThree = null;
            foreach (var entry in contents)
            {
                var definition = ResolveDevelopmentItem(entry.Id);
                if (definition == null || entry.Quantity < 1) return false;
                if (definition.Kind is ItemKind.Armor or ItemKind.Part || DevelopmentSupplySchedule.IsCatalogSupplyRecord(definition))
                {
                    if (contents.Count != 1 || entry.Quantity != 1 ||
                        !DevelopmentSupplySchedule.AllowsGearRequest(entry.Id, TrainingEnvironment.Elapsed, trainingRoster.SupplySchedule.TierPolicy)) return false;
                    if (definition.Level == 3) tierThree = entry.Id;
                    if (definition.Kind == ItemKind.Armor)
                    {
                        crates.Add(new SupplyCrate(landing, new ItemInstance(definition), settings.supplies.pickupDistance, SupplySource.RadioSupport));
                        continue;
                    }
                }
                var items = new ItemInstance[entry.Quantity];
                for (int i = 0; i < items.Length; i++) items[i] = new ItemInstance(definition);
                crates.Add(new SupplyCrate(landing, items, settings.supplies.pickupDistance, SupplySource.RadioSupport));
            }
            return tierThree == null ? Publish() : trainingRoster.SupplySchedule.TryDeliverTierThree(tierThree, Publish);

            bool Publish()
            {
                trainingRoster.TrainingSupplies.AddRange(crates);
                return true;
            }
        }

        private void ScanDevelopmentAutomaticPickup(double now)
        {
            if (!DevelopmentMapOrdersAvailable || now < nextAutomaticPickupScan) return;
            nextAutomaticPickupScan = now + .12;
            foreach (var unit in selection.Selected)
            {
                if (!unit.Navigation.CanCollectAlongRoute) continue;
                var member = trainingRoster.StateFor(unit.DeploymentMember);
                if (member is not { Health: > 0, PracticeInactive: false, DevelopmentActionLocked: false } ||
                    unit.HasExtracted || member.Inventory.IsUsing || member.AutomaticPickup.Allowed == 0) continue;
                CollectDevelopmentAlongRoute(unit, member);
            }
        }

        private void CollectDevelopmentAlongRoute(SquadUnit unit, DevelopmentRosterMember member)
        {
            var origin = unit.transform.position;
            var floors = DevelopmentSupplyFloors;
            if (floors == null || !floors.TryResolveAreaFloor(origin, out int floor)) return;
            uint allowed = member.AutomaticPickup.Allowed;
            SupplyCrate nearest = null;
            List<SupplyCrate> source = null;
            float closest = float.PositiveInfinity;
            FindNearest(trainingRoster.TrainingSupplies);
            FindNearest(trainingRoster.FixedSupplies);
            FindNearest(trainingRoster.DroppedGear);
            FindNearest(trainingRoster.ScheduledSupplies);
            if (nearest == null) return;

            var result = nearest.TakeLoose(member.Inventory, allowPartial: nearest.Source != SupplySource.InitialSuppliesQa);
            if (result == SupplyActionResult.Collected && nearest.IsEmpty) source.Remove(nearest);
            if (result == SupplyActionResult.InventoryFull) unit.Navigation.CancelAutomaticPickupTravel();
            ReportDevelopmentPickup(result);

            void FindNearest(List<SupplyCrate> crates)
            {
                foreach (var crate in crates)
                {
                    float distance = (origin - crate.Position).sqrMagnitude;
                    if (distance >= closest || !Encounter.WithinAutomaticPickupRange(distance) ||
                        !crate.MatchesAutomaticPickup(allowed) ||
                        !floors.TryResolveAreaFloor(crate.Position, out int supplyFloor) || floor != supplyFloor ||
                        !CanExploreDevelopmentMapPoint(crate.Position) || !unit.Navigation.CanReachDirectly(crate.Position))
                        continue;
                    nearest = crate;
                    source = crates;
                    closest = distance;
                }
            }
        }

        internal SupplyActionResult TakeDevelopmentSupply()
        {
            var member = DevelopmentSkillMember;
            if (member == null || member.Health <= 0 || DevelopmentTrainingPaused)
                return ReportDevelopmentPickup(SupplyActionResult.SelectOneLivingMember);
            if (member.DevelopmentActionLocked) return ReportDevelopmentPickup(SupplyActionResult.ActionBlocked);
            var unit = selection.Selected[0];
            var origin = unit.transform.position;
            var floors = DevelopmentSupplyFloors;
            if (floors == null || !floors.TryResolveAreaFloor(origin, out int floor))
                return ReportDevelopmentPickup(SupplyActionResult.NoCrateInRange);
            var result = Take(trainingRoster.TrainingSupplies);
            if (result == SupplyActionResult.NoCrateInRange) result = Take(trainingRoster.FixedSupplies);
            if (result == SupplyActionResult.NoCrateInRange) result = Take(trainingRoster.DroppedGear);
            if (result == SupplyActionResult.NoCrateInRange) result = Take(trainingRoster.ScheduledSupplies);
            return ReportDevelopmentPickup(result);

            SupplyActionResult Take(List<SupplyCrate> crates)
            {
                var status = SupplyActionResult.NoCrateInRange;
                for (int i = 0; i < crates.Count; i++)
                {
                    var crate = crates[i];
                    if (!crate.InRange(origin) || !floors.TryResolveAreaFloor(crate.Position, out int supplyFloor) ||
                        floor != supplyFloor) continue;
                    System.Action<ItemInstance> placeReplacement = null;
                    if (crates != trainingRoster.DroppedGear && crate.MarkerItem?.Definition.Kind == ItemKind.Armor &&
                        member.Inventory.At(UnitInventory.ArmorSlot)?.Definition.Id == InventoryCatalog.StartingArmorId)
                        placeReplacement = armor => trainingRoster.DroppedGear.Add(new SupplyCrate(
                            crate.Position, armor, settings.supplies.pickupDistance, SupplySource.Dropped));
                    status = crate.Take(member.Inventory, alive: true, origin, placeReplacement: placeReplacement,
                        allowPartial: crate.Source != SupplySource.InitialSuppliesQa);
                    if (status != SupplyActionResult.Collected) continue;
                    if (crate.IsEmpty) crates.RemoveAt(i);
                    break;
                }
                return status;
            }
        }

        private SupplyActionResult ReportDevelopmentPickup(SupplyActionResult result) =>
            (DevelopmentPickupResult = result).Value;
    }
}
