#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;

namespace TaskForce.Art.MotionPreview.Tests
{
    public sealed class Art07PlayMode
    {
        [UnityTest]
        public IEnumerator ActualSceneIdleWalkRunTurnStopAndGearRemainIndependent()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART07/TFART07_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var routes=Object.FindObjectsByType<MotionRoutePreview>(FindObjectsSortMode.None);
            Assert.AreEqual(11,routes.Length);
            var active=routes.Where(r=>r.Style!=MotionRoutePreview.Gait.Idle).ToArray();
            Assert.AreEqual(3,active.Length);Assert.AreEqual(1,active.Count(r=>r.Style==MotionRoutePreview.Gait.Run));
            var origins=active.Select(r=>r.transform.position).ToArray();
            foreach(var r in routes)
            {
                var anim=r.GetComponent<Animator>();Assert.IsNotNull(anim);Assert.IsFalse(anim.applyRootMotion);
                var clips=anim.runtimeAnimatorController.animationClips.Select(c=>c.name).Distinct().ToArray();
                CollectionAssert.IsSubsetOf(new[]{"Idle","Walk","Run","Attack","Hit"},clips);
            }
            // Check actual baked skinned animation state over bounded, unobstructed art route.
            yield return new WaitForSeconds(4.5f);
            for(int i=0;i<active.Length;i++)
            {
                var r=active[i];float horizontal=Vector3.Distance(origins[i],r.transform.position);
                Debug.Log($"TFART07_ROUTE {r.name} style={r.Style} travel={horizontal:F3}m peak={r.PeakSpeed:F3} turn={r.MaxYawChange:F2}deg samples={r.PlantSamples} residual={r.MaxPlantResidual:F6}m stopped={r.Stopped}");
                Assert.Greater(horizontal,.4f);
                Assert.Less(horizontal,r.Style==MotionRoutePreview.Gait.Run?2.45f:1.65f);
                Assert.Greater(r.PeakSpeed,r.Style==MotionRoutePreview.Gait.Run?1.5f:.75f);
                Assert.Greater(r.MaxYawChange,10);
                Assert.Greater(r.PlantSamples,3);Assert.Less(r.MaxPlantResidual,.001f);
            }
            foreach(var r in routes.Where(x=>x.Style==MotionRoutePreview.Gait.Idle))
                Assert.Less(r.GetComponent<Animator>().GetFloat("Speed"),.03f);
            var operatorUnit=active.First(x=>x.name.StartsWith("Operator"));var face=operatorUnit.GetComponent<FaceAccessoryPreview>();var eq=operatorUnit.GetComponent<ArtEquipmentPreview>();
            Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));
            Assert.IsTrue(eq.ApplyEquipment("visual.armor.light","visual.held.amber"));Assert.AreEqual(1,face.ActiveParts);
            Assert.IsTrue(eq.TriggerHitVisual());yield return new WaitForSeconds(.25f);
            Assert.IsTrue(operatorUnit.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("HitAnimation"));
            yield return new WaitForSeconds(.85f);
            Assert.IsTrue(operatorUnit.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Locomotion"));
        }
    }
}
#endif
