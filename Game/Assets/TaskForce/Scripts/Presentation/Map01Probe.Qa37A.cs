#if TF_INTERNAL_QA
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQaSupplyPackage(string version)
        {
            yield return null;
            var args = Environment.GetCommandLineArgs();
            bool checkLedger = version == "39A";
            int index = Array.IndexOf(args, "-tfQa" + version + "Smoke");
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null || TraitProfile.RegularProfileAllowed ||
                index + 2 >= args.Length || !Guid.TryParseExact(args[index + 1], "N", out var token) ||
                args[index + 2] is not ("save" or "continue"))
            {
                Application.Quit(2);
                yield break;
            }

            bool replay = args[index + 2] == "continue";
            string directory = Path.Combine(Path.GetTempPath(), "TaskForce-QA" + version + "-" + token.ToString("N"));
            if (Directory.Exists(directory) != replay)
            {
                Application.Quit(2);
                yield break;
            }

            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.UseIsolatedSaves(directory);
            GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            string slotName = "QA" + version + " support and wind";

            bool result;
            bool windBoundaryChecked = replay;
            bool ledgerChecked = false, lightChecked = false;
            if (replay)
            {
                result = command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok && slots.Count == 1;
                MapMatchCheckpoint saved = null;
                result = result && command.PlayerSaves.Read(MatchSaveType.Manual, slots[0].Id, false, profile, out saved) == CheckpointStatus.Ok &&
                    Press("Match Save Browser");
                if (result && GameObject.Find("Open Manual Saves")?.GetComponent<Button>().interactable == true)
                    result = Press("Open Manual Saves");
                result = result && Press("Continue Slot 0");
                Debug.Log($"TFQA{version} Continue menu: saved={saved != null}; clicked={result}.");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                var locker = encounter?.Installations.SingleOrDefault();
                string storedId = saved?.entities.installations.SingleOrDefault()?.storage[0].items.SingleOrDefault()?.id;
                result = result && encounter != null && encounter.RunId == saved.runId &&
                    encounter.Wind is WindState restored && restored.interval == 1 && restored.Matches(saved.wind) &&
                    locker?.Kind == InstallationKind.SupplyStorage && locker.Storage.At(0)?.InstanceId.ToString("N") == storedId;
                Debug.Log($"TFQA{version} Continue state: encounter={encounter != null}; storage={locker != null}; windInterval={encounter?.Wind?.interval}; savedItem={storedId != null}; match={result}.");
                if (result)
                {
                    command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers[0], false);
                    command.GetComponent<RtsInputController>().SelectInstallation(locker);
                    yield return null;
                    bool opened = Press("Operate installation");
                    bool withdrawn = opened && Press("Supply storage withdraw 0");
                    bool itemFound = Enumerable.Range(0, UnitInventory.GeneralSlots).Any(slot =>
                        command.SquadMembers[0].Inventory.At(slot)?.InstanceId.ToString("N") == storedId);
                    result = withdrawn && locker.Storage.StorageEmpty && itemFound;
                    Debug.Log($"TFQA{version} Continue storage: opened={opened}; withdrawn={withdrawn}; item={itemFound}.");
                }
                if (result && checkLedger)
                {
                    var captured = saved.entities.farm.lootLedger;
                    var lightTool = Enumerable.Range(0, UnitInventory.GeneralSlots).Select(command.SquadMembers[0].Inventory.At)
                        .FirstOrDefault(item => item?.Definition.Id == "flare-tool");
                    lightChecked = lightTool?.Charges == 2 && encounter.FlareVision.Areas.Count == 1 &&
                        encounter.FlareVision.Areas[0].Id.ToString("N") == saved.entities.flares.SingleOrDefault()?.id;
                    encounter.AdvanceFarm(210);
                    ledgerChecked = captured != null &&
                        JsonUtility.ToJson(captured) == JsonUtility.ToJson(encounter.Farming.LootLedgerSnapshot()) &&
                        Press("Pause Match") && CheckQaSupplyDetails(230);
                    result = lightChecked && ledgerChecked;
                }
            }
            else
            {
                result = DeployRosterForProbe(command, profile, 1) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming);
                yield return null;
                var encounter = command.ActiveEncounter;
                var unit = command.SquadMembers.FirstOrDefault();
                result = result && unit != null &&
                    InstallationResumeFixture.WarpForPlacement(unit, CampfirePad, Vector3.back);
                if (result)
                {
                    var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
                    var kit = new ItemInstance(InventoryCatalog.FindPickup("gear.medical"));
                    command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                    result = unit.Inventory.TryStore(lockerItem) && unit.Inventory.TryStore(kit) &&
                        command.UseInventorySlot(0) == SupplyActionResult.AimItem &&
                        command.PlaceInventoryFlare(unit, 0, lockerItem, CampfirePad) == SupplyActionResult.Installing;
                    if (result)
                    {
                        encounter.AdvanceInstallations(Time.timeAsDouble + lockerItem.Definition.Duration + .01, .01f);
                        var locker = encounter.Installations.SingleOrDefault();
                        command.GetComponent<RtsInputController>().SelectInstallation(locker);
                        yield return null;
                        result = locker != null && Press("Operate installation") && Press("Supply storage deposit 1") &&
                            locker.Storage.At(0) == kit && Press("Close supply storage");
                    }
                    if (result && checkLedger)
                    {
                        var pile = encounter.SupplyCrates.FirstOrDefault(crate => crate.Source == SupplySource.Farm &&
                            !crate.IsEmpty && crate.Equipment?.Id == "flare-tool");
                        if (pile != null && unit.Navigation.Agent.Warp(pile.Position))
                        {
                            yield return null;
                            var toolPosition = unit.transform.position + Vector3.right;
                            var input = command.GetComponent<RtsInputController>();
                            if (Press("Take Treatment Button") && Press("Inventory F1"))
                            {
                                input.ConfirmInventoryPoint(toolPosition);
                                var area = encounter.FlareVision.Areas;
                                lightChecked = unit.Inventory.At(0)?.Charges == 2 && area.Count == 1 &&
                                    area[0].Center == toolPosition && area[0].Radius == 200 && area[0].Planar &&
                                    encounter.CanSquadSee(toolPosition + Vector3.up * 25 + Vector3.right * 199);
                            }
                        }
                        result = lightChecked && InstallationResumeFixture.WarpForPlacement(unit, CampfirePad, Vector3.back);
                        if (result) encounter.AdvanceFarm(210);
                    }
                    if (result)
                    {
                        encounter.Evacuation.Advance(179.99 - encounter.Evacuation.Elapsed);
                        result = encounter.Wind?.interval == 0;
                        encounter.Evacuation.Advance(.02);
                        yield return null;
                        windBoundaryChecked = result && encounter.Wind?.interval == 1 &&
                            GameObject.Find("Wind Status")?.GetComponent<Text>().text.Length > 0;
                        result = windBoundaryChecked && Press("Pause Match");
                        if (result && checkLedger)
                        {
                            ledgerChecked = CheckQaSupplyDetails(230);
                            result = ledgerChecked;
                        }
                        // The probe stopped roaming while arranging the fixture. Persist a resumable paused run.
                        var roaming = encounter.Roaming.Snapshot;
                        roaming.stopped = false;
                        result = result && encounter.Roaming.TryRestore(roaming) && Press("Create Match Save");
                    }
                    if (result)
                    {
                        GameObject.Find("Match Slot Name").GetComponent<InputField>().text = slotName;
                        result = Press("Confirm Match Save") &&
                            command.PlayerSaves.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok &&
                            slots.Count == 1 && slots[0].Name == slotName;
                    }
                }
            }

            bool recordingOff = GetComponent<Map01PerformanceMonitor>() == null;
            result = result && recordingOff;
            Debug.Log($"TFQA{version}: phase={args[index + 2]}; windBoundaryChecked={windBoundaryChecked}; defaultRecordingOff={recordingOff}; light={lightChecked}; supplyLedger={ledgerChecked}; pass={result}.");
            Application.Quit(result ? 0 : 2);
        }
        private static bool CheckQaSupplyDetails(int expectedAttempts)
        {
            if (!Press("Open Loot Details")) return false;
            string Cell(string column) => GameObject.Find("Loot LootTotal " + column)?.GetComponent<Text>().text;
            bool valid = Cell("LootAttempted") == expectedAttempts.ToString() &&
                Cell("LootPlan") == "115" &&
                int.TryParse(Cell("LootPiles"), out int piles) && piles > 0 && piles < expectedAttempts &&
                int.TryParse(Cell("LootUnits"), out int units) && units > piles &&
                int.TryParse(Cell("LootSkipped"), out int skipped) && skipped > 0 &&
                int.TryParse(Cell("LootNoPosition"), out int noPosition) && piles + skipped + noPosition == expectedAttempts;
            Debug.Log($"QA supply details: attempts={Cell("LootAttempted")}; piles={Cell("LootPiles")}; units={Cell("LootUnits")}; skipped={Cell("LootSkipped")}; noPosition={Cell("LootNoPosition")}.");
            return Press("Close Loot Details") && valid;
        }

    }
}
#endif
