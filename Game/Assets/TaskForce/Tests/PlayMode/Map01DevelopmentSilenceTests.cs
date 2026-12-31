using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01DevelopmentSilenceTests
    {
        private sealed class FirstItem : System.Random
        {
            public override int Next(int maxValue) => 0;
        }

        [UnityTest]
        public IEnumerator SilenceAuraBadgeTracksOnlyTheReceivedRestrictionAndHasKoreanHelp()
        {
            var badge = ReceivedAuraIcons.Badges.Single(row => row.Effect == ReceivedAura.Silence);
            Assert.That(badge.Badge, Is.EqualTo("[SIL]"));
            Assert.That(UiText.Format(badge.LabelKey, korean: true),
                Does.Contain("새 액티브 스킬").And.Contain("이미 시작한 회복·지원은 완료"));
            Assert.That(ReceivedAuraIcons.Read(default, 0, silenced: false), Is.EqualTo(ReceivedAura.None));
            Assert.That(ReceivedAuraIcons.Read(default, .10f, silenced: true),
                Is.EqualTo(ReceivedAura.Cooldown | ReceivedAura.Silence));

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var normal = command.GetComponent<FormationPanel>();
            if (normal != null) Object.Destroy(normal);
            yield return null;

            var panel = command.OpenDevelopmentRoster();
            try
            {
                var member = Add(panel, DevelopmentRoleCatalog.LogisticsRoleId);
                Assert.That(panel.TryStartTraining(), Is.True);
                var unit = command.DevelopmentTrainingUnits.Single();
                var point = unit.transform.position;
                Assert.That(Read(), Is.False);
                // Neutral training source, with no NPC or skill execution.
                command.TrainingEnvironment.SetSilenceMarker(point + Vector3.right * 151);
                Assert.That(Read(), Is.False);
                command.TrainingEnvironment.SetSilenceMarker(point);
                Assert.That(Read(), Is.True);
                command.TrainingEnvironment.SetSilenceMarker(null);
                Assert.That(Read(), Is.False);

                bool Read() => (ReceivedAuraIcons.ReadTraining(panel.Roster, member, unit) & ReceivedAura.Silence) != 0;
            }
            finally
            {
                command.EndDevelopmentTraining();
                Object.Destroy(panel);
            }
        }

        [UnityTest]
        public IEnumerator NeutralMarkerBlocksNewCastsAndRestoresWhileExistingWorkFinishes()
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
                var supply = Add(panel, DevelopmentRoleCatalog.LogisticsRoleId, GrowthSkill.W, GrowthSkill.E);
                var bio = Add(panel, "bio-enhanced-operative", GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E);
                Assert.That(panel.TryStartTraining(), Is.True);
                command.SelectDevelopmentMember(bio.Member);
                bio.ExerciseRecovery();
                Assert.That(bio.UseSkill(GrowthSkill.W), Is.EqualTo(SkillResult.Applied));

                command.SelectDevelopmentMember(supply.Member);
                var unit = command.DevelopmentTrainingUnits[0];
                Vector3 center = unit.transform.position;
                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.True);
                Assert.That(command.PlaceDevelopmentSilenceMarker(), Is.True);
                Assert.That(command.PlaceDevelopmentSilenceMarker(), Is.False);
                Assert.That(command.TrainingEnvironment.SuppressesNewSkillsAt(center + Vector3.right * 150), Is.True);
                Assert.That(command.TrainingEnvironment.SuppressesNewSkillsAt(center + Vector3.right * 151), Is.False);
                double supplyEnergy = supply.Energy;
                Assert.That(command.ConfirmDevelopmentSupply(center, new FirstItem()), Is.False);
                Assert.That(supply.Energy, Is.EqualTo(supplyEnergy));
                Assert.That(supply.ReadSkill(GrowthSkill.W).Cooldown, Is.Zero);
                Assert.That(command.CancelDevelopmentSupply(), Is.True);
                Assert.That(command.RemoveDevelopmentSilenceMarker(), Is.True);

                Assert.That(command.BeginDevelopmentSupply(GrowthSkill.W), Is.True);
                Assert.That(command.ConfirmDevelopmentSupply(center, new FirstItem()), Is.True);
                Assert.That(command.PlaceDevelopmentSilenceMarker(), Is.True);
                Assert.That(supply.ReadSkill(GrowthSkill.W).Block, Is.EqualTo(SkillResult.Preparing));
                Assert.That(bio.NewSkillsSuppressed, Is.True);
                double bioEnergy = bio.Energy;
                Assert.That(bio.UseSkill(GrowthSkill.E), Is.EqualTo(SkillResult.Silenced));
                Assert.That(bio.Energy, Is.EqualTo(bioEnergy));
                Assert.That(bio.ImmuneToGameInfection, Is.True);

                var aid = InventoryCatalog.FindPickup("health-up");
                Assert.That(supply.Inventory.TryStore(new ItemInstance(aid)), Is.True);
                int slot = Enumerable.Range(0, supply.Inventory.Capacity)
                    .Single(index => supply.Inventory.At(index)?.Definition.Id == aid.Id);
                Assert.That(command.UseDevelopmentItem(slot), Is.EqualTo(SupplyActionResult.Treating));
                Assert.That(unit.Navigation.TrySpawnPosition(center + Vector3.forward * 10, 5, out var destination), Is.True);
                Assert.That(command.MoveSelected(destination).MovedCount, Is.EqualTo(1));

                command.SetDevelopmentTrainingPaused(true);
                double elapsed = command.TrainingEnvironment.Elapsed;
                Assert.That(command.RemoveDevelopmentSilenceMarker(), Is.False);
                yield return null;
                Assert.That(command.TrainingEnvironment.Elapsed, Is.EqualTo(elapsed));
                var saved = DevelopmentTrainingStore.Decode(DevelopmentTrainingStore.Encode(command.CaptureDevelopmentCheckpoint()));
                Assert.That(saved, Is.Not.Null);
                var restored = command.RestoreDevelopmentCheckpoint(saved);
                Assert.That(restored, Is.Not.Null);
                Assert.That(command.DevelopmentTrainingPaused, Is.True);
                Assert.That(command.TrainingEnvironment.SuppressesNewSkillsAt(center), Is.True);
                var restoredSupply = restored.StateFor(restored.Formation.Members.Single(member => member.Id == supply.Member.Id));
                var restoredBio = restored.StateFor(restored.Formation.Members.Single(member => member.Id == bio.Member.Id));
                Assert.That(restoredSupply.Logistics.SupplyPending, Is.True);
                Assert.That(restoredBio.ReadSkill(GrowthSkill.W).Active, Is.True);

                command.SetDevelopmentTrainingPaused(false);
                restored.Advance(5.01);
                command.AdvanceDevelopmentSupply();
                Assert.That(command.DevelopmentSupplies.Count, Is.EqualTo(3));
                Assert.That(restoredBio.ReadSkill(GrowthSkill.W).Active, Is.False);
                Assert.That(restoredSupply.ReadSkill(GrowthSkill.E).Block, Is.EqualTo(SkillResult.Silenced));
                Assert.That(command.RemoveDevelopmentSilenceMarker(), Is.True);
                Assert.That(restoredSupply.ReadSkill(GrowthSkill.E).Block, Is.EqualTo(SkillResult.None));
                Assert.That(command.ActiveEncounter, Is.Null);
            }
            finally
            {
                Object.Destroy(panel);
            }
            yield return null;
        }

        private static DevelopmentRosterMember Add(DevelopmentRosterPanel panel, string role, params GrowthSkill[] skills)
        {
            Assert.That(panel.Roster.Add(role), Is.EqualTo(FormationIssue.None));
            var member = panel.Roster.Selected;
            member.Progression.AwardExperience(1000);
            foreach (var skill in skills)
                Assert.That(member.Invest(skill), Is.EqualTo(InvestmentResult.Applied));
            return member;
        }
    }
}
