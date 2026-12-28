using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Art.CompareBodies
{
    /// <summary>Original noncombat, presentation-only jump pose study on the approved native rig.
    /// External preview author owns root position and timing. Does not move the actor or control any game state.</summary>
    public sealed class VisualJumpPosePreview : MonoBehaviour
    {
        Transform[] bones; Vector3[] restP; Quaternion[] restQ;
        Transform pelvis,spine,chest;
        Limb[] legs,arms;
        Vector3 forward,right;
        public Vector3 Forward=>transform.TransformDirection(forward);
        public bool Ready=>bones!=null;
        public int BoneCount=>bones?.Length??0;
        sealed class Limb
        {
            public Transform upper,lower,end,ball;
            public Vector3 ankle,pole,upperDir,lowerDir;
            public Quaternion ankleRot;
        }
        public void Initialize(AnimationClip idle)
        {
            var pos=transform.position;var rot=transform.rotation;var scale=transform.localScale;
            idle.SampleAnimation(gameObject,0);transform.SetPositionAndRotation(pos,rot);transform.localScale=scale;
            bones=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;
            restP=bones.Select(b=>b.localPosition).ToArray();restQ=bones.Select(b=>b.localRotation).ToArray();
            pelvis=B("pelvis");spine=B("spine_01");chest=B("spine_03");
            forward=Vector3.ProjectOnPlane((B("ball_l").position-B("foot_l").position+B("ball_r").position-B("foot_r").position)*.5f,transform.up).normalized;
            if(forward.sqrMagnitude<.5f)forward=transform.forward;
            right=Vector3.Cross(transform.up,forward).normalized;
            forward=transform.InverseTransformDirection(forward);right=transform.InverseTransformDirection(right);

            legs=new[]{Leg("l"),Leg("r")};arms=new[]{Arm("l"),Arm("r")};
        }
        Transform B(string name)=>bones.Single(b=>b.name==name);
        Limb Leg(string s)
        {
            var l=new Limb{upper=B("thigh_"+s),lower=B("calf_"+s),end=B("foot_"+s),ball=B("ball_"+s)};
            l.ankle=transform.InverseTransformPoint(l.end.position);l.ankleRot=Quaternion.Inverse(transform.rotation)*l.end.rotation;
            var direction=(l.end.position-l.upper.position).normalized;
            l.pole=transform.InverseTransformDirection(Vector3.ProjectOnPlane(l.lower.position-l.upper.position,direction).normalized);
            return l;
        }
        Limb Arm(string s)
        {
            var l=new Limb{upper=B("upperarm_"+s),lower=B("lowerarm_"+s),end=B("hand_"+s)};
            l.upperDir=transform.InverseTransformDirection((l.lower.position-l.upper.position).normalized);
            l.lowerDir=transform.InverseTransformDirection((l.end.position-l.lower.position).normalized);
            return l;
        }
        static float Key(float t,float[] times,float[] values)
        {
            for(int i=1;i<times.Length;i++)if(t<=times[i]){
                float x=Mathf.Clamp01((t-times[i-1])/(times[i]-times[i-1]));x=x*x*(3-2*x);
                return Mathf.Lerp(values[i-1],values[i],x);
            }
            return values[values.Length-1];
        }
        static readonly float[] Times={0,.23f,.39f,.52f,.70f,.88f,1.02f,1.17f,1.50f,1.75f};
        static readonly float[] Hip={0,-.205f,-.035f,-.045f,-.115f,-.045f,0,-.19f,-.025f,0};
        static readonly float[] Lean={0,23,8,7,12,10,4,24,7,0};
        static readonly float[] UpperAngles={0,-37,65,105,83,39,14,-8,5,0};
        static readonly float[] LowerAngles={0,-19,89,132,118,64,33,-4,10,0};
        static readonly float[] Tuck={0,0,0,.045f,.14f,.065f,0,0,0,0};
        static readonly float[] Weight={0,1,1,1,1,1,1,1,.25f,0};
        static void Aim(Transform a,Transform b,Vector3 wanted)
        {
            var d=b.position-a.position;
            if(d.sqrMagnitude>1e-8f&&wanted.sqrMagnitude>1e-8f)a.rotation=Quaternion.FromToRotation(d,wanted)*a.rotation;
        }
        void SolveLeg(Limb l,Vector3 target,Vector3 pole,Quaternion footRot)
        {
            var start=l.upper.position;float a=Vector3.Distance(start,l.lower.position),b=Vector3.Distance(l.lower.position,l.end.position);
            Vector3 diff=target-start;float d=Mathf.Clamp(diff.magnitude,Mathf.Abs(a-b)+.00001f,a+b-.00001f);
            Vector3 axis=diff.normalized;float x=(a*a-b*b+d*d)/(2*d);
            Vector3 bend=Vector3.ProjectOnPlane(pole,axis).normalized;
            if(bend.sqrMagnitude<.01f)bend=Vector3.ProjectOnPlane(transform.forward,axis).normalized;
            var knee=start+axis*x+bend*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            Aim(l.upper,l.lower,knee-start);Aim(l.lower,l.end,target-l.lower.position);l.end.rotation=footRot;
        }
        public void Pose(float t)
        {
            if(!Ready)throw new InvalidOperationException("Initialize first");
            for(int i=0;i<bones.Length;i++){bones[i].localPosition=restP[i];bones[i].localRotation=restQ[i];}
            if(t<=0||t>=1.75f)return;
            float w=Key(t,Times,Weight),hip=Key(t,Times,Hip),lean=Key(t,Times,Lean),upperAngle=Key(t,Times,UpperAngles)*Mathf.Deg2Rad,lowerAngle=Key(t,Times,LowerAngles)*Mathf.Deg2Rad,tuck=Key(t,Times,Tuck);
            var f=transform.TransformDirection(forward);var r=transform.TransformDirection(right);var up=transform.up;
            pelvis.position+=up*hip-f*(Mathf.Max(0,-hip)*.22f);
            spine.rotation=Quaternion.AngleAxis(lean*.70f,r)*spine.rotation;
            chest.rotation=Quaternion.AngleAxis(lean*.30f,r)*chest.rotation;
            for(int i=0;i<2;i++){
                var l=legs[i];float side=i==0?-1:1;
                var target=transform.TransformPoint(l.ankle)+up*tuck-f*(tuck*.35f);
                var pole=Vector3.Lerp(transform.TransformDirection(l.pole),f+r*(side*.16f),Mathf.Clamp01(w*.8f));
                SolveLeg(l,target,pole,transform.rotation*l.ankleRot);
                var a=arms[i];
                // Relaxed arm spacing, opposing upper/lower directions and elbow flex; no gesture/tools.
                Vector3 upper=(f*Mathf.Sin(upperAngle)-up*Mathf.Cos(upperAngle)+r*(side*.28f)).normalized;
                Vector3 lower=(f*Mathf.Sin(lowerAngle)-up*Mathf.Cos(lowerAngle)+r*(side*.18f)).normalized;
                Aim(a.upper,a.lower,Vector3.Slerp(transform.TransformDirection(a.upperDir),upper,w));
                Aim(a.lower,a.end,Vector3.Slerp(transform.TransformDirection(a.lowerDir),lower,w));
            }
        }
        // Coordinates for the artificial demonstration only; not gameplay speed, range or physics.
        public static Vector3 DemoPath(float t,Vector3 direction)
        {
            float u=Mathf.Clamp01((t-.39f)/(.63f));
            return direction*(.72f*u)+Vector3.up*(.34f*4*u*(1-u));
        }
    }
}
