using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01PlayerSaveTests
    {
        private string folder;
        private float originalScale;
        private string isolatedDisplayPreference;

        [SetUp]
        public void Configure()
        {
            originalScale = Time.timeScale;
            folder = Path.Combine(Path.GetTempPath(), "TaskForce-PlayerSaveTests-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void Cleanup()
        {
            Time.timeScale = originalScale;
            if (isolatedDisplayPreference != null)
            {
                PlayerPrefs.DeleteKey(isolatedDisplayPreference);
                isolatedDisplayPreference = null;
            }
            if (!Directory.Exists(folder)) return;
            foreach (string category in Directory.GetDirectories(folder))
            {
                foreach (string file in Directory.GetFiles(category)) File.Delete(file);
                Directory.Delete(category);
            }
            Directory.Delete(folder);
        }

        private static List<SupportPropVisual> WorldSupportProps(Encounter encounter)
        {
            var props = new List<SupportPropVisual>();
            encounter.ReadWorldSupportProps(props);
            return props;
        }

        private static SupportPropVisual InstalledSupportProp(Encounter encounter, InstalledStructure structure)
        {
            var visual = WorldSupportProps(encounter).Single(prop => prop.WorldEntityId == structure.EntityId);
            Assert.That(visual.DefinitionId, Is.EqualTo(structure.Item.Definition.Id));
            Assert.That(visual.ItemInstanceId, Is.EqualTo(structure.Item.InstanceId));
            Assert.That(visual.Position, Is.EqualTo(structure.transform.position));
            Assert.That(visual.Rotation, Is.EqualTo(structure.transform.rotation));
            Assert.That(visual.Floor, Is.EqualTo(1));
            Assert.That(visual.Fallback, Is.EqualTo(SupportPropFallback.InstallationPlaceholder));
            Assert.That(structure.GetComponentInChildren<Renderer>().enabled, Is.True);
            return visual;
        }

        private static string HudStatus() => GameObject.Find("Status").GetComponent<Text>().text;

        [UnityTest]
        public IEnumerator ContinueProjectsTheSameWaveNoticeWithoutRevealingTheRescueSiteEarly()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);
            Assert.That(GameObject.Find("Wave Radio Message"), Is.Null);

            Map01Probe.PrepareAlertFixture(encounter);
            yield return null;
            string site = encounter.Evacuation.Snapshot.siteId;
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);
            Assert.That(GameObject.Find("Wave Radio Message").GetComponent<Text>().text, Does.Contain("28"));
            Click("Pause Match");
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Alert window";
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Open Manual Saves");
            Click("Continue Slot 0");
            yield return null;
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter.Evacuation.Snapshot.siteId, Is.EqualTo(site));
            command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers[0], false);
            Assert.That(GameObject.Find("Selected").GetComponent<Text>().text, Is.EqualTo(UiText.Get("SelectionFloor", 1, 1, 1)));
            Assert.That(encounter.SurvivalWaves.Notice?.Wave, Is.EqualTo(1));
            Assert.That(GameObject.Find("Wave Radio Message"), Is.Not.Null);
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);
            encounter.Evacuation.Advance(2700 - encounter.Evacuation.Elapsed);
            yield return null;
            Assert.That(encounter.Evacuation.VisibleSiteId, Is.EqualTo(site));
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Not.Null);
            command.Display.Toggle(HudDisplay.MapObjectives);
            command.Display.Toggle(HudDisplay.WaveRadio);
            yield return null;
            Assert.That(GameObject.Find("Wave Radio Message"), Is.Null);
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);
            Assert.That(GameObject.Find("Evacuation Timing"), Is.Not.Null);
            Assert.That(GameObject.Find("Survival Wave Timer"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator SandboxTimelineIsIndependentOfStandardMatchAndAccount()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return SaveGeneratorAndReturn(profile, "Before Sandbox");

            command = Object.FindFirstObjectByType<UnitCommand>();
            var formation = command.GetComponent<FormationPanel>();
            Assert.That(command.ActiveEncounter, Is.Null);
            string beforeAccount = profile.Encode();
            var beforeFiles = Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                .ToDictionary(path => path, File.ReadAllBytes);
            Assert.That(beforeFiles, Is.Not.Empty);
            float scale = Time.timeScale;
            Click("Open Sandbox Mode");
            Assert.That(formation.BlocksWorldInput, Is.True);
            var slider = GameObject.Find("Sandbox Preview Time").GetComponent<Slider>();
            Assert.That(slider.maxValue, Is.EqualTo(3300));
            Assert.That(PhaseText(), Is.EqualTo(UiText.Get("SandboxHidden", "45:00")));
            slider.value = 2699;
            Assert.That(PhaseText(), Is.EqualTo(UiText.Get("SandboxHidden", "0:01")));
            Click("Sandbox Reveal");
            Assert.That(slider.value, Is.EqualTo(2700));
            Assert.That(PhaseText(), Is.EqualTo(UiText.Get("SandboxIncoming", "5:00")));
            slider.value = 2999;
            Assert.That(PhaseText(), Is.EqualTo(UiText.Get("SandboxIncoming", "0:01")));
            Click("Sandbox Arrival");
            Assert.That(slider.value, Is.EqualTo(3000));
            Assert.That(PhaseText(), Is.EqualTo(UiText.Get("SandboxBoarding", "5:00")));
            Click("Sandbox Deadline");
            Assert.That(slider.value, Is.EqualTo(3300));
            Assert.That(PhaseText(), Is.EqualTo(UiText.Get("SandboxClosed")));
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(Time.timeScale, Is.EqualTo(scale));

            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var beforePose = camera.CaptureMatchPose();
            var originalUnits = command.SquadMembers.ToArray();
            var originalPositions = originalUnits.Select(unit => unit.transform.position).ToArray();
            Click("Enter Sandbox Session");
            var preview = command.SandboxMember;
            Assert.That(preview, Is.Not.Null);
            Assert.That(preview.UnitId, Is.EqualTo("map01-sandbox-avatar"));
            var sandboxInitialPosition = preview.transform.position;
            var sandboxInitialRotation = preview.transform.rotation;
            var sandboxInitialCamera = camera.CaptureMatchPose();
            var sandboxInitialRecovery = command.SandboxRecovery;
            string[] sandboxInitialOptions = command.SandboxSupplyOptions.Select(item => item.Id).ToArray();
            Assert.That(preview.GetComponent<Combatant>(), Is.Null);
            Assert.That(preview.Inventory.Capacity, Is.EqualTo(UnitInventory.GeneralSlots));
            Assert.That(preview.Inventory.HasEquipmentSlots, Is.False);
            Assert.That(command.SandboxSupplyOptions.Select(item => item.Id),
                Is.EqualTo(new[] { "treatment", "infection-cure", "energy", "stamina" }));
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.AcceptsWorldInput, Is.False);
            Assert.That(originalUnits.Select(unit => unit.gameObject.activeSelf), Is.All.False);
            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().GameplayCanvas.enabled, Is.False);
            Assert.That(GameObject.Find("Exit Sandbox Session"), Is.Not.Null);
            yield return null;
            Assert.That(command.AcceptsSandboxInput, Is.True);
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.False);
            Assert.That(command.SandboxMember, Is.SameAs(preview));

            Click("Place Sandbox treatment");
            Assert.That(command.SandboxPiles.Single().MarkerItem.Definition.Id, Is.EqualTo("treatment"));
            Assert.That(GameObject.Find("Place Sandbox stamina").GetComponent<Button>().interactable, Is.False);
            Assert.That(preview.Inventory.Count("treatment"), Is.Zero);
            var start = preview.transform.position;
            Vector3 target = default;
            Vector2 targetPointer = default;
            bool foundUnobscuredGround = false;
            foreach (var direction in new[] { Vector2.left, Vector2.down, Vector2.up, Vector2.right })
            {
                if (!MapRoute.TryGround(MapRoute.Flat(start) + direction * 8, out target) ||
                    !preview.Navigation.TryPlan(target, new UnityEngine.AI.NavMeshPath())) continue;
                camera.FocusMapPoint(target);
                targetPointer = camera.ViewCamera.WorldToScreenPoint(target);
                if (SupplyMarkers.Pick(camera.ViewCamera, command.SandboxPiles, targetPointer,
                    UnitCommand.SandboxSupplyVisibility) != null) continue;
                foundUnobscuredGround = true;
                break;
            }
            Assert.That(foundUnobscuredGround, Is.True);
            yield return null;
            var input = command.GetComponent<RtsInputController>();
            input.IssueWorldMove(targetPointer);
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            double deadline = Time.realtimeSinceStartupAsDouble + 5;
            while (Vector3.Distance(preview.transform.position, target) > 1 && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(Vector3.Distance(preview.transform.position, target), Is.LessThanOrEqualTo(1));

            Click("Pick Up Sandbox Supply");
            Assert.That(command.SandboxSupplyNotice, Is.EqualTo("SandboxSupplyTooFar"));
            Assert.That(command.SandboxPiles.Count, Is.EqualTo(1));
            Click("Cancel Sandbox Supply");
            Assert.That(command.SandboxPiles, Is.Empty);
            Assert.That(preview.Inventory.Count("treatment"), Is.Zero);

            int stackLimit = command.SandboxSupplyOptions[0].StackLimit;
            for (int pick = 0; pick <= stackLimit; pick++)
            {
                Click("Place Sandbox treatment");
                var groundSupply = command.SandboxPiles.Single();
                Vector2 pointer = camera.ViewCamera.WorldToScreenPoint(groundSupply.Position + Vector3.up * .5f);
                input.IssueWorldMove(pointer);
                Assert.That(command.SandboxPiles, Is.Empty);
                Assert.That(preview.Inventory.Count("treatment"), Is.EqualTo(pick + 1));
                input.IssueWorldMove(pointer);
                Assert.That(preview.Inventory.Count("treatment"), Is.EqualTo(pick + 1));
            }
            Assert.That(preview.Inventory.Quantity(0), Is.EqualTo(stackLimit));
            Assert.That(preview.Inventory.Quantity(1), Is.EqualTo(1));
            Assert.That(GameObject.Find("Sandbox Temporary Inventory").GetComponent<Text>().text,
                Does.Contain(UiText.Get("SandboxSupplyStack", UiText.Get("ItemTreatment"), stackLimit)));

            Click("Use Sandbox Slot 1");
            Assert.That(command.SandboxSupplyNotice, Is.EqualTo("SandboxRecoveryNoEffect"));
            Assert.That(preview.Inventory.Count("treatment"), Is.EqualTo(stackLimit + 1));

            Click("Set Sandbox Recovery Sample");
            Assert.That(command.SandboxRecovery, Is.EqualTo((1d, 0d, 0d, true)));
            Click("Use Sandbox Slot 1");
            Assert.That(preview.Inventory.IsUsing, Is.True);
            Assert.That(preview.Inventory.Count("treatment"), Is.EqualTo(stackLimit + 1));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(command.SandboxMember, Is.SameAs(preview));
            Assert.That(preview.Inventory.IsUsing, Is.False);
            Assert.That(command.SandboxRecovery, Is.EqualTo((1d, 0d, 0d, true)));
            Assert.That(preview.Inventory.Count("treatment"), Is.EqualTo(stackLimit + 1));

            foreach (string id in new[] { "infection-cure", "energy", "stamina" })
            {
                Click("Place Sandbox " + id);
                Click("Pick Up Sandbox Supply");
                Assert.That(preview.Inventory.Count(id), Is.EqualTo(1));
            }

            foreach (int slot in new[] { 0, 2, 3, 4 })
            {
                var item = preview.Inventory.At(slot).Definition;
                int count = preview.Inventory.Count(item.Id);
                var beforeEffect = command.SandboxRecovery;
                Click("Use Sandbox Slot " + (slot + 1));
                Assert.That(preview.Inventory.PendingUseSlot, Is.EqualTo(slot));
                Assert.That(preview.Inventory.Count(item.Id), Is.EqualTo(count));
                Assert.That(command.SandboxRecovery, Is.EqualTo(beforeEffect));
                yield return new WaitForSeconds(item.UseTime + .05f);
                Assert.That(preview.Inventory.IsUsing, Is.False);
                Assert.That(preview.Inventory.Count(item.Id), Is.EqualTo(count - 1));

                var cap = command.SandboxRecoveryMaximum;
                var expected = beforeEffect;
                switch (slot)
                {
                    case 0: expected.Health = Math.Min(cap.Health, 1 + item.TreatmentHealing); break;
                    case 2: expected.Affected = false; break;
                    case 3: expected.Energy = Math.Min(cap.Energy, item.Magnitude); break;
                    case 4: expected.Stamina = Math.Min(cap.Stamina, item.Magnitude); break;
                }
                Assert.That(command.SandboxRecovery, Is.EqualTo(expected));
            }

            Click("Use Sandbox Slot 1");
            yield return new WaitForSeconds(command.SandboxSupplyOptions[0].UseTime + .05f);
            Assert.That(command.SandboxRecovery.Health, Is.EqualTo(command.SandboxRecoveryMaximum.Health));
            Assert.That(command.ActiveEncounter, Is.Null);

            Click("Grant Sandbox Storage");
            int chestSlot = Enumerable.Range(0, preview.Inventory.Capacity)
                .Single(slot => preview.Inventory.At(slot)?.Definition.Id == "supply-storage");
            var chestItem = preview.Inventory.At(chestSlot);
            // The production storage regression uses this same authored placement pad.
            var placement = Map01Probe.CampfirePad;
            var placementRules = command.SandboxPlacementFloors;
            Assert.That(placementRules, Is.Not.Null);
            preview.Navigation.Stop();
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(preview, placement, Vector3.back), Is.True);
            yield return null;
            Assert.That(Vector3.Distance(preview.transform.position, placement), Is.LessThanOrEqualTo(Encounter.PlacementReach),
                $"Avatar {preview.transform.position}, placement {placement}");
            Assert.That(placementRules.FloorAt(preview.transform.position), Is.EqualTo(placementRules.FloorAt(placement)));
            Assert.That(placementRules.CheckPlacement(placement, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            camera.FocusMapPoint(placement);
            yield return null;
            Vector2 placementPointer = camera.ViewCamera.WorldToScreenPoint(placement);
            Click("Aim Sandbox Storage");
            Assert.That(command.SandboxInstallationAiming, Is.True);
            input.ConfirmSandboxInstallation(placementPointer);
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(preview.Inventory.At(chestSlot), Is.SameAs(chestItem));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(command.SandboxMember, Is.SameAs(preview));
            Assert.That(command.SandboxInstallationWorking, Is.False);
            Assert.That(preview.Inventory.At(chestSlot), Is.SameAs(chestItem));
            Assert.That(placementRules.CheckPlacement(placement, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));

            Click("Aim Sandbox Storage");
            input.ConfirmSandboxInstallation(placementPointer);
            yield return new WaitForSeconds(chestItem.Definition.Duration + .05f);
            var chest = command.SandboxInstallation;
            Assert.That(chest, Is.Not.Null);
            Assert.That(chest.Item, Is.SameAs(chestItem));
            Assert.That(chest.Health, Is.EqualTo(chestItem.Definition.Magnitude));
            Assert.That(preview.Inventory.Count("supply-storage"), Is.Zero);
            Assert.That(placementRules.CheckPlacement(chest.transform.position, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Occupied));

            int treatmentBeforeDeposit = preview.Inventory.Count("treatment");
            Click("Deposit Sandbox Storage");
            Assert.That(chest.Storage.Count("treatment"), Is.EqualTo(1));
            Assert.That(preview.Inventory.Count("treatment"), Is.EqualTo(treatmentBeforeDeposit - 1));
            Click("Retrieve Sandbox Storage");
            Assert.That(command.SandboxInstallationWorking, Is.False);
            Assert.That(command.SandboxSupplyNotice, Is.EqualTo("SandboxStorageNotEmpty"));
            Assert.That(command.SandboxInstallation, Is.SameAs(chest));
            Click("Withdraw Sandbox Storage");
            Assert.That(chest.Storage.StorageEmpty, Is.True);
            Assert.That(preview.Inventory.Count("treatment"), Is.EqualTo(treatmentBeforeDeposit));

            Click("Retrieve Sandbox Storage");
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Click("Cancel Sandbox Storage");
            Assert.That(command.SandboxInstallation, Is.SameAs(chest));
            Click("Retrieve Sandbox Storage");
            yield return new WaitForSeconds((float)Encounter.InstallationRecoverySeconds + .05f);
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(preview.Inventory.Count("supply-storage"), Is.EqualTo(1));
            Assert.That(Enumerable.Range(0, preview.Inventory.Capacity).Select(preview.Inventory.At), Does.Contain(chestItem));
            Assert.That(chestItem.InstallationHealth, Is.EqualTo(chestItem.Definition.Magnitude));
            Assert.That(placementRules.CheckPlacement(placement, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));

            Click("Aim Sandbox Storage");
            input.ConfirmSandboxInstallation(placementPointer);
            yield return new WaitForSeconds(chestItem.Definition.Duration + .05f);
            Assert.That(command.SandboxInstallation, Is.Not.Null);

            Click("Place Sandbox stamina");
            Assert.That(command.SandboxPiles.Single().MarkerItem.Definition.Id, Is.EqualTo("stamina"));
            Click("Set Sandbox Recovery Sample");
            // Withdrawal can merge treatment into an existing stack in a different slot.
            int treatmentSlot = Enumerable.Range(0, preview.Inventory.Capacity)
                .First(slot => preview.Inventory.At(slot)?.Definition.Id == "treatment");
            Click("Use Sandbox Slot " + (treatmentSlot + 1));
            var firstPack = preview.Inventory;
            Assert.That(firstPack.IsUsing, Is.True);
            Click("Reset Sandbox Session");
            CheckReset();
            Assert.That(firstPack.IsUsing, Is.False);
            yield return new WaitForSeconds(command.SandboxSupplyOptions[0].UseTime + .05f);
            CheckReset();

            Click("Grant Sandbox Storage");
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(preview, placement, Vector3.back), Is.True);
            camera.FocusMapPoint(placement);
            yield return null;
            Click("Aim Sandbox Storage");
            input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(placement));
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Click("Reset Sandbox Session");
            CheckReset();
            yield return new WaitForSeconds(chestItem.Definition.Duration + .05f);
            CheckReset();

            void CheckReset()
            {
                Assert.That(command.SandboxMember, Is.SameAs(preview));
                Assert.That(Vector3.Distance(preview.transform.position, sandboxInitialPosition), Is.LessThan(.01f));
                Assert.That(Quaternion.Angle(preview.transform.rotation, sandboxInitialRotation), Is.LessThan(.1f));
                var pose = camera.CaptureMatchPose();
                Assert.That(pose.focus, Is.EqualTo(sandboxInitialCamera.focus));
                Assert.That(pose.pitch, Is.EqualTo(sandboxInitialCamera.pitch));
                Assert.That(pose.zoom, Is.EqualTo(sandboxInitialCamera.zoom));
                Assert.That(preview.Navigation.HasDestination, Is.False);
                Assert.That(preview.Inventory.StorageEmpty, Is.True);
                Assert.That(preview.Inventory.IsUsing, Is.False);
                Assert.That(command.SandboxRecovery, Is.EqualTo(sandboxInitialRecovery));
                Assert.That(command.SandboxSupplyOptions.Select(item => item.Id), Is.EqualTo(sandboxInitialOptions));
                Assert.That(command.SandboxPiles, Is.Empty);
                Assert.That(command.SandboxInstallation, Is.Null);
                Assert.That(command.SandboxInstallationAiming || command.SandboxInstallationWorking, Is.False);
                Assert.That(placementRules.CheckPlacement(placement, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            }

            Click("Exit Sandbox Session");
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(placementRules.CheckPlacement(placement, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(command.SandboxPiles, Is.Empty);
            Assert.That(preview.Inventory, Is.Null);
            Assert.That(command.SandboxMember, Is.Null);
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.SquadMembers, Is.EqualTo(originalUnits));
            Assert.That(originalUnits.Select(unit => unit.transform.position), Is.EqualTo(originalPositions));
            Assert.That(camera.CaptureMatchPose().focus, Is.EqualTo(beforePose.focus));
            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().GameplayCanvas.enabled, Is.True);
            Assert.That(formation.SaveMenuOpen, Is.True);
            slider = GameObject.Find("Sandbox Preview Time").GetComponent<Slider>();
            Assert.That(slider.value, Is.EqualTo(3300));
            Click("Reset Sandbox Time");
            Assert.That(slider.value, Is.Zero);
            Click("Sandbox Arrival");
            Assert.That(formation.HandleSaveMenuEscape(), Is.True);
            Assert.That(formation.SaveMenuOpen, Is.False);
            Click("Open Sandbox Mode");
            Assert.That(GameObject.Find("Sandbox Preview Time").GetComponent<Slider>().value, Is.Zero);
            Click("Close Sandbox Mode");
            Assert.That(profile.Encode(), Is.EqualTo(beforeAccount));
            Assert.That(Directory.GetFiles(folder, "*", SearchOption.AllDirectories), Is.EquivalentTo(beforeFiles.Keys));
            foreach (var file in beforeFiles)
                Assert.That(File.ReadAllBytes(file.Key), Is.EqualTo(file.Value));

            var (resumed, saved) = ContinueGeneratorSave(profile, "Before Sandbox");
            Assert.That(resumed.ActiveEncounter.IsProductionSurvival, Is.True);
            Assert.That(resumed.ActiveEncounter.Evacuation.Elapsed, Is.EqualTo(saved.evacuation.elapsed).Within(1));
            Assert.That(resumed.ActiveEncounter.Evacuation.Phase, Is.EqualTo(EvacuationPhase.Hidden));
            Assert.That(resumed.ActiveEncounter.Evacuation.CanBoard, Is.False);

            static string PhaseText() => GameObject.Find("Sandbox Timeline Phase").GetComponent<Text>().text;
        }

        [UnityTest]
        public IEnumerator ResultSummaryKeepsRecordedTotalsAndUnknownLegacyHistory()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.PrepareRosterProbe(command, profile, 2), Is.True);
            for (int i = 1; i <= 2; i++)
            {
                var name = GameObject.Find("Member name " + i).GetComponent<InputField>();
                name.text = "Morgan";
                name.onEndEdit.Invoke(name.text);
            }
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            string[] unitIds = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
            var first = new MemberMatchStats { id = command.SquadMembers[0].DeploymentMember.Id, allyHp = 13.5 };
            first.direct[1].hp = 5;
            first.direct[3] = new MatchImpact { hp = 100, shield = 10 };
            var second = new MemberMatchStats { id = command.SquadMembers[1].DeploymentMember.Id, selfHp = 8, receivedHp = 21.5 };
            second.installation[3].hp = 20;
            second.direct[4] = new MatchImpact { hp = 60, shield = 4, kills = 1 };
            var team = new MemberMatchStats { allyHp = 13.5, selfHp = 8, receivedHp = 21.5 };
            team.direct[1] = first.direct[1];
            team.direct[3] = first.direct[3];
            team.installation[3] = second.installation[3];
            team.direct[4] = second.direct[4];
            var snapshot = new MatchStatisticsSnapshot
            {
                team = team, members = new[] { first, second }, environmentMonsters = new MatchImpact[MatchStatistics.GradeBuckets]
            };
            var active = new RestoredSquadMember(new SquadMemberCheckpoint { life = SquadLife.Active },
                null, null, null, default, null, default, null);
            encounter.Statistics.Restore(snapshot, new[] { active, active }, encounter.StatisticsTime);
            yield return null;
            yield return SaveGeneratorAndReturn(profile, "Recorded statistics");
            (command, _) = ContinueGeneratorSave(profile, "Recorded statistics");

            encounter = command.ActiveEncounter;
            Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(unitIds));
            Assert.That(Map01Probe.FinishReturnRecordFixture(command), Is.True);
            yield return null;
            yield return null;
            var recorded = encounter.Settlement.match;
            Assert.That(recorded.outcome, Is.EqualTo(EvacuationOutcome.Partial));
            Assert.That(recorded.members.Select(member => member.name), Is.All.EqualTo("Morgan"));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            Click("Open Result Statistics");
            string summary = Map01Probe.ReturnRecordBody;
            Assert.That(summary, Does.Contain(UiText.Get("EvacuationResultPartial"))
                .And.Contain(UiText.Get("StatisticsExtractedCount", 1, 2))
                .And.Contain(UiText.Get("StatisticsTotalDamage", "185/14/1"))
                .And.Contain(UiText.Get("StatisticsGradeTotal", 3, "120/10/0"))
                .And.Contain(UiText.Get("StatisticsGradeTotal", 4, "60/4/1"))
                .And.Contain(UiText.Get("StatisticsHp", "8", "13.5", "21.5")));
            Click("Toggle Statistics Details");
            Assert.That(Map01Probe.ReturnRecordBody, Does.Contain(UiText.Get("StatisticsGrade", 3, "120/10/0", "100/10/0", "20/0/0")));
            Click("Toggle Statistics Details");
            Assert.That(Map01Probe.ReturnRecordBody, Is.EqualTo(summary));

            Click("Statistics Next");
            Assert.That(Map01Probe.ReturnRecordBody, Does.Contain(UiText.Get("EvacuationStateExtracted"))
                .And.Contain(UiText.Get("StatisticsGradeTotal", 3, "100/10/0")));
            Assert.That(GameObject.Find("Statistics Heading").GetComponent<Text>().text, Does.Contain("#" + first.id));
            Click("Statistics Next");
            Assert.That(Map01Probe.ReturnRecordBody, Does.Contain(UiText.Get("EvacuationStateMissing"))
                .And.Contain(UiText.Get("StatisticsGradeTotal", 4, "60/4/1")));
            Assert.That(GameObject.Find("Statistics Heading").GetComponent<Text>().text, Does.Contain("#" + second.id));

            var legacy = JsonUtility.FromJson<SurvivalMatchRecord>(JsonUtility.ToJson(recorded));
            legacy.runId = Guid.NewGuid().ToString("N");
            legacy.detailedStatistics = null;
            Assert.That(profile.Settle(legacy), Is.Not.Null);
            var decoded = TraitProfile.Decode(profile.Encode());
            Assert.That(decoded.MatchFromNewest(1).match.detailedStatistics, Is.EqualTo(recorded.detailedStatistics));
            Assert.That(decoded.MatchFromNewest(0).match.detailedStatistics, Is.Null.Or.Empty);
            Click("Statistics Close");
            Click("Return to Formation");
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<FormationPanel>().UseTraitProfile(decoded);
            Click("Open Match History");
            Click("Open History Statistics");
            Assert.That(Map01Probe.ReturnRecordBody, Does.Contain(UiText.Get("StatisticsExtractedCount", 1, 2))
                .And.Contain(UiText.Get("StatisticsUnavailable")).And.Not.Contain("LV3"));
            Assert.That(GameObject.Find("Toggle Statistics Details"), Is.Null);
            Click("Statistics Close");
            Click("Older Result");
            Click("Open History Statistics");
            Assert.That(Map01Probe.ReturnRecordBody, Is.EqualTo(summary));
        }

        [UnityTest]
        public IEnumerator SoloMap01SessionRunsFromFormationThroughReturn() => Map01SessionThroughReturn(1);

        [UnityTest]
        public IEnumerator EightMemberMap01SessionRunsFromFormationThroughReturn() => Map01SessionThroughReturn(8);

        [UnityTest, Timeout(65 * 60 * 1000)]
        public IEnumerator SoloMap01RealTimeDiagnostic()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-tfCore47GOutput");
            Assume.That(index >= 0 && index + 1 < args.Length, "Run this opt-in diagnostic in a dedicated batch.");
            Assert.That(Application.isBatchMode && !TraitProfile.RegularProfileAllowed &&
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null, Is.True);
            string output = args[index + 1];
            Assert.That(Path.IsPathFullyQualified(output) && !Directory.Exists(output), Is.True, "Use a fresh output path.");
            Directory.CreateDirectory(output);
            using var diagnostic = new RealTimeMap01Run(output, args.Contains("-tfCore47GPreflight"));
            yield return Map01SessionThroughReturn(1, diagnostic);
        }

        private IEnumerator Map01SessionThroughReturn(int squadSize, RealTimeMap01Run diagnostic = null)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.Display = new GameDisplayOptions();
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, squadSize), Is.True);
            var encounter = command.ActiveEncounter;
            if (diagnostic != null) diagnostic.Start(encounter);
            else SkipRoamingFixture(encounter);
            Assert.That(encounter.Roaming.Created, Is.Zero);
            Assert.That(encounter.IsProductionSurvival, Is.True);
            Assert.That(encounter.Weather.Radio.Kind, Is.EqualTo(WeatherCycle.RadioMessageKind.Current));
            Assert.That(encounter.Wind.Value.interval, Is.Zero);
            Assert.That(encounter.Evacuation.Phase, Is.EqualTo(EvacuationPhase.Hidden));
            string runId = encounter.RunId;
            var rosterIds = command.SquadMembers.Select(unit => unit.UnitId).ToArray();
            Assert.That(rosterIds, Has.Length.EqualTo(squadSize));
            var member = command.SquadMembers[0];
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return null;
            yield return null;
            Debug.Log($"TFCORE47F {squadSize}: formation, immediate weather and initial wind");

            var fixedTreatment = encounter.SupplyCrates.Where(pile => pile.Source == SupplySource.Fixed &&
                    !pile.IsEmpty && pile.MarkerItem?.Definition.Kind == ItemKind.Treatment)
                .OrderBy(pile => (member.transform.position - pile.Position).sqrMagnitude).First();
            Guid pileId = fixedTreatment.EntityId;
            Guid itemId = fixedTreatment.MarkerItem.InstanceId;
            var clear = member.transform.position + Vector3.forward * 12;
            Assert.That(MapRoute.TryGround(MapRoute.Flat(clear), out var movePoint), Is.True);
            var input = command.GetComponent<RtsInputController>();
            var camera = input.CameraController.ViewCamera;
            PointCameraAt(movePoint);
            input.IssueWorldMove(camera.WorldToScreenPoint(movePoint));
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            yield return Until(() => Vector3.Distance(member.transform.position, movePoint) < 1, "ordinary right-click move");

            PickupMarker(command, fixedTreatment);
            yield return Until(() => fixedTreatment.IsEmpty, "right-click pickup of authored treatment");
            Assert.That(fixedTreatment.Revision, Is.EqualTo(1));
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(itemId));
            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
            long points = member.Progression.SkillPoints;
            Click("Invest Training");
            Assert.That(member.Progression.SkillPoints, Is.EqualTo(points - 1));
            Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
            var actor = member.GetComponent<Combatant>();
            actor.ReceiveDirectHealthDamage(10); // Synthetic HP deficit without a combat interaction.
            yield return null;
            Click("Use Treatment Button");
            yield return Until(() => member.Inventory.Count("treatment") == 0, "ordinary support item use");
            Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum));
            Debug.Log($"TFCORE47F {squadSize}: ground move, fixed pickup, training spend and support item consumed");

            Guid lockerId = Guid.Empty;
            Guid storedId = Guid.Empty;
            if (diagnostic != null)
            {
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
                var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
                var energy = new ItemInstance(EquipmentContent.Find("energy"));
                Assert.That(member.Inventory.TryStore(lockerItem) && member.Inventory.TryStore(energy), Is.True);
                Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
                Assert.That(command.PlaceInventoryFlare(member, 0, lockerItem, pad), Is.EqualTo(SupplyActionResult.Installing));
                yield return Until(() => encounter.Installations.Count > 0, "ordinary three-second storage placement");
                var locker = encounter.Installations.Single();
                input.SelectInstallation(locker);
                yield return null;
                Click("Operate installation");
                Click("Supply storage deposit 1");
                Assert.That(locker.Storage.At(0), Is.SameAs(energy));
                lockerId = locker.EntityId;
                storedId = energy.InstanceId;
                diagnostic.Trace("storage_deposited");
            }

            var evacuation = encounter.Evacuation;
            var rescue = encounter.SideObjectives.Sites.Single(site => site.Id == SurvivalObjectiveRules.Rescue);
            Assert.That(GameObject.Find("Side Objectives HUD"), Is.Null);
            yield return Reach(rescue.AvailableAt);
            Assert.That(Map01Probe.ApproachObjective(command, rescue), Is.True);
            yield return null;
            Click("Side objective 1");
            Assert.That(encounter.SideObjectives.Capture(), Is.EqualTo(new[] { rescue.Id }));
            Assert.That(command.InteractWithObjective(rescue), Is.False);

            yield return Reach(2699);
            Assert.That(evacuation.VisibleSite, Is.Null);
            yield return Reach(2700);
            diagnostic?.Trace("revealed");
            Assert.That(evacuation.Phase, Is.EqualTo(EvacuationPhase.Incoming));
            Vector3 boat = evacuation.VisibleSite.Value;
            Assert.That(evacuation.CanBoard, Is.False);
            yield return Reach(diagnostic == null ? 2999 : 2970);
            var path = new NavMeshPath();
            Vector3 approach = default;
            bool hasApproach = new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down }.Any(direction =>
                MapRoute.TryGround(MapRoute.Flat(boat) + direction * (evacuation.BoardingRadius + 12), out approach) &&
                member.Navigation.Agent.Warp(approach) && member.Navigation.TryPlan(boat, path));
            Assert.That(hasApproach, Is.True, "reachable point outside the boarding radius");
            PointCameraAt(boat);
            Vector2 shipMarker = camera.WorldToScreenPoint(boat + Vector3.up);
            input.IssueWorldMove(shipMarker);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Blocked));
            Assert.That(member.HasExtracted, Is.False);

            yield return Reach(3000);
            diagnostic?.Trace("arrived");
            Assert.That(evacuation.Phase, Is.EqualTo(EvacuationPhase.Boarding));
            PointCameraAt(boat);
            input.IssueWorldMove(camera.WorldToScreenPoint(boat + Vector3.up));
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Moving));
            Debug.Log($"TFCORE47F {squadSize}: Alpha complete once; 45m reveal; 49:59 blocked; 50m boarding order");

            const string saveName = "Map01 full player flow";
            diagnostic?.Trace("checkpoint_started");
            yield return SaveGeneratorAndReturn(profile, saveName);
            var (restoredCommand, saved) = ContinueGeneratorSave(profile, saveName);
            command = restoredCommand;
            diagnostic?.Resume(command.ActiveEncounter, saved.elapsed);
            yield return null;
            encounter = command.ActiveEncounter;
            evacuation = encounter.Evacuation;
            member = command.SquadMembers[0];
            Assert.That(encounter.RunId, Is.EqualTo(runId));
            Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(rosterIds));
            Assert.That(evacuation.VisibleSite, Is.EqualTo(boat));
            Assert.That(saved.squad.members[0].deferred.Single().kind, Is.EqualTo("boarding"));
            Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
            Assert.That(member.Inventory.Count("treatment"), Is.Zero);
            Assert.That(saved.entities.supplies.Any(pile => pile.id == pileId.ToString("N")), Is.False);
            Assert.That(encounter.SupplyCrates.Any(pile => pile.EntityId == pileId ||
                (pile.Source == SupplySource.Fixed && !pile.IsEmpty && pile.Position == fixedTreatment.Position)), Is.False);
            Assert.That(encounter.SideObjectives.Capture(), Is.EqualTo(new[] { rescue.Id }));
            Assert.That(command.SkippedCheckpointOrders, Is.Empty);
            if (diagnostic != null)
            {
                var restoredLocker = encounter.Installations.Single(item => item.EntityId == lockerId);
                Assert.That(restoredLocker.Storage.At(0).InstanceId, Is.EqualTo(storedId));
                diagnostic.Trace("checkpoint_restored");
            }
            yield return Until(() => member.HasExtracted, "restored boarding order without a second click");

            if (squadSize > 1)
            {
                Assert.That(evacuation.Result, Is.Null);
                evacuation.Advance(3299 - evacuation.Elapsed);
                encounter.ResolveMapEvacuation();
                Assert.That(evacuation.Result, Is.Null);
                Assert.That(evacuation.CanBoard, Is.True);
                evacuation.Advance(1);
                Assert.That(evacuation.CanBoard, Is.False);
                Assert.That(encounter.BoardRescue(command.SquadMembers[1]), Is.EqualTo(SkillResult.Blocked));
                encounter.ResolveMapEvacuation();
                Assert.That(evacuation.Result.Elapsed, Is.EqualTo(3300));
            }

            var result = evacuation.Result;
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Extracted, Is.EqualTo(1));
            Assert.That(result.Missing, Is.EqualTo(squadSize - 1));
            Assert.That(result.Outcome, Is.EqualTo(squadSize == 1 ? EvacuationOutcome.All : EvacuationOutcome.Partial));
            Assert.That(encounter.CompletedSurvival.completedObjectives, Is.EqualTo(new[] { rescue.Id }));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            decimal balance = profile.ExactExperience;
            diagnostic?.Trace("boarded_and_settled");
            if (diagnostic != null)
            {
                yield return diagnostic.ReachDeadline();
                Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
                Assert.That(evacuation.Result, Is.SameAs(result));
                Assert.That(profile.ExactExperience, Is.EqualTo(balance));
            }
            encounter.ResolveMapEvacuation();
            Assert.That(evacuation.Result, Is.SameAs(result));
            Assert.That(profile.Settle(encounter.CompletedSurvival), Is.SameAs(encounter.Settlement));
            Assert.That(profile.ExactExperience, Is.EqualTo(balance));
            yield return null;
            Click("Return to Formation");
            yield return null;
            yield return null;
            Object.FindFirstObjectByType<FormationPanel>().UseTraitProfile(profile);
            Click("Open Match History");
            Assert.That(GameObject.Find("Match History Card"), Is.Not.Null);
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            Debug.Log($"TFCORE47F {squadSize}: same run and single settlement; result={result.Outcome}; time={result.Elapsed:0.00}; boarded={result.Extracted}; missing={result.Missing}");

            diagnostic?.Complete();

            void PointCameraAt(Vector3 point) =>
                camera.transform.SetPositionAndRotation(point + Vector3.up * 120, Quaternion.Euler(90, 0, 0));

            IEnumerator Reach(double seconds)
            {
                if (diagnostic == null) evacuation.Advance(seconds - evacuation.Elapsed);
                else yield return diagnostic.Reach(seconds);
            }

            IEnumerator Until(System.Func<bool> condition, string description)
            {
                double timeout = Time.realtimeSinceStartupAsDouble + 10;
                while (!condition() && Time.realtimeSinceStartupAsDouble < timeout)
                {
                    diagnostic?.Tick();
                    yield return null;
                }
                Assert.That(condition(), Is.True, description);
            }
        }

        private sealed class RealTimeMap01Run : IDisposable
        {
            private readonly string output;
            private readonly bool preflight;
            private readonly StreamWriter trace;
            private readonly System.Diagnostics.Stopwatch wall = new();
            private readonly int originalFrameRate = Application.targetFrameRate;
            private Encounter encounter;
            private MapEvacuation deadlineClock;
            private double nextHeartbeat;
            private int lastFrame = -1;
            private bool complete;

            internal RealTimeMap01Run(string output, bool preflight)
            {
                this.output = output;
                this.preflight = preflight;
                trace = new StreamWriter(Path.Combine(output, "timeline.tsv")) { AutoFlush = true };
                trace.WriteLine("utc\tevent\twall_s\tmap_s\tdeadline_probe_s\tmap_phase\tmap_can_board\tresult");
            }

            internal void Start(Encounter current)
            {
                // The isolation switch is set before yielding to any gameplay update.
                encounter = current;
                encounter.enabled = false;
                var initial = encounter.Evacuation.Snapshot;
                Assert.That(initial.hasSite, Is.True);
                Assert.That(initial.elapsed, Is.Zero);
                deadlineClock = new MapEvacuation(initial.settings, initial.site, initial.siteId);
                Application.targetFrameRate = 12;
                wall.Start();
                Trace(preflight ? "preflight_started" : "started");
            }

            internal void Resume(Encounter current, double savedTime)
            {
                encounter = current;
                encounter.enabled = false;
                Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(savedTime));
                Assert.That(savedTime, Is.InRange(3000d, 3002d));
            }

            internal void Tick()
            {
                if (lastFrame == Time.frameCount) return;
                lastFrame = Time.frameCount;
                Assert.That(Time.timeScale, Is.EqualTo(1));
                Assert.That(encounter.enabled, Is.False, "Only the isolated clock and ordinary installations may tick.");
                Assert.That(wall.Elapsed.TotalMinutes, Is.LessThan(64), "Diagnostic wall-clock limit.");
                double step = Time.deltaTime;
                encounter.Evacuation.Advance(step);
                if (!preflight) deadlineClock.Advance(step);
                if (!encounter.MatchEnded && encounter.Evacuation.Elapsed < 60)
                    encounter.AdvanceInstallations(Time.timeAsDouble, (float)step);
                if (wall.Elapsed.TotalSeconds < nextHeartbeat) return;
                nextHeartbeat += 60;
                Assert.That(encounter.Roaming.Created, Is.Zero);
                Assert.That(encounter.Actors.Any(actor => actor != null && actor.Enemy), Is.False);
                Assert.That(preflight || Math.Abs(wall.Elapsed.TotalSeconds - deadlineClock.Elapsed) < 8 ||
                    deadlineClock.DeadlineReached, Is.True, "Game and wall clocks diverged.");
                Assert.That(File.Exists(Path.Combine(output, "stop.request")), Is.False, "Diagnostic stop requested.");
                Trace("heartbeat");
            }

            internal IEnumerator Reach(double seconds)
            {
                if (preflight) encounter.Evacuation.Advance(seconds - encounter.Evacuation.Elapsed);
                while (encounter.Evacuation.Elapsed < seconds)
                {
                    Tick();
                    if (encounter.Evacuation.Elapsed < seconds) yield return null;
                }
            }

            internal IEnumerator ReachDeadline()
            {
                // A fully boarded solo run has settled. Check the same approved cutoff on a
                // second timer with an unboarded test roster, running alongside this run.
                if (preflight) deadlineClock.Advance(3299);
                else
                {
                    while (deadlineClock.Elapsed < 3299)
                    {
                        Tick();
                        yield return null;
                    }
                }
                Assert.That(deadlineClock.CanBoard, Is.True);
                if (preflight) deadlineClock.Advance(1);
                else
                {
                    while (!deadlineClock.DeadlineReached)
                    {
                        Tick();
                        yield return null;
                    }
                    while (wall.Elapsed.TotalSeconds < 3300) yield return null;
                }
                Assert.That(deadlineClock.Elapsed, Is.EqualTo(3300));
                Assert.That(deadlineClock.CanBoard, Is.False);
                var roster = new[] { new EvacuationMemberResult(1, "fixture", "Fixture",
                    EvacuationMemberState.Missing, 1, 0, 0) };
                Assert.That(deadlineClock.TryFinish(true, roster), Is.True);
                Assert.That(deadlineClock.TryFinish(true, roster), Is.False);
                Trace("deadline_probe_closed_once");
            }

            internal void Trace(string name)
            {
                var timeline = encounter.Evacuation;
                trace.WriteLine(FormattableString.Invariant(
                    $"{DateTime.UtcNow:O}\t{name}\t{wall.Elapsed.TotalSeconds:F3}\t{timeline.Elapsed:F3}\t{deadlineClock.Elapsed:F3}\t{timeline.Phase}\t{timeline.CanBoard}\t{timeline.Result?.Outcome}"));
            }

            internal void Complete()
            {
                Assert.That(encounter.Actors.Any(actor => actor != null && actor.Enemy), Is.False);
                Trace(preflight ? "preflight_complete" : "complete");
                complete = true;
            }

            public void Dispose()
            {
                trace.Dispose();
                Application.targetFrameRate = originalFrameRate;
                if (!complete)
                    File.WriteAllText(Path.Combine(output, "incomplete.txt"),
                        $"Diagnostic incomplete at {wall.Elapsed.TotalSeconds:F3}s. See the Unity test result and last timeline event.");
            }
        }

        [UnityTest]
        public IEnumerator SoloRescueApproachContinuesToFullResult() => CheckRescueApproach(1, boardEveryone: true);

        [UnityTest]
        public IEnumerator RescueApproachContinuesToFullResult() => CheckRescueApproach(2, boardEveryone: true);

        [UnityTest]
        public IEnumerator RescueApproachContinuesToPartialResult() => CheckRescueApproach(2, boardEveryone: false);

        private IEnumerator CheckRescueApproach(int squadSize, bool boardEveryone)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, squadSize), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var run = encounter.Evacuation;
            run.Advance(2700 - run.Elapsed);
            Vector3 boat = run.VisibleSite.Value;
            string siteId = run.VisibleSiteId;
            var first = command.SquadMembers[0];
            string firstId = first.UnitId;
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(first, false);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(boat) + Vector2.right * (run.BoardingRadius + 8), out var nearby), Is.True);
            Assert.That(first.Navigation.Agent.Warp(nearby), Is.True);
            Assert.That(first.Navigation.TryPlan(boat, new UnityEngine.AI.NavMeshPath()), Is.True);
            var input = command.GetComponent<RtsInputController>();
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            camera.FocusMapPoint(boat);
            yield return null;
            Vector2 marker = camera.ViewCamera.WorldToScreenPoint(boat + Vector3.up);
            AssertRescueRoster(0, squadSize, 0);

            command.MoveSelected(boat);
            Assert.That(first.Navigation.HasDestination, Is.True);
            Vector3 originalDestination = first.Navigation.Destination;
            input.IssueWorldMove(marker);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Blocked));
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("EvacuationNotArrived")));
            Assert.That(first.Navigation.Destination, Is.EqualTo(originalDestination));
            Assert.That(first.HasExtracted, Is.False);

            run.Advance(3000 - run.Elapsed);
            input.IssueWorldMove(marker);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Moving));
            yield return null;
            AssertRescueRoster(0, squadSize - 1, 1);
            Assert.That(command.CancelSelectedSkills(), Is.True);
            yield return null;
            AssertRescueRoster(0, squadSize, 0);
            Assert.That(first.HasExtracted, Is.False);

            input.IssueWorldMove(marker);
            yield return SaveGeneratorAndReturn(profile, "Rescue approach");
            var (restoredCommand, saved) = ContinueGeneratorSave(profile, "Rescue approach");
            command = restoredCommand;
            Assert.That(saved.squad.members[0].deferred.Single().kind, Is.EqualTo("boarding"));
            encounter = command.ActiveEncounter;
            run = encounter.Evacuation;
            Assert.That(run.VisibleSiteId, Is.EqualTo(siteId));
            first = command.SquadMembers.Single(member => member.UnitId == firstId);
            yield return null;
            AssertRescueRoster(0, squadSize - 1, 1);
            double deadline = Time.realtimeSinceStartupAsDouble + 6;
            while (!first.HasExtracted && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(first.HasExtracted, Is.True);
            if (squadSize > 1)
            {
                Assert.That(run.Result, Is.Null);
                yield return null;
                string firstMemberId = "#" + first.DeploymentMember.Id;
                AssertRescueRoster(1, squadSize - 1, 0, firstMemberId);

                yield return SaveGeneratorAndReturn(profile, "First member boarded");
                (command, _) = ContinueGeneratorSave(profile, "First member boarded");
                encounter = command.ActiveEncounter;
                run = encounter.Evacuation;
                first = command.SquadMembers.Single(member => member.UnitId == firstId);
                Assert.That(first.HasExtracted, Is.True);
                Assert.That(first.gameObject.activeSelf, Is.False);
                Assert.That(encounter.BoardRescue(first), Is.EqualTo(SkillResult.Blocked));
                Assert.That(run.Result, Is.Null);
                yield return null;
                AssertRescueRoster(1, squadSize - 1, 0, firstMemberId);

                run.Advance(3285 - run.Elapsed);
                var second = command.SquadMembers.Single(member => member.UnitId != firstId);
                Assert.That(second.Navigation.Agent.Warp(nearby), Is.True);
                var secondActor = second.GetComponent<Combatant>();
                secondActor.ReceiveDirectHealthDamage(15);
                double health = secondActor.CurrentHealth;
                var aid = new ItemInstance(ItemDefinition.ForSupply(command.EncyclopediaEquipment.Supplies.treatment));
                Assert.That(second.Inventory.TryStore(aid), Is.True);
                Assert.That(encounter.BoardRescue(second), Is.EqualTo(SkillResult.Moving),
                    "The waiting member is outside boarding range.");
                yield return null;
                AssertRescueRoster(1, 1, 0, firstMemberId);

                if (boardEveryone)
                {
                    command.GetComponent<UnitSelection>().SelectSingle(second, false);
                    Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.Treating));
                    double recoveryDeadline = Time.realtimeSinceStartupAsDouble + 3;
                    while (second.Inventory.IsUsing && Time.realtimeSinceStartupAsDouble < recoveryDeadline)
                        yield return null;
                    Assert.That(secondActor.CurrentHealth, Is.GreaterThan(health));
                    Assert.That(second.Inventory.At(0), Is.Null);

                    camera = Object.FindFirstObjectByType<RtsCameraController>();
                    camera.FocusMapPoint(boat);
                    yield return null;
                    input = command.GetComponent<RtsInputController>();
                    input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(boat + Vector3.up));
                    Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Moving));
                    yield return null;
                    AssertRescueRoster(1, 0, 1, firstMemberId);
                    double boardingDeadline = Time.realtimeSinceStartupAsDouble + 6;
                    while (!second.HasExtracted && Time.realtimeSinceStartupAsDouble < boardingDeadline) yield return null;
                    Assert.That(second.HasExtracted, Is.True);
                    Assert.That(run.Elapsed, Is.LessThan(3300));
                }
                else
                {
                    run.Advance(3300 - run.Elapsed);
                    encounter.ResolveMapEvacuation();
                    Assert.That(second.HasExtracted, Is.False);
                    Assert.That(second.Inventory.At(0), Is.SameAs(aid));
                }
            }

            var result = run.Result;
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Extracted, Is.EqualTo(boardEveryone ? squadSize : 1));
            Assert.That(result.Missing, Is.EqualTo(boardEveryone ? 0 : squadSize - 1));
            Assert.That(result.Outcome, Is.EqualTo(boardEveryone ? EvacuationOutcome.All : EvacuationOutcome.Partial));
            Assert.That(result.Members.Single(member => member.UnitId == firstId).State, Is.EqualTo(EvacuationMemberState.Extracted));
            encounter.ResolveMapEvacuation();
            Assert.That(run.Result, Is.SameAs(result));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            var settlement = encounter.Settlement;
            decimal balance = profile.ExactExperience;
            Assert.That(profile.Settle(settlement.match), Is.SameAs(settlement));
            Assert.That(profile.ExactExperience, Is.EqualTo(balance));
            yield return null;
            Assert.That(GameObject.Find("Evacuation Boarding Roster"), Is.Null);
            Assert.That(GameObject.Find("Evacuation Result Roster").GetComponent<Text>().text,
                Does.Contain(UiText.Get("EvacuationStateExtracted")));
            Assert.That(GameObject.Find("Open Result Memorial") != null, Is.EqualTo(!boardEveryone));
            Click("Return to Formation");
            yield return null;
            yield return null;
            var returned = Object.FindFirstObjectByType<FormationPanel>();
            returned.UseTraitProfile(profile);
            Click("Open Match History");
            Assert.That(GameObject.Find("Match History Card"), Is.Not.Null);
            Assert.That(GameObject.Find("Open History Memorial") != null, Is.EqualTo(!boardEveryone));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            Assert.That(profile.ExactExperience, Is.EqualTo(balance));
        }

        private static void AssertRescueRoster(int boarded, int waiting, int approaching, string boardedIds = null)
        {
            string firstLine = boardedIds == null ? UiText.Get("EvacuationBoardedCount", boarded)
                : UiText.Get("EvacuationBoardedWithIds", boarded, boardedIds);
            string expected = firstLine + "\n" + UiText.Get("EvacuationLivingUnboarded", waiting, approaching);
            Assert.That(GameObject.Find("Evacuation Boarding Roster").GetComponent<Text>().text, Is.EqualTo(expected));
        }

        [UnityTest]
        public IEnumerator WorldObjectiveApproachCancelsAndContinuesToOneCompletion() =>
            WorldObjectiveApproachAndContinue(SurvivalObjectiveRules.Research, "ObjectiveResearchReceived");

        [UnityTest]
        public IEnumerator AlphaTeamApproachContinuesToOneContactConfirmation() =>
            WorldObjectiveApproachAndContinue(SurvivalObjectiveRules.Rescue, "ObjectiveConfirmed");

        private IEnumerator WorldObjectiveApproachAndContinue(string objectiveId, string completionNotice)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            var site = encounter.SideObjectives.Sites.Single(value => value.Id == objectiveId);
            encounter.Evacuation.Advance(site.AvailableAt - encounter.Evacuation.Elapsed);
            Assert.That(Map01Probe.ApproachObjective(command, site), Is.True);

            var member = command.SquadMembers.Single();
            float distance = encounter.ObjectiveContactRange + 8;
            bool movedAway = false;
            for (int direction = 0; direction < 8; direction++)
            {
                var offset = Quaternion.Euler(0, direction * 45, 0) * Vector3.forward * distance;
                if (!MapRoute.TryGround(MapRoute.Flat(site.Point + offset), out var ground) ||
                    !member.Navigation.TryPlan(ground, new UnityEngine.AI.NavMeshPath()) ||
                    !member.Navigation.Agent.Warp(ground)) continue;
                if (encounter.ObjectiveVisible(site) && !encounter.CanInteractWithObjective(member, site))
                {
                    movedAway = true;
                    break;
                }
                Assert.That(member.Navigation.Agent.Warp(site.Point), Is.True);
            }
            Assert.That(movedAway, Is.True);
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            camera.FocusMapPoint(Vector3.zero);
            yield return null;
            int objectiveButton = encounter.SideObjectives.Sites.ToList().IndexOf(site) + 1;
            Click("Side objective " + objectiveButton);
            Assert.That(camera.CaptureMatchPose().focus, Is.EqualTo(MapRoute.Flat(site.Point)));
            Assert.That(member.SkillOrders.Pending, Is.Zero);
            Vector2 marker = camera.ViewCamera.WorldToScreenPoint(site.Point + Vector3.up);
            Assert.That(encounter.PickObjective(camera.ViewCamera, marker), Is.SameAs(site));
            var input = command.GetComponent<RtsInputController>();
            input.IssueWorldMove(marker);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Moving));
            Assert.That(site.Completed, Is.False);
            Assert.That(command.CancelSelectedSkills(), Is.True);
            Assert.That(member.SkillOrders.Pending, Is.Zero);
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("ObjectiveOrderCancelled")));

            input.IssueWorldMove(marker);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Moving));
            command.ApproachObjective(site, append: true);
            Assert.That(member.SkillOrders.Pending, Is.EqualTo(2));
            yield return SaveGeneratorAndReturn(profile, "Approaching side objective");
            var continued = ContinueGeneratorSave(profile, "Approaching side objective");
            command = continued.Item1;
            var saved = continued.Item2;
            Assert.That(saved.completedObjectives, Is.Empty);
            Assert.That(saved.squad.members.Single().deferred.Select(row => row.targetObjective),
                Is.EqualTo(new[] { site.Id, site.Id }));

            encounter = command.ActiveEncounter;
            site = encounter.SideObjectives.Sites.Single(value => value.Id == objectiveId);
            member = command.SquadMembers.Single();
            var outcomes = new List<SkillResult>();
            command.ObjectiveInteractionChanged += (_, result) => outcomes.Add(result);
            double deadline = Time.realtimeSinceStartupAsDouble + 6;
            while (member.SkillOrders.Pending > 0 && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(encounter.SideObjectives.Capture(), Is.EqualTo(new[] { site.Id }));
            Assert.That(member.SkillOrders.Pending, Is.Zero);
            Assert.That(outcomes, Is.EqualTo(new[] { SkillResult.Applied, SkillResult.NoBenefit }));
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get(completionNotice)));
            Assert.That(command.InteractWithObjective(site), Is.False);
            Assert.That(profile.MatchHistoryCount, Is.Zero);

            if (objectiveId == SurvivalObjectiveRules.Rescue)
            {
                var run = encounter.Evacuation;
                Assert.That(run.VisibleSite, Is.Null);
                yield return null;
                AssertAlphaContact();
                run.Advance(2700 - run.Elapsed);
                yield return null;
                AssertAlphaContact("ObjectiveAlphaShipIncoming");

                yield return SaveGeneratorAndReturn(profile, "Alpha contact, awaiting ship");
                (command, saved) = ContinueGeneratorSave(profile, "Alpha contact, awaiting ship");
                Assert.That(saved.completedObjectives, Is.EqualTo(new[] { objectiveId }));
                encounter = command.ActiveEncounter;
                run = encounter.Evacuation;
                yield return null;
                AssertAlphaContact("ObjectiveAlphaShipIncoming");
                var restoredAlpha = encounter.SideObjectives.Sites.Single(value => value.Id == objectiveId);
                Assert.That(command.InteractWithObjective(restoredAlpha), Is.False);

                run.Advance(3000 - run.Elapsed);
                yield return null;
                Assert.That(run.CanBoard, Is.True);
                AssertAlphaContact("ObjectiveAlphaBoarding");
                var boarder = command.SquadMembers.Single();
                Vector3 boat = run.VisibleSite.Value;
                Assert.That(boarder.Navigation.Agent.Warp(boat), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(boarder, false);
                camera = Object.FindFirstObjectByType<RtsCameraController>();
                camera.FocusMapPoint(boat);
                yield return null;
                command.GetComponent<RtsInputController>().IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(boat + Vector3.up));
                yield return null;
                Assert.That(run.Result.Outcome, Is.EqualTo(EvacuationOutcome.All));
                Assert.That(encounter.CompletedSurvival.completedObjectives, Is.EqualTo(new[] { objectiveId }));
                encounter.ResolveMapEvacuation();
                Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            }

            static void AssertAlphaContact(string phase = null)
            {
                var card = GameObject.Find("Side objective 1").GetComponent<Button>();
                string text = UiText.Get("ObjectiveAlphaRescue") + "\n" + UiText.Get("ObjectiveAlphaContact");
                if (phase != null) text += "\n" + UiText.Get(phase);
                Assert.That(card.GetComponentInChildren<Text>().text, Is.EqualTo(text));
                Assert.That(card.interactable, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator SideObjectivesUseWorldContactAndPersistThroughContinue()
        {
            var profile = new TraitProfile();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            var sites = encounter.SideObjectives.Sites;
            Assert.That(sites.Select(site => site.Id), Is.EquivalentTo(
                new[] { SurvivalObjectiveRules.Rescue, SurvivalObjectiveRules.Research }));
            var rescue = sites.Single(site => site.Id == SurvivalObjectiveRules.Rescue);
            var research = sites.Single(site => site.Id == SurvivalObjectiveRules.Research);
            Assert.That(command.InteractWithObjective(rescue), Is.False);
            encounter.Evacuation.Advance(sites.Max(site => site.AvailableAt) - encounter.Evacuation.Elapsed);
            Assert.That(command.InteractWithObjective(rescue), Is.False, "out of range");
            Assert.That(Map01Probe.ApproachObjective(command, rescue), Is.True);
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            camera.FocusMapPoint(MapRoute.Flat(rescue.Point));
            yield return null;
            Assert.That(encounter.ObjectiveVisible(rescue), Is.True);
            Vector2 marker = camera.ViewCamera.WorldToScreenPoint(rescue.Point + Vector3.up);
            Assert.That(encounter.PickObjective(camera.ViewCamera, marker), Is.SameAs(rescue));
            command.GetComponent<RtsInputController>().IssueWorldMove(marker);
            Assert.That(rescue.Completed, Is.True);
            Assert.That(command.InteractWithObjective(rescue), Is.False);
            Assert.That(research.Completed, Is.False);
            string run = encounter.RunId;

            Click("Pause Match");
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Side objectives";
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Open Manual Saves");
            Click("Continue Slot 0");
            yield return null;
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter.RunId, Is.EqualTo(run));
            Assert.That(encounter.SideObjectives.Capture(), Is.EqualTo(new[] { SurvivalObjectiveRules.Rescue }));
            research = encounter.SideObjectives.Sites.Single(site => site.Id == SurvivalObjectiveRules.Research);
            Assert.That(Map01Probe.ApproachObjective(command, research), Is.True);
            yield return null;
            Click("Side objective 2");
            Assert.That(research.Completed, Is.True);
            Assert.That(encounter.ResearchPowerMultiplier, Is.EqualTo(1.10f));
            Assert.That(Map01Probe.ClearDifficultyProbe(encounter), Is.True);
            Assert.That(encounter.ResearchPowerMultiplier, Is.EqualTo(1f));
            Assert.That(profile.ExactExperience, Is.EqualTo(350m));
            Assert.That(profile.HasResearchAchievement, Is.True);
            Assert.That(profile.NextMapUnlocked, Is.False);
            Assert.That(profile.Settle(encounter.CompletedSurvival), Is.SameAs(encounter.Settlement));
            Assert.That(profile.ExactExperience, Is.EqualTo(350m));
            Assert.That(PlayerPrefs.GetString(TraitProfile.SaveKey), Is.EqualTo(regular));
        }

        [UnityTest]
        public IEnumerator SoloResultKeepsCompletedAndUnfinishedObjectivesAfterContinue() => ObjectiveResultAfterContinue(1);

        [UnityTest]
        public IEnumerator EightMemberResultKeepsCompletedAndUnfinishedObjectivesAfterContinue() => ObjectiveResultAfterContinue(8);

        private IEnumerator ObjectiveResultAfterContinue(int squadSize)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, squadSize), Is.True);
            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(roaming.Created, Is.Zero);
            Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
            yield return null;
            yield return null;

            Assert.That(GameObject.Find("Side Objectives HUD"), Is.Null);
            var sites = encounter.SideObjectives.Sites;
            var rescue = sites.Single(site => site.Id == SurvivalObjectiveRules.Rescue);
            encounter.Evacuation.Advance(sites.Max(site => site.AvailableAt) - encounter.StatisticsTime);
            yield return null;
            Assert.That(encounter.ObjectiveVisible(rescue), Is.False);
            string region = UiText.Get("WeatherRegionForest");
            string knownFloor = UiText.Get("ObjectiveKnownFloor", region, rescue.Floor);
            Assert.That(RescueCaption(), Does.Contain(region).And.Contain(UiText.Get("ObjectiveSearchArea")));
            Assert.That(RescueCaption(), Does.Not.Contain(knownFloor));
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            Vector3 initialUnitPosition = command.SquadMembers[0].transform.position;
            Assert.That(encounter.RegionalWeather.TryBounds(rescue.Region, out var searchArea), Is.True);
            Click("Side objective 1");
            Assert.That(camera.CaptureMatchPose().focus, Is.EqualTo(searchArea.center));
            Assert.That(command.SquadMembers[0].transform.position, Is.EqualTo(initialUnitPosition));

            Assert.That(Map01Probe.ApproachObjective(command, rescue), Is.True);
            yield return null;
            Assert.That(encounter.ObjectiveVisible(rescue), Is.True);
            Assert.That(RescueCaption(), Does.Contain(knownFloor).And.Contain(UiText.Get("ObjectiveInteract")));
            Click("Side objective 1");
            Assert.That(encounter.SideObjectives.Capture(), Is.EqualTo(new[] { rescue.Id }));
            Assert.That(RescueCaption(), Does.Contain(UiText.Get("ObjectiveAlphaContact")).And.Not.Contain(knownFloor));
            Assert.That(GameObject.Find("Side objective 2").GetComponentInChildren<Text>().text,
                Does.Contain(UiText.Get("ObjectiveResearch")));

            var run = encounter.RunId;
            Click("Pause Match");
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Partial optional objectives";
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                Click("Open Manual Saves");
            Click("Continue Slot 0");
            yield return null;
            yield return null;

            encounter = command.ActiveEncounter;
            Assert.That(encounter.RunId, Is.EqualTo(run));
            Assert.That(command.SquadMembers.Count, Is.EqualTo(squadSize));
            Assert.That(encounter.SideObjectives.Capture(), Is.EqualTo(new[] { rescue.Id }));
            Assert.That(encounter.SideObjectives.Completed(SurvivalObjectiveRules.Research), Is.False);
            Assert.That(RescueCaption(), Does.Contain(UiText.Get("ObjectiveAlphaContact")).And.Not.Contain(knownFloor));
            Assert.That(GameObject.Find("Side objective 1").GetComponent<Button>().interactable, Is.False);
            encounter.Evacuation.Advance(3300 - encounter.StatisticsTime);
            encounter.ResolveMapEvacuation();
            yield return null;

            var record = encounter.CompletedSurvival;
            Assert.That(record.completedObjectives, Is.EqualTo(new[] { rescue.Id }));
            Assert.That(record.outcome, Is.EqualTo(EvacuationOutcome.Failed));
            Assert.That(SurvivalRewards.Experience(encounter.Settlement.mission), Is.EqualTo(30));
            Assert.That(profile.NextMapUnlocked, Is.False);
            Assert.That(profile.HasResearchAchievement, Is.False);
            var label = GameObject.Find("Survival Settlement Details").GetComponent<Text>();
            string complete = UiText.Get("ObjectiveResultStatus", UiText.Get("ObjectiveAlphaRescue"), UiText.Get("ObjectiveCompleted"));
            string incomplete = UiText.Get("ObjectiveResultStatus", UiText.Get("ObjectiveResearch"), UiText.Get("ObjectiveIncomplete"));
            Assert.That(label.text, Does.Contain(complete).And.Contain(incomplete));
            Assert.That(label.text, Does.Not.Contain(UiText.Get("ObjectiveNextMap")));

            decimal balance = profile.ExactExperience;
            Assert.That(profile.Settle(record), Is.SameAs(encounter.Settlement));
            Assert.That(profile.ExactExperience, Is.EqualTo(balance));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));

            Click("Return to Formation");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Click("Formation Account Profile");
            Click("Profile Match History");
            var history = GameObject.Find("Match History Card").GetComponentsInChildren<Text>();
            Assert.That(history.Any(text => text.text.Contains(complete) && text.text.Contains(incomplete)), Is.True);
            Assert.That(profile.ExactExperience, Is.EqualTo(balance));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));

            static string RescueCaption() => GameObject.Find("Side objective 1").GetComponentInChildren<Text>().text;
        }

        [UnityTest]
        public IEnumerator EightMemberGrowthPlansRestoreSpentAndHeldStepsWithoutChargingAgain()
        {
            string currentPreset = PlayerPrefs.GetString(SquadGrowthPreset.RosterKey);
            string key = "taskforce.qa-tests." + Guid.NewGuid().ToString("N");
            var profile = new TraitProfile();
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.ConfigureGrowthPresetProbe(command, profile, key), Is.True);
                Click("Load Squad Preset");
                Click("Start combat");
                yield return null;
                yield return null;
                Assert.That(command.SquadMembers.Count, Is.EqualTo(8));
                var unit = command.SquadMembers[0];
                var other = command.SquadMembers[1];
                Assert.That(unit.AutoGrowth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
                Assert.That(other.AutoGrowth.Plan.Enabled, Is.False);
                Assert.That(other.AutoGrowth.Plan.Choice(false, 0), Is.EqualTo((int)GrowthAttribute.Mobility + 1));
                unit.Progression.AwardExperience(100);
                Assert.That(unit.Progression.AttributeRank(GrowthAttribute.Energy), Is.EqualTo(1));
                Assert.That(unit.Progression.SkillPoints, Is.EqualTo(2));

                Click("Pause Match");
                Click("Save and End Match Session");
                GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Held growth";
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                unit = command.SquadMembers[0];
                Assert.That(unit.AutoGrowth.SkillHold, Is.EqualTo((1, InvestmentResult.LevelLocked)));
                Assert.That(unit.Progression.SkillPoints, Is.EqualTo(2));
                Assert.That(unit.AutoGrowth.Spent(false, 0) && unit.AutoGrowth.Spent(false, 1), Is.True);
                Assert.That(unit.Progression.AttributeRank(GrowthAttribute.Health), Is.EqualTo(1));
                Assert.That(unit.Progression.AttributeRank(GrowthAttribute.Energy), Is.EqualTo(1));
                Assert.That(command.SquadMembers[1].AutoGrowth.Plan.Enabled, Is.False);
                if (GameObject.Find("Select member 1") == null) Click("Toggle squad roster");
                Click("Select member 1");
                Click("Unit Details Button");
                Click("Growth Panel Button");
                Click("Open Growth Plan");
                Assert.That(GameObject.Find("Growth Plan Holds").GetComponent<Text>().text, Does.Contain("1"));
                unit.Progression.AwardExperience(900);
                Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(1));
                Assert.That(unit.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
                Assert.That(unit.Progression.SkillPoints, Is.EqualTo(4));
                Click("Growth Plan Apply");
                Assert.That(unit.Progression.SkillPoints, Is.EqualTo(4));
                Assert.That(PlayerPrefs.GetString(SquadGrowthPreset.RosterKey), Is.EqualTo(currentPreset));
            }
            finally
            {
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator EightMemberRosterNamesLeaderAndSelectionGroupsSurviveContinue()
        {
            var profile = new TraitProfile();
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(GameObject.Find("Add Engineer (4 max)"), Is.Null);
            Assert.That(GameObject.Find("Unlock engineer").GetComponent<Button>().interactable, Is.False);
            Assert.That(GameObject.Find("Start combat").GetComponent<Button>().interactable, Is.False);
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            yield return null;
            yield return null;
            var units = command.SquadMembers;
            Assert.That(units.Count, Is.EqualTo(8));
            Assert.That(units.All(unit => unit.Navigation.IsReady), Is.True);
            Assert.That(units[7].IsLeader, Is.True);
            Assert.That(units[7].name, Is.EqualTo("Vanguard"));
            units[7].AutoMedicalSkills = AutoMedicalSkill.SelfAid;
            units[7].AutoMedicalReserve = MedicalReserve.Half;
            var ids = units.Select(unit => unit.UnitId).ToArray();
            var names = units.Select(unit => unit.name).ToArray();
            var selection = command.GetComponent<UnitSelection>();
            Click("Select member 8");
            Assert.That(selection.Selected.Single().UnitId, Is.EqualTo(ids[7]));
            Click("Select squad");
            Assert.That(selection.Selected.Count, Is.EqualTo(8));
            selection.SetGroup(0);
            string run = command.ActiveEncounter.RunId;
            Click("Pause Match");
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Eight member test";
            Click("Confirm Match Save");
            yield return null;
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Continue Slot 0");
            yield return null;
            yield return null;
            Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
            Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EqualTo(ids));
            Assert.That(command.SquadMembers.Select(unit => unit.name), Is.EqualTo(names));
            Assert.That(command.SquadMembers[7].IsLeader, Is.True);
            Assert.That(command.SquadMembers[7].AutoMedicalSkills, Is.EqualTo(AutoMedicalSkill.SelfAid));
            Assert.That(command.SquadMembers[7].AutoMedicalReserve, Is.EqualTo(MedicalReserve.Half));
            Assert.That(command.SquadMembers[0].AutoMedicalSkills, Is.EqualTo(AutoMedicalSkill.None));
            selection = command.GetComponent<UnitSelection>();
            selection.Clear();
            Click("Select group 1");
            Assert.That(selection.Selected.Select(unit => unit.UnitId), Is.EqualTo(ids));
            Assert.That(Map01Probe.ClearDifficultyProbe(command.ActiveEncounter), Is.True);
            Assert.That(command.ActiveEncounter.Settlement.match.members.Select(member => member.unitId), Is.EqualTo(ids));
            Assert.That(profile.ExactExperience, Is.EqualTo(280m));
            Assert.That(regular, Is.EqualTo(PlayerPrefs.GetString(TraitProfile.SaveKey)));
        }

        [UnityTest]
        public IEnumerator PauseSavesAndReturnsToFormationThenRestoresTheSameRun()
        {
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Click("Difficulty Hard");
            Click("Use default squad");
            yield return null;

            var encounter = command.ActiveEncounter;
            var map = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
            Assert.That(Map01Probe.PrepareResumeFixture(command, map, boarded: true), Is.True);
            var run = encounter.RunId;
            Click("Pause Match");
            double elapsed = encounter.StatisticsTime;
            yield return null;
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(encounter.StatisticsTime, Is.EqualTo(elapsed));
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Continue test";
            Click("Confirm Match Save");
            // SceneManager.LoadScene changes scene on the next frame.
            yield return null;
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Click("Match Save Browser");
            Click("Continue Slot 0");
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(encounter.RunId, Is.EqualTo(run));
            Assert.That(encounter.Difficulty, Is.EqualTo(WeatherDifficulty.Hard));
            Assert.That(encounter.Weather.Snapshot.options.difficulty, Is.EqualTo(WeatherDifficulty.Hard));
            Assert.That(encounter.SquadCombatants.Count(actor => actor.InstallationOwner.HasExtracted), Is.EqualTo(1));
            Assert.That(Map01Probe.FinishResumeFixture(encounter, EvacuationOutcome.Partial), Is.Not.Null);
            Assert.That(encounter.Settlement.match.difficulty, Is.EqualTo(WeatherDifficulty.Hard));
            Assert.That(encounter.Settlement.multiplierPercent, Is.EqualTo(125));
            Assert.That(profile.MatchHistoryCount, Is.EqualTo(1));
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slots[0].Id, false, profile, out _),
                Is.EqualTo(CheckpointStatus.Ended));
            Assert.That(regular, Is.EqualTo(PlayerPrefs.GetString(TraitProfile.SaveKey)));
        }

        [UnityTest]
        public IEnumerator GroupFirstAidKeepsItsStableIdAndRechargeAfterContinue() =>
            FirstAidRechargeAfterContinue("group-first-aid", group: true, cooldown: 90);

        [UnityTest]
        public IEnumerator MedicFirstAidKeepsItsStableIdAndRechargeAfterContinue() =>
            FirstAidRechargeAfterContinue("medic-first-aid", group: false, cooldown: 20);

        private IEnumerator FirstAidRechargeAfterContinue(string id, bool group, double cooldown)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "First aid checkpoint";
            Click("Add Medic (2 max)");
            Click("Leader 1");
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var medic = command.SquadMembers.Single();
            var actor = medic.GetComponent<Combatant>();
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            var input = command.GetComponent<RtsInputController>();
            Vector3 origin = new(-1050, 0, -1200);
            if (group)
            {
                Assert.That(medic.Navigation.TrySpawnPosition(origin, .5f, out origin), Is.True);
                Assert.That(medic.Navigation.Agent.Warp(origin), Is.True);
                input.ToggleSkillPanel();
                Assert.That(command.MoveSelected(origin + Vector3.forward * 40).Status, Is.EqualTo(MoveCommandStatus.Success));
                input.PressSkill(GrowthSkill.W, append: true);
                Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Locked));
                Assert.That(medic.SkillOrders.Pending, Is.Zero);
            }

            medic.Progression.AwardExperience(450);
            for (int rank = 0; rank < (group ? 4 : 1); rank++)
                Assert.That(medic.Progression.InvestSkill(group ? GrowthSkill.Training : GrowthSkill.Q, rank),
                    Is.EqualTo(InvestmentResult.Applied));
            if (group)
            {
                double fullEnergy = actor.Energy;
                Vector3 destination = medic.Navigation.Destination;
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.NoBenefit));
                Assert.That(medic.Navigation.HasDestination, Is.True);
                Assert.That(medic.Navigation.Destination, Is.EqualTo(destination));
                Assert.That(actor.Energy, Is.EqualTo(fullEnergy));
                Assert.That(medic.SkillOrders.Read(command.ActiveDefinition(GrowthSkill.W), Time.timeAsDouble).Seconds, Is.Zero);
            }

            actor.ReceiveDirectHealthDamage(90);
            double beforeAid = actor.CurrentHealth;
            double beforeCost = actor.Energy;
            if (group)
            {
                Assert.That(actor.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(actor.CurrentHealth - beforeAid, Is.EqualTo(48));
                Assert.That(actor.Energy, Is.EqualTo(beforeCost - 60));
                Assert.That(actor.HasInjury(Injury.Minor), Is.False);
            }
            else
            {
                input.PressSkill(GrowthSkill.Q, append: false);
                Assert.That(input.AimingSupport, Is.True);
                input.PressSkill(GrowthSkill.Q, append: false);
            }
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            double energy = actor.Energy;
            if (group)
            {
                Assert.That(command.MoveSelected(origin + Vector3.forward * 40).Status, Is.EqualTo(MoveCommandStatus.Success));
                Vector3 destination = medic.Navigation.Destination;
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Cooldown));
                Assert.That(medic.Navigation.HasDestination, Is.True);
                Assert.That(medic.Navigation.Destination, Is.EqualTo(destination));
                Assert.That(actor.Energy, Is.EqualTo(energy));
            }
            Click("Pause Match");
            Click("Save and End Match Session");
            Click("Confirm Match Save");
            yield return null;
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slots.Single().Id, false, profile, out var state),
                Is.EqualTo(CheckpointStatus.Ok));
            var saved = state.squad.members.Single().skills.Single(row => row.id == id);
            Assert.That((saved.count, saved.maximum), Is.EqualTo((0, 1)));
            Assert.That(saved.remaining, Is.EqualTo(cooldown).Within(.05));
            Click("Match Save Browser");
            Click("Continue Slot 0");

            var restored = command.SquadMembers.Single();
            if (group)
            {
                Assert.That(restored.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
                Assert.That(restored.Navigation.HasDestination, Is.True);
            }
            var definition = SkillCatalog.Assigned("medic", id);
            var recovery = restored.SkillOrders.Read(definition, Time.timeAsDouble);
            Assert.That(recovery.Status, Is.EqualTo(SkillResult.Cooldown));
            Assert.That(recovery.Seconds, Is.EqualTo(saved.remaining).Within(.05));
            Assert.That(restored.GetComponent<Combatant>().Energy, Is.EqualTo(energy).Within(.01));
        }

        [UnityTest]
        public IEnumerator SoloEscapeCancelsRestoredQueuedMovesBeforePausing() => EscapeCancelsRestoredMoves(1);

        [UnityTest]
        public IEnumerator EightMemberEscapeCancelsRestoredQueuedMovesBeforePausing() => EscapeCancelsRestoredMoves(8);

        private IEnumerator EscapeCancelsRestoredMoves(int squadSize)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, squadSize), Is.True);
            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(roaming.Created, Is.Zero);
            Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
            yield return null;
            yield return null;

            Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
            var treatmentId = command.SquadMembers[0].Inventory.At(0).InstanceId;
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSquad();
            command.QueueSelectedMove(new Vector3(-1050, 0, -1170));
            Assert.That(command.LastResult.MovedCount, Is.EqualTo(squadSize));
            command.QueueSelectedMove(new Vector3(-1050, 0, -1210));
            Assert.That(command.LastResult.MovedCount, Is.EqualTo(squadSize));
            var routes = command.SquadMembers.Select(unit => unit.SkillOrders.CaptureDeferred(Time.timeAsDouble)).ToArray();
            Assert.That(routes.All(route => route.Length == 2 && route.All(order => order.kind == "move")), Is.True);

            string run = encounter.RunId;
            Click("Pause Match");
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Queued movement";
            Click("Confirm Match Save");
            yield return null;
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var menu = command.GetComponent<FormationPanel>();
            menu.UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Continue Slot 0");
            yield return null;
            yield return null;

            Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
            selection = command.GetComponent<UnitSelection>();
            Assert.That(selection.Selected.Count, Is.EqualTo(squadSize));
            for (int index = 0; index < squadSize; index++)
            {
                var restored = command.SquadMembers[index].SkillOrders.CaptureDeferred(Time.timeAsDouble);
                Assert.That(restored.Select(order => order.kind), Is.EqualTo(new[] { "move", "move" }));
                for (int step = 0; step < restored.Length; step++)
                    Assert.That(Vector3.Distance(restored[step].point, routes[index][step].point), Is.LessThan(.01f));
            }
            var input = command.GetComponent<RtsInputController>();
            var energies = command.SquadMembers.Select(unit => unit.GetComponent<Combatant>().Energy).ToArray();
            Assert.That(command.Display.Shortcuts.IsDefault(ShortcutAction.Pause), Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(menu.SaveMenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(selection.Selected.Count, Is.EqualTo(squadSize));
            Assert.That(command.SquadMembers.All(unit => unit.SkillOrders.Pending == 0 && !unit.Navigation.HasDestination), Is.True);
            Assert.That(command.SquadMembers.Select(unit => unit.GetComponent<Combatant>().Energy), Is.EqualTo(energies));
            Assert.That(command.SquadMembers[0].Inventory.At(0).InstanceId, Is.EqualTo(treatmentId));
            Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("QueuedMoveCancelled")));

            Assert.That(input.HandleEscape(), Is.False);
            Assert.That(menu.SaveMenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));

            var lead = command.SquadMembers[0];
            selection.SelectSingle(lead, false);
            var treatment = command.EncyclopediaEquipment.Supplies.treatment;
            Assert.That(Map01Probe.TryCalibrationGround(lead.Navigation, new Vector3(-1050, 0, -1190), out var point), Is.True);
            var crate = new SupplyCrate(point, treatment, 3.5f);
            ((List<SupplyCrate>)command.ActiveEncounter.SupplyCrates).Insert(0, crate);
            command.PickupSupply(crate, append: false);
            command.QueueSelectedMove(new Vector3(-1050, 0, -1210));
            Assert.That(lead.SkillOrders.Pending, Is.EqualTo(2));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(menu.SaveMenuOpen, Is.False);
            Assert.That(lead.SkillOrders.Pending, Is.EqualTo(1), "The pickup cancels before the queued move.");
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(lead.SkillOrders.Pending, Is.Zero);
            Assert.That(crate.IsEmpty, Is.False);
            Assert.That(lead.Inventory.Count(treatment.id), Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator GroundSupplyDamageRemovesWholeBundlesAndInvalidatesSavedPickups()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var member = command.SquadMembers[0];
            var inventory = member.Inventory;
            var held = new ItemInstance(InventoryCatalog.FindPickup("energy"));
            Assert.That(inventory.TryStore(held), Is.True);
            var armorId = inventory.At(UnitInventory.ArmorSlot).InstanceId;
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
            var rest = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
            Assert.That(inventory.TryStore(rest), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            Assert.That(command.PlaceInventoryFlare(member, 1, rest, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + rest.Definition.Duration + .1, .01f);
            var installed = encounter.Installations.Single();
            var installationId = installed.EntityId;
            var installationHealth = installed.Health;

            Assert.That(Map01Probe.TryCalibrationGround(member.Navigation, new Vector3(-1050, 0, -1190), out var point), Is.True);
            Assert.That(member.Navigation.Agent.Warp(point + Vector3.back * 20), Is.True);
            var direct = AddBundle(point);
            var area = AddBundle(point + Vector3.right * 2);
            var survivor = AddBundle(point + Vector3.right * 4);
            var survivorId = survivor.EntityId;
            var oldRevision = direct.Revision;
            var affected = new HashSet<Guid> { area.EntityId, held.InstanceId, armorId, installationId };
            Assert.That(encounter.CompleteGroundSupplyClear(null, direct, oldRevision), Is.EqualTo(SupplyActionResult.ActionBlocked));
            Assert.That(encounter.DeliverGroundSupplyArea(affected, Result(-1)), Is.Zero);
            Assert.That(encounter.DeliverGroundSupplyArea(affected, Result(double.PositiveInfinity)), Is.Zero);
            Assert.That(encounter.DeliverGroundSupplyArea(affected, Result(1, hit: false)), Is.Zero);
            Assert.That(direct.ItemCount, Is.EqualTo(2));
            Assert.That(area.ItemCount, Is.EqualTo(2));

            var input = command.GetComponent<RtsInputController>();
            var camera = Camera.main;
            var anchor = direct.Position + Vector3.up * .5f;
            camera.transform.SetPositionAndRotation(anchor + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            Vector2 pointer = camera.WorldToScreenPoint(anchor);
            Assert.That(input.SelectGroundSupplyEffectTarget(pointer), Is.True);
            Assert.That(direct.ItemCount, Is.EqualTo(2), "Selection must only queue an order.");
            Assert.That(member.SkillOrders.Pending, Is.EqualTo(1));
            member.SkillOrders.Advance(Time.timeAsDouble);
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Moving));
            Assert.That(direct.ItemCount, Is.EqualTo(2));
            Assert.That(input.HandleEscape(), Is.True);
            member.SkillOrders.Advance(Time.timeAsDouble);
            Assert.That(member.SkillOrders.Pending, Is.Zero);
            Assert.That(direct.ItemCount, Is.EqualTo(2));

            var competing = AddBundle(point + Vector3.left * 4);
            command.QueueGroundSupplyClear(competing, append: false);
            member.SkillOrders.Advance(Time.timeAsDouble);
            var collector = command.SquadMembers[1];
            Assert.That(collector.Navigation.Agent.Warp(competing.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(collector, competing, competing.Revision), Is.EqualTo(SupplyActionResult.Collected));
            member.SkillOrders.Advance(Time.timeAsDouble);
            Assert.That(competing.IsDestroyed, Is.False);
            Assert.That(member.SkillOrders.LastFailure, Is.EqualTo(SkillResult.InvalidTarget));

            Assert.That(input.SelectGroundSupplyEffectTarget(pointer), Is.True);
            member.SkillOrders.Advance(Time.timeAsDouble);
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Moving));
            command.PickupSupply(area, append: true);
            Assert.That(member.SkillOrders.Pending, Is.EqualTo(2));
            Guid directId = direct.EntityId, areaId = area.EntityId;
            const string pendingName = "Pending ground bundle order";
            yield return SaveGeneratorAndReturn(profile, pendingName);
            MapMatchCheckpoint pending;
            (command, pending) = ContinueGeneratorSave(profile, pendingName);
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            member = command.SquadMembers[0];
            direct = encounter.SupplyCrates.Single(crate => crate.EntityId == directId);
            area = encounter.SupplyCrates.Single(crate => crate.EntityId == areaId);
            Assert.That(pending.squad.members[0].deferred[0].kind, Is.EqualTo("clear-supply"));
            Assert.That(pending.squad.members[0].deferred[0].targetWorld, Is.EqualTo(directId.ToString("N")));
            Assert.That(member.SkillOrders.Pending, Is.EqualTo(2));
            Assert.That(direct.ItemCount, Is.EqualTo(2));
            Assert.That(encounter.DeliverGroundSupplyArea(affected, Result(1)), Is.EqualTo(1));
            Assert.That(encounter.DeliverGroundSupplyArea(affected, Result(1)), Is.Zero);
            Assert.That(member.Navigation.Agent.Warp(direct.Position), Is.True);
            int cleared = 0;
            command.TargetedSupplyChanged += value => { if (value == SupplyActionResult.GroundSupplyCleared) cleared++; };
            member.SkillOrders.Advance(Time.timeAsDouble);
            member.SkillOrders.Advance(Time.timeAsDouble);
            Assert.That(cleared, Is.EqualTo(1));
            Assert.That(encounter.CompleteGroundSupplyClear(member, direct, oldRevision), Is.EqualTo(SupplyActionResult.EmptyCrate));
            Assert.That(direct.Revision, Is.EqualTo(oldRevision + 1));
            Assert.That(direct.ItemCount + area.ItemCount, Is.Zero);
            Assert.That(encounter.SupplyVisibility(direct), Is.EqualTo(SupplyMarkerVisibility.Hidden));
            Assert.That(SupplyMarkers.TryMarkerPoint(area, Vector2.zero, out _), Is.False);
            Assert.That(encounter.TakeTargetedSupply(member, direct, oldRevision), Is.EqualTo(SupplyActionResult.EmptyCrate));
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(held.InstanceId));
            Assert.That(encounter.Installations.Single(value => value.EntityId == installationId).Health, Is.EqualTo(installationHealth));

            const string name = "Ground bundles removed";
            yield return null;
            yield return null;
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var resumed = command.SquadMembers[0];

            Assert.That(encounter.SupplyCrates.Any(crate => crate.EntityId == direct.EntityId || crate.EntityId == area.EntityId),
                Is.False);
            Assert.That(saved.entities.supplies.Any(crate => crate.id == direct.EntityId.ToString("N") ||
                crate.id == area.EntityId.ToString("N")), Is.False);
            Assert.That(encounter.SupplyCrates.Single(crate => crate.EntityId == survivorId).ItemCount, Is.EqualTo(2));
            Assert.That(resumed.SkillOrders.Pending, Is.Zero);
            Assert.That(resumed.Inventory.At(0).InstanceId, Is.EqualTo(held.InstanceId));
            Assert.That(resumed.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armorId));
            Assert.That(encounter.Installations.Single(value => value.EntityId == installationId).Health,
                Is.EqualTo(installationHealth));

            static DamageResult Result(double amount, bool hit = true) => new(hit, false, amount, 0, 0);

            SupplyCrate AddBundle(Vector3 position)
            {
                Assert.That(MapRoute.TryGround(MapRoute.Flat(position), out var grounded), Is.True);
                var definition = InventoryCatalog.FindPickup("energy");
                var crate = new SupplyCrate(grounded, new[] { new ItemInstance(definition), new ItemInstance(definition) },
                    3.5f, SupplySource.Dropped);
                ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, crate);
                return crate;
            }
        }

        [UnityTest]
        public IEnumerator Map01TornadoUsesItsExistingContactAreaForGroundBundles()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            Map01WeatherTests.SetWeather(encounter, WeatherKind.Tornado, 10, 1);
            var weather = encounter.Weather.Active;
            Assert.That(encounter.RegionalWeather.TryBounds(weather.RegionId, out var bounds), Is.True);
            var center = encounter.RegionalWeather.Positions[0];
            var outside = new[] { bounds.min + Vector2.one, bounds.max - Vector2.one }
                .OrderByDescending(point => (point - center).sqrMagnitude).First();
            Assert.That(encounter.RegionalWeather.ContactDamage(center, bounds, .05), Is.Positive);
            Assert.That(encounter.RegionalWeather.ContactDamage(outside, bounds, .05), Is.Zero);
            var covered = AddBundle(center);
            var untouched = AddBundle(outside);
            yield return null;
            Assert.That(covered.IsDestroyed, Is.True);
            Assert.That(covered.ItemCount, Is.Zero);
            Assert.That(untouched.ItemCount, Is.EqualTo(2));

            SupplyCrate AddBundle(Vector2 point)
            {
                var energy = InventoryCatalog.FindPickup("energy");
                var bundle = new SupplyCrate(new Vector3(point.x, 0, point.y),
                    new[] { new ItemInstance(energy), new ItemInstance(energy) }, 3.5f, SupplySource.Dropped);
                ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, bundle);
                return bundle;
            }
        }

        [UnityTest]
        public IEnumerator SoloReportsMissingPickupOnContinue() => MissingPickupOnContinue(1);

        [UnityTest]
        public IEnumerator EightMembersReportMissingPickupOnContinue() => MissingPickupOnContinue(8);

        private IEnumerator MissingPickupOnContinue(int squadSize)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, squadSize), Is.True);
            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(roaming.Created, Is.Zero);
            Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
            yield return null;
            yield return null;

            var selection = command.GetComponent<UnitSelection>();
            var lead = command.SquadMembers[0];
            int collectorSlot = squadSize == 1 ? 0 : 1;
            var collector = command.SquadMembers[collectorSlot];
            var treatment = command.EncyclopediaEquipment.Supplies.treatment;
            Assert.That(encounter.CaptureCheckpoint(out _), Is.EqualTo(CheckpointStatus.Ok), "before the pickup requests");
            Assert.That(Map01Probe.TryCalibrationGround(lead.Navigation, new Vector3(-1050, 0, -1190), out var point), Is.True);
            Assert.That(lead.Navigation.Agent.Warp(point + Vector3.back * 20), Is.True);
            var crate = new SupplyCrate(point, treatment, 3.5f);
            ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, crate);

            selection.SelectSquad();
            PickupMarker(command, crate);
            Assert.That(lead.SkillOrders.Pending, Is.EqualTo(1));
            command.PickupSupply(crate, append: true);
            Assert.That(lead.SkillOrders.Pending, Is.EqualTo(2));
            Assert.That(encounter.CaptureCheckpoint(out _), Is.EqualTo(CheckpointStatus.Ok), "with both pickup requests queued");

            Assert.That(collector.Navigation.Agent.Warp(point), Is.True);
            selection.SelectSingle(collector, false);
            if (collector == lead)
                Assert.That(command.TakeNearbySupply(), Is.EqualTo(SupplyActionResult.Collected));
            else
                PickupMarker(command, crate);
            Assert.That(crate.IsEmpty, Is.True);
            Assert.That(lead.SkillOrders.Pending, Is.EqualTo(2));
            Assert.That(command.SquadMembers.Sum(member => member.Inventory.Count(treatment.id)), Is.EqualTo(1));
            var collectedId = collector.Inventory.At(0).InstanceId;
            Assert.That(encounter.CaptureCheckpoint(out _), Is.EqualTo(CheckpointStatus.Ok), "after the requested item was collected");
            var run = encounter.RunId;

            Click("Pause Match");
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Unavailable pickup";
            var saves = command.PlayerSaves;
            Click("Confirm Match Save");
            Assert.That(saves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(slots.Single().CanResume, Is.True);
            yield return null;
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            int skippedNotices = 0;
            command.TargetedSupplyChanged += _ => skippedNotices++;
            Click("Continue Slot 0");
            yield return null;
            yield return null;

            encounter = command.ActiveEncounter;
            Assert.That(encounter.RunId, Is.EqualTo(run));
            Assert.That(command.SquadMembers.Count, Is.EqualTo(squadSize));
            lead = command.SquadMembers[0];
            collector = command.SquadMembers[collectorSlot];
            Assert.That(lead.SkillOrders.Pending, Is.Zero);
            Assert.That(lead.Navigation.HasDestination, Is.False);
            Assert.That(command.SkippedCheckpointOrders.Count, Is.EqualTo(2));
            Assert.That(collector.Inventory.At(0).InstanceId, Is.EqualTo(collectedId));
            Assert.That(command.SquadMembers.Sum(member => member.Inventory.Count(treatment.id)), Is.EqualTo(1));
            Assert.That(encounter.SupplyCrates.Any(item => item.EntityId == crate.EntityId), Is.False);
            Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("SupplyRestoreSkipped")));
            Assert.That(skippedNotices, Is.EqualTo(1));

            selection = command.GetComponent<UnitSelection>();
            selection.SelectSquad();
            var move = command.MoveSelected(point + Vector3.forward * 15);
            Assert.That(move.Status, Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(move.MovedCount, Is.EqualTo(squadSize));
            command.Issue(Order.Stop);

            selection.SelectSingle(collector, false);
            collector.GetComponent<Combatant>().ReceiveDirectHealthDamage(10);
            Assert.That(command.UseTreatment(), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Assert.That(collector.Inventory.IsUsing, Is.False);
            Assert.That(collector.Inventory.Count(treatment.id), Is.EqualTo(1));

            int capacity = UnitInventory.GeneralSlots * ItemDefinition.ForSupply(treatment).StackLimit;
            for (int i = 1; i < capacity; i++) Assert.That(collector.Inventory.TryStore(treatment), Is.True);
            Assert.That(collector.Navigation.Agent.Warp(point), Is.True);
            var extra = new SupplyCrate(point, treatment, 3.5f);
            ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, extra);
            PickupMarker(command, extra);
            Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("InventoryFull")));
            Assert.That(extra.IsEmpty, Is.False);
            Assert.That(extra.Revision, Is.Zero);
            Assert.That(command.SquadMembers.Sum(member => member.Inventory.Count(treatment.id)), Is.EqualTo(capacity));
        }

        [UnityTest]
        public IEnumerator Map01FieldLightStackPreservesPlacedAndCarriedStatesThroughContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            const string id = "placed-light";
            var crate = encounter.SupplyCrates.Single(value =>
                !value.IsEmpty && value.Source == SupplySource.Fixed && value.Equipment?.Id == id);
            var crateId = crate.EntityId;
            var source = command.SquadMembers[0];
            var receiver = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            Assert.That(MapRoute.TryGround(MapRoute.Flat(crate.Position), out var pickup), Is.True);
            Assert.That(source.Navigation.Agent.Warp(pickup), Is.True);
            selection.SelectSingle(source, false);
            yield return null;
            command.PickupSupply(crate, append: false);
            double deadline = Time.realtimeSinceStartupAsDouble + 3;
            while (!crate.IsEmpty && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(crate.IsEmpty, Is.True);
            var fresh = source.Inventory.At(0);
            Assert.That(fresh.Definition.Id, Is.EqualTo(id));
            Assert.That(fresh.InstallationEnergy, Is.Null);

            var used = new ItemInstance(fresh.Definition)
            {
                InstallationMaximum = 200, InstallationHealth = 192, InstallationEnergy = 70
            };
            Assert.That(source.Inventory.TryStore(used), Is.True);
            Assert.That(source.Inventory.ItemsAt(0), Is.EqualTo(new[] { fresh, used }));
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(receiver, pad, Vector3.back), Is.True);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(receiver.transform.position) + Vector2.right * 3, out var nearby), Is.True);
            Assert.That(source.Navigation.Agent.Warp(nearby), Is.True);
            Assert.That(command.TransferInventory(source, receiver, 0, 2), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(source.Inventory.Count(id), Is.Zero);
            Assert.That(receiver.Inventory.ItemsAt(0), Is.EqualTo(new[] { fresh, used }));
            selection.SelectSingle(receiver, false);
            var actor = receiver.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            input.ConfirmInventoryPoint(pad);
            Assert.That(encounter.InstallationActionLabel(actor), Is.EqualTo("InventoryInstalling"));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(encounter.InstallationActionLabel(actor), Is.Null);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(receiver.Inventory.ItemsAt(0), Is.EqualTo(new[] { fresh, used }));

            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            input.ConfirmInventoryPoint(pad);
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.01, .01f);
            var lamp = encounter.Installations.Single();
            Assert.That(lamp.Item, Is.SameAs(fresh));
            Assert.That(receiver.Inventory.ItemsAt(0), Is.EqualTo(new[] { used }));
            input.SelectInstallation(lamp);
            yield return null;
            Click("Operate installation");
            encounter.AdvanceInstallations(Time.timeAsDouble, 40);
            Assert.That(lamp.LightOn, Is.True);
            Assert.That(lamp.Energy, Is.InRange(259, 260));
            yield return SaveGeneratorAndReturn(profile, "One placed light");
            (command, _) = ContinueGeneratorSave(profile, "One placed light");
            yield return null;
            encounter = command.ActiveEncounter;
            lamp = encounter.Installations.Single();
            receiver = command.SquadMembers[1];
            Assert.That(lamp.Item.InstanceId, Is.EqualTo(fresh.InstanceId));
            Assert.That(lamp.LightOn, Is.True);
            Assert.That(lamp.Energy, Is.InRange(258, 260));
            Assert.That(receiver.Inventory.Quantity(0), Is.EqualTo(1));
            AssertUsed(receiver.Inventory.At(0));
            Assert.That(encounter.SupplyCrates.Any(value => value.EntityId == crateId && !value.IsEmpty), Is.False);

            command.GetComponent<UnitSelection>().SelectSingle(receiver, false);
            input = command.GetComponent<RtsInputController>();
            input.SelectInstallation(lamp);
            yield return null;
            Click("Recover installation");
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.01, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(receiver.Inventory.Quantity(0), Is.EqualTo(2));
            AssertUsed(receiver.Inventory.At(0));
            var recovered = receiver.Inventory.ItemsAt(0)[1];
            Assert.That(recovered.InstanceId, Is.EqualTo(fresh.InstanceId));
            Assert.That(recovered.InstallationHealth, Is.EqualTo(200));
            Assert.That(recovered.InstallationEnergy, Is.InRange(258, 260));
            yield return SaveGeneratorAndReturn(profile, "Two stacked lights");
            (command, _) = ContinueGeneratorSave(profile, "Two stacked lights");
            yield return null;
            receiver = command.SquadMembers[1];
            Assert.That(receiver.Inventory.Quantity(0), Is.EqualTo(2));
            AssertUsed(receiver.Inventory.At(0));
            var restoredFresh = receiver.Inventory.ItemsAt(0)[1];
            Assert.That(restoredFresh.InstanceId, Is.EqualTo(recovered.InstanceId));
            Assert.That(restoredFresh.InstallationEnergy, Is.EqualTo(recovered.InstallationEnergy).Within(.000001));
            Assert.That(restoredFresh.InstallationHealth, Is.EqualTo(recovered.InstallationHealth));
            Assert.That(command.ActiveEncounter.Installations, Is.Empty);

            void AssertUsed(ItemInstance item)
            {
                Assert.That(item.InstanceId, Is.EqualTo(used.InstanceId));
                Assert.That(item.InstallationHealth, Is.EqualTo(192));
                Assert.That(item.InstallationEnergy, Is.EqualTo(70));
            }
        }

        [UnityTest]
        public IEnumerator SandboxGeneratorChargesWithinReachAndClearsWithoutChangingStandardSaves()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);
            yield return SaveGeneratorAndReturn(profile, "Before sandbox generator");
            command = Object.FindFirstObjectByType<UnitCommand>();
            string account = profile.Encode();
            var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                .ToDictionary(path => path, File.ReadAllBytes);
            Assert.That(files, Is.Not.Empty);

            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;
            var member = command.SandboxMember;
            var floors = command.SandboxPlacementFloors;
            var input = command.GetComponent<RtsInputController>();
            Vector3 point = Map01Probe.CampfirePad;
            const string id = "generator";
            var definition = EquipmentContent.Find(id);

            Click("Set Sandbox Recovery Sample");
            Click("Open Sandbox Presets");
            GameObject.Find("Sandbox Preset Name").GetComponent<InputField>().text = "Generator baseline";
            Click("Save Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            yield return FocusPad();

            GrantKit();
            var kit = member.Inventory.At(0);
            BeginPlacement();
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(member.Inventory.At(0), Is.SameAs(kit));
            AssertCleanup();

            BeginPlacement();
            command.AdvanceSandboxInstallations(Time.timeAsDouble + definition.Duration - .25, 0);
            Assert.That(command.SandboxInstallation, Is.Null);
            command.AdvanceSandboxInstallations(Time.timeAsDouble + definition.Duration + .05, 0);
            var generator = command.SandboxInstallation;
            Assert.That(generator, Is.Not.Null);
            Assert.That(generator.Health, Is.EqualTo(definition.Magnitude));
            Assert.That(generator.MaximumEnergy, Is.EqualTo(250));
            Assert.That(generator.Energy, Is.EqualTo(100));
            Assert.That(member.Inventory.Count(id), Is.Zero);

            Assert.That(MapRoute.TryGround(MapRoute.Flat(point) + Vector2.right * 115, out var outside), Is.True);
            Assert.That(member.Navigation.Agent.Warp(outside), Is.True);
            Click("Toggle Sandbox Generator");
            Assert.That(command.SandboxGeneratorCharging, Is.False);
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 1);
            Assert.That(generator.Energy, Is.EqualTo(101.5));
            Assert.That(command.SandboxRecovery.Energy, Is.Zero);

            yield return FocusPad();
            Click("Toggle Sandbox Generator");
            Assert.That(command.SandboxGeneratorCharging, Is.True);
            double before = generator.Energy;
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 1);
            Assert.That(command.SandboxRecovery.Energy, Is.EqualTo(10));
            Assert.That(generator.Energy, Is.EqualTo(before + 1.5 - 10));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(command.SandboxGeneratorCharging, Is.False);
            Click("Toggle Sandbox Generator");
            Assert.That(command.SandboxGeneratorCharging, Is.True);
            Assert.That(member.Navigation.Agent.Warp(outside), Is.True);
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 1);
            Assert.That(command.SandboxGeneratorCharging, Is.False);
            Assert.That(command.SandboxRecovery.Energy, Is.EqualTo(10));

            yield return FocusPad();
            Click("Toggle Sandbox Generator");
            Assert.That(command.SandboxGeneratorCharging, Is.True);
            generator.TransferEnergy(generator.Energy - 1);
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 1);
            Assert.That(command.SandboxRecovery.Energy, Is.EqualTo(12.5));
            Assert.That(generator.Energy, Is.Zero);
            Assert.That(command.SandboxGeneratorCharging, Is.False);

            Click("Retrieve Sandbox Storage");
            double retrievedEnergy = generator.Energy;
            command.AdvanceSandboxInstallations(Time.timeAsDouble + Encounter.InstallationRecoverySeconds + .05, 0);
            Assert.That(member.Inventory.At(0), Is.SameAs(kit));
            Assert.That(kit.InstallationEnergy, Is.EqualTo(retrievedEnergy));
            AssertCleanup();

            PlaceKit();
            Click("Reset Sandbox Session");
            AssertCleanup();
            Assert.That(member.Inventory.Count(id), Is.Zero);

            yield return null;
            yield return FocusPad();
            GrantKit();
            PlaceKit();
            Click("Open Sandbox Presets");
            Click("Load Sandbox Preset");
            Click("Close Sandbox Presets");
            AssertCleanup();
            Assert.That(member.Inventory.Count(id), Is.Zero);
            Assert.That(command.SandboxRecovery.Energy, Is.Zero);

            yield return null;
            yield return FocusPad();
            GrantKit();
            PlaceKit();
            Click("Toggle Sandbox Generator");
            Assert.That(command.SandboxGeneratorCharging, Is.True);
            Click("Exit Sandbox Session");
            AssertCleanup();
            Assert.That(profile.Encode(), Is.EqualTo(account));
            Assert.That(Directory.GetFiles(folder, "*", SearchOption.AllDirectories), Is.EquivalentTo(files.Keys));
            foreach (var file in files) Assert.That(File.ReadAllBytes(file.Key), Is.EqualTo(file.Value));
            Click("Close Sandbox Mode");
            var (resumed, _) = ContinueGeneratorSave(profile, "Before sandbox generator");
            Assert.That(resumed.ActiveEncounter.IsProductionSurvival, Is.True);
            Assert.That(resumed.SandboxMember, Is.Null);

            IEnumerator FocusPad()
            {
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
                input.CameraController.FocusMapPoint(point);
                yield return null;
            }

            void GrantKit()
            {
                Click("Select Sandbox Generator");
                Click("Grant Sandbox Storage");
                Assert.That(member.Inventory.Count(id), Is.EqualTo(1));
                Assert.That(GameObject.Find("Grant Sandbox Storage").GetComponent<Button>().interactable, Is.False);
            }

            void BeginPlacement()
            {
                Click("Aim Sandbox Storage");
                input.ConfirmSandboxInstallation(input.CameraController.ViewCamera.WorldToScreenPoint(point));
                Assert.That(command.SandboxInstallationWorking, Is.True);
            }

            void PlaceKit()
            {
                BeginPlacement();
                command.AdvanceSandboxInstallations(Time.timeAsDouble + definition.Duration + .05, 0);
                Assert.That(command.SandboxInstallation, Is.Not.Null);
            }

            void AssertCleanup()
            {
                Assert.That(command.SandboxInstallation, Is.Null);
                Assert.That(command.SandboxGeneratorCharging, Is.False);
                Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            }
        }

        [UnityTest]
        public IEnumerator SandboxFieldLightPreservesResourceAndClearsItsPreview()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            string account = profile.Encode();
            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;

            var member = command.SandboxMember;
            var floors = command.SandboxPlacementFloors;
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var input = command.GetComponent<RtsInputController>();
            var point = Map01Probe.CampfirePad;
            const string id = "placed-light";
            var definition = EquipmentContent.Find(id);
            var recovery = command.SandboxRecovery;
            Assert.That((definition.Magnitude, definition.Duration, definition.StackLimit), Is.EqualTo((200f, 2f, 2)));

            Click("Open Sandbox Presets");
            GameObject.Find("Sandbox Preset Name").GetComponent<InputField>().text = "Light baseline";
            Click("Save Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;

            Click("Select Sandbox Light");
            Click("Grant Sandbox Storage");
            Click("Grant Sandbox Storage");
            Assert.That(member.Inventory.Count(id), Is.EqualTo(2));
            Assert.That(GameObject.Find("Grant Sandbox Storage").GetComponent<Button>().interactable, Is.False);
            var kit = member.Inventory.At(0);
            var spare = member.Inventory.ItemsAt(0)[1];
            yield return FocusPad();
            Click("Aim Sandbox Storage");
            input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(point + Vector3.right * 4));
            Assert.That(command.SandboxInstallationAiming, Is.True);
            Assert.That(command.SandboxInstallationWorking, Is.False);
            input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(point));
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(member.Inventory.ItemsAt(0), Is.EqualTo(new[] { kit, spare }));
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));

            yield return Place();
            var light = command.SandboxInstallation;
            var preview = light.GetComponentInChildren<Light>();
            Assert.That(preview.type, Is.EqualTo(LightType.Point));
            Assert.That(light.Item, Is.SameAs(kit));
            Assert.That(light.Health, Is.EqualTo(200));
            Assert.That(light.Energy, Is.EqualTo(300));
            Assert.That(double.IsPositiveInfinity(light.ExpiresAt), Is.True);
            Assert.That(member.Inventory.ItemsAt(0), Is.EqualTo(new[] { spare }));
            Assert.That(preview.enabled || light.LightOn, Is.False);
            CheckLabel("InstallationLightOn");

            Click("Toggle Sandbox Light");
            Assert.That(preview.enabled && light.LightOn, Is.True);
            CheckLabel("InstallationLightOff");
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 100);
            Assert.That(light.Energy, Is.EqualTo(200).Within(.3));
            Click("Toggle Sandbox Light");
            Assert.That(preview.enabled || light.LightOn, Is.False);
            double beforeRecharge = light.Energy;
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 10);
            Assert.That(light.Energy, Is.EqualTo(beforeRecharge + 15).Within(.01));
            Click("Toggle Sandbox Light");
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 300);
            Assert.That(light.Energy, Is.Zero);
            Assert.That(preview.enabled || light.LightOn, Is.False);
            Assert.That(GameObject.Find("Toggle Sandbox Light").GetComponent<Button>().interactable, Is.False);
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 300);
            Assert.That(light.Energy, Is.EqualTo(300));
            Assert.That(command.SandboxRecovery, Is.EqualTo(recovery));
            Click("Toggle Sandbox Light");
            command.AdvanceSandboxInstallations(Time.timeAsDouble, 140);

            Click("Retrieve Sandbox Storage");
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Click("Cancel Sandbox Storage");
            Assert.That(SandboxPreview(), Is.SameAs(preview.gameObject));
            Assert.That(light.LightOn, Is.True);
            Click("Retrieve Sandbox Storage");
            yield return new WaitForSeconds((float)Encounter.InstallationRecoverySeconds + .05f);
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(SandboxPreview(), Is.Null);
            Assert.That(member.Inventory.ItemsAt(0), Is.EqualTo(new[] { spare, kit }));
            Assert.That(kit.InstallationEnergy, Is.InRange(155, 160));
            Assert.That(kit.InstallationHealth, Is.EqualTo(200));
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));

            yield return Place();
            light = command.SandboxInstallation;
            Assert.That(light.Item, Is.SameAs(spare));
            Assert.That(light.LightOn, Is.False);
            Assert.That(light.Energy, Is.EqualTo(300));
            Assert.That(member.Inventory.At(0), Is.SameAs(kit));
            Assert.That(kit.InstallationEnergy, Is.InRange(155, 160));
            Click("Toggle Sandbox Light");
            Click("Open Sandbox Presets");
            Click("Load Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            CheckCleared();

            Click("Select Sandbox Light");
            Click("Grant Sandbox Storage");
            yield return FocusPad();
            yield return Place();
            Click("Toggle Sandbox Light");
            Click("Reset Sandbox Session");
            yield return null;
            CheckCleared();

            Click("Select Sandbox Light");
            Click("Grant Sandbox Storage");
            yield return FocusPad();
            yield return Place();
            Click("Toggle Sandbox Light");
            Click("Exit Sandbox Session");
            Assert.That(command.SandboxMember, Is.Null);
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(profile.Encode(), Is.EqualTo(account));
            CheckCleared();

            IEnumerator FocusPad()
            {
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
                camera.FocusMapPoint(point);
                yield return null;
            }

            IEnumerator Place()
            {
                Click("Aim Sandbox Storage");
                input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(point));
                Assert.That(command.SandboxInstallationWorking, Is.True);
                yield return new WaitForSeconds(definition.Duration + .05f);
                Assert.That(command.SandboxInstallation?.Kind, Is.EqualTo(InstallationKind.Light));
            }

            void CheckCleared()
            {
                Assert.That(command.SandboxInstallation, Is.Null);
                Assert.That(SandboxPreview(), Is.Null);
                Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            }

            static GameObject SandboxPreview() => GameObject.Find("Sandbox Field Light Preview");

            static void CheckLabel(string key) =>
                Assert.That(GameObject.Find("Toggle Sandbox Light").GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get(key)));
        }

        [UnityTest]
        public IEnumerator SandboxBlizzardCampfireUsesExistingRecoveryAndExpiresIndependently()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            string account = profile.Encode();
            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;

            const string id = "campfire";
            var member = command.SandboxMember;
            var floors = command.SandboxPlacementFloors;
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var input = command.GetComponent<RtsInputController>();
            var point = Map01Probe.CampfirePad;
            var definition = EquipmentContent.Find(id);
            Assert.That(command.SandboxWeather, Is.EqualTo(WeatherKind.None));
            Click("Set Sandbox Recovery Sample");
            Click("Open Sandbox Presets");
            GameObject.Find("Sandbox Preset Name").GetComponent<InputField>().text = "Campfire baseline";
            Click("Save Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;

            Click("Select Sandbox Campfire");
            Click("Grant Sandbox Storage");
            Click("Grant Sandbox Storage");
            Assert.That(member.Inventory.Count(id), Is.EqualTo(2));
            Assert.That(GameObject.Find("Grant Sandbox Storage").GetComponent<Button>().interactable, Is.False);
            yield return FocusPad();
            Click("Aim Sandbox Storage");
            input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(point));
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(member.Inventory.Count(id), Is.EqualTo(2));
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));

            yield return Place();
            var fire = command.SandboxInstallation;
            Assert.That(fire.Kind, Is.EqualTo(InstallationKind.Campfire));
            Assert.That(fire.Health, Is.EqualTo(150));
            Assert.That(fire.Recoverable, Is.False);
            Assert.That(GameObject.Find("Retrieve Sandbox Storage").GetComponent<Button>().interactable, Is.False);
            Assert.That(GameObject.Find("Aim Sandbox Storage").GetComponent<Button>().interactable, Is.False);
            command.AimSandboxInstallation();
            Assert.That(command.SandboxInstallationAiming, Is.False);
            Assert.That(member.Inventory.Count(id), Is.EqualTo(1));
            double expires = fire.ExpiresAt;
            Assert.That(expires - Time.timeAsDouble, Is.InRange(179.75, 180));
            yield return new WaitForSeconds(.15f);
            Assert.That(command.SandboxRecovery.Health, Is.EqualTo(1));

            Click("Sandbox Blizzard Weather");
            Assert.That(command.SandboxWeather, Is.EqualTo(WeatherKind.Snow));
            double start = Time.timeAsDouble;
            yield return new WaitForSeconds(.3f);
            Assert.That(command.SandboxRecovery.Health - 1,
                Is.EqualTo((Time.timeAsDouble - start) * EquipmentContent.CampfireRecovery).Within(.1));
            Assert.That(command.SandboxRecovery.Stamina, Is.Zero);
            Assert.That(command.SandboxRecovery.Energy, Is.Zero);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(point) + Vector2.right * 115, out var outside), Is.True);
            Assert.That(member.Navigation.Agent.Warp(outside), Is.True);
            double hp = command.SandboxRecovery.Health;
            yield return new WaitForSeconds(.15f);
            Assert.That(command.SandboxRecovery.Health, Is.EqualTo(hp));
            Click("Sandbox Clear Weather");
            Assert.That(fire.ExpiresAt, Is.EqualTo(expires));
            yield return FocusPad();
            yield return new WaitForSeconds(.15f);
            Assert.That(command.SandboxRecovery.Health, Is.EqualTo(hp));

            Click("Sandbox Blizzard Weather");
            command.AdvanceSandboxInstallations(expires - .001, 0);
            Assert.That(command.SandboxInstallation, Is.SameAs(fire));
            hp = command.SandboxRecovery.Health;
            command.AdvanceSandboxInstallations(expires, 1);
            Assert.That(command.SandboxRecovery.Health, Is.EqualTo(hp));
            Assert.That(command.SandboxSupplyNotice, Is.EqualTo("SandboxCampfireExpired"));
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(member.Inventory.Count(id), Is.EqualTo(1));

            yield return Place();
            Click("Open Sandbox Presets");
            Click("Load Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            AssertReset();

            Click("Select Sandbox Campfire");
            Click("Grant Sandbox Storage");
            yield return FocusPad();
            Click("Sandbox Blizzard Weather");
            yield return Place();
            Click("Reset Sandbox Session");
            yield return null;
            AssertReset();

            Click("Sandbox Blizzard Weather");
            Click("Open Sandbox Presets");
            GameObject.Find("Sandbox Preset Name").GetComponent<InputField>().text = "Blizzard baseline";
            Click("Save Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            Click("Sandbox Clear Weather");
            Click("Open Sandbox Presets");
            Click("Load Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            AssertReset(WeatherKind.Snow);
            Assert.That(GameObject.Find("Sandbox Blizzard Weather").GetComponent<Button>().interactable, Is.False);
            Assert.That(GameObject.Find("Sandbox Clear Weather").GetComponent<Button>().interactable, Is.True);

            Click("Sandbox Clear Weather");
            Click("Reset Sandbox Session");
            yield return null;
            AssertReset(WeatherKind.Snow);

            Click("Select Sandbox Campfire");
            Click("Grant Sandbox Storage");
            yield return FocusPad();
            yield return Place();
            hp = command.SandboxRecovery.Health;
            yield return new WaitForSeconds(.3f);
            Assert.That(command.SandboxRecovery.Health, Is.GreaterThan(hp));

            Click("Open Sandbox Presets");
            Click("Previous Sandbox Preset");
            Click("Load Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            AssertReset();
            Click("Exit Sandbox Session");
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(command.SandboxWeather, Is.EqualTo(WeatherKind.None));
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(profile.Encode(), Is.EqualTo(account));

            IEnumerator FocusPad()
            {
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
                camera.FocusMapPoint(point);
                yield return null;
            }

            IEnumerator Place()
            {
                Click("Aim Sandbox Storage");
                input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(point));
                Assert.That(command.SandboxInstallationWorking, Is.True);
                yield return new WaitForSeconds(definition.Duration + .05f);
                Assert.That(command.SandboxInstallation, Is.Not.Null);
            }

            void AssertReset(WeatherKind weather = WeatherKind.None)
            {
                Assert.That(command.SandboxWeather, Is.EqualTo(weather));
                Assert.That(command.SandboxInstallation, Is.Null);
                Assert.That(command.SandboxRecovery, Is.EqualTo((1d, 0d, 0d, true)));
                Assert.That(member.Inventory.Count(id), Is.Zero);
                Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            }
        }

        [UnityTest]
        public IEnumerator SandboxRestSiteUsesExistingSupportRules() =>
            VerifySandboxRecoveryInstallation(InstallationKind.RestSite, "rest-site", 200, 2, 10, 3);

        [UnityTest]
        public IEnumerator SandboxInfirmaryUsesExistingSupportRules() =>
            VerifySandboxRecoveryInstallation(InstallationKind.FieldInfirmary, "field-infirmary", 300, 3, 20, 2);

        private IEnumerator VerifySandboxRecoveryInstallation(InstallationKind kind, string id, int hp, float duration, float radius, float rate)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            string initialProfile = profile.Encode();
            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;
            var member = command.SandboxMember;
            var floors = command.SandboxPlacementFloors;
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var input = command.GetComponent<RtsInputController>();
            var point = Map01Probe.CampfirePad;
            var definition = EquipmentContent.Find(id);
            Assert.That(definition.StackLimit, Is.EqualTo(1));
            Assert.That(definition.Duration, Is.EqualTo(duration));
            Assert.That(EquipmentContent.InstallationRecovery(kind), Is.EqualTo((radius, rate)));
            Click("Set Sandbox Recovery Sample");
            Click("Open Sandbox Presets");
            GameObject.Find("Sandbox Preset Name").GetComponent<InputField>().text = "Recovery installation baseline";
            Click("Save Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;

            Click("Select Sandbox " + kind);
            Click("Grant Sandbox Storage");
            Assert.That(GameObject.Find("Grant Sandbox Storage").GetComponent<Button>().interactable, Is.False);
            Assert.That(member.Inventory.Count(id), Is.EqualTo(1));
            var kit = Enumerable.Range(0, member.Inventory.Capacity).Select(member.Inventory.At).Single(item => item != null);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
            camera.FocusMapPoint(point);
            yield return null;

            Vector2 pointer = camera.ViewCamera.WorldToScreenPoint(point);
            Click("Aim Sandbox Storage");
            input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(point + Vector3.right * 4));
            Assert.That(command.SandboxInstallationAiming, Is.True);
            Assert.That(command.SandboxInstallationWorking, Is.False);
            input.ConfirmSandboxInstallation(pointer);
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(member.Inventory.Count(id), Is.EqualTo(1));
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));

            yield return Place();
            var value = command.SandboxInstallation;
            Assert.That(value.Item, Is.SameAs(kit));
            Assert.That(value.Health, Is.EqualTo(hp));
            Assert.That(value.Kind, Is.EqualTo(kind));
            Assert.That(GameObject.Find("Deposit Sandbox Storage").GetComponent<Button>().interactable, Is.False);
            Assert.That(member.Inventory.Count(id), Is.Zero);
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Occupied));

            double before = RecoveryValue();
            double start = Time.timeAsDouble;
            yield return new WaitForSeconds(.3f);
            Assert.That(RecoveryValue() - before, Is.EqualTo((Time.timeAsDouble - start) * rate).Within(.12));
            Assert.That(kind == InstallationKind.RestSite ? command.SandboxRecovery.Health : command.SandboxRecovery.Stamina,
                Is.EqualTo(kind == InstallationKind.RestSite ? 1 : 0));
            Assert.That(MapRoute.TryGround(MapRoute.Flat(point) + Vector2.right * (radius + 8), out var outside), Is.True);
            Assert.That(member.Navigation.Agent.Warp(outside), Is.True);
            before = RecoveryValue();
            yield return new WaitForSeconds(.2f);
            Assert.That(RecoveryValue(), Is.EqualTo(before));
            Click("Retrieve Sandbox Storage");
            Assert.That(command.SandboxInstallationWorking, Is.False);

            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
            Click("Retrieve Sandbox Storage");
            Assert.That(command.SandboxInstallationWorking, Is.True);
            Click("Cancel Sandbox Storage");
            Assert.That(command.SandboxInstallation, Is.SameAs(value));
            Assert.That(member.Inventory.Count(id), Is.Zero);
            Click("Retrieve Sandbox Storage");
            yield return new WaitForSeconds((float)Encounter.InstallationRecoverySeconds + .05f);
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(Enumerable.Range(0, member.Inventory.Capacity).Select(member.Inventory.At), Does.Contain(kit));
            Assert.That(kit.InstallationHealth, Is.EqualTo(hp));
            before = RecoveryValue();
            yield return null;
            Assert.That(RecoveryValue(), Is.EqualTo(before));

            yield return Place();
            Click("Open Sandbox Presets");
            Click("Load Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            AssertClean();

            Click("Select Sandbox " + kind);
            Click("Grant Sandbox Storage");
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
            camera.FocusMapPoint(point);
            yield return null;
            pointer = camera.ViewCamera.WorldToScreenPoint(point);
            yield return Place();
            Click("Reset Sandbox Session");
            yield return null;
            AssertClean();

            Click("Select Sandbox " + kind);
            Click("Grant Sandbox Storage");
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
            camera.FocusMapPoint(point);
            yield return null;
            pointer = camera.ViewCamera.WorldToScreenPoint(point);
            yield return Place();
            Click("Exit Sandbox Session");
            Assert.That(command.SandboxMember, Is.Null);
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.SandboxInstallation, Is.Null);
            Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(profile.Encode(), Is.EqualTo(initialProfile));

            IEnumerator Place()
            {
                Click("Aim Sandbox Storage");
                input.ConfirmSandboxInstallation(pointer);
                Assert.That(command.SandboxInstallationWorking, Is.True);
                Assert.That(command.SandboxInstallation, Is.Null);
                Assert.That(member.Inventory.Count(id), Is.EqualTo(1));
                yield return new WaitForSeconds(duration + .05f);
                Assert.That(command.SandboxInstallation, Is.Not.Null);
            }

            double RecoveryValue() => kind == InstallationKind.RestSite ? command.SandboxRecovery.Stamina : command.SandboxRecovery.Health;

            void AssertClean()
            {
                Assert.That(command.SandboxInstallation, Is.Null);
                Assert.That(command.SandboxInstallationAiming || command.SandboxInstallationWorking, Is.False);
                Assert.That(floors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
                Assert.That(member.Inventory.Count(id), Is.Zero);
                Assert.That(command.SandboxRecovery, Is.EqualTo((1d, 0d, 0d, true)));
            }
        }

        private const string ClinicPassageId = "363eb983e1874f45b892318b49dd057a";
        private const string WarehousePassageId = "39e6d12d63fc40fa8a8ad515ce3ac0b2";

        [UnityTest]
        public IEnumerator AuthoredClinicDoorAndWalkContinueOnMap01() =>
            VerifyAuthoredPassage(ClinicPassageId, WarehousePassageId, "Clinic door control", legacy: true);

        [UnityTest]
        public IEnumerator AuthoredWarehouseDoorAndWalkContinueOnMap01() =>
            VerifyAuthoredPassage(WarehousePassageId, ClinicPassageId, "Warehouse door control", legacy: false);

        private IEnumerator VerifyAuthoredPassage(string partId, string otherId, string control, bool legacy)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            var door = FindDoor(partId);
            Assert.That(FindDoor(otherId).PassageClosed, Is.False);
            Vector3 threshold = door.transform.position;
            Vector3 outside = threshold + Vector3.back * 4;
            Vector3 inside = threshold + Vector3.forward * 8;
            Assert.That(command.ActiveEncounter.PlacementFloors.FloorAt(inside), Is.EqualTo(1));
            Assert.That(MapRoute.TryGround(MapRoute.Flat(outside), out outside), Is.True);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(inside), out inside), Is.True);
            var selection = command.GetComponent<UnitSelection>();
            var unit = command.SquadMembers[0];
            string unitId = unit.UnitId;
            selection.SelectSingle(unit, false);
            Assert.That(unit.Navigation.Agent.Warp(outside), Is.True);
            yield return Until(() => unit.Navigation.TryPlan(inside, new NavMeshPath()), "The authored open entrance connects both endpoints.");
            Assert.That(door.PassageClosed, Is.False);
            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().Single();
            var path = new NavMeshPath();

            var controlPoint = door.transform.Find(control).position;
            Assert.That(unit.Navigation.Agent.Warp(threshold), Is.True);
            PointerAt(controlPoint);
            Assert.That(door.PassageClosed, Is.False);
            Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("PassageOccupied")));
            Assert.That(unit.Navigation.Agent.Warp(outside), Is.True);
            PointerAt(controlPoint);
            Assert.That(door.PassageClosed, Is.True);
            Assert.That(FindDoor(otherId).PassageClosed, Is.False);
            Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("PassageClosed")));
            var rayStart = outside;
            yield return Until(() => NavMesh.Raycast(rayStart, inside, out _, NavMesh.AllAreas) &&
                !unit.Navigation.TryPlan(inside, path), "The closed entrance separates the interior.");
            PointerAt(inside);
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.NoCompletePath));

            int routeCount = 0, bridgeCount = 0;
            foreach (var region in layout.regions)
            foreach (var rescue in layout.rescueCandidates)
            {
                Assert.That(MapRoute.TryGround(region.center, out var start), Is.True, region.id);
                Assert.That(MapRoute.TryGround(rescue, out var finish), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(start), Is.True);
                Assert.That(unit.Navigation.TryPlan(finish, path), Is.True, region.id + " to " + rescue);
                routeCount++;
            }
            foreach (var bridge in layout.internalBridges.Concat(layout.outerBridges))
            {
                Assert.That(MapRoute.TryGround(bridge.from, out var start), Is.True, bridge.id);
                Assert.That(MapRoute.TryGround(bridge.to, out var finish), Is.True, bridge.id);
                Assert.That(unit.Navigation.Agent.Warp(start), Is.True);
                Assert.That(unit.Navigation.TryPlan(finish, path), Is.True, bridge.id);
                Assert.That(NavMesh.Raycast(start, finish, out _, NavMesh.AllAreas), Is.False, bridge.id);
                bridgeCount++;
            }
            Assert.That((routeCount, bridgeCount), Is.EqualTo((35, 5)));
            Debug.Log($"TFCORE45B: {control}: {routeCount} agent paths and {bridgeCount} direct bridge corridors with the door closed.");

            Assert.That(unit.Navigation.Agent.Warp(outside), Is.True);
            const string closedSlot = "Passage closed";
            yield return SaveGeneratorAndReturn(profile, closedSlot);
            var reloaded = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(reloaded.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            string id = slots.Single(slot => slot.Name == closedSlot).Id;
            Assert.That(reloaded.PlayerSaves.Read(MatchSaveType.Manual, id, false, profile, out var checkpoint),
                Is.EqualTo(CheckpointStatus.Ok));
            if (legacy)
            {
                // QA44G-era saves contained the clinic row only.
                checkpoint.entities.environmentParts = checkpoint.entities.environmentParts.Where(row => row.id == partId).ToArray();
            }
            else
            {
                var rows = checkpoint.entities.environmentParts;
                var doorRow = rows.Single(row => row.id == partId);
                var upperCaseDoor = new EnvironmentPartCheckpoint
                {
                    id = doorRow.id.ToUpperInvariant(), kind = doorRow.kind, passageClosed = doorRow.passageClosed
                };
                checkpoint.entities.environmentParts = rows.Append(upperCaseDoor).ToArray();
                Assert.That(checkpoint.Validate(), Is.EqualTo(CheckpointStatus.Corrupt), "The same ID cannot be stored twice.");
                checkpoint.entities.environmentParts = rows.Select(row => row == doorRow ? upperCaseDoor : row).ToArray();
            }

            var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
            Assert.That(store.Write(id, checkpoint), Is.EqualTo(CheckpointStatus.Ok));
            (command, _) = ContinueGeneratorSave(profile, closedSlot);
            door = FindDoor(partId);
            Assert.That(door.PassageClosed && door.intact.activeInHierarchy, Is.True);
            Assert.That(FindDoor(otherId).PassageClosed, Is.False);
            unit = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return Until(() => NavMesh.Raycast(outside, inside, out _, NavMesh.AllAreas), "The restored door carves the entrance.");
            PointerAt(door.transform.Find(control).position);
            Assert.That(door.PassageClosed, Is.False);
            yield return Until(() => unit.Navigation.TryPlan(inside, path), "The reopened door permits routing.");
            PointerAt(inside);
            Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(unit.Navigation.HasDestination, Is.True);
            yield return SaveGeneratorAndReturn(profile, "Passage walk");
            (command, _) = ContinueGeneratorSave(profile, "Passage walk");
            unit = command.SquadMembers.Single();
            Assert.That(unit.UnitId, Is.EqualTo(unitId));
            yield return Until(() => Vector3.Distance(unit.transform.position, inside) < .7f,
                "The same restored member walks inside without a second order.");
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var restored), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(restored.entities.environmentParts.Select(row => row.id), Is.EquivalentTo(new[] { partId, otherId }));
            Assert.That(restored.entities.environmentParts.All(row => !row.passageClosed), Is.True);

            static EnvironmentPart FindDoor(string id) =>
                Object.FindObjectsByType<EnvironmentPart>(FindObjectsSortMode.None).Single(part => part.partId == id);

            void PointerAt(Vector3 point)
            {
                var camera = Camera.main;
                camera.transform.SetPositionAndRotation(point + Vector3.up * 135, Quaternion.Euler(90, 0, 0));
                Canvas.ForceUpdateCanvases();
                command.GetComponent<RtsInputController>().IssueWorldMove(camera.WorldToScreenPoint(point));
            }

            static IEnumerator Until(Func<bool> condition, string description)
            {
                double deadline = Time.realtimeSinceStartupAsDouble + 6;
                while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.That(condition(), Is.True, description);
            }
        }

        [UnityTest]
        public IEnumerator SandboxNonGroundCreaturesMoveAndRestoreTheirWaypointWithoutStartingAMatch()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(command.ActiveEncounter, Is.Null);
            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;

            var ids = new[] { "infected-crow", "mutant-bat", "flying-experiment", "storm-wyvern", "abyss-worm" };
            var pad = Map01Probe.CampfirePad;
            Assert.That(MapRoute.TryGround(MapRoute.Flat(pad + Vector3.right * 45), out var destination), Is.True);
            foreach (var id in ids)
            {
                Assert.That(command.AimSandboxMonsterPreview(id), Is.True);
                command.ConfirmSandboxMonsterPreview(new Vector3(99999, 0, 99999));
                Assert.That(command.SandboxMonsterPreview, Is.Null);
                command.ConfirmSandboxMonsterPreview(new Vector3(0, float.NaN, 0));
                Assert.That(command.SandboxMonsterPreview, Is.Null);
                command.ConfirmSandboxMonsterPreview(pad);
                yield return null;
                var marker = command.SandboxMonsterPreview;
                Assert.That(marker, Is.Not.Null, command.SandboxMonsterPreviewNotice);
                Assert.That(command.SandboxMonsterPreviewId, Is.EqualTo(id));
                var design = Map01MonsterDesignCatalog.Find(id);
                float height = SandboxCreatureCheckpoint.HeightOffset(design);
                Assert.That(marker.transform.position, Is.EqualTo(pad + Vector3.up * height));
                Assert.That(height, Is.EqualTo(id == "abyss-worm" ? -2 : 2));
                Assert.That(marker.GetComponentInChildren<Collider>(), Is.Null);
                Assert.That(marker.GetComponentInChildren<Combatant>(), Is.Null);
                Assert.That(marker.GetComponentInChildren<NavMeshAgent>(), Is.Null);
                Assert.That(command.ActiveEncounter, Is.Null);

                Click("Open Sandbox Creature Catalog");
                Click("Move Sandbox Creature");
                yield return null;
                command.ConfirmSandboxMonsterPreview(new Vector3(99999, 0, 99999));
                Assert.That(command.SandboxCreature.moving, Is.False);
                command.ConfirmSandboxMonsterPreview(destination);
                var instanceId = command.SandboxCreature.id;
                Assert.That(instanceId, Is.Not.Empty);
                Assert.That(command.SandboxCreature.moving, Is.True);
                yield return new WaitForSeconds(.12f);
                var camera = Object.FindFirstObjectByType<RtsCameraController>();
                var preset = command.CaptureSandboxPreset(camera.CaptureMatchPose());
                Assert.That(Vector3.Distance(preset.creature.ground, pad), Is.GreaterThan(0));
                Assert.That(Vector3.Distance(preset.creature.ground, destination),
                    Is.LessThan(Vector3.Distance(pad, destination)));
                Assert.That(Vector3.Distance(preset.creature.destination, destination), Is.LessThan(.02f));
                var saved = JsonUtility.FromJson<SandboxPreset>(JsonUtility.ToJson(preset));
                Assert.That(command.ApplySandboxPreset(saved), Is.True);
                Assert.That(marker.activeSelf, Is.False);
                marker = command.SandboxMonsterPreview;
                Assert.That(command.SandboxCreature.id, Is.EqualTo(instanceId));
                Assert.That(command.SandboxCreature.definitionId, Is.EqualTo(id));
                Assert.That(marker.transform.position, Is.EqualTo(saved.creature.ground + Vector3.up * height));
                Assert.That(command.SandboxCreature.moving, Is.True);

                double deadline = Time.realtimeSinceStartupAsDouble + 4;
                while (command.SandboxCreature.moving && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.That(command.SandboxCreature.moving, Is.False);
                Assert.That(Vector3.Distance(marker.transform.position, saved.creature.destination + Vector3.up * height),
                    Is.LessThan(.001f));
                Assert.That(command.ActiveEncounter, Is.Null);
                command.ClearSandboxMonsterPreview();
                Assert.That(command.SandboxCreature.Present, Is.False);
                Assert.That(marker.activeSelf, Is.False);
            }
            Click("Exit Sandbox Session");
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.SandboxMember, Is.Null);
            Assert.That(!Directory.Exists(folder) || !Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Any(), Is.True);
        }

        [UnityTest]
        public IEnumerator WaveCompositionRequestsCreateOnlyPersistableSandboxEntities()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var map = command.MinimapLayout;
            var points = new List<SurvivalWaveRun.SpawnPoint>();
            for (int i = 0; i < map.wavePoints.Length; i++)
            {
                Assert.That(MapRoute.TryGround(map.wavePoints[i], out var ground), Is.True);
                points.Add(new SurvivalWaveRun.SpawnPoint(Map01Layout.WaveId(i), ground));
            }

            var plan = SurvivalWaveRun.CreateCompositionPreview(map.survivalWaves, 23, points.ToArray(), MonsterCatalog.Live);
            var requests = new List<SurvivalWaveRun.SpawnRequest>();
            for (int step = 0; step < 1000 && !plan.Complete; step++)
                plan.Advance(step == 0 ? map.survivalWaves.intervalSeconds * plan.WaveCount + map.survivalWaves.spreadSeconds : .01,
                    request => { requests.Add(request); return true; });
            Assert.That(plan.Complete, Is.True);
            Assert.That(requests.Count, Is.EqualTo(map.survivalWaves.waves.Sum(wave => wave.Total)));
            var groups = requests.Where(request => request.Monster.Habitat != MonsterHabitat.Ground)
                .ToLookup(request => request.Monster.Id);
            Assert.That(groups.Select(group => group.Key), Is.EquivalentTo(new[]
                { "infected-crow", "mutant-bat", "flying-experiment", "storm-wyvern", "abyss-worm" }));
            Assert.That(command.TryPlaceSandboxWaveCreature(groups.First().First()), Is.False);

            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;
            Assert.That(command.TryPlaceSandboxWaveCreature(requests.First(request =>
                request.Monster.Habitat == MonsterHabitat.Ground)), Is.False);
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            var instanceIds = new HashSet<string>();
            foreach (var group in groups)
            {
                var sample = group.First();
                var outside = new SurvivalWaveRun.SpawnRequest(sample.Wave, sample.Grade,
                    new SurvivalWaveRun.SpawnPoint(sample.Point.Id, new Vector3(map.Bounds.xMax + 1, 0, 0)), sample.Monster);
                Assert.That(command.TryPlaceSandboxWaveCreature(outside), Is.False);
                var otherPoint = points.First(point => point.Id != sample.Point.Id);
                var wrongAnchor = new SurvivalWaveRun.SpawnRequest(sample.Wave, sample.Grade,
                    new SurvivalWaveRun.SpawnPoint(sample.Point.Id, otherPoint.Position), sample.Monster);
                Assert.That(command.TryPlaceSandboxWaveCreature(wrongAnchor), Is.False);
                var request = sample;
                Assert.That(command.TryPlaceSandboxWaveCreature(request), Is.True, group.Key);
                Assert.That(request.Monster.CanSpawn, Is.False);
                Assert.That(command.TryPlaceSandboxWaveCreature(request), Is.False);

                var state = command.SandboxCreature;
                Assert.That(instanceIds.Add(state.id), Is.True);
                Assert.That((state.definitionId, state.ground), Is.EqualTo((request.Monster.Id, request.Point.Position)));
                var marker = command.SandboxMonsterPreview;
                Assert.That(marker.GetComponent<Combatant>(), Is.Null);
                Assert.That(marker.GetComponent<NavMeshAgent>(), Is.Null);

                var preset = JsonUtility.FromJson<SandboxPreset>(JsonUtility.ToJson(command.CaptureSandboxPreset(camera.CaptureMatchPose())));
                Assert.That(command.ApplySandboxPreset(preset), Is.True);
                Assert.That(marker.activeSelf, Is.False);
                Assert.That(command.SandboxCreature.id, Is.EqualTo(state.id));
                Assert.That(command.SandboxCreature.definitionId, Is.EqualTo(state.definitionId));
                Assert.That(command.SandboxCreature.ground, Is.EqualTo(state.ground));
                var design = Map01MonsterDesignCatalog.Find(state.definitionId);
                Assert.That(design.Habitat, Is.EqualTo(request.Monster.Habitat));
                Assert.That(command.SandboxMonsterPreview.transform.position,
                    Is.EqualTo(state.ground + Vector3.up * SandboxCreatureCheckpoint.HeightOffset(design)));
                Assert.That(command.ActiveEncounter, Is.Null);
                command.ClearSandboxMonsterPreview();
                Assert.That(command.SandboxCreature.Present, Is.False);
                Assert.That(command.TryPlaceSandboxWaveCreature(request), Is.False);
                yield return null;
            }

            Click("Exit Sandbox Session");
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(!Directory.Exists(folder) || !Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Any(),
                Is.True);
        }

        [UnityTest]
        public IEnumerator SandboxCreaturePreviewsUseTheCatalogAndLeaveStandardSavesUntouched()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);
            yield return SaveGeneratorAndReturn(profile, "Before creature preview");
            command = Object.FindFirstObjectByType<UnitCommand>();
            string account = profile.Encode();
            var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                .ToDictionary(path => path, File.ReadAllBytes);

            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;
            var avatar = command.SandboxMember;
            var slots = avatar.Inventory;
            var recovery = command.SandboxRecovery;
            var input = command.GetComponent<RtsInputController>();
            Assert.That(command.ActiveEncounter, Is.Null);
            Click("Open Sandbox Presets");
            GameObject.Find("Sandbox Preset Name").GetComponent<InputField>().text = "Creature isolation";
            Click("Save Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;

            Click("Open Sandbox Creature Catalog");
            int rows = 0;
            for (int grade = 1; grade <= 4; grade++)
            {
                if (grade > 1) Click("Sandbox Creature LV" + grade);
                var entries = Map01MonsterDesignCatalog.Definitions.Where(entry => entry.Grade == grade).ToArray();
                foreach (var entry in entries)
                    Assert.That(GameObject.Find("Select Sandbox Creature " + entry.Id), Is.Not.Null, entry.Id);
                rows += entries.Length;
                Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
                Assert.That(Map01Probe.DisplayMenuFits(new Vector2(1920, 1080)), Is.True);
                Assert.That(Map01Probe.DisplayMenuFits(new Vector2(2560, 1440)), Is.True);
            }
            Assert.That(rows, Is.EqualTo(32));
            const string entryId = "abyss-worm";
            Click("Select Sandbox Creature " + entryId);
            var menu = GameObject.Find("Save Menu Card");
            var labels = menu.GetComponentsInChildren<Text>().Select(label => label.text).ToArray();
            Assert.That(labels, Does.Contain(entryId));
            Assert.That(labels, Does.Contain(UiText.Get("SandboxMonsterHealth", 30000)));
            Assert.That(labels, Does.Contain(UiText.Get("SandboxMonsterMovement", "3")));
            Assert.That(labels.Any(label => label.Contains(UiText.Get("SandboxMonsterUnderground"))), Is.True);

            Click("Place Sandbox Creature Preview");
            Assert.That(command.SandboxMonsterPreviewAiming, Is.True);
            Assert.That(input.HandleEscape(), Is.False, "The menu button is still suppressing world input this frame.");
            yield return null;
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(command.SandboxMonsterPreviewAiming, Is.False);
            Click("Open Sandbox Creature Catalog");
            Click("Place Sandbox Creature Preview");
            yield return null;
            command.ConfirmSandboxMonsterPreview(new Vector3(99999, 0, 99999));
            Assert.That(command.SandboxMonsterPreview, Is.Null);
            Assert.That(command.SandboxMonsterPreviewAiming, Is.True);
            command.ConfirmSandboxMonsterPreview(new Vector3(0, float.NaN, 0));
            Assert.That(command.SandboxMonsterPreview, Is.Null);
            Assert.That(command.SandboxMonsterPreviewAiming, Is.True);

            Vector3 pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.TryCalibrationGround(avatar.Navigation, pad, out var grounded), Is.True);
            Assert.That(avatar.Navigation.Agent.Warp(grounded), Is.True);
            command.ConfirmSandboxMonsterPreview(pad);
            Assert.That(command.SandboxMonsterPreview, Is.Null, "A preview cannot overlap the avatar.");
            Assert.That(avatar.Navigation.Agent.Warp(grounded + Vector3.back * 4), Is.True);
            ClickMapPoint(pad);
            var model = command.SandboxMonsterPreview;
            Assert.That(model, Is.Not.Null, command.SandboxMonsterPreviewNotice);
            Assert.That(command.SandboxMonsterPreviewId, Is.EqualTo(entryId));
            Assert.That(Vector2.Distance(MapRoute.Flat(model.transform.position), MapRoute.Flat(pad)), Is.LessThan(.02f));
            Assert.That(command.SandboxPlacementFloors.CheckPlacement(command.SandboxCreature.ground, Time.timeAsDouble),
                Is.EqualTo(MapPlacementResult.Placed), "The creature retains the clicked terrain surface as its height reference.");
            yield return null;
            Assert.That(model.GetComponentsInChildren<Renderer>(), Has.Length.EqualTo(1));
            Assert.That(model.GetComponentInChildren<Collider>(), Is.Null);
            Assert.That(model.GetComponentInChildren<Combatant>(), Is.Null);
            Assert.That(model.GetComponentInChildren<NavMeshAgent>(), Is.Null);
            Assert.That(command.SandboxPlacementFloors.CheckPlacement(pad, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(avatar.Inventory, Is.SameAs(slots));
            Assert.That(command.SandboxRecovery, Is.EqualTo(recovery));
            var status = GameObject.Find("Sandbox Creature Status").GetComponent<Text>();
            Assert.That(status.text, Does.Contain(UiText.Get("Monster." + entryId)));
            Assert.That(command.GetComponentsInChildren<Transform>().Count(child => child.name == model.name), Is.EqualTo(1));
            Assert.That(command.AimSandboxMonsterPreview(entryId), Is.False, "The slot also blocks a duplicate at the same point.");

            Click("Open Sandbox Creature Catalog");
            Assert.That(GameObject.Find("Place Sandbox Creature Preview").GetComponent<Button>().interactable, Is.False);
            Click("Clear Sandbox Creature Preview");
            Assert.That(model.activeSelf, Is.False);
            Click("Place Sandbox Creature Preview");
            yield return null;
            ClickMapPoint(pad);
            Assert.That(command.SandboxMonsterPreview, Is.Not.Null);
            Click("Reset Sandbox Session");
            Assert.That(command.SandboxMonsterPreview, Is.Null);
            Assert.That(command.SandboxMonsterPreviewAiming, Is.False);
            yield return null;
            yield return PlaceFromCatalog();

            Click("Open Sandbox Presets");
            Click("Load Sandbox Preset");
            Assert.That(command.SandboxMonsterPreview, Is.Null);
            Assert.That(command.SandboxMonsterPreviewAiming, Is.False);
            Click("Close Sandbox Presets");
            yield return null;
            yield return PlaceFromCatalog();
            Click("Exit Sandbox Session");
            Assert.That(command.SandboxMonsterPreview, Is.Null);
            Assert.That(command.SandboxMember, Is.Null);
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(profile.Encode(), Is.EqualTo(account));
            Assert.That(Directory.GetFiles(folder, "*", SearchOption.AllDirectories), Is.EquivalentTo(files.Keys));
            foreach (var file in files) Assert.That(File.ReadAllBytes(file.Key), Is.EqualTo(file.Value));
            Click("Close Sandbox Mode");
            var (resumed, _) = ContinueGeneratorSave(profile, "Before creature preview");
            Assert.That(resumed.ActiveEncounter.IsProductionSurvival, Is.True);
            Assert.That(resumed.SandboxMonsterPreview, Is.Null);

            IEnumerator PlaceFromCatalog()
            {
                Click("Open Sandbox Creature Catalog");
                Click("Place Sandbox Creature Preview");
                yield return null;
                ClickMapPoint(pad);
                Assert.That(command.SandboxMonsterPreview, Is.Not.Null);
            }

            void ClickMapPoint(Vector3 point)
            {
                input.CameraController.FocusMapPoint(point);
                input.ConfirmSandboxMonsterPreview(input.CameraController.ViewCamera.WorldToScreenPoint(point));
            }
        }

        [UnityTest]
        public IEnumerator SandboxNamedPresetRestoresOnlyTheSupportedSessionSetup()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var camera = Object.FindFirstObjectByType<RtsCameraController>();
            Click("Open Sandbox Mode");
            Click("Enter Sandbox Session");
            yield return null;
            yield return null;

            var member = command.SandboxMember;
            var originalCamera = camera.CaptureMatchPose();
            var position = member.transform.position;
            Click("Set Sandbox Recovery Sample");
            Click("Place Sandbox stamina");
            Click("Pick Up Sandbox Supply");
            camera.FocusMapPoint(position + Vector3.right * 30);
            var expectedCamera = camera.CaptureMatchPose();
            Click("Open Sandbox Presets");
            GameObject.Find("Sandbox Preset Name").GetComponent<InputField>().text = "Recovery start";
            Click("Save Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;

            Click("Reset Sandbox Session");
            yield return null;
            Assert.That(member.Inventory.StorageEmpty, Is.True);
            Assert.That(camera.Focus, Is.EqualTo(originalCamera.focus));
            Click("Open Sandbox Presets");
            Click("Load Sandbox Preset");
            Click("Close Sandbox Presets");
            yield return null;
            Assert.That(Vector3.Distance(member.transform.position, position), Is.LessThan(.2f));
            Assert.That(camera.CaptureMatchPose(), Is.EqualTo(expectedCamera));
            Assert.That(command.SandboxRecovery, Is.EqualTo((1d, 0d, 0d, true)));
            Assert.That(member.Inventory.Count("stamina"), Is.EqualTo(1));
            Assert.That(command.SandboxPiles, Is.Empty);
            Assert.That(command.ActiveEncounter, Is.Null);

            camera.ResetCamera();
            Click("Reset Sandbox Session");
            yield return null;
            Assert.That(camera.CaptureMatchPose(), Is.EqualTo(expectedCamera));
            Assert.That(member.Inventory.Count("stamina"), Is.EqualTo(1));
            Click("Exit Sandbox Session");
            Assert.That(command.SandboxMember, Is.Null);
            Assert.That(command.ActiveEncounter, Is.Null);
        }

        [UnityTest]
        public IEnumerator FirstAidPresentationCompletesOnceAfterMovingAndContinuing()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(Map01Probe.DeployAutoMedicalProbe(3), Is.True);
            yield return null;
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);
            var medic = command.SquadMembers[0];
            var patient = command.SquadMembers[2];
            var patientActor = patient.GetComponent<Combatant>();
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var medicGround), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(medicGround), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1160), out var patientGround), Is.True);
            Assert.That(patient.Navigation.Agent.Warp(patientGround), Is.True);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(patientActor.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            var events = new List<SupportActionPresentation>();
            medic.SupportActionChanged += events.Add;

            StartFirstAid();
            string firstAid = UiText.Get(SkillCatalog.Find(ClassSkills.FirstAidId).LabelKey);
            string approaching = UiText.Get("SupportApproaching", firstAid);
            Assert.That(HudStatus(), Is.EqualTo(approaching));
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSquad();
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("SupportMemberStatus", 1, approaching)));
            selection.SelectSingle(patient, false);
            Assert.That(HudStatus(), Is.Not.EqualTo(approaching));
            selection.SelectSingle(medic, false);
            Assert.That(HudStatus(), Is.EqualTo(approaching));
            Assert.That(events.Select(value => value.Phase), Is.EqualTo(new[] { SupportActionPhase.Approaching }));
            string interruptedId = events.Single().ActionId;
            command.Issue(Order.Stop);
            Assert.That(events.Select(value => value.Phase),
                Is.EqualTo(new[] { SupportActionPhase.Approaching, SupportActionPhase.Interrupted }));
            Assert.That(events.Last().ActionId, Is.EqualTo(interruptedId));
            string interrupted = UiText.Get("SupportInterrupted", firstAid);
            Assert.That(HudStatus(), Is.EqualTo(interrupted));
            selection.SelectSingle(patient, false);
            selection.SelectSingle(medic, false);
            Assert.That(HudStatus(), Is.Not.EqualTo(interrupted));
            Assert.That(patientActor.HasInjury(Injury.Minor), Is.True);

            StartFirstAid();
            string resumedId = medic.CurrentSupportAction.Value.ActionId;
            Assert.That(resumedId, Is.Not.EqualTo(interruptedId));
            yield return SaveGeneratorAndReturn(profile, "Support approach");
            (command, _) = ContinueGeneratorSave(profile, "Support approach");
            medic = command.SquadMembers[0];
            patient = command.SquadMembers[2];
            patientActor = patient.GetComponent<Combatant>();
            Assert.That(medic.CurrentSupportAction.Value.ActionId, Is.EqualTo(resumedId));
            Assert.That(medic.CurrentSupportAction.Value.Phase, Is.EqualTo(SupportActionPhase.Approaching));
            yield return null;
            Assert.That(HudStatus(), Is.EqualTo(approaching));
            events.Clear();
            medic.SupportActionChanged += events.Add;
            double deadline = Time.realtimeSinceStartupAsDouble + 6;
            while (medic.CurrentSupportAction != null && Time.realtimeSinceStartupAsDouble < deadline) yield return null;

            Assert.That(medic.CurrentSupportAction, Is.Null);
            Assert.That(events.Select(value => value.Phase),
                Is.EqualTo(new[] { SupportActionPhase.Preparing, SupportActionPhase.Completed }));
            Assert.That(events.All(value => value.ActionId == resumedId && value.TargetUnitId == patient.UnitId), Is.True);
            Assert.That(patientActor.HasInjury(Injury.Minor), Is.False);
            string completed = UiText.Get("SupportCompleted", firstAid);
            Assert.That(HudStatus(), Is.EqualTo(completed));
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            var invalid = command.UseSkill(medic, ClassSkills.FirstAid, new SkillTarget(default, patientActor), false);
            Assert.That(invalid, Is.Not.EqualTo(SkillResult.Applied));
            Assert.That(events.Count, Is.EqualTo(2));
            yield return SaveGeneratorAndReturn(profile, "Support completed");
            (command, _) = ContinueGeneratorSave(profile, "Support completed");
            medic = command.SquadMembers[0];
            events.Clear();
            medic.SupportActionChanged += events.Add;
            yield return null;
            yield return null;
            Assert.That(events, Is.Empty);
            Assert.That(medic.CurrentSupportAction, Is.Null);
            Assert.That(HudStatus(), Is.Not.EqualTo(completed));

            void StartFirstAid()
            {
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.Q, append: false);
                Assert.That(input.AimingSkill, Is.True);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(default, patientActor)), Is.EqualTo(SkillResult.Moving));
            }
        }

        [UnityTest]
        public IEnumerator MedicGrowthPreviewsNextAidAndRevivalRanksAfterContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(Map01Probe.DeployAutoMedicalProbe(3), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;

            var medic = command.SquadMembers[0];
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            yield return null;
            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
            var progress = medic.Progression;
            AssertHeader(medic);
            AssertGrowthRow(GrowthSkill.Q, ClassSkills.FirstAid, 0, UiText.Get("GrowthMedicAidNext", 150));
            AssertGrowthRow(GrowthSkill.R, ClassSkills.Resurrection, 0,
                UiText.Get("GrowthMedicReviveNext", GrowthInvestment.RequiredLevel(GrowthSkill.R, 0), 25, 4));
            Assert.That(GameObject.Find("Invest R").GetComponent<Button>().interactable, Is.False);
            Assert.That(GameObject.Find("Invest R").GetComponentInChildren<Text>().text,
                Is.EqualTo(UiText.Get("GrowthSkillLevelGate", GrowthInvestment.RequiredLevel(GrowthSkill.R, 0))));
            long unspent = progress.SkillPoints;
            GameObject.Find("Invest R").GetComponent<Button>().onClick.Invoke();
            Assert.That(progress.SkillPoints, Is.EqualTo(unspent));
            Assert.That(progress.SkillRank(GrowthSkill.R), Is.Zero);

            Click("Invest Q");
            Assert.That(progress.SkillRank(GrowthSkill.Q), Is.EqualTo(1));
            Assert.That(progress.SkillPoints, Is.EqualTo(unspent - 1));
            AssertGrowthRow(GrowthSkill.Q, ClassSkills.FirstAid, 1, UiText.Get("GrowthMedicAidNext", 200));

            Assert.That(GameObject.Find("Invest Q").GetComponentInChildren<Text>().text,
                Is.EqualTo(UiText.Get("GrowthNoSkillPoints")));
            Assert.That(GameObject.Find("Invest Q").GetComponent<Button>().interactable, Is.False);

            var otherMedic = command.SquadMembers[1];
            command.GetComponent<UnitSelection>().SelectSingle(otherMedic, false);
            yield return null;
            AssertHeader(otherMedic);
            Assert.That(GameObject.Find("Invest Q").GetComponent<Button>().interactable, Is.True);
            AssertGrowthRow(GrowthSkill.Q, ClassSkills.FirstAid, 0, UiText.Get("GrowthMedicAidNext", 150));
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            yield return null;

            progress.AwardExperience(100000);
            yield return null;
            Assert.That(GameObject.Find("Invest R").GetComponent<Button>().interactable, Is.True);
            Click("Invest R");
            Assert.That(progress.SkillRank(GrowthSkill.R), Is.EqualTo(1));
            AssertGrowthRow(GrowthSkill.R, ClassSkills.Resurrection, 1,
                UiText.Get("GrowthMedicReviveNext", GrowthInvestment.RequiredLevel(GrowthSkill.R, 1), 40, 3));

            AssertHeader(medic);
            for (int rank = 1; rank < GrowthInvestment.Limit; rank++) Click("Invest Q");
            Assert.That(progress.SkillRank(GrowthSkill.Q), Is.EqualTo(GrowthInvestment.Limit));
            Assert.That(GameObject.Find("Invest Q").GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("GrowthMax")));
            Assert.That(GameObject.Find("Invest Q").GetComponent<Button>().interactable, Is.False);
            string medicId = medic.UnitId;
            string otherMedicId = otherMedic.UnitId;
            var points = progress.SkillPoints;
            yield return SaveGeneratorAndReturn(profile, "Medic support growth");
            (command, _) = ContinueGeneratorSave(profile, "Medic support growth");
            medic = command.SquadMembers.Single(unit => unit.UnitId == medicId);
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            yield return null;
            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
            Assert.That(medic.Progression.SkillPoints, Is.EqualTo(points));
            AssertHeader(medic);
            AssertGrowthRow(GrowthSkill.Q, ClassSkills.FirstAid, GrowthInvestment.Limit, UiText.Get("GrowthMax"));
            AssertGrowthRow(GrowthSkill.R, ClassSkills.Resurrection, 1,
                UiText.Get("GrowthMedicReviveNext", GrowthInvestment.RequiredLevel(GrowthSkill.R, 1), 40, 3));

            otherMedic = command.SquadMembers.Single(unit => unit.UnitId == otherMedicId);
            command.GetComponent<UnitSelection>().SelectSingle(otherMedic, false);
            yield return null;
            AssertHeader(otherMedic);
            Assert.That(otherMedic.Progression.SkillRank(GrowthSkill.Q), Is.Zero);
            Assert.That(GameObject.Find("Invest Q").GetComponent<Button>().interactable, Is.True);

            static void AssertHeader(SquadUnit unit)
            {
                var progress = unit.Progression;
                Assert.That(GameObject.Find("Growth Points").GetComponent<Text>().text,
                    Is.EqualTo(UiText.Get("GrowthPoints", unit.name, progress.Level, progress.AttributePoints, progress.SkillPoints)));
            }

            static void AssertGrowthRow(GrowthSkill key, SkillDefinition skill, int rank, string preview)
            {
                var actual = GameObject.Find("Growth " + key).GetComponent<Text>();
                string name = $"{key} {UiText.Get(skill.LabelKey)}";
                Assert.That(actual.text, Is.EqualTo(UiText.Get("GrowthTrack", name, rank, preview)));
                Assert.That(actual.preferredWidth, Is.LessThanOrEqualTo(actual.rectTransform.rect.width + .5f));
            }
        }

        [UnityTest]
        public IEnumerator MedicWReportsPausedRecoveryAndKeepsTheTimerAfterContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(Map01Probe.DeployAutoMedicalProbe(3), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;

            var medic = command.SquadMembers[0];
            var ally = command.SquadMembers[2];
            var recipient = ally.GetComponent<Combatant>();
            var caster = medic.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(medic, false);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1160), out var distant), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1199.25f), out var nearby), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(ally.Navigation.Agent.Warp(distant), Is.True);
            recipient.ReceiveDirectHealthDamage(60);
            Assert.That(recipient.TryApplyInjury(Injury.Infection, Time.timeAsDouble), Is.True);
            double energy = caster.Energy;

            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, recipient)), Is.EqualTo(SkillResult.Moving));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(recipient.HasInjury(Injury.Infection), Is.True);
            Assert.That(medic.SkillOrders.Pending, Is.Zero);
            Assert.That(caster.Energy, Is.EqualTo(energy));
            Assert.That(medic.SkillOrders.Read(ClassSkills.InfectionTreatment, Time.timeAsDouble).Seconds, Is.Zero);

            Assert.That(ally.Navigation.Agent.Warp(nearby), Is.True);
            Assert.That(recipient.TryApplyInjury(Injury.AdvancedInfection, Time.timeAsDouble), Is.True);
            double health = recipient.CurrentHealth;
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, recipient)), Is.EqualTo(SkillResult.Applied));
            Assert.That(recipient.IsInfected, Is.False);
            Assert.That(recipient.CurrentHealth, Is.EqualTo(health));
            Assert.That(caster.Energy, Is.EqualTo(energy - 60));
            Assert.That(medic.SkillOrders.Read(ClassSkills.InfectionTreatment, Time.timeAsDouble).Seconds,
                Is.EqualTo(25).Within(.001));
            Assert.That(caster.MedicRecoveryAt(Time.timeAsDouble).Rate, Is.Zero);
            selection.SelectSingle(ally, false);
            yield return new WaitForSecondsRealtime(.15f);
            var status = GameObject.Find("Skill Status").GetComponent<Text>();
            AssertRecoveryStatus(status, recipient, "SkillMedicRecoveryActive");

            Assert.That(recipient.TryApplyInjury(Injury.AdvancedInfection, Time.timeAsDouble), Is.True);
            health = recipient.CurrentHealth;
            recipient.Recover(1);
            Assert.That(recipient.CurrentHealth, Is.EqualTo(health));
            yield return new WaitForSecondsRealtime(.15f);
            AssertRecoveryStatus(status, recipient, "SkillMedicRecoveryPaused");

            string allyId = ally.UnitId;
            yield return SaveGeneratorAndReturn(profile, "Medic W recovery");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Medic W recovery");
            ally = command.SquadMembers.Single(unit => unit.UnitId == allyId);
            recipient = ally.GetComponent<Combatant>();
            Assert.That(recipient.HasInjury(Injury.AdvancedInfection), Is.True);
            double now = Time.timeAsDouble;
            var recovery = recipient.MedicRecoveryAt(now);
            var savedEffect = saved.squad.members.Single(member => member.unitId == allyId).effects.Single();
            Assert.That(recovery.Remaining, Is.EqualTo(savedEffect.remaining).Within(.1));
            medic = command.SquadMembers[0];
            Assert.That(medic.SkillOrders.Read(ClassSkills.InfectionTreatment, now).Seconds,
                Is.EqualTo(saved.squad.members[0].skills.Single(skill => skill.id == ClassSkills.InfectionTreatmentId).remaining).Within(.1));
            Assert.That(recipient.MedicRecoveryAt(now + recovery.Remaining + .01).Rate, Is.Zero);
            command.GetComponent<UnitSelection>().SelectSingle(ally, false);
            yield return new WaitForSecondsRealtime(.15f);
            status = GameObject.Find("Skill Status").GetComponent<Text>();
            AssertRecoveryStatus(status, recipient, "SkillMedicRecoveryPaused");
            Assert.That(recipient.TryCureInfection(), Is.True);
            yield return new WaitForSecondsRealtime(.15f);
            AssertRecoveryStatus(status, recipient, "SkillMedicRecoveryActive");

            static void AssertRecoveryStatus(Text label, Combatant actor, string key)
            {
                var recovery = actor.MedicRecoveryAt(Time.timeAsDouble);
                Assert.That(recovery.Rate, Is.EqualTo(2));
                var expected = UiText.Get(key, recovery.Rate, Math.Ceiling(recovery.Remaining));
                var previous = UiText.Get(key, recovery.Rate, Math.Ceiling(recovery.Remaining) + 1);
                Assert.That(label.text, Does.Contain(expected).Or.Contain(previous));
            }
        }

        [UnityTest]
        public IEnumerator MedicEShowsMovementBonusAndRemainingTimeOnTheRecipient()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(Map01Probe.DeployAutoMedicalProbe(3), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;

            var medic = command.SquadMembers[0];
            var secondMedic = command.SquadMembers[1];
            var ally = command.SquadMembers[2];
            var recipient = ally.GetComponent<Combatant>();
            var caster = medic.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            var selection = command.GetComponent<UnitSelection>();
            var definition = ClassSkills.Resolve(ClassSkills.Medic, GrowthSkill.E);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(secondMedic.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(definition.TryRank(medic.Progression, out var rank), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1199.25f), out var nearby), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050.75f, -1199.25f), out var otherSide), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(ally.Navigation.Agent.Warp(nearby), Is.True);
            Assert.That(secondMedic.Navigation.Agent.Warp(otherSide), Is.True);

            float baseSpeed = recipient.WalkSpeed;
            float casterSpeed = caster.WalkSpeed;
            double energy = caster.Energy;
            selection.SelectSingle(medic, false);
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, recipient)), Is.EqualTo(SkillResult.Applied));
            Assert.That(caster.Energy, Is.EqualTo(energy - 30));
            Assert.That(medic.SkillOrders.Read(definition, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.001));
            Assert.That(caster.WalkSpeed, Is.EqualTo(casterSpeed));
            Assert.That(recipient.WalkSpeed, Is.GreaterThan(baseSpeed));
            float boostedSpeed = recipient.WalkSpeed;
            Assert.That(ally.Navigation.Agent.speed, Is.EqualTo(boostedSpeed).Within(.001));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text, Does.Not.Contain($"+{rank.MovementBonus:0.##}"));

            selection.SelectSingle(secondMedic, false);
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, recipient)), Is.EqualTo(SkillResult.Applied));
            Assert.That(recipient.WalkSpeed, Is.EqualTo(boostedSpeed).Within(.001));
            Assert.That(recipient.StimulantMovementAt(Time.timeAsDouble).Remaining, Is.EqualTo(rank.Duration).Within(.001));

            selection.SelectSingle(ally, false);
            yield return new WaitForSecondsRealtime(.15f);
            AssertMovementStatus(recipient);
            string allyId = ally.UnitId;
            yield return SaveGeneratorAndReturn(profile, "Medic E movement");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Medic E movement");
            ally = command.SquadMembers.Single(unit => unit.UnitId == allyId);
            recipient = ally.GetComponent<Combatant>();
            var savedEffect = saved.squad.members.Single(member => member.unitId == allyId).effects.Single(effect => effect.id == "stimulant");
            Assert.That(recipient.StimulantMovementAt(Time.timeAsDouble).Remaining, Is.EqualTo(savedEffect.remaining).Within(.1));
            Assert.That(ally.Navigation.Agent.speed, Is.EqualTo(boostedSpeed).Within(.001));
            command.GetComponent<UnitSelection>().SelectSingle(ally, false);
            yield return new WaitForSecondsRealtime(.15f);
            AssertMovementStatus(recipient);

            double now = Time.timeAsDouble;
            recipient.AdvanceClassSkills(now + recipient.StimulantMovementAt(now).Remaining + .01, 0);
            Assert.That(recipient.WalkSpeed, Is.EqualTo(baseSpeed).Within(.001));
            Assert.That(ally.Navigation.Agent.speed, Is.EqualTo(baseSpeed).Within(.001));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text, Does.Not.Contain($"+{rank.MovementBonus:0.##}"));

            static void AssertMovementStatus(Combatant actor)
            {
                var effect = actor.StimulantMovementAt(Time.timeAsDouble);
                string current = UiText.Get("SkillStimulantMovementActive", effect.Bonus, Math.Ceiling(effect.Remaining));
                string previous = UiText.Get("SkillStimulantMovementActive", effect.Bonus, Math.Ceiling(effect.Remaining) + 1);
                Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text, Does.Contain(current).Or.Contain(previous));
            }
        }

        [UnityTest]
        public IEnumerator MedicMovementSupportCancelsOrContinuesThroughTheExistingInput([Values(false, true)] bool blockedEndpoint)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(Map01Probe.DeployAutoMedicalProbe(3), Is.True);
            yield return null;
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);
            var medic = command.SquadMembers[0];
            var ally = command.SquadMembers[2];
            var actor = medic.GetComponent<Combatant>();
            var recipient = ally.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1160), out var destination), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(ally.Navigation.Agent.Warp(destination), Is.True);
            var events = new List<SupportActionPresentation>();
            medic.SupportActionChanged += events.Add;
            var energy = actor.Energy;

            StartApproach();
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(events.Select(value => value.Phase),
                Is.EqualTo(new[] { SupportActionPhase.Approaching, SupportActionPhase.Interrupted }));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(recipient.StimulantActive, Is.False);
            Assert.That(medic.SkillOrders.Pending, Is.Zero);
            Assert.That(medic.Navigation.HasDestination, Is.False);

            StartApproach();
            string actionId = medic.CurrentSupportAction.Value.ActionId;
            Vector3 approach = medic.Navigation.Destination;
            Vector3 allyPoint = ally.transform.position;
            Assert.That(medic.Navigation.CanReachDirectlyFrom(approach, allyPoint), Is.True);
            yield return SaveGeneratorAndReturn(profile, "Medic support approach");
            GameObject wall = null;
            if (blockedEndpoint)
            {
                wall = new GameObject("Restored support endpoint obstruction") { layer = LayerMask.NameToLayer("Obstacle") };
                wall.transform.SetPositionAndRotation((allyPoint + approach) * .5f + Vector3.up,
                    Quaternion.LookRotation(allyPoint - approach));
                wall.AddComponent<BoxCollider>().size = new Vector3(.65f, 2, .1f);
                Physics.SyncTransforms();
            }

            MapMatchCheckpoint state;
            (command, state) = ContinueGeneratorSave(profile, "Medic support approach");
            var savedApproach = state.squad.members[0];
            Assert.That(savedApproach.destination, Is.EqualTo(approach));
            Assert.That(savedApproach.deferred.Single().stage, Is.EqualTo(1));
            medic = command.SquadMembers[0];
            ally = command.SquadMembers[2];
            recipient = ally.GetComponent<Combatant>();
            if (blockedEndpoint)
            {
                Assert.That(medic.Navigation.CanReachDirectlyFrom(approach, ally.transform.position), Is.False);
                Assert.That(medic.Navigation.HasDestination, Is.False, "A blocked saved endpoint must be replanned.");
                Assert.That(recipient.StimulantActive, Is.False);
                Assert.That(medic.GetComponent<Combatant>().Energy, Is.EqualTo(energy).Within(.5));
                double restartDeadline = Time.realtimeSinceStartupAsDouble + 3;
                while (!medic.CurrentSupportAction.HasValue && Time.realtimeSinceStartupAsDouble < restartDeadline)
                    yield return null;
                Assert.That(medic.Navigation.Destination, Is.Not.EqualTo(approach));
            }

            Assert.That(medic.CurrentSupportAction.Value.ActionId, Is.EqualTo(actionId));
            Assert.That(medic.CurrentSupportAction.Value.Phase, Is.EqualTo(SupportActionPhase.Approaching));
            events.Clear();
            medic.SupportActionChanged += events.Add;
            double deadline = Time.realtimeSinceStartupAsDouble + 6;
            while (medic.CurrentSupportAction != null && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(medic.CurrentSupportAction, Is.Null);
            Assert.That(events.Select(value => value.Phase),
                Is.EqualTo(new[] { SupportActionPhase.Preparing, SupportActionPhase.Completed }));
            Assert.That(events.All(value => value.ActionId == actionId && value.TargetUnitId == ally.UnitId), Is.True);
            Assert.That(recipient.StimulantActive, Is.True);
            if (wall != null) Object.DestroyImmediate(wall);

            var secondMedic = command.SquadMembers[1];
            Assert.That(secondMedic.Progression.InvestSkill(GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(secondMedic, false);
            input = command.GetComponent<RtsInputController>();
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.AimingSupport, Is.True);
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
            Assert.That(secondMedic.GetComponent<Combatant>().StimulantActive, Is.True);

            void StartApproach()
            {
                input.PressSkill(GrowthSkill.E, append: false);
                Assert.That(input.AimingSupport, Is.True);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(default, recipient)), Is.EqualTo(SkillResult.Moving));
            }
        }

        [UnityTest]
        public IEnumerator RadioRPreviewsApprovedSequenceWithoutSpendingAndRestoresInvestment()
        {
            const string team = "Radio R effect preview";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Add Radio Operator (4 max)");
            Click("Leader 1");
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
            Assert.That(input.DetailsPreviewSkill, Is.Null);

            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            for (int rank = 0; rank < 4; rank++) Click("Invest R");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(4));
            yield return new WaitForSecondsRealtime(.15f);

            var skill = command.ActiveDefinition(GrowthSkill.R);
            double energy = actor.Energy;
            Click("Skill R");
            Assert.That(input.DetailsPreviewSkill, Is.SameAs(skill));
            yield return new WaitForSecondsRealtime(.15f);
            var tooltip = GameObject.Find("Training Tooltip").GetComponent<Text>();
            Assert.That(tooltip.text, Is.EqualTo(UiText.Get("SkillRadioAreaSequenceTooltip", UiText.Get(skill.LabelKey),
                50, 4000, 4, 90, 120)));
            Assert.That(tooltip.preferredHeight, Is.LessThanOrEqualTo(tooltip.rectTransform.rect.height));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Cancelled));
            Assert.That(input.DetailsPreviewSkill, Is.Null);

            Click("Skill R");
            Assert.That(input.DetailsPreviewSkill, Is.SameAs(skill));
            input.ConfirmAimedSkill(Vector2.zero);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Cancelled));
            Assert.That(input.DetailsPreviewSkill, Is.Null);

            Click("Skill R");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(actor.transform.position)), Is.EqualTo(SkillResult.Unsupported));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            unit = command.SquadMembers.Single();
            var member = saved.squad.members.Single();
            Assert.That(member.skills.Any(record => record.id == skill.Id), Is.False);
            Assert.That(member.deferred, Is.Empty);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(4));
            Assert.That(unit.GetComponent<Combatant>().Energy, Is.EqualTo(energy));
            Assert.That(command.GetComponent<RtsInputController>().DetailsPreviewSkill, Is.Null);
        }

        [UnityTest]
        public IEnumerator RadioSurveyShowsOrdinarySuppliesAndRestoresItsRemainingTime()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Supply survey QA";
            Click("Add Radio Operator (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var radio = command.SquadMembers.Single();
            var actor = radio.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(radio, false);
            Assert.That(command.ActiveDefinition(GrowthSkill.E), Is.SameAs(ClassSkills.RadioSurvey));
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));

            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest E");
            Assert.That(radio.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(1));
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            yield return null;

            var pile = encounter.SupplyCrates.First(crate => crate.Source == SupplySource.Fixed &&
                crate.MatchesAutomaticPickup(AutomaticPickupOptions.ValidMask) &&
                encounter.SupplyVisibility(crate) == SupplyMarkerVisibility.Hidden);
            var unrelated = new SupplyCrate(pile.Position, new[] { new ItemInstance(InventoryCatalog.Light) }, 3.5f);
            double energy = actor.Energy;
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(encounter.ActiveRadioSurveys(Time.timeAsDouble), Is.Empty);

            input.PressSkill(GrowthSkill.E, append: false);
            var bounds = command.MinimapLayout.Bounds;
            Assert.That(input.SubmitAimedSkill(new SkillTarget(new Vector3(bounds.xMax + 1, 0, pile.Position.z))),
                Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(energy));

            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(pile.Position)), Is.EqualTo(SkillResult.Applied));
            var area = encounter.ActiveRadioSurveys(Time.timeAsDouble).Single();
            Assert.That(area.Radius, Is.EqualTo(500));
            Assert.That(area.ExpiresAt - Time.timeAsDouble, Is.EqualTo(30).Within(.01));
            Assert.That(actor.Energy, Is.EqualTo(energy - 40).Within(.001));
            Assert.That(encounter.SupplyVisibility(pile), Is.EqualTo(SupplyMarkerVisibility.Radar));
            Assert.That(encounter.SupplyVisibility(unrelated), Is.EqualTo(SupplyMarkerVisibility.Hidden));
            Assert.That(area.Covers(pile.Position + Vector3.right * 500, Time.timeAsDouble), Is.True);
            Assert.That(area.Covers(pile.Position + Vector3.right * 501, Time.timeAsDouble), Is.False);

            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(pile.Position)), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(encounter.ActiveRadioSurveys(Time.timeAsDouble).Single().Id, Is.EqualTo(area.Id));
            Assert.That(actor.Energy, Is.EqualTo(energy - 40).Within(.001));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text,
                Does.Contain(UiText.Get("SkillRadioSurveyRemaining",
                    System.Math.Ceiling(encounter.RadioSurveyRemaining(radio, Time.timeAsDouble)))));
            Assert.That(GameObject.Find("Minimap supply survey").GetComponent<Graphic>().raycastTarget, Is.False);

            const string name = "Radio supply survey";
            var pileId = pile.EntityId;
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            radio = command.SquadMembers.Single();
            var restored = encounter.ActiveRadioSurveys(Time.timeAsDouble).Single();
            Assert.That(restored.Id, Is.EqualTo(area.Id));
            Assert.That(restored.Center, Is.EqualTo(area.Center));
            Assert.That(restored.Owner, Is.EqualTo(radio.UnitId));
            Assert.That(restored.ExpiresAt - Time.timeAsDouble, Is.EqualTo(saved.entities.radioSurveys.Single().remaining).Within(.1));
            Assert.That(radio.SkillOrders.Read(ClassSkills.RadioSurvey, Time.timeAsDouble).Seconds, Is.InRange(55, 60));
            pile = encounter.SupplyCrates.Single(crate => crate.EntityId == pileId);
            Assert.That(encounter.SupplyVisibility(pile), Is.EqualTo(SupplyMarkerVisibility.Radar));
            Assert.That(encounter.ActiveRadioSurveys(restored.ExpiresAt), Is.Empty);
            Assert.That(encounter.SupplyVisibility(pile), Is.EqualTo(SupplyMarkerVisibility.Hidden));
        }

        [UnityTest]
        public IEnumerator RadioNetworkPlacementRestoresItsFootprintAndExpiresOnce([Values(false, true)] bool legacyHealth)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Radio support QA";
            Click("Add Radio Operator (4 max)");
            Click("Add Radio Operator (4 max)");
            Click("Add Medic (2 max)");
            Click("Leader 3");
            Click("Start combat");
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var unit = command.SquadMembers[0];
            var actor = unit.GetComponent<Combatant>();
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            var point = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
            Assert.That(encounter.CanPlaceInstallation(actor, point), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var input = command.GetComponent<RtsInputController>();
            double energy = actor.Energy;
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(encounter.RadioNetworkAt(point, Time.timeAsDouble).Reduction, Is.Zero);
            Assert.That(actor.Energy, Is.EqualTo(energy));

            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(point + Vector3.right * 5)), Is.Not.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Preparing));
            Assert.That(encounter.RadioNetworkAt(point, Time.timeAsDouble).Reduction, Is.Zero);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(unit.SkillOrders.Pending, Is.Zero);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(unit.SkillOrders.Read(ClassSkills.RadioNetwork, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(encounter.PlacementFloors.CheckPlacement(point, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));

            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(point)), Is.EqualTo(SkillResult.Preparing));
            Assert.That(encounter.CaptureCheckpoint(out var beforeSetup), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(beforeSetup.entities.radioNetworks, Is.Empty);
            Assert.That(beforeSetup.squad.members[0].deferred.Single().remaining, Is.EqualTo(1.5).Within(.02));
            yield return SaveGeneratorAndReturn(profile, "Radio tower setup");
            (command, _) = ContinueGeneratorSave(profile, "Radio tower setup");
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            unit = command.SquadMembers[0];
            actor = unit.GetComponent<Combatant>();
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Preparing));
            Assert.That(encounter.RadioNetworkAt(point, Time.timeAsDouble).Reduction, Is.Zero);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            double deadline = Time.realtimeSinceStartupAsDouble + 4;
            while (unit.SkillOrders.Result == SkillResult.Preparing && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            double now = Time.timeAsDouble;
            Assert.That(actor.Energy, Is.EqualTo(energy - 30).Within(.25));
            Assert.That(unit.SkillOrders.Read(ClassSkills.RadioNetwork, now).Seconds, Is.EqualTo(60).Within(.01));
            Assert.That(encounter.PlacementFloors.CheckPlacement(point, now), Is.EqualTo(MapPlacementResult.Occupied));
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            var placed = saved.entities.radioNetworks.Single();
            Assert.That(placed.health, Is.EqualTo(250));
            Assert.That(placed.maximumHealth, Is.EqualTo(250));
            var freePoint = point + Vector3.back * 5;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, freePoint, Vector3.back), Is.True);
            Assert.That(encounter.CanPlaceInstallation(actor, freePoint), Is.True);
            Assert.That(actor.CanPlaceRadioNetwork(freePoint), Is.False);
            Assert.That(encounter.PlaceRadioNetwork(actor, freePoint, 1, now), Is.False);
            Assert.That(encounter.PlacementFloors.CheckPlacement(freePoint, now), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(actor.Energy, Is.EqualTo(energy - 30).Within(.25));

            yield return SaveGeneratorAndReturn(profile, "Radio network marker");
            var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
            Assert.That(store.List(out var slots), Is.EqualTo(CheckpointStatus.Ok));
            var slot = slots.Single(row => row.Name == "Radio network marker");
            Assert.That(store.Read(slot.Id, out var synthetic), Is.EqualTo(CheckpointStatus.Ok));
            synthetic.entities.radioNetworks.Single().health = legacyHealth ? 0 : 175;
            if (legacyHealth) synthetic.entities.radioNetworks.Single().maximumHealth = 0;
            Assert.That(store.Write(slot.Id, synthetic), Is.EqualTo(CheckpointStatus.Ok));

            (command, _) = ContinueGeneratorSave(profile, "Radio network marker");
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            now = Time.timeAsDouble;
            Assert.That(encounter.CaptureCheckpoint(out var continued), Is.EqualTo(CheckpointStatus.Ok));
            var restored = continued.entities.radioNetworks.Single();
            Assert.That(restored.id, Is.EqualTo(placed.id));
            Assert.That(restored.health, Is.EqualTo(legacyHealth ? 250 : 175));
            Assert.That(restored.maximumHealth, Is.EqualTo(250));
            Assert.That(restored.position, Is.EqualTo(point));
            Assert.That(restored.remaining, Is.EqualTo(placed.remaining).Within(.25));
            Assert.That(encounter.RadioNetworkAt(point, now).Reduction, Is.EqualTo(.1f));
            Assert.That(encounter.RadioNetworkAt(point + Vector3.right * 61, now).Reduction, Is.Zero);
            Assert.That(encounter.PlacementFloors.CheckPlacement(point, now), Is.EqualTo(MapPlacementResult.Occupied));
            var selection = command.GetComponent<UnitSelection>();
            input = command.GetComponent<RtsInputController>();
            var medic = command.SquadMembers[2];
            var recipient = medic.GetComponent<Combatant>();
            var otherRadio = command.SquadMembers[1];
            medic.Progression.AwardExperience(250);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(MapRoute.TryGround(MapRoute.Flat(point) + Vector2.left * 70, out var outside), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(outside), Is.True);
            selection.SelectSingle(medic, false);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text, Does.Not.Contain("10%"));
            recipient.ReceiveDirectHealthDamage(120);
            Assert.That(command.UseSkill(medic, SkillCatalog.SelfAid, default, false), Is.EqualTo(SkillResult.Applied));
            double selfAidEnds = Time.timeAsDouble + medic.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds;
            Assert.That(selfAidEnds - Time.timeAsDouble, Is.EqualTo(30).Within(.01));

            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(medic, point, Vector3.forward), Is.True);
            yield return new WaitForSecondsRealtime(.15f);
            AssertNetworkLabel(recipient);
            var secondPoint = point + Vector3.right * 6;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(otherRadio, secondPoint, Vector3.back), Is.True);
            Assert.That(otherRadio.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            selection.SelectSingle(otherRadio, false);
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(secondPoint)), Is.EqualTo(SkillResult.Preparing));
            deadline = Time.realtimeSinceStartupAsDouble + 4;
            while (otherRadio.SkillOrders.Result == SkillResult.Preparing && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(otherRadio.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            now = Time.timeAsDouble;
            Assert.That(encounter.CaptureCheckpoint(out var overlap), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(overlap.entities.radioNetworks.Select(network => network.id).Distinct().Count(), Is.EqualTo(2));
            Assert.That(recipient.RadioNetworkEffectAt(now).Reduction, Is.EqualTo(.1f));
            Assert.That(now + medic.SkillOrders.Read(SkillCatalog.SelfAid, now).Seconds, Is.EqualTo(selfAidEnds).Within(.01));
            selection.SelectSingle(medic, false);
            Assert.That(command.UseSkill(medic, ClassSkills.FirstAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(medic.SkillOrders.Read(ClassSkills.FirstAid, now).Seconds, Is.EqualTo(18).Within(.01));
            yield return new WaitForSecondsRealtime(.15f);
            AssertNetworkLabel(recipient);

            double firstEnds = now + overlap.entities.radioNetworks.Single(network => network.id == placed.id).remaining;
            double secondEnds = now + overlap.entities.radioNetworks.Single(network => network.id != placed.id).remaining;
            encounter.AdvanceInstallations((firstEnds + secondEnds) / 2, .01f);
            Assert.That(encounter.PlacementFloors.CheckPlacement(point, now), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(encounter.PlacementFloors.CheckPlacement(secondPoint, now), Is.EqualTo(MapPlacementResult.Occupied));
            Assert.That(recipient.RadioNetworkEffectAt(now).Reduction, Is.EqualTo(.1f));
            encounter.AdvanceInstallations(secondEnds + .01, .01f);
            Assert.That(encounter.RadioNetworkAt(point, now).Reduction, Is.Zero);
            Assert.That(encounter.PlacementFloors.CheckPlacement(secondPoint, now), Is.EqualTo(MapPlacementResult.Placed));
            Assert.That(encounter.CaptureCheckpoint(out var expired), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(expired.entities.radioNetworks, Is.Empty);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text, Does.Not.Contain("10%"));

            static void AssertNetworkLabel(Combatant target)
            {
                var active = target.RadioNetworkEffectAt(Time.timeAsDouble);
                Assert.That(active.Reduction, Is.EqualTo(.1f));
                string current = UiText.Get("SkillNetworkRemaining", active.Reduction * 100, Math.Ceiling(active.Remaining));
                string previous = UiText.Get("SkillNetworkRemaining", active.Reduction * 100, Math.Ceiling(active.Remaining) + 1);
                Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text, Does.Contain(current).Or.Contain(previous));
            }
        }

        [UnityTest]
        public IEnumerator PreparedSupportResumesWithRemainingTimeWithoutRepeatingStart() => VerifyPreparedSupport(legacy: false);

        [UnityTest]
        public IEnumerator LegacyPreparedSupportWithoutPresentationIdOrLootLedgerContinuesOnce() => VerifyPreparedSupport(legacy: true);

        private IEnumerator VerifyPreparedSupport(bool legacy)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(Map01Probe.DeployAutoMedicalProbe(3), Is.True);
            yield return null;
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);
            var medic = command.SquadMembers[0];
            var patient = command.SquadMembers[2];
            var patientActor = patient.GetComponent<Combatant>();
            medic.Progression.AwardExperience(1000);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var medicGround), Is.True);
            Assert.That(medic.Navigation.Agent.Warp(medicGround), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1199.25f), out var patientGround), Is.True);
            Assert.That(patient.Navigation.Agent.Warp(patientGround), Is.True);
            patientActor.ReceiveDirectHealthDamage(patientActor.Maximum, allowLastStand: false, origin: MatchDamageOrigin.Status);
            Assert.That(patientActor.CanRevive, Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            var events = new List<SupportActionPresentation>();
            medic.SupportActionChanged += events.Add;
            var input = command.GetComponent<RtsInputController>();
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, patientActor)),
                Is.EqualTo(SkillResult.Preparing));
            var initial = events.Single();
            Assert.That(initial.Phase, Is.EqualTo(SupportActionPhase.Preparing));
            Assert.That(initial.PreparationSeconds, Is.EqualTo(4));
            Assert.That(initial.RemainingSeconds, Is.EqualTo(4));
            var language = UiText.IsKorean ? UiText.KoreanCode : UiText.EnglishCode;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                Assert.That(HudStatus(), Is.EqualTo("Revive · 4.0s left"));
                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                Assert.That(HudStatus(), Is.EqualTo("소생 · 4.0초 남음"));
            }
            finally { UiText.SetLanguage(language, persist: false); }
            yield return SaveGeneratorAndReturn(profile, "Prepared support");
            if (legacy)
            {
                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
                Assert.That(store.List(out var slots), Is.EqualTo(CheckpointStatus.Ok));
                var slot = slots.Single();
                Assert.That(store.Read(slot.Id, out var saved), Is.EqualTo(CheckpointStatus.Ok));
                saved.squad.members[0].deferred.Single().supportActionId = null;
                saved.entities.farm.lootLedger = null;
                Assert.That(store.Write(slot.Id, saved), Is.EqualTo(CheckpointStatus.Ok));
            }

            (command, _) = ContinueGeneratorSave(profile, "Prepared support");
            medic = command.SquadMembers[0];
            patientActor = command.SquadMembers[2].GetComponent<Combatant>();
            var resumed = medic.CurrentSupportAction.Value;
            if (legacy)
            {
                Assert.That(Guid.TryParseExact(resumed.ActionId, "N", out var generated) && generated != Guid.Empty, Is.True);
                var encounter = command.ActiveEncounter;
                var farm = encounter.Farming;
                int oldCycles = farm.Cycles;
                var groundIds = encounter.SupplyCrates.Select(crate => crate.EntityId).ToArray();
                Assert.That(farm.LootLedgerSnapshot().fixedKnown, Is.False);
                Assert.That(farm.ReadScheduledLootTotals(), Is.EqualTo((0L, 0L, 0L, oldCycles)));
                encounter.AdvanceFarm(farm.LastLootRoundSeconds);
                Assert.That(encounter.SupplyCrates.Select(crate => crate.EntityId), Is.EqualTo(groundIds));
                Assert.That(farm.ReadScheduledLootTotals(), Is.EqualTo((0L, 0L, 0L, oldCycles)));
            }
            else Assert.That(resumed.ActionId, Is.EqualTo(initial.ActionId));
            Assert.That(resumed.Phase, Is.EqualTo(SupportActionPhase.Preparing));
            Assert.That(resumed.RemainingSeconds, Is.GreaterThan(0).And.LessThanOrEqualTo(4));
            var revive = UiText.Get(SkillCatalog.Find(ClassSkills.ResurrectionId).LabelKey);
            Assert.That(HudStatus(), Does.StartWith(revive));
            string preparing = HudStatus();
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(HudStatus(), Does.StartWith(revive).And.Not.EqualTo(preparing));
            events.Clear();
            medic.SupportActionChanged += events.Add;
            resumed = medic.CurrentSupportAction.Value;
            double now = Time.timeAsDouble;
            medic.SkillOrders.Advance(now + resumed.RemainingSeconds - .02);
            Assert.That(events, Is.Empty);
            Assert.That(patientActor.IsSquadCorpse, Is.True);
            medic.SkillOrders.Advance(now + resumed.RemainingSeconds + .02);
            medic.SkillOrders.Advance(now + resumed.RemainingSeconds + .03);
            Assert.That(events.Single().Phase, Is.EqualTo(SupportActionPhase.Completed));
            Assert.That(events.Single().ActionId, Is.EqualTo(resumed.ActionId));
            Assert.That(patientActor.Alive, Is.True);
            Assert.That(medic.CurrentSupportAction, Is.Null);
            string completed = UiText.Get("SupportCompleted", revive);
            Assert.That(HudStatus(), Is.EqualTo(completed));
            yield return new WaitForSecondsRealtime((float)MissionSubtitles.CaptionSeconds + .1f);
            Assert.That(HudStatus(), Is.Not.EqualTo(completed));
        }

        [UnityTest]
        public IEnumerator SelfAidHudReportsUseLimitsAndRestoresCooldownAfterTraining()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;
            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return new WaitForSecondsRealtime(.12f);
            Click("Toggle Skills");
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(Caption(), Does.Contain(UiText.Get("SkillLocked")));

            // An unlearned skill cannot become a deferred cast when training is purchased later.
            var input = command.GetComponent<RtsInputController>();
            var origin = new Vector3(-1050, 0, -1200);
            Assert.That(member.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(command.MoveSelected(origin + Vector3.forward * 40).Status, Is.EqualTo(MoveCommandStatus.Success));
            var movingTo = member.Navigation.Destination;
            input.PressSkill(GrowthSkill.Q, append: true);
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Locked));
            Assert.That(member.SkillOrders.Pending, Is.Zero);
            input.PressSkill(GrowthSkill.Q, append: false);
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Locked));
            Assert.That(actor.Current, Is.EqualTo(Order.Move));
            Assert.That(member.Navigation.HasDestination, Is.True);
            Assert.That(member.Navigation.Destination, Is.EqualTo(movingTo));
            command.Issue(Order.Stop);

            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
            long points = member.Progression.SkillPoints;
            Click("Invest Training");
            Assert.That(member.Progression.SkillPoints, Is.EqualTo(points - 1));
            Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
            Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);

            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(Caption(), Does.Contain(UiText.Get("SelfAidNotNeeded")));
            double energy = actor.Energy;
            Click("Skill Q");
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(actor.Energy, Is.EqualTo(energy));

            actor.ReceiveDirectHealthDamage(10);
            Assert.That(actor.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
            Assert.That(actor.TryApplyInjury(Injury.Bleeding, Time.timeAsDouble), Is.True);
            Assert.That(actor.TrySpendEnergy(actor.Energy), Is.True);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(Caption(), Does.Contain(UiText.Get("SkillEnergy")));
            Click("Skill Q");
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Energy));

            actor.ReceiveInstallationEnergy(actor.MaximumEnergy);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(Caption(), Does.Contain(UiText.Get("SkillNone")));
            var tooltip = GameObject.Find("Skill Q").GetComponent<UnityEngine.EventSystems.EventTrigger>();
            tooltip.OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(
                UiText.Get("SelfAidTooltip", UiText.Get("SkillSelfAid"), 25, 20, 30)));
            tooltip.OnPointerExit(null);

            energy = actor.Energy;
            Click("Skill Q");
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum));
            Assert.That(actor.HasInjury(Injury.Minor) || actor.HasInjury(Injury.Bleeding), Is.False);
            Assert.That(actor.Energy, Is.EqualTo(energy - 20));
            Assert.That(member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.01));
            Click("Skill Q");
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Cooldown));
            Assert.That(actor.Energy, Is.EqualTo(energy - 20));
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(Caption(), Does.Contain(UiText.Get("SelfAidCooldown", 30)));

            yield return SaveGeneratorAndReturn(profile, "Self aid cooldown");
            var (resumed, saved) = ContinueGeneratorSave(profile, "Self aid cooldown");
            yield return null;
            member = resumed.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            Assert.That(actor.CurrentHealth, Is.EqualTo(saved.squad.members.Single().health));
            Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(1));
            var recharge = member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble);
            Assert.That(recharge.Status, Is.EqualTo(SkillResult.Cooldown));
            Assert.That(recharge.Seconds, Is.InRange(25, 30));
            resumed.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return new WaitForSecondsRealtime(.12f);
            if (!resumed.AuxiliarySkills) Click("Toggle Skills");
            yield return new WaitForSecondsRealtime(.12f);
            recharge = member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble);
            Assert.That(Caption(), Does.Contain(UiText.Get("SelfAidCooldown", System.Math.Ceiling(recharge.Seconds))));

            Assert.That(actor.TryApplyInjury(Injury.Critical, Time.timeAsDouble), Is.True);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(Caption(), Does.Contain(UiText.Get("SkillBlocked")));

            static string Caption() => GameObject.Find("Skill Q").GetComponentInChildren<Text>().text;
        }

        [UnityTest]
        public IEnumerator ManualFirstAidReservationTakesPriorityOverAutomaticSelfAidAfterContinue()
        {
            float previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 120;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                Assert.That(Map01Probe.DeployAutoMedicalProbe(3), Is.True);
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                var medic = command.SquadMembers[0];
                var patient = command.SquadMembers[2];
                var patientActor = patient.GetComponent<Combatant>();
                var medicActor = medic.GetComponent<Combatant>();
                var origin = medic.transform.position;
                Assert.That(patient.Navigation.Agent.Warp(origin + Vector3.forward * .8f), Is.True);
                Assert.That(medic.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(patient.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                var selfAid = SkillCatalog.Resolve(patientActor.ClassRole, GrowthSkill.Q, true);
                double now = Time.timeAsDouble;
                Assert.That(selfAid, Is.SameAs(SkillCatalog.SelfAid));
                Assert.That(patient.SkillOrders.Read(selfAid, now).Status, Is.EqualTo(SkillResult.None));
                Assert.That(patientActor.TryApplyInjury(Injury.Minor, now), Is.True);
                Assert.That(patientActor.TryApplyInjury(Injury.Infection, now), Is.True);

                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(medic, false);
                Assert.That(command.MoveSelected(origin + Vector3.right * 28).Status, Is.EqualTo(MoveCommandStatus.Success));
                Assert.That(command.UseSkill(medic, ClassSkills.FirstAid, new SkillTarget(default, patientActor), true),
                    Is.EqualTo(SkillResult.Queued));
                selection.SelectSingle(patient, false);
                Click("Unit Details Button");
                Click("Auto self aid");
                Assert.That(patient.AutoMedicalSkills, Is.EqualTo(AutoMedicalSkill.SelfAid));

                double patientMp = patientActor.Energy, medicMp = medicActor.Energy;
                encounter.AdvanceAutoMedicine(now + 1);
                Assert.That(patientActor.HasInjury(Injury.Minor), Is.True);
                Assert.That(patientActor.Energy, Is.EqualTo(patientMp));
                Assert.That(medicActor.Energy, Is.EqualTo(medicMp));
                Assert.That(medic.SkillOrders.Pending, Is.EqualTo(1));
                Assert.That(medic.Navigation.HasDestination, Is.True);

                yield return SaveGeneratorAndReturn(profile, "Manual recovery reservation");
                (command, _) = ContinueGeneratorSave(profile, "Manual recovery reservation");
                yield return null;
                encounter = command.ActiveEncounter;
                medic = command.SquadMembers[0];
                patient = command.SquadMembers[2];
                patientActor = patient.GetComponent<Combatant>();
                Assert.That(patient.AutoMedicalSkills, Is.EqualTo(AutoMedicalSkill.SelfAid));
                var restored = medic.SkillOrders.CaptureDeferred(Time.timeAsDouble).Single();
                Assert.That(restored.targetUnit, Is.EqualTo(patient.UnitId));
                Assert.That(command.SkippedCheckpointOrders, Is.Empty);
                patientMp = patientActor.Energy;
                encounter.AdvanceAutoMedicine(Time.timeAsDouble + 2);
                Assert.That(patientActor.HasInjury(Injury.Minor), Is.True);
                Assert.That(patientActor.Energy, Is.EqualTo(patientMp));

                command.GetComponent<UnitSelection>().SelectSingle(medic, false);
                command.Issue(Order.Stop);
                Assert.That(medic.SkillOrders.Pending, Is.Zero);
                encounter.AdvanceAutoMedicine(Time.timeAsDouble + 3);
                Assert.That(patientActor.HasInjury(Injury.Minor), Is.False);
                Assert.That(patientActor.IsInfected, Is.True);
                Assert.That(patientActor.Energy, Is.LessThan(patientMp));
                Debug.Log("TFCORE40D: automatic self aid preserved the manual medic reservation through Continue and resumed after Stop.");
            }
            finally { Time.captureDeltaTime = previousDelta; }
        }

        [UnityTest]
        public IEnumerator FullLoosePickupPreservesMovementAndRetriesThroughMenuContinue()
        {
            float previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 120;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                var unit = command.SquadMembers.Single();
                var crateList = (List<SupplyCrate>)encounter.SupplyCrates;
                crateList.Clear();
                var origin = new Vector3(-1050, 0, -1200);
                var pickupPoint = new Vector3(-1050, 0, -1160);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(origin), out var start), Is.True);
                Assert.That(MapRoute.TryGround(MapRoute.Flat(pickupPoint), out var ground), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(start), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var storage = EquipmentContent.Find("supply-storage");
                for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++)
                    Assert.That(unit.Inventory.TryStore(new ItemInstance(storage)), Is.True);
                var definition = ItemDefinition.ForSupply(new TreatmentDefinition { id = "treatment", healthRestored = 200 });
                var items = new[] { new ItemInstance(definition), new ItemInstance(definition) };
                var crate = new SupplyCrate(ground, items, 3.5f, SupplySource.Dropped);
                crateList.Add(crate);

                Assert.That(encounter.DescribeSupportPickup(unit, crate), Does.Contain(UiText.Get("SupplyPreviewCounts", 2, 0, definition.StackLimit))
                    .And.Contain(UiText.Get("InventoryFull")));
                Assert.That(command.MoveSelected(start + Vector3.forward * 15).Status, Is.EqualTo(MoveCommandStatus.Success));
                var original = unit.Navigation.Destination;
                command.QueueSelectedMove(start + Vector3.forward * 25);
                Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
                PickupMarker(command, crate);
                Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("InventoryFull")));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(unit.Navigation.Destination, Is.EqualTo(original));
                Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
                Assert.That(unit.Inventory.Count("treatment"), Is.Zero);
                Assert.That(crate.Revision, Is.Zero);
                Assert.That(crate.ItemCount, Is.EqualTo(2));

                var vanished = new SupplyCrate(ground, new ItemInstance(definition), 3.5f, SupplySource.Dropped);
                command.PickupSupply(vanished, append: false);
                Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("EmptyNearby")));
                Assert.That(unit.Navigation.Destination, Is.EqualTo(original));
                Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));

                command.PickupSupply(crate, append: true);
                Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("SupplyQueued")));
                Assert.That(unit.Navigation.Destination, Is.EqualTo(original));
                Assert.That(unit.SkillOrders.Pending, Is.EqualTo(2));

                Assert.That(command.DropInventory(unit, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                Assert.That(encounter.DescribeSupportPickup(unit, crate), Does.Contain(UiText.Get("SupplyPreviewFits")));
                PickupMarker(command, crate);
                Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("SupplyApproaching")));
                Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
                var reserved = unit.SkillOrders.CaptureDeferred(Time.timeAsDouble).Single();
                Assert.That(reserved.kind, Is.EqualTo("world"));
                Assert.That(reserved.targetWorld, Is.EqualTo(crate.EntityId.ToString("N")));

                yield return SaveGeneratorAndReturn(profile, "Support pickup after full inventory");
                (command, _) = ContinueGeneratorSave(profile, "Support pickup after full inventory");
                yield return null;
                encounter = command.ActiveEncounter;
                unit = command.SquadMembers.Single();
                Assert.That(command.SkippedCheckpointOrders, Is.Empty);
                double deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (unit.Inventory.Count("treatment") == 0 && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Assert.That(unit.Inventory.Count("treatment"), Is.EqualTo(2));
                Assert.That(unit.Inventory.ItemsAt(0).Select(item => item.InstanceId),
                    Is.EquivalentTo(items.Select(item => item.InstanceId)));
                var restoredCrate = encounter.SupplyCrates.Single(pile => pile.EntityId == crate.EntityId);
                Assert.That(restoredCrate.IsEmpty, Is.True);
                Assert.That(restoredCrate.Revision, Is.EqualTo(1));
                Assert.That(encounter.DescribeSupportPickup(unit, restoredCrate), Is.Null);
                Assert.That(GameObject.Find("Inventory F1").GetComponentInChildren<Text>().text,
                    Does.Contain(UiText.Get("InventoryCappedStack", UiText.Get(definition.LabelKey), 2, definition.StackLimit)));
                Assert.That(unit.SkillOrders.Pending, Is.Zero);
                Debug.Log("TFCORE40C: full and vanished requests kept the active and queued route; the saved retry collected both original item IDs once.");
            }
            finally { Time.captureDeltaTime = previousDelta; }
        }

        private static void PickupMarker(UnitCommand command, SupplyCrate crate)
        {
            var camera = Camera.main;
            var anchor = crate.Position + Vector3.up * .5f;
            camera.transform.SetPositionAndRotation(anchor + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            Vector2 pointer = camera.WorldToScreenPoint(anchor);
            Assert.That(command.ActiveEncounter.PickSupply(camera, pointer), Is.SameAs(crate));
            command.GetComponent<RtsInputController>().IssueWorldMove(pointer);
        }

        [UnityTest]
        public IEnumerator TreatmentGuideMatchesTheItemAfterSavingAndContinuing()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Treatment guide checkpoint";
            Click("Add Rifleman (3 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            yield return null;
            Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
            var item = command.SquadMembers.Single().Inventory.At(0);
            Assert.That(item.Definition.Id, Is.EqualTo(command.TreatmentId));
            Assert.That(item.Definition.TreatmentHealing, Is.EqualTo(200));
            Click("Pause Match");
            Click("Open Encyclopedia");
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaTreatment", item.Definition.TreatmentHealing)), Is.True);
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaConsumableLimits", .5f, 3)), Is.True);
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Click("Save and End Match Session");
            Click("Confirm Match Save");
            yield return null;
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Continue Slot 0");
            yield return null;
            var unit = command.SquadMembers.Single();
            var restored = unit.Inventory.At(0);
            Assert.That(restored.InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(restored.Definition.Id, Is.EqualTo(item.Definition.Id));
            Assert.That(restored.Definition.TreatmentHealing, Is.EqualTo(200));
            var actor = unit.GetComponent<Combatant>();
            actor.ReceiveDirectHealthDamage(220);
            double now = Time.timeAsDouble;
            Assert.That(actor.TryApplyInjury(Injury.Minor, now), Is.True);
            Assert.That(actor.TryApplyInjury(Injury.Infection, now), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            double health = actor.CurrentHealth;
            Click("Use Treatment Button");
            Assert.That(unit.Inventory.IsUsing, Is.True);
            unit.Inventory.AdvanceUse(actor, Time.timeAsDouble + .49);
            Assert.That(unit.Inventory.Quantity(0), Is.EqualTo(1));
            unit.Inventory.AdvanceUse(actor, Time.timeAsDouble + .51);
            Assert.That(actor.CurrentHealth, Is.EqualTo(health + restored.Definition.TreatmentHealing).Within(.001));
            Assert.That(actor.HasInjury(Injury.Minor), Is.False);
            Assert.That(actor.IsInfected, Is.True);
            Assert.That(unit.Inventory.Quantity(0), Is.Zero);
        }

        [UnityTest]
        public IEnumerator EnergyPackHudShowsActiveAndSpareInstancesAfterTransferAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;

            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var donorActor = donor.GetComponent<Combatant>();
            var recipientActor = recipient.GetComponent<Combatant>();
            Assert.That(Vector3.Distance(donor.transform.position, recipient.transform.position),
                Is.LessThanOrEqualTo(UnitInventory.TransferDistance));
            Assert.That(donorActor.TrySpendEnergy(100), Is.True);
            double currentEnergy = donorActor.Energy;
            double donorBaseMaximum = donorActor.MaximumEnergy;
            double donorBaseRecovery = donorActor.RecoveryRate(GrowthAttribute.Energy);
            double recipientBaseMaximum = recipientActor.MaximumEnergy;
            double recipientBaseRecovery = recipientActor.RecoveryRate(GrowthAttribute.Energy);
            var pack = EquipmentContent.Find("gear.energy");
            var moved = new ItemInstance(pack);
            var remaining = new ItemInstance(pack);
            var existing = new ItemInstance(pack);
            Assert.That(donor.Inventory.TryStore(moved), Is.True);
            Assert.That(donor.Inventory.TryStore(remaining), Is.True);
            Assert.That(recipient.Inventory.TryStore(existing), Is.True);
            Assert.That(donorActor.Energy, Is.EqualTo(currentEnergy));
            Assert.That(donorActor.MaximumEnergy, Is.EqualTo(donorBaseMaximum + 100));
            Assert.That(donorActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(donorBaseRecovery + 1.5));

            Select(donor);
            CheckSlot(donor, moved.InstanceId, active: true);
            CheckSlot(donor, remaining.InstanceId, active: false);
            Assert.That(command.TransferInventory(donor, recipient, SlotOf(donor, moved.InstanceId), 1),
                Is.EqualTo(SupplyActionResult.ItemsTransferred));
            CheckSlot(donor, remaining.InstanceId, active: true);
            Select(recipient);
            CheckSlot(recipient, existing.InstanceId, active: true);
            CheckSlot(recipient, moved.InstanceId, active: false);
            Assert.That(recipientActor.MaximumEnergy, Is.EqualTo(recipientBaseMaximum + 100));
            Assert.That(recipientActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(recipientBaseRecovery + 1.5));

            yield return SaveGeneratorAndReturn(profile, "Energy pack instance status");
            (command, _) = ContinueGeneratorSave(profile, "Energy pack instance status");
            yield return null;
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            Select(donor);
            CheckSlot(donor, remaining.InstanceId, active: true);
            Select(recipient);
            CheckSlot(recipient, existing.InstanceId, active: true);
            CheckSlot(recipient, moved.InstanceId, active: false);
            recipientActor = recipient.GetComponent<Combatant>();
            Assert.That(recipientActor.MaximumEnergy, Is.EqualTo(recipientBaseMaximum + 100));
            Assert.That(recipientActor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(recipientBaseRecovery + 1.5));

            void Select(SquadUnit unit) => command.GetComponent<UnitSelection>().SelectSingle(unit, false);

            static int SlotOf(SquadUnit unit, Guid itemId) => Enumerable.Range(0, UnitInventory.GeneralSlots)
                .Single(slot => unit.Inventory.At(slot)?.InstanceId == itemId);

            static void CheckSlot(SquadUnit unit, Guid itemId, bool active)
            {
                int slot = SlotOf(unit, itemId);
                var item = unit.Inventory.At(slot);
                var label = GameObject.Find("Inventory F" + (slot + 1)).GetComponentInChildren<Text>();
                string key = active ? "InventoryEnergyPackActive" : "InventoryEnergyPackSpare";
                Assert.That(label.text, Is.EqualTo($"F{slot + 1}  {UiText.Get(key, UiText.Get(item.Definition.LabelKey))}"));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + .5f));
            }
        }

        [UnityTest]
        public IEnumerator CarriedCommunicationsGearShowsAndAppliesRecoveryCooldownAcrossTransferAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            const string gearId = "gear.communications";
            encounter.AdvanceFarm(840);
            Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.Farm &&
                crate.Equipment?.Id == gearId), Is.False);

            yield return PrepareRecoveryTooltip(donor);
            CheckTooltip(30);
            encounter.AdvanceFarm(1890);
            var supply = encounter.SupplyCrates.First(crate => crate.Source == SupplySource.Farm &&
                crate.Equipment?.Id == gearId);
            Assert.That(donor.Navigation.Agent.Warp(supply.Position), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(supply.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(donor, supply, supply.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var gear = donor.Inventory.At(0);
            Assert.That(gear.Definition.Id, Is.EqualTo(gearId));
            yield return new WaitForSecondsRealtime(.16f);
            CheckTooltip(27);

            var donorActor = donor.GetComponent<Combatant>();
            donorActor.ReceiveDirectHealthDamage(10, origin: MatchDamageOrigin.Status);
            Click("Skill Q");
            Assert.That(donor.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(Remaining(donor), Is.EqualTo(27).Within(.01));
            double beforeTransfer = Remaining(donor);
            Assert.That(command.TransferInventory(donor, recipient, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(0), Is.SameAs(gear));
            Assert.That(Remaining(donor), Is.EqualTo(beforeTransfer).Within(.01));
            yield return new WaitForSecondsRealtime(.16f);
            CheckTooltip(30);

            yield return PrepareRecoveryTooltip(recipient);
            CheckTooltip(27);
            recipient.GetComponent<Combatant>().ReceiveDirectHealthDamage(10, origin: MatchDamageOrigin.Status);
            Click("Skill Q");
            Assert.That(recipient.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            Assert.That(Remaining(recipient), Is.EqualTo(27).Within(.01));

            const string saveName = "Communications gear cooldown";
            yield return SaveGeneratorAndReturn(profile, saveName);
            (command, _) = ContinueGeneratorSave(profile, saveName);
            yield return null;
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(gear.InstanceId));
            Assert.That(donor.Inventory.Count(gearId), Is.Zero);
            yield return PrepareRecoveryTooltip(recipient);
            CheckTooltip(27);
            Assert.That(Remaining(recipient), Is.InRange(23, 27));
            double beforeDrop = Remaining(recipient);
            Assert.That(command.DropInventory(recipient, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            Assert.That(Remaining(recipient), Is.EqualTo(beforeDrop).Within(.01));
            yield return new WaitForSecondsRealtime(.16f);
            CheckTooltip(30);

            IEnumerator PrepareRecoveryTooltip(SquadUnit member)
            {
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                if (member.Progression.SkillRank(GrowthSkill.Training) == 0)
                {
                    var hud = Object.FindFirstObjectByType<PrototypeHud>();
                    Assert.That(hud.ToggleSkillInvestment(), Is.True);
                    Click("Invest Training");
                    Assert.That(hud.ToggleSkillInvestment(), Is.True);
                }
                yield return new WaitForSecondsRealtime(.16f);
                if (!command.AuxiliarySkills) Click("Toggle Skills");
                yield return new WaitForSecondsRealtime(.16f);
                GameObject.Find("Skill Q").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.16f);
            }

            static double Remaining(SquadUnit member) =>
                member.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble).Seconds;

            static void CheckTooltip(int expectedCooldown) =>
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(
                    UiText.Get("SelfAidTooltip", UiText.Get("SkillSelfAid"), 25, 20, expectedCooldown)));
        }

        [UnityTest]
        public IEnumerator ApprovedLightFrameMovesWithItsOwnerAndRestoresAttachedInstance()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;

            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var donorActor = donor.GetComponent<Combatant>();
            var recipientActor = recipient.GetComponent<Combatant>();
            float donorSpeed = donorActor.WalkSpeed;
            float recipientSpeed = recipientActor.WalkSpeed;
            float bonus = .1f * Map01Layout.MetersPerSecondPerStat;
            var frame = new ItemInstance(InventoryCatalog.FindPickup(EquipmentContent.LightFrameId));
            Assert.That(donor.Inventory.TryStore(frame), Is.True);
            Assert.That(donorActor.WalkSpeed, Is.EqualTo(donorSpeed).Within(.001f));

            Attach(donor, donorActor);
            Assert.That(donorActor.WalkSpeed, Is.EqualTo(donorSpeed + bonus).Within(.001f));
            Assert.That(recipientActor.WalkSpeed, Is.EqualTo(recipientSpeed).Within(.001f));
            Assert.That(command.DetachPart(donor, PartClass.Frame), Is.EqualTo(SupplyActionResult.Treating));
            donor.Inventory.AdvanceUse(donorActor, Time.timeAsDouble + 1.01);
            Assert.That(donorActor.WalkSpeed, Is.EqualTo(donorSpeed).Within(.001f));

            Assert.That(command.TransferInventory(donor, recipient, SlotOf(donor), 1),
                Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(donor.Inventory.Count(EquipmentContent.LightFrameId), Is.Zero);
            Assert.That(recipientActor.WalkSpeed, Is.EqualTo(recipientSpeed).Within(.001f));
            Attach(recipient, recipientActor);
            Assert.That(recipientActor.WalkSpeed, Is.EqualTo(recipientSpeed + bonus).Within(.001f));
            Assert.That(donorActor.WalkSpeed, Is.EqualTo(donorSpeed).Within(.001f));

            const string save = "Light frame movement";
            yield return SaveGeneratorAndReturn(profile, save);
            (command, _) = ContinueGeneratorSave(profile, save);
            yield return null;
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            Assert.That(donor.GetComponent<Combatant>().WalkSpeed, Is.EqualTo(donorSpeed).Within(.001f));
            Assert.That(recipient.GetComponent<Combatant>().WalkSpeed, Is.EqualTo(recipientSpeed + bonus).Within(.001f));
            Assert.That(Mounted(recipient).InstanceId, Is.EqualTo(frame.InstanceId));

            int SlotOf(SquadUnit unit) => Enumerable.Range(0, UnitInventory.GeneralSlots)
                .Single(slot => unit.Inventory.At(slot)?.InstanceId == frame.InstanceId);

            void Attach(SquadUnit unit, Combatant actor)
            {
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(command.UseInventorySlot(SlotOf(unit)), Is.EqualTo(SupplyActionResult.Treating));
                unit.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.01);
                Assert.That(Mounted(unit), Is.SameAs(frame));
            }

            static ItemInstance Mounted(SquadUnit unit) =>
                unit.Inventory.At(UnitInventory.PrimarySlot).Attached(PartClass.Frame);
        }

        [UnityTest]
        public IEnumerator FarmedUtilityPartsMountReplaceTransferAndRestore()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            Assert.That(command.Display.Shortcuts.Bind(ShortcutAction.Inventory, Key.None, out _), Is.EqualTo(ShortcutBindResult.Applied));
            selection.SelectSingle(donor, false);

            encounter.AdvanceFarm(899);
            Assert.That(FarmCrates(EquipmentContent.CommonAmmoPartId), Is.Empty);
            Assert.That(FarmCrates(EquipmentContent.QuickReloadPartId), Is.Not.Empty);
            encounter.AdvanceFarm(2520);
            var collection = FarmCrates(EquipmentContent.QuickReloadPartId).Take(2)
                .Concat(FarmCrates(EquipmentContent.CommonAmmoPartId).Take(1)).ToArray();
            Assert.That(collection, Has.Length.EqualTo(3));
            foreach (var crate in collection)
            {
                Assert.That(donor.Navigation.Agent.Warp(crate.Position), Is.True);
                Assert.That(encounter.TakeTargetedSupply(donor, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            }

            var first = donor.Inventory.At(0);
            var replacement = donor.Inventory.At(1);
            var ammo = donor.Inventory.At(2);
            var display = new ItemInstance(InventoryCatalog.FindPickup("primary.vesper"));
            Assert.That(donor.Inventory.TryStore(display), Is.True);
            Assert.That(command.UseInventorySlot(3), Is.EqualTo(SupplyActionResult.DisplayEquipped));
            yield return null;
            var slot = GameObject.Find("Inventory F1");
            slot.GetComponent<EventTrigger>().OnPointerEnter(null);
            Assert.That(GameObject.Find("Inventory Damage Tooltip").GetComponent<Text>().text, Does.Contain("-0.5"));
            slot.GetComponent<EventTrigger>().OnPointerExit(null);
            Click("Inventory F1");
            CompletePartWork(donor);
            Assert.That(display.Attached(PartClass.Reload), Is.SameAs(first));
            Assert.That(command.MoveInventory(donor, 1, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.Treating));
            CompletePartWork(donor);
            Assert.That(display.Attached(PartClass.Reload), Is.SameAs(replacement));
            Assert.That(donor.Inventory.At(1), Is.SameAs(first));
            Assert.That(command.UseInventorySlot(2), Is.EqualTo(SupplyActionResult.Treating));
            CompletePartWork(donor);
            Assert.That(display.Attached(PartClass.AmmoModifier), Is.SameAs(ammo));
            Assert.That(donor.Inventory.At(UnitInventory.PrimarySlot).Attached(PartClass.Reload), Is.Null);
            yield return null;
            Assert.That(GameObject.Find("Mounted parts").GetComponent<Text>().text,
                Does.Contain("-0.5").And.Contain("+20%"));

            Assert.That(recipient.Navigation.Agent.Warp(donor.transform.position), Is.True);
            Assert.That(command.TransferInventory(donor, recipient, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(0), Is.SameAs(display));
            selection.SelectSingle(recipient, false);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.DisplayEquipped));
            Assert.That(command.DetachPart(recipient, PartClass.Reload), Is.EqualTo(SupplyActionResult.Treating));

            const string save = "Utility parts and pending detach";
            yield return SaveGeneratorAndReturn(profile, save);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, save);
            yield return null;
            recipient = command.SquadMembers[1];
            display = recipient.Inventory.DisplayEquipment;
            var savedRecipient = saved.squad.members.Single(row => row.unitId == recipient.UnitId);
            Assert.That(savedRecipient.inventory.detachingPart, Is.EqualTo((int)PartClass.Reload));
            // The existing initial Stop cancels manual work on continue; the mounted item must remain owned.
            Assert.That(recipient.Inventory.IsUsing, Is.False);
            Assert.That(display.Attached(PartClass.AmmoModifier).InstanceId, Is.EqualTo(ammo.InstanceId));
            Assert.That(display.Attached(PartClass.Reload).InstanceId, Is.EqualTo(replacement.InstanceId));
            command.GetComponent<UnitSelection>().SelectSingle(recipient, false);
            Assert.That(command.DetachPart(recipient, PartClass.Reload), Is.EqualTo(SupplyActionResult.Treating));
            CompletePartWork(recipient);
            Assert.That(display.Attached(PartClass.Reload), Is.Null);
            Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(replacement.InstanceId));
            Assert.That(command.SquadMembers[0].Inventory.At(1).InstanceId, Is.EqualTo(first.InstanceId));

            IEnumerable<SupplyCrate> FarmCrates(string id) => encounter.SupplyCrates.Where(row =>
                !row.IsEmpty && row.Source == SupplySource.Farm && row.Equipment?.Id == id);
            static void CompletePartWork(SquadUnit unit) =>
                unit.Inventory.AdvanceUse(unit.GetComponent<Combatant>(), Time.timeAsDouble + 1.01);
        }

        [UnityTest]
        public IEnumerator FarmedShotgunPartMountsReplacesTransfersAndRestores()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Shotgun part";
            if (GameObject.Find("Unlock engineer")?.GetComponent<Button>()?.interactable == true) Click("Unlock engineer");
            Click("Add Engineer (4 max)");
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(donor, false);
            Assert.That(command.Display.Shortcuts.Bind(ShortcutAction.Inventory, Key.None, out _),
                Is.EqualTo(ShortcutBindResult.Applied));
            encounter.AdvanceFarm(899);
            Assert.That(ShotgunParts(), Is.Empty);
            encounter.AdvanceFarm(4200);
            var crates = ShotgunParts().Take(2).ToArray();
            Assert.That(crates, Has.Length.EqualTo(2));
            foreach (var crate in crates)
            {
                Assert.That(donor.Navigation.Agent.Warp(crate.Position), Is.True);
                Assert.That(encounter.TakeTargetedSupply(donor, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            }

            var first = donor.Inventory.At(0);
            var replacement = donor.Inventory.At(1);
            var display = new ItemInstance(InventoryCatalog.FindPickup("primary.morrow"));
            Assert.That(donor.Inventory.TryStore(display), Is.True);
            Assert.That(command.UseInventorySlot(2), Is.EqualTo(SupplyActionResult.DisplayEquipped));
            var common = new ItemInstance(InventoryCatalog.FindPickup(EquipmentContent.CommonAmmoPartId));
            Assert.That(donor.Inventory.TryStore(common), Is.True);
            Assert.That(command.UseInventorySlot(2), Is.EqualTo(SupplyActionResult.EquipmentUnavailable));
            Assert.That(donor.Inventory.At(2), Is.SameAs(common));
            yield return null;

            Click("Inventory F1");
            CompletePartWork(donor);
            Assert.That(display.Attached(PartClass.AmmoModifier), Is.SameAs(first));
            Assert.That(command.MoveInventory(donor, 1, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.Treating));
            CompletePartWork(donor);
            Assert.That(display.Attached(PartClass.AmmoModifier), Is.SameAs(replacement));
            Assert.That(donor.Inventory.At(1), Is.SameAs(first));
            yield return null;
            Assert.That(GameObject.Find("Mounted parts").GetComponent<Text>().text, Does.Contain("+20%"));

            Assert.That(recipient.Navigation.Agent.Warp(donor.transform.position), Is.True);
            Assert.That(command.TransferInventory(donor, recipient, UnitInventory.PrimarySlot, 1),
                Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(0), Is.SameAs(display));
            selection.SelectSingle(recipient, false);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.DisplayEquipped));

            const string save = "Shotgun part";
            yield return SaveGeneratorAndReturn(profile, save);
            (command, _) = ContinueGeneratorSave(profile, save);
            yield return null;
            recipient = command.SquadMembers[1];
            display = recipient.Inventory.DisplayEquipment;
            Assert.That(display.Attached(PartClass.AmmoModifier).InstanceId, Is.EqualTo(replacement.InstanceId));
            Assert.That(command.SquadMembers[0].Inventory.At(1).InstanceId, Is.EqualTo(first.InstanceId));
            command.GetComponent<UnitSelection>().SelectSingle(recipient, false);
            Assert.That(command.DetachPart(recipient, PartClass.AmmoModifier), Is.EqualTo(SupplyActionResult.Treating));
            CompletePartWork(recipient);
            Assert.That(display.Attached(PartClass.AmmoModifier), Is.Null);
            Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(replacement.InstanceId));

            IEnumerable<SupplyCrate> ShotgunParts() => encounter.SupplyCrates.Where(crate =>
                !crate.IsEmpty && crate.Source == SupplySource.Farm && crate.Equipment?.Id == EquipmentContent.ShotgunAmmoPartId);

            static void CompletePartWork(SquadUnit unit) =>
                unit.Inventory.AdvanceUse(unit.GetComponent<Combatant>(), Time.timeAsDouble + 1.01);
        }

        [UnityTest]
        public IEnumerator FarmedGripsShareOneSlotAndRestoreTheirDisplayedBonuses()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            Assert.That(command.Display.Shortcuts.Bind(ShortcutAction.Inventory, Key.None, out _),
                Is.EqualTo(ShortcutBindResult.Applied));
            selection.SelectSingle(donor, false);

            encounter.AdvanceFarm(899);
            Assert.That(FarmCrates(EquipmentContent.AdvancedGripId), Is.Empty);
            var basic = PickUp(FarmCrates(EquipmentContent.BasicGripId).First(), 0, 1, 10);
            encounter.AdvanceFarm(1890);
            var upgraded = PickUp(FarmCrates(EquipmentContent.AdvancedGripId).First(), 1, 2, 20);
            Assert.That(recipient.Navigation.Agent.Warp(donor.transform.position), Is.True);
            yield return null;
            Click("Inventory F1");
            donor.Inventory.AdvanceUse(donor.GetComponent<Combatant>(), Time.timeAsDouble + 1.01);
            Assert.That(Mounted(donor), Is.SameAs(basic));
            yield return null;
            Assert.That(GameObject.Find("Mounted parts").GetComponent<Text>().text, Does.Contain("+10%"));

            Click("Inventory F2");
            donor.Inventory.AdvanceUse(donor.GetComponent<Combatant>(), Time.timeAsDouble + 1.01);
            Assert.That(Mounted(donor), Is.SameAs(upgraded));
            Assert.That(donor.Inventory.At(1), Is.SameAs(basic));
            yield return null;
            Assert.That(GameObject.Find("Mounted parts").GetComponent<Text>().text, Does.Contain("+20%"));

            Click("Detach Mounted Part");
            donor.Inventory.AdvanceUse(donor.GetComponent<Combatant>(), Time.timeAsDouble + 1.01);
            Assert.That(Mounted(donor), Is.Null);
            Assert.That(donor.Inventory.At(0), Is.SameAs(upgraded));
            Assert.That(command.TransferInventory(donor, recipient, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(0), Is.SameAs(upgraded));
            selection.SelectSingle(recipient, false);
            yield return null;
            Click("Inventory F1");
            recipient.Inventory.AdvanceUse(recipient.GetComponent<Combatant>(), Time.timeAsDouble + 1.01);
            Assert.That(Mounted(recipient), Is.SameAs(upgraded));

            const string saveName = "Shared grip slot";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            yield return null;
            Assert.That(saved.entities.farm.partsReservationVersion, Is.EqualTo((int)FarmPartsVersion.ShotgunAmmoPart));
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            Assert.That(Mounted(donor), Is.Null);
            Assert.That(donor.Inventory.At(1).InstanceId, Is.EqualTo(basic.InstanceId));
            Assert.That(Mounted(recipient).InstanceId, Is.EqualTo(upgraded.InstanceId));
            Assert.That(Mounted(recipient).Definition.DisplayActionFrequencyPercent, Is.EqualTo(20));

            IEnumerable<SupplyCrate> FarmCrates(string id) => encounter.SupplyCrates
                .Where(crate => !crate.IsEmpty && crate.Source == SupplySource.Farm && crate.Equipment?.Id == id);
            ItemInstance PickUp(SupplyCrate crate, int slot, int level, int bonus)
            {
                Assert.That(donor.Navigation.Agent.Warp(crate.Position), Is.True);
                Assert.That(encounter.TakeTargetedSupply(donor, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(crate.IsEmpty, Is.True);
                var item = donor.Inventory.At(slot);
                Assert.That(item.Definition.Level, Is.EqualTo(level));
                Assert.That(item.Definition.DisplayActionFrequencyPercent, Is.EqualTo(bonus));
                Assert.That(item.Definition.Part.Value.Class, Is.EqualTo(PartClass.Grip));
                return item;
            }
            static ItemInstance Mounted(SquadUnit unit) =>
                unit.Inventory.At(UnitInventory.PrimarySlot).Attached(PartClass.Grip);
        }

        [UnityTest]
        public IEnumerator AdvancedOpticFromNormalFarmChangesResolvedStatsAndRestoresByIdentity()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var donorActor = donor.GetComponent<Combatant>();
            var recipientActor = recipient.GetComponent<Combatant>();
            var donorStats = Stats(donorActor);
            var recipientStats = Stats(recipientActor);
            string opticId = EquipmentContent.AdvancedOpticId;

            encounter.AdvanceFarm(1800);
            Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.Farm &&
                crate.Equipment?.Id == opticId), Is.False);
            encounter.AdvanceFarm(2100);
            var crates = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Farm &&
                crate.Equipment?.Id == opticId).ToArray();
            Assert.That(crates.Length, Is.InRange(1, 2));
            var supply = crates[0];
            Assert.That(donor.Navigation.Agent.Warp(supply.Position), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(supply.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(donor, supply, supply.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(supply.IsEmpty, Is.True);
            var optic = donor.Inventory.At(0);
            Assert.That(optic.Definition.Id, Is.EqualTo(opticId));
            var basic = new ItemInstance(InventoryCatalog.FindPickup("optic.basic"));
            Assert.That(donor.Inventory.TryStore(basic), Is.True);
            Attach(donor, donorActor, 1);
            AssertStats(donorActor, donorStats, 100, 0);
            Attach(donor, donorActor, 0);
            Assert.That(Mounted(donor), Is.SameAs(optic));
            Assert.That(donor.Inventory.At(0), Is.SameAs(basic));
            AssertStats(donorActor, donorStats, 200, .10);

            Assert.That(command.DetachPart(donor, PartClass.Optic), Is.EqualTo(SupplyActionResult.Treating));
            donor.Inventory.AdvanceUse(donorActor, Time.timeAsDouble + 1.01);
            AssertStats(donorActor, donorStats, 0, 0);
            Assert.That(command.TransferInventory(donor, recipient, 1, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(0), Is.SameAs(optic));
            AssertStats(recipientActor, recipientStats, 0, 0);
            Attach(recipient, recipientActor, 0);
            AssertStats(recipientActor, recipientStats, 200, .10);

            for (int i = 0; i < UnitInventory.GeneralSlots; i++)
                Assert.That(recipient.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("gear.backpack"))), Is.True);
            Assert.That(command.DetachPart(recipient, PartClass.Optic), Is.EqualTo(SupplyActionResult.InventoryFull));
            Assert.That(Mounted(recipient), Is.SameAs(optic));

            const string saveName = "Advanced optic ownership";
            yield return SaveGeneratorAndReturn(profile, saveName);
            (command, _) = ContinueGeneratorSave(profile, saveName);
            yield return null;
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            Assert.That(Mounted(recipient).InstanceId, Is.EqualTo(optic.InstanceId));
            Assert.That(command.ActiveEncounter.Farming.Capture(new CheckpointRandom(321)).advancedOpticsPlaced,
                Is.EqualTo(crates.Length));
            AssertStats(donor.GetComponent<Combatant>(), donorStats, 0, 0);
            AssertStats(recipient.GetComponent<Combatant>(), recipientStats, 200, .10);

            void Attach(SquadUnit unit, Combatant actor, int slot)
            {
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                Assert.That(command.UseInventorySlot(slot), Is.EqualTo(SupplyActionResult.Treating));
                unit.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.01);
            }

            static ItemInstance Mounted(SquadUnit unit) =>
                unit.Inventory.At(UnitInventory.PrimarySlot).Attached(PartClass.Optic);

            static (float Range, double Critical) Stats(Combatant actor) =>
                (actor.AttackRange, actor.AttackProfile.CriticalChance);

            static void AssertStats(Combatant actor, (float Range, double Critical) baseline, float range, double critical)
            {
                Assert.That(actor.AttackRange, Is.EqualTo(baseline.Range + range).Within(.001));
                Assert.That(actor.AttackProfile.CriticalChance, Is.EqualTo(baseline.Critical + critical).Within(.0001));
            }
        }

        [UnityTest]
        public IEnumerator PassiveArmorUpdatesShieldCapacityAndMovementOnEquipAndTransfer()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 2), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);

            var source = command.SquadMembers[0];
            var target = command.SquadMembers[1];
            var sourceActor = source.GetComponent<Combatant>();
            var targetActor = target.GetComponent<Combatant>();
            float sourceSpeed = sourceActor.WalkSpeed;
            float targetSpeed = targetActor.WalkSpeed;
            var armor = new ItemInstance(InventoryCatalog.SpecialSuit);
            Assert.That(source.Inventory.TryEquip(armor, out var basic), Is.True);
            Assert.That(sourceActor.MaximumShield, Is.EqualTo(100));
            Assert.That(sourceActor.CriticalDefense, Is.EqualTo(.2f));
            Assert.That(sourceActor.WalkSpeed, Is.EqualTo(sourceSpeed + 1.5f).Within(.001));
            Assert.That(basic.Definition.Id, Is.EqualTo("armor.basic"));

            Assert.That(target.Inventory.Unequip(UnitInventory.ArmorSlot), Is.Not.Null);
            Assert.That(targetActor.MaximumShield, Is.Zero);
            Assert.That(source.Inventory.TransferTo(target.Inventory, UnitInventory.ArmorSlot, 1), Is.True);
            Assert.That(sourceActor.MaximumShield, Is.Zero);
            Assert.That(sourceActor.WalkSpeed, Is.EqualTo(sourceSpeed).Within(.001));
            Assert.That(targetActor.MaximumShield, Is.EqualTo(100));
            Assert.That(targetActor.WalkSpeed, Is.EqualTo(targetSpeed + 1.5f).Within(.001));
            Assert.That(target.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
        }

        [UnityTest]
        public IEnumerator InstantPointItemConsumesOnlyOneOnAcceptedInventoryCallback()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var inventory = unit.Inventory;
            var marker = InventoryCatalog.FindPickup("flare");
            var first = new ItemInstance(marker);
            var second = new ItemInstance(marker);
            Assert.That(inventory.TryStore(first), Is.True);
            Assert.That(inventory.TryStore(second), Is.True);

            // Reject and accept a neutral inventory callback. No world interaction is invoked.
            Assert.That(inventory.TryUsePointItem(actor, 0, first, _ => false), Is.False);
            Assert.That(inventory.ItemsAt(0), Is.EqualTo(new[] { first, second }));
            Assert.That(inventory.IsUsing, Is.False);
            Assert.That(inventory.TryUsePointItem(actor, 0, first, _ => true), Is.True);
            Assert.That(inventory.ItemsAt(0), Is.EqualTo(new[] { second }));
            Assert.That(inventory.IsUsing, Is.False);
            Assert.That(inventory.CaptureInventory(Time.timeAsDouble).useRemaining, Is.Zero);
            Assert.That(inventory.TryUsePointItem(actor, 0, first,
                _ => throw new InvalidOperationException("The consumed item cannot be committed again.")), Is.False);
            Assert.That(inventory.At(0), Is.SameAs(second));
        }

        [UnityTest]
        public IEnumerator SilenceAllowsPreparedRecoveryAndItemsButRejectsQueuedAndNewSkills()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(new TraitProfile());
            Assert.That(Map01Probe.DeployAutoMedicalProbe(1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            var orders = member.SkillOrders;
            float baselineMaximum = actor.MaximumEnergy;
            var pack = new ItemInstance(InventoryCatalog.FindPickup("gear.energy"));
            var kit = new ItemInstance(InventoryCatalog.FindPickup("gear.medical"));
            Assert.That(member.Inventory.TryStore(kit), Is.True);
            Assert.That(member.Inventory.TryStore(pack), Is.True);
            actor.SetExternalVitalModifiers(100, 0);
            Assert.That(member.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(actor.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);

            var skill = new SkillDefinition("fixture-recovery", GrowthSkill.Q, 1, SkillDelivery.Instant,
                SkillTargetKind.Self, new[] { new SkillRankData(5, 10, preparation: 1, healing: 10) },
                (user, _, rank) => user.TryHeal(rank.Healing));
            double now = Time.timeAsDouble;
            var rankEnergy = actor.SkillEnergyCost(5, now);
            double energy = actor.Energy;
            Assert.That(orders.Submit(skill, default, false, now, null), Is.EqualTo(SkillResult.Preparing));
            orders.Submit(ClassSkills.FirstAid, default, true, now, null);
            Assert.That(orders.Pending, Is.EqualTo(2));
            Assert.That(encounter.SetSilenceAuraMarker(actor.transform.position), Is.True);
            Assert.That(actor.ActiveSkillSuppressed, Is.True);
            Assert.That(orders.Read(ClassSkills.FirstAid, now).Status, Is.EqualTo(SkillResult.Silenced));
            command.GetComponent<RtsInputController>().PressSkill(GrowthSkill.Q, false);
            Assert.That(command.GetComponent<RtsInputController>().AimingSkill, Is.False);
            Assert.That(command.GetComponent<RtsInputController>().SkillInputResult, Is.EqualTo(SkillResult.Silenced));
            Assert.That(orders.Pending, Is.EqualTo(2));
            Assert.That(actor.Energy, Is.EqualTo(energy));

            double health = actor.CurrentHealth;
            orders.Advance(now + 1.01);
            Assert.That(actor.CurrentHealth, Is.EqualTo(health + 10));
            Assert.That(actor.Energy, Is.EqualTo(energy - rankEnergy));
            Assert.That(orders.Pending, Is.Zero);
            Assert.That(orders.LastFailure, Is.EqualTo(SkillResult.Silenced));
            Assert.That(orders.Read(ClassSkills.FirstAid, now + 1.01).Charges, Is.EqualTo(1));

            double baseRecovery = actor.RecoveryRate(GrowthAttribute.Health);
            command.UseInventorySlot(0);
            Assert.That(member.Inventory.IsUsing, Is.False);
            Assert.That(member.Inventory.At(0), Is.SameAs(kit));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(baseRecovery + 3));
            Assert.That(actor.MaximumEnergy, Is.EqualTo(baselineMaximum + 100));
            Assert.That(actor.CanUseSkill, Is.True);
        }

        [UnityTest]
        public IEnumerator RegularWaveFactoryRejectsDefinitionsWithoutALiveCreatureAndKeepsSaveCounts()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var map = command.MinimapLayout;
            Assert.That(MapRoute.TryGround(map.wavePoints[0], out var ground), Is.True);
            var point = new SurvivalWaveRun.SpawnPoint(Map01Layout.WaveId(0), ground);
            var catalog = MonsterCatalog.Live;
            var ids = new[] { "infected-crow", "mutant-bat", "flying-experiment", "storm-wyvern", "abyss-worm" };
            int actorCount = encounter.Actors.Count;
            foreach (var id in ids)
            {
                var definition = catalog.Find(id);
                Assert.That(definition, Is.Not.Null, id);
                var request = new SurvivalWaveRun.SpawnRequest(5, definition.Grade, point, definition);
                Assert.That(encounter.SpawnSurvivalWaveMonster(request), Is.False, id);
            }

            var draft = catalog.Find("infected-dog");
            Assert.That(encounter.SpawnSurvivalWaveMonster(
                new SurvivalWaveRun.SpawnRequest(5, draft.Grade + 1, point, draft)), Is.False);
            Assert.That(encounter.Actors.Count, Is.EqualTo(actorCount));
            Assert.That(encounter.NeutralCreatures, Is.Empty);
            Assert.That(encounter.SurvivalWaves.Generated.Total, Is.Zero);
            Assert.That(encounter.SurvivalWaves.Active.Total, Is.Zero);
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.entities.monsters, Is.Empty);
            Assert.That(saved.entities.version, Is.EqualTo(WorldCheckpoint.LegacyVersion));
            Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Ok));
        }

        [UnityTest]
        public IEnumerator CreatureNavigationLeavesGroundDestinationWithTheNativeAgent()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var start), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1045, -1200), out var end), Is.True);
            var unit = new GameObject("Ground movement fixture");
            unit.transform.position = start;
            var agent = unit.AddComponent<NavMeshAgent>();
            var movement = unit.AddComponent<CreatureNavigation>();
            movement.BindGround(agent);
            try
            {
                Assert.That(agent.isOnNavMesh, Is.True);
                Assert.That(movement.Habitat, Is.EqualTo(MonsterHabitat.Ground));
                Assert.That(movement.SetDestination(end), Is.True);
                double deadline = Time.realtimeSinceStartupAsDouble + 4;
                while (!movement.HasDestination && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.That(movement.HasDestination, Is.True);
                Assert.That(movement.Destination, Is.EqualTo(agent.destination));
                while ((unit.transform.position - end).sqrMagnitude > 1 && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                Assert.That((unit.transform.position - end).sqrMagnitude, Is.LessThanOrEqualTo(1));
            }
            finally
            {
                Object.Destroy(unit);
            }
        }

        [UnityTest]
        public IEnumerator NeutralHabitatsMoveAndResumeThroughTheRegularMapSaveMenu()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            const string legacyName = "Legacy world format";
            yield return SaveGeneratorAndReturn(profile, legacyName);
            MapMatchCheckpoint legacy;
            (command, legacy) = ContinueGeneratorSave(profile, legacyName);
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(legacy.entities.version, Is.EqualTo(WorldCheckpoint.LegacyVersion));
            legacy.entities.neutralCreatures = null;
            Assert.That(encounter.PreviewCheckpoint(legacy, out _), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(encounter.NeutralCreatures, Is.Empty);

            var start = new Vector3(-1050, 0, -1200);
            var end = start + Vector3.right * 24 + Vector3.up;
            var collider = AddBarrier(encounter, start.x);
            Assert.That(CrossesBarrier(collider, start + Vector3.up * 3, end + Vector3.up * 3), Is.True);
            Assert.That(CrossesBarrier(collider, start - Vector3.up * 4, end - Vector3.up * 4), Is.True);
            Assert.That(encounter.SpawnNeutralCreature("infected-crow", start, -3), Is.Null);
            Assert.That(encounter.SpawnNeutralCreature("infected-dog", start, 0), Is.Null);
            var air = encounter.SpawnNeutralCreature("infected-crow", start, 3);
            var below = encounter.SpawnNeutralCreature("abyss-worm", start, -4);
            Assert.That(air, Is.Not.Null);
            Assert.That(below, Is.Not.Null);
            foreach (string id in new[] { "mutant-bat", "flying-experiment", "storm-wyvern" })
                Assert.That(encounter.SpawnNeutralCreature(id, start, 3), Is.Not.Null, id);
            var ids = encounter.NeutralCreatures.Keys.ToArray();
            Assert.That(ids, Has.Length.EqualTo(5));
            Assert.That(ids.All(id => encounter.CreatureLives.Contains(Guid.ParseExact(id, "N"))), Is.True);
            Assert.That(encounter.MoveNeutralCreature(air.Snapshot.id, new Vector3(float.NaN, 0, 0)), Is.False);
            foreach (var creature in new[] { air, below })
            {
                Assert.That(creature.transform.GetComponent<Combatant>(), Is.Null);
                Assert.That(creature.transform.GetComponent<NavMeshAgent>(), Is.Null);
                Assert.That(encounter.MoveNeutralCreature(creature.Snapshot.id, end), Is.True);
                Assert.That(creature.HasDestination, Is.True);
                Assert.That(creature.Destination, Is.EqualTo(end));
            }
            Assert.That(air.transform.position.y, Is.EqualTo(3));
            Assert.That(below.transform.position.y, Is.EqualTo(-4));
            yield return new WaitForSeconds(.15f);
            Assert.That(air.Snapshot.anchor.x, Is.InRange(start.x + .01f, end.x - .01f));
            Assert.That(below.Snapshot.anchor.x, Is.InRange(start.x + .01f, end.x - .01f));

            Assert.That(encounter.CaptureCheckpoint(out var current), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(current.entities.version, Is.EqualTo(WorldCheckpoint.CurrentVersion));
            var rows = current.entities.monsters;
            Assert.That(rows.Length, Is.EqualTo(5));
            Assert.That(rows.All(row => row.UsesDirectMovement), Is.True);
            string originalId = rows[0].id;
            rows[0].id = rows[1].id;
            Assert.That(current.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
            rows[0].id = originalId;
            var destination = rows[0].destination;
            rows[0].destination.x = command.MinimapLayout.Bounds.xMax + 1;
            Assert.That(encounter.PreviewCheckpoint(current, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            rows[0].destination = destination;

            // A direct-movement record cannot gain regular wave membership through provenance fields alone.
            rows[0].wave = 5;
            rows[0].spawnPoint = Map01Layout.WaveId(0);
            Assert.That(current.Validate(), Is.EqualTo(CheckpointStatus.Corrupt));
            rows[0].wave = 0;
            rows[0].spawnPoint = null;

            // An otherwise valid ground-format record still needs a definition supported by the live factory.
            var direct = rows[0];
            var groundPosition = new Vector3(-1050, 0, -1200);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(groundPosition), out var ground), Is.True);
            rows[0] = new MonsterCheckpoint
            {
                id = direct.id, definition = direct.definition, usesCatalog = true,
                source = MonsterSpawnSource.Independent, habitat = MonsterHabitat.Ground, floor = 1,
                generation = 1, grade = direct.grade, health = direct.health, maximum = direct.maximum, position = ground
            };
            Assert.That(current.Validate(), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(encounter.PreviewCheckpoint(current, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            rows[0] = direct;

            const string v2Name = "Legacy neutral array";
            current.kind = MapMatchCheckpoint.PlayerKind;
            current.slotName = v2Name;
            current.entities.version = WorldCheckpoint.NeutralArrayVersion;
            current.entities.neutralCreatures = rows.Select(row => row.DirectMovement).ToArray();
            current.entities.monsters = Array.Empty<MonsterCheckpoint>();
            var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
            Assert.That(store.Write(Guid.NewGuid().ToString("N"), current), Is.EqualTo(CheckpointStatus.Ok));

            string airId = air.Snapshot.id, belowId = below.Snapshot.id;
            const string saveName = "Neutral movement";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            encounter = command.ActiveEncounter;
            Assert.That(encounter.NeutralCreatures.Keys, Is.EquivalentTo(ids));
            Assert.That(ids.All(id => encounter.CreatureLives.Contains(Guid.ParseExact(id, "N"))), Is.True);
            air = encounter.NeutralCreatures[airId];
            below = encounter.NeutralCreatures[belowId];
            Assert.That(air.Snapshot.habitat, Is.EqualTo(MonsterHabitat.Air));
            Assert.That(below.Snapshot.habitat, Is.EqualTo(MonsterHabitat.Underground));
            foreach (var creature in new[] { air, below })
            {
                var row = saved.entities.monsters.Single(entry => entry.id == creature.Snapshot.id);
                Assert.That(creature.Snapshot.anchor, Is.EqualTo(row.position));
                Assert.That(creature.Health, Is.EqualTo(row.health));
                Assert.That(creature.MaximumHealth, Is.EqualTo(MonsterCatalog.Live.Find(row.definition).Health));
                Assert.That(creature.Snapshot.destination, Is.EqualTo(end));
                Assert.That(creature.Snapshot.moving, Is.True);
                Assert.That(creature.transform.position, Is.EqualTo(row.DirectMovement.PositionAt(row.position)));
            }
            Assert.That(encounter.SurvivalWaves.Generated.Total, Is.Zero);
            Assert.That(encounter.Roaming.Created, Is.Zero);
            Assert.That(saved.entities.monsters.All(row => row.UsesDirectMovement), Is.True);
            Assert.That(saved.entities.neutralCreatures == null || saved.entities.neutralCreatures.Length == 0, Is.True);
            collider = AddBarrier(encounter, Mathf.Max(air.transform.position.x, below.transform.position.x));
            Assert.That(CrossesBarrier(collider, air.transform.position, end + Vector3.up * 3), Is.True);
            Assert.That(CrossesBarrier(collider, below.transform.position, end - Vector3.up * 4), Is.True);

            double deadline = Time.realtimeSinceStartupAsDouble + 4;
            while ((air.Snapshot.moving || below.Snapshot.moving) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            foreach (var creature in new[] { air, below })
            {
                Assert.That(creature.Snapshot.moving, Is.False);
                Assert.That(creature.Snapshot.anchor, Is.EqualTo(end));
                Assert.That(creature.HasDestination, Is.False);
                Assert.That(creature.transform.position.y, Is.EqualTo(end.y + creature.Snapshot.heightOffset));
                Assert.That(encounter.RemoveNeutralCreature(creature.Snapshot.id), Is.True);
                Assert.That(creature.transform.gameObject.activeSelf, Is.False);
                Assert.That(encounter.RemoveNeutralCreature(creature.Snapshot.id), Is.False);
            }
            foreach (string id in ids.Where(id => id != airId && id != belowId))
                Assert.That(encounter.RemoveNeutralCreature(id), Is.True);
            Assert.That(encounter.CaptureCheckpoint(out var empty), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(empty.entities.version, Is.EqualTo(WorldCheckpoint.LegacyVersion));
            Assert.That(ids.Any(id => encounter.CreatureLives.Contains(Guid.ParseExact(id, "N"))), Is.False);
            Assert.That(empty.waves.defeated.Total, Is.Zero);

            yield return SaveGeneratorAndReturn(profile, "After removal");
            (command, saved) = ContinueGeneratorSave(profile, v2Name);
            encounter = command.ActiveEncounter;
            Assert.That(saved.entities.version, Is.EqualTo(WorldCheckpoint.NeutralArrayVersion));
            Assert.That(encounter.NeutralCreatures.Keys, Is.EquivalentTo(ids));
            Assert.That(ids.All(id => encounter.CreatureLives.Contains(Guid.ParseExact(id, "N"))), Is.True);
            foreach (var row in rows)
            {
                var creature = encounter.NeutralCreatures[row.id];
                Assert.That(creature.Snapshot.anchor, Is.EqualTo(row.position));
                Assert.That(creature.Snapshot.destination, Is.EqualTo(row.destination));
                Assert.That(creature.Health, Is.EqualTo(row.maximum));
            }
            Assert.That(encounter.CaptureCheckpoint(out var migrated), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(migrated.entities.version, Is.EqualTo(WorldCheckpoint.CurrentVersion));
            Assert.That(migrated.entities.monsters.Select(row => row.id), Is.EquivalentTo(ids));

            BoxCollider AddBarrier(Encounter owner, float fromX)
            {
                var barrier = new GameObject("Neutral movement geometry fixture");
                barrier.transform.SetParent(owner.transform, false);
                barrier.transform.position = new Vector3((fromX + end.x) * .5f, start.y, start.z);
                barrier.layer = LayerMask.NameToLayer("Obstacle");
                var shape = barrier.AddComponent<BoxCollider>();
                shape.size = new Vector3(Mathf.Min(2, (end.x - fromX) * .5f), 16, 8);
                Physics.SyncTransforms();
                return shape;
            }

            static bool CrossesBarrier(BoxCollider obstacle, Vector3 from, Vector3 to) =>
                obstacle.Raycast(new Ray(from, to - from), out _, Vector3.Distance(from, to));
        }

        [UnityTest]
        public IEnumerator SilenceEventEntityFollowsItsPositionAndRestoresOnceThroughMapMenu()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            encounter.ObserveSilencePopulation(399, finalWave: false);
            encounter.ObserveSilencePopulation(400, finalWave: false);
            Assert.That(encounter.SilenceEntity, Is.Null);
            encounter.ObserveSilencePopulation(401, finalWave: true);
            Assert.That(encounter.SilenceEntity, Is.Null);
            Assert.That(encounter.LastSilenceEventRequest, Is.Null);
            encounter.ObserveSilencePopulation(400, finalWave: false);
            encounter.ObserveSilencePopulation(401, finalWave: false);
            Assert.That(encounter.SilenceEntity, Is.Not.Null);
            Assert.That(encounter.LastSilenceEventRequest, Is.EqualTo(("silence", 1L)));

            var id = encounter.SilenceEntityId;
            var marker = encounter.SilenceEntity;
            Assert.That(id, Is.Not.EqualTo(Guid.Empty));
            var creature = marker.GetComponent<Combatant>();
            Assert.That(creature, Is.Not.Null);
            Assert.That(creature.WorldEntityId, Is.EqualTo(id));
            Assert.That(creature.Maximum, Is.EqualTo(20000));
            Assert.That(creature.Monster.MovementStat, Is.EqualTo(3.1f));
            Assert.That(creature.Monster.SizeTypeId, Is.EqualTo(CombatTypeId.Colossal));
            Assert.That(creature.Current, Is.EqualTo(Order.Stop));
            Assert.That(encounter.CreatureLives.Contains(id), Is.True);
            Assert.That(encounter.SurvivalWaves.Generated.Total, Is.Zero);
            Assert.That(encounter.ActiveSkillSuppressedAt(marker.position), Is.True);
            Assert.That(encounter.ActiveSkillSuppressedAt(marker.position + Vector3.right * 150), Is.True);
            Assert.That(encounter.ActiveSkillSuppressedAt(marker.position + Vector3.right * 151), Is.False);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var home), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1000), out var away), Is.True);
            var actor = command.SquadMembers.Single().GetComponent<Combatant>();
            Assert.That(command.SquadMembers.Single().Navigation.Agent.Warp(home), Is.True);
            var movement = marker.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.That(movement.Warp(away), Is.True);
            Assert.That(actor.ActiveSkillSuppressed, Is.False);
            Assert.That(movement.Warp(home), Is.True);
            Assert.That(encounter.SpawnMonster(home, "silence"), Is.Null);
            creature.ReceiveDirectHealthDamage(247.5, origin: MatchDamageOrigin.Status);
            Assert.That(actor.ActiveSkillSuppressed, Is.True);
            encounter.ObserveSilencePopulation(500, finalWave: false);
            Assert.That(encounter.SilenceEntity, Is.SameAs(marker));

            const string save = "Silence event creature";
            yield return SaveGeneratorAndReturn(profile, save);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, save);
            encounter = command.ActiveEncounter;
            Assert.That(saved.entities.silenceEntity.Present, Is.False);
            var row = saved.entities.monsters.Single(value => value.source == MonsterSpawnSource.SilenceEvent);
            Assert.That(row.id, Is.EqualTo(id.ToString("N")));
            Assert.That(row.definition, Is.EqualTo("silence"));
            Assert.That(row.silenceSequence, Is.EqualTo(1));
            Assert.That(row.health, Is.EqualTo(19752.5));
            Assert.That(encounter.SilenceEntity.GetComponent<Combatant>().CurrentHealth, Is.EqualTo(19752.5));
            Assert.That(saved.entities.silenceAura.active, Is.False);
            Assert.That(encounter.SilenceEntityId, Is.EqualTo(id));
            Assert.That(Vector3.Distance(encounter.SilenceEntity.position, home), Is.LessThan(.001));
            actor = command.SquadMembers.Single().GetComponent<Combatant>();
            Assert.That(actor.ActiveSkillSuppressed, Is.True);
            encounter.ObserveSilencePopulation(401, finalWave: false);
            Assert.That(encounter.LastSilenceEventRequest, Is.EqualTo(("silence", 1L)));
            encounter.ObserveSilencePopulation(400, finalWave: false);
            encounter.ObserveSilencePopulation(401, finalWave: false);
            Assert.That(encounter.SilenceEntityId, Is.EqualTo(id));
            Assert.That(encounter.LastSilenceEventRequest, Is.EqualTo(("silence", 1L)));

            Assert.That(encounter.RemoveSilenceEntity(Guid.NewGuid()), Is.False);
            Assert.That(actor.ActiveSkillSuppressed, Is.True);
            creature = encounter.SilenceEntity.GetComponent<Combatant>();
            creature.ReceiveDirectHealthDamage(creature.CurrentHealth, origin: MatchDamageOrigin.Status);
            Assert.That(encounter.CreatureLives.Contains(id), Is.False);
            Assert.That(actor.ActiveSkillSuppressed, Is.False);
            encounter.ObserveSilencePopulation(550, finalWave: false);
            Assert.That(encounter.SilenceEntity, Is.Null);
            encounter.ObserveSilencePopulation(400, finalWave: false);
            encounter.ObserveSilencePopulation(401, finalWave: false);
            Assert.That(encounter.SilenceEntityId, Is.Not.EqualTo(Guid.Empty).And.Not.EqualTo(id));
            Assert.That(encounter.LastSilenceEventRequest, Is.EqualTo(("silence", 2L)));
            var secondId = encounter.SilenceEntityId;
            Assert.That(encounter.RemoveSilenceEntity(secondId), Is.True);
            Assert.That(encounter.CreatureLives.Contains(secondId), Is.False);
        }

        [UnityTest]
        public IEnumerator LegacySilenceMarkerRestoresAsOneEventCreature()
        {
            const string name = "Legacy Silence event";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            encounter.ObserveSilencePopulation(401, finalWave: false);
            var id = encounter.SilenceEntityId;
            Assert.That(id, Is.Not.EqualTo(Guid.Empty));

            yield return SaveGeneratorAndReturn(profile, name);
            command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            var slot = slots.Single(value => value.Name == name);
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slot.Id, false, profile, out var legacy),
                Is.EqualTo(CheckpointStatus.Ok));
            var row = legacy.entities.monsters.Single(value => value.source == MonsterSpawnSource.SilenceEvent);
            legacy.entities.monsters = legacy.entities.monsters.Where(value => value != row).ToArray();
            legacy.entities.silenceEntity = new SilenceEntityCheckpoint
            {
                id = row.id, definition = row.definition, sequence = row.silenceSequence,
                position = row.position, floor = row.floor
            };
            var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
            Assert.That(store.Write(slot.Id, legacy), Is.EqualTo(CheckpointStatus.Ok));

            (command, _) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            Assert.That(encounter.SilenceEntityId, Is.EqualTo(id));
            Assert.That(encounter.Actors.Count(creature => creature.Alive && creature.WorldEntityId == id), Is.EqualTo(1));
            Assert.That(encounter.SilenceEntity.GetComponent<Combatant>().CurrentHealth, Is.EqualTo(20000));
            Assert.That(encounter.ActiveSkillSuppressedAt(encounter.SilenceEntity.position), Is.True);
            Assert.That(encounter.CaptureCheckpoint(out var migrated), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(migrated.entities.silenceEntity.Present, Is.False);
            Assert.That(migrated.entities.monsters.Single(value => value.source == MonsterSpawnSource.SilenceEvent).id,
                Is.EqualTo(id.ToString("N")));
        }

        [UnityTest]
        public IEnumerator SilenceMarkerRestoresThroughMenuAndReleasesSkillsImmediatelyOutside()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Assert.That(Map01Probe.DeployAutoMedicalProbe(1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var home), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1000), out var outside), Is.True);
            Assert.That(member.Navigation.Agent.Warp(home), Is.True);
            Assert.That(member.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(actor.TryApplyInjury(Injury.Minor, Time.timeAsDouble), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            Assert.That(encounter.SetSilenceAuraMarker(home), Is.True);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("Skill Status").GetComponent<Text>().text, Does.Contain(UiText.Get("SkillSilenced")));
            Assert.That(command.MoveSelected(home + Vector3.forward * 8).Status, Is.EqualTo(MoveCommandStatus.Success));
            command.Issue(Order.Stop);

            const string save = "Silence marker";
            yield return SaveGeneratorAndReturn(profile, save);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, save);
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(saved.entities.silenceAura.active, Is.True);
            Assert.That(saved.entities.silenceAura.center, Is.EqualTo(home));
            Assert.That(encounter.LastSilenceEventRequest, Is.Null);
            yield return null;
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            Assert.That(actor.ActiveSkillSuppressed, Is.True);
            Assert.That(command.UseSkill(member, ClassSkills.FirstAid, default, false), Is.EqualTo(SkillResult.Silenced));
            Assert.That(member.Navigation.Agent.Warp(outside), Is.True);
            Assert.That(actor.ActiveSkillSuppressed, Is.False);
            Assert.That(member.SkillOrders.Read(ClassSkills.FirstAid, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.None));
            Assert.That(command.UseSkill(member, ClassSkills.FirstAid, default, false), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.HasInjury(Injury.Minor), Is.False);
        }

        [UnityTest]
        public IEnumerator FarmedMedicalKitOnlyRecoversDuringActivePartOfFrameAfterContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            encounter.AdvanceFarm(1890);
            var crate = encounter.SupplyCrates.First(supply => supply.Source == SupplySource.Farm &&
                supply.Equipment?.Id == "gear.medical");
            Assert.That(member.Navigation.Agent.Warp(crate.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(member, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var kit = member.Inventory.At(0);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            actor.ReceiveDirectHealthDamage(40, origin: MatchDamageOrigin.Status);
            double before = actor.CurrentHealth;
            double baseline = actor.RecoveryRate(GrowthAttribute.Health);
            double started = Time.timeAsDouble;
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.ItemApplied));
            Assert.That(member.Inventory.At(0), Is.SameAs(kit));
            Assert.That(actor.CurrentHealth, Is.EqualTo(before));

            actor.AdvanceRecoveryFrame(started + .25, 1);
            Assert.That(actor.CurrentHealth - before, Is.EqualTo(baseline + .75).Within(.001));

            const string saveName = "Medical kit recovery boundary";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint save;
            (command, save) = ContinueGeneratorSave(profile, saveName);
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            var loadedKit = member.Inventory.At(0);
            Assert.That(loadedKit.InstanceId, Is.EqualTo(kit.InstanceId));
            var row = save.squad.members.Single();
            var effect = row.effects.Single(entry => entry.id == "item:Medical");
            double now = Time.timeAsDouble;
            Assert.That(actor.MedicalKitRemainingAt(now), Is.EqualTo(effect.remaining).Within(.01));
            double ends = now + actor.MedicalKitRemainingAt(now);
            Assert.That(loadedKit.ReuseReadyAt - ends, Is.EqualTo(120).Within(.01));

            before = actor.CurrentHealth;
            actor.AdvanceRecoveryFrame(ends + .25, 1);
            Assert.That(actor.CurrentHealth - before, Is.EqualTo(baseline + 2.25).Within(.001));
            before = actor.CurrentHealth;
            actor.AdvanceRecoveryFrame(ends + 1.25, 1);
            Assert.That(actor.CurrentHealth - before, Is.EqualTo(baseline).Within(.001));
            Assert.That(actor.CanReuseContent(loadedKit, ends + 1.25), Is.False);
        }

        [UnityTest]
        public IEnumerator MedicalKitHudSeparatesRecipientEffectFromTransferredCooldown()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var patient = command.SquadMembers[0];
            var receiver = command.SquadMembers[1];
            var kit = new ItemInstance(EquipmentContent.Find("gear.medical"));
            var spare = new ItemInstance(kit.Definition);
            Assert.That(patient.Inventory.TryStore(kit), Is.True);
            Assert.That(patient.Inventory.TryStore(spare), Is.True);
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(patient, false);
            yield return null;
            Assert.That(EffectLabel(), Is.Null);

            var actor = patient.GetComponent<Combatant>();
            double baseRecovery = actor.RecoveryRate(GrowthAttribute.Health);
            actor.SetExternalVitalModifiers(20, 0);
            double beforeUse = actor.CurrentHealth;
            double activation = Time.timeAsDouble;
            Click("Inventory F1");
            Assert.That(patient.Inventory.IsUsing, Is.False);
            Assert.That(command.CancelSelectedTreatment(), Is.False);
            Assert.That(actor.CurrentHealth, Is.EqualTo(beforeUse));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(baseRecovery + 3));
            Assert.That(actor.MedicalKitRemainingAt(activation), Is.EqualTo(60).Within(.001));
            Assert.That(kit.ReuseReadyAt - activation, Is.EqualTo(180).Within(.001));
            Assert.That(patient.Inventory.At(0), Is.SameAs(kit));
            Assert.That(actor.CanReuseContent(kit, activation + 179.99), Is.False);
            Assert.That(actor.CanReuseContent(kit, activation + 180), Is.True);
            actor.Recover(1, activation + 1);
            Assert.That(actor.CurrentHealth, Is.EqualTo(beforeUse + baseRecovery + 3).Within(.001));
            actor.Recover(60, activation + 60);
            Assert.That(actor.CurrentHealth, Is.EqualTo(actor.Maximum));
            actor.SetExternalVitalModifiers(0, 0);
            yield return null;
            int before = AssertActiveEffect(actor);
            Assert.That(before, Is.InRange(59, 60));
            AssertCooldown(kit, "Inventory F1");
            Click("Inventory F2");
            Assert.That(patient.Inventory.IsUsing, Is.False);
            Assert.That(spare.ReuseReadyAt, Is.Zero);
            Assert.That(AssertActiveEffect(actor), Is.EqualTo(before));
            yield return new WaitForSeconds(1.1f);
            Assert.That(AssertActiveEffect(actor), Is.LessThan(before));

            Assert.That(command.TransferInventory(patient, receiver, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(command.TransferInventory(patient, receiver, 1, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(patient.Inventory.Count("gear.medical"), Is.Zero);
            Assert.That(receiver.Inventory.Count("gear.medical"), Is.EqualTo(2));
            AssertActiveEffect(actor);
            selection.SelectSingle(receiver, false);
            yield return null;
            Assert.That(EffectLabel(), Is.Null);
            AssertCooldown(kit, "Inventory F1");
            Click("Inventory F1");
            Assert.That(receiver.Inventory.IsUsing, Is.False);
            Assert.That(receiver.Inventory.Count("gear.medical"), Is.EqualTo(2));

            yield return SaveGeneratorAndReturn(profile, "Medical kit timers");
            (command, _) = ContinueGeneratorSave(profile, "Medical kit timers");
            yield return null;
            Assert.That(command.AcceptsWorldInput, Is.True);
            patient = command.SquadMembers[0];
            receiver = command.SquadMembers[1];
            actor = patient.GetComponent<Combatant>();
            selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(patient, false);
            yield return null;
            Assert.That(patient.Inventory.Count("gear.medical"), Is.Zero);
            Assert.That(AssertActiveEffect(actor), Is.InRange(54, 59));

            selection.SelectSingle(receiver, false);
            yield return null;
            Assert.That(EffectLabel(), Is.Null);
            var restored = receiver.Inventory.At(0);
            Assert.That(restored.InstanceId, Is.EqualTo(kit.InstanceId));
            Assert.That(receiver.Inventory.At(1).InstanceId, Is.EqualTo(spare.InstanceId));
            AssertCooldown(restored, "Inventory F1");
            Click("Inventory F1");
            Assert.That(receiver.Inventory.IsUsing, Is.False);
            Assert.That(receiver.Inventory.Count("gear.medical"), Is.EqualTo(2));

            selection.SelectSingle(patient, false);
            actor.AdvanceItemEffects(Time.timeAsDouble + kit.Definition.Duration);
            yield return null;
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(baseRecovery));
            Assert.That(EffectLabel(), Is.Null);

            static GameObject EffectLabel() => GameObject.Find("Inventory Medical Kit Effect");

            static int AssertActiveEffect(Combatant actor)
            {
                int seconds = (int)Math.Ceiling(actor.MedicalKitRemainingAt(Time.timeAsDouble));
                Assert.That(seconds, Is.GreaterThan(0));
                Assert.That(EffectLabel()?.GetComponent<Text>().text, Is.EqualTo(UiText.Get("InventoryMedicalKitEffect", seconds)));
                return seconds;
            }

            static void AssertCooldown(ItemInstance item, string slot)
            {
                int seconds = (int)Math.Ceiling(CheckpointNumber.Remaining(item.ReuseReadyAt, Time.timeAsDouble));
                Assert.That(seconds, Is.GreaterThan(0));
                Assert.That(GameObject.Find(slot).GetComponentInChildren<Text>().text,
                    Does.Contain(UiText.Get("InventorySupportCooldown", UiText.Get(item.Definition.LabelKey), seconds)));
            }
        }

        [UnityTest]
        public IEnumerator SupportEquipmentAppliesThroughHudAndContinuesWithIndependentTimers()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Support equipment checkpoint";
            Click("Add Medic (2 max)");
            Click("Add Rifleman (3 max)");
            Click("Leader 2");
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var medic = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var actor = medic.GetComponent<Combatant>();
            var other = recipient.GetComponent<Combatant>();
            var inventory = medic.Inventory;
            var kit = new ItemInstance(EquipmentContent.Find("gear.medical"));
            var spare = new ItemInstance(kit.Definition);
            var pack = new ItemInstance(EquipmentContent.Find("gear.energy"));
            var radio = new ItemInstance(EquipmentContent.Find("gear.communications"));
            medic.Progression.AwardExperience(450);
            Assert.That(medic.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(actor.TrySpendEnergy(100), Is.True);
            double mp = actor.Energy, maximum = actor.MaximumEnergy, mpRate = actor.RecoveryRate(GrowthAttribute.Energy);
            Assert.That(inventory.TryStore(kit), Is.True);
            Assert.That(inventory.TryStore(spare), Is.True);
            Assert.That(inventory.TryStore(pack), Is.True);
            Assert.That(inventory.TryStore(radio), Is.True);
            Assert.That(actor.MaximumEnergy, Is.EqualTo(maximum + 100));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(mpRate + 1.5));

            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var legacy), Is.EqualTo(CheckpointStatus.Ok));
            legacy.squad.members[0].balanceRevision = 2;
            legacy.squad.members[0].maximumEnergy -= 100;
            Assert.That(command.ActiveEncounter.PreviewCheckpoint(legacy, out _), Is.EqualTo(CheckpointStatus.Ok));

            double healthRate = actor.RecoveryRate(GrowthAttribute.Health);
            double otherHealthRate = other.RecoveryRate(GrowthAttribute.Health);
            command.GetComponent<UnitSelection>().SelectSingle(medic, false);
            yield return null;
            var button = GameObject.Find("Inventory F1").GetComponentInChildren<Text>();
            string itemName = UiText.Get(kit.Definition.LabelKey);
            Assert.That(button.text, Does.Contain(UiText.Get("InventorySupportReady", itemName)));
            Click("Inventory F1");
            Assert.That(inventory.IsUsing, Is.False);
            Assert.That(command.CancelSelectedTreatment(), Is.False);
            Assert.That(inventory.At(0), Is.SameAs(kit));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(healthRate + 3));
            Assert.That(other.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(otherHealthRate));
            Assert.That(kit.ReuseReadyAt - Time.timeAsDouble, Is.InRange(178d, 180d));
            Assert.That(button.text, Does.Not.Contain(UiText.Get("InventorySupportReady", itemName)));
            Click("Inventory F2");
            Assert.That(inventory.IsUsing, Is.False);
            Assert.That(spare.ReuseReadyAt, Is.Zero);
            Assert.That(GameObject.Find("Inventory F2").GetComponentInChildren<Text>().text,
                Does.Contain(UiText.Get("InventorySupportEffectActive", itemName)));

            Assert.That(command.TransferInventory(medic, recipient, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(0), Is.SameAs(kit));
            Assert.That(other.CanReuseContent(kit, Time.timeAsDouble), Is.False);
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(healthRate + 3));

            profile.Encyclopedia.DiscoverItem(kit.Definition.Id);
            var panel = command.GetComponent<FormationPanel>();
            Assert.That(panel.OpenContextEncyclopedia(kit.Definition.Id), Is.True);
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaMedicalKit", 3, 60, 180)), Is.True);
            Click("Encyclopedia Back");

            actor.SetExternalVitalModifiers(20, 0);
            var input = command.GetComponent<RtsInputController>();
            input.PressSkill(GrowthSkill.Q, append: false);
            Assert.That(input.AimingSupport, Is.True);
            input.PressSkill(GrowthSkill.Q, append: false);
            Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
            actor.SetExternalVitalModifiers(0, 0);
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var current), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(current.squad.members[0].skills.Single(row => row.id == "medic-first-aid").remaining,
                Is.EqualTo(18d).Within(.001));
            var runId = command.ActiveEncounter.RunId;
            Click("Pause Match");
            Click("Save and End Match Session");
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Continue Slot 0");
            yield return null;

            Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(runId));
            medic = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            actor = medic.GetComponent<Combatant>();
            other = recipient.GetComponent<Combatant>();
            var restored = recipient.Inventory.At(0);
            Assert.That(restored.InstanceId, Is.EqualTo(kit.InstanceId));
            Assert.That(restored.ReuseReadyAt - Time.timeAsDouble, Is.InRange(176d, 180d));
            Assert.That(other.CanReuseContent(restored, Time.timeAsDouble), Is.False);
            Assert.That(medic.Inventory.At(1).InstanceId, Is.EqualTo(spare.InstanceId));
            Assert.That(medic.Inventory.At(1).ReuseReadyAt, Is.Zero);
            Assert.That(actor.MaximumEnergy, Is.EqualTo(maximum + 100));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(mpRate + 1.5));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(healthRate + 3));
            Assert.That(other.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(otherHealthRate));

            double otherMp = other.Energy;
            int otherMax = other.MaximumEnergy;
            Assert.That(command.TransferInventory(medic, recipient, 2, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(1).InstanceId, Is.EqualTo(pack.InstanceId));
            Assert.That(actor.MaximumEnergy, Is.EqualTo(maximum));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(mpRate));
            Assert.That(other.MaximumEnergy, Is.EqualTo(otherMax + 100));
            Assert.That(other.Energy, Is.EqualTo(otherMp));
        }

        [UnityTest]
        public IEnumerator SearchRadarTooltipTracksOwnInstallationsAndContinues()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Search installation status";
            Click("Add Scout (4 max)");
            Click("Add Scout (4 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var scout = command.SquadMembers[0];
            var partner = command.SquadMembers[1];
            var actor = scout.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            var selection = command.GetComponent<UnitSelection>();
            var radar = ClassSkills.ReconRadar;
            scout.Progression.AwardExperience(450);
            Assert.That(scout.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(partner.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            selection.SelectSingle(scout, false);
            yield return new WaitForSecondsRealtime(.15f);
            yield return InspectStatus(0);

            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().Single();
            var placement = layout.terrainZones.Where(zone => zone.floor == 1 && zone.allowsPlacement)
                .Select(zone => new Vector3(zone.bounds.center.x, 0, zone.bounds.center.y))
                .Select(anchor => new[] { anchor, anchor + Vector3.forward * 6, anchor + Vector3.back * 6 })
                .First(points => points.All(point =>
                    encounter.PlacementFloors.CheckPlacement(point, Time.timeAsDouble) == MapPlacementResult.Placed));
            Vector3 first = placement[0], second = placement[1], third = placement[2];
            StandNear(scout, first, 1.1f);
            double initialEnergy = actor.Energy;
            Click("Skill W");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(actor.Energy, Is.EqualTo(initialEnergy));
            Assert.That(Cast(first), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(initialEnergy));
            Assert.That(encounter.ReconRadarStatus(scout, Time.timeAsDouble), Is.EqualTo((0, 0d)));

            StandNear(scout, first, .65f);
            Assert.That(encounter.CanPlaceReconRadar(actor, first), Is.True, "An authored ground footprint is in reach.");
            Assert.That(Cast(first), Is.EqualTo(SkillResult.Applied));
            var firstRadar = encounter.Installations.Single();
            Assert.That(actor.Energy, Is.EqualTo(initialEnergy - 30));
            Assert.That(firstRadar.Health, Is.EqualTo(150));
            Assert.That(firstRadar.RevealRadius, Is.EqualTo(300));
            Assert.That(firstRadar.ExpiresAt - Time.timeAsDouble, Is.EqualTo(120d).Within(.001));
            Assert.That(scout.SkillOrders.Read(radar, Time.timeAsDouble).Seconds, Is.EqualTo(60d).Within(.001));
            yield return InspectStatus(1);

            // Fast-forward this skill's existing recharge in the fixture, without advancing the match.
            scout.SkillOrders.ReduceRemainingCooldown(radar, Time.timeAsDouble, 0);
            Assert.That(scout.Progression.InvestSkill(GrowthSkill.W, 1), Is.EqualTo(InvestmentResult.Applied));
            StandNear(scout, second, .65f);
            Assert.That(Cast(second), Is.EqualTo(SkillResult.Applied));
            var secondRadar = encounter.Installations.Single(row => row != firstRadar);
            Assert.That(secondRadar.RevealRadius, Is.EqualTo(400));
            Assert.That(secondRadar.ExpiresAt - Time.timeAsDouble, Is.EqualTo(130d).Within(.001));
            Assert.That(encounter.ReconRadarStatus(scout, Time.timeAsDouble).NextExpiry,
                Is.EqualTo(firstRadar.ExpiresAt - Time.timeAsDouble).Within(.001));
            StandNear(scout, third, .65f);
            scout.SkillOrders.ReduceRemainingCooldown(radar, Time.timeAsDouble, 0);
            double beforeCap = actor.Energy;
            Assert.That(Cast(third), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(beforeCap));
            Assert.That(scout.SkillOrders.Read(radar, Time.timeAsDouble).Seconds, Is.Zero);
            yield return InspectStatus(2);

            selection.SelectSingle(partner, false);
            StandNear(partner, third, .65f);
            yield return InspectStatus(0);
            Assert.That(Cast(third), Is.EqualTo(SkillResult.Applied));
            yield return InspectStatus(1);
            var firstId = firstRadar.EntityId;
            yield return SaveGeneratorAndReturn(profile, "Search installation status");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Search installation status");
            encounter = command.ActiveEncounter;
            scout = command.SquadMembers[0];
            partner = command.SquadMembers[1];
            input = command.GetComponent<RtsInputController>();
            selection = command.GetComponent<UnitSelection>();
            Assert.That(encounter.Installations.Select(row => row.EntityId.ToString("N")),
                Is.EquivalentTo(saved.entities.installations.Select(row => row.id)));
            Assert.That(encounter.ReconRadarStatus(scout, Time.timeAsDouble).Active, Is.EqualTo(2));
            Assert.That(encounter.ReconRadarStatus(partner, Time.timeAsDouble).Active, Is.EqualTo(1));

            firstRadar = encounter.Installations.Single(row => row.EntityId == firstId);
            Assert.That(firstRadar.ExpiresAt - Time.timeAsDouble,
                Is.EqualTo(saved.entities.installations.Single(row => row.id == firstId.ToString("N")).remaining).Within(.001));
            yield return null;
            selection.SelectSingle(scout, false);
            yield return InspectStatus(2);
            Assert.That(encounter.ReconRadarStatus(scout, firstRadar.ExpiresAt).Active, Is.EqualTo(1));
            encounter.AdvanceInstallations(firstRadar.ExpiresAt, .01f);
            Assert.That(firstRadar.Active, Is.False);
            Assert.That(encounter.PlacementFloors.CheckPlacement(first, Time.timeAsDouble), Is.EqualTo(MapPlacementResult.Placed));
            yield return InspectStatus(1);

            Vector3 near = first + Vector3.back * 12;
            Assert.That(MapRoute.TryGround(MapRoute.Flat(near), out near), Is.True);
            Assert.That(scout.Navigation.Agent.Warp(near + Vector3.right), Is.True);
            var treatment = command.EncyclopediaEquipment.Supplies.treatment;
            var crate = new SupplyCrate(near, treatment, 3.5f);
            ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, crate);
            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(near + Vector3.up * 130, Quaternion.Euler(90, 0, 0));
            var pointer = (Vector2)camera.WorldToScreenPoint(near + Vector3.up * .5f);
            Assert.That(encounter.PickSupply(camera, pointer), Is.SameAs(crate));
            input.IssueWorldMove(pointer);
            yield return null;
            Assert.That(crate.IsEmpty, Is.True);

            SkillResult Cast(Vector3 point)
            {
                Click("Skill W");
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }

            static void StandNear(SquadUnit member, Vector3 point, float offset)
            {
                Assert.That(Map01Probe.TryCalibrationGround(member.Navigation, point + Vector3.right * offset, out var stand), Is.True);
                Assert.That(member.Navigation.Agent.Warp(stand), Is.True);
            }

            static IEnumerator InspectStatus(int count)
            {
                var button = GameObject.Find("Skill W");
                double deadline = Time.realtimeSinceStartupAsDouble + 2;
                while (button == null && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    yield return null;
                    button = GameObject.Find("Skill W");
                }
                Assert.That(button, Is.Not.Null, $"The W slot is visible for the selected owner ({count} active).");
                var events = button.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                events.OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.15f);
                var label = GameObject.Find("Training Tooltip").GetComponent<Text>();
                Assert.That(label.text, Does.Contain(UiText.Get("SkillReconRadarActive", count, 2)));
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height));
                var command = Object.FindFirstObjectByType<UnitCommand>();
                double remaining = command.ActiveEncounter.ReconRadarStatus(command.ActiveSkillUnit, Time.timeAsDouble).NextExpiry;
                if (count == 0) Assert.That(label.text.Split('\n'), Has.Length.EqualTo(3));
                else
                {
                    double seconds = Math.Ceiling(remaining);
                    Assert.That(label.text, Does.Contain(UiText.Get("SkillReconRadarNextExpiry", seconds))
                        .Or.Contain(UiText.Get("SkillReconRadarNextExpiry", seconds + 1)));
                }
                events.OnPointerExit(null);
            }
        }

        [UnityTest]
        public IEnumerator ItemRadarTooltipTracksInvestedRadiusAndRestoredToggle()
        {
            const string team = "Item radar readout";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Add Scout (4 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);
            var scout = command.SquadMembers.Single();
            scout.Progression.AwardExperience(450);
            command.GetComponent<UnitSelection>().SelectSingle(scout, false);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest E");
            Assert.That(scout.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(1));
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            yield return InspectTooltip(250, false);

            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest E");
            Assert.That(scout.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(2));
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            yield return null;
            Click("Skill E");
            Assert.That(scout.GetComponent<Combatant>().ItemRadarActive, Is.True);
            yield return InspectTooltip(300, true);

            yield return SaveGeneratorAndReturn(profile, team);
            (command, _) = ContinueGeneratorSave(profile, team);
            scout = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(scout, false);
            Assert.That(scout.GetComponent<Combatant>().ItemRadarActive, Is.True);
            yield return InspectTooltip(300, true);
            Click("Skill E");
            Assert.That(scout.GetComponent<Combatant>().ItemRadarActive, Is.False);
            yield return InspectTooltip(300, false);

            static IEnumerator InspectTooltip(float radius, bool active)
            {
                yield return new WaitForSecondsRealtime(.15f);
                var slot = GameObject.Find("Skill E");
                Assert.That(slot, Is.Not.Null);
                var trigger = slot.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                trigger.OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.15f);
                var tooltip = GameObject.Find("Training Tooltip").GetComponent<Text>();
                Assert.That(tooltip.text, Is.EqualTo(UiText.Get("SkillItemRadarTooltip",
                    UiText.Get(ClassSkills.ItemRadar.LabelKey), radius,
                    UiText.Get(active ? "SkillRadarOn" : "SkillRadarOff"), UiText.Get("SkillRadarRate", 1d))));
                Assert.That(tooltip.preferredHeight, Is.LessThanOrEqualTo(tooltip.rectTransform.rect.height));
                trigger.OnPointerExit(null);
            }
        }

        [UnityTest]
        public IEnumerator EliteTrainingShowsActualMobilityAndSurvivesMap01Continue()
        {
            float priorDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            try { yield return VerifyEliteTrainingAndContinue(); }
            finally { Time.captureDeltaTime = priorDelta; }
        }

        private IEnumerator VerifyEliteTrainingAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Elite training";
            Click("Add Rifleman (3 max)");
            Click("Add Scout (4 max)");
            Click("Add Medic (2 max)");
            Click("Leader 3");
            Click("Start combat");
            yield return null;
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);

            var rifleman = command.SquadMembers[0];
            var scout = command.SquadMembers[1];
            var medic = command.SquadMembers[2];
            var trained = rifleman.GetComponent<Combatant>();
            var observer = scout.GetComponent<Combatant>();
            float riflemanSpeed = trained.WalkSpeed, scoutSpeed = observer.WalkSpeed;
            float staminaCapacity = rifleman.Navigation.StaminaCapacity;
            float scoutCapacity = scout.Navigation.StaminaCapacity;
            float medicCapacity = medic.Navigation.StaminaCapacity;
            Assert.That(staminaCapacity, Is.EqualTo(100));
            Vector3 start = new(-1050, 0, -1200);
            Assert.That(rifleman.Navigation.Agent.Warp(start), Is.True);
            Assert.That(scout.Navigation.Agent.Warp(start + Vector3.right * 8), Is.True);
            Inspect(rifleman);
            Click("Growth AP Tab");
            AssertMobility(rifleman, riflemanSpeed);
            command.ToggleSprintSelected();
            Vector3 firstGoal = start + Vector3.forward * 50;
            MoveThroughWorld(firstGoal);
            float sprintDeadline = Time.realtimeSinceStartup + 5;
            while (rifleman.Navigation.CheckpointStamina > staminaCapacity - 5 && Time.realtimeSinceStartup < sprintDeadline)
                yield return null;
            Assert.That(rifleman.Navigation.IsSprinting, Is.True);
            Assert.That(rifleman.Navigation.CheckpointStamina, Is.LessThanOrEqualTo(staminaCapacity - 5));
            command.Issue(Order.Stop);
            rifleman.Navigation.CancelSprint();

            rifleman.Progression.AwardExperience(450);
            Click("Growth SP Tab");
            Click("Invest Training");
            Click("Invest Training");
            Assert.That(rifleman.Navigation.StaminaCapacity, Is.EqualTo(staminaCapacity));
            Assert.That(trained.WalkSpeed, Is.EqualTo(riflemanSpeed));
            AssertTraining("GrowthEliteNext");
            float current = rifleman.Navigation.CheckpointStamina;
            Click("Invest Training");
            Assert.That(rifleman.Navigation.CheckpointStamina, Is.EqualTo(current));
            Assert.That(rifleman.Navigation.StaminaCapacity, Is.EqualTo(staminaCapacity + 20));
            Assert.That(trained.WalkSpeed, Is.EqualTo(riflemanSpeed + 1).Within(.001));
            AssertTraining("GrowthEliteActive");
            Click("Invest Training");
            Assert.That(rifleman.Navigation.StaminaCapacity, Is.EqualTo(staminaCapacity + 20));
            Assert.That(trained.WalkSpeed, Is.EqualTo(riflemanSpeed + 1).Within(.001));

            var lightArmor = new ItemInstance(InventoryCatalog.Light);
            Assert.That(rifleman.Inventory.TryEquip(lightArmor, out _), Is.True);
            Assert.That(trained.WalkSpeed, Is.EqualTo(riflemanSpeed + 2).Within(.001));
            Assert.That(rifleman.Navigation.StaminaCapacity, Is.EqualTo(staminaCapacity + 20));
            Click("Growth AP Tab");
            AssertMobility(rifleman, riflemanSpeed + 2);
            if (UiText.KoreanAvailable)
            {
                var original = UiText.PreferredLanguage;
                try
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    AssertMobility(rifleman, riflemanSpeed + 2);
                    Click("Growth SP Tab");
                    AssertTraining("GrowthEliteActive");
                }
                finally { UiText.SetLanguage(original, persist: false); }
            }

            Inspect(scout);
            scout.Progression.AwardExperience(450);
            Click("Growth SP Tab");
            Click("Invest Training");
            Click("Invest Training");
            Click("Invest Training");
            Assert.That(observer.WalkSpeed, Is.EqualTo(scoutSpeed));
            Assert.That(scout.Navigation.StaminaCapacity, Is.EqualTo(scoutCapacity));
            AssertTraining("GrowthEliteNext");
            Click("Invest Training");
            Assert.That(observer.WalkSpeed, Is.EqualTo(scoutSpeed + 1).Within(.001));
            Assert.That(scout.Navigation.StaminaCapacity, Is.EqualTo(scoutCapacity + 20));
            AssertTraining("GrowthEliteActive");
            Assert.That(medic.Progression.SkillRank(GrowthSkill.Training), Is.Zero);
            Assert.That(medic.Navigation.StaminaCapacity, Is.EqualTo(medicCapacity));

            Inspect(rifleman);
            Click("Growth AP Tab");
            Assert.That(rifleman.Navigation.Agent.Warp(start), Is.True);
            Vector3 destination = start + Vector3.forward * 40;
            MoveThroughWorld(destination);
            float walkDeadline = Time.realtimeSinceStartup + 5;
            while (rifleman.Navigation.Agent.velocity.sqrMagnitude < 1 && Time.realtimeSinceStartup < walkDeadline)
                yield return null;
            float expectedSpeed = trained.WalkSpeedIntoWind(trained.WalkSpeed, Vector3.forward);
            Assert.That(rifleman.Navigation.Agent.velocity.magnitude, Is.EqualTo(expectedSpeed).Within(.15f));
            Assert.That(rifleman.Navigation.HasDestination, Is.True);

            yield return SaveGeneratorAndReturn(profile, "Elite passage");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Elite passage");
            rifleman = command.SquadMembers[0];
            scout = command.SquadMembers[1];
            medic = command.SquadMembers[2];
            Assert.That(rifleman.Navigation.CheckpointStamina, Is.EqualTo(saved.squad.members[0].stamina).Within(.001));
            Assert.That(scout.Navigation.CheckpointStamina, Is.EqualTo(saved.squad.members[1].stamina).Within(.001));
            Assert.That(rifleman.Navigation.StaminaCapacity, Is.EqualTo(staminaCapacity + 20));
            Assert.That(scout.Navigation.StaminaCapacity, Is.EqualTo(scoutCapacity + 20));
            Assert.That(medic.Navigation.StaminaCapacity, Is.EqualTo(medicCapacity));
            Assert.That(rifleman.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(lightArmor.InstanceId));
            Assert.That(rifleman.GetComponent<Combatant>().WalkSpeed, Is.EqualTo(riflemanSpeed + 2).Within(.001));
            Assert.That(rifleman.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
            Assert.That(scout.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(4));
            Assert.That(medic.Progression.SkillRank(GrowthSkill.Training), Is.Zero);
            Assert.That(rifleman.Navigation.HasDestination, Is.True);
            float arrivalDeadline = Time.realtimeSinceStartup + 6;
            while (Vector3.Distance(rifleman.transform.position, destination) > .7f && Time.realtimeSinceStartup < arrivalDeadline)
                yield return null;
            Assert.That(Vector3.Distance(rifleman.transform.position, destination), Is.LessThanOrEqualTo(.7f));
            Inspect(rifleman);
            Click("Growth AP Tab");
            AssertMobility(rifleman, riflemanSpeed + 2);

            void Inspect(SquadUnit unit)
            {
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                if (GameObject.Find("Unit Growth") == null)
                    Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
            }

            void MoveThroughWorld(Vector3 point)
            {
                var camera = Camera.main;
                camera.transform.SetPositionAndRotation(point + Vector3.up * 135, Quaternion.Euler(90, 0, 0));
                Canvas.ForceUpdateCanvases();
                command.GetComponent<RtsInputController>().IssueWorldMove(camera.WorldToScreenPoint(point));
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            }

            static void AssertMobility(SquadUnit unit, float speed)
            {
                var label = GameObject.Find("Growth Mobility").GetComponent<Text>();
                string values = UiText.Get("GrowthChange", UiText.Get("GrowthMobilityValue", speed),
                    UiText.Get("GrowthMobilityValue", speed + .5f));
                Assert.That(label.text, Does.Contain(UiText.Get("GrowthMobilityStamina", values,
                    unit.Navigation.CheckpointStamina, unit.Navigation.StaminaCapacity)));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width));
            }

            static void AssertTraining(string key)
            {
                var label = GameObject.Find("Growth Training").GetComponent<Text>();
                Assert.That(label.text, Does.Contain(UiText.Get(key, 20, .1f)));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width));
            }
        }

        [UnityTest]
        public IEnumerator RiflemanRPreviewsCreatureSelectionWithoutSpendingAndRestoresInvestment()
        {
            const string team = "Rifleman R resource preview";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Add Rifleman (3 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
            Assert.That(input.AimingSkill, Is.False);

            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            for (int i = 0; i < 4; i++) Click("Invest R");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(4));
            yield return new WaitForSecondsRealtime(.15f);
            var skill = command.ActiveDefinition(GrowthSkill.R);
            var trigger = GameObject.Find("Skill R").GetComponent<UnityEngine.EventSystems.EventTrigger>();
            trigger.OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(.15f);
            var tooltip = GameObject.Find("Training Tooltip").GetComponent<Text>();
            int reserve = unit.Inventory.ReserveCount;
            Assert.That(tooltip.text, Is.EqualTo(UiText.Get("SkillRifleFocusTooltip", UiText.Get(skill.LabelKey),
                actor.AttackRange, 80, 90, 2, reserve)));
            Assert.That(tooltip.preferredHeight, Is.LessThanOrEqualTo(tooltip.rectTransform.rect.height));
            trigger.OnPointerExit(null);

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
            var creature = encounter.SpawnMonster(origin + Vector3.forward * 16, "titan");
            Assert.That(creature, Is.Not.Null);
            creature.SetOrder(Order.Stop);
            var originalPoint = creature.transform.position;
            var agent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
            double hp = creature.Health, mp = actor.Energy;

            Click("Skill R");
            Assert.That(input.PreviewingRifleFocus, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Cancelled));
            Assert.That(input.AimingSkill, Is.False);
            agent.updatePosition = false;
            try
            {
                Assert.That(PreviewAt(actor.AttackRange + .25f), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(PreviewAt(actor.AttackRange), Is.EqualTo(SkillResult.Unsupported));
                Assert.That(creature.Health, Is.EqualTo(hp));
            }
            finally
            {
                creature.transform.position = originalPoint;
                agent.updatePosition = true;
            }
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(unit.Inventory.ReserveCount, Is.EqualTo(reserve));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            unit = command.SquadMembers.Single();
            var member = saved.squad.members.Single();
            Assert.That(member.skills.Any(record => record.id == skill.Id), Is.False);
            Assert.That(member.deferred, Is.Empty);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(4));
            Assert.That(unit.Inventory.ReserveCount, Is.EqualTo(reserve));
            Assert.That(unit.GetComponent<Combatant>().Energy, Is.EqualTo(mp));

            SkillResult PreviewAt(float distance)
            {
                creature.transform.position = actor.transform.position + Vector3.forward * distance;
                encounter.FlareVision.Add(creature.transform.position, Time.timeAsDouble,
                    new VisionSettings.FlareSettings { radius = 5, durationSeconds = 20 }, planar: true);
                Click("Skill R");
                Assert.That(input.PreviewingRifleFocus, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(default, monster: creature));
            }
        }

        [UnityTest]
        public IEnumerator JavelinWAppliesOnlyToRegularAirCreaturesAndRestoresCooldown()
        {
            const string team = "Javelin flying category";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            if (GameObject.Find("Unlock javelin")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock javelin");
            Click("Add Javelin (4 max)");
            if (GameObject.Find("Unlock engineer")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock engineer");
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers[0];
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest Q");
            Click("Invest Q");
            Click("Invest W");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            yield return new WaitForSecondsRealtime(.15f);

            var trigger = GameObject.Find("Skill W").GetComponent<UnityEngine.EventSystems.EventTrigger>();
            trigger.OnPointerEnter(null);
            yield return new WaitForSecondsRealtime(.15f);
            var tooltip = GameObject.Find("Training Tooltip").GetComponent<Text>();
            var skill = ClassSkills.JavelinAirAreaStatus;
            Assert.That(tooltip.text, Is.EqualTo(UiText.Get("SkillJavelinAirAreaTooltip",
                UiText.Get(skill.LabelKey), 60, 1375, 40, 30, 600)));
            Assert.That(tooltip.preferredHeight, Is.LessThanOrEqualTo(tooltip.rectTransform.rect.height));
            trigger.OnPointerExit(null);

            var input = command.GetComponent<RtsInputController>();
            var actor = unit.GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            var engineer = command.SquadMembers[1];
            engineer.Progression.AwardExperience(100000);
            Assert.That(engineer.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
            var center = unit.transform.position + Vector3.forward * 600;
            Assert.That(encounter.PlacementFloors.TryResolveAreaFloor(center, out _), Is.True);

            var (wave, _) = SpawnRegularWaveFixture(command, "abyss-worm");
            var population = encounter.Actors.Where(creature => creature.Enemy && creature.Alive && creature.SpawnWave == wave).ToArray();
            var flyers = population.Where(creature => creature.Monster.Id == "flying-experiment").Take(2).ToArray();
            Assert.That(flyers.Length, Is.EqualTo(2));
            var edge = flyers[0];
            var outside = flyers[1];
            MoveAnchor(edge, center + Vector3.right * 60);
            MoveAnchor(outside, center + Vector3.right * 60.25f);
            var worm = population.First(creature => creature.Monster.Id == "abyss-worm");
            MoveAnchor(worm, center + Vector3.right * 10);

            Assert.That(MapRoute.TryGround(MapRoute.Flat(center), out var ground), Is.True);
            var groundCreature = encounter.SpawnMonster(ground, "titan");
            Assert.That(groundCreature, Is.Not.Null);
            groundCreature.SetOrder(Order.Stop);
            var neutral = encounter.SpawnNeutralCreature("flying-experiment", center, SandboxCreatureCheckpoint.PreviewOffset);
            Assert.That(neutral, Is.Not.Null);
            var repair = encounter.RegisterRepairCompanion(engineer, center, RepairCompanion.MaximumEnergy);
            Assert.That(repair, Is.Not.Null);

            double energy = actor.Energy, edgeHealth = edge.Health, outsideHealth = outside.Health;
            double wormHealth = worm.Health, groundHealth = groundCreature.Health, neutralHealth = neutral.Health, repairHealth = repair.Health;
            Click("Skill W");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(Cast(center + Vector3.forward * .25f), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(edge.Health, Is.EqualTo(edgeHealth));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(actor.TrySpendEnergy(energy), Is.True);
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Energy));
            Assert.That(edge.Health, Is.EqualTo(edgeHealth));
            actor.ReceiveInstallationEnergy(energy);

            Assert.That(Cast(center), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(energy - 40));
            Assert.That(edge.Health, Is.EqualTo(edgeHealth - 1375).Within(.001));
            Assert.That(outside.Health, Is.EqualTo(outsideHealth));
            Assert.That(worm.Health, Is.EqualTo(wormHealth));
            Assert.That(groundCreature.Health, Is.EqualTo(groundHealth));
            Assert.That(neutral.Health, Is.EqualTo(neutralHealth));
            Assert.That(repair.Health, Is.EqualTo(repairHealth));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.001));
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Cooldown));

            var edgeId = edge.WorldEntityId;
            var outsideId = outside.WorldEntityId;
            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers[0];
            var member = saved.squad.members[0];
            Assert.That(member.deferred, Is.Empty);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            Assert.That(unit.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(2));
            Assert.That(unit.GetComponent<Combatant>().Energy, Is.EqualTo(member.energy));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds,
                Is.EqualTo(member.skills.Single(row => row.id == skill.Id).remaining).Within(.001));
            unit.SkillOrders.Advance(Time.timeAsDouble + 30);
            Assert.That(encounter.Actors.Single(creature => creature.WorldEntityId == edgeId).Health,
                Is.EqualTo(edgeHealth - 1375).Within(.001));
            Assert.That(encounter.Actors.Single(creature => creature.WorldEntityId == outsideId).Health, Is.EqualTo(outsideHealth));

            void MoveAnchor(Combatant creature, Vector3 point)
            {
                var movement = creature.GetComponent<CreatureNavigation>();
                var state = movement.Snapshot;
                state.anchor = point;
                movement.RestoreDirectMovement(state);
            }

            SkillResult Cast(Vector3 point)
            {
                input.PressSkill(GrowthSkill.W, append: false);
                if (!input.AimingSkill) return input.SkillInputResult;
                return input.SubmitAimedSkill(new SkillTarget(point));
            }
        }

        [UnityTest]
        public IEnumerator JavelinEAppliesCategoryBonusAtBoundaryAndRestoresState() =>
            CheckJavelinArea(GrowthSkill.E, 600, 60, 40, 5500);

        [UnityTest]
        public IEnumerator JavelinRAppliesCategoryBonusAtBoundaryAndRestoresState() =>
            CheckJavelinArea(GrowthSkill.R, 900, 15, 90, 8800);

        private IEnumerator CheckJavelinArea(GrowthSkill slot, float range, float radius, int cost, int result)
        {
            string team = "Javelin area and passive " + slot;
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            if (GameObject.Find("Unlock javelin")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock javelin");
            Click("Add Javelin (4 max)");
            Click("Leader 1");
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            unit.Progression.AwardExperience(100000);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(GameObject.Find("Growth Q").GetComponent<Text>().text,
                Does.Contain(UiText.Get("GrowthEffectActive", 0)).And.Contain(UiText.Get("GrowthEffectPreviewNext", 5)));
            Click("Invest Q");
            Click("Invest Q");
            Assert.That(unit.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(2));
            Assert.That(GameObject.Find("Growth Q").GetComponent<Text>().text,
                Does.Contain(UiText.Get("GrowthEffectActive", 10)).And.Contain(UiText.Get("GrowthEffectPreviewNext", 15)));
            for (int rank = 0; rank < 4; rank++) Click("Invest " + slot);
            Assert.That(unit.Progression.SkillRank(slot), Is.EqualTo(4));
            Assert.That(hud.ToggleSkillInvestment(), Is.True);

            var encounter = command.ActiveEncounter;
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            var skill = command.ActiveDefinition(slot);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
            var center = unit.transform.position + Vector3.forward * range;
            Assert.That(encounter.PlacementFloors.TryResolveAreaFloor(center, out _), Is.True);
            var edge = SpawnStill(center + Vector3.right * radius);
            var outside = SpawnStill(center + Vector3.right * (radius + .25f));
            var edgeId = edge.WorldEntityId;
            var outsideId = outside.WorldEntityId;
            double edgeHP = edge.Health, outsideHP = outside.Health;
            yield return new WaitForSecondsRealtime(.15f);
            double mp = actor.Energy;

            Click("Skill " + slot);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(Cast(center + Vector3.forward * .25f), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(Cast(unit.transform.position + Vector3.up * 20), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(edge.Health, Is.EqualTo(edgeHP));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(actor.TrySpendEnergy(mp), Is.True);
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Energy));
            Assert.That(edge.Health, Is.EqualTo(edgeHP));
            actor.ReceiveInstallationEnergy(mp);

            Assert.That(Cast(center), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(mp - cost));
            Assert.That(edge.Health, Is.EqualTo(edgeHP - result).Within(.001));
            Assert.That(outside.Health, Is.EqualTo(outsideHP));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(30).Within(.001));
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Cooldown));

            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            edge = encounter.Actors.Single(row => row.WorldEntityId == edgeId);
            outside = encounter.Actors.Single(row => row.WorldEntityId == outsideId);
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            var member = saved.squad.members.Single();
            Assert.That(member.deferred, Is.Empty);
            Assert.That(actor.Energy, Is.EqualTo(member.energy));
            Assert.That(unit.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(2));
            Assert.That(unit.Progression.SkillRank(slot), Is.EqualTo(4));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds,
                Is.EqualTo(member.skills.Single(row => row.id == skill.Id).remaining).Within(.001));
            unit.SkillOrders.Advance(Time.timeAsDouble + 30);
            Assert.That(edge.Health, Is.EqualTo(edgeHP - result).Within(.001));
            Assert.That(outside.Health, Is.EqualTo(outsideHP));

            Combatant SpawnStill(Vector3 point)
            {
                var creature = encounter.SpawnMonster(point, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            SkillResult Cast(Vector3 point)
            {
                input.PressSkill(slot, append: false);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }
        }

        [UnityTest]
        public IEnumerator SniperEModePickerUsesGenericSlowAndRestoresState()
        {
            const string team = "Sniper selectable status mode";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            if (GameObject.Find("Unlock sniper")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock sniper");
            Click("Add Sniper (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
            Assert.That(actor.SniperMode, Is.EqualTo(SniperSpecialMode.Off));
            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest E");
            Click("Invest R");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            yield return new WaitForSecondsRealtime(.15f);

            Click("Skill E");
            Assert.That(input.ChoosingSniperMode, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(actor.SniperMode, Is.EqualTo(SniperSpecialMode.Off));
            double mp = actor.Energy;
            Click("Skill E");
            yield return new WaitForSecondsRealtime(.15f);
            Click("Sniper Mode Slow");
            Assert.That(actor.SniperMode, Is.EqualTo(SniperSpecialMode.Slow));
            Assert.That(actor.Energy, Is.EqualTo(mp));

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
            var monster = encounter.SpawnMonster(origin + Vector3.forward * 16, "titan");
            Assert.That(monster, Is.Not.Null);
            monster.SetOrder(Order.Stop);
            encounter.FlareVision.Add(monster.transform.position, Time.timeAsDouble,
                new VisionSettings.FlareSettings { radius = 5, durationSeconds = 40 }, planar: true);
            var id = monster.WorldEntityId;
            double hp = monster.Health;
            Assert.That(actor.TryApplySniperModeResult(monster, 0), Is.False);
            Assert.That(actor.TryApplySniperModeResult(monster, -1), Is.False);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, monster: monster)), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(mp - 35));
            Assert.That(monster.Health, Is.EqualTo(hp - 4000));
            yield return SaveGeneratorAndReturn(profile, team);

            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            encounter = command.ActiveEncounter;
            monster = encounter.Actors.Single(row => row.WorldEntityId == id);
            var monsterSave = saved.entities.monsters.Single(row => row.id == id.ToString("N"));
            Assert.That(monsterSave.suppressionFraction, Is.EqualTo(.10f));
            Assert.That(monsterSave.suppression, Is.GreaterThan(0).And.LessThanOrEqualTo(3));
            double now = Time.timeAsDouble;
            Assert.That(monster.CaptureMonster(now, monsterSave.floor).suppressionFraction, Is.EqualTo(.10f));
            Assert.That(monster.CaptureMonster(now + 3.01, monsterSave.floor).suppressionFraction, Is.Zero);
            Assert.That(actor.SniperMode, Is.EqualTo(SniperSpecialMode.Slow));
            Assert.That(actor.Energy, Is.EqualTo(saved.squad.members.Single().energy));
            Assert.That(monster.Health, Is.EqualTo(hp - 4000));
            Assert.That(actor.TrySpendEnergy(actor.Energy - 4), Is.True);
            Assert.That(actor.TryApplySniperModeResult(monster, 100), Is.False);
            Assert.That(actor.Energy, Is.EqualTo(4));

            actor.ReceiveInstallationEnergy(10);
            yield return new WaitForSeconds(.15f);
            mp = actor.Energy;
            input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            foreach (var mode in new[] { SniperSpecialMode.Secondary, SniperSpecialMode.Area, SniperSpecialMode.Off })
            {
                input.PressSkill(GrowthSkill.E, append: false);
                Assert.That(input.ChoosingSniperMode, Is.True, $"Mode {mode}: {input.SkillInputResult}");
                input.ChooseSniperMode(mode);
                Assert.That(actor.SniperMode, Is.EqualTo(mode));
                Assert.That(actor.TryApplySniperModeResult(monster, 100), Is.False);
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(monster.Health, Is.EqualTo(hp - 4000));
            }
        }

        [UnityTest]
        public IEnumerator SniperRUsesVirtualFocusChargesAndRestoresTheUseLock()
        {
            const string team = "Sniper focused status";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            if (GameObject.Find("Unlock sniper")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock sniper");
            Click("Add Sniper (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var skill = ClassSkills.SniperFocusedStatus;
            Assert.That(command.ActiveDefinition(GrowthSkill.R), Is.SameAs(skill));
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));

            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest R");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(1));
            float baseRange = actor.AttackRange;
            var rangePart = new ItemInstance(InventoryCatalog.FindPickup("optic.basic"));
            Assert.That(unit.Inventory.TryStore(rangePart), Is.True);
            Assert.That(command.MoveInventory(unit, 0, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.Treating));
            unit.Inventory.AdvanceUse(actor, Time.timeAsDouble + 1.1);
            float modifiedRange = actor.AttackRange;
            Assert.That(modifiedRange, Is.GreaterThan(baseRange));

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
            var first = SpawnStill(origin + Vector3.forward * 16);
            var second = SpawnStill(origin + Vector3.forward * 24);
            var hidden = SpawnStill(origin + Vector3.forward * 400);
            Assert.That(encounter.IsSpotted(hidden), Is.False);
            Reveal(first);
            Reveal(second);
            var firstId = first.WorldEntityId;
            var secondId = second.WorldEntityId;
            double firstHP = first.Health, secondHP = second.Health, mp = actor.Energy;
            var initial = unit.SkillOrders.Read(skill, Time.timeAsDouble);
            Assert.That((initial.Charges, initial.Maximum, initial.Energy), Is.EqualTo((4, 4, 30)));

            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(Cast(hidden), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(4));
            Assert.That(actor.TrySpendEnergy(mp), Is.True);
            Assert.That(Cast(first), Is.EqualTo(SkillResult.Energy));
            Assert.That(first.Health, Is.EqualTo(firstHP));
            actor.ReceiveInstallationEnergy(mp);

            var camera = Camera.main;
            var point = first.transform.position + Vector3.up;
            camera.transform.SetPositionAndRotation(point + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            Physics.SyncTransforms();
            input.PressSkill(GrowthSkill.R, append: false);
            input.ConfirmAimedSkill(camera.WorldToScreenPoint(point));
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
            Assert.That(first.Health, Is.EqualTo(firstHP - 4000));
            Assert.That(actor.Energy, Is.EqualTo(mp - 30));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(3));
            Assert.That(Cast(second), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(second.Health, Is.EqualTo(secondHP));
            Assert.That(actor.Energy, Is.EqualTo(mp - 30));

            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            input = command.GetComponent<RtsInputController>();
            first = encounter.Actors.Single(row => row.WorldEntityId == firstId);
            second = encounter.Actors.Single(row => row.WorldEntityId == secondId);
            var row = saved.squad.members.Single();
            var savedCharge = row.skills.Single(x => x.id == skill.Id);
            Assert.That(row.deferred, Is.Empty);
            Assert.That(savedCharge.useLockRemaining, Is.EqualTo(.1).Within(.001));
            Assert.That(actor.AttackRange, Is.EqualTo(modifiedRange));
            Assert.That(actor.Energy, Is.EqualTo(row.energy));
            Assert.That(first.Health, Is.EqualTo(firstHP - 4000));
            Assert.That(second.Health, Is.EqualTo(secondHP));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Cooldown));
            yield return new WaitForSeconds(.15f);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Reveal(second);
            Assert.That(Cast(second), Is.EqualTo(SkillResult.Applied));
            Assert.That(second.Health, Is.EqualTo(secondHP - 4000));
            Assert.That(first.Health, Is.EqualTo(firstHP - 4000));
            double now = Time.timeAsDouble;
            var recharge = unit.SkillOrders.Read(skill, now);
            Assert.That(recharge.Charges, Is.EqualTo(2));
            Assert.That(unit.SkillOrders.Read(skill, now + recharge.Seconds - .001).Charges, Is.EqualTo(2));
            Assert.That(unit.SkillOrders.Read(skill, now + recharge.Seconds + .001).Charges, Is.EqualTo(3));
            Assert.That(unit.SkillOrders.Read(skill, now + recharge.Seconds + 40.001).Charges, Is.EqualTo(4));

            yield return new WaitForSeconds(.15f);
            var creature = SpawnStill(origin + Vector3.forward * 32);
            var originalPoint = creature.transform.position;
            var agent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
            agent.updatePosition = false;
            double boundaryMp = actor.Energy;
            int boundaryCharges = unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges;
            double boundaryHP = creature.Health;
            try
            {
                PositionForRange(modifiedRange + .25f);
                Assert.That(Cast(creature), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(boundaryMp));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(boundaryCharges));
                Assert.That(creature.Health, Is.EqualTo(boundaryHP));

                PositionForRange(modifiedRange);
                Assert.That(Vector3.Distance(actor.transform.position, creature.transform.position), Is.EqualTo(modifiedRange));
                Assert.That(Cast(creature), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(boundaryMp - 30));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(boundaryCharges - 1));
                Assert.That(creature.Health, Is.EqualTo(boundaryHP - 4000));
            }
            finally
            {
                creature.transform.position = originalPoint;
                agent.updatePosition = true;
            }

            void PositionForRange(float distance)
            {
                creature.transform.position = actor.transform.position + Vector3.forward * distance;
                Reveal(creature);
                Assert.That(encounter.IsSpotted(creature), Is.True);
            }

            Combatant SpawnStill(Vector3 position)
            {
                var creature = encounter.SpawnMonster(position, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            void Reveal(Combatant creature) => encounter.FlareVision.Add(creature.transform.position, Time.timeAsDouble,
                new VisionSettings.FlareSettings { radius = 5, durationSeconds = 40 }, planar: true);

            SkillResult Cast(Combatant creature)
            {
                input.PressSkill(GrowthSkill.R, append: false);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(default, monster: creature));
            }
        }

        [UnityTest]
        public IEnumerator SniperVulnerabilityUsesMonsterSelectionAndRestoresStateAndReservation()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Sniper vulnerability";
            if (GameObject.Find("Unlock sniper")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock sniper");
            Click("Add Sniper (4 max)");
            Click("Add Sniper (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var member = command.SquadMembers[0];
            var actor = member.GetComponent<Combatant>();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            var input = command.GetComponent<RtsInputController>();
            var skill = command.ActiveDefinition(GrowthSkill.W);
            Assert.That(skill, Is.SameAs(ClassSkills.SniperVulnerability));
            var second = command.SquadMembers[1];
            second.Progression.AwardExperience(1000);
            Assert.That(second.GetComponent<Combatant>().InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
            member.Progression.AwardExperience(10000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest W");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            for (int i = 1; i < 4; i++)
                Assert.That(actor.InvestSkill(GrowthSkill.W, i), Is.EqualTo(InvestmentResult.Applied));

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(member.Navigation.Agent.Warp(origin), Is.True);
            var marked = SpawnStillCreature(origin + Vector3.forward * 16);
            var other = SpawnStillCreature(origin + Vector3.forward * 24);
            var markedId = marked.WorldEntityId;
            var otherId = other.WorldEntityId;
            double energy = actor.Energy;

            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(Cast(actor), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(actor.TrySpendEnergy(energy), Is.True);
            Assert.That(Cast(marked), Is.EqualTo(SkillResult.Energy));
            actor.ReceiveInstallationEnergy(energy);

            encounter.FlareVision.Add(marked.transform.position, Time.timeAsDouble,
                new VisionSettings.FlareSettings { radius = 5, durationSeconds = 40 }, planar: true);
            Assert.That(encounter.IsSpotted(marked), Is.True);
            var boundary = marked.transform.position + Vector3.right * 600;
            Assert.That(member.Navigation.Agent.Warp(boundary + Vector3.right * .25f), Is.True);
            Assert.That(Cast(marked), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.None));
            Assert.That(member.Navigation.Agent.Warp(boundary), Is.True);
            Assert.That(Vector3.Distance(member.transform.position, marked.transform.position), Is.EqualTo(600).Within(.001));

            var camera = Camera.main;
            var anchor = marked.transform.position + Vector3.up;
            camera.transform.SetPositionAndRotation(anchor + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            Physics.SyncTransforms();
            input.PressSkill(GrowthSkill.W, append: false);
            input.ConfirmAimedSkill(camera.WorldToScreenPoint(anchor));
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(energy - 50));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(60).Within(.01));
            Assert.That(Cast(other), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(member.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(second.Navigation.Agent.Warp(origin + Vector3.right * 3), Is.True);
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 16;
                yield return new WaitForSeconds(10);
            }
            finally { Time.timeScale = scale; }
            command.GetComponent<UnitSelection>().SelectSingle(second, false);
            Assert.That(Cast(marked), Is.EqualTo(SkillResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            CheckHealthChange(marked, 130);
            CheckHealthChange(other, 100);

            command.QueueSelectedMove(origin + Vector3.back * 20);
            input.PressSkill(GrowthSkill.W, append: true);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(default, monster: other), append: true), Is.Not.EqualTo(SkillResult.Applied));
            Assert.That(member.SkillOrders.CaptureDeferred(Time.timeAsDouble).Last().targetWorld, Is.EqualTo(otherId.ToString("N")));
            const string saveName = "Sniper creature state";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            member = command.SquadMembers[0];
            Assert.That(member.SkillOrders.CaptureDeferred(Time.timeAsDouble).Last().targetWorld, Is.EqualTo(otherId.ToString("N")));
            Assert.That(command.CancelSelectedSkills(), Is.True);
            var restored = encounter.Actors.Single(creature => creature.WorldEntityId == markedId);
            var record = saved.entities.monsters.Single(creature => creature.id == markedId.ToString("N"));
            Assert.That(record.vulnerability, Is.EqualTo(.30));
            Assert.That(record.vulnerabilityRemaining, Is.GreaterThan(28).And.LessThanOrEqualTo(30));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Cooldown));
            CheckHealthChange(restored, 130);
            try
            {
                Time.timeScale = 20;
                yield return new WaitForSeconds(21);
                CheckHealthChange(restored, 130);
                yield return new WaitForSeconds(10);
            }
            finally { Time.timeScale = scale; }
            CheckHealthChange(restored, 100);

            Combatant SpawnStillCreature(Vector3 point)
            {
                var creature = encounter.SpawnMonster(point, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            SkillResult Cast(Combatant creature)
            {
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(default, monster: creature));
            }

            static void CheckHealthChange(Combatant creature, double expected)
            {
                double health = creature.Health;
                creature.ReceiveDirectHealthDamage(100);
                Assert.That(health - creature.Health, Is.EqualTo(expected).Within(.001));
            }
        }

        [UnityTest]
        public IEnumerator RifleWAppliesOneOrdinaryAreaStatusAndRestoresWithoutRepeating()
        {
            const string team = "Rifle W area state";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Add Rifleman (3 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var skill = ClassSkills.RifleAreaStatus;
            Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.SameAs(skill));
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));

            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest W");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            for (int rank = 1; rank < 4; rank++)
                Assert.That(actor.InvestSkill(GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1160), out var center), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(center + Vector3.back * 4), Is.True);
            var near = SpawnStill(center + Vector3.forward * 14.9f);
            var far = SpawnStill(center + Vector3.forward * 15.1f);
            var nearId = near.WorldEntityId;
            var farId = far.WorldEntityId;
            double initialNear = near.Health, initialFar = far.Health, ownHP = actor.Health, mp = actor.Energy;

            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(Cast(center + Vector3.up * 20), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(near.Health, Is.EqualTo(initialNear));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(actor.TrySpendEnergy(mp), Is.True);
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Energy));
            Assert.That(near.Health, Is.EqualTo(initialNear));
            actor.ReceiveInstallationEnergy(mp);

            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(center + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            Physics.SyncTransforms();
            input.PressSkill(GrowthSkill.W, append: false);
            input.ConfirmAimedSkill(camera.WorldToScreenPoint(center));
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(mp - 90));
            Assert.That(near.Health, Is.EqualTo(initialNear - 800));
            Assert.That(far.Health, Is.EqualTo(initialFar));
            Assert.That(actor.Health, Is.EqualTo(ownHP));
            Assert.That(unit.SkillOrders.Pending, Is.Zero);
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(25).Within(.001));
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(near.Health, Is.EqualTo(initialNear - 800));
            Assert.That(actor.Energy, Is.EqualTo(mp - 90));

            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            near = encounter.Actors.Single(row => row.WorldEntityId == nearId);
            far = encounter.Actors.Single(row => row.WorldEntityId == farId);
            var member = saved.squad.members.Single();
            Assert.That(member.deferred, Is.Empty);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(4));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds,
                Is.EqualTo(member.skills.Single(row => row.id == skill.Id).remaining).Within(.001));
            unit.SkillOrders.Advance(Time.timeAsDouble + 30);
            Assert.That(near.Health, Is.EqualTo(initialNear - 800));
            Assert.That(far.Health, Is.EqualTo(initialFar));
            Assert.That(actor.Energy, Is.EqualTo(member.energy));

            Combatant SpawnStill(Vector3 position)
            {
                var creature = encounter.SpawnMonster(position, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            SkillResult Cast(Vector3 point)
            {
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }
        }

        [UnityTest]
        public IEnumerator MachineWUsesOrdinaryToggleAndConsumesOnlyResolvedVirtualResults()
        {
            const string team = "Machine W virtual status";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Unlock machine-gunner");
            Click("Add Machine Gunner (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var skill = ClassSkills.MachineIncendiary;
            Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.SameAs(skill));
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));

            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest W");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1160), out var point), Is.True);
            var primary = SpawnStill(point);
            var neighbor = SpawnStill(point + Vector3.right * .8f);
            var chainOnly = SpawnStill(point + Vector3.right * 1.5f);
            var primaryId = primary.WorldEntityId;
            var neighborId = neighbor.WorldEntityId;
            double primaryHP = primary.Health, neighborHP = neighbor.Health, chainHP = chainOnly.Health;
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, 100), Is.Zero);

            yield return new WaitForSecondsRealtime(.15f);
            double mp = actor.Energy;
            Click("Skill W");
            Assert.That(actor.MachineSecondaryHealthActive, Is.True);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
            actor.AdvanceClassSkills(Time.timeAsDouble, 2);
            Assert.That(actor.Energy, Is.EqualTo(mp - 2));
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, 0), Is.Zero);
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, -100), Is.Zero);
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, double.NaN), Is.Zero);
            Assert.That(actor.ApplyMachineSecondaryHealthResult(actor, 100), Is.Zero);
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, 100), Is.EqualTo(1));
            Assert.That(primary.Health, Is.EqualTo(primaryHP));
            Assert.That(neighbor.Health, Is.EqualTo(neighborHP - 40));
            Assert.That(chainOnly.Health, Is.EqualTo(chainHP));
            Click("Skill W");
            Assert.That(actor.MachineSecondaryHealthActive, Is.False);
            mp = actor.Energy;
            actor.AdvanceClassSkills(Time.timeAsDouble, 2);
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, 100), Is.Zero);

            for (int rank = 1; rank < 4; rank++)
                Assert.That(actor.InvestSkill(GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));
            Click("Skill W");
            Assert.That(actor.MachineSecondaryHealthActive, Is.True);
            yield return SaveGeneratorAndReturn(profile, team);

            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            input = command.GetComponent<RtsInputController>();
            primary = encounter.Actors.Single(row => row.WorldEntityId == primaryId);
            neighbor = encounter.Actors.Single(row => row.WorldEntityId == neighborId);
            Assert.That(saved.squad.members.Single().machineSecondaryHealth, Is.True);
            Assert.That(actor.MachineSecondaryHealthActive, Is.True);
            Assert.That(actor.Energy, Is.EqualTo(saved.squad.members.Single().energy));
            Assert.That(neighbor.Health, Is.EqualTo(neighborHP - 40));
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, 100), Is.EqualTo(1));
            Assert.That(neighbor.Health, Is.EqualTo(neighborHP - 110));
            Assert.That(actor.TrySpendEnergy(actor.Energy - .25), Is.True);
            actor.AdvanceClassSkills(Time.timeAsDouble, .5f);
            Assert.That(actor.Energy, Is.Zero);
            Assert.That(actor.MachineSecondaryHealthActive, Is.False);
            actor.ReceiveInstallationEnergy(5);
            Assert.That(actor.MachineSecondaryHealthActive, Is.False);
            Assert.That(actor.ApplyMachineSecondaryHealthResult(primary, 100), Is.Zero);
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(input.AimingSkill, Is.False);

            Combatant SpawnStill(Vector3 position)
            {
                var creature = encounter.SpawnMonster(position, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }
        }

        [UnityTest]
        public IEnumerator MachineTimedAreaUsesOrdinaryInvestmentTicksAndRestoresOnce()
        {
            const string team = "Timed area state";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Unlock machine-gunner");
            Click("Add Machine Gunner (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var skill = ClassSkills.MachineTimedArea;
            Assert.That(command.ActiveDefinition(GrowthSkill.R), Is.SameAs(skill));
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest R");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(1));
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1160), out var center), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);

            var near = SpawnStill(center + Vector3.forward * 49.9f);
            var far = SpawnStill(center + Vector3.forward * 50.1f);
            double initialNear = near.Health, initialFar = far.Health, initialMP = actor.Energy;
            var nearId = near.WorldEntityId;
            var farId = far.WorldEntityId;
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(Cast(center + Vector3.up * 20), Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(actor.Energy, Is.EqualTo(initialMP));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);

            double start = Time.timeAsDouble;
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Active));
            Assert.That(actor.Energy, Is.EqualTo(initialMP - 60));
            Assert.That(unit.SkillOrders.Read(skill, start).Seconds, Is.EqualTo(90).Within(.001));
            unit.SkillOrders.Advance(start + .99);
            Assert.That(near.Health, Is.EqualTo(initialNear));
            unit.SkillOrders.Advance(start + 1);
            Assert.That(near.Health, Is.EqualTo(initialNear - 300));
            Assert.That(far.Health, Is.EqualTo(initialFar));
            Assert.That(unit.Navigation.Agent.Warp(origin + Vector3.back * 2), Is.True);
            unit.SkillOrders.Advance(start + 2);
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Cancelled));
            Assert.That(near.Health, Is.EqualTo(initialNear - 300));
            Assert.That(unit.SkillOrders.Read(skill, start + 2).Charges, Is.Zero);

            for (int rank = 1; rank < 4; rank++)
                Assert.That(actor.InvestSkill(GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
            unit.SkillOrders.ReduceRemainingCooldown(skill, Time.timeAsDouble, 0);
            actor.ReceiveInstallationEnergy(initialMP);
            double baseNear = near.Health;
            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(center + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            input.PressSkill(GrowthSkill.R, append: false);
            input.ConfirmAimedSkill(camera.WorldToScreenPoint(center));
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Active));
            Assert.That(actor.Energy, Is.EqualTo(initialMP - 90));
            double deadline = Time.realtimeSinceStartupAsDouble + 4;
            while (near.Health == baseNear && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(near.Health, Is.EqualTo(baseNear - 600));
            yield return SaveGeneratorAndReturn(profile, team);

            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            near = encounter.Actors.Single(row => row.WorldEntityId == nearId);
            far = encounter.Actors.Single(row => row.WorldEntityId == farId);
            var deferred = saved.squad.members.Single().deferred.Single();
            Assert.That(deferred.stage, Is.EqualTo(3));
            Assert.That(deferred.effectEnd, Is.InRange(5.8, 6.01));
            Assert.That(near.Health, Is.EqualTo(baseNear - 600));
            double now = Time.timeAsDouble, savedMP = actor.Energy;
            double next = now + deferred.nextTick;
            unit.SkillOrders.Advance(next - .001);
            Assert.That(near.Health, Is.EqualTo(baseNear - 600));
            unit.SkillOrders.Advance(next + .001);
            Assert.That(near.Health, Is.EqualTo(baseNear - 1200));
            unit.SkillOrders.Advance(now + deferred.effectEnd + .001);
            Assert.That(near.Health, Is.EqualTo(baseNear - 7 * 600));
            Assert.That(far.Health, Is.EqualTo(initialFar));
            Assert.That(actor.Energy, Is.EqualTo(savedMP));
            Assert.That(unit.SkillOrders.Pending, Is.Zero);
            Assert.That(unit.SkillOrders.Read(skill, now + deferred.effectEnd + .001).Charges, Is.Zero);

            Combatant SpawnStill(Vector3 position)
            {
                var creature = encounter.SpawnMonster(position, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            SkillResult Cast(Vector3 point)
            {
                input.PressSkill(GrowthSkill.R, append: false);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }
        }

        [UnityTest]
        public IEnumerator RiotWUsesFourHundredMeterSelectionAndOneRestorableAreaResult()
        {
            const string team = "Riot W area boundary";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            if (GameObject.Find("Unlock riot-control")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock riot-control");
            Click("Add Riot Control (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var skill = ClassSkills.RiotAreaStatus;
            Assert.That(command.ActiveDefinition(GrowthSkill.W), Is.SameAs(skill));
            input.PressSkill(GrowthSkill.W, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));

            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest W");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            for (int rank = 1; rank < 4; rank++)
                Assert.That(actor.InvestSkill(GrowthSkill.W, rank), Is.EqualTo(InvestmentResult.Applied));

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var start), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(start), Is.True);
            var center = unit.transform.position + Vector3.forward * 400;
            var outsideSelection = center + Vector3.forward * .25f;
            Assert.That(encounter.PlacementFloors.TryResolveAreaFloor(center, out _), Is.True);
            Assert.That(encounter.PlacementFloors.TryResolveAreaFloor(outsideSelection, out _), Is.True);
            var inside = SpawnStill(center + Vector3.right * 14.9f);
            var outside = SpawnStill(center + Vector3.right * 15.1f);
            var insideId = inside.WorldEntityId;
            var outsideId = outside.WorldEntityId;
            yield return new WaitForSecondsRealtime(.15f); // Refresh the normal skill HUD after closing investment.
            double initialInside = inside.Health, initialOutside = outside.Health, mp = actor.Energy;

            Click("Skill W");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(Cast(outsideSelection), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(Cast(unit.transform.position + Vector3.up * 20), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(inside.Health, Is.EqualTo(initialInside));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
            Assert.That(actor.TrySpendEnergy(mp), Is.True);
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Energy));
            Assert.That(inside.Health, Is.EqualTo(initialInside));
            actor.ReceiveInstallationEnergy(mp);

            Assert.That(Vector3.Distance(unit.transform.position, center), Is.EqualTo(400).Within(.001));
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(mp - 30));
            Assert.That(inside.Health, Is.EqualTo(initialInside - 850));
            Assert.That(outside.Health, Is.EqualTo(initialOutside));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(25).Within(.001));
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(actor.Energy, Is.EqualTo(mp - 30));
            Assert.That(inside.Health, Is.EqualTo(initialInside - 850));

            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            inside = encounter.Actors.Single(row => row.WorldEntityId == insideId);
            outside = encounter.Actors.Single(row => row.WorldEntityId == outsideId);
            var member = saved.squad.members.Single();
            Assert.That(member.deferred, Is.Empty);
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(4));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds,
                Is.EqualTo(member.skills.Single(row => row.id == skill.Id).remaining).Within(.001));
            unit.SkillOrders.Advance(Time.timeAsDouble + 30);
            Assert.That(inside.Health, Is.EqualTo(initialInside - 850));
            Assert.That(outside.Health, Is.EqualTo(initialOutside));
            Assert.That(actor.Energy, Is.EqualTo(member.energy));

            Combatant SpawnStill(Vector3 position)
            {
                var creature = encounter.SpawnMonster(position, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            SkillResult Cast(Vector3 point)
            {
                input.PressSkill(GrowthSkill.W, append: false);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }
        }

        [UnityTest]
        public IEnumerator RiotStunAreaUsesSelectedGroundAndRestoresMonsterState()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Riot status area";
            if (GameObject.Find("Unlock riot-control")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock riot-control");
            Click("Add Riot Control (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            var input = command.GetComponent<RtsInputController>();
            var skill = command.ActiveDefinition(GrowthSkill.E);
            Assert.That(skill, Is.SameAs(ClassSkills.RiotStunArea));
            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
            Assert.That(input.AimingSkill, Is.False);
            member.Progression.AwardExperience(10000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest E");
            Assert.That(member.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(1));
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            for (int i = 1; i < 4; i++)
                Assert.That(actor.InvestSkill(GrowthSkill.E, i), Is.EqualTo(InvestmentResult.Applied));

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(member.Navigation.Agent.Warp(origin), Is.True);
            var center = member.transform.position + Vector3.forward * 200;
            Assert.That(Vector3.Distance(member.transform.position, center), Is.EqualTo(200));
            var inside = SpawnStillCreature(center + Vector3.forward * 49.9f);
            var outside = SpawnStillCreature(center + Vector3.forward * 50.1f);
            var insideId = inside.WorldEntityId;
            double health = inside.Health;
            var position = inside.transform.position;
            double energy = actor.Energy;

            input.PressSkill(GrowthSkill.E, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(Cast(center + Vector3.forward * .25f), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(Cast((origin + center) / 2 + Vector3.up * 20), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(Cast(new Vector3(99999, 0, 99999)), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.None));
            Assert.That(inside.IsStunned(Time.timeAsDouble), Is.False);
            Assert.That(actor.TrySpendEnergy(energy), Is.True);
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Energy));
            Assert.That(inside.IsStunned(Time.timeAsDouble), Is.False);
            actor.ReceiveInstallationEnergy(energy);

            double castTime = Time.timeAsDouble;
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Applied));
            Assert.That(actor.Energy, Is.EqualTo(energy - 30));
            Assert.That(member.SkillOrders.Read(skill, castTime).Seconds, Is.EqualTo(45).Within(.01));
            Assert.That(inside.IsStunned(castTime + 4.99), Is.True);
            Assert.That(inside.IsStunned(castTime + 5), Is.False);
            Assert.That(outside.IsStunned(castTime), Is.False);
            Assert.That(inside.Health, Is.EqualTo(health));
            Assert.That(inside.transform.position, Is.EqualTo(position));
            Assert.That(Cast(center), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(actor.Energy, Is.EqualTo(energy - 30));

            Assert.That(skill.TryGetRank(1, out var shorter), Is.True);
            Assert.That(actor.TryRiotStunArea(center, shorter), Is.True);
            Assert.That(inside.IsStunned(castTime + 4.99), Is.True);
            Assert.That(inside.IsStunned(castTime + 5), Is.False);

            const string saveName = "Riot area state";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            member = command.SquadMembers.Single();
            Assert.That(member.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(4));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Cooldown));
            var restored = command.ActiveEncounter.Actors.Single(creature => creature.WorldEntityId == insideId);
            var savedCreature = saved.entities.monsters.Single(creature => creature.id == insideId.ToString("N"));
            Assert.That(savedCreature.stun, Is.GreaterThan(0).And.LessThanOrEqualTo(5));
            Assert.That(restored.IsStunned(Time.timeAsDouble), Is.True);
            Assert.That(restored.Health, Is.EqualTo(health));

            Combatant SpawnStillCreature(Vector3 point)
            {
                var creature = encounter.SpawnMonster(point, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            SkillResult Cast(Vector3 point)
            {
                input.PressSkill(GrowthSkill.E, append: false);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }
        }

        [UnityTest]
        public IEnumerator RiotBreakthroughMovesOnClearGroundAndRestoresContactAndCooldown()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Breakthrough movement";
            if (GameObject.Find("Unlock riot-control")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock riot-control");
            Click("Add Riot Control (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            Assert.That(actor.ClassRole, Is.EqualTo(ClassSkills.Riot));
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            var input = command.GetComponent<RtsInputController>();
            var skill = command.ActiveDefinition(GrowthSkill.R);
            Assert.That(skill.Id, Is.EqualTo(ClassSkills.RiotBreakthroughId));
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));
            Assert.That(input.AimingSkill, Is.False);
            member.Progression.AwardExperience(1000);
            Assert.That(actor.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var start), Is.True);
            Assert.That(member.Navigation.Agent.Warp(start), Is.True);
            var direction = start + Vector3.forward * 10;
            var inside = SpawnStillCreature(start + Vector3.forward * 20 + Vector3.right * 1.49f);
            var outside = SpawnStillCreature(start + Vector3.forward * 20 + Vector3.right * 1.51f);
            var beyond = SpawnStillCreature(start + Vector3.forward * 101);
            var center = SpawnStillCreature(start + Vector3.forward * 40);
            var left = SpawnStillCreature(start + Vector3.forward * 60 + Vector3.left);
            float mapEdge = -Map01Layout.Width * .5f;
            var edge = SpawnStillCreature(new Vector3(mapEdge + 1.5f, start.y, start.z));
            float edgeStart = edge.transform.position.x;
            Assert.That(encounter.PlacementFloors.TryPushRiotContact(edge.GetComponent<NavMeshAgent>(), Vector2.left, 1), Is.True);
            Assert.That(edge.transform.position.x, Is.GreaterThanOrEqualTo(mapEdge).And.LessThan(edgeStart));
            Assert.That(edgeStart - edge.transform.position.x, Is.LessThan(3));
            var insideBefore = inside.transform.position;
            var centerBefore = center.transform.position;
            var leftBefore = left.transform.position;
            var insideId = inside.WorldEntityId;
            double initialHp = inside.Health;
            double energy = actor.Energy;
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingSkill, Is.False);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(Cast(start), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(Cast(new Vector3(99999, 0, 99999)), Is.EqualTo(SkillResult.InvalidTarget));

            var obstacle = new GameObject("Movement obstruction fixture") { layer = LayerMask.NameToLayer("Obstacle") };
            try
            {
                obstacle.transform.position = start + Vector3.forward * 5 + Vector3.up;
                obstacle.AddComponent<BoxCollider>().size = new Vector3(2, 2, .3f);
                Physics.SyncTransforms();
                Assert.That(Cast(direction), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(member.transform.position, Is.EqualTo(start));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.None));
            }
            finally
            {
                Object.DestroyImmediate(obstacle);
                Physics.SyncTransforms();
            }

            Assert.That(inside.Health, Is.EqualTo(initialHp));
            Assert.That(inside.IsStunned(Time.timeAsDouble), Is.False);
            Assert.That(inside.transform.position, Is.EqualTo(insideBefore));
            Assert.That(center.transform.position, Is.EqualTo(centerBefore));
            Assert.That(left.transform.position, Is.EqualTo(leftBefore));
            Assert.That(encounter.WorldTime.TryRestore(WorldTimeState.At(WorldClock.AtHour(3))), Is.True);
            int floor = encounter.PlacementFloors.FloorAt(start);
            double contactTime = Time.timeAsDouble;
            int duplicateIndex = encounter.Actors.Count;
            encounter.Actors.Add(inside);
            var sideWall = new GameObject("Side displacement wall") { layer = LayerMask.NameToLayer("Obstacle") };
            sideWall.transform.position = leftBefore + Vector3.left * 1.75f + Vector3.up;
            sideWall.AddComponent<BoxCollider>().size = new Vector3(.2f, 2, 2);
            Physics.SyncTransforms();
            try { Assert.That(Cast(direction), Is.EqualTo(SkillResult.Applied)); }
            finally
            {
                encounter.Actors.RemoveAt(duplicateIndex);
                Object.DestroyImmediate(sideWall);
            }

            Assert.That(inside.transform.position.x - insideBefore.x, Is.EqualTo(3).Within(.01));
            Assert.That(center.transform.position.x - centerBefore.x, Is.EqualTo(3).Within(.01));
            Assert.That(leftBefore.x - left.transform.position.x, Is.GreaterThan(0).And.LessThan(1.65));
            Assert.That(left.transform.position.z, Is.EqualTo(leftBefore.z).Within(.01));
            Assert.That(left.Health, Is.EqualTo(initialHp - 300));
            Assert.That(inside.Health, Is.EqualTo(initialHp - 300));
            Assert.That(inside.IsStunned(contactTime + 1.99), Is.True);
            Assert.That(inside.IsStunned(contactTime + 2), Is.False);
            foreach (var unaffected in new[] { outside, beyond })
            {
                Assert.That(unaffected.Health, Is.EqualTo(initialHp));
                Assert.That(unaffected.IsStunned(contactTime), Is.False);
            }
            Assert.That(MapRoute.Flat(member.transform.position), Is.EqualTo(MapRoute.Flat(start + Vector3.forward * 100)));
            Assert.That(encounter.PlacementFloors.FloorAt(member.transform.position), Is.EqualTo(floor));
            Assert.That(actor.Energy, Is.EqualTo(energy - 50));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(60).Within(.01));
            Assert.That(Cast(direction), Is.EqualTo(SkillResult.Cooldown));
            Assert.That(actor.Energy, Is.EqualTo(energy - 50));

            var landed = member.transform.position;
            var displaced = inside.transform.position;
            const string saveName = "Breakthrough position";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            Assert.That(member.transform.position, Is.EqualTo(landed));
            Assert.That(actor.Energy, Is.EqualTo(saved.squad.members.Single().energy));
            Assert.That(member.SkillOrders.Pending, Is.Zero);
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Status, Is.EqualTo(SkillResult.Cooldown));
            Assert.That(command.ActiveEncounter.Roaming.Created, Is.Zero);
            var restored = command.ActiveEncounter.Actors.Single(creature => creature.WorldEntityId == insideId);
            var savedCreature = saved.entities.monsters.Single(creature => creature.id == insideId.ToString("N"));
            Assert.That(restored.Health, Is.EqualTo(initialHp - 300));
            Assert.That(restored.transform.position, Is.EqualTo(displaced));
            Assert.That(command.ActiveEncounter.WorldTime.IsNight, Is.True);
            Assert.That(command.ActiveEncounter.WorldTime.Snapshot.cycleSeconds, Is.EqualTo(saved.world.cycleSeconds));
            Assert.That(savedCreature.stun, Is.GreaterThan(0).And.LessThanOrEqualTo(2 + 1e-9));
            Assert.That(restored.IsStunned(Time.timeAsDouble), Is.True);

            Combatant SpawnStillCreature(Vector3 point)
            {
                var creature = encounter.SpawnMonster(point, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            SkillResult Cast(Vector3 point)
            {
                input.PressSkill(GrowthSkill.R, append: false);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }
        }

        [UnityTest]
        public IEnumerator EngineeringTrainingAppliesOnceToRecoveredSupportAndGuardShieldRestores()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Support training";
            Click("Unlock engineer");
            if (GameObject.Find("Unlock riot-control")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock riot-control");
            Click("Add Engineer (4 max)");
            Click("Add Rifleman (3 max)");
            Click("Add Riot Control (4 max)");
            Click("Unlock machine-gunner");
            Click("Add Machine Gunner (4 max)");
            Click("Unlock javelin");
            Click("Add Javelin (4 max)");
            Click("Leader 2");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var engineer = command.SquadMembers[0].GetComponent<Combatant>();
            var rifleman = command.SquadMembers[1].GetComponent<Combatant>();
            var riot = command.SquadMembers[2].GetComponent<Combatant>();
            Assert.That((engineer.ClassRole, rifleman.ClassRole, riot.ClassRole),
                Is.EqualTo((ClassSkills.Engineer, ClassSkills.Rifleman, ClassSkills.Riot)));
            engineer.InstallationOwner.Progression.AwardExperience(450);
            riot.InstallationOwner.Progression.AwardExperience(450);
            Train(engineer, 0);
            Train(engineer, 1);
            double shieldBase = riot.MaximumShield;
            Train(riot, 0);
            Assert.That(riot.MaximumShield, Is.EqualTo(shieldBase));
            double currentShield = riot.Shield;
            Train(riot, 1);
            Assert.That(riot.MaximumShield, Is.EqualTo(shieldBase + 20));
            Assert.That(riot.Shield, Is.EqualTo(currentShield));
            var trainees = command.SquadMembers.Skip(2).Select(member => member.GetComponent<Combatant>()).ToArray();
            Assert.That(trainees.Select(actor => actor.ClassRole), Is.EqualTo(new[] { ClassSkills.Riot, ClassSkills.MachineGunner, "javelin" }));
            var originalMobility = trainees.Select(actor =>
                (actor.WalkSpeed, actor.InstallationOwner.Navigation.StaminaCapacity)).ToArray();
            for (int index = 0; index < trainees.Length; index++)
            {
                var trainee = trainees[index];
                if (trainee != riot)
                {
                    trainee.InstallationOwner.Progression.AwardExperience(450);
                    Train(trainee, 0);
                    Train(trainee, 1);
                }
                AssertMobility(trainee, originalMobility[index], trained: false);
                Train(trainee, 2);
                AssertMobility(trainee, originalMobility[index], trained: true);
                Train(trainee, 3);
                AssertMobility(trainee, originalMobility[index], trained: true);
            }
            Assert.That(riot.MaximumShield, Is.EqualTo(shieldBase + 20));

            var point = Map01Probe.CampfirePad;
            var restSite = InventoryCatalog.FindPickup("rest-site");
            double baseline = restSite.Magnitude;
            var item = new ItemInstance(restSite) { InstallationMaximum = baseline, InstallationHealth = baseline - 5 };
            var itemId = item.InstanceId;
            Assert.That(engineer.InstallationOwner.Inventory.TryStore(item), Is.True);
            var placed = Place(engineer, item);
            Assert.That(placed.BaseMaximumHealth, Is.EqualTo(baseline));
            Recover(engineer, placed);
            double carriedHealth = item.InstallationHealth.Value;

            Train(engineer, 2);
            placed = Place(engineer, item);
            Assert.That(placed.BaseMaximumHealth, Is.EqualTo(baseline * 1.2));
            Assert.That(placed.Health, Is.InRange(carriedHealth, carriedHealth + .05));
            var installedId = placed.EntityId;
            const string saveName = "Engineer support training";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            encounter = command.ActiveEncounter;
            engineer = command.SquadMembers[0].GetComponent<Combatant>();
            rifleman = command.SquadMembers[1].GetComponent<Combatant>();
            riot = command.SquadMembers[2].GetComponent<Combatant>();
            placed = encounter.Installations.Single();
            Assert.That(placed.EntityId, Is.EqualTo(installedId));
            Assert.That(placed.Item.InstanceId, Is.EqualTo(itemId));
            Assert.That(placed.BaseMaximumHealth, Is.EqualTo(baseline * 1.2));
            Assert.That(placed.Health, Is.EqualTo(saved.entities.installations.Single().health));
            Assert.That(riot.MaximumShield, Is.EqualTo(shieldBase + 20));
            Assert.That(riot.Shield, Is.EqualTo(saved.squad.members[2].shield));
            for (int index = 0; index < originalMobility.Length; index++)
                AssertMobility(command.SquadMembers[index + 2].GetComponent<Combatant>(), originalMobility[index], trained: true);

            Train(engineer, 3);
            Assert.That(placed.BaseMaximumHealth, Is.EqualTo(baseline * 1.2));
            encounter.AdvanceInstallations(Time.timeAsDouble, 100);
            item = placed.Item;
            Recover(engineer, placed);
            Assert.That(item.InstallationMaximum, Is.EqualTo(baseline * 1.2));

            Assert.That(engineer.InstallationOwner.Inventory.TransferTo(rifleman.InstallationOwner.Inventory, 0, 1), Is.True);
            placed = Place(rifleman, item);
            Assert.That(placed.BaseMaximumHealth, Is.EqualTo(baseline));
            Assert.That(placed.Health, Is.EqualTo(baseline));
            Recover(rifleman, placed);
            Assert.That(rifleman.InstallationOwner.Inventory.TransferTo(engineer.InstallationOwner.Inventory, 0, 1), Is.True);
            placed = Place(engineer, item);
            Assert.That(placed.BaseMaximumHealth, Is.EqualTo(baseline * 1.2));
            Assert.That(placed.Item.InstanceId, Is.EqualTo(itemId));

            static void Train(Combatant actor, int rank) =>
                Assert.That(actor.InvestSkill(GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));

            static void AssertMobility(Combatant actor, (float WalkSpeed, float StaminaCapacity) baseline, bool trained)
            {
                Assert.That(actor.WalkSpeed, Is.EqualTo(baseline.WalkSpeed + (trained ? 1 : 0)).Within(.001));
                Assert.That(actor.InstallationOwner.Navigation.StaminaCapacity,
                    Is.EqualTo(baseline.StaminaCapacity + (trained ? 20 : 0)));
            }

            InstalledStructure Place(Combatant actor, ItemInstance carried)
            {
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(actor.InstallationOwner, point, Vector3.back), Is.True);
                double now = Time.timeAsDouble;
                Assert.That(encounter.BeginItemInstallation(actor, 0, carried, point, 0, now), Is.True);
                encounter.AdvanceInstallations(now + carried.Definition.Duration + .1, .01f);
                return encounter.Installations.Single();
            }

            void Recover(Combatant actor, InstalledStructure installation)
            {
                Assert.That(installation.TryRecoverTo(actor.InstallationOwner.Inventory), Is.True);
                Assert.That(encounter.Installations, Is.Empty);
            }
        }

        [UnityTest]
        public IEnumerator EnergyTrainingShowsLiveRecoveryAndSurvivesMap01Continue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Training recovery";
            Click("Add Medic (2 max)");
            Click("Add Radio Operator (4 max)");
            Click("Add Medic (2 max)");
            Click("Leader 3");
            Click("Start combat");
            yield return null;
            yield return null;
            SkipRoamingFixture(command.ActiveEncounter);

            var medic = command.SquadMembers[0];
            var radio = command.SquadMembers[1];
            var untrained = command.SquadMembers[2];
            var doctor = medic.GetComponent<Combatant>();
            var operatorActor = radio.GetComponent<Combatant>();
            var secondDoctor = untrained.GetComponent<Combatant>();
            Assert.That((doctor.ClassRole, operatorActor.ClassRole, secondDoctor.ClassRole),
                Is.EqualTo((ClassSkills.Medic, ClassSkills.Radio, ClassSkills.Medic)));
            int medicBase = doctor.MaximumEnergy, radioBase = operatorActor.MaximumEnergy;
            Assert.That(secondDoctor.MaximumEnergy, Is.EqualTo(medicBase));
            MeasureRecovery(doctor, .5);
            MeasureRecovery(operatorActor, .5);

            Train(medic, doctor, "GrowthMedicalKnowledge", medicBase + 100);
            Assert.That(secondDoctor.MaximumEnergy, Is.EqualTo(medicBase));
            Assert.That(secondDoctor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(.5));
            Assert.That(untrained.Progression.SkillRank(GrowthSkill.Training), Is.Zero);
            Train(radio, operatorActor, "GrowthRadioProficiency", radioBase);

            var pack = new ItemInstance(EquipmentContent.Find("gear.energy"));
            var secondPack = new ItemInstance(pack.Definition);
            double energyBeforePack = doctor.Energy;
            Assert.That(medic.Inventory.TryStore(pack) && medic.Inventory.TryStore(secondPack), Is.True);
            Assert.That(doctor.Energy, Is.EqualTo(energyBeforePack));
            Assert.That(doctor.MaximumEnergy, Is.EqualTo(medicBase + 200));
            MeasureRecovery(doctor, 2.5);
            MeasureRecovery(operatorActor, 1);
            MeasureRecovery(secondDoctor, .5);
            Inspect(medic);
            Click("Growth AP Tab");
            AssertEnergyText(medicBase + 200, 2.5);
            if (UiText.KoreanAvailable)
            {
                var original = UiText.PreferredLanguage;
                try
                {
                    UiText.SetLanguage(UiText.KoreanCode, persist: false);
                    AssertEnergyText(medicBase + 200, 2.5);
                    Click("Growth SP Tab");
                    AssertTrainingText("GrowthMedicalKnowledge", active: true);
                }
                finally { UiText.SetLanguage(original, persist: false); }
            }

            doctor.Recover(1000);
            Assert.That(doctor.Energy, Is.EqualTo(medicBase + 200));
            Assert.That(doctor.TrySpendEnergy(35), Is.True);
            Guid[] packIds = { pack.InstanceId, secondPack.InstanceId };
            yield return SaveGeneratorAndReturn(profile, "Energy training and equipment");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Energy training and equipment");
            medic = command.SquadMembers[0];
            radio = command.SquadMembers[1];
            untrained = command.SquadMembers[2];
            doctor = medic.GetComponent<Combatant>();
            operatorActor = radio.GetComponent<Combatant>();
            secondDoctor = untrained.GetComponent<Combatant>();
            Assert.That(medic.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
            Assert.That(radio.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
            Assert.That(untrained.Progression.SkillRank(GrowthSkill.Training), Is.Zero);
            Assert.That(medic.Inventory.ItemsAt(0).Concat(medic.Inventory.ItemsAt(1)).Select(item => item.InstanceId),
                Is.EquivalentTo(packIds));
            Assert.That(doctor.MaximumEnergy, Is.EqualTo(medicBase + 200));
            // Compare before the next frame accrues natural recovery.
            Assert.That(doctor.Energy, Is.EqualTo(saved.squad.members[0].energy));
            Assert.That(operatorActor.Energy, Is.EqualTo(saved.squad.members[1].energy));
            Assert.That(secondDoctor.Energy, Is.EqualTo(saved.squad.members[2].energy));
            Assert.That(operatorActor.MaximumEnergy, Is.EqualTo(radioBase));
            Assert.That(secondDoctor.MaximumEnergy, Is.EqualTo(medicBase));
            MeasureRecovery(doctor, 2.5);
            MeasureRecovery(operatorActor, 1);
            MeasureRecovery(secondDoctor, .5);
            yield return null;
            Inspect(medic);
            Click("Growth AP Tab");
            AssertEnergyText(medicBase + 200, 2.5);

            void Inspect(SquadUnit unit)
            {
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                if (GameObject.Find("Unit Growth") == null)
                    Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
            }

            void Train(SquadUnit unit, Combatant actor, string label, int trainedMaximum)
            {
                unit.Progression.AwardExperience(450);
                Inspect(unit);
                Click("Growth SP Tab");
                Click("Invest Training");
                Click("Invest Training");
                Assert.That(unit.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(2));
                AssertTrainingText(label, active: false);
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(.5));
                double before = actor.Energy;
                Click("Invest Training");
                Assert.That(unit.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
                Assert.That(actor.Energy, Is.EqualTo(before));
                Assert.That(actor.MaximumEnergy, Is.EqualTo(trainedMaximum));
                AssertTrainingText(label, active: true);
                Click("Growth AP Tab");
                AssertEnergyText(trainedMaximum, 1);
            }

            static void MeasureRecovery(Combatant actor, double expected)
            {
                Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(expected));
                Assert.That(actor.TrySpendEnergy(10), Is.True);
                double before = actor.Energy;
                actor.Recover(1);
                Assert.That(actor.Energy - before, Is.EqualTo(expected).Within(.0001));
            }

            static void AssertEnergyText(int capacity, double rate)
            {
                var label = GameObject.Find("Growth Energy").GetComponent<Text>();
                Assert.That(label.text, Does.Contain(UiText.Get("GrowthVital", capacity, rate)));
                Assert.That(label.text, Does.Contain(UiText.Get("GrowthVital", capacity + 25, rate + .25)));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width));
            }

            static void AssertTrainingText(string key, bool active)
            {
                var label = GameObject.Find("Growth Training").GetComponent<Text>();
                Assert.That(label.text, Does.Contain(UiText.Get(active ? "GrowthTrainingPassiveActive" :
                    "GrowthTrainingPassiveNext", UiText.Get(key))));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width));
            }
        }

        [UnityTest]
        public IEnumerator LegacySupportInventoryContinuesAndUsesCurrentRules()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var roaming = command.ActiveEncounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            var member = saved.squad.members.Single();
            member.stamina = Math.Max(0, member.staminaCapacity - 60);
            var ids = new[] { "health-up", "guard-up", "energy", "stamina", "infection-cure" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                var definition = id == "infection-cure" ? ItemDefinition.ForSupply(new InfectionCureDefinition { id = id }) :
                    EquipmentContent.Find(id);
                member.inventory.slots[i].items = Enumerable.Range(0, i == 0 ? 5 : 1)
                    .Select(_ => new ItemInstance(definition).CaptureItem(0)).ToArray();
            }
            string firstId = member.inventory.slots[0].items[0].id;
            string oldGuard = member.inventory.slots[1].items[0].id;
            saved.kind = MapMatchCheckpoint.PlayerKind;
            saved.slotName = "Legacy support fixture";
            var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
            string slot = Guid.NewGuid().ToString("N");
            Assert.That(store.Write(slot, saved), Is.EqualTo(CheckpointStatus.Ok));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Continue Slot 0");
            Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(saved.runId));
            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var inventory = unit.Inventory;
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            Assert.That(inventory.Quantity(0), Is.EqualTo(5));
            Assert.That(inventory.At(0).InstanceId.ToString("N"), Is.EqualTo(firstId));
            Assert.That(inventory.At(1).InstanceId.ToString("N"), Is.EqualTo(oldGuard));
            Assert.That(inventory.At(1).Definition.Level, Is.Zero);
            for (int frame = 0; frame < 8 && GameObject.Find("Inventory F1") == null; frame++)
                yield return null;
            var inventoryButton = GameObject.Find("Inventory F1");
            Assert.That(inventoryButton, Is.Not.Null, $"Inventory visible after resume: {command.AcceptsWorldInput}");
            Assert.That(inventoryButton.GetComponentInChildren<Text>().text, Does.Contain("5/2"));

            var destination = new Vector3(-1050, 0, -1190);
            Click("Inventory F1");
            Assert.That(inventory.IsUsing, Is.True);
            Assert.That(command.MoveSelected(destination).Status, Is.EqualTo(MoveCommandStatus.Success));
            inventory.AdvanceUse(actor, Time.timeAsDouble + .51);
            Assert.That(inventory.IsUsing, Is.False);
            Assert.That(inventory.Quantity(0), Is.EqualTo(5));
            command.Issue(Order.Stop);

            double started = Time.timeAsDouble;
            int maximum = actor.Maximum;
            double health = actor.CurrentHealth;
            Click("Inventory F1");
            inventory.AdvanceUse(actor, started + .49);
            Assert.That(inventory.Quantity(0), Is.EqualTo(5));
            inventory.AdvanceUse(actor, started + .51);
            Assert.That(inventory.Quantity(0), Is.EqualTo(4));
            Assert.That(actor.Maximum, Is.EqualTo(maximum + 150));
            Assert.That(actor.CurrentHealth, Is.EqualTo(health));
            Click("Inventory F1");
            inventory.AdvanceUse(actor, started + 10);
            Assert.That(inventory.Quantity(0), Is.EqualTo(3));
            Assert.That(actor.Maximum, Is.EqualTo(maximum + 150));
            actor.AdvanceItemEffects(started + 92);
            Assert.That(actor.Maximum, Is.EqualTo(maximum + 150));
            actor.AdvanceItemEffects(started + 101);
            Assert.That(actor.Maximum, Is.EqualTo(maximum));

            Assert.That(actor.TrySpendEnergy(180), Is.True);
            double energy = actor.Energy;
            UseSlot(3);
            Assert.That(actor.Energy, Is.EqualTo(energy + 150));
            Assert.That(inventory.TryStore(new ItemInstance(EquipmentContent.Find("energy"))), Is.True);
            UseSlot(3);
            Assert.That(actor.Energy, Is.EqualTo(actor.MaximumEnergy));

            float stamina = unit.Navigation.CheckpointStamina;
            UseSlot(4);
            Assert.That(unit.Navigation.CheckpointStamina, Is.EqualTo(Math.Min(unit.Navigation.StaminaCapacity, stamina + 50)).Within(.001));
            Assert.That(actor.TryApplyInjury(Injury.AdvancedInfection, started), Is.True);
            Assert.That(actor.IsInfected, Is.True);
            UseSlot(5);
            Assert.That(actor.IsInfected, Is.False);
            float speed = actor.WalkSpeed;
            Assert.That(inventory.TryStore(new ItemInstance(EquipmentContent.Find("mobility-up"))), Is.True);
            UseSlot(3);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed + 2).Within(.001));
            Assert.That(inventory.TryStore(new ItemInstance(EquipmentContent.Find("mobility-up"))), Is.True);
            UseSlot(3);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed + 2).Within(.001));
            actor.AdvanceItemEffects(Time.timeAsDouble + 91);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.001));
            Assert.That(inventory.At(1).InstanceId.ToString("N"), Is.EqualTo(oldGuard));
            Assert.That(store.Read(slot, out var unchanged), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(unchanged.squad.members.Single().inventory.slots[0].items.Length, Is.EqualTo(5));

            void UseSlot(int number)
            {
                Click("Inventory F" + number);
                Assert.That(inventory.IsUsing, Is.True);
                inventory.AdvanceUse(actor, Time.timeAsDouble + .51);
                Assert.That(inventory.Quantity(number - 1), Is.Zero);
            }
        }

        [UnityTest]
        public IEnumerator MapNotesEditAndContinueWithoutMovingSelectedMembers()
        {
            foreach (int count in new[] { 1, 8 })
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, count), Is.True);
                SkipRoamingFixture(command.ActiveEncounter);
                yield return null;
                yield return null;

                var input = command.GetComponent<RtsInputController>();
                var camera = input.CameraController;
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                var selection = command.GetComponent<UnitSelection>();
                foreach (var member in command.SquadMembers) selection.SelectSingle(member, true);
                Assert.That(selection.Selected.Count, Is.EqualTo(count));
                var pose = camera.CaptureMatchPose();
                var minimap = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                var bounds = command.MinimapLayout.Bounds;
                var point = RectTransformUtility.WorldToScreenPoint(null, minimap.TransformPoint(minimap.rect.center));

                Click("Open Map Notes");
                Click("Pick Map Note Point");
                yield return null;
                Canvas.ForceUpdateCanvases();
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                Assert.That(hits.First().gameObject.name, Is.EqualTo("Map Notes Input Shield"),
                    string.Join(", ", hits.Select(hit => hit.gameObject.name)));
                Assert.That(hud.HandleMinimapClick(point, null, PointerEventData.InputButton.Right, focused: true), Is.False);
                Assert.That(hud.HandleMinimapClick(point, null, PointerEventData.InputButton.Left, focused: false), Is.False);
                Assert.That(hud.HandleMinimapClick(point, null, PointerEventData.InputButton.Left, focused: true), Is.True);
                var nameField = GameObject.Find("Map Note Name").GetComponent<InputField>();
                Assert.That(nameField.textComponent.supportRichText, Is.False);
                nameField.text = "Memo A";
                Click("Cycle Map Note Color");
                Click("Cycle Map Note Icon");
                Click("Save Map Note");
                var notes = command.ActiveEncounter.MapNotes;
                var original = notes.Entries.Single();
                Assert.That(Vector2.Distance(original.point, bounds.center), Is.LessThan(.01f));
                Assert.That(original.color, Is.EqualTo(MapNoteColor.Cyan));
                Assert.That(original.icon, Is.EqualTo(MapNoteIcon.Exclamation));
                Assert.That(GameObject.Find("Minimap note 1").GetComponent<Text>().raycastTarget, Is.False);
                Assert.That(command.SquadMembers.All(member => !member.Navigation.HasDestination), Is.True);
                Assert.That(camera.CaptureMatchPose(), Is.EqualTo(pose));

                Click("Map Note Row 1");
                nameField.text = "Memo B";
                Click("Save Map Note");
                var edited = notes.Entries.Single();
                Assert.That(edited.id, Is.EqualTo(original.id));
                Assert.That(edited.name, Is.EqualTo("Memo B"));
                nameField.text = "Discard me";
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(hud.MapNotesOpen, Is.False);
                Assert.That(notes.Entries.Single().name, Is.EqualTo("Memo B"));
                yield return null;

                string slot = "Map notes " + count;
                yield return SaveGeneratorAndReturn(profile, slot);
                MapMatchCheckpoint saved;
                (command, saved) = ContinueGeneratorSave(profile, slot);
                yield return null;
                yield return null;
                Assert.That(saved.mapNotes, Is.EqualTo(new[] { edited }));
                Assert.That(command.ActiveEncounter.MapNotes.Entries, Is.EqualTo(saved.mapNotes));
                Assert.That(command.SquadMembers.Count, Is.EqualTo(count));
                Click("Open Map Notes");
                Click("Map Note Row 1");
                Click("Delete Map Note");
                Assert.That(command.ActiveEncounter.MapNotes.Entries, Is.Empty);
                Assert.That(GameObject.Find("Minimap note 1"), Is.Null);
                Click("Close Map Notes");
            }
        }

        [UnityTest]
        public IEnumerator CameraBookmarksUseThePauseMenuAndSurviveContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var input = command.GetComponent<RtsInputController>();
            var menu = command.GetComponent<FormationPanel>();
            var camera = input.CameraController;
            var bookmarks = command.ActiveEncounter.CameraBookmarks;
            Assert.That(bookmarks.Entries, Is.Empty);
            var position = new MatchCameraPose
            {
                focus = new Vector2(-720, -940), pitch = 29, zoom = 41, yaw = 140, hasYaw = true
            };
            camera.RestoreMatchPose(position);
            position = camera.CaptureMatchPose();
            Click("Pause Match");
            Click("Open Camera Bookmarks");
            Assert.That(menu.BlocksWorldInput, Is.True);
            Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
            AddBookmark(" ");
            Assert.That(bookmarks.Entries, Is.Empty);
            AddBookmark(" Clinic ");
            Assert.That(bookmarks.Entries.Single().name, Is.EqualTo("Clinic"));
            AddBookmark("clinic");
            Assert.That(bookmarks.Entries, Has.Count.EqualTo(1));
            for (int i = 2; i <= 5; i++) AddBookmark("Position " + i);
            Assert.That(bookmarks.Entries, Has.Count.EqualTo(5));
            Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
            Assert.That(Map01Probe.DisplayMenuFits(new Vector2(1920, 1080)), Is.True);
            Assert.That(Map01Probe.DisplayMenuFits(new Vector2(2560, 1440)), Is.True);
            AddBookmark("Sixth");
            Assert.That(bookmarks.Entries, Has.Count.EqualTo(5));

            Click("Select Camera Bookmark 1");
            SetName("진료소");
            Click("Rename Camera Bookmark");
            Assert.That(bookmarks.Entries[0].pose, Is.EqualTo(position));
            position.zoom = 29;
            camera.RestoreMatchPose(position);
            Click("Update Camera Bookmark");
            Assert.That(bookmarks.Entries[0].pose, Is.EqualTo(position));
            Click("Select Camera Bookmark 5");
            Click("Delete Camera Bookmark");
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(bookmarks.Entries, Has.Count.EqualTo(5));
            Click("Delete Camera Bookmark");
            Click("Confirm Save Menu Action");
            Assert.That(bookmarks.Entries, Has.Count.EqualTo(4));

            // A pose from older camera bounds must still use today's normal camera clamps.
            var outside = new MatchCameraPose
            {
                focus = new Vector2(-90000, 90000), pitch = 120, zoom = 10000, yaw = 490, hasYaw = true
            };
            Assert.That(bookmarks.Add("Previous bounds", outside), Is.EqualTo(CameraBookmarkResult.Added));
            camera.RestoreMatchPose(outside);
            var clamped = camera.CaptureMatchPose();
            Assert.That(clamped.focus, Is.Not.EqualTo(outside.focus));
            Assert.That(clamped.pitch, Is.LessThan(outside.pitch));
            Assert.That(clamped.zoom, Is.LessThan(outside.zoom));
            Assert.That(clamped.yaw, Is.EqualTo(130));

            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(menu.SaveMenuOpen, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Click("Resume Match");
            yield return null;
            yield return SaveGeneratorAndReturn(profile, "Saved bookmarks");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Saved bookmarks");
            yield return null;

            Assert.That(saved.cameraBookmarks.Length, Is.EqualTo(5));
            Assert.That(command.ActiveEncounter.CameraBookmarks.Entries, Is.EqualTo(saved.cameraBookmarks));
            input = command.GetComponent<RtsInputController>();
            camera = input.CameraController;
            var selection = command.GetComponent<UnitSelection>();
            var member = command.SquadMembers[0];
            selection.SelectSingle(member, false);
            Vector3 worldPoint = new(-1050, 0, -1190);
            camera.ViewCamera.transform.SetPositionAndRotation(worldPoint + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(worldPoint));
            Assert.That(member.Navigation.HasDestination, Is.True);
            var destination = member.Navigation.Destination;
            var memberPosition = member.transform.position;
            Click("Pause Match");
            Click("Open Camera Bookmarks");
            Click("Select Camera Bookmark 1");
            Click("Load Camera Bookmark");
            Assert.That(command.GetComponent<FormationPanel>().SaveMenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.GreaterThan(0));
            Assert.That(camera.CaptureMatchPose(), Is.EqualTo(position));
            Assert.That(command.GetComponent<FormationPanel>().BlocksWorldInput, Is.True,
                "The button click cannot fall through to the map.");
            Assert.That(selection.Selected.Single(), Is.SameAs(member));
            Assert.That(member.transform.position, Is.EqualTo(memberPosition));
            Assert.That(member.Navigation.HasDestination, Is.True);
            Assert.That(member.Navigation.Destination, Is.EqualTo(destination));
            yield return null;
            Click("Pause Match");
            Click("Open Camera Bookmarks");
            Click("Select Camera Bookmark 5");
            Click("Load Camera Bookmark");
            Assert.That(camera.CaptureMatchPose(), Is.EqualTo(clamped));

            void SetName(string name) => GameObject.Find("Camera Bookmark Name").GetComponent<InputField>().text = name;
            void AddBookmark(string name)
            {
                SetName(name);
                Click("Add Camera Bookmark");
            }
        }

        [UnityTest]
        public IEnumerator LowVisionSelectionPresetChangesOnlyPresentationAndRestoresCustomParts()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            isolatedDisplayPreference = "taskforce.test.selection-emphasis." + Guid.NewGuid().ToString("N");
            var options = command.Display = GameDisplayOptions.Open(isolatedDisplayPreference, persist: true, migrateRoster: false);
            options.Toggle(HudDisplay.Contrast);
            options.ChangeScale(10);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 3), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(command.SquadMembers[0], false);
            selection.SelectSingle(command.SquadMembers[1], true);
            selection.SetGroup(0);
            yield return null;

            var width = Ring(0).widthMultiplier;
            Assert.That(width, Is.GreaterThan(0));
            var timing = GameObject.Find("Evacuation Timing").GetComponent<Text>();
            var defaultTextColor = timing.color;
            var outline = timing.GetComponent<Outline>();
            Assert.That(outline.enabled, Is.False);
            var positions = command.SquadMembers.Select(member => member.transform.position).ToArray();
            var markerPositions = Enumerable.Range(1, 3).Select(number => Marker(number).rectTransform.anchorMin).ToArray();
            var map = GameObject.Find("Map01 Minimap").transform;
            int visibleObjectives = VisibleObjectives(map);
            var sight = command.SquadMembers.Select(member => member.SightFloor).ToArray();
            var squadIds = selection.Selected.Select(member => member.UnitId).ToArray();
            var hp = command.ActiveEncounter.SquadCombatants.Select(actor => actor.CurrentHealth).ToArray();
            int active = command.ActiveSkillUnit == command.SquadMembers[0] ? 1 : 2;

            OpenSettings();
            foreach (var viewport in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                Assert.That(Map01Probe.DisplayMenuFits(viewport), Is.True, $"Selection emphasis controls at {viewport}");
            Click("Toggle Selection Emphasis");
            CloseSettings();
            yield return null;
            yield return null;
            Assert.That(options.Emphasis, Is.EqualTo(SelectionEmphasis.All));
            Assert.That(Ring(0).widthMultiplier, Is.EqualTo(width * 2));
            Assert.That(Ring(1).enabled, Is.True);
            Assert.That(Ring(2).gameObject.activeSelf, Is.False);
            Assert.That(outline.enabled, Is.True);
            Assert.That(timing.color, Is.EqualTo(Color.white));
            AssertShapes(active);
            Assert.That(Enumerable.Range(1, 3).Select(number => Marker(number).rectTransform.anchorMin), Is.EqualTo(markerPositions));
            Assert.That(command.SquadMembers.Select(member => member.transform.position), Is.EqualTo(positions));
            Assert.That(command.SquadMembers.Select(member => member.SightFloor), Is.EqualTo(sight));
            Assert.That(selection.Selected.Select(member => member.UnitId), Is.EqualTo(squadIds));
            Assert.That(command.ActiveEncounter.SquadCombatants.Select(actor => actor.CurrentHealth), Is.EqualTo(hp));
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);
            Assert.That(VisibleObjectives(map), Is.EqualTo(visibleObjectives));

            command.CycleActiveSkillUnit();
            active = 3 - active;
            yield return null;
            AssertShapes(active);
            OpenSettings();
            Click("Selection Emphasis Ring");
            CloseSettings();
            yield return null;
            yield return null;
            Assert.That(Ring(0).widthMultiplier, Is.EqualTo(width));
            Assert.That(outline.enabled, Is.True);
            AssertShapes(active);

            const string slot = "Selection readability";
            yield return SaveGeneratorAndReturn(profile, slot);
            command = Object.FindFirstObjectByType<UnitCommand>();
            options = command.Display = GameDisplayOptions.Open(isolatedDisplayPreference, persist: true, migrateRoster: false);
            (command, _) = ContinueGeneratorSave(profile, slot);
            yield return null;
            yield return null;
            Assert.That(options.Emphasis, Is.EqualTo(SelectionEmphasis.Status | SelectionEmphasis.Minimap));
            Assert.That(options.Shows(HudDisplay.Contrast), Is.True);
            Assert.That(options.Scale, Is.EqualTo(110));
            selection = command.GetComponent<UnitSelection>();
            selection.SelectGroup(0);
            yield return null;
            Assert.That(selection.Selected.Select(member => member.UnitId), Is.EquivalentTo(squadIds));
            AssertShapes(command.ActiveSkillUnit == command.SquadMembers[0] ? 1 : 2);
            timing = GameObject.Find("Evacuation Timing").GetComponent<Text>();
            Assert.That(timing.GetComponent<Outline>().enabled, Is.True);

            OpenSettings();
            Click("Toggle Selection Emphasis");
            CloseSettings();
            yield return null;
            yield return null;
            Assert.That(options.Emphasis, Is.EqualTo(SelectionEmphasis.None));
            Assert.That(timing.GetComponent<Outline>().enabled, Is.False);
            Assert.That(timing.color, Is.EqualTo(defaultTextColor));
            Assert.That(Marker(1).rectTransform.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(Marker(2).rectTransform.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(Marker(1).transform.Find("Active friendly vertical bar").gameObject.activeSelf, Is.False);
            Assert.That(Marker(2).transform.Find("Active friendly vertical bar").gameObject.activeSelf, Is.False);

            static int VisibleObjectives(Transform map) => map.Cast<Transform>()
                .Count(marker => marker.name == "Side objective marker" && marker.gameObject.activeInHierarchy);
            LineRenderer Ring(int number) => command.SquadMembers[number].transform.Find("Selection Ring").GetComponent<LineRenderer>();
            static Image Marker(int number) => GameObject.Find("Minimap friendly " + number).GetComponent<Image>();
            static void AssertShapes(int active)
            {
                var lead = Marker(active);
                var group = Marker(3 - active);
                var other = Marker(3);
                Assert.That(lead.transform.Find("Active friendly vertical bar").gameObject.activeSelf, Is.True);
                Assert.That(group.rectTransform.localEulerAngles.z, Is.EqualTo(45).Within(.01));
                Assert.That(other.rectTransform.localEulerAngles.z, Is.Zero.Within(.01));
                Assert.That(lead.color, Is.Not.EqualTo(group.color));
                Assert.That(group.color, Is.Not.EqualTo(other.color));
                Assert.That(group.raycastTarget, Is.False);
            }

            static void OpenSettings()
            {
                Click("Pause Match");
                Click("Open Display Options");
                Click("Open Selection Emphasis");
            }

            static void CloseSettings()
            {
                Click("Back from Selection Emphasis");
                Click("Back from Display Options");
                Click("Resume Match");
            }
        }

        [UnityTest]
        public IEnumerator SoloGroupManagerPersistsAssignedAndClearedSlots() => VerifyGroupManager(1);

        [UnityTest]
        public IEnumerator EightMemberGroupManagerKeepsOverlappingGroupsAndStableMemberIds() => VerifyGroupManager(8);

        private IEnumerator VerifyGroupManager(int count)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.Display = new GameDisplayOptions();
            var profile = new TraitProfile();
            Assert.That(Map01Probe.PrepareRosterProbe(command, profile, count), Is.True);
            for (int i = 1; i <= Math.Min(count, 2); i++)
                GameObject.Find("Member name " + i).GetComponent<InputField>().onEndEdit.Invoke("Same name");
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var selection = command.GetComponent<UnitSelection>();
            var first = command.SquadMembers[0];
            string firstId = first.UnitId;
            selection.SelectSingle(first, false);
            selection.SetGroup(9);
            selection.SelectSquad();
            Click("Manage control groups");
            Click("Assign control group");
            Assert.That(GroupHeader(), Is.EqualTo(UiText.Get("GroupComposition", 1, count, count)));
            Assert.That(GroupMember(1), Does.Contain("1. Same name"));
            if (count == 8)
            {
                var second = command.SquadMembers[1];
                Assert.That(first.DeploymentMember.RoleId, Is.EqualTo(second.DeploymentMember.RoleId));
                Assert.That(GroupMember(2), Does.Contain("2. Same name"));
                Assert.That(GameObject.Find("Control group member 8"), Is.Not.Null);
                second.enabled = false;
                yield return null;
                Assert.That(GroupMember(2), Does.Contain(UiText.Get("GroupInactive")));
                Assert.That(GroupHeader(), Is.EqualTo(UiText.Get("GroupComposition", 1, 7, 8)));
                second.enabled = true;
                yield return null;
                Assert.That(GroupHeader(), Is.EqualTo(UiText.Get("GroupComposition", 1, 8, 8)));
            }
            foreach (var viewport in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                AssertGroupPanelFits(viewport);

            var panel = GameObject.Find("Control Group Manager").GetComponent<RectTransform>();
            var button = GameObject.Find("Assign control group").GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            var pointer = RectTransformUtility.WorldToScreenPoint(null, button.TransformPoint(button.rect.center));
            var input = command.GetComponent<RtsInputController>();
            Assert.That(input.AllowsSupplyPreview(pointer), Is.False, "Group controls must be covered by the UI raycaster.");
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Right));
                yield return null;
                Assert.That(mouse.rightButton.wasPressedThisFrame, Is.True);
                Assert.That(command.SquadMembers.All(unit => !unit.Navigation.HasDestination && unit.SkillOrders.Pending == 0), Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }

            Click("Inspect group 0");
            Assert.That(GroupHeader(), Is.EqualTo(UiText.Get("GroupComposition", 0, 1, 1)));
            Click("Select group 0");
            Assert.That(selection.Selected.Single().UnitId, Is.EqualTo(firstId));
            Assert.That(GroupMember(1), Does.Contain(UiText.Get("GroupActiveMember")));
            Click("Clear control group");
            Assert.That(selection.GroupCount(9), Is.Zero);
            Assert.That(selection.Selected.Single().UnitId, Is.EqualTo(firstId));
            Click("Inspect group 1");
            Click("Assign control group");
            Assert.That(selection.GroupCount(0), Is.EqualTo(1));
            Assert.That(GroupHeader(), Is.EqualTo(UiText.Get("GroupComposition", 1, 1, 1)));
            Click("Close control groups");

            const string slot = "Control group management";
            yield return SaveGeneratorAndReturn(profile, slot);
            var (restored, saved) = ContinueGeneratorSave(profile, slot);
            command = restored;
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;
            Assert.That(saved.squad.groups.Select(group => group.slot), Is.EqualTo(new[] { 0 }));
            Assert.That(saved.squad.groups[0].members, Is.EqualTo(new[] { firstId }));
            selection = command.GetComponent<UnitSelection>();
            selection.Clear();
            Click("Select group 1");
            Assert.That(selection.Selected.Single().UnitId, Is.EqualTo(firstId));
            Click("Manage control groups");
            Assert.That(GroupHeader(), Is.EqualTo(UiText.Get("GroupComposition", 1, 1, 1)));
            Click("Inspect group 0");
            Assert.That(GroupHeader(), Is.EqualTo(UiText.Get("GroupComposition", 0, 0, 0)));
        }

        private static void AssertGroupPanelFits(Vector2 viewport)
        {
            var panel = GameObject.Find("Control Group Manager").GetComponent<RectTransform>();
            var squad = GameObject.Find("Squad HUD").GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            var groupBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(squad, panel);
            var scaler = panel.GetComponentInParent<CanvasScaler>();
            var reference = scaler.referenceResolution;
            float scale = Mathf.Pow(viewport.x / reference.x, 1 - scaler.matchWidthOrHeight) *
                Mathf.Pow(viewport.y / reference.y, scaler.matchWidthOrHeight);
            Assert.That(groupBounds.size.x * scale, Is.LessThanOrEqualTo(viewport.x));
            Assert.That((squad.anchoredPosition.y + groupBounds.max.y) * scale, Is.LessThanOrEqualTo(viewport.y));
            foreach (Transform child in panel)
            {
                if (!child.gameObject.activeSelf) continue;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(panel, child);
                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(panel.rect.xMin));
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(panel.rect.xMax));
                Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(panel.rect.yMin));
                Assert.That(bounds.max.y, Is.LessThanOrEqualTo(panel.rect.yMax));
            }
        }

        private static string GroupHeader() => GameObject.Find("Control group composition").GetComponent<Text>().text;
        private static string GroupMember(int slot) => GameObject.Find("Control group member " + slot).GetComponent<Text>().text;

        [UnityTest]
        public IEnumerator MinimapHighlightsSelectedFriendliesAndRebuildsFromTheRestoredGroup()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.Display = new GameDisplayOptions();
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 3), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            yield return null;

            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(command.SquadMembers[0], false);
            selection.SelectSingle(command.SquadMembers[1], true);
            selection.SetGroup(0);
            yield return null;
            AssertMarkers(1, 2, 3);

            command.CycleActiveSkillUnit();
            yield return null;
            AssertMarkers(2, 1, 3);
            command.Display.Toggle(HudDisplay.MapSquad);
            yield return null;
            Assert.That(GameObject.Find("Minimap friendly 1"), Is.Null);
            command.Display.Toggle(HudDisplay.MapSquad);
            yield return null;
            AssertMarkers(2, 1, 3);

            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            var camera = command.GetComponent<RtsInputController>().CameraController;
            var map = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
            var positions = command.SquadMembers.Select(member => member.transform.position).ToArray();
            var focus = new Vector2(-400, -600);
            var point = map.rect.min + Vector2.Scale(map.rect.size, PrototypeHud.MapCoordinates(command.MinimapLayout.Bounds, focus));
            var screen = RectTransformUtility.WorldToScreenPoint(null, map.TransformPoint(point));
            Assert.That(hud.PointerOverMinimap(screen), Is.True);
            Assert.That(hud.TryPanMinimap(screen, null), Is.True);
            Assert.That(Vector2.Distance(camera.Focus, focus), Is.LessThan(.01f));
            Assert.That(command.SquadMembers.Select(member => member.transform.position), Is.EqualTo(positions));
            Assert.That(command.SquadMembers.All(member => !member.Navigation.HasDestination && member.SkillOrders.Pending == 0), Is.True);
            Assert.That(selection.Selected.Count, Is.EqualTo(2));
            var pose = camera.CaptureMatchPose();

            yield return SaveGeneratorAndReturn(profile, "Minimap selection");
            (command, _) = ContinueGeneratorSave(profile, "Minimap selection");
            command.Display = new GameDisplayOptions();
            yield return null;
            camera = command.GetComponent<RtsInputController>().CameraController;
            camera.StepPose(10);
            Assert.That(camera.CaptureMatchPose(), Is.EqualTo(pose));
            selection = command.GetComponent<UnitSelection>();
            Assert.That(selection.GroupCount(0), Is.EqualTo(2));
            selection.Clear();
            yield return null;
            Assert.That(Marker(1).rectTransform.sizeDelta.x, Is.EqualTo(4f));
            Assert.That(Marker(2).rectTransform.sizeDelta.x, Is.EqualTo(4f));
            Click("Select group 1");
            yield return null;
            AssertMarkers(command.ActiveSkillUnit == command.SquadMembers[0] ? 1 : 2,
                command.ActiveSkillUnit == command.SquadMembers[0] ? 2 : 1, 3);
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Null);

            static Image Marker(int number) => GameObject.Find("Minimap friendly " + number).GetComponent<Image>();

            static void AssertMarkers(int active, int selected, int other)
            {
                var lead = Marker(active);
                var group = Marker(selected);
                var friendly = Marker(other);
                Assert.That(lead.rectTransform.sizeDelta.x, Is.EqualTo(PrototypeHud.MinimapActiveMemberSize));
                Assert.That(group.rectTransform.sizeDelta.x, Is.EqualTo(6f));
                Assert.That(friendly.rectTransform.sizeDelta.x, Is.EqualTo(4f));
                Assert.That(lead.color, Is.Not.EqualTo(group.color));
                Assert.That(group.color, Is.Not.EqualTo(friendly.color));
                Assert.That(group.raycastTarget, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator CameraPoseSurvivesSaveAndContinue() => ContinueWithCameraPose(legacy: false);

        [UnityTest]
        public IEnumerator ContinueWithoutCameraPoseUsesMapDefaults() => ContinueWithCameraPose(legacy: true);

        private IEnumerator ContinueWithCameraPose(bool legacy)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Camera checkpoint";
            Click("Add Rifleman (3 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            yield return null;

            var camera = command.GetComponent<RtsInputController>().CameraController;
            var defaults = camera.CaptureMatchPose();
            Assert.That(defaults.zoom, Is.EqualTo(24));
            // QA43A used 170 by default and a 24-unit zoom step.
            camera.RestoreMatchPose(new MatchCameraPose { focus = new Vector2(-700, -900), pitch = 65, zoom = 146 });
            Assert.That(camera.Yaw, Is.EqualTo(defaults.yaw));
            camera.RotateWithKeys(0, -1, .1f);
            var changed = camera.CaptureMatchPose();
            Assert.That(changed.focus, Is.Not.EqualTo(defaults.focus));
            Assert.That(changed.pitch, Is.Not.EqualTo(defaults.pitch));
            Assert.That(changed.zoom, Is.Not.EqualTo(defaults.zoom));

            var encounter = command.ActiveEncounter;
            Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Recovery, "Camera recovery"), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Recovery, encounter.RunId, false, profile, out var recovery),
                Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(recovery.cameraPose, Is.EqualTo(changed));
            Click("Pause Match");
            Click("Save and End Match Session");
            Click("Confirm Match Save");
            yield return null;
            yield return null;

            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            string id = slots.Single().Id;
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, id, false, profile, out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.cameraPose, Is.EqualTo(changed));
            if (legacy)
            {
                saved.cameraPose = JsonUtility.FromJson<MapMatchCheckpoint>("{}").cameraPose;
                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
                Assert.That(store.Write(id, saved), Is.EqualTo(CheckpointStatus.Ok));
            }

            Click("Match Save Browser");
            Click("Open Manual Saves");
            Click("Continue Slot 0");
            yield return null;
            camera = command.GetComponent<RtsInputController>().CameraController;
            camera.StepPose(10);
            Assert.That(command.ActiveEncounter.CameraBookmarks.Entries, Is.Empty);
            var expected = legacy ? defaults : changed;
            Assert.That(camera.Focus, Is.EqualTo(expected.focus));
            Assert.That(camera.Pitch, Is.EqualTo(expected.pitch));
            Assert.That(camera.ZoomSize, Is.EqualTo(expected.zoom));
        }

        [UnityTest]
        public IEnumerator NormalRecoveryLoadsLatestWithoutBackupNotice() => VerifyRecoveryNotice(damagePrimary: false, damageBackup: false);

        [UnityTest]
        public IEnumerator CorruptLatestRecoveryShowsBackupNoticeAfterContinue() => VerifyRecoveryNotice(damagePrimary: true, damageBackup: false);

        [UnityTest]
        public IEnumerator CorruptRecoveryAndBackupDoNotStartAMatch() => VerifyRecoveryNotice(damagePrimary: true, damageBackup: true);

        private IEnumerator VerifyRecoveryNotice(bool damagePrimary, bool damageBackup)
        {
            string originalLanguage = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                var encounter = command.ActiveEncounter;
                var roaming = encounter.Roaming;
                for (int slot = 0; slot < roaming.Planned && roaming.Skipped < roaming.Planned; slot++)
                    roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                Assert.That(roaming.Skipped, Is.EqualTo(roaming.Planned));
                yield return null;
                Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Recovery, "Earlier"), Is.EqualTo(CheckpointStatus.Ok));
                command.SquadMembers[0].Progression.AwardExperience(100);
                Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Recovery, "Latest"), Is.EqualTo(CheckpointStatus.Ok));

                string run = encounter.RunId;
                string primary = Path.Combine(folder, "Recovery", run + ".checkpoint");
                string backup = primary + ".bak";
                if (damagePrimary) File.WriteAllText(primary, "fixture: damaged latest");
                if (damageBackup) File.WriteAllText(backup, "fixture: damaged backup");
                byte[] primaryBefore = File.ReadAllBytes(primary);
                byte[] backupBefore = File.ReadAllBytes(backup);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                yield return null;
                Click("Match Save Browser");
                var resume = GameObject.Find("Continue Slot 0").GetComponent<Button>();
                Assert.That(resume.interactable, Is.EqualTo(!damageBackup));
                if (damageBackup)
                {
                    Assert.That(GameObject.Find("Save Menu Card").GetComponentsInChildren<Text>()
                        .Any(label => label.text.Contains(UiText.Get("SaveStatusCorrupt"))), Is.True);
                    Assert.That(command.ActiveEncounter, Is.Null);
                }
                else
                {
                    Assert.That(resume.GetComponentInChildren<Text>().text,
                        Is.EqualTo(UiText.Get(damagePrimary ? "SaveLoadBackup" : "SaveLoad")));
                    Click("Continue Slot 0");
                    yield return null;
                    Assert.That(command.ActiveEncounter.RunId, Is.EqualTo(run));
                    Assert.That(command.SquadMembers[0].Progression.Level, Is.EqualTo(damagePrimary ? 1 : 2));
                    var status = GameObject.Find("Status").GetComponent<Text>();
                    if (damagePrimary)
                    {
                        Assert.That(status.text, Is.EqualTo("Resumed from backup."));
                        if (UiText.KoreanAvailable)
                        {
                            UiText.SetLanguage(UiText.KoreanCode, persist: false);
                            Assert.That(status.text, Is.EqualTo("백업 저장으로 이어했습니다."));
                        }
                    }
                    else Assert.That(status.text, Does.Not.Contain("backup"));
                }

                Assert.That(File.ReadAllBytes(primary), Is.EqualTo(primaryBefore));
                Assert.That(File.ReadAllBytes(backup), Is.EqualTo(backupBefore));
                Assert.That(profile.MatchHistoryCount, Is.Zero);
            }
            finally { UiText.SetLanguage(originalLanguage, persist: false); }
        }

        [UnityTest]
        public IEnumerator CorruptRecoveryOffersBackupAndDeletingConfirmedSlotKeepsOtherSlots()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Click("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var saves = command.PlayerSaves;
            Assert.That(saves.Save(encounter, MatchSaveType.Recovery, "Recovery"), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saves.Save(encounter, MatchSaveType.Recovery, "Recovery"), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saves.Save(encounter, MatchSaveType.Manual, "Manual"), Is.EqualTo(CheckpointStatus.Ok));
            string run = encounter.RunId;
            string path = Path.Combine(folder, "Recovery", run + ".checkpoint");
            File.WriteAllText(path, "damaged");
            Assert.That(saves.Read(MatchSaveType.Recovery, run, false, null, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(saves.Save(encounter, MatchSaveType.Recovery, "Recovery"), Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(saves.Read(MatchSaveType.Recovery, run, true, null, out _), Is.EqualTo(CheckpointStatus.Ok));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            yield return null;
            Click("Match Save Browser");
            Assert.That(GameObject.Find("Continue Slot 0").GetComponent<Button>().interactable, Is.True);
            Click("Delete Slot 0");
            Click("Cancel Save Menu Action");
            Assert.That(File.Exists(path), Is.True);
            Click("Delete Slot 0");
            Click("Confirm Save Menu Action");
            Assert.That(saves.List(MatchSaveType.Recovery, out var recovery), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(recovery, Is.Empty);
            Assert.That(saves.List(MatchSaveType.Manual, out var manual), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(manual.Count, Is.EqualTo(1));
            Assert.That(saves.Discard(run), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(new PlayerMatchSaves(folder).Read(MatchSaveType.Manual, manual[0].Id, false, null, out _),
                Is.EqualTo(CheckpointStatus.Ended));
        }

        [UnityTest]
        public IEnumerator ResumingRecoveryBackupAllowsFreshRecoveryAndKeepsLastGoodBytes()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Click("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            string run = encounter.RunId;
            var saves = command.PlayerSaves;
            Assert.That(saves.Save(encounter, MatchSaveType.Recovery, "Recovery"), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saves.Save(encounter, MatchSaveType.Recovery, "Recovery"), Is.EqualTo(CheckpointStatus.Ok));
            string path = Path.Combine(folder, "Recovery", run + ".checkpoint");
            byte[] previous = File.ReadAllBytes(path + ".bak");
            File.WriteAllText(path, "interrupted primary");
            Assert.That(saves.Save(encounter, MatchSaveType.Recovery, "Recovery"), Is.EqualTo(CheckpointStatus.Corrupt));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            yield return null;
            Click("Match Save Browser");
            Click("Continue Slot 0");
            yield return null;

            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(encounter.RunId, Is.EqualTo(run));
            Assert.That(File.ReadAllText(path), Is.EqualTo("interrupted primary"));
            Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Recovery, "Resumed recovery"),
                Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Recovery, run, false, null, out var current),
                Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(current.runId, Is.EqualTo(run));
            Assert.That(current.slotName, Is.EqualTo("Resumed recovery"));
            Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(previous));

            File.WriteAllText(path, "second interruption");
            Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Recovery, "Recovery"),
                Is.EqualTo(CheckpointStatus.Corrupt));
            Assert.That(File.ReadAllBytes(path + ".bak"), Is.EqualTo(previous));
        }

        [UnityTest]
        public IEnumerator LargeDetachedMetadataCheckpointKeepsHealthyBackupThroughFailedAndSuccessfulRepair()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Click("Use default squad");
            yield return null;
            Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            saved.kind = MapMatchCheckpoint.PlayerKind;
            saved.slotName = "Large metadata baseline";
            const int count = 10693;
            var metadata = new RevealCheckpoint[count];
            for (int index = 0; index < count; index++)
                metadata[index] = new RevealCheckpoint
                {
                    id = Guid.NewGuid().ToString("N"), point = new Vector3(index % 100, 0, index / 100),
                    remaining = 15, radius = 2, planar = true
                };
            saved.entities.flares = metadata;

            string directory = Path.Combine(folder, "Stress");
            var store = new MatchCheckpointStore(directory);
            string slot = saved.runId;
            string primary = Path.Combine(directory, slot + ".checkpoint");
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            Assert.That(store.Write(slot, saved), Is.EqualTo(CheckpointStatus.Ok));
            long firstWriteMs = elapsed.ElapsedMilliseconds;
            long backupTicks = saved.savedUtcTicks;
            saved.savedUtcTicks++;
            saved.slotName = "Second snapshot";
            Assert.That(store.Write(slot, saved), Is.EqualTo(CheckpointStatus.Ok));
            byte[] goodBackup = File.ReadAllBytes(primary + ".bak");
            File.WriteAllText(primary, "incomplete");

            using (new FileStream(primary, FileMode.Open, FileAccess.Read, FileShare.Read))
                Assert.That(store.Write(slot, saved, backupTicks), Is.EqualTo(CheckpointStatus.IoFailure));
            Assert.That(File.ReadAllText(primary), Is.EqualTo("incomplete"));
            Assert.That(File.ReadAllBytes(primary + ".bak"), Is.EqualTo(goodBackup));
            Assert.That(Directory.GetFiles(directory, "*.tmp"), Is.Empty);

            elapsed.Restart();
            saved.slotName = "Repaired snapshot";
            Assert.That(store.Write(slot, saved, backupTicks), Is.EqualTo(CheckpointStatus.Ok));
            long repairMs = elapsed.ElapsedMilliseconds;
            elapsed.Restart();
            var reopened = new MatchCheckpointStore(directory);
            Assert.That(reopened.Read(slot, out var current), Is.EqualTo(CheckpointStatus.Ok));
            long readMs = elapsed.ElapsedMilliseconds;
            Assert.That(current.slotName, Is.EqualTo("Repaired snapshot"));
            Assert.That(current.runId, Is.EqualTo(slot));
            Assert.That(current.squad.teamName, Is.EqualTo(saved.squad.teamName));
            Assert.That(current.elapsed, Is.EqualTo(saved.elapsed));
            Assert.That(current.entities.flares.Select(row => row.id), Is.EqualTo(metadata.Select(row => row.id)));
            Assert.That(File.ReadAllBytes(primary + ".bak"), Is.EqualTo(goodBackup));
            Assert.That(reopened.Read(slot, out var previous, previous: true), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(previous.entities.flares.Length, Is.EqualTo(count));
            Assert.That(previous.slotName, Is.EqualTo("Large metadata baseline"));
            Debug.Log($"TFCORE16D detached metadata count={count}, primaryBytes={new FileInfo(primary).Length}, " +
                $"backupBytes={goodBackup.Length}, firstWriteMs={firstWriteMs}, repairMs={repairMs}, readMs={readMs}");
        }

        [UnityTest]
        public IEnumerator PendingInstallationsAndRecoveryResumeIndependentlyFromPlayerMenu()
        {
            yield return ResumeInstallationFixture(8, false);
        }

        [UnityTest]
        public IEnumerator SoloPendingLightResumesFromPlayerMenu()
        {
            yield return ResumeInstallationFixture(1, false);
        }

        [UnityTest]
        public IEnumerator EngineerFacilitiesPlaceRepairRecoverAndResumeWithoutSpecialEffects()
        {
            const string team = "Engineer facility lifecycle";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            if (GameObject.Find("Unlock engineer")?.GetComponent<Button>()?.interactable == true)
                Click("Unlock engineer");
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            var air = ClassSkills.EngineerAirInstallation;
            var ground = ClassSkills.EngineerGroundInstallation;
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            unit.Progression.AwardExperience(100000);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            Click("Invest W");
            Click("Invest E");
            Click("Invest E");
            Click("Invest Training");
            Click("Invest Training");
            Assert.That(hud.ToggleSkillInvestment(), Is.True);
            yield return new WaitForSecondsRealtime(.15f);

            var map = Resources.FindObjectsOfTypeAll<Map01Layout>().Single();
            var pads = map.terrainZones.Where(zone => zone.floor == 1 && zone.allowsPlacement)
                .Select(zone => new Vector3(zone.bounds.center.x, 0, zone.bounds.center.y))
                .Select(center => new[] { center + Vector3.back * 6, center, center + Vector3.forward * 6 })
                .First(points => points.All(point =>
                    encounter.PlacementFloors.CheckPlacement(point, Time.timeAsDouble) == MapPlacementResult.Placed));

            StandNear(pads[1]);
            double energy = actor.Energy;
            Assert.That(Place(GrowthSkill.W, pads[0]), Is.Not.EqualTo(SkillResult.Preparing));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(unit.SkillOrders.Read(air, Time.timeAsDouble).Seconds, Is.Zero);
            StandNear(pads[0]);
            Assert.That(Place(GrowthSkill.W, pads[0]), Is.EqualTo(SkillResult.Preparing));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Cancelled));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(encounter.EngineerFacilitiesOwned(unit, InstallationKind.EngineerAirFacility), Is.Zero);

            var airObject = Complete(GrowthSkill.W, air, pads[0]);
            Assert.That(airObject.Kind, Is.EqualTo(InstallationKind.EngineerAirFacility));
            Assert.That(airObject.Owner, Is.SameAs(unit));
            double afterAir = actor.Energy;
            Assert.That(Place(GrowthSkill.E, pads[0]), Is.Not.EqualTo(SkillResult.Preparing));
            Assert.That(actor.Energy, Is.EqualTo(afterAir));
            Assert.That(unit.SkillOrders.Read(ground, Time.timeAsDouble).Seconds, Is.Zero);
            unit.SkillOrders.ReduceRemainingCooldown(air, Time.timeAsDouble, 0);
            StandNear(pads[1]);
            Assert.That(Place(GrowthSkill.W, pads[1]), Is.Not.EqualTo(SkillResult.Preparing));
            Assert.That(actor.Energy, Is.EqualTo(afterAir));
            var groundObject = Complete(GrowthSkill.E, ground, pads[1]);
            Assert.That(groundObject.Kind, Is.EqualTo(InstallationKind.EngineerGroundFacility));

            Assert.That(groundObject.TransferEnergy(20), Is.EqualTo(20));
            groundObject.Advance(5);
            Assert.That(groundObject.Energy, Is.EqualTo(285));
            groundObject.Advance(50);
            Assert.That(groundObject.Energy, Is.EqualTo(300));
            groundObject.TransferEnergy(30);
            groundObject.Damage(80);
            double damagedHP = groundObject.Health;
            Assert.That(encounter.BeginRepair(actor, groundObject), Is.True);
            encounter.AdvanceInstallations(Time.timeAsDouble, .5f);
            Assert.That(groundObject.Health, Is.GreaterThan(damagedHP + 20).And.LessThan(300));
            Assert.That(encounter.CancelInstallationOrder(actor), Is.True);

            var airId = airObject.EntityId;
            var groundId = groundObject.EntityId;
            yield return SaveGeneratorAndReturn(profile, team);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            input = command.GetComponent<RtsInputController>();
            Assert.That(unit.Progression.SkillRank(GrowthSkill.W), Is.EqualTo(1));
            Assert.That(unit.Progression.SkillRank(GrowthSkill.E), Is.EqualTo(2));
            airObject = encounter.Installations.Single(value => value.EntityId == airId);
            groundObject = encounter.Installations.Single(value => value.EntityId == groundId);
            var stored = saved.entities.installations.Single(value => value.id == groundId.ToString("N"));
            Assert.That(groundObject.Owner, Is.SameAs(unit));
            Assert.That(groundObject.Health, Is.EqualTo(stored.health));
            Assert.That(groundObject.Energy, Is.EqualTo(stored.energy));
            Assert.That(unit.SkillOrders.Read(ground, Time.timeAsDouble).Seconds,
                Is.EqualTo(saved.squad.members.Single().skills.Single(row => row.id == ground.Id).remaining).Within(.001));
            yield return new WaitForSecondsRealtime(.15f);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            StandNear(pads[0]);
            Assert.That(encounter.BeginRecovery(actor, airObject, Time.timeAsDouble), Is.True);
            encounter.AdvanceInstallations(Time.timeAsDouble + Encounter.InstallationRecoverySeconds, .01f);
            Assert.That(encounter.EngineerFacilitiesOwned(unit, InstallationKind.EngineerAirFacility), Is.Zero);
            Assert.That(encounter.EngineerFacilitiesOwned(unit, InstallationKind.EngineerGroundFacility), Is.EqualTo(1));
            StandNear(pads[2]);
            Assert.That(Complete(GrowthSkill.W, air, pads[2]).EntityId, Is.Not.EqualTo(airId));

            void StandNear(Vector3 point) =>
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.right), Is.True);

            SkillResult Place(GrowthSkill slot, Vector3 point)
            {
                Click("Skill " + slot);
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }

            InstalledStructure Complete(GrowthSkill slot, SkillDefinition skill, Vector3 point)
            {
                double start = Time.timeAsDouble;
                double before = actor.Energy;
                int count = encounter.Installations.Count;
                Assert.That(Place(slot, point), Is.EqualTo(SkillResult.Preparing));
                unit.SkillOrders.Advance(start + 1.49);
                Assert.That(encounter.Installations.Count, Is.EqualTo(count));
                Assert.That(actor.Energy, Is.EqualTo(before));
                unit.SkillOrders.Advance(start + 1.5);
                Assert.That(unit.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(before - 40));
                Assert.That(unit.SkillOrders.Read(skill, start + 1.5).Seconds, Is.EqualTo(60).Within(.001));
                var built = encounter.Installations.Last();
                Assert.That((built.Health, built.MaximumHealth, built.Energy, built.MaximumEnergy, built.Timed),
                    Is.EqualTo((300d, 300d, 300d, 300d, false)));
                return built;
            }
        }

        [UnityTest]
        public IEnumerator BarricadeTooltipSeparatesChargesFromActivePlacementsAcrossContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(10000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Click("Unlock engineer");
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Placement status";
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            var skill = ClassSkills.EngineerBarricade;
            var input = command.GetComponent<RtsInputController>();
            Assert.That(member.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return InspectStatus(0, 1);

            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().Single();
            var pads = layout.terrainZones.Where(zone => zone.floor == 1 && zone.allowsPlacement)
                .Select(zone => new Vector3(zone.bounds.center.x, 0, zone.bounds.center.y))
                .Select(center => new[] { center + Vector3.back * 9, center + Vector3.back * 3,
                    center + Vector3.forward * 3, center + Vector3.forward * 9 })
                .First(points => points.All(point =>
                    encounter.PlacementFloors.CheckPlacement(point, Time.timeAsDouble) == MapPlacementResult.Placed));

            StandNear(pads[0]);
            double initial = actor.Energy;
            Assert.That(StartPlacement(pads[0]), Is.EqualTo(SkillResult.Preparing));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Cancelled));
            Assert.That(actor.Energy, Is.EqualTo(initial));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(1));
            Assert.That(encounter.SkillBarricadesOwned(member), Is.Zero);

            for (int i = 0; i < 3; i++)
            {
                StandNear(pads[i]);
                double start = Time.timeAsDouble;
                double energy = actor.Energy;
                Assert.That(StartPlacement(pads[i]), Is.EqualTo(SkillResult.Preparing));
                member.SkillOrders.Advance(start + 1.49);
                Assert.That(encounter.SkillBarricadesOwned(member), Is.EqualTo(i));
                Assert.That(member.SkillOrders.Read(skill, start + 1.49).Charges, Is.EqualTo(1));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                member.SkillOrders.Advance(start + 1.5);
                Assert.That(member.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(energy - 40));
                Assert.That(encounter.SkillBarricadesOwned(member), Is.EqualTo(i + 1));
                var status = member.SkillOrders.Read(skill, start + 1.5);
                Assert.That(status.Charges, Is.Zero);
                Assert.That(status.Seconds, Is.EqualTo(15).Within(.001));
                Assert.That(encounter.Installations.Last().BaseMaximumHealth, Is.EqualTo(500));
                if (i < 2)
                {
                    Assert.That(member.SkillOrders.Read(skill, start + 16.49).Charges, Is.Zero);
                    Assert.That(member.SkillOrders.Read(skill, start + 16.5).Charges, Is.EqualTo(1));
                }
            }
            yield return InspectStatus(3, 0);
            var stored = encounter.Installations.ToDictionary(item => item.EntityId, item => item.Health);
            yield return SaveGeneratorAndReturn(profile, "Placement status");
            MapMatchCheckpoint save;
            (command, save) = ContinueGeneratorSave(profile, "Placement status");
            encounter = command.ActiveEncounter;
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            input = command.GetComponent<RtsInputController>();
            Assert.That(encounter.SkillBarricadesOwned(member), Is.EqualTo(3));
            Assert.That(encounter.Installations.Select(item => item.EntityId), Is.EquivalentTo(stored.Keys));
            Assert.That(encounter.Installations.All(item => item.Health == stored[item.EntityId]), Is.True);
            var restored = member.SkillOrders.Read(skill, Time.timeAsDouble);
            Assert.That(restored.Charges, Is.Zero);
            Assert.That(restored.Seconds, Is.EqualTo(save.squad.members[0].skills.Single(row => row.id == skill.Id).remaining).Within(.001));
            yield return null;
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return InspectStatus(3, 0);

            member.SkillOrders.ReduceRemainingCooldown(skill, Time.timeAsDouble, 0);
            StandNear(pads[3]);
            double beforeCap = actor.Energy;
            Assert.That(StartPlacement(pads[3]), Is.Not.EqualTo(SkillResult.Preparing));
            Assert.That(actor.Energy, Is.EqualTo(beforeCap));
            Assert.That(encounter.SkillBarricadesOwned(member), Is.EqualTo(3));
            Assert.That(member.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(1));
            yield return InspectStatus(3, 1);

            SkillResult StartPlacement(Vector3 point)
            {
                Click("Skill Q");
                Assert.That(input.AimingSkill, Is.True);
                return input.SubmitAimedSkill(new SkillTarget(point));
            }

            void StandNear(Vector3 point)
            {
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.right), Is.True);
                Assert.That(Vector3.Distance(member.transform.position, point), Is.LessThanOrEqualTo(1));
            }

            static IEnumerator InspectStatus(int active, int charges)
            {
                var button = GameObject.Find("Skill Q");
                double deadline = Time.realtimeSinceStartupAsDouble + 2;
                while (button == null && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    yield return null;
                    button = GameObject.Find("Skill Q");
                }
                Assert.That(button, Is.Not.Null);
                var events = button.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                events.OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.15f);
                var label = GameObject.Find("Training Tooltip").GetComponent<Text>();
                Assert.That(label.text, Does.Contain(UiText.Get("SkillBarricadeActive", active, 3)));
                Assert.That(label.text, Does.Contain(UiText.Get("SkillBarricadeCharges", 40, charges, 1)));
                Assert.That(label.text.Contains(UiText.Get("SkillBarricadeAtLimit")), Is.EqualTo(active == 3));
                if (charges == 0)
                {
                    var command = Object.FindFirstObjectByType<UnitCommand>();
                    double remaining = command.ActiveSkillUnit.SkillOrders.Read(ClassSkills.EngineerBarricade, Time.timeAsDouble).Seconds;
                    double seconds = Math.Ceiling(remaining);
                    Assert.That(label.text, Does.Contain(UiText.Get("SkillBarricadeNextCharge", seconds))
                        .Or.Contain(UiText.Get("SkillBarricadeNextCharge", seconds + 1)));
                }
                Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height));
                events.OnPointerExit(null);
            }
        }

        [UnityTest]
        public IEnumerator PreparedBarricadeSkillKeepsItsChargeUntilCompletionAfterContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(10000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            Click("Unlock engineer");
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Barricade checkpoint";
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            var unit = command.SquadMembers[0];
            var skill = ClassSkills.EngineerBarricade;
            var pad = new Vector3(-1096, 0, -1165);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad, Vector3.back), Is.True);
            unit.Progression.AwardExperience(100);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Q, 0), Is.EqualTo(InvestmentResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var actor = unit.GetComponent<Combatant>();
            double before = actor.Energy;
            Assert.That(command.UseSkill(unit, skill, new SkillTarget(pad), false), Is.EqualTo(SkillResult.Preparing));
            Click("Pause Match");
            Click("Save and End Match Session");
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Click("Match Save Browser");
            Click("Continue Slot 0");
            yield return null;
            unit = command.SquadMembers[0];
            actor = unit.GetComponent<Combatant>();
            double now = Time.timeAsDouble;
            Assert.That(actor.Energy, Is.EqualTo(before).Within(.2));
            Assert.That(unit.SkillOrders.Read(skill, now).Charges, Is.EqualTo(1));
            Assert.That(command.ActiveEncounter.Installations, Is.Empty);
            unit.SkillOrders.Advance(now + 3);
            unit.SkillOrders.Advance(now + 4);
            Assert.That(actor.Energy, Is.EqualTo(before - 40).Within(.2));
            Assert.That(unit.SkillOrders.Read(skill, now + 4).Charges, Is.Zero);
            Assert.That(command.ActiveEncounter.Installations.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator MissingItemReferenceCancelsInstallationWithoutConsumption()
        {
            yield return ResumeInstallationFixture(1, true);
        }

        private IEnumerator ResumeInstallationFixture(int count, bool corruptReference)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, count), Is.True);
            yield return null;
            var fixture = new Map01Probe.InstallationResumeFixture();
            Assert.That(fixture.Prepare(command, count), Is.True, "prepare installations");
            Click("Pause Match");
            Click("Save and End Match Session");
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(slots.Count, Is.EqualTo(1));
            var id = slots[0].Id;
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, id, false, profile, out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.diagnosticResumeVersion, Is.EqualTo(2));
            Assert.That(saved.installationOrders.Length, Is.EqualTo(count > 1 ? 3 : 1));
            if (corruptReference)
            {
                saved.installationOrders[0].reference = Guid.NewGuid().ToString("N");
                var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
                Assert.That(store.Write(id, saved), Is.EqualTo(CheckpointStatus.Ok));
            }
            Click("Match Save Browser");
            Click("Continue Slot 0");
            yield return null;
            Assert.That(fixture.CheckResume(command, corruptReference), Is.True, "resume and complete only valid orders");
        }

        [UnityTest]
        public IEnumerator ProductionMountedInstallationFarmsCancelsSeatsRecoversAndRestores()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers[0];
            var companion = command.SquadMembers[1];
            var actor = member.GetComponent<Combatant>();
            var pad = Map01Probe.CampfirePad;
            encounter.AdvanceFarm(2100);
            var crate = encounter.SupplyCrates.FirstOrDefault(value => value.Source == SupplySource.Farm &&
                !value.IsEmpty && value.Equipment?.Id == EquipmentContent.OccupiedStationId);
            Assert.That(crate, Is.Not.Null);
            Assert.That(crate.ItemCount, Is.EqualTo(1));
            Assert.That(member.Navigation.Agent.Warp(crate.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(member, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var item = member.Inventory.At(0);
            Assert.That(item.Definition.StackLimit, Is.EqualTo(1));
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(companion, pad, Vector3.forward), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);

            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            Assert.That(command.PlaceInventoryFlare(member, 0, item, pad), Is.EqualTo(SupplyActionResult.Installing));
            double started = Time.timeAsDouble;
            encounter.AdvanceInstallations(started + 2.49, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            Assert.That(member.Inventory.At(0), Is.SameAs(item));
            Assert.That(command.PlaceInventoryFlare(member, 0, item, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.51, .01f);
            var station = encounter.Installations.Single();
            var stationId = station.EntityId;
            Assert.That(station.Owner, Is.SameAs(member));
            Assert.That(station.BaseMaximumHealth, Is.EqualTo(300));
            Assert.That(station.Energy, Is.EqualTo(300));
            Assert.That(member.Inventory.At(0), Is.Null);
            station.Damage(20);
            double damagedHealth = station.Health;
            Assert.That(damagedHealth, Is.LessThan(station.MaximumHealth));

            command.GetComponent<RtsInputController>().SelectInstallation(station);
            yield return null;
            Click("Operate installation");
            Assert.That(station.Occupant, Is.SameAs(actor));
            Assert.That(encounter.ToggleStationSeat(companion.GetComponent<Combatant>(), station), Is.False);
            Assert.That(encounter.BeginRecovery(actor, station, Time.timeAsDouble), Is.False);
            Assert.That(GameObject.Find("Station resource cycle"), Is.Null);
            Assert.That(encounter.ToggleStationResource(actor, station), Is.False);

            const string save = "Production mounted installation";
            yield return SaveGeneratorAndReturn(profile, save);
            (command, _) = ContinueGeneratorSave(profile, save);
            yield return null;
            encounter = command.ActiveEncounter;
            member = command.SquadMembers[0];
            actor = member.GetComponent<Combatant>();
            station = encounter.Installations.Single();
            Assert.That(station.EntityId, Is.EqualTo(stationId));
            Assert.That(station.Item.InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(station.Owner, Is.SameAs(member));
            Assert.That(station.Occupant, Is.SameAs(actor));
            Assert.That(station.Health, Is.InRange(damagedHealth, damagedHealth + 2));
            Assert.That(station.Energy, Is.EqualTo(300));
            Assert.That(station.StationRunning, Is.False);

            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            command.GetComponent<RtsInputController>().SelectInstallation(station);
            yield return null;
            Click("Operate installation");
            Assert.That(station.Occupant, Is.Null);
            yield return null;
            Click("Recover installation");
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.1, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            var recovered = member.Inventory.At(0);
            Assert.That(recovered.InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(recovered.InstallationHealth, Is.EqualTo(station.Health));
            Assert.That(recovered.InstallationEnergy, Is.EqualTo(300));
            Assert.That(command.PlaceInventoryFlare(member, 0, recovered, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.51, .01f);
            station = encounter.Installations.Single();
            station.Damage(10000);
            Assert.That(station.WasDestroyed, Is.True);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(member.Inventory.At(0), Is.Null);
            Assert.That(encounter.CaptureCheckpoint(out var afterRemoval), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(afterRemoval.entities.installations, Is.Empty);
        }

        [UnityTest]
        public IEnumerator OccupiedInstallationLootUiAndSaveKeepOneSeatAndResourceState()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder, scheduledLootQa: true, scheduledSeatQa: true);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers[0];
            var companion = command.SquadMembers[1];
            var actor = member.GetComponent<Combatant>();
            var pad = Map01Probe.CampfirePad;
            var definition = InventoryCatalog.FindPickup(EquipmentContent.OccupiedStationId);
            Assert.That(definition.StackLimit, Is.EqualTo(1));
            var crate = encounter.SupplyCrates.FirstOrDefault(value => value.Source == SupplySource.ScheduledFarmQa &&
                value.Equipment.Id == definition.Id);
            Assert.That(encounter.CaptureCheckpoint(out var initial), Is.EqualTo(CheckpointStatus.Ok));
            if (initial.matchSeed == 8)
            {
                Assert.That(crate, Is.Not.Null, "Seed 8 selects the approved 5% installation slot in the opening bundle.");
                Assert.That(encounter.ScheduledLoot.SuccessfulItems(definition.Id), Is.EqualTo(1));
            }
            Debug.Log($"CORE35D actual QA station bundles: {encounter.ScheduledLoot.SuccessfulItems(definition.Id)}.");
            if (crate == null)
            {
                crate = new SupplyCrate(member.transform.position, new[] { new ItemInstance(definition) }, 3.5f);
                ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, crate);
            }
            Assert.That(member.Navigation.Agent.Warp(crate.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(member, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var item = member.Inventory.At(0);
            Assert.That(item.Definition.Id, Is.EqualTo(definition.Id));
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(companion, pad, Vector3.forward), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            Assert.That(command.PlaceInventoryFlare(member, 0, item, pad + Vector3.forward * 3),
                Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(command.PlaceInventoryFlare(member, 0, item, pad), Is.EqualTo(SupplyActionResult.Installing));
            double placedAt = Time.timeAsDouble;
            encounter.AdvanceInstallations(placedAt + 2.49, .01f);
            Assert.That(member.Inventory.At(0), Is.SameAs(item));
            Assert.That(encounter.Installations, Is.Empty);
            encounter.AdvanceInstallations(placedAt + 2.51, .01f);
            var station = encounter.Installations.Single();
            var stationId = station.EntityId;
            string memberId = member.UnitId;
            Assert.That(station.BaseMaximumHealth, Is.EqualTo(300));
            Assert.That(station.Energy, Is.EqualTo(300));
            Assert.That(member.Inventory.At(0), Is.Null);
            command.GetComponent<RtsInputController>().SelectInstallation(station);
            yield return null;
            Click("Operate installation");
            Assert.That(station.Occupant, Is.SameAs(actor));
            Assert.That(encounter.ToggleStationSeat(companion.GetComponent<Combatant>(), station), Is.False);
            Assert.That(encounter.BeginRecovery(actor, station, Time.timeAsDouble), Is.False);
            Assert.That(command.MoveSelected(pad + Vector3.back * 6).Status, Is.Not.EqualTo(MoveCommandStatus.Success));
            Assert.That(member.Navigation.HasDestination, Is.False);
            Click("Station resource cycle");
            double before = station.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble, 1);
            Assert.That(station.Energy, Is.EqualTo(before - 1).Within(.001));

            yield return SaveGeneratorAndReturn(profile, "Occupied station QA");
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder, scheduledLootQa: true, scheduledSeatQa: true);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Occupied station QA");
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            station = encounter.Installations.Single();
            member = command.SquadMembers.Single(value => value.UnitId == memberId);
            actor = member.GetComponent<Combatant>();
            Assert.That(station.EntityId, Is.EqualTo(stationId));
            Assert.That(station.Item.InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(station.Occupant, Is.SameAs(actor));
            Assert.That(station.StationRunning, Is.True);
            Assert.That(station.Energy, Is.EqualTo(saved.entities.installations.Single().energy));
            Assert.That(member.Navigation.OccupiedStation, Is.SameAs(station));
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            command.GetComponent<RtsInputController>().SelectInstallation(station);
            for (int frame = 0; frame < 8 && GameObject.Find("Operate installation") == null; frame++)
                yield return null;
            Assert.That(command.AcceptsWorldInput, Is.True);
            Assert.That(command.MoveSelected(pad + Vector3.back * 6).Status, Is.Not.EqualTo(MoveCommandStatus.Success));
            station.Advance(300);
            Assert.That(station.Energy, Is.Zero);
            Assert.That(station.StationRunning, Is.False);
            Click("Operate installation");
            Assert.That(station.Occupant, Is.Null);
            Assert.That(station.StationRunning, Is.False);
            Assert.That(member.Navigation.OccupiedStation, Is.Null);
            Assert.That(member.Navigation.IsReady, Is.True);
            before = station.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble, .5f);
            Assert.That(station.Energy, Is.EqualTo(Math.Min(300, before + .5)).Within(.001));
            Assert.That(command.MoveSelected(pad + Vector3.back * 6).Status, Is.EqualTo(MoveCommandStatus.Success));
            command.Issue(Order.Stop);

            var health = station.CaptureInstallation(Time.timeAsDouble, 1);
            health.health = 269.9;
            station.RestoreInstallation(health);
            Assert.That(encounter.BeginRecovery(actor, station, Time.timeAsDouble), Is.False);
            health.health = 270;
            station.RestoreInstallation(health);
            Assert.That(encounter.BeginRecovery(actor, station, Time.timeAsDouble), Is.True);
            double recoverAt = Time.timeAsDouble;
            encounter.AdvanceInstallations(recoverAt + 1.99, .01f);
            Assert.That(station.Active, Is.True);
            double restoredHealth = station.Health, restoredEnergy = station.Energy;
            encounter.AdvanceInstallations(recoverAt + 2.01, .01f);
            Assert.That(station.Active, Is.False);
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(member.Inventory.At(0).InstallationHealth, Is.EqualTo(restoredHealth).Within(.001));
            Assert.That(member.Inventory.At(0).InstallationEnergy, Is.EqualTo(restoredEnergy).Within(.001));
        }

        [UnityTest]
        public IEnumerator ApprovedBasicSupplyPlacesRealBundlesAndContinuesThroughMapMenu()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.ScheduledLoot, Is.Null);
            var map = Resources.FindObjectsOfTypeAll<Map01Layout>().Single(asset => asset.name == "Map01Layout");
            var terrain = new MapSupplyPlacement(map);
            var approved = FarmPolicy.ApprovedBasicSupplies.ToDictionary(entry => entry.id, entry => entry.quantity);
            Assert.That(encounter.Farming.GuaranteedRolls, Is.EqualTo(70));
            var start = BasicGround();
            Assert.That(start.Length, Is.EqualTo(encounter.Farming.SpawnedConsumables));
            Assert.That(start.Length, Is.EqualTo(70));
            VerifyBundles(start);
            foreach (var region in map.regions)
            {
                float radius = map.farmingRegionRadius;
                Assert.That(start.Count(crate => Mathf.Abs(crate.Position.x - region.center.x) <= radius &&
                    Mathf.Abs(crate.Position.z - region.center.y) <= radius), Is.GreaterThanOrEqualTo(map.farming.minimumPerRegion), region.id);
            }

            var treatment = start.First(crate => crate.Equipment.Id == "treatment");
            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(treatment.Position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            Click("Take Treatment Button");
            Assert.That(treatment.IsEmpty, Is.True);
            Assert.That(unit.Inventory.Quantity(0), Is.EqualTo(2));
            var retained = BasicGround().Select(crate => crate.EntityId).ToArray();
            var firstInventoryItem = unit.Inventory.At(0).InstanceId;

            yield return SaveGeneratorAndReturn(profile, "Approved basic supply");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Approved basic supply");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(saved.entities.farm.basicSupplyVersion, Is.EqualTo(1));
            Assert.That(command.SquadMembers.Single().Inventory.At(0).InstanceId, Is.EqualTo(firstInventoryItem));
            Assert.That(BasicGround().Select(crate => crate.EntityId), Is.EquivalentTo(retained));
            encounter.AdvanceFarm(209.99);
            Assert.That(encounter.Farming.GuaranteedRolls, Is.EqualTo(70));
            encounter.AdvanceFarm(210);
            Assert.That(encounter.Farming.GuaranteedRolls, Is.EqualTo(140));
            var next = BasicGround().Where(crate => !retained.Contains(crate.EntityId)).ToArray();
            Assert.That(next.Length, Is.EqualTo(70));
            VerifyBundles(next);
            Assert.That(next.Any(crate => crate.EntityId == treatment.EntityId), Is.False);
            encounter.AdvanceFarm(210);
            Assert.That(BasicGround().Length, Is.EqualTo(139));
            Debug.Log($"TFCORE38D: start={start.Length}/70, next={next.Length}/70, startItems={start.Sum(crate => approved[crate == treatment ? "treatment" : crate.Equipment.Id])}, nextItems={next.Sum(crate => approved[crate.Equipment.Id])}, regions={map.regions.Length}.");

            SupplyCrate[] BasicGround() => encounter.SupplyCrates.Where(crate =>
                crate.Source == SupplySource.Farm && !crate.IsEmpty && crate.Equipment != null &&
                approved.ContainsKey(crate.Equipment.Id)).ToArray();

            void VerifyBundles(SupplyCrate[] crates)
            {
                foreach (var crate in crates)
                {
                    Assert.That(terrain.TryResolve(crate.Position, 1, out _), Is.True);
                    var items = crate.CaptureSupply(Time.timeAsDouble, 1).items;
                    Assert.That(items.Length, Is.EqualTo(approved[crate.Equipment.Id]), crate.Equipment.Id);
                    if (crate.Equipment.Id == "ammo.box")
                        Assert.That(items.Single().contents.Length, Is.EqualTo(4));
                }
            }
        }

        [UnityTest]
        public IEnumerator ProvisionalFixedSupportDoesNotRespawnAfterPickupAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var map = Resources.FindObjectsOfTypeAll<Map01Layout>().First(asset => asset.name == "Map01Layout");
            var terrain = new MapSupplyPlacement(map);
            var fixedCrates = AvailableFixed();
            Assert.That(fixedCrates.Length, Is.EqualTo(16));
            var settings = command.EncyclopediaEquipment.Supplies;
            Assert.That(settings.cratePositions.Length, Is.EqualTo(1));
            foreach (var item in settings.equipment.Where(placement => !string.IsNullOrEmpty(placement.region)))
            {
                Assert.That(terrain.TryResolve(item.position, item.floor, out var point), Is.True, item.equipmentId);
                var crate = fixedCrates.Single(row => row.Position == point);
                var captured = crate.CaptureSupply(Time.timeAsDouble, item.floor);
                Assert.That(captured.items.Length, Is.EqualTo(item.quantity), item.equipmentId);
                Assert.That(captured.items.All(row => row.definition == MapSupplyPlacement.FixedItem(settings, item).Id));
            }
            Assert.That(fixedCrates.Any(crate => crate.Equipment?.Id == "fuel"), Is.False);
            var baseTreatment = settings.equipment.Single(item => item.region == "forward-base");
            Assert.That(terrain.TryResolve(baseTreatment.position, 1, out var destination), Is.True);
            var claimed = fixedCrates.Single(crate => crate.Position == destination);
            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(claimed.Position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            Click("Take Treatment Button");
            Assert.That(claimed.IsEmpty, Is.True);
            var treatment = unit.Inventory.At(0);
            Assert.That(treatment.Definition.Id, Is.EqualTo("treatment"));
            var remaining = AvailableFixed().Select(row => (row.EntityId, row.Position)).ToArray();

            yield return SaveGeneratorAndReturn(profile, "Provisional fixed support");
            (command, _) = ContinueGeneratorSave(profile, "Provisional fixed support");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(command.SquadMembers.Single().Inventory.At(0).InstanceId, Is.EqualTo(treatment.InstanceId));
            Assert.That(AvailableFixed().Select(row => (row.EntityId, row.Position)), Is.EquivalentTo(remaining));
            Assert.That(AvailableFixed().Any(row => row.EntityId == claimed.EntityId || row.Position == destination), Is.False);
            encounter.AdvanceFarm(210);
            Assert.That(AvailableFixed().Select(row => (row.EntityId, row.Position)), Is.EquivalentTo(remaining));

            SupplyCrate[] AvailableFixed() => encounter.SupplyCrates
                .Where(crate => crate.Source == SupplySource.Fixed && !crate.IsEmpty).ToArray();
        }

        [UnityTest]
        public IEnumerator FixedStartTreatmentRequiresClearContactAndResumesPickup()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var settings = command.EncyclopediaEquipment.Supplies;
            var map = Resources.FindObjectsOfTypeAll<Map01Layout>().Single(asset => asset.name == "Map01Layout");
            var placement = new MapSupplyPlacement(map);
            Assert.That(map.regions, Has.Length.EqualTo(7));
            var rows = settings.equipment.Where(row => !string.IsNullOrEmpty(row.region)).ToArray();
            Assert.That(rows.Select(row => row.region).Distinct().Count(), Is.EqualTo(6));
            foreach (var row in rows)
            {
                Assert.That(placement.TryResolve(row.position, row.floor, out var point), Is.True, row.equipmentId);
                Assert.That(encounter.SupplyCrates.Count(crate =>
                    crate.Source == SupplySource.Fixed && crate.Position == point && crate.ItemCount == row.quantity), Is.EqualTo(1));
            }

            var baseRow = rows.Single(row => row.region == "forward-base");
            Assert.That(placement.TryResolve(baseRow.position, baseRow.floor, out var supplyPoint), Is.True);
            var supply = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.Fixed && crate.Position == supplyPoint);
            var expected = supply.CaptureSupply(Time.timeAsDouble, baseRow.floor).items.Select(item => item.id).ToArray();
            var supplyId = supply.EntityId;
            int revision = supply.Revision;
            var unit = command.SquadMembers.Single();
            Vector3 nearby = supplyPoint + Vector3.right * 2;
            Assert.That(unit.Navigation.TrySpawnPosition(nearby, .3f, out nearby), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(nearby), Is.True);
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(unit, false);
            yield return null;
            Assert.That(supply.InRange(unit.transform.position), Is.True);
            Assert.That(unit.Navigation.CanReachDirectly(supplyPoint), Is.True);

            var wall = new GameObject("Fixed-support contact fixture") { layer = LayerMask.NameToLayer("Obstacle") };
            try
            {
                wall.transform.position = (nearby + supplyPoint) * .5f + Vector3.up;
                wall.AddComponent<BoxCollider>().size = new Vector3(.3f, 2, 1.5f);
                Physics.SyncTransforms();
                Assert.That(unit.Navigation.CanReachDirectly(supplyPoint), Is.False);
                Assert.That(command.TakeNearbySupply(), Is.EqualTo(SupplyActionResult.NoCrateInRange));
                Assert.That(encounter.TakeTargetedSupply(unit, supply, revision), Is.EqualTo(SupplyActionResult.NoCrateInRange));
                Assert.That(supply.ItemCount, Is.EqualTo(expected.Length));
                Assert.That(supply.Revision, Is.EqualTo(revision));
            }
            finally
            {
                Object.DestroyImmediate(wall);
                Physics.SyncTransforms();
            }

            Assert.That(unit.Navigation.TrySpawnPosition(supplyPoint + Vector3.right * 12, .3f, out var approach), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(approach), Is.True);
            Assert.That(supply.InRange(unit.transform.position), Is.False);
            var input = command.GetComponent<RtsInputController>();
            var camera = input.CameraController.ViewCamera;
            input.CameraController.FocusMapPoint(supplyPoint);
            camera.transform.SetPositionAndRotation(supplyPoint + Vector3.up * 100, Quaternion.Euler(90, 0, 0));
            yield return null;
            Vector2 pointer = camera.WorldToScreenPoint(supplyPoint + Vector3.up * .5f);
            Assert.That(SupplyMarkers.TryMarkerPoint(supply, pointer, out pointer), Is.True);
            Assert.That(encounter.PickSupply(camera, pointer), Is.SameAs(supply));
            input.IssueWorldMove(pointer);
            Assert.That(unit.SkillOrders.Pending, Is.EqualTo(1));
            Assert.That(unit.Navigation.HasDestination, Is.True);

            const string save = "Fixed start treatment approach";
            yield return SaveGeneratorAndReturn(profile, save);
            var (resumed, saved) = ContinueGeneratorSave(profile, save);
            Assert.That(saved.squad.members.Single().deferred.Single().targetWorld, Is.EqualTo(supplyId.ToString("N")));
            encounter = resumed.ActiveEncounter;
            var restoredUnit = resumed.SquadMembers.Single();
            var restored = encounter.SupplyCrates.Single(crate => crate.EntityId == supplyId);
            Assert.That(restored.Position, Is.EqualTo(supplyPoint));
            double deadline = Time.realtimeSinceStartupAsDouble + 6;
            while (!restored.IsEmpty && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(restored.IsEmpty, Is.True);
            Assert.That(restoredUnit.Inventory.ItemsAt(0).Select(item => item.InstanceId.ToString("N")), Is.EqualTo(expected));
            Assert.That(resumed.SkippedCheckpointOrders, Is.Empty);
            Assert.That(encounter.TakeTargetedSupply(restoredUnit, restored, revision), Is.EqualTo(SupplyActionResult.EmptyCrate));
        }

        [UnityTest]
        public IEnumerator InvalidPointerMovePreservesActiveAndQueuedMovesThroughRecoveryAndContinue()
        {
            float previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = 1f / 120;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                ((List<SupplyCrate>)encounter.SupplyCrates).Clear();
                var unitSelection = command.GetComponent<UnitSelection>();
                Click("Select squad");
                var input = command.GetComponent<RtsInputController>();
                var units = command.SquadMembers.ToArray();

                IssuePointer(new Vector3(-1050, 0, -950));
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
                Assert.That(command.LastResult.MovedCount, Is.EqualTo(2));
                var original = units.Select(unit => unit.Navigation.Destination).ToArray();
                Assert.That(original.Distinct().Count(), Is.EqualTo(2));

                command.QueueSelectedMove(new Vector3(-1050, 0, -910));
                Assert.That(units.All(unit => unit.SkillOrders.Pending == 1), Is.True);
                IssuePointer(new Vector3(1550, 0, 1550));
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.InvalidDestination));
                Assert.That(GameObject.Find("Status").GetComponent<Text>().text, Is.EqualTo(UiText.Get("InvalidDestination")));
                Assert.That(units.All(unit => unit.Navigation.HasDestination && unit.SkillOrders.Pending == 1), Is.True);
                Assert.That(units.Select(unit => unit.Navigation.Destination), Is.EqualTo(original));
                Assert.That(unitSelection.Selected.Count, Is.EqualTo(2));

                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.QueueCancelled));
                Assert.That(units.All(unit => !unit.Navigation.HasDestination && unit.SkillOrders.Pending == 0), Is.True);

                IssuePointer(new Vector3(-1050, 0, -970));
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
                Assert.That(command.LastResult.MovedCount, Is.EqualTo(2));
                var expected = units.ToDictionary(unit => unit.UnitId, unit => unit.Navigation.Destination);
                Assert.That(expected.Values.Distinct().Count(), Is.EqualTo(2));

                yield return SaveGeneratorAndReturn(profile, "Recovered formation move");
                (command, _) = ContinueGeneratorSave(profile, "Recovered formation move");
                yield return null;
                Assert.That(command.SkippedCheckpointOrders, Is.Empty);
                Assert.That(command.SquadMembers.Select(unit => unit.UnitId), Is.EquivalentTo(expected.Keys));
                foreach (var unit in command.SquadMembers)
                {
                    Assert.That(unit.Navigation.HasDestination, Is.True);
                    Assert.That(unit.Navigation.Destination, Is.EqualTo(expected[unit.UnitId]));
                    Assert.That(unit.SkillOrders.Pending, Is.Zero);
                }
                Debug.Log("TFCORE40B: rejected pointer kept the two active and queued destinations; cancel and replacement saved and restored.");

                void IssuePointer(Vector3 target)
                {
                    var camera = Camera.main;
                    camera.transform.SetPositionAndRotation(target + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
                    input.IssueWorldMove(camera.WorldToScreenPoint(target));
                }
            }
            finally { Time.captureDeltaTime = previousDelta; }
        }

        [UnityTest]
        public IEnumerator HospitalExteriorSupplyRouteResumesWithItsExistingGroundAccess()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);

            // These are the authored exterior hospital supplies, not inferred building entrances.
            var first = FindFixedSupply("treatment", new Vector3(630, 0, 15));
            var last = FindFixedSupply("field-infirmary", new Vector3(638, 0, 15));
            var unit = command.SquadMembers.Single();
            string unitId = unit.UnitId;
            Assert.That(unit.Navigation.Agent.Warp(first.Position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Assert.That(command.MoveSelected(last.Position).Status, Is.EqualTo(MoveCommandStatus.Success));
            Vector3 destination = unit.Navigation.Destination;
            Assert.That(unit.Navigation.HasDestination, Is.True);
            Assert.That(encounter.CaptureEnvironmentParts().Single(part => part.id == ClinicPassageId).passageClosed, Is.False);

            yield return SaveGeneratorAndReturn(profile, "Hospital exterior route");
            MapMatchCheckpoint state;
            (command, state) = ContinueGeneratorSave(profile, "Hospital exterior route");
            Assert.That(state.squad.members.Single().hasDestination, Is.True);
            Assert.That(state.entities.environmentParts.Single(part => part.id == ClinicPassageId).kind, Is.EqualTo(EnvironmentPartKind.PassageDoor));
            yield return null;
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            Assert.That(unit.UnitId, Is.EqualTo(unitId));
            Assert.That(unit.Navigation.Destination, Is.EqualTo(destination));
            Assert.That(command.SkippedCheckpointOrders, Is.Empty);
            double deadline = Time.realtimeSinceStartupAsDouble + 5;
            while (Vector3.Distance(unit.transform.position, destination) > unit.Navigation.Agent.stoppingDistance + .25f &&
                Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(Vector3.Distance(unit.transform.position, destination), Is.LessThanOrEqualTo(unit.Navigation.Agent.stoppingDistance + .25f));
            Assert.That(encounter.CaptureEnvironmentParts().Single(part => part.id == ClinicPassageId).passageClosed, Is.False);
            Debug.Log($"TFCORE40A: exterior route {first.Position} to {last.Position}; same member reached {destination} after Continue.");

            SupplyCrate FindFixedSupply(string item, Vector3 position) =>
                encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.Fixed &&
                    crate.Equipment?.Id == item && Vector3.Distance(crate.Position, position) < .7f);
        }

        [UnityTest]
        public IEnumerator FarmLootLedgerCountsActualPilesAndUnitsThroughMenuContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            string capture = Path.Combine(folder, "trace-initial");
            string resumedCapture = Path.Combine(folder, "trace-resumed");
            var monitor = command.gameObject.AddComponent<Map01PerformanceMonitor>();
            monitor.Configure(command, capture, "CORE40I", smallSmoke: true);
            yield return null;
            var start = encounter.Farming.LootLedgerSnapshot();
            CheckRound(0, null, start, new[] { 70, 20, 10, 5, 5, 5 });
            Assert.That(start.fixedKnown, Is.True);
            Assert.That(start.fixedSupplies.piles, Is.EqualTo(Ground(SupplySource.Fixed).Length));
            Assert.That(start.fixedSupplies.units, Is.EqualTo(Ground(SupplySource.Fixed).Sum(crate => crate.ItemCount)));
            encounter.AdvanceFarm(210);
            var second = encounter.Farming.LootLedgerSnapshot();
            CheckRound(210, start, second, new[] { 70, 20, 10, 5, 5, 5 });
            encounter.AdvanceFarm(1680);
            var beforeGate = encounter.Farming.LootLedgerSnapshot();
            var groundBefore = CountGround();
            encounter.ReadDiagnosticPopulation(out _, out int npcBefore, out _);
            encounter.AdvanceFarm(1890);
            var late = encounter.Farming.LootLedgerSnapshot();
            var groundAfter = CountGround();
            encounter.ReadDiagnosticPopulation(out _, out int npcAfter, out _);
            Assert.That(npcAfter, Is.EqualTo(npcBefore));
            CheckRound(1890, beforeGate, late, new[] { 70, 20, 15, 10, 5, 5 });

            var farmCrates = Ground(SupplySource.Farm);
            long scheduledPiles = late.scheduled.Sum(row => row.piles);
            long scheduledUnits = late.scheduled.Sum(row => row.units);
            Assert.That(scheduledPiles + late.legacy.piles, Is.EqualTo(farmCrates.Length));
            Assert.That(scheduledUnits + late.legacy.units, Is.EqualTo(farmCrates.Sum(crate => crate.ItemCount)));
            Debug.Log($"TFCORE38L cumulative: piles={scheduledPiles}; units={scheduledUnits}; skipped={late.scheduled.Sum(row => row.skipped)}; " +
                $"noPosition={late.scheduled.Sum(row => row.noPosition)}; fixed={late.fixedSupplies.piles}/{late.fixedSupplies.units}; " +
                $"legacy={late.legacy.piles}/{late.legacy.units}/{late.legacy.skipped}/{late.legacy.noPosition}.");

            var light = farmCrates.First(crate => crate.Equipment?.Id == "flare-tool");
            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(light.Position), Is.True);
            Click("Select member 1");
            yield return null;
            Click("Take Treatment Button");
            Assert.That(light.IsEmpty, Is.True);
            Assert.That(encounter.Farming.LootLedgerSnapshot().scheduled.Sum(row => row.piles), Is.EqualTo(scheduledPiles));
            var expected = Ground(SupplySource.Farm).Select(crate => crate.EntityId).ToArray();
            var groundAfterPickup = CountGround();
            Assert.That(groundAfterPickup, Is.EqualTo((groundAfter.Pickups - 1, groundAfter.Units - 1)));

            Click("Pause Match");
            Assert.That(GameObject.Find("Loot LootTotal LootPiles"), Is.Null);
            Click("Open Loot Details");
            Assert.That(GameObject.Find("Loot LootTotal LootPlan").GetComponent<Text>().text, Is.EqualTo("125"));
            Assert.That(GameObject.Find("Loot LootTotal LootUnits").GetComponent<Text>().text, Is.EqualTo(scheduledUnits.ToString()));
            Click("Close Loot Details");
            Click("Resume Match");
            yield return null;

            yield return SaveGeneratorAndReturn(profile, "Production loot ledger");
            var beforeContinue = ReadReport(capture);
            Assert.That(beforeContinue.livePickups, Is.EqualTo(groundAfterPickup.Pickups));
            Assert.That(beforeContinue.livePickupUnits, Is.EqualTo(groundAfterPickup.Units));
            Assert.That(beforeContinue.peakLivePickups, Is.EqualTo(groundAfter.Pickups));
            Assert.That(beforeContinue.drawnPickupMarkers, Is.EqualTo(-1));
            CheckBoundary(capture, "farm_round_before", groundBefore, beforeGate, npcBefore);
            CheckBoundary(capture, "farm_round_after", groundAfter, late, npcAfter);
            (command, _) = ContinueGeneratorSave(profile, "Production loot ledger");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            monitor = command.gameObject.AddComponent<Map01PerformanceMonitor>();
            monitor.Configure(command, resumedCapture, "CORE40I", smallSmoke: true);
            yield return null;
            encounter.AdvanceFarm(1890);
            monitor.Stop("match_left");
            var afterContinue = ReadReport(resumedCapture);
            Assert.That(afterContinue.livePickups, Is.EqualTo(groundAfterPickup.Pickups));
            Assert.That(afterContinue.livePickupUnits, Is.EqualTo(groundAfterPickup.Units));
            Assert.That(File.ReadLines(Path.Combine(resumedCapture, "trace.csv")).Any(line => line.StartsWith("farm_round_")), Is.False);
            Debug.Log($"TFCORE40I: live pickups/units before={groundBefore}; after={groundAfter}; pickup={groundAfterPickup}; " +
                $"continue={afterContinue.livePickups}/{afterContinue.livePickupUnits}; NPC={afterContinue.activeNpc}; markers={afterContinue.drawnPickupMarkers}.");
            Assert.That(Ground(SupplySource.Farm).Select(crate => crate.EntityId), Is.EquivalentTo(expected));
            Assert.That(JsonUtility.ToJson(encounter.Farming.LootLedgerSnapshot()), Is.EqualTo(JsonUtility.ToJson(late)));

            SupplyCrate[] Ground(SupplySource source) =>
                encounter.SupplyCrates.Where(crate => crate.Source == source && !crate.IsEmpty).ToArray();

            (int Pickups, long Units) CountGround()
            {
                var crates = encounter.SupplyCrates.Where(crate => crate.ItemCount > 0).ToArray();
                return (crates.Length, crates.Sum(crate => (long)crate.ItemCount));
            }

            static PerformanceTrace.Summary ReadReport(string capture) => JsonUtility.FromJson<PerformanceTrace.Summary>(
                File.ReadAllText(Path.Combine(capture, "summary.json")));

            static void CheckBoundary(string capture, string type, (int Pickups, long Units) ground, FarmLootLedger ledger, int activeNpc)
            {
                var lines = File.ReadAllLines(Path.Combine(capture, "trace.csv"));
                var header = lines[0].Split(',');
                var row = lines.Single(line => line.StartsWith(type + ",", StringComparison.Ordinal) &&
                    line.Contains("scheduled_seconds=1890; round=approved_125_first")).Split(',');
                Assert.That(row.Length, Is.EqualTo(header.Length));
                Assert.That(row[Array.IndexOf(header, "live_pickups")], Is.EqualTo(ground.Pickups.ToString()));
                Assert.That(row[Array.IndexOf(header, "live_pickup_units")], Is.EqualTo(ground.Units.ToString()));
                Assert.That(row[Array.IndexOf(header, "active_npc")], Is.EqualTo(activeNpc.ToString()));
                Assert.That(row[Array.IndexOf(header, "detail")], Does.Contain($"scheduled_attempts={ledger.scheduled.Sum(value => value.Attempts)}")
                    .And.Contain($"scheduled_piles={ledger.scheduled.Sum(value => value.piles)}")
                    .And.Contain($"scheduled_units={ledger.scheduled.Sum(value => value.units)}")
                    .And.Contain("scheduled_history=full; first_recorded_cycle=0"));
                Debug.Log($"TFCORE40I {type}: " + string.Join(",", row));
            }

            static void CheckRound(int seconds, FarmLootLedger previous, FarmLootLedger current, int[] expectedAttempts)
            {
                var counts = current.scheduled.Select((now, i) =>
                {
                    var then = previous == null ? default : previous.scheduled[i];
                    return (Attempts: now.Attempts - then.Attempts, Piles: now.piles - then.piles,
                        Units: now.units - then.units, Skipped: now.skipped - then.skipped,
                        Failed: now.noPosition - then.noPosition);
                }).ToArray();
                Assert.That(counts.Select(row => row.Attempts), Is.EqualTo(expectedAttempts));
                Assert.That(counts.All(row => row.Piles + row.Skipped + row.Failed == row.Attempts && row.Units >= row.Piles), Is.True);
                Debug.Log($"TFCORE38L round {seconds} [attempts/piles/units/skipped/position]: " +
                    string.Join(" ", counts.Select(row => $"{row.Attempts}/{row.Piles}/{row.Units}/{row.Skipped}/{row.Failed}")));
            }
        }

        [UnityTest]
        public IEnumerator ProductionPartsAppearInPauseAndSurviveMenuContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.ScheduledLoot, Is.Null);
            Assert.That(encounter.Farming.LootLedgerSnapshot().scheduled[(int)LootGroup.Parts].Attempts, Is.EqualTo(5));
            encounter.AdvanceFarm(1800);
            Assert.That(encounter.Farming.LootLedgerSnapshot().scheduled[(int)LootGroup.Parts].Attempts, Is.EqualTo(45));
            encounter.AdvanceFarm(1890);
            int reserved = encounter.Farming.PartsReserved;
            var parts = encounter.Farming.LootLedgerSnapshot().scheduled[(int)LootGroup.Parts];
            Assert.That(parts.Attempts, Is.EqualTo(55));
            Assert.That(parts.piles, Is.InRange(1, 55));
            Assert.That(reserved, Is.Zero);
            Assert.That(parts.units, Is.EqualTo(parts.piles));
            Assert.That(reserved + parts.piles + parts.noPosition, Is.EqualTo(55));
            var ids = EquipmentContent.ApprovedParts.Select(item => item.Id).ToHashSet();
            var crates = encounter.SupplyCrates.Where(crate => !crate.IsEmpty && crate.Source == SupplySource.Farm &&
                crate.Equipment != null && ids.Contains(crate.Equipment.Id)).ToArray();
            Assert.That(crates.Length, Is.EqualTo(parts.piles));
            int frames = crates.Count(crate => crate.Equipment.Id == EquipmentContent.LightFrameId);
            Assert.That(frames, Is.InRange(0, 2));
            Debug.Log($"TFCORE61G: parts={parts.Attempts}, placed={parts.piles}, light frames={frames}, " +
                $"reserved={reserved}, no position={parts.noPosition}.");
            var partCrate = crates.First(crate => crate.Equipment.Id == "optic.basic");
            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(partCrate.Position), Is.True);
            Click("Select member 1");
            yield return null;
            Click("Take Treatment Button");
            Assert.That(partCrate.IsEmpty, Is.True);
            var part = unit.Inventory.At(0);
            Assert.That(part.Definition.Id, Is.EqualTo("optic.basic"));
            var groundIds = GroundIds();

            Click("Pause Match");
            Click("Open Loot Details");
            Assert.That(GameObject.Find("Loot LootParts LootSkipped").GetComponent<Text>().text, Is.EqualTo(reserved.ToString()));
            Click("Close Loot Details");
            Click("Resume Match");
            yield return null;

            yield return SaveGeneratorAndReturn(profile, "Production parts audit");
            (command, _) = ContinueGeneratorSave(profile, "Production parts audit");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(command.SquadMembers.Single().Inventory.At(0).InstanceId, Is.EqualTo(part.InstanceId));
            encounter.AdvanceFarm(1890);
            Assert.That(encounter.Farming.PartsReserved, Is.EqualTo(reserved));
            Assert.That(GroundIds(), Is.EquivalentTo(groundIds));
            Click("Pause Match");
            Click("Open Loot Details");
            Assert.That(GameObject.Find("Loot LootParts LootSkipped").GetComponent<Text>().text, Is.EqualTo(reserved.ToString()));

            Guid[] GroundIds() => encounter.SupplyCrates.Where(crate => !crate.IsEmpty && crate.Source == SupplySource.Farm)
                .Select(crate => crate.EntityId).ToArray();
        }

        [UnityTest]
        public IEnumerator ProductionArmorPlacesAndEquipsThroughMapHudAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.ScheduledLoot, Is.Null);
            Assert.That(Attempts(encounter.Farming), Is.EqualTo(10));
            int startPlaced = GroundArmor().Length;
            Assert.That(startPlaced, Is.EqualTo(encounter.Farming.ArmorPlaced));
            Assert.That(GroundArmor().All(crate => crate.Equipment.Level == 1), Is.True);
            encounter.AdvanceFarm(840);
            Assert.That(GroundArmor().All(crate => crate.Equipment.Level == 1), Is.True);
            encounter.AdvanceFarm(1050);
            if (Environment.GetCommandLineArgs().Contains("-tfFarmSeed"))
                Assert.That(GroundArmor().Any(crate => crate.Equipment.Level == 2), Is.True);
            encounter.AdvanceFarm(1800);
            Assert.That(Attempts(encounter.Farming), Is.EqualTo(90));
            Assert.That(GroundArmor().All(crate => crate.Equipment.Level < 3), Is.True);
            encounter.AdvanceFarm(2100);
            Assert.That(Attempts(encounter.Farming), Is.EqualTo(120));
            var armor = GroundArmor();
            Assert.That(armor, Has.Length.EqualTo(encounter.Farming.ArmorPlaced));
            var approved = FarmPolicy.ApprovedArmors.Select(item => item.Id).ToArray();
            Assert.That(armor.All(crate => approved.Contains(crate.Equipment.Id) &&
                crate.CaptureSupply(Time.timeAsDouble, 1).items.Length == 1), Is.True);
            Assert.That(armor.Where(crate => crate.Equipment.Level == 3).GroupBy(crate => crate.Equipment.Id)
                .All(group => group.Count() <= 2), Is.True);
            Debug.Log($"TFCORE38J: startPlaced={startPlaced}; armorPlaced={armor.Length}; reserved={encounter.Farming.EquipmentReserved}; unplaced={encounter.Farming.ArmorUnplaced}; tiers={string.Join(",", armor.GroupBy(crate => crate.Equipment.Level).OrderBy(group => group.Key).Select(group => group.Count()))}.");

            var crateToEquip = armor.First(crate => crate.Equipment.Id == "armor.light");
            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(crateToEquip.Position), Is.True);
            var previousArmor = unit.Inventory.At(UnitInventory.ArmorSlot);
            string pickedId = crateToEquip.CaptureSupply(Time.timeAsDouble, 1).items.Single().id;
            Click("Select member 1");
            yield return null;
            Click("Take Treatment Button");
            Assert.That(crateToEquip.CaptureSupply(Time.timeAsDouble, 1).items.Single().id,
                Is.EqualTo(previousArmor.InstanceId.ToString("N")));
            var equipped = unit.Inventory.At(UnitInventory.ArmorSlot);
            Assert.That(equipped.InstanceId.ToString("N"), Is.EqualTo(pickedId));
            Assert.That(equipped.Definition.Id, Is.EqualTo("armor.light"));
            Assert.That(unit.GetComponent<Combatant>().MaximumShield, Is.EqualTo(30));
            var remaining = GroundArmor().Select(crate => crate.EntityId).ToArray();

            yield return SaveGeneratorAndReturn(profile, "Production ordinary armor");
            (command, _) = ContinueGeneratorSave(profile, "Production ordinary armor");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            unit = command.SquadMembers.Single();
            Assert.That(unit.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(equipped.InstanceId));
            Assert.That(unit.GetComponent<Combatant>().MaximumShield, Is.EqualTo(30));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Inventory F8").GetComponentInChildren<Text>().text,
                Does.Contain(UiText.Get(equipped.Definition.LabelKey)));
            encounter.AdvanceFarm(2100);
            Assert.That(Attempts(encounter.Farming), Is.EqualTo(120));
            Assert.That(GroundArmor().Select(crate => crate.EntityId), Is.EquivalentTo(remaining));

            SupplyCrate[] GroundArmor() => encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Farm &&
                !crate.IsEmpty && crate.Equipment?.Kind == ItemKind.Armor).ToArray();

            static int Attempts(FarmSession farm) => farm.ArmorPlaced + farm.EquipmentReserved + farm.ArmorUnplaced +
                farm.DisplayEquipmentPlaced + farm.DisplayEquipmentUnplaced;
        }

        [UnityTest]
        public IEnumerator DamageClassificationBadgesAndKoreanTooltipsLeaveSupportSlotsClear()
        {
            string previousLanguage = UiText.IsKorean ? UiText.KoreanCode : UiText.EnglishCode;
            try
            {
                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
                SkipRoamingFixture(command.ActiveEncounter);
                yield return null;
                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers.Single(), false);
                yield return new WaitForSecondsRealtime(.16f);

                var weapon = GameObject.Find("Inventory F7");
                var protection = GameObject.Find("Inventory F8");
                var skill = GameObject.Find("Skill W");
                Assert.That(Badge(weapon), Is.EqualTo(UiText.DamageGlyph(GameDamageType.Physical)));
                Assert.That(Badge(protection), Is.Null);
                Assert.That(Badge(skill), Is.EqualTo(UiText.DamageGlyph(GameDamageType.Explosive)));
                GameObject.Find("Inventory F7").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(null);
                Assert.That(GameObject.Find("Inventory Damage Tooltip").GetComponent<Text>().text, Is.EqualTo("피해 유형: 일반"));
                GameObject.Find("Inventory F7").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerExit(null);
                Assert.That(GameObject.Find("Inventory Damage Tooltip"), Is.Null);
                GameObject.Find("Inventory F8").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(null);
                Assert.That(GameObject.Find("Inventory Damage Tooltip"), Is.Null);
                GameObject.Find("Inventory F8").GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerExit(null);

                skill.GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerEnter(null);
                yield return new WaitForSecondsRealtime(.16f);
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain("피해 유형: 폭발"));
                skill.GetComponent<UnityEngine.EventSystems.EventTrigger>().OnPointerExit(null);
                Click("Toggle Skills");
                yield return new WaitForSecondsRealtime(.16f);
                Assert.That(Badge(GameObject.Find("Skill Q")), Is.Null);
            }
            finally
            {
                UiText.SetLanguage(previousLanguage, persist: false);
            }

            static string Badge(GameObject slot)
            {
                Assert.That(slot, Is.Not.Null);
                var badge = slot.transform.Find("Damage Type Badge").GetComponent<Text>();
                return badge.gameObject.activeSelf ? badge.text : null;
            }
        }

        [UnityTest]
        public IEnumerator ShockGuardF8AppliesOnlyTemporaryGameStateAndKeepsItemCooldownThroughContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var wearer = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var actor = wearer.GetComponent<Combatant>();
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(wearer, false);
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(wearer.Navigation.Agent.Warp(origin), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(origin + Vector3.left), Is.True);
            var center = wearer.transform.position;
            var atBoundary = SpawnStillCreature(center + Vector3.forward * 5);
            var outside = SpawnStillCreature(center + Vector3.forward * 5.25f);
            var insideId = atBoundary.WorldEntityId;
            var health = atBoundary.CurrentHealth;
            Assert.That(command.UseInventorySlot(UnitInventory.ArmorSlot), Is.EqualTo(SupplyActionResult.EquipmentPassive));
            Assert.That(atBoundary.IsStunned(Time.timeAsDouble), Is.False);

            var armor = new ItemInstance(InventoryCatalog.ShockGuard);
            Assert.That(wearer.Inventory.TryEquip(armor, out _), Is.True);
            yield return null;
            var caption = GameObject.Find("Inventory F8").GetComponentInChildren<Text>();
            string label = UiText.Get(armor.Definition.LabelKey);
            Assert.That(caption.text, Does.Contain(UiText.Get("InventoryShockGuardReady", label)));

            var energy = actor.Energy;
            double activated = Time.timeAsDouble;
            Click("Inventory F8");
            Assert.That(armor.ReuseReadyAt, Is.EqualTo(activated + 180).Within(.001));
            Assert.That(atBoundary.IsStunned(activated + 1.999), Is.True);
            Assert.That(atBoundary.IsStunned(activated + 2), Is.False);
            Assert.That(outside.IsStunned(activated), Is.False);
            Assert.That(recipient.GetComponent<Combatant>().IsStunned(activated), Is.False);
            Assert.That(atBoundary.CurrentHealth, Is.EqualTo(health));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(command.UseInventorySlot(UnitInventory.ArmorSlot), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(command.CancelSelectedTreatment(), Is.False);
            Assert.That(armor.ReuseReadyAt, Is.EqualTo(activated + 180).Within(.001));

            selection.SelectSingle(recipient, false);
            Assert.That(command.DropInventory(recipient, UnitInventory.ArmorSlot, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            selection.SelectSingle(wearer, false);
            Assert.That(command.TransferInventory(wearer, recipient, UnitInventory.ArmorSlot, 1),
                Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
            Assert.That(actor.TryActivateShockGuard(activated), Is.False);
            Assert.That(atBoundary.IsStunned(activated + 1), Is.True);

            const string saveName = "Shock guard status and cooldown";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            encounter = command.ActiveEncounter;
            recipient = command.SquadMembers[1];
            var restored = recipient.Inventory.At(UnitInventory.ArmorSlot);
            var recipientActor = recipient.GetComponent<Combatant>();
            var restoredCreature = encounter.Actors.Single(creature => creature.WorldEntityId == insideId);
            Assert.That(restored.InstanceId, Is.EqualTo(armor.InstanceId));
            Assert.That(restoredCreature.CurrentHealth, Is.EqualTo(health));
            var row = saved.entities.monsters.Single(creature => creature.id == insideId.ToString("N"));
            Assert.That(row.stun, Is.GreaterThan(0).And.LessThanOrEqualTo(2));
            Assert.That(restoredCreature.IsStunned(Time.timeAsDouble), Is.True);
            Assert.That(restoredCreature.IsStunned(Time.timeAsDouble + 2), Is.False);
            Assert.That(restored.ReuseReadyAt - Time.timeAsDouble, Is.InRange(175, 180));
            command.GetComponent<UnitSelection>().SelectSingle(recipient, false);
            yield return null;
            yield return null;
            var restoredSlot = GameObject.Find("Inventory F8");
            Assert.That(restoredSlot, Is.Not.Null);
            caption = restoredSlot.GetComponentInChildren<Text>();
            int seconds = (int)Math.Ceiling(restored.ReuseReadyAt - Time.timeAsDouble);
            Assert.That(caption.text, Does.Contain(UiText.Get("InventoryShockGuardCooldown", label, seconds)));
            Assert.That(command.UseInventorySlot(UnitInventory.ArmorSlot), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(recipientActor.TryActivateShockGuard(restored.ReuseReadyAt - .01), Is.False);
            Assert.That(recipientActor.TryActivateShockGuard(restored.ReuseReadyAt), Is.True);

            Combatant SpawnStillCreature(Vector3 point)
            {
                var creature = encounter.SpawnMonster(point, "titan");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }
        }

        [UnityTest]
        public IEnumerator FarmedShockGuardAppliesPassiveStatsThroughTransferAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);

            encounter.AdvanceFarm(1800);
            Assert.That(encounter.SupplyCrates.Any(IsShockGuard), Is.False);
            encounter.AdvanceFarm(4200);
            var crates = encounter.SupplyCrates.Where(IsShockGuard).ToArray();
            Assert.That(crates.Length, Is.InRange(1, 2));
            var crate = crates[0];
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var donorActor = donor.GetComponent<Combatant>();
            var recipientActor = recipient.GetComponent<Combatant>();
            float donorSpeed = donorActor.WalkSpeed;
            float recipientSpeed = recipientActor.WalkSpeed;
            double donorShield = donorActor.Shield;
            double donorDefense = donorActor.Defense;
            Assert.That(donor.Navigation.Agent.Warp(crate.Position), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(crate.Position), Is.True);
            string id = crate.CaptureSupply(Time.timeAsDouble, 1).items.Single().id;
            Assert.That(encounter.TakeTargetedSupply(donor, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var armor = donor.Inventory.At(UnitInventory.ArmorSlot);
            Assert.That(armor.InstanceId.ToString("N"), Is.EqualTo(id));
            Assert.That(donorActor.Defense, Is.EqualTo(donorDefense));
            Assert.That(donorActor.Shield, Is.EqualTo(donorShield));
            CheckGuard(donorActor, donorDefense, donorSpeed);
            command.GetComponent<UnitSelection>().SelectSingle(donor, false);
            Assert.That(donor.Inventory.At(UnitInventory.ArmorSlot).ReuseReadyAt, Is.Zero);

            command.GetComponent<UnitSelection>().SelectSingle(recipient, false);
            Assert.That(command.DropInventory(recipient, UnitInventory.ArmorSlot, 1),
                Is.EqualTo(SupplyActionResult.EquipmentDropped));
            double recipientBaseDefense = recipientActor.Defense;
            Assert.That(recipientActor.MaximumShield, Is.Zero);
            command.GetComponent<UnitSelection>().SelectSingle(donor, false);
            Assert.That(command.TransferInventory(donor, recipient, UnitInventory.ArmorSlot, 1),
                Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(donor.Inventory.At(UnitInventory.ArmorSlot), Is.Null);
            Assert.That(donorActor.Defense, Is.EqualTo(donorDefense - 40));
            Assert.That(donorActor.MaximumShield, Is.Zero);
            Assert.That(recipient.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(armor));
            CheckGuard(recipientActor, recipientBaseDefense + 40, recipientSpeed);
            Assert.That(recipientActor.Shield, Is.Zero);

            const string saveName = "Shock guard passive armor";
            yield return SaveGeneratorAndReturn(profile, saveName);
            (command, _) = ContinueGeneratorSave(profile, saveName);
            yield return null;
            recipient = command.SquadMembers[1];
            CheckGuard(recipient.GetComponent<Combatant>(), recipientBaseDefense + 40, recipientSpeed);
            Assert.That(recipient.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(armor.InstanceId));
            var ledger = command.ActiveEncounter.Farming.Capture(new CheckpointRandom(123));
            Assert.That(ledger.armorTierThree.Single(row => row.id == InventoryCatalog.ShockGuardId).count,
                Is.EqualTo(crates.Length));

            static bool IsShockGuard(SupplyCrate supply) =>
                supply.Source == SupplySource.Farm && supply.Equipment?.Id == InventoryCatalog.ShockGuardId;

            static void CheckGuard(Combatant actor, double defense, float speed)
            {
                Assert.That(actor.InstallationOwner.Inventory.At(UnitInventory.ArmorSlot).Definition, Is.SameAs(InventoryCatalog.ShockGuard));
                Assert.That(actor.Defense, Is.EqualTo(defense));
                Assert.That(actor.CriticalDefense, Is.EqualTo(.10f));
                Assert.That(actor.MaximumShield, Is.EqualTo(50));
                Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.001));
            }
        }

        [UnityTest]
        public IEnumerator FuelUsesGroundContactAndPreservesCargoThroughNormalPickupAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var settingsField = typeof(UnitCommand).GetField("settings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var settings = Object.Instantiate((RtsPrototypeSettings)settingsField.GetValue(command));
            // Use the authored harbor stamina site only in this fixture. A production fuel coordinate is pending.
            var harbor = settings.supplies.equipment.Single(site => site.region == "port" && site.equipmentId == "stamina");
            settings.supplies.equipment = settings.supplies.equipment.Select(site => site == harbor
                ? new SupplySettings.EquipmentPlacement
                {
                    region = harbor.region, position = harbor.position, floor = harbor.floor, equipmentId = "fuel", quantity = 2
                }
                : site).ToArray();
            settingsField.SetValue(command, settings);
            try
            {
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                var donor = command.SquadMembers[0];
                var recipient = command.SquadMembers[1];
                command.GetComponent<UnitSelection>().SelectSingle(donor, false);

                var fixedFuel = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.Fixed &&
                    crate.Equipment?.Id == "fuel");
                Assert.That(fixedFuel.ItemCount, Is.EqualTo(2));
                Assert.That(donor.Navigation.Agent.Warp(fixedFuel.Position + Vector3.left * 2), Is.True);
                Assert.That(donor.Navigation.CanReachDirectly(fixedFuel.Position), Is.True);
                var pickupWall = FuelContactWall(donor.transform.position, fixedFuel.Position);
                try
                {
                    Assert.That(donor.Navigation.CanReachDirectly(fixedFuel.Position), Is.False);
                    Assert.That(encounter.TakeTargetedSupply(donor, fixedFuel, fixedFuel.Revision),
                        Is.EqualTo(SupplyActionResult.NoCrateInRange));
                    Assert.That(fixedFuel.ItemCount, Is.EqualTo(2));
                }
                finally { Object.DestroyImmediate(pickupWall); }
                Physics.SyncTransforms();
                command.PickupSupply(fixedFuel, append: false);
                Assert.That(fixedFuel.IsEmpty, Is.True);
                var fixedIds = donor.Inventory.ItemsAt(0).Select(item => item.InstanceId).ToArray();
                Assert.That(fixedIds.Length, Is.EqualTo(2));
                Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.EquipmentPassive));

                encounter.AdvanceFarm(840);
                var randomFuel = encounter.SupplyCrates.First(crate => crate.Source == SupplySource.Farm &&
                    crate.Equipment?.Id == "fuel");
                Assert.That(randomFuel.ItemCount, Is.EqualTo(1));
                Assert.That(donor.Navigation.Agent.Warp(randomFuel.Position), Is.True);
                command.PickupSupply(randomFuel, append: false);
                Assert.That(randomFuel.IsEmpty, Is.True);
                var randomId = donor.Inventory.At(1).InstanceId;
                Assert.That(donor.Inventory.Quantity(0), Is.EqualTo(2));

                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(donor, pad, Vector3.back), Is.True);
                Assert.That(recipient.Navigation.Agent.Warp(donor.transform.position + Vector3.right * 2), Is.True);
                var transferWall = FuelContactWall(donor.transform.position, recipient.transform.position);
                try
                {
                    Assert.That(command.TransferInventory(donor, recipient, 0, 1),
                        Is.EqualTo(SupplyActionResult.TransferPathBlocked));
                    Assert.That(donor.Inventory.Quantity(0), Is.EqualTo(2));
                    Assert.That(recipient.Inventory.Count("fuel"), Is.Zero);
                }
                finally { Object.DestroyImmediate(transferWall); }
                Physics.SyncTransforms();
                Assert.That(command.TransferInventory(donor, recipient, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
                var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
                Assert.That(donor.Inventory.TryStore(lockerItem), Is.True);
                int lockerSlot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(slot => donor.Inventory.At(slot) == lockerItem);
                Assert.That(command.PlaceInventoryFlare(donor, lockerSlot, lockerItem, pad),
                    Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + 3.1, .01f);
                var locker = encounter.Installations.Single();
                Assert.That(encounter.TransferInstallationStorage(donor.GetComponent<Combatant>(), locker, deposit: true, slot: 0),
                    Is.True);
                Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(fixedIds[1]));

                const string saveName = "Fuel cargo storage";
                yield return SaveGeneratorAndReturn(profile, saveName);
                (command, _) = ContinueGeneratorSave(profile, saveName);
                yield return null;
                encounter = command.ActiveEncounter;
                donor = command.SquadMembers[0];
                recipient = command.SquadMembers[1];
                locker = encounter.Installations.Single();
                Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(fixedIds[0]));
                Assert.That(donor.Inventory.At(1).InstanceId, Is.EqualTo(randomId));
                Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(fixedIds[1]));
                Assert.That(encounter.TransferInstallationStorage(donor.GetComponent<Combatant>(), locker, deposit: false, slot: 0),
                    Is.True);
                Assert.That(donor.Inventory.Count("fuel"), Is.EqualTo(2));
                Assert.That(locker.Storage.StorageEmpty, Is.True);
                Assert.That(encounter.SupplyCrates.Any(crate => crate.Source == SupplySource.Fixed &&
                    crate.Equipment?.Id == "fuel"), Is.False);
            }
            finally { Object.Destroy(settings); }

            static GameObject FuelContactWall(Vector3 first, Vector3 second)
            {
                var wall = new GameObject("Fuel access obstruction") { layer = LayerMask.NameToLayer("Obstacle") };
                wall.transform.position = (first + second) * .5f + Vector3.up;
                wall.AddComponent<BoxCollider>().size = new Vector3(.3f, 2, 2);
                Physics.SyncTransforms();
                return wall;
            }
        }

        [UnityTest]
        public IEnumerator InventoryOnlySpecialSuppliesFarmStackTransferDropAndRestore(
            [Values(EquipmentContent.GrenadeId, EquipmentContent.MineId)] string id)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            encounter.AdvanceFarm(210);
            var crates = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Farm &&
                !crate.IsEmpty && crate.Equipment?.Id == id).Take(2).ToArray();
            Assert.That(crates, Has.Length.EqualTo(2));
            foreach (var crate in crates)
            {
                Assert.That(crate.ItemCount, Is.EqualTo(2));
                Assert.That(donor.Navigation.Agent.Warp(crate.Position), Is.True);
                Assert.That(encounter.TakeTargetedSupply(donor, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            }

            Assert.That(donor.Inventory.Quantity(0), Is.EqualTo(3));
            Assert.That(donor.Inventory.Quantity(1), Is.EqualTo(1));
            var transferredId = donor.Inventory.At(1).InstanceId;
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(donor, pad, Vector3.back), Is.True);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(recipient, pad, Vector3.forward), Is.True);
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(donor, false);
            Assert.That(command.Display.Shortcuts.Bind(ShortcutAction.Inventory, Key.None, out _),
                Is.EqualTo(ShortcutBindResult.Applied));
            yield return null;
            var slot = GameObject.Find("Inventory F1");
            slot.GetComponent<EventTrigger>().OnPointerEnter(null);
            Assert.That(GameObject.Find("Inventory Damage Tooltip").GetComponent<Text>().text,
                Does.Contain(UiText.Get("InventoryOnlyDescription")).And.Contain(UiText.DamageTooltip(GameDamageType.Explosive)));
            slot.GetComponent<EventTrigger>().OnPointerExit(null);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(donor.Inventory.IsUsing, Is.False);
            Assert.That(donor.Inventory.Quantity(0), Is.EqualTo(3));

            // Move the split stack to the second member and keep one unit on the ground across Continue.
            Assert.That(command.TransferInventory(donor, recipient, 1, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(transferredId));
            var droppedItemId = donor.Inventory.At(0).InstanceId;
            Assert.That(command.DropInventory(donor, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            var dropped = encounter.SupplyCrates.Single(crate => crate.Source == SupplySource.Dropped && crate.Equipment?.Id == id);
            Assert.That(dropped.MarkerItem.InstanceId, Is.EqualTo(droppedItemId));
            var retainedIds = donor.Inventory.ItemsAt(0).Select(item => item.InstanceId).ToArray();

            var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
            Assert.That(donor.Inventory.TryStore(lockerItem), Is.True);
            Assert.That(command.UseInventorySlot(1), Is.EqualTo(SupplyActionResult.AimItem));
            Assert.That(command.PlaceInventoryFlare(donor, 1, lockerItem, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + 3.1, .01f);
            var locker = encounter.Installations.Single();
            selection.SelectSingle(recipient, false);
            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            Click("Operate installation");
            Click("Supply storage deposit 0");
            Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(transferredId));
            Assert.That(recipient.Inventory.At(0), Is.Null);
            Click("Close supply storage");

            const string save = "Inventory-only special supply";
            yield return SaveGeneratorAndReturn(profile, save);
            MapMatchCheckpoint checkpoint;
            (command, checkpoint) = ContinueGeneratorSave(profile, save);
            yield return null;
            encounter = command.ActiveEncounter;
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            locker = encounter.Installations.Single();
            dropped = encounter.SupplyCrates.Single(crate => crate.EntityId == dropped.EntityId);
            Assert.That(checkpoint.entities.farm.specialSupplyVersion, Is.EqualTo((int)FarmSpecialSupplyVersion.InventoryOnlyItems));
            Assert.That(donor.Inventory.ItemsAt(0).Select(item => item.InstanceId), Is.EqualTo(retainedIds));
            Assert.That(dropped.MarkerItem.InstanceId, Is.EqualTo(droppedItemId));
            Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(transferredId));

            command.GetComponent<UnitSelection>().SelectSingle(recipient, false);
            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            Click("Operate installation");
            Click("Supply storage withdraw 0");
            Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(transferredId));
            Assert.That(locker.Storage.StorageEmpty, Is.True);
        }

        [UnityTest]
        public IEnumerator ProductionSpecialSuppliesPlaceLightsAndContinueWithoutDuplicateRounds()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.ScheduledLoot, Is.Null);
            Assert.That(encounter.Farming.Cycles, Is.EqualTo(1));
            var first = GroundSpecialSupplies();
            Assert.That(first, Has.Length.EqualTo(encounter.Farming.SpecialPlaced));
            Assert.That(Attempts(encounter.Farming), Is.EqualTo(20));
            encounter.AdvanceFarm(209.99);
            Assert.That(GroundSpecialSupplies().Select(crate => crate.EntityId), Is.EqualTo(first.Select(crate => crate.EntityId)));
            encounter.AdvanceFarm(210);
            var both = GroundSpecialSupplies();
            Assert.That(Attempts(encounter.Farming), Is.EqualTo(40));
            Assert.That(both, Has.Length.EqualTo(encounter.Farming.SpecialPlaced));
            Assert.That(both.Select(crate => crate.Position).Distinct().Count(), Is.EqualTo(both.Length));
            foreach (var crate in both)
                Assert.That(crate.CaptureSupply(Time.timeAsDouble, 1).items, Has.Length.EqualTo(
                    FarmPolicy.ApprovedSpecialSupplies.Single(entry => entry.id == crate.Equipment.Id).quantity));
            Debug.Log($"TFCORE38I: startPlaced={first.Length}; totalPlaced={both.Length}; markers={both.Count(c => c.Equipment.Id == "flare")}; tools={both.Count(c => c.Equipment.Id == "flare-tool")}; unavailable={encounter.Farming.SpecialSkippedUnavailable}; fuel={both.Count(c => c.Equipment.Id == "fuel")}; fuelSkipped={encounter.Farming.SpecialSkippedFuel}; unplaced={encounter.Farming.SpecialUnplaced}.");
            var toolCrate = both.FirstOrDefault(crate => crate.Equipment.Id == "flare-tool");
            if (toolCrate == null && !Environment.GetCommandLineArgs().Contains("-tfFarmSeed"))
                Assert.Ignore("No light tool in the unseeded run; use the documented test seed.");
            Assert.That(toolCrate, Is.Not.Null);

            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(toolCrate.Position), Is.True);
            Click("Select member 1");
            yield return null;
            Click("Take Treatment Button");
            Assert.That(toolCrate.IsEmpty, Is.True);
            var tool = unit.Inventory.At(0);
            Assert.That(tool.Definition.Id, Is.EqualTo("flare-tool"));
            Assert.That(tool.Charges, Is.EqualTo(3));
            Click("Inventory F1");
            Object.FindFirstObjectByType<RtsInputController>().ConfirmInventoryPoint(unit.transform.position);
            Assert.That(tool.Charges, Is.EqualTo(2));
            var remaining = GroundSpecialSupplies().Select(crate => crate.EntityId).ToArray();

            yield return SaveGeneratorAndReturn(profile, "Production special supplies");
            (command, _) = ContinueGeneratorSave(profile, "Production special supplies");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            var restored = command.SquadMembers.Single().Inventory.At(0);
            Assert.That(restored.InstanceId, Is.EqualTo(tool.InstanceId));
            Assert.That(restored.Charges, Is.EqualTo(2));
            Assert.That(encounter.FlareVision.Areas, Has.Count.EqualTo(1));
            encounter.AdvanceFarm(210);
            Assert.That(Attempts(encounter.Farming), Is.EqualTo(40));
            Assert.That(GroundSpecialSupplies().Select(crate => crate.EntityId), Is.EquivalentTo(remaining));

            SupplyCrate[] GroundSpecialSupplies() => encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Farm &&
                !crate.IsEmpty && FarmPolicy.ApprovedSpecialSupplies.Any(entry => entry.id == crate.Equipment?.Id)).ToArray();

            static int Attempts(FarmSession farm) =>
                farm.SpecialPlaced + farm.SpecialSkippedUnavailable + farm.SpecialSkippedFuel + farm.SpecialUnplaced;
        }

        [UnityTest]
        public IEnumerator EnhancementModuleResolvesCarriedStatAcrossTransferDropAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            Assert.That(command.Display.Shortcuts.Bind(ShortcutAction.Inventory, Key.None, out _),
                Is.EqualTo(ShortcutBindResult.Applied));
            selection.SelectSingle(donor, false);

            encounter.AdvanceFarm(1799);
            Assert.That(ModulesOnGround(), Is.Empty);
            encounter.AdvanceFarm(2520);
            var spawned = ModulesOnGround();
            Assert.That(spawned, Has.Length.EqualTo(2));
            AssertStat(donor, 0);
            AssertStat(recipient, 0);
            for (int slot = 0; slot < spawned.Length; slot++)
            {
                var crate = spawned[slot];
                Assert.That(donor.Navigation.Agent.Warp(crate.Position), Is.True);
                var beforePickup = SupportStats(donor);
                Assert.That(encounter.TakeTargetedSupply(donor, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(donor.Inventory.Quantity(slot), Is.EqualTo(1));
                AssertStat(donor, 20);
                Assert.That(SupportStats(donor), Is.EqualTo(beforePickup));
            }
            var first = donor.Inventory.At(0);
            var second = donor.Inventory.At(1);
            Assert.That(first.Definition.Level, Is.EqualTo(3));
            Assert.That(donor.Inventory.ActivePassiveItem(ItemEffect.EnhancementModule), Is.SameAs(first));
            yield return null;
            var displayed = donor.GetComponent<Combatant>().CarriedAttackStatModifier.Percent;
            Assert.That(GameObject.Find("Inventory F1").GetComponentInChildren<Text>().text,
                Does.Contain(UiText.Get("InventoryEnhancementActive", UiText.Get(first.Definition.LabelKey), displayed)));
            Assert.That(GameObject.Find("Inventory F2").GetComponentInChildren<Text>().text, Does.Not.Contain("+20%"));

            Assert.That(recipient.Navigation.Agent.Warp(donor.transform.position), Is.True);
            var donorSupport = SupportStats(donor);
            var recipientSupport = SupportStats(recipient);
            Assert.That(command.TransferInventory(donor, recipient, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(donor.Inventory.ActivePassiveItem(ItemEffect.EnhancementModule), Is.SameAs(second));
            Assert.That(recipient.Inventory.ActivePassiveItem(ItemEffect.EnhancementModule), Is.SameAs(first));
            AssertStat(donor, 20);
            AssertStat(recipient, 20);
            Assert.That(SupportStats(donor), Is.EqualTo(donorSupport));
            Assert.That(SupportStats(recipient), Is.EqualTo(recipientSupport));
            Assert.That(command.DropInventory(donor, 1, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            AssertStat(donor, 0);
            Assert.That(SupportStats(donor), Is.EqualTo(donorSupport));
            var dropped = ModulesOnGround().Single();
            Assert.That(dropped.Source, Is.EqualTo(SupplySource.Dropped));

            const string saveName = "Enhancement module identity";
            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            yield return null;
            Assert.That(saved.entities.farm.otherEquipmentVersion, Is.EqualTo((int)FarmOtherGearVersion.Enhancement));
            Assert.That(saved.entities.farm.otherEquipmentTierThree.Single().count, Is.EqualTo(2));
            encounter = command.ActiveEncounter;
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            Assert.That(recipient.Inventory.ActivePassiveItem(ItemEffect.EnhancementModule).InstanceId, Is.EqualTo(first.InstanceId));
            AssertStat(donor, 0);
            AssertStat(recipient, 20);
            encounter.AdvanceFarm(2730);
            var restored = ModulesOnGround().Single();
            Assert.That(restored.EntityId, Is.EqualTo(dropped.EntityId));
            Assert.That(donor.Navigation.Agent.Warp(restored.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(donor, restored, restored.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(donor.Inventory.ActivePassiveItem(ItemEffect.EnhancementModule).InstanceId, Is.EqualTo(second.InstanceId));
            AssertStat(donor, 20);

            static void AssertStat(SquadUnit unit, double percent)
            {
                const double syntheticBase = 75;
                var modifier = unit.GetComponent<Combatant>().CarriedAttackStatModifier;
                Assert.That(modifier.Percent, Is.EqualTo(percent));
                Assert.That(syntheticBase * modifier.Multiplier, Is.EqualTo(percent == 0 ? 75 : 90).Within(.0001));
            }

            static (int Health, int Energy, float Walk, double Cooldown, double HealthRecovery, double EnergyRecovery)
                SupportStats(SquadUnit unit)
            {
                var actor = unit.GetComponent<Combatant>();
                return (actor.Maximum, actor.MaximumEnergy, actor.WalkSpeed, actor.SkillCooldownFactorAt(Time.timeAsDouble),
                    actor.RecoveryRate(GrowthAttribute.Health), actor.RecoveryRate(GrowthAttribute.Energy));
            }

            SupplyCrate[] ModulesOnGround() => encounter.SupplyCrates.Where(crate =>
                !crate.IsEmpty && crate.Equipment?.Id == EquipmentContent.EnhancementModuleId).ToArray();
        }

        [UnityTest]
        public IEnumerator ProductionCarriedGearCanBePickedUpAndReusedAfterMenuContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.ScheduledLoot, Is.Null);
            encounter.AdvanceFarm(840);
            Assert.That(CountGear("gear.energy") + CountGear("gear.medical"), Is.Zero);
            int earlyBackpacks = CountGear("gear.backpack");
            Assert.That(earlyBackpacks, Is.EqualTo(25));
            Assert.That(encounter.Farming.OtherEquipmentPlaced, Is.EqualTo(25));
            encounter.AdvanceFarm(899.99);
            Assert.That(CountGear("gear.backpack"), Is.EqualTo(earlyBackpacks));
            Assert.That(CountGear("gear.energy") + CountGear("gear.medical"), Is.Zero);
            for (int seconds = 1050; seconds <= 2940 &&
                (CountGear("gear.energy") == 0 || CountGear("gear.medical") == 0); seconds += 210)
                encounter.AdvanceFarm(seconds);
            var kitCrate = encounter.SupplyCrates.FirstOrDefault(crate =>
                crate.Source == SupplySource.Farm && crate.Equipment?.Id == "gear.medical");
            Debug.Log($"TFCORE38B: earlyBackpacks={earlyBackpacks}; energy={CountGear("gear.energy")}; kits={CountGear("gear.medical")}; cycles={encounter.Farming.Cycles}.");
            if (kitCrate == null && !Environment.GetCommandLineArgs().Contains("-tfFarmSeed"))
                Assert.Ignore("This stochastic run did not draw a medical kit; run with the documented seed.");
            Assert.That(kitCrate, Is.Not.Null);
            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(kitCrate.Position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            var groundVisual = WorldSupportProps(encounter).Single(prop => prop.WorldEntityId == kitCrate.EntityId);
            Assert.That(groundVisual.DefinitionId, Is.EqualTo("gear.medical"));
            Assert.That(groundVisual.Position, Is.EqualTo(kitCrate.Position));
            Assert.That(groundVisual.Floor, Is.EqualTo(1));
            Assert.That(groundVisual.Fallback, Is.EqualTo(SupportPropFallback.GroundMarker));
            Click("Take Treatment Button");
            Assert.That(kitCrate.IsEmpty, Is.True);
            Assert.That(WorldSupportProps(encounter).Any(prop => prop.WorldEntityId == kitCrate.EntityId), Is.False);
            Assert.That(encounter.TryReadCarriedSupportProp(unit, 0, out var carried), Is.True);
            Assert.That(carried.WorldEntityId, Is.EqualTo(Guid.Empty));
            Assert.That(carried.Fallback, Is.EqualTo(SupportPropFallback.InventoryLabel));
            Assert.That(carried.ItemInstanceId, Is.EqualTo(groundVisual.ItemInstanceId));
            var kit = unit.Inventory.At(0);
            Assert.That(kit.Definition.Id, Is.EqualTo("gear.medical"));
            int cycles = encounter.Farming.Cycles;
            int placed = encounter.Farming.OtherEquipmentPlaced;
            Assert.That(placed, Is.EqualTo(cycles * 5));
            var approvedGear = EquipmentContent.ApprovedOtherGear.Select(definition => definition.Id).ToArray();
            Assert.That(encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Farm && !crate.IsEmpty &&
                crate.Equipment?.Id.StartsWith("gear.", StringComparison.Ordinal) == true).All(crate =>
                    approvedGear.Contains(crate.Equipment.Id) && crate.CaptureSupply(Time.timeAsDouble, 1).items.Length == 1), Is.True);
            Debug.Log($"TFCORE38F: placed={placed}/{cycles * 5}; backpacks={earlyBackpacks}; energy={CountGear("gear.energy")}; cycles={cycles}.");
            var remaining = ExistingFarmIds();

            Click("Inventory F1");
            yield return new WaitForSeconds(.6f);
            Assert.That(unit.Inventory.At(0), Is.SameAs(kit));
            Assert.That(kit.ReuseReadyAt - Time.timeAsDouble, Is.InRange(178d, 180d));

            yield return SaveGeneratorAndReturn(profile, "Production carried gear");
            (command, _) = ContinueGeneratorSave(profile, "Production carried gear");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            unit = command.SquadMembers.Single();
            var restored = unit.Inventory.At(0);
            Assert.That(restored.InstanceId, Is.EqualTo(kit.InstanceId));
            Assert.That(encounter.TryReadCarriedSupportProp(unit, 0, out carried), Is.True);
            Assert.That(carried.DefinitionId, Is.EqualTo(groundVisual.DefinitionId));
            Assert.That(carried.ItemInstanceId, Is.EqualTo(groundVisual.ItemInstanceId));
            Assert.That(restored.ReuseReadyAt - Time.timeAsDouble, Is.InRange(175d, 180d));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            encounter.AdvanceFarm((cycles - 1) * 210);
            Assert.That(encounter.Farming.Cycles, Is.EqualTo(cycles));
            Assert.That(encounter.Farming.OtherEquipmentPlaced, Is.EqualTo(placed));
            Assert.That(ExistingFarmIds(), Is.EquivalentTo(remaining));

            int CountGear(string id) => encounter.SupplyCrates.Count(crate =>
                crate.Source == SupplySource.Farm && !crate.IsEmpty && crate.Equipment?.Id == id);

            Guid[] ExistingFarmIds() => encounter.SupplyCrates
                .Where(crate => crate.Source == SupplySource.Farm && !crate.IsEmpty).Select(crate => crate.EntityId).ToArray();
        }

        [UnityTest]
        public IEnumerator ApprovedInstallationLootReplacesLegacyRoundsAndContinuesThroughMapMenu()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var initial = InstallationsOnGround();
            Assert.That(initial.Length, Is.EqualTo(encounter.Farming.InstallationPlaced));
            Assert.That(initial.Length + encounter.Farming.InstallationSkippedReserved, Is.LessThanOrEqualTo(5));
            VerifyBundles(initial);
            var picked = initial.FirstOrDefault(crate => crate.Equipment.Installation is InstallationKind.SupplyStorage or InstallationKind.Campfire);
            if (picked == null && !Environment.GetCommandLineArgs().Contains("-tfFarmSeed"))
                Assert.Ignore("This stochastic run needs the documented seed to pick up a support placement.");
            Assert.That(picked, Is.Not.Null);
            var unit = command.SquadMembers.Single();
            Assert.That(unit.Navigation.Agent.Warp(picked.Position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            Click("Take Treatment Button");
            Assert.That(picked.IsEmpty, Is.True);
            var item = unit.Inventory.At(0);
            var remaining = InstallationsOnGround().Select(crate => crate.EntityId).ToArray();
            int startReserved = encounter.Farming.InstallationSkippedReserved;

            yield return SaveGeneratorAndReturn(profile, "Approved installation loot");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Approved installation loot");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(saved.entities.farm.installationVersion, Is.EqualTo((int)FarmInstallationVersion.OccupiedStation));
            Assert.That(encounter.Farming.InstallationPlaced, Is.EqualTo(initial.Length));
            Assert.That(encounter.Farming.InstallationSkippedReserved, Is.EqualTo(startReserved));
            Assert.That(command.SquadMembers.Single().Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(InstallationsOnGround().Select(crate => crate.EntityId), Is.EquivalentTo(remaining));

            encounter.AdvanceFarm(209.99);
            Assert.That(encounter.Farming.Cycles, Is.EqualTo(1));
            encounter.AdvanceFarm(210);
            var next = InstallationsOnGround().Where(crate => !remaining.Contains(crate.EntityId)).ToArray();
            VerifyBundles(next);
            Assert.That(next.Length, Is.EqualTo(encounter.Farming.InstallationPlaced - initial.Length));
            Assert.That(next.Length + encounter.Farming.InstallationSkippedReserved - startReserved, Is.LessThanOrEqualTo(5));
            var afterNext = InstallationsOnGround().Select(crate => crate.EntityId).ToArray();
            encounter.AdvanceFarm(210);
            Assert.That(InstallationsOnGround().Select(crate => crate.EntityId), Is.EquivalentTo(afterNext));
            encounter.AdvanceFarm(420);
            Assert.That(encounter.Farming.GeneratorCount, Is.LessThanOrEqualTo(2));
            Assert.That(InstallationsOnGround().Count(crate => crate.Equipment.Id == "generator"), Is.EqualTo(encounter.Farming.GeneratorCount));
            Assert.That(encounter.Farming.InstallationSkippedReserved, Is.Zero);
            Debug.Log($"TFCORE38E: start={initial.Length}/5; next={next.Length}/5; afterThird={encounter.Farming.InstallationPlaced}/15; reserved={encounter.Farming.InstallationSkippedReserved}; generators={encounter.Farming.GeneratorCount}; pickup={item.Definition.Id}.");

            SupplyCrate[] InstallationsOnGround() => encounter.SupplyCrates.Where(crate =>
                crate.Source == SupplySource.Farm && !crate.IsEmpty && crate.Equipment?.Installation != null).ToArray();

            void VerifyBundles(SupplyCrate[] crates)
            {
                foreach (var crate in crates)
                {
                    var row = crate.CaptureSupply(Time.timeAsDouble, 1);
                    Assert.That(row.items.Length, Is.EqualTo(crate.Equipment.Id == "barricade" ? 2 : 1));
                }
            }
        }

        [UnityTest]
        public IEnumerator ProductionSupportLootUsesOrdinaryMapAndContinuesWithoutDuplicate()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.ScheduledLoot, Is.Null);
            Assert.That(encounter.Farming.GuaranteedRolls, Is.EqualTo(70));
            CheckLootSchedule(last: 0, next: 210);
            var start = SupportGround();
            for (int cycle = 1; start.Length == 0 && cycle < 8; cycle++)
            {
                encounter.AdvanceFarm(cycle * 210);
                start = SupportGround();
            }
            Assert.That(start.Length, Is.InRange(1, 5));
            int cycles = encounter.Farming.Cycles;
            double nextAt = cycles * 210;
            var unit = command.SquadMembers.Single();
            var pickup = start.FirstOrDefault(crate => crate.Equipment.Id == "supply-storage") ?? start[0];
            Assert.That(unit.Navigation.Agent.Warp(pickup.Position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            Click("Take Treatment Button");
            Assert.That(pickup.IsEmpty, Is.True);
            string definition = unit.Inventory.At(0).Definition.Id;
            var itemId = unit.Inventory.At(0).InstanceId;
            Assert.That(EquipmentContent.IsProductionSupportInstallation(definition), Is.True);
            var remaining = SupportGround().Select(crate => crate.EntityId).ToArray();

            CheckLootSchedule(last: (int)nextAt - 210, next: (int)nextAt);
            yield return SaveGeneratorAndReturn(profile, "Production support loot");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Production support loot");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            Assert.That(encounter.ScheduledLoot, Is.Null);
            Assert.That(encounter.Farming.Cycles, Is.EqualTo(cycles));
            Assert.That(command.SquadMembers.Single().Inventory.At(0).InstanceId, Is.EqualTo(itemId));
            Assert.That(SupportGround().Select(crate => crate.EntityId), Is.EquivalentTo(remaining));
            Assert.That(saved.entities.farm.next, Is.EqualTo(nextAt));
            CheckLootSchedule(last: (int)nextAt - 210, next: (int)nextAt);
            encounter.AdvanceFarm(nextAt - .01);
            Assert.That(encounter.Farming.NextLootRoundSeconds, Is.EqualTo(nextAt));
            Assert.That(SupportGround().Select(crate => crate.EntityId), Is.EquivalentTo(remaining));
            encounter.AdvanceFarm(nextAt);
            Assert.That(encounter.Farming.Cycles, Is.EqualTo(cycles + 1));
            CheckLootSchedule(last: (int)nextAt, next: (int)nextAt + 210);
            Assert.That(encounter.Farming.GuaranteedRolls, Is.EqualTo(70 * (cycles + 1)));
            var next = SupportGround();
            Assert.That(next.Length - remaining.Length, Is.InRange(0, 5));
            if (saved.matchSeed == 123)
            {
                Assert.That(start.Length, Is.EqualTo(2));
                Assert.That(definition, Is.EqualTo("supply-storage"));
                Assert.That(next.Length - remaining.Length, Is.EqualTo(1));
            }
            encounter.AdvanceFarm(nextAt);
            Assert.That(SupportGround().Select(crate => crate.EntityId), Is.EquivalentTo(next.Select(crate => crate.EntityId)));
            Debug.Log($"TFCORE38A: start={start.Length}/5; next={next.Length - remaining.Length}/5; pickup={definition}.");

            static void CheckLootSchedule(int last, int next)
            {
                Click("Pause Match");
                Click("Open Loot Details");
                var schedule = GameObject.Find("Loot Round Schedule").GetComponent<Text>();
                Assert.That(schedule.text, Is.EqualTo(UiText.Get("LootLedgerScope",
                    last / 60, last % 60, 115, next / 60, next % 60)));
                Assert.That(schedule.preferredHeight, Is.LessThanOrEqualTo(schedule.rectTransform.rect.height + .5f));
                Click("Close Loot Details");
                Click("Resume Match");
            }

            SupplyCrate[] SupportGround() => encounter.SupplyCrates.Where(crate =>
                !crate.IsEmpty && crate.Source == SupplySource.Farm &&
                EquipmentContent.IsProductionSupportInstallation(crate.Equipment?.Id)).ToArray();
        }

        [UnityTest]
        public IEnumerator StartingLoadoutShowsLightEquipmentAndContinueKeepsSavedSelection()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Starting loadout checkpoint";
            Click("Add Medic (2 max)");
            Click("Add Scout (4 max)");
            Click("Add Rifleman (3 max)");
            Click("Add Radio Operator (4 max)");
            Click("Leader 1");
            Click("Start combat");
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var members = command.SquadMembers.ToDictionary(member => member.DeploymentMember.RoleId);
            var expected = new Dictionary<string, string>
            {
                ["medic"] = "primary.rifle-light", ["scout"] = "primary.rifle-light",
                ["rifleman"] = "primary.rifle", ["radio-operator"] = "primary.rifle"
            };
            Assert.That(members.Keys, Is.EquivalentTo(expected.Keys));
            foreach (var row in expected)
            {
                var member = members[row.Key];
                var inventory = member.Inventory;
                var item = inventory.At(UnitInventory.PrimarySlot);
                Assert.That(item.Definition.Id, Is.EqualTo(row.Value));
                Assert.That(inventory.TotalSlots, Is.EqualTo(8));
                Assert.That(inventory.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
                Assert.That(inventory.At(UnitInventory.ArmorSlot).Definition.Id, Is.EqualTo("armor.basic"));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(GameObject.Find("Inventory F7").GetComponentInChildren<Text>().text,
                    Does.Contain(UiText.Get(item.Definition.LabelKey)));
            }

            // Represent a saved light-role member who selected the older compatible item.
            var medic = members["medic"];
            var legacyItem = new ItemInstance(InventoryCatalog.FindPickup("primary.rifle"));
            var crate = new SupplyCrate(medic.transform.position, legacyItem, 2, SupplySource.Dropped);
            ((List<SupplyCrate>)encounter.SupplyCrates).Add(crate);
            Assert.That(encounter.TakeTargetedSupply(medic, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(medic.Inventory.At(UnitInventory.PrimarySlot), Is.SameAs(legacyItem));
            var heldIds = members.ToDictionary(pair => pair.Key,
                pair => pair.Value.Inventory.At(UnitInventory.PrimarySlot).InstanceId);
            expected["medic"] = "primary.rifle";

            yield return SaveGeneratorAndReturn(profile, "Starting equipment");
            (command, _) = ContinueGeneratorSave(profile, "Starting equipment");
            yield return null;
            Assert.That(command.ActiveEncounter, Is.Not.Null);
            members = command.SquadMembers.ToDictionary(member => member.DeploymentMember.RoleId);
            foreach (var row in expected)
            {
                var inventory = members[row.Key].Inventory;
                var item = inventory.At(UnitInventory.PrimarySlot);
                Assert.That(item.Definition.Id, Is.EqualTo(row.Value));
                Assert.That(item.InstanceId, Is.EqualTo(heldIds[row.Key]));
                Assert.That(inventory.Quantity(UnitInventory.ReserveSlot), Is.EqualTo(8));
            }
        }

        [UnityTest]
        public IEnumerator CatalogGearFarmsDisplaysMountsTransfersAndRestores(
            [Values("rifleman", "sniper", "engineer", "machine-gunner")] string role)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(role == "rifleman" ? 0 : 1000);
            var (category, addRole, ids, min, max, range) = role switch
            {
                "sniper" => (PrimaryClass.Precision, "Add Sniper (4 max)",
                    new[] { "primary.falcon", "primary.specter", "primary.horizon", "primary.sentinel" }, "350", "400", "650"),
                "engineer" => (PrimaryClass.CloseRange, "Add Engineer (4 max)",
                    new[] { "primary.morrow", "primary.bastion", "primary.reaver", "primary.rampart" }, "190", "220", "120"),
                "machine-gunner" => (PrimaryClass.Support, "Add Machine Gunner (4 max)",
                    new[] { "primary.cyclone", "primary.tempest" }, "140", "190", "300"),
                _ => (PrimaryClass.Rifle, "",
                    new[] { "primary.vesper", "primary.rook", "primary.aegis", "primary.swift" }, "115", "130", "250")
            };
            if (role == "rifleman") Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            else
            {
                command.ProbeProfile = profile;
                command.GetComponent<FormationPanel>().UseTraitProfile(profile);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Display catalog";
                if (GameObject.Find("Unlock " + role)?.GetComponent<Button>()?.interactable == true) Click("Unlock " + role);
                Click(addRole);
                Click(addRole);
                Click("Leader 1");
                Click("Start combat");
            }
            string baseline = InventoryCatalog.StartingPrimary(role).Id;
            string firstLabel = InventoryCatalog.FindPickup(ids[0]).LabelKey;
            string secondLabel = InventoryCatalog.FindPickup(ids[1]).LabelKey;
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var donor = command.SquadMembers[0];
            var recipient = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(donor, false);
            Assert.That(command.Display.Shortcuts.Bind(ShortcutAction.Inventory, Key.None, out _),
                Is.EqualTo(ShortcutBindResult.Applied));
            var original = donor.Inventory.At(UnitInventory.PrimarySlot).InstanceId;
            float replacementBonus = role is "rifleman" or "machine-gunner" ? .5f : 0;

            encounter.AdvanceFarm(899);
            Assert.That(ItemsOnGround(), Is.Empty);
            encounter.AdvanceFarm(1799);
            Assert.That(ItemsOnGround().All(crate => crate.Equipment.Level == 2), Is.True);
            encounter.AdvanceFarm(role == "rifleman" ? 4620 : 6300);
            var crates = ItemsOnGround();
            Assert.That(crates.Select(crate => crate.Equipment.Id).Distinct(), Is.EquivalentTo(ids));
            Assert.That(crates.Where(crate => crate.Equipment.Level == 3).GroupBy(crate => crate.Equipment.Id)
                .Select(group => group.Count()), Is.All.InRange(1, 2));

            var crate = crates.First(row => row.Equipment.Id == ids[0]);
            Assert.That(donor.Navigation.Agent.Warp(crate.Position), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(crate.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(donor, crate, crate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var item = donor.Inventory.At(0);
            Assert.That(item.Definition.Category, Is.EqualTo(category));
            yield return null;
            var slot = GameObject.Find("Inventory F1");
            Assert.That(slot.GetComponentInChildren<Text>().text, Does.Contain(firstLabel).And.Contain("LV" + item.Definition.Level));
            slot.GetComponent<EventTrigger>().OnPointerEnter(null);
            Assert.That(GameObject.Find("Inventory Damage Tooltip").GetComponent<Text>().text,
                Does.Contain(min).And.Contain(max).And.Contain(range));
            slot.GetComponent<EventTrigger>().OnPointerExit(null);
            Click("Inventory F1");
            Assert.That(donor.Inventory.ItemForInventoryUi(UnitInventory.PrimarySlot), Is.SameAs(item));
            Assert.That(donor.Inventory.At(0), Is.Null);
            yield return null;
            Assert.That(GameObject.Find("Inventory F7").GetComponentInChildren<Text>().text, Does.Contain(firstLabel));

            var otherCrate = crates.First(row => row.Equipment?.Id == ids[1]);
            Assert.That(donor.Navigation.Agent.Warp(otherCrate.Position), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(otherCrate.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(donor, otherCrate, otherCrate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var replacement = donor.Inventory.At(0);
            float donorWalk = donor.GetComponent<Combatant>().WalkSpeed;
            float recipientWalk = recipient.GetComponent<Combatant>().WalkSpeed;
            AssertWalk(donor, donorWalk, item);
            Assert.That(command.MoveInventory(donor, 0, UnitInventory.PrimarySlot, 1), Is.EqualTo(SupplyActionResult.DisplayEquipped));
            AssertWalk(donor, donorWalk + replacementBonus, replacement);
            Assert.That(donor.Inventory.DisplayEquipment, Is.SameAs(replacement));
            Assert.That(donor.Inventory.At(0), Is.SameAs(item), "Replacement returns the previous display item to the vacated slot.");
            Assert.That(donor.Inventory.At(UnitInventory.PrimarySlot).InstanceId, Is.EqualTo(original));

            FillPack(donor);
            Assert.That(command.UseInventorySlot(UnitInventory.PrimarySlot), Is.EqualTo(SupplyActionResult.InventoryFull));
            Assert.That(donor.Inventory.DisplayEquipment, Is.SameAs(replacement));
            Assert.That(command.DropInventory(donor, 1, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            Assert.That(command.UseInventorySlot(UnitInventory.PrimarySlot), Is.EqualTo(SupplyActionResult.DisplayUnequipped));
            Assert.That(donor.Inventory.At(1), Is.SameAs(replacement));
            AssertWalk(donor, donorWalk, null);
            Assert.That(command.UseInventorySlot(1), Is.EqualTo(SupplyActionResult.DisplayEquipped));
            AssertWalk(donor, donorWalk + replacementBonus, replacement);

            FillPack(recipient);
            Assert.That(command.TransferInventory(donor, recipient, UnitInventory.PrimarySlot, 1),
                Is.EqualTo(SupplyActionResult.TransferUnavailable));
            Assert.That(donor.Inventory.DisplayEquipment, Is.SameAs(replacement));
            selection.SelectSingle(recipient, false);
            Assert.That(command.DropInventory(recipient, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            selection.SelectSingle(donor, false);
            Assert.That(command.TransferInventory(donor, recipient, UnitInventory.PrimarySlot, 1),
                Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(donor.Inventory.DisplayEquipment, Is.Null);
            Assert.That(recipient.Inventory.At(0), Is.SameAs(replacement));
            AssertWalk(donor, donorWalk, null);
            AssertWalk(recipient, recipientWalk, null);
            selection.SelectSingle(recipient, false);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.DisplayEquipped));
            AssertWalk(recipient, recipientWalk + replacementBonus, replacement);

            const string save = "Equipment catalog mount";
            yield return SaveGeneratorAndReturn(profile, save);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, save);
            yield return null;
            donor = command.SquadMembers[0];
            recipient = command.SquadMembers[1];
            Assert.That(recipient.Inventory.DisplayEquipment.InstanceId, Is.EqualTo(replacement.InstanceId));
            AssertWalk(recipient, recipientWalk + replacementBonus, replacement);
            AssertWalk(donor, donorWalk, null);
            Assert.That(donor.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(donor.Inventory.At(UnitInventory.PrimarySlot).InstanceId, Is.EqualTo(original));
            Assert.That(saved.entities.farm.displayEquipmentTierThree.Select(row => row.count), Is.All.InRange(1, 2));
            Assert.That(command.SquadMembers[1].Inventory.At(UnitInventory.PrimarySlot).Definition.Id, Is.EqualTo(baseline));
            command.GetComponent<UnitSelection>().SelectSingle(recipient, false);
            yield return null;
            Assert.That(GameObject.Find("Inventory F7").GetComponentInChildren<Text>().text, Does.Contain(secondLabel));
            Click("Drop Primary Button");
            encounter = command.ActiveEncounter;
            var dropped = encounter.SupplyCrates.Single(row => row.Source == SupplySource.Dropped &&
                row.Equipment?.Id == replacement.Definition.Id);
            Assert.That(recipient.Inventory.DisplayEquipment, Is.Null);
            AssertWalk(recipient, recipientWalk, null);
            Assert.That(recipient.Inventory.At(UnitInventory.PrimarySlot).Definition.Id, Is.EqualTo(baseline));
            Assert.That(recipient.Navigation.Agent.Warp(dropped.Position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(recipient, dropped, dropped.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(recipient.Inventory.At(0).InstanceId, Is.EqualTo(replacement.InstanceId));

            static void AssertWalk(SquadUnit unit, float expected, ItemInstance displayed)
            {
                var actor = unit.GetComponent<Combatant>();
                Assert.That(actor.EquippedCatalogStats, Is.EqualTo(displayed?.Definition.CatalogStats));
                Assert.That(actor.WalkSpeed, Is.EqualTo(expected).Within(.001));
                Assert.That(unit.Navigation.Agent.speed, Is.EqualTo(expected).Within(.001));
            }

            static void FillPack(SquadUnit unit)
            {
                for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++)
                    if (unit.Inventory.At(slot) == null)
                        Assert.That(unit.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("gear.backpack"))), Is.True);
            }

            SupplyCrate[] ItemsOnGround() => encounter.SupplyCrates.Where(row =>
                !row.IsEmpty && row.Source == SupplySource.Farm && row.Equipment?.IsDisplayEquipment == true &&
                row.Equipment.Category == category).ToArray();
        }

        [UnityTest]
        public IEnumerator QaEquipmentPreviewCanBeTransferredAndRestoredThroughMapMenu()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder, scheduledLootQa: true, scheduledGearQa: true);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var first = command.SquadMembers[0];
            var second = command.SquadMembers[1];
            string firstId = first.UnitId, secondId = second.UnitId;
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(first, pad, Vector3.back), Is.True);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(second, pad, Vector3.forward), Is.True);
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(first, false);
            var vesper = new ItemInstance(InventoryCatalog.FindQaPreview("primary.vesper"));
            var rook = new ItemInstance(InventoryCatalog.FindQaPreview("primary.rook"));
            var previewCrate = new SupplyCrate(first.transform.position, new[] { vesper }, 2, SupplySource.Dropped);
            ((List<SupplyCrate>)encounter.SupplyCrates).Add(previewCrate);
            Assert.That(encounter.TakeTargetedSupply(first, previewCrate, previewCrate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            yield return null;
            Assert.That(GameObject.Find("Inventory F1").GetComponentInChildren<Text>().text,
                Does.Contain(UiText.Get("InventoryCatalogPreview", "Vesper")));
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            Assert.That(command.TransferInventory(first, second, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(second.Inventory.At(0), Is.SameAs(vesper));
            selection.SelectSingle(second, false);
            Assert.That(command.DropInventory(second, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            var dropped = encounter.SupplyCrates.Single(row => !row.IsEmpty && row.Equipment?.Id == "primary.vesper");
            Assert.That(first.Inventory.TryStore(rook), Is.True);
            Assert.That(encounter.ScheduledLoot.SuccessfulItems("primary.vesper"), Is.Zero);
            Assert.That(encounter.ScheduledLoot.SuccessfulItems("primary.rook"), Is.Zero);

            yield return SaveGeneratorAndReturn(profile, "QA equipment previews");
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder, scheduledLootQa: true, scheduledGearQa: true);
            (command, _) = ContinueGeneratorSave(profile, "QA equipment previews");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            first = command.SquadMembers.Single(member => member.UnitId == firstId);
            second = command.SquadMembers.Single(member => member.UnitId == secondId);
            Assert.That(first.Inventory.At(0).InstanceId, Is.EqualTo(rook.InstanceId));
            Assert.That(first.Inventory.At(UnitInventory.PrimarySlot).Definition.Id, Is.EqualTo("primary.rifle"));
            var restored = encounter.SupplyCrates.Single(row => row.EntityId == dropped.EntityId);
            Assert.That(encounter.TakeTargetedSupply(second, restored, restored.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(second.Inventory.At(0).InstanceId, Is.EqualTo(vesper.InstanceId));
            Assert.That(restored.IsEmpty, Is.True);
        }

        [UnityTest]
        public IEnumerator ScheduledGearAuditPlacesOnlyEligibleMapLootAndContinues()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder, scheduledLootQa: true, scheduledGearQa: true);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var schedule = encounter.ScheduledLoot;
            var approved = new Dictionary<string, int>
            {
                ["armor.basic"] = 1, ["armor.light"] = 1, ["armor.reinforced"] = 2,
                ["armor.special"] = 2, ["armor.special-suit"] = 3, ["armor.heavy"] = 3,
                ["gear.backpack"] = 1, ["gear.energy"] = 2, ["gear.communications"] = 2, ["gear.medical"] = 2
            };
            var start = GearOnGround();
            var startParts = PartsOnGround();
            Assert.That(startParts.Length, Is.EqualTo(5));
            Assert.That(startParts.All(crate => crate.Equipment.Id == "optic.basic"), Is.True);
            var unit = command.SquadMembers.Single();
            var part = new ItemInstance(InventoryCatalog.FindPickup("optic.basic"));
            var supply = new SupplyCrate(unit.transform.position, new[] { part }, 2, SupplySource.Dropped);
            ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, supply);
            Assert.That(encounter.TakeTargetedSupply(unit, supply, supply.Revision), Is.EqualTo(SupplyActionResult.Collected));
            yield return null;
            Assert.That(profile.Encyclopedia.KnowsItem("optic.basic"), Is.True);
            Click("Pause Match");
            Click("Open Encyclopedia");
            int pageGuard = 20;
            bool sawAcquiredPart = false, sawDesignPreview = false;
            while (GameObject.Find("Encyclopedia Next").GetComponent<Button>().interactable)
            {
                Assert.That(--pageGuard, Is.GreaterThan(0));
                sawAcquiredPart |= EncyclopediaPageButtons().Any(button =>
                    button.GetComponentInChildren<Text>().text == (UiText.IsKorean ? "조준경" : "Sight"));
                var preview = EncyclopediaPageButtons().FirstOrDefault(button =>
                    button.GetComponentInChildren<Text>().text == "Vesper");
                if (preview != null)
                {
                    Click(preview.name);
                    Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaCatalogPending", 2,
                        UiText.Get("EncyclopediaItemGear"))), Is.True);
                    Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaEquipmentDesign", 115, 130, .45f, 250, 30, 1.8f)), Is.True);
                    sawDesignPreview = true;
                }
                Click("Encyclopedia Next");
            }
            Assert.That(sawAcquiredPart && sawDesignPreview, Is.True);
            Click(EncyclopediaPageButtons().OrderBy(button => int.Parse(button.name.Split(' ')[^1])).Last().name);
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaCatalogFuture", 2, UiText.Get("EncyclopediaItemPart"))),
                Is.True);
            Click("Encyclopedia Back");
            Click("Resume Match");
            Assert.That(start.Count(crate => crate.Equipment.Id.StartsWith("gear.", StringComparison.Ordinal)), Is.EqualTo(5));
            Assert.That(start.All(crate => crate.Equipment.Level == 1), Is.True);
            Assert.That(schedule.Tally(LootGroup.Equipment).Scheduled, Is.EqualTo(10));
            Assert.That(schedule.Tally(LootGroup.Parts).succeeded, Is.EqualTo(5));
            var ledger = schedule.Capture();
            Assert.That(ledger.splitEquipment, Is.True);
            ReportWindow("start", 0, 0);

            yield return SaveGeneratorAndReturn(profile, "Scheduled gear catalog");
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder, scheduledLootQa: true, scheduledGearQa: true);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Scheduled gear catalog");
            Assert.That(saved.entities.scheduledLoot.splitEquipment, Is.True);
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            schedule = encounter.ScheduledLoot;
            Assert.That(schedule.Cycles, Is.EqualTo(1));
            Assert.That(schedule.Capture().successful.Select(row => (row.id, row.count)),
                Is.EquivalentTo(ledger.successful.Select(row => (row.id, row.count))));
            Assert.That(GearOnGround().Select(crate => crate.EntityId), Is.EquivalentTo(start.Select(crate => crate.EntityId)));
            Assert.That(PartsOnGround().Select(crate => crate.EntityId), Is.EquivalentTo(startParts.Select(crate => crate.EntityId)));
            Assert.That(command.SquadMembers.Single().Inventory.At(0).InstanceId, Is.EqualTo(part.InstanceId));

            encounter.AdvanceFarm(1889);
            Assert.That(schedule.Cycles, Is.EqualTo(9));
            Assert.That(schedule.Tally(LootGroup.Parts).Scheduled, Is.EqualTo(45));
            var beforeLateArmor = schedule.Tally(LootGroup.Equipment);
            var beforeLateGear = schedule.Tally(LootGroup.OtherEquipment);
            int beforeLate = GearOnGround().Length;
            encounter.AdvanceFarm(1890);
            Assert.That(schedule.Cycles, Is.EqualTo(10));
            Assert.That(schedule.Tally(LootGroup.Equipment).Scheduled - beforeLateArmor.Scheduled, Is.EqualTo(15));
            Assert.That(schedule.Tally(LootGroup.Parts).Scheduled, Is.EqualTo(55));
            var lateParts = PartsOnGround();
            Assert.That(lateParts.Select(row => row.Equipment.Id).Distinct(),
                Is.EquivalentTo(new[] { "optic.basic", "optic.scope", "magazine.extended" }));
            Assert.That(lateParts.Length, Is.EqualTo(schedule.Tally(LootGroup.Parts).succeeded));
            var late = GearOnGround();
            Assert.That(late.Length, Is.GreaterThan(beforeLate));
            Assert.That(late.Any(crate => crate.Equipment.Level == 2), Is.True);
            Assert.That(late.All(crate => approved[crate.Equipment.Id] == crate.Equipment.Level), Is.True);
            Assert.That(schedule.GeneratorCount, Is.LessThanOrEqualTo(2));
            if (saved.matchSeed == 5)
            {
                Assert.That(schedule.Tally(LootGroup.OtherEquipment).noCandidate, Is.Zero);
                Assert.That(schedule.SuccessfulItems("gear.medical"), Is.GreaterThan(0));
                Assert.That(schedule.SuccessfulItems("armor.heavy"), Is.GreaterThan(0));
            }

            foreach (var byId in late.GroupBy(crate => crate.Equipment.Id))
            {
                Assert.That(schedule.SuccessfulItems(byId.Key), Is.EqualTo(byId.Count()), byId.Key);
                if (byId.First().Equipment.Level == 3)
                    Assert.That(byId.Count(), Is.LessThanOrEqualTo(2), byId.Key);
            }
            ReportWindow("31:30", beforeLateArmor.succeeded, beforeLateGear.succeeded);
            encounter.AdvanceFarm(1890);
            Assert.That(GearOnGround().Select(crate => crate.EntityId), Is.EquivalentTo(late.Select(crate => crate.EntityId)));

            Button[] EncyclopediaPageButtons() => Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Where(button => button.name.StartsWith("Encyclopedia Entry ", StringComparison.Ordinal)).ToArray();

            SupplyCrate[] PartsOnGround() => encounter.SupplyCrates
                .Where(crate => crate.Source == SupplySource.ScheduledFarmQa && crate.Equipment.Kind == ItemKind.Part).ToArray();

            SupplyCrate[] GearOnGround() => encounter.SupplyCrates
                .Where(crate => crate.Source == SupplySource.ScheduledFarmQa &&
                    (crate.Equipment.Id.StartsWith("gear.", StringComparison.Ordinal) ||
                     crate.Equipment.Id.StartsWith("armor.", StringComparison.Ordinal))).ToArray();

            void ReportWindow(string phase, int armorBefore, int otherBefore)
            {
                var armor = schedule.Tally(LootGroup.Equipment);
                var other = schedule.Tally(LootGroup.OtherEquipment);
                Debug.Log($"CORE35C {phase}: new armor={armor.succeeded - armorBefore}, new other={other.succeeded - otherBefore}, " +
                    $"cumulative equipment={armor.succeeded}/{armor.Scheduled}, other={other.succeeded}/{other.Scheduled}, " +
                    $"parts={schedule.Tally(LootGroup.Parts).succeeded}/{schedule.Tally(LootGroup.Parts).Scheduled}, " +
                    $"equipment unavailable={armor.noCandidate}, equipment placement failures={armor.noPosition}, " +
                    $"other fallback={other.fallback}, generators={schedule.GeneratorCount}.");
            }
        }

        [UnityTest]
        public IEnumerator ScheduledLootQaPlacesAndContinuesRealMapBundlesWithoutDuplicates()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder, scheduledLootQa: true);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var schedule = encounter.ScheduledLoot;
            Assert.That(schedule, Is.Not.Null);
            Assert.That(encounter.Farming.Cycles, Is.Zero, "The QA schedule replaces only random farming.");
            Assert.That(schedule.Cycles, Is.EqualTo(1));
            Assert.That(schedule.NextSeconds, Is.EqualTo(210));
            var fixedIds = encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Fixed)
                .Select(crate => crate.EntityId).ToArray();
            Assert.That(fixedIds, Is.Not.Empty);

            var layout = Resources.FindObjectsOfTypeAll<Map01Layout>().Single(asset => asset.name == "Map01Layout");
            var placement = new MapSupplyPlacement(layout);
            var baseQuantities = new Dictionary<string, int>
            {
                ["ammo.common"] = 2, ["ammo.box"] = 1, ["treatment"] = 2, ["infection-cure"] = 2,
                ["energy"] = 2, ["health-up"] = 1, ["mobility-up"] = 1, ["stamina"] = 2
            };
            var supportQuantities = new Dictionary<string, int>
            {
                ["barricade"] = 2, ["placed-light"] = 1, ["generator"] = 1, ["campfire"] = 1,
                ["rest-site"] = 1, ["field-infirmary"] = 1, ["supply-storage"] = 1
            };
            var atStart = GroundBundles();
            Assert.That(atStart.Count(row => baseQuantities.ContainsKey(row.items[0].definition)), Is.EqualTo(70));
            Assert.That(atStart.Count(row => supportQuantities.ContainsKey(row.items[0].definition)), Is.GreaterThan(0));
            foreach (var region in layout.regions)
            {
                int regional = atStart.Count(row => baseQuantities.ContainsKey(row.items[0].definition) &&
                    Mathf.Abs(row.position.x - region.center.x) <= layout.farmingRegionRadius &&
                    Mathf.Abs(row.position.z - region.center.y) <= layout.farmingRegionRadius);
                Assert.That(regional, Is.GreaterThanOrEqualTo(layout.farming.minimumPerRegion), region.id);
            }
            VerifyGround(atStart, allStillPresent: true);
            LogTallies("start", atStart.Length);

            // Pick up only an ordinary treatment so the saved ledger is proven independent of surviving ground bundles.
            var treatment = atStart.First(row => row.items[0].definition == "treatment");
            var picked = encounter.SupplyCrates.Single(crate => crate.EntityId.ToString("N") == treatment.id);
            var member = command.SquadMembers.Single();
            Assert.That(member.Navigation.Agent.Warp(treatment.position), Is.True);
            Assert.That(encounter.TakeTargetedSupply(member, picked, picked.Revision), Is.EqualTo(SupplyActionResult.Collected));
            var remaining = GroundBundles();
            Assert.That(remaining.Length, Is.EqualTo(atStart.Length - 1));
            var initialLedger = Ledger();
            Assert.That(initialLedger["treatment"], Is.EqualTo(atStart.Where(row => row.items[0].definition == "treatment")
                .Sum(row => row.items.Length)));

            // Return to a verified save point, while preserving the acquired instances.
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, Map01Probe.CampfirePad, Vector3.back), Is.True);
            yield return SaveGeneratorAndReturn(profile, "Scheduled loot QA");
            command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slots.Single().Id, false, profile, out var saved),
                Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(command.ResumePlayerCheckpoint(saved, profile), Is.EqualTo(CheckpointStatus.Incompatible),
                "A QA checkpoint cannot be loaded into the ordinary farming mode.");

            command.UseIsolatedSaves(folder, scheduledLootQa: true);
            (command, saved) = ContinueGeneratorSave(profile, "Scheduled loot QA");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            schedule = encounter.ScheduledLoot;
            Assert.That(schedule.Cycles, Is.EqualTo(1));
            Assert.That(schedule.NextSeconds, Is.EqualTo(210));
            Assert.That(Ledger(), Is.EquivalentTo(initialLedger));
            Assert.That(GroundIds(GroundBundles()), Is.EquivalentTo(GroundIds(remaining)));
            Assert.That(encounter.SupplyCrates.Where(crate => crate.Source == SupplySource.Fixed)
                .Select(crate => crate.EntityId), Is.EquivalentTo(fixedIds));

            encounter.AdvanceFarm(209.99);
            Assert.That(GroundIds(GroundBundles()), Is.EquivalentTo(GroundIds(remaining)));
            encounter.AdvanceFarm(210);
            var next = GroundBundles();
            Assert.That(schedule.Cycles, Is.EqualTo(2));
            Assert.That(schedule.NextSeconds, Is.EqualTo(420));
            var additional = next.Where(row => remaining.All(old => old.id != row.id)).ToArray();
            Assert.That(additional.Count(row => baseQuantities.ContainsKey(row.items[0].definition)), Is.EqualTo(70));
            VerifyGround(additional, allStillPresent: false);
            LogTallies("03:30", additional.Length);
            encounter.AdvanceFarm(210);
            Assert.That(GroundIds(GroundBundles()), Is.EquivalentTo(GroundIds(next)));
            Assert.That(schedule.GeneratorCount, Is.LessThanOrEqualTo(2));
            if (saved.matchSeed == 5)
            {
                Assert.That(schedule.GeneratorCount, Is.EqualTo(2));
                Assert.That(schedule.Tally(LootGroup.Installation).unsupported, Is.EqualTo(1));
                Assert.That(schedule.Tally(LootGroup.Installation).succeeded, Is.EqualTo(9));
            }

            SupplyCheckpoint[] GroundBundles() => encounter.SupplyCrates
                .Where(crate => !crate.IsEmpty && crate.Source == SupplySource.ScheduledFarmQa)
                .Select(crate => crate.CaptureSupply(Time.timeAsDouble, 1)).ToArray();

            Dictionary<string, int> Ledger() => schedule.Capture().successful.ToDictionary(row => row.id, row => row.count);

            static string[] GroundIds(IEnumerable<SupplyCheckpoint> rows) =>
                rows.SelectMany(row => row.items.Select(item => $"{row.id}/{item.id}/{item.definition}")).ToArray();

            void VerifyGround(SupplyCheckpoint[] rows, bool allStillPresent)
            {
                foreach (var row in rows)
                {
                    string id = row.items[0].definition;
                    int quantity = baseQuantities.TryGetValue(id, out int count) ? count : supportQuantities[id];
                    Assert.That(row.items.Length, Is.EqualTo(quantity), id);
                    if (id == "ammo.box") Assert.That(row.items[0].contents.Length, Is.EqualTo(4));
                    Assert.That(placement.TryResolve(row.position, 1, out var trusted), Is.True, row.position.ToString());
                    Assert.That(Vector3.Distance(trusted, row.position), Is.LessThan(.02f));
                }
                var ids = rows.SelectMany(row => row.items).Select(item => item.id).ToArray();
                Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));
                if (allStillPresent)
                    foreach (var definition in rows.SelectMany(row => row.items).GroupBy(item => item.definition))
                        Assert.That(schedule.SuccessfulItems(definition.Key), Is.EqualTo(definition.Count()));
            }

            void LogTallies(string phase, int actualGround)
            {
                var basic = schedule.Tally(LootGroup.Basic);
                var support = schedule.Tally(LootGroup.Installation);
                Debug.Log($"CORE35B {phase}: new ground bundles={actualGround}; cumulative base={basic.succeeded}/{basic.Scheduled}, " +
                    $"support={support.succeeded}/{support.Scheduled}, unsupported={support.unsupported}, " +
                    $"location failures={basic.noPosition + support.noPosition}, generators={schedule.GeneratorCount}.");
            }
        }

        [UnityTest]
        public IEnumerator RawWindMeasurementHeightIsRejectedByContinueWithoutChangingTheSlot()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var avatar = command.SquadMembers.Single();
            var raw = new Vector3(-1050, 0, -1190);
            // Reproduce the original diagnostic injection. Regular movement uses sampled coordinates.
            Assert.That(avatar.Navigation.Agent.Warp(raw), Is.True);
            Assert.That(avatar.transform.position, Is.EqualTo(raw));
            Assert.That(avatar.Navigation.TrySpawnPosition(raw, .2f, out _), Is.False);
            Assert.That(Map01Probe.TryCalibrationGround(avatar.Navigation, raw, out var calibrated), Is.True);
            Assert.That(MapRoute.Flat(calibrated), Is.EqualTo(MapRoute.Flat(raw)));
            Assert.That(calibrated.y - raw.y, Is.EqualTo(.25f).Within(.001));
            Assert.That(encounter.PlacementFloors.FloorAt(calibrated),
                Is.EqualTo(encounter.PlacementFloors.FloorAt(raw)));
            command.GetComponent<UnitSelection>().SelectSingle(avatar, false);
            var wind = encounter.Wind.Value;
            yield return SaveGeneratorAndReturn(profile, "Raw wind measurement");

            string file = Directory.GetFiles(Path.Combine(folder, "Manual"), "*.checkpoint").Single();
            byte[] beforeContinue = File.ReadAllBytes(file);
            var (_, saved) = ContinueGeneratorSave(profile, "Raw wind measurement");
            yield return null;
            yield return null;
            Assert.That(saved.squad.members.Single().position, Is.EqualTo(raw));
            Assert.That(saved.wind.Matches(wind), Is.True);
            command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(File.ReadAllBytes(file), Is.EqualTo(beforeContinue));
        }

        [UnityTest]
        public IEnumerator CalibratedWindMeasurementPositionRetainsTheMoveOnContinue() => ValidPositionContinue(true);

        [UnityTest]
        public IEnumerator NormalDeploymentPositionRetainsTheMoveOnContinue() => ValidPositionContinue(false);

        private IEnumerator ValidPositionContinue(bool calibration)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var avatar = command.SquadMembers.Single();
            string id = avatar.UnitId;
            if (calibration)
            {
                var marker = new Vector3(-1050, 0, -1190);
                Assert.That(Map01Probe.TryCalibrationGround(avatar.Navigation, marker, out var ground), Is.True);
                Assert.That(MapRoute.Flat(ground), Is.EqualTo(MapRoute.Flat(marker)));
                Assert.That(avatar.Navigation.Agent.Warp(ground), Is.True);
            }
            var position = avatar.transform.position;
            int floor = encounter.PlacementFloors.FloorAt(position);
            var wind = encounter.Wind.Value;
            command.GetComponent<UnitSelection>().SelectSingle(avatar, false);
            Assert.That(command.MoveSelected(position + Vector3.back * 10).Status, Is.EqualTo(MoveCommandStatus.Success));
            var destination = avatar.Navigation.Destination;

            string name = calibration ? "Calibrated wind measurement" : "Ordinary deployment movement";
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            var row = saved.squad.members.Single();
            Assert.That(row.position, Is.EqualTo(position));
            Assert.That(row.floor, Is.EqualTo(floor));
            Assert.That(row.hasDestination, Is.True);
            Assert.That(row.destination, Is.EqualTo(destination));

            Assert.That(command.ActiveEncounter, Is.Not.Null);
            Assert.That(command.ActiveEncounter.Wind.Value.Matches(wind), Is.True);
            var restored = command.SquadMembers.Single();
            Assert.That(restored.UnitId, Is.EqualTo(id));
            Assert.That(restored.transform.position, Is.EqualTo(position));
            Assert.That(command.ActiveEncounter.PlacementFloors.FloorAt(restored.transform.position), Is.EqualTo(floor));
            Assert.That(restored.Navigation.HasDestination, Is.True);
            Assert.That(restored.Navigation.Destination, Is.EqualTo(destination));
            Assert.That(command.SkippedCheckpointOrders, Is.Empty);
        }

        private static void SkipRoamingFixture(Encounter encounter)
        {
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
        }

        [UnityTest]
        public IEnumerator RoamingPlacementExcludesBothSquadMembersThroughFiftyMeters()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 2), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.Roaming.Created, Is.Zero);
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, true, WeatherKind.Fog), Is.True);

            var rect = new Rect(-1300, -1400, 1300, 1000);
            var candidate = new Vector2(-850, -1020);
            var distant = new Vector3(-1050, 0, -1200);
            foreach (var member in command.SquadMembers)
                Assert.That(member.Navigation.Agent.Warp(distant), Is.True);
            Assert.That(encounter.CheckRoamingSpawn(candidate, rect, out _), Is.EqualTo(RoamingBlock.None));
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);

            foreach (var member in command.SquadMembers)
            {
                var agent = member.Navigation.Agent;
                Assert.That(agent.Warp(new Vector3(candidate.x - 49, 0, candidate.y)), Is.True);
                Assert.That(encounter.CheckRoamingSpawn(candidate, rect, out _), Is.EqualTo(RoamingBlock.NearSquad));
                Assert.That(agent.Warp(new Vector3(candidate.x - 50, 0, candidate.y)), Is.True);
                Assert.That(encounter.CheckRoamingSpawn(candidate, rect, out _), Is.EqualTo(RoamingBlock.NearSquad));
                Assert.That(agent.Warp(new Vector3(candidate.x - 51, 0, candidate.y)), Is.True);
                Assert.That(encounter.CheckRoamingSpawn(candidate, rect, out _), Is.EqualTo(RoamingBlock.Visible));
                Assert.That(agent.Warp(distant), Is.True);
            }
            Assert.That(encounter.Roaming.Created, Is.Zero);
        }

        [UnityTest]
        public IEnumerator MapWindAffectsCardinalMoveAndContinuesWithoutResampling()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
            Assert.That(encounter.CaptureCheckpoint(out var started), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(started.wind.interval, Is.Zero);
            AssertWindCountdown(180);
            var sequence = new WindCycle(started.matchSeed);
            int interval = Enumerable.Range(1, 16)
                .First(index => sequence.At(index * 180) is { direction: WindDirection.North, speed: >= 15 } &&
                    sequence.At((index + 1) * 180).direction != WindDirection.North);
            double boundary = interval * 180;
            encounter.Evacuation.Advance(boundary - encounter.Evacuation.Elapsed);
            var windy = encounter.Wind.Value;
            Assert.That(windy.interval, Is.EqualTo(interval));
            Assert.That(windy.Matches(sequence.At(boundary)), Is.True);
            Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.Clear));
            Assert.That(encounter.Weather.Snapshot.elapsed, Is.EqualTo(started.weather.elapsed));
            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            var nav = member.Navigation;
            var anchor = new Vector3(-1050, 0, -1200);
            Assert.That(nav.Agent.Warp(anchor), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            float normal = actor.WalkSpeed;
            float lostSpeed = windy.MovementPenalty(Vector3.forward) * Map01Layout.MetersPerSecondPerStat;
            Assert.That(command.MoveSelected(anchor + Vector3.forward * 30).Status, Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(nav.Agent.speed, Is.EqualTo(normal - lostSpeed).Within(.001));
            yield return null;
            Assert.That(nav.Agent.speed, Is.EqualTo(normal - lostSpeed).Within(.001));
            AssertWindCountdown(180);
            var status = GameObject.Find("Wind Status").GetComponent<Text>();
            Assert.That(status.text, Is.EqualTo(UiText.Get("WindStatus", UiText.Get("WindNorth"), windy.speed,
                UiText.Get("Wind" + windy.Tier))));
            command.Issue(Order.Stop);
            Assert.That(nav.Agent.Warp(anchor + Vector3.forward * 10), Is.True);
            Assert.That(command.MoveSelected(anchor).Status, Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(nav.Agent.speed, Is.EqualTo(normal).Within(.001));
            command.Issue(Order.Stop);

            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, Map01Probe.CampfirePad, Vector3.back), Is.True);
            encounter.Evacuation.Advance(boundary + 43 - encounter.Evacuation.Elapsed);
            yield return null;
            AssertWindCountdown(137);
            Assert.That(encounter.CaptureCheckpoint(out var legacy), Is.EqualTo(CheckpointStatus.Ok));
            var expected = legacy.wind;
            legacy.wind.speed = (expected.speed + 1) % 56;
            Assert.That(encounter.PreviewCheckpoint(legacy, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            legacy.wind = default;
            Assert.That(encounter.PreviewCheckpoint(legacy, out _), Is.EqualTo(CheckpointStatus.Ok));

            Click("Pause Match");
            double pausedAt = encounter.Evacuation.Elapsed;
            double? pausedWind = encounter.WindSecondsUntilChange;
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(encounter.WindSecondsUntilChange, Is.EqualTo(pausedWind));
            Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(pausedAt));
            Assert.That(encounter.Wind.Value.Matches(windy), Is.True);
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = "Wind checkpoint";
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Wind checkpoint");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(saved.wind.Matches(windy), Is.True);
            Assert.That(encounter, Is.Not.Null, "Continue must restore the match.");
            Assert.That(encounter.Wind.Value.Matches(windy), Is.True);
            Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.Clear));
            Assert.That(saved.elapsed, Is.LessThan((interval + 1) * 180));
            Assert.That(encounter.WindSecondsUntilChange, Is.EqualTo((interval + 1) * 180 - encounter.Evacuation.Elapsed));
            AssertWindCountdown((int)System.Math.Ceiling(encounter.WindSecondsUntilChange.Value));
            double next = (interval + 1) * 180;
            encounter.Evacuation.Advance(next - encounter.Evacuation.Elapsed - .25);
            Assert.That(encounter.Wind.Value.Matches(windy), Is.True);
            Assert.That(encounter.WindSecondsUntilChange, Is.EqualTo(.25));
            encounter.Evacuation.Advance(next - encounter.Evacuation.Elapsed);
            Assert.That(encounter.Wind.Value.Matches(sequence.At(next)), Is.True);
            Assert.That(encounter.Wind.Value.direction, Is.Not.EqualTo(windy.direction));
            yield return null;
            AssertWindCountdown(180);

            var normalInterval = Enumerable.Range(interval + 1, 18 - interval)
                .First(index => sequence.At(index * 180).Tier == WindTier.Normal);
            encounter.Evacuation.Advance(normalInterval * 180 - encounter.Evacuation.Elapsed);
            yield return null;
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            nav = member.Navigation;
            Assert.That(nav.Agent.Warp(anchor), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            Assert.That(command.MoveSelected(anchor + Vector3.forward * 30).Status, Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(nav.Agent.speed, Is.EqualTo(actor.WalkSpeed).Within(.001));
            Assert.That(GameObject.Find("Wind Status").GetComponent<Text>().text, Does.Contain(UiText.Get("WindNormal")));
            AssertWindCountdown(180);
            Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.Clear));

            encounter.Evacuation.Advance(3240 - encounter.Evacuation.Elapsed);
            yield return null;
            Assert.That(encounter.WindSecondsUntilChange, Is.Null);
            AssertWindCountdown(null);

            void AssertWindCountdown(int? seconds)
            {
                var wind = encounter.Wind.Value;
                string timing = seconds.HasValue ? UiText.Get("WindNextChange", UiText.MinutesSeconds(seconds.Value)) :
                    UiText.Get("WindNoChangeBeforeClose");
                string walking = wind.HeadwindWalkPenalty > 0
                    ? UiText.Get("WindWalkPenalty", UiText.Get("Wind" + wind.direction), wind.HeadwindWalkPenalty)
                    : UiText.Get("WindWalkUnchanged");
                var label = GameObject.Find("Wind Update Timing").GetComponent<Text>();
                Assert.That(label.text, Is.EqualTo(timing + " · " + walking));
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width + .5f));
            }
        }

        [UnityTest]
        public IEnumerator SupportInstallationCountdownAndResultsFollowTheCommittedWork()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers.Single();
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
            Assert.That(member.Inventory.TryStore(item), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);

            StartPlacement();
            double firstCursor = Time.timeAsDouble;
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("InstallationPlacementRemaining", 3d)));
            yield return null;
            Click("Cancel installation action");
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("InstallationWorkInterrupted")));
            encounter.AdvanceInstallations(firstCursor + 3.1, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(member.Inventory.At(0), Is.SameAs(item));
            Assert.That(member.Inventory.Quantity(0), Is.EqualTo(1));

            StartPlacement();
            yield return SaveGeneratorAndReturn(profile, "Support installation in progress");
            (command, _) = ContinueGeneratorSave(profile, "Support installation in progress");
            yield return null;
            encounter = command.ActiveEncounter;
            member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            var resumed = encounter.SupportInstallationProgress(actor, Time.timeAsDouble).Value;
            Assert.That(resumed.Recovering, Is.False);
            Assert.That(resumed.Remaining, Is.GreaterThan(0).And.LessThanOrEqualTo(3));
            string initialStatus = HudStatus();
            AssertCountdown("InstallationPlacementRemaining", resumed.Remaining, 3);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(HudStatus(), Is.Not.EqualTo(initialStatus));
            encounter.AdvanceInstallations(Time.timeAsDouble + 3.1, .01f);
            var locker = encounter.Installations.Single();
            Assert.That(locker.Item.InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(member.Inventory.At(0), Is.Null);
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("InstallationWorkPlaced")));

            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            Click("Recover installation");
            var supply = new ItemInstance(EquipmentContent.Find("energy"));
            Assert.That(member.Inventory.TryStore(supply), Is.True);
            // Invalidate the original recovery while the timer is running.
            Assert.That(encounter.TransferInstallationStorage(actor, locker, deposit: true, slot: 0), Is.True);
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.1, .01f);
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("InstallationWorkInterrupted")));
            Assert.That(locker.Active, Is.True);
            Assert.That(locker.Storage.At(0), Is.SameAs(supply));
            Assert.That(member.Inventory.At(0), Is.Null);

            Assert.That(encounter.TransferInstallationStorage(actor, locker, deposit: false, slot: 0), Is.True);
            yield return null;
            Click("Recover installation");
            yield return null;
            var recovery = encounter.SupportInstallationProgress(actor, Time.timeAsDouble).Value;
            Assert.That(recovery.Recovering, Is.True);
            AssertCountdown("InstallationRecoveryRemaining", recovery.Remaining, 2);

            yield return SaveGeneratorAndReturn(profile, "Support recovery in progress");
            (command, _) = ContinueGeneratorSave(profile, "Support recovery in progress");
            yield return null;
            encounter = command.ActiveEncounter;
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            recovery = encounter.SupportInstallationProgress(actor, Time.timeAsDouble).Value;
            Assert.That(recovery.Recovering, Is.True);
            AssertCountdown("InstallationRecoveryRemaining", recovery.Remaining, 2);
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.1, .01f);
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.2, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(supply.InstanceId));
            Assert.That(member.Inventory.At(1).InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(member.Inventory.Quantity(1), Is.EqualTo(1));
            Assert.That(HudStatus(), Is.EqualTo(UiText.Get("InstallationWorkRecovered")));

            var selection = command.GetComponent<UnitSelection>();
            selection.Clear();
            selection.SelectSingle(member, false);
            Assert.That(HudStatus(), Is.Not.EqualTo(UiText.Get("InstallationWorkRecovered")));

            static void AssertCountdown(string key, double remaining, double duration)
            {
                // The test coroutine can read the HUD before this frame's LateUpdate.
                int current = (int)System.Math.Ceiling(remaining * 10);
                int previous = (int)System.Math.Ceiling(System.Math.Min(duration, remaining + Time.deltaTime) * 10);
                var candidates = Enumerable.Range(current, previous - current + 1)
                    .Select(tick => UiText.Get(key, tick / 10d));
                Assert.That(candidates.ToArray(), Does.Contain(HudStatus()));
            }

            void StartPlacement()
            {
                Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
                command.GetComponent<RtsInputController>().ConfirmInventoryPoint(pad);
            }
        }

        [UnityTest]
        public IEnumerator BlizzardCampfireResumeKeepsWalkingAndRecoveryInSync()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var pad = Map01Probe.CampfirePad;
            var first = Map01Probe.PlaceCampfireFixture(command, pad);
            var second = Map01Probe.PlaceCampfireFixture(command, pad + Vector3.forward * 6);
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Not.Null);
            var fireIds = new[] { first.EntityId, second.EntityId };
            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
            double baselineHealth = actor.RecoveryRate(GrowthAttribute.Health);
            double baselineEnergy = actor.RecoveryRate(GrowthAttribute.Energy);
            float clearWalkSpeed = actor.WalkSpeed;
            Assert.That(actor.TrySpendEnergy(10), Is.True);
            actor.ApplyWeatherExposure(30, 0);
            var storm = encounter.Weather.Snapshot;
            storm.options.fixedKind = WeatherKind.Snow;
            storm.options.fixedLevel = 0;
            storm.elapsed = 297;
            encounter.Evacuation.Advance(storm.elapsed - encounter.Evacuation.Elapsed);
            Assert.That(encounter.RestoreWeather(storm), Is.True);
            Assert.That(member.Navigation.Agent.speed, Is.EqualTo(actor.WalkSpeed).Within(.001));
            Assert.That(actor.WalkSpeed, Is.LessThan(clearWalkSpeed));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health),
                Is.EqualTo(baselineHealth + EquipmentContent.CampfireRecovery).Within(.001));

            const string save = "Campfires during blizzard";
            yield return SaveGeneratorAndReturn(profile, save);
            (command, _) = ContinueGeneratorSave(profile, save);
            encounter = command.ActiveEncounter;
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.Snow));
            Assert.That(encounter.Installations.Select(value => value.EntityId), Is.EquivalentTo(fireIds));
            Assert.That(member.Navigation.Agent.speed, Is.EqualTo(actor.WalkSpeed).Within(.001),
                "The resumed NavMeshAgent must already use the restored weather speed.");
            Assert.That(actor.WalkSpeed, Is.LessThan(clearWalkSpeed));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health),
                Is.EqualTo(baselineHealth + EquipmentContent.CampfireRecovery).Within(.001));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baselineEnergy));

            first = encounter.Installations.Single(value => value.EntityId == fireIds[0]);
            second = encounter.Installations.Single(value => value.EntityId == fireIds[1]);
            Assert.That(first.ExpiresAt - Time.timeAsDouble, Is.InRange(175d, 180d));
            double expiry = first.ExpiresAt;
            yield return null;
            yield return null;
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            command.GetComponent<RtsInputController>().SelectInstallation(first);
            yield return null;
            var cap = GameObject.Find("Installation status");
            Assert.That(cap, Is.Not.Null, "Select the restored campfire after the Continue menu closes.");
            Assert.That(cap.GetComponent<Text>().text, Does.Contain(UiText.Get("CampfireWarming")));

            double deadline = Time.realtimeSinceStartupAsDouble + 6;
            while (encounter.Weather.ActiveKind == WeatherKind.Snow && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(encounter.Weather.ActiveKind, Is.EqualTo(WeatherKind.None));
            Assert.That(first.Active && second.Active, Is.True);
            Assert.That(first.ExpiresAt, Is.EqualTo(expiry));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(baselineHealth).Within(.001));
            Assert.That(actor.RecoveryRate(GrowthAttribute.Energy), Is.EqualTo(baselineEnergy));
            Assert.That(member.Navigation.Agent.speed, Is.EqualTo(clearWalkSpeed).Within(.001));
            yield return null;
            Assert.That(GameObject.Find("Installation status").GetComponent<Text>().text, Does.Contain(UiText.Get("CampfireWaiting")));
        }

        [UnityTest]
        public IEnumerator RecoverySitesAndCampfireUseMapHudAndContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            var pad = Map01Probe.CampfirePad;
            float maximumStamina = member.Navigation.StaminaCapacity;
            member.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = maximumStamina - 65 }, Time.timeAsDouble);
            member.Navigation.RecoverStamina(1);
            float baseStaminaRecovery = member.Navigation.CheckpointStamina - (maximumStamina - 65);
            actor.ReceiveDirectHealthDamage(30);
            double beforeHealth = actor.CurrentHealth;
            double baseHealthRecovery = actor.RecoveryRate(GrowthAttribute.Health);

            var rest = Place("rest-site", pad, cancelOnce: true);
            var secondRest = Place("rest-site", pad + Vector3.forward * 6);
            var clinic = Place("field-infirmary", pad + Vector3.forward * 12);
            var secondClinic = Place("field-infirmary", NearbyPad());
            var fire = Place("campfire", NearbyPad());
            var lamp = Place("placed-light", NearbyPad());
            var lampId = lamp.EntityId;
            Assert.That(InstalledSupportProp(encounter, rest).State, Is.EqualTo(SupportPropVisualState.Enabled));
            Assert.That(InstalledSupportProp(encounter, clinic).State, Is.EqualTo(SupportPropVisualState.Enabled));
            Assert.That(InstalledSupportProp(encounter, fire).State, Is.EqualTo(SupportPropVisualState.Disabled));
            Assert.That(InstalledSupportProp(encounter, lamp).State, Is.EqualTo(SupportPropVisualState.Disabled));
            lamp.ToggleLight();
            Assert.That(InstalledSupportProp(encounter, lamp).State, Is.EqualTo(SupportPropVisualState.Enabled));
            Assert.That(rest.MaximumHealth, Is.EqualTo(200));
            Assert.That(clinic.MaximumHealth, Is.EqualTo(300));
            Assert.That(fire.MaximumHealth, Is.EqualTo(150));
            Assert.That(actor.CurrentHealth, Is.EqualTo(beforeHealth));
            Assert.That(member.Navigation.CheckpointStamina, Is.EqualTo(maximumStamina - 65 + baseStaminaRecovery));
            double now = Time.timeAsDouble;
            Assert.That(encounter.InstallationRecoveryAt(InstallationKind.RestSite, pad + Vector3.right * 10, now), Is.EqualTo(3));
            Assert.That(encounter.InstallationRecoveryAt(InstallationKind.RestSite, pad + Vector3.right * 10.1f, now), Is.Zero);
            Vector3 separation = clinic.transform.position - secondClinic.transform.position;
            Vector3 outward = separation.x != 0 ? Vector3.right * Mathf.Sign(separation.x) :
                Vector3.forward * Mathf.Sign(separation.z);
            Assert.That(encounter.InstallationRecoveryAt(InstallationKind.FieldInfirmary, clinic.transform.position + outward * 20, now), Is.EqualTo(2));
            Assert.That(encounter.InstallationRecoveryAt(InstallationKind.FieldInfirmary, clinic.transform.position + outward * 20.1f, now), Is.Zero);

            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, secondRest.transform.position, Vector3.back), Is.True);
            member.Navigation.RecoverStamina(1);
            Assert.That(member.Navigation.CheckpointStamina,
                Is.EqualTo(maximumStamina - 65 + 2 * baseStaminaRecovery + 3).Within(.001));
            member.Navigation.RecoverStamina(100);
            Assert.That(member.Navigation.CheckpointStamina, Is.EqualTo(maximumStamina));
            actor.Recover(1);
            Assert.That(actor.CurrentHealth, Is.EqualTo(beforeHealth + baseHealthRecovery + 2).Within(.001));
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Snow), Is.True);
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(baseHealthRecovery + 3.5).Within(.001));
            Assert.That(Map01Probe.SetEnvironmentFixture(encounter, false, WeatherKind.Clear), Is.True);
            Assert.That(fire.Active, Is.True);
            Assert.That(actor.RecoveryRate(GrowthAttribute.Health), Is.EqualTo(baseHealthRecovery + 2).Within(.001));

            var legacyFire = fire.CaptureInstallation(now, 1);
            legacyFire.health = legacyFire.maximum = legacyFire.baseMaximum = 0;
            Assert.That(legacyFire.Valid, Is.True);
            fire.RestoreInstallation(legacyFire);
            Assert.That(fire.Health, Is.EqualTo(150));
            var fireState = fire.CaptureInstallation(now, 1);
            fireState.health = 148;
            fire.RestoreInstallation(fireState);
            fire.Advance(1);
            Assert.That(fire.Health, Is.EqualTo(149));
            fire.Advance(1);
            Assert.That(fire.Health, Is.EqualTo(150));
            Assert.That(encounter.BeginRecovery(actor, fire, now), Is.False);
            var ids = encounter.Installations.Select(item => item.EntityId).ToArray();
            var input = command.GetComponent<RtsInputController>();
            input.SelectInstallation(rest);
            yield return null;
            Assert.That(GameObject.Find("Installation status").GetComponent<Text>().text,
                Does.Contain(UiText.Get("RestSiteGuide", 10, 3)));

            yield return SaveGeneratorAndReturn(profile, "Environmental recovery");
            (command, _) = ContinueGeneratorSave(profile, "Environmental recovery");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter.Installations.Select(item => item.EntityId), Is.EquivalentTo(ids));
            member = command.SquadMembers.Single();
            actor = member.GetComponent<Combatant>();
            rest = encounter.Installations.Single(item => item.EntityId == rest.EntityId);
            clinic = encounter.Installations.Single(item => item.EntityId == clinic.EntityId);
            fire = encounter.Installations.Single(item => item.Kind == InstallationKind.Campfire);
            lamp = encounter.Installations.Single(item => item.EntityId == lampId);
            Assert.That(InstalledSupportProp(encounter, lamp).State, Is.EqualTo(SupportPropVisualState.Enabled));
            Assert.That(InstalledSupportProp(encounter, fire).State, Is.EqualTo(SupportPropVisualState.Disabled));
            Assert.That(fire.Health, Is.EqualTo(150));
            Assert.That(fire.ExpiresAt - Time.timeAsDouble, Is.InRange(175d, 180d));

            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, rest.transform.position, Vector3.back), Is.True);
            var restState = rest.CaptureInstallation(Time.timeAsDouble, 1);
            restState.health = 179.5;
            rest.RestoreInstallation(restState);
            Assert.That(encounter.BeginRecovery(actor, rest, Time.timeAsDouble), Is.False);
            rest.Advance(.5f);
            Assert.That(rest.Health, Is.EqualTo(180));
            Assert.That(encounter.BeginRecovery(actor, rest, Time.timeAsDouble), Is.True);
            encounter.AdvanceInstallations(Time.timeAsDouble + 2.1, .01f);
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(rest.Item.InstanceId));
            Assert.That(member.Inventory.At(0).InstallationHealth, Is.EqualTo(180));
            Assert.That(clinic.Active, Is.True);
            fire.SetExpiry(Time.timeAsDouble);
            Assert.That(InstalledSupportProp(encounter, fire).State, Is.EqualTo(SupportPropVisualState.Expired));
            encounter.AdvanceInstallations(fire.ExpiresAt, .01f);
            Assert.That(WorldSupportProps(encounter).Any(prop => prop.WorldEntityId == fire.EntityId), Is.False);
            Assert.That(fire.Active, Is.False);
            Assert.That(clinic.Active, Is.True);

            Vector3 NearbyPad()
            {
                foreach (var offset in new[] { new Vector3(6, 0, 6), new Vector3(-6, 0, 6), new Vector3(6, 0, 12),
                    new Vector3(-6, 0, 12), Vector3.right * 6, Vector3.left * 6, Vector3.back * 6 })
                {
                    var candidate = pad + offset;
                    if (Map01Probe.InstallationResumeFixture.WarpForPlacement(member, candidate, Vector3.back) &&
                        encounter.CanPlaceInstallation(actor, candidate)) return candidate;
                }
                Assert.Fail("No clear recovery installation pad near the Map01 fixture.");
                return default;
            }

            InstalledStructure Place(string id, Vector3 position, bool cancelOnce = false)
            {
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, position, Vector3.back), Is.True, id);
                var item = new ItemInstance(InventoryCatalog.FindPickup(id));
                Assert.That(member.Inventory.TryStore(item), Is.True, id);
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem), id);
                Assert.That(command.PlaceInventoryFlare(member, 0, item, position), Is.EqualTo(SupplyActionResult.Installing), id);
                double started = Time.timeAsDouble;
                encounter.AdvanceInstallations(started + item.Definition.Duration - .1, .01f);
                Assert.That(member.Inventory.At(0), Is.SameAs(item), id);
                if (cancelOnce)
                {
                    Assert.That(command.CancelSelectedTreatment(), Is.True);
                    Assert.That(member.Inventory.At(0), Is.SameAs(item));
                    Assert.That(command.PlaceInventoryFlare(member, 0, item, position), Is.EqualTo(SupplyActionResult.Installing));
                }
                encounter.AdvanceInstallations(started + item.Definition.Duration + .1, .01f);
                Assert.That(member.Inventory.At(0), Is.Null, id);
                return encounter.Installations.Single(value => value.Item == item);
            }
        }

        [UnityTest]
        public IEnumerator ApprovedArmorUsesMapHudAndRestoresEquippedIdentity()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            string ownerId = unit.UnitId;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, Map01Probe.CampfirePad, Vector3.back), Is.True);
            Click("Select member 1");
            yield return null;
            var originalPrimary = unit.Inventory.At(UnitInventory.PrimarySlot);
            var basic = unit.Inventory.At(UnitInventory.ArmorSlot).Definition;
            Assert.That(basic.Id, Is.EqualTo("armor.basic"));
            Assert.That(basic.Armor, Is.EqualTo((40, 0f, 40f, 0f, 0f)));
            var health = actor.Maximum;
            var speed = actor.WalkSpeed;
            var sight = actor.SightRange(200);

            var heavy = EquipFromGround(InventoryCatalog.HeavyArmor);
            Assert.That(actor.MaximumShield, Is.EqualTo(50));
            Assert.That(actor.Maximum, Is.EqualTo(health));
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed - 1f).Within(.001));
            Assert.That(actor.SightRange(200), Is.EqualTo(sight));
            Click("Drop Armor Button");
            Assert.That(unit.Inventory.At(UnitInventory.ArmorSlot), Is.Null);
            Assert.That(actor.MaximumShield, Is.Zero);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed).Within(.001));

            var special = EquipFromGround(InventoryCatalog.Special);
            yield return null;
            Click("Inventory F8");
            Assert.That(actor.MaximumShield, Is.EqualTo(100));
            Assert.That(actor.TemporaryShield, Is.EqualTo(300));
            Assert.That(special.ShieldReadyAt - Time.timeAsDouble, Is.EqualTo(60).Within(.1));
            Assert.That(special.ShieldExpiresAt - Time.timeAsDouble, Is.EqualTo(3).Within(.1));

            Click("Drop Armor Button");
            var equipped = EquipFromGround(InventoryCatalog.SpecialSuit);
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed + 1.5f).Within(.001));
            yield return SaveGeneratorAndReturn(profile, "Approved armor");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Approved armor");
            Assert.That(saved.entities.scheduledLoot, Is.Null);
            yield return null;
            Assert.That(command.ActiveEncounter, Is.Not.Null);
            unit = command.SquadMembers.Single(member => member.UnitId == ownerId);
            actor = unit.GetComponent<Combatant>();
            Assert.That(unit.Inventory.At(UnitInventory.ArmorSlot).InstanceId, Is.EqualTo(equipped.InstanceId));
            var restoredPrimary = unit.Inventory.At(UnitInventory.PrimarySlot);
            Assert.That(restoredPrimary.Definition.Id, Is.EqualTo(originalPrimary.Definition.Id));
            Assert.That(restoredPrimary.InstanceId, Is.EqualTo(originalPrimary.InstanceId));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            yield return null;
            var primarySlot = GameObject.Find("Inventory F7");
            Assert.That(primarySlot, Is.Not.Null);
            Assert.That(primarySlot.GetComponentInChildren<Text>().text,
                Does.Contain(UiText.Get(restoredPrimary.Definition.LabelKey)));
            Assert.That(unit.Inventory.At(UnitInventory.ArmorSlot).Definition.Id, Is.EqualTo("armor.special-suit"));
            Assert.That(actor.MaximumShield, Is.EqualTo(100));
            Assert.That(actor.Maximum, Is.EqualTo(health));
            Assert.That(actor.WalkSpeed, Is.EqualTo(speed + 1.5f).Within(.001));
            Assert.That(actor.SightRange(200), Is.EqualTo(sight));
            var dropped = command.ActiveEncounter.SupplyCrates.Where(crate => !crate.IsEmpty && crate.Source == SupplySource.Dropped).ToArray();
            Assert.That(dropped.Count(crate => crate.Equipment.Id == heavy.Definition.Id), Is.EqualTo(1));
            Assert.That(dropped.Count(crate => crate.Equipment.Id == special.Definition.Id), Is.EqualTo(1));

            ItemInstance EquipFromGround(ItemDefinition definition)
            {
                var item = new ItemInstance(definition);
                ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, new SupplyCrate(unit.transform.position, item, 2));
                Assert.That(command.TakeNearbySupply(), Is.EqualTo(SupplyActionResult.Collected));
                Assert.That(unit.Inventory.At(UnitInventory.ArmorSlot), Is.SameAs(item));
                return item;
            }
        }

        [UnityTest]
        public IEnumerator InventoryLightsUseMapHudAndContinueWithSharedAreasAndRemainingCharges()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var unit = command.SquadMembers[0];
            var actor = unit.GetComponent<Combatant>();
            string unitId = unit.UnitId;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, Map01Probe.CampfirePad, Vector3.back), Is.True);
            var marker = new ItemInstance(EquipmentContent.Find("flare"));
            var tool = new ItemInstance(EquipmentContent.Find("flare-tool"));
            Assert.That(unit.Inventory.TryStore(marker), Is.True);
            Assert.That(unit.Inventory.TryStore(tool), Is.True);
            Click("Select member 1");
            yield return null;

            var input = Object.FindFirstObjectByType<RtsInputController>();
            SupplyActionResult? result = null;
            input.InventorySlotUsed += value => result = value;
            var markerPoint = unit.transform.position + Vector3.right;
            Click("Inventory F1");
            Assert.That(input.HandleEscape(), Is.True);
            input.ConfirmInventoryPoint(markerPoint);
            Assert.That(unit.Inventory.At(0), Is.SameAs(marker));
            Assert.That(encounter.FlareVision.Areas, Is.Empty);

            double mp = actor.Energy;
            Click("Inventory F1");
            input.ConfirmInventoryPoint(markerPoint);
            Assert.That(result, Is.EqualTo(SupplyActionResult.ItemApplied));
            Assert.That(unit.Inventory.At(0), Is.Null);
            var markerArea = encounter.FlareVision.Areas.Single();
            Assert.That(markerArea.Center, Is.EqualTo(markerPoint));
            Assert.That(markerArea.Radius, Is.EqualTo(300));
            Assert.That(markerArea.ExpiresAt - Time.timeAsDouble, Is.EqualTo(120).Within(.1));

            var toolPoint = unit.transform.position + Vector3.right * 300;
            Click("Inventory F2");
            Assert.That(tool.Charges, Is.EqualTo(3));
            Assert.That(encounter.FlareVision.Areas, Has.Count.EqualTo(1));
            Assert.That(input.HandleEscape(), Is.True);
            input.ConfirmInventoryPoint(toolPoint);
            Assert.That(tool.Charges, Is.EqualTo(3));

            foreach (var invalidPoint in new Vector3?[] { null, toolPoint + Vector3.right, new(float.NaN, 0, 0) })
            {
                Click("Inventory F2");
                input.ConfirmInventoryPoint(invalidPoint);
                Assert.That(result, Is.EqualTo(SupplyActionResult.ItemUnavailable));
                Assert.That(tool.Charges, Is.EqualTo(3));
                Assert.That(encounter.FlareVision.Areas, Has.Count.EqualTo(1));
            }

            Click("Inventory F2");
            input.ConfirmInventoryPoint(toolPoint);
            Assert.That(result, Is.EqualTo(SupplyActionResult.ItemApplied));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(tool.Charges, Is.EqualTo(2));
            Assert.That(unit.Inventory.IsUsing, Is.False);
            var toolArea = encounter.FlareVision.Areas.Last();
            Assert.That(toolArea.Center, Is.EqualTo(toolPoint));
            Assert.That(toolArea.Radius, Is.EqualTo(200));
            Assert.That(toolArea.ExpiresAt - Time.timeAsDouble, Is.EqualTo(60).Within(.1));
            Assert.That(markerArea.Planar && toolArea.Planar, Is.True);
            Click("Select member 2");
            Assert.That(encounter.CanSquadSee(toolPoint + Vector3.right * 199 + Vector3.up * 100), Is.True);

                        yield return SaveGeneratorAndReturn(profile, "Shared inventory lights");
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, "Shared inventory lights");
            yield return null;
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single(member => member.UnitId == unitId);
            Assert.That(unit.Inventory.At(0), Is.Null);
            var restoredTool = unit.Inventory.At(1);
            Assert.That(restoredTool.InstanceId, Is.EqualTo(tool.InstanceId));
            Assert.That(restoredTool.Charges, Is.EqualTo(2));
            var restoredAreas = encounter.FlareVision.Areas;
            Assert.That(restoredAreas.Select(area => area.Id), Is.EqualTo(new[] { markerArea.Id, toolArea.Id }));
            Assert.That(restoredAreas.Select(area => area.Center), Is.EqualTo(new[] { markerArea.Center, toolArea.Center }));
            for (int i = 0; i < restoredAreas.Count; i++)
                Assert.That(restoredAreas[i].ExpiresAt - Time.timeAsDouble, Is.EqualTo(saved.entities.flares[i].remaining).Within(.5));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Inventory F2").GetComponentInChildren<Text>().text, Does.Contain("2/3"));
            input = Object.FindFirstObjectByType<RtsInputController>();
            var restoredPoint = unit.transform.position + Vector3.right * 10;
            Click("Inventory F2");
            input.ConfirmInventoryPoint(restoredPoint);
            Assert.That(restoredTool.Charges, Is.EqualTo(1));
            Click("Inventory F2");
            input.ConfirmInventoryPoint(restoredPoint);
            Assert.That(unit.Inventory.At(1), Is.Null);
            Assert.That(encounter.FlareVision.Areas, Has.Count.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator ItemEnhancementDetailsTrackIndependentTimersAndActualStatsThroughContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            var first = command.SquadMembers[0];
            var second = command.SquadMembers[1];
            string firstId = first.UnitId, secondId = second.UnitId;
            var actor = first.GetComponent<Combatant>();
            var other = second.GetComponent<Combatant>();
            var selection = command.GetComponent<UnitSelection>();
            var health = InventoryCatalog.FindPickup("health-up");
            var mobility = InventoryCatalog.FindPickup("mobility-up");
            int maximum = actor.Maximum;
            float walk = actor.WalkSpeed;
            int otherMaximum = other.Maximum;
            float otherWalk = other.WalkSpeed;
            float movementBonus = mobility.Magnitude * Map01Layout.MetersPerSecondPerStat;

            Assert.That(first.Inventory.TryStore(new ItemInstance(health)), Is.True);
            Assert.That(first.Inventory.TryStore(new ItemInstance(health)), Is.True);
            Assert.That(first.Inventory.TryStore(new ItemInstance(mobility)), Is.True);
            Assert.That(first.Inventory.TryStore(new ItemInstance(mobility)), Is.True);
            Assert.That(second.Inventory.TryStore(new ItemInstance(mobility)), Is.True);
            selection.SelectSingle(first, false);
            yield return null;
            Click("Unit Details Button");
            Assert.That(GameObject.Find("Active item enhancements"), Is.Null);
            yield return WaitForRecovery(() => GameObject.Find("Inventory F1") != null);

            Click("Inventory F1");
            Assert.That(first.Inventory.IsUsing, Is.True);
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Assert.That(first.Inventory.Count(health.Id), Is.EqualTo(2));
            Assert.That(actor.Maximum, Is.EqualTo(maximum));
            Assert.That(actor.ReadItemEffect(ItemEffect.HealthUp, Time.timeAsDouble).Remaining, Is.Zero);

            actor.ReceiveDirectHealthDamage(40);
            double currentHp = actor.CurrentHealth;
            Click("Inventory F1");
            Assert.That(first.Inventory.IsUsing, Is.True);
            first.Inventory.AdvanceUse(actor, Time.timeAsDouble + health.UseTime + .01);
            Assert.That(actor.CurrentHealth, Is.EqualTo(currentHp));
            Assert.That(actor.Maximum, Is.EqualTo(maximum + health.Magnitude));
            Assert.That(first.Inventory.Count(health.Id), Is.EqualTo(1));
            Click("Inventory F2");
            Assert.That(first.Inventory.IsUsing, Is.True);
            yield return WaitForRecovery(() => !first.Inventory.IsUsing);
            Assert.That(first.Inventory.Count(mobility.Id), Is.EqualTo(1));
            Assert.That(actor.WalkSpeed, Is.EqualTo(walk + movementBonus).Within(.001));
            Assert.That(other.Maximum, Is.EqualTo(otherMaximum));
            Assert.That(other.WalkSpeed, Is.EqualTo(otherWalk));
            yield return WaitForRecovery(() => DetailContains(UiText.Get(health.LabelKey)) && DetailContains(UiText.Get(mobility.LabelKey)));
            Assert.That(DetailContains(actor.Maximum.ToString()), Is.True);
            Assert.That(DetailContains(UiText.Get("GrowthMobilityValue", actor.WalkSpeed)), Is.True);
            string initialCaption = GameObject.Find("Active item enhancements").GetComponent<Text>().text;
            yield return WaitForRecovery(() => GameObject.Find("Active item enhancements").GetComponent<Text>().text != initialCaption &&
                actor.ReadItemEffect(ItemEffect.Mobility, Time.timeAsDouble).Remaining < mobility.Duration - 1);

            double hpBeforeReuse = actor.ReadItemEffect(ItemEffect.HealthUp, Time.timeAsDouble).Remaining;
            double mobilityBeforeReuse = actor.ReadItemEffect(ItemEffect.Mobility, Time.timeAsDouble).Remaining;
            Click("Inventory F1");
            yield return WaitForRecovery(() => !first.Inventory.IsUsing);
            Click("Inventory F2");
            yield return WaitForRecovery(() => !first.Inventory.IsUsing);
            Assert.That(first.Inventory.Count(health.Id), Is.Zero);
            Assert.That(first.Inventory.Count(mobility.Id), Is.Zero);
            Assert.That(actor.ReadItemEffect(ItemEffect.HealthUp, Time.timeAsDouble).Remaining, Is.GreaterThan(hpBeforeReuse));
            Assert.That(actor.ReadItemEffect(ItemEffect.Mobility, Time.timeAsDouble).Remaining, Is.GreaterThan(mobilityBeforeReuse));
            Assert.That(actor.Maximum, Is.EqualTo(maximum + health.Magnitude));
            Assert.That(actor.WalkSpeed, Is.EqualTo(walk + movementBonus).Within(.001));

            selection.SelectSingle(second, false);
            yield return WaitForRecovery(() => GameObject.Find("Active item enhancements") == null);
            Click("Inventory F1");
            yield return WaitForRecovery(() => !second.Inventory.IsUsing);
            yield return WaitForRecovery(() => DetailContains(UiText.Get(mobility.LabelKey)));
            Assert.That(DetailContains(UiText.Get(health.LabelKey)), Is.False);
            Assert.That(other.ReadItemEffect(ItemEffect.HealthUp, Time.timeAsDouble).Remaining, Is.Zero);

            const string slot = "Independent enhancements";
            yield return SaveGeneratorAndReturn(profile, slot);
            var (restored, saved) = ContinueGeneratorSave(profile, slot);
            command = restored;
            SkipRoamingFixture(command.ActiveEncounter);
            var firstEffects = saved.squad.members.Single(unit => unit.unitId == firstId).effects;
            Assert.That(firstEffects.Count(effect => effect.id == "item:HealthUp"), Is.EqualTo(1));
            Assert.That(firstEffects.Count(effect => effect.id == "item:Mobility"), Is.EqualTo(1));
            first = command.SquadMembers.Single(unit => unit.UnitId == firstId);
            second = command.SquadMembers.Single(unit => unit.UnitId == secondId);
            actor = first.GetComponent<Combatant>();
            other = second.GetComponent<Combatant>();
            Assert.That(actor.Maximum, Is.EqualTo(maximum + health.Magnitude));
            Assert.That(actor.WalkSpeed, Is.EqualTo(walk + movementBonus).Within(.001));
            Assert.That(other.Maximum, Is.EqualTo(otherMaximum));
            Assert.That(other.WalkSpeed, Is.EqualTo(otherWalk + movementBonus).Within(.001));
            double now = Time.timeAsDouble;
            double expires = actor.ReadItemEffect(ItemEffect.HealthUp, now).Remaining;
            Assert.That(expires, Is.EqualTo(firstEffects.Single(effect => effect.id == "item:HealthUp").remaining).Within(.1));
            selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(first, false);
            yield return null;
            Click("Unit Details Button");
            Assert.That(DetailContains(UiText.Get(health.LabelKey)) && DetailContains(UiText.Get(mobility.LabelKey)), Is.True);

            actor.AdvanceItemEffects(now + expires + .001);
            Assert.That(actor.Maximum, Is.EqualTo(maximum));
            Assert.That(actor.WalkSpeed, Is.EqualTo(walk + movementBonus).Within(.001));
            yield return WaitForRecovery(() => !DetailContains(UiText.Get(health.LabelKey)));
            Assert.That(DetailContains(UiText.Get(mobility.LabelKey)), Is.True);
            actor.AdvanceItemEffects(now + mobility.Duration + 1);
            Assert.That(actor.WalkSpeed, Is.EqualTo(walk).Within(.001));
            Assert.That(other.WalkSpeed, Is.EqualTo(otherWalk + movementBonus).Within(.001));
            yield return WaitForRecovery(() => GameObject.Find("Active item enhancements") == null);

            static bool DetailContains(string value) => GameObject.Find("Active item enhancements")?.GetComponent<Text>()
                .text.Contains(value, StringComparison.Ordinal) == true;
        }

        [UnityTest]
        public IEnumerator FormationRecoveryPresetDeploysDistinctSameNameMembersAndKeepsLiveEditsSeparate()
        {
            string presetKey = "taskforce.qa-tests." + System.Guid.NewGuid().ToString("N");
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var formation = command.GetComponent<FormationPanel>();
                formation.GrowthPresetKey = presetKey;
                var profile = new TraitProfile();
                Assert.That(Map01Probe.PrepareRosterProbe(command, profile, 2), Is.True);
                Click("Remove 1");
                Click("Add Rifleman (3 max)");
                Assert.That(GameObject.Find("Leader 1").GetComponent<Button>().interactable, Is.False);
                for (int i = 1; i <= 2; i++)
                    GameObject.Find("Member name " + i).GetComponent<InputField>().onEndEdit.Invoke("Same name");

                Click("Formation Recovery 1");
                Assert.That(GameObject.Find("Formation Toggle recovery Hp").GetComponent<Button>().interactable, Is.False);
                Click("Formation Threshold recovery Hp");
                Click("Formation Toggle recovery Hp");
                Click("Close Formation Recovery");
                Click("Formation Recovery 2");
                Click("Formation Threshold recovery Mp");
                Click("Formation Threshold recovery Mp");
                Click("Formation Toggle recovery Mp");
                Click("Formation Threshold recovery Stamina");
                Click("Formation Threshold recovery Stamina");
                Click("Formation Threshold recovery Stamina");
                Click("Formation Toggle recovery Stamina");
                Click("Close Formation Recovery");
                Click("Save Squad Preset");
                string preset = PlayerPrefs.GetString(presetKey);
                Assert.That(preset, Is.Not.Empty);

                Click("Formation Recovery 1");
                Click("Formation Toggle recovery Hp");
                Click("Close Formation Recovery");
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.ProbeProfile = profile;
                formation = command.GetComponent<FormationPanel>();
                formation.GrowthPresetKey = presetKey;
                formation.UseTraitProfile(profile);
                Click("Load Squad Preset");
                Click("Start combat");
                SkipRoamingFixture(command.ActiveEncounter);
                var first = command.SquadMembers.Single(member => member.DeploymentMember.Id == 2);
                var second = command.SquadMembers.Single(member => member.DeploymentMember.Id == 3);
                Assert.That(first.name, Is.EqualTo(second.name).And.EqualTo("Same name"));
                var firstOptions = new AutomaticRecoveryItems { enabled = RecoveryItem.Hp, hp = RecoveryThreshold.Quarter };
                var secondOptions = new AutomaticRecoveryItems
                {
                    enabled = RecoveryItem.Mp | RecoveryItem.Stamina, mp = RecoveryThreshold.Half,
                    stamina = RecoveryThreshold.ThreeQuarters
                };
                Assert.That(first.AutomaticRecoveryItems, Is.EqualTo(firstOptions));
                Assert.That(second.AutomaticRecoveryItems, Is.EqualTo(secondOptions));
                Assert.That(first.Inventory.IsUsing || second.Inventory.IsUsing, Is.False);
                command.GetComponent<UnitSelection>().SelectSingle(first, false);
                yield return null;
                Click("Unit Details Button");
                Click("Open recovery item options");
                Click("Threshold recovery Hp");
                firstOptions.hp = RecoveryThreshold.Half;
                Assert.That(first.AutomaticRecoveryItems, Is.EqualTo(firstOptions));
                Assert.That(second.AutomaticRecoveryItems, Is.EqualTo(secondOptions));
                Assert.That(PlayerPrefs.GetString(presetKey), Is.EqualTo(preset));

                const string slot = "Formation recovery";
                yield return SaveGeneratorAndReturn(profile, slot);
                (command, _) = ContinueGeneratorSave(profile, slot);
                SkipRoamingFixture(command.ActiveEncounter);
                Assert.That(command.SquadMembers.Single(member => member.DeploymentMember.Id == 2).AutomaticRecoveryItems,
                    Is.EqualTo(firstOptions));
                Assert.That(command.SquadMembers.Single(member => member.DeploymentMember.Id == 3).AutomaticRecoveryItems,
                    Is.EqualTo(secondOptions));
                Assert.That(PlayerPrefs.GetString(presetKey), Is.EqualTo(preset));
            }
            finally
            {
                PlayerPrefs.DeleteKey(presetKey);
            }
        }

        [UnityTest]
        public IEnumerator CopiesOnlyRecoveryOptionsToAnExplicitSameClassMemberAndRestoresIndependentSettings()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.PrepareRosterProbe(command, profile, 2), Is.True);
            Click("Add Medic (2 max)");
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            var source = command.SquadMembers[0];
            var target = command.SquadMembers[1];
            var differentRole = command.SquadMembers[2];
            Assert.That(source.DeploymentMember.RoleId, Is.EqualTo(target.DeploymentMember.RoleId));
            Assert.That(source.DeploymentMember.RoleId, Is.Not.EqualTo(differentRole.DeploymentMember.RoleId));
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(source, false);
            yield return null;

            Click("Unit Details Button");
            Click("Open recovery item options");
            Click("Threshold recovery Hp");
            Click("Toggle recovery Hp");
            Click("Threshold recovery Mp");
            Click("Threshold recovery Mp");
            Click("Toggle recovery Mp");
            Click("Threshold recovery Stamina");
            Click("Threshold recovery Stamina");
            Click("Threshold recovery Stamina");
            var expected = source.AutomaticRecoveryItems;
            Assert.That(expected.enabled, Is.EqualTo(RecoveryItem.Hp | RecoveryItem.Mp));
            Assert.That(expected.stamina, Is.EqualTo(RecoveryThreshold.ThreeQuarters));

            Assert.That(command.CopyAutomaticRecovery(source, differentRole), Is.False);
            Assert.That(command.CopyAutomaticRecovery(source, source), Is.False);
            Click("Open recovery copy");
            Assert.That(GameObject.Find("Recovery copy member 1"), Is.Null);
            Assert.That(GameObject.Find("Recovery copy member 3"), Is.Null);
            Assert.That(GameObject.Find("Confirm recovery copy").GetComponent<Button>().interactable, Is.False);
            Click("Recovery copy member 2");
            Click("Cancel recovery copy");
            Assert.That(target.AutomaticRecoveryItems, Is.EqualTo(default(AutomaticRecoveryItems)));

            Click("Open recovery copy");
            Click("Recovery copy member 2");
            selection.SelectSingle(differentRole, false);
            yield return null;
            Assert.That(GameObject.Find("Recovery copy targets"), Is.Null);
            Assert.That(command.CopyAutomaticRecovery(source, target), Is.False);
            Assert.That(target.AutomaticRecoveryItems, Is.EqualTo(default(AutomaticRecoveryItems)));
            selection.SelectSingle(source, false);
            yield return null;
            Click("Open recovery item options");
            Click("Open recovery copy");
            Click("Recovery copy member 2");

            var targetActor = target.GetComponent<Combatant>();
            var energy = new ItemInstance(InventoryCatalog.FindPickup("energy"));
            Assert.That(target.Inventory.TryStore(energy), Is.True);
            Assert.That(targetActor.TrySpendEnergy(targetActor.Energy * .9), Is.True);
            var depletedEnergy = targetActor.Energy;
            target.Inventory.UseItem(targetActor, energy.Definition.Id);
            Assert.That(target.Inventory.IsUsing, Is.True);
            int pendingSlot = target.Inventory.PendingUseSlot;
            Click("Confirm recovery copy");
            Assert.That(target.AutomaticRecoveryItems, Is.EqualTo(expected));
            Assert.That(target.Inventory.IsUsing, Is.True);
            Assert.That(target.Inventory.PendingUseSlot, Is.EqualTo(pendingSlot));
            Assert.That(target.Inventory.At(pendingSlot), Is.SameAs(energy));
            Assert.That(targetActor.Energy, Is.EqualTo(depletedEnergy));
            Assert.That(differentRole.AutomaticRecoveryItems, Is.EqualTo(default(AutomaticRecoveryItems)));
            yield return WaitForRecovery(() => target.Inventory.Count(energy.Definition.Id) == 0);
            Assert.That(targetActor.Energy, Is.GreaterThan(depletedEnergy));

            selection.SelectSingle(target, false);
            yield return null;
            Click("Open recovery item options");
            Click("Threshold recovery Hp");
            Click("Toggle recovery Mp");
            var independent = target.AutomaticRecoveryItems;
            Assert.That(independent.hp, Is.EqualTo(RecoveryThreshold.Half));
            Assert.That(independent.enabled, Is.EqualTo(RecoveryItem.Hp));
            Assert.That(source.AutomaticRecoveryItems, Is.EqualTo(expected));
            string sourceId = source.UnitId, targetId = target.UnitId, differentId = differentRole.UnitId;
            const string slot = "Recovery options copy";
            yield return SaveGeneratorAndReturn(profile, slot);
            (command, _) = ContinueGeneratorSave(profile, slot);
            SkipRoamingFixture(command.ActiveEncounter);
            Assert.That(command.SquadMembers.Single(member => member.UnitId == sourceId).AutomaticRecoveryItems,
                Is.EqualTo(expected));
            Assert.That(command.SquadMembers.Single(member => member.UnitId == targetId).AutomaticRecoveryItems,
                Is.EqualTo(independent));
            Assert.That(command.SquadMembers.Single(member => member.UnitId == differentId).AutomaticRecoveryItems,
                Is.EqualTo(default(AutomaticRecoveryItems)));
        }

        [UnityTest]
        public IEnumerator RecoveryItemsFollowPerMemberOptionsAndYieldToManualUseAndEscape()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 2), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            var first = command.SquadMembers[0];
            var second = command.SquadMembers[1];
            var actor = first.GetComponent<Combatant>();
            var ally = second.GetComponent<Combatant>();
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(first, false);
            var input = command.GetComponent<RtsInputController>();
            var treatment = command.ActiveEncounter.SupplyCrates.First(crate => crate.MarkerItem?.Definition.Kind == ItemKind.Treatment).MarkerItem.Definition;
            var energy = InventoryCatalog.FindPickup("energy");
            var stamina = InventoryCatalog.FindPickup("stamina");
            Assert.That(first.Inventory.TryStore(new ItemInstance(treatment)), Is.True);
            Assert.That(first.Inventory.TryStore(new ItemInstance(treatment)), Is.True);
            Assert.That(first.Inventory.TryStore(new ItemInstance(energy)), Is.True);
            Assert.That(first.Inventory.TryStore(new ItemInstance(stamina)), Is.True);
            Assert.That(first.Inventory.TryStore(new ItemInstance(stamina)), Is.True);
            Assert.That(second.Inventory.TryStore(new ItemInstance(treatment)), Is.True);
            actor.ReceiveDirectHealthDamage(actor.Maximum * .6);
            ally.ReceiveDirectHealthDamage(ally.Maximum * .6);
            Assert.That(actor.CurrentHealth / actor.Maximum, Is.InRange(.26, .49));
            Assert.That(actor.TrySpendEnergy(actor.Energy * .9), Is.True);
            yield return new WaitForSeconds(.3f);
            Assert.That(first.Inventory.IsUsing || second.Inventory.IsUsing, Is.False);

            Click("Unit Details Button");
            Click("Open recovery item options");
            Assert.That(GameObject.Find("Toggle recovery Hp").GetComponent<Button>().interactable, Is.False);
            Click("Threshold recovery Hp");
            Click("Toggle recovery Hp");
            Assert.That(first.AutomaticRecoveryItems.hp, Is.EqualTo(RecoveryThreshold.Quarter));
            yield return new WaitForSeconds(.3f);
            Assert.That(first.Inventory.IsUsing, Is.False, "above the selected 25% threshold");

            Click("Threshold recovery Hp");
            Click("Close recovery item options");
            yield return WaitForRecovery(() => first.Inventory.AutomaticRecoveryPending == RecoveryItem.Hp);
            Assert.That(first.Inventory.Count("treatment"), Is.EqualTo(2));
            Assert.That(input.HandleEscape(), Is.True);
            yield return new WaitForSeconds(.7f);
            Assert.That(first.Inventory.IsUsing, Is.False);
            Assert.That(first.Inventory.Count("treatment"), Is.EqualTo(2), "cancel does not consume or restart");

            Click("Open recovery item options");
            Click("Toggle recovery Hp");
            Click("Toggle recovery Hp");
            Click("Close recovery item options");
            yield return WaitForRecovery(() => first.Inventory.AutomaticRecoveryPending == RecoveryItem.Hp);
            Click("Inventory F2");
            Assert.That(first.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.None));
            Assert.That(first.Inventory.PendingUseSlot, Is.EqualTo(1), "the manual MP item replaces the automatic HP use");
            yield return WaitForRecovery(() => first.Inventory.Count("energy") == 0);
            Assert.That(first.Inventory.Count("treatment"), Is.EqualTo(2));

            Click("Open recovery item options");
            Click("Toggle recovery Hp");
            Click("Toggle recovery Hp");
            Click("Close recovery item options");
            yield return WaitForRecovery(() => first.Inventory.Count("treatment") == 1);
            Assert.That(actor.CurrentHealth, Is.GreaterThan(actor.Maximum * .5));
            Assert.That(second.Inventory.Count("treatment"), Is.EqualTo(1));

            first.Navigation.RestoreMovementState(new SquadMemberCheckpoint
            {
                stamina = first.Navigation.StaminaCapacity * .05f
            }, Time.timeAsDouble);
            Click("Open recovery item options");
            Click("Threshold recovery Stamina");
            Click("Threshold recovery Stamina");
            Click("Threshold recovery Stamina");
            Click("Toggle recovery Stamina");
            Click("Close recovery item options");
            float before = first.Navigation.CheckpointStamina;
            yield return WaitForRecovery(() => first.Inventory.AutomaticRecoveryPending == RecoveryItem.Stamina);
            Assert.That(first.Inventory.Count("stamina"), Is.EqualTo(2));
            yield return WaitForRecovery(() => first.Inventory.Count("stamina") == 1);
            Assert.That(first.Navigation.CheckpointStamina, Is.GreaterThan(before));
            Assert.That(first.Navigation.CheckpointStamina / first.Navigation.StaminaCapacity, Is.LessThan(.75));
            command.ActiveEncounter.AdvanceAutomaticRecoveryItems(Time.timeAsDouble + 1);
            Assert.That(first.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.None));
            Assert.That(first.Inventory.Count("stamina"), Is.EqualTo(1), "a single low-stamina episode does not start another item");
            Assert.That(ally.CurrentHealth, Is.LessThan(ally.Maximum * .5));
            Assert.That(second.AutomaticRecoveryItems.enabled, Is.EqualTo(RecoveryItem.None));
        }

        [UnityTest]
        public IEnumerator PendingAutomaticRecoveryRestoresItsTimerAndConsumesOnlyOneStoredItem()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var options = new AutomaticRecoveryItems { mp = RecoveryThreshold.Quarter, enabled = RecoveryItem.Mp };
            unit.AutomaticRecoveryItems = options;
            Assert.That(actor.TrySpendEnergy(actor.Energy * .9), Is.True);
            yield return new WaitForSeconds(.3f);
            Assert.That(unit.Inventory.IsUsing, Is.False, "the configured item is absent");
            var energy = InventoryCatalog.FindPickup("energy");
            var first = new ItemInstance(energy);
            var second = new ItemInstance(energy);
            Assert.That(unit.Inventory.TryStore(first) && unit.Inventory.TryStore(second), Is.True);
            yield return WaitForRecovery(() => unit.Inventory.AutomaticRecoveryPending == RecoveryItem.Mp);
            Assert.That(unit.Inventory.Count("energy"), Is.EqualTo(2));

            const string name = "Automatic MP recovery in progress";
            yield return SaveGeneratorAndReturn(profile, name);
            var (restored, saved) = ContinueGeneratorSave(profile, name);
            command = restored;
            var member = saved.squad.members.Single();
            Assert.That(member.inventory.automaticRecoveryPending, Is.EqualTo(RecoveryItem.Mp));
            Assert.That(member.inventory.useRemaining, Is.GreaterThan(0).And.LessThanOrEqualTo(energy.UseTime));
            Assert.That(member.inventory.slots[0].items.Select(value => value.id), Is.EqualTo(new[]
                { first.InstanceId.ToString("N"), second.InstanceId.ToString("N") }));

            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            Assert.That(unit.AutomaticRecoveryItems.enabled, Is.EqualTo(RecoveryItem.Mp));
            Assert.That(unit.AutomaticRecoveryItems.mp, Is.EqualTo(RecoveryThreshold.Quarter));
            Assert.That(unit.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.Mp));
            yield return WaitForRecovery(() => unit.Inventory.Count("energy") == 1);
            Assert.That(unit.Inventory.At(0).InstanceId, Is.EqualTo(second.InstanceId));
            Assert.That(actor.Energy, Is.InRange(actor.MaximumEnergy * .25, actor.MaximumEnergy));

            Assert.That(actor.TryApplyInjury(Injury.Critical, Time.timeAsDouble), Is.True);
            Assert.That(actor.TrySpendEnergy(actor.Energy * .9), Is.True);
            yield return new WaitForSeconds(.7f);
            Assert.That(unit.Inventory.Count("energy"), Is.EqualTo(1));
            Assert.That(unit.Inventory.IsUsing, Is.False);
        }

        private static IEnumerator WaitForRecovery(Func<bool> condition)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 4;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(condition(), Is.True);
        }

        [UnityTest]
        public IEnumerator AutomaticPickupOnTheSelectedRouteUsesTheFilterAndContinuesWithoutDuplicating()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            isolatedDisplayPreference = "taskforce.test.auto-pickup." + Guid.NewGuid().ToString("N");
            var options = command.Display = GameDisplayOptions.Open(isolatedDisplayPreference, persist: true, migrateRoster: false);
            Assert.That(options.AutomaticPickupEnabled, Is.False);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            var pad = Map01Probe.CampfirePad;
            Assert.That(member.Navigation.Agent.Warp(Ground(pad)), Is.True);
            yield return null;
            yield return null;

            var within = Pile("energy", 5.7f, 6);
            var outside = Pile("energy", -6.3f, 6);
            var unselected = Pile("stamina", -4, 6);
            var routeEnd = Ground(pad + Vector3.forward * 20);
            Move(routeEnd);
            yield return WaitFor(() => Vector3.Distance(member.transform.position, routeEnd) < 1, "ordinary movement with pickup OFF");
            Assert.That(within.Revision, Is.Zero);

            Assert.That(member.Navigation.Agent.Warp(Ground(pad)), Is.True);
            var later = Pile("energy", 4.5f, 15);
            var laterId = later.EntityId;
            Guid firstItem = within.MarkerItem.InstanceId;
            Guid laterItem = later.MarkerItem.InstanceId;
            Guid collectedPile = within.EntityId;
            Click("Open allied supplies");
            Click("Open automatic pickup");
            Assert.That(GameObject.Find("Allied supplies panel"), Is.Null);
            Click("Auto pickup energy");
            Click("Toggle automatic pickup");
            Click("Close automatic pickup");
            Move(routeEnd);
            var acceptedDestination = member.Navigation.Destination;
            yield return WaitFor(() => within.IsEmpty, "selected pile within six meters");
            Assert.That(within.Revision, Is.EqualTo(1));
            Assert.That(later.IsEmpty || outside.IsEmpty || unselected.IsEmpty, Is.False);
            Assert.That(member.Navigation.Destination, Is.EqualTo(acceptedDestination));

            const string name = "Filtered auto pickup";
            yield return SaveGeneratorAndReturn(profile, name);
            command = Object.FindFirstObjectByType<UnitCommand>();
            options = command.Display = GameDisplayOptions.Open(isolatedDisplayPreference, persist: true, migrateRoster: false);
            var (restoredCommand, saved) = ContinueGeneratorSave(profile, name);
            command = restoredCommand;
            yield return null;
            yield return null;
            encounter = command.ActiveEncounter;
            member = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            Assert.That(options.AutomaticPickupEnabled, Is.True);
            Assert.That(saved.squad.members[0].automaticPickupTravel, Is.True);
            Assert.That(encounter.SupplyCrates.Any(value => value.EntityId == collectedPile), Is.False);
            var restoredLater = encounter.SupplyCrates.Single(value => value.EntityId == laterId);
            yield return WaitFor(() => restoredLater.IsEmpty, "pickup along restored route without a second click");
            Assert.That(restoredLater.Revision, Is.EqualTo(1));
            Assert.That(member.Inventory.Count("energy"), Is.EqualTo(2));
            Assert.That(member.Inventory.Quantity(0), Is.EqualTo(2));
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(firstItem));
            Assert.That(member.Inventory.CaptureInventory(Time.timeAsDouble).slots[0].items
                .Select(value => value.id), Does.Contain(laterItem.ToString("N")));
            Assert.That(encounter.SupplyCrates.Single(value => value.EntityId == outside.EntityId).IsEmpty, Is.False);
            Assert.That(encounter.SupplyCrates.Single(value => value.EntityId == unselected.EntityId).IsEmpty, Is.False);

            SupplyCrate Pile(string id, float offset, float distance)
            {
                var point = Ground(pad + new Vector3(offset, 0, distance));
                var pile = new SupplyCrate(point, new[] { new ItemInstance(InventoryCatalog.FindPickup(id)) }, 3.5f, SupplySource.Dropped);
                ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, pile);
                return pile;
            }

            void Move(Vector3 point)
            {
                var input = command.GetComponent<RtsInputController>();
                var camera = input.CameraController.ViewCamera;
                camera.transform.SetPositionAndRotation(point + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
                input.IssueWorldMove(camera.WorldToScreenPoint(point));
                Assert.That(command.LastResult.Status, Is.EqualTo(MoveCommandStatus.Success));
            }

            static Vector3 Ground(Vector3 point)
            {
                Assert.That(MapRoute.TryGround(MapRoute.Flat(point), out var grounded), Is.True);
                return grounded;
            }

            static IEnumerator WaitFor(Func<bool> condition, string message)
            {
                double until = Time.realtimeSinceStartupAsDouble + 12;
                while (!condition() && Time.realtimeSinceStartupAsDouble < until) yield return null;
                Assert.That(condition(), Is.True, message);
            }
        }

        [UnityTest]
        public IEnumerator RestoredMixedQueueSkipsFullAndMissingPickupsBeforeTheNextMove()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.Display = new GameDisplayOptions();
            command.Display.SetAutomaticPickup(true, 1u << 2); // Energy.
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var first = command.SquadMembers[0];
            var second = command.SquadMembers[1];
            var selection = command.GetComponent<UnitSelection>();
            selection.SelectSingle(first, false);
            var start = Ground(0, 0);
            var waypoint = Ground(0, 12);
            var destination = Ground(0, 21);
            var unavailable = Pile("energy", Ground(4, 5));
            var full = Pile("stamina", Ground(18, 3));
            Assert.That(first.Navigation.Agent.Warp(start), Is.True);
            Assert.That(second.Navigation.Agent.Warp(unavailable.Position + Vector3.right), Is.True);
            yield return null;
            yield return null;

            var energy = InventoryCatalog.FindPickup("energy");
            var storage = InventoryCatalog.FindPickup("supply-storage");
            Assert.That(first.Inventory.TryStore(new ItemInstance(energy)), Is.True);
            for (int index = 1; index < UnitInventory.GeneralSlots; index++)
                Assert.That(first.Inventory.TryStore(new ItemInstance(storage)), Is.True);
            first.AutomaticRecoveryItems = new AutomaticRecoveryItems { enabled = RecoveryItem.Mp, mp = RecoveryThreshold.Half };
            var actor = first.GetComponent<Combatant>();
            Assert.That(actor.TrySpendEnergy(actor.Energy * .9), Is.True);
            Assert.That(command.MoveSelected(waypoint).Status, Is.EqualTo(MoveCommandStatus.Success));
            command.PickupSupply(unavailable, append: true);
            command.PickupSupply(full, append: true);
            command.QueueSelectedMove(destination);
            Assert.That(first.SkillOrders.Pending, Is.EqualTo(3));
            Assert.That(second.SkillOrders.Pending, Is.Zero);
            Assert.That(first.SkillOrders.ReservesSupply(unavailable), Is.True);
            Assert.That(encounter.TakeTargetedSupply(second, unavailable, unavailable.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(unavailable.Revision, Is.EqualTo(1));
            Assert.That(first.Inventory.Count("energy"), Is.EqualTo(1));
            Assert.That(first.Inventory.IsUsing, Is.False);

            Guid unavailableId = unavailable.EntityId, fullId = full.EntityId;
            string firstId = first.UnitId, secondId = second.UnitId;
            const string slot = "Mixed pickup queue";
            yield return SaveGeneratorAndReturn(profile, slot);
            command = Object.FindFirstObjectByType<UnitCommand>();
            command.Display = new GameDisplayOptions();
            command.Display.SetAutomaticPickup(true, 1u << 2);
            var notices = new List<SupplyActionResult>();
            command.TargetedSupplyChanged += notices.Add;
            try
            {
                var (restored, saved) = ContinueGeneratorSave(profile, slot);
                Assert.That(restored, Is.SameAs(command));
                encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                var orders = saved.squad.members.Single(member => member.unitId == firstId).deferred;
                Assert.That(orders.Select(order => order.kind), Is.EqualTo(new[] { "world", "world", "move" }));
                Assert.That(notices, Has.Member(SupplyActionResult.PickupRestoreSkipped));
                Assert.That(encounter.SupplyCrates.Any(pile => pile.EntityId == unavailableId), Is.False);
                full = encounter.SupplyCrates.Single(pile => pile.EntityId == fullId);
                first = command.SquadMembers.Single(member => member.UnitId == firstId);
                second = command.SquadMembers.Single(member => member.UnitId == secondId);
                selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(first, false);
                Assert.That(first.SkillOrders.Pending, Is.EqualTo(2));
                Assert.That(first.Inventory.IsUsing, Is.False);
                double deadline = Time.realtimeSinceStartupAsDouble + 16;
                while (first.SkillOrders.Pending > 0 && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    Assert.That(first.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.None));
                    yield return null;
                }
                Assert.That(first.SkillOrders.Pending, Is.Zero);
                Assert.That(notices, Has.Member(SupplyActionResult.InventoryFull));
                Assert.That(notices, Has.No.Member(SupplyActionResult.ApproachingPickup),
                    "A pickup that cannot fit must not start a detour before the next POI.");
                Assert.That(full.Revision, Is.Zero);
                Assert.That(Vector3.Distance(first.transform.position, destination), Is.LessThan(1.5f));
                Assert.That(selection.Selected.Single(), Is.SameAs(first));
                Assert.That(second.SkillOrders.Pending, Is.Zero);
                Assert.That(second.Inventory.Count("energy"), Is.EqualTo(1));
                yield return WaitForRecovery(() => first.Inventory.Count("energy") == 0);
                Assert.That(second.Inventory.Count("energy"), Is.EqualTo(1));

                command.PickupSupply(full, append: true);
                command.QueueSelectedMove(waypoint);
                Assert.That(first.SkillOrders.Pending, Is.EqualTo(2));
                Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
                Assert.That(first.SkillOrders.Pending, Is.EqualTo(1), "Esc cancels the active pickup before the next move.");
                Assert.That(notices, Has.Member(SupplyActionResult.PickupCancelled));
                command.Issue(Order.Stop);
                Assert.That(first.SkillOrders.Pending, Is.Zero);
                Assert.That(first.Navigation.HasDestination, Is.False);
                Assert.That(full.Revision, Is.Zero);
            }
            finally { command.TargetedSupplyChanged -= notices.Add; }

            SupplyCrate Pile(string id, Vector3 position)
            {
                var pile = new SupplyCrate(position, new[] { new ItemInstance(InventoryCatalog.FindPickup(id)) },
                    3.5f, SupplySource.Dropped);
                ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, pile);
                return pile;
            }

            static Vector3 Ground(float x, float z)
            {
                Assert.That(MapRoute.TryGround(MapRoute.Flat(Map01Probe.CampfirePad) + new Vector2(x, z), out var point), Is.True);
                return point;
            }
        }

        [UnityTest]
        public IEnumerator AutomaticPickupStopsAtFullCapacityAndPreservesManualCommands()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.Display = new GameDisplayOptions();
            command.Display.SetAutomaticPickup(true, 1u << 2); // Energy.
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            var pad = Map01Probe.CampfirePad;
            Assert.That(MapRoute.TryGround(MapRoute.Flat(pad), out var start), Is.True);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + Vector2.up * 12, out var end), Is.True);
            Assert.That(member.Navigation.Agent.Warp(start), Is.True);
            Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + new Vector2(4, 3), out var side), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup("energy"));
            var pile = new SupplyCrate(side, new[] { item }, 3.5f, SupplySource.Dropped);
            ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, pile);
            yield return null;
            yield return null;

            for (int slot = 0; slot < UnitInventory.GeneralSlots; slot++)
                Assert.That(member.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("supply-storage"))), Is.True);
            Assert.That(command.MoveSelected(end).Status, Is.EqualTo(MoveCommandStatus.Success));
            double timeout = Time.realtimeSinceStartupAsDouble + 6;
            while (member.Navigation.AutomaticPickupTravel && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            Assert.That(member.Navigation.AutomaticPickupTravel, Is.False, "full pack stops automatic pickup for this route");
            Assert.That(pile.Revision, Is.Zero);
            Assert.That(member.Navigation.HasDestination, Is.True);

            Assert.That(command.DropInventory(member, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
            var input = command.GetComponent<RtsInputController>();
            Assert.That(command.MoveSelected(end).Status, Is.EqualTo(MoveCommandStatus.Success));
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(member.Navigation.HasDestination, Is.True);
            Assert.That(command.MoveSelected(end).Status, Is.EqualTo(MoveCommandStatus.Success));
            command.Issue(Order.Stop);
            Assert.That(member.Navigation.AutomaticPickupTravel, Is.False);
            Assert.That(member.Navigation.HasDestination, Is.False);

            PickupMarker(command, pile);
            timeout = Time.realtimeSinceStartupAsDouble + 8;
            while (!pile.IsEmpty && Time.realtimeSinceStartupAsDouble < timeout) yield return null;
            Assert.That(pile.Revision, Is.EqualTo(1));
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
        }

        [UnityTest]
        public IEnumerator UnspentSkillHelpUsesLiveBindingAndSurvivesContinueWithoutRepeating()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            isolatedDisplayPreference = "taskforce.test.sp-help." + Guid.NewGuid().ToString("N");
            var options = command.Display = GameDisplayOptions.Open(isolatedDisplayPreference, persist: true, migrateRoster: false);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Weather Radio Message"), Is.Not.Null);
            Assert.That(options.SeenHelp.HasFlag(HelpTopic.Unspent), Is.False);

            options.Toggle(HudDisplay.Radio);
            options.Toggle(HudDisplay.Dialogue);
            options.Toggle(HudDisplay.ImportantDialogue);
            yield return null;
            Click("Dismiss Context Help"); // Ordinary selection tip shown before the SP tip.
            yield return null;
            yield return null;
            Assert.That(member.Progression.SkillPoints, Is.GreaterThan(0));
            Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpUnspent", "O")));
            Assert.That(GameObject.Find("Context Help Encyclopedia"), Is.Null);

            var keys = options.Shortcuts;
            var action = ShortcutAction.SkillInvestment;
            Assert.That(keys.Bind(action, UnityEngine.InputSystem.Key.J, out _), Is.EqualTo(ShortcutBindResult.Applied));
            double before = encounter.Evacuation.Elapsed;
            yield return null;
            Assert.That(encounter.Evacuation.Elapsed, Is.GreaterThan(before));
            Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpUnspent", "J")));
            Assert.That(keys.Bind(action, UnityEngine.InputSystem.Key.None, out _), Is.EqualTo(ShortcutBindResult.Applied));
            yield return null;
            Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpUnspentMenu")));

            const string name = "Unspent SP help";
            yield return SaveGeneratorAndReturn(profile, name);
            command = Object.FindFirstObjectByType<UnitCommand>();
            options = command.Display = GameDisplayOptions.Open(isolatedDisplayPreference, persist: true, migrateRoster: false);
            var (restoredCommand, _) = ContinueGeneratorSave(profile, name);
            command = restoredCommand;
            yield return null;
            yield return null;
            member = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return null;
            Assert.That(options.Shortcuts[action], Is.EqualTo(UnityEngine.InputSystem.Key.None));
            Assert.That(member.Progression.SkillPoints, Is.GreaterThan(0));
            Assert.That(options.SeenHelp.HasFlag(HelpTopic.Unspent), Is.True);
            Assert.That(Map01Probe.HelpCaption(), Is.Null);

            OpenHelpOptions();
            Click("Toggle Context Help");
            Click("Reset Context Help");
            CloseHelpOptions();
            yield return null;
            Assert.That(options.SeenHelp, Is.EqualTo(HelpTopic.None));
            Assert.That(Map01Probe.HelpCaption(), Is.Null);

            OpenHelpOptions();
            Click("Toggle Context Help");
            CloseHelpOptions();
            yield return null;
            yield return null;
            Click("Dismiss Context Help");
            yield return null;
            yield return null;
            Assert.That(Map01Probe.HelpCaption(), Is.EqualTo(UiText.Get("HelpUnspentMenu")));
            encounter = command.ActiveEncounter;
            encounter.Evacuation.Advance(2700 - encounter.Evacuation.Elapsed);
            yield return null;
            Assert.That(Map01Probe.HelpCaption(), Is.Null, "The revealed rescue marker takes precedence over growth help.");
            Assert.That(GameObject.Find("Rescue ship marker"), Is.Not.Null);

            static void OpenHelpOptions()
            {
                Click("Pause Match");
                Click("Open Display Options");
                Click("Open Context Help Options");
            }

            static void CloseHelpOptions()
            {
                Click("Back from Context Help Options");
                Click("Back from Display Options");
                Click("Resume Match");
            }
        }

        [UnityTest]
        public IEnumerator PlannedSupportRecoveryFiltersAndPersistsUntilActualRecovery()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.Display = new GameDisplayOptions();
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers.Single();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            var input = command.GetComponent<RtsInputController>();
            var pad = Map01Probe.CampfirePad;
            var restPad = pad + Vector3.right * 6;
            yield return null;

            yield return Place("supply-storage", pad);
            yield return Place("rest-site", restPad);
            var locker = encounter.Installations.Single(value => value.Kind == InstallationKind.SupplyStorage);
            var rest = encounter.Installations.Single(value => value.Kind == InstallationKind.RestSite);
            var lockerId = locker.EntityId;
            var restId = rest.EntityId;

            Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + Vector2.left * 18, out var remote), Is.True);
            Assert.That(member.Navigation.Agent.Warp(remote), Is.True);
            input.SelectInstallation(rest);
            yield return null;
            Click("Plan installation recovery");
            Assert.That(rest.RecoveryPlanned, Is.True);
            Assert.That(locker.RecoveryPlanned, Is.False);
            Click("Plan installation recovery");
            Assert.That(rest.RecoveryPlanned, Is.False);

            input.SelectInstallation(locker);
            yield return null;
            Assert.That(encounter.CanUseInstallation(member.GetComponent<Combatant>(), locker), Is.False);
            Assert.That(GameObject.Find("Recover installation").GetComponent<Button>().interactable, Is.False);
            Click("Plan installation recovery");
            Assert.That(locker.RecoveryPlanned, Is.True);
            Assert.That(member.Navigation.HasDestination, Is.False);
            Assert.That(encounter.SupportInstallationProgress(member.GetComponent<Combatant>(), Time.timeAsDouble), Is.Null);

            InspectFilteredLocker();
            const string slotName = "Support recovery notes";
            yield return SaveGeneratorAndReturn(profile, slotName);
            var (restoredCommand, saved) = ContinueGeneratorSave(profile, slotName);
            command = restoredCommand;
            yield return null;
            yield return null;
            encounter = command.ActiveEncounter;
            member = command.SquadMembers.Single();
            input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return null;
            locker = encounter.Installations.Single(value => value.EntityId == lockerId);
            rest = encounter.Installations.Single(value => value.EntityId == restId);
            Assert.That(saved.entities.installations.Single(value => value.recoveryPlanned).id, Is.EqualTo(lockerId.ToString("N")));
            Assert.That(locker.RecoveryPlanned, Is.True);
            Assert.That(rest.RecoveryPlanned, Is.False);
            InspectFilteredLocker();

            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
            var energy = new ItemInstance(EquipmentContent.Find("energy"));
            Assert.That(member.Inventory.TryStore(energy), Is.True);
            yield return null;
            Assert.That(encounter.CanUseInstallation(member.GetComponent<Combatant>(), locker), Is.True);
            Assert.That(locker.Health, Is.LessThan(locker.MaximumHealth * InstalledStructure.RecoveryHealthFraction));
            Assert.That(GameObject.Find("Recover installation").GetComponent<Button>().interactable, Is.False);
            locker.Heal(locker.MaximumHealth);
            yield return null;
            Assert.That(GameObject.Find("Recover installation").GetComponent<Button>().interactable, Is.True);
            Click("Operate installation");
            Click("Supply storage deposit 0");
            yield return null;
            Assert.That(locker.Storage.At(0), Is.SameAs(energy));
            Assert.That(GameObject.Find("Recover installation").GetComponent<Button>().interactable, Is.False);
            Click("Supply storage withdraw 0");
            Click("Close supply storage");

            yield return null;
            Click("Recover installation");
            Click("Cancel installation action");
            encounter.AdvanceInstallations(Time.timeAsDouble + 3, .01f);
            Assert.That(locker.Active && locker.RecoveryPlanned, Is.True);
            yield return null;
            Click("Recover installation");
            encounter.AdvanceInstallations(Time.timeAsDouble + 3, .01f);
            yield return null;
            Assert.That(encounter.Installations.Select(value => value.EntityId), Is.EqualTo(new[] { restId }));
            Assert.That(member.Inventory.Count("supply-storage"), Is.EqualTo(1));
            Click("Open allied supplies");
            Click("Filter planned recovery");
            Assert.That(GameObject.Find("Allied supply 1"), Is.Null);
            Assert.That(GameObject.Find("Allied supplies empty").GetComponent<Text>().text, Is.EqualTo(UiText.Get("AlliedSuppliesNoPlans")));

            IEnumerator Place(string id, Vector3 point)
            {
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
                var item = new ItemInstance(InventoryCatalog.FindPickup(id));
                if (id == "supply-storage")
                {
                    item.InstallationMaximum = 400;
                    item.InstallationHealth = 320;
                }
                Assert.That(member.Inventory.TryStore(item), Is.True);
                Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
                Assert.That(command.PlaceInventoryFlare(member, 0, item, point), Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + 4, .01f);
                yield return null;
            }

            void InspectFilteredLocker()
            {
                Click("Open allied supplies");
                Assert.That(GameObject.Find("Allied supply 2"), Is.Not.Null);
                Click("Filter planned recovery");
                Assert.That(GameObject.Find("Allied supply 2"), Is.Null);
                Vector3 position = member.transform.position;
                Click("Allied supply 1");
                Assert.That(input.SelectedInstallation, Is.SameAs(locker));
                Assert.That(input.CameraController.CaptureMatchPose().focus, Is.EqualTo(MapRoute.Flat(locker.transform.position)));
                Assert.That(member.transform.position, Is.EqualTo(position));
                Assert.That(member.Navigation.HasDestination, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator FarmedRecoveryStacksShowTheirLimitsInStorageAndResumeWithoutRerolling()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var member = command.SquadMembers.Single();
            var stamina = InventoryCatalog.FindPickup("stamina");
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            yield return null;
            yield return null;

            Assert.That(encounter.Farming.Cycles, Is.EqualTo(1));
            for (int cycle = 1; cycle < 8 && (!FarmPiles("supply-storage").Any() || !FarmPiles(stamina.Id).Any()); cycle++)
                encounter.AdvanceFarm(cycle * 210);
            int savedCycleCount = encounter.Farming.Cycles;
            double nextBoundary = savedCycleCount * 210;
            var lockerPile = FarmPiles("supply-storage").First();
            var staminaPile = FarmPiles(stamina.Id).First();
            Assert.That(staminaPile.ItemCount, Is.EqualTo(stamina.StackLimit));
            var kit = lockerPile.MarkerItem;
            Guid staminaId = staminaPile.MarkerItem.InstanceId;
            Assert.That(member.Navigation.Agent.Warp(lockerPile.Position), Is.True);
            command.PickupSupply(lockerPile, append: false);
            Assert.That(lockerPile.IsEmpty, Is.True);
            Assert.That(member.Inventory.At(0), Is.SameAs(kit));
            Assert.That(member.Navigation.Agent.Warp(staminaPile.Position), Is.True);
            command.PickupSupply(staminaPile, append: false);
            Assert.That(staminaPile.IsEmpty, Is.True);
            command.PickupSupply(staminaPile, append: false);
            Assert.That(member.Inventory.Count(stamina.Id), Is.EqualTo(stamina.StackLimit));
            var received = member.Inventory.ItemsAt(1).Select(item => item.InstanceId).ToArray();
            Assert.That(received, Has.Member(staminaId));

            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
            Assert.That(command.PlaceInventoryFlare(member, 0, kit, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + kit.Definition.Duration + .1, .01f);
            var locker = encounter.Installations.Single();
            Assert.That(locker.Item.InstanceId, Is.EqualTo(kit.InstanceId));
            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            Click("Operate installation");
            AssertStack("Supply storage deposit 1", stamina.StackLimit);
            Click("Supply storage deposit 1");
            AssertStack("Supply storage deposit 1", 1);
            AssertStack("Supply storage withdraw 0", 1);
            Click("Supply storage deposit 1");
            AssertStack("Supply storage withdraw 0", stamina.StackLimit);
            Assert.That(member.Inventory.Count(stamina.Id), Is.Zero);
            Assert.That(locker.Storage.ItemsAt(0).Select(item => item.InstanceId), Is.EquivalentTo(received));
            Click("Close supply storage");
            var groundBeforeSave = FarmPiles(stamina.Id).Select(pile => pile.EntityId).ToArray();

            const string slot = "Farm recovery stack limits";
            yield return SaveGeneratorAndReturn(profile, slot);
            var (restored, saved) = ContinueGeneratorSave(profile, slot);
            command = restored;
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            member = command.SquadMembers.Single();
            locker = encounter.Installations.Single();
            Assert.That(FarmPiles(stamina.Id).Select(pile => pile.EntityId), Is.EquivalentTo(groundBeforeSave));
            Assert.That(locker.Item.InstanceId, Is.EqualTo(kit.InstanceId));
            Assert.That(locker.Storage.ItemsAt(0).Select(item => item.InstanceId), Is.EquivalentTo(received));
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            yield return null;
            Click("Operate installation");
            AssertStack("Supply storage withdraw 0", stamina.StackLimit);
            Click("Supply storage withdraw 0");
            AssertStack("Supply storage withdraw 0", 1);
            Assert.That(member.Inventory.Count(stamina.Id), Is.EqualTo(1));
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(received[0]));

            encounter.AdvanceFarm(nextBoundary - .01);
            Assert.That(FarmPiles(stamina.Id).Select(pile => pile.EntityId), Is.EquivalentTo(groundBeforeSave));
            encounter.AdvanceFarm(nextBoundary);
            Assert.That(encounter.Farming.Cycles, Is.EqualTo(savedCycleCount + 1));
            var nextGround = FarmPiles(stamina.Id).ToArray();
            if (saved.matchSeed == 123)
                Assert.That(nextGround.Select(pile => pile.EntityId).Except(groundBeforeSave), Is.Not.Empty);
            Assert.That(nextGround.All(pile => pile.ItemCount == stamina.StackLimit), Is.True);
            encounter.AdvanceFarm(nextBoundary);
            Assert.That(FarmPiles(stamina.Id).Select(pile => pile.EntityId),
                Is.EquivalentTo(nextGround.Select(pile => pile.EntityId)));

            IEnumerable<SupplyCrate> FarmPiles(string id) => encounter.SupplyCrates.Where(pile =>
                !pile.IsEmpty && pile.Source == SupplySource.Farm && pile.MarkerItem?.Definition.Id == id);

            void AssertStack(string button, int count)
            {
                var text = GameObject.Find(button).GetComponentInChildren<Text>().text;
                Assert.That(text, Does.Contain(UiText.Get("InventoryCappedStack",
                    UiText.Get(stamina.LabelKey), count, stamina.StackLimit)));
            }
        }

        [UnityTest]
        public IEnumerator SupplyStorageUsesMapHudAndPersistsTransfersAndRecovery()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            yield return null;
            yield return null;

            var encounter = command.ActiveEncounter;
            var roaming = encounter.Roaming;
            for (int batch = 0; batch < 300 && roaming.Created + roaming.Skipped < roaming.Planned; batch++)
                roaming.Advance(.00001, _ => RoamingBlock.Terrain);
            var owner = command.SquadMembers[0];
            var ally = command.SquadMembers[1];
            string allyId = ally.UnitId;
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, pad, Vector3.back), Is.True);
            var actor = owner.GetComponent<Combatant>();
            var lockerItem = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
            var energy = new ItemInstance(EquipmentContent.Find("energy"));
            var stamina = new ItemInstance(EquipmentContent.Find("stamina"));
            var kit = new ItemInstance(InventoryCatalog.FindPickup("gear.medical")) { ReuseReadyAt = Time.timeAsDouble + 120 };
            Assert.That(owner.Inventory.TryStore(lockerItem), Is.True);
            Assert.That(owner.Inventory.TryStore(energy), Is.True);
            Assert.That(owner.Inventory.TryStore(stamina), Is.True);
            Assert.That(owner.Inventory.TryStore(kit), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(owner, false);
            Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            Assert.That(command.PlaceInventoryFlare(owner, 0, lockerItem, pad + Vector3.forward * 3),
                Is.Not.EqualTo(SupplyActionResult.Installing));
            Assert.That(command.PlaceInventoryFlare(owner, 0, lockerItem, pad), Is.EqualTo(SupplyActionResult.Installing));
            double started = Time.timeAsDouble;
            encounter.AdvanceInstallations(started + 2.9, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            Assert.That(owner.Inventory.At(0), Is.SameAs(lockerItem));
            Assert.That(command.PlaceInventoryFlare(owner, 0, lockerItem, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(started + 3.1, .01f);
            var locker = encounter.Installations.Single();
            var lockerId = locker.EntityId;
            Assert.That(InstalledSupportProp(encounter, locker).State, Is.EqualTo(SupportPropVisualState.StorageEmpty));
            Assert.That(locker.MaximumHealth, Is.EqualTo(400));
            Assert.That(owner.Inventory.At(0), Is.Null);
            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            Click("Operate installation");
            var deposit = GameObject.Find("Supply storage deposit 1").GetComponent<Button>();
            Assert.That(owner.Inventory.MoveGeneral(1, 0, 1), Is.True);
            Assert.That(owner.Inventory.MoveGeneral(2, 1, 1), Is.True);
            deposit.onClick.Invoke();
            Assert.That(locker.Storage.StorageEmpty, Is.True, "The button still displays energy, so it must not deposit stamina.");
            Assert.That(owner.Inventory.At(1), Is.SameAs(stamina));
            Assert.That(owner.Inventory.MoveGeneral(1, 2, 1), Is.True);
            Assert.That(owner.Inventory.MoveGeneral(0, 1, 1), Is.True);
            yield return null;
            var accessWall = CreateInstallationContactFixture(owner, locker);
            try
            {
                Assert.That(encounter.CanUseInstallation(actor, locker), Is.True, "The obstacle is inside the existing range.");
                Assert.That(encounter.CanInteractWithInstallation(actor, locker), Is.False);
                deposit.onClick.Invoke();
                Assert.That(owner.Inventory.At(1), Is.SameAs(energy));
                Assert.That(locker.Storage.StorageEmpty, Is.True);
                Assert.That(GameObject.Find("Supply storage panel"), Is.Null);
                yield return null;
                Assert.That(GameObject.Find("Operate installation").GetComponent<Button>().interactable, Is.False);
            }
            finally { Object.DestroyImmediate(accessWall); }
            yield return null;
            Click("Operate installation");
            Click("Supply storage deposit 1");
            Click("Supply storage deposit 2");
            Click("Supply storage deposit 3");
            Assert.That(InstalledSupportProp(encounter, locker).State, Is.EqualTo(SupportPropVisualState.StorageOccupied));
            Assert.That(locker.Storage.At(0), Is.SameAs(energy));
            Assert.That(locker.Storage.At(1), Is.SameAs(stamina));
            Assert.That(locker.Storage.At(2), Is.SameAs(kit));
            Assert.That(locker.Recoverable, Is.False);
            yield return null;
            Assert.That(GameObject.Find("Recover installation").GetComponent<Button>().interactable, Is.False);
            Click("Close supply storage");

            yield return SaveGeneratorAndReturn(profile, "Supply locker with items");
            (command, _) = ContinueGeneratorSave(profile, "Supply locker with items");
            yield return null;
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            locker = encounter.Installations.Single();
            Assert.That(locker.EntityId, Is.EqualTo(lockerId));
            Assert.That(InstalledSupportProp(encounter, locker).State, Is.EqualTo(SupportPropVisualState.StorageOccupied));
            Assert.That(locker.Item.InstanceId, Is.EqualTo(lockerItem.InstanceId));
            Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(energy.InstanceId));
            Assert.That(locker.Storage.At(1).InstanceId, Is.EqualTo(stamina.InstanceId));
            var restoredKit = locker.Storage.At(2);
            Assert.That(restoredKit.InstanceId, Is.EqualTo(kit.InstanceId));
            Assert.That(restoredKit.ReuseReadyAt - Time.timeAsDouble, Is.InRange(110d, 120d));

            ally = command.SquadMembers.Single(unit => unit.UnitId == allyId);
            actor = ally.GetComponent<Combatant>();
            Assert.That(encounter.TransferInstallationStorage(actor, locker, false, 0), Is.False);
            command.GetComponent<UnitSelection>().SelectSingle(ally, false);
            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            Assert.That(GameObject.Find("Operate installation").GetComponent<Button>().interactable, Is.False);

            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(ally, pad, Vector3.forward), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(ally, false);
            command.GetComponent<RtsInputController>().SelectInstallation(locker);
            yield return null;
            Click("Operate installation");
            var occupiedLabel = GameObject.Find("Supply storage title").GetComponent<Text>();
            Assert.That(occupiedLabel.text, Is.EqualTo(UiText.Get("StoragePanelTitle", 3, UnitInventory.StorageSlots)));
            var filler = EquipmentContent.Find("rest-site");
            for (int slot = 0; slot < ally.Inventory.Capacity; slot++)
                Assert.That(ally.Inventory.TryStore(new ItemInstance(filler)), Is.True);
            yield return null;
            var withdraw = GameObject.Find("Supply storage withdraw 0").GetComponent<Button>();
            Assert.That(withdraw.interactable, Is.False);
            Assert.That(GameObject.Find("Supply storage feedback").GetComponent<Text>().text,
                Is.EqualTo(UiText.Get("StorageTransferDoesNotFit")));
            Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(energy.InstanceId));

            var reserveBag = new UnitInventory("rifleman", new CombatArmor());
            for (int slot = 0; slot < ally.Inventory.Capacity; slot++)
                Assert.That(ally.Inventory.TransferTo(reserveBag, slot, 1), Is.True);
            yield return null;
            Assert.That(withdraw.interactable, Is.True);
            Click("Supply storage withdraw 0");
            Click("Supply storage withdraw 1");
            Click("Supply storage withdraw 2");
            Assert.That(occupiedLabel.text, Is.EqualTo(UiText.Get("StoragePanelTitle", 0, UnitInventory.StorageSlots)));
            Assert.That(ally.Inventory.At(0).InstanceId, Is.EqualTo(energy.InstanceId));
            Assert.That(ally.Inventory.At(1).InstanceId, Is.EqualTo(stamina.InstanceId));
            Assert.That(ally.Inventory.At(2), Is.SameAs(restoredKit));
            Assert.That(restoredKit.ReuseReadyAt - Time.timeAsDouble, Is.InRange(110d, 120d));
            Assert.That(locker.Storage.StorageEmpty, Is.True);
            Click("Close supply storage");

            var state = locker.CaptureInstallation(Time.timeAsDouble, 1);
            state.health = 359.99;
            locker.RestoreInstallation(state);
            Assert.That(encounter.BeginRecovery(actor, locker, Time.timeAsDouble), Is.False);
            state.health = 360;
            locker.RestoreInstallation(state);
            yield return null;
            Click("Recover installation");
            Assert.That(encounter.InstallationActionLabel(actor), Is.EqualTo("InstallationRecovering"));
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            Assert.That(locker.Active, Is.True);
            Click("Recover installation");
            var recoveryWall = CreateInstallationContactFixture(ally, locker);
            try
            {
                encounter.AdvanceInstallations(Time.timeAsDouble + 2.1, .01f);
                Assert.That(encounter.InstallationActionLabel(actor), Is.Null);
                Assert.That(locker.Active, Is.True);
                Assert.That(ally.Inventory.At(3), Is.Null);
                Assert.That(encounter.BeginRecovery(actor, locker, Time.timeAsDouble), Is.False);
            }
            finally { Object.DestroyImmediate(recoveryWall); }
            yield return null;
            Click("Recover installation");
            double recovery = Time.timeAsDouble;
            encounter.AdvanceInstallations(recovery + 1.9, .01f);
            Assert.That(locker.Active, Is.True);
            encounter.AdvanceInstallations(recovery + 2.1, .01f);
            Assert.That(locker.Active, Is.False);
            var recovered = ally.Inventory.At(3);
            Assert.That(encounter.TryReadCarriedSupportProp(ally, 3, out var carriedLocker), Is.True);
            Assert.That(carriedLocker.ItemInstanceId, Is.EqualTo(lockerItem.InstanceId));
            Assert.That(carriedLocker.Fallback, Is.EqualTo(SupportPropFallback.InventoryLabel));
            Assert.That(WorldSupportProps(encounter).Any(prop => prop.WorldEntityId == lockerId), Is.False);
            Assert.That(recovered.InstanceId, Is.EqualTo(lockerItem.InstanceId));
            Assert.That(recovered.InstallationHealth, Is.EqualTo(locker.Health));
            Assert.That(recovered.InstallationHealth, Is.InRange(360d, 361d));

            Assert.That(command.PlaceInventoryFlare(ally, 3, recovered, pad), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + 3.1, .01f);
            locker = encounter.Installations.Single();
            Assert.That(encounter.TransferInstallationStorage(actor, locker, true, 1), Is.True);
            locker.Remove();
            locker.Remove();
            var drops = encounter.SupplyCrates.Where(entry => entry.Source == SupplySource.Dropped).ToArray();
            Assert.That(drops.Length, Is.EqualTo(1));
            var dropped = drops.Single();
            Assert.That(dropped.Position, Is.EqualTo(pad));
            var savedDrop = dropped.CaptureSupply(Time.timeAsDouble, 1);
            Assert.That(savedDrop.items.Single().id, Is.EqualTo(stamina.InstanceId.ToString("N")));
            Assert.That(encounter.TakeTargetedSupply(ally, dropped, dropped.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(ally.Inventory.At(1).InstanceId, Is.EqualTo(stamina.InstanceId));
            Assert.That(ally.Inventory.At(2), Is.SameAs(restoredKit));
            Assert.That(restoredKit.ReuseReadyAt - Time.timeAsDouble, Is.InRange(110d, 120d));
        }

        private static GameObject CreateInstallationContactFixture(SquadUnit member, InstalledStructure installation)
        {
            var wall = new GameObject("Support contact fixture") { layer = LayerMask.NameToLayer("Obstacle") };
            var origin = member.transform.position;
            var target = installation.transform.position;
            wall.transform.SetPositionAndRotation((origin + target) * .5f + Vector3.up, Quaternion.LookRotation(target - origin));
            wall.AddComponent<BoxCollider>().size = new Vector3(2, 2, .08f);
            Physics.SyncTransforms();
            return wall;
        }

        [UnityTest]
        public IEnumerator RecoverySupportNeedsClearContactButKeepsItsRadius(
            [Values("rest-site", "field-infirmary")] string itemId)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            yield return null;

            var member = command.SquadMembers.Single();
            var actor = member.GetComponent<Combatant>();
            var point = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, point, Vector3.back), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup(itemId));
            var kind = item.Definition.Installation.Value;
            Assert.That(member.Inventory.TryStore(item), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(member, false);
            Assert.That(command.PlaceInventoryFlare(member, 0, item, point), Is.EqualTo(SupplyActionResult.Installing));
            encounter.AdvanceInstallations(Time.timeAsDouble + item.Definition.Duration + .1, .01f);
            var installation = encounter.Installations.Single();
            command.GetComponent<RtsInputController>().SelectInstallation(installation);
            yield return null;
            var wall = CreateInstallationContactFixture(member, installation);
            try
            {
                yield return null;
                Assert.That(encounter.CanUseInstallation(actor, installation), Is.True);
                Assert.That(GameObject.Find("Recover installation").GetComponent<Button>().interactable, Is.False);
                Assert.That(encounter.BeginRecovery(actor, installation, Time.timeAsDouble), Is.False);
                Assert.That(encounter.InstallationRecoveryAt(kind, member.transform.position, Time.timeAsDouble),
                    Is.EqualTo(EquipmentContent.InstallationRecovery(kind).Rate));
            }
            finally { Object.DestroyImmediate(wall); }

            yield return null;
            Click("Recover installation");
            var id = installation.EntityId;
            const string name = "Clear support retrieval";
            yield return SaveGeneratorAndReturn(profile, name);
            double returnDeadline = Time.realtimeSinceStartupAsDouble + 4;
            while (Time.realtimeSinceStartupAsDouble < returnDeadline &&
                (Object.FindFirstObjectByType<UnitCommand>() is not { } menuCommand || menuCommand.ActiveEncounter != null))
                yield return null;
            (command, _) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            Assert.That(encounter.Installations.Single().EntityId, Is.EqualTo(id));
            member = command.SquadMembers.Single();
            Assert.That(encounter.InstallationActionLabel(member.GetComponent<Combatant>()), Is.EqualTo("InstallationRecovering"));
            encounter.AdvanceInstallations(Time.timeAsDouble + Encounter.InstallationRecoverySeconds + .1, .01f);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
        }

        [UnityTest]
        public IEnumerator SoloGeneratorPreservesPlacementChargeAndRecovery() => GeneratorRoundTrip(1);

        [UnityTest]
        public IEnumerator EightMemberGeneratorPreservesPlacementChargeAndRecovery() => GeneratorRoundTrip(8);

        private IEnumerator GeneratorRoundTrip(int count)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.UseIsolatedSaves(folder);
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, count), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            var owner = command.SquadMembers[count - 1];
            var pad = new Vector3(-1096, 0, -1165);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, pad, Vector3.back), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup("generator"));
            Assert.That(owner.Inventory.TryStore(item), Is.True);
            var itemId = item.InstanceId;
            string ownerId = owner.UnitId;
            string runId = encounter.RunId;
            Assert.That(encounter.BeginItemInstallation(owner.GetComponent<Combatant>(), 0, item, pad, 90, Time.timeAsDouble), Is.True);
            yield return SaveGeneratorAndReturn(profile, "Generator placement");
            MapMatchCheckpoint placedSave;
            (command, placedSave) = ContinueGeneratorSave(profile, "Generator placement");
            encounter = command.ActiveEncounter;
            Assert.That(encounter.RunId, Is.EqualTo(runId));
            Assert.That(command.SquadMembers.Count, Is.EqualTo(count));
            owner = command.SquadMembers.Single(unit => unit.UnitId == ownerId);
            var order = placedSave.installationOrders.Single();
            Assert.That(order.reference, Is.EqualTo(itemId.ToString("N")));
            Assert.That(order.remaining, Is.InRange(2.5, 3));
            AdvanceBeforeAndAfter(order, before: () =>
            {
                Assert.That(encounter.Installations, Is.Empty);
                Assert.That(owner.Inventory.At(0).InstanceId, Is.EqualTo(itemId));
            });
            var generator = encounter.Installations.Single();
            var generatorId = generator.EntityId;
            Assert.That(generator.Kind, Is.EqualTo(InstallationKind.Generator));
            Assert.That(generator.Owner, Is.SameAs(owner));
            Assert.That(generator.Item.InstanceId, Is.EqualTo(itemId));
            Assert.That(owner.Inventory.At(0), Is.Null);

            var chargers = count == 1 ? new[] { owner } : new[] { owner, command.SquadMembers[0] };
            if (count > 1)
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(chargers[1], pad, Vector3.forward), Is.True);
            foreach (var unit in chargers)
            {
                var actor = unit.GetComponent<Combatant>();
                Assert.That(actor.TrySpendEnergy(40), Is.True);
                Assert.That(encounter.BeginCharging(actor, generator), Is.True);
            }
            yield return null;
            yield return SaveGeneratorAndReturn(profile, "Generator charging");
            MapMatchCheckpoint chargingSave;
            (command, chargingSave) = ContinueGeneratorSave(profile, "Generator charging");
            encounter = command.ActiveEncounter;
            generator = encounter.Installations.Single();
            Assert.That(generator.EntityId, Is.EqualTo(generatorId));
            Assert.That(generator.Item.InstanceId, Is.EqualTo(itemId));
            var charge = chargingSave.entities.installations.Single();
            Assert.That(charge.charging.Length, Is.EqualTo(chargers.Length));
            Assert.That(generator.Energy, Is.EqualTo(charge.energy));
            Assert.That(generator.Charging.Select(actor => actor.InstallationOwner.UnitId), Is.EquivalentTo(charge.charging));
            double beforeCharge = generator.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble + 1, 1);
            Assert.That(generator.Energy, Is.EqualTo(beforeCharge - 8.5).Within(.001));
            foreach (var actor in generator.Charging.ToArray())
            {
                var savedMember = chargingSave.squad.members.Single(member => member.unitId == actor.InstallationOwner.UnitId);
                Assert.That(actor.Energy, Is.EqualTo(savedMember.energy + 10d / chargers.Length).Within(.001));
                encounter.CancelInstallationOrder(actor);
            }
            owner = command.SquadMembers.Single(unit => unit.UnitId == ownerId);
            Assert.That(encounter.BeginRecovery(owner.GetComponent<Combatant>(), generator, Time.timeAsDouble), Is.True);
            yield return null;
            yield return SaveGeneratorAndReturn(profile, "Generator recovery");
            MapMatchCheckpoint recoveredSave;
            (command, recoveredSave) = ContinueGeneratorSave(profile, "Generator recovery");
            encounter = command.ActiveEncounter;
            owner = command.SquadMembers.Single(unit => unit.UnitId == ownerId);
            order = recoveredSave.installationOrders.Single();
            Assert.That(order.recover, Is.True);
            Assert.That(order.reference, Is.EqualTo(generatorId.ToString("N")));
            Assert.That(order.remaining, Is.InRange(1.5, 2));
            AdvanceBeforeAndAfter(order, before: () =>
            {
                Assert.That(encounter.Installations.Single().Item.InstanceId, Is.EqualTo(itemId));
                Assert.That(owner.Inventory.At(0), Is.Null);
            });
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(owner.Inventory.At(0).InstanceId, Is.EqualTo(itemId));
            Assert.That(owner.Inventory.At(0).InstallationEnergy, Is.EqualTo(recoveredSave.entities.installations.Single().energy + .015).Within(.001));
            Assert.That(command.SquadMembers.Sum(unit => unit.Inventory.Count("generator")), Is.EqualTo(1));

            void AdvanceBeforeAndAfter(InstallationOrderCheckpoint checkpoint, Action before)
            {
                double now = Time.timeAsDouble;
                encounter.AdvanceInstallations(now + checkpoint.remaining - .25, .01f);
                before();
                encounter.AdvanceInstallations(now + checkpoint.remaining + .25, .01f);
                encounter.AdvanceInstallations(now + checkpoint.remaining + 1, .01f);
            }
        }

        [UnityTest]
        public IEnumerator RecoveryTransferPinsNamedRecipientAndPreservesInstancesThroughContinue([Values(1, 8)] int memberCount)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.PrepareRosterProbe(command, profile, memberCount), Is.True);
            for (int index = 2; index <= Math.Min(memberCount, 3); index++)
            {
                var name = GameObject.Find("Member name " + index).GetComponent<InputField>();
                name.text = "Same Name";
                name.onEndEdit.Invoke(name.text);
            }
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            var donor = command.SquadMembers[0];
            Assert.That(command.SquadMembers.Count, Is.EqualTo(memberCount));
            if (memberCount == 1)
            {
                command.GetComponent<UnitSelection>().SelectSingle(donor, false);
                yield return null;
                yield return null;
                var soloRecipient = GameObject.Find("Inventory Recipient").GetComponent<Button>();
                Assert.That(soloRecipient.interactable, Is.False);
                Assert.That(soloRecipient.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("InventoryNoRecipient")));
                yield break;
            }

            var recipient = command.SquadMembers[1];
            var other = command.SquadMembers[2];
            Assert.That(recipient.UnitId, Is.Not.EqualTo(other.UnitId));
            Assert.That(recipient.name, Is.EqualTo(other.name));

            Vector2 pad = MapRoute.Flat(Map01Probe.CampfirePad);
            Assert.That(MapRoute.TryGround(pad, out var basePoint), Is.True);
            Assert.That(MapRoute.TryGround(pad + Vector2.right * 3, out var near), Is.True);
            Assert.That(MapRoute.TryGround(pad + Vector2.right * 5, out var otherPoint), Is.True);
            Assert.That(MapRoute.TryGround(pad + Vector2.left * 18, out var far), Is.True);
            Assert.That(donor.Navigation.Agent.Warp(basePoint), Is.True);
            Assert.That(recipient.Navigation.Agent.Warp(near), Is.True);
            Assert.That(other.Navigation.Agent.Warp(otherPoint), Is.True);

            var energy = InventoryCatalog.FindPickup("energy");
            var first = new ItemInstance(energy);
            var second = new ItemInstance(energy);
            var third = new ItemInstance(energy);
            var otherStock = new ItemInstance(energy);
            Assert.That(donor.Inventory.TryStore(first), Is.True);
            Assert.That(donor.Inventory.TryStore(second), Is.True);
            Assert.That(donor.Inventory.TryStore(third), Is.True);
            Assert.That(other.Inventory.TryStore(otherStock), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(donor, false);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            var recipientButton = GameObject.Find("Inventory Recipient").GetComponent<Button>();
            var label = recipientButton.GetComponentInChildren<Text>();
            Assert.That(label.text, Is.EqualTo(UiText.Get("InventoryCycleRecipient", "2. Same Name")));
            Click("Inventory Recipient");
            Assert.That(label.text, Is.EqualTo(UiText.Get("InventoryCycleRecipient", "3. Same Name")));
            for (int index = 2; index < memberCount; index++) Click("Inventory Recipient");
            Assert.That(label.text, Is.EqualTo(UiText.Get("InventoryCycleRecipient", "2. Same Name")));

            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                yield return null;
                DragRecoveryToRecipient();
                Assert.That(recipientButton.interactable, Is.False);
                Assert.That(label.text, Is.EqualTo(UiText.Get("InventoryConfirmRecipient", "2. Same Name", 0)));
                recipientButton.onClick.Invoke();
                Assert.That(label.text, Is.EqualTo(UiText.Get("InventoryConfirmRecipient", "2. Same Name", 0)));
                Click("Inventory Cancel Quantity");
                Assert.That(donor.Inventory.ItemsAt(0), Is.EqualTo(new[] { first, second, third }));

                DragRecoveryToRecipient();
                var confirm = GameObject.Find("Inventory Apply Quantity").GetComponent<Button>();
                Assert.That(recipient.Navigation.Agent.Warp(far), Is.True);
                yield return null;
                Assert.That(confirm.interactable, Is.False);
                Assert.That(confirm.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("InventoryConfirmTooFar")));
                Assert.That(command.TransferInventory(donor, recipient, 0, 1), Is.EqualTo(SupplyActionResult.TransferTooFar));
                confirm.onClick.Invoke();
                Assert.That(donor.Inventory.ItemsAt(0), Is.EqualTo(new[] { first, second, third }));
                Assert.That(recipient.Inventory.Count(energy.Id), Is.Zero);

                Assert.That(recipient.Navigation.Agent.Warp(near), Is.True);
                DragRecoveryToRecipient();
                var wall = new GameObject("Recovery transfer obstruction") { layer = LayerMask.NameToLayer("Obstacle") };
                try
                {
                    wall.transform.position = (basePoint + near) * .5f + Vector3.up;
                    wall.AddComponent<BoxCollider>().size = new Vector3(.3f, 2, 2);
                    Physics.SyncTransforms();
                    yield return null;
                    Assert.That(confirm.interactable, Is.False);
                    Assert.That(confirm.GetComponentInChildren<Text>().text, Is.EqualTo(UiText.Get("InventoryConfirmPathBlocked")));
                    Assert.That(label.text, Is.EqualTo(UiText.Get("InventoryConfirmRecipient", "2. Same Name", 0)));
                    Assert.That(command.TransferInventory(donor, recipient, 0, 1), Is.EqualTo(SupplyActionResult.TransferPathBlocked));
                    Assert.That(donor.Inventory.ItemsAt(0), Is.EqualTo(new[] { first, second, third }));
                    Assert.That(recipient.Inventory.Count(energy.Id), Is.Zero);
                }
                finally { Object.DestroyImmediate(wall); }

                yield return null;
                Assert.That(confirm.interactable, Is.True);
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(recipient, false);
                yield return null;
                Assert.That(GameObject.Find("Inventory Quantity"), Is.Null);
                confirm.onClick.Invoke();
                Assert.That(donor.Inventory.ItemsAt(0), Is.EqualTo(new[] { first, second, third }));
                selection.SelectSingle(donor, false);
                yield return null;

                DragRecoveryToRecipient();
                Assert.That(command.TransferInventory(donor, other, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
                confirm.onClick.Invoke();
                Assert.That(donor.Inventory.At(0), Is.SameAs(second));
                Assert.That(recipient.Inventory.Count(energy.Id), Is.Zero, "A stale transfer cannot move the replacement item.");

                DragRecoveryToRecipient();
                confirm.onClick.Invoke();
                confirm.onClick.Invoke();
                Assert.That(recipient.Inventory.At(0), Is.SameAs(second));
                Assert.That(other.Inventory.ItemsAt(0), Is.EqualTo(new[] { otherStock, first }));
                Assert.That(donor.Inventory.ItemsAt(0), Is.EqualTo(new[] { third }));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }

            string donorId = donor.UnitId, recipientId = recipient.UnitId, otherId = other.UnitId;
            const string save = "Recovery transfer";
            yield return SaveGeneratorAndReturn(profile, save);
            (command, _) = ContinueGeneratorSave(profile, save);
            SkipRoamingFixture(command.ActiveEncounter);
            donor = command.SquadMembers.Single(unit => unit.UnitId == donorId);
            Assert.That(donor.Inventory.At(0).InstanceId, Is.EqualTo(third.InstanceId));
            recipient = command.SquadMembers.Single(unit => unit.UnitId == recipientId);
            other = command.SquadMembers.Single(unit => unit.UnitId == otherId);
            Assert.That(recipient.name, Is.EqualTo(other.name));
            Assert.That(recipient.Inventory.ItemsAt(0).Select(item => item.InstanceId), Is.EqualTo(new[] { second.InstanceId }));
            Assert.That(other.Inventory.ItemsAt(0).Select(item => item.InstanceId),
                Is.EquivalentTo(new[] { otherStock.InstanceId, first.InstanceId }));
        }

        [UnityTest]
        public IEnumerator RecoverySortKeepsPendingSplitAndPreservesInstancesAfterContinue()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            var unit = command.SquadMembers.Single();
            var inventory = unit.Inventory;
            var boost = new ItemInstance(InventoryCatalog.FindPickup("health-up"));
            var energy = InventoryCatalog.FindPickup("energy");
            var recovery = Enumerable.Range(0, energy.StackLimit).Select(_ => new ItemInstance(energy)).ToArray();
            Assert.That(inventory.TryStore(boost), Is.True);
            Assert.That(inventory.TryReceiveLoose(recovery), Is.True);
            Assert.That(inventory.MoveGeneral(1, 3, 1), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();

            var sortObject = GameObject.Find("Inventory Sort");
            Assert.That(sortObject, Is.Not.Null);
            var sort = sortObject.GetComponent<Button>();
            var background = InputSystem.settings.backgroundBehavior;
            var editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
                yield return null;
                DragInventoryStack("Inventory F2", "Inventory F5");
                Assert.That(GameObject.Find("Inventory Quantity"), Is.Not.Null);
                Assert.That(sort.interactable, Is.False);
                sort.onClick.Invoke();
                Assert.That(inventory.ItemsAt(1), Is.EqualTo(recovery.Skip(1)));
                Assert.That(inventory.At(3), Is.SameAs(recovery[0]));
                Click("Inventory Apply Quantity");
                Assert.That(inventory.At(4), Is.SameAs(recovery[1]));
                Assert.That(sort.interactable, Is.True);

            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }

            Click("Inventory Sort");
            Assert.That(inventory.Quantity(0), Is.EqualTo(energy.StackLimit));
            Assert.That(inventory.ItemsAt(0), Is.EquivalentTo(recovery));
            Assert.That(inventory.At(1), Is.SameAs(boost));
            Assert.That(inventory.At(3), Is.Null);
            Assert.That(inventory.At(4), Is.Null);

            yield return null;
            Click("Inventory F2");
            Assert.That(inventory.PendingUseSlot, Is.EqualTo(1));
            sort.onClick.Invoke();
            Assert.That(inventory.PendingUseSlot, Is.EqualTo(1));
            Assert.That(inventory.At(1), Is.SameAs(boost));
            Assert.That(command.CancelSelectedTreatment(), Is.True);
            Assert.That(inventory.ItemsAt(0), Is.EquivalentTo(recovery));
            Assert.That(inventory.At(1), Is.SameAs(boost));

            const string save = "Sorted recovery";
            yield return SaveGeneratorAndReturn(profile, save);
            (command, _) = ContinueGeneratorSave(profile, save);
            inventory = command.SquadMembers.Single().Inventory;
            Assert.That(inventory.ItemsAt(0).Select(item => item.InstanceId),
                Is.EquivalentTo(recovery.Select(item => item.InstanceId)));
            Assert.That(inventory.At(1).InstanceId, Is.EqualTo(boost.InstanceId));
            Assert.That(inventory.PendingUseSlot, Is.EqualTo(-1));
        }

        private static void DragRecoveryToRecipient() => DragInventoryStack("Inventory F1", "Inventory Recipient");

        private static void DragInventoryStack(string from, string to)
        {
            var source = GameObject.Find(from);
            var target = GameObject.Find(to).GetComponent<RectTransform>();
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center))
            };
            UnityEngine.EventSystems.ExecuteEvents.Execute(source, pointer, UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(source, pointer, UnityEngine.EventSystems.ExecuteEvents.endDragHandler);
        }

        [UnityTest]
        public IEnumerator Map01NeutralSupplyVisibilityFollowsTheClockAndKeepsSeparateReveal()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var member = command.SquadMembers.Single();
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
            Assert.That(member.Navigation.Agent.Warp(origin), Is.True);
            var clock = encounter.WorldTime;
            Map01WeatherTests.SetWeather(encounter, WeatherKind.Fog, 0);
            Assert.That(encounter.Weather.Sight, Is.EqualTo(-50));
            At(17.5);
            Assert.That(clock.Daylight, Is.LessThan(1));

            var direction = new[] { Vector3.right, Vector3.forward, Vector3.left, Vector3.back }.First(offset =>
                encounter.CanExploreMapPoint(origin + offset * 120) && encounter.CanExploreMapPoint(origin + offset * 80) &&
                encounter.CanExploreMapPoint(origin + offset * 45));
            var near = CrateAt(45);
            var middle = CrateAt(80);
            var far = CrateAt(120);
            Assert.That(encounter.SupplyVisibility(far), Is.EqualTo(SupplyMarkerVisibility.Normal));
            At(5.5);
            Assert.That(clock.IsNight, Is.True);
            Assert.That(encounter.SupplyVisibility(far), Is.EqualTo(SupplyMarkerVisibility.Normal));
            At(21);
            Assert.That(encounter.SupplyVisibility(middle), Is.EqualTo(SupplyMarkerVisibility.Normal));
            Assert.That(encounter.SupplyVisibility(far), Is.EqualTo(SupplyMarkerVisibility.Hidden));
            At(0);
            Assert.That(encounter.SupplyVisibility(near), Is.EqualTo(SupplyMarkerVisibility.Normal));
            Assert.That(encounter.SupplyVisibility(middle), Is.EqualTo(SupplyMarkerVisibility.Hidden));
            Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(12), permanentNight: true)), Is.True);
            Assert.That(clock.IsNight, Is.True);
            Assert.That(encounter.SupplyVisibility(near), Is.EqualTo(SupplyMarkerVisibility.Normal));
            Assert.That(encounter.SupplyVisibility(middle), Is.EqualTo(SupplyMarkerVisibility.Hidden));
            At(0);
            Map01WeatherTests.SetWeather(encounter, WeatherKind.Clear, 0);
            Assert.That(encounter.Weather.Sight, Is.EqualTo(100));
            Assert.That(encounter.SupplyVisibility(far), Is.EqualTo(SupplyMarkerVisibility.Normal));
            Map01WeatherTests.SetWeather(encounter, WeatherKind.Fog, 0);

            Click("Pause Match");
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(clock.Snapshot.cycleSeconds, Is.Zero);
            Assert.That(encounter.SupplyVisibility(middle), Is.EqualTo(SupplyMarkerVisibility.Hidden));
            Click("Resume Match");
            yield return null;
            const string name = "Night exploration";
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            Assert.That(encounter.WorldTime.Snapshot.cycleSeconds, Is.EqualTo(saved.world.cycleSeconds));
            Assert.That(encounter.SupplyVisibility(middle), Is.EqualTo(SupplyMarkerVisibility.Hidden));

            encounter.FlareVision.Add(far.Position, Time.timeAsDouble,
                new VisionSettings.FlareSettings { radius = 10, durationSeconds = 15 }, planar: true);
            Assert.That(encounter.SupplyVisibility(far), Is.EqualTo(SupplyMarkerVisibility.Normal));
            Assert.That(encounter.SupplyVisibility(middle), Is.EqualTo(SupplyMarkerVisibility.Hidden));
            Map01WeatherTests.SetWeather(encounter, WeatherKind.Clear, 0);
            var actor = command.SquadMembers.Single().GetComponent<Combatant>();
            Assert.That(actor.TryApplyInjury(Injury.Concussion, Time.timeAsDouble), Is.True);
            Assert.That(encounter.SupplyVisibility(near), Is.EqualTo(SupplyMarkerVisibility.Normal));
            Assert.That(encounter.SupplyVisibility(middle), Is.EqualTo(SupplyMarkerVisibility.Hidden));

            void At(double hour) =>
                Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(hour))), Is.True);

            SupplyCrate CrateAt(float distance) => new(origin + direction * distance,
                new ItemInstance(InventoryCatalog.FindPickup("energy")), 1);
        }

        [UnityTest]
        public IEnumerator Map01WorldTimeLightsTheActualSceneAndContinuesALegacyClock()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(command.HasEnvironmentSun, Is.True);
            Assert.That(Object.FindFirstObjectByType<RtsCameraController>().ViewCamera, Is.Not.Null);
            command.Display = new GameDisplayOptions();
            var cameraSettings = command.Display.CameraScene;
            var normalSettings = cameraSettings;
            normalSettings.daylight = SceneLightLevel.Normal;
            command.Display.SetCameraScene(normalSettings);
            command.ApplySceneLighting();
            float authoredSun = command.DiagnosticSunIntensity;
            float authoredSky = RenderSettings.ambientSkyColor.r;
            Assert.That(authoredSky, Is.GreaterThan(0));

            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var clock = encounter.WorldTime;
            var weather = encounter.Weather.Snapshot;
            var wind = encounter.Wind;
            var waves = encounter.SurvivalWaves.Snapshot;
            double elapsed = encounter.Evacuation.Elapsed;
            Click("Pause Match");
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(5))), Is.True);
            yield return null;
            Assert.That(command.DiagnosticSunIntensity, Is.EqualTo(authoredSun * .15f).Within(.001f));
            Assert.That(RenderSettings.ambientSkyColor.r, Is.EqualTo(authoredSky * .35f).Within(.001f));
            Assert.That(clock.MinuteOfDay, Is.EqualTo(300));

            clock.Advance(37.5);
            yield return null;
            Assert.That(command.DiagnosticSunIntensity, Is.EqualTo(authoredSun * .575f).Within(.001f));
            Assert.That(RenderSettings.ambientSkyColor.r, Is.EqualTo(authoredSky * .675f).Within(.001f));
            Assert.That(GameObject.Find("World Clock").GetComponent<Text>().text,
                Is.EqualTo(UiText.Get("WorldClockPermanent", UiText.Get("WorldDay"), 6, 0)));
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(clock.MinuteOfDay, Is.EqualTo(360));
            Assert.That(encounter.Weather.Snapshot.elapsed, Is.EqualTo(weather.elapsed));
            Assert.That(encounter.Wind, Is.EqualTo(wind));
            Assert.That(encounter.SurvivalWaves.Snapshot.elapsed, Is.EqualTo(waves.elapsed));
            Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(elapsed));

            var brightSettings = normalSettings;
            brightSettings.daylight = SceneLightLevel.Bright;
            command.Display.SetCameraScene(brightSettings);
            Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(7))), Is.True);
            yield return null;
            Assert.That(command.DiagnosticSunIntensity, Is.EqualTo(authoredSun * 1.25f).Within(.001f));
            Assert.That(RenderSettings.ambientSkyColor.r, Is.EqualTo(authoredSky * 1.25f).Within(.001f));
            Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(18))), Is.True);
            yield return null;
            Assert.That(command.DiagnosticSunIntensity, Is.EqualTo(authoredSun * .575f * 1.25f).Within(.001f));
            Assert.That(clock.IsNight, Is.True);
            Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(19))), Is.True);
            yield return null;
            Assert.That(command.DiagnosticSunIntensity, Is.EqualTo(authoredSun * .15f * 1.25f).Within(.001f));

            Assert.That(encounter.CaptureCheckpoint(out var legacy), Is.EqualTo(CheckpointStatus.Ok));
            const string legacyName = "Legacy evening clock";
            legacy.kind = MapMatchCheckpoint.PlayerKind;
            legacy.slotName = legacyName;
            legacy.world = new WorldTimeState(285);
            var store = new MatchCheckpointStore(Path.Combine(folder, "Manual"));
            string legacySlot = Guid.NewGuid().ToString("N");
            Assert.That(store.Write(legacySlot, legacy), Is.EqualTo(CheckpointStatus.Ok));
            string path = Path.Combine(folder, "Manual", legacySlot + ".checkpoint");
            string original = File.ReadAllText(path);
            command.Display.SetCameraScene(cameraSettings);
            Click("Resume Match");
            yield return null;

            const string modernName = "Current evening clock";
            yield return SaveGeneratorAndReturn(profile, modernName);
            (command, _) = ContinueGeneratorSave(profile, legacyName);
            encounter = command.ActiveEncounter;
            Assert.That(encounter, Is.Not.Null);
            SkipRoamingFixture(encounter);
            Assert.That(encounter.WorldTime.MinuteOfDay, Is.EqualTo(21 * 60));
            Assert.That(encounter.WorldTime.IsNight, Is.True);
            Assert.That(encounter.WorldTime.Snapshot.version, Is.EqualTo(WorldTimeState.CurrentVersion));
            Assert.That(encounter.Weather.Snapshot.elapsed, Is.EqualTo(legacy.weather.elapsed));
            Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(legacy.elapsed));
            Assert.That(File.ReadAllText(path), Is.EqualTo(original));

            yield return null;
            const string migratedName = "Migrated evening clock";
            yield return SaveGeneratorAndReturn(profile, migratedName);
            MapMatchCheckpoint converted;
            (command, converted) = ContinueGeneratorSave(profile, migratedName);
            Assert.That(converted.world.version, Is.EqualTo(WorldTimeState.CurrentVersion));
            Assert.That(command.ActiveEncounter.WorldTime.Snapshot.cycleSeconds, Is.EqualTo(converted.world.cycleSeconds));
            Assert.That(File.ReadAllText(path), Is.EqualTo(original));
        }

        [UnityTest]
        public IEnumerator Map01FieldLightPanelTracksDepletionAndIndependentRestoredStates()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 2), Is.True);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            var input = command.GetComponent<RtsInputController>();
            var definition = InventoryCatalog.FindPickup("placed-light");
            var pad = Map01Probe.CampfirePad;
            Assert.That(MapRoute.TryGround(MapRoute.Flat(pad) + Vector2.right * 7, out var secondPad), Is.True);
            var first = Place(command.SquadMembers[0], pad);
            var second = Place(command.SquadMembers[1], secondPad);
            Assert.That(first.Owner.UnitId, Is.Not.EqualTo(second.Owner.UnitId));
            Assert.That(first.EntityId, Is.Not.EqualTo(second.EntityId));

            Select(first);
            AssertStatus(first, "InstallationLightIdle");
            Click("Operate installation");
            AssertStatus(first, "InstallationLightRunning");
            first.Advance((float)first.MaximumEnergy);
            Select(first);
            Assert.That(first.LightOn, Is.False);
            Assert.That(first.Energy, Is.Zero);
            AssertStatus(first, "InstallationLightRecharging");
            Assert.That(GameObject.Find("Operate installation").GetComponent<Button>().interactable, Is.False);
            first.Advance(1);
            Select(first);
            Assert.That(GameObject.Find("Operate installation").GetComponent<Button>().interactable, Is.True);
            AssertStatus(first, "InstallationLightRecharging");

            command.GetComponent<UnitSelection>().SelectSingle(second.Owner, false);
            Select(second);
            AssertStatus(second, "InstallationLightIdle");
            var clock = command.ActiveEncounter.WorldTime;
            Assert.That(clock.TryRestore(WorldTimeState.At(WorldClock.AtHour(18) - .25)), Is.True);
            AssertClock("WorldDay");
            Click("Operate installation");
            second.Advance(.5f);
            Select(second);
            AssertStatus(second, "InstallationLightRunning", 299);
            Click("Operate installation");
            Assert.That(second.Energy, Is.EqualTo(299.5));
            Select(second);
            AssertStatus(second, "InstallationLightRecharging", 299);

            clock.Advance(.25);
            AssertClock("WorldNight");
            AssertStatus(second, "InstallationLightRecharging", 299);
            second.Advance(1);
            Select(second);
            AssertStatus(second, "InstallationLightIdle", 300);
            Click("Operate installation");
            second.Advance(25);
            Select(second);
            AssertStatus(second, "InstallationLightRunning");

            Guid firstId = first.EntityId, secondId = second.EntityId;
            string firstOwner = first.Owner.UnitId, secondOwner = second.Owner.UnitId;
            const string save = "Field light status";
            yield return SaveGeneratorAndReturn(profile, save);
            (command, _) = ContinueGeneratorSave(profile, save);
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;
            hud = Object.FindFirstObjectByType<PrototypeHud>();
            input = command.GetComponent<RtsInputController>();
            AssertClock("WorldNight");
            first = command.ActiveEncounter.Installations.Single(light => light.EntityId == firstId);
            second = command.ActiveEncounter.Installations.Single(light => light.EntityId == secondId);
            Assert.That(first.Owner.UnitId, Is.EqualTo(firstOwner));
            Assert.That(second.Owner.UnitId, Is.EqualTo(secondOwner));
            Assert.That(first.LightOn, Is.False);
            Assert.That(second.LightOn, Is.True);
            Assert.That(first.Energy, Is.InRange(1.5, 4));
            Assert.That(second.Energy, Is.InRange(273, 275));
            Select(first);
            AssertStatus(first, "InstallationLightRecharging");
            Select(second);
            AssertStatus(second, "InstallationLightRunning");
            Assert.That(GameObject.Find("Recover installation").GetComponent<Button>().interactable, Is.True);
            var itemId = second.Item.InstanceId;
            Click("Recover installation");
            command.ActiveEncounter.AdvanceInstallations(Time.timeAsDouble + 2.01, .01f);
            Assert.That(command.ActiveEncounter.Installations.Select(light => light.EntityId), Is.EqualTo(new[] { firstId }));
            Assert.That(second.Owner.Inventory.At(0).InstanceId, Is.EqualTo(itemId));

            InstalledStructure Place(SquadUnit owner, Vector3 point)
            {
                Assert.That(owner.Inventory.TryStore(new ItemInstance(definition)), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, point, Vector3.back), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                Assert.That(command.UseInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
                input.ConfirmInventoryPoint(point);
                var encounter = command.ActiveEncounter;
                encounter.AdvanceInstallations(Time.timeAsDouble + 2.01, .01f);
                return encounter.Installations.Single(light => light.Owner == owner);
            }

            void Select(InstalledStructure light)
            {
                input.SelectInstallation(light);
                hud.SendMessage("RefreshInstallationPanel");
            }

            void AssertClock(string phase)
            {
                hud.SendMessage("RefreshWorldTime");
                Assert.That(GameObject.Find("World Clock").GetComponent<Text>().text, Does.StartWith(UiText.Get(phase) + " "));
            }

            static void AssertStatus(InstalledStructure light, string key, int? shownEnergy = null)
            {
                string status = GameObject.Find("Installation status").GetComponent<Text>().text;
                Assert.That(status, Does.Contain($"MP {shownEnergy ?? Mathf.CeilToInt((float)light.Energy)}/{light.MaximumEnergy} · {UiText.Get(key)}"));
            }
        }

        [UnityTest]
        public IEnumerator MemorialOpensFromResultAndHistoryAfterContinue([Values(1, 8)] int squadSize)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.PrepareRosterProbe(command, profile, squadSize), Is.True);
            for (int index = 1; index <= Math.Min(squadSize, 3); index++)
            {
                var name = GameObject.Find("Member name " + index).GetComponent<InputField>();
                name.text = "Alex";
                name.onEndEdit.Invoke(name.text);
            }
            Click("Start combat");
            SkipRoamingFixture(command.ActiveEncounter);
            yield return null;

            const string slot = "Before the return report";
            yield return SaveGeneratorAndReturn(profile, slot);
            (command, _) = ContinueGeneratorSave(profile, slot);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;
            var evacuation = encounter.Evacuation;
            if (squadSize > 1)
            {
                evacuation.Advance(3000 - evacuation.Elapsed);
                var first = command.SquadMembers[0];
                Assert.That(first.Navigation.Agent.Warp(evacuation.VisibleSite.Value), Is.True);
                Assert.That(encounter.BoardRescue(first), Is.EqualTo(SkillResult.Applied));
            }
            evacuation.Advance(3300 - evacuation.Elapsed);
            encounter.ResolveMapEvacuation();
            yield return null;
            var match = encounter.CompletedSurvival;
            Assert.That(match.outcome, Is.EqualTo(squadSize == 1 ? EvacuationOutcome.Failed : EvacuationOutcome.Partial));
            var remaining = match.members.Where(member => member.state == EvacuationMemberState.Missing).ToArray();
            Assert.That(remaining, Has.Length.EqualTo(squadSize == 1 ? 1 : 7));
            Assert.That(GameObject.Find("Match Statistics"), Is.Null);
            decimal balance = profile.ExactExperience;
            encounter.ResolveMapEvacuation();
            Assert.That(profile.Settle(match), Is.SameAs(encounter.Settlement));

            command.Display.Toggle(HudDisplay.Memorial);
            yield return null;
            Assert.That(GameObject.Find("Open Result Memorial"), Is.Null);
            command.Display.Toggle(HudDisplay.Memorial);
            yield return null;
            Assert.That(GameObject.Find("Open Result Statistics"), Is.Not.Null);
            Click("Open Result Memorial");
            AssertShown(remaining[0]);
            Assert.That(GameObject.Find("Statistics Previous").GetComponent<Button>().interactable, Is.False);
            if (remaining.Length > 1)
            {
                Assert.That(remaining[0].name, Is.EqualTo(remaining[1].name));
                Click("Statistics Next");
                AssertShown(remaining[1]);
                for (int i = 2; i < remaining.Length; i++) Click("Statistics Next");
                Assert.That(GameObject.Find("Statistics Next").GetComponent<Button>().interactable, Is.False);
                AssertShown(remaining[^1]);
            }
            AssertCardFits();
            Click("Statistics Close");
            Click("Return to Formation");
            yield return null;
            yield return null;

            var savedProfile = TraitProfile.Decode(profile.Encode());
            Object.FindFirstObjectByType<FormationPanel>().UseTraitProfile(savedProfile);
            Click("Formation Display Options");
            foreach (var view in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                Assert.That(Map01Probe.DisplayMenuFits(view), Is.True, $"Display options at {view}");
            Click("Display Memorial");
            Click("Back from Display Options");
            Click("Open Match History");
            Assert.That(GameObject.Find("Open History Memorial"), Is.Null);
            Click("Close Match History");

            Click("Formation Display Options");
            Click("Display Memorial");
            Click("Back from Display Options");
            Click("Open Match History");
            Click("Open History Memorial");
            AssertShown(remaining[0]);
            AssertCardFits();
            Click("Statistics Close");
            Assert.That(GameObject.Find("Match History"), Is.Not.Null);
            Assert.That(savedProfile.MatchHistoryCount, Is.EqualTo(1));
            Assert.That(savedProfile.ExactExperience, Is.EqualTo(balance));

            static void AssertShown(MatchMemberRecord member)
            {
                string heading = GameObject.Find("Statistics Heading").GetComponent<Text>().text;
                string text = GameObject.Find("Statistics Text").GetComponent<Text>().text;
                Assert.That(heading, Is.EqualTo(UiText.Get("MemorialHeading", member.id,
                    SurvivalSettlementText.MemberName(member.role, member.label, member.name))));
                Assert.That(text, Does.Contain(UiText.Get("ReturnCardIdentity", member.unitId, member.id)));
                Assert.That(text, Does.Contain(UiText.Get("EvacuationStateMissing")));
                Assert.That(text, Does.Not.Contain(UiText.Get("ReturnCardDead")));
            }

            static void AssertCardFits()
            {
                Canvas.ForceUpdateCanvases();
                var card = GameObject.Find("Statistics Card").GetComponent<RectTransform>();
                var scaler = card.GetComponentInParent<CanvasScaler>();
                var reference = scaler.referenceResolution;
                var controls = card.GetComponentsInChildren<Button>().Where(button => button.gameObject.activeInHierarchy)
                    .Select(button => RectTransformUtility.CalculateRelativeRectTransformBounds(card, button.transform)).ToArray();
                foreach (var view in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                {
                    float scale = Mathf.Pow(view.x / reference.x, 1 - scaler.matchWidthOrHeight) *
                        Mathf.Pow(view.y / reference.y, scaler.matchWidthOrHeight);
                    Assert.That(card.rect.width * scale, Is.LessThanOrEqualTo(view.x), $"Width at {view}");
                    Assert.That(card.rect.height * scale, Is.LessThanOrEqualTo(view.y), $"Height at {view}");
                }
                foreach (var control in controls)
                {
                    Assert.That(control.min.x, Is.GreaterThanOrEqualTo(card.rect.xMin));
                    Assert.That(control.max.x, Is.LessThanOrEqualTo(card.rect.xMax));
                    Assert.That(control.min.y, Is.GreaterThanOrEqualTo(card.rect.yMin));
                    Assert.That(control.max.y, Is.LessThanOrEqualTo(card.rect.yMax));
                }
            }
        }

        [UnityTest]
        public IEnumerator MatchHistoryComparesTwoPersistedNoncombatResultsWithoutChangingAccount()
        {
            var profile = new TraitProfile();
            AddOlderFixture(WeatherDifficulty.Hard, "earlier", "earlier");
            AddOlderFixture(WeatherDifficulty.Normal, "earlier", "earlier");
            AddOlderFixture(WeatherDifficulty.Normal, null, Application.version);
            yield return FinishOrdinaryMatch(8);
            yield return FinishOrdinaryMatch(1);
            string original = profile.Encode();
            var decoded = TraitProfile.Decode(original);
            var formation = Object.FindFirstObjectByType<FormationPanel>();
            formation.UseTraitProfile(decoded);
            Click("Open Match History");
            Click("Compare History Record");
            Click("Compare History Record");
            Assert.That(GameObject.Find("Match Comparison"), Is.Null);
            Assert.That(TextOf("Match Comparison Selection"), Is.EqualTo(UiText.Get("CompareSameRecord")));

            Click("Older Result");
            Click("Compare History Record");
            AssertCondition("CompareComparable");
            Assert.That(TextOf("Match Comparison A"), Does.Contain("1/1").And.Contain("50:00"));
            Assert.That(TextOf("Match Comparison B"), Does.Contain("1/8").And.Contain("55:00"));
            var culture = System.Globalization.CultureInfo.GetCultureInfo(UiText.IsKorean ? "ko-KR" : "en-US");
            Assert.That(TextOf("Match Comparison B"), Does.Contain(UiText.Get("CompareHealingTotal", 80d.ToString("N1", culture)))
                .And.Contain(UiText.Get("CompareHealingPerMember", 10d.ToString("N1", culture))));
            string previousLanguage = UiText.PreferredLanguage;
            try
            {
                UiText.SetLanguage("en", persist: false);
                Assert.That(TextOf("Match Comparison Conditions"), Is.EqualTo(UiText.English("CompareComparable")));
                VerifyCardFits();
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage("ko", persist: false);
                    Assert.That(TextOf("Match Comparison Conditions"), Is.EqualTo(UiText.Format("CompareComparable", true)));
                    VerifyCardFits();
                    TestContext.WriteLine("English and Korean comparison layouts checked.");
                }
            }
            finally { UiText.SetLanguage(previousLanguage, persist: false); }
            Click("Close Match Comparison");
            Assert.That(GameObject.Find("Open History Memorial"), Is.Not.Null);

            Click("Older Result");
            Click("Compare History Record");
            AssertCondition("CompareUnknownVersion");
            Assert.That(TextOf("Match Comparison B"), Does.Contain(UiText.Get("CompareHealingTotal", UiText.Get("CompareUnknown"))));
            Click("Close Match Comparison");
            Click("Older Result");
            Click("Compare History Record");
            AssertCondition("CompareDifferentVersion");
            Click("Close Match Comparison");
            Click("Older Result");
            Click("Compare History Record");
            AssertCondition("CompareDifferentConditions");
            Click("Close Match Comparison");
            Click("Cancel Comparison Selection");
            Assert.That(GameObject.Find("Cancel Comparison Selection"), Is.Null);
            Assert.That(decoded.Encode(), Is.EqualTo(original));

            IEnumerator FinishOrdinaryMatch(int members)
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, members), Is.True);
                var encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                yield return null;
                if (members == 8)
                {
                    encounter.Statistics.Support(command.SquadMembers[0], command.SquadMembers[1], hp: 80);
                    const string slot = "Before comparison result";
                    yield return SaveGeneratorAndReturn(profile, slot);
                    var (restored, saved) = ContinueGeneratorSave(profile, slot);
                    command = restored;
                    Assert.That(saved.balanceVersion, Is.EqualTo(SurvivalMatchRecord.CurrentBalanceVersion));
                    encounter = command.ActiveEncounter;
                    SkipRoamingFixture(encounter);
                    yield return null;
                }

                encounter.Evacuation.Advance(3000 - encounter.Evacuation.Elapsed);
                var first = command.SquadMembers[0];
                Assert.That(first.Navigation.Agent.Warp(encounter.Evacuation.VisibleSite.Value), Is.True);
                Assert.That(encounter.BoardRescue(first), Is.EqualTo(SkillResult.Applied));
                if (members > 1) encounter.Evacuation.Advance(3300 - encounter.Evacuation.Elapsed);
                encounter.ResolveMapEvacuation();
                Assert.That(encounter.Settlement, Is.Not.Null);
                Assert.That(encounter.CompletedSurvival.balanceVersion, Is.EqualTo(SurvivalMatchRecord.CurrentBalanceVersion));
                Assert.That(encounter.CompletedSurvival.Extracted, Is.EqualTo(1));
                yield return null;
                Click("Return to Formation");
                yield return null;
                yield return null;
            }

            void AddOlderFixture(WeatherDifficulty difficulty, string balanceVersion, string gameVersion)
            {
                var entry = new SurvivalMatchRecord
                {
                    runId = Guid.NewGuid().ToString("N"), endedUtcTicks = DateTime.UtcNow.Ticks,
                    elapsedMilliseconds = 3300000, difficulty = difficulty, outcome = EvacuationOutcome.Failed,
                    members = new[] { new MatchMemberRecord { id = 1, role = "medic", level = 1, state = EvacuationMemberState.Missing } },
                    gameVersion = gameVersion, balanceVersion = balanceVersion
                };
                Assert.That(profile.Settle(entry), Is.Not.Null);
            }

            static string TextOf(string name) => GameObject.Find(name).GetComponent<Text>().text;

            static void AssertCondition(string key) =>
                Assert.That(TextOf("Match Comparison Conditions"), Is.EqualTo(UiText.Get(key)));

            static void VerifyCardFits()
            {
                Canvas.ForceUpdateCanvases();
                var card = GameObject.Find("Match Comparison Card").GetComponent<RectTransform>();
                var scaler = card.GetComponentInParent<CanvasScaler>();
                var reference = scaler.referenceResolution;
                foreach (var view in new[] { new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                {
                    float scale = Mathf.Pow(view.x / reference.x, 1 - scaler.matchWidthOrHeight) *
                        Mathf.Pow(view.y / reference.y, scaler.matchWidthOrHeight);
                    Assert.That(card.rect.width * scale, Is.LessThanOrEqualTo(view.x), $"Width at {view}");
                    Assert.That(card.rect.height * scale, Is.LessThanOrEqualTo(view.y), $"Height at {view}");
                }
                foreach (var label in card.GetComponentsInChildren<Text>())
                    Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height),
                        $"Text fits: {label.text}");
            }
        }

        private IEnumerator SaveGeneratorAndReturn(TraitProfile profile, string name)
        {
            Click("Pause Match");
            Click("Save and End Match Session");
            GameObject.Find("Match Slot Name").GetComponent<InputField>().text = name;
            Click("Confirm Match Save");
            yield return null;
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            yield return null;
        }

        private (UnitCommand, MapMatchCheckpoint) ContinueGeneratorSave(TraitProfile profile, string name)
        {
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(command.PlayerSaves.List(MatchSaveType.Manual, out var slots), Is.EqualTo(CheckpointStatus.Ok));
            var slot = slots.Single(row => row.Name == name);
            Assert.That(command.PlayerSaves.Read(MatchSaveType.Manual, slot.Id, false, profile, out var saved),
                Is.EqualTo(CheckpointStatus.Ok));
            Click("Match Save Browser");
            if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
            Click("Continue Slot " + Array.IndexOf(slots.ToArray(), slot));
            return (command, saved);
        }

        [UnityTest]
        public IEnumerator EngineerCompanionHudRepairsCancelsPicksUpTransfersAndContinues()
        {
            const string team = "Companion HUD work";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Unlock engineer");
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            var input = command.GetComponent<RtsInputController>();
            var point = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup("generator"))
            {
                InstallationHealth = 300,
                InstallationMaximum = 400
            };
            Assert.That(unit.Inventory.TryStore(item), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(encounter.BeginItemInstallation(actor, 0, item, point, 0, now), Is.True);
            encounter.AdvanceInstallations(now + item.Definition.Duration + .01, .01f);
            var installation = encounter.Installations.Single();

            unit.Progression.AwardExperience(100000);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, 1), Is.EqualTo(InvestmentResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            yield return new WaitForSecondsRealtime(.15f);
            Click("Skill R");
            yield return new WaitForSecondsRealtime(.15f);
            Click("Create Repair Companion");
            Click("Skill R");
            yield return new WaitForSecondsRealtime(.15f);
            Click("Create Cargo Companion");
            yield return new WaitForSecondsRealtime(.15f);
            var repair = encounter.RepairCompanions.Values.Single();
            var cargo = encounter.CargoCompanions.Values.Single();
            var skill = ClassSkills.EngineerCompanion;
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.Zero);

            Click("Support Companion Work");
            yield return new WaitForSecondsRealtime(.15f);
            if (input.SelectedRepairCompanion == null) Click("Next Companion");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(input.SelectedRepairCompanion, Is.SameAs(repair));
            Click("Choose Companion Installation");
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.AimingCompanionWork, Is.False);
            Assert.That(repair.Installation, Is.Null);

            var camera = input.CameraController.ViewCamera;
            var view = WorldPointer(camera, installation.transform.position + Vector3.up * .5f);
            Click("Choose Companion Installation");
            input.ConfirmCompanionWork(view);
            Assert.That(repair.Installation, Is.SameAs(installation), input.CompanionNotice);
            double before = installation.Health;
            double ownerMP = actor.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble, .5f);
            Assert.That(installation.Health, Is.EqualTo(before + 15.5).Within(.001));
            Assert.That(repair.Energy, Is.EqualTo(249.5).Within(.001));
            Assert.That(actor.Energy, Is.EqualTo(ownerMP));
            yield return new WaitForSecondsRealtime(.15f);
            Click("Stop Companion Repair");
            Assert.That(repair.Installation, Is.Null);
            Click("Choose Companion Installation");
            input.ConfirmCompanionWork(WorldPointer(camera, installation.transform.position + Vector3.up * .5f));
            Assert.That(repair.Installation, Is.SameAs(installation), input.CompanionNotice);

            Click("Next Companion");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(input.SelectedCargoCompanion, Is.SameAs(cargo));
            var energy = InventoryCatalog.FindPickup("energy");
            var cells = new[] { new ItemInstance(energy), new ItemInstance(energy), new ItemInstance(energy) };
            var supply = new SupplyCrate(point + Vector3.right, cells, 3.5f);
            ((List<SupplyCrate>)encounter.SupplyCrates).Insert(0, supply);
            var pointer = WorldPointer(camera, supply.Position + Vector3.up * .5f);
            Assert.That(encounter.PickSupply(camera, pointer), Is.SameAs(supply));
            input.IssueWorldMove(pointer);
            Assert.That(cargo.Inventory.Quantity(0), Is.EqualTo(3), input.CompanionNotice);
            Assert.That(unit.Inventory.At(0), Is.Null, "A cargo pickup must not be routed to the selected squad member.");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("Give Companion Slot 1").GetComponentInChildren<Text>().text,
                Does.Contain(UiText.Get(cells[0].Definition.LabelKey)));
            Click("Give Companion Slot 1");
            Assert.That(input.AimingCompanionWork, Is.True);
            Assert.That(encounter.TransferCargo(cargo, unit, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            input.ConfirmCompanionWork(WorldPointer(camera, unit.transform.position + Vector3.up));
            Assert.That(input.CompanionNotice, Is.EqualTo("InventoryTransferUnavailable"));
            Assert.That(cargo.Inventory.At(0), Is.SameAs(cells[1]));
            Assert.That(cargo.Inventory.Quantity(0), Is.EqualTo(2));

            // The displayed row still points to the former head until the HUD refreshes.
            Click("Give Companion Slot 1");
            Assert.That(input.AimingCompanionWork, Is.False);
            Assert.That(cargo.Inventory.At(0), Is.SameAs(cells[1]));
            yield return new WaitForSecondsRealtime(.15f);
            Click("Give Companion Slot 1");
            input.ConfirmCompanionWork(WorldPointer(camera, unit.transform.position + Vector3.up));
            Assert.That(cargo.Inventory.Quantity(0), Is.EqualTo(1), input.CompanionNotice);
            Assert.That(unit.Inventory.ItemsAt(0).Select(value => value.InstanceId),
                Is.EqualTo(cells.Take(2).Select(value => value.InstanceId)));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.Zero);
            var repairId = repair.Id;
            var cargoId = cargo.Id;
            var installationId = installation.EntityId;

            yield return SaveGeneratorAndReturn(profile, team);
            (command, _) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            Assert.That(encounter.RepairCompanions[repairId].Installation.EntityId, Is.EqualTo(installationId));
            Assert.That(encounter.CargoCompanions[cargoId].Inventory.At(0).InstanceId, Is.EqualTo(cells[2].InstanceId));
            Assert.That(command.SquadMembers.Single().SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.Zero);

            static Vector2 WorldPointer(Camera camera, Vector3 target)
            {
                camera.transform.SetPositionAndRotation(target + Vector3.up * 130, Quaternion.Euler(90, 0, 0));
                Physics.SyncTransforms();
                return camera.WorldToScreenPoint(target);
            }
        }

        [UnityTest]
        public IEnumerator EngineerRChoosesSupportThroughHudAndPersistsCharges()
        {
            const string team = "Engineer R support";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Unlock engineer");
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var unit = command.SquadMembers.Single();
            var actor = unit.GetComponent<Combatant>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            var input = command.GetComponent<RtsInputController>();
            var skill = ClassSkills.EngineerCompanion;
            Assert.That(command.ActiveDefinition(GrowthSkill.R), Is.SameAs(skill));
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Locked));

            unit.Progression.AwardExperience(100000);
            InvestR();
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(1));
            var initial = unit.SkillOrders.Read(skill, Time.timeAsDouble);
            Assert.That((initial.Charges, initial.Maximum, initial.Energy), Is.EqualTo((2, 2, 40)));
            double energy = actor.Energy;
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.ChoosingEngineerCompanion, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(input.ChoosingEngineerCompanion, Is.False);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(encounter.RepairCompanions, Is.Empty);
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(2));

            yield return new WaitForSecondsRealtime(.15f);
            Click("Skill R");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(GameObject.Find("Support Companion Counts").GetComponent<Text>().text,
                Is.EqualTo(UiText.Get("SkillCompanionCounts", 0, 1, 2, 2, 40)));
            energy = actor.Energy;
            Click("Create Repair Companion");
            var repair = encounter.RepairCompanions.Values.Single();
            Assert.That(repair.Energy, Is.EqualTo(250));
            Assert.That(actor.Energy, Is.EqualTo(energy - 40));
            var recharge = unit.SkillOrders.Read(skill, Time.timeAsDouble);
            Assert.That((recharge.Charges, recharge.Maximum), Is.EqualTo((1, 2)));
            Assert.That(recharge.Seconds, Is.EqualTo(30d).Within(.001));
            input.ChooseEngineerCompanion(EngineerCompanionRole.Repair);
            Assert.That(encounter.RepairCompanions.Count, Is.EqualTo(1));

            Click("Skill R");
            yield return new WaitForSecondsRealtime(.15f);
            energy = actor.Energy;
            Click("Create Cargo Companion");
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(1));

            InvestR();
            Assert.That(unit.Progression.SkillRank(GrowthSkill.R), Is.EqualTo(2));
            Click("Skill R");
            yield return new WaitForSecondsRealtime(.15f);
            energy = actor.Energy;
            Click("Create Cargo Companion");
            var cargo = encounter.CargoCompanions.Values.Single();
            Assert.That(actor.Energy, Is.EqualTo(energy - 40));
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.Zero);
            var cargoId = cargo.Id;
            var repairId = repair.Id;

            yield return SaveGeneratorAndReturn(profile, team);
            (command, _) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            actor = unit.GetComponent<Combatant>();
            input = command.GetComponent<RtsInputController>();
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            Assert.That(encounter.RepairCompanions[repairId].Energy, Is.EqualTo(250));
            Assert.That(encounter.CargoCompanions[cargoId].Owner, Is.SameAs(unit));
            double now = Time.timeAsDouble;
            var resumed = unit.SkillOrders.Read(skill, now);
            Assert.That(resumed.Charges, Is.Zero);
            Assert.That(resumed.Seconds, Is.InRange(29d, 30d));
            Assert.That(unit.SkillOrders.Read(skill, now + resumed.Seconds - .001).Charges, Is.Zero);
            Assert.That(unit.SkillOrders.Read(skill, now + resumed.Seconds + .001).Charges, Is.EqualTo(1));
            Assert.That(unit.SkillOrders.Read(skill, now + resumed.Seconds + 30.001).Charges, Is.EqualTo(2));
            Assert.That(encounter.RemoveCargoCompanion(cargoId), Is.True);
            Assert.That(encounter.SupportCompanionPopulation(unit), Is.EqualTo((1, 0, 2)));
            Assert.That(actor.TrySpendEnergy(actor.Energy - 39), Is.True);
            yield return null;
            input.PressSkill(GrowthSkill.R, append: false);
            Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Energy));
            Assert.That(input.ChoosingEngineerCompanion, Is.False);
            Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Charges, Is.EqualTo(2));
            Assert.That(encounter.CargoCompanions, Is.Empty);

            void InvestR()
            {
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Click("Invest R");
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator EngineerCargoStoresAndDropsStableItemsAfterContinue()
        {
            const string team = "Engineer cargo";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Unlock engineer");
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var unit = command.SquadMembers.Single();
            var position = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, position, Vector3.back), Is.True);
            unit.Progression.AwardExperience(100000);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            var cargo = encounter.RegisterCargoCompanion(unit, position);
            Assert.That(cargo, Is.Not.Null);
            Assert.That(cargo.Health, Is.EqualTo(300));
            Assert.That(cargo.Inventory.Capacity, Is.EqualTo(2));
            Assert.That(encounter.RegisterRepairCompanion(unit, position, 0), Is.Null);
            for (int rank = 1; rank < 4; rank++)
                Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, rank), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(encounter.RegisterCargoCompanion(unit, position), Is.Not.Null);
            Assert.That(encounter.RegisterCargoCompanion(unit, position), Is.Null);
            Assert.That(encounter.RegisterRepairCompanion(unit, position, 0), Is.Not.Null);
            Assert.That(encounter.RegisterRepairCompanion(unit, position, 0), Is.Not.Null);

            var energy = InventoryCatalog.FindPickup("energy");
            var cells = Enumerable.Range(0, energy.StackLimit).Select(_ => new ItemInstance(energy)).ToArray();
            var bundle = new SupplyCrate(position, cells, 12);
            var armor = new ItemInstance(InventoryCatalog.Light);
            var armorCrate = new SupplyCrate(position, armor, 3.5f);
            var overflow = new SupplyCrate(position, new[] { new ItemInstance(energy) }, 3.5f);
            ((List<SupplyCrate>)encounter.SupplyCrates).AddRange(new[] { bundle, armorCrate, overflow });
            cargo.transform.position = position + Vector3.right * 9.25f;
            Assert.That(encounter.CompleteCargoPickup(cargo, bundle, bundle.Revision), Is.EqualTo(SupplyActionResult.NoCrateInRange));
            Assert.That(encounter.TransferCargo(cargo, unit, 0, 1), Is.EqualTo(SupplyActionResult.TransferTooFar));
            cargo.transform.position = position;
            Assert.That(encounter.CompleteCargoPickup(cargo, bundle, bundle.Revision + 1), Is.EqualTo(SupplyActionResult.EmptyCrate));
            Assert.That(encounter.CompleteCargoPickup(cargo, bundle, bundle.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(encounter.CompleteCargoPickup(cargo, armorCrate, armorCrate.Revision), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(encounter.CompleteCargoPickup(cargo, overflow, overflow.Revision), Is.EqualTo(SupplyActionResult.InventoryFull));
            Assert.That(overflow.IsEmpty, Is.False);
            Assert.That(cargo.Inventory.ItemsAt(0), Is.EqualTo(cells));
            Assert.That(cargo.Inventory.At(1), Is.SameAs(armor));
            Assert.That(cargo.Inventory.HasEquipmentSlots, Is.False);

            var id = cargo.Id;
            var armorId = armor.InstanceId;
            var cellIds = cells.Select(cell => cell.InstanceId).ToArray();
            yield return SaveGeneratorAndReturn(profile, team);
            (command, _) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            unit = command.SquadMembers.Single();
            cargo = encounter.CargoCompanions[id];
            Assert.That(cargo.Owner, Is.SameAs(unit));
            Assert.That(encounter.RepairCompanions.Count + encounter.CargoCompanions.Count, Is.EqualTo(4));
            Assert.That(cargo.Inventory.At(1).InstanceId, Is.EqualTo(armorId));
            Assert.That(cargo.Inventory.ItemsAt(0).Select(cell => cell.InstanceId), Is.EqualTo(cellIds));
            Assert.That(encounter.TransferCargo(cargo, unit, 0, 1), Is.EqualTo(SupplyActionResult.ItemsTransferred));
            Assert.That(unit.Inventory.At(0).InstanceId, Is.EqualTo(cellIds[0]));
            Assert.That(encounter.RemoveCargoCompanion(id), Is.True);
            Assert.That(encounter.RemoveCargoCompanion(id), Is.False);
            Assert.That(encounter.RegisterCargoCompanion(unit, position), Is.Not.Null);

            yield return null; // The continue path rebuilds the pause button on the next frame.
            const string dropped = "Engineer cargo dropped";
            yield return SaveGeneratorAndReturn(profile, dropped);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, dropped);
            var droppedIds = saved.entities.supplies.Where(row => row.source == SupplySource.Dropped)
                .SelectMany(row => row.items).Select(item => item.id);
            Assert.That(droppedIds, Is.EquivalentTo(cellIds.Skip(1).Append(armorId).Select(item => item.ToString("N"))));
            Assert.That(command.ActiveEncounter.CargoCompanions.ContainsKey(id), Is.False);
        }

        [UnityTest]
        public IEnumerator EngineerRepairCompanionsRespectLimitsAndResumeNeutralSupport()
        {
            const string team = "Repair companions";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = team;
            Click("Unlock engineer");
            Click("Add Engineer (4 max)");
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var unit = command.SquadMembers[0];
            var partner = command.SquadMembers[1];
            var actor = unit.GetComponent<Combatant>();
            var point = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
            var item = new ItemInstance(InventoryCatalog.FindPickup("generator"))
            {
                InstallationHealth = 300,
                InstallationMaximum = 400
            };
            Assert.That(unit.Inventory.TryStore(item), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(encounter.BeginItemInstallation(actor, 0, item, point, 0, now), Is.True);
            encounter.AdvanceInstallations(now + item.Definition.Duration + .01, .01f);
            var generator = encounter.Installations.Single();
            var atBoundary = point + Vector3.right * 30;
            Assert.That(encounter.RegisterRepairCompanion(unit, atBoundary, 2), Is.Null);
            unit.Progression.AwardExperience(100000);
            partner.Progression.AwardExperience(100000);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(partner.Progression.InvestSkill(GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));

            var companion = encounter.RegisterRepairCompanion(unit, atBoundary, 2);
            Assert.That(companion, Is.Not.Null);
            Assert.That(companion.Health, Is.EqualTo(200));
            Assert.That(RepairCompanion.MaximumEnergy, Is.EqualTo(250));
            Assert.That(encounter.RegisterRepairCompanion(unit, point, 1), Is.Null);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, 1), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, 2), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.R, 3), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(encounter.RegisterRepairCompanion(unit, point, 251), Is.Null);
            var distant = encounter.RegisterRepairCompanion(unit, atBoundary + Vector3.right, 1);
            Assert.That(distant, Is.Not.Null);
            Assert.That(encounter.RegisterRepairCompanion(unit, point, 1), Is.Null);
            var other = encounter.RegisterRepairCompanion(partner, point, 1);
            Assert.That(other, Is.Not.Null);
            Assert.That(encounter.BeginCompanionRepair(distant, generator), Is.False);
            Assert.That(distant.Energy, Is.EqualTo(1));
            Assert.That(encounter.BeginCompanionRepair(companion, generator), Is.True);

            double initialHealth = generator.Health;
            double ownerEnergy = actor.Energy;
            encounter.AdvanceInstallations(now, 1);
            Assert.That(generator.Health, Is.EqualTo(initialHealth + 31).Within(.001)); // Includes ordinary regeneration.
            Assert.That(companion.Energy, Is.EqualTo(1).Within(.001));
            Assert.That(actor.Energy, Is.EqualTo(ownerEnergy));
            string companionId = companion.Id;
            string distantId = distant.Id;
            string ownerId = unit.UnitId;
            var generatorId = generator.EntityId;
            yield return SaveGeneratorAndReturn(profile, team);

            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, team);
            encounter = command.ActiveEncounter;
            Assert.That(encounter.RepairCompanions.Count, Is.EqualTo(3));
            Assert.That(encounter.RepairCompanions.Keys, Is.EquivalentTo(
                saved.entities.repairCompanions.Select(row => row.id)));
            companion = encounter.RepairCompanions[companionId];
            unit = command.SquadMembers[0];
            generator = encounter.Installations.Single();
            Assert.That(companion.Owner.UnitId, Is.EqualTo(ownerId));
            Assert.That(companion.Installation, Is.SameAs(generator));
            Assert.That(generator.EntityId, Is.EqualTo(generatorId));
            Assert.That(companion.Energy, Is.EqualTo(1).Within(.001));
            Assert.That(companion.transform.position, Is.EqualTo(atBoundary));
            double beforeResume = generator.Health;
            encounter.AdvanceInstallations(Time.timeAsDouble, 1);
            Assert.That(generator.Health, Is.EqualTo(beforeResume + 31).Within(.001));
            Assert.That(companion.Energy, Is.Zero);
            Assert.That(companion.Installation, Is.Null);
            Assert.That(encounter.BeginCompanionRepair(companion, generator), Is.False);
            encounter.AdvanceInstallations(Time.timeAsDouble, 1);
            Assert.That(companion.Energy, Is.EqualTo(1.5).Within(.001));
            Assert.That(generator.Health, Is.EqualTo(beforeResume + 32).Within(.001));
            encounter.AdvanceInstallations(Time.timeAsDouble, 200);
            Assert.That(companion.Energy, Is.EqualTo(250));
            Assert.That(encounter.RemoveRepairCompanion(distantId), Is.True);
            Assert.That(encounter.RemoveRepairCompanion(distantId), Is.False);
            Assert.That(encounter.RegisterRepairCompanion(unit, point, 0), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator EngineerSupportRepairContinuesFromMatchSave(
            [Values("generator", EquipmentContent.OccupiedStationId)] string definitionId)
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile(1000);
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Installation repair";
            Click("Unlock engineer");
            Click("Add Engineer (4 max)");
            Click("Leader 1");
            Click("Start combat");
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var actor = encounter.SquadCombatants.Single();
            var unit = actor.InstallationOwner;
            var point = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
            var definition = InventoryCatalog.FindPickup(definitionId);
            var item = new ItemInstance(definition)
            {
                InstallationHealth = definition.Magnitude - 100,
                InstallationMaximum = definition.Magnitude
            };
            Assert.That(unit.Inventory.TryStore(item), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(encounter.BeginItemInstallation(actor, 0, item, point, 0, now), Is.True);
            encounter.AdvanceInstallations(now + item.Definition.Duration + .01, .01f);
            var structure = encounter.Installations.Single();
            var entityId = structure.EntityId;
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            command.ToggleAuxiliarySkills();
            var repair = command.ActiveDefinition(GrowthSkill.W);
            var target = new SkillTarget(structure.transform.position, structure: structure);
            Assert.That(repair, Is.SameAs(ClassSkills.InstallationRepair));
            Assert.That(command.UseSkill(unit, repair, target, append: false), Is.EqualTo(SkillResult.Locked));
            unit.Progression.AwardExperience(450);
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(command.UseSkill(unit, repair, target, append: false), Is.EqualTo(SkillResult.Applied));
            double beforeSave = structure.Health;
            double energy = actor.Energy;
            encounter.AdvanceInstallations(now, .5f);
            Assert.That(structure.Health, Is.EqualTo(beforeSave + 25.5).Within(.001));
            Assert.That(actor.Energy, Is.EqualTo(energy - .5).Within(.001));
            Assert.That(command.PlayerSaves.Save(encounter, MatchSaveType.Recovery, "Repair recovery"),
                Is.EqualTo(CheckpointStatus.Ok));

            string name = "Engineer support repair " + definitionId;
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            actor = encounter.SquadCombatants.Single();
            structure = encounter.Installations.Single();
            var row = saved.installationOrders.Single();
            Assert.That(row.repair && !row.recover, Is.True);
            Assert.That(row.reference, Is.EqualTo(entityId.ToString("N")));
            Assert.That(row.unit, Is.EqualTo(actor.InstallationOwner.UnitId));
            Assert.That(structure.EntityId, Is.EqualTo(entityId));
            Assert.That(structure.Item.InstanceId, Is.EqualTo(item.InstanceId));
            Assert.That(encounter.InstallationActionLabel(actor), Is.EqualTo("InstallationRepairing"));
            double beforeResume = structure.Health;
            energy = actor.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble, .5f);
            Assert.That(structure.Health, Is.EqualTo(beforeResume + 25.5).Within(.001));
            Assert.That(actor.Energy, Is.EqualTo(energy - .5).Within(.001));

            yield return null; // Continue suppresses world input during the deployment frame.
            Assert.That(command.AcceptsWorldInput, Is.True);
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Assert.That(encounter.InstallationActionLabel(actor), Is.Null);
            double afterCancel = structure.Health;
            energy = actor.Energy;
            encounter.AdvanceInstallations(Time.timeAsDouble, .5f);
            Assert.That(structure.Health, Is.EqualTo(afterCancel + .5).Within(.001));
            Assert.That(actor.Energy, Is.EqualTo(energy));
        }

        [UnityTest]
        public IEnumerator HiveSummonFixtureKeepsExtraCreaturesSeparateAndRestoresOnce()
        {
            const string name = "Hive summons explicit plan";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var (wave, _) = SpawnRegularWaveFixture(command, "hive-mother");
            var owner = encounter.Actors.First(creature => creature.Alive && creature.SpawnWave == wave &&
                creature.Monster.Id == "hive-mother");
            foreach (var creature in encounter.Actors) creature.SetOrder(Order.Stop);
            var ownerId = owner.WorldEntityId;
            Assert.That(owner.HiveSummonDueAt.Value - Time.timeAsDouble, Is.InRange(59d, 60d));
            Assert.That(owner.Monster.SummonCount, Is.EqualTo(100));
            Assert.That(owner.Monster.SummonInterval, Is.EqualTo(60));
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var firstPoint), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1030, -1200), out var secondPoint), Is.True);
            var agent = owner.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(firstPoint), Is.True);
            double firstDue = owner.HiveSummonDueAt.Value;
            Assert.That(encounter.TryPlanHiveSummonPositions(owner, firstDue - .01, out _), Is.False);
            Assert.That(encounter.TryPlanHiveSummonPositions(owner, firstDue, out var firstPlan), Is.True);
            VerifyPlan(firstPlan);
            Assert.That(agent.Warp(secondPoint), Is.True);
            Assert.That(encounter.TryPlanHiveSummonPositions(owner, firstDue, out var movedPlan), Is.True);
            VerifyPlan(movedPlan);
            Assert.That(movedPlan, Is.Not.EqualTo(firstPlan));
            Assert.That(encounter.CreatureLives.ActiveHiveSummons, Is.Zero);

            const string pendingName = "Hive summons pending";
            yield return SaveGeneratorAndReturn(profile, pendingName);
            MapMatchCheckpoint pending;
            (command, pending) = ContinueGeneratorSave(profile, pendingName);
            yield return null;
            encounter = command.ActiveEncounter;
            owner = encounter.Actors.Single(creature => creature.WorldEntityId == ownerId);
            var pendingOwner = pending.entities.monsters.Single(row => row.id == ownerId.ToString("N"));
            Assert.That(pendingOwner.hiveSummonArmed, Is.True);
            Assert.That(pendingOwner.hiveSummonRemaining, Is.InRange(59d, 60d));
            double now = owner.HiveSummonDueAt.Value;
            Assert.That(encounter.TryPlanHiveSummonPositions(owner, now - .01, out _), Is.False);
            Assert.That(encounter.TryPlanHiveSummonPositions(owner, now, out var restoredPlan), Is.True);
            VerifyPlan(restoredPlan);
            for (int i = 0; i < restoredPlan.Length; i++)
                Assert.That(Vector3.Distance(restoredPlan[i], movedPlan[i]), Is.LessThan(.01f));

            // Synthetic roster for the fixture. The game does not supply a default roster.
            var placement = Enumerable.Range(0, 100).Select(i => i < 50 ? "mutant-hound" : "infected-enhanced").ToArray();
            var invalidPlan = placement.ToArray();
            invalidPlan[^1] = "hive-mother";
            now = Time.timeAsDouble;
            owner.HiveSummonDueAt = now;

            var planned = encounter.SurvivalWaves.Planned;
            var generated = encounter.SurvivalWaves.Generated;
            var active = encounter.SurvivalWaves.Active;
            long penaltyCount = encounter.CountActiveForSilence();
            encounter.ReadDiagnosticPopulation(out _, out int population, out _);
            Assert.That(encounter.TryFulfillHiveSummon(owner, now, null), Is.False);
            Assert.That(encounter.TryFulfillHiveSummon(owner, now - .01, placement), Is.False);
            Assert.That(encounter.TryFulfillHiveSummon(owner, now, invalidPlan), Is.False);
            Assert.That(encounter.CreatureLives.ActiveHiveSummons, Is.Zero);
            Assert.That(encounter.TryFulfillHiveSummon(owner, now, placement), Is.True);
            Assert.That(encounter.TryFulfillHiveSummon(owner, now, placement), Is.False);
            var children = QuietChildren();
            Assert.That(children.Length, Is.EqualTo(100));
            Assert.That(children.All(creature => creature.MonsterGrade == 2 && creature.SpawnWave == 0), Is.True);
            Assert.That(children.Select(creature => creature.WorldEntityId).Distinct().Count(), Is.EqualTo(100));
            Assert.That(encounter.CreatureLives.ActiveHiveSummons, Is.EqualTo(100));
            Assert.That(encounter.CountActiveForSilence(), Is.EqualTo(penaltyCount + 100));
            encounter.ReadDiagnosticPopulation(out _, out int withSummons, out _);
            Assert.That(withSummons, Is.EqualTo(population + 100));
            Assert.That(encounter.SurvivalWaves.Planned, Is.EqualTo(planned));
            Assert.That(encounter.SurvivalWaves.Generated, Is.EqualTo(generated));
            Assert.That(encounter.SurvivalWaves.Active, Is.EqualTo(active));

            for (int i = 0; i < children.Length; i++)
                Assert.That(restoredPlan.Any(point => Vector3.Distance(point, children[i].transform.position) < .01f), Is.True);

            var removed = children[0];
            var removedId = removed.WorldEntityId;
            removed.ReceiveDirectHealthDamage(removed.Maximum, origin: MatchDamageOrigin.Status);
            var livingIds = children.Skip(1).Select(creature => creature.WorldEntityId).ToArray();
            Assert.That(encounter.CreatureLives.Contains(removedId), Is.False);
            Assert.That(encounter.CreatureLives.ActiveHiveSummons, Is.EqualTo(99));
            Assert.That(encounter.CountActiveForSilence(), Is.EqualTo(penaltyCount + 99));
            Assert.That(encounter.SurvivalWaves.Active, Is.EqualTo(active));

            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            owner = encounter.Actors.Single(creature => creature.WorldEntityId == ownerId);
            Assert.That(QuietChildren().Select(creature => creature.WorldEntityId), Is.EquivalentTo(livingIds));
            Assert.That(encounter.CreatureLives.ActiveHiveSummons, Is.EqualTo(99));
            Assert.That(encounter.CountActiveForSilence(), Is.EqualTo(penaltyCount + 99));
            Assert.That(saved.entities.monsters.Count(row => row.source == MonsterSpawnSource.HiveSummon), Is.EqualTo(99));
            var savedOwner = saved.entities.monsters.Single(row => row.id == ownerId.ToString("N"));
            Assert.That(savedOwner.hiveSummonRemaining, Is.InRange(59d, 60d));
            Assert.That(owner.HiveSummonDueAt.Value - Time.timeAsDouble,
                Is.EqualTo(savedOwner.hiveSummonRemaining).Within(.001));

            double due = owner.HiveSummonDueAt.Value;
            Assert.That(encounter.TryFulfillHiveSummon(owner, due - .01, placement), Is.False);
            Assert.That(encounter.TryFulfillHiveSummon(owner, due, placement), Is.True);
            Assert.That(QuietChildren().Length, Is.EqualTo(199));
            Assert.That(owner.HiveSummonDueAt, Is.EqualTo(due + 60));
            owner.ReceiveDirectHealthDamage(owner.Maximum, origin: MatchDamageOrigin.Status);
            Assert.That(encounter.TryFulfillHiveSummon(owner, due + 60, placement), Is.False);
            Assert.That(encounter.TryPlanHiveSummonPositions(owner, due + 60, out _), Is.False);
            Assert.That(encounter.CreatureLives.ActiveHiveSummons, Is.EqualTo(199));
            Assert.That(encounter.CaptureCheckpoint(out var afterOwnerRemoval), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(afterOwnerRemoval.entities.monsters.Count(row => row.source == MonsterSpawnSource.HiveSummon), Is.EqualTo(199));

            void VerifyPlan(Vector3[] points)
            {
                Assert.That(points, Has.Length.EqualTo(100));
                Assert.That(points.Distinct().Count(), Is.EqualTo(100));
                foreach (var point in points)
                    Assert.That(Vector3.Distance(point, owner.transform.position), Is.LessThanOrEqualTo(Encounter.HiveSummonRadius));
            }

            Combatant[] QuietChildren()
            {
                var children = encounter.Actors.Where(creature => creature.Alive && creature.HiveSummonOwnerId == ownerId).ToArray();
                foreach (var child in children) child.SetOrder(Order.Stop);
                return children;
            }
        }

        [UnityTest]
        public IEnumerator FlyingExperimentSuspendsOnlyInventoryIlluminationAndPreservesExpiry()
        {
            const string name = "Inventory illumination status";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var unit = command.SquadMembers.Single();
            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, pad, Vector3.forward), Is.True);
            var lampItem = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            Assert.That(unit.Inventory.TryStore(lampItem), Is.True);
            double now = Time.timeAsDouble;
            Assert.That(encounter.BeginItemInstallation(unit.GetComponent<Combatant>(), 0, lampItem, pad, 0, now), Is.True);
            encounter.AdvanceInstallations(now + lampItem.Definition.Duration + .01, .01f);
            var lamp = encounter.Installations.Single();
            lamp.ToggleLight();
            var lit = lamp.transform.position + lamp.transform.forward * 20;
            Assert.That(lamp.Illuminates(lit), Is.True);

            var (wave, _) = SpawnRegularWaveFixture(command, "flying-experiment");
            var sources = encounter.Actors.Where(creature => creature.Alive && creature.SpawnWave == wave &&
                creature.Monster.Id == "flying-experiment").ToArray();
            Assert.That(sources.Length, Is.EqualTo(2));
            var first = sources[0];
            var second = sources[1];
            Assert.That(MapRoute.TryGround(new Vector2(-1050, -600), out var center), Is.True);
            MoveAnchor(first, lit);
            MoveAnchor(second, center + Vector3.right * 100.25f);
            Assert.That(lamp.Illuminates(lit), Is.True);
            Assert.That(encounter.CanExploreMapPoint(lit), Is.True);

            var flare = InventoryCatalog.FindPickup("flare");
            var tool = InventoryCatalog.FindPickup("flare-tool");
            Assert.That(encounter.PlaceInventoryLight(center, center, flare), Is.True);
            Assert.That(encounter.PlaceInventoryLight(center, center, tool), Is.True);
            var flares = encounter.FlareVision;
            var areas = flares.Areas.ToArray();
            Assert.That(areas.Select(area => area.Source), Is.All.EqualTo(RevealSource.InventoryIllumination));
            Assert.That(flares.Covers(center, Time.timeAsDouble), Is.True);
            MoveAnchor(first, center + Vector3.right * 100);
            Assert.That(flares.Covers(center, Time.timeAsDouble), Is.False);
            Assert.That(flares.IsActive(areas[0], Time.timeAsDouble), Is.False);
            Assert.That(flares.IsActive(areas[1], Time.timeAsDouble), Is.False);
            Assert.That(flares.Areas.Count, Is.EqualTo(2));

            Assert.That(encounter.PlaceTrainingFlare(center, 100, 30), Is.True);
            Assert.That(flares.Covers(center, Time.timeAsDouble), Is.True);
            flares.Remove(flares.Areas.Single(area => area.Source == RevealSource.General).Id);
            MoveAnchor(second, center + Vector3.left * 95);
            MoveAnchor(first, center + Vector3.right * 100.25f);
            Assert.That(flares.Covers(center, Time.timeAsDouble), Is.False);

            var firstId = first.WorldEntityId;
            var secondId = second.WorldEntityId;
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            flares = encounter.FlareVision;
            first = encounter.Actors.Single(creature => creature.WorldEntityId == firstId);
            second = encounter.Actors.Single(creature => creature.WorldEntityId == secondId);
            Assert.That(flares.Areas.Select(area => area.Id), Is.EquivalentTo(areas.Select(area => area.Id)));
            Assert.That(flares.Covers(center, Time.timeAsDouble), Is.False);
            foreach (var area in flares.Areas)
            {
                var row = saved.entities.flares.Single(item => item.id == area.Id.ToString("N"));
                Assert.That(row.source, Is.EqualTo(RevealSource.InventoryIllumination));
                Assert.That(area.ExpiresAt - Time.timeAsDouble, Is.EqualTo(row.remaining).Within(.001));
            }

            MoveAnchor(first, center + Vector3.right * 95);
            second.ReceiveDirectHealthDamage(second.CurrentHealth, origin: MatchDamageOrigin.Status);
            Assert.That(flares.Covers(center, Time.timeAsDouble), Is.False);
            MoveAnchor(first, center + Vector3.right * 100.25f);
            Assert.That(flares.Covers(center, Time.timeAsDouble), Is.True);
            var shorter = flares.Areas.OrderBy(area => area.ExpiresAt).First();
            Assert.That(flares.IsActive(shorter, shorter.ExpiresAt), Is.False);
            Assert.That(flares.Covers(center, shorter.ExpiresAt), Is.True);
            MoveAnchor(first, center + Vector3.right * 100);
            flares.RemoveExpired(shorter.ExpiresAt);
            MoveAnchor(first, center + Vector3.right * 100.25f);
            Assert.That(flares.Areas.Count, Is.EqualTo(1));
            Assert.That(flares.Areas.Single().Id, Is.Not.EqualTo(shorter.Id));

            static void MoveAnchor(Combatant creature, Vector3 point)
            {
                var movement = creature.GetComponent<CreatureNavigation>();
                var state = movement.Snapshot;
                state.anchor = point;
                movement.RestoreDirectMovement(state);
            }
        }

        [UnityTest]
        public IEnumerator CreeperPresentationConcealsAfterIdleClearsOnActivityAndContinues()
        {
            const string name = "Creeper visibility";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var point), Is.True);
            var ally = command.SquadMembers.Single();
            Assert.That(ally.Navigation.Agent.Warp(point), Is.True);
            Assert.That(MapRoute.TryGround(new Vector2(-1040, -1200), out var creaturePoint), Is.True);
            var creeper = encounter.SpawnMonster(creaturePoint, "creeper");
            Assert.That(creeper, Is.Not.Null);
            creeper.SetOrder(Order.Stop);
            var renderer = creeper.GetComponentInChildren<Renderer>();
            Assert.That(renderer, Is.Not.Null);
            yield return new WaitForSeconds(2.5f);
            Assert.That(encounter.IsSpotted(creeper), Is.True);
            Assert.That(encounter.IsCreaturePresented(creeper), Is.True);
            Assert.That(creeper.CreatureConcealed, Is.False);
            Assert.That(renderer.forceRenderingOff, Is.False);

            yield return new WaitForSeconds(.65f);
            Assert.That(creeper.CreatureConcealed, Is.True);
            Assert.That(encounter.IsSpotted(creeper), Is.True);
            Assert.That(encounter.IsCreaturePresented(creeper), Is.False);
            Assert.That(renderer.forceRenderingOff, Is.True);
            creeper.ReceiveDirectHealthDamage(0, origin: MatchDamageOrigin.Status);
            Assert.That(creeper.CreatureConcealed, Is.True);

            var id = creeper.WorldEntityId;
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            creeper = encounter.Actors.Single(actor => actor.WorldEntityId == id);
            renderer = creeper.GetComponentInChildren<Renderer>();
            var row = saved.entities.monsters.Single(actor => actor.id == id.ToString("N"));
            Assert.That(row.creatureIdleSeconds, Is.EqualTo(3));
            Assert.That(creeper.CreatureConcealed, Is.True);
            Assert.That(renderer.forceRenderingOff, Is.True);
            row.creatureIdleSeconds = 3.01;
            Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            row.creatureIdleSeconds = 3;

            creeper.SetOrder(Order.Move);
            Assert.That(creeper.CreatureConcealed, Is.False);
            Assert.That(encounter.IsCreaturePresented(creeper), Is.True);
            Assert.That(renderer.forceRenderingOff, Is.False);
            creeper.SetOrder(Order.Stop);
            yield return new WaitForSeconds(3.15f);
            Assert.That(creeper.CreatureConcealed, Is.True);
            creeper.ReceiveDirectHealthDamage(10, origin: MatchDamageOrigin.Status);
            Assert.That(creeper.CreatureConcealed, Is.False);
            Assert.That(encounter.IsCreaturePresented(creeper), Is.True);
            Assert.That(renderer.forceRenderingOff, Is.False);

            Assert.That(MapRoute.TryGround(new Vector2(-1050, -600), out var distant), Is.True);
            Assert.That(command.SquadMembers.Single().Navigation.Agent.Warp(distant), Is.True);
            yield return new WaitForSeconds(.25f);
            Assert.That(creeper.CreatureConcealed, Is.False);
            Assert.That(encounter.IsCreaturePresented(creeper), Is.False);
            Assert.That(renderer.forceRenderingOff, Is.True);
        }

        [UnityTest]
        public IEnumerator MonsterDefeatAreasOccurOnceAndRestoreOnlyLiveFields()
        {
            const string name = "Monster defeat fields";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var pulses = new List<MonsterDefeatArea>();
            encounter.MonsterDefeatPulse += pulses.Add;
            var disabled = SpawnStill("contaminated-mutant", -1050);
            disabled.gameObject.SetActive(false);
            Assert.That(encounter.MonsterDefeatFields, Is.Empty);
            Assert.That(pulses, Is.Empty);

            var ordinary = SpawnStill("infected-enhanced", -1045);
            Defeat(ordinary);
            Assert.That(encounter.MonsterDefeatFields, Is.Empty);
            Assert.That(pulses, Is.Empty);

            var soldier = SpawnStill("infected-soldier-burst", -1040);
            var soldierId = soldier.WorldEntityId;
            Defeat(soldier);
            Defeat(soldier);
            Assert.That(pulses.Count, Is.EqualTo(1));
            var pulse = pulses.Single();
            Assert.That(pulse.SourceId, Is.EqualTo(soldierId));
            Assert.That((pulse.Effect.Radius, pulse.Effect.HealthLoss, pulse.Effect.Duration), Is.EqualTo((5f, 200, 0d)));
            Assert.That(pulse.Covers(pulse.Position + Vector3.right * 5), Is.True);
            Assert.That(pulse.Covers(pulse.Position + Vector3.right * 5.25f), Is.False);

            var mutant = SpawnStill("contaminated-mutant", -1035);
            var mutantId = mutant.WorldEntityId;
            Defeat(mutant);
            Defeat(mutant);
            var field = encounter.MonsterDefeatFields.Single();
            Assert.That(field.SourceId, Is.EqualTo(mutantId));
            Assert.That((field.Effect.Radius, field.Effect.HealthLoss, field.Effect.Duration), Is.EqualTo((20f, 20, 60d)));
            Assert.That(field.Covers(field.Position + Vector3.right * 20), Is.True);
            Assert.That(field.Covers(field.Position + Vector3.right * 20.25f), Is.False);
            Assert.That(field.ExpiresAt - Time.timeAsDouble, Is.EqualTo(60).Within(.001));

            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            var row = saved.entities.monsterDefeatFields.Single();
            var restored = encounter.MonsterDefeatFields.Single();
            Assert.That(restored.SourceId, Is.EqualTo(mutantId));
            Assert.That(restored.Position, Is.EqualTo(field.Position));
            Assert.That(restored.ExpiresAt - Time.timeAsDouble, Is.EqualTo(row.remaining).Within(.001));
            Assert.That(encounter.Actors.Any(actor => actor.WorldEntityId == mutantId || actor.WorldEntityId == soldierId), Is.False);

            saved.entities.monsterDefeatFields = new[] { row, row };
            Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));
            saved.entities.monsterDefeatFields = new[] { row };
            row.definition = "infected-soldier-burst";
            Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Corrupt));

            encounter.ExpireMonsterDefeatFields(restored.ExpiresAt - .01);
            Assert.That(encounter.MonsterDefeatFields.Count, Is.EqualTo(1));
            encounter.ExpireMonsterDefeatFields(restored.ExpiresAt);
            Assert.That(encounter.MonsterDefeatFields, Is.Empty);
            Assert.That(encounter.CaptureCheckpoint(out var expired), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(expired.entities.monsterDefeatFields, Is.Null);

            Combatant SpawnStill(string id, float x)
            {
                Assert.That(MapRoute.TryGround(new Vector2(x, -1200), out var point), Is.True);
                var creature = encounter.SpawnMonster(point, id);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }

            static void Defeat(Combatant creature) =>
                creature.ReceiveDirectHealthDamage(creature.Maximum, origin: MatchDamageOrigin.Status);
        }

        [UnityTest]
        public IEnumerator BruteAndCarrierPassivesRespectGameBoundariesAndRestore()
        {
            const string name = "Level three creature passives";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var carrier = SpawnStill("carrier", -1050);
            var recipient = SpawnStill("infected-enhanced", -1000);
            var outside = SpawnStill("infected-enhanced", -999.75f);
            var brute = SpawnStill("brute", -1040);
            var ally = command.SquadMembers.Single();
            Assert.That(ally.Navigation.Agent.Warp(Point(-1042)), Is.True);
            yield return null;

            float baseSpeed = recipient.Monster.Speed;
            float auraSpeed = baseSpeed + .1f * Map01Layout.MetersPerSecondPerStat;
            var agent = recipient.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.That(encounter.NearbyMonsterAuraFor(carrier).EffectStrengthBonus, Is.Zero);
            Assert.That(encounter.NearbyMonsterAuraFor(ally.GetComponent<Combatant>()).EffectStrengthBonus, Is.Zero);
            Assert.That(encounter.NearbyMonsterAuraFor(recipient).EffectStrengthBonus, Is.EqualTo(.20f));
            Assert.That(encounter.NearbyMonsterAuraFor(outside).EffectStrengthBonus, Is.Zero);
            Assert.That(agent.speed, Is.EqualTo(auraSpeed).Within(.001));
            Assert.That(outside.GetComponent<UnityEngine.AI.NavMeshAgent>().speed, Is.EqualTo(baseSpeed).Within(.001));

            var otherCarrier = SpawnStill("carrier", -1045);
            yield return null;
            Assert.That(encounter.NearbyMonsterAuraFor(recipient).EffectStrengthBonus, Is.EqualTo(.20f));
            Assert.That(agent.speed, Is.EqualTo(auraSpeed).Within(.001));
            recipient.ReceiveDirectHealthDamage(10, origin: MatchDamageOrigin.Status);
            Assert.That(agent.speed, Is.EqualTo(auraSpeed + .3f * Map01Layout.MetersPerSecondPerStat).Within(.001));

            brute.ReceiveDirectHealthDamage(2900, origin: MatchDamageOrigin.Status);
            Assert.That(brute.CurrentHealth, Is.EqualTo(3100));
            brute.ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status);
            Assert.That(brute.CurrentHealth, Is.EqualTo(3000));
            brute.ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status);
            Assert.That(brute.CurrentHealth, Is.EqualTo(2930));
            Assert.That(brute.MaximumShield, Is.Zero);

            var carrierId = carrier.WorldEntityId;
            var otherId = otherCarrier.WorldEntityId;
            var recipientId = recipient.WorldEntityId;
            var bruteId = brute.WorldEntityId;
            yield return SaveGeneratorAndReturn(profile, name);
            (command, _) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            carrier = encounter.Actors.Single(actor => actor.WorldEntityId == carrierId);
            otherCarrier = encounter.Actors.Single(actor => actor.WorldEntityId == otherId);
            recipient = encounter.Actors.Single(actor => actor.WorldEntityId == recipientId);
            brute = encounter.Actors.Single(actor => actor.WorldEntityId == bruteId);
            agent = recipient.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.That(brute.CurrentHealth, Is.EqualTo(2930));
            brute.ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status);
            Assert.That(brute.CurrentHealth, Is.EqualTo(2860));
            brute.ReceiveDirectHealthDamage(4000, origin: MatchDamageOrigin.Status);
            Assert.That(brute.CurrentHealth, Is.EqualTo(60).Within(.001));
            Assert.That(encounter.NearbyMonsterAuraFor(recipient).EffectStrengthBonus, Is.EqualTo(.20f));
            Assert.That(agent.speed, Is.EqualTo(auraSpeed + .3f * Map01Layout.MetersPerSecondPerStat).Within(.001));

            Assert.That(carrier.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(Point(-1051)), Is.True);
            yield return null;
            Assert.That(encounter.NearbyMonsterAuraFor(recipient).EffectStrengthBonus, Is.EqualTo(.20f));
            otherCarrier.ReceiveDirectHealthDamage(otherCarrier.CurrentHealth, origin: MatchDamageOrigin.Status);
            Assert.That(encounter.NearbyMonsterAuraFor(recipient).EffectStrengthBonus, Is.Zero);
            yield return null;
            Assert.That(agent.speed, Is.EqualTo(baseSpeed + .3f * Map01Layout.MetersPerSecondPerStat).Within(.001));
            Assert.That(carrier.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(Point(-1050)), Is.True);
            yield return null;
            Assert.That(agent.speed, Is.EqualTo(auraSpeed + .3f * Map01Layout.MetersPerSecondPerStat).Within(.001));

            Vector3 Point(float x)
            {
                Assert.That(MapRoute.TryGround(new Vector2(x, -1200), out var point), Is.True);
                return point;
            }

            Combatant SpawnStill(string id, float x)
            {
                var creature = encounter.SpawnMonster(Point(x), id);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }
        }

        [UnityTest]
        public IEnumerator HunterMobilityUsesExplicitStateAndRestoresItsCooldown()
        {
            const string saveName = "Hunter mobility state";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);

            var hunter = SpawnStill(Map01MonsterDesignCatalog.HunterId, -1050);
            var peer = SpawnStill(Map01MonsterDesignCatalog.HunterId, -1045);
            var other = SpawnStill("reaper", -1040);
            var id = hunter.WorldEntityId;
            var agent = hunter.GetComponent<NavMeshAgent>();
            float baseSpeed = hunter.Monster.Speed;
            double health = hunter.CurrentHealth;
            Assert.That(agent.speed, Is.EqualTo(baseSpeed).Within(.001));
            double now = Time.timeAsDouble;
            Assert.That(other.TryActivateHunterMobility(now), Is.False);
            Assert.That(hunter.TryActivateHunterMobility(now), Is.True);
            Assert.That(hunter.TryActivateHunterMobility(now + .01), Is.False);
            Assert.That(agent.speed, Is.EqualTo(baseSpeed + 2).Within(.001));
            Assert.That(peer.GetComponent<NavMeshAgent>().speed, Is.EqualTo(baseSpeed).Within(.001));
            Assert.That(hunter.CurrentHealth, Is.EqualTo(health));

            float previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                var beforePause = hunter.CaptureMonster(Time.timeAsDouble, 1);
                Assert.That(peer.TryActivateHunterMobility(Time.timeAsDouble), Is.False);
                yield return new WaitForSecondsRealtime(.05f);
                var afterPause = hunter.CaptureMonster(Time.timeAsDouble, 1);
                Assert.That(afterPause.hunterMobilityRemaining, Is.EqualTo(beforePause.hunterMobilityRemaining).Within(.001));
                Assert.That(afterPause.hunterMobilityCooldown, Is.EqualTo(beforePause.hunterMobilityCooldown).Within(.001));
            }
            finally { Time.timeScale = previousScale; }

            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, saveName);
            encounter = command.ActiveEncounter;
            hunter = encounter.Actors.Single(actor => actor.WorldEntityId == id);
            agent = hunter.GetComponent<NavMeshAgent>();
            var row = saved.entities.monsters.Single(monster => monster.id == id.ToString("N"));
            Assert.That(row.hunterMobilityRemaining, Is.InRange(9d, 10d));
            Assert.That(row.hunterMobilityCooldown, Is.EqualTo(row.hunterMobilityRemaining + 50).Within(.001));
            now = Time.timeAsDouble;
            var restored = hunter.CaptureMonster(now, 1);
            Assert.That(restored.hunterMobilityRemaining, Is.EqualTo(row.hunterMobilityRemaining).Within(.001));
            Assert.That(restored.hunterMobilityCooldown, Is.EqualTo(row.hunterMobilityCooldown).Within(.001));
            Assert.That(agent.speed, Is.EqualTo(baseSpeed + 2).Within(.001));

            double expiry = now + restored.hunterMobilityRemaining;
            double ready = now + restored.hunterMobilityCooldown;
            hunter.AdvanceEnemyMovementStatuses(expiry - .01);
            Assert.That(agent.speed, Is.EqualTo(baseSpeed + 2).Within(.001));
            hunter.AdvanceEnemyMovementStatuses(expiry);
            Assert.That(agent.speed, Is.EqualTo(baseSpeed).Within(.001));
            Assert.That(hunter.TryActivateHunterMobility(ready - .01), Is.False);
            Assert.That(hunter.TryActivateHunterMobility(ready + .001), Is.True);
            Assert.That(agent.speed, Is.EqualTo(baseSpeed + 2).Within(.001));
            Assert.That(hunter.CurrentHealth, Is.EqualTo(health));

            hunter.gameObject.SetActive(false);
            Assert.That(hunter.TryActivateHunterMobility(ready + 61), Is.False);
            var removed = hunter.CaptureMonster(ready + .001, 1);
            Assert.That(removed.hunterMobilityRemaining, Is.Zero);
            Assert.That(removed.hunterMobilityCooldown, Is.Zero);

            Combatant SpawnStill(string definition, float x)
            {
                Assert.That(MapRoute.TryGround(new Vector2(x, -1200), out var point), Is.True);
                var creature = encounter.SpawnMonster(point, definition);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }
        }

        [UnityTest]
        public IEnumerator LevelTwoCreaturePassivesApplyOnceAndContinueOnOrdinaryMap01()
        {
            const string name = "Level two creature passives";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            yield return null;

            var enhanced = SpawnStill("infected-enhanced", -1050);
            var peer = SpawnStill("infected-enhanced", -1045);
            var armored = SpawnStill("infected-armored", -1040);
            var agent = enhanced.GetComponent<UnityEngine.AI.NavMeshAgent>();
            float baseSpeed = enhanced.Monster.Speed;
            float boostedSpeed = baseSpeed + .3f * Map01Layout.MetersPerSecondPerStat;
            Assert.That(agent.speed, Is.EqualTo(baseSpeed).Within(.001));

            enhanced.ReceiveDirectHealthDamage(0, origin: MatchDamageOrigin.Status);
            Assert.That(agent.speed, Is.EqualTo(baseSpeed).Within(.001));
            enhanced.ReceiveDirectHealthDamage(20, origin: MatchDamageOrigin.Status);
            Assert.That(enhanced.CurrentHealth, Is.EqualTo(480));
            Assert.That(agent.speed, Is.EqualTo(boostedSpeed).Within(.001));
            Assert.That(peer.GetComponent<UnityEngine.AI.NavMeshAgent>().speed, Is.EqualTo(baseSpeed).Within(.001));
            yield return new WaitForSeconds(.15f);

            double now = Time.timeAsDouble;
            var beforeRefresh = enhanced.CaptureMonster(now, 1).healthLossMoveRemaining;
            enhanced.ReceiveDirectHealthDamage(20, origin: MatchDamageOrigin.Status);
            Assert.That(enhanced.CaptureMonster(now, 1).healthLossMoveRemaining, Is.EqualTo(10).Within(.001).And.GreaterThan(beforeRefresh));
            Assert.That(enhanced.CurrentHealth, Is.EqualTo(460));
            Assert.That(agent.speed, Is.EqualTo(boostedSpeed).Within(.001));

            armored.ReceiveDirectHealthDamage(100, origin: MatchDamageOrigin.Status);
            Assert.That(armored.CurrentHealth, Is.EqualTo(1120).Within(.001));
            armored.ReceiveDirectHealthDamage(1375, origin: MatchDamageOrigin.Status);
            Assert.That(armored.CurrentHealth, Is.EqualTo(20).Within(.001));
            Assert.That(armored.MaximumShield, Is.Zero);

            var enhancedId = enhanced.WorldEntityId;
            var peerId = peer.WorldEntityId;
            var armoredId = armored.WorldEntityId;
            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            enhanced = encounter.Actors.Single(actor => actor.WorldEntityId == enhancedId);
            peer = encounter.Actors.Single(actor => actor.WorldEntityId == peerId);
            armored = encounter.Actors.Single(actor => actor.WorldEntityId == armoredId);
            agent = enhanced.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.That(enhanced.CurrentHealth, Is.EqualTo(460));
            Assert.That(armored.CurrentHealth, Is.EqualTo(20).Within(.001));
            Assert.That(agent.speed, Is.EqualTo(boostedSpeed).Within(.001));
            Assert.That(peer.GetComponent<UnityEngine.AI.NavMeshAgent>().speed, Is.EqualTo(baseSpeed).Within(.001));

            var row = saved.entities.monsters.Single(creature => creature.id == enhancedId.ToString("N"));
            Assert.That(row.healthLossMoveRemaining, Is.InRange(9, 10));
            now = Time.timeAsDouble;
            double remaining = enhanced.CaptureMonster(now, 1).healthLossMoveRemaining;
            Assert.That(remaining, Is.EqualTo(row.healthLossMoveRemaining).Within(.001));
            enhanced.AdvanceEnemyMovementStatuses(now + remaining - .01);
            Assert.That(agent.speed, Is.EqualTo(boostedSpeed).Within(.001));
            enhanced.AdvanceEnemyMovementStatuses(now + remaining);
            Assert.That(agent.speed, Is.EqualTo(baseSpeed).Within(.001));

            armored.ReceiveDirectHealthDamage(10, origin: MatchDamageOrigin.Status);
            Assert.That(armored.CurrentHealth, Is.EqualTo(12).Within(.001));
            enhanced.ReceiveDirectHealthDamage(1, origin: MatchDamageOrigin.Status);
            enhanced.ReceiveDirectHealthDamage(500, origin: MatchDamageOrigin.Status);
            var recycled = SpawnStill("infected-enhanced", -1050);
            Assert.That(recycled, Is.SameAs(enhanced));
            Assert.That(recycled.WorldEntityId, Is.Not.EqualTo(enhancedId));
            Assert.That(recycled.GetComponent<UnityEngine.AI.NavMeshAgent>().speed, Is.EqualTo(baseSpeed).Within(.001));

            Combatant SpawnStill(string id, float x)
            {
                Assert.That(MapRoute.TryGround(new Vector2(x, -1200), out var point), Is.True);
                var creature = encounter.SpawnMonster(point, id);
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                return creature;
            }
        }

        [UnityTest]
        public IEnumerator RegularWaveCreatureLeapsAlongAssignedPathAndContinuesCooldown(
            [Values(Map01MonsterDesignCatalog.ReaperId, Map01MonsterDesignCatalog.ColossusId)] string definition)
        {
            double cooldown = definition == Map01MonsterDesignCatalog.ReaperId ? 45 : 30;
            var previousDelta = Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime = .01f;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                var (wave, _) = SpawnRegularWaveFixture(command, definition);
                foreach (var actor in encounter.Actors) actor.SetOrder(Order.Stop);
                var creature = encounter.Actors.First(actor => actor.SpawnWave == wave &&
                    actor.Monster?.Id == definition);
                var id = creature.WorldEntityId;
                var agent = creature.GetComponent<UnityEngine.AI.NavMeshAgent>();
                var motor = creature.GetComponent<CreatureNavigation>();
                Assert.That(MapRoute.TryGround(new Vector2(-1050, -1200), out var origin), Is.True);
                Assert.That(agent.Warp(origin), Is.True);
                origin = creature.transform.position;
                double health = creature.CurrentHealth;
                Assert.That(creature.TryAdvanceCreatureLeap(Time.timeAsDouble), Is.False);
                Assert.That(encounter.PlacementFloors.TryPrepareCreatureLeap(agent, origin,
                    origin + Vector3.up * 20, 15, out _), Is.False);
                Assert.That(encounter.PlacementFloors.TryPrepareCreatureLeap(agent, origin,
                    origin + Vector3.forward * 16, 15, out _), Is.False);

                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    wall.layer = LayerMask.NameToLayer("Obstacle");
                    wall.transform.position = origin + Vector3.forward * 7 + Vector3.up;
                    wall.transform.localScale = new Vector3(6, 4, 1);
                    Physics.SyncTransforms();
                    Assert.That(encounter.PlacementFloors.TryPrepareCreatureLeap(agent, origin,
                        origin + Vector3.forward * 14, 15, out _), Is.False);
                }
                finally
                {
                    wall.SetActive(false);
                    Object.Destroy(wall);
                    Physics.SyncTransforms();
                }

                var requested = origin + Vector3.forward * 42;
                creature.SetOrder(Order.Move);
                Assert.That(motor.SetDestination(requested), Is.True);
                Assert.That(creature.Target, Is.Null);
                var previous = creature.transform.position;
                float limit = Time.realtimeSinceStartup + 5;
                while (creature.CaptureMonster(Time.timeAsDouble, 1).creatureLeapRemaining == 0 &&
                    Time.realtimeSinceStartup < limit)
                {
                    previous = creature.transform.position;
                    yield return null;
                }
                var current = creature.CaptureMonster(Time.timeAsDouble, 1);
                Assert.That(current.creatureLeapRemaining, Is.EqualTo(cooldown).Within(.05));
                Assert.That(current.hasDestination, Is.True, "The landing frame must already be saveable.");
                Assert.That(Vector3.Distance(previous, creature.transform.position), Is.InRange(10, 15.5));
                Assert.That(motor.Destination, Is.EqualTo(requested));
                Assert.That(creature.CurrentHealth, Is.EqualTo(health));
                Assert.That(creature.TryAdvanceCreatureLeap(Time.timeAsDouble), Is.False);

                string saveName = definition + " movement cooldown";
                yield return SaveGeneratorAndReturn(profile, saveName);
                MapMatchCheckpoint saved;
                (command, saved) = ContinueGeneratorSave(profile, saveName);
                encounter = command.ActiveEncounter;
                creature = encounter.Actors.Single(actor => actor.WorldEntityId == id);
                motor = creature.GetComponent<CreatureNavigation>();
                var restored = saved.entities.monsters.Single(row => row.id == id.ToString("N"));
                Assert.That(restored.hasDestination, Is.True);
                Assert.That(restored.creatureLeapRemaining, Is.InRange(cooldown - 1, cooldown));
                Assert.That(creature.CaptureMonster(Time.timeAsDouble, restored.floor).creatureLeapRemaining,
                    Is.EqualTo(restored.creatureLeapRemaining).Within(.01));
                Assert.That(motor.Destination, Is.EqualTo(restored.destination));
                Assert.That(creature.CurrentHealth, Is.EqualTo(health));
                double readyAt = Time.timeAsDouble + restored.creatureLeapRemaining;
                limit = Time.realtimeSinceStartup + 5;
                while (!motor.HasLeapPath && Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(motor.HasLeapPath, Is.True);
                Assert.That(creature.TryAdvanceCreatureLeap(readyAt - .01), Is.False);
                var beforeSecondLeap = creature.transform.position;
                Assert.That(creature.TryAdvanceCreatureLeap(readyAt), Is.True);
                Assert.That(Vector3.Distance(beforeSecondLeap, creature.transform.position), Is.GreaterThan(0).And.LessThanOrEqualTo(15));
                Assert.That(creature.CurrentHealth, Is.EqualTo(health));
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
            }
        }

        [UnityTest]
        public IEnumerator RegularWaveCreatureLeapsUpAndDownAcrossLayeredAnnexAndContinuesCooldown(
            [Values(Map01MonsterDesignCatalog.ReaperId, Map01MonsterDesignCatalog.ColossusId)] string definition)
        {
            double cooldown = definition == Map01MonsterDesignCatalog.ReaperId ? 45 : 30;
            float previousDelta = Time.captureDeltaTime;
            GameObject wall = null;
            RtsPrototypeSettings matchSettings = null;
            var settingsField = typeof(UnitCommand).GetField("settings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            void UseNormalMatchSettings(Scene scene, LoadSceneMode mode)
            {
                if (scene.name == "Map01Floors")
                    settingsField.SetValue(Object.FindFirstObjectByType<UnitCommand>(), matchSettings);
            }

            try
            {
                Time.captureDeltaTime = .01f;
                yield return SceneManager.LoadSceneAsync("Map01");
                matchSettings = (RtsPrototypeSettings)settingsField.GetValue(Object.FindFirstObjectByType<UnitCommand>());
                // The authored annex preview predates regular matches; use the normal match settings in the fixture.
                SceneManager.sceneLoaded += UseNormalMatchSettings;
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                SkipRoamingFixture(encounter);
                var (wave, _) = SpawnRegularWaveFixture(command, definition);
                foreach (var actor in encounter.Actors) actor.SetOrder(Order.Stop);
                var creature = encounter.Actors.First(actor => actor.SpawnWave == wave &&
                    actor.Monster?.Id == definition);
                var id = creature.WorldEntityId;
                var agent = creature.GetComponent<NavMeshAgent>();
                var motor = creature.GetComponent<CreatureNavigation>();
                var floors = encounter.PlacementFloors;
                var layout = Resources.FindObjectsOfTypeAll<Map01Layout>()[0];
                var annex = layout.AnnexOrigin;
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                Assert.That(NavMesh.SamplePosition(annex + new Vector3(2, 0, 22), out var ground, .3f, filter), Is.True);
                Assert.That(NavMesh.SamplePosition(annex + new Vector3(2, layout.floorHeight, 12), out var deck, .3f, filter), Is.True);
                Assert.That(floors.FloorAt(ground.position), Is.EqualTo(1));
                Assert.That(floors.FloorAt(deck.position), Is.EqualTo(2));
                Assert.That(agent.Warp(ground.position), Is.True);
                double health = creature.CurrentHealth;
                Assert.That(floors.TryPrepareCreatureLeap(agent, ground.position, deck.position, 15, out _), Is.True);
                Assert.That(floors.TryPrepareCreatureLeap(agent, ground.position, deck.position, 5, out _), Is.False);

                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.layer = LayerMask.NameToLayer("Obstacle");
                wall.transform.position = new Vector3(ground.position.x, deck.position.y + 1, annex.z + 18);
                wall.transform.localScale = new Vector3(5, 3, 1);
                Physics.SyncTransforms();
                Assert.That(floors.TryPrepareCreatureLeap(agent, ground.position, deck.position, 15, out _), Is.False);
                wall.SetActive(false);
                Physics.SyncTransforms();

                creature.SetOrder(Order.Move);
                Assert.That(motor.SetDestination(deck.position), Is.True);
                float limit = Time.realtimeSinceStartup + 5;
                while (creature.CaptureMonster(Time.timeAsDouble, 1).creatureLeapRemaining == 0 &&
                    Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(floors.FloorAt(creature.transform.position), Is.EqualTo(2));
                Assert.That(Vector3.Distance(creature.transform.position, deck.position), Is.LessThan(.05f));
                Assert.That(creature.CurrentHealth, Is.EqualTo(health));
                Assert.That(creature.CaptureMonster(Time.timeAsDouble, 2).creatureLeapRemaining, Is.EqualTo(cooldown).Within(.05));

                string saveName = definition + " layered annex";
                yield return SaveGeneratorAndReturn(profile, saveName);
                MapMatchCheckpoint saved;
                (command, saved) = ContinueGeneratorSave(profile, saveName);
                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                creature = encounter.Actors.Single(actor => actor.WorldEntityId == id);
                motor = creature.GetComponent<CreatureNavigation>();
                floors = encounter.PlacementFloors;
                var restored = saved.entities.monsters.Single(row => row.id == id.ToString("N"));
                Assert.That(restored.floor, Is.EqualTo(2));
                Assert.That(floors.FloorAt(creature.transform.position), Is.EqualTo(2));
                Assert.That(restored.creatureLeapRemaining, Is.InRange(cooldown - 1, cooldown));

                double readyAt = Time.timeAsDouble + restored.creatureLeapRemaining;
                creature.SetOrder(Order.Move);
                Assert.That(motor.SetDestination(ground.position), Is.True);
                limit = Time.realtimeSinceStartup + 5;
                while (!motor.HasLeapPath && Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(motor.HasLeapPath, Is.True);
                Assert.That(creature.TryAdvanceCreatureLeap(readyAt - .01), Is.False);
                Assert.That(creature.TryAdvanceCreatureLeap(readyAt), Is.True);
                Assert.That(floors.FloorAt(creature.transform.position), Is.EqualTo(1));
                Assert.That(Vector3.Distance(creature.transform.position, ground.position), Is.LessThan(.05f));
                Assert.That(creature.CurrentHealth, Is.EqualTo(health));
            }
            finally
            {
                SceneManager.sceneLoaded -= UseNormalMatchSettings;
                if (wall != null) Object.Destroy(wall);
                Time.captureDeltaTime = previousDelta;
            }
        }

        [UnityTest]
        public IEnumerator RegularWaveAirCreaturesUseLiveLifecycleAcrossAllFourGrades() =>
            CheckRegularDirectWaveLifecycle(underground: false);

        [UnityTest]
        public IEnumerator RegularWaveWormUsesLiveUndergroundLifecycleAndRestoresDestination() =>
            CheckRegularDirectWaveLifecycle(underground: true);

        [UnityTest]
        public IEnumerator RegularNonGroundWaveUsesAutomaticMapDestinations([Values(false, true)] bool underground)
        {
            const string saveName = "Automatic creature movement";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = saveName;
            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            string requiredId = underground ? "abyss-worm" : "storm-wyvern";
            var (wave, _) = SpawnRegularWaveFixture(command, requiredId);
            var population = encounter.Actors.Where(actor => actor.Enemy && actor.Alive && actor.SpawnWave == wave).ToArray();
            var movers = population.Where(actor => actor.UsesDirectCreatureMovement)
                .GroupBy(actor => actor.Monster.Id).Select(group => group.First()).ToArray();
            Assert.That(movers.Select(actor => actor.Monster.Id), Does.Contain(requiredId));
            if (!underground) Assert.That(movers.Length, Is.EqualTo(4));
            foreach (var actor in encounter.Actors.Where(actor => !movers.Contains(actor))) actor.SetOrder(Order.Stop);
            var ground = population.First(actor => !actor.UsesDirectCreatureMovement);
            var groundId = ground.WorldEntityId;
            Assert.That(ground.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh, Is.True);

            var player = encounter.SquadCombatants.Single();
            var playerPoint = player.transform.position;
            var ids = movers.Select(actor => actor.WorldEntityId).ToArray();
            var motors = movers.Select(actor => actor.GetComponent<CreatureNavigation>()).ToArray();
            var starts = motors.Select(motor => motor.Snapshot.anchor).ToArray();
            Assert.That(movers.All(actor => actor.Current == Order.Hunt), Is.True);
            yield return WaitForMovement(() => movers.All(actor => actor.Target == player && actor.Requests > 0) &&
                motors.Select((motor, index) => motor.HasDestination && motor.Destination == playerPoint &&
                    motor.Snapshot.anchor != starts[index]).All(changed => changed));

            yield return SaveGeneratorAndReturn(profile, saveName);
            MapMatchCheckpoint save;
            (command, save) = ContinueGeneratorSave(profile, saveName);
            encounter = command.ActiveEncounter;
            player = encounter.SquadCombatants.Single();
            movers = ids.Select(id => encounter.Actors.Single(actor => actor.WorldEntityId == id)).ToArray();
            motors = movers.Select(actor => actor.GetComponent<CreatureNavigation>()).ToArray();
            Assert.That(encounter.Actors.Single(actor => actor.WorldEntityId == groundId)
                .GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh, Is.True);
            for (int i = 0; i < movers.Length; i++)
            {
                var saved = save.entities.monsters.Single(monster => monster.id == ids[i].ToString("N"));
                Assert.That(saved.order, Is.EqualTo(Order.Hunt));
                Assert.That(movers[i].Target, Is.SameAs(player));
                Assert.That(motors[i].Destination, Is.EqualTo(saved.destination));
                Assert.That(motors[i].Snapshot.anchor, Is.EqualTo(saved.position));
            }

            Assert.That(UnityEngine.AI.NavMesh.SamplePosition(playerPoint + Vector3.right * 15, out var moved, 10,
                UnityEngine.AI.NavMesh.AllAreas), Is.True);
            Assert.That(moved.position, Is.Not.EqualTo(playerPoint));
            Assert.That(player.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(moved.position), Is.True);
            var newPoint = player.transform.position;
            yield return WaitForMovement(() => motors.All(motor => motor.HasDestination && motor.Destination == newPoint));

            foreach (var mover in movers) mover.SetOrder(Order.Stop);
            var stopped = motors.Select(motor => motor.Snapshot.anchor).ToArray();
            yield return new WaitForSeconds(.5f);
            for (int i = 0; i < movers.Length; i++)
            {
                Assert.That(motors[i].HasDestination, Is.False);
                Assert.That(motors[i].Snapshot.anchor, Is.EqualTo(stopped[i]));
                movers[i].ReceiveDirectHealthDamage(movers[i].CurrentHealth, origin: MatchDamageOrigin.Status);
                Assert.That(encounter.CreatureLives.Contains(ids[i]), Is.False);
            }
            Assert.That(encounter.SurvivalWaves.Active.Total, Is.EqualTo(population.Length - movers.Length));

            static IEnumerator WaitForMovement(Func<bool> ready)
            {
                float expires = Time.realtimeSinceStartup + 5;
                while (!ready() && Time.realtimeSinceStartup < expires) yield return null;
                Assert.That(ready(), Is.True, "Regular wave should update the game destination.");
            }
        }

        private IEnumerator CheckRegularDirectWaveLifecycle(bool underground)
        {
            string name = underground ? "Regular worm lifecycle" : "Regular flying creature lifecycle";
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            var profile = new TraitProfile();
            command.ProbeProfile = profile;
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            GameObject.Find("Team Name").GetComponent<InputField>().text = name;
            Click("Use default squad");
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            SkipRoamingFixture(encounter);
            var waves = encounter.SurvivalWaves;
            var settings = command.MinimapLayout.survivalWaves;
            string requiredId = underground ? "abyss-worm" : "storm-wyvern";
            var (wave, selected) = SpawnRegularWaveFixture(command, requiredId);

            var creatures = encounter.Actors.Where(actor => actor.Enemy && actor.Alive).ToArray();
            foreach (var actor in creatures) actor.SetOrder(Order.Stop);
            var population = creatures.Where(actor => actor.SpawnWave == wave).ToArray();
            var flying = population.Where(actor => actor.Monster.Habitat == MonsterHabitat.Air).ToArray();
            var ground = population.First(actor => actor.Monster.Habitat == MonsterHabitat.Ground);
            Assert.That(population.Length, Is.EqualTo(waves.Active.Total));
            Assert.That(flying.Select(actor => actor.Monster.Id), Is.EquivalentTo(selected.Where(row =>
                row.Monster.Habitat == MonsterHabitat.Air).Select(row => row.Monster.Id)));
            int[] airCounts = Enumerable.Range(1, 4).Select(grade => flying.Count(actor => actor.MonsterGrade == grade)).ToArray();
            for (int grade = 1; grade <= 3; grade++)
                Assert.That(airCounts[grade - 1], Is.EqualTo(SurvivalWaveRun.AirReplacementCount(settings.waves[wave - 1].Get(grade))));
            var worms = population.Where(actor => actor.Monster.Id == "abyss-worm").ToArray();
            if (underground)
            {
                Assert.That(wave * settings.intervalSeconds, Is.GreaterThanOrEqualTo(1500));
                Assert.That(worms.Length, Is.InRange(1, 2));
                Assert.That(worms.Length, Is.EqualTo(selected.Count(row => row.Monster.Id == requiredId)));
                Assert.That(worms.All(actor => actor.Health == 30000 && actor.Maximum == 30000), Is.True);
            }
            else
            {
                Assert.That(airCounts[3], Is.InRange(1, 2));
                Assert.That(flying.Select(actor => actor.Monster.Id).Distinct().Count(), Is.EqualTo(4));
            }
            Assert.That(encounter.NeutralCreatures, Is.Empty);
            TestContext.WriteLine($"Wave {wave}: {population.Length} regular creatures, flying counts {string.Join("/", airCounts)}, worms {worms.Length}.");

            var tracked = new List<(Combatant Actor, CreatureNavigation Movement, Vector3 Start, Vector3 Destination, double Health)>();
            var direct = underground ? flying.Concat(worms) : flying.AsEnumerable();
            foreach (var actor in direct.GroupBy(value => value.Monster.Id).Select(group => group.First()))
            {
                Assert.That(actor.GetComponent<UnityEngine.AI.NavMeshAgent>(), Is.Null);
                Assert.That(encounter.CreatureLives.Contains(actor.WorldEntityId), Is.True);
                var movement = actor.GetComponent<CreatureNavigation>();
                var start = movement.Snapshot.anchor;
                var right = start + Vector3.right * 20;
                var destination = command.MinimapLayout.Bounds.Contains(MapRoute.Flat(right)) ? right : start + Vector3.left * 20;
                Assert.That(movement.SetDestination(destination), Is.True);
                Assert.That(movement.SetDestination(new Vector3(100000, 0, 100000)), Is.False);
                double health = actor.Health - 1;
                actor.ReceiveDirectHealthDamage(1, origin: MatchDamageOrigin.Status);
                tracked.Add((actor, movement, start, destination, health));
            }
            yield return null;
            var expected = tracked.Select(row => (Id: row.Actor.WorldEntityId, row.Destination, row.Health)).ToArray();
            foreach (var row in tracked)
            {
                Assert.That(row.Movement.Snapshot.anchor, Is.Not.EqualTo(row.Start));
                Assert.That(row.Actor.transform.position.y - row.Movement.Snapshot.anchor.y,
                    Is.EqualTo(SandboxCreatureCheckpoint.HeightOffset(row.Actor.Monster.Habitat)).Within(.001));
            }
            if (underground)
            {
                var worm = tracked.Single(row => row.Actor.Monster.Id == requiredId);
                var fixture = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    var direction = (worm.Destination - worm.Start).normalized;
                    fixture.transform.position = worm.Actor.transform.position + direction * 5;
                    fixture.transform.localScale = new Vector3(2, 4, 2);
                    worm.Movement.Advance(8 / worm.Actor.Monster.Speed);
                    Assert.That(Vector3.Dot(worm.Actor.transform.position - fixture.transform.position, direction),
                        Is.GreaterThan(1));
                    Assert.That(worm.Movement.HasDestination, Is.True);
                }
                finally
                {
                    Object.Destroy(fixture);
                }
            }
            var groundId = ground.WorldEntityId;

            yield return SaveGeneratorAndReturn(profile, name);
            MapMatchCheckpoint saved;
            (command, saved) = ContinueGeneratorSave(profile, name);
            encounter = command.ActiveEncounter;
            Assert.That(saved.entities.version, Is.EqualTo(WorldCheckpoint.DirectWaveVersion));
            Assert.That(encounter.SurvivalWaves.Snapshot.extendedLiveAirEnabled, Is.True);
            foreach (var row in expected)
            {
                var savedCreature = saved.entities.monsters.Single(creature => creature.id == row.Id.ToString("N"));
                Assert.That(savedCreature.source, Is.EqualTo(MonsterSpawnSource.Wave));
                Assert.That(savedCreature.wave, Is.EqualTo(wave));
                Assert.That(savedCreature.UsesDirectWaveMovement, Is.True);
                Assert.That(savedCreature.destination, Is.EqualTo(row.Destination));
                var creature = encounter.Actors.Single(actor => actor.WorldEntityId == row.Id);
                var movement = creature.GetComponent<CreatureNavigation>();
                Assert.That(movement.Snapshot.anchor, Is.EqualTo(savedCreature.position));
                Assert.That(movement.Destination, Is.EqualTo(row.Destination));
                Assert.That(creature.Health, Is.EqualTo(row.Health));
                Assert.That(encounter.CreatureLives.Contains(row.Id), Is.True);
                creature.ReceiveDirectHealthDamage(creature.Health, origin: MatchDamageOrigin.Status);
                Assert.That(encounter.CreatureLives.Contains(row.Id), Is.False);
            }
            ground = encounter.Actors.Single(actor => actor.WorldEntityId == groundId);
            Assert.That(ground.GetComponent<UnityEngine.AI.NavMeshAgent>().isOnNavMesh, Is.True);
            Assert.That(encounter.NeutralCreatures, Is.Empty);
            Assert.That(encounter.SurvivalWaves.Active.Total, Is.EqualTo(population.Length - expected.Length));
        }

        private static (int Wave, List<SurvivalWaveRun.SpawnRequest> Selected) SpawnRegularWaveFixture(UnitCommand command, string requiredId)
        {
            var encounter = command.ActiveEncounter;
            var waves = encounter.SurvivalWaves;
            var settings = command.MinimapLayout.survivalWaves;
            var plan = waves.PreviewCopy();
            Assert.That(plan.Snapshot.extendedLiveAirEnabled, Is.True);
            Assert.That(plan.Snapshot.liveUndergroundEnabled, Is.True);

            var before = plan.Snapshot;
            var selected = new List<SurvivalWaveRun.SpawnRequest>();
            int wave = 0;
            double finish = 0;
            for (int current = 1; current < settings.waves.Length; current++)
            {
                before = plan.Snapshot;
                selected.Clear();
                finish = current * settings.intervalSeconds + settings.spreadSeconds + .1;
                plan.Advance(finish - before.elapsed, Record);
                for (int frame = 0; frame < 300 && plan.Snapshot.nextRow < current; frame++) plan.Advance(.001, Record);
                Assert.That(plan.Snapshot.nextRow, Is.EqualTo(current));
                if (!selected.Any(row => row.Monster.Id == requiredId)) continue;
                wave = current;
                break;
            }
            Assert.That(wave, Is.GreaterThan(0), "Fixture must select the scheduled creature without changing wave data.");
            before.defeated = before.generated;
            Assert.That(waves.TryRestore(before), Is.True);
            encounter.Evacuation.Advance(finish + 1 - encounter.StatisticsTime);
            encounter.AdvanceSurvivalWaves(finish - waves.Snapshot.elapsed);
            for (int frame = 0; frame < 300 && waves.Snapshot.nextRow < wave; frame++) encounter.AdvanceSurvivalWaves(.001);
            Assert.That(waves.Snapshot.nextRow, Is.EqualTo(wave));

            return (wave, selected);

            bool Record(SurvivalWaveRun.SpawnRequest request)
            {
                selected.Add(request);
                return true;
            }
        }

        [UnityTest]
        public IEnumerator RecoveryAndWaveAutosavesUseSeparateSlotsAndKeepOtherRuns()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            command.UseIsolatedSaves(folder);
            command.ProbeProfile = new TraitProfile();
            Click("Use default squad");
            yield return null;
            yield return null;
            var encounter = command.ActiveEncounter;
            var saves = command.PlayerSaves;
            encounter.Evacuation.Advance(180 - encounter.StatisticsTime);
            yield return null;
            yield return null;
            Assert.That(saves.List(MatchSaveType.Recovery, out var recoveries), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(recoveries.Count, Is.EqualTo(1));
            Assert.That(recoveries[0].Elapsed, Is.InRange(180, 181));
            encounter.Evacuation.Advance(300 - encounter.StatisticsTime);
            encounter.AdvanceSurvivalWaves(300 - encounter.SurvivalWaves.Snapshot.elapsed);
            yield return null;
            yield return null;
            Assert.That(saves.List(MatchSaveType.Wave, out var waves), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(waves.Count, Is.EqualTo(1));
            Assert.That(waves[0].Elapsed, Is.InRange(300, 301));
            Assert.That(saves.Read(MatchSaveType.Recovery, encounter.RunId, false, null, out var recovery), Is.EqualTo(CheckpointStatus.Ok));
            string other = Guid.NewGuid().ToString("N");
            recovery.runId = other;
            var store = new MatchCheckpointStore(Path.Combine(folder, "Recovery"));
            Assert.That(store.Write(other, recovery), Is.EqualTo(CheckpointStatus.Ok));
            encounter.Evacuation.Advance(3300);
            encounter.ResolveMapEvacuation();
            yield return null;
            yield return null;
            Assert.That(saves.List(MatchSaveType.Recovery, out var after), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(after.Select(slot => slot.Id), Is.EqualTo(new[] { other }));
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
