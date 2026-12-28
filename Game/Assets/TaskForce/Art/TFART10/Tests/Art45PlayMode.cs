#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.LightingPreview.Tests
{
    public sealed class Art45PlayMode
    {
        [UnityTest] public IEnumerator CosmeticFeedbackHasBoundedSharedGeometryAndNoGameEffects()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART45/TFART45_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var fx=Object.FindFirstObjectByType<Art45FeedbackPreview>();Assert.IsNotNull(fx);
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,env.Length);Assert.AreEqual(67775,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);var pos=actors.Select(a=>a.transform.position).ToArray();
            fx.Apply(true,false);fx.Tick(1.1f);CollectionAssert.AreEqual(new[]{90,128,148,134},fx.TriangleCounts);
            Assert.AreEqual(1,fx.Layers.Select(r=>r.sharedMaterial).Distinct().Count());Assert.AreEqual(4,fx.Layers.Count(r=>r.enabled));
            var mesh=fx.Layers[0].GetComponent<MeshFilter>().sharedMesh;var pt=mesh.vertices[0];fx.Tick(.3f);Assert.AreNotEqual(pt,mesh.vertices[0]);
            fx.Apply(true,true);fx.Tick(1.1f);CollectionAssert.AreEqual(new[]{48,72,48,38},fx.TriangleCounts);
            Assert.AreSame(mesh,fx.Layers[0].GetComponent<MeshFilter>().sharedMesh);
            Assert.AreEqual(0,fx.GetComponentsInChildren<Collider>(true).Length);Assert.AreEqual(0,fx.GetComponentsInChildren<Light>(true).Length);
            fx.Apply(false,true);Assert.AreEqual(0,fx.Layers.Count(r=>r.enabled));Assert.AreEqual(0,fx.TriangleCounts.Sum());CollectionAssert.AreEqual(pos,actors.Select(a=>a.transform.position).ToArray());
            Debug.Log("TFART45_RUNTIME_PASS 4 pure feedback surfaces 500/206 triangles, 1 shared material, hide 0, 44 static/11 actors unchanged");
        }
    }
}
#endif
