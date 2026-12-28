#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using TaskForce.Art.Preview;

namespace TaskForce.Art.InventoryPreview.Tests
{
    public sealed class Art03PlayMode
    {
        [UnityTest]
        public IEnumerator ActualInventoryEquipmentChangeAndRestore()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART03/Rifleman_Ethan_Preview.prefab");
            Assert.IsNotNull(prefab);
            var parent=new GameObject("Inactive fixture");parent.SetActive(false);
            var instance=Object.Instantiate(prefab,parent.transform);
            var visual=instance.GetComponent<ArtEquipmentPreview>();
            var binding=instance.AddComponent<InventoryAppearanceBinding>();binding.Configure(visual);
            var fixture=instance.AddComponent<InventoryAppearanceFixture>();fixture.Configure(binding,visual);
            var animator=instance.GetComponent<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            try
            {
                parent.SetActive(true);yield return null;
                Assert.AreEqual("armor.basic",binding.ArmorItemId);
                Assert.AreEqual("primary.rifle",binding.HeldItemId);
                Assert.Greater(visual.VisibleParts("Light"),0);
                Assert.Greater(visual.VisibleParts("Ice"),0);
                int count=visual.ModelPartCount;
                Assert.IsTrue(fixture.Equip("armor.light"));Assert.IsTrue(fixture.Equip("primary.rifle-light"));
                Assert.AreEqual("primary.rifle-light",binding.HeldItemId);
                Assert.Greater(visual.VisibleParts("Amber"),0);Assert.AreEqual(0,visual.VisibleParts("Ice"));
                Assert.IsTrue(fixture.Equip("armor.reinforced"));Assert.Greater(visual.VisibleParts("Heavy"),0);Assert.AreEqual(0,visual.VisibleParts("Light"));
                Assert.IsTrue(fixture.Equip("armor.special"));Assert.AreEqual("armor.special",binding.ArmorItemId);
                Assert.AreEqual(0,visual.VisibleParts("Heavy"));Assert.AreEqual(0,visual.VisibleParts("Light"));
                Assert.IsTrue(fixture.Equip("armor.reinforced"));
                fixture.UnequipBoth();
                Assert.IsNull(binding.ArmorItemId);Assert.IsNull(binding.HeldItemId);
                Assert.AreEqual(0,visual.VisibleParts("Heavy"));Assert.AreEqual(0,visual.VisibleParts("Amber"));
                Assert.IsTrue(fixture.RestoreRemoved());Assert.Greater(visual.VisibleParts("Heavy"),0);Assert.Greater(visual.VisibleParts("Amber"),0);
                parent.SetActive(false);yield return null;parent.SetActive(true);yield return null;
                Assert.AreEqual("armor.reinforced",binding.ArmorItemId);Assert.Greater(visual.VisibleParts("Heavy"),0);
                Assert.IsTrue(fixture.HasSameInventoryAfterRefresh());
                Assert.AreEqual(count,visual.ModelPartCount);
                Assert.IsFalse(fixture.Equip("invalid.item"));
                Assert.IsTrue(visual.TriggerAttackVisual());yield return new WaitForSeconds(.20f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("AttackAnimation"));
                yield return new WaitForSeconds(.85f);
                Assert.IsTrue(visual.TriggerHitVisual());yield return new WaitForSeconds(.20f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("HitAnimation"));
                Assert.IsFalse(animator.applyRootMotion);
                Assert.IsTrue(instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)[0].sharedMaterials.Length>0);
            }
            finally {Object.Destroy(parent);}
        }
        [UnityTest]
        public IEnumerator ActualPreviewSceneStartsWithRealItems()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART03/TFART03_Preview.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var fixture=Object.FindFirstObjectByType<InventoryAppearanceFixture>();
            Assert.IsNotNull(fixture);
            var binding=fixture.GetComponent<InventoryAppearanceBinding>();
            var visual=fixture.GetComponent<ArtEquipmentPreview>();
            Assert.AreEqual("primary.rifle",binding.HeldItemId);
            Assert.AreEqual("armor.basic",binding.ArmorItemId);
            Assert.IsTrue(fixture.Equip("armor.reinforced"));
            Assert.Greater(visual.VisibleParts("Heavy"),0);
            Assert.IsTrue(fixture.Equip("primary.rifle-light"));
            Assert.Greater(visual.VisibleParts("Amber"),0);
            var mats=fixture.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            bool found=false;
            foreach(var renderer in mats)foreach(var mat in renderer.sharedMaterials)
                if(mat.GetTexture("_BaseMap")!=null && mat.GetTexture("_BumpMap")!=null && mat.IsKeywordEnabled("_NORMALMAP"))found=true;
            Assert.IsTrue(found);
        }
        [Test]
        public void UnsupportedAndEmptyVisualIdsDoNotInventArt()
        {
            Assert.IsNull(InventoryAppearanceBinding.ArmorVisual("armor.special-suit"));
            Assert.IsNull(InventoryAppearanceBinding.HeldVisual("primary.precision"));
            Assert.IsNull(InventoryAppearanceBinding.HeldVisual(null));
        }
    }
}
#endif
