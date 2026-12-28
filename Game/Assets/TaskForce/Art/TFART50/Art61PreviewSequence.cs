using System;
using System.Linq;
using UnityEngine;
using TaskForce.Art.CompareBodies;
using TaskForce.Art.DistancePreview;

namespace TaskForce.Art.SlicePreview
{
    // Presentation-only timeline on the existing art fixture. No gameplay state, input, tools,
    // combat, navigation, or effects. Scene capture owns the externally illustrated model placement.
    public sealed class Art61PreviewSequence
    {
        public const float Duration=14f,SettleStart=4.9f,LowStart=5.2f,LowEnd=8.92f;
        readonly GameObject[] actors;
        readonly VisualGaitTransitionPreview[] tracks;
        readonly Vector3[] anchors;
        readonly int claire;
        VisualFloorPosePreview low;
        Transform[] lowBones;
        Vector3[] blendFromP;
        Quaternion[] blendFromQ;
        public GameObject[] Actors=>actors;
        public GameObject Claire=>actors[claire];
        public VisualFloorPosePreview LowPose=>low;
        public Art61PreviewSequence(Art50Slice study)
        {
            study.SetManual(true);study.Initialize();study.Feedback.Apply(false,true);
            actors=study.Actors;anchors=actors.Select(a=>a.transform.position).ToArray();tracks=actors.Select(a=>a.GetComponent<VisualGaitTransitionPreview>()).ToArray();
            claire=Array.FindIndex(actors,a=>a.name=="Claire26");if(claire<0)throw new Exception("Original Claire absent");
            foreach(var g in actors)g.GetComponent<DistanceMeshPreview>().Apply(false);
            foreach(var t in tracks){t.SetManual(true);t.Initialize();}
        }
        public Vector3 ExternalPosition(int i,float t)
        {
            float start=1.1f+(i%3)*.23f;return anchors[i]+Vector3.left*(Mathf.Clamp(t-start,0,3)*VisualGaitTransitionPreview.PreviewPace(VisualGaitTransitionPreview.Mode.Walk));
        }
        public void Step(float t,float dt)
        {
            for(int i=0;i<actors.Length;i++){
                float start=1.1f+(i%3)*.23f,end=start+3f;actors[i].transform.position=ExternalPosition(i,t);
                if(i!=claire||t<SettleStart){tracks[i].SetMode(t>=start&&t<end?VisualGaitTransitionPreview.Mode.Walk:VisualGaitTransitionPreview.Mode.Idle);tracks[i].Step(dt);continue;}
                if(low==null){
                    lowBones=actors[i].GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
                    blendFromP=lowBones.Select(b=>b.localPosition).ToArray();blendFromQ=lowBones.Select(b=>b.localRotation).ToArray();
                    low=actors[i].AddComponent<VisualFloorPosePreview>();low.Initialize(tracks[i].Idle);
                }
                low.Pose(t-LowStart);
                if(t<LowStart){float a=Mathf.Clamp01((t-SettleStart)/(LowStart-SettleStart));a=a*a*(3-2*a);
                    for(int j=0;j<lowBones.Length;j++){lowBones[j].localPosition=Vector3.Lerp(blendFromP[j],lowBones[j].localPosition,a);lowBones[j].localRotation=Quaternion.Slerp(blendFromQ[j],lowBones[j].localRotation,a);}
                }
            }
        }
        // Four edit-only camera shots: city day, generic low pose, city night, harbor night.
        public static int Shot(float time)=>time<4.5f?0:time<9.25f?1:time<11.5f?2:3;
        public static bool Night(int shot)=>shot>=2;
        public static void CameraPose(Camera c,int shot,Vector3 clairePosition)
        {
            Vector3 center,offset;float size;
            if(shot==1){center=clairePosition+new Vector3(.15f,.45f,1.20f);offset=new Vector3(11,29,-19);size=5.4f;}
            else if(shot==3){center=new Vector3(-28f,.3f,21.8f);offset=new Vector3(15,34,-22);size=13f;}
            else{center=new Vector3(8.2f,.35f,2.1f);offset=new Vector3(11,29,-19);size=15.5f;}
            c.transform.position=center+offset;c.transform.LookAt(center);c.orthographicSize=size;c.aspect=16f/9;
        }
    }
}
