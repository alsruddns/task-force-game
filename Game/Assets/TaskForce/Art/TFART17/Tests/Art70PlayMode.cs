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
    public sealed class Art70PlayMode
    {
        static float Angle(Quaternion a,Quaternion b){var q=Quaternion.Inverse(a)*b;return 2*Mathf.Atan2(Mathf.Sqrt(q.x*q.x+q.y*q.y+q.z*q.z),Mathf.Abs(q.w))*Mathf.Rad2Deg;}
        [UnityTest] public IEnumerator OrdinaryIdleVariationDesynchronizesSharedSourceAndKeepsRootAndContact()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var units=new[]{GameObject.Find("Ethan51"),GameObject.Find("Claire26"),GameObject.Find("Noah33")};var gait=units.Select(g=>g.GetComponent<VisualGaitTransitionPreview>()).ToArray();Assert.AreSame(gait[0].Idle,gait[2].Idle);var p=new VisualIdleVariationPreview[3];var origin=new Vector3[3];var rootQ=Quaternion.Euler(0,180,0);var meshRefs=new Mesh[3][];
            for(int i=0;i<3;i++){var g=units[i];gait[i].SetManual(true);gait[i].enabled=false;origin[i]=new Vector3(i*2,0,0);g.transform.SetPositionAndRotation(origin[i],rootQ);var lod=g.GetComponent<DistanceMeshPreview>();lod.Apply(false);meshRefs[i]=lod.Parts.Select(q=>q.renderer.sharedMesh).ToArray();p[i]=g.AddComponent<VisualIdleVariationPreview>();p[i].Initialize(gait[i].Idle,(VisualIdleVariationPreview.Style)i);Assert.AreEqual(53,p[i].BoneCount);}
            float baseline=0,varied=0,residual=0,peak=0;var prior=p.Select(x=>x.Bones.Select(b=>b.localRotation).ToArray()).ToArray();
            for(int f=0;f<270;f++){float t=f/60f;for(int variant=0;variant<2;variant++){for(int i=0;i<3;i++){p[i].Pose(t,variant==1);Assert.Less(Vector3.Distance(origin[i],units[i].transform.position),1e-6f);Assert.Less(Angle(rootQ,units[i].transform.rotation),.001f);residual=Mathf.Max(residual,p[i].LastFootResidual);if(variant==1){for(int j=0;j<53;j++){var b=p[i].Bones[j];Assert.IsTrue(float.IsFinite(b.localPosition.x)&&float.IsFinite(b.localRotation.w));if(f>0)peak=Mathf.Max(peak,Angle(prior[i][j],b.localRotation));prior[i][j]=b.localRotation;}foreach(var b in p[i].BallMarkers)Assert.Greater(b.position.y,0f);}}
                float diff=0;foreach(var b in p[0].Bones)diff=Mathf.Max(diff,Angle(b.localRotation,p[2].Bones.Single(x=>x.name==b.name).localRotation));if(variant==0)baseline=Mathf.Max(baseline,diff);else varied=Mathf.Max(varied,diff);}}
            Assert.Less(baseline,.001f);Assert.Greater(varied,2f);Assert.Less(residual,.002f);Assert.Less(peak,1.5f);for(int i=0;i<3;i++){CollectionAssert.AreEqual(meshRefs[i],units[i].GetComponent<DistanceMeshPreview>().Parts.Select(q=>q.renderer.sharedMesh).ToArray());Assert.IsNotNull(gait[i].Walk);Assert.IsNotNull(gait[i].Jog);p[i].Pose(0,false);}
            Debug.Log("ART70_RUNTIME_PASS source synchronization "+baseline+" independent variation "+varied+" foot residual "+residual+" peak local step "+peak);
        }
    }
}
#endif
