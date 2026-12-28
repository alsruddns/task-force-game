#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TaskForce.Art.Preview.Tests
{
    public sealed class Art02PlayMode
    {
        [UnityTest]
        public IEnumerator RiflemanVisualEventsAndEquipmentStayIsolated()
        {
            yield return Verify("Rifleman_Ethan",true);
        }
        [UnityTest]
        public IEnumerator InfectedVisualEvents()
        {
            yield return Verify("Infected_Grunt",false);
        }
        static IEnumerator Verify(string name,bool swap)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/TaskForce/Art/TFART02/{name}_Preview.prefab");
            Assert.IsNotNull(prefab);
            var root=Object.Instantiate(prefab);
            try
            {
                var visual=root.GetComponent<ArtEquipmentPreview>();
                var animator=root.GetComponent<Animator>();
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                yield return null;
                Assert.IsFalse(animator.applyRootMotion);
                if(swap)
                {
                    Assert.IsTrue(visual.ApplyEquipment("visual.armor.light","visual.held.amber"));
                    int parts=visual.ModelPartCount;
                    Assert.Greater(visual.VisibleParts("Light"),0);
                    Assert.IsTrue(visual.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));
                    Assert.Greater(visual.VisibleParts("Heavy"),0);
                    Assert.AreEqual(0,visual.VisibleParts("Light"));
                    Assert.AreEqual(parts,visual.ModelPartCount);
                }
                Assert.IsTrue(visual.TriggerAttackVisual());
                yield return new WaitForSeconds(.18f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("AttackAnimation"));
                yield return new WaitForSeconds(.85f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"));
                Assert.IsTrue(visual.TriggerHitVisual());
                yield return new WaitForSeconds(.18f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("HitAnimation"));
                yield return new WaitForSeconds(.85f);
                Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"));
            }
            finally { Object.Destroy(root); }
        }
    }
}
#endif
