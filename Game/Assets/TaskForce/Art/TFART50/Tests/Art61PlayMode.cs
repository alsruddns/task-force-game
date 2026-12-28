#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.DistancePreview;

namespace TaskForce.Art.SlicePreview.Tests
{
    public sealed class Art61PlayMode
    {
        [UnityTest] public IEnumerator IntegratedDecorativeTimelinePreservesActorsAndNeverShowsEffects()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var study=Object.FindFirstObjectByType<Art50Slice>();var sequence=new Art61PreviewSequence(study);Assert.AreEqual(8,sequence.Actors.Length);
            var bones=sequence.Claire.GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
            Assert.AreEqual(53,bones.Length);var previous=bones.Select(b=>b.localRotation).ToArray();float peak=0,minBall=float.MaxValue,minKnee=float.MaxValue;
            for(int frame=0;frame<=840;frame++){
                float t=frame/60f;sequence.Step(t,frame==0?0:1/60f);Assert.IsFalse(study.Feedback.Enabled);
                for(int i=0;i<sequence.Actors.Length;i++)Assert.Less(Vector3.Distance(sequence.Actors[i].transform.position,sequence.ExternalPosition(i,t)),.00001f);
                for(int j=0;j<bones.Length;j++){
                    var b=bones[j];Assert.IsTrue(float.IsFinite(b.localPosition.x)&&float.IsFinite(b.localRotation.w));if(t>=Art61PreviewSequence.SettleStart){peak=Mathf.Max(peak,Quaternion.Angle(previous[j],b.localRotation));if(b.name=="ball_l"||b.name=="ball_r")minBall=Mathf.Min(minBall,b.position.y-sequence.Claire.transform.position.y);if(b.name=="calf_l"||b.name=="calf_r")minKnee=Mathf.Min(minKnee,b.position.y-sequence.Claire.transform.position.y);}
                    previous[j]=b.localRotation;
                }
            }
            Assert.IsNotNull(sequence.LowPose);Assert.AreEqual(53,sequence.LowPose.BoneCount);Assert.Greater(minBall,0f);Assert.Greater(minKnee,.25f);Assert.Less(peak,12f);
            var final=bones.Select(b=>b.localRotation).ToArray();var finalP=bones.Select(b=>b.localPosition).ToArray();sequence.LowPose.Pose(0f);for(int i=0;i<bones.Length;i++){Assert.Less(Quaternion.Angle(final[i],bones[i].localRotation),.001f);Assert.Less(Vector3.Distance(finalP[i],bones[i].localPosition),.00001f);}
            CollectionAssert.AreEqual(new[]{0,1,2,3},new[]{Art61PreviewSequence.Shot(0),Art61PreviewSequence.Shot(5),Art61PreviewSequence.Shot(10),Art61PreviewSequence.Shot(13)});
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(72483,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            Debug.Log("ART61 low decorative pose min ball / knee "+minBall+" / "+minKnee+" peak joint step "+peak);
        }
    }
}
#endif
