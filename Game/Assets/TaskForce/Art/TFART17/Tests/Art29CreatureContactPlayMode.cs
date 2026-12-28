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
namespace TaskForce.Art.CompareBodies.Tests
{
    public sealed class Art29CreatureContactPlayMode
    {
        [UnityTest]
        public IEnumerator ContactClipsAnimateExistingCreatureModelsAndPreserveLod()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART29/TFART29_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            foreach(var spec in new[]{(name:"Mutant_Hound",bones:17,near:11096,far:5816,cycle:1.6f),(name:"Hive_Mother_Sculpt",bones:23,near:17232,far:7578,cycle:2f)})
            {
                var g=GameObject.Find(spec.name);var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var p=lod.Parts.Single();Assert.AreEqual(spec.bones,p.renderer.bones.Length);Assert.AreEqual(spec.near,p.nearMesh.triangles.Length/3);Assert.AreEqual(spec.far,p.farMesh.triangles.Length/3);
                Assert.IsTrue(AssetDatabase.GetAssetPath(p.nearMesh).Contains("TFART27")||AssetDatabase.GetAssetPath(p.nearMesh).Contains("TFART28"));
                var clips=g.GetComponent<Animator>().runtimeAnimatorController.animationClips;
                var walk=clips.Single(c=>c.name.EndsWith("Walk"));var idle=clips.Single(c=>c.name.EndsWith("Ambient"));
                Assert.AreEqual(spec.cycle,walk.length,.08f);Assert.Greater(idle.length,3f);
                var mesh=new Mesh();walk.SampleAnimation(g,0);p.renderer.BakeMesh(mesh);var start=mesh.vertices;
                walk.SampleAnimation(g,walk.length*.25f);p.renderer.BakeMesh(mesh);var next=mesh.vertices;Assert.Greater(start.Zip(next,(a,b)=>(a-b).magnitude).Max(),.05f);
                Assert.IsTrue(next.All(v=>!float.IsNaN(v.x)&&!float.IsNaN(v.y)&&!float.IsNaN(v.z)));
                walk.SampleAnimation(g,walk.length);p.renderer.BakeMesh(mesh);var end=mesh.vertices;
                Assert.Less(start.Zip(end,(a,b)=>(a-b).magnitude).Max(),.02f);
                lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(p.farMesh,p.renderer.sharedMesh);lod.SetAllowed(false);Assert.AreSame(p.nearMesh,p.renderer.sharedMesh);
                Object.Destroy(mesh);
            }
            Debug.Log("TFART29_RUNTIME_PASS original skins/LOD, original creature bones, bound walk and idle, closed animation loop");
        }
    }
}
#endif
