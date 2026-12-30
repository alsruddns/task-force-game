using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private (DevelopmentRosterMember Owner, GrowthSkill Slot)? supplyAim;
        private MapFloorRules ownedDevelopmentSupplyFloors;
        private MapFloorRules DevelopmentSupplyFloors => FloorRules ?? ownedDevelopmentSupplyFloors;
        private readonly System.Random trainingSupplyRandom = new();
        internal bool DevelopmentSupplyAiming => supplyAim.HasValue && supplyAim.Value.Owner == DevelopmentSkillMember;
        internal IReadOnlyList<SupplyCrate> DevelopmentSupplies => trainingRoster?.TrainingSupplies as IReadOnlyList<SupplyCrate>
            ?? Array.Empty<SupplyCrate>();
        internal SupplyActionResult? DevelopmentPickupResult { get; private set; }

        private void InitializeDevelopmentSupply()
        {
            DevelopmentPickupResult = null;
            if (FloorRules != null) return;
            ownedDevelopmentSupplyFloors = gameObject.AddComponent<MapFloorRules>();
            ownedDevelopmentSupplyFloors.BindLayout(mapPreview, selection);
        }

        private void StopDevelopmentSupply()
        {
            ClearDevelopmentPointAim();
            DevelopmentPickupResult = null;
            if (ownedDevelopmentSupplyFloors == null) return;
            ownedDevelopmentSupplyFloors.enabled = false;
            Destroy(ownedDevelopmentSupplyFloors);
            ownedDevelopmentSupplyFloors = null;
        }

        internal bool BeginDevelopmentSupply(GrowthSkill slot)
        {
            var member = DevelopmentSkillMember;
            if (member?.Logistics == null || slot is not (GrowthSkill.W or GrowthSkill.E) ||
                member.ReadSkill(slot).Block != SkillResult.None) return false;
            ClearDevelopmentPointAim();
            supplyAim = (member, slot);
            return true;
        }

        internal bool ConfirmDevelopmentSupply(Vector3 point, System.Random random = null)
        {
            if (!DevelopmentSupplyAiming) return false;
            var (member, slot) = supplyAim.Value;
            var unit = selection.Selected[0];
            if (!member.Logistics.TryScheduleSupply(slot, unit.transform.position, point, member.Clock,
                requested => ResolveDevelopmentSupplyLanding(unit, requested), random ?? trainingSupplyRandom)) return false;
            supplyAim = null;
            return true;
        }

        private Vector3? ResolveDevelopmentSupplyLanding(SquadUnit unit, Vector3 point)
        {
            var floors = DevelopmentSupplyFloors;
            if (floors == null || !floors.TryResolveAreaFloor(point, out _) ||
                !unit.Navigation.TrySpawnPosition(point, settings.MovementSettings.sampleRadius, out var landing) ||
                !floors.AllowsMoveSnap(point, landing)) return null;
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
            var logistics = DevelopmentSkillMember?.Logistics;
            if (logistics?.SupplyPending != true) return false;
            logistics.CancelSupply();
            return true;
        }

        internal void AdvanceDevelopmentSupply()
        {
            var floors = DevelopmentSupplyFloors;
            if (!DevelopmentTrainingActive || floors == null) return;
            if (supplyAim.HasValue && !DevelopmentSupplyAiming) supplyAim = null;
            var active = trainingUnits.Where(unit => !unit.HasExtracted).ToArray();
            var allies = active.Select(unit => (Inventory: unit.Inventory, Position: unit.transform.position, Floor:
                floors.FloorAt(unit.transform.position))).ToArray();
            for (int i = 0; i < active.Length; i++)
            {
                var unit = active[i];
                if (unit.SightFloor != allies[i].Floor) unit.SetSightFloor(allies[i].Floor);
                var member = trainingRoster.StateFor(unit.DeploymentMember);
                if (member.Logistics is not { } logistics) continue;
                logistics.AdvanceSupply(member.Clock, AddDevelopmentSupply);
                logistics.AdvanceAutoTransfer(member.Clock, allies[i].Position, allies[i].Floor, allies);
            }
        }

        private bool AddDevelopmentSupply(Vector3 landing, IReadOnlyList<(string Id, int Quantity)> contents)
        {
            if (DevelopmentSupplyFloors?.TryResolveAreaFloor(landing, out _) != true) return false;
            var crates = new List<SupplyCrate>(contents.Count);
            foreach (var entry in contents)
            {
                var definition = entry.Id switch
                {
                    "treatment" => ItemDefinition.ForSupply(settings.supplies.treatment),
                    "infection-cure" => ItemDefinition.ForSupply(settings.supplies.infectionCure),
                    _ => InventoryCatalog.FindPickup(entry.Id)
                };
                if (definition == null || entry.Quantity < 1) return false;
                var items = new ItemInstance[entry.Quantity];
                for (int i = 0; i < items.Length; i++) items[i] = new ItemInstance(definition);
                crates.Add(new SupplyCrate(landing, items, settings.supplies.pickupDistance, SupplySource.RadioSupport));
            }
            trainingRoster.TrainingSupplies.AddRange(crates);
            return true;
        }

        internal SupplyActionResult TakeDevelopmentSupply()
        {
            var member = DevelopmentSkillMember;
            if (member == null || member.Health <= 0 || DevelopmentTrainingPaused)
                return ReportDevelopmentPickup(SupplyActionResult.SelectOneLivingMember);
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
                    status = crate.Take(member.Inventory, alive: true, origin);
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
