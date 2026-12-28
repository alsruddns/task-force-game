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
    public sealed class Art69PlayMode
    {
        [UnityTest] public IEnumerator ReversibleCivilianVisualSamplesPreserveOriginalRegionAndGeographyReferences()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART38/TFART38_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var old=Object.FindFirstObjectByType<Art38DistrictPreview>();Assert.IsNotNull(old);var centers=old.Districts.Select(d=>d.localToWorldMatrix).ToArray();var names=old.Districts.Select(d=>d.name).ToArray();var oldParts=old.Parts.ToDictionary(p=>p.filter.name,p=>(p.near,p.far,p.nearMats,p.farMats,p.filter.transform.localToWorldMatrix));
            var geo=GameObject.Find("Landscape_River_Ring_5Crossings").GetComponent<MeshFilter>();var oldGeo=geo.sharedMesh;var geoMats=geo.GetComponent<MeshRenderer>().sharedMaterials;var matrix=geo.transform.localToWorldMatrix;var grove=GameObject.Find("LooseNaturalGroves").GetComponent<MeshFilter>();var oldGrove=grove.sharedMesh;var groveMatrix=grove.transform.localToWorldMatrix;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART69/TFART69_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var p=Object.FindFirstObjectByType<Art69DistrictComparison>();Assert.IsNotNull(p);Assert.IsTrue(p.Revised);Assert.AreEqual(-1,p.District);Assert.AreEqual(7,p.Baseline.Districts.Length);CollectionAssert.AreEqual(names,p.Baseline.Districts.Select(d=>d.name).ToArray());CollectionAssert.AreEqual(centers,p.Baseline.Districts.Select(d=>d.localToWorldMatrix).ToArray());
            geo=GameObject.Find("Landscape_River_Ring_5Crossings").GetComponent<MeshFilter>();Assert.AreSame(oldGeo,geo.sharedMesh);CollectionAssert.AreEqual(geoMats,geo.GetComponent<MeshRenderer>().sharedMaterials);Assert.AreEqual(matrix,geo.transform.localToWorldMatrix);grove=GameObject.Find("LooseNaturalGroves").GetComponent<MeshFilter>();Assert.AreSame(oldGrove,grove.sharedMesh);Assert.AreEqual(groveMatrix,grove.transform.localToWorldMatrix);
            Assert.AreEqual(oldParts.Count,p.Baseline.Parts.Length);foreach(var a in p.Baseline.Parts){var b=oldParts[a.filter.name];Assert.AreSame(b.near,a.near);Assert.AreSame(b.far,a.far);CollectionAssert.AreEqual(b.nearMats,a.nearMats);CollectionAssert.AreEqual(b.farMats,a.farMats);Assert.AreEqual(b.localToWorldMatrix,a.filter.transform.localToWorldMatrix);}
            Assert.AreEqual(3,p.Patches.Length);CollectionAssert.AreEquivalent(new[]{"District_city-hospital_Near","District_industry-logistics_Near","Harbor31_ReusedSurface"},p.Patches.Select(a=>a.filter.name).ToArray());foreach(var q in p.Patches){Assert.IsNotNull(q.near);Assert.IsNotNull(q.far);Assert.AreEqual(q.near.subMeshCount,q.nearMats.Length);Assert.AreEqual(q.far.subMeshCount,q.farMats.Length);Assert.Less(q.far.triangles.Length,q.near.triangles.Length);}
            int Triangles()=>Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);Assert.AreEqual(18598,Triangles());p.Apply(false,-1);Assert.AreEqual(15558,Triangles());foreach(var a in p.Baseline.Parts)Assert.AreSame(a.far,a.filter.sharedMesh);p.Apply(true,-1);Assert.AreEqual(18598,Triangles());foreach(var a in p.Baseline.Parts.Where(a=>!p.Patches.Any(q=>q.filter==a.filter)))Assert.AreSame(a.far,a.filter.sharedMesh);
            p.Apply(true,5);Assert.AreEqual(31892,Triangles());p.Apply(true,6);Assert.AreEqual(23958,Triangles());p.Apply(true,3);Assert.AreEqual(20774,Triangles());Assert.AreEqual(17,Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length);Assert.AreEqual(0,Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length);p.Apply(true,-1);Debug.Log("ART69_RUNTIME_PASS exact source geography, seven anchors and all original part refs preserved; reversible 17 renderers/18598 overview triangles");
        }
    }
}
#endif
