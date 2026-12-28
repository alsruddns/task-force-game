#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.LightingPreview;

namespace TaskForce.Art.SurfacePolish.Tests
{
    public sealed class Art63PlayMode
    {
        [UnityTest] public IEnumerator OriginalWarehouseKeepsFiveBatchedModulesAndReversibleReducedGeometry()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART63/TFART63_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var p=Object.FindFirstObjectByType<Art63WarehousePreview>();Assert.IsNotNull(p);Assert.AreEqual(5,p.Parts.Length);
            CollectionAssert.AreEquivalent(new[]{"Lot","Shell","Roof","Frontage","Packing_Props"},p.Parts.Select(a=>a.filter.name).ToArray());
            Assert.AreEqual(0,p.GetComponentsInChildren<Collider>(true).Length);Assert.AreEqual(0,p.GetComponentsInChildren<Rigidbody>(true).Length);Assert.AreEqual(5,p.GetComponentsInChildren<MeshRenderer>(true).Length);
            int high=p.Parts.Sum(a=>a.near.triangles.Length/3),low=p.Parts.Sum(a=>a.far.triangles.Length/3);Assert.AreEqual(4284,high);Assert.AreEqual(924,low);Assert.Less(low,high*.30f);
            foreach(var part in p.Parts){Assert.IsNotNull(part.near);Assert.IsNotNull(part.far);Assert.AreEqual(part.near.subMeshCount,part.nearMats.Length);Assert.AreEqual(part.far.subMeshCount,part.farMats.Length);Assert.IsTrue(part.farMats.All(m=>part.nearMats.Contains(m)));Assert.IsTrue(part.near.bounds.size.sqrMagnitude>0&&part.far.bounds.size.sqrMagnitude>0);}
            foreach(bool night in new[]{false,true})foreach(bool reduced in new[]{false,true}){
                p.Apply(reduced,night);Assert.AreEqual(reduced,p.Reduced);Assert.AreEqual(night,p.Night);
                foreach(var a in p.Parts){Assert.AreSame(reduced?a.far:a.near,a.filter.sharedMesh);CollectionAssert.AreEqual(reduced?a.farMats:a.nearMats,a.filter.GetComponent<MeshRenderer>().sharedMaterials);}
                var mats=p.Parts.SelectMany(a=>a.filter.GetComponent<MeshRenderer>().sharedMaterials).Distinct().ToArray();Assert.AreEqual(reduced?14:15,mats.Length);Assert.IsNotNull(mats.Single(m=>m.name=="Art63_Sign").GetTexture("_BaseMap"));Assert.IsTrue(mats.Any(m=>m.name=="Art63_OpaqueGlazing"));
            }
            p.Apply(false,false);p.CameraPose(true);Assert.AreEqual(9.5f,p.View.orthographicSize);p.CameraPose(false);Assert.AreEqual(15f,p.View.orthographicSize);Assert.IsTrue(p.Parts.All(a=>a.filter.sharedMesh==a.near));
        }
    }
}
#endif
