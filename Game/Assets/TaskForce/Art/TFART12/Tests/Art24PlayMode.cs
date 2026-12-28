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
    public sealed class Art24PlayMode
    {
        [UnityTest]
        public IEnumerator VehicleAndVegetationMeshesPreserveBatchedPreview()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART24/TFART24_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var env=GameObject.Find("Map01_EnvironmentModules");var rs=env.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,rs.Length);Assert.AreEqual(67506,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));Assert.AreEqual(167,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
            var mats=rs.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();Assert.AreEqual(39,mats.Length);
            foreach(string role in new[]{"SlatePaint","FadedOchre"})
            {
                var m=mats.Single(a=>a.name=="Art24_"+role);
                foreach(string key in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})
                {var t=m.GetTexture(key) as Texture2D;Assert.IsNotNull(t);Assert.AreEqual(1024,t.width);Assert.Greater(t.mipmapCount,1);}
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"));Assert.IsTrue(m.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
            }
            foreach(string role in new[]{"MatureLeaves","AutumnLeaves"}){var m=mats.Single(a=>a.name=="Art24_"+role);Assert.IsTrue(m.IsKeywordEnabled("_ALPHATEST_ON"));Assert.IsNotNull(m.GetTexture("_BaseMap"));}
            foreach(var r in rs.Where(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Art24_Cell_")))
            {
                var m=r.GetComponent<MeshFilter>().sharedMesh;Assert.AreEqual(m.subMeshCount,r.sharedMaterials.Length);
                for(int i=0;i<m.subMeshCount;i++)Assert.Greater(m.GetIndexCount(i),0,"batch material index may shift on empty submesh");
            }
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            var light=Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(true,false);Assert.IsTrue(light.Dusk);light.Apply(false,true);Assert.IsTrue(light.LowSpec);
            var actor=actors.First(a=>!a.Infected);var gear=actor.GetComponent<ArtEquipmentPreview>();var face=actor.GetComponent<FaceAccessoryPreview>();var lod=actor.GetComponent<DistanceMeshPreview>();
            Assert.IsTrue(gear.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));lod.Evaluate(12);Assert.IsTrue(lod.IsFar);lod.SetAllowed(false);Assert.IsFalse(lod.IsFar);
            Debug.Log("TFART24_RUNTIME static=44 tris=67506 submeshes=167 materials=39 actors=11; material order and maps, foliage cutout, gear/LOD and lighting valid");
        }
    }
}
#endif
