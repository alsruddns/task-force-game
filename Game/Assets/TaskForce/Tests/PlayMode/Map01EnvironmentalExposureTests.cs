using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EnvironmentalExposureTests
    {
        [UnityTest]
        public IEnumerator AuthoredTerrainAndAnnexControlWyvernEnvironmentalHealth()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            Assert.That(Map01Probe.DeployRosterForProbe(command, new TraitProfile(), 1), Is.True);
            var encounter = command.ActiveEncounter;
            var unit = command.SquadMembers[0];
            var actor = unit.GetComponent<Combatant>();
            var position = unit.transform.position;
            Assert.That(encounter.ReadMapExposure(position), Is.EqualTo(MapExposure.Outdoor));
            var area = new WyvernStormArea(Guid.NewGuid(), position + Vector3.up * 15);
            double before = Pool(actor);
            var outdoor = encounter.ApplyWyvernEnvironment(actor, new[] { area }, false, 1);
            Assert.That(outdoor.State, Is.EqualTo(WyvernExposureState.Active));
            Assert.That(Pool(actor), Is.EqualTo(before - 30).Within(.001));

            yield return SceneManager.LoadSceneAsync("Map01Floors");
            yield return null;
            command = UnityEngine.Object.FindFirstObjectByType<UnitCommand>();
            var authored = new MapEnvironmentExposure(command.MinimapLayout, command.gameObject.scene);
            var deck = GameObject.Find("F2 Deck").GetComponent<Collider>().bounds;
            var roof = GameObject.Find("Display roof").GetComponent<Collider>().bounds;
            var inside = new Vector3(deck.center.x, deck.max.y, deck.center.z);
            var rooftop = new Vector3(roof.center.x, roof.max.y, roof.center.z);
            var indoor = authored.Read(inside);
            Assert.That(indoor, Is.EqualTo(MapExposure.Indoor));
            Assert.That(authored.Read(rooftop), Is.EqualTo(MapExposure.Rooftop));
            var unclassified = rooftop + Vector3.up * 8;
            var unknown = authored.Read(unclassified);
            Assert.That(unknown, Is.EqualTo(MapExposure.Unknown));

            area = new WyvernStormArea(Guid.NewGuid(), rooftop);
            var sheltered = WyvernExposure.Read(new[] { area }, inside, true,
                MapEnvironmentExposure.IsIndoor(indoor), false);
            Assert.That(sheltered.State, Is.EqualTo(WyvernExposureState.None));
            sheltered.Advance(1, _ => Assert.Fail("An authored indoor position must be protected."));
            var pending = WyvernExposure.Read(new[] { area }, unclassified, true,
                MapEnvironmentExposure.IsIndoor(unknown), false);
            Assert.That(pending.State, Is.EqualTo(WyvernExposureState.IndoorStatePending));
            pending.Advance(1, _ => Assert.Fail("An unclassified position must stay pending."));
        }

        private static double Pool(Combatant actor) => actor.CurrentHealth + actor.Shield + actor.TemporaryShield;
    }
}
