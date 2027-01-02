using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentItemUseTests
    {
        [UnityTest]
        public IEnumerator Map01TreatmentFollowsSmallRecipientMovementAtTheEndOfTheApproach()
        {
            float originalScale = Time.timeScale;
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(),
                "TaskForce-MovingRecipient-" + System.Guid.NewGuid().ToString("N"));
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;
                GameObject.Find("Team Name").GetComponent<UnityEngine.UI.InputField>().text = "Moving recipient";
                Click("Map01 Test Add medic");
                Click("Map01 Test Add scout");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var giver = command.SquadMembers[0];
                var recipient = command.SquadMembers[1];
                var patient = recipient.GetComponent<Combatant>();
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(recipient, pad, Vector3.forward), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(giver, pad + Vector3.back * 4, Vector3.forward), Is.True);
                command.GetComponent<UnitSelection>().SelectSingle(giver, false);
                var input = command.GetComponent<RtsInputController>();
                input.OpenDetailedInventory();

                var treatment = command.EncyclopediaEquipment.Supplies.treatment;
                var item = new ItemInstance(ItemDefinition.ForSupply(treatment));
                Assert.That(giver.Inventory.TryStore(item), Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => giver.Inventory.At(index) == item);
                patient.ReceiveDirectHealthDamage(75);
                yield return null;
                Click("Inventory F" + (slot + 1));
                Assert.That(input.AimingManualAid, Is.True);
                input.ConfirmManualAidTarget(recipient);
                Assert.That(giver.Inventory.HasManualAidReservation(item), Is.True);

                Vector3 oldDestination = giver.Navigation.Destination;
                Vector3 targetStart = recipient.transform.position;
                Vector3 stepAway = Vector3.ProjectOnPlane(targetStart - oldDestination, Vector3.up).normalized * .35f;
                Assert.That(recipient.Navigation.Agent.Warp(targetStart + stepAway), Is.True);
                Assert.That(giver.Navigation.Agent.Warp(oldDestination), Is.True);
                Assert.That(giver.Navigation.PathFinished(out bool arrived) && arrived, Is.True);
                Assert.That(Vector3.Distance(giver.transform.position, recipient.transform.position), Is.GreaterThan(UnitCommand.ManualAidRange));
                double injuredHealth = patient.CurrentHealth;

                command.AdvanceManualAid();
                Assert.That(giver.Inventory.HasManualAidReservation(item), Is.True);
                Assert.That(giver.Navigation.Destination, Is.Not.EqualTo(oldDestination));
                Assert.That(patient.CurrentHealth, Is.EqualTo(injuredHealth));
                Assert.That(command.CaptureManualAid()?.item, Is.EqualTo(item.InstanceId.ToString("N")));

                Time.timeScale = 0;
                Assert.That(command.ActiveEncounter.CaptureCheckpoint(out var checkpoint, isolatedRoster: true),
                    Is.EqualTo(CheckpointStatus.Ok));
                var saved = MapMatchCheckpoint.DecodePayload(JsonUtility.ToJson(checkpoint));
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.ResumeIsolatedRoleRoster(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
                giver = command.SquadMembers[0];
                recipient = command.SquadMembers[1];
                patient = recipient.GetComponent<Combatant>();
                var restoredItem = giver.Inventory.At(slot);
                Assert.That(restoredItem.InstanceId, Is.EqualTo(item.InstanceId));
                Assert.That(giver.Inventory.HasManualAidReservation(restoredItem), Is.True);

                Time.timeScale = 1;
                Assert.That(giver.Navigation.Agent.Warp(giver.Navigation.Destination), Is.True);
                injuredHealth = patient.CurrentHealth;
                command.AdvanceManualAid();
                command.AdvanceManualAid();
                Assert.That(patient.CurrentHealth, Is.EqualTo(System.Math.Min(patient.Maximum,
                    injuredHealth + treatment.healthRestored)).Within(.001));
                Assert.That(restoredItem.Owner, Is.Null);
                Assert.That(command.CaptureManualAid(), Is.Null);
            }
            finally
            {
                Time.timeScale = originalScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }

            static void Click(string name) => GameObject.Find(name).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
        }

        [UnityTest]
        public IEnumerator Map01AutomaticHpItemWaitsForTheManualAidReservation()
        {
            string key = "TaskForce-ManualAidPriority-" + System.Guid.NewGuid().ToString("N");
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
                Click("Map01 Test Add medic");
                Click("Map01 Test Add rifleman");
                Click("Leader 1");
                Click("Start combat");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                var encounter = command.ActiveEncounter;
                var giver = command.SquadMembers[0];
                var patient = command.SquadMembers[1];
                var selection = command.GetComponent<UnitSelection>();
                var input = command.GetComponent<RtsInputController>();
                var actor = patient.GetComponent<Combatant>();
                var pad = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(giver, pad, Vector3.back), Is.True);
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(patient, pad + Vector3.back * 12, Vector3.forward), Is.True);
                selection.SelectSingle(giver, false);
                yield return null;
                var definition = ItemDefinition.ForSupply(command.EncyclopediaEquipment.Supplies.treatment);
                var manual = new ItemInstance(definition);
                var automatic = new ItemInstance(definition);
                Assert.That(giver.Inventory.TryStore(manual), Is.True);
                Assert.That(patient.Inventory.TryStore(automatic), Is.True);
                patient.AutomaticRecoveryItems = new AutomaticRecoveryItems { enabled = RecoveryItem.Hp, hp = RecoveryThreshold.Half };
                actor.ReceiveDirectHealthDamage(actor.Maximum * .6);
                double health = actor.CurrentHealth;
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(i => giver.Inventory.At(i) == manual);
                Click($"Inventory F{slot + 1}");
                Assert.That(input.AimingManualAid, Is.True);
                input.ConfirmManualAidTarget(patient);
                Assert.That(command.HasReservedManualAid(patient, infectionCare: false), Is.True);

                double now = Time.timeAsDouble;
                encounter.AdvanceAutomaticRecoveryItems(now + 1);
                Assert.That(actor.CurrentHealth, Is.EqualTo(health));
                Assert.That(patient.Inventory.At(0), Is.SameAs(automatic));
                Assert.That(giver.Inventory.At(slot), Is.SameAs(manual));

                Assert.That(input.HandleEscape(), Is.True);
                Assert.That(command.HasReservedManualAid(patient, infectionCare: false), Is.False);
                encounter.AdvanceAutomaticRecoveryItems(now + 2);
                Assert.That(actor.CurrentHealth, Is.GreaterThan(health));
                Assert.That(patient.Inventory.At(0), Is.Null);
                Assert.That(giver.Inventory.At(slot), Is.SameAs(manual));
            }
            finally
            {
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                UnitCommand.Map01RosterTestHudPreferenceOverride = null;
                PlayerPrefs.DeleteKey(key);
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
            static void Click(string name)
            {
                var button = GameObject.Find(name)?.GetComponent<UnityEngine.UI.Button>();
                Assert.That(button != null && button.interactable, Is.True, name);
                button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator ManualAidApproachesAnAllyAndPreservesTheSourceItemAcrossCancelAndResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Object.Destroy(command.GetComponent<FormationPanel>());
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var source = panel.Roster.Selected;
            Assert.That(panel.Roster.Add("bio-enhanced-operative"), Is.EqualTo(FormationIssue.None));
            var target = panel.Roster.Selected;
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(source.Member);
            var sourceUnit = command.DevelopmentTrainingUnits[0];
            var targetUnit = command.DevelopmentTrainingUnits[1];

            var pad = Map01Probe.CampfirePad;
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(targetUnit, pad, Vector3.back), Is.True);
            Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(sourceUnit, pad + Vector3.back * 4, Vector3.back), Is.True);
            var definition = ItemDefinition.ForSupply(new TreatmentDefinition { id = "treatment", healthRestored = 200 });
            var item = new ItemInstance(definition);
            Assert.That(source.Inventory.TryStore(item), Is.True);
            target.ApplyWeatherExposure(240, 0);
            double initialHealth = target.Health;
            Assert.That(command.SelectManualInventorySlot(0), Is.EqualTo(SupplyActionResult.AimItem));
            Assert.That(command.ConfirmManualAid(sourceUnit, 0, item, targetUnit), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(sourceUnit.Navigation.HasDestination, Is.True);
            Assert.That(source.Inventory.Drop(0, 1), Is.Null);
            Assert.That(command.CancelManualAid(), Is.True);
            Assert.That(source.Inventory.At(0), Is.SameAs(item));
            Assert.That(target.Health, Is.EqualTo(initialHealth));

            Assert.That(command.ConfirmManualAid(sourceUnit, 0, item, targetUnit), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(sourceUnit.Navigation.Agent.Warp(sourceUnit.Navigation.Destination), Is.True);
            command.AdvanceManualAid();
            Assert.That(command.CaptureManualAid()?.preparing, Is.True);
            command.SetDevelopmentTrainingPaused(true);
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            command.SetDevelopmentTrainingPaused(false);
            source = panel.Roster.StateFor(command.DevelopmentTrainingUnits[0].DeploymentMember);
            target = panel.Roster.StateFor(command.DevelopmentTrainingUnits[1].DeploymentMember);
            Assert.That(source.Inventory.At(0).InstanceId, Is.EqualTo(item.InstanceId));
            panel.Roster.Advance(.5);
            double before = target.Health;
            command.AdvanceManualAid();
            Assert.That(target.Health, Is.EqualTo(before + 200).Within(.001));
            Assert.That(source.Inventory.At(0), Is.Null);
            command.AdvanceManualAid();
            Assert.That(target.Health, Is.EqualTo(before + 200).Within(.001));
        }

        [UnityTest]
        public IEnumerator Qa16AutoPickupRestoresExplicitMemberFilterAndStopsOnFullBag()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;
            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(ClassSkills.Medic), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var unit = command.DevelopmentTrainingUnits[0];
                int memberId = unit.DeploymentMember.Id;
                command.SelectDevelopmentMember(unit.DeploymentMember);
                var member = command.DevelopmentSkillMember;
                Assert.That(member.AutomaticPickup.Allowed, Is.Zero);
                var energy = InventoryCatalog.FindPickup("energy");
                var stamina = InventoryCatalog.FindPickup("stamina");
                int energyOption = System.Array.FindIndex(AutomaticPickupOptions.Items, entry => entry.Id == energy.Id);
                Assert.That(energyOption, Is.GreaterThanOrEqualTo(0));
                member.AutomaticPickup = AutomaticPickupPreference.Create(true, 1u << energyOption);
                Assert.That(command.PickupPreference(command.DevelopmentTrainingUnits[1]).Allowed, Is.Zero);

                var normalOptions = new SquadMemberCheckpoint { automaticPickup = member.AutomaticPickup };
                var decoded = JsonUtility.FromJson<SquadMemberCheckpoint>(JsonUtility.ToJson(normalOptions));
                Assert.That(decoded.automaticPickup, Is.EqualTo(member.AutomaticPickup));
                Assert.That(JsonUtility.FromJson<SquadMemberCheckpoint>("{}").automaticPickup.configured, Is.False);

                var route = FindRoute(unit);
                var wanted = SupplyCrate.CreateBundle(route.Pass, energy, 1, 1, SupplySource.Dropped);
                var skipped = SupplyCrate.CreateBundle(route.Pass, stamina, 1, 1, SupplySource.Dropped);
                var itemId = wanted.MarkerItem.InstanceId;
                panel.Roster.DroppedGear.Add(wanted);
                panel.Roster.DroppedGear.Add(skipped);
                Assert.That(command.MoveSelected(route.End).MovedCount, Is.EqualTo(1));
                command.SetDevelopmentTrainingPaused(true);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                unit = command.DevelopmentTrainingUnits.Single(candidate => candidate.DeploymentMember.Id == memberId);
                member = command.DevelopmentSkillMember;
                Assert.That(member.AutomaticPickup.Allowed, Is.EqualTo(1u << energyOption));
                Assert.That(unit.Navigation.AutomaticPickupTravel, Is.True);
                Assert.That(member.Inventory.Count(energy.Id), Is.Zero);
                command.SetDevelopmentTrainingPaused(false);

                float deadline = Time.realtimeSinceStartup + 4;
                while (member.Inventory.Count(energy.Id) == 0 && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(member.Inventory.Count(energy.Id), Is.EqualTo(1));
                Assert.That(Enumerable.Range(0, member.Inventory.Capacity).Select(i => member.Inventory.At(i))
                    .Any(item => item?.InstanceId == itemId), Is.True);
                Assert.That(member.Inventory.Count(stamina.Id), Is.Zero);
                Assert.That(panel.Roster.DroppedGear.Single().MarkerItem.Definition.Id, Is.EqualTo(stamina.Id));

                while (member.Inventory.TryStore(new ItemInstance(stamina))) { }
                route = FindRoute(unit);
                var leftOnGround = SupplyCrate.CreateBundle(route.Pass, energy, 1, 1, SupplySource.Dropped);
                int added = 0;
                // Fill spare MP stack space before checking a complete loose bundle against the bag.
                while (member.Inventory.TryStore(new ItemInstance(energy))) added++;
                panel.Roster.DroppedGear.Add(leftOnGround);
                Assert.That(command.MoveSelected(route.End).MovedCount, Is.EqualTo(1));
                deadline = Time.realtimeSinceStartup + 4;
                while (command.DevelopmentPickupResult != SupplyActionResult.InventoryFull &&
                    Time.realtimeSinceStartup < deadline) yield return null;
                Assert.That(command.DevelopmentPickupResult, Is.EqualTo(SupplyActionResult.InventoryFull));
                Assert.That(unit.Navigation.AutomaticPickupTravel, Is.False);
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(leftOnGround.IsEmpty, Is.False);
                Assert.That(member.Inventory.Count(energy.Id), Is.EqualTo(1 + added));

                (Vector3 End, Vector3 Pass) FindRoute(SquadUnit walker)
                {
                    Vector3 origin = walker.transform.position;
                    foreach (var heading in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                    {
                        if (!walker.Navigation.TrySpawnPosition(origin + heading * 26, .5f, out var end) ||
                            !walker.Navigation.TrySpawnPosition(origin + heading * 8, .2f, out var pass) ||
                            !walker.Navigation.CanReachDirectly(end) || !walker.Navigation.CanReachDirectly(pass)) continue;
                        return (end, pass);
                    }
                    Assert.Fail("Training start needs a walkable pickup route.");
                    return default;
                }
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator Qa16AutomaticRecoveryResumesAndYieldsToAValidManualItem()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(command.DevelopmentTrainingUnits[0].DeploymentMember);
                var member = command.DevelopmentSkillMember;
                var recipient = panel.Roster.StateFor(command.DevelopmentTrainingUnits[1].DeploymentMember);
                var energy = InventoryCatalog.FindPickup("energy");
                var mobility = InventoryCatalog.FindPickup("mobility-up");
                Assert.That(member.Inventory.TryStore(new ItemInstance(energy)), Is.True);
                Assert.That(member.Inventory.TryStore(new ItemInstance(mobility)), Is.True);
                member.ApplyWeatherExposure(0, 150);
                recipient.ApplyWeatherExposure(0, 150);
                command.AdvanceDevelopmentRecoveryItems();
                Assert.That(member.Inventory.IsUsing, Is.False, "Automatic use defaults to off.");

                member.ChangeDevelopmentRecoveryOption(RecoveryItem.Mp, threshold: true);
                member.ChangeDevelopmentRecoveryOption(RecoveryItem.Mp, threshold: true);
                member.ChangeDevelopmentRecoveryOption(RecoveryItem.Mp, threshold: false);
                Assert.That(command.CopyDevelopmentRecovery(member, recipient), Is.True);
                Assert.That(recipient.RecoveryOptions.mp, Is.EqualTo(RecoveryThreshold.Half));
                command.AdvanceDevelopmentRecoveryItems();
                Assert.That(member.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.Mp));
                Assert.That(recipient.Inventory.IsUsing, Is.False, "Settings are copied without stock or an active use.");

                command.SetDevelopmentTrainingPaused(true);
                command.AdvanceDevelopmentRecoveryItems();
                Assert.That(member.Inventory.Count(energy.Id), Is.EqualTo(1));
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                command.SetDevelopmentTrainingPaused(false);
                member = command.DevelopmentSkillMember;
                Assert.That(member.RecoveryOptions.mp, Is.EqualTo(RecoveryThreshold.Half));
                Assert.That(member.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.Mp));

                int manualSlot = Enumerable.Range(0, member.Inventory.Capacity)
                    .Single(slot => member.Inventory.At(slot)?.Definition.Id == mobility.Id);
                Assert.That(command.UseDevelopmentItem(manualSlot), Is.EqualTo(SupplyActionResult.Treating));
                Assert.That(member.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.None));
                panel.Roster.Advance(mobility.UseTime + .1);
                command.AdvanceDevelopmentRecoveryItems();
                Assert.That(member.Inventory.Count(mobility.Id), Is.Zero);
                Assert.That(member.Inventory.Count(energy.Id), Is.EqualTo(1));
                Assert.That(member.Inventory.IsUsing, Is.False, "The interrupted automatic use waits in the same low-resource episode.");

                member.ChangeDevelopmentRecoveryOption(RecoveryItem.Mp, threshold: true);
                panel.Roster.Advance(.25);
                command.AdvanceDevelopmentRecoveryItems();
                Assert.That(member.Inventory.AutomaticRecoveryPending, Is.EqualTo(RecoveryItem.Mp));
                panel.Roster.Advance(energy.UseTime + .1);
                Assert.That(member.Inventory.Count(energy.Id), Is.Zero);
                Assert.That(member.Energy, Is.EqualTo(member.MaximumEnergy).Within(.001));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator MovementPracticeFrameRetainsOneIdentityThroughLockersRemovalAndResume()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Engineer), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var unit = command.DevelopmentTrainingUnits.Single();
                command.SelectDevelopmentMember(unit.DeploymentMember);
                var member = command.DevelopmentSkillMember;
                var point = Map01Probe.CampfirePad;
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
                panel.Roster.LockerPoint = unit.transform.position;

                const string frameId = EquipmentContent.LightFrameId;
                float baseMove = member.Move;
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.True);
                var frame = member.Inventory.At(Slot(member.Inventory, frameId));
                Assert.That(command.ToggleDevelopmentMovementFrame(Slot(member.Inventory, frameId), frame.InstanceId), Is.True);
                Assert.That(command.MoveDevelopmentLockerItem(Slot(member.Inventory, frameId), deposit: true), Is.True);
                Assert.That(member.Move, Is.EqualTo(baseMove).Within(.001));
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.False);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);

                member = command.DevelopmentSkillMember;
                int stored = Slot(command.DevelopmentLocker, frameId);
                Assert.That(command.DevelopmentLocker.At(stored).InstanceId, Is.EqualTo(frame.InstanceId));
                Assert.That(command.MoveDevelopmentLockerItem(stored, deposit: false), Is.True);
                Assert.That(member.MovementPracticeFrame, Is.Null);
                Assert.That(member.Move, Is.EqualTo(baseMove).Within(.001));

                const string lockerId = "supply-storage";
                Assert.That(member.Inventory.TryStore(new ItemInstance(InventoryCatalog.FindPickup(lockerId))), Is.True);
                Assert.That(command.AimDevelopmentInstallation(Slot(member.Inventory, lockerId)), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True);
                panel.Roster.Advance(3);
                command.AdvanceDevelopmentInstallations();
                var locker = command.DevelopmentInstallations.Single();
                Assert.That(command.TransferDevelopmentInstallationStorage(locker, Slot(member.Inventory, frameId), deposit: true), Is.True);
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.False);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);

                locker = command.DevelopmentInstallations.Single();
                Assert.That(locker.Storage.At(Slot(locker.Storage, frameId)).InstanceId, Is.EqualTo(frame.InstanceId));
                Assert.That(command.ChooseDevelopmentLockerRemoval(locker.EntityId), Is.True);
                Assert.That(command.ConfirmDevelopmentRemoval(), Is.True);
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.False);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.False);
                Assert.That(command.DevelopmentDroppedGear.Single().MarkerItem.InstanceId, Is.EqualTo(frame.InstanceId));
                Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
                member = command.DevelopmentSkillMember;
                Assert.That(member.Inventory.At(Slot(member.Inventory, frameId)).InstanceId, Is.EqualTo(frame.InstanceId));
                Assert.That(member.MovementPracticeFrame, Is.Null);
                Assert.That(member.Move, Is.EqualTo(baseMove).Within(.001));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }

            static int Slot(UnitInventory inventory, string id) => Enumerable.Range(0, inventory.Capacity)
                .Single(slot => inventory.At(slot)?.Definition.Id == id);
        }

        [UnityTest]
        public IEnumerator MovementPracticeFrameTransfersWithoutCarryingTheOldOwnersBonus()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var first = command.DevelopmentTrainingUnits[0];
                var second = command.DevelopmentTrainingUnits[1];
                Assert.That(second.Navigation.Agent.Warp(first.transform.position), Is.True);
                command.SelectDevelopmentMember(first.DeploymentMember);
                var owner = command.DevelopmentSkillMember;
                float original = owner.Move;
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.True);
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.False);
                int slot = FrameSlot(owner);
                var id = owner.Inventory.At(slot).InstanceId;
                Assert.That(owner.Inventory.At(slot).Definition.Level, Is.EqualTo(3));
                Assert.That(owner.Move, Is.EqualTo(original));
                Assert.That(command.ToggleDevelopmentMovementFrame(slot, System.Guid.Empty), Is.False);
                Assert.That(command.ToggleDevelopmentMovementFrame(slot, id), Is.True);
                Assert.That(owner.Move, Is.EqualTo(original + .1f).Within(.0001f));

                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                var invalid = command.CaptureDevelopmentCheckpoint();
                invalid.Members[1].MovementPracticeFrameId = id;
                Assert.That(command.RestoreDevelopmentCheckpoint(invalid), Is.Null);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                owner = command.DevelopmentSkillMember;
                second = command.DevelopmentTrainingUnits[1];
                Assert.That(owner.MovementPracticeFrame.InstanceId, Is.EqualTo(id));
                Assert.That(owner.Move, Is.EqualTo(original + .1f).Within(.0001f));
                Assert.That(command.ShareDevelopmentItem(FrameSlot(owner), second.DeploymentMember.Id), Is.True);
                Assert.That(owner.MovementPracticeFrame, Is.Null);
                Assert.That(owner.Move, Is.EqualTo(original));
                Assert.That(command.TakeDevelopmentMovementFrame(), Is.False);

                command.SelectDevelopmentMember(second.DeploymentMember);
                var recipient = command.DevelopmentSkillMember;
                float recipientMove = recipient.Move;
                int received = FrameSlot(recipient);
                Assert.That(recipient.Inventory.At(received).InstanceId, Is.EqualTo(id));
                Assert.That(recipient.MovementPracticeFrame, Is.Null);
                Assert.That(command.ToggleDevelopmentMovementFrame(received, id), Is.True);
                Assert.That(recipient.Move, Is.EqualTo(recipientMove + .1f).Within(.0001f));
                Assert.That(command.ToggleDevelopmentMovementFrame(received, id), Is.True);
                Assert.That(recipient.Move, Is.EqualTo(recipientMove));
                Assert.That(recipient.Inventory.At(received).InstanceId, Is.EqualTo(id));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }

            static int FrameSlot(DevelopmentRosterMember member) => Enumerable.Range(0, member.Inventory.Capacity)
                .Single(slot => member.Inventory.At(slot)?.Definition.Id == EquipmentContent.LightFrameId);
        }

        [UnityTest]
        public IEnumerator RejectedMapMovePreservesPendingItemUntilRouteIsAccepted()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                var unit = command.DevelopmentTrainingUnits.Single();
                var item = new ItemInstance(InventoryCatalog.FindPickup("health-up"));
                Assert.That(member.Inventory.TryStore(item), Is.True);
                int slot = Enumerable.Range(0, member.Inventory.Capacity).Single(index => member.Inventory.At(index) == item);
                var destination = MapRoute.Flat(unit.transform.position + Vector3.forward * 10);
                Assert.That(MapRoute.TryGround(destination, out _), Is.True);
                Assert.That(command.UseDevelopmentItem(slot), Is.EqualTo(SupplyActionResult.Treating));

                unit.Navigation.Agent.enabled = false;
                Assert.That(command.MoveFromDevelopmentMap(destination), Is.False);
                Assert.That(member.Inventory.IsUsing, Is.True);
                Assert.That(member.Inventory.At(slot), Is.SameAs(item));

                unit.Navigation.Agent.enabled = true;
                Assert.That(command.MoveFromDevelopmentMap(destination), Is.True);
                Assert.That(unit.Navigation.HasDestination, Is.True);
                Assert.That(member.Inventory.IsUsing, Is.False);
                Assert.That(member.Inventory.At(slot), Is.SameAs(item));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator ExistingRoleHealthEnhancerRefreshesAcrossCheckpointAndClampsAtExpiry()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                Assert.That(panel.Roster.Add(ClassSkills.Rifleman), Is.EqualTo(FormationIssue.None));
                Assert.That(panel.TryStartTraining(), Is.True);
                var member = command.DevelopmentSkillMember;
                var enhancer = InventoryCatalog.FindPickup("health-up");
                int baseMaximum = member.MaximumHealth;
                Assert.That(member.Inventory.TryStore(new ItemInstance(enhancer)), Is.True);
                Assert.That(member.Inventory.TryStore(new ItemInstance(enhancer)), Is.True);
                int slot = Enumerable.Range(0, member.Inventory.Capacity)
                    .Single(index => member.Inventory.At(index)?.Definition.Id == enhancer.Id);

                Assert.That(command.UseDevelopmentItem(slot), Is.EqualTo(SupplyActionResult.Treating));
                panel.Roster.Advance(enhancer.UseTime);
                Assert.That(member.Health, Is.EqualTo(baseMaximum));
                Assert.That(member.MaximumHealth, Is.EqualTo(baseMaximum + enhancer.Magnitude));
                panel.Roster.Advance(15);
                Assert.That(member.Health, Is.GreaterThan(baseMaximum));
                double earlierRemaining = member.HealthEnhancementRemaining;
                double healthBeforeRefresh = member.Health;
                Assert.That(command.UseDevelopmentItem(slot), Is.EqualTo(SupplyActionResult.Treating));
                panel.Roster.Advance(enhancer.UseTime);
                Assert.That(member.Inventory.Count(enhancer.Id), Is.Zero);
                Assert.That(member.MaximumHealth, Is.EqualTo(baseMaximum + enhancer.Magnitude));
                Assert.That(member.HealthEnhancementRemaining, Is.EqualTo(enhancer.Duration).And.GreaterThan(earlierRemaining));
                Assert.That(member.Health, Is.EqualTo(healthBeforeRefresh + enhancer.UseTime * member.HealthRecovery.Value).Within(.0001));

                double savedHealth = member.Health;
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                member = command.DevelopmentSkillMember;
                Assert.That(member.Health, Is.EqualTo(savedHealth));
                Assert.That(member.MaximumHealth, Is.EqualTo(baseMaximum + enhancer.Magnitude));
                panel.Roster.Advance(member.HealthEnhancementRemaining - .25);
                Assert.That(member.Health, Is.GreaterThan(baseMaximum));
                Assert.That(member.HealthEnhancementRemaining, Is.EqualTo(.25).Within(.0001));
                panel.Roster.Advance(.25);
                Assert.That(member.HealthEnhancementRemaining, Is.Zero);
                Assert.That(member.Health, Is.EqualTo(baseMaximum));
                Assert.That(member.MaximumHealth, Is.EqualTo(baseMaximum));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator FixedPickupAndLogisticsStackSurviveUseAndLockerCheckpoint()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add(DevelopmentRoleCatalog.LogisticsRoleId), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            member.Progression.AwardExperience(100000);
            for (int rank = 0; rank < 4; rank++)
                Assert.That(member.Invest(GrowthSkill.Q), Is.EqualTo(InvestmentResult.Applied));
            Assert.That(panel.Roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(member.Member);

            var navigation = command.DevelopmentTrainingUnits[0].Navigation;
            var fixedAid = command.DevelopmentFixedSupplies.First(crate => crate.MarkerItem.Definition.Id == "treatment");
            var fixedId = fixedAid.EntityId;
            Assert.That(navigation.Agent.Warp(fixedAid.Position), Is.True);
            Assert.That(command.TakeDevelopmentSupply(), Is.EqualTo(SupplyActionResult.Collected));
            Assert.That(command.DevelopmentFixedSupplies.Any(crate => crate.EntityId == fixedId), Is.False);
            Assert.That(member.Inventory.Count("treatment"), Is.GreaterThan(0));

            var healthUp = InventoryCatalog.FindPickup("health-up");
            float startHealth = (float)member.Health;
            for (int index = 0; index < 4; index++)
                Assert.That(member.Inventory.TryStore(new ItemInstance(healthUp)), Is.True);
            int buffSlot = Enumerable.Range(0, member.Inventory.Capacity)
                .Single(slot => member.Inventory.At(slot)?.Definition.Id == healthUp.Id);
            Assert.That(member.Inventory.Quantity(buffSlot), Is.EqualTo(4));

            Assert.That(command.UseDevelopmentItem(buffSlot), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(command.CancelDevelopmentItem(), Is.True);
            Assert.That(member.Inventory.Quantity(buffSlot), Is.EqualTo(4));
            Assert.That(command.UseDevelopmentItem(buffSlot), Is.EqualTo(SupplyActionResult.Treating));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            panel.Roster.Advance(healthUp.UseTime);
            Assert.That(member.Inventory.Quantity(buffSlot), Is.EqualTo(3));
            Assert.That(member.Health, Is.EqualTo(startHealth));
            Assert.That(member.MaximumHealth, Is.EqualTo(startHealth + healthUp.Magnitude));

            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            member = command.DevelopmentSkillMember;
            Assert.That(member.Inventory.IsUsing, Is.True);
            Assert.That(member.Inventory.Quantity(buffSlot), Is.EqualTo(4));
            panel.Roster.Advance(healthUp.UseTime);
            Assert.That(member.Inventory.Quantity(buffSlot), Is.EqualTo(3));
            Assert.That(member.Inventory.IsUsing, Is.False);

            Assert.That(panel.Roster.LockerPoint.HasValue, Is.True);
            var locker = panel.Roster.LockerPoint.Value;
            Assert.That(command.DevelopmentTrainingUnits[0].Navigation.Agent.Warp(locker), Is.True);
            Assert.That(command.DevelopmentTrainingUnits[1].Navigation.Agent.Warp(locker), Is.True);
            Assert.That(command.MoveDevelopmentLockerItem(buffSlot, deposit: true), Is.True);
            Assert.That(command.ShareDevelopmentItem(buffSlot, command.DevelopmentTrainingUnits[1].DeploymentMember.Id), Is.True);
            Assert.That(member.Inventory.Quantity(buffSlot), Is.EqualTo(1));
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            member = command.DevelopmentSkillMember;
            Assert.That(command.DevelopmentFixedSupplies.Any(crate => crate.EntityId == fixedId), Is.False);
            Assert.That(command.DevelopmentLocker.Count(healthUp.Id), Is.EqualTo(1));
            Assert.That(command.DevelopmentTrainingUnits[1].Inventory.Count(healthUp.Id), Is.EqualTo(1));
            Assert.That(command.MoveDevelopmentLockerItem(0, deposit: false), Is.True);
            Assert.That(member.Inventory.Quantity(buffSlot), Is.EqualTo(2));
            Assert.That(member.HealthEnhancementRemaining, Is.EqualTo(healthUp.Duration));
            panel.Roster.Advance(healthUp.Duration);
            Assert.That(member.MaximumHealth, Is.EqualTo(startHealth));
            Assert.That(member.Health, Is.LessThanOrEqualTo(startHealth));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;
        }
    }
}
