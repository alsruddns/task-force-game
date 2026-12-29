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
            bool checkSupportPresentation = version == "41A";
            bool checkLedger = version is "39A" or "41A";
            int farmElapsed = checkSupportPresentation ? 1890 : 210;
            int expectedAttempts = checkSupportPresentation ? 1160 : 230;
            int expectedPlan = checkSupportPresentation ? 125 : 115;
            int index = Array.IndexOf(args, "-tfQa" + version + "Smoke");
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null || TraitProfile.RegularProfileAllowed ||
                index + 2 >= args.Length || !Guid.TryParseExact(args[index + 1], "N", out var token) ||
                args[index + 2] is not ("save" or "continue"))
            {
                Application.Quit(2);
                yield break;
            }

            bool replay = args[index + 2] == "continue";
            bool checkLegacyCrossLoad = replay && (version is "37A" or "39A") && args.Contains("-tfQaLegacyCrossLoad");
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
                if (checkLegacyCrossLoad && (!result || command.ActiveEncounter == null))
                {
                    Debug.LogError($"TFQA41C: {version} cross-load did not restore the encounter.");
                    Application.Quit(2);
                    yield break;
                }
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                var locker = encounter?.Installations.SingleOrDefault();
                string storedId = saved?.entities.installations.SingleOrDefault()?.storage[0].items.SingleOrDefault()?.id;
                result = result && encounter != null && encounter.RunId == saved.runId &&
                    encounter.Wind is WindState restored && restored.interval == 1 && restored.Matches(saved.wind) &&
                    locker?.Kind == InstallationKind.SupplyStorage && locker.Storage.At(0)?.InstanceId.ToString("N") == storedId;
                Debug.Log($"TFQA{version} Continue state: encounter={encounter != null}; storage={locker != null}; windInterval={encounter?.Wind?.interval}; savedItem={storedId != null}; match={result}.");
                if (result && checkLegacyCrossLoad)
                    result = VerifyLegacyCrossLoad(version, encounter, saved);
                if (result && checkSupportPresentation)
                {
                    var member = command.SquadMembers[0];
                    bool restoredSupport = member.CurrentSupportAction is { Phase: SupportActionPhase.Approaching };
                    command.GetComponent<UnitSelection>().SelectSingle(member, false);
                    command.Issue(Order.Stop);
                    result = restoredSupport && member.CurrentSupportAction == null &&
                        QaLockerVisual(encounter, locker, SupportPropVisualState.StorageOccupied) &&
                        InstallationResumeFixture.WarpForPlacement(member, CampfirePad, Vector3.back);
                    Debug.Log($"TFQA{version} support restored={restoredSupport}; interrupted={member.CurrentSupportAction == null}; fallback={result}.");
                }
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
                    encounter.AdvanceFarm(farmElapsed);
                    ledgerChecked = captured != null &&
                        JsonUtility.ToJson(captured) == JsonUtility.ToJson(encounter.Farming.LootLedgerSnapshot()) &&
                        Press("Pause Match") && CheckQaSupplyDetails(expectedAttempts, expectedPlan);
                    result = lightChecked && ledgerChecked;
                }
            }
            else
            {
                result = (checkSupportPresentation ? DeployAutoMedicalProbe(3) : DeployRosterForProbe(command, profile, 1)) &&
                    SkipQaSmokeRoaming(command.ActiveEncounter.Roaming);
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
                    if (result && checkSupportPresentation)
                    {
                        yield return null;
                        result = Press("Cancel installation action") && unit.Inventory.At(0) == lockerItem &&
                            GameObject.Find("Status")?.GetComponent<Text>().text == UiText.Get("InstallationWorkInterrupted") &&
                            command.PlaceInventoryFlare(unit, 0, lockerItem, CampfirePad) == SupplyActionResult.Installing;
                    }
                    if (result)
                    {
                        encounter.AdvanceInstallations(Time.timeAsDouble + lockerItem.Definition.Duration + .01, .01f);
                        var locker = encounter.Installations.SingleOrDefault();
                        command.GetComponent<RtsInputController>().SelectInstallation(locker);
                        yield return null;
                        result = locker != null && Press("Operate installation") && Press("Supply storage deposit 1") &&
                            locker.Storage.At(0) == kit && Press("Close supply storage") &&
                            (!checkSupportPresentation || QaLockerVisual(encounter, locker, SupportPropVisualState.StorageOccupied));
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
                        if (result) encounter.AdvanceFarm(farmElapsed);
                    }
                    if (result)
                    {
                        encounter.Evacuation.Advance(179.99 - encounter.Evacuation.Elapsed);
                        result = encounter.Wind?.interval == 0;
                        encounter.Evacuation.Advance(.02);
                        yield return null;
                        windBoundaryChecked = result && encounter.Wind?.interval == 1 &&
                            GameObject.Find("Wind Status")?.GetComponent<Text>().text.Length > 0;
                        result = windBoundaryChecked && (!checkSupportPresentation || StartQaPendingSupport(command)) &&
                            Press("Pause Match");
                        if (result && checkLedger)
                        {
                            ledgerChecked = CheckQaSupplyDetails(expectedAttempts, expectedPlan);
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
        private static bool VerifyLegacyCrossLoad(string version, Encounter encounter, MapMatchCheckpoint saved)
        {
            var farm = encounter.Farming;
            var expected = saved.entities.supplies.ToDictionary(pile => pile.id);
            var active = encounter.SupplyCrates.Where(pile => !pile.IsEmpty).ToArray();
            var ledger = farm.LootLedgerSnapshot();
            var savedLedger = saved.entities.farm.lootLedger;
            bool missingHistory = savedLedger == null || savedLedger.IsEmptySerializationPlaceholder;
            bool correctHistory = ledger != null && (missingHistory
                ? !ledger.fixedKnown && ledger.firstRecordedCycle == saved.entities.farm.cycles &&
                    farm.ReadScheduledLootTotals() == (0L, 0L, 0L, saved.entities.farm.cycles)
                : JsonUtility.ToJson(ledger) == JsonUtility.ToJson(savedLedger));

            double now = Time.timeAsDouble;
            bool samePiles = active.Length == expected.Count && active.All(pile =>
                expected.TryGetValue(pile.EntityId.ToString("N"), out var row) &&
                pile.CaptureSupply(now, row.floor).items.Select(item => item.id).SequenceEqual(row.items.Select(item => item.id)));
            var chest = encounter.Installations.SingleOrDefault();
            bool sameChest = chest?.EntityId.ToString("N") == saved.entities.installations.SingleOrDefault()?.id;
            int cycles = farm.Cycles;
            int count = encounter.SupplyCrates.Count;
            encounter.AdvanceFarm(farm.LastLootRoundSeconds);
            bool noReplay = farm.Cycles == cycles && cycles == saved.entities.farm.cycles &&
                encounter.SupplyCrates.Count == count;
            Debug.Log($"TFQA41C {version}: ground={active.Length}; sameItemIds={samePiles}; sameChest={sameChest}; " +
                $"history={(missingHistory ? "partial" : "complete")}; historyVerified={correctHistory}; cycles={cycles}; noReplay={noReplay}.");
            return samePiles && sameChest && correctHistory && noReplay;
        }

        private static bool QaLockerVisual(Encounter encounter, InstalledStructure locker, SupportPropVisualState state)
        {
            var props = new System.Collections.Generic.List<SupportPropVisual>();
            encounter.ReadWorldSupportProps(props);
            return props.Any(prop => prop.WorldEntityId == locker.EntityId && prop.ItemInstanceId == locker.Item.InstanceId &&
                prop.DefinitionId == "supply-storage" && prop.State == state &&
                prop.Fallback == SupportPropFallback.InstallationPlaceholder) &&
                locker.GetComponentInChildren<Renderer>()?.enabled == true;
        }

        private static bool StartQaPendingSupport(UnitCommand command)
        {
            var medic = command.SquadMembers[0];
            var patient = command.SquadMembers[2];
            var actor = patient.GetComponent<Combatant>();
            if (!MapRoute.TryGround(new Vector2(-1050, -1200), out var start) ||
                !MapRoute.TryGround(new Vector2(-1050, -1160), out var destination) ||
                !medic.Navigation.Agent.Warp(start) || !patient.Navigation.Agent.Warp(destination) ||
                medic.Progression.InvestSkill(GrowthSkill.Q, 0) != InvestmentResult.Applied ||
                !actor.TryApplyInjury(Injury.Minor, Time.timeAsDouble)) return false;

            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            if (!Begin()) return false;
            command.Issue(Order.Stop);
            bool interrupted = medic.CurrentSupportAction == null && actor.HasInjury(Injury.Minor) &&
                GameObject.Find("Status")?.GetComponent<Text>().text ==
                    UiText.Get("SupportInterrupted", UiText.Get(SkillCatalog.Find(ClassSkills.FirstAidId).LabelKey));
            bool pending = interrupted && Begin();
            Debug.Log($"TFQA41A support HUD: interrupted={interrupted}; pending={pending}.");
            return pending;

            bool Begin()
            {
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.Q, append: false);
                return input.AimingSkill && input.SubmitAimedSkill(new SkillTarget(default, actor)) == SkillResult.Moving &&
                    medic.CurrentSupportAction is { Phase: SupportActionPhase.Approaching };
            }
        }

        private static bool CheckQaSupplyDetails(int expectedAttempts, int expectedPlan)
        {
            if (!Press("Open Loot Details")) return false;
            string Cell(string column) => GameObject.Find("Loot LootTotal " + column)?.GetComponent<Text>().text;
            bool valid = Cell("LootAttempted") == expectedAttempts.ToString() &&
                Cell("LootPlan") == expectedPlan.ToString() &&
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
