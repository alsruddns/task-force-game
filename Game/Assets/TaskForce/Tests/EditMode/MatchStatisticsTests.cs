using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class MatchStatisticsTests
    {
        [Test]
        public void SnapshotSeparatesGradesDamageSourcesRecoveryAndLifeIntervals()
        {
            var first = new GameObject("First");
            var second = new GameObject("Second");
            try
            {
                var a = first.AddComponent<SquadUnit>();
                var b = second.AddComponent<SquadUnit>();
                a.Progression = MatchCoreRules.NewProgression();
                b.Progression = MatchCoreRules.NewProgression();
                a.Progression.AwardExperience(24.5m);
                var run = new MatchStatistics(new[] { a, b });
                run.Damage(a, null, true, 3, MatchDamageOrigin.Actor, 125, 20, false, 1);
                run.Damage(b, null, true, 3, MatchDamageOrigin.Actor, 15, 0, true, 2);
                run.Damage(a, null, true, 4, MatchDamageOrigin.Installation, 40, 9, true, 3);
                run.Damage(null, null, true, 4, MatchDamageOrigin.Environment, 12, 1, true, 4);
                run.Damage(a, b, false, 0, MatchDamageOrigin.Actor, 2, 1, false, 4);
                run.Damage(null, b, false, 0, MatchDamageOrigin.Environment, 100, 0, true, 5);
                run.Revive(a, b, 10);
                run.Support(a, b, hp: 3, mp: 4, conditions: 2);
                run.Support(a, a, hp: 1);
                run.Support(a, b, mp: 7, installation: true);
                run.NaturalRecovery(b, 2.5, 1.5);
                run.InstallationWork(b, placed: true);
                run.InstallationWork(a, placed: false, repaired: 3.5);
                run.CountUse(a, "medic-revive", skill: true);
                run.CountUse(b, "use.verified", skill: false);
                run.EndLife(a, 12);
                string payload = run.Freeze(15);
                run.Damage(b, null, true, 4, MatchDamageOrigin.Actor, 50, 10, true, 16);
                Assert.That(run.Freeze(16), Is.EqualTo(payload));
                var snapshot = MatchStatistics.Read(payload);
                Assert.That(snapshot.team.direct[3].hp, Is.EqualTo(140));
                Assert.That(snapshot.team.direct[3].shield, Is.EqualTo(20));
                Assert.That(snapshot.members[0].direct[3].kills, Is.Zero);
                Assert.That(snapshot.members[1].direct[3].kills, Is.EqualTo(1));
                Assert.That(snapshot.team.direct[4].hp, Is.Zero);
                Assert.That(snapshot.team.installation[4].kills, Is.EqualTo(1));
                Assert.That(snapshot.team.installation[4].shield, Is.EqualTo(9));
                Assert.That(snapshot.environmentMonsters[4].kills, Is.EqualTo(1));
                Assert.That(snapshot.team.friendlyDealt.hp, Is.EqualTo(2));
                Assert.That(snapshot.members[1].environmentTaken.hp, Is.EqualTo(100));
                Assert.That(snapshot.members[1].deaths, Is.EqualTo(1));
                Assert.That(snapshot.members[0].revivedOthers, Is.EqualTo(1));
                Assert.That(snapshot.members[0].aliveSeconds, Is.EqualTo(12));
                Assert.That(snapshot.members[1].aliveSeconds, Is.EqualTo(10));
                Assert.That(snapshot.team.allyConditions, Is.EqualTo(2));
                Assert.That(snapshot.team.allyHp, Is.EqualTo(3));
                Assert.That(snapshot.team.selfHp, Is.EqualTo(1));
                Assert.That(snapshot.team.allyMp, Is.EqualTo(4));
                Assert.That(snapshot.team.installationMp, Is.EqualTo(7));
                Assert.That(snapshot.members[1].receivedMp, Is.EqualTo(11));
                Assert.That(snapshot.team.naturalHp, Is.EqualTo(2.5));
                Assert.That(snapshot.team.naturalMp, Is.EqualTo(1.5));
                Assert.That(snapshot.team.installationsPlaced, Is.EqualTo(1));
                Assert.That(snapshot.members[0].installationRepair, Is.EqualTo(3.5));
                Assert.That(snapshot.members[0].earnedXp, Is.EqualTo("24.5"));
                Assert.That(snapshot.team.skills[0].id, Is.EqualTo("medic-revive"));
                Assert.That(snapshot.team.items[0].count, Is.EqualTo(1));
                snapshot.team.direct[3].hp = 0;
                Assert.That(MatchStatistics.Read(payload).team.direct[3].hp, Is.EqualTo(140));
                Assert.That(MatchStatistics.Read(null), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
            }
        }
    }
}
