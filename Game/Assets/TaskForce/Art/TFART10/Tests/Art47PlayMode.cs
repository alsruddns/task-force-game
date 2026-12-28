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
    public sealed class Art47PlayMode
    {
        [UnityTest] public IEnumerator WaterMaterialOnlyMotionRestoresExactSourcesInBothFixtures()
        {
            foreach(bool river in new[]{false,true})
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART47/TFART47_"+(river?"River":"Harbor")+".unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
                var f=Object.FindFirstObjectByType<Art47WaterPreview>();Assert.IsNotNull(f);f.Restore();
                var slots=f.Slots;Assert.AreEqual(river?2:1,slots.Length);Assert.AreEqual(river?22:2,slots.Sum(x=>x.renderer.GetComponent<MeshFilter>().sharedMesh.GetTriangles(x.submesh).Length/3));
                var geom=slots.Select(x=>x.renderer.GetComponent<MeshFilter>().sharedMesh).ToArray();var originals=slots.Select(x=>x.renderer.sharedMaterials[x.submesh]).ToArray();var offsets=originals.Select(x=>x.GetTextureOffset("_BaseMap")).ToArray();
                f.Apply(true);Assert.IsTrue(f.Moving);Assert.IsNotNull(f.Animated);Assert.AreSame(originals[0].GetTexture("_BaseMap"),f.Animated.GetTexture("_BaseMap"));Assert.AreSame(originals[0].GetTexture("_BumpMap"),f.Animated.GetTexture("_DetailNormalMap"));
                Assert.IsTrue(slots.All(x=>x.renderer.sharedMaterials[x.submesh]==f.Animated));f.Tick(0);var a=f.Animated.GetTextureOffset("_BaseMap");var b=f.Animated.GetTextureOffset("_DetailAlbedoMap");f.Tick(2.4f);Assert.AreNotEqual(a,f.Animated.GetTextureOffset("_BaseMap"));Assert.AreNotEqual(b,f.Animated.GetTextureOffset("_DetailAlbedoMap"));
                f.Restore();Assert.IsFalse(f.Moving);CollectionAssert.AreEqual(originals,slots.Select(x=>x.renderer.sharedMaterials[x.submesh]).ToArray());CollectionAssert.AreEqual(offsets,originals.Select(x=>x.GetTextureOffset("_BaseMap")).ToArray());CollectionAssert.AreEqual(geom,slots.Select(x=>x.renderer.GetComponent<MeshFilter>().sharedMesh).ToArray());
                Assert.AreEqual(0,f.GetComponentsInChildren<Collider>().Length);Assert.AreEqual(0,f.GetComponentsInChildren<Light>().Length);
            }
            Debug.Log("TFART47_RUNTIME_PASS 1 harbor/2 river water slots, one transient material, 2/22 existing water tris, exact static restore and immutable source offsets");
        }
    }
}
#endif
