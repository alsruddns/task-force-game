#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.SurfacePolish.Tests
{
    public sealed class Art23PlayMode
    {
        [UnityTest]
        public IEnumerator UrbanMaterialsAndArchitecturePreservePreviewContract()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART23/TFART23_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var env=GameObject.Find("Map01_EnvironmentModules");var rs=env.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,rs.Length);Assert.AreEqual(64396,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));Assert.AreEqual(152,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
            var mats=rs.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();Assert.AreEqual(34,mats.Length);
            foreach(string role in new[]{"Asphalt","Paving","Facade","FacadeDark","Brick"})
            {
                var m=mats.Single(a=>a.name=="Art23_"+role);
                foreach(string key in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})
                {var t=m.GetTexture(key) as Texture2D;Assert.IsNotNull(t);Assert.AreEqual(2048,t.width);Assert.Greater(t.mipmapCount,1);}
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"));Assert.IsTrue(m.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
            }
            foreach(string cell in new[]{"1_-2","0_1","1_0","0_-1"})Assert.AreEqual("Art23_Cell_"+cell,rs.Single(r=>r.name=="Batch_"+cell).GetComponent<MeshFilter>().sharedMesh.name);
            Assert.IsTrue(mats.Any(m=>m.name=="Real_LeafCard"&&m.IsKeywordEnabled("_ALPHATEST_ON")));
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            var light=Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(true,false);Assert.IsTrue(light.Dusk);light.Apply(false,true);Assert.IsTrue(light.LowSpec);
            var actor=actors.First(a=>!a.Infected);var gear=actor.GetComponent<ArtEquipmentPreview>();var face=actor.GetComponent<FaceAccessoryPreview>();var lod=actor.GetComponent<DistanceMeshPreview>();
            Assert.IsTrue(gear.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));lod.Evaluate(12);Assert.IsTrue(lod.IsFar);lod.SetAllowed(false);Assert.IsFalse(lod.IsFar);
            Debug.Log("TFART23_RUNTIME static=44 tris=64396 submeshes=152 materials=34 actors=11; PBR texture binding, equipment, LOD and lighting valid");
        }
    }
}
#endif
