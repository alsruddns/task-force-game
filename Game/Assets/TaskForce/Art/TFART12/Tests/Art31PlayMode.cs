#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.SurfacePolish.Tests
{
    public sealed class Art31PlayMode
    {
        [UnityTest]
        public IEnumerator HarborModulesUseExistingSpatialBatchesAndLowCostWater()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART31/TFART31_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var env=GameObject.Find("Map01_EnvironmentModules");
            var rs=env.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,rs.Length);
            Assert.Less(rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),73111*1.12f);
            var water=rs.SelectMany(r=>r.sharedMaterials).Single(m=>m.name=="Art31_HarborWater");
            Assert.IsTrue(water.IsKeywordEnabled("_NORMALMAP"));
            Assert.AreEqual(512,water.GetTexture("_BaseMap").width);
            Assert.AreEqual(512,water.GetTexture("_BumpMap").width);
            Assert.AreEqual(0,water.GetFloat("_Surface"));
            Assert.IsTrue(rs.SelectMany(r=>r.sharedMaterials).Any(m=>m.name=="Art31_FadedCrane"));
            Assert.IsTrue(rs.SelectMany(r=>r.sharedMaterials).Any(m=>m.name=="Art30_ClinicPlaster"));
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(53,GameObject.Find("Ethan26").GetComponent<DistanceMeshPreview>().Parts.First().renderer.bones.Length);
            Assert.AreEqual(23,GameObject.Find("Hive_Mother_Sculpt").GetComponent<DistanceMeshPreview>().Parts.Single().renderer.bones.Length);
            Debug.Log("TFART31_RUNTIME_PASS harbor textures, static budget, clinic and prior actors preserved");
        }
    }
}
#endif
