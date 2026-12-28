#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace TaskForce.Art.LightingPreview.Tests
{
    public sealed class Art67PlayMode
    {
        [UnityTest] public IEnumerator SharedShaderVariantLeavesMeshAndRigidMaterialsUntouched()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART46/TFART46_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var forest=Object.FindFirstObjectByType<Art46ForestPreview>();forest.Frame(true,false);var f=forest.Surface;var r=f.GetComponent<MeshRenderer>();var mesh=f.sharedMesh;var rest=mesh.vertices;var mats=r.sharedMaterials;var bounds=r.localBounds;int count=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length;var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/TaskForce/Art/TFART67/Art67Foliage.shader");Assert.IsNotNull(shader);Assert.IsTrue(shader.isSupported);
            var previous=Shader.GetGlobalFloat("_TFArt67VisualSeconds");var strength=Shader.GetGlobalFloat("_TFArt67VisualStrength");var go=new GameObject("ART67 shader test");var p=go.AddComponent<Art67FoliagePreview>();p.Manual=true;p.Configure(new[]{f},shader);Assert.IsFalse(p.Moving);p.Apply(true,true);Assert.IsFalse(p.Moving);CollectionAssert.AreEqual(mats,r.sharedMaterials);
            p.Apply(true,false);Assert.IsTrue(p.Moving);Assert.AreEqual(1,p.ActiveRenderers);Assert.AreEqual(3,p.AnimatedSlots);Assert.AreEqual(3,p.TemporaryMaterials);Assert.AreEqual(0,p.RejectedRenderers);Assert.AreSame(mesh,f.sharedMesh);Assert.AreEqual(count,Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length);
            for(int s=0;s<mats.Length;s++){var actual=r.sharedMaterials[s];if(Art65FoliagePreview.IsFoliage(mats[s])){Assert.AreSame(shader,actual.shader);Assert.AreNotSame(mats[s],actual);Assert.AreSame(mats[s].GetTexture("_BaseMap"),actual.GetTexture("_BaseMap"));Assert.AreEqual(mats[s].GetFloat("_Cutoff"),actual.GetFloat("_Cutoff"));}else Assert.AreSame(mats[s],actual);}
            p.Tick(1.17f);Assert.AreEqual(1.17f,Shader.GetGlobalFloat("_TFArt67VisualSeconds"));Assert.AreSame(mesh,f.sharedMesh);CollectionAssert.AreEqual(rest,mesh.vertices);p.Apply(true,true);Assert.IsFalse(p.Moving);CollectionAssert.AreEqual(mats,r.sharedMaterials);Assert.AreEqual(bounds,r.localBounds);Assert.AreEqual(previous,Shader.GetGlobalFloat("_TFArt67VisualSeconds"));Assert.AreEqual(strength,Shader.GetGlobalFloat("_TFArt67VisualStrength"));p.Apply(true,false);p.enabled=false;CollectionAssert.AreEqual(mats,r.sharedMaterials);Assert.AreSame(mesh,f.sharedMesh);Object.Destroy(go);yield return null;
            Debug.Log("ART67_RUNTIME_PASS unchanged mesh/rigid materials and original shader properties; shared variants; reversible static fallback");
        }
    }
}
#endif
