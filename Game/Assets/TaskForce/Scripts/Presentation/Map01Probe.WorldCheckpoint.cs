using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private static bool WorldCheckpointSmokeRequested =>
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore08B2") >= 0;

        internal static bool PrepareWorldCheckpointFixture(UnitCommand command, Map01Layout map)
        {
            var encounter = command.ActiveEncounter;
            if (!PrepareCheckpointFixture(encounter, map)) return Failed("timeline");
            var actor = encounter.SquadCombatants[0];
            var unit = actor.InstallationOwner;
            var origin = new Vector3(-1050, 0, -1200);
            Vector3 previousPosition = unit.transform.position;

            var obsolete = encounter.SpawnMonster(origin + Vector3.right * 6, "infected-standard");
            if (obsolete == null) return Failed("initial monster");
            string removedMonster = obsolete.WorldEntityId.ToString("N");
            obsolete.Damage(int.MaxValue);
            var giant = encounter.SpawnMonster(origin + Vector3.right * 8, "experiment-giant");
            var titan = encounter.SpawnMonster(origin + Vector3.right * 10, "titan");
            if (!ReferenceEquals(obsolete, giant) || titan == null || giant.WorldEntityId.ToString("N") == removedMonster)
                return Failed("pooled life");
            giant.ReceiveDirectHealthDamage(77);
            titan.ReceiveDirectHealthDamage(137);
            encounter.AdvanceFarm(220);

            var picked = encounter.SupplyCrates.FirstOrDefault(crate => !crate.IsEmpty && crate.ContainsInfectionCure);
            if (picked == null) return Failed("fixed supply");
            string removedSupply = picked.EntityId.ToString("N");
            var formerFloorItem = picked.CaptureSupply(Time.timeAsDouble, 1).items[0].id;
            if (picked.Take(unit.Inventory, true, picked.Position) != SupplyActionResult.Collected ||
                unit.Inventory.At(0)?.InstanceId.ToString("N") != formerFloorItem) return Failed("fixed supply identity");

            var box = new ItemInstance(ItemDefinition.MagazineBox);
            var donor = encounter.SquadCombatants[1].InstallationOwner;
            if (!donor.Inventory.TryStore(box) || !donor.Inventory.TransferTo(unit.Inventory, 0, 1) ||
                command.ActiveEncounter.DropInventory(unit, 1, 1) != SupplyActionResult.EquipmentDropped)
                return Failed("dropped inventory");

            if (!Place("placed-light", out var lit) || !Place("placed-light", out var dark) ||
                !Place("generator", out var generator) || !Place("barricade", out var destroyed)) return Failed("installations");
            lit.ToggleLight();
            lit.Damage(45);
            lit.Advance(1);
            generator.TransferEnergy(17);
            string removedInstallation = destroyed.EntityId.ToString("N");
            destroyed.Damage(int.MaxValue);

            if (!TryPlacement(out var radarPoint) || !encounter.InstallLegacyReconReveal(radarPoint,
                new SkillRankData(0, 0, duration: 35, areaRadius: 250), Time.timeAsDouble, unit.UnitId) ||
                !encounter.PlaceTrainingFlare(origin, 120, 30)) return Failed("vision");

            if (!unit.Navigation.Agent.Warp(previousPosition)) return Failed("restore fixture position");
            if (encounter.CaptureCheckpoint(out var saved) != CheckpointStatus.Ok) return Failed("snapshot");
            return saved.entities.monsters.All(monster => monster.id != removedMonster) &&
                saved.entities.supplies.All(supply => supply.id != removedSupply) &&
                saved.entities.installations.All(installation => installation.id != removedInstallation) &&
                saved.entities.supplies.Any(supply => supply.source == SupplySource.Dropped &&
                    supply.items.Any(item => item.id == box.InstanceId.ToString("N")));

            bool Place(string definition, out InstalledStructure result)
            {
                result = null;
                var item = new ItemInstance(InventoryCatalog.FindPickup(definition));
                if (!TryPlacement(out var position) ||
                    !unit.Navigation.Agent.Warp(position + Vector3.right * .8f) ||
                    !unit.Inventory.TryStore(item)) return false;
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => unit.Inventory.At(index) == item);
                double now = Time.timeAsDouble;
                if (!encounter.BeginItemInstallation(actor, slot, item, position, 0, now)) return false;
                encounter.AdvanceInstallations(now + 4, .01f);
                result = encounter.Installations.FirstOrDefault(value => value.Item == item);
                return result != null;
            }

            bool TryPlacement(out Vector3 point)
            {
                foreach (var zone in map.terrainZones)
                {
                    if (!zone.allowsPlacement || zone.floor != 1) continue;
                    for (float x = zone.bounds.xMin + 2; x < zone.bounds.xMax - 1; x += 4)
                    for (float z = zone.bounds.yMin + 2; z < zone.bounds.yMax - 1; z += 4)
                    {
                        var candidate = new Vector3(x, 0, z);
                        if (encounter.PlacementFloors.CheckPlacement(candidate, Time.timeAsDouble) == MapPlacementResult.Placed)
                        {
                            point = candidate;
                            return true;
                        }
                    }
                }
                point = default;
                return false;
            }

            static bool Failed(string at)
            {
                Debug.Log("TFCORE08B2 fixture failed at " + at);
                return false;
            }
        }

        internal static bool WorldCheckpointMatches(Encounter encounter, MapMatchCheckpoint saved)
        {
            int liveActors = encounter.Actors.Count;
            int liveSupplies = encounter.SupplyCrates.Count;
            int liveInstallations = encounter.Installations.Count;
            int liveFarmingCycles = encounter.Farming.Cycles;
            if (encounter.PreviewCheckpoint(saved, out var preview) != CheckpointStatus.Ok || preview.Entities == null ||
                preview.RunId != saved.runId || saved.CanResume) return false;
            var world = preview.Entities;
            var giant = world.Monsters.Values.FirstOrDefault(monster => monster.Definition?.Id == "experiment-giant" &&
                monster.State.source == MonsterSpawnSource.Independent);
            var titan = world.Monsters.Values.FirstOrDefault(monster => monster.Definition?.Id == "titan");
            var light = world.Installations.Values.FirstOrDefault(value => value.State.lightOn);
            var dark = world.Installations.Values.FirstOrDefault(value => value.State.kind == InstallationKind.Light && !value.State.lightOn);
            var generator = world.Installations.Values.FirstOrDefault(value => value.State.kind == InstallationKind.Generator);
            var millis = Time.timeAsDouble;
            return giant?.State.health == 1723 && titan?.State.health == 6863 &&
                world.Monsters.Values.Any(monster => monster.State.source == MonsterSpawnSource.Wave) &&
                world.Monsters.Values.Any(monster => monster.State.source == MonsterSpawnSource.Roaming && monster.PatrolRandom != null) &&
                world.Supplies.Values.Any(crate => crate.Source == SupplySource.Fixed) &&
                world.Supplies.Values.Any(crate => crate.Source == SupplySource.Farm) &&
                world.Supplies.Values.Any(crate => crate.Source == SupplySource.Dropped && crate.Equipment?.Kind == ItemKind.MagazineBox) &&
                world.Installations.Count == 3 && light != null && light.State.health < light.State.maximum && dark != null && generator?.State.energy < 110 &&
                light.Illuminates(light.State.position + Vector3.forward * 10) &&
                !dark.Illuminates(dark.State.position + Vector3.forward * 10) &&
                world.Radar.Areas.Count == 1 && world.Radar.Covers(saved.entities.radar[0].point, millis) &&
                world.Flares.Covers(saved.entities.flares[0].point, millis) &&
                world.Farm.Cycles == saved.entities.farm.cycles && world.FarmPosition.Snapshot.draws == saved.entities.farm.position.draws &&
                encounter.Actors.Count == liveActors && encounter.SupplyCrates.Count == liveSupplies &&
                encounter.Installations.Count == liveInstallations && encounter.Farming.Cycles == liveFarmingCycles;
        }
    }
}
