#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CompareBodies.Tests
{
    public sealed class Art17PlayMode
    {
        [UnityTest]
        public IEnumerator MatchedBodyAndGaitComparisonPreservesEquipmentAndSkin()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART17/TFART17_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var avatar=AssetDatabase.LoadAssetAtPath<Avatar>("Assets/TaskForce/Art/TFART17/Models/MPFB_GameEngine_Humanoid.asset");
            Assert.IsNotNull(avatar);Assert.IsTrue(avatar.isHuman&&avatar.isValid);
            var units=Object.FindObjectsByType<ComparisonGaitPreview>(FindObjectsSortMode.None).OrderBy(u=>u.Style).ToArray();
            Assert.AreEqual(3,units.Length);
            var initial=new Mesh[3];
            for(int i=0;i<3;i++)
            {
                var unit=units[i];var lod=unit.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");
                Assert.AreEqual(i==2?53:22,part.renderer.bones.Length);
                var before=part.renderer.bones.Select(b=>b.position).ToArray();
                lod.SetAllowed(true);lod.Evaluate(12);
                Assert.AreSame(part.farMesh,part.renderer.sharedMesh);
                Assert.Less(before.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                var eq=unit.GetComponent<ArtEquipmentPreview>();Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced",null));
                Assert.IsTrue(unit.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood));
                Assert.AreEqual(3,lod.Parts.Count(p=>p.renderer.enabled));
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                initial[i]=new Mesh();part.renderer.BakeMesh(initial[i]);
            }
            for(int f=0;f<135;f++)foreach(var unit in units)unit.Step(1f/60);
            for(int i=0;i<3;i++)
            {
                var mesh=new Mesh();units[i].GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.BakeMesh(mesh);
                Assert.IsTrue(initial[i].vertices.Zip(mesh.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));
                Object.Destroy(initial[i]);Object.Destroy(mesh);
            }
            for(int f=135;f<420;f++)foreach(var unit in units)unit.Step(1f/60);
            foreach(var unit in units)
            {
                Assert.IsTrue(unit.Settled);Assert.Greater(unit.Travel,8f);Assert.Less(unit.Travel,9f);
                Assert.Less(unit.MaxRootStep,.08f);Assert.Less(unit.MaxBoneDelta,30f);
                Assert.AreEqual(units[0].Travel,unit.Travel,.01f);
                Debug.Log($"TFART17 {unit.Style} travel={unit.Travel:F3} root={unit.MaxRootStep:F4} maxJoint={unit.MaxBoneDelta:F2}");
            }
            var environment=GameObject.Find("Map01_EnvironmentModules");
            Assert.AreEqual(44,environment.GetComponentsInChildren<MeshRenderer>().Length);
            // Player-side static batching may share combined meshes: per-renderer sharedMesh totals double-count. Build17 verifies the exact 62,800 authored triangles before batching.
            Debug.Log("TFART17_RUNTIME_PASS three matched comparison models, native avatar, actual deformation, LOD and wardrobe");
        }
    }
}
#endif
