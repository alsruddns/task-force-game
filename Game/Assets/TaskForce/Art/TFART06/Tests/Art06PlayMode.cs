#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;

namespace TaskForce.Art.RealismPreview.Tests
{
    public sealed class Art06PlayMode
    {
        [UnityTest]
        public IEnumerator ActualRealismPreviewTextureCutoutAndFootPlantWalk()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART06/TFART06_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            Assert.AreEqual(3,actors.Count(a=>a.FaceStyle==FaceAccessoryPreview.Style.Hood));
            var walkers=Object.FindObjectsByType<PreviewWalkDriver>(FindObjectsSortMode.None);
            Assert.AreEqual(11,walkers.Length);var moving=walkers.Where(w=>w.WalkEnabled).ToArray();Assert.AreEqual(2,moving.Length);
            var starts=moving.Select(w=>w.transform.position).ToArray();
            var environment=GameObject.Find("Map01_EnvironmentModules");Assert.IsNotNull(environment);
            var materials=environment.GetComponentsInChildren<MeshRenderer>().SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
            var leaf=materials.Single(m=>m.name=="Real_LeafCard");
            Assert.IsTrue(leaf.IsKeywordEnabled("_ALPHATEST_ON"));Assert.IsNotNull(leaf.GetTexture("_BaseMap"));Assert.AreEqual(0,leaf.GetFloat("_Cull"));
            Assert.GreaterOrEqual(materials.Count(m=>m.GetTexture("_BaseMap")!=null&&m.GetTexture("_BumpMap")!=null),10);
            Assert.GreaterOrEqual(materials.Count(m=>m.GetTexture("_MetallicGlossMap")!=null),6);
            yield return new WaitForSeconds(2.4f);
            for(int i=0;i<moving.Length;i++)
            {
                var w=moving[i];float travel=Vector3.Distance(w.transform.position,starts[i]);
                Assert.Greater(travel,.10f);Assert.Less(travel,1.5f);
                Assert.Greater(w.PlantSamples,3);Assert.Less(w.MaxPlantResidual,.001f);
                Debug.Log($"TFART06_WALK {w.name} travel={travel:F3}m samples={w.PlantSamples} horizontalPlantResidual={w.MaxPlantResidual:F6}m");
            }
            var light=Object.FindFirstObjectByType<VignetteLighting>();light.Apply(true);Assert.IsTrue(light.Dusk);light.Apply(false);Assert.IsFalse(light.Dusk);
            Assert.IsTrue(actors.Where(a=>!a.Infected).All(a=>a.GetComponent<FaceAccessoryPreview>().ActiveParts==1));
        }
    }
}
#endif
