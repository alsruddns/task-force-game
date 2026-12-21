using NUnit.Framework;
using TaskForce.Rts;
using UnityEditor;

namespace TaskForce.Tests.EditMode
{
    public sealed class InfectionStateTests
    {
        [Test]
        public void ChanceBoundaryTicksAndExpiryDoNotRefreshOnRepeat()
        {
            var config = AssetDatabase.LoadAssetAtPath<RtsPrototypeSettings>("Assets/TaskForce/Data/Phase1Settings.asset").infection;
            Assert.That(config.hitChance, Is.EqualTo(.2f));
            Assert.That(config.durationSeconds, Is.EqualTo(120));
            var infection = new InfectionState();
            Assert.That(infection.TryApply(config, 0, config.hitChance), Is.False);
            Assert.That(infection.TryApply(config, 0, .1), Is.True);
            Assert.That(infection.TryApply(config, 119, .1), Is.False);
            Assert.That(infection.Tick(4.99), Is.Zero);
            Assert.That(infection.Tick(5), Is.EqualTo(1));
            Assert.That(infection.Tick(5), Is.Zero);
            Assert.That(infection.ActiveAt(119.99), Is.True);
            Assert.That(infection.Tick(120), Is.Zero);
            Assert.That(infection.ActiveAt(120), Is.False);
            Assert.That(infection.TryApply(config, 120, .1), Is.True);
            infection.Clear();
            Assert.That(infection.ActiveAt(121), Is.False);
        }
    }
}
