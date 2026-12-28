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
    public sealed class Art19PlayMode
    {
        [UnityTest]
        public IEnumerator DistinctNativePilotsPreserveGearSkinAndMatchedOrdinaryMotion()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART19/TFART19_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var avatar=AssetDatabase.LoadAssetAtPath<Avatar>("Assets/TaskForce/Art/TFART19/Models/MPFB_GameEngine_Humanoid.asset");
            Assert.IsNotNull(avatar);Assert.IsTrue(avatar.isHuman&&avatar.isValid);
            var pair=new[]{GameObject.Find("Compare_Ethan"),GameObject.Find("Compare_Claire")};
            var tracks=pair.Select(g=>g.GetComponent<ComparisonGaitPreview>()).ToArray();
            Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfb,tracks[0].Style);
            Assert.AreEqual(ComparisonGaitPreview.Variant.MocapMpfbClaire,tracks[1].Style);
            Assert.AreEqual(tracks[0].Walk.length,tracks[1].Walk.length,.001f);
            Assert.AreEqual(tracks[0].Jog.length,tracks[1].Jog.length,.001f);
            var initial=new Mesh[2];
            for(int i=0;i<2;i++)
            {
                var unit=pair[i];var lod=unit.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");Assert.AreEqual(53,part.renderer.bones.Length);
                Assert.AreEqual(3,lod.Parts.Count(p=>p.renderer.enabled));
                Assert.IsTrue(unit.GetComponent<ArtEquipmentPreview>().ApplyEquipment("visual.armor.reinforced",null));
                Assert.IsTrue(unit.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood));
                var before=part.renderer.bones.Select(b=>b.position).ToArray();
                lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);
                Assert.Less(before.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                initial[i]=new Mesh();part.renderer.BakeMesh(initial[i]);
            }
            var femaleMats=pair[1].GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.enabled).SelectMany(r=>r.sharedMaterials).Distinct().Select(m=>m.name).ToArray();
            Assert.IsTrue(femaleMats.Any(m=>m.Contains("MedicalTeal")));Assert.IsTrue(femaleMats.Any(m=>m.Contains("Slate")));
            // Native bone locations differ; Claire is not a scaled duplicate of Ethan.
            var e=pair[0].GetComponentsInChildren<Transform>(true).Single(t=>t.name=="thigh_l");
            var c=pair[1].GetComponentsInChildren<Transform>(true).Single(t=>t.name=="thigh_l");
            Assert.AreNotEqual(e.localPosition,c.localPosition);
            for(int f=0;f<135;f++)foreach(var unit in tracks)unit.Step(1f/60);
            for(int i=0;i<2;i++)
            {
                var mesh=new Mesh();pair[i].GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.BakeMesh(mesh);
                Assert.IsTrue(initial[i].vertices.Zip(mesh.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));
                Object.Destroy(initial[i]);Object.Destroy(mesh);
            }
            for(int f=135;f<420;f++)foreach(var unit in tracks)unit.Step(1f/60);
            foreach(var unit in tracks)
            {
                Assert.IsTrue(unit.Settled);Assert.Greater(unit.Travel,8f);Assert.Less(unit.Travel,9f);
                Assert.Less(unit.MaxBoneDelta,30f);Assert.Less(unit.MaxRootStep,.08f);
                Assert.AreEqual(tracks[0].Travel,unit.Travel,.01f);
                Debug.Log($"TFART19 {unit.name} travel={unit.Travel:F3} root={unit.MaxRootStep:F4} joint={unit.MaxBoneDelta:F2}");
            }
            Assert.AreEqual(44,GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().Length);
            Debug.Log("TFART19_RUNTIME_PASS two distinct native rigs, palette, actual deformation, LOD and matching gait");
        }
    }
}
#endif
