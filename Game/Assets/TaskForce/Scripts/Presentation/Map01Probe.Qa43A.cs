#if TF_INTERNAL_QA
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe
    {
        private IEnumerator VerifyQa49GRecovery(bool includePresentation = false)
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            if (!Require(!TraitProfile.RegularProfileAllowed && !command.QaRolePreview &&
                command.PlayerSaves == null && SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null,
                "isolated normal profile")) yield break;
            if (!Require(PrepareRosterProbe(command, profile, 2) && Press("Formation Recovery 1") &&
                Press("Formation Threshold recovery Mp") && Press("Formation Threshold recovery Mp") &&
                Press("Formation Toggle recovery Mp") && Press("Close Formation Recovery") &&
                Press("Start combat") && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming),
                "formation recovery entry")) yield break;

            var source = command.SquadMembers[0];
            var other = command.SquadMembers[1];
            var options = new AutomaticRecoveryItems { enabled = RecoveryItem.Mp, mp = RecoveryThreshold.Half };
            if (!Require(source.AutomaticRecoveryItems.Equals(options) &&
                other.AutomaticRecoveryItems.Equals(default(AutomaticRecoveryItems)) &&
                !command.Display.AutomaticPickupEnabled, "per-member deployment and pickup default")) yield break;
            GetComponent<UnitSelection>().SelectSingle(source, false);
            yield return null;
            yield return null;
            if (!Require(Press("Unit Details Button") && Press("Open recovery item options") &&
                Press("Open recovery copy") && Press("Recovery copy member 2") && Press("Confirm recovery copy") &&
                other.AutomaticRecoveryItems.Equals(options) && Press("Close recovery item options"),
                "explicit same-class copy")) yield break;

            if (!Require(Press("Open allied supplies") && Press("Open automatic pickup") && Press("Auto pickup energy") &&
                Press("Toggle automatic pickup") && Press("Close automatic pickup") &&
                source.AutomaticPickup.enabled && !command.PickupPreference(other).enabled &&
                AutomaticPickupOptions.Includes(source.AutomaticPickup.items, "energy"), "pickup filter UI")) yield break;
            var actor = source.GetComponent<Combatant>();
            var energy = new ItemInstance(InventoryCatalog.FindPickup("energy"));
            if (!Require(source.Inventory.TryStore(energy) && actor.TrySpendEnergy(actor.Energy * .9),
                "fictional recovery sample")) yield break;
            float deadline = Time.realtimeSinceStartup + 5;
            while (source.Inventory.Count("energy") != 0 && Time.realtimeSinceStartup < deadline) yield return null;
            bool recovered = source.Inventory.Count("energy") == 0 && source.Inventory.IsUsing == false &&
                other.Inventory.Count("energy") == 0 && other.AutomaticRecoveryItems.Equals(options);
            if (!Require(recovered, "one recovery completion")) yield break;
            Debug.Log("TFQA49G_RECOVERY pass=True isolated=True");
            if (includePresentation) yield return VerifyQa50FPresentation(command, source);
            else Application.Quit(0);

            static bool Require(bool condition, string step)
            {
                if (!condition)
                {
                    Debug.LogError("TFQA49G_RECOVERY failed: " + step);
                    Application.Quit(2);
                }
                return condition;
            }
        }

        private IEnumerator VerifyQa50FPresentation(UnitCommand command, SquadUnit source)
        {
            var selection = GetComponent<UnitSelection>();
            var input = GetComponent<RtsInputController>();
            if (!Require(Press("Pause Match") && Press("Open Encyclopedia") && Press("Encyclopedia Tab 5") &&
                DetailContains(UiText.Get("EncyclopediaRecoveryTitle")), "public recovery guide")) yield break;
            var link = Enumerable.Range(0, 5).Select(index => GameObject.Find("Encyclopedia Related " + index))
                .FirstOrDefault(row => row != null && row.GetComponentInChildren<Text>().text == UiText.Get("Growth"));
            if (!Require(link != null && Press(link.name) && DetailContains(UiText.Get("Growth")) &&
                Press("Encyclopedia Back") && DetailContains(UiText.Get("EncyclopediaRecoveryTitle")) &&
                Press("Encyclopedia Back") && Press("Resume Match"), "related page and exact back")) yield break;
            yield return null;

            if (!Require(Press("Manage control groups") && Press("Assign control group") &&
                selection.GroupCount(0) == 1 && Press("Close control groups"), "group management")) yield break;
            selection.Clear();
            if (!Require(Press("Select group 1") && selection.Selected.Count == 1 && selection.Selected[0] == source,
                "group selection")) yield break;
            if (!command.Display.Shows(HudDisplay.Roster)) command.Display.Toggle(HudDisplay.Roster);
            yield return null;
            var portrait = GameObject.Find("Select member 1");
            if (!Require(portrait != null, "portrait")) yield break;
            input.CameraController.FocusMapPoint(new Vector3(-400, 0, -600));
            ExecuteEvents.Execute(portrait, new PointerEventData(EventSystem.current)
                { button = PointerEventData.InputButton.Left, clickCount = 2 }, ExecuteEvents.pointerClickHandler);
            if (!Require(input.CameraController.Focus == MapRoute.Flat(source.transform.position) &&
                !source.Navigation.HasDestination, "portrait camera only")) yield break;

            if (!Require(GameObject.Find("Unit Details") != null || Press("Unit Details Button"),
                "open selected member details")) yield break;
            var health = new ItemInstance(InventoryCatalog.FindPickup("health-up"));
            var actor = source.GetComponent<Combatant>();
            int before = actor.Maximum;
            if (!Require(source.Inventory.TryStore(health) && Press("Inventory F1") && source.Inventory.IsUsing,
                "enhancement use")) yield break;
            yield return new WaitForSeconds(health.Definition.UseTime + .2f);
            var effects = GameObject.Find("Active item enhancements")?.GetComponent<Text>().text;
            if (!Require(effects != null && effects.Contains(UiText.Get(health.Definition.LabelKey)) &&
                actor.Maximum == before + health.Definition.Magnitude, "active enhancement display")) yield break;

            var pad = CampfirePad;
            var locker = new ItemInstance(InventoryCatalog.FindPickup("supply-storage"));
            var stamina = InventoryCatalog.FindPickup("stamina");
            if (!Require(InstallationResumeFixture.WarpForPlacement(source, pad, Vector3.back) &&
                source.Inventory.TryStore(locker) && source.Inventory.TryStore(new ItemInstance(stamina)) &&
                command.PlaceInventoryFlare(source, 0, locker, pad) == SupplyActionResult.Installing,
                "ordinary locker placement")) yield break;
            var encounter = command.ActiveEncounter;
            encounter.AdvanceInstallations(Time.timeAsDouble + locker.Definition.Duration + .1, .01f);
            var installed = encounter.Installations.SingleOrDefault();
            if (!Require(installed != null, "locker installed")) yield break;
            input.SelectInstallation(installed);
            yield return null;
            if (!Require(Press("Operate installation") && Press("Supply storage deposit 1"), "locker deposit")) yield break;
            string caption = GameObject.Find("Supply storage withdraw 0")?.GetComponentInChildren<Text>().text;
            if (!Require(caption != null && caption.Contains(UiText.Get("InventoryCappedStack",
                UiText.Get(stamina.LabelKey), 1, stamina.StackLimit)), "locker stack allowance")) yield break;

            Debug.Log("TFQA50F_UI pass=True guide=True group=True camera=True enhancement=True storage=True");
            Application.Quit(0);

            static bool Require(bool condition, string step)
            {
                if (!condition)
                {
                    Debug.LogError("TFQA50F_UI failed: " + step);
                    Application.Quit(2);
                }
                return condition;
            }
        }

        private IEnumerator VerifyQa43FFormation()
        {
            yield return null;
            var controller = FindFirstObjectByType<UnitCommand>();
            var panel = GameObject.Find("Open QA Skills");
            bool preview = Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQaAllRoles") >= 0;
            bool valid = controller != null && controller.HasMapSettlement && controller.QaRolePreview == preview &&
                controller.PlayerSaves == null && !TraitProfile.RegularProfileAllowed && (panel != null) == preview;
            int reviewed = 0;
            if (preview && panel != null)
            {
                panel.GetComponent<Button>().onClick.Invoke();
                yield return null;
                var choices = FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .Where(button => button.name.StartsWith("QA Skill Role ", StringComparison.Ordinal))
                    .Select(button => button.name).ToArray();
                foreach (string choice in choices)
                {
                    GameObject.Find(choice).GetComponent<Button>().onClick.Invoke();
                    yield return null;
                    if (GameObject.Find("QA Class Skill W") != null && GameObject.Find("QA Training Skill Q") != null)
                        reviewed++;
                }
                valid &= reviewed == 9;
                var close = GameObject.Find("Close QA Skills");
                valid &= close != null;
                if (close != null) close.GetComponent<Button>().onClick.Invoke();
            }
            else
            {
                valid &= FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .Any(button => button.name.StartsWith("Unlock ", StringComparison.Ordinal));
            }
            Debug.Log($"TFQA43F_FORMATION pass={valid} preview={preview} rolePanels={reviewed} isolated={controller != null && controller.PlayerSaves == null}");
            Application.Quit(valid ? 0 : 2);
        }

        private IEnumerator VerifyQa43ASandbox()
        {
            yield return null;
            if (!Check(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null && !TraitProfile.RegularProfileAllowed,
                "isolated null graphics")) yield break;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            GetComponent<FormationPanel>().UseTraitProfile(profile);
            string priorProfile = profile.Encode();

            if (!Check(Press("Open Sandbox Mode"), "sandbox entry")) yield break;
            var slider = GameObject.Find("Sandbox Preview Time").GetComponent<Slider>();
            if (!Check(Press("Sandbox Reveal") && slider.value == 2700 &&
                Press("Sandbox Arrival") && slider.value == 3000 &&
                Press("Sandbox Deadline") && slider.value == 3300, "preview boundaries")) yield break;
            if (!Check(Press("Enter Sandbox Session") && command.SandboxMember != null &&
                command.ActiveEncounter == null, "isolated world")) yield break;
            yield return null;

            var member = command.SandboxMember;
            var camera = FindFirstObjectByType<RtsCameraController>();
            var input = command.GetComponent<RtsInputController>();
            bool walkable = MapRoute.TryGround(MapRoute.Flat(member.transform.position) + Vector2.right * 8, out var destination);
            camera.FocusMapPoint(destination);
            input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(destination));
            float deadline = Time.realtimeSinceStartup + 6;
            while (Vector3.Distance(member.transform.position, destination) > 1 && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!Check(walkable && command.LastResult.Status == MoveCommandStatus.Success &&
                Vector3.Distance(member.transform.position, destination) <= 1, "world movement")) yield break;

            if (!Check(Press("Set Sandbox Recovery Sample") && Press("Place Sandbox treatment") &&
                Press("Pick Up Sandbox Supply") && Press("Use Sandbox Slot 1") && member.Inventory.IsUsing &&
                Press("Cancel Sandbox Recovery") && member.Inventory.Count("treatment") == 1 &&
                command.SandboxRecovery.Health == 1 && Press("Use Sandbox Slot 1"), "recovery start and cancel")) yield break;
            var treatment = command.SandboxSupplyOptions[0];
            yield return new WaitForSeconds(treatment.UseTime + .05f);
            if (!Check(command.SandboxRecovery.Health == 1 + treatment.TreatmentHealing &&
                member.Inventory.Count("treatment") == 0, "recovery completion")) yield break;

            member.Navigation.Stop();
            if (!Check(InstallationResumeFixture.WarpForPlacement(member, CampfirePad, Vector3.back), "storage pad")) yield break;
            camera.FocusMapPoint(CampfirePad);
            yield return null;
            var pointer = camera.ViewCamera.WorldToScreenPoint(CampfirePad);
            if (!Check(Press("Grant Sandbox Storage") && Press("Aim Sandbox Storage"), "storage grant and aim")) yield break;
            input.ConfirmSandboxInstallation(pointer);
            if (!Check(command.SandboxInstallationWorking && Press("Cancel Sandbox Storage") &&
                command.SandboxHasInstallationItem && Press("Aim Sandbox Storage"), "placement cancellation")) yield break;
            input.ConfirmSandboxInstallation(pointer);
            yield return new WaitForSeconds(EquipmentContent.Find("supply-storage").Duration + .05f);
            var chest = command.SandboxInstallation;
            if (!Check(chest != null && chest.Health == chest.Item.Definition.Magnitude && !command.SandboxHasInstallationItem &&
                Press("Place Sandbox energy") && Press("Pick Up Sandbox Supply") && Press("Deposit Sandbox Storage") &&
                chest.Storage.Count("energy") == 1 && Press("Retrieve Sandbox Storage") && !command.SandboxInstallationWorking &&
                Press("Withdraw Sandbox Storage") && chest.Storage.StorageEmpty && Press("Retrieve Sandbox Storage"),
                "storage placement, transfer and blocked recovery")) yield break;
            yield return new WaitForSeconds((float)FacilityRetrievalPolicy.Default.preparationSeconds + .05f);
            if (!Check(command.SandboxInstallation == null && command.SandboxHasInstallationItem &&
                Press("Exit Sandbox Session") && Press("Close Sandbox Mode") && command.SandboxMember == null &&
                command.ActiveEncounter == null && priorProfile == profile.Encode(), "recovery and sandbox exit")) yield break;

            if (!Check(DeployRosterForProbe(command, profile, 1) && SkipQaSmokeRoaming(command.ActiveEncounter.Roaming),
                "isolated survival entry")) yield break;
            yield return null;
            var encounter = command.ActiveEncounter;
            var research = encounter.SideObjectives.Sites.Single(site => site.Id == SurvivalObjectiveRules.Research);
            encounter.Evacuation.Advance(research.AvailableAt - encounter.Evacuation.Elapsed);
            if (!Check(ApproachObjective(command, research), "research fixture position")) yield break;
            var unit = command.SquadMembers[0];
            var origin = MapRoute.Flat(research.Point);
            bool foundApproach = false;
            foreach (var direction in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                if (!MapRoute.TryGround(origin + direction * (encounter.ObjectiveContactRange + 8), out var nearby) ||
                    !unit.Navigation.TryPlan(nearby, new UnityEngine.AI.NavMeshPath()) || !unit.Navigation.Agent.Warp(nearby)) continue;
                if (!encounter.ObjectiveVisible(research) || encounter.CanInteractWithObjective(unit, research)) continue;
                foundApproach = true;
                break;
            }
            camera.FocusMapPoint(research.Point);
            yield return null;
            input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(research.Point + Vector3.up));
            if (!Check(foundApproach && input.SkillInputResult == SkillResult.Moving, "research right-click approach")) yield break;
            deadline = Time.realtimeSinceStartup + 6;
            while (!research.Completed && Time.realtimeSinceStartup < deadline) yield return null;
            if (!Check(research.Completed && !command.InteractWithObjective(research), "research completes once")) yield break;

            var run = encounter.Evacuation;
            run.Advance(2700 - run.Elapsed);
            if (!Check(run.VisibleSite is Vector3 && !run.CanBoard, "rescue reveal")) yield break;
            run.Advance(3000 - run.Elapsed);
            if (!Check(FinishReturnRecordFixture(command), "rescue boarding")) yield break;
            yield return null;
            yield return null;
            if (!Check(run.Result?.Outcome == EvacuationOutcome.All && Press("Open Result Statistics") &&
                ReturnRecordBody.Contains(UiText.Get("StatisticsExtractedCount", 1, 1)), "result summary")) yield break;

            Debug.Log("TFQA43A: Sandbox, objective approach, boarding and summary passed.");
            Application.Quit(0);
        }

        private IEnumerator VerifyQa44G()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var profile = new TraitProfile();
            GetComponent<FormationPanel>().UseTraitProfile(profile);
            var before = profile.Encode();
            if (!Check44G(SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null && !TraitProfile.RegularProfileAllowed &&
                command.PlayerSaves == null && Press("Open Sandbox Mode") && Press("Enter Sandbox Session"), "isolated entry"))
                yield break;
            yield return null;

            var camera = FindFirstObjectByType<RtsCameraController>();
            var input = command.GetComponent<RtsInputController>();
            var member = command.SandboxMember;
            foreach (var kind in new[] { InstallationKind.RestSite, InstallationKind.FieldInfirmary, InstallationKind.Campfire, InstallationKind.Light })
            {
                if (!Check44G(Press("Set Sandbox Recovery Sample") && Press("Select Sandbox " + kind) && Press("Grant Sandbox Storage") &&
                    InstallationResumeFixture.WarpForPlacement(member, CampfirePad, Vector3.back), kind + " setup")) yield break;
                camera.FocusMapPoint(CampfirePad);
                yield return null;
                var original = member.Inventory.At(0);
                if (kind == InstallationKind.Light && !Check44G(Press("Grant Sandbox Storage") &&
                    member.Inventory.Quantity(0) == 2 && !Press("Grant Sandbox Storage"), "two-light cap")) yield break;
                if (!Check44G(Press("Aim Sandbox Storage"), kind + " aim")) yield break;
                input.ConfirmSandboxInstallation(camera.ViewCamera.WorldToScreenPoint(CampfirePad));
                if (!Check44G(command.SandboxInstallationWorking, kind + " working")) yield break;
                yield return new WaitForSeconds(original.Definition.Duration + .05f);
                var installed = command.SandboxInstallation;
                if (!Check44G(installed?.Kind == kind && installed.Item == original, kind + " placed")) yield break;
                switch (kind)
                {
                    case InstallationKind.RestSite:
                        command.AdvanceSandboxInstallations(Time.timeAsDouble, 1);
                        if (!Check44G(command.SandboxRecovery.Stamina >= 3 && command.SandboxRecovery.Health == 1, "rest recovery")) yield break;
                        break;
                    case InstallationKind.FieldInfirmary:
                        command.AdvanceSandboxInstallations(Time.timeAsDouble, 1);
                        if (!Check44G(command.SandboxRecovery.Health >= 3 && command.SandboxRecovery.Stamina == 0, "infirmary recovery")) yield break;
                        break;
                    case InstallationKind.Campfire:
                        if (!Check44G(command.SandboxRecovery.Health == 1 && Press("Sandbox Blizzard Weather"), "clear to blizzard"))
                            yield break;
                        command.AdvanceSandboxInstallations(Time.timeAsDouble, 1);
                        if (!Check44G(command.SandboxRecovery.Health >= 2.5 && Press("Sandbox Clear Weather"), "blizzard recovery"))
                            yield break;
                        double hp = command.SandboxRecovery.Health;
                        command.AdvanceSandboxInstallations(installed.ExpiresAt, 1);
                        if (!Check44G(command.SandboxInstallation == null && command.SandboxRecovery.Health == hp, "campfire expiry"))
                            yield break;
                        break;
                    case InstallationKind.Light:
                        var spare = member.Inventory.At(0);
                        if (!Check44G(spare != original && member.Inventory.Quantity(0) == 1 &&
                            Press("Toggle Sandbox Light") && installed.GetComponentInChildren<Light>().enabled, "light and retained spare"))
                            yield break;
                        command.AdvanceSandboxInstallations(Time.timeAsDouble, 50);
                        if (!Check44G(Press("Retrieve Sandbox Storage"), "light recovery start")) yield break;
                        yield return new WaitForSeconds((float)FacilityRetrievalPolicy.Default.preparationSeconds + .05f);
                        var stack = member.Inventory.ItemsAt(0);
                        if (!Check44G(stack.Count == 2 && stack[0] == spare && stack[1] == original &&
                            spare.InstallationEnergy == null && original.InstallationEnergy is > 245 and <= 250,
                            "distinct recovered and fresh light state")) yield break;
                        break;
                }
                if (!Check44G(Press("Reset Sandbox Session") && command.SandboxInstallation == null &&
                    command.SandboxWeather == WeatherKind.None && member.Inventory.StorageEmpty, kind + " reset")) yield break;
                yield return null;
            }
            if (!Check44G(Press("Exit Sandbox Session") && Press("Close Sandbox Mode") &&
                before == profile.Encode() && command.ActiveEncounter == null && command.PlayerSaves == null, "sandbox exit"))
                yield break;
            if (!Check44G(DeployRosterForProbe(command, profile, 1) &&
                SkipQaSmokeRoaming(command.ActiveEncounter.Roaming), "ordinary match")) yield break;
            yield return null;

            var unit = command.SquadMembers[0];
            var door = FindObjectsByType<EnvironmentPart>(FindObjectsSortMode.None)
                .SingleOrDefault(part => part.partId == "363eb983e1874f45b892318b49dd057a");
            if (!Check44G(door != null && MapRoute.TryGround(MapRoute.Flat(door.transform.position + Vector3.back * 4), out var outside) &&
                unit.Navigation.Agent.Warp(outside), "clinic approach")) yield break;
            command.GetComponent<UnitSelection>().SelectSingle(unit, false);
            var control = door.transform.Find("Clinic door control").position;
            camera.ViewCamera.transform.SetPositionAndRotation(control + Vector3.up * 135, Quaternion.Euler(90, 0, 0));
            input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(control));
            if (!Check44G(door.PassageClosed, "clinic close")) yield break;
            input.IssueWorldMove(camera.ViewCamera.WorldToScreenPoint(control));
            if (!Check44G(!door.PassageClosed, "clinic open")) yield break;

            var kit = new ItemInstance(EquipmentContent.Find("gear.medical"));
            if (!Check44G(unit.Inventory.TryStore(kit) && Press("Inventory F1"), "ordinary medical kit start")) yield break;
            yield return new WaitForSeconds(.6f);
            if (!Check44G(unit.Inventory.At(0) == kit && kit.ReuseReadyAt > Time.timeAsDouble &&
                GameObject.Find("Inventory Medical Kit Effect") != null &&
                command.UseInventorySlot(0) == SupplyActionResult.ItemUnavailable, "ordinary medical kit timers")) yield break;

            Debug.Log("TFQA44G_SMOKE pass=True rest=true infirmary=true weather=true lightStack=true clinic=true medical=true");
            Application.Quit(0);
        }

        private static bool Check44G(bool condition, string stage)
        {
            if (!condition)
            {
                Debug.LogError("TFQA44G failed: " + stage);
                Application.Quit(2);
            }
            return condition;
        }

        private static bool Check(bool condition, string stage)
        {
            if (condition) return true;
            Debug.LogError("TFQA43A failed: " + stage);
            Application.Quit(2);
            return false;
        }
    }
}
#endif
