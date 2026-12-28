#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.CompareBodies.Tests
{
    public sealed class Art39CarrierPlayMode
    {
        [UnityTest]
        public IEnumerator OriginalCarrierHasIndependentVisibleRigAndReducedMesh()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART39/TFART39_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var g=GameObject.Find("Carrier39");Assert.IsNotNull(g);var a=g.GetComponent<Animator>();Assert.IsFalse(a.applyRootMotion);
            var lod=g.GetComponent<DistanceMeshPreview>();Assert.AreEqual(1,lod.Parts.Length);var skin=lod.Parts[0].renderer;Assert.AreEqual(16,skin.bones.Length);Assert.AreEqual(4,skin.sharedMaterials.Length);
            Assert.AreEqual(16936,lod.Parts[0].nearMesh.triangles.Length/3);Assert.AreEqual(8161,lod.Parts[0].farMesh.triangles.Length/3);
            Assert.AreEqual(12,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);Assert.IsNotNull(GameObject.Find("Hive_Mother_Sculpt"));Assert.IsNotNull(GameObject.Find("Mutant_Hound"));Assert.IsNotNull(GameObject.Find("Ethan26"));
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(67775,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            lod.Apply(false);var clip=a.runtimeAnimatorController.animationClips.Single(c=>c.name=="Ambient");var walk=a.runtimeAnimatorController.animationClips.Single(c=>c.name=="Walk");
            var root=g.transform.position;clip.SampleAnimation(g,0);var first=new Mesh();skin.BakeMesh(first);walk.SampleAnimation(g,walk.length*.34f);var second=new Mesh();skin.BakeMesh(second);
            Assert.AreEqual(root,g.transform.position);Assert.Greater(first.vertices.Zip(second.vertices,(x,y)=>(x-y).magnitude).Max(),.05f);Object.Destroy(first);Object.Destroy(second);
            lod.Apply(true);Assert.AreSame(lod.Parts[0].farMesh,skin.sharedMesh);lod.Apply(false);Assert.AreSame(lod.Parts[0].nearMesh,skin.sharedMesh);
            Assert.AreEqual(0,g.GetComponentsInChildren<Collider>(true).Length);
            Debug.Log("TFART39_RUNTIME_PASS original visual Carrier 16 bones, 1 skin, 4 materials, both animation clips, 16936/8161 triangles, original 11 actors and scene geometry retained");
        }
    }
}
#endif
