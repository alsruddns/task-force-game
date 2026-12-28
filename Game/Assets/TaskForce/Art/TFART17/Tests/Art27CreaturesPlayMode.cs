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
    public sealed class Art27CreaturesPlayMode
    {
        [UnityTest]
        public IEnumerator OriginalCreatureSilhouettesUseAnimatedMergedSkinsAndHeightAwareLod()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART27/TFART27_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Assert.AreEqual(11,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);
            var units=new[]{GameObject.Find("Mutant_Hound"),GameObject.Find("Hive_Mother")};
            Assert.AreEqual(44,GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().Length);
            var heights=new float[2];
            for(int i=0;i<2;i++)
            {
                var g=units[i];Assert.IsTrue(g.GetComponent<VignetteActor>().Infected);
                var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);Assert.AreEqual(1,lod.Parts.Length);
                Assert.AreEqual((i==0?1.54f:3.94f)*Mathf.Abs(g.transform.lossyScale.y),lod.ProjectedHeight,.001f);
                var part=lod.Parts[0];Assert.AreEqual(i==0?17:23,part.renderer.bones.Length);
                Assert.Less(part.farMesh.triangles.Length,part.nearMesh.triangles.Length*.9f);
                Assert.IsTrue(part.renderer.sharedMaterials.All(m=>m.GetTexture("_BaseMap")!=null&&m.GetTexture("_BumpMap")!=null&&m.IsKeywordEnabled("_NORMALMAP")));
                var before=part.renderer.bones.Select(b=>b.position).ToArray();
                lod.SetAllowed(true);lod.Evaluate(12);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);
                Assert.Less(before.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                var clip=g.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Ambient");
                Assert.Greater(clip.length,3f);clip.SampleAnimation(g,0);
                var a=new Mesh();var bmesh=new Mesh();part.renderer.BakeMesh(a);
                var world=a.vertices.Select(v=>part.renderer.transform.TransformPoint(v)).ToArray();heights[i]=world.Max(v=>v.y)-world.Min(v=>v.y);
                var walk=g.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Walk");Assert.Greater(walk.length,1f);walk.SampleAnimation(g,walk.length*.24f);part.renderer.BakeMesh(bmesh);
                float motion=a.vertices.Zip(bmesh.vertices,(x,y)=>(x-y).magnitude).Max();
                Assert.Greater(motion,.005f);
                Object.Destroy(a);Object.Destroy(bmesh);
                Debug.Log($"TFART27 {g.name} bones={part.renderer.bones.Length} near={part.nearMesh.triangles.Length/3} far={part.farMesh.triangles.Length/3} ambientMotion={motion:F4}");
            }
            Assert.Greater(heights[1]/heights[0],2f);
            Debug.Log("TFART27_RUNTIME_PASS creature skins, material textures, ambient deformation, height-aware LOD and scale contrast");
        }
    }
}
#endif
