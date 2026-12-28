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
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.LightingPreview.Tests
{
    public sealed class Art10PlayMode
    {
        [UnityTest]
        public IEnumerator ActualLightingProfilesRetainArtGeometryAndSwitchIndependently()
        {
            var prior=QualitySettings.renderPipeline;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART10/TFART10_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var lighting=Object.FindFirstObjectByType<ArtLightingPreset>();Assert.IsNotNull(lighting);
            var standard=QualitySettings.renderPipeline as UniversalRenderPipelineAsset;Assert.IsNotNull(standard);
            Assert.AreEqual(115,standard.shadowDistance);Assert.AreEqual(2048,standard.mainLightShadowmapResolution);Assert.AreEqual(2,standard.shadowCascadeCount);
            Assert.AreEqual(AmbientMode.Trilight,RenderSettings.ambientMode);Assert.AreEqual(125f,RenderSettings.fogStartDistance);
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            var staticR=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,staticR.Length);
            Assert.AreEqual(61958,staticR.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            var lods=Object.FindObjectsByType<DistanceMeshPreview>(FindObjectsSortMode.None);Assert.AreEqual(11,lods.Length);
            foreach(var a in lods){a.SetAllowed(false);Assert.IsFalse(a.IsFar);}
            var skins=actors.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>()).Where(r=>r.enabled).ToArray();
            Assert.AreEqual(29,skins.Length);Assert.AreEqual(170283,skins.Sum(s=>s.sharedMesh.triangles.Length/3));
            lighting.Apply(true,false);Assert.IsTrue(lighting.Dusk);Assert.AreEqual(102,RenderSettings.fogStartDistance);Assert.AreEqual(6,Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l=>l.type==LightType.Point&&l.enabled));
            lighting.Apply(false,true);Assert.IsTrue(lighting.LowSpec);var low=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;Assert.AreEqual(1024,low.mainLightShadowmapResolution);Assert.IsFalse(low.supportsSoftShadows);
            Assert.AreEqual(0,Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l=>l.type==LightType.Point&&l.enabled));
            Assert.AreEqual(2,Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l=>l.type==LightType.Directional&&l.enabled));
            var unit=actors.First(a=>!a.Infected);var eq=unit.GetComponent<ArtEquipmentPreview>();var face=unit.GetComponent<FaceAccessoryPreview>();var lod=unit.GetComponent<DistanceMeshPreview>();
            Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));lod.SetAllowed(true);lod.Evaluate(12);Assert.IsTrue(lod.IsFar);
            lighting.Apply(false,false);Assert.IsTrue(lod.IsFar);Assert.AreEqual(1,face.ActiveParts);Assert.Greater(eq.VisibleParts("Heavy"),0);
            lighting.RestorePipeline();Assert.AreSame(prior,QualitySettings.renderPipeline);
            Debug.Log("TFART10_RUNTIME actors=11 static=44 skins=29 staticTriangles=61958 skinTriangles=170283 shadowProfileRestore=true");
        }
    }
}
#endif
