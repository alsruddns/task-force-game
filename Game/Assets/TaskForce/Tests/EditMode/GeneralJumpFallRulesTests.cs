using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class GeneralJumpFallRulesTests
    {
        [TestCase(3)]
        [TestCase(5)]
        public void AuthoredFloorTagsOverridePhysicalHeight(int spacing)
        {
            var objects = new[] { new GameObject("Floor 1"), new GameObject("Floor 2"), new GameObject("Floor 3") };
            try
            {
                var ground = Tag(objects[0], 1, 0);
                var second = Tag(objects[1], 2, spacing);
                var third = Tag(objects[2], 3, 2 * spacing);
                Assert.That(GeneralJumpFallRules.TryEvaluate(new(second.LogicalFloorTag, ground.LogicalFloorTag),
                    out var oneFloor), Is.True);
                Assert.That(oneFloor, Is.EqualTo((0L, 0)));
                Assert.That(GeneralJumpFallRules.TryEvaluate(new(third.LogicalFloorTag, ground.LogicalFloorTag),
                    out var twoFloors), Is.True);
                Assert.That(twoFloors, Is.EqualTo((100L, 40)));
            }
            finally
            {
                foreach (var fixture in objects) Object.DestroyImmediate(fixture);
            }
        }

        [TestCase(1, 1, 0, 0)]
        [TestCase(1, 3, 0, 0)]
        [TestCase(4, 1, 200, 60)]
        [TestCase(5, 1, 300, 80)]
        [TestCase(6, 1, 400, 100)]
        [TestCase(7, 1, 500, 100)]
        [TestCase(8, 3, 400, 100)]
        public void ComputesPenaltyFromDifference(int departure, int landing, int hp, int fracturePercent)
        {
            Assert.That(GeneralJumpFallRules.TryEvaluate(new(departure, landing), out var result), Is.True);
            Assert.That(result, Is.EqualTo(((long)hp, fracturePercent)));
        }

        [Test]
        public void RequiresExplicitConnectionAndTwoValidTags()
        {
            var isolated = new GameObject("Independent floor");
            var ramp = new GameObject("Transition");
            try
            {
                var unconnected = Tag(isolated, 3, 10);
                var transition = Tag(ramp, 2, 8, transition: true);
                Assert.That(unconnected.LogicalFloorTag, Is.EqualTo(3));
                Assert.That(transition.LogicalFloorTag, Is.Null);
                Assert.That(GeneralJumpFallRules.TryEvaluate(null, out _), Is.False);
                Assert.That(GeneralJumpFallRules.TryEvaluate(new(transition.LogicalFloorTag, 1), out _), Is.False);
                Assert.That(GeneralJumpFallRules.TryEvaluate(new(3, null), out _), Is.False);
                Assert.That(GeneralJumpFallRules.TryEvaluate(new(0, 1), out _), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(isolated);
                Object.DestroyImmediate(ramp);
            }
        }

        private static MapFloorSurface Tag(GameObject fixture, int floor, int height, bool transition = false)
        {
            fixture.transform.position = Vector3.up * height;
            var surface = fixture.AddComponent<MapFloorSurface>();
            var serialized = new SerializedObject(surface);
            serialized.FindProperty("floor").intValue = floor;
            serialized.FindProperty("transition").boolValue = transition;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return surface;
        }
    }
}