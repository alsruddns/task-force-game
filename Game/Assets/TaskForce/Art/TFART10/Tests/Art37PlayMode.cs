#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.LightingPreview.Tests
{
    public sealed class Art37PlayMode
    {
        [UnityTest]
        public IEnumerator ArchitecturalDisplayChangesOnlyVisibleMeshGroupsAndArtLightPools()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART37/TFART37_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var display=Object.FindFirstObjectByType<Art37InteriorPreview>();var look=Object.FindFirstObjectByType<Art36LookPreview>();Assert.IsNotNull(display);Assert.IsNotNull(look);Assert.AreEqual(6,display.Modules.Length);
            var root=display.gameObject;Assert.AreEqual(0,root.GetComponentsInChildren<Collider>(true).Length);Assert.AreEqual(2,root.GetComponentsInChildren<Light>(true).Length);
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(67775,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);var positions=actors.Select(a=>a.transform.position).ToArray();
            foreach(var m in display.Modules){Assert.AreEqual(m.near.subMeshCount,m.filter.GetComponent<MeshRenderer>().sharedMaterials.Length);Assert.AreEqual(m.near.subMeshCount,m.far.subMeshCount);Assert.LessOrEqual(m.far.triangles.Length,m.near.triangles.Length);}
            int Visible()=>display.Modules.Where(m=>m.filter.GetComponent<MeshRenderer>().enabled).Sum(m=>m.filter.sharedMesh.triangles.Length/3);
            int Count()=>display.Modules.Count(m=>m.filter.GetComponent<MeshRenderer>().enabled);
            int Pools()=>root.GetComponentsInChildren<Light>(true).Count(l=>l.enabled);
            display.Apply(Art37InteriorPreview.Display.Exterior,false,false);Assert.AreEqual(6,Count());Assert.AreEqual(8844,Visible());Assert.AreEqual(0,Pools());
            display.Apply(Art37InteriorPreview.Display.UpperCutaway,false,false);Assert.AreEqual(4,Count());Assert.AreEqual(7092,Visible());Assert.AreEqual(0,Pools());
            display.Apply(Art37InteriorPreview.Display.LowerCutaway,false,false);Assert.AreEqual(2,Count());Assert.AreEqual(2976,Visible());Assert.AreEqual(0,Pools());
            look.Apply(true,true,false);display.Apply(Art37InteriorPreview.Display.UpperCutaway,true,true);Assert.AreEqual(4,Count());Assert.AreEqual(4752,Visible());Assert.AreEqual(1,Pools());
            display.Apply(Art37InteriorPreview.Display.LowerCutaway,true,true);Assert.AreEqual(2,Count());Assert.AreEqual(2024,Visible());Assert.AreEqual(1,Pools());
            display.Apply(Art37InteriorPreview.Display.Exterior,true,true);Assert.AreEqual(6,Count());Assert.AreEqual(5952,Visible());Assert.AreEqual(0,Pools());
            Assert.AreEqual(positions,actors.Select(a=>a.transform.position).ToArray());Assert.IsTrue(actors.All(a=>a.isActiveAndEnabled));
            display.Apply(Art37InteriorPreview.Display.UpperCutaway,false,false);foreach(var m in display.Modules)Assert.AreSame(m.near,m.filter.sharedMesh);look.Restore();
            Debug.Log("TFART37_RUNTIME_PASS 6 grouped scenic renderers, exact mode/LOD triangles, 2 optional non-shadowed pools max 1, existing 11 actors and environment unchanged, no colliders");
        }
    }
}
#endif
