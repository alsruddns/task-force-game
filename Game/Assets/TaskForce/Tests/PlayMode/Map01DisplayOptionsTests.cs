using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DisplayOptionsTests
    {
        [UnityTest]
        public IEnumerator Map01AutomaticRepairReleasesNaturalEnergyRecoveryAsSoonAsTheReserveIsReached()
        {
            string key = "TaskForce-RepairReserveRelease-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add engineer");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var unit = command.SquadMembers[0];
                var actor = unit.GetComponent<Combatant>();
                var encounter = command.ActiveEncounter;
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(450);
                Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(unit.Progression.InvestSkill(GrowthSkill.Training, 1), Is.EqualTo(InvestmentResult.Applied));

                var point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
                var definition = InventoryCatalog.FindPickup("rest-site");
                var item = new ItemInstance(definition)
                {
                    InstallationHealth = definition.Magnitude * .5,
                    InstallationMaximum = definition.Magnitude
                };
                Assert.That(unit.Inventory.TryStore(item), Is.True);
                Assert.That(command.PlaceInventoryFlare(unit, 0, item, point), Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + definition.Duration + .01, .01f);
                var rest = encounter.Installations.Single(value => value.Kind == InstallationKind.RestSite);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, rest.transform.position, Vector3.back), Is.True);
                yield return null;

                Click("Unit Details Button");
                Click("Auto medicine reserve");
                Click("Auto medicine reserve");
                Assert.That(unit.AutoMedicalReserve, Is.EqualTo(MedicalReserve.Quarter));
                double reserve = actor.MaximumEnergy * .25;
                Assert.That(actor.TrySpendEnergy(actor.Energy - reserve - .25), Is.True);
                Click("Auto facility repair");
                Assert.That(unit.AutomaticFacilityRepair, Is.True);
                encounter.AdvanceAutomaticFacilityRepair(Time.timeAsDouble + 1);
                Assert.That(encounter.InstallationActionLabel(actor), Is.EqualTo("InstallationRepairing"));
                Assert.That(actor.NaturalEnergyRecoveryBlocked, Is.True);

                encounter.AdvanceInstallations(Time.timeAsDouble, .5f);
                Assert.That(rest.Health, Is.LessThan(rest.MaximumHealth), "The MP reserve ends the repair, not full facility HP.");
                Assert.That(actor.Energy, Is.EqualTo(reserve).Within(.001));
                Assert.That(encounter.InstallationActionLabel(actor), Is.Null);
                Assert.That(actor.NaturalEnergyRecoveryBlocked, Is.False);
                actor.Recover(.25f);
                Assert.That(actor.Energy, Is.GreaterThan(reserve));
                Assert.That(unit.AutomaticFacilityRepair, Is.True);
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RestSiteBadgeAppearsOnlyWhileTheSelectedMemberCanRecoverStamina()
        {
            string key = "TaskForce-RestSiteAura-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                var actor = member.GetComponent<Combatant>();
                var navigation = member.Navigation;
                var encounter = command.ActiveEncounter;
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);
                var restSite = new ItemInstance(InventoryCatalog.FindPickup("rest-site"));
                Assert.That(member.Inventory.TryStore(restSite), Is.True);
                Assert.That(command.PlaceInventoryFlare(member, 0, restSite, pad), Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + restSite.Definition.Duration + .01, .01f);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, pad, Vector3.back), Is.True);

                navigation.RestoreStamina(navigation.StaminaCapacity);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.RestSiteRecovery, Is.Positive);
                Assert.That(navigation.CanRestoreStamina, Is.False);
                Assert.That(GameObject.Find("ReceivedAuraStamina"), Is.Null);

                navigation.RestoreStamina(-40);
                float depleted = navigation.CheckpointStamina;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(navigation.CheckpointStamina, Is.GreaterThan(depleted));
                Assert.That(GameObject.Find("ReceivedAuraStamina"), Is.Not.Null);

                navigation.RecoverStamina(100);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.RestSiteRecovery, Is.Positive);
                Assert.That(navigation.CheckpointStamina, Is.EqualTo(navigation.StaminaCapacity));
                Assert.That(GameObject.Find("ReceivedAuraStamina"), Is.Null);
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RevivedMemberUsesTheCurrentTerrainAfterContaminationDecays()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-ContaminationRevive-" + System.Guid.NewGuid().ToString("N"));
            string preferences = "TaskForce-ContaminationRevive-" + System.Guid.NewGuid().ToString("N");
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = preferences;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Contamination and revival";
                Click("Map01 Test Add medic");
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var medic = command.SquadMembers[0];
                var patient = command.SquadMembers[1];
                var actor = patient.GetComponent<Combatant>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(medic, false);
                medic.Progression.AwardExperience(3000);
                Assert.That(command.InvestSkill(medic, GrowthSkill.R, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(MapRoute.TryGround(new Vector2(-1045, -1195), out var point), Is.True);
                Assert.That(patient.Navigation.Agent.Warp(point), Is.True);
                Assert.That(medic.Navigation.Agent.Warp(point + Vector3.back * .55f), Is.True);
                var view = command.GetComponent<RtsInputController>().CameraController;
                view.FocusMapPoint(point);
                float uncontaminatedSpeed = actor.WalkSpeed;

                for (int pulse = 0; pulse < 7; pulse++) encounter.RecordTerrainDefeat(point, 4);
                encounter.AdvanceTerrainContamination(.1);
                Assert.That(encounter.TryReadVisibleTerrainContamination(point, out var contamination), Is.True);
                Assert.That(contamination.Value, Is.EqualTo(35));
                Assert.That(actor.WalkSpeed, Is.EqualTo(uncontaminatedSpeed * .95f).Within(.001));

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                medic = command.SquadMembers[0];
                patient = command.SquadMembers[1];
                actor = patient.GetComponent<Combatant>();
                Assert.That(actor.WalkSpeed, Is.EqualTo(uncontaminatedSpeed * .95f).Within(.001));
                Assert.That(encounter.TryReadVisibleTerrainContamination(point, out contamination), Is.True);
                Assert.That(contamination.Value, Is.EqualTo(35));
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                view = command.GetComponent<RtsInputController>().CameraController;
                Assert.That(hud.BuildTerrainDisplay(encounter, view.ViewCamera), Is.True);

                actor.ReceiveDirectHealthDamage(actor.CurrentHealth, allowLastStand: false);
                Assert.That(actor.CanRevive, Is.True);
                encounter.AdvanceTerrainContamination(175);
                Assert.That(encounter.TryReadVisibleTerrainContamination(point, out contamination), Is.True);
                Assert.That(contamination.Value, Is.Zero);
                Assert.That(hud.BuildTerrainDisplay(encounter, view.ViewCamera), Is.False);

                command.GetComponent<UnitSelection>().SelectSingle(medic, false);
                var skill = ClassSkills.Resurrection;
                Assert.That(skill.TryGetRank(1, out var rank), Is.True);
                var target = new SkillTarget(actor.transform.position, actor);
                Assert.That(command.UseSkill(medic, skill, target, false), Is.EqualTo(SkillResult.Preparing));
                medic.SkillOrders.Advance(Time.timeAsDouble + rank.Preparation + .02);
                Assert.That(medic.SkillOrders.Result, Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Alive, Is.True);
                Assert.That(actor.WalkSpeed, Is.EqualTo(uncontaminatedSpeed).Within(.001));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                PlayerPrefs.DeleteKey(preferences);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator QuickDisplayAndTerrainOverlayRespectLiveMap01Menus()
        {
            string preferences = "TaskForce-QuickDisplayModal-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), preferences);
            float originalScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = preferences;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Quick display modal";
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                var encounter = command.ActiveEncounter;
                Click("Toggle Quick Display");
                if (!command.Display.Shows(HudDisplay.TerrainContamination))
                    Click("Quick Display TerrainContamination");
                Click("Quick Display MapSupplies");
                bool suppliesVisible = command.Display.Shows(HudDisplay.MapSupplies);
                var edge = GameObject.Find("Quick Display Edge").GetComponent<RectTransform>();
                var panel = GameObject.Find("Quick Display Panel");
                var suppliesToggle = GameObject.Find("Quick Display MapSupplies").GetComponent<Button>();
                var screenPoint = RectTransformUtility.WorldToScreenPoint(null, edge.TransformPoint(edge.rect.center));
                Assert.That(hud.PointerOverQuickDisplay(screenPoint), Is.True);
                Assert.That(hud.ShowsTerrainOverlay(Time.unscaledTimeAsDouble), Is.True);

                double before = encounter.Evacuation.Elapsed;
                Assert.That(command.GetComponent<FormationPanel>().OpenContextEncyclopedia(null), Is.True);
                suppliesToggle.onClick.Invoke();
                yield return null;
                yield return null;
                Assert.That(encounter.Evacuation.Elapsed, Is.GreaterThan(before));
                Assert.That(hud.PointerOverQuickDisplay(screenPoint), Is.False);
                Assert.That(panel.activeInHierarchy, Is.False);
                Assert.That(hud.TerrainOverlayRequested(Time.unscaledTimeAsDouble), Is.True);
                Assert.That(hud.ShowsTerrainOverlay(Time.unscaledTimeAsDouble), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.MapSupplies), Is.EqualTo(suppliesVisible));

                Click("Encyclopedia Back");
                yield return null;
                yield return null;
                Assert.That(panel.activeInHierarchy, Is.True);
                Assert.That(hud.ShowsTerrainOverlay(Time.unscaledTimeAsDouble), Is.True);
                Assert.That(hud.PointerOverQuickDisplay(screenPoint), Is.True);

                Click("Open Map Notes");
                yield return null;
                yield return null;
                Assert.That(hud.MapNotesOpen, Is.True);
                Assert.That(panel.activeInHierarchy, Is.False);
                Assert.That(hud.ShowsTerrainOverlay(Time.unscaledTimeAsDouble), Is.False);
                Click("Close Map Notes");
                yield return null;
                yield return null;
                Assert.That(panel.activeInHierarchy, Is.True);
                Assert.That(hud.ShowsTerrainOverlay(Time.unscaledTimeAsDouble), Is.True);
                Assert.That(command.Display.Shows(HudDisplay.MapSupplies), Is.EqualTo(suppliesVisible));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                PlayerPrefs.DeleteKey(preferences);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator FormationAndPauseUseTheSameOptionsAndBlockWorldInput()
        {
            float originalScale = Time.timeScale;
            string realKey = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Formation Display Options");
                foreach (var viewport in new[] { new Vector2(960, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                    Assert.That(Map01Probe.DisplayMenuFits(viewport), Is.True, viewport.ToString());
                Click("Display Roster");
                Click("Display CameraHelp");
                Click("Display MapObjectives");
                Click("Display Contrast");
                Assert.That(command.Display.Shows(HudDisplay.Roster), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.CameraHelp), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.MapObjectives), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.Contrast), Is.True);
                Click("Back from Display Options");
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 8), Is.True);
                yield return null;
                yield return null;
                Assert.That(command.SquadMembers.Count, Is.EqualTo(8));
                Assert.That(GameObject.Find("Member cards"), Is.Null);
                command.GetComponent<UnitSelection>().SelectSingle(command.SquadMembers[0], false);
                yield return null;
                Assert.That(GameObject.Find("Camera and Training Tools"), Is.Null);
                Click("Unit Details Button");
                var tools = GameObject.Find("Camera and Training Tools").transform;
                Assert.That(tools.Find("Controls").gameObject.activeSelf, Is.False);
                Assert.That(GameObject.Find("Reset Camera"), Is.Not.Null);
                Click("Pause Match");
                Click("Open Display Options");
                yield return null;
                Assert.That(GameObject.Find("Pause Match"), Is.Null);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(command.AcceptsWorldInput, Is.False);
                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                command.GetComponent<RtsInputController>().IssueWorldMove(Vector2.one * 100);
                Assert.That(unit.Navigation.HasDestination, Is.False);
                Click("Display Roster");
                Click("Display CameraHelp");
                var input = command.GetComponent<RtsInputController>();
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(input.HandleEscape(), Is.False);
                Click("Resume Match");
                yield return null;
                yield return null;
                Assert.That(command.AcceptsWorldInput, Is.True);
                Assert.That(GameObject.Find("Select member 8"), Is.Not.Null);
                Assert.That(tools.Find("Controls").gameObject.activeSelf, Is.True);
                Assert.That(GameObject.Find("Pause Match"), Is.Not.Null);
                Assert.That(PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey), Is.EqualTo(realKey));
            }
            finally { Time.timeScale = originalScale; }
        }

        [UnityTest]
        public IEnumerator RosterTestMinimapFiltersHideOnlyPresentationAndPersistAcrossContinue()
        {
            string key = "taskforce.hud-filters-test." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float originalScale = Time.timeScale;
            string regularPreferences = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Minimap filters";
                Click("Map01 Test Add " + DevelopmentRoleCatalog.SupplyScanRoleId);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                unit.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(unit.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("energy"))), Is.True);
                Assert.That(command.DropInventory(unit, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                var input = command.GetComponent<RtsInputController>();
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SkillInputResult, Is.EqualTo(SkillResult.Applied));
                yield return null;

                var supplies = Object.FindFirstObjectByType<SupplyScanMapGraphic>();
                var facilities = GameObject.Find("Minimap general support facilities");
                var survey = GameObject.Find("Minimap supply survey");
                var shade = GameObject.Find("Minimap exploration shade").GetComponent<RawImage>();
                Assert.That(supplies.MarkerCount, Is.GreaterThan(0));
                Click("Pause Match");
                Click("Open Display Options");
                Click("Open Minimap Filters");
                Click("Display MapSupplies");
                Click("Display MapFacilities");
                Click("Display MapSurveyAreas");
                yield return null;
                Assert.That(supplies.gameObject.activeInHierarchy, Is.False);
                Assert.That(facilities.activeInHierarchy, Is.False);
                Assert.That(survey.activeInHierarchy, Is.False);
                Assert.That(shade.gameObject.activeInHierarchy, Is.True);
                var markers = new System.Collections.Generic.List<Vector3>();
                command.ActiveEncounter.ReadSupplyScanMarkers(markers, Time.timeAsDouble);
                Assert.That(markers, Is.Not.Empty);

                Click("Back from Minimap Filters");
                Click("Back from Display Options");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                Assert.That(command.ActiveEncounter, Is.Not.Null);
                Assert.That(GameObject.Find("Minimap scanned supplies"), Is.Null);
                Assert.That(GameObject.Find("Minimap general support facilities"), Is.Null);
                Assert.That(GameObject.Find("Minimap supply survey"), Is.Null);

                Click("Pause Match");
                Click("Open Display Options");
                Click("Open Minimap Filters");
                Click("Display MapSupplies");
                yield return null;
                supplies = Object.FindFirstObjectByType<SupplyScanMapGraphic>();
                Assert.That(supplies.MarkerCount, Is.GreaterThan(0));
                Assert.That(PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey), Is.EqualTo(regularPreferences));
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator RightEdgeDisplayChangesLiveRosterHudAndBlocksWorldPointer()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TaskForce-RightEdge-" + System.Guid.NewGuid().ToString("N"));
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            float previousScale = Time.timeScale;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                Assert.That(command.GetComponent<FormationPanel>().GetComponentsInChildren<Button>()
                    .Count(button => button.name.StartsWith("Map01 Test Add ", System.StringComparison.Ordinal) && button.interactable), Is.EqualTo(21));
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Right edge display";
                Click("Map01 Test Add " + DevelopmentRoleCatalog.SupplyScanRoleId);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                Assert.That(Time.timeScale, Is.GreaterThan(0));
                Click("Toggle Quick Display");
                yield return null;
                var panel = (RectTransform)GameObject.Find("Quick Display Panel").transform;
                var pointer = RectTransformUtility.WorldToScreenPoint(null, panel.TransformPoint(panel.rect.center));
                var input = command.GetComponent<RtsInputController>();
                Assert.That(input.AllowsSupplyPreview(pointer), Is.False);
                Click("Quick Display Names");
                Click("Quick Display Health");
                Click("Quick Display Levels");
                Click("Quick Display Placement");
                Click("Quick Display MapSupplies");
                yield return null;
                Assert.That(command.Display.Shows(HudDisplay.Names), Is.True);
                Assert.That(command.Display.Shows(HudDisplay.Health), Is.False);
                Assert.That(command.Display.Shows(HudDisplay.Levels), Is.True);
                Assert.That(command.Display.Shows(HudDisplay.Placement), Is.False);
                Assert.That(GameObject.Find("Minimap scanned supplies"), Is.Null);
                Assert.That(Time.timeScale, Is.GreaterThan(0));
                Click("Toggle Quick Display");
                Assert.That(panel.gameObject.activeInHierarchy, Is.False);
                Assert.That(input.AllowsSupplyPreview(pointer), Is.True);
                Click("Pause Match");
                Click("Open Display Options");
                Assert.That(GameObject.Find("Display Names").GetComponentInChildren<Text>().text,
                    Is.EqualTo(UiText.Get("DisplayToggle", UiText.Get("DisplayNames"), UiText.Get("DisplayOn"))));
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator TerrainDisplayDrawsTheVisiblePortionOfAMixedFloorTerraceCell()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.DeployIsolatedRoleRoster(new[] { ClassSkills.Rifleman }, 0, new TraitProfile()), Is.True);
            yield return null;

            var encounter = command.ActiveEncounter;
            var floors = command.FloorRules;
            var unit = command.SquadMembers[0];
            var deck = GameObject.Find("Forward base | Terrace 3 landing").GetComponent<BoxCollider>().bounds;
            var deckTop = new Vector3(deck.center.x, deck.max.y, deck.center.z);
            Assert.That(unit.Navigation.TrySpawnPosition(deckTop, .75f, out var position), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(position), Is.True);
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            floors.CycleFloor();
            floors.CycleFloor();
            floors.CycleFloor();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(3));
            yield return null;

            var rules = TerrainContaminationRules.Default;
            float size = rules.cellSize;
            var xCells = Mathf.FloorToInt(deck.min.x / size);
            var zCells = Mathf.FloorToInt(deck.min.z / size);
            TerrainContaminationCell cell = default;
            Vector3 center = default;
            for (int x = xCells; x <= Mathf.FloorToInt(deck.max.x / size) && cell.floor == 0; x++)
            for (int z = zCells; z <= Mathf.FloorToInt(deck.max.z / size) && cell.floor == 0; z++)
            {
                var area = new Rect(x * size, z * size, size, size);
                if (!encounter.TryVisibleTerrainSurface(area.center, 3, out var visibleCenter)) continue;
                var corners = new[] { area.min, new Vector2(area.min.x, area.max.y), area.max,
                    new Vector2(area.max.x, area.min.y) };
                bool crossesFloor = corners.Any(corner =>
                    floors.TryDisplayedTerrainSurface(Vector2.MoveTowards(corner, area.center, .255f), out _, out int floor) &&
                    floor != 3);
                if (!crossesFloor) continue;
                cell = new TerrainContaminationCell { x = x, z = z, floor = 3, value = 55 };
                center = visibleCenter;
            }
            Assert.That(cell.floor, Is.EqualTo(3), "An authored terrace cell must be visible at its center but cross a floor at a corner.");
            var saved = new TerrainContaminationCheckpoint { version = 1, rules = rules, cells = new[] { cell } };
            Assert.That(TerrainContamination.TryRestore(saved, command.MinimapLayout, 0, out var terrain), Is.True);
            typeof(Encounter).GetField("terrainContamination",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(encounter, terrain);

            var view = command.GetComponent<RtsInputController>().CameraController;
            view.FocusMapPoint(center);
            yield return null;
            var hud = Object.FindFirstObjectByType<PrototypeHud>();
            Assert.That(encounter.TryReadVisibleTerrainContamination(center, out var hovered), Is.True);
            Assert.That(hovered.Value, Is.EqualTo(55));
            Assert.That(hud.BuildTerrainDisplay(encounter, view.ViewCamera), Is.True);
            var mesh = (Mesh)typeof(PrototypeHud).GetField("terrainMesh",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(hud);
            foreach (var vertex in mesh.vertices)
            {
                Assert.That(encounter.TryReadVisibleTerrainContamination(vertex - Vector3.up * .045f, out var sample), Is.True);
                Assert.That(sample.Value, Is.EqualTo(55));
            }

            floors.CycleFloor();
            floors.CycleFloor();
            Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
            Assert.That(encounter.TryReadVisibleTerrainContamination(center, out _), Is.False);
            Assert.That(hud.BuildTerrainDisplay(encounter, view.ViewCamera), Is.False);
        }

        [UnityTest]
        public IEnumerator TerrainDisplayUsesLiveVisibilityAndKeepsPreviewSeparateFromPreferences()
        {
            string key = "taskforce.qa-terrain-display." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            string regular = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Contamination display";
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var view = command.GetComponent<RtsInputController>().CameraController;
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(MapRoute.TryGround(new Vector2(-1045, -1195), out var near), Is.True);
                Assert.That(command.SquadMembers[0].Navigation.Agent.Warp(near), Is.True);
                view.FocusMapPoint(near);
                yield return null;
                Assert.That(encounter.TryReadVisibleTerrainContamination(near, out var zero), Is.True);
                Assert.That(zero.Value, Is.Zero);
                var bounds = encounter.ExplorationShadeBounds;
                Vector3 far = default;
                bool hiddenGround = Enumerable.Range(0, 144).Any(cell =>
                {
                    var sample = Encounter.GroundExplorationSamplePoint(bounds, 12, cell % 12, cell / 12);
                    return Vector3.Distance(sample, near) > 350 && MapRoute.TryGround(MapRoute.Flat(sample), out far) &&
                        !encounter.CanExploreMapPoint(far);
                });
                Assert.That(hiddenGround, Is.True);
                encounter.RecordTerrainDefeat(far, 4);
                Assert.That(encounter.TerrainContaminationAt(far).Value, Is.Positive);
                Assert.That(encounter.TryReadVisibleTerrainContamination(far, out _), Is.False);
                Assert.That(hud.BuildTerrainDisplay(encounter, view.ViewCamera), Is.False);
                encounter.RecordTerrainDefeat(near, 1);
                Assert.That(encounter.TryReadVisibleTerrainContamination(near, out var visible), Is.True);
                Assert.That(visible.Value, Is.EqualTo(.5));
                Assert.That(hud.BuildTerrainDisplay(encounter, view.ViewCamera), Is.True);

                Assert.That(command.Display.Shows(HudDisplay.TerrainContamination), Is.False);
                Click("Toggle Quick Display");
                double now = Time.unscaledTimeAsDouble;
                string storedBeforePreview = PlayerPrefs.GetString(key);
                Click("Preview Terrain Contamination");
                Assert.That(hud.TerrainOverlayRequested(now + 9.99), Is.True);
                Assert.That(hud.TerrainOverlayRequested(now + 10.01), Is.False);
                yield return new WaitForSecondsRealtime(.15f);
                Click("Preview Terrain Contamination");
                Assert.That(hud.TerrainOverlayRequested(now + 10.01), Is.True);
                Assert.That(command.Display.Shows(HudDisplay.TerrainContamination), Is.False);
                Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(storedBeforePreview));
                Assert.That(Time.timeScale, Is.EqualTo(1));

                Click("Quick Display TerrainContamination");
                Assert.That(hud.TerrainOverlayRequested(now + 20), Is.True);
                var stored = new GameDisplayOptions();
                stored.UseIsolatedHudPreferences(key);
                Assert.That(stored.Shows(HudDisplay.TerrainContamination), Is.True);
                Assert.That(PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey), Is.EqualTo(regular));

                encounter.AdvanceTerrainContamination(5);
                Assert.That(encounter.TryReadVisibleTerrainContamination(near, out zero), Is.True);
                Assert.That(zero.Value, Is.Zero);
                Assert.That(hud.BuildTerrainDisplay(encounter, view.ViewCamera), Is.False);
                Click("Quick Display TerrainContamination");
                Assert.That(hud.TerrainOverlayRequested(now + 20), Is.False);
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SelectedFixedSupportOutlineLeavesTheFacilityMarkerUncovered()
        {
            string key = "TaskForce-FixedSupportSelectionOutline-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add " + DevelopmentRoleCatalog.SupplyScanRoleId);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                Assert.That(member.Navigation.TrySpawnPosition(Map01Probe.CampfirePad + Vector3.back * 3,
                    .6f, out var launch), Is.True);
                Assert.That(member.Navigation.Agent.Warp(launch), Is.True);
                member.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                Assert.That(command.ActiveEncounter.PlaceStaticSupport(member, 300), Is.True);
                yield return null;

                var details = new System.Collections.Generic.List<(System.Guid Id, SquadUnit Owner, Vector3 Position,
                    float Radius, double Remaining)>();
                command.ActiveEncounter.ReadStaticSupportDetails(details, Time.timeAsDouble);
                var minimap = GameObject.Find("Map01 Minimap").GetComponent<RectTransform>();
                var uv = PrototypeHud.MapCoordinates(command.MinimapLayout.Bounds, MapRoute.Flat(details.Single().Position));
                var screen = RectTransformUtility.WorldToScreenPoint(null,
                    minimap.TransformPoint(minimap.rect.min + Vector2.Scale(minimap.rect.size, uv)));
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.HandleMinimapClick(screen, null,
                    UnityEngine.EventSystems.PointerEventData.InputButton.Left, focused: true), Is.True);
                Canvas.ForceUpdateCanvases();

                var selection = Object.FindFirstObjectByType<StaticSupportSelectionGraphic>();
                var ordinary = selection.canvasRenderer.GetMesh();
                var ordinaryVertices = ordinary.vertices;
                var ordinaryTriangles = ordinary.triangles;
                var ordinaryColors = ordinary.colors32;
                var ordinaryRotation = selection.rectTransform.localRotation;
                Assert.That(ordinaryVertices, Has.Length.EqualTo(4));

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Color Vision");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;
                Canvas.ForceUpdateCanvases();

                Assert.That(selection.ShowFrame, Is.True);
                var frame = selection.canvasRenderer.GetMesh();
                var vertices = frame.vertices;
                var triangles = frame.triangles;
                Assert.That(vertices, Has.Length.EqualTo(8));
                Assert.That(triangles, Has.Length.EqualTo(24));

                var marker = Object.FindFirstObjectByType<StaticSupportMapGraphic>();
                var markerVertices = marker.canvasRenderer.GetMesh().vertices.Select(vertex =>
                    selection.rectTransform.InverseTransformPoint(marker.rectTransform.TransformPoint(vertex))).ToArray();
                Assert.That(markerVertices, Is.Not.Empty);
                float left = markerVertices.Min(point => point.x);
                float right = markerVertices.Max(point => point.x);
                float bottom = markerVertices.Min(point => point.y);
                float top = markerVertices.Max(point => point.y);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var corners = new[] { vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]] };
                    Assert.That(corners.All(point => point.x < left) || corners.All(point => point.x > right) ||
                        corners.All(point => point.y < bottom) || corners.All(point => point.y > top), Is.True,
                        "Each selection triangle must lie outside the facility marker.");
                }

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Color Vision");
                Click("Display Color Vision");
                Click("Display Color Vision");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;
                Canvas.ForceUpdateCanvases();

                Assert.That(command.Display.ColorVision, Is.EqualTo(ColorVisionMode.Off));
                Assert.That(selection.ShowFrame, Is.False);
                Assert.That(selection.rectTransform.localRotation, Is.EqualTo(ordinaryRotation));
                var restored = selection.canvasRenderer.GetMesh();
                CollectionAssert.AreEqual(ordinaryVertices, restored.vertices);
                CollectionAssert.AreEqual(ordinaryTriangles, restored.triangles);
                CollectionAssert.AreEqual(ordinaryColors, restored.colors32);
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ColorVisionDrawsDistinctGeneralFacilityGlyphsAndRestoresOrdinaryMarkers()
        {
            string key = "TaskForce-FacilityGlyphs-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var graphic = Object.FindFirstObjectByType<SupportFacilityMapGraphic>();
                var mapCenter = command.MinimapLayout.Bounds.center;
                var point = new Vector3(mapCenter.x, 0, mapCenter.y);
                var kinds = new[]
                {
                    InstallationKind.RestSite, InstallationKind.FieldInfirmary, InstallationKind.SupplyStorage,
                    InstallationKind.Light, InstallationKind.Generator, InstallationKind.Campfire,
                    InstallationKind.ReconRadar, InstallationKind.TrainingTankSupport
                };

                // Feed only presentation records to the live HUD graphic. No facility behavior is invoked.
                (Vector3[] Vertices, Color32[] Colors) RenderMarker(InstallationKind kind)
                {
                    var markers = (System.Collections.Generic.List<Encounter.SupportFacilityMarker>)graphic.Markers;
                    markers.Clear();
                    markers.Add(new Encounter.SupportFacilityMarker(System.Guid.NewGuid(), kind, point));
                    graphic.SetVerticesDirty();
                    Canvas.ForceUpdateCanvases();
                    var mesh = graphic.canvasRenderer.GetMesh();
                    return (mesh.vertices, mesh.colors32);
                }

                var ordinary = kinds.Select(RenderMarker).ToArray();
                Assert.That(ordinary.All(marker => marker.Vertices.Length == 4), Is.True);

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Color Vision");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;

                Assert.That(command.Display.UsesColorVisionCues, Is.True);
                var outline = (Color32)ColorVisionPalette.Outline;
                var glyphs = new System.Collections.Generic.HashSet<int>();
                for (int i = 0; i < kinds.Length; i++)
                {
                    var marker = RenderMarker(kinds[i]);
                    Assert.That(marker.Vertices.Length, Is.GreaterThan(8), kinds[i].ToString());
                    Assert.That(marker.Colors.Take(4), Is.All.EqualTo(outline));
                    CollectionAssert.AreEqual(ordinary[i].Vertices, marker.Vertices.Skip(4).Take(4));
                    var center = (ordinary[i].Vertices[0] + ordinary[i].Vertices[2]) / 2;
                    int mask = 0;
                    for (int j = 8; j < marker.Vertices.Length; j += 4)
                    {
                        var offset = (marker.Vertices[j] + marker.Vertices[j + 2]) / 2 - center;
                        int column = Mathf.RoundToInt(offset.x / 1.15f) + 1;
                        int row = 1 - Mathf.RoundToInt(offset.y / 1.15f);
                        Assert.That(column, Is.InRange(0, 2));
                        Assert.That(row, Is.InRange(0, 2));
                        mask |= 1 << (row * 3 + column);
                    }
                    Assert.That(glyphs.Add(mask), Is.True, $"{kinds[i]} shared a glyph.");
                }

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Color Vision");
                Click("Display Color Vision");
                Click("Display Color Vision");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;

                Assert.That(command.Display.ColorVision, Is.EqualTo(ColorVisionMode.Off));
                for (int i = 0; i < kinds.Length; i++)
                {
                    var marker = RenderMarker(kinds[i]);
                    CollectionAssert.AreEqual(ordinary[i].Vertices, marker.Vertices);
                    CollectionAssert.AreEqual(ordinary[i].Colors, marker.Colors);
                }
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ColorVisionDistinguishesSupplyAndFixedSupportMinimapMeshes()
        {
            string key = "TaskForce-MinimapResourceShapes-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add " + DevelopmentRoleCatalog.SupplyScanRoleId);
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                Assert.That(member.Navigation.TrySpawnPosition(Map01Probe.CampfirePad + Vector3.back * 3,
                    .6f, out var launch), Is.True);
                Assert.That(member.Navigation.Agent.Warp(launch), Is.True);
                member.transform.rotation = Quaternion.identity;
                Physics.SyncTransforms();
                Assert.That(command.ActiveEncounter.PlaceStaticSupport(member, 300), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                Assert.That(member.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup("energy"))), Is.True);
                Assert.That(command.DropInventory(member, 0, 1), Is.EqualTo(SupplyActionResult.EquipmentDropped));
                Assert.That(ClassSkills.SupplyScan.TryGetRank(1, out var scanRank), Is.True);
                Assert.That(command.ActiveEncounter.StartSupplyScan(member, scanRank), Is.True);
                yield return null;
                Canvas.ForceUpdateCanvases();

                var supplies = Object.FindFirstObjectByType<SupplyScanMapGraphic>().canvasRenderer;
                var support = Object.FindFirstObjectByType<StaticSupportMapGraphic>().canvasRenderer;
                var originalSupplies = supplies.GetMesh().vertices;
                var originalSupport = support.GetMesh().vertices;
                var supplyTint = supplies.GetMesh().colors32;
                var supportTint = support.GetMesh().colors32;
                Assert.That(originalSupplies.Length, Is.GreaterThanOrEqualTo(4));
                Assert.That(originalSupport, Has.Length.EqualTo(4));

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Color Vision");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;
                Canvas.ForceUpdateCanvases();

                var outlinedSupplies = supplies.GetMesh();
                var outlinedSupport = support.GetMesh();
                Assert.That(outlinedSupplies.vertexCount, Is.EqualTo(originalSupplies.Length * 2));
                Assert.That(outlinedSupport.vertexCount, Is.EqualTo(originalSupport.Length * 2));
                var outline = (Color32)ColorVisionPalette.Outline;
                Assert.That(outlinedSupplies.colors32.Take(4), Is.All.EqualTo(outline));
                Assert.That(outlinedSupport.colors32.Take(4), Is.All.EqualTo(outline));
                CollectionAssert.AreEqual(originalSupplies.Take(4), outlinedSupplies.vertices.Skip(4).Take(4));
                var originalCenter = (originalSupport[0] + originalSupport[2]) / 2;
                var updatedSupport = outlinedSupport.vertices;
                Assert.That(((updatedSupport[4] + updatedSupport[6]) / 2 - originalCenter).sqrMagnitude,
                    Is.LessThan(.00001f));
                Assert.That(updatedSupport[4].y, Is.EqualTo(updatedSupport[5].y), "The support marker has a flat top.");

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Color Vision");
                Click("Display Color Vision");
                Click("Display Color Vision");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;
                Canvas.ForceUpdateCanvases();

                Assert.That(command.Display.ColorVision, Is.EqualTo(ColorVisionMode.Off));
                CollectionAssert.AreEqual(originalSupplies, supplies.GetMesh().vertices);
                CollectionAssert.AreEqual(originalSupport, support.GetMesh().vertices);
                CollectionAssert.AreEqual(supplyTint, supplies.GetMesh().colors32);
                CollectionAssert.AreEqual(supportTint, support.GetMesh().colors32);
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ShowsApprovedExtremeContaminationNameInBothLanguages()
        {
            string key = "TaskForce-TerrainTierLabel-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            string previousLanguage = UiText.PreferredLanguage;
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                var input = command.GetComponent<RtsInputController>();
                var view = input.CameraController;
                member.Navigation.Stop();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                Vector3 point = member.transform.position;
                Assert.That(MapRoute.TryGround(MapRoute.Flat(point) + Vector2.right * 2, out var inspectionPoint), Is.True);
                view.FocusMapPoint(point);
                yield return null;

                var encounter = command.ActiveEncounter;
                Click("Toggle Quick Display");
                Click("Preview Terrain Contamination");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = view.ViewCamera.WorldToScreenPoint(inspectionPoint) });
                yield return null;
                yield return null;
                Assert.That(input.TryTerrainInspectionPoint(out _, out var hoveredPoint), Is.True);
                for (int i = 0; i < 17; i++) encounter.RecordTerrainDefeat(member.transform.position, 4);
                if (encounter.TerrainContaminationAt(hoveredPoint).Tier != 5)
                    for (int i = 0; i < 17; i++) encounter.RecordTerrainDefeat(hoveredPoint, 4);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(encounter.TerrainContaminationAt(member.transform.position).Tier, Is.EqualTo(5));

                var status = GameObject.Find("Skill Status").GetComponent<Text>();
                var hover = GameObject.Find("Terrain Contamination Hover Text").GetComponent<Text>();
                Assert.That(status.text, Does.Contain("EXTREME"));
                Assert.That(hover.text, Does.Contain("EXTREME"));
                Click("HUD Language Button");
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(UiText.IsKorean, Is.True);
                Assert.That(status.text, Does.Contain("초특급").And.Not.Contain("극심"));
                Assert.That(hover.text, Does.Contain("초특급").And.Not.Contain("극심"));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                Time.timeScale = previousScale;
                UiText.SetLanguage(previousLanguage, persist: false);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01ContaminationOverlayEncodesTierMarkersForColorVisionModes()
        {
            string key = "TaskForce-TerrainMarkers-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Terrain tier markers";
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var encounter = command.ActiveEncounter;
                var view = command.GetComponent<RtsInputController>().CameraController;
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(MapRoute.TryGround(new Vector2(-1045, -1195), out var point), Is.True);
                Assert.That(command.SquadMembers[0].Navigation.Agent.Warp(point), Is.True);
                view.FocusMapPoint(point);
                yield return null;
                encounter.RecordTerrainDefeat(point, 4);

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Color Vision");
                Click("Back from Display Options");
                Click("Resume Match");
                Click("Toggle Quick Display");
                Click("Preview Terrain Contamination");
                yield return null;

                var meshField = typeof(PrototypeHud).GetField("terrainMesh",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var mesh = (Mesh)meshField.GetValue(hud);
                Assert.That(mesh, Is.Not.Null);
                var markers = new System.Collections.Generic.List<Vector3>();
                mesh.GetUVs(0, markers);
                Assert.That(markers, Has.Count.EqualTo(5));
                Assert.That(markers.All(uv => uv.z == 1), Is.True, "Positive SAFE cell uses a dash.");
                CollectionAssert.AreEqual(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right, new Vector2(.5f, .5f) },
                    markers.Select(uv => (Vector2)uv));

                Click("Quick Display TerrainContamination");
                int[] additionalDefeats = { 6, 4, 2, 2, 2, 2 };
                for (int tier = 1; tier <= additionalDefeats.Length; tier++)
                {
                    for (int i = 0; i < additionalDefeats[tier - 1]; i++)
                        encounter.RecordTerrainDefeat(point, 4);
                    yield return null;
                    mesh.GetUVs(0, markers);
                    Assert.That(markers, Has.Count.EqualTo(5));
                    Assert.That(markers.All(uv => uv.z == tier + 1), Is.True, $"Tier {tier} uses {tier} pips.");
                }

                command.Display.SetColorVision(ColorVisionMode.Deutan);
                yield return null;
                mesh.GetUVs(0, markers);
                Assert.That(markers.All(uv => uv.z == 7) && markers.Count == 5, Is.True);
                command.Display.SetColorVision(ColorVisionMode.Tritan);
                yield return null;
                mesh.GetUVs(0, markers);
                Assert.That(markers.All(uv => uv.z == 7) && markers.Count == 5, Is.True);
                command.Display.SetColorVision(ColorVisionMode.Off);
                yield return null;
                mesh.GetUVs(0, markers);
                Assert.That(markers, Is.Empty);
                Assert.That(mesh.vertexCount, Is.EqualTo(5), "The ordinary tint geometry still renders.");
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01InvestsWithoutOpeningDetailsAndPersistsPanSpeedAndResolvedBundles()
        {
            string key = "taskforce.qa-fixes." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "QA fixes";
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var member = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                member.Progression.AwardExperience(100);
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Assert.That(hud.SkillInvestmentOpen, Is.True);
                Assert.That(GameObject.Find("Unit Details"), Is.Null);
                Assert.That(GameObject.Find("Growth AP Tab"), Is.Null);
                Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
                yield return null;

                var encounter = command.ActiveEncounter;
                var energy = InventoryCatalog.FindPickup("energy");
                Vector3 point = member.transform.position;
                var bundle = SupplyCrate.CreateBundle(point, energy, 3, 1, SupplySource.Dropped);
                var unaffected = SupplyCrate.CreateBundle(point + Vector3.right * 3, energy, 2, 1, SupplySource.Dropped);
                var supplies = (System.Collections.Generic.IList<SupplyCrate>)encounter.SupplyCrates;
                supplies.Add(bundle);
                supplies.Add(unaffected);
                Assert.That(encounter.NotifyGroundSupplyArea(sample => sample == point ? 1 : 0), Is.EqualTo(1));
                Assert.That(supplies.Contains(bundle), Is.False);
                Assert.That(bundle.ItemCount, Is.Zero);
                Assert.That(unaffected.ItemCount, Is.EqualTo(2));
                var affectedIds = new System.Collections.Generic.HashSet<System.Guid> { unaffected.EntityId };
                Assert.That(encounter.DeliverGroundSupplyArea(affectedIds, new DamageResult(true, false, 0, 0, 0)), Is.Zero);
                Assert.That(encounter.DeliverGroundSupplyArea(affectedIds, new DamageResult(true, false, 1, 0, 0)), Is.EqualTo(1));
                Assert.That(encounter.DeliverGroundSupplyArea(affectedIds, new DamageResult(true, false, 1, 0, 0)), Is.Zero);
                Assert.That(supplies.Contains(unaffected), Is.False);

                Vector3 hiddenPoint = default;
                bool groundFound = false;
                foreach (var offset in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    if (!MapRoute.TryGround(MapRoute.Flat(point + 500 * offset), out var ground) ||
                        !Encounter.TryResolveSpawnPoint(ground, out hiddenPoint) || encounter.CanSquadSee(hiddenPoint)) continue;
                    groundFound = true;
                    break;
                }
                Assert.That(groundFound, Is.True);
                var creature = encounter.SpawnMonster(hiddenPoint, "infected-standard");
                Assert.That(creature, Is.Not.Null);
                creature.SetOrder(Order.Stop);
                var model = creature.GetComponentInChildren<Renderer>();
                Assert.That(model, Is.Not.Null);
                Assert.That(model.forceRenderingOff, Is.True);
                encounter.AddTestFlare(creature.transform.position);
                yield return null;
                yield return null;
                Assert.That(encounter.IsCreaturePresented(creature), Is.True);
                Assert.That(model.forceRenderingOff, Is.False);

                Click("Pause Match");
                double pausedElapsed = encounter.StatisticsTime;
                Click("Match Speed 17");
                yield return new WaitForSecondsRealtime(.08f);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(encounter.StatisticsTime, Is.EqualTo(pausedElapsed));
                Click("Resume Match");
                Assert.That(Time.timeScale, Is.EqualTo(1.7f).Within(.001f));
                yield return new WaitForSecondsRealtime(.08f);
                Assert.That(encounter.StatisticsTime, Is.GreaterThan(pausedElapsed));

                Click("Pause Match");
                var speedReload = new GameDisplayOptions();
                speedReload.UseIsolatedHudPreferences(key);
                Assert.That(speedReload.MatchSpeed, Is.EqualTo(1.7f).Within(.001f));
                Click("Match Speed 10");
                Click("Pause Camera Speed");
                Click("Camera Pan Plus");
                Assert.That(command.Display.CameraScene.panPercent, Is.EqualTo(110));
                var reopened = new GameDisplayOptions();
                reopened.UseIsolatedHudPreferences(key);
                Assert.That(reopened.CameraScene.panPercent, Is.EqualTo(110));
                Click("Reset Camera Options");
                Assert.That(command.Display.CameraScene.panPercent, Is.EqualTo(100));
                reopened.UseIsolatedHudPreferences(key);
                Assert.That(reopened.CameraScene.panPercent, Is.EqualTo(100));
                Assert.That(reopened.MatchSpeed, Is.EqualTo(1f));
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator CompactInventoryDragTransfersAndDropsWithoutOpeningDetails()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-ItemDrag-" + System.Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Item drag";
                Click("Map01 Test Add medic");
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var source = command.SquadMembers[0];
                var receiver = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var camera = input.CameraController.ViewCamera;
                var item = new ItemInstance(InventoryCatalog.FindPickup("energy"));
                Assert.That(source.Inventory.TryStore(item), Is.True);
                selection.SelectSingle(source, false);
                input.CameraController.FocusMapPoint(receiver.transform.position);
                yield return null;

                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                {
                    button = UnityEngine.EventSystems.PointerEventData.InputButton.Left
                };
                int sourceSlot = FindSlot(source, item);
                var drag = DragSource(sourceSlot);
                drag.OnBeginDrag(pointer);
                pointer.position = new Vector2(-100, -100);
                drag.OnEndDrag(pointer);
                Assert.That(source.Inventory.At(sourceSlot), Is.SameAs(item));
                Assert.That(GameObject.Find("Inventory Panel"), Is.Null);

                Vector2 recipientPoint = camera.WorldToScreenPoint(receiver.transform.position + Vector3.up);
                Assert.That(input.TryReadInventoryDropPoint(recipientPoint, out var picked, out _), Is.True);
                Assert.That(picked, Is.EqualTo(receiver));
                drag.OnBeginDrag(pointer);
                pointer.position = recipientPoint;
                drag.OnEndDrag(pointer);
                Assert.That(source.Inventory.At(sourceSlot), Is.Not.SameAs(item));
                Assert.That(GameObject.Find("Inventory Panel"), Is.Null);

                int receiverSlot = FindSlot(receiver, item);
                selection.SelectSingle(receiver, false);
                yield return null;
                Vector2 groundScreen = default;
                Vector3 resolved = default;
                bool found = false;
                foreach (var direction in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    Vector3 near = receiver.transform.position + 2f * direction;
                    Vector2 screenPoint = camera.WorldToScreenPoint(near);
                    if (!input.TryReadInventoryDropPoint(screenPoint, out picked, out var ground) ||
                        picked != null || !command.ActiveEncounter.TryResolveInventoryDrop(receiver, ground, out resolved)) continue;
                    groundScreen = screenPoint;
                    found = true;
                    break;
                }
                Assert.That(found, Is.True);
                drag = DragSource(receiverSlot);
                drag.OnBeginDrag(pointer);
                pointer.position = groundScreen;
                drag.OnEndDrag(pointer);
                Assert.That(receiver.Inventory.At(receiverSlot), Is.Not.SameAs(item));
                var dropped = command.ActiveEncounter.SupplyCrates.Single(crate => crate.MarkerItem == item);
                Assert.That(Vector3.Distance(resolved, dropped.Position), Is.LessThan(.05f));
                Assert.That(GameObject.Find("Inventory Panel"), Is.Null);
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static int FindSlot(SquadUnit unit, ItemInstance item) =>
                Enumerable.Range(0, UnitInventory.GeneralSlots).Single(slot => unit.Inventory.At(slot) == item);

            static InventoryDragSource DragSource(int slot) =>
                GameObject.Find("Inventory F" + (slot + 1)).GetComponent<InventoryDragSource>();
        }

        [UnityTest]
        public IEnumerator CompactInventoryDragRejectsAStackThatChangedUnderThePointer()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-DragStack-" + System.Guid.NewGuid().ToString("N"));
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Drag stack identity";
                Click("Map01 Test Add medic");
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var source = command.SquadMembers[0];
                var receiver = command.SquadMembers[1];
                var definition = InventoryCatalog.FindPickup("energy");
                var first = new ItemInstance(definition);
                var next = new ItemInstance(definition);
                Assert.That(source.Inventory.TryStore(first), Is.True);
                Assert.That(source.Inventory.TryStore(next), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(i => source.Inventory.At(i) == first);
                command.GetComponent<UnitSelection>().SelectSingle(source, false);
                var input = command.GetComponent<RtsInputController>();
                input.CameraController.FocusMapPoint(receiver.transform.position);
                yield return null;

                var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                {
                    button = UnityEngine.EventSystems.PointerEventData.InputButton.Left,
                    position = input.CameraController.ViewCamera.WorldToScreenPoint(receiver.transform.position + Vector3.up)
                };
                Assert.That(input.TryReadInventoryDropPoint(pointer.position, out var picked, out _), Is.True);
                Assert.That(picked, Is.SameAs(receiver));
                var drag = GameObject.Find("Inventory F" + (slot + 1)).GetComponent<InventoryDragSource>();
                drag.OnBeginDrag(pointer);
                var arriving = new ItemInstance(definition);
                Assert.That(source.Inventory.TryStore(arriving), Is.True);
                var ids = new[] { first.InstanceId, next.InstanceId, arriving.InstanceId };
                Assert.That(source.Inventory.ItemsAt(slot).Select(item => item.InstanceId), Is.EqualTo(ids));
                drag.OnDrag(pointer);
                drag.OnEndDrag(pointer);

                Assert.That(source.Inventory.ItemsAt(slot).Select(item => item.InstanceId), Is.EqualTo(ids));
                Assert.That(receiver.Inventory.Count(definition.Id), Is.Zero);
                Assert.That(GameObject.Find("Inventory Panel"), Is.Null);

                drag.OnBeginDrag(pointer);
                drag.OnEndDrag(pointer);
                Assert.That(source.Inventory.Count(definition.Id), Is.Zero);
                int receivedSlot = Enumerable.Range(0, UnitInventory.GeneralSlots)
                    .Single(i => receiver.Inventory.At(i)?.InstanceId == first.InstanceId);
                Assert.That(receiver.Inventory.ItemsAt(receivedSlot).Select(item => item.InstanceId), Is.EqualTo(ids));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator ResourceRefillAndSelfAidPreserveOrdinaryMap01Movement()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-MovingSupport-" + System.Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var teamName = GameObject.Find("Team Name").GetComponent<InputField>();
                Assert.That(teamName.text, Is.EqualTo("TaskForce"));
                teamName.text = "Moving support";
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                Assert.That(command.TeamName, Is.EqualTo("Moving support"));
                var unit = command.SquadMembers[0];
                Assert.That(unit.Navigation.StaminaPolicy.running.Enabled, Is.True);
                var actor = unit.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var primary = unit.Inventory.At(UnitInventory.PrimarySlot);
                if (unit.Inventory.ReserveCount > 0)
                    Assert.That(unit.Inventory.Drop(UnitInventory.ReserveSlot, unit.Inventory.ReserveCount), Is.Not.Null);
                while (primary.LoadedRounds > 0) primary.SpendRound();

                double now = Time.timeAsDouble;
                actor.AdvanceMagazineAction(now);
                Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
                Assert.That(unit.Inventory.TryStore(new ItemInstance(ItemDefinition.Magazine)), Is.True);
                actor.AdvanceMagazineAction(now);
                double refill = actor.MagazineActionSeconds(now);
                Assert.That(refill, Is.Positive);
                actor.AdvanceMagazineAction(now);
                Assert.That(actor.MagazineActionSeconds(now), Is.EqualTo(refill));

                Vector3 start = unit.transform.position;
                bool moved = new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }.Any(direction =>
                    MapRoute.TryGround(MapRoute.Flat(start + 12f * direction), out var point) &&
                    command.MoveSelected(point).MovedCount > 0);
                Assert.That(moved, Is.True);
                Assert.That(actor.MagazineActionSeconds(now), Is.EqualTo(refill));
                Assert.That(unit.Inventory.ReserveCount, Is.EqualTo(1));
                actor.AdvanceMagazineAction(now + refill + .01);
                actor.AdvanceMagazineAction(now + refill + .02);
                Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
                Assert.That(primary.LoadedRounds, Is.Positive);
                Assert.That(unit.Inventory.ReserveCount, Is.Zero);
                Assert.That(actor.OrdinaryTravelInProgress, Is.True);

                Assert.That(actor.RegisterGameMalfunction(now), Is.True);
                Assert.That(command.RequestMagazineAction(MagazineAction.Repair), Is.True);
                double recovery = actor.MagazineActionSeconds(now);
                Assert.That(recovery, Is.Positive);
                Assert.That(actor.OrdinaryTravelInProgress, Is.True);
                actor.AdvanceMagazineAction(now + recovery + .01);
                Assert.That(actor.CurrentMagazineAction, Is.EqualTo(MagazineAction.None));
                Assert.That(actor.HasGameMalfunction, Is.False);
                Assert.That(actor.OrdinaryTravelInProgress, Is.True);

                unit.Progression.AwardExperience(450);
                Assert.That(command.InvestSkill(unit, GrowthSkill.Training, 0), Is.EqualTo(InvestmentResult.Applied));
                actor.Damage(45);
                double injured = actor.CurrentHealth;
                Assert.That(command.UseSkill(unit, SkillCatalog.SelfAid, new SkillTarget(start), append: false),
                    Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.CurrentHealth, Is.GreaterThan(injured));
                Assert.That(actor.OrdinaryTravelInProgress, Is.True);
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator OrdinaryConsumablesCommitImmediatelyAfterMap01Validation()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-InstantItems-" + System.Guid.NewGuid().ToString("N"));
            float scale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Map01 Test Add medic");
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var giver = command.SquadMembers[0];
                var recipient = command.SquadMembers[1];
                var actor = giver.GetComponent<Combatant>();
                var other = recipient.GetComponent<Combatant>();
                command.GetComponent<UnitSelection>().SelectSingle(giver, false);
                var charge = new ItemInstance(InventoryCatalog.FindPickup("energy"));
                Assert.That(giver.Inventory.TryStore(charge), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(i => giver.Inventory.At(i) == charge);
                Assert.That(actor.TrySpendEnergy(20), Is.True);
                double depleted = actor.Energy;
                Assert.That(command.UseInventorySlot(slot), Is.EqualTo(SupplyActionResult.ItemApplied));
                Assert.That(actor.Energy, Is.GreaterThan(depleted));
                Assert.That(giver.Inventory.At(slot), Is.Not.SameAs(charge));
                Assert.That(giver.Inventory.IsUsing, Is.False);

                var treatment = new ItemInstance(ItemDefinition.ForSupply(command.EncyclopediaEquipment.Supplies.treatment));
                Assert.That(giver.Inventory.TryStore(treatment), Is.True);
                slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(i => giver.Inventory.At(i) == treatment);
                Assert.That(command.SelectManualInventorySlot(slot), Is.EqualTo(SupplyActionResult.AimItem));
                Assert.That(command.ConfirmManualAid(giver, slot, treatment, null), Is.EqualTo(SupplyActionResult.ItemUnavailable));
                Assert.That(giver.Inventory.At(slot), Is.SameAs(treatment));
                Assert.That(giver.Navigation.Agent.Warp(recipient.transform.position), Is.True);
                other.Damage(70);
                double injured = other.CurrentHealth;
                Assert.That(command.ConfirmManualAid(giver, slot, treatment, recipient), Is.EqualTo(SupplyActionResult.Healed));
                Assert.That(other.CurrentHealth, Is.GreaterThan(injured));
                Assert.That(giver.Inventory.At(slot), Is.Not.SameAs(treatment));
                Assert.That(command.CaptureManualAid(), Is.Null);
                Assert.That(command.ConfirmManualAid(giver, slot, treatment, recipient), Is.EqualTo(SupplyActionResult.ItemUnavailable));
            }
            finally
            {
                Time.timeScale = scale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [Test]
        public void MagazineLabelsAreLocalizedAndQuantitiesStaySeparate()
        {
            Assert.That(UiText.ItemName(ItemDefinition.Magazine, false), Is.EqualTo("Magazine"));
            Assert.That(UiText.ItemName(ItemDefinition.Magazine, true), Is.EqualTo("탄창"));
            Assert.That(UiText.ItemName(ItemDefinition.MagazineBox, false), Is.EqualTo("Magazine Box"));
            Assert.That(UiText.ItemName(ItemDefinition.MagazineBox, true), Is.EqualTo("탄창 박스"));
            Assert.That(UiText.English("InventoryBoxContents", "Magazine Box", 2, 8), Is.EqualTo("Magazine Box 2/8"));
            Assert.That(UiText.Format("InventoryBoxContents", true, "탄창 박스", 2, 8), Is.EqualTo("탄창 박스 2/8"));
        }

        [UnityTest]
        public IEnumerator ColorVisionChoicesApplyFromTheMap01PauseMenuAndRestoreSeparately()
        {
            string key = "taskforce.color-vision-test." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            string regular = PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey);
            float previousScale = Time.timeScale;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                Assert.That(command.Display.ColorVision, Is.EqualTo(ColorVisionMode.Off));
                Click("Map01 Test Add rifleman");
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var selected = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(selected, false);
                yield return null;
                var marker = GameObject.Find("Minimap friendly 1").GetComponent<Image>();
                var other = GameObject.Find("Minimap friendly 2").GetComponent<Image>();
                var enemy = Object.FindFirstObjectByType<VisibleCreatureMapGraphic>();
                Assert.That(marker.GetComponent<Outline>().enabled, Is.False);
                Assert.That(enemy.color, Is.EqualTo(new Color(1f, .29f, .28f)));

                Click("Pause Match");
                Click("Open Display Options");
                Click("Display Contrast");
                foreach (var mode in new[] { ColorVisionMode.Protan, ColorVisionMode.Deutan, ColorVisionMode.Tritan, ColorVisionMode.Off })
                {
                    Click("Display Color Vision");
                    Assert.That(command.Display.ColorVision, Is.EqualTo(mode));
                    Assert.That(command.Display.Shows(HudDisplay.Contrast), Is.True);
                    yield return null;
                    Assert.That(enemy.DisplayMode, Is.EqualTo(mode));
                    Assert.That(marker.GetComponent<Outline>().enabled, Is.EqualTo(mode != ColorVisionMode.Off));
                    if (mode != ColorVisionMode.Off)
                    {
                        var palette = ColorVisionPalette.For(mode);
                        Assert.That(enemy.color, Is.EqualTo(palette.Enemy));
                        Assert.That(marker.color, Is.EqualTo(palette.Selected));
                        Assert.That(other.color, Is.EqualTo(palette.Friend));
                        Assert.That(marker.transform.Find("Active friendly vertical bar").gameObject.activeSelf, Is.True);
                    }
                }
                Click("Display Color Vision");
                Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;
                Assert.That(Time.timeScale, Is.GreaterThan(0));
                Assert.That(selected.IsSelected, Is.True);

                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var reopened = Object.FindFirstObjectByType<UnitCommand>().Display;
                Assert.That(reopened.ColorVision, Is.EqualTo(ColorVisionMode.Protan));
                Assert.That(reopened.Shows(HudDisplay.Contrast), Is.True);
                Assert.That(PlayerPrefs.GetString(GameDisplayOptions.PreferenceKey), Is.EqualTo(regular));
            }
            finally
            {
                Time.timeScale = previousScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SkillHoverComparesInvestmentRanksAndShowsCurrentCombatHudState()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "TaskForce-SkillHover-" + System.Guid.NewGuid().ToString("N"));
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var unit = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                yield return null;
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                var skill = GameObject.Find("Skill Q");
                Hover(skill);
                yield return null;
                Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text,
                    Does.Contain(UiText.Get("SkillTooltipUnlearned")));
                Exit(skill);

                unit.Progression.AwardExperience(450);
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                var row = GameObject.Find("Growth Q");
                Hover(row);
                yield return null;
                var preview = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>();
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipNext", 1)));
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipRank", 4)));
                Assert.That(ClassSkills.FirstAid.TryGetRank(2, out var levelTwo), Is.True);
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipHeal", (double)levelTwo.Healing)));
                Click("Invest Q");
                yield return null;
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipCurrent", 1)));
                Assert.That(preview.text, Does.Contain(UiText.Get("SkillTooltipNext", 2)));
                Assert.That(hud.CloseSkillInvestment(), Is.True);
                Assert.That(preview.gameObject.activeInHierarchy, Is.False);

                Hover(skill);
                yield return null;
                string current = GameObject.Find("Training Tooltip").GetComponent<Text>().text;
                Assert.That(current, Does.Contain(UiText.Get("SkillTooltipCurrent", 1)));
                Assert.That(current, Does.Contain(UiText.Get("SkillNone")));
                Assert.That(current, Does.Not.Contain(UiText.Get("SkillTooltipRank", 4)));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void Hover(GameObject go) => Pointer(go, UnityEngine.EventSystems.EventTriggerType.PointerEnter);
            static void Exit(GameObject go) => Pointer(go, UnityEngine.EventSystems.EventTriggerType.PointerExit);
            static void Pointer(GameObject go, UnityEngine.EventSystems.EventTriggerType type)
            {
                var trigger = go.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                trigger.triggers.Single(entry => entry.eventID == type).callback.Invoke(data);
            }
        }

        [UnityTest]
        public IEnumerator Map01InvestmentDamageBadgeUsesLocalizedDefinitionAndHidesForSupport()
        {
            string key = "taskforce.investment-damage-test." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            string previousLanguage = UiText.PreferredLanguage;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add machine-gunner");
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(command.SquadMembers[0], false);
                yield return null;
                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                var row = GameObject.Find("Growth W");
                var badge = row.transform.Find("Damage Type Badge").GetComponent<Text>();
                Assert.That(badge.gameObject.activeInHierarchy, Is.True);
                Assert.That(badge.text, Is.EqualTo("F"));

                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                Hover(badge.gameObject);
                var tooltip = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>();
                Assert.That(tooltip.text, Does.Contain("Damage type: Fire"));
                Assert.That(tooltip.text.Split('\n').Count(line => line == "Damage type: Fire"), Is.EqualTo(1));

                command.Display.SetColorVision(ColorVisionMode.Tritan);
                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                yield return new WaitForSecondsRealtime(.2f);
                Assert.That(UiText.IsKorean, Is.True);
                Assert.That(tooltip.text, Does.Contain("피해 유형: 화염"));
                Assert.That(tooltip.text, Does.Not.Contain("Damage type: Fire"));
                Assert.That(badge.text, Is.EqualTo("F"));
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                selection.SelectSingle(command.SquadMembers[1], false);
                yield return null;
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                Hover(row);
                Assert.That(badge.gameObject.activeInHierarchy, Is.False);
                Assert.That(tooltip.text, Does.Not.Contain("피해 유형"));
                Assert.That(UiText.DamageTooltip((GameDamageType)255), Is.Null);
            }
            finally
            {
                UiText.SetLanguage(previousLanguage, persist: false);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void Hover(GameObject control)
            {
                var trigger = control.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                trigger.triggers.Single(entry => entry.eventID == UnityEngine.EventSystems.EventTriggerType.PointerEnter)
                    .callback.Invoke(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
            }
        }

        [UnityTest]
        public IEnumerator Map01ElectronicWarfareRankPreviewMatchesSupportHudAfterResume()
        {
            string key = "taskforce.survey-skill-preview." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            string previousLanguage = UiText.PreferredLanguage;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            UiText.SetLanguage(UiText.EnglishCode, persist: false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add electronic-warfare-specialist");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                member.Progression.AwardExperience(100000);
                Invest(GrowthSkill.Q, 2);
                Invest(GrowthSkill.W, 1);
                Invest(GrowthSkill.E, 1);
                Invest(GrowthSkill.Training, 3);

                var actor = member.GetComponent<Combatant>();
                string facility = UiText.Get("SkillSurveyFacilityTooltip", 200, actor.FacilityWorkReach, 2, 180, 27, 180);
                string exercise = UiText.Get("SkillManaPracticeTooltip", 100, 100, 54, 120);
                Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
                Assert.That(Hover("Growth Q", "Investment Skill Tooltip"),
                    Does.Contain("W / E / R MP cost reduced by 5%").And.Contain("W / E / R MP cost reduced by 20%"));
                Assert.That(Hover("Growth W", "Investment Skill Tooltip"), Does.Contain(facility)
                    .And.Contain(UiText.Get("SkillSurveyConcealmentRadius", 250)));
                Assert.That(Hover("Growth E", "Investment Skill Tooltip"), Does.Contain(exercise)
                    .And.Contain(UiText.Get("SkillManaPracticeTooltip", 250, 100, 54, 120)));
                Assert.That(Object.FindFirstObjectByType<PrototypeHud>().CloseSkillInvestment(), Is.True);

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                member = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(member.Progression.SkillRank(GrowthSkill.Q), Is.EqualTo(2));
                Assert.That(member.Progression.SkillRank(GrowthSkill.Training), Is.EqualTo(3));
                foreach (var (slot, expected) in new[] { ("Q", "W / E / R MP cost reduced by 10%"), ("W", facility), ("E", exercise) })
                {
                    Pointer("Skill " + slot, UnityEngine.EventSystems.EventTriggerType.PointerEnter);
                    yield return null;
                    Assert.That(GameObject.Find("Training Tooltip").GetComponent<Text>().text, Does.Contain(expected), slot);
                    Pointer("Skill " + slot, UnityEngine.EventSystems.EventTriggerType.PointerExit);
                }

                void Invest(GrowthSkill skill, int ranks)
                {
                    for (int rank = 0; rank < ranks; rank++)
                        Assert.That(command.InvestSkill(member, skill, rank), Is.EqualTo(InvestmentResult.Applied));
                }
            }
            finally
            {
                UiText.SetLanguage(previousLanguage, persist: false);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static string Hover(string control, string tooltip)
            {
                Pointer(control, UnityEngine.EventSystems.EventTriggerType.PointerEnter);
                var text = GameObject.Find(tooltip).GetComponent<Text>().text;
                Pointer(control, UnityEngine.EventSystems.EventTriggerType.PointerExit);
                return text;
            }

            static void Pointer(string control, UnityEngine.EventSystems.EventTriggerType type)
            {
                var trigger = GameObject.Find(control).GetComponent<UnityEngine.EventSystems.EventTrigger>();
                var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                trigger.triggers.Single(entry => entry.eventID == type).callback.Invoke(data);
            }
        }

        [UnityTest]
        public IEnumerator Map01WireInvestmentComparisonReadsCurrentTrainingBeforeAndAfterContinue()
        {
            string key = "taskforce.wire-rank-preview." + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add infiltration-specialist");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                member.Progression.AwardExperience(100000);
                Assert.That(command.InvestSkill(member, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                for (int rank = 0; rank < 3; rank++)
                    Assert.That(command.InvestSkill(member, GrowthSkill.Training, rank), Is.EqualTo(InvestmentResult.Applied));

                var hud = Object.FindFirstObjectByType<PrototypeHud>();
                Assert.That(hud.ToggleSkillInvestment(), Is.True);
                ExpectRanges(150, 200, 250, 300);
                Assert.That(command.InvestSkill(member, GrowthSkill.Training, 3), Is.EqualTo(InvestmentResult.Applied));
                ExpectRanges(200, 250, 300, 350);
                Assert.That(hud.CloseSkillInvestment(), Is.True);

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable) Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;

                member = command.SquadMembers[0];
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(Object.FindFirstObjectByType<PrototypeHud>().ToggleSkillInvestment(), Is.True);
                ExpectRanges(200, 250, 300, 350);
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void ExpectRanges(params int[] expected)
            {
                var trigger = GameObject.Find("Growth E").GetComponent<UnityEngine.EventSystems.EventTrigger>();
                var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                trigger.OnPointerEnter(data);
                string text = GameObject.Find("Investment Skill Tooltip").GetComponent<Text>().text;
                var ranks = text.Split('\n').Skip(1).ToArray();
                Assert.That(ranks, Has.Length.EqualTo(expected.Length));
                for (int i = 0; i < expected.Length; i++)
                    Assert.That(ranks[i], Does.Contain(UiText.Get("SkillTooltipRange", expected[i]))
                        .And.Contain(UiText.Get("SkillTooltipMp", 40)).And.Contain(UiText.Get("SkillTooltipCd", 45)));
                trigger.OnPointerExit(data);
            }
        }

        [UnityTest]
        public IEnumerator Map01ExhaustionHudUpdatesWhenSprintBindingChanges()
        {
            string key = "TaskForce-ExhaustionHud-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers.Single();
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                var navigation = member.Navigation;
                Vector3 origin = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(member, origin, Vector3.back), Is.True);
                origin = member.transform.position;
                var stamina = navigation.StaminaPolicy.running;
                navigation.RestoreMovementState(new SquadMemberCheckpoint
                {
                    runStamina = new RunStaminaState { exhaustedRemaining = stamina.exhaustedDuration, warningUsed = true }
                }, Time.timeAsDouble);
                Assert.That(command.MoveSelected(origin + Vector3.back * 12).MovedCount, Is.EqualTo(1));
                yield return new WaitForSeconds(.2f);

                var label = GameObject.Find("Selected Unit Sprint").GetComponent<Text>();
                var bindings = command.Display.Shortcuts;
                string exhausted = UiText.Get("SprintExhausted");
                Assert.That(navigation.Exhausted, Is.True);
                Assert.That(navigation.CheckpointStamina, Is.Zero);
                Assert.That(navigation.IsSprinting, Is.False);
                Assert.That(Vector3.Distance(member.transform.position, origin), Is.GreaterThan(.05f));
                Assert.That(label.text, Is.EqualTo(UiText.Get("SprintStatus", exhausted, 0, "T")));

                Assert.That(bindings.Bind(ShortcutAction.Sprint, UnityEngine.InputSystem.Key.J, out _),
                    Is.EqualTo(ShortcutBindResult.Applied));
                yield return null;
                yield return null;

                string sprintKey = bindings.KeyLabel(ShortcutAction.Sprint);
                Assert.That(label.text, Is.EqualTo(UiText.Get("SprintStatus", exhausted, 0, sprintKey)));
                Assert.That(label.text, Does.Contain("   |   " + sprintKey + " "));

                yield return new WaitForSeconds(stamina.exhaustedDuration);
                Assert.That(navigation.Exhausted, Is.False);
                Assert.That(navigation.CheckpointStamina, Is.Positive);
                Assert.That(label.text, Is.EqualTo(UiText.Get("SprintStatus", UiText.Get("Walking"),
                    navigation.SprintPercent, sprintKey)));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01RecoveryFacilityShowsItsOwnerInTheSelectedFacilityHud()
        {
            string key = "TaskForce-RecoveryFacilityOwner-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            string previousLanguage = UiText.PreferredLanguage;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                Assert.That(UiText.KoreanAvailable, Is.True);
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add engineer");
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var owner = command.SquadMembers[0];
                owner.name = "Engineer " + owner.DeploymentMember.Id;
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(owner, false);
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, pad, Vector3.back), Is.True);
                var kit = new ItemInstance(InventoryCatalog.FindPickup("field-infirmary"));
                Assert.That(owner.Inventory.TryStore(kit), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => owner.Inventory.At(index) == kit);
                Assert.That(command.PlaceInventoryFlare(owner, slot, kit, pad), Is.EqualTo(SupplyActionResult.Installing));
                encounter.AdvanceInstallations(Time.timeAsDouble + kit.Definition.Duration + .01, .01f);
                var clinic = encounter.Installations.Single();
                selection.SelectSingle(command.SquadMembers[1], false);
                yield return null;

                Click("Combat Inventory Details");
                yield return null;
                Click("Open allied supplies");
                Click("Allied supply 1");
                Assert.That(command.GetComponent<RtsInputController>().SelectedInstallation, Is.SameAs(clinic));
                var status = GameObject.Find("Installation status").GetComponent<Text>();
                ExpectStatus("Owner ");
                Click("HUD Language Button");
                Assert.That(UiText.IsKorean, Is.True);
                ExpectStatus("소유자 ");
                Assert.That(status.text, Does.Not.Contain("Engineer"));

                void ExpectStatus(string ownerLabel)
                {
                    var (radius, rate) = clinic.RecoveryArea;
                    Assert.That(status.text, Does.Contain(UiText.Get("InstallationFieldInfirmary"))
                        .And.Contain(ownerLabel + UiText.MemberDisplayName(owner))
                        .And.Contain($"HP {Mathf.CeilToInt((float)clinic.Health)}/{clinic.MaximumHealth}")
                        .And.Contain(UiText.Get("FieldInfirmaryGuide", radius, rate)));
                    Assert.That(status.rectTransform.rect.height, Is.GreaterThanOrEqualTo(status.preferredHeight));
                }
            }
            finally
            {
                UiText.SetLanguage(previousLanguage, persist: false);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator Map01SurveyFacilityMarkerTracksTheDisplayedSurfaceWhenCyclingSquad()
        {
            string key = "TaskForce-SurveyMarkerFloor-" + System.Guid.NewGuid().ToString("N");
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), key);
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.Map01RosterTestHudPreferenceOverride = key;
            UnitCommand.SelectMap01RosterTest(false);
            GameObject overheadDeck = null;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                Click("Map01 Test Add " + DevelopmentRoleCatalog.ElectronicWarfareRoleId);
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var floors = command.FloorRules;
                var owner = command.SquadMembers[0];
                var observer = command.SquadMembers[1];
                var input = command.GetComponent<RtsInputController>();
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(owner, pad, Vector3.back), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(owner, false);
                Assert.That(ClassSkills.SurveyFacility.TryGetRank(1, out var rank), Is.True);
                Assert.That(encounter.PlaceSurveyFacility(owner.GetComponent<Combatant>(), pad, 0, rank), Is.True);
                var facility = encounter.Installations.Single();
                var graphic = Object.FindFirstObjectByType<SurveyFacilityMapGraphic>();
                Assert.That(graphic, Is.Not.Null);

                // Give the ground fixture an overhead surface without changing the authored map.
                overheadDeck = new GameObject("Survey marker floor fixture") { layer = LayerMask.NameToLayer("Ground") };
                overheadDeck.transform.position = facility.transform.position + Vector3.up * 4.9f;
                overheadDeck.AddComponent<BoxCollider>().size = new Vector3(6, .2f, 6);
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", overheadDeck.AddComponent<MapFloorSurface>());
                var lower = GameObject.Find("Forward base | Floor 1 massing").GetComponent<BoxCollider>().bounds;
                var upper = GameObject.Find("Forward base | Floor 2 massing").GetComponent<BoxCollider>().bounds;
                var ledge = new Vector3(lower.center.x, lower.max.y, (lower.max.z + upper.max.z) * .5f);
                Assert.That(observer.Navigation.TrySpawnPosition(ledge, .75f, out var upperPosition), Is.True);
                Assert.That(observer.Navigation.Agent.Warp(upperPosition), Is.True);
                Physics.SyncTransforms();
                yield return null;
                Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
                Assert.That(graphic.MarkerCount, Is.EqualTo(1));

                input.CycleAndFocusSquadMember();
                yield return null;
                yield return null;
                Assert.That(command.ActiveSkillUnit, Is.SameAs(observer));
                Assert.That(floors.DisplayedFloor, Is.EqualTo(2));
                Assert.That(floors.IsExplorationFloorDisplayed(facility.transform.position), Is.False);
                Assert.That(graphic.MarkerCount, Is.Zero);
                Assert.That(facility.Active, Is.True);

                input.CycleAndFocusSquadMember();
                yield return null;
                yield return null;
                Assert.That(command.ActiveSkillUnit, Is.SameAs(owner));
                Assert.That(floors.DisplayedFloor, Is.EqualTo(1));
                Assert.That(graphic.MarkerCount, Is.EqualTo(1));
            }
            finally
            {
                if (overheadDeck != null) Object.Destroy(overheadDeck);
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button != null && button.interactable, Is.True, name);
            button.onClick.Invoke();
        }
    }
}
