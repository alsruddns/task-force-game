#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.Preview;
using TaskForce.Art.InventoryPreview;

namespace TaskForce.Art.FacePreview.Tests
{
    public sealed class Art04PlayMode
    {
        [UnityTest]
        public IEnumerator ActualPreviewSceneFaceSelectionAndInventoryAreIndependent()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART04/TFART04_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var face=Object.FindFirstObjectByType<FaceAccessoryPreview>();
            Assert.IsNotNull(face);
            var equipment=face.GetComponent<ArtEquipmentPreview>();
            var fixture=face.GetComponent<InventoryAppearanceFixture>();
            var animator=face.GetComponent<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            Assert.AreEqual(3,face.TotalParts);Assert.AreEqual(1,face.ActiveParts);
            int parts=equipment.ModelPartCount;
            foreach(var style in new[]{FaceAccessoryPreview.Style.Shades,FaceAccessoryPreview.Style.Goggles,FaceAccessoryPreview.Style.Cover})
            {
                Assert.IsTrue(face.Apply(style));Assert.AreEqual(1,face.ActiveParts);
                Assert.IsTrue(fixture.Equip("armor.reinforced"));Assert.IsTrue(fixture.Equip("primary.rifle-light"));
                Assert.AreEqual(style,face.Current);Assert.AreEqual(1,face.ActiveParts);
                Assert.IsTrue(fixture.Equip("armor.light"));
                Assert.AreEqual(style,face.Current);Assert.AreEqual(1,face.ActiveParts);
                Assert.AreEqual(parts,equipment.ModelPartCount);
            }
            fixture.UnequipBoth();Assert.AreEqual(1,face.ActiveParts);
            Assert.IsTrue(fixture.RestoreRemoved());Assert.AreEqual(1,face.ActiveParts);
            Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.None));Assert.AreEqual(0,face.ActiveParts);
            Assert.IsFalse(face.Apply((FaceAccessoryPreview.Style)99));Assert.AreEqual(0,face.ActiveParts);
            Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Goggles));
            animator.SetFloat("Speed",1);yield return new WaitForSeconds(.25f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"));Assert.AreEqual(1,face.ActiveParts);
            Assert.IsTrue(equipment.TriggerHitVisual());yield return new WaitForSeconds(.20f);
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("HitAnimation"));Assert.AreEqual(1,face.ActiveParts);
            Assert.IsFalse(animator.applyRootMotion);
        }
    }
}
#endif
