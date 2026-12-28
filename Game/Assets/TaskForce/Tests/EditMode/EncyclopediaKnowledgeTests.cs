using System;
using NUnit.Framework;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class EncyclopediaKnowledgeTests
    {
        [Test]
        public void DiscoveriesRoundTripSeparatelyFromLegacyProfileAndDoNotPayXp()
        {
            const string original = "{\"version\":1,\"experience\":25,\"unlocked\":[\"escape\"]}";
            string key = "taskforce-guide-qa-" + Guid.NewGuid().ToString("N");
            string guide = key + ".encyclopedia";
            try
            {
                PlayerPrefs.SetString(key, original);
                var profile = TraitProfile.Load(key);
                Assert.That(profile.Encyclopedia.KnowsItem("aid"), Is.False);
                profile.Encyclopedia.DiscoverItem("aid");
                profile.Encyclopedia.DiscoverItem("aid");
                profile.Encyclopedia.DiscoverMonster("infected-boar");
                profile.Encyclopedia.DiscoverMonster("missing-fixture");
                profile.Encyclopedia.Flush();
                string written = PlayerPrefs.GetString(guide);
                profile.Encyclopedia.DiscoverItem("aid");
                profile.Encyclopedia.Flush();
                Assert.That(PlayerPrefs.GetString(guide), Is.EqualTo(written));
                Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(original));
                var restored = TraitProfile.Load(key);
                Assert.That(restored.Encyclopedia.KnowsItem("aid"), Is.True);
                Assert.That(restored.Encyclopedia.KnowsMonster("infected-boar"), Is.True);
                Assert.That(restored.Encyclopedia.KnowsMonster("missing-fixture"), Is.False);
                Assert.That(restored.IsUnlocked(CommonTrait.Escape), Is.True);
                Assert.That(restored.Experience, Is.EqualTo(25));
            }
            finally
            {
                PlayerPrefs.DeleteKey(guide);
                PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }

        [Test]
        public void NewerGuideIsNeverOverwrittenAndLocalizationKeepsDiscoveryRulesDistinct()
        {
            string key = "taskforce-guide-qa-" + Guid.NewGuid().ToString("N");
            const string future = "{\"version\":9}";
            try
            {
                PlayerPrefs.SetString(key, future);
                var guide = EncyclopediaKnowledge.Open(key);
                guide.DiscoverItem("aid");
                guide.Flush();
                Assert.That(PlayerPrefs.GetString(key), Is.EqualTo(future));
                Assert.That(UiText.Format("EncyclopediaTitle", false), Is.EqualTo("Field guide"));
                Assert.That(UiText.Format("EncyclopediaTitle", true), Is.EqualTo("도감"));
                Assert.That(UiText.Format("EncyclopediaDiscoverItem", true), Does.Contain("획득"));
                Assert.That(UiText.Format("EncyclopediaDiscoverMonster", true), Does.Contain("공유 시야"));
            }
            finally { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
        }
    }
}
