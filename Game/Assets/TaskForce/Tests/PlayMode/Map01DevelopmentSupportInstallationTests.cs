using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSupportInstallationTests
    {
        [UnityTest]
        public IEnumerator InventoryBarricadeKeepsItsItemAndConditionThroughPlacementAndRecovery()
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
                Assert.That(panel.TryStartTraining(), Is.True);
                var definition = InventoryCatalog.FindPickup("barricade");
                var kit = new ItemInstance(definition);
                Assert.That(command.DevelopmentSkillMember.Inventory.TryStore(kit), Is.True);
                var point = Map01Probe.CampfirePad;
                var unit = command.DevelopmentTrainingUnits[0];
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);
                const float yaw = 35;

                Assert.That(command.AimDevelopmentInstallation(0), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point, yaw), Is.True);
                Advance(1);
                Assert.That(command.CancelDevelopmentInstallation(), Is.True);
                Assert.That(command.DevelopmentSkillMember.Inventory.At(0), Is.SameAs(kit));
                Assert.That(command.DevelopmentInstallations, Is.Empty);

                Assert.That(command.AimDevelopmentInstallation(0), Is.True);
                Assert.That(command.ConfirmDevelopmentInstallation(point, yaw), Is.True);
                Advance(1);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                Advance(1);
                var site = command.DevelopmentInstallations.Single();
                Assert.That(site.Item.InstanceId, Is.EqualTo(kit.InstanceId));
                Assert.That(site.MaximumHealth, Is.EqualTo(500));
                Assert.That(site.transform.eulerAngles.y, Is.EqualTo(yaw).Within(.01));
                Assert.That(command.DevelopmentSkillMember.Inventory.At(0), Is.Null);

                var state = site.CaptureInstallation(panel.Roster.Clock, 1);
                state.health = 449;
                site.RestoreInstallation(state);
                Assert.That(command.BeginDevelopmentInstallationRecovery(site), Is.False);
                state.health = 450;
                site.RestoreInstallation(state);
                Assert.That(panel.SaveSessionCheckpoint(), Is.True);
                Assert.That(panel.LoadSessionCheckpoint(), Is.True);
                var restored = command.DevelopmentInstallations.Single();
                Assert.That(restored.EntityId, Is.EqualTo(site.EntityId));
                Assert.That(command.BeginDevelopmentInstallationRecovery(restored), Is.True);
                Advance(1);
                Assert.That(command.DevelopmentInstallations, Has.Count.EqualTo(1));
                Advance(1);
                Assert.That(command.DevelopmentInstallations, Is.Empty);
                var recovered = command.DevelopmentSkillMember.Inventory.At(0);
                Assert.That(recovered.InstanceId, Is.EqualTo(kit.InstanceId));
                Assert.That(recovered.InstallationHealth, Is.EqualTo(452).Within(.001));
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }

            void Advance(double seconds)
            {
                panel.Roster.Advance(seconds);
                command.AdvanceDevelopmentInstallations();
            }
        }

        [UnityTest]
        public IEnumerator PlacesSupportKitsAndRestoresIndependentSitesAndWork()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            Assert.That(panel.Roster.Add("logistics-specialist"), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            Assert.That(panel.TryStartTraining(), Is.True);
            command.SelectDevelopmentMember(member.Member);
            var unit = command.DevelopmentTrainingUnits[0];
            var weather = command.TrainingEnvironment.Weather.Snapshot;
            weather.options.fixedKind = WeatherKind.Clear;
            weather.options.fixedLevel = 0;
            Assert.That(command.TrainingEnvironment.Weather.TryRestore(weather), Is.True);
            var pad = Map01Probe.CampfirePad;
            var restPoint = pad;
            var secondPoint = pad + Vector3.forward * 6;
            var clinicPoint = pad + Vector3.forward * 12;

            var restKit = Add("rest-site");
            Aim(restKit, restPoint);
            Advance(1);
            Assert.That(command.DevelopmentInstallations, Is.Empty);
            Assert.That(command.CancelDevelopmentInstallation(), Is.True);
            Advance(2);
            Assert.That(member.Inventory.At(Find(restKit)), Is.SameAs(restKit));
            Assert.That(command.DevelopmentInstallations, Is.Empty);
            Aim(restKit, restPoint);
            Advance(2);
            Assert.That(command.DevelopmentInstallations.Single().MaximumHealth, Is.EqualTo(200));
            Assert.That(Find(restKit), Is.EqualTo(-1));

            var secondRest = Add("rest-site");
            Assert.That(command.AimDevelopmentInstallation(Find(secondRest)), Is.True);
            Assert.That(command.ConfirmDevelopmentInstallation(restPoint), Is.False);
            Assert.That(command.CancelDevelopmentInstallation(), Is.True);
            Aim(secondRest, secondPoint);
            Advance(2);
            var clinicKit = Add("field-infirmary");
            Aim(clinicKit, clinicPoint);
            Advance(1);
            Assert.That(command.DevelopmentInstallations.Count, Is.EqualTo(2));
            var restIds = command.DevelopmentInstallations.Select(site => site.EntityId).ToArray();
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Advance(2);
            Assert.That(command.DevelopmentInstallations.Count, Is.EqualTo(3));
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Rebind();
            Assert.That(command.DevelopmentInstallations.Select(site => site.EntityId), Is.EqualTo(restIds));
            Assert.That(command.DevelopmentInstallationProgress.Value.Remaining, Is.EqualTo(2).Within(.001));
            Advance(2);
            Assert.That(command.DevelopmentInstallations.Single(site => site.Kind == InstallationKind.FieldInfirmary).MaximumHealth,
                Is.EqualTo(300));

            WarpNear(secondPoint);
            Assert.That(member.ExerciseRecovery(), Is.True);
            double health = member.Health;
            float stamina = member.StaminaCapacity - 20;
            unit.Navigation.RestoreMovementState(new SquadMemberCheckpoint { stamina = stamina }, 0);
            Advance(1);
            Assert.That(member.Stamina, Is.EqualTo(stamina + 3).Within(.001));
            Assert.That(member.Health, Is.EqualTo(health + member.HealthRecovery.Value + 2).Within(.001));

            var lockerKit = Add("supply-storage");
            Assert.That(command.AimDevelopmentInstallation(Find(lockerKit)), Is.True);
            bool found = false;
            foreach (var offset in new[] { Vector3.forward * 18, Vector3.right * 4, Vector3.left * 4, Vector3.back * 4 })
            {
                var point = pad + offset;
                if (!Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back) ||
                    !command.ConfirmDevelopmentInstallation(point)) continue;
                found = true;
                break;
            }
            Assert.That(found, Is.True);
            Advance(3);
            var locker = command.DevelopmentInstallations.Single(site => site.Kind == InstallationKind.SupplyStorage);
            Assert.That(locker.MaximumHealth, Is.EqualTo(400));
            Assert.That(locker.Storage.Capacity, Is.EqualTo(8));
            var kitId = locker.Item.InstanceId;
            var lockerId = locker.EntityId;
            var stored = Add("gear.energy");
            var storedId = stored.InstanceId;
            Assert.That(command.TransferDevelopmentInstallationStorage(locker, Find(stored), deposit: true), Is.True);
            Assert.That(command.BeginDevelopmentInstallationRecovery(locker), Is.False);

            var allIds = command.DevelopmentInstallations.Select(site => site.EntityId).ToArray();
            Assert.That(panel.SaveSessionCheckpoint(), Is.True);
            Assert.That(panel.LoadSessionCheckpoint(), Is.True);
            Rebind();
            Assert.That(command.DevelopmentInstallations.Select(site => site.EntityId), Is.EqualTo(allIds));
            locker = command.DevelopmentInstallations.Single(site => site.EntityId == lockerId);
            Assert.That(locker.Storage.At(0).InstanceId, Is.EqualTo(storedId));
            Assert.That(command.TransferDevelopmentInstallationStorage(locker, 0, deposit: false), Is.True);
            Assert.That(locker.Storage.StorageEmpty, Is.True);

            var condition = locker.CaptureInstallation(panel.Roster.Clock, 1);
            condition.health = 359;
            locker.RestoreInstallation(condition);
            Assert.That(command.BeginDevelopmentInstallationRecovery(locker), Is.False);
            condition.health = 360;
            locker.RestoreInstallation(condition);
            Assert.That(command.BeginDevelopmentInstallationRecovery(locker), Is.True);
            Advance(2);
            Assert.That(command.DevelopmentInstallations.Count, Is.EqualTo(3));
            Assert.That(command.DevelopmentInstallations.Any(site => site.EntityId == lockerId), Is.False);
            Assert.That(Enumerable.Range(0, member.Inventory.Capacity).Select(member.Inventory.At)
                .Single(item => item?.InstanceId == kitId).InstallationHealth, Is.EqualTo(362).Within(.001));
            Assert.That(command.ActiveEncounter, Is.Null);

            Object.Destroy(panel);
            yield return null;

            ItemInstance Add(string id)
            {
                var item = new ItemInstance(InventoryCatalog.FindPickup(id));
                Assert.That(member.Inventory.TryStore(item), Is.True, id);
                return item;
            }

            int Find(ItemInstance item) => Enumerable.Range(0, member.Inventory.Capacity)
                .Where(slot => member.Inventory.At(slot)?.InstanceId == item.InstanceId).DefaultIfEmpty(-1).First();

            void Advance(double seconds)
            {
                panel.Roster.Advance(seconds);
                command.AdvanceDevelopmentInstallations();
            }

            void Rebind()
            {
                unit = command.DevelopmentTrainingUnits[0];
                member = command.DevelopmentSkillMember;
            }

            void WarpNear(Vector3 point) =>
                Assert.That(Map01Probe.InstallationResumeFixture.WarpForPlacement(unit, point, Vector3.back), Is.True);

            void Aim(ItemInstance item, Vector3 point)
            {
                WarpNear(point);
                Assert.That(command.AimDevelopmentInstallation(Find(item)), Is.True, item.Definition.Id);
                Assert.That(command.ConfirmDevelopmentInstallation(point), Is.True, item.Definition.Id);
            }
        }
    }
}
