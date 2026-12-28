using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01GraphicsOptionsTests
    {
        [UnityTest]
        public IEnumerator FormationAndPauseApplyRuntimeGraphicsAndPreserveTheOriginalAsset()
        {
            int originalVSync = QualitySettings.vSyncCount;
            int originalCap = Application.targetFrameRate;
            var originalPipeline = QualitySettings.renderPipeline;
            var originalGraphics = GameGraphicsRuntime.Observe(default);
            string originalLanguage = UiText.PreferredLanguage;
            float originalTimeScale = Time.timeScale;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var panel = command.GetComponent<FormationPanel>();
                command.Display.BindGraphics(GameGraphicsRuntime.Apply);
                Assert.That(Map01Probe.ExerciseGraphicsSettings(command.Display), Is.True);
                Assert.That(QualitySettings.renderPipeline, Is.Not.SameAs(originalPipeline));
                Assert.That(panel.BlocksWorldInput, Is.True);
                if (UiText.KoreanAvailable)
                {
                    UiText.SetLanguage(UiText.KoreanCode, false);
                    Assert.That(GameObject.Find("Graphics Preset High").GetComponentInChildren<Text>().text, Is.EqualTo("높음"));
                    foreach (var size in new[] { new Vector2(960, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                        Assert.That(Map01Probe.DisplayMenuFits(size), Is.True, size.ToString());
                }
                Assert.That(UiText.Format("GraphicsVSyncNote", true, "120 FPS"), Does.Contain("120 FPS"));
                Assert.That(panel.HandleSaveMenuEscape(), Is.True);
                Click("Back from Display Options");
                Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);

                var encounter = command.ActiveEncounter;
                for (int i = 0; i < 300 && encounter.Roaming.Skipped < encounter.Roaming.Planned; i++)
                    encounter.Roaming.Advance(.00001, _ => RoamingBlock.Terrain);
                yield return null;
                yield return null;
                Assert.That(command.SquadMembers.Count, Is.EqualTo(1));
                Assert.That(encounter.Roaming.Created, Is.Zero);
                Click("Pause Match");
                double pausedTime = encounter.Evacuation.Elapsed;
                Click("Open Display Options");
                Click("Open Graphics Options");
                Click("Graphics VSync");
                Assert.That(Map01Probe.AppliedGraphics(command.Display, 1.1f, 0, 0, 120), Is.True);
                Click("Reset Graphics Options");
                Assert.That(Map01Probe.AppliedGraphics(command.Display, 1, 50, 0, -1), Is.True);
                Assert.That(QualitySettings.renderPipeline, Is.SameAs(originalPipeline));
                Assert.That(encounter.Evacuation.Elapsed, Is.EqualTo(pausedTime));
                Assert.That(command.AcceptsWorldInput, Is.False);
                Click("Back from Graphics Options");
                Click("Back from Display Options");
                Click("Resume Match");
                yield return null;
                yield return null;
                Assert.That(encounter.Evacuation.Elapsed, Is.GreaterThan(pausedTime));
                Assert.That(GameGraphicsRuntime.Observe(default).renderScale, Is.EqualTo(originalGraphics.renderScale));
                Assert.That(GameGraphicsRuntime.Observe(default).shadowDistance, Is.EqualTo(originalGraphics.shadowDistance));
            }
            finally
            {
                GameGraphicsRuntime.ReleasePipeline();
                QualitySettings.vSyncCount = originalVSync;
                Application.targetFrameRate = originalCap;
                UiText.SetLanguage(originalLanguage, persist: false);
                Time.timeScale = originalTimeScale;
            }
        }

        private static void Click(string name)
        {
            var control = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(control != null && control.interactable, Is.True, name);
            control.onClick.Invoke();
        }
    }
}
