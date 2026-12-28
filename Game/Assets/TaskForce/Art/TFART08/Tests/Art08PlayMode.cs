#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.MotionPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.OptimizationPreview.Tests
{
    public class Art08PlayMode
    {
        [UnityTest]
        public IEnumerator ConsolidatedSceneRetainsGearFaceMovementAndTriangles()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART08/TFART08_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            var skin=actors.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>()).Where(s=>s.enabled).ToArray();
            Assert.Less(skin.Length,100);Assert.IsTrue(skin.All(s=>s.sharedMesh!=null&&s.bones.Length>0));
            var unit=actors.First(a=>!a.Infected);var eq=unit.GetComponent<ArtEquipmentPreview>();var face=unit.GetComponent<FaceAccessoryPreview>();
            Assert.IsTrue(eq.ApplyEquipment("visual.armor.light","visual.held.amber"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));
            Assert.Greater(eq.VisibleParts("Light"),0);Assert.AreEqual(0,eq.VisibleParts("Heavy"));Assert.AreEqual(1,face.ActiveParts);
            Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.AreEqual(0,eq.VisibleParts("Light"));Assert.Greater(eq.VisibleParts("Heavy"),0);Assert.AreEqual(1,face.ActiveParts);
            Assert.IsTrue(eq.ApplyEquipment(null,null));Assert.AreEqual(0,eq.VisibleParts("Heavy"));Assert.AreEqual(1,face.ActiveParts);
            Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Goggles));Assert.AreEqual(1,face.ActiveParts);Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.None));Assert.AreEqual(0,face.ActiveParts);
            var routes=Object.FindObjectsByType<MotionRoutePreview>(FindObjectsSortMode.None).Where(r=>r.Style!=MotionRoutePreview.Gait.Idle).ToArray();Assert.AreEqual(3,routes.Length);
            yield return new WaitForSeconds(4.5f);
            foreach(var r in routes){Assert.Greater(r.PlantSamples,3);Assert.Less(r.MaxPlantResidual,.001f);Assert.IsTrue(r.Stopped);}
            Assert.IsTrue(eq.TriggerHitVisual());yield return new WaitForSeconds(.25f);Assert.IsTrue(unit.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("HitAnimation"));
            var env=GameObject.Find("Map01_EnvironmentModules");var rs=env.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(61958,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            Assert.IsTrue(rs.SelectMany(r=>r.sharedMaterials).Any(m=>m.name=="Real_LeafCard"&&m.IsKeywordEnabled("_ALPHATEST_ON")));
            Debug.Log($"TFART08_RUNTIME actors={actors.Length} visibleSkins={skin.Length} staticRenderers={rs.Length}");
        }
    }
}
#endif
