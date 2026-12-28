#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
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
    public sealed class Art59PlayMode
    {
        sealed class Snapshot
        {
            public Mesh mesh;
            public Matrix4x4 transform;
            public Material[] original,revised;
            public int colliders;
        }
        [UnityTest] public IEnumerator SurfaceStudyPreservesGeometryAndCheapMaterialReferences()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART53/TFART53_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var oldLook=Object.FindFirstObjectByType<Art36LookPreview>();
            var previous=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().ToDictionary(r=>r.name,r=>{
                var p=oldLook.Patches.Single(p=>p.renderer==r);return new Snapshot{mesh=r.GetComponent<MeshFilter>().sharedMesh,transform=r.localToWorldMatrix,original=(Material[])p.original.Clone(),revised=(Material[])p.revised.Clone(),colliders=r.GetComponents<Collider>().Length};
            });
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART59/TFART59_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var look=Object.FindFirstObjectByType<Art36LookPreview>();var env=GameObject.Find("Map01_EnvironmentModules");var study=Object.FindFirstObjectByType<Art50Slice>();study.SetManual(true);
            var renderers=env.GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,renderers.Length);Assert.AreEqual(72483,renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));Assert.AreEqual(196,renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount));
            Assert.AreEqual(8,study.Actors.Length);Assert.IsTrue(study.Actors.All(a=>a.GetComponent<VisualGaitTransitionPreview>().BoneCount==53));
            int changes=0;var changedRoles=new HashSet<string>();
            foreach(var r in renderers){var old=previous[r.name];var p=look.Patches.Single(p=>p.renderer==r);Assert.AreSame(old.mesh,r.GetComponent<MeshFilter>().sharedMesh);Assert.AreEqual(old.transform,r.localToWorldMatrix);Assert.AreEqual(old.colliders,r.GetComponents<Collider>().Length);CollectionAssert.AreEqual(old.original,p.original);
                for(int i=0;i<p.revised.Length;i++)if(p.revised[i]!=old.revised[i]){Assert.IsTrue(p.revised[i].name.StartsWith("Art59_"));Assert.IsNotNull(p.revised[i].GetTexture("_BaseMap"));Assert.IsNotNull(p.revised[i].GetTexture("_BumpMap"));changes++;changedRoles.Add(p.revised[i].name);}
            }
            Assert.AreEqual(11,changes);Assert.AreEqual(4,changedRoles.Count);
            try{
                foreach(bool night in new[]{false,true})foreach(bool low in new[]{false,true}){
                    look.Apply(true,night,low);foreach(var p in look.Patches){CollectionAssert.AreEqual(low?p.original:p.revised,p.renderer.sharedMaterials);Assert.AreEqual(p.renderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount,p.renderer.sharedMaterials.Length);}
                    Assert.AreEqual(53,renderers.SelectMany(r=>r.sharedMaterials).Distinct().Count());
                }
            }finally{look.Restore();}
        }
    }
}
#endif
