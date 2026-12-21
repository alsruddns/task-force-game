using System.Collections.Generic;
using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;

namespace TaskForce.Tests.EditMode
{
    public sealed class RtsGeometryTests
    {
        [Test]
        public void CombatConfigRejectsInvalidCooldownAndPoolLayout()
        {
            var config = new CombatSettings();
            config.Validate();
            config.infected.interval = 0;
            Assert.Throws<System.InvalidOperationException>(config.Validate);
            config.infected.interval = 1;
            config.columns = 0;
            Assert.Throws<System.InvalidOperationException>(config.Validate);
        }

        [Test]
        public void DragThresholdAndReverseRectangleIncludeEdges()
        {
            Vector2 start = new(60f, 80f);
            Vector2 end = new(10f, 20f);
            Assert.That(SelectionGeometry.IsDrag(start, start + Vector2.one, 8f), Is.False);
            Assert.That(SelectionGeometry.IsDrag(start, end, 8f), Is.True);
            Rect rectangle = SelectionGeometry.ScreenRect(start, end);
            Assert.That(SelectionGeometry.Contains(rectangle, start), Is.True);
            Assert.That(SelectionGeometry.Contains(rectangle, end), Is.True);
            Assert.That(SelectionGeometry.Contains(rectangle, Vector2.zero), Is.False);
        }

        [Test]
        public void FourUnitFormationHasSeparatedCenteredSlotsAndAlternatives()
        {
            List<Vector3> slots = new();
            Vector3 center = new(11f, 0f, 7f);
            FormationLayout.FillCandidates(center, 4, 1.8f, 3, slots);
            Assert.That(slots.Count, Is.GreaterThan(4));
            Vector3 average = Vector3.zero;
            for (int i = 0; i < 4; i++)
            {
                average += slots[i];
                for (int j = 0; j < i; j++)
                    Assert.That(Vector3.Distance(slots[i], slots[j]), Is.GreaterThanOrEqualTo(1.79f));
            }
            Assert.That(Vector3.Distance(average / 4f, center), Is.LessThan(0.001f));
            Assert.That(FormationLayout.IsSeparated(slots[0] + Vector3.right * 0.1f,
                new[] { slots[0] }, 1.3f), Is.False);
            Assert.That(FormationLayout.IsSeparated(slots[1], new[] { slots[0] }, 1.3f), Is.True);
        }
    }
}
