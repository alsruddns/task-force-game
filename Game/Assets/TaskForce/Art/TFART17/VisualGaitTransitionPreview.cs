using System;
using System.Linq;
using UnityEngine;
namespace TaskForce.Art.CompareBodies
{
    /// <summary>Presentation-only pose transition. No movement commands, root-motion ownership or gameplay coupling.</summary>
    [DefaultExecutionOrder(181)]
    public sealed class VisualGaitTransitionPreview : MonoBehaviour
    {
        public enum Mode { Idle, Walk, Jog }
        [SerializeField] AnimationClip idle,walk,jog;
        Transform[] bones;
        Vector3[] fromP,targetP;
        Quaternion[] fromQ,targetQ,priorQ;
        float[] costWeight;
        Mode mode;
        float phase,blendTime,blendLength,elapsed;
        bool ready,manual;
        public AnimationClip Idle=>idle;
        public AnimationClip Walk=>walk;
        public AnimationClip Jog=>jog;
        public Mode Current=>mode;
        public bool IsBlending=>blendTime<blendLength;
        public float MaxJointStep{get;private set;}
        public int BoneCount=>bones==null?0:bones.Length;
        public int Samples{get;private set;}
        public void Configure(AnimationClip i,AnimationClip w,AnimationClip j){idle=i;walk=w;jog=j;}
        public void SetManual(bool value)=>manual=value;
        public void Initialize()
        {
            if(ready)return;
            bones=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;
            fromP=new Vector3[bones.Length];targetP=new Vector3[bones.Length];fromQ=new Quaternion[bones.Length];targetQ=new Quaternion[bones.Length];priorQ=new Quaternion[bones.Length];
            costWeight=bones.Select(b=>b.name.Contains("thigh")||b.name.Contains("calf")||b.name.Contains("foot")||b.name.Contains("ball")||b.name.Contains("pelvis")?2.2f:b.name.Contains("upperarm")||b.name.Contains("lowerarm")?1.2f:.65f).ToArray();
            mode=Mode.Idle;phase=0;blendTime=blendLength=0;
            Sample(idle,0,targetP,targetQ);Apply(targetP,targetQ);
            Array.Copy(targetP,fromP,bones.Length);Array.Copy(targetQ,fromQ,bones.Length);Array.Copy(targetQ,priorQ,bones.Length);ready=true;
        }
        void Start()=>Initialize();
        void LateUpdate()
        {
            if(manual)return;
            float dt=Mathf.Min(Time.deltaTime,.05f);elapsed+=dt;SetMode(Timeline(elapsed));Step(dt);
        }
        public static Mode Timeline(float t)=>t<.75f||t>=5.45f?Mode.Idle:t<3.85f||t>=5.05f?Mode.Walk:Mode.Jog;
        // This value is only the declared comparison-route pace; no production simulation or control is present.
        public static float PreviewPace(Mode m)=>m==Mode.Walk?1.581228f*60f/61f:m==Mode.Jog?2.611016f*.70f*60f/44f:0;
        AnimationClip Clip(Mode m)=>m==Mode.Walk?walk:m==Mode.Jog?jog:idle;
        float Cadence(Mode m)=>m==Mode.Walk?60f/61f:m==Mode.Jog?.70f*60f/44f:1f/idle.length;
        void Sample(AnimationClip clip,float normalized,Vector3[] p,Quaternion[] q)
        {
            var pos=transform.position;var rot=transform.rotation;var scale=transform.localScale;
            clip.SampleAnimation(gameObject,Mathf.Repeat(normalized,1)*clip.length);
            transform.SetPositionAndRotation(pos,rot);transform.localScale=scale;
            for(int n=0;n<bones.Length;n++){p[n]=bones[n].localPosition;q[n]=bones[n].localRotation;}
            Samples++;
        }
        void Apply(Vector3[] p,Quaternion[] q){for(int n=0;n<bones.Length;n++){bones[n].localPosition=p[n];bones[n].localRotation=q[n];}}
        public void SetMode(Mode next)
        {
            Initialize();if(mode==next)return;var old=mode;
            for(int n=0;n<bones.Length;n++){fromP[n]=bones[n].localPosition;fromQ[n]=bones[n].localRotation;}
            // Search an existing clip for the closest current pose only at a visual state change.
            // For walk/jog preserve the left/right cycle phase by limiting the search window.
            bool sameGait=old!=Mode.Idle&&next!=Mode.Idle;float best=float.PositiveInfinity,bestPhase=phase;
            int candidates=sameGait?7:16;
            for(int j=0;j<candidates;j++)
            {
                float candidate=sameGait?Mathf.Repeat(phase+(j-3)*.025f,1):j/(float)candidates;
                Sample(Clip(next),candidate,targetP,targetQ);
                float score=0;
                for(int n=0;n<bones.Length;n++)
                {
                    float angle=Quaternion.Angle(fromQ[n],targetQ[n]);
                    score+=costWeight[n]*(angle*angle+Vector3.SqrMagnitude(fromP[n]-targetP[n])*4500);
                }
                if(sameGait)score+=Mathf.Abs(j-3)*180;
                if(score<best){best=score;bestPhase=candidate;}
            }
            Apply(fromP,fromQ);phase=bestPhase;mode=next;blendTime=0;
            // Short visual response only; external root positions are never adjusted for blend weights.
            blendLength=next==Mode.Idle?.28f:old==Mode.Idle?.20f:.24f;
        }
        public void Step(float dt)
        {
            Initialize();if(dt<=0)return;
            phase=Mathf.Repeat(phase+dt*Cadence(mode),1);
            Sample(Clip(mode),phase,targetP,targetQ);
            blendTime=Mathf.Min(blendTime+dt,blendLength);
            float a=blendLength<=0?1:Mathf.Clamp01(blendTime/blendLength);a=a*a*(3-2*a);
            for(int n=0;n<bones.Length;n++)
            {
                bones[n].localPosition=Vector3.Lerp(fromP[n],targetP[n],a);bones[n].localRotation=Quaternion.Slerp(fromQ[n],targetQ[n],a);
                MaxJointStep=Mathf.Max(MaxJointStep,Quaternion.Angle(priorQ[n],bones[n].localRotation));priorQ[n]=bones[n].localRotation;
            }
        }
    }
}
