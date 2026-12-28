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
    public sealed class Art22PlayMode
    {
        [UnityTest]
        public IEnumerator RealBakedJacketUsesSameLowGeometryRigAndMotion()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART22/TFART22_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var old=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART21/Models/MPFB_Ethan_Comparison.fbx");
            var baked=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART22/Models/MPFB_Ethan_Comparison.fbx");
            var oldJacket=old.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_ContinuousJacket");
            var newJacket=baked.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_ContinuousJacket");
            Assert.AreEqual(5400,newJacket.sharedMesh.triangles.Length/3);
            Assert.AreEqual(oldJacket.sharedMesh.triangles.Length,newJacket.sharedMesh.triangles.Length);
            Assert.IsFalse(baked.GetComponentsInChildren<MeshFilter>(true).Any(m=>m.name.Contains("HighDetail")));
            Assert.IsFalse(baked.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(m=>m.name.Contains("HighDetail")));
            var avatar=AssetDatabase.LoadAssetAtPath<Avatar>("Assets/TaskForce/Art/TFART22/Models/MPFB_GameEngine_Humanoid.asset");Assert.IsTrue(avatar!=null&&avatar.isHuman&&avatar.isValid);
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART22/Materials/Art22_JacketBaked.mat");
            foreach(var prop in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"}){var t=material.GetTexture(prop) as Texture2D;Assert.IsTrue(t!=null&&t.width==1024&&t.mipmapCount>1);}
            Assert.IsTrue(material.IsKeywordEnabled("_NORMALMAP")&&material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
            var ni=(TextureImporter)AssetImporter.GetAtPath("Assets/TaskForce/Art/TFART22/Textures/Art22_JacketBaked_Normal.png");Assert.AreEqual(TextureImporterType.NormalMap,ni.textureType);
            var units=new[]{GameObject.Find("Ethan21_Before"),GameObject.Find("Ethan22")};
            var tracks=units.Select(o=>o.GetComponent<ComparisonGaitPreview>()).ToArray();
            Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfbEthan22,tracks[1].Style);
            int tri=0;var initial=new Mesh[2];
            for(int i=0;i<2;i++)
            {
                var unit=units[i];var eq=unit.GetComponent<ArtEquipmentPreview>();var lod=unit.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");Assert.AreEqual(53,part.renderer.bones.Length);
                if(i==0)tri=part.nearMesh.triangles.Length;else Assert.AreEqual(tri,part.nearMesh.triangles.Length);
                Assert.IsTrue(eq.ApplyEquipment(null,null));Assert.IsTrue(part.renderer.enabled);Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced",null));Assert.IsTrue(unit.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood));
                Assert.AreEqual(3,lod.Parts.Count(p=>p.renderer.enabled));
                Assert.AreEqual(tracks[0].Walk.length,tracks[i].Walk.length,.001f);Assert.AreEqual(tracks[0].Jog.length,tracks[i].Jog.length,.001f);
                var pose=part.renderer.bones.Select(b=>b.position).ToArray();lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);Assert.Less(pose.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);initial[i]=new Mesh();part.renderer.BakeMesh(initial[i]);
            }
            for(int f=0;f<135;f++)foreach(var t in tracks)t.Step(1f/60);
            for(int i=0;i<2;i++){var b=new Mesh();units[i].GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.BakeMesh(b);Assert.IsTrue(initial[i].vertices.Zip(b.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));Object.Destroy(initial[i]);Object.Destroy(b);}
            for(int f=135;f<420;f++)foreach(var t in tracks)t.Step(1f/60);
            foreach(var t in tracks){Assert.IsTrue(t.Settled);Assert.AreEqual(tracks[0].Travel,t.Travel,.01f);Assert.Less(t.MaxRootStep,.08f);Assert.Less(t.MaxBoneDelta,30f);Debug.Log($"TFART22 {t.name} travel={t.Travel:F3} joint={t.MaxBoneDelta:F2}");}
            Assert.AreEqual(44,GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().Length);
            Debug.Log("TFART22_RUNTIME_PASS real baked maps, unchanged low geometry and native rig, LOD modular equipment and motion.");
        }
    }
}
#endif
