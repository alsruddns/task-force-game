#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace TaskForce.Art.PortraitPreview.Tests
{
    public sealed class Art44PlayMode
    {
        [UnityTest]
        public IEnumerator NinePortraitsSharePaddedAtlasAtTwoNativeSizes()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART44/TFART44_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var p=Object.FindFirstObjectByType<Art44PortraitPreview>();Assert.IsNotNull(p);Assert.AreEqual(9,Art44PortraitPreview.Names.Length);Assert.AreEqual(512,p.Portraits.width);Assert.AreEqual(512,p.Portraits.height);Assert.AreEqual(1,p.Portraits.mipmapCount);
            var uv=Art44PortraitPreview.Names.Select(n=>Art44PortraitPreview.Uv(n).Value).ToArray();Assert.AreEqual(9,uv.Distinct().Count());Assert.IsNull(Art44PortraitPreview.Uv("unknown"));
            foreach(var r in uv){Assert.AreEqual(144/512f,r.width);Assert.AreEqual(144/512f,r.height);Assert.GreaterOrEqual(r.xMin,8/512f);Assert.GreaterOrEqual(r.yMin,8/512f);}
            for(int i=0;i<uv.Length;i++)for(int j=i+1;j<uv.Length;j++)Assert.IsFalse(uv[i].Overlaps(uv[j]));
            foreach(var size in new[]{new Vector2Int(960,720),new Vector2Int(1920,1080)})
            {
                p.Build(size.x,size.y);var images=p.GetComponentsInChildren<RawImage>(false);var all=images.Where(x=>x.texture==p.Portraits).ToArray();
                Assert.AreEqual(19,all.Length);Assert.AreEqual(10,all.Count(x=>x.rectTransform.sizeDelta.x==96));Assert.AreEqual(9,all.Count(x=>x.rectTransform.sizeDelta.x==48));Assert.AreEqual(9,all.Select(x=>x.uvRect).Distinct().Count());Assert.AreEqual(2,images.Count(x=>x.texture==p.Icons));Assert.IsTrue(images.All(x=>!x.raycastTarget));
            }
            Debug.Log("TFART44_RUNTIME_PASS 9 independently padded shared-UV portraits, 96/48px, two reference layouts, reused ART43 icons");
        }
    }
}
#endif
