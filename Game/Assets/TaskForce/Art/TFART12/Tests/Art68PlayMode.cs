#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SurfacePolish.Tests
{
    public sealed class Art68PlayMode
    {
        [UnityTest] public IEnumerator CivilianStreetModulesPreserveDistinctReducedSilhouettesAndSharedMaterials()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART68/TFART68_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var p=Object.FindFirstObjectByType<Art68UrbanPreview>();Assert.IsNotNull(p);Assert.IsTrue(p.Reduced);Assert.AreEqual(4,p.Parts.Length);CollectionAssert.AreEquivalent(new[]{"Lot","Stepped_Shops","Terrace_Apartments","Gabled_Corner_Row"},p.Parts.Select(a=>a.filter.name).ToArray());
            Assert.AreEqual(4,p.GetComponentsInChildren<MeshRenderer>(true).Length);Assert.AreEqual(0,p.GetComponentsInChildren<Collider>(true).Length);Assert.AreEqual(0,p.GetComponentsInChildren<Rigidbody>(true).Length);
            Assert.AreEqual(2744,p.Parts.Sum(a=>a.standard.triangles.Length/3));Assert.AreEqual(1232,p.Parts.Sum(a=>a.reduced.triangles.Length/3));Assert.AreEqual(28,p.Parts.Sum(a=>a.standard.subMeshCount));Assert.AreEqual(28,p.Parts.Sum(a=>a.reduced.subMeshCount));
            foreach(var part in p.Parts){Assert.IsNotNull(part.standard);Assert.IsNotNull(part.reduced);Assert.AreEqual(part.standard.subMeshCount,part.standardMats.Length);Assert.AreEqual(part.reduced.subMeshCount,part.reducedMats.Length);CollectionAssert.AreEquivalent(part.standardMats,part.reducedMats);Assert.Less(Vector3.Distance(part.standard.bounds.size,part.reduced.bounds.size),.25f);foreach(var material in part.standardMats){var path=AssetDatabase.GetAssetPath(material);Assert.IsTrue(path.StartsWith("Assets/TaskForce/Art/"));Assert.IsFalse(path.Contains("TFART68"));}}
            var apartment=p.Parts.Single(a=>a.filter.name=="Terrace_Apartments");var shop=p.Parts.Single(a=>a.filter.name=="Stepped_Shops");var row=p.Parts.Single(a=>a.filter.name=="Gabled_Corner_Row");Assert.Greater(apartment.reduced.bounds.size.y,shop.reduced.bounds.size.y+2f);Assert.Greater(apartment.reduced.bounds.size.y,row.reduced.bounds.size.y+2f);Assert.AreNotEqual(shop.standard,row.standard);
            foreach(bool reduced in new[]{false,true})foreach(bool night in new[]{false,true}){p.Apply(reduced,night);Assert.AreEqual(reduced,p.Reduced);Assert.AreEqual(night,p.Night);foreach(var a in p.Parts){Assert.AreSame(reduced?a.reduced:a.standard,a.filter.sharedMesh);CollectionAssert.AreEqual(reduced?a.reducedMats:a.standardMats,a.filter.GetComponent<MeshRenderer>().sharedMaterials);}Assert.AreEqual(12,p.Parts.SelectMany(a=>a.filter.GetComponent<MeshRenderer>().sharedMaterials).Distinct().Count());}
            p.CameraPose(true);Assert.AreEqual(10.6f,p.View.orthographicSize);p.CameraPose(false);Assert.AreEqual(14.4f,p.View.orthographicSize);p.Apply(true,false);Debug.Log("ART68_RUNTIME_PASS standard/reduced 2744/1232 triangles, 4 renderers, 12 reused shared materials, low default");
        }
    }
}
#endif
