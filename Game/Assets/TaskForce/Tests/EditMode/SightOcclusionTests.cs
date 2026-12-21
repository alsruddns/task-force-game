using NUnit.Framework;
using TaskForce.Rts;
using UnityEngine;

namespace TaskForce.Tests.EditMode
{
    public sealed class SightOcclusionTests
    {
        [Test]
        public void OnlyEnabledExplicitOccludersBlockTheSightSegment()
        {
            var origin = new Vector3(1500, 0, 1500);
            var obstacleLayer = LayerMask.NameToLayer("Obstacle");
            Assert.That(obstacleLayer, Is.GreaterThanOrEqualTo(0));
            var floor = CreateBox(origin + new Vector3(4, -.25f, 0), new Vector3(12, .5f, 4),
                LayerMask.NameToLayer("Ground"));
            var lowProp = CreateBox(origin + new Vector3(2, .2f, 0), new Vector3(1, .4f, 2), obstacleLayer);
            var unmarked = CreateBox(origin + new Vector3(4, 1f, 0), new Vector3(.5f, 2, 2), obstacleLayer);
            var ally = CreateBox(origin + new Vector3(5, 1f, 0), Vector3.one, LayerMask.NameToLayer("Unit"));
            var highWall = CreateBox(origin + new Vector3(6, 1.5f, 0), new Vector3(1, 3, 2), obstacleLayer);
            try
            {
                var sight = new SightOcclusion();
                Vector3 target = origin + Vector3.right * 8;
                Physics.SyncTransforms();
                Assert.That(sight.Blocks(origin, target), Is.False);

                var marker = highWall.AddComponent<SightOccluder>();
                Assert.That(sight.Blocks(origin, target), Is.True);
                Assert.That(sight.Blocks(origin + Vector3.forward * 6, target), Is.False);
                marker.enabled = false;
                Assert.That(sight.Blocks(origin, target), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(floor);
                Object.DestroyImmediate(lowProp);
                Object.DestroyImmediate(unmarked);
                Object.DestroyImmediate(ally);
                Object.DestroyImmediate(highWall);
            }
        }

        private static GameObject CreateBox(Vector3 position, Vector3 scale, int layer)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.layer = layer;
            box.transform.position = position;
            box.transform.localScale = scale;
            return box;
        }
    }
}
