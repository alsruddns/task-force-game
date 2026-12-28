#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.CompareBodies.Tests
{
    public sealed class Art32PlayMode
    {
        [UnityTest]
        public IEnumerator VisualTransitionReusesApprovedClipsAndDoesNotMoveActorRoot()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART32/TFART32_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            foreach(var name in new[]{"Ethan26","Claire26"})
            {
                var g=GameObject.Find(name);var v=g.GetComponent<VisualGaitTransitionPreview>();var old=g.GetComponent<ComparisonGaitPreview>();
                v.SetManual(true);Assert.IsFalse(old.enabled);
                Assert.AreSame(old.Walk,v.Walk);Assert.AreSame(old.Jog,v.Jog);Assert.AreSame(old.Idle,v.Idle);
                var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);Assert.AreEqual(53,lod.Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones.Length);
                Assert.AreEqual(name=="Ethan26"?20426:21665,lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.nearMesh.triangles.Length/3));
                var root=g.transform.position;var rot=g.transform.rotation;
                v.Initialize();
                for(int f=0;f<408;f++)
                {
                    v.SetMode(VisualGaitTransitionPreview.Timeline(f/60f));v.Step(1f/60f);
                    Assert.Less(Vector3.Distance(root,g.transform.position),.00001f);
                    Assert.Less(Quaternion.Angle(rot,g.transform.rotation),.0001f);
                }
                Assert.AreEqual(53,v.BoneCount);Assert.AreEqual(VisualGaitTransitionPreview.Mode.Idle,v.Current);
                Assert.IsFalse(v.IsBlending);Assert.Less(v.MaxJointStep,30f);
                Assert.Less(v.Samples,520);
                Debug.Log("TFART32 "+name+" visual-only root invariant, peak joint step "+v.MaxJointStep+" samples "+v.Samples);
            }
            Debug.Log("TFART32_RUNTIME_PASS existing clips/rig/mesh, visual transitions, external root untouched");
        }
    }
}
#endif
