using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Art.CompareBodies
{
    // An authored stationary turn for ordinary human character presentation only.
    // The caller retains ownership of model root placement and rotation. No gameplay or movement controller.
    public sealed class VisualTurnPosePreview : MonoBehaviour
    {
        public const float Duration=1.5f,Angle=70f;
        Transform[] bones;
        Vector3[] restP;
        Quaternion[] restQ;
        Transform pelvis,head;
        Limb[] limbs;
        Vector3 origin;
        Quaternion rootStart,rootEnd;
        sealed class Limb
        {
            public Transform thigh,calf,foot,ball;
            public Vector3 ankle,ballLocal,pole;
            public Quaternion footRot;
            public float swingStart,swingEnd;
        }
        public int BoneCount=>bones?.Length??0;
        public Transform[] BallMarkers=>limbs.Select(l=>l.ball).ToArray();
        Transform B(string name)=>bones.Single(b=>b.name==name);
        public static float Smooth(float v){v=Mathf.Clamp01(v);return v*v*(3-2*v);}
        public static float Yaw(float t)=>Angle*Smooth((t-.18f)/1.20f);
        public void Initialize(AnimationClip idle)
        {
            origin=transform.position;rootStart=transform.rotation;rootEnd=Quaternion.AngleAxis(Angle,Vector3.up)*rootStart;var scale=transform.localScale;
            idle.SampleAnimation(gameObject,0);transform.SetPositionAndRotation(origin,rootStart);transform.localScale=scale;
            bones=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;restP=bones.Select(b=>b.localPosition).ToArray();restQ=bones.Select(b=>b.localRotation).ToArray();pelvis=B("pelvis");head=B("head");
            // The two ordinary stepping phases use fixed decorative rest anchors, no path or locomotion rules.
            limbs=new[]{Make("r",.22f,.78f),Make("l",.80f,1.38f)};
        }
        Limb Make(string side,float start,float end)
        {
            var l=new Limb{thigh=B("thigh_"+side),calf=B("calf_"+side),foot=B("foot_"+side),ball=B("ball_"+side),swingStart=start,swingEnd=end};
            l.ankle=Quaternion.Inverse(rootStart)*(l.foot.position-origin);l.ballLocal=Quaternion.Inverse(rootStart)*(l.ball.position-origin);l.footRot=Quaternion.Inverse(rootStart)*l.foot.rotation;
            l.pole=transform.InverseTransformDirection(Vector3.ProjectOnPlane(l.calf.position-l.thigh.position,(l.foot.position-l.thigh.position).normalized).normalized);return l;
        }
        public bool IsPlant(int index,float time)=>time<=limbs[index].swingStart||time>=limbs[index].swingEnd;
        public Vector3 PlantBall(int index,float time){var l=limbs[index];return origin+(time<=l.swingStart?rootStart:rootEnd)*l.ballLocal;}
        static void Aim(Transform a,Transform b,Vector3 direction){var old=b.position-a.position;if(old.sqrMagnitude>1e-8f&&direction.sqrMagnitude>1e-8f)a.rotation=Quaternion.FromToRotation(old,direction)*a.rotation;}
        void Solve(Limb l,Vector3 target,Quaternion rot)
        {
            var start=l.thigh.position;float a=Vector3.Distance(start,l.calf.position),b=Vector3.Distance(l.calf.position,l.foot.position);var delta=target-start;
            if(delta.sqrMagnitude<1e-8f)return;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.00002f,a+b-.00002f);var axis=delta.normalized;
            float x=(a*a-b*b+d*d)/(2*d);var bend=Vector3.ProjectOnPlane(transform.TransformDirection(l.pole),axis).normalized;
            if(bend.sqrMagnitude<.01f)bend=Vector3.ProjectOnPlane(transform.forward,axis).normalized;
            var middle=start+axis*x+bend*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));Aim(l.thigh,l.calf,middle-start);Aim(l.calf,l.foot,start+axis*d-l.calf.position);l.foot.rotation=rot;
        }
        public void Pose(float t,bool planted)
        {
            if(bones==null)throw new InvalidOperationException("Initialize first");for(int i=0;i<bones.Length;i++){bones[i].localPosition=restP[i];bones[i].localRotation=restQ[i];}
            if(!planted||t<=0||t>=Duration)return;
            var startBlend=Smooth(t/.18f);var endBlend=Smooth((Duration-t)/.12f);float envelope=startBlend*endBlend;
            var footTarget=new Vector3[2];var footRot=new Quaternion[2];
            for(int i=0;i<2;i++){
                var l=limbs[i];float u=Mathf.Clamp01((t-l.swingStart)/(l.swingEnd-l.swingStart)),s=Smooth(u);float lift=.085f*Mathf.Sin(Mathf.PI*u)*Mathf.Sin(Mathf.PI*u);
                footTarget[i]=origin+Vector3.Lerp(rootStart*l.ankle,rootEnd*l.ankle,s)+Vector3.up*lift;footRot[i]=Quaternion.Slerp(rootStart*l.footRot,rootEnd*l.footRot,s);
            }
            // A small decorative body weight shift toward the foot supporting the pose.
            float first=Smooth((t-.08f)/.25f)*(1-Smooth((t-.64f)/.24f)),second=Smooth((t-.68f)/.21f)*(1-Smooth((t-1.24f)/.20f));
            var support=Vector3.ProjectOnPlane((footTarget[1]-pelvis.position)*first+(footTarget[0]-pelvis.position)*second,Vector3.up);
            pelvis.position+=Vector3.ClampMagnitude(support*.23f,.052f)*envelope-Vector3.up*(.037f*envelope);
            head.rotation=Quaternion.AngleAxis(6f*Mathf.Sin(Mathf.PI*t/Duration)*envelope,Vector3.up)*head.rotation;
            for(int i=0;i<2;i++)Solve(limbs[i],footTarget[i],footRot[i]);
            // Endpoints are exactly the source idle, and all variation stays within the existing body rig.
        }
    }
}
