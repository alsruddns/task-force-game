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
    public sealed class Art25PlayMode
    {
        [UnityTest]
        public IEnumerator ClaireIndependentWardrobePreservesNativeRigAndPresentation()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART25/TFART25_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(67506,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            var raw=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART25/Models/MPFB_Claire_Comparison.fbx");
            var source=raw.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach(string n in new[]{"Base_ContinuousJacket","Base_OriginalTrouser_l","Base_OriginalTrouser_r","Base_MedicalPouch","Base_MedicalMark","Light_MedicalPouch","Heavy_MedicalPouch","Base_MedicalSleeveBand_l","Base_MedicalSleeveBand_r"})Assert.IsTrue(source.Any(s=>s.name==n),n);
            Assert.AreEqual(5400,source.Single(s=>s.name=="Base_ContinuousJacket").sharedMesh.triangles.Length/3);
            var avatar=AssetDatabase.LoadAssetAtPath<Avatar>("Assets/TaskForce/Art/TFART25/Models/MPFB_GameEngine_Humanoid.asset");Assert.IsTrue(avatar!=null&&avatar.isHuman&&avatar.isValid);
            foreach(string role in new[]{"Jacket","Trousers","MedicalTeal","MedicalIvory"})
            {var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART25/Materials/Art25_"+role+".mat");Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"));foreach(string key in new[]{"_BaseMap","_BumpMap"}){var t=m.GetTexture(key) as Texture2D;Assert.IsTrue(t!=null&&t.width==1024&&t.mipmapCount>1);}}
            var units=new[]{GameObject.Find("Claire25"),GameObject.Find("Ethan22")};var tracks=units.Select(o=>o.GetComponent<ComparisonGaitPreview>()).ToArray();
            Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfbClaire25,tracks[0].Style);
            var initial=new Mesh[2];var bases=new SkinnedMeshRenderer[2];
            for(int i=0;i<2;i++)
            {
                var eq=units[i].GetComponent<ArtEquipmentPreview>();var lod=units[i].GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");bases[i]=part.renderer;Assert.AreEqual(53,part.renderer.bones.Length);
                Assert.IsTrue(eq.ApplyEquipment(null,null));Assert.IsTrue(part.renderer.enabled);
                if(i==0)Assert.IsTrue(part.renderer.sharedMaterials.Any(m=>m.name=="Art25_MedicalTeal"));
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced",null));
                var face=units[i].GetComponent<FaceAccessoryPreview>();Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));Assert.AreEqual(3,lod.Parts.Count(p=>p.renderer.enabled));
                Assert.AreEqual(tracks[0].Walk.length,tracks[i].Walk.length,.001f);Assert.AreEqual(tracks[0].Jog.length,tracks[i].Jog.length,.001f);
                var pose=part.renderer.bones.Select(b=>b.position).ToArray();lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);Assert.Less(pose.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);initial[i]=new Mesh();part.renderer.BakeMesh(initial[i]);
            }
            for(int f=0;f<260;f++)foreach(var t in tracks)t.Step(1f/60);
            for(int i=0;i<2;i++){var mesh=new Mesh();bases[i].BakeMesh(mesh);Assert.IsTrue(initial[i].vertices.Zip(mesh.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));Assert.IsTrue(mesh.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)));Object.Destroy(mesh);Object.Destroy(initial[i]);}
            for(int f=260;f<420;f++)foreach(var t in tracks)t.Step(1f/60);
            foreach(var t in tracks){Assert.IsTrue(t.Settled);Assert.AreEqual(tracks[0].Travel,t.Travel,.01f);Assert.Less(t.MaxRootStep,.08f);Assert.Less(t.MaxBoneDelta,30f);}
            Debug.Log("TFART25_RUNTIME_PASS independent Claire cloth and medical groups, 53 bones, valid avatar, texture, LOD, equipment, native ordinary motion and ART24 environment.");
        }
    }
}
#endif
