#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.LightingPreview.Tests
{
    public sealed class Art36PlayMode
    {
        [UnityTest]
        public IEnumerator RevisedArtLookReusesGeometryAndMaterialSlotsAndRestoresPipeline()
        {
            var priorPipeline=QualitySettings.renderPipeline;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART36/TFART36_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var look=Object.FindFirstObjectByType<Art36LookPreview>();Assert.IsNotNull(look);var camera=Object.FindFirstObjectByType<Camera>();var grade=GameObject.Find("ART36 Scene Grade").GetComponent<Volume>();
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            Assert.AreEqual(9,actors.Count(a=>!a.Infected));Assert.AreEqual(2,actors.Count(a=>a.Infected));
            var staticRenderers=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,staticRenderers.Length);Assert.AreEqual(67775,staticRenderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));Assert.AreEqual(192,staticRenderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
            var meshes=staticRenderers.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).ToArray();var points=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type==LightType.Point).ToArray();Assert.AreEqual(6,points.Length);
            var lod=actors.Select(a=>a.GetComponent<DistanceMeshPreview>()).ToArray();foreach(var l in lod)l.SetAllowed(false);
            var skins=actors.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled).ToArray();var near=skins.Select(s=>s.sharedMesh).ToArray();int nearTris=near.Sum(m=>m.triangles.Length/3);
            look.Apply(false,false,false);Assert.IsFalse(grade.enabled);foreach(var p in look.Patches)Assert.AreEqual(p.original,p.renderer.sharedMaterials);Assert.AreEqual(48,staticRenderers.SelectMany(r=>r.sharedMaterials).Distinct().Count());
            look.Apply(true,false,false);Assert.IsTrue(look.Revised);Assert.IsTrue(grade.enabled);Assert.IsTrue(camera.GetUniversalAdditionalCameraData().renderPostProcessing);Assert.AreEqual(48,staticRenderers.SelectMany(r=>r.sharedMaterials).Distinct().Count());
            int definitions=look.Patches.SelectMany(p=>p.revised.Zip(p.original,(a,b)=>(a,b))).Where(x=>x.a!=x.b).Select(x=>x.a).Distinct().Count();Assert.AreEqual(13,definitions);
            var asphalt=staticRenderers.SelectMany(r=>r.sharedMaterials).First(m=>m.name=="Look36_Art23_Asphalt");Assert.IsNotNull(asphalt.GetTexture("_DetailAlbedoMap"));Assert.IsNotNull(asphalt.GetTexture("_DetailNormalMap"));Assert.IsTrue(asphalt.IsKeywordEnabled("_DETAIL_MULX2"));Assert.AreEqual(.26f,asphalt.GetFloat("_Smoothness"));
            look.Apply(true,true,false);Assert.IsTrue(look.Night);Assert.AreEqual(6,points.Count(l=>l.enabled));Assert.AreEqual("NightGrade",grade.sharedProfile.name);Assert.AreEqual(115,((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).shadowDistance);
            foreach(var l in lod){l.SetAllowed(true);l.Apply(true);Assert.IsTrue(l.IsFar);}
            look.Apply(true,true,true);Assert.IsTrue(look.Cheap);Assert.IsFalse(grade.enabled);Assert.IsFalse(camera.GetUniversalAdditionalCameraData().renderPostProcessing);Assert.AreEqual(1024,((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).mainLightShadowmapResolution);
            foreach(var p in look.Patches)Assert.AreEqual(p.original,p.renderer.sharedMaterials);foreach(var l in lod){Assert.IsTrue(l.IsFar);l.Apply(false);}
            Assert.AreEqual(near,skins.Select(s=>s.sharedMesh).ToArray());Assert.AreEqual(meshes,staticRenderers.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).ToArray());
            look.Restore();Assert.AreSame(priorPipeline,QualitySettings.renderPipeline);Assert.IsFalse(grade.enabled);
            Debug.Log($"TFART36_RUNTIME_PASS 11 actors 44 static/67775tris/192sub/48material; {skins.Length} skinned renderers, {nearTris} near triangles unchanged; 13 alternate definitions, 6 lights; low-spec reverses detail grade and restores pipeline");
        }
    }
}
#endif
