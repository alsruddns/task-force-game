#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace TaskForce.Art.IconPreview.Tests
{
    public sealed class Art43PlayMode
    {
        [UnityTest]
        public IEnumerator SharedAtlasAndCatalogSupportNativeSizesAndMockupLayouts()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART43/TFART43_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var a=Object.FindFirstObjectByType<Art43HudPreview>();Assert.IsNotNull(a);
            Assert.AreEqual(16,Art43HudPreview.IconIds.Length);Assert.AreEqual(16,Art43HudPreview.IconIds.Select(id=>Art43HudPreview.Uv(id).Value).Distinct().Count());Assert.IsNull(Art43HudPreview.Uv("unknown"));
            Assert.AreEqual(256,a.Atlas.width);Assert.AreEqual(256,a.Atlas.height);Assert.AreEqual(1,a.Atlas.mipmapCount);
            foreach(bool light in new[]{false,true})
            {
                a.Build(960,720,true,light);
                var all=a.GetComponentsInChildren<RawImage>(false);Assert.AreEqual(48,all.Length);Assert.IsTrue(all.All(x=>x.texture==a.Atlas&&!x.raycastTarget));
                foreach(int size in new[]{24,32,48})Assert.AreEqual(16,all.Count(x=>x.rectTransform.sizeDelta.x==size));
                Assert.AreEqual(16,all.Select(x=>x.uvRect).Distinct().Count());
                a.Build(960,720,false,light);all=a.GetComponentsInChildren<RawImage>(false);Assert.AreEqual(13,all.Length);Assert.IsTrue(all.All(x=>x.texture==a.Atlas&&!x.raycastTarget));
                a.Build(1920,1080,false,light);Assert.AreEqual(13,a.GetComponentsInChildren<RawImage>(false).Length);
            }
            Debug.Log("TFART43_RUNTIME_PASS 16 atlas cells, 48 catalog samples, 13 HUD symbols, shared texture, dark/light and both reference layouts");
        }
    }
}
#endif
