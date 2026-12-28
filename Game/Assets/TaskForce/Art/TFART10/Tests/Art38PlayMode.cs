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
    public sealed class Art38PlayMode
    {
        [UnityTest]
        public IEnumerator DistrictCompositionSharesSceneMeshesAndChangesOnlyScenicDetail()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART38/TFART38_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var p=Object.FindFirstObjectByType<Art38DistrictPreview>();Assert.IsNotNull(p);Assert.AreEqual(7,p.Districts.Length);Assert.AreEqual(15,p.Parts.Length);
            Assert.AreEqual(new Vector3(63,0,1.5f),p.Districts[5].position);Assert.AreEqual(new Vector3(107,0,-103),p.Districts[3].position);Assert.AreEqual(0,p.GetComponentsInChildren<Collider>(true).Length);
            var count=p.GetComponentsInChildren<MeshRenderer>().Length;Assert.AreEqual(17,count);
            int tris()=>p.Parts.Sum(x=>x.filter.sharedMesh.triangles.Length/3);int reduced=tris();p.Frame(5);int detailed=tris();Assert.Greater(detailed,reduced);
            foreach(var x in p.Parts){bool selected=x.filter.transform.IsChildOf(p.Districts[5]);Assert.AreSame(selected?x.near:x.far,x.filter.sharedMesh);Assert.AreEqual(x.filter.sharedMesh.subMeshCount,x.filter.GetComponent<MeshRenderer>().sharedMaterials.Length);}
            p.Frame(3);Assert.IsFalse(p.Overview);Assert.AreEqual(count,p.GetComponentsInChildren<MeshRenderer>().Length);p.Frame(-1);Assert.IsTrue(p.Overview);Assert.AreEqual(reduced,tris());
            foreach(var x in p.Parts){Assert.AreSame(x.far,x.filter.sharedMesh);Assert.AreEqual(x.far.subMeshCount,x.filter.GetComponent<MeshRenderer>().sharedMaterials.Length);}
            Debug.Log("TFART38_MATERIAL_COST near slots="+p.Parts.Sum(x=>x.nearMats.Length)+" far slots="+p.Parts.Sum(x=>x.farMats.Length)+" near unique="+p.Parts.SelectMany(x=>x.nearMats).Distinct().Count()+" far unique="+p.Parts.SelectMany(x=>x.farMats).Distinct().Count());Debug.Log("TFART38_RUNTIME_PASS seven district visual centres, same renderer slots, "+detailed+"/"+reduced+" triangles, no colliders");
        }
    }
}
#endif
