using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentUpperFloorTests
    {
        [UnityTest]
        public IEnumerator Map01ForwardBaseTerracesWalkBothWaysAcrossContinue()
        {
            string key = "taskforce.forward-base-walking." + System.Guid.NewGuid().ToString("N");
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
                Click("Map01 Test Add medic");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var member = command.SquadMembers[0];
                var floors = command.FloorRules;
                Assert.That(floors, Is.Not.Null);
                Assert.That(GameObject.Find("Placement Test Button"), Is.Null);
                var second = NorthLedge(1);
                var third = NorthLedge(2);
                Assert.That(floors.FloorAt(second), Is.EqualTo(2));
                Assert.That(floors.FloorAt(third), Is.EqualTo(3));
                Assert.That(floors.TryDisplayedTerrainSurface(MapRoute.Flat(second), out _, out int displayed), Is.True);
                Assert.That(displayed, Is.EqualTo(1));
                Click("Floor View Button");
                Click("Floor View Button");
                Assert.That(floors.TryDisplayedTerrainSurface(MapRoute.Flat(second), out var picked, out displayed), Is.True);
                Assert.That(displayed, Is.EqualTo(2));
                Assert.That(picked.y, Is.EqualTo(second.y).Within(.01f));
                Click("Floor View Button");
                Assert.That(floors.TryDisplayedTerrainSurface(MapRoute.Flat(third), out picked, out displayed), Is.True);
                Assert.That(displayed, Is.EqualTo(3));
                Assert.That(picked.y, Is.EqualTo(third.y).Within(.01f));
                Click("Floor View Button");

                var ramp = GameObject.Find("Forward base | Ground to terrace 2").GetComponent<MeshCollider>().bounds;
                var start = new Vector3(ramp.center.x, ramp.min.y, ramp.min.z - 3);
                Assert.That(member.Navigation.TrySpawnPosition(start, .75f, out var ground), Is.True);
                Assert.That(member.Navigation.Agent.Warp(ground), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                Assert.That(floors.FloorAt(member.transform.position), Is.EqualTo(1));
                Vector3 turn = Deck("Forward base | Terrace 2 turn");
                Vector3 landing = Deck("Forward base | Terrace 3 landing");
                yield return Walk(turn, 2);
                yield return Walk(landing, 3);
                string id = member.UnitId;
                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;

                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<UnityEngine.UI.Button>().interactable)
                    Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                member = command.SquadMembers[0];
                Assert.That(member.UnitId, Is.EqualTo(id));
                floors = command.FloorRules;
                Assert.That(Vector3.Distance(member.transform.position, landing), Is.LessThanOrEqualTo(.7f));
                Assert.That(floors.FloorAt(member.transform.position), Is.EqualTo(3));
                command.GetComponent<UnitSelection>().SelectSingle(member, false);
                yield return null;
                yield return Walk(turn, 2);
                yield return Walk(ground, 1);

                IEnumerator Walk(Vector3 target, int floor)
                {
                    Assert.That(command.MoveSelected(target).Status, Is.EqualTo(MoveCommandStatus.Success), $"Floor {floor}");
                    float deadline = Time.realtimeSinceStartup + 20;
                    while (Vector3.Distance(member.transform.position, target) > .7f && Time.realtimeSinceStartup < deadline)
                    {
                        Assert.That(member.Navigation.Agent.isOnOffMeshLink, Is.False);
                        yield return null;
                    }
                    Assert.That(Vector3.Distance(member.transform.position, target), Is.LessThanOrEqualTo(.7f));
                    yield return new WaitForSecondsRealtime(.15f);
                    Assert.That(floors.FloorAt(member.transform.position), Is.EqualTo(floor));
                    Assert.That(floors.DisplayedFloor, Is.EqualTo(floor));
                    Assert.That(GameObject.Find("Selected").GetComponent<UnityEngine.UI.Text>().text,
                        Is.EqualTo(UiText.Get("SelectionFloor", 1, 1, floor)));
                }
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static Vector3 Deck(string name)
            {
                var bounds = GameObject.Find(name).GetComponent<BoxCollider>().bounds;
                return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            }

            static Vector3 NorthLedge(int tier)
            {
                var lower = GameObject.Find($"Forward base | Floor {tier} massing").GetComponent<BoxCollider>().bounds;
                var upper = GameObject.Find($"Forward base | Floor {tier + 1} massing").GetComponent<BoxCollider>().bounds;
                return new Vector3(lower.center.x, lower.max.y, (lower.max.z + upper.max.z) * .5f);
            }

            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<UnityEngine.UI.Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator IsolatedResumeExplainsInvalidPaidMoveWithoutCancellingOtherMembers()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            RtsPrototypeSettings fixture = null;
            var settingsField = typeof(UnitCommand).GetField("settings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                fixture = Object.Instantiate((RtsPrototypeSettings)settingsField.GetValue(command));
                fixture.enableRoaming = fixture.enableEvacuation = true;
                settingsField.SetValue(command, fixture);
                Assert.That(command.DeployIsolatedRoleRoster(
                    new[] { MatchCoreRules.InfiltrationSpecialistId, ClassSkills.Rifleman }, 0, profile), Is.True);
                yield return null;

                var traveler = command.SquadMembers[0];
                var teammate = command.SquadMembers[1];
                var actor = traveler.GetComponent<Combatant>();
                var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
                Vector3 a = RampEnd(ramp, -1), b = RampEnd(ramp, 1);
                var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
                var upper = new Vector3(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
                Assert.That(traveler.Navigation.TrySpawnPosition(a.y < b.y ? a : b, 2, out var origin), Is.True);
                Assert.That(traveler.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(teammate.Navigation.Agent.Warp(upper + Vector3.right * 5), Is.True);
                var selection = command.GetComponent<UnitSelection>();
                selection.SelectSingle(teammate, false);
                Assert.That(command.MoveSelected(upper).MovedCount, Is.EqualTo(1));
                var teammateDestination = teammate.Navigation.Destination;
                selection.SelectSingle(traveler, false);
                var skill = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(command.InvestSkill(traveler, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));
                var input = command.GetComponent<RtsInputController>();
                double startingMp = actor.Energy;
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(upper)), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(startingMp - 40));
                selection.SelectSingle(teammate, true);

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved, isolatedRoster: true), Is.EqualTo(CheckpointStatus.Ok));
                var fixtureSave = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                fixtureSave.squad.members[0].destination += Vector3.up * 20;
                Vector3 teammatePosition = teammate.transform.position;
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                settingsField.SetValue(command, fixture);
                Assert.That(command.ResumeIsolatedRoleRoster(fixtureSave, profile), Is.EqualTo(CheckpointStatus.Ok));

                traveler = command.SquadMembers[0];
                teammate = command.SquadMembers[1];
                actor = traveler.GetComponent<Combatant>();
                Assert.That(traveler.Navigation.HasDestination, Is.False);
                Assert.That(actor.Current, Is.EqualTo(Order.Stop));
                Assert.That(actor.Energy, Is.EqualTo(startingMp - 40));
                Assert.That(traveler.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.02));
                Assert.That(command.SkippedCheckpointMoves.Count, Is.EqualTo(1));
                Assert.That(command.SkippedCheckpointMoves[0].Issue, Is.EqualTo(CheckpointMoveIssue.InvalidDestination));
                Assert.That(traveler.transform.position, Is.EqualTo(origin));
                Assert.That(Vector3.Distance(teammate.transform.position, teammatePosition), Is.LessThan(.05f));
                Assert.That(command.FloorRules.FloorAt(traveler.transform.position), Is.EqualTo(1));
                Assert.That(command.FloorRules.FloorAt(teammate.transform.position), Is.EqualTo(2));
                Assert.That(teammate.Navigation.HasDestination, Is.True);
                Assert.That(teammate.Navigation.Destination, Is.EqualTo(teammateDestination));
                Assert.That(command.GetComponent<UnitSelection>().Selected.Count, Is.EqualTo(2));
                string notice = UiText.CheckpointMoveNotice(command.SkippedCheckpointMoves);
                Assert.That(GameObject.Find("Status").GetComponent<UnityEngine.UI.Text>().text, Does.Contain(notice));
            }
            finally
            {
                Time.timeScale = previousScale;
                if (fixture != null) Object.Destroy(fixture);
            }
        }

        [UnityTest]
        public IEnumerator QaResumeReportsUnavailableRouteAndKeepsOtherMoveAndSelection()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            NavMeshDataInstance isolatedSurface = default;
            NavMeshData surfaceData = null;
            GameObject surfaceObject = null;
            try
            {
                Assert.That(panel.Roster.Add(MatchCoreRules.InfiltrationSpecialistId), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);

                var traveler = command.DevelopmentTrainingUnits[0];
                var teammate = command.DevelopmentTrainingUnits[1];
                var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
                Vector3 a = RampEnd(ramp, -1), b = RampEnd(ramp, 1);
                var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
                var upper = new Vector3(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
                Assert.That(traveler.Navigation.TrySpawnPosition(a.y < b.y ? a : b, 2, out var origin), Is.True);
                Assert.That(traveler.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(teammate.Navigation.Agent.Warp(upper + Vector3.right * 5), Is.True);
                command.SelectDevelopmentMember(teammate.DeploymentMember);
                Assert.That(command.MoveSelected(upper).MovedCount, Is.EqualTo(1));
                var teammateDestination = teammate.Navigation.Destination;
                var teammatePosition = teammate.transform.position;

                command.SelectDevelopmentMember(traveler.DeploymentMember);
                double startingMp = member.Energy;
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(upper), Is.True);
                Assert.That(member.Energy, Is.EqualTo(startingMp - 40));
                command.GetComponent<UnitSelection>().SelectSingle(teammate, true);

                var islandCenter = upper + Vector3.up * 20;
                surfaceObject = new GameObject("Disconnected test floor") { layer = LayerMask.NameToLayer("Ground") };
                surfaceObject.transform.position = islandCenter - Vector3.up * .5f;
                var size = new Vector3(12, 1, 12);
                surfaceObject.AddComponent<BoxCollider>().size = size;
                JsonUtility.FromJsonOverwrite("{\"floor\":2}", surfaceObject.AddComponent<MapFloorSurface>());
                Physics.SyncTransforms();
                var source = new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    size = size,
                    transform = surfaceObject.transform.localToWorldMatrix
                };
                var buildSettings = NavMesh.GetSettingsByID(traveler.Navigation.Agent.agentTypeID);
                surfaceData = NavMeshBuilder.BuildNavMeshData(buildSettings,
                    new System.Collections.Generic.List<NavMeshBuildSource> { source },
                    new Bounds(Vector3.zero, new Vector3(20, 8, 20)), islandCenter, Quaternion.identity);
                Assert.That(surfaceData, Is.Not.Null);
                isolatedSurface = NavMesh.AddNavMeshData(surfaceData);
                Assert.That(traveler.Navigation.TrySpawnPosition(islandCenter, .35f, out var isolatedDestination), Is.True);
                Assert.That(command.FloorRules.FloorAt(isolatedDestination), Is.EqualTo(2));
                Assert.That(traveler.Navigation.TryPlan(isolatedDestination, new NavMeshPath()), Is.False);

                var saved = command.CaptureDevelopmentCheckpoint();
                saved.Members[0].Destination = isolatedDestination;
                Assert.That(panel.RestoreTrainingCheckpoint(saved), Is.True);

                traveler = command.DevelopmentTrainingUnits[0];
                teammate = command.DevelopmentTrainingUnits[1];
                member = panel.Roster.StateFor(traveler.DeploymentMember);
                Assert.That(traveler.Navigation.HasDestination, Is.False);
                Assert.That(member.Energy, Is.EqualTo(startingMp - 40));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.02));
                Assert.That(command.SkippedCheckpointMoves.Count, Is.EqualTo(1));
                Assert.That(command.SkippedCheckpointMoves[0].Issue, Is.EqualTo(CheckpointMoveIssue.NoRoute));
                Assert.That(panel.TrainingCheckpointMessage, Does.Contain(UiText.CheckpointMoveNotice(command.SkippedCheckpointMoves)));
                Assert.That(traveler.transform.position, Is.EqualTo(origin));
                Assert.That(Vector3.Distance(teammate.transform.position, teammatePosition), Is.LessThan(.05f));
                Assert.That(command.FloorRules.FloorAt(traveler.transform.position), Is.EqualTo(1));
                Assert.That(command.FloorRules.FloorAt(teammate.transform.position), Is.EqualTo(2));
                Assert.That(teammate.Navigation.HasDestination, Is.True);
                Assert.That(teammate.Navigation.Destination, Is.EqualTo(teammateDestination));
                Assert.That(command.GetComponent<UnitSelection>().Selected.Count, Is.EqualTo(2));
            }
            finally
            {
                command.EndDevelopmentTraining();
                if (isolatedSurface.valid) isolatedSurface.Remove();
                if (surfaceData != null) Object.Destroy(surfaceData);
                if (surfaceObject != null) Object.Destroy(surfaceObject);
                Object.Destroy(panel);
                Time.timeScale = 1;
            }
        }

        [UnityTest]
        public IEnumerator IsolatedFloorSkillUsesMapInputAndResumesPaidAuthoredRoute()
        {
            var profile = new TraitProfile();
            float previousScale = Time.timeScale;
            RtsPrototypeSettings fixture = null;
            var settingsField = typeof(UnitCommand).GetField("settings",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                fixture = Object.Instantiate((RtsPrototypeSettings)settingsField.GetValue(command));
                fixture.enableRoaming = fixture.enableEvacuation = true;
                settingsField.SetValue(command, fixture);
                Assert.That(command.DeployIsolatedRoleRoster(
                    new[] { MatchCoreRules.InfiltrationSpecialistId, ClassSkills.Rifleman }, 0, profile), Is.True);
                yield return null;
                var unit = command.SquadMembers[0];
                var reserve = command.SquadMembers[1];
                var actor = unit.GetComponent<Combatant>();
                var input = command.GetComponent<RtsInputController>();
                command.GetComponent<UnitSelection>().SelectSingle(unit, false);
                var skill = command.ActiveDefinition(GrowthSkill.E);
                Assert.That(skill, Is.SameAs(ClassSkills.InfiltrationFloorMove));
                Assert.That(skill.TryGetRank(1, out var rank), Is.True);
                Assert.That(rank.Range, Is.EqualTo(150));
                Assert.That(command.InvestSkill(unit, GrowthSkill.E, 0), Is.EqualTo(InvestmentResult.Applied));

                var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
                Vector3 a = RampEnd(ramp, -1), b = RampEnd(ramp, 1);
                var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
                var upper = new Vector3(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
                Assert.That(unit.Navigation.TrySpawnPosition(a.y < b.y ? a : b, 2, out var origin), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
                unit.SetSightFloor(1);
                Assert.That(command.FloorRules.FloorAt(origin), Is.EqualTo(1));
                Assert.That(command.FloorRules.FloorAt(upper), Is.EqualTo(2));
                double energy = actor.Energy, hp = actor.CurrentHealth;
                float stamina = unit.Navigation.CheckpointStamina;
                Vector3 reservePosition = reserve.transform.position;

                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.AimingSkill, Is.True);
                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(input.AimingSkill, Is.False);
                Assert.That(actor.Energy, Is.EqualTo(energy));
                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(upper + Vector3.right * 500)), Is.EqualTo(SkillResult.InvalidTarget));
                Assert.That(actor.Energy, Is.EqualTo(energy));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.Zero);
                Assert.That(unit.Navigation.HasDestination, Is.False);

                input.PressSkill(GrowthSkill.E, false);
                Assert.That(input.SubmitAimedSkill(new SkillTarget(upper)), Is.EqualTo(SkillResult.Applied));
                Assert.That(actor.Energy, Is.EqualTo(energy - 40));
                Assert.That(actor.CurrentHealth, Is.EqualTo(hp));
                Assert.That(unit.Navigation.CheckpointStamina, Is.EqualTo(stamina));
                Assert.That(unit.transform.position, Is.EqualTo(origin));
                Assert.That(reserve.transform.position, Is.EqualTo(reservePosition));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Vector3 target = unit.Navigation.Destination;
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.001));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var saved, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var restored = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(saved));
                Assert.That(restored.squad.members[0].deferred, Is.Empty);
                yield return SceneManager.LoadSceneAsync("Map01Floors");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                settingsField.SetValue(command, fixture);
                Assert.That(command.ResumeIsolatedRoleRoster(restored, profile), Is.EqualTo(CheckpointStatus.Ok));
                unit = command.SquadMembers[0];
                actor = unit.GetComponent<Combatant>();
                Assert.That(command.FloorRules.FloorAt(unit.transform.position), Is.EqualTo(1));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(Vector3.Distance(unit.Navigation.Destination, target), Is.LessThan(.05f));
                Assert.That(actor.Energy, Is.EqualTo(energy - 40));
                Assert.That(unit.SkillOrders.Read(skill, Time.timeAsDouble).Seconds, Is.EqualTo(45).Within(.001));
                Time.timeScale = 1;
                float deadline = Time.time + 6;
                while (command.FloorRules.FloorAt(unit.transform.position) != 2 && Time.time < deadline)
                    yield return null;
                Assert.That(command.FloorRules.FloorAt(unit.transform.position), Is.EqualTo(2));
            }
            finally
            {
                Time.timeScale = previousScale;
                if (fixture != null) Object.Destroy(fixture);
            }
        }

        [UnityTest]
        public IEnumerator FloorMovementCancelsOnlyAfterAcceptanceAndResumesThePaidRoute()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();

            try
            {
                Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
                var member = panel.Roster.Selected;
                Assert.That(member.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
                Assert.That(panel.TryStartTraining(), Is.True);
                var unit = command.DevelopmentTrainingUnits[0];
                var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
                Vector3 a = RampEnd(ramp, -1), b = RampEnd(ramp, 1);
                var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
                var upper = new Vector3(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
                Assert.That(unit.Navigation.TrySpawnPosition(a.y < b.y ? a : b, 2, out var origin), Is.True);
                Assert.That(unit.Navigation.Agent.Warp(origin), Is.True);
                Assert.That(command.FloorRules.FloorAt(origin), Is.EqualTo(1));
                Assert.That(command.FloorRules.FloorAt(upper), Is.EqualTo(2));

                var item = new ItemInstance(InventoryCatalog.FindPickup("mobility-up"));
                Assert.That(member.Inventory.TryStore(item), Is.True);
                Assert.That(command.UseDevelopmentItem(0), Is.EqualTo(SupplyActionResult.Treating));
                double energy = member.Energy;
                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(upper + Vector3.right * 500), Is.False);
                Assert.That(command.CancelDevelopmentSupport(), Is.True);
                Assert.That(member.Inventory.IsUsing, Is.True);
                Assert.That(member.Energy, Is.EqualTo(energy));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.Zero);

                Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
                Assert.That(command.ConfirmDevelopmentSupport(upper), Is.True);
                Assert.That(member.Inventory.IsUsing, Is.False);
                Assert.That(member.Inventory.At(0), Is.SameAs(item));
                Assert.That(member.Energy, Is.EqualTo(energy - 40));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.001));
                Assert.That(unit.transform.position, Is.EqualTo(origin));
                Vector3 destination = unit.Navigation.Destination;
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);

                unit = command.DevelopmentTrainingUnits[0];
                member = command.DevelopmentSkillMember;
                Assert.That(command.FloorRules.FloorAt(unit.transform.position), Is.EqualTo(1));
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(unit.Navigation.Destination, Is.EqualTo(destination));
                Assert.That(member.Energy, Is.EqualTo(energy - 40));
                Assert.That(member.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.001));
                Assert.That(member.Inventory.IsUsing, Is.False);
                Assert.That(member.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator AnnexTrainingUsesAuthoredUpperRouteAndSharedSelfAid()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("infiltration-specialist"), Is.EqualTo(FormationIssue.None));
            var traveler = panel.Roster.Selected;
            Assert.That(traveler.Invest(GrowthSkill.E), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var logistics = panel.Roster.Selected;
            Assert.That(logistics.Invest(GrowthSkill.Training), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.TryStartTraining(), Is.True);
            Assert.That(command.ActiveEncounter, Is.Null);

            Assert.That(logistics.ReadSkill(GrowthSkill.Training).Block, Is.EqualTo(SkillResult.NoBenefit));
            Assert.That(SkillCatalog.SelfAid.TryRank(logistics.Progression, out var aid), Is.True);
            Assert.That(logistics.ExerciseRecovery(), Is.True);
            double health = logistics.Health;
            double energy = logistics.Energy;
            Assert.That(command.ReadDevelopmentSkillInput(false, false, GrowthSkill.Training), Is.True);
            Assert.That(logistics.Health, Is.EqualTo(System.Math.Min(logistics.MaximumHealth, health + aid.Healing)));
            Assert.That(logistics.Energy, Is.EqualTo(energy - aid.Energy));
            Assert.That(logistics.ReadSkill(GrowthSkill.Training).Block, Is.EqualTo(SkillResult.Cooldown));

            command.SelectDevelopmentMember(traveler.Member);
            var unit = command.DevelopmentTrainingUnits[0];
            var ramp = GameObject.Find("F1 to F2").GetComponent<BoxCollider>();
            Vector3 a = RampEnd(ramp, -1);
            Vector3 b = RampEnd(ramp, 1);
            Vector3 start = a.y < b.y ? a : b;
            var deck = GameObject.Find("F2 Deck").GetComponent<Collider>();
            Vector3 upper = new(deck.bounds.center.x, deck.bounds.max.y, deck.bounds.center.z);
            Assert.That(unit.Navigation.TrySpawnPosition(start, 2, out var from), Is.True);
            Assert.That(unit.Navigation.Agent.Warp(from), Is.True);
            var floors = command.FloorRules;
            Assert.That(floors, Is.Not.Null);
            Assert.That(floors.FloorAt(from), Is.EqualTo(1));
            Assert.That(floors.FloorAt(upper), Is.EqualTo(2));
            Assert.That(unit.Navigation.TrySpawnPosition(upper, .3f, out var landing), Is.True);
            Assert.That(unit.Navigation.TryPlan(landing, new NavMeshPath()), Is.True, "Authored ramp must yield a complete path");

            Assert.That(command.BeginDevelopmentSupport(GrowthSkill.E), Is.True);
            energy = traveler.Energy;
            Assert.That(command.ConfirmDevelopmentSupport(upper), Is.True);
            Assert.That(command.ConfirmDevelopmentSupport(upper), Is.False);
            Assert.That(traveler.Energy, Is.EqualTo(energy - 40));
            Assert.That(traveler.ReadSkill(GrowthSkill.E).Cooldown, Is.EqualTo(45).Within(.001));
            Assert.That(unit.transform.position, Is.EqualTo(from));
            var deadline = Time.unscaledTime + 6;
            while (Time.unscaledTime < deadline && unit.SightFloor != 2) yield return null;
            Assert.That(unit.SightFloor, Is.EqualTo(2));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }

        private static Vector3 RampEnd(BoxCollider ramp, int sign) => ramp.transform.TransformPoint(
            ramp.center + new Vector3(0, ramp.size.y * .5f, sign * ramp.size.z * .45f));
    }
}
