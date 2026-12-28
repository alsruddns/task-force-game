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
    public sealed class Art58PlayMode
    {
        [UnityTest] public IEnumerator FloorPoseKeepsExternalRootAndReturnsToApprovedIdle()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART32/TFART32_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            foreach(var name in new[]{"Ethan26","Claire26"}){
                var g=GameObject.Find(name);var gait=g.GetComponent<VisualGaitTransitionPreview>();gait.SetManual(true);gait.enabled=false;
                var pose=g.AddComponent<VisualFloorPosePreview>();pose.Initialize(gait.Idle);
                var bones=g.GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
                var initialQ=bones.Select(b=>b.localRotation).ToArray();var initialP=bones.Select(b=>b.localPosition).ToArray();
                var origin=g.transform.position;var rotation=g.transform.rotation;
                var foot=bones.Where(b=>b.name=="ball_l"||b.name=="ball_r").ToArray();var initialFoot=foot.Select(b=>g.transform.InverseTransformPoint(b.position)).ToArray();
                float minHand=float.MaxValue,minKnee=float.MaxValue,minBall=float.MaxValue,peak=0f; var priorQ=(Quaternion[])initialQ.Clone();
                for(int f=0;f<=228;f++){
                    float t=f/60f;var expected=origin+VisualFloorPosePreview.DemoPath(t,pose.Forward);
                    g.transform.position=expected;pose.Pose(t);
                    Assert.Less(Vector3.Distance(g.transform.position,expected),.00001f);Assert.Less(Quaternion.Angle(g.transform.rotation,rotation),.0001f);
                    for(int i=0;i<bones.Length;i++){var b=bones[i];Assert.IsFalse(float.IsNaN(b.localPosition.x)||float.IsNaN(b.localRotation.w));peak=Mathf.Max(peak,Quaternion.Angle(priorQ[i],b.localRotation));priorQ[i]=b.localRotation;if(b.name=="hand_l"||b.name=="hand_r")minHand=Mathf.Min(minHand,b.position.y-origin.y);if(b.name=="calf_l"||b.name=="calf_r")minKnee=Mathf.Min(minKnee,b.position.y-origin.y);if(b.name=="ball_l"||b.name=="ball_r")minBall=Mathf.Min(minBall,b.position.y-origin.y);}
                }
                Assert.AreEqual(53,pose.BoneCount);Assert.Greater(minHand,.50f);Assert.Greater(minKnee,.25f);Assert.Greater(minBall,0f);Assert.Less(peak,10f);
                for(int b=0;b<bones.Length;b++){Assert.Less(Quaternion.Angle(initialQ[b],bones[b].localRotation),.001f);Assert.Less(Vector3.Distance(initialP[b],bones[b].localPosition),.00001f);}
                Assert.AreSame(gait.Idle,g.GetComponent<ComparisonGaitPreview>().Idle);
                Debug.Log(name+" original floor pose preview root invariant, hand/knee minimum "+minHand+"/"+minKnee+"; ball="+minBall+"; peak joint step="+peak);
            }
        }
    }
}
#endif
