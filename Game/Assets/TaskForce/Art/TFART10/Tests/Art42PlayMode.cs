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
    public sealed class Art42PlayMode
    {
        [UnityTest] public IEnumerator WeatherPresentationIsReversibleAndLowRemovesParticles()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART42/TFART42_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var weather=Object.FindFirstObjectByType<Art42WeatherPreview>();
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
            var meshes=env.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).ToArray();Assert.AreEqual(44,env.Length);Assert.AreEqual(67775,meshes.Sum(m=>m.triangles.Length/3));
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            weather.Apply(Art42WeatherPreview.Weather.Clear,false,false);float baseline=RenderSettings.fogStartDistance;Assert.IsFalse(weather.Surface.enabled);
            weather.Apply(Art42WeatherPreview.Weather.Fog,false,false);Assert.AreEqual(0,weather.Count);Assert.Less(RenderSettings.fogStartDistance,baseline);
            weather.Apply(Art42WeatherPreview.Weather.Snow,false,false);Assert.AreEqual(320,weather.Count);Assert.IsTrue(weather.Surface.enabled);
            var mesh=weather.Surface.GetComponent<MeshFilter>().sharedMesh;Assert.AreEqual(640,mesh.triangles.Length/3);
            var vertices=mesh.vertices;weather.Tick(2f);Assert.AreNotEqual(vertices[0],mesh.vertices[0]);
            weather.Apply(Art42WeatherPreview.Weather.Rain,true,false);Assert.AreEqual(420,weather.Count);Assert.AreEqual(840,mesh.triangles.Length/3);Assert.AreEqual(1,weather.Surface.sharedMaterials.Length);
            weather.Apply(Art42WeatherPreview.Weather.Rain,true,true);Assert.AreEqual(0,weather.Count);Assert.IsFalse(weather.Surface.enabled);
            Assert.AreEqual(0,weather.Surface.GetComponentsInChildren<Collider>().Length);
            weather.Apply(Art42WeatherPreview.Weather.Clear,false,false);Assert.AreEqual(baseline,RenderSettings.fogStartDistance);Assert.AreEqual(meshes,env.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).ToArray());
            Debug.Log("TFART42_RUNTIME_PASS clear/fog/snow/rain, low disables overlay, 44 static 11 actors unchanged, single unlit surface, no collision");
        }
    }
}
#endif
