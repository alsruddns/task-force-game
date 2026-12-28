using System;
using System.Linq;
using UnityEngine;
namespace TaskForce.Art.CompareBodies
{
    // Identical presentation-only trajectory and normalized phase for three visual pipelines.
    [DefaultExecutionOrder(180)]
    public sealed class ComparisonGaitPreview : MonoBehaviour
    {
        public enum Variant{OldGnm,MocapGnm,MocapMpfb,MocapMpfbClaire,MocapMpfbEthan20,MocapMpfbEthan21,MocapMpfbEthan22,MocapMpfbClaire25,MocapMpfbEthan26,MocapMpfbClaire26}
        [SerializeField] Variant variant;
        [SerializeField] AnimationClip idle,walk,jog;
        Transform[] bones;
        Vector3[] ip,wp,jp;
        Quaternion[] iq,wq,jq,previousQ;
        bool ready;
        float t,phase;
        Vector3 start,previousRoot;
        public Variant Style=>variant;
        public AnimationClip Idle=>idle;
        public AnimationClip Walk=>walk;
        public AnimationClip Jog=>jog;
        public float Travel=>Vector3.Distance(start,transform.position);
        public float MaxBoneDelta{get;private set;}
        public float MaxRootStep{get;private set;}
        public float Elapsed=>t;
        public bool Settled=>t>6.4f;
        public void Configure(Variant type,AnimationClip i,AnimationClip w,AnimationClip j){variant=type;idle=i;walk=w;jog=j;}
        public void Initialize()
        {
            if(ready)return;
            bones=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;
            ip=new Vector3[bones.Length];wp=new Vector3[bones.Length];jp=new Vector3[bones.Length];
            iq=new Quaternion[bones.Length];wq=new Quaternion[bones.Length];jq=new Quaternion[bones.Length];previousQ=new Quaternion[bones.Length];
            start=previousRoot=transform.position;phase=.06f;Sample(idle,0,ip,iq);
            for(int n=0;n<bones.Length;n++){bones[n].localPosition=ip[n];bones[n].localRotation=previousQ[n]=iq[n];}
            ready=true;
        }
        void Start()=>Initialize();
        void LateUpdate()=>Step(Mathf.Min(Time.deltaTime,.05f));
        void Sample(AnimationClip c,float time,Vector3[] p,Quaternion[] q)
        {
            var position=transform.position;var rotation=transform.rotation;var scale=transform.localScale;c.SampleAnimation(gameObject,Mathf.Repeat(time,c.length));transform.SetPositionAndRotation(position,rotation);transform.localScale=scale;
            for(int n=0;n<bones.Length;n++){p[n]=bones[n].localPosition;q[n]=bones[n].localRotation;}
        }
        static float Ease(float a){a=Mathf.Clamp01(a);return a*a*(3-2*a);}
        public void Step(float delta)
        {
            Initialize();if(delta<=0)return;t+=delta;
            float gait=Ease((t-.75f)/.65f)*(1-Ease((t-5.45f)/.95f));
            float run=Ease((t-3.85f)/.65f)*(1-Ease((t-5.05f)/.65f));
            // Same source cadence and route speed for all variants; A intentionally not authored for this pace.
            phase=Mathf.Repeat(phase+delta*Mathf.Lerp(60f/61f,.70f*60f/44f,run)*gait,1);
            Sample(idle,t,ip,iq);
            if(gait>0){Sample(walk,phase*walk.length,wp,wq);Sample(jog,phase*jog.length,jp,jq);}
            else{Array.Copy(ip,wp,bones.Length);Array.Copy(ip,jp,bones.Length);Array.Copy(iq,wq,bones.Length);Array.Copy(iq,jq,bones.Length);}
            for(int n=0;n<bones.Length;n++){bones[n].localPosition=Vector3.Lerp(ip[n],Vector3.Lerp(wp[n],jp[n],run),gait);bones[n].localRotation=Quaternion.Slerp(iq[n],Quaternion.Slerp(wq[n],jq[n],run),gait);}
            transform.position+=transform.forward*(Mathf.Lerp(1.581228f*60f/61f,2.611016f*.70f*60f/44f,run)*gait*delta);
            for(int n=0;n<bones.Length;n++){MaxBoneDelta=Mathf.Max(MaxBoneDelta,Quaternion.Angle(previousQ[n],bones[n].localRotation));previousQ[n]=bones[n].localRotation;}
            MaxRootStep=Mathf.Max(MaxRootStep,(transform.position-previousRoot).magnitude);previousRoot=transform.position;
        }
    }
}
