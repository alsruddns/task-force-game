#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CalmMotion.Tests
{
    public sealed class Art15PlayMode
    {
        [UnityTest]
        public IEnumerator CalmMovementInActualScenePreservesGaitAndCosmeticLODs()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART15/TFART15_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var all=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
            Assert.AreEqual(11,all.Length);
            var motion=Object.FindObjectsByType<AmbientMotionPreview>(FindObjectsSortMode.None);
            Assert.AreEqual(6,motion.Length);
            var jog=motion.Single(a=>a.Style==AmbientMotionPreview.Route.Jog);
            var stroll=motion.Single(a=>a.Style==AmbientMotionPreview.Route.Stroll);
            var lod=jog.GetComponent<DistanceMeshPreview>();
            lod.SetAllowed(false);
            var basePart=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");
            Assert.AreEqual(22,basePart.renderer.bones.Length);
            Assert.IsTrue(jog.GetComponent<ArtEquipmentPreview>().ApplyEquipment("visual.armor.reinforced","visual.held.ice"));
            Assert.IsTrue(jog.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood));
            var before=basePart.renderer.bones.Select(b=>b.position).ToArray();
            lod.SetAllowed(true);lod.Evaluate(12);
            Assert.IsTrue(lod.IsFar);Assert.AreSame(basePart.farMesh,basePart.renderer.sharedMesh);
            Assert.Less(before.Zip(basePart.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
            // Deterministic 60Hz scene exercise (same entry point used by runtime and GPU capture).
            for(int step=0;step<480;step++)
            {
                foreach(var a in motion)a.Step(1f/60);
                if(step==210)
                {
                    var pose=basePart.renderer.bones.Select(b=>b.position).ToArray();
                    lod.SetAllowed(false);Assert.AreSame(basePart.nearMesh,basePart.renderer.sharedMesh);
                    Assert.Less(pose.Zip(basePart.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                    lod.SetAllowed(true);lod.Evaluate(12);
                }
            }
            foreach(var moving in new[]{stroll,jog})
            {
                Assert.IsTrue(moving.Settled,moving.name);
                Assert.Greater(moving.Travel,.5f);Assert.Less(moving.Travel,6f);
                Assert.Greater(moving.PlantSamples,200);Assert.Greater(moving.PlantChanges,4);
                Assert.Less(moving.PeakAnchorSlip,.02f);
                Assert.Less(moving.PeakFrameRootDelta,.075f);
                Assert.Less(moving.PeakBoneDegrees,30f);
                Assert.Greater(moving.PeakAnkleSpan,.15f);Assert.Greater(moving.PeakAirborneHeight,.03f);
                Assert.Greater(moving.MinimumHandTorsoDistance,.20f);
                Assert.Greater(moving.LowestAnkleOffset,-.035f);
                Debug.Log($"TFART15 {moving.name}: travel={moving.Travel:F4} rootStep={moving.PeakFrameRootDelta:F4} angle={moving.PeakBoneDegrees:F2} anchorSlip={moving.PeakAnchorSlip:G5} otherFoot={moving.PeakOtherFootSlip:F4} stride={moving.PeakAnkleSpan:F3} lift={moving.PeakAirborneHeight:F3}");
            }
            Assert.Greater(jog.Travel,stroll.Travel);
            foreach(var a in motion.Where(a=>a.Style==AmbientMotionPreview.Route.Idle)){Assert.Less(a.Travel,.001f);Assert.AreEqual(0,a.GaitWeight);}
            Assert.AreEqual(44,GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().Length);
            Assert.AreEqual(29,all.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Count(r=>r.enabled));
            lod.SetAllowed(false);yield return null;
            Debug.Log("TFART15_RUNTIME_PASS 6 human ambient preview actors, 2 continuous gait routes, 4 quiet variants, distance/gear state preserved");
        }
    }
}
#endif
