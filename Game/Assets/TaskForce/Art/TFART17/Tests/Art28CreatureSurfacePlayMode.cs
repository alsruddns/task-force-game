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
namespace TaskForce.Art.CompareBodies.Tests
{
    public sealed class Art28CreatureSurfacePlayMode
    {
        [UnityTest]
        public IEnumerator SculptBakesUseOriginalTriangleBudgetAndAnimatedLod()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART28/TFART28_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(GameObject.Find("Mutant_Hound"));
            Assert.IsNotNull(GameObject.Find("Ethan26"));
            var g=GameObject.Find("Hive_Mother_Sculpt");
            Assert.IsTrue(g.GetComponent<VignetteActor>().Infected);
            var lod=g.GetComponent<DistanceMeshPreview>();
            lod.SetAllowed(false);Assert.AreEqual(1,lod.Parts.Length);
            var part=lod.Parts[0];
            Assert.AreEqual(23,part.renderer.bones.Length);
            Assert.AreEqual(17232,part.nearMesh.triangles.Length/3);
            Assert.AreEqual(3,part.renderer.sharedMaterials.Length);
            var sculpt=part.renderer.sharedMaterials.Where(m=>m.name.StartsWith("Hive28_")).ToArray();
            Assert.AreEqual(2,sculpt.Length);
            foreach(var m in sculpt)
            {
                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP"));
                Assert.IsTrue(m.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
                Assert.AreEqual(2048,m.GetTexture("_BaseMap").width);
                Assert.AreEqual(2048,m.GetTexture("_BumpMap").width);
                Assert.AreEqual(2048,m.GetTexture("_MetallicGlossMap").width);
            }
            Assert.Less(part.farMesh.triangles.Length,part.nearMesh.triangles.Length*.90f);
            lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);
            lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
            var anim=g.GetComponent<Animator>();var a=anim.runtimeAnimatorController.animationClips.Single(c=>c.name=="Ambient");var b=anim.runtimeAnimatorController.animationClips.Single(c=>c.name=="Walk");
            var mesh=new Mesh();a.SampleAnimation(g,0);part.renderer.BakeMesh(mesh);var v=mesh.vertices;
            b.SampleAnimation(g,b.length*.24f);part.renderer.BakeMesh(mesh);
            var next=mesh.vertices;Assert.Greater(v.Zip(next,(x,y)=>(x-y).magnitude).Max(),.005f);
            Assert.IsTrue(next.All(p=>!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)));
            Object.Destroy(mesh);
            Debug.Log("TFART28_RUNTIME_PASS original 23 bones, 17232 near tris, UV bake maps, far/near switching, animated deformation");
        }
    }
}
#endif
