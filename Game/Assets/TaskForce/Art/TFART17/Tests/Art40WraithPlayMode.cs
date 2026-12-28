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
    public sealed class Art40WraithPlayMode
    {
        [UnityTest]
        public IEnumerator OriginalFantasyVeilHasLoopingVisualAnimationAndIndependentLod()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART40/TFART40_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var g=GameObject.Find("Wraith40");Assert.IsNotNull(g);var a=g.GetComponent<Animator>();Assert.IsFalse(a.applyRootMotion);
            var lod=g.GetComponent<DistanceMeshPreview>();Assert.AreEqual(1,lod.Parts.Length);var skin=lod.Parts[0].renderer;Assert.AreEqual(17,skin.bones.Length);Assert.AreEqual(4,skin.sharedMaterials.Length);
            Assert.AreEqual(17460,lod.Parts[0].nearMesh.triangles.Length/3);Assert.AreEqual(6421,lod.Parts[0].farMesh.triangles.Length/3);
            Assert.IsTrue(skin.sharedMaterials.All(m=>m.GetTexture("_BaseMap")!=null&&m.GetTexture("_BumpMap")!=null&&m.GetTexture("_MetallicGlossMap")!=null));
            Assert.AreEqual(13,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);Assert.IsNotNull(GameObject.Find("Carrier39"));Assert.IsNotNull(GameObject.Find("Hive_Mother_Sculpt"));Assert.IsNotNull(GameObject.Find("Ethan26"));
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(67775,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            var clip=a.runtimeAnimatorController.animationClips.Single(c=>c.name=="Ambient");var glide=a.runtimeAnimatorController.animationClips.Single(c=>c.name=="Glide");
            Assert.That(clip.length,Is.InRange(3.9f,4.1f));Assert.That(glide.length,Is.InRange(1.9f,2.1f));
            lod.Apply(false);var root=g.transform.position;glide.SampleAnimation(g,0);var first=new Mesh();skin.BakeMesh(first);
            var p0=skin.bones.Select(b=>b.position).ToArray();glide.SampleAnimation(g,glide.length*.35f);var second=new Mesh();skin.BakeMesh(second);Assert.Greater(first.vertices.Zip(second.vertices,(x,y)=>(x-y).magnitude).Max(),.1f);
            glide.SampleAnimation(g,glide.length);Assert.Less(p0.Zip(skin.bones,(x,b)=>(x-b.position).magnitude).Max(),.01f);Assert.AreEqual(root,g.transform.position);
            Object.Destroy(first);Object.Destroy(second);lod.Apply(true);Assert.AreSame(lod.Parts[0].farMesh,skin.sharedMesh);lod.Apply(false);Assert.AreSame(lod.Parts[0].nearMesh,skin.sharedMesh);
            Assert.AreEqual(0,g.GetComponentsInChildren<Collider>(true).Length);
            Debug.Log("TFART40_RUNTIME_PASS original visual fantasy veil 17 bones, 1 skin, 4 materials, two seamless visual clips, 17460/6421 triangles, prior 12 actors and scene geometry retained");
        }
    }
}
#endif
