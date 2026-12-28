#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace TaskForce.Art.LightingPreview.Tests
{
    public sealed class Art65PlayMode
    {
        [UnityTest] public IEnumerator DecorativeFoliageMovesLeavesOnlyAndRestoresOriginal()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART46/TFART46_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var forest=Object.FindFirstObjectByType<Art46ForestPreview>();forest.Frame(true,false);var f=forest.Surface;var mesh=f.sharedMesh;var source=mesh.vertices;var r=f.GetComponent<MeshRenderer>();var mats=r.sharedMaterials;int count=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length;var g=new GameObject("ART65 isolated test");var p=g.AddComponent<Art65FoliagePreview>();p.Manual=true;p.Configure(new[]{f});Assert.IsFalse(p.Moving);p.Apply(true,true);Assert.AreSame(mesh,f.sharedMesh);Assert.IsFalse(p.Moving);
            p.Apply(true,false);Assert.IsTrue(p.Moving);Assert.AreEqual(1,p.ActiveMeshes);Assert.Greater(p.MovingVertices,1000);Assert.AreNotSame(mesh,f.sharedMesh);Assert.AreEqual(mesh.triangles.Length,f.sharedMesh.triangles.Length);Assert.AreEqual(mats,r.sharedMaterials);Assert.AreEqual(count,Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length);
            p.Tick(.21f);var first=f.sharedMesh.vertices;p.Tick(1.26f);var second=f.sharedMesh.vertices;float max=0,change=0;for(int i=0;i<source.Length;i++){max=Mathf.Max(max,Vector3.Distance(source[i],second[i]));change=Mathf.Max(change,Vector3.Distance(first[i],second[i]));if(source[i].y<=.16f)Assert.AreEqual(source[i],second[i]);}Assert.That(max,Is.InRange(.02f,.15f));Assert.Greater(change,.02f);
            for(int s=0;s<mesh.subMeshCount;s++)if(!Art65FoliagePreview.IsFoliage(mats[s]))foreach(int i in mesh.GetIndices(s))Assert.AreEqual(source[i],second[i]);CollectionAssert.AreEqual(source,mesh.vertices);p.Apply(true,true);Assert.AreSame(mesh,f.sharedMesh);Assert.IsFalse(p.Moving);p.Apply(true,false);p.enabled=false;Assert.AreSame(mesh,f.sharedMesh);Object.Destroy(g);yield return null;
            Debug.Log("ART65_RUNTIME_PASS reversible geometry and material budget; static low baseline; original and rigid vertices unchanged");
        }
    }
}
#endif
