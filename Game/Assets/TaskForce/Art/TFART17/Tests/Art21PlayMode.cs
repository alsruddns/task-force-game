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
    public sealed class Art21PlayMode
    {
        [UnityTest]
        public IEnumerator IndependentOriginalOutfitPreservesApprovedRigAndModularMotion()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART21/TFART21_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var old=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART20/Models/MPFB_Ethan_Comparison.fbx");
            var revised=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART21/Models/MPFB_Ethan_Comparison.fbx");
            var authored=revised.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>s.name).ToArray();
            foreach(var n in new[]{"Base_ContinuousJacket","Base_OriginalTrouser_l","Base_OriginalTrouser_r","Heavy_OriginalVest"})Assert.Contains(n,authored);
            var ob=old.GetComponentsInChildren<Transform>(true);var nb=revised.GetComponentsInChildren<Transform>(true);
            foreach(var n in new[]{"upperarm_l","upperarm_r","thigh_l","neck_01","pelvis","foot_l"})
                Assert.Less(Vector3.Distance(ob.Single(t=>t.name==n).position,nb.Single(t=>t.name==n).position),.0001f);
            var avatar=AssetDatabase.LoadAssetAtPath<Avatar>("Assets/TaskForce/Art/TFART21/Models/MPFB_GameEngine_Humanoid.asset");Assert.IsTrue(avatar!=null&&avatar.isHuman&&avatar.isValid);
            var units=new[]{GameObject.Find("Ethan20_Before"),GameObject.Find("Ethan21")};
            var tracks=units.Select(g=>g.GetComponent<ComparisonGaitPreview>()).ToArray();
            Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfbEthan21,tracks[1].Style);
            var initial=new Mesh[2];
            for(int i=0;i<2;i++)
            {
                var g=units[i];var eq=g.GetComponent<ArtEquipmentPreview>();var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");Assert.AreEqual(53,part.renderer.bones.Length);
                Assert.IsTrue(eq.ApplyEquipment(null,null));Assert.IsTrue(part.renderer.enabled);Assert.AreEqual(0,eq.VisibleParts("Heavy"));
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.AreEqual(1,eq.VisibleParts("Light"));
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced",null));Assert.AreEqual(1,eq.VisibleParts("Heavy"));
                Assert.IsTrue(g.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood));Assert.AreEqual(3,lod.Parts.Count(p=>p.renderer.enabled));
                if(i==1)
                {
                    var mats=lod.Parts.Where(p=>p.renderer.enabled).SelectMany(p=>p.renderer.sharedMaterials).Distinct().Where(m=>m.name.StartsWith("Art21_")).ToArray();
                    Assert.GreaterOrEqual(mats.Length,8);
                    Assert.IsTrue(mats.All(m=>m.GetTexture("_BaseMap") is Texture2D tex&&tex.width==1024&&tex.mipmapCount>1&&m.GetTexture("_BumpMap")!=null&&m.IsKeywordEnabled("_NORMALMAP")));
                }
                var before=part.renderer.bones.Select(b=>b.position).ToArray();lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);
                Assert.Less(before.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                initial[i]=new Mesh();part.renderer.BakeMesh(initial[i]);Assert.AreEqual(tracks[0].Walk.length,tracks[i].Walk.length,.001f);Assert.AreEqual(tracks[0].Jog.length,tracks[i].Jog.length,.001f);
            }
            for(int f=0;f<135;f++)foreach(var t in tracks)t.Step(1f/60);
            for(int i=0;i<2;i++){var b=new Mesh();units[i].GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.BakeMesh(b);Assert.IsTrue(initial[i].vertices.Zip(b.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));Object.Destroy(initial[i]);Object.Destroy(b);}
            for(int f=135;f<420;f++)foreach(var t in tracks)t.Step(1f/60);
            foreach(var t in tracks){Assert.IsTrue(t.Settled);Assert.AreEqual(tracks[0].Travel,t.Travel,.01f);Assert.Less(t.MaxRootStep,.08f);Assert.Less(t.MaxBoneDelta,30f);Debug.Log($"TFART21 {t.name} travel={t.Travel:F3} joint={t.MaxBoneDelta:F2}");}
            Assert.AreEqual(44,GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().Length);
            Debug.Log("TFART21_RUNTIME_PASS independent pattern meshes, unchanged native body bones, textile maps, LOD, modular equipment and motion.");
        }
    }
}
#endif
