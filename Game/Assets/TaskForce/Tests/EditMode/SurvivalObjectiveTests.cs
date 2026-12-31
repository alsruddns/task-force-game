using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class SurvivalObjectiveTests
    {
        [Test]
        public void RescueMemberReservationIsScopedToTheRunAndRecreatedFromCompletedObjectives()
        {
            static SurvivalObjectives Objectives() => new(new[]
            {
                new SurvivalObjectives.Site(SurvivalObjectiveRules.Rescue, "forest-checkpoint", Vector3.zero, 1, 420)
            });

            string run = Guid.NewGuid().ToString("N");
            var original = Objectives();
            Assert.That(original.PendingRescueMemberId(run, false), Is.Null);
            Assert.That(original.Sites[0].Complete(420), Is.True);
            string member = original.PendingRescueMemberId(run, false);
            Assert.That(member, Is.Not.Null);
            Assert.That(original.PendingRescueMemberId(run, false), Is.EqualTo(member));
            Assert.That(original.PendingRescueMemberId(run, true), Is.Null);
            Assert.That(original.PendingRescueMemberId("invalid", false), Is.Null);

            var resumed = Objectives();
            Assert.That(resumed.TryRestore(original.Capture(), 420), Is.True);
            Assert.That(resumed.PendingRescueMemberId(run, false), Is.EqualTo(member));
            Assert.That(resumed.PendingRescueMemberId(Guid.NewGuid().ToString("N"), false), Is.Not.EqualTo(member));
            Assert.That(SurvivalObjectiveRules.ExperienceFor(resumed.Capture()), Is.EqualTo(30));
        }

        [Test]
        public void CannotCompleteBeforeAvailabilityOrRestoreUnknownAndDuplicateIds()
        {
            var site = new SurvivalObjectives.Site(SurvivalObjectiveRules.Rescue, "forest-checkpoint", Vector3.zero, 1, 420);
            var objectives = new SurvivalObjectives(new[] { site });
            Assert.That(objectives.TryRestore(new[] { site.Id, site.Id }, 420), Is.False);
            Assert.That(objectives.TryRestore(new[] { "unknown" }, 420), Is.False);
            Assert.That(objectives.TryRestore(new[] { site.Id }, 419), Is.False);
            Assert.That(site.Complete(419), Is.False);
            Assert.That(site.Complete(420), Is.True);
            Assert.That(site.Complete(421), Is.False);
            Assert.That(objectives.Capture(), Is.EqualTo(new[] { site.Id }));
        }

        [Test]
        public void FailedExtractionStillAwardsDifficultyScaledObjectivesOnceAndTracksCumulativeUnlock()
        {
            var profile = new TraitProfile();
            var rescue = Failed(WeatherDifficulty.Hard, SurvivalObjectiveRules.Rescue);
            var first = profile.Settle(rescue);
            Assert.That(SurvivalRewards.Experience(first.earned), Is.EqualTo(37.5m));
            Assert.That(first, Is.SameAs(profile.Settle(rescue)));
            var research = profile.Settle(Failed(WeatherDifficulty.Normal, SurvivalObjectiveRules.Research));
            Assert.That(research.newResearchAchievement, Is.True);
            Assert.That(profile.NextMapUnlocked, Is.False);
            Assert.That(profile.HasResearchAchievement, Is.True);
            profile = TraitProfile.Decode(profile.Encode());
            Assert.That(profile.ExactExperience, Is.EqualTo(77.5m));
            Assert.That(profile.HasResearchAchievement, Is.True);
            Assert.That(profile.Settle(Failed(WeatherDifficulty.Normal, SurvivalObjectiveRules.Facility)).nextMapUnlocked, Is.True);
            Assert.That(profile.NextMapUnlocked, Is.True);
        }

        [Test]
        public void OnlyAllThreeInOneRunAddCompletionBonus()
        {
            Assert.That(SurvivalObjectiveRules.ExperienceFor(new[] { SurvivalObjectiveRules.Rescue, SurvivalObjectiveRules.Research }), Is.EqualTo(70));
            Assert.That(SurvivalObjectiveRules.ExperienceFor(new[] { SurvivalObjectiveRules.Rescue, SurvivalObjectiveRules.Research,
                SurvivalObjectiveRules.Facility }), Is.EqualTo(150));
        }

        [Test]
        public void ResultDistinguishesAnEmptyMissionRecordFromLegacyMissingData()
        {
            var match = Failed(WeatherDifficulty.Normal, SurvivalObjectiveRules.Rescue);
            match.completedObjectives = Array.Empty<string>();
            var result = SurvivalSettlementText.Details(match, SurvivalRewards.Calculate(match, 0));
            string incomplete = UiText.Get("ObjectiveIncomplete");
            Assert.That(result, Does.Contain(UiText.Get("ObjectiveResultStatus", UiText.Get("ObjectiveAlphaRescue"), incomplete)));
            Assert.That(result, Does.Contain(UiText.Get("ObjectiveResultStatus", UiText.Get("ObjectiveResearch"), incomplete)));

            match.completedObjectives = null;
            string legacy = SurvivalSettlementText.Details(match, SurvivalRewards.Calculate(match, 0));
            Assert.That(legacy, Does.Not.Contain(UiText.Get("ObjectiveAlphaRescue")));
            Assert.That(legacy, Does.Not.Contain(UiText.Get("ObjectiveResearch")));
        }

        [Test]
        public void ResultHistoryDistinguishesUnregisteredObjectivesFromIncompleteOnes()
        {
            var research = new SurvivalObjectives.Site(SurvivalObjectiveRules.Research, "hospital", Vector3.zero, 1, 420);
            var match = Failed(WeatherDifficulty.Normal, SurvivalObjectiveRules.Research);
            match.RecordObjectives(new SurvivalObjectives(new[] { research }));

            var profile = new TraitProfile();
            var settlement = profile.Settle(match);
            Assert.That(settlement, Is.Not.Null);
            var entry = TraitProfile.Decode(profile.Encode()).MatchFromNewest(0);
            Assert.That(entry, Is.Not.Null);
            Assert.That(entry.match.registeredObjectives, Is.EqualTo(new[] { research.Id }));
            Assert.That(entry.match.completedObjectives, Is.Empty);
            string result = SurvivalSettlementText.Details(entry.match, entry);
            Assert.That(result, Does.Contain(Status("ObjectiveResearch", "ObjectiveIncomplete")));
            Assert.That(result, Does.Contain(Status("ObjectiveAlphaRescue", "ObjectiveNotRegistered")));
            Assert.That(result, Does.Contain(Status("ObjectiveFacility", "ObjectiveNotRegistered")));

            var legacy = Failed(WeatherDifficulty.Normal, SurvivalObjectiveRules.Research);
            Assert.That(SurvivalSettlementText.Details(legacy, null),
                Does.Contain(Status("ObjectiveAlphaRescue", "ObjectiveIncomplete")));
            match.completedObjectives = new[] { SurvivalObjectiveRules.Rescue };
            Assert.That(match.Valid, Is.False);

            static string Status(string objective, string state) =>
                UiText.Get("ObjectiveResultStatus", UiText.Get(objective), UiText.Get(state));
        }

        private static SurvivalMatchRecord Failed(WeatherDifficulty difficulty, string objective) => new()
        {
            runId = Guid.NewGuid().ToString("N"), difficulty = difficulty, endedUtcTicks = DateTime.UtcNow.Ticks,
            outcome = EvacuationOutcome.Failed, completedObjectives = new[] { objective },
            members = new[] { new MatchMemberRecord { id = 1, level = 1, role = "medic", state = EvacuationMemberState.Missing } }
        };
    }
}
