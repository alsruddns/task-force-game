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
    public sealed class Art57PlayMode
    {
        [UnityTest] public IEnumerator JumpPoseKeepsExternalRootAndReturnsToApprovedIdle()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART32/TFART32_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            foreach(var name in new[]{"Ethan26","Claire26"}){
                var g=GameObject.Find(name);var gait=g.GetComponent<VisualGaitTransitionPreview>();gait.SetManual(true);gait.enabled=false;
                var pose=g.AddComponent<VisualJumpPosePreview>();pose.Initialize(gait.Idle);
                var bones=g.GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
                var initialQ=bones.Select(b=>b.localRotation).ToArray();var initialP=bones.Select(b=>b.localPosition).ToArray();
                var origin=g.transform.position;var rotation=g.transform.rotation;
                var foot=bones.Where(b=>b.name=="ball_l"||b.name=="ball_r").ToArray();var initialFoot=foot.Select(b=>g.transform.InverseTransformPoint(b.position)).ToArray();
                float drift=0;
                for(int f=0;f<=114;f++){
                    float t=f/60f;var expected=origin+VisualJumpPosePreview.DemoPath(t,pose.Forward);
                    g.transform.position=expected;pose.Pose(t);
                    Assert.Less(Vector3.Distance(g.transform.position,expected),.00001f);Assert.Less(Quaternion.Angle(g.transform.rotation,rotation),.0001f);
                    if(t<.39f||t>=1.02f)for(int b=0;b<2;b++)drift=Mathf.Max(drift,Vector3.Distance(foot[b].position,g.transform.TransformPoint(initialFoot[b])));
                }
                Assert.AreEqual(53,pose.BoneCount);Assert.Less(drift,.015f);
                for(int b=0;b<bones.Length;b++){Assert.Less(Quaternion.Angle(initialQ[b],bones[b].localRotation),.001f);Assert.Less(Vector3.Distance(initialP[b],bones[b].localPosition),.00001f);}
                Assert.AreSame(gait.Idle,g.GetComponent<ComparisonGaitPreview>().Idle);
                Debug.Log(name+" original jump pose preview root invariant, ground foot-ball drift "+drift);
            }
        }
    }
}
#endif
