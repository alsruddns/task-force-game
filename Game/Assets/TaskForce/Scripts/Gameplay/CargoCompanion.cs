using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    internal sealed class CargoCompanionCheckpoint
    {
        public string id, owner;
        public Vector3 position;
        public double health;
        public InventorySlotCheckpoint[] slots;

        internal bool Valid => CheckpointNumber.Vector(position) && double.IsFinite(health) &&
            health > 0 && health <= CargoCompanion.MaximumHealth && slots?.Length == UnitInventory.CargoSlots;
    }

    internal sealed class CargoCompanion : MonoBehaviour
    {
        internal const double MaximumHealth = 300;
        internal string Id { get; private set; }
        internal SquadUnit Owner { get; private set; }
        internal double Health { get; private set; }
        internal UnitInventory Inventory { get; private set; }

        internal void Initialize(CargoCompanionCheckpoint state, SquadUnit owner, UnitInventory inventory)
        {
            Id = state.id;
            Owner = owner;
            Health = state.health;
            Inventory = inventory;
        }

        internal CargoCompanionCheckpoint Capture(double now) => new()
        {
            id = Id, owner = Owner.UnitId, position = transform.position, health = Health,
            slots = Inventory.CaptureInventory(now).slots
        };
    }

    public sealed partial class Encounter
    {
        private readonly Dictionary<string, CargoCompanion> cargoCompanions = new(StringComparer.Ordinal);
        internal IReadOnlyDictionary<string, CargoCompanion> CargoCompanions => cargoCompanions;

        private bool CanRegisterSupportCompanion(SquadUnit owner, Vector3 position, int ownedOfRole) =>
            CoreMatch && !MatchEnded && owner != null && squad.Contains(owner) &&
            owner.TryGetComponent<Combatant>(out var actor) && actor.CanUseSkill &&
            actor.ClassRole == ClassSkills.Engineer && supportMap != null && CheckpointNumber.Vector(position) &&
            supportMap.Bounds.Contains(MapRoute.Flat(position)) && ownedOfRole < SupportCompanionRoleLimit &&
            cargoCompanions.Values.Count(unit => unit.Owner == owner) + repairCompanions.Values.Count(unit => unit.Owner == owner)
                < owner.Progression.SkillRank(GrowthSkill.R);

        internal (int Repair, int Cargo, int Limit) SupportCompanionPopulation(SquadUnit owner) =>
            (repairCompanions.Values.Count(unit => unit.Owner == owner),
                cargoCompanions.Values.Count(unit => unit.Owner == owner), owner.Progression.SkillRank(GrowthSkill.R));

        internal bool CanCreateSupportCompanion(SquadUnit owner, EngineerCompanionRole role)
        {
            if (owner == null || role is not (EngineerCompanionRole.Repair or EngineerCompanionRole.Cargo) ||
                !TryResolveSpawnPoint(owner.transform.position, out var ground)) return false;
            var population = SupportCompanionPopulation(owner);
            return CanRegisterSupportCompanion(owner, ground, role == EngineerCompanionRole.Repair ? population.Repair : population.Cargo);
        }

        internal bool CreateSupportCompanion(SquadUnit owner, EngineerCompanionRole role)
        {
            if (owner == null || !TryResolveSpawnPoint(owner.transform.position, out var ground)) return false;
            return role switch
            {
                EngineerCompanionRole.Repair => RegisterRepairCompanion(owner, ground, RepairCompanion.MaximumEnergy) != null,
                EngineerCompanionRole.Cargo => RegisterCargoCompanion(owner, ground) != null,
                _ => false
            };
        }

        private GameObject CreateSupportCompanionRoot(string name, Vector3 position, PrimitiveType shape)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = position;
            var marker = GameObject.CreatePrimitive(shape);
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = Vector3.up;
            marker.GetComponent<Collider>().enabled = false;
            marker.GetComponent<Renderer>().sharedMaterial = installationMaterial;
            return root;
        }

        internal CargoCompanion RegisterCargoCompanion(SquadUnit owner, Vector3 position)
        {
            int ownedCargo = cargoCompanions.Values.Count(unit => unit.Owner == owner);
            if (!CanRegisterSupportCompanion(owner, position, ownedCargo)) return null;
            var state = new CargoCompanionCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), position = position, health = CargoCompanion.MaximumHealth
            };
            return CreateCargoCompanion(state, owner, UnitInventory.CreateCargoPack());
        }

        private CargoCompanion CreateCargoCompanion(CargoCompanionCheckpoint state, SquadUnit owner, UnitInventory inventory)
        {
            var root = CreateSupportCompanionRoot("Cargo Companion", state.position, PrimitiveType.Cube);
            var companion = root.AddComponent<CargoCompanion>();
            companion.Initialize(state, owner, inventory);
            cargoCompanions.Add(state.id, companion);
            return companion;
        }

        private bool IsRegisteredCargo(CargoCompanion companion) => companion != null &&
            cargoCompanions.TryGetValue(companion.Id, out var registered) && registered == companion;

        internal SupplyActionResult CompleteCargoPickup(CargoCompanion companion, SupplyCrate crate, int revision)
        {
            if (MatchEnded || !IsRegisteredCargo(companion)) return SupplyActionResult.ActionBlocked;
            if (crate == null || !supplyCrates.Contains(crate) || crate.IsEmpty || crate.Revision != revision)
                return SupplyActionResult.EmptyCrate;
            var origin = companion.transform.position;
            if (!crate.InRange(origin) || !UnitInventory.InTransferRange(origin, crate.Position) ||
                !OnSameSupplyFloor(origin, crate.Position)) return SupplyActionResult.NoCrateInRange;
            return crate.TakeCargo(companion.Inventory);
        }

        internal SupplyActionResult TransferCargo(CargoCompanion source, SquadUnit ally, int slot, int quantity)
        {
            if (MatchEnded || !IsRegisteredCargo(source) || !CanHandleInventory(ally))
                return SupplyActionResult.TransferUnavailable;
            var position = source.transform.position;
            var destination = ally.transform.position;
            if (!UnitInventory.InTransferRange(position, destination)) return SupplyActionResult.TransferTooFar;
            if (!OnSameSupplyFloor(position, destination)) return SupplyActionResult.TransferDifferentFloor;
            if (!CanReachInstalledGround(ally.Navigation, position)) return SupplyActionResult.TransferPathBlocked;
            return source.Inventory.TransferCargoTo(ally.Inventory, slot, quantity)
                ? SupplyActionResult.ItemsTransferred : SupplyActionResult.TransferUnavailable;
        }

        internal bool RemoveCargoCompanion(string id)
        {
            if (id == null || !cargoCompanions.TryGetValue(id, out var companion)) return false;
            var landing = companion.transform.position;
            if (!companion.Inventory.StorageEmpty && !TryResolveSpawnPoint(landing, out landing)) return false;
            cargoCompanions.Remove(id);
            foreach (var items in companion.Inventory.DrainStorage())
            {
                if (items[0].Definition.Kind is ItemKind.Primary or ItemKind.Armor)
                    foreach (var item in items)
                        supplyCrates.Add(new SupplyCrate(landing, item, equipmentPickupDistance, SupplySource.Dropped));
                else
                    supplyCrates.Add(new SupplyCrate(landing, items, equipmentPickupDistance, SupplySource.Dropped));
            }
            companion.gameObject.SetActive(false);
            Destroy(companion.gameObject);
            return true;
        }
    }
}
