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
namespace TaskForce.Art.SurfacePolish.Tests
{
    public sealed class Art30PlayMode
    {
        [UnityTest]
        public IEnumerator ClinicAndCivilianModulesKeepSpatialBatchAndExistingActors()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART30/TFART30_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var env=GameObject.Find("Map01_EnvironmentModules");
            var renderers=env.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,renderers.Length);
            Assert.Less(renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),67506*1.12f);
            var c=renderers.Single(r=>r.name=="Batch_1_1");
            Assert.IsTrue(c.sharedMaterials.Any(m=>m.name=="Art30_ClinicPlaster"));
            Assert.IsTrue(c.sharedMaterials.Any(m=>m.name=="Art30_WeatheredTeal"));
            Assert.IsTrue(renderers.SelectMany(r=>r.sharedMaterials).Any(m=>m.name=="Art30_SignInk"));
            Assert.IsTrue(c.bounds.max.y>8);
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var ethan=GameObject.Find("Ethan26");var claire=GameObject.Find("Claire26");
            Assert.AreEqual(53,ethan.GetComponent<DistanceMeshPreview>().Parts.First().renderer.bones.Length);
            Assert.AreEqual(53,claire.GetComponent<DistanceMeshPreview>().Parts.First().renderer.bones.Length);
            var hive=GameObject.Find("Hive_Mother_Sculpt");Assert.AreEqual(23,hive.GetComponent<DistanceMeshPreview>().Parts.Single().renderer.bones.Length);
            Assert.IsTrue(hive.GetComponent<Animator>().runtimeAnimatorController.animationClips.Any(x=>x.name.EndsWith("Walk")));
            Assert.IsTrue(env.GetComponentsInChildren<MeshFilter>().All(f=>f.sharedMesh!=null));
            Debug.Log("TFART30_RUNTIME_PASS clinic module material/geometry, spatial batch and previous actors");
        }
    }
}
#endif
