#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TaskForce.Art.CompareBodies;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SlicePreview.Tests
{
    public sealed class Art50PlayMode
    {
        [UnityTest] public IEnumerator EightActorCompositionPreservesModelsAndSampleHud()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART50/TFART50_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var slice=Object.FindFirstObjectByType<Art50Slice>();Assert.IsNotNull(slice);slice.SetManual(true);
            var look=Object.FindFirstObjectByType<Art36LookPreview>();
            try{
                Assert.AreEqual(8,slice.Actors.Length);Assert.AreEqual(8,slice.Actors.Distinct().Count());Assert.IsTrue(slice.Actors.All(a=>a.activeInHierarchy));
                var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(44,env.Length);Assert.AreEqual(67775,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
                Assert.IsTrue(slice.Actors.All(a=>a.GetComponent<VisualGaitTransitionPreview>().BoneCount==53));
                slice.Advance(0,.01f);var origin=slice.Actors.Select(a=>a.transform.position).ToArray();var controller=slice.Actors.Select(a=>a.GetComponent<Animator>().runtimeAnimatorController).ToArray();
                slice.Advance(2.4f,.05f);Assert.IsTrue(slice.Actors.All(a=>a.GetComponent<VisualGaitTransitionPreview>().Current==VisualGaitTransitionPreview.Mode.Walk));
                slice.Advance(6.2f,.05f);Assert.IsTrue(slice.Actors.All(a=>a.GetComponent<VisualGaitTransitionPreview>().Current==VisualGaitTransitionPreview.Mode.Idle));
                for(int i=0;i<8;i++){Assert.That(Vector3.Distance(origin[i],slice.Actors[i].transform.position),Is.EqualTo(3*VisualGaitTransitionPreview.PreviewPace(VisualGaitTransitionPreview.Mode.Walk)).Within(.001f));Assert.AreSame(controller[i],slice.Actors[i].GetComponent<Animator>().runtimeAnimatorController);}
                Assert.AreEqual(1,slice.Feedback.Layers.Count(r=>r.enabled));Assert.AreEqual(48,slice.Feedback.TriangleCounts[0]);slice.Advance(9,.05f);Assert.AreEqual(0,slice.Feedback.Layers.Count(r=>r.enabled));
                slice.BuildHud(1280,720);Assert.AreEqual(1280,slice.Width);Assert.AreEqual(720,slice.Height);
                var imgs=slice.GetComponentsInChildren<RawImage>(false);Assert.AreEqual(8,imgs.Count(im=>im.texture==slice.Portraits));Assert.AreEqual(2,imgs.Count(im=>im.texture==slice.Icons));
                Assert.IsTrue(imgs.All(im=>!im.raycastTarget));Assert.IsTrue(slice.GetComponentsInChildren<Text>(false).Any(t=>t.text.Contains("NOT GAMEPLAY")));
                Assert.AreEqual(0,slice.GetComponentsInChildren<Collider>(true).Length);
            } finally {look.Restore();}
        }
    }
}
#endif
