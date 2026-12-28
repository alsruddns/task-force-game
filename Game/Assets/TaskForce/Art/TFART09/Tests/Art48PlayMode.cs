#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace TaskForce.Art.DistancePreview.Tests
{
    public sealed class Art48PlayMode
    {
        [UnityTest] public IEnumerator UltraSilhouetteDirectionAndHysteresisPreserveRig()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART48/TFART48_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var fx=Object.FindFirstObjectByType<Art48ImpostorPreview>();Assert.IsNotNull(fx);fx.SetAllowed(false);
            var lod=fx.OriginalLod;var skin=fx.OriginalRenderer;var c=Object.FindFirstObjectByType<Camera>();var g=fx.gameObject;
            Assert.AreEqual(10821,lod.Parts[0].nearMesh.triangles.Length/3);Assert.AreEqual(4492,lod.Parts[0].farMesh.triangles.Length/3);Assert.AreEqual(22,skin.bones.Length);
            var atlas=(Texture2D)fx.PictureRenderer.sharedMaterial.GetTexture("_BaseMap");Assert.AreEqual(512,atlas.width);Assert.AreEqual(256,atlas.height);Assert.Greater(atlas.mipmapCount,1);
            Assert.AreEqual(8,fx.DirectionMeshes.Distinct().Count());Assert.IsTrue(fx.DirectionMeshes.All(m=>m.triangles.Length==6&&m.vertexCount==4));
            lod.Apply(true);var originalFar=skin.sharedMesh;var pos=g.transform.position;var bones=skin.bones.Select(x=>x.localRotation).ToArray();var controller=g.GetComponent<Animator>().runtimeAnimatorController;
            fx.SetAllowed(true);fx.Evaluate(13);Assert.IsTrue(fx.Ultra);Assert.IsFalse(skin.enabled);Assert.IsTrue(fx.PictureRenderer.enabled);
            for(int i=0;i<8;i++)
            {
                var dir=Quaternion.Euler(0,i*45,0)*g.transform.forward;c.transform.position=g.transform.position+dir*4+Vector3.up*5.7f;c.transform.LookAt(g.transform.position);fx.UpdateBillboard();
                Assert.AreEqual(i,fx.Direction);Assert.AreSame(fx.DirectionMeshes[i],fx.PictureRenderer.GetComponent<MeshFilter>().sharedMesh);
            }
            fx.Evaluate(15);Assert.IsTrue(fx.Ultra);fx.Evaluate(18);Assert.IsFalse(fx.Ultra);Assert.IsTrue(skin.enabled);Assert.IsFalse(fx.PictureRenderer.enabled);Assert.AreSame(originalFar,skin.sharedMesh);
            Assert.AreEqual(pos,g.transform.position);CollectionAssert.AreEqual(bones,skin.bones.Select(x=>x.localRotation).ToArray());Assert.AreSame(controller,g.GetComponent<Animator>().runtimeAnimatorController);
            fx.Evaluate(13);fx.SetAllowed(false);Assert.IsFalse(fx.Ultra);Assert.IsTrue(skin.enabled);
            Assert.AreEqual(0,fx.PictureRenderer.GetComponentsInChildren<Collider>().Length);
            Debug.Log("TFART48_RUNTIME_PASS original 10821/4492 and 22 bones, 8 direction 2-triangle meshes, 14/17 hysteresis, exact presentation fallback");
        }
    }
}
#endif
