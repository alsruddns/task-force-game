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
    public sealed class Art20PlayMode
    {
        [UnityTest]
        public IEnumerator RevisedMaleSilhouettePreservesClothedBodyAndNativeMotion()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART20/TFART20_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var avatar=AssetDatabase.LoadAssetAtPath<Avatar>("Assets/TaskForce/Art/TFART20/Models/MPFB_GameEngine_Humanoid.asset");
            Assert.IsTrue(avatar!=null&&avatar.isHuman&&avatar.isValid);
            var pair=new[]{GameObject.Find("Ethan18"),GameObject.Find("Ethan20"),GameObject.Find("Claire19")};
            var tracks=pair.Select(g=>g.GetComponent<ComparisonGaitPreview>()).ToArray();
            Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfbEthan20,tracks[1].Style);
            var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART18/Models/MPFB_Ethan_Comparison.fbx");
            var revised=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART20/Models/MPFB_Ethan_Comparison.fbx");
            float Span(GameObject o,string role)
            {
                var ts=o.GetComponentsInChildren<Transform>(true);
                return Vector3.Distance(ts.Single(t=>t.name==role+"_l").position,ts.Single(t=>t.name==role+"_r").position);
            }
            Assert.Greater(Span(revised,"upperarm"),Span(original,"upperarm")*1.075f);
            Assert.Less(Span(revised,"thigh"),Span(original,"thigh")*1.08f);
            var initial=new Mesh[3];
            for(int i=0;i<3;i++)
            {
                var g=pair[i];var eq=g.GetComponent<ArtEquipmentPreview>();var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");Assert.AreEqual(53,part.renderer.bones.Length);
                Assert.IsTrue(eq.ApplyEquipment(null,null));Assert.AreEqual(0,eq.VisibleParts("Heavy"));Assert.IsTrue(part.renderer.enabled);
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.AreEqual(1,eq.VisibleParts("Light"));
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced",null));Assert.AreEqual(1,eq.VisibleParts("Heavy"));
                Assert.IsTrue(g.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood));
                Assert.AreEqual(3,lod.Parts.Count(p=>p.renderer.enabled));
                var before=part.renderer.bones.Select(b=>b.position).ToArray();
                lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);Assert.Less(before.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                initial[i]=new Mesh();part.renderer.BakeMesh(initial[i]);
                Assert.AreEqual(tracks[0].Walk.length,tracks[i].Walk.length,.001f);Assert.AreEqual(tracks[0].Jog.length,tracks[i].Jog.length,.001f);
            }
            for(int f=0;f<135;f++)foreach(var unit in tracks)unit.Step(1f/60);
            for(int i=0;i<3;i++)
            {
                var mesh=new Mesh();pair[i].GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.BakeMesh(mesh);
                Assert.IsTrue(initial[i].vertices.Zip(mesh.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));Object.Destroy(initial[i]);Object.Destroy(mesh);
            }
            for(int f=135;f<420;f++)foreach(var unit in tracks)unit.Step(1f/60);
            foreach(var unit in tracks)
            {
                Assert.IsTrue(unit.Settled);Assert.Greater(unit.Travel,8f);Assert.Less(unit.Travel,9f);Assert.Less(unit.MaxBoneDelta,30f);Assert.Less(unit.MaxRootStep,.08f);Assert.AreEqual(tracks[0].Travel,unit.Travel,.01f);
                Debug.Log($"TFART20 {unit.name} travel={unit.Travel:F3} joint={unit.MaxBoneDelta:F2}");
            }
            Assert.AreEqual(44,GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().Length);
            Debug.Log("TFART20_RUNTIME_PASS actual rig shoulder span, garment and armor slot swap, LOD, matched motion and skin");
        }
    }
}
#endif
