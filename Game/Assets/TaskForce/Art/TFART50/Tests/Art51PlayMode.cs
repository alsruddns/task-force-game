#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.CompareBodies;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SlicePreview.Tests
{
    public sealed class Art51PlayMode
    {
        [UnityTest] public IEnumerator OriginalBodyAndGaitWithBakedClothAndReversibleLod()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART51/TFART51_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var study=Object.FindFirstObjectByType<Art50Slice>();study.SetManual(true);var look=Object.FindFirstObjectByType<Art36LookPreview>();
            try{
                var ethan=study.Actors[0];Assert.AreEqual("Ethan51",ethan.name);Assert.AreEqual(8,study.Actors.Length);
                var lod=ethan.GetComponent<DistanceMeshPreview>();lod.Apply(false);
                var parts=lod.Parts.Where(p=>p.renderer.enabled).ToArray();
                Assert.AreEqual(3,parts.Length);Assert.AreEqual(53,parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones.Length);
                int near=parts.Sum(p=>p.nearMesh.triangles.Length/3),far=parts.Sum(p=>p.farMesh.triangles.Length/3);
                Assert.Greater(near,20426);Assert.Less(near,21500);Assert.Less(far,near*.7f);
                var mats=parts.SelectMany(p=>p.renderer.sharedMaterials).Distinct().ToArray();
                foreach(string role in new[]{"Jacket","Trousers","Pocket"})
                {
                    var mat=mats.Single(m=>m.name=="Art51_"+role);Assert.IsNotNull(mat.GetTexture("_BaseMap"));Assert.IsNotNull(mat.GetTexture("_BumpMap"));
                    if(role!="Pocket"){Assert.IsNotNull(mat.GetTexture("_OcclusionMap"));Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"));}
                }
                var gait=ethan.GetComponent<VisualGaitTransitionPreview>();Assert.AreEqual(53,gait.BoneCount);
                foreach(var clip in new[]{gait.Idle,gait.Walk,gait.Jog})
                {
                    StringAssert.Contains("TFART26",AssetDatabase.GetAssetPath(clip));
                    foreach(float t in new[]{.16f,.51f,.83f})
                    {
                        clip.SampleAnimation(ethan,clip.length*t);
                        foreach(var p in parts){var m=new Mesh();p.renderer.BakeMesh(m);Assert.IsTrue(m.vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)));Assert.Less(m.bounds.size.magnitude,3f);Object.DestroyImmediate(m);}
                    }
                }
                lod.Apply(true);Assert.IsTrue(parts.All(p=>p.renderer.sharedMesh==p.farMesh));lod.Apply(false);Assert.IsTrue(parts.All(p=>p.renderer.sharedMesh==p.nearMesh));
                var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(67775,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            }finally{look.Restore();}
        }
    }
}
#endif
