#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.CompareBodies;
namespace TaskForce.Art.SlicePreview.Tests
{
    public sealed class Art53PlayMode
    {
        [UnityTest] public IEnumerator StaticCivilianPropsPreserveOriginalSceneAndMaterials()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART53/TFART53_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var study=Object.FindFirstObjectByType<Art50Slice>();study.SetManual(true);var look=Object.FindFirstObjectByType<Art36LookPreview>();var env=GameObject.Find("Map01_EnvironmentModules");
            try{
                Assert.AreEqual(8,study.Actors.Length);Assert.AreEqual("Ethan51",study.Actors[0].name);Assert.IsTrue(study.Actors.All(a=>a.GetComponent<VisualGaitTransitionPreview>().BoneCount==53));
                var renderers=env.GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,renderers.Length);Assert.AreEqual(72483,renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
                Assert.AreEqual(2,renderers.Count(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Art53_Prop")));
                Assert.AreEqual(2,renderers.Count(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Art52_Detail")));
                foreach(bool low in new[]{false,true}){
                    look.Apply(true,false,low);var mats=renderers.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
                    foreach(string role in new[]{"Paint","Glass","Wood"}){var mat=mats.Single(m=>m.name=="Art53_"+role);Assert.IsNotNull(mat.GetTexture("_BaseMap"));if(role!="Glass")Assert.IsNotNull(mat.GetTexture("_BumpMap"));}
                    Assert.IsTrue(mats.Any(m=>m.name=="Art52_Window"));Assert.IsTrue(renderers.All(r=>r.sharedMaterials.Length==r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
                }
                Assert.AreEqual(0,renderers.Where(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Art53_Prop")).Sum(r=>r.GetComponents<Collider>().Length));
                Assert.AreEqual(0,renderers.Where(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Art53_Prop")).Sum(r=>r.GetComponents<Rigidbody>().Length));
                look.Restore();Assert.IsTrue(renderers.All(r=>r.sharedMaterials.Length==r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
            }finally{look.Restore();}
        }
    }
}
#endif
