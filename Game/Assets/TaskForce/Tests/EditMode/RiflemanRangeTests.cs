using NUnit.Framework;
using TaskForce.Rts;
using UnityEditor;

namespace TaskForce.Tests.EditMode
{
    public sealed class RiflemanRangeTests
    {
        [Test]
        public void TrainingMapUsesConfiguredSingleShotRangeAndBonusOnlyForRiflemen()
        {
            var settings = AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>(
                "Assets/TaskForce/Data/Phase1Settings.asset");
            var range = settings.combat.riflemanRange;
            bool rifleman = range.AppliesTo("rifleman");
            bool medic = range.AppliesTo("medic");
            float existingRange = settings.combat.soldier.range;

            Assert.That(range.Resolve(rifleman, false, existingRange), Is.EqualTo(25));
            Assert.That(range.Resolve(rifleman, true, existingRange), Is.EqualTo(30));
            Assert.That(range.Resolve(rifleman, false, existingRange), Is.EqualTo(25));
            Assert.That(range.Resolve(medic, false, existingRange), Is.EqualTo(existingRange));
            Assert.That(range.Resolve(medic, true, existingRange), Is.EqualTo(existingRange));
            Assert.That(range.AppliesTo(null), Is.True);
            Assert.That(range.Resolve(false, true, settings.combat.infected.range),
                Is.EqualTo(settings.combat.infected.range));
        }

        [Test]
        public void ResolvesModifiedDataAndRejectsNegativeBonus()
        {
            var profile = new CombatSettings.RiflemanRange { singleShot = 20, proneBonus = 3 };
            profile.Validate();
            Assert.That(profile.Resolve(true, true, 7), Is.EqualTo(23));
            profile.proneBonus = -1;
            Assert.Throws<System.InvalidOperationException>(profile.Validate);
        }
    }
}
