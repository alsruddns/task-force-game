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
    public sealed class Art49PlayMode
    {
        [UnityTest] public IEnumerator HoundOptionalPictureAnimationPreservesOriginal()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART49/TFART49_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var fx=Object.FindFirstObjectByType<Art49HoundPreview>();Assert.IsNotNull(fx);fx.SetAllowed(false);
            var g=fx.gameObject;var c=Object.FindFirstObjectByType<Camera>();var lod=fx.OriginalLod;var skin=fx.OriginalRenderer;
            Assert.AreEqual(11096,lod.Parts[0].nearMesh.triangles.Length/3);Assert.AreEqual(5816,lod.Parts[0].farMesh.triangles.Length/3);Assert.AreEqual(17,skin.bones.Length);
            Assert.AreEqual(16,fx.Frames.Distinct().Count());Assert.IsTrue(fx.Frames.All(m=>m.vertexCount==4&&m.triangles.Length==6));
            var atlas=(Texture2D)fx.PictureRenderer.sharedMaterial.GetTexture("_BaseMap");Assert.AreEqual(512,atlas.width);Assert.AreEqual(512,atlas.height);Assert.Greater(atlas.mipmapCount,1);
            lod.Apply(true);var pos=g.transform.position;var far=skin.sharedMesh;var controller=g.GetComponent<Animator>().runtimeAnimatorController;var bones=skin.bones.Select(x=>x.localRotation).ToArray();
            Assert.IsFalse(fx.Animate);fx.SetAllowed(true);fx.Evaluate(13);Assert.IsTrue(fx.Ultra);Assert.IsFalse(skin.enabled);Assert.IsTrue(fx.PictureRenderer.enabled);
            fx.Sample(1);Assert.AreEqual(0,fx.Frame);fx.SetAnimated(true);
            for(int i=0;i<8;i++){
                c.transform.position=g.transform.position+Quaternion.Euler(0,i*45,0)*g.transform.forward*4+Vector3.up*5.7f;c.transform.LookAt(g.transform.position);
                for(int j=0;j<2;j++){fx.Sample(j*.8f);Assert.AreEqual(i,fx.Direction);Assert.AreEqual(j,fx.Frame);Assert.AreSame(fx.Frames[j*8+i],fx.PictureRenderer.GetComponent<MeshFilter>().sharedMesh);}
            }
            fx.Evaluate(15);Assert.IsTrue(fx.Ultra);fx.Evaluate(18);Assert.IsFalse(fx.Ultra);Assert.IsTrue(skin.enabled);Assert.AreSame(far,skin.sharedMesh);Assert.IsFalse(fx.PictureRenderer.enabled);
            Assert.AreEqual(pos,g.transform.position);CollectionAssert.AreEqual(bones,skin.bones.Select(x=>x.localRotation).ToArray());Assert.AreSame(controller,g.GetComponent<Animator>().runtimeAnimatorController);
            skin.enabled=false;fx.Evaluate(13);fx.SetAllowed(false);Assert.IsFalse(skin.enabled);Assert.IsFalse(fx.PictureRenderer.enabled);skin.enabled=true;
            Assert.AreEqual(0,fx.PictureRenderer.GetComponentsInChildren<Collider>().Length);
        }
    }
}
#endif
