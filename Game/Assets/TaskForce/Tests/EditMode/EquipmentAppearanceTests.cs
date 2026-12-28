using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Tests
{
    public sealed class EquipmentAppearanceTests
    {
        [Test]
        public void ResolvesBySlotAndExactIdAndFallsBackForIncompleteOrDuplicateMappings()
        {
            var catalog = ScriptableObject.CreateInstance<EquipmentAppearanceCatalog>();
            var mesh = new Mesh { subMeshCount = 1 };
            var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            try
            {
                var data = new SerializedObject(catalog);
                var entries = data.FindProperty("entries");
                entries.arraySize = 4;
                Set(entries, 0, AppearanceSlot.Skin, "preview", mesh, material);
                Set(entries, 1, AppearanceSlot.Armor, "preview", mesh, material);
                Set(entries, 2, AppearanceSlot.Armor, "incomplete", mesh, null);
                Set(entries, 3, AppearanceSlot.Armor, "incomplete", mesh, material);
                data.ApplyModifiedPropertiesWithoutUndo();

                Assert.That(catalog.TryResolve(AppearanceSlot.Skin, "preview", out var outfit), Is.True);
                Assert.That(outfit.mesh, Is.SameAs(mesh));
                Assert.That(catalog.TryResolve(AppearanceSlot.Armor, "preview", out _), Is.True);
                Assert.That(catalog.TryResolve(AppearanceSlot.HeldItem, "preview", out _), Is.False);
                Assert.That(catalog.TryResolve(AppearanceSlot.Skin, "Preview", out _), Is.False);
                Assert.That(catalog.TryResolve(AppearanceSlot.Skin, null, out _), Is.False);
                Assert.That(catalog.TryResolve(AppearanceSlot.Armor, "incomplete", out _), Is.False);

                Set(entries, 2, AppearanceSlot.Armor, "preview", mesh, material);
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(catalog.TryResolve(AppearanceSlot.Armor, "preview", out _), Is.False);
                Assert.That(catalog.TryResolve(AppearanceSlot.Skin, "preview", out _), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(catalog);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SkinMountIsRendererOnlyAndMissingAssetsRestoreTheAuthoredFallback(bool hasDefault)
        {
            var unit = new GameObject("cosmetic fixture");
            var anchor = new GameObject("skin anchor");
            anchor.transform.SetParent(unit.transform, false);
            var defaultBody = new GameObject("default body", typeof(MeshRenderer));
            defaultBody.transform.SetParent(unit.transform, false);
            var fallback = defaultBody.GetComponent<Renderer>();
            var appearance = unit.AddComponent<EquipmentAppearance>();
            var defaultMesh = new Mesh { subMeshCount = 1 };
            var catalog = ScriptableObject.CreateInstance<EquipmentAppearanceCatalog>();
            var mesh = new Mesh { subMeshCount = 1 };
            var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            try
            {
                var data = new SerializedObject(catalog);
                var entries = data.FindProperty("entries");
                entries.arraySize = hasDefault ? 2 : 1;
                Set(entries, 0, AppearanceSlot.Skin, "demo", mesh, material);
                if (hasDefault) Set(entries, 1, AppearanceSlot.Skin, "character-default", defaultMesh, material);
                data.ApplyModifiedPropertiesWithoutUndo();

                var view = new SerializedObject(appearance);
                view.FindProperty("catalog").objectReferenceValue = catalog;
                view.FindProperty("defaultSkinId").stringValue = "character-default";
                view.FindProperty("skinAnchor").objectReferenceValue = anchor.transform;
                var renderers = view.FindProperty("fallbackSkin");
                renderers.arraySize = 1;
                renderers.GetArrayElementAtIndex(0).objectReferenceValue = fallback;
                view.ApplyModifiedPropertiesWithoutUndo();

                int changed = 0;
                appearance.AppearanceChanged += _ => changed++;
                appearance.SetSkinId("demo");
                var model = anchor.GetComponentInChildren<MeshFilter>();
                Assert.That(model.sharedMesh, Is.SameAs(mesh));
                Assert.That(model.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
                Assert.That(model.GetComponents<Component>().Length, Is.EqualTo(3));
                Assert.That(fallback.forceRenderingOff, Is.True);
                appearance.SetSkinId("demo");
                Assert.That(changed, Is.EqualTo(1));
                Assert.That(anchor.transform.childCount, Is.EqualTo(1));
                appearance.SetSkinId("missing");
                Assert.That(appearance.SkinId, Is.EqualTo("missing"));
                Assert.That(model.gameObject.activeSelf, Is.EqualTo(hasDefault));
                Assert.That(model.sharedMesh, Is.EqualTo(hasDefault ? defaultMesh : null));
                Assert.That(fallback.forceRenderingOff, Is.EqualTo(hasDefault));
                Assert.That(changed, Is.EqualTo(2));

                appearance.SetSkinId("missing");
                Assert.That(changed, Is.EqualTo(2));
                Assert.That(anchor.transform.childCount, Is.EqualTo(1));

                appearance.SetSkinId(null);
                Assert.That(appearance.SkinId, Is.EqualTo("character-default"));
                Assert.That(model.sharedMesh, Is.EqualTo(hasDefault ? defaultMesh : null));
                Assert.That(changed, Is.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(anchor);
                Object.DestroyImmediate(defaultMesh);
                Object.DestroyImmediate(unit);
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(catalog);
            }
        }

        private static void Set(SerializedProperty entries, int index, AppearanceSlot slot, string id, Mesh mesh, Material material)
        {
            var row = entries.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("slot").enumValueIndex = (int)slot;
            row.FindPropertyRelative("id").stringValue = id;
            row.FindPropertyRelative("mesh").objectReferenceValue = mesh;
            row.FindPropertyRelative("material").objectReferenceValue = material;
        }
    }
}
