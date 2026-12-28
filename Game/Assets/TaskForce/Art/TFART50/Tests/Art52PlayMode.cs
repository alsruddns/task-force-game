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
    public sealed class Art52PlayMode
    {
        [UnityTest] public IEnumerator OriginalClinicLookUsesBatchedGeometryAndPreservedRoster()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART52/TFART52_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var study=Object.FindFirstObjectByType<Art50Slice>();study.SetManual(true);var look=Object.FindFirstObjectByType<Art36LookPreview>();var env=GameObject.Find("Map01_EnvironmentModules");
            try{
                Assert.AreEqual(8,study.Actors.Length);Assert.AreEqual("Ethan51",study.Actors[0].name);Assert.IsTrue(study.Actors.All(a=>a.GetComponent<VisualGaitTransitionPreview>().BoneCount==53));
                var renderers=env.GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,renderers.Length);
                Assert.AreEqual(70747,renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
                Assert.AreEqual(2,renderers.Count(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Art52_Detail")));
                foreach(bool night in new[]{false,true})foreach(bool low in new[]{false,true}){
                    look.Apply(true,night,low);var mats=renderers.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
                    foreach(string role in new[]{"Masonry","Roof","Window"}){var mat=mats.Single(m=>m.name=="Art52_"+role);Assert.IsNotNull(mat.GetTexture("_BaseMap"));}
                    Assert.IsTrue(renderers.All(r=>r.sharedMaterials.Length==r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
                    var atlas=(Texture2D)mats.Single(m=>m.name=="Art52_Window").GetTexture("_BaseMap");Assert.AreEqual(512,atlas.width);Assert.AreEqual(256,atlas.height);Assert.Greater(atlas.mipmapCount,1);
                }
                look.Restore();Assert.IsTrue(renderers.All(r=>r.sharedMaterials.Length==r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
                Assert.AreEqual(0,renderers.Where(r=>r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Art52_Detail")).Sum(r=>r.GetComponents<Collider>().Length));
                study.BuildHud(1280,720,true);Assert.IsTrue(study.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text=="NIGHT"));
            }finally{look.Restore();}
        }
    }
}
#endif
