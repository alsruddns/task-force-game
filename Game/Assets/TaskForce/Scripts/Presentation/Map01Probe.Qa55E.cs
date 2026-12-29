#if TF_INTERNAL_QA
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQa55E()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            if (!Check55E(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null &&
                !TraitProfile.RegularProfileAllowed && command.PlayerSaves == null && !command.QaRolePreview,
                "isolated player")) yield break;

            if (!Check55E(DeployRosterForProbe(command, new TraitProfile(), 1), "deploy roster")) yield break;
            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            if (!Check55E(roaming.Created == 0 && roaming.Skipped == roaming.Planned, "noncombat fixture")) yield break;

            yield return null;
            yield return null;
            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            if (!Check55E(Press("Pause Match") && Press("Open Loot Details"), "open supply details")) yield break;
            string schedule = GameObject.Find("Loot Round Schedule")?.GetComponent<Text>()?.text;
            if (!Check55E(encounter.Farming.NextLootRoundSeconds == 210 &&
                schedule == UiText.Get("LootLedgerScope", 0, 0, 115, 3, 30) &&
                Press("Close Loot Details") && Press("Resume Match"), "next supply round")) yield break;

            var pack = EquipmentContent.Find("gear.energy");
            var active = new ItemInstance(pack);
            var spare = new ItemInstance(pack);
            double capacity = actor.MaximumEnergy;
            double energy = actor.Energy;
            if (!Check55E(unit.Inventory.TryStore(active) && unit.Inventory.TryStore(spare) &&
                unit.Inventory.ActivePassiveItem(ItemEffect.EnergyPack) == active &&
                actor.MaximumEnergy == capacity + pack.BonusCapacity && actor.Energy == energy, "one active pack")) yield break;
            yield return null;
            if (!Check55E(GameObject.Find("Inventory F1")?.GetComponentInChildren<Text>()?.text ==
                    "F1  " + UiText.Get("InventoryEnergyPackActive", UiText.Get(pack.LabelKey)) &&
                GameObject.Find("Inventory F2")?.GetComponentInChildren<Text>()?.text ==
                    "F2  " + UiText.Get("InventoryEnergyPackSpare", UiText.Get(pack.LabelKey)), "pack slot labels")) yield break;

            const string warehouseId = "39e6d12d63fc40fa8a8ad515ce3ac0b2";
            var door = FindObjectsByType<EnvironmentPart>(FindObjectsSortMode.None).SingleOrDefault(part => part.partId == warehouseId);
            if (!Check55E(door != null, "authored warehouse door")) yield break;
            if (!Check55E(MapRoute.TryGround(MapRoute.Flat(door.transform.position + Vector3.back * 4), out var outside) &&
                unit.Navigation.Agent.Warp(outside) && command.TogglePassageDoor(door) == "PassageClosed",
                "close warehouse door")) yield break;
            if (!Check55E(encounter.CaptureCheckpoint(out var savedDoor) == CheckpointStatus.Ok, "capture warehouse door"))
                yield break;
            var row = savedDoor.entities.environmentParts.Single(part => part.id == warehouseId);
            row.id = row.id.ToUpperInvariant();
            if (!Check55E(row.passageClosed && encounter.PreviewCheckpoint(savedDoor, out _) == CheckpointStatus.Ok &&
                command.TogglePassageDoor(door) == "PassageOpened", "preview case-insensitive door identity")) yield break;

            var sequence = new WindCycle(savedDoor.matchSeed);
            int boundary = Enumerable.Range(1, 16).Select(index => index * WindCycle.IntervalSeconds)
                .FirstOrDefault(seconds => sequence.At(seconds) is { direction: WindDirection.North, speed: >= 15 });
            var start = new Vector3(-1050, 0, -1200);
            if (!Check55E(boundary > 0 && SetEnvironmentFixture(encounter, false, WeatherKind.Clear) &&
                unit.Navigation.Agent.Warp(start), "wind walking fixture")) yield break;
            encounter.Evacuation.Advance(boundary - encounter.Evacuation.Elapsed);
            var wind = encounter.Wind.Value;
            if (!Check55E(command.MoveSelected(start + Vector3.forward * 30).Status == MoveCommandStatus.Success &&
                Mathf.Abs(unit.Navigation.Agent.speed - (actor.WalkSpeed -
                    wind.HeadwindWalkPenalty * Map01Layout.MetersPerSecondPerStat)) < .001f, "north walking penalty")) yield break;
            yield return null;
            if (!Check55E(GameObject.Find("Wind Update Timing")?.GetComponent<Text>()?.text?.Contains(
                UiText.Get("WindWalkPenalty", UiText.Get("WindNorth"), wind.HeadwindWalkPenalty)) == true &&
                command.PlayerSaves == null, "wind HUD and isolated profile")) yield break;

            Debug.Log("TFQA55E_UI pass=True nextSupply=3:30 energy=active/spare door=stable-guid walk=headwind isolated=True");
            Application.Quit(0);
        }

        private static bool Check55E(bool passed, string step)
        {
            if (!passed)
            {
                Debug.LogError("TFQA55E_UI failure: " + step);
                Application.Quit(2);
            }

            return passed;
        }
    }
}
#endif
