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
    public sealed class Art12PlayMode
    {
        [UnityTest]
        public IEnumerator WeatheredSurfacesAreBoundAndBatchesAndActorsPreserved()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART12/TFART12_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var env=GameObject.Find("Map01_EnvironmentModules");var rs=env.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,rs.Length);Assert.AreEqual(62800,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            Assert.AreEqual(144,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));var mats=rs.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();Assert.AreEqual(31,mats.Length);
            foreach(string role in new[]{"Asphalt","Pavement","Wall","WallDark","Roof","Ground"})
            {
                var m=mats.Single(a=>a.name=="Art12_"+role);var map=m.GetTexture("_BaseMap") as Texture2D;Assert.IsNotNull(map);Assert.AreEqual(1024,map.width);Assert.Greater(map.mipmapCount,1);Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"));Assert.IsNotNull(m.GetTexture("_BumpMap"));
            }
            Assert.IsTrue(mats.Any(m=>m.name=="Real_LeafCard"&&m.IsKeywordEnabled("_ALPHATEST_ON")));
            Assert.IsTrue(mats.Any(m=>m.name=="Art11_RoofCanvas"));Assert.IsTrue(mats.Any(m=>m.name=="Art11_FadedPaint"));
            foreach(string cell in new[]{"0_1","1_0","-1_1","1_-2"})Assert.AreEqual("Art12_Cell_"+cell,rs.Single(r=>r.name=="Batch_"+cell).GetComponent<MeshFilter>().sharedMesh.name);
            var light=Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(true,false);Assert.IsTrue(light.Dusk);light.Apply(false,true);Assert.IsTrue(light.LowSpec);
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            var unit=actors.First(a=>!a.Infected);var equipment=unit.GetComponent<ArtEquipmentPreview>();var face=unit.GetComponent<FaceAccessoryPreview>();var lod=unit.GetComponent<DistanceMeshPreview>();
            Assert.IsTrue(equipment.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));lod.Evaluate(12);Assert.IsTrue(lod.IsFar);Assert.AreEqual(1,face.ActiveParts);lod.SetAllowed(false);Assert.IsFalse(lod.IsFar);
            Debug.Log("TFART12_RUNTIME static=44 triangles=62800 submeshes=144 materials=31 actors=11; all weathered albedo/normal bindings valid");
        }
    }
}
#endif
