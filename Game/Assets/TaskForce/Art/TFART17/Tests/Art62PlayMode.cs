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
    public sealed class Art62PlayMode
    {
        [UnityTest] public IEnumerator OriginalTurnPreservesExternalRootAndImprovesStationaryContact()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            foreach(string name in new[]{"Ethan51","Claire26"}){
                var g=GameObject.Find(name);var gait=g.GetComponent<VisualGaitTransitionPreview>();gait.SetManual(true);gait.enabled=false;g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                var pose=g.AddComponent<VisualTurnPosePreview>();pose.Initialize(gait.Idle);var bones=g.GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
                var initialP=bones.Select(b=>b.localPosition).ToArray();var initialQ=bones.Select(b=>b.localRotation).ToArray();
                float baseline=0,candidate=0,peak=0,minBall=float.MaxValue;var prior=(Quaternion[])initialQ.Clone();
                for(int f=0;f<=90;f++){
                    float t=f/60f;var expected=Quaternion.Euler(0,VisualTurnPosePreview.Yaw(t),0);g.transform.rotation=expected;
                    pose.Pose(t,false);for(int i=0;i<2;i++)if(pose.IsPlant(i,t))baseline=Mathf.Max(baseline,Vector3.Distance(pose.BallMarkers[i].position,pose.PlantBall(i,t)));
                    pose.Pose(t,true);for(int i=0;i<2;i++){if(pose.IsPlant(i,t))candidate=Mathf.Max(candidate,Vector3.Distance(pose.BallMarkers[i].position,pose.PlantBall(i,t)));minBall=Mathf.Min(minBall,pose.BallMarkers[i].position.y);}
                    Assert.AreEqual(Vector3.zero,g.transform.position);Assert.Less(Quaternion.Angle(expected,g.transform.rotation),.001f);
                    for(int i=0;i<bones.Length;i++){var b=bones[i];Assert.IsTrue(float.IsFinite(b.localPosition.x)&&float.IsFinite(b.localRotation.w));peak=Mathf.Max(peak,Quaternion.Angle(prior[i],b.localRotation));prior[i]=b.localRotation;}
                }
                Assert.AreEqual(53,pose.BoneCount);Debug.Log(name+" ART62 contact baseline "+baseline+" candidate "+candidate+" peak "+peak+" ball "+minBall);
                Assert.Greater(baseline,.08f);Assert.Less(candidate,baseline*.30f);Assert.Greater(minBall,0f);Assert.Less(peak,15f);
                for(int i=0;i<bones.Length;i++){Assert.Less(Quaternion.Angle(initialQ[i],bones[i].localRotation),.001f);Assert.Less(Vector3.Distance(initialP[i],bones[i].localPosition),.00001f);}
                Assert.IsNotNull(gait.Walk);Assert.IsNotNull(gait.Jog);
            }
        }
    }
}
#endif
