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
    public sealed class Art26PlayMode
    {
        [UnityTest]
        public IEnumerator OriginalHeadAndBootCosmeticsPreserveIndependentSlotsAndMotion()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART26/TFART26_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(67506,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            var units=new[]{GameObject.Find("Ethan26"),GameObject.Find("Claire26")};var tracks=units.Select(o=>o.GetComponent<ComparisonGaitPreview>()).ToArray();
            Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfbEthan26,tracks[0].Style);Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfbClaire26,tracks[1].Style);
            var initial=new Mesh[2];var bases=new SkinnedMeshRenderer[2];
            for(int i=0;i<2;i++)
            {
                string who=i==0?"Ethan":"Claire";
                var raw=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART26/Models/MPFB_"+who+"_Comparison.fbx");
                var source=raw.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach(string n in new[]{"Face_Hood","Face_Goggles","Base_FittedBoot_l","Base_FittedBoot_r","Base_BootDetail_l","Base_BootDetail_r","Light_HelmetArt26","Heavy_HelmetArt26","Base_ContinuousJacket"})Assert.IsTrue(source.Any(s=>s.name==n),n);
                Assert.IsFalse(source.Any(s=>s.name.StartsWith("HighDetail_")));
                Assert.AreEqual(3072,source.Single(s=>s.name=="Face_Hood").sharedMesh.triangles.Length/3);
                var avatar=AssetDatabase.LoadAssetAtPath<Avatar>("Assets/TaskForce/Art/TFART26/Models/MPFB_GameEngine_Humanoid_"+who+".asset");Assert.IsTrue(avatar!=null&&avatar.isHuman&&avatar.isValid);
                var eq=units[i].GetComponent<ArtEquipmentPreview>();var face=units[i].GetComponent<FaceAccessoryPreview>();var lod=units[i].GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");bases[i]=part.renderer;Assert.AreEqual(53,part.renderer.bones.Length);Assert.IsTrue(eq.ApplyEquipment(null,null));Assert.IsTrue(part.renderer.enabled);
                Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.None));Assert.AreEqual(0,face.ActiveParts);
                Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Goggles));Assert.AreEqual(1,face.ActiveParts);
                Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));Assert.AreEqual(1,face.ActiveParts);
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced",null));
                Assert.AreEqual(3,lod.Parts.Count(p=>p.renderer.enabled));
                int near=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.nearMesh.triangles.Length/3);int far=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.farMesh.triangles.Length/3);
                Assert.AreEqual(i==0?20426:21665,near);Assert.AreEqual(i==0?9733:10950,far);
                Assert.IsTrue(lod.Parts.Single(p=>p.renderer.name=="Face_Hood").renderer.sharedMaterials.Any(m=>m.name=="Art26_Lens"));
                Assert.IsTrue(part.renderer.sharedMaterials.Any(m=>m.name=="Art26_BootLace"));
                var pose=part.renderer.bones.Select(b=>b.position).ToArray();lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);Assert.Less(pose.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);initial[i]=new Mesh();part.renderer.BakeMesh(initial[i]);
            }
            foreach(string role in new[]{"HoodEthan","HoodClaire","CapEthan","CapClaire","BootUpper","BootLace","Lens"})
            {var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART26/Materials/Art26_"+role+".mat");Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"));foreach(string key in new[]{"_BaseMap","_BumpMap"}){var t=m.GetTexture(key) as Texture2D;Assert.IsTrue(t!=null&&t.width>=512&&t.mipmapCount>1);}}
            Assert.AreEqual(tracks[0].Walk.length,tracks[1].Walk.length,.001f);Assert.AreEqual(tracks[0].Jog.length,tracks[1].Jog.length,.001f);
            for(int f=0;f<260;f++)foreach(var t in tracks)t.Step(1f/60);
            for(int i=0;i<2;i++){var mesh=new Mesh();bases[i].BakeMesh(mesh);Assert.IsTrue(initial[i].vertices.Zip(mesh.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));Assert.IsTrue(mesh.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)));Object.Destroy(mesh);Object.Destroy(initial[i]);}
            for(int f=260;f<420;f++)foreach(var t in tracks)t.Step(1f/60);
            foreach(var t in tracks){Assert.IsTrue(t.Settled);Assert.AreEqual(tracks[0].Travel,t.Travel,.01f);Assert.Less(t.MaxRootStep,.08f);Assert.Less(t.MaxBoneDelta,30f);}
            Debug.Log("TFART26_RUNTIME_PASS original cosmetic head and boots; independent hood/goggles/none and armor, 53 bones, material maps, exact LOD budgets and ordinary native locomotion.");
        }
    }
}
#endif
