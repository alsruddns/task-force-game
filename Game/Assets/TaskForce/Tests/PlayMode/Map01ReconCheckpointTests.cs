using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ReconCheckpointTests
    {
        [UnityTest]
        public IEnumerator RestoresDamagedRadarAsOneObjectAndKeepsLegacyRevealUntilExpiry()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Recon checkpoint";
            foreach (string label in new[] { "Add Scout (4 max)", "Leader 1", "Start combat" })
                GameObject.Find(label).GetComponent<Button>().onClick.Invoke();
            yield return null;

            var encounter = command.ActiveEncounter;
            var scout = command.SquadMembers[0];
            var actor = scout.GetComponent<Combatant>();
            var input = Object.FindFirstObjectByType<RtsInputController>();
            var center = new Vector3(-1096, 0, -1165);
            Assert.That(scout.Navigation.TrySpawnPosition(center + Vector3.right * .5f, 1, out var standing), Is.True);
            Assert.That(scout.Navigation.Agent.Warp(standing), Is.True);
            Assert.That(scout.Progression.InvestSkill(GrowthSkill.W, 0), Is.EqualTo(InvestmentResult.Applied));
            command.GetComponent<UnitSelection>().SelectSingle(scout, false);
            input.PressSkill(GrowthSkill.W, false);
            Assert.That(input.SubmitAimedSkill(new SkillTarget(center)), Is.EqualTo(SkillResult.Applied));
            var radar = encounter.Installations.Single();
            radar.Damage(37);
            double now = Time.timeAsDouble;
            var legacyPoint = center + Vector3.forward * 4;
            var legacyRank = new SkillRankData(30, 60, duration: 25, areaRadius: 700);
            Assert.That(encounter.InstallLegacyReconReveal(legacyPoint, legacyRank, now, scout.UnitId), Is.True);
            Assert.That(encounter.CaptureCheckpoint(out var saved), Is.EqualTo(CheckpointStatus.Ok));
            Assert.That(saved.entities.installations.Single().revealRadius, Is.EqualTo(300));
            Assert.That(saved.entities.radar.Single().radius, Is.EqualTo(700));
            string radarId = radar.EntityId.ToString("N");
            saved = JsonUtility.FromJson<MapMatchCheckpoint>(JsonUtility.ToJson(saved));
            Assert.That(saved.Validate(), Is.EqualTo(CheckpointStatus.Ok), "serialized checkpoint");
            Assert.That(encounter.PreviewCheckpoint(saved, out _), Is.EqualTo(CheckpointStatus.Ok), "same-scene preview");

            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(command.ResumeDiagnostic(saved, new TraitProfile()), Is.EqualTo(CheckpointStatus.Ok));
            encounter = command.ActiveEncounter;
            radar = encounter.Installations.Single();
            now = Time.timeAsDouble;
            Assert.That(radar.EntityId.ToString("N"), Is.EqualTo(radarId));
            Assert.That(radar.Health, Is.EqualTo(113));
            Assert.That(radar.ExpiresAt - now, Is.EqualTo(saved.entities.installations[0].remaining).Within(.001));
            Assert.That(encounter.ReconRadar.Areas.Count, Is.EqualTo(2));
            Assert.That(encounter.ReconRadar.Covers(legacyPoint + Vector3.right * 690, now + 24), Is.True);
            Assert.That(encounter.ReconRadar.Covers(legacyPoint + Vector3.right * 690, now + 25.01), Is.False);
            radar.Damage(113);
            Assert.That(encounter.Installations, Is.Empty);
            Assert.That(encounter.ReconRadar.Areas.Count, Is.EqualTo(1));
            Assert.That(encounter.PlacementFloors.CheckPlacement(center, now), Is.EqualTo(MapPlacementResult.Placed));
        }
    }
}
