using NUnit.Framework;
using TaskForce.Rts.Editor;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01TerrainBoundsDraftTests
    {
        private Map01Layout layout;
        private string original;

        [SetUp]
        public void CreateFixture()
        {
            var authored = AssetDatabase.LoadAssetAtPath<Map01Layout>(Map01NavigationBaker.LayoutPath);
            layout = Object.Instantiate(authored);
            original = JsonUtility.ToJson(layout);
        }

        [TearDown]
        public void DestroyFixture()
        {
            Undo.ClearUndo(layout);
            Object.DestroyImmediate(layout);
        }

        [Test]
        public void SnapPreviewApplyUndoAndRedoAffectOnlyTheSelectedRectangle()
        {
            var draft = new Map01TerrainBoundsDraft(layout, 1);
            draft.Minimum = new Vector2(-1102, -1178);
            draft.Maximum = new Vector2(-1076, -1152);
            draft.SnapToGrid();
            var expected = Rect.MinMaxRect(-1100, -1180, -1075, -1150);
            Assert.That(draft.Proposed, Is.EqualTo(expected));
            Assert.That(draft.Proposed.width * draft.Proposed.height, Is.EqualTo(750));
            Assert.That(draft.Issue(layout), Is.Null);
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(original));

            Undo.IncrementCurrentGroup();
            Assert.That(draft.Apply(layout, out var issues), Is.True, string.Join("\n", issues));
            Assert.That(layout.terrainZones[1].bounds, Is.EqualTo(expected));
            string applied = JsonUtility.ToJson(layout);
            var before = ScriptableObject.CreateInstance<Map01Layout>();
            JsonUtility.FromJsonOverwrite(original, before);
            try
            {
                var zone = before.terrainZones[1];
                zone.bounds = expected;
                before.terrainZones[1] = zone;
                Assert.That(applied, Is.EqualTo(JsonUtility.ToJson(before)));
            }
            finally { Object.DestroyImmediate(before); }

            Undo.PerformUndo();
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(original));
            Undo.PerformRedo();
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(applied));
        }

        [Test]
        public void InspectorNavigatesAnErrorToItsExactTerrainRowEvenWithDuplicateIds()
        {
            var zone = layout.terrainZones[1];
            zone.id = layout.terrainZones[0].id;
            layout.terrainZones[1] = zone;
            layout.floorHeight = 0;
            string invalid = JsonUtility.ToJson(layout);
            var inspector = (Map01LayoutInspector)UnityEditor.Editor.CreateEditor(layout);
            try
            {
                var issues = inspector.ValidateLayout();
                Assert.That(issues.Count, Is.EqualTo(2));
                Assert.That(issues[0], Does.Contain("Floor height"));
                Assert.That(issues[1], Does.Contain("duplicate ID"));
                Assert.That(inspector.SelectTerrainIssue(0), Is.Null);
                var draft = inspector.SelectTerrainIssue(1);
                Assert.That(draft.Index, Is.EqualTo(1));
                Assert.That(draft.Matches(layout), Is.True);
                Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(invalid));
            }
            finally { Object.DestroyImmediate(inspector); }
        }

        [Test]
        public void InspectorPreservesADraftAndRejectsAnErrorFromAnOutdatedReport()
        {
            var first = layout.terrainZones[1];
            var second = layout.terrainZones[2];
            first.floor = second.floor = 0;
            layout.terrainZones[1] = first;
            layout.terrainZones[2] = second;
            var inspector = (Map01LayoutInspector)UnityEditor.Editor.CreateEditor(layout);
            try
            {
                Assert.That(inspector.ValidateLayout().Count, Is.EqualTo(2));
                var draft = inspector.SelectTerrainIssue(0);
                draft.Minimum += Vector2.one;
                Assert.That(inspector.SelectTerrainIssue(1), Is.Null);
                Assert.That(inspector.SelectTerrainIssue(0), Is.SameAs(draft));
                Assert.That(draft.HasChanges, Is.True);
                draft.Minimum = first.bounds.min;

                first.floor = 1;
                layout.terrainZones[1] = first;
                Assert.That(inspector.SelectTerrainIssue(0), Is.Null, "An old report must not navigate to a different row.");
                Assert.That(inspector.SelectTerrainIssue(0).Index, Is.EqualTo(2), "The updated report can locate the remaining issue.");
                Assert.That(layout.terrainZones[1].bounds, Is.EqualTo(first.bounds));
                Assert.That(layout.terrainZones[2].bounds, Is.EqualTo(second.bounds));
            }
            finally { Object.DestroyImmediate(inspector); }
        }

        [TestCase(-1501, -1180, -1075, -1150)]
        [TestCase(-1075, -1180, -1100, -1150)]
        [TestCase(-1100, -1150, -1075, -1150)]
        [TestCase(float.NaN, -1180, -1075, -1150)]
        public void InvalidDraftCannotMutateLayout(float minX, float minZ, float maxX, float maxZ)
        {
            var draft = new Map01TerrainBoundsDraft(layout, 1)
            {
                Minimum = new Vector2(minX, minZ), Maximum = new Vector2(maxX, maxZ)
            };
            Assert.That(draft.Issue(layout), Is.Not.Null);
            Assert.That(draft.Apply(layout, out var issues), Is.False);
            Assert.That(issues, Is.Not.Empty);
            Assert.That(JsonUtility.ToJson(layout), Is.EqualTo(original));
        }

        [Test]
        public void ExactMapEdgeIsValidButCollapsedGridAndStaleEditsAreRejected()
        {
            var draft = new Map01TerrainBoundsDraft(layout, 1);
            draft.Minimum = layout.Bounds.min;
            draft.Maximum = layout.Bounds.min + Vector2.one * 5;
            Assert.That(draft.Issue(layout), Is.Null);

            draft.Maximum = layout.Bounds.min + Vector2.one;
            draft.SnapToGrid();
            Assert.That(draft.Issue(layout), Does.Contain("positive"));

            draft = new Map01TerrainBoundsDraft(layout, 1) { Maximum = new Vector2(-1075, -1150) };
            var zone = layout.terrainZones[1];
            zone.bounds.position += Vector2.one;
            layout.terrainZones[1] = zone;
            Assert.That(draft.Apply(layout, out var issues), Is.False);
            Assert.That(issues[0], Does.Contain("changed"));
            Assert.That(layout.terrainZones[1].bounds, Is.EqualTo(zone.bounds));
        }
    }
}
