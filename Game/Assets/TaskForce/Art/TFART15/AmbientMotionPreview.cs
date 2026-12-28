using System;
using System.Linq;
using UnityEngine;
namespace TaskForce.Art.CalmMotion
{
    // Isolated visual fixture. No game-state, navigation, weapon, collision or tactical behavior.
    // Uses existing authored skeletal clips as samples, with deterministic continuous presentation blending.
    [DefaultExecutionOrder(150)]
    public sealed class AmbientMotionPreview : MonoBehaviour
    {
        public enum Route { Idle, Stroll, Jog }
        [SerializeField] Route route;
        [SerializeField] float variant;
        [SerializeField] float turnDegrees=20;
        Animator animator;
        AnimationClip idle,walk,run;
        Transform[] bones;
        Transform leftFoot,rightFoot,leftHand,rightHand,spine,head,neck;
        Vector3[] idleP,walkP,runP;
        Quaternion[] idleQ,walkQ,runQ,previousQ;
        Vector3 origin,previousRoot,anchor,previousLeft,previousRight;
        Quaternion originalYaw;
        float elapsed,phase,referenceFloor;
        bool initialized,hasAnchor,previousLeftGrounded,previousRightGrounded;
        int planted=-1;
        public Route Style=>route;
        public float Elapsed=>elapsed;
        public float Travel=>Vector3.Distance(origin,transform.position);
        public float PeakFrameRootDelta{get;private set;}
        public float PeakBoneDegrees{get;private set;}
        public float PeakAnchorSlip{get;private set;}
        public float PeakOtherFootSlip{get;private set;}
        public float PeakAnkleSpan{get;private set;}
        public float PeakAirborneHeight{get;private set;}
        public float MinimumHandTorsoDistance{get;private set;}=float.MaxValue;
        public float LowestAnkleOffset{get;private set;}=float.MaxValue;
        public int PlantSamples{get;private set;}
        public int PlantChanges{get;private set;}
        public float GaitWeight{get;private set;}
        public float RunWeight{get;private set;}
        public bool Settled=>elapsed>=6.3f&&GaitWeight<.0001f;
        public void Configure(Route type,float offset,float yaw){route=type;variant=offset;turnDegrees=yaw;}
        Transform Bone(string n)=>bones.Single(b=>b.name==n);
        public void Initialize()
        {
            if(initialized)return;
            animator=GetComponent<Animator>();
            var clips=animator.runtimeAnimatorController.animationClips;
            idle=clips.Single(c=>c.name=="Idle");walk=clips.Single(c=>c.name=="Walk");run=clips.Single(c=>c.name=="Run");
            var baseSkin=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s=>s.name=="Base_Combined");
            bones=baseSkin.bones;leftFoot=Bone("left_foot");rightFoot=Bone("right_foot");leftHand=Bone("left_hand");rightHand=Bone("right_hand");spine=Bone("spine_2");head=Bone("head");neck=Bone("neck");
            idleP=new Vector3[bones.Length];walkP=new Vector3[bones.Length];runP=new Vector3[bones.Length];
            idleQ=new Quaternion[bones.Length];walkQ=new Quaternion[bones.Length];runQ=new Quaternion[bones.Length];previousQ=new Quaternion[bones.Length];
            origin=previousRoot=transform.position;originalYaw=transform.rotation;phase=.12f;
            Sample(idle,variant%idle.length,idleP,idleQ);
            ApplyPose(0,0);
            referenceFloor=Mathf.Min(leftFoot.position.y,rightFoot.position.y);previousLeft=leftFoot.position;previousRight=rightFoot.position;previousLeftGrounded=previousRightGrounded=true;
            for(int i=0;i<bones.Length;i++)previousQ[i]=bones[i].localRotation;
            initialized=true;
        }
        void Start()=>Initialize();
        void LateUpdate()=>Step(Mathf.Min(Time.deltaTime,.05f));
        void Sample(AnimationClip clip,float time,Vector3[] p,Quaternion[] q)
        {
            var pos=transform.position;var rot=transform.rotation;
            clip.SampleAnimation(gameObject,time);
            transform.SetPositionAndRotation(pos,rot);
            for(int i=0;i<bones.Length;i++){p[i]=bones[i].localPosition;q[i]=bones[i].localRotation;}
        }
        static float Ease(float x){x=Mathf.Clamp01(x);return x*x*(3-2*x);}
        void ApplyPose(float gait,float jogging)
        {
            for(int i=0;i<bones.Length;i++)
            {
                var p=Vector3.Lerp(walkP[i],runP[i],jogging);var q=Quaternion.Slerp(walkQ[i],runQ[i],jogging);
                bones[i].localPosition=Vector3.Lerp(idleP[i],p,gait);
                bones[i].localRotation=gait<=.00001f?idleQ[i]:Quaternion.Slerp(idleQ[i],q,gait);
            }
        }
        public void Step(float delta)
        {
            Initialize();if(delta<=0)return;elapsed+=delta;
            // Smooth cadence envelope, not a gameplay movement acceleration rule.
            GaitWeight=route==Route.Idle?0:Ease((elapsed-1.1f)/.8f)*(1-Ease((elapsed-5.15f)/1.05f));
            RunWeight=route==Route.Jog?Ease((elapsed-2.8f)/.85f)*(1-Ease((elapsed-4.65f)/.65f)):0;
            phase=Mathf.Repeat(phase+delta*Mathf.Lerp(1/walk.length,1/run.length,RunWeight)*GaitWeight,1);
            float yaw=turnDegrees*Ease((elapsed-1.5f)/1.8f)*(route==Route.Idle?0:1);
            transform.rotation=Quaternion.AngleAxis(yaw,Vector3.up)*originalYaw;
            Sample(idle,Mathf.Repeat(elapsed+variant,idle.length),idleP,idleQ);
            if(GaitWeight>0)
            {
                Sample(walk,phase*walk.length,walkP,walkQ);
                Sample(run,phase*run.length,runP,runQ);
            }
            else {Array.Copy(idleP,walkP,bones.Length);Array.Copy(idleP,runP,bones.Length);Array.Copy(idleQ,walkQ,bones.Length);Array.Copy(idleQ,runQ,bones.Length);}
            ApplyPose(GaitWeight,RunWeight);
            // Original low-amplitude ambient gesture layers: independent breathing/weight shift timing and casual glance.
            float quiet=1-GaitWeight;float t=elapsed+variant;
            float glance=Mathf.Sin(t*1.1f)*Mathf.Sin(t*.51f)*quiet;
            head.rotation=Quaternion.AngleAxis(12*glance,Vector3.up)*head.rotation;
            neck.rotation=Quaternion.AngleAxis(2.2f*Mathf.Sin(t*.79f)*quiet,transform.right)*neck.rotation;
            spine.rotation=Quaternion.AngleAxis(2.4f*Mathf.Sin(t*.93f)*quiet,transform.forward)*spine.rotation;
            var oldL=leftFoot.position;var oldR=rightFoot.position;
            float lh=oldL.y-referenceFloor,rh=oldR.y-referenceFloor;
            bool lg=lh<.028f,rg=rh<.028f;
            int choice=planted==0&&lg?0:planted==1&&rg?1:lg&&rg?(lh<=rh?0:1):lg?0:rg?1:-1;
            if(route!=Route.Idle&&GaitWeight>.015f)
            {
                // Hold a continuous support foot in world space throughout its contact interval.
                if(choice>=0)
                {
                    Vector3 selected=choice==0?oldL:oldR;
                    if(!hasAnchor||choice!=planted){anchor=selected;hasAnchor=true;PlantChanges++;}
                    else
                    {
                        var d=anchor-selected;d.y=0;
                        // Bounds avoid teleport if authored animation data is wrong; residual stays measurable.
                        d=Vector3.ClampMagnitude(d,delta*3.0f);
                        transform.position+=d;
                    }
                    planted=choice;
                    Vector3 after=(choice==0?leftFoot:rightFoot).position-anchor;after.y=0;
                    PeakAnchorSlip=Mathf.Max(PeakAnchorSlip,after.magnitude);PlantSamples++;
                    if(lg&&rg&&previousLeftGrounded&&previousRightGrounded)
                    {
                        var other=(choice==0?rightFoot:leftFoot).position-(choice==0?previousRight:previousLeft);other.y=0;
                        PeakOtherFootSlip=Mathf.Max(PeakOtherFootSlip,other.magnitude);
                    }
                }
                else
                {
                    hasAnchor=false;planted=-1;
                    transform.position+=transform.forward*(Mathf.Lerp(.63f,1.65f,RunWeight)*GaitWeight*delta);
                }
            }
            else {hasAnchor=false;planted=-1;}
            previousLeft=leftFoot.position;previousRight=rightFoot.position;previousLeftGrounded=lg;previousRightGrounded=rg; PeakAnkleSpan=Mathf.Max(PeakAnkleSpan,Mathf.Abs(Vector3.Dot(previousLeft-previousRight,transform.forward))); PeakAirborneHeight=Mathf.Max(PeakAirborneHeight,Mathf.Max(lh,rh)); PeakFrameRootDelta=Mathf.Max(PeakFrameRootDelta,(transform.position-previousRoot).magnitude);
            previousRoot=transform.position;
            for(int i=0;i<bones.Length;i++){PeakBoneDegrees=Mathf.Max(PeakBoneDegrees,Quaternion.Angle(previousQ[i],bones[i].localRotation));previousQ[i]=bones[i].localRotation;}
            MinimumHandTorsoDistance=Mathf.Min(MinimumHandTorsoDistance,Vector3.Distance(leftHand.position,spine.position),Vector3.Distance(rightHand.position,spine.position));
            LowestAnkleOffset=Mathf.Min(LowestAnkleOffset,leftFoot.position.y-referenceFloor,rightFoot.position.y-referenceFloor);
        }
    }
}
