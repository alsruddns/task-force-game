using NUnit.Framework;
using TaskForce.Rts;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Tests.EditMode
{
    public sealed class ExtractionProgressTests
    {
        [TestCase(3, 2, 0, false)]
        [TestCase(3, 3, 0, true)]
        [TestCase(3, 1, 1, true)]
        [TestCase(1, 1, 2, false)]
        [TestCase(0, 0, 0, false)]
        public void BoardingUsesConfiguredLivingSquadRequirement(int living, int boarded, int required, bool clear)
        {
            var settings = new SurvivalSettings { requiredBoarders = required };
            Assert.That(new ExtractionProgress(living, boarded, settings).Complete, Is.EqualTo(clear));
        }

        [Test]
        public void TrainingSettingsKeepTheProductionDeadlineSeparateAndIncludeZoneBoundary()
        {
            var config = AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>("Assets/TaskForce/Data/Phase1Settings.asset");
            Assert.That(config.survival.finalAfterSeconds, Is.EqualTo(50 * 60));
            Assert.That(config.survival.demoFinalAfterSeconds, Is.LessThan(config.survival.finalAfterSeconds));
            Assert.That(ExtractionProgress.IsInside(Vector3.right * 4, Vector3.zero, 4), Is.True);
            Assert.That(ExtractionProgress.IsInside(Vector3.right * 4.01f, Vector3.zero, 4), Is.False);
        }
    }
}
