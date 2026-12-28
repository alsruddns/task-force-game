using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01ReconTests
    {
        private static readonly Vector3 Anchor = new(-1090, 0, -1165);
        private static readonly Vector3 RadarGround = Anchor + Vector3.left * 6;
        private SquadUnit scout;
        private Combatant actor;
        private UnitCommand command;
        private Encounter encounter;
        private RtsInputController input;

        [UnitySetUp]
        public IEnumerator Deploy()
        {
            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            GameObject.Find("Team Name").GetComponent<InputField>().text = "Recon test";
            Press("Add Scout (4 max)");
            Press("Leader 1");
            Press("Start combat");
            yield return null;
            command = Object.FindFirstObjectByType<UnitCommand>();
            encounter = command.ActiveEncounter;
            input = Object.FindFirstObjectByType<RtsInputController>();
            var selection = Object.FindFirstObjectByType<UnitSelection>();
            scout = selection.Units[0];
            actor = scout.GetComponent<Combatant>();
            selection.SelectSingle(scout, false);
            Assert.That(scout.Navigation.Agent.Warp(RadarGround), Is.True);
            yield return new WaitForSeconds(.15f);
        }

        [UnityTest]
        public IEnumerator StealthPausesRevealsOnARealShotAndSharesLiveEnemyDetection()
        {
            Press("Toggle Skills");
            Press("Skill W");
            Assert.That(scout.SkillOrders.Result, Is.EqualTo(SkillResult.Locked));
            Train(GrowthSkill.Training, 2);
            Press("Skill W");
            double now = Time.timeAsDouble;
            Assert.That(actor.IsConcealed(now), Is.True);

            float originalRadius = encounter.Config.infected.stealthDetectionRadius;
            Combatant detector;
            try
            {
                encounter.Config.infected.stealthDetectionRadius = 200;
                detector = encounter.SpawnResolved(RadarGround + Vector3.left * 199, 10000);
            }
            finally { encounter.Config.infected.stealthDetectionRadius = originalRadius; }
            detector.SetOrder(Order.Stop);
            var hunter = encounter.SpawnResolved(RadarGround + Vector3.back * 10, 10000);
            Assert.That(encounter.CanEnemyTarget(actor, now), Is.True);
            yield return null;
            Assert.That(hunter.Target, Is.SameAs(actor));

            var detectorAgent = detector.GetComponent<NavMeshAgent>();
            Assert.That(detectorAgent.Warp(RadarGround + Vector3.left * 201), Is.True);
            Assert.That(encounter.CanEnemyTarget(actor, Time.timeAsDouble), Is.False);
            yield return null;
            Assert.That(hunter.Target, Is.Null);
            Assert.That(detectorAgent.Warp(RadarGround + Vector3.left * 199), Is.True);
            detector.ReceiveFixedAreaDamage(20000);
            Assert.That(encounter.CanEnemyTarget(actor, Time.timeAsDouble), Is.False);

            hunter.SetOrder(Order.Stop);
            double shotTime = Time.timeAsDouble;
            actor.Strike(hunter, 1, 0, 1, 1, 1);
            Assert.That(actor.IsConcealed(shotTime + .99), Is.False);
            Assert.That(actor.IsConcealed(shotTime + 1), Is.True);
            double mp = actor.Energy;
            float scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(actor.Energy, Is.EqualTo(mp));
                Assert.That(actor.IsConcealed(Time.timeAsDouble), Is.False);
            }
            finally { Time.timeScale = scale; }

            Press("Skill W");
            Assert.That(actor.IsConcealed(shotTime + 1), Is.False);
            Train(GrowthSkill.E, 1);
            Press("Toggle Skills");
            Press("Skill E");
            Assert.That(actor.ItemRadarActive, Is.True);
            Assert.That(actor.DetectsItem(RadarGround + Vector3.forward * 250), Is.True);

            Press("Toggle Skills");
            Press("Skill W");
            Assert.That(actor.StealthEnabled, Is.True);
            double beforeDrain = actor.Energy;
            actor.AdvanceClassSkills(Time.timeAsDouble, 2);
            Assert.That(actor.Energy, Is.EqualTo(beforeDrain - 4).Within(.001));
            actor.AdvanceClassSkills(Time.timeAsDouble, 1000);
            Assert.That(actor.StealthEnabled, Is.False);
            Assert.That(actor.ItemRadarActive, Is.False);
            actor.Recover(4);
            Assert.That(actor.StealthEnabled, Is.False, "Recovery alone must not reactivate stealth.");
            Press("Skill W");
            Assert.That(actor.StealthEnabled, Is.True);
            Assert.That(actor.IsConcealed(shotTime + 1), Is.True);
            scout.HasExtracted = true;
            Assert.That(actor.StealthEnabled, Is.False);
            actor.AdvanceClassSkills(Time.timeAsDouble, 0);
            scout.HasExtracted = false;
            Assert.That(actor.StealthEnabled, Is.False);
            Press("Skill W");
            Assert.That(actor.StealthEnabled, Is.True);
            actor.ReceiveFixedAreaDamage(20000);
            Assert.That(actor.StealthEnabled, Is.False);
        }

        [Test]
        public void RadarIsTargetedHasTwoIndependentSlotsAndReleasesReservedGround()
        {
            Train(GrowthSkill.W, 1);
            Assert.That(scout.Navigation.Agent.Warp(RadarGround + Vector3.right * 1.05f), Is.True);
            double energy = actor.Energy;
            Press("Skill W");
            Assert.That(input.AimingSkill, Is.True);
            Assert.That(input.HandleEscape(), Is.True);
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Press("Skill W");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(RadarGround)), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(energy));
            Assert.That(encounter.ReconRadar.Areas, Is.Empty);

            Assert.That(scout.Navigation.Agent.Warp(RadarGround + Vector3.right * .8f), Is.True);
            Press("Skill W");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(RadarGround)), Is.EqualTo(SkillResult.Applied));
            double now = Time.timeAsDouble;
            var first = encounter.Installations[0];
            Assert.That(first.Health, Is.EqualTo(150));
            Assert.That(actor.Energy, Is.EqualTo(energy - 30));
            Assert.That(scout.SkillOrders.Read(ClassSkills.ReconRadar, now).Seconds, Is.EqualTo(60).Within(.01));
            Assert.That(encounter.ReconRadar.Covers(RadarGround + Vector3.right * 300, now), Is.True);
            Assert.That(encounter.ReconRadar.Covers(RadarGround + Vector3.right * 301, now), Is.False);
            var weather = encounter.Weather.Snapshot;
            weather.hasPlans = false;
            weather.options.fixedKind = WeatherKind.Fog;
            Assert.That(encounter.RestoreWeather(weather), Is.True);
            var point = RadarGround + Vector3.right * 250;
            var target = encounter.SpawnResolved(point, 10000);
            target.SetOrder(Order.Stop);
            Assert.That(encounter.CanSquadSee(point), Is.False);
            Assert.That(encounter.IsSpotted(target), Is.True);

            Assert.That(ClassSkills.ReconRadar.TryGetRank(2, out var rank), Is.True);
            Assert.That(encounter.PlaceReconRadar(actor, RadarGround, 0, rank), Is.False);
            var secondPoint = RadarGround + Vector3.forward * 3;
            Assert.That(scout.Navigation.Agent.Warp(secondPoint + Vector3.right * .8f), Is.True);
            Assert.That(encounter.PlaceReconRadar(actor, secondPoint, 0, rank), Is.True);
            var second = encounter.Installations[1];
            var thirdPoint = RadarGround + Vector3.back * 3;
            Assert.That(scout.Navigation.Agent.Warp(thirdPoint + Vector3.right * .8f), Is.True);
            Assert.That(encounter.PlaceReconRadar(actor, thirdPoint, 0, rank), Is.False);
            encounter.AdvanceInstallations(now + 120.01, .01f);
            Assert.That(first.Active, Is.False);
            Assert.That(second.Active, Is.True);
            Assert.That(encounter.ReconRadar.Areas.Count, Is.EqualTo(1));
            Assert.That(encounter.PlaceReconRadar(actor, thirdPoint, 0, rank), Is.True);
            second.Damage(150);
            Assert.That(second.Active, Is.False);
            Assert.That(encounter.ReconRadar.Areas.Count, Is.EqualTo(1));
            Assert.That(encounter.PlacementFloors.CheckPlacement(secondPoint, now), Is.EqualTo(MapPlacementResult.Placed));
        }

        [UnityTest]
        public IEnumerator LeapHonorsFloorAndDistanceAndDoesNotSpendOnCancellation()
        {
            Train(GrowthSkill.R, 1);
            double mp = actor.Energy;
            var start = scout.transform.position;
            var landing = Anchor + Vector3.up * 5;
            Press("Skill R");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(start + Vector3.left * 51)), Is.EqualTo(SkillResult.NoBenefit));
            Press("Skill R");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(RadarGround + Vector3.up * 18)), Is.EqualTo(SkillResult.InvalidTarget));
            Assert.That(actor.Energy, Is.EqualTo(mp));
            Assert.That(scout.transform.position, Is.EqualTo(start));

            Assert.That(actor.TrySpendEnergy((int)mp - 39), Is.True);
            Press("Skill R");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(landing)), Is.EqualTo(SkillResult.Energy));
            Assert.That(actor.Energy, Is.EqualTo(39));
            actor.Recover(1000);

            command.QueueSelectedMove(RadarGround + Vector3.left * 40);
            Assert.That(command.UseSkill(scout, ClassSkills.ReconLeap, new SkillTarget(landing), true), Is.EqualTo(SkillResult.Moving));
            Assert.That(command.CancelSelectedSkills(), Is.True);
            Assert.That(actor.Energy, Is.EqualTo(mp));

            Press("Skill R");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(landing)), Is.EqualTo(SkillResult.Applied));
            Assert.That(Vector3.Distance(scout.transform.position, landing), Is.LessThan(.2));
            Assert.That(actor.Energy, Is.EqualTo(mp - 40));
            double now = Time.timeAsDouble;
            Assert.That(scout.SkillOrders.Read(ClassSkills.ReconLeap, now).Seconds, Is.EqualTo(45).Within(.01));
            Assert.That(command.FloorRules.FloorAt(scout.transform.position), Is.EqualTo(2));
            scout.SkillOrders.AdvanceCooldowns(now + 45.01);
            Press("Skill R");
            Assert.That(input.SubmitAimedSkill(new SkillTarget(start)), Is.EqualTo(SkillResult.Applied));
            Assert.That(command.FloorRules.FloorAt(scout.transform.position), Is.EqualTo(1));
            Assert.That(actor.Energy, Is.EqualTo(mp - 80));
            yield return null;
        }

        private void Train(GrowthSkill skill, int ranks)
        {
            scout.Progression.AwardExperience(100000);
            for (int i = 0; i < ranks; i++)
                Assert.That(scout.Progression.InvestSkill(skill, i), Is.EqualTo(InvestmentResult.Applied));
        }

        private static void Press(string name) => GameObject.Find(name).GetComponent<Button>().onClick.Invoke();
    }
}
