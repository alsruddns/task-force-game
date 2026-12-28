#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;

namespace TaskForce.Art.EnvironmentPreview.Tests
{
    public sealed class Art05PlayMode
    {
        [UnityTest]
        public IEnumerator ActualVignetteSceneUsesAnimatedModelsAndDayDusk()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART05/TFART05_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
            Assert.AreEqual(11,actors.Length);
            Assert.AreEqual(5,actors.Count(a=>a.Infected));
            Assert.AreEqual(6,actors.Count(a=>!a.Infected));
            Assert.AreEqual(3,actors.Count(a=>a.FaceStyle==FaceAccessoryPreview.Style.Hood));
            foreach(var actor in actors)
            {
                var anim=actor.GetComponent<Animator>();Assert.IsNotNull(anim);
                Assert.IsFalse(anim.applyRootMotion);
                Assert.AreEqual(1,anim.GetFloat("Speed"));
                if(!actor.Infected)
                {
                    var face=actor.GetComponent<FaceAccessoryPreview>();
                    Assert.AreEqual(actor.FaceStyle,face.Current);Assert.AreEqual(1,face.ActiveParts);
                    Assert.Greater(actor.GetComponent<ArtEquipmentPreview>().VisibleParts("Base"),0);
                }
            }
            var env=GameObject.Find("Map01_EnvironmentModules");Assert.IsNotNull(env);
            var rs=env.GetComponentsInChildren<MeshRenderer>();Assert.Greater(rs.Length,30);
            Assert.Greater(rs.SelectMany(r=>r.sharedMaterials).Distinct().Count(m=>m.GetTexture("_BaseMap")!=null && m.GetTexture("_BumpMap")!=null),9);
            var lighting=Object.FindFirstObjectByType<VignetteLighting>();Assert.IsNotNull(lighting);
            var cam=Object.FindFirstObjectByType<Camera>();Assert.IsTrue(cam.orthographic);
            lighting.Apply(true);Assert.IsTrue(lighting.Dusk);Assert.IsTrue(RenderSettings.fog);
            lighting.Apply(false);Assert.IsFalse(lighting.Dusk);
            yield return new WaitForSeconds(.20f);
        }
    }
}
#endif
