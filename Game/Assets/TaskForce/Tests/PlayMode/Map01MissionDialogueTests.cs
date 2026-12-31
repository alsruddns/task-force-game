using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01MissionDialogueTests
    {
        [UnityTest]
        public IEnumerator SimulatedMalfunctionRecoversOnceAndKeepsRemainingTime()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.PlayerSaves, Is.Null);
            Assert.That(Map01Probe.DeployDialogueFixture(command), Is.True);
            yield return null;
            var encounter = command.ActiveEncounter;
            var member = command.SquadMembers[0];
            var actor = member.GetComponent<Combatant>();
            var item = member.Inventory.At(UnitInventory.PrimarySlot);
            double start = Time.timeAsDouble + 10;
            encounter.Subtitles.Advance(start, false, false, false);

            Assert.That(actor.RegisterGameMalfunction(start), Is.True);
            Assert.That(actor.RegisterGameMalfunction(start + .5), Is.False);
            Assert.That(actor.GameMalfunctionSeconds(start + .5), Is.EqualTo(1).Within(.000001));
            var line = encounter.Subtitles.Advance(start, false, true, true);
            Assert.That(line?.Key, Is.EqualTo("DialogueGameMalfunction"));
            Assert.That(line?.Name, Is.EqualTo(member.name));
            Assert.That(GameObject.Find("Mission Subtitle"), Is.Null);

            var saved = item.CaptureItem(start + .5);
            var restored = ItemInstance.FromCheckpoint(saved, _ => item.Definition,
                new System.Collections.Generic.HashSet<Guid>(), 100, 0);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.GameMalfunctionRemaining(100), Is.EqualTo(1).Within(.000001));
            Assert.That(restored.FinishGameMalfunction(100.99), Is.False);
            Assert.That(restored.FinishGameMalfunction(101), Is.True);

            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                actor.AdvanceMagazineAction(start + 2);
                Assert.That(actor.HasGameMalfunction, Is.True);
            }
            finally { Time.timeScale = scale; }

            actor.AdvanceMagazineAction(start + 1.49);
            Assert.That(actor.HasGameMalfunction, Is.True);
            actor.AdvanceMagazineAction(start + 1.5);
            Assert.That(actor.HasGameMalfunction, Is.False);
            Assert.That(encounter.Subtitles.Advance(start + 4.1, false, true, true), Is.Null);
            Assert.That(actor.RegisterGameMalfunction(start + 4.2), Is.True);
            Assert.That(encounter.Subtitles.Advance(start + 4.2, false, true, true)?.Key, Is.EqualTo("DialogueGameMalfunction"));
        }

        [UnityTest]
        public IEnumerator MissionEventsStayReadableWithoutHudAndDoNotReplayOnPlayerContinue()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-Dialogue-" + Guid.NewGuid().ToString("N"));
            UnitCommand command = null;
            float scale = Time.timeScale;
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                Click("Formation Display Options");
                Click("Display Dialogue");
                Assert.That(command.Display.Shows(HudDisplay.Dialogue), Is.False);
                Click("Display Dialogue");
                Click("Display ImportantDialogue");
                Assert.That(command.Display.Shows(HudDisplay.ImportantDialogue), Is.False);
                Click("Display ImportantDialogue");
                Click("Back from Display Options");
                Assert.That(Map01Probe.DeployDialogueFixture(command), Is.True);
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(GameObject.Find("Weather Radio Message"), Is.Null);
                Assert.That(GameObject.Find("Weather Status"), Is.Not.Null);
                command.Display.Toggle(HudDisplay.Radio);
                yield return null;
                yield return null;
                Assert.That(encounter.Subtitles.Advance(Time.timeAsDouble, false, true, true)?.Key, Is.EqualTo("DialogueStart"));
                Assert.That(GameObject.Find("Mission Subtitle"), Is.Null);

                var ally = command.SquadMembers[1].GetComponent<Combatant>();
                Assert.That(ally.TryApplyInjury(Injury.Critical, Time.timeAsDouble), Is.True);
                encounter.Subtitles.Advance(Time.timeAsDouble + 4.1, false, true, true);
                yield return null;
                yield return null;
                Assert.That(encounter.Subtitles.Advance(Time.timeAsDouble, false, true, true)?.Key, Is.EqualTo("DialogueAllyCritical"));
                Assert.That(GameObject.Find("Mission Subtitle"), Is.Null);
                Assert.That(ally.TryApplyInjury(Injury.Critical, Time.timeAsDouble), Is.False);

                var site = encounter.SideObjectives.Sites[0];
                encounter.Evacuation.Advance(site.AvailableAt - encounter.Evacuation.Elapsed);
                Assert.That(Map01Probe.ApproachObjective(command, site), Is.True);
                yield return null;
                Click("Side objective 1");
                Assert.That(site.Completed, Is.True);
                encounter.Subtitles.Advance(Time.timeAsDouble + 4.1, false, true, true);
                yield return null;
                yield return null;
                Assert.That(encounter.Subtitles.Advance(Time.timeAsDouble, false, true, true)?.Key, Is.EqualTo("DialogueObjective"));
                Assert.That(GameObject.Find("Mission Subtitle"), Is.Null);

                string runId = encounter.RunId;
                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                command.UseIsolatedSaves(folder);
                command.GetComponent<FormationPanel>().UseTraitProfile(new TraitProfile());
                yield return null;
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter.RunId, Is.EqualTo(runId));
                Assert.That(encounter.SideObjectives.Sites[0].Completed, Is.True);
                Assert.That(command.SquadMembers[1].GetComponent<Combatant>().ActionBlocked, Is.True);
                Assert.That(encounter.Subtitles.Advance(Time.timeAsDouble, false, true, true), Is.Null);
            }
            finally
            {
                Time.timeScale = scale;
                if (command?.PlayerSaves?.List(MatchSaveType.Manual, out var slots) == CheckpointStatus.Ok)
                    foreach (var slot in slots) command.PlayerSaves.Delete(MatchSaveType.Manual, slot.Id);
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
