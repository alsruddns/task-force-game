using System.Linq;
using Guid = System.Guid;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class MatchStatisticsTests
    {
        [Test]
        public void DamageReadoutsGroupActualHpLossByActingMemberAndActivation()
        {
            var readouts = new DamageReadouts();
            var activation = Guid.NewGuid();
            var skill = new GameDamageClassification(GameDamageType.Energy, GameDamageSource.Skill,
                GameDamageApplication.Instant, GameDamageShape.Area);
            var first = new HealthEffectResult(Guid.NewGuid(), null, "member", "creature-a", "skill", skill,
                -40.5, false, activation);
            readouts.Record(first, 0);
            readouts.Record(first, 0);
            readouts.Record(new HealthEffectResult(Guid.NewGuid(), null, "member", "creature-b", "skill", skill,
                -12, false, activation), 0);
            readouts.Record(new HealthEffectResult(Guid.NewGuid(), null, "member", "creature-c", "skill", skill,
                -500, false, activation, periodic: true), 0);
            readouts.Record(new HealthEffectResult(Guid.NewGuid(), null, "member", "creature-d", "skill", skill,
                0, true, activation), 0);
            readouts.Record(new HealthEffectResult(Guid.NewGuid(), null, "other-member", "creature-b", null,
                GameDamageClassification.BasicPhysical, -7, false), 0);

            var area = readouts.Visible(0).Single();
            Assert.That(area.Amount, Is.EqualTo(52.5));
            Assert.That(area.Source, Is.EqualTo("member"));

            var critical = new HealthEffectResult(Guid.NewGuid(), null, "other-member", "creature-b", null,
                GameDamageClassification.BasicPhysical, -7, false, critical: true);
            readouts.Record(critical, .5);
            var other = readouts.Visible(.5).Single(entry => entry.Critical);
            Assert.That(other.Amount, Is.EqualTo(7));
            Assert.That(other.Source, Is.EqualTo("other-member"));
            readouts.Record(new HealthEffectResult(Guid.NewGuid(), null, "member", "creature-b", "skill", skill,
                -3, false, Guid.NewGuid()), .5);
            Assert.That(readouts.Visible(.5).Count, Is.EqualTo(3));
            Assert.That(readouts.Visible(2), Is.Empty);
            readouts.Record(first, 2);
            Assert.That(readouts.Visible(2), Is.Empty);
        }

        [Test]
        public void DamageReadoutPresentationDistinguishesRedValuesAndAccessibleCues()
        {
            var readouts = new DamageReadouts();
            var mixed = Guid.NewGuid();
            Record("ordinary", GameDamageType.Energy);
            Record("critical", GameDamageType.Physical, critical: true);
            Record("explosive", GameDamageType.Explosive);
            Record("mixed", GameDamageType.Energy, activation: mixed);
            Record("mixed", GameDamageType.Explosive, activation: mixed, periodic: true);
            Assert.That(Read("mixed").Presentation(ColorVisionMode.Off, .4f).Text, Is.EqualTo("7"));
            Record("mixed", GameDamageType.Explosive, critical: true, activation: mixed);

            Color white = new(1, 1, 1, .4f), red = new(1, .25f, .25f, .4f);
            Assert.That(Read("ordinary").Presentation(ColorVisionMode.Off, .4f), Is.EqualTo(("7", white)));
            Assert.That(Read("critical").Presentation(ColorVisionMode.Off, .4f), Is.EqualTo(("! 7", red)));
            Assert.That(Read("explosive").Presentation(ColorVisionMode.Off, .4f), Is.EqualTo(("[X] 7", red)));
            Assert.That(Read("mixed").Presentation(ColorVisionMode.Off, .4f), Is.EqualTo(("! [X] 14", red)));

            foreach (var mode in new[] { ColorVisionMode.Protan, ColorVisionMode.Deutan, ColorVisionMode.Tritan })
            {
                var tint = ColorVisionPalette.For(mode).Effect;
                tint.a = .4f;
                Assert.That(Read("ordinary").Presentation(mode, .4f), Is.EqualTo(("7", white)));
                Assert.That(Read("critical").Presentation(mode, .4f), Is.EqualTo(("! 7", tint)));
                Assert.That(Read("explosive").Presentation(mode, .4f), Is.EqualTo(("[X] 7", tint)));
                Assert.That(Read("mixed").Presentation(mode, .4f), Is.EqualTo(("! [X] 14", tint)));
            }

            DamageReadouts.Entry Read(string source) => readouts.Visible(0).Single(entry => entry.Source == source);

            void Record(string source, GameDamageType type, bool critical = false, Guid? activation = null, bool periodic = false)
            {
                var classification = new GameDamageClassification(type, GameDamageSource.Skill);
                readouts.Record(new HealthEffectResult(Guid.NewGuid(), null, source, "fixture", null,
                    classification, -7, false, activation, periodic: periodic, critical: critical), 0);
            }
        }

        [Test]
        public void ClassifiedEnvironmentAndStatusHealthLossRoundTripWithoutChangingTotals()
        {
            var host = new GameObject("Health record fixture");
            try
            {
                var unit = host.AddComponent<SquadUnit>();
                unit.Progression = MatchCoreRules.NewProgression();
                var run = new MatchStatistics(new[] { unit });
                var snow = WeatherCycle.DamageClassification(WeatherKind.Snow);
                var injuries = new InjuryState();
                injuries.Apply(Injury.Infection, 0);
                var infection = injuries.Advance(1);
                injuries.Apply(Injury.Bleeding, 1);
                var mixed = injuries.Advance(2);
                Assert.That(mixed.Damage, Is.EqualTo(2));
                Assert.That(mixed.Classification.Type, Is.Null);

                run.Damage(null, unit, false, 0, MatchDamageOrigin.Environment, 5, 0, false, 1, snow);
                run.Damage(null, unit, false, 0, MatchDamageOrigin.Status, infection.Damage, 0, false, 1, infection.Classification);
                run.Damage(null, unit, false, 0, MatchDamageOrigin.Status, mixed.Damage, 0, false, 2, mixed.Classification);
                run.Damage(null, unit, false, 0, MatchDamageOrigin.Environment, 0, 2, false, 2, snow);
                run.Support(unit, unit, hp: 4);
                var snapshot = MatchStatistics.Read(run.Capture(2));
                var resumed = new MatchStatistics(new[] { unit });
                var active = new RestoredSquadMember(new SquadMemberCheckpoint { life = SquadLife.Active },
                    null, null, null, default, null, default, null);
                resumed.Restore(snapshot, new[] { active }, 2);
                snapshot = MatchStatistics.Read(resumed.Capture(2));
                Assert.That(snapshot.team.received.hp, Is.EqualTo(8));
                Assert.That(snapshot.team.statusTaken.hp, Is.EqualTo(3));
                Assert.That(snapshot.team.selfHp, Is.EqualTo(4));
                Assert.That(snapshot.team.classifiedHealthLoss.Count, Is.EqualTo(2));
                AssertRow(snapshot.team.classifiedHealthLoss[0], GameDamageType.Environmental, GameDamageSource.Environment, 5);
                AssertRow(snapshot.members[0].classifiedHealthLoss[1], GameDamageType.Infection, GameDamageSource.Status, 1);
                var legacy = MatchStatistics.Read(run.Capture(2).Replace("\"classifiedHealthLoss\"", "\"oldField\""));
                Assert.That(legacy.team.received.hp, Is.EqualTo(8));
                Assert.That(legacy.team.classifiedHealthLoss, Is.Null.Or.Empty);

                var settings = new FormationSettings
                {
                    maxSquadSize = 8, maxNameLength = 24,
                    roles = new[] { new FormationSettings.Role { id = "rifleman", label = "Rifleman", limit = 1 } }
                };
                var roster = new DevelopmentRoster(settings, 100);
                Assert.That(roster.Add("pyro-specialist"), Is.EqualTo(FormationIssue.None));
                var trainee = roster.Selected;
                trainee.ApplyWeatherExposure(5, 0);
                Assert.That(trainee.TryApplyDevelopmentInjury(Injury.Bleeding), Is.True);
                trainee.Advance(1);
                Assert.That(trainee.HealthLossByType.Count, Is.EqualTo(2));
                host.SetActive(false);
                var nav = host.AddComponent<UnitNavigation>();
                var row = trainee.CaptureMember(nav);
                var bytes = DevelopmentTrainingStore.Encode(new DevelopmentTrainingCheckpoint { Members = new[] { row } });
                Assert.That(bytes, Is.Not.Null);
                var decoded = DevelopmentTrainingStore.Decode(bytes).Members[0];
                var restored = Restore(decoded);
                Assert.That(restored.Health, Is.EqualTo(trainee.Health));
                AssertRow(restored.HealthLossByType[0], GameDamageType.Environmental, GameDamageSource.Environment, 5);
                AssertRow(restored.HealthLossByType[1], GameDamageType.Bleeding, GameDamageSource.Status, 1);
                decoded.HealthLossByType = null;
                Assert.That(Restore(decoded).HealthLossByType, Is.Null);

                DevelopmentRosterMember Restore(DevelopmentMemberSnapshot saved) =>
                    DevelopmentRosterMember.RestoreMember(saved, trainee.Member, trainee.Design, 100,
                        InventoryCatalog.FindPickup, new System.Collections.Generic.HashSet<System.Guid>(), _ => true, 1);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }

            static void AssertRow(ClassifiedHealthLoss row, GameDamageType type, GameDamageSource source, double hp)
            {
                Assert.That(row.type, Is.EqualTo(type));
                Assert.That(row.source, Is.EqualTo(source));
                Assert.That(row.hp, Is.EqualTo(hp).Within(.001));
            }
        }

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
