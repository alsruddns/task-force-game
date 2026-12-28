using System;
using System.Linq;
using UnityEngine;
namespace TaskForce.Art.CompareBodies
{
    // Original ordinary stationary character pose study; no gameplay/controller or root ownership.
    public sealed class VisualIdleVariationPreview : MonoBehaviour
    {
        public enum Style { Relaxed, GentleSettle, CasualGlance }
        sealed class Limb{public Transform thigh,calf,foot,ball;public Vector3 ankle,marker,pole;public Quaternion rotation;}
        AnimationClip idle;Style style;Transform[] bones;Transform pelvis,spine2,spine3,neck,head,clavL,clavR;Limb[] legs;
        public int BoneCount=>bones?.Length??0;public Transform[] Bones=>bones;public Transform[] BallMarkers=>legs.Select(l=>l.ball).ToArray();public float LastFootResidual{get;private set;}public float ClipLength=>idle.length;
        Transform B(string name)=>bones.Single(b=>b.name==name);
        Limb Leg(string side)=>new Limb{thigh=B("thigh_"+side),calf=B("calf_"+side),foot=B("foot_"+side),ball=B("ball_"+side)};
        public void Initialize(AnimationClip source,Style variant){idle=source;style=variant;bones=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;pelvis=B("pelvis");spine2=B("spine_02");spine3=B("spine_03");neck=B("neck_01");head=B("head");clavL=B("clavicle_l");clavR=B("clavicle_r");legs=new[]{Leg("l"),Leg("r")};Pose(0,false);}
        static float Smooth(float u){u=Mathf.Clamp01(u);return u*u*(3-2*u);}
        static float Pulse(float t,float start,float length){float u=Mathf.Clamp01((t-start)/length);return Mathf.Sin(Mathf.PI*u)*Mathf.Sin(Mathf.PI*u);}
        static void Aim(Transform a,Transform b,Vector3 direction){var old=b.position-a.position;if(old.sqrMagnitude>1e-8f&&direction.sqrMagnitude>1e-8f)a.rotation=Quaternion.FromToRotation(old,direction)*a.rotation;}
        void Solve(Limb l,Vector3 forward){var start=l.thigh.position;float a=Vector3.Distance(start,l.calf.position),b=Vector3.Distance(l.calf.position,l.foot.position);var delta=l.ankle-start;if(delta.sqrMagnitude<1e-8f)return;float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.00002f,a+b-.00002f);var axis=delta.normalized;float x=(a*a-b*b+d*d)/(2*d);var bend=Vector3.ProjectOnPlane(l.pole,axis).normalized;if(bend.sqrMagnitude<.01f)bend=Vector3.ProjectOnPlane(forward,axis).normalized;var knee=start+axis*x+bend*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));Aim(l.thigh,l.calf,knee-start);Aim(l.calf,l.foot,start+axis*d-l.calf.position);l.foot.rotation=l.rotation;}
        public void Pose(float seconds,bool varied)
        {
            if(idle==null)throw new InvalidOperationException("Initialize first");int v=(int)style;var rootP=transform.position;var rootQ=transform.rotation;var rootS=transform.localScale;float offset=v==0?.42f:v==1?1.50f:2.73f;float rate=v==0?.96f:v==1?1.06f:.88f;float phase=varied?seconds*rate+offset:seconds;idle.SampleAnimation(gameObject,Mathf.Repeat(phase,idle.length));transform.SetPositionAndRotation(rootP,rootQ);transform.localScale=rootS;LastFootResidual=0;if(!varied)return;
            var up=transform.up;var forward=Vector3.ProjectOnPlane((legs[0].ball.position-legs[0].foot.position+legs[1].ball.position-legs[1].foot.position)*.5f,up).normalized;if(forward.sqrMagnitude<.5f)forward=transform.forward;var right=Vector3.Cross(up,forward).normalized;
            foreach(var l in legs){l.ankle=l.foot.position;l.marker=l.ball.position;l.rotation=l.foot.rotation;var a=(l.foot.position-l.thigh.position).normalized;l.pole=Vector3.ProjectOnPlane(l.calf.position-l.thigh.position,a).normalized;}
            // Independent, slow, low-amplitude authored upper-body gestures. No external movement.
            float breath=Mathf.Sin(seconds*(v==0?1.46f:v==1?1.18f:1.62f)+v*1.7f);float sway=Mathf.Sin(seconds*(v==0?.82f:v==1?.70f:.91f)+v*2.1f);float glance=v==0?Pulse(seconds,1.0f,2.8f)-.65f*Pulse(seconds,6.1f,2.5f):v==1?-.60f*Pulse(seconds,2.45f,3.2f)+.55f*Pulse(seconds,6.7f,2.1f):Pulse(seconds,.35f,2.5f)-Pulse(seconds,4.6f,2.6f);
            pelvis.position+=right*((v==1?.010f:.013f)*sway)-up*(.0055f+.0020f*breath);spine2.rotation=Quaternion.AngleAxis(1.15f*sway,forward)*Quaternion.AngleAxis(.70f*breath,right)*spine2.rotation;spine3.rotation=Quaternion.AngleAxis(.95f*breath,right)*Quaternion.AngleAxis(.70f*sway,forward)*spine3.rotation;
            neck.rotation=Quaternion.AngleAxis((v==2?2.3f:1.5f)*glance,up)*neck.rotation;head.rotation=Quaternion.AngleAxis((v==2?5.4f:3.7f)*glance,up)*Quaternion.AngleAxis((v==1?1.9f:1.2f)*glance,right)*head.rotation;
            clavL.rotation=Quaternion.AngleAxis(.78f*breath+.55f*sway,forward)*clavL.rotation;clavR.rotation=Quaternion.AngleAxis(-.75f*breath+.38f*sway,forward)*clavR.rotation;
            foreach(var l in legs){Solve(l,forward);LastFootResidual=Mathf.Max(LastFootResidual,Vector3.Distance(l.marker,l.ball.position));}
        }
    }
}
