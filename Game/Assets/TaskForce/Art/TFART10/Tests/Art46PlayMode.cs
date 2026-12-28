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
    public sealed class Art46PlayMode
    {
        [UnityTest] public IEnumerator IsolatedForestReusesDistrictRendererAndReversesDetail()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART46/TFART46_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var d=Object.FindFirstObjectByType<Art38DistrictPreview>();var f=Object.FindFirstObjectByType<Art46ForestPreview>();Assert.IsNotNull(f);
            d.Frame(4);Assert.AreEqual(7,d.Districts.Length);var others=d.Parts.Where(p=>p.filter!=f.Surface).ToArray();var originals=others.Select(p=>p.filter.sharedMesh).ToArray();
            var r=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);Assert.AreEqual(17,r.Length);
            f.Apply(false,false);Assert.AreSame(f.OldNear,f.Surface.sharedMesh);Assert.AreEqual(2440,f.OldNear.triangles.Length/3);Assert.AreEqual(2028,f.OldFar.triangles.Length/3);
            f.Apply(true,false);Assert.AreSame(f.NewNear,f.Surface.sharedMesh);Assert.Less(f.NewNear.triangles.Length/3,30000);Assert.Greater(f.NewNear.triangles.Length,f.OldNear.triangles.Length);
            f.Apply(true,true);Assert.AreSame(f.NewFar,f.Surface.sharedMesh);Assert.Less(f.NewFar.triangles.Length/3,6000);Assert.Less(f.NewFar.triangles.Length,f.NewNear.triangles.Length*.25f);
            Assert.AreEqual(originals,others.Select(p=>p.filter.sharedMesh).ToArray());Assert.AreEqual(17,Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(0,Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length);
            f.Apply(false,true);Assert.AreSame(f.OldFar,f.Surface.sharedMesh);f.Apply(false,false);Assert.AreSame(f.OldNear,f.Surface.sharedMesh);
            Debug.Log("TFART46_RUNTIME_PASS reversible one forest renderer, "+f.NewNear.triangles.Length/3+"/"+f.NewFar.triangles.Length/3+" revised triangles, 17 renderer unchanged, no collider");
        }
    }
}
#endif
