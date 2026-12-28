using System;
using System.Linq;
using UnityEngine;
namespace TaskForce.Art.MocapMotion
{
    // Ordinary locomotion visual-only proof. No navigation, gameplay speed or combat operations.
    [DefaultExecutionOrder(170)]
    public sealed class MocapMotionPreview : MonoBehaviour
    {
        [SerializeField] AnimationClip naturalWalk,naturalJog;
        [SerializeField] bool jogging;
        [SerializeField] float idleOffset;
        Transform[] bones;
        Transform leftFoot,rightFoot,leftToe,rightToe,leftHand,rightHand,leftElbow,rightElbow,spine;
        AnimationClip idle;
        Vector3[] idleP,walkP,jogP;
        Quaternion[] idleQ,walkQ,jogQ,prevQ;
        Vector3 origin,previousL,previousR,previousRoot;
        float phase,elapsed,floor;
        bool ready,previousLeftContact,previousRightContact;
        public float Travel=>Vector3.Distance(origin,transform.position);
        public float Elapsed=>elapsed;
        public float Gait{get;private set;}
        public float Jog{get;private set;}
        public float MaxRootStep{get;private set;}
        public float MaxBoneDelta{get;private set;}
        public float MaxStride{get;private set;}
        public float MaxFootLift{get;private set;}
        public float MinFootGroundOffset{get;private set;}=float.MaxValue;
        public float MaxContactStep{get;private set;}
        public float MinHandLateral{get;private set;}=float.MaxValue;
        public float MinHandTorso{get;private set;}=float.MaxValue;
        public float MaxUpperArmSwing{get;private set;}
        public float MaxElbowFlex{get;private set;}
        public int ContactSamples{get;private set;}
        public bool Settled=>elapsed>6.6f&&Gait<.001f;
        public AnimationClip WalkClip=>naturalWalk;
        public AnimationClip JogClip=>naturalJog;
        public void Configure(AnimationClip walk,AnimationClip jog,bool doJog,float offset){naturalWalk=walk;naturalJog=jog;jogging=doJog;idleOffset=offset;}
        Transform B(string n)=>bones.Single(x=>x.name==n);
        public void Initialize()
        {
            if(ready)return;
            idle=GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Idle");
            bones=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;
            leftFoot=B("left_foot");rightFoot=B("right_foot");leftToe=B("left_toe_base");rightToe=B("right_toe_base");leftHand=B("left_hand");rightHand=B("right_hand");leftElbow=B("left_elbow");rightElbow=B("right_elbow");spine=B("spine_2");
            idleP=new Vector3[bones.Length];walkP=new Vector3[bones.Length];jogP=new Vector3[bones.Length];
            idleQ=new Quaternion[bones.Length];walkQ=new Quaternion[bones.Length];jogQ=new Quaternion[bones.Length];prevQ=new Quaternion[bones.Length];
            origin=previousRoot=transform.position;phase=Mathf.Repeat(.06f+idleOffset*.44f,1);
            Sample(idle,idleOffset,idleP,idleQ);
            for(int i=0;i<bones.Length;i++){bones[i].localRotation=idleQ[i];bones[i].localPosition=idleP[i];prevQ[i]=idleQ[i];}
            floor=Mathf.Min(leftToe.position.y,rightToe.position.y);previousL=leftToe.position;previousR=rightToe.position;
            previousLeftContact=previousRightContact=true;ready=true;
        }
        void Start()=>Initialize();
        void LateUpdate()=>Step(Mathf.Min(Time.deltaTime,.05f));
        void Sample(AnimationClip c,float t,Vector3[] p,Quaternion[] q)
        {
            var pos=transform.position;var r=transform.rotation;var scale=transform.localScale;
            c.SampleAnimation(gameObject,Mathf.Repeat(t,c.length));
            transform.SetPositionAndRotation(pos,r);transform.localScale=scale;
            for(int i=0;i<bones.Length;i++){p[i]=bones[i].localPosition;q[i]=bones[i].localRotation;}
        }
        static float Smooth(float x){x=Mathf.Clamp01(x);return x*x*(3-2*x);}
        public void Step(float dt)
        {
            Initialize();if(dt<=0)return;elapsed+=dt;
            Gait=Smooth((elapsed-.75f)/.65f)*(1-Smooth((elapsed-5.45f)/.95f));
            Jog=jogging?Smooth((elapsed-3.5f)/.65f)*(1-Smooth((elapsed-5.05f)/.65f)):0;
            // Captured ground speed/cadence coupled to visual stride, scaled for the slower jog presentation.
            float rate=Mathf.Lerp(1f/naturalWalk.length,.70f/naturalJog.length,Jog)*Gait;
            phase=Mathf.Repeat(phase+dt*rate,1);
            Sample(idle,elapsed+idleOffset,idleP,idleQ);
            if(Gait>0)
            {
                Sample(naturalWalk,phase*naturalWalk.length,walkP,walkQ);Sample(naturalJog,phase*naturalJog.length,jogP,jogQ);
            }
            else{Array.Copy(idleP,walkP,bones.Length);Array.Copy(idleP,jogP,bones.Length);Array.Copy(idleQ,walkQ,bones.Length);Array.Copy(idleQ,jogQ,bones.Length);}
            for(int i=0;i<bones.Length;i++)
            {
                bones[i].localPosition=Vector3.Lerp(idleP[i],Vector3.Lerp(walkP[i],jogP[i],Jog),Gait);
                bones[i].localRotation=Quaternion.Slerp(idleQ[i],Quaternion.Slerp(walkQ[i],jogQ[i],Jog),Gait);
            }
            var step=transform.forward*(Mathf.Lerp(1.59816f,3.15319f*.70f/naturalJog.length,Jog)*Gait*dt)*(transform.localScale.magnitude/Mathf.Sqrt(3));
            // A small correction for captured stance-foot drift, never a teleport or constant ankle lock.
            transform.position+=step;
            bool lg=leftToe.position.y-floor<.04f,rg=rightToe.position.y-floor<.04f;
            if(Gait>.2f)
            {
                var l=previousL-leftToe.position;var r=previousR-rightToe.position;l.y=r.y=0;
                bool lc=lg&&previousLeftContact,rc=rg&&previousRightContact;
                if(lc||rc)
                {
                    var d=lc&&rc?(l.magnitude<r.magnitude?l:r):lc?l:r;
                    transform.position+=Vector3.ClampMagnitude(d,dt*.40f);
                    if(lc){var a=leftToe.position-previousL;a.y=0;MaxContactStep=Mathf.Max(MaxContactStep,a.magnitude);ContactSamples++;}
                    if(rc){var a=rightToe.position-previousR;a.y=0;MaxContactStep=Mathf.Max(MaxContactStep,a.magnitude);ContactSamples++;}
                }
            }
            previousL=leftToe.position;previousR=rightToe.position;previousLeftContact=lg;previousRightContact=rg;
            MaxStride=Mathf.Max(MaxStride,Mathf.Abs(Vector3.Dot(leftFoot.position-rightFoot.position,transform.forward)));
            MaxFootLift=Mathf.Max(MaxFootLift,Mathf.Max(previousL.y-floor,previousR.y-floor));
            MinFootGroundOffset=Mathf.Min(MinFootGroundOffset,Mathf.Min(previousL.y-floor,previousR.y-floor));
            MaxRootStep=Mathf.Max(MaxRootStep,(transform.position-previousRoot).magnitude);previousRoot=transform.position;
            for(int i=0;i<bones.Length;i++){MaxBoneDelta=Mathf.Max(MaxBoneDelta,Quaternion.Angle(prevQ[i],bones[i].localRotation));prevQ[i]=bones[i].localRotation;}
            var torso=spine.position;
            MinHandLateral=Mathf.Min(MinHandLateral,Mathf.Abs(Vector3.Dot(leftHand.position-torso,transform.right)),Mathf.Abs(Vector3.Dot(rightHand.position-torso,transform.right)));
            MinHandTorso=Mathf.Min(MinHandTorso,Vector3.Distance(leftHand.position,torso),Vector3.Distance(rightHand.position,torso));
            foreach(string s in new[]{"left","right"})
            {
                var shoulder=B(s+"_arm").position;var elbow=B(s+"_elbow").position;var hand=B(s+"_hand").position;
                MaxUpperArmSwing=Mathf.Max(MaxUpperArmSwing,Mathf.Abs(Vector3.Dot(elbow-shoulder,transform.forward)));
                MaxElbowFlex=Mathf.Max(MaxElbowFlex,Vector3.Angle(elbow-shoulder,hand-elbow));
            }
        }
    }
}
