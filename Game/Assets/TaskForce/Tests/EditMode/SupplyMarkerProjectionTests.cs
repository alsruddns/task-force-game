using System;
using System.Diagnostics;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace TaskForce.Rts.Tests
{
    public sealed class SupplyMarkerProjectionTests
    {
        private const int Seed = 3112, MarkerCount = 2500, Warmup = 40, Samples = 600;
        private const int Width = 960, Height = 720;
        private Camera camera;

        [SetUp]
        public void CreateCamera()
        {
            camera = new GameObject("Supply marker projection test").AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.orthographicSize = 42;
            camera.pixelRect = new Rect(0, 0, Width, Height);
            camera.transform.SetPositionAndRotation(new Vector3(120, 84, -80), Quaternion.Euler(74, 25, 0));
        }

        [TearDown]
        public void RemoveCamera() => Object.DestroyImmediate(camera.gameObject);

        [TestCase(50, false)]
        [TestCase(90, false)]
        [TestCase(70, true)]
        public void VisualProjectionAgreesWithUnityAcrossCameraAnglesAndViewportEdges(int pitch, bool perspective)
        {
            camera.orthographic = !perspective;
            camera.pixelRect = new Rect(24, 18, Width - 36, Height - 30);
            camera.transform.rotation = Quaternion.Euler(pitch, 39, 0);
            var pass = new SupplyMarkers.DrawProjection(camera, Width, Height);
            var positions = new[] { new Vector3(0, Height / 2f, 50), new Vector3(Width, Height / 2f, 50),
                new Vector3(Width / 2f, 0, 50), new Vector3(Width / 2f, Height, 50),
                new Vector3(Width / 2f, Height / 2f, -3) };
            foreach (var screen in positions)
            {
                var crate = new SupplyCrate(camera.ScreenToWorldPoint(screen) - Vector3.up * .5f, Treatment(), 3);
                AssertProjection(pass, crate);
            }
            var therapy = ItemDefinition.ForSupply(Treatment());
            var infectionCare = ItemDefinition.ForSupply(new InfectionCureDefinition { id = "fixture-infection-care" });
            Vector3 center = camera.ScreenToWorldPoint(new Vector3(Width / 2f, Height / 2f, 70));
            foreach (var definition in new[] { therapy, infectionCare })
                AssertProjection(pass, new SupplyCrate(center, new[] { new ItemInstance(definition) }, 3, SupplySource.RadioSupport));
            var empty = new SupplyCrate(center, new[] { new ItemInstance(therapy) }, 3, SupplySource.RadioSupport);
            Assert.That(empty.Take(new UnitInventory("medic", new CombatArmor()), true, center),
                Is.EqualTo(SupplyActionResult.Collected));
            AssertProjection(pass, empty);
            foreach (var crate in CreateMarkers()) AssertProjection(pass, crate);
        }

        [Test]
        public void MeasureSupplyMarkerProjection()
        {
            if (!Array.Exists(Environment.GetCommandLineArgs(), arg => arg == "-tfMeasureSupplyMarkers"))
                Assert.Ignore("Pass -tfMeasureSupplyMarkers for the headless timing comparison.");

            var crates = CreateMarkers();
            var visible = 0;
            var pass = new SupplyMarkers.DrawProjection(camera, Width, Height);
            foreach (var crate in crates)
            {
                AssertProjection(pass, crate);
                if (pass.TryProject(crate, out _)) visible++;
            }
            Assert.That(visible, Is.InRange(1, MarkerCount - 1));
            for (int i = 0; i < Warmup; i++) { Measure(crates, false); Measure(crates, true); }

            var timings = new[] { new double[Samples], new double[Samples] };
            var allocated = new long[2];
            var collections = new int[2];
            long heapBefore = Profiler.GetMonoUsedSizeLong();
            for (int sample = 0; sample < Samples; sample++)
                for (int step = 0; step < 2; step++)
                {
                    // Alternate order so both paths see the same interleaved system load.
                    int mode = (sample + step) % 2;
                    int gc = GC.CollectionCount(0);
                    long bytes = GC.GetAllocatedBytesForCurrentThread();
                    long start = Stopwatch.GetTimestamp();
                    int count = Measure(crates, mode == 1);
                    timings[mode][sample] = (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency;
                    allocated[mode] += GC.GetAllocatedBytesForCurrentThread() - bytes;
                    collections[mode] += GC.CollectionCount(0) - gc;
                    if (count != visible) Assert.Fail("The two paths must project the same number of visible markers.");
                }
            long heapAfter = Profiler.GetMonoUsedSizeLong();
            for (int mode = 0; mode < 2; mode++)
            {
                var samples = timings[mode];
                Array.Sort(samples);
                TestContext.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "TFCORE21A mode={0} seed={1} markers={2} visible={3} passes={4} cpu_p95_ms={5:F4} cpu_p99_ms={6:F4} " +
                    "thread_bytes={7} gen0_collections={8} shared_managed_heap_before={9} shared_managed_heap_after={10}",
                    mode == 0 ? "native" : "cached", Seed, MarkerCount, visible, Samples,
                    samples[(int)Math.Ceiling(Samples * .95) - 1], samples[(int)Math.Ceiling(Samples * .99) - 1],
                    allocated[mode], collections[mode], heapBefore, heapAfter));
            }
        }

        private int Measure(SupplyCrate[] crates, bool cached)
        {
            int count = 0;
            if (cached)
            {
                var projection = new SupplyMarkers.DrawProjection(camera, Width, Height);
                foreach (var crate in crates)
                    if (projection.TryProject(crate, out _)) count++;
            }
            else
            {
                foreach (var crate in crates)
                    if (NativeProject(crate, out _)) count++;
            }
            return count;
        }

        private void AssertProjection(SupplyMarkers.DrawProjection projection, SupplyCrate crate)
        {
            bool visible = NativeProject(crate, out var expected);
            Assert.That(projection.TryProject(crate, out var actual), Is.EqualTo(visible), crate.Position.ToString("F4"));
            if (visible) Assert.That(Vector2.Distance(actual, expected), Is.LessThan(.01f));
        }

        private bool NativeProject(SupplyCrate crate, out Vector2 point)
        {
            var screen = camera.WorldToScreenPoint(crate.Position + Vector3.up * .5f);
            point = screen;
            if (crate.Source == SupplySource.RadioSupport)
            {
                if (crate.IsEmpty) return false;
                point.y -= crate.Equipment?.Kind switch
                {
                    ItemKind.Treatment => 25,
                    ItemKind.InfectionCure => 50,
                    _ => 0
                };
            }
            return screen.z > 0 && screen.x >= 0 && screen.x <= Width && screen.y >= 0 && screen.y <= Height;
        }

        private static TreatmentDefinition Treatment() => new() { id = "marker-benchmark-item", healthRestored = 10 };

        private static SupplyCrate[] CreateMarkers()
        {
            var random = new Random(Seed);
            var crates = new SupplyCrate[MarkerCount];
            var treatment = Treatment();
            for (int i = 0; i < crates.Length; i++)
            {
                var point = new Vector3(120 + 160 * ((float)random.NextDouble() - .5f), 0,
                    -55 + 160 * ((float)random.NextDouble() - .5f));
                crates[i] = new SupplyCrate(point, treatment, 3);
            }
            return crates;
        }
    }
}
