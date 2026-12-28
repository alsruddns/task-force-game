using System;
using System.Linq;
using UnityEngine;

namespace TaskForce.Art.CompareBodies
{
    // Original decorative floor-level movement study on an approved fictional character rig.
    // The caller exclusively owns model placement. No simulation, control or game-state coupling.
    public sealed class VisualFloorPosePreview : MonoBehaviour
    {
        Transform[] bones;
        Vector3[] initialP;
        Quaternion[] initialQ;
        Transform pelvis,head;
        Limb[] legs,arms;
        Vector3 forward,right;
        Vector3 pelvisRest;
        float hipHeight;
        public Vector3 Forward=>transform.TransformDirection(forward);
        public int BoneCount=>bones?.Length??0;
        sealed class Limb
        {
            public Transform upper,lower,end,tip;
            public Vector3 restTarget,restPole;
            public Quaternion restRot;
            public float side;
        }
        Transform B(string n)=>bones.Single(b=>b.name==n);
        public void Initialize(AnimationClip idle)
        {
            var p=transform.position;var q=transform.rotation;var s=transform.localScale;
            idle.SampleAnimation(gameObject,0);transform.SetPositionAndRotation(p,q);transform.localScale=s;
            bones=GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;
            initialP=bones.Select(b=>b.localPosition).ToArray();initialQ=bones.Select(b=>b.localRotation).ToArray();
            pelvis=B("pelvis");head=B("head");pelvisRest=transform.InverseTransformPoint(pelvis.position);hipHeight=pelvisRest.y;
            Vector3 facing=Vector3.ProjectOnPlane((B("ball_l").position-B("foot_l").position+B("ball_r").position-B("foot_r").position)*.5f,transform.up).normalized;
            if(facing.sqrMagnitude<.5f)facing=transform.forward;
            forward=transform.InverseTransformDirection(facing);right=transform.InverseTransformDirection(Vector3.Cross(transform.up,facing).normalized);
            legs=new[]{Make("thigh_l","calf_l","foot_l","ball_l"),Make("thigh_r","calf_r","foot_r","ball_r")};
            arms=new[]{Make("upperarm_l","lowerarm_l","hand_l",null),Make("upperarm_r","lowerarm_r","hand_r",null)};
        }
        Limb Make(string a,string b,string c,string d)
        {
            var l=new Limb{upper=B(a),lower=B(b),end=B(c),tip=d==null?null:B(d)};
            l.restTarget=transform.InverseTransformPoint(l.end.position);l.restRot=Quaternion.Inverse(transform.rotation)*l.end.rotation;
            l.restPole=transform.InverseTransformDirection(Vector3.ProjectOnPlane(l.lower.position-l.upper.position,(l.end.position-l.upper.position).normalized).normalized);
            l.side=Mathf.Sign(Vector3.Dot(transform.InverseTransformPoint(l.upper.position)-pelvisRest,right));
            return l;
        }
        static readonly float[] T={0,.28f,.57f,.90f,1.12f,1.35f,2.42f,2.62f,2.87f,3.18f,3.48f,3.72f};
        static readonly float[] Drop={0,.12f,.30f,.43f,.48f,.48f,.48f,.48f,.43f,.30f,.12f,0};
        static readonly float[] Tilt={0,9,19,28,33,33,33,33,28,19,9,0};
        static readonly float[] Reach={0,.13f,.63f,.90f,1,1,1,1,.9f,.63f,.12f,0};
        static readonly float[] HipBack={0,.03f,.09f,.14f,.17f,.17f,.17f,.17f,.14f,.09f,.03f,0};
        static readonly float[] HandReach={0,.10f,.35f,.65f,.85f,.85f,.85f,.85f,.65f,.35f,.10f,0};
        static float Key(float t,float[] values)
        {
            for(int i=1;i<T.Length;i++)if(t<=T[i]){float x=Mathf.Clamp01((t-T[i-1])/(T[i]-T[i-1]));x=x*x*(3-2*x);return Mathf.Lerp(values[i-1],values[i],x);}
            return values[values.Length-1];
        }
        static void Aim(Transform a,Transform b,Vector3 direction)
        {
            var old=b.position-a.position;if(old.sqrMagnitude>1e-8f&&direction.sqrMagnitude>1e-8f)a.rotation=Quaternion.FromToRotation(old,direction)*a.rotation;
        }
        void Solve(Limb l,Vector3 target,Vector3 pole,Quaternion endRotation)
        {
            var start=l.upper.position;float a=Vector3.Distance(start,l.lower.position),b=Vector3.Distance(l.lower.position,l.end.position);
            var delta=target-start;float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.00002f,a+b-.00002f);var axis=delta.normalized;
            float x=(a*a-b*b+d*d)/(2*d);var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
            if(bend.sqrMagnitude<.01f)bend=Vector3.ProjectOnPlane(transform.up,axis).normalized;
            var mid=start+axis*x+bend*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            Aim(l.upper,l.lower,mid-start);Aim(l.lower,l.end,start+axis*d-l.lower.position);l.end.rotation=endRotation;
        }
        public void Pose(float t)
        {
            if(bones==null)throw new InvalidOperationException("Initialize first");
            for(int i=0;i<bones.Length;i++){bones[i].localPosition=initialP[i];bones[i].localRotation=initialQ[i];}
            if(t<=0||t>=T[T.Length-1])return;
            var f=Forward;var r=transform.TransformDirection(right);var up=transform.up;
            float drop=Key(t,Drop),tilt=Key(t,Tilt),reach=Key(t,Reach),hipBack=Key(t,HipBack),handReach=Key(t,HandReach);
            // A stationary, generic seated/crouched silhouette. Keep the original foot anchors
            // rather than rotating the soles or dragging the knees below the display floor.
            pelvis.position-=up*(hipHeight*drop)+f*(hipHeight*hipBack);
            pelvis.rotation=Quaternion.AngleAxis(tilt,r)*pelvis.rotation;
            head.rotation=Quaternion.AngleAxis(-tilt*.65f,r)*head.rotation;
            foreach(var l in legs){
                var target=transform.TransformPoint(l.restTarget);
                var pole=Vector3.Slerp(transform.TransformDirection(l.restPole), (f+r*l.side*.18f).normalized,reach);
                Solve(l,target,pole,transform.rotation*l.restRot);
            }
            foreach(var l in arms){
                var lowTarget=transform.position+f*(hipHeight*.47f)+r*(l.side*hipHeight*.32f)+up*(hipHeight*.68f);
                var target=Vector3.Lerp(transform.TransformPoint(l.restTarget),lowTarget,handReach);
                var pole=Vector3.Slerp(transform.TransformDirection(l.restPole),(r*l.side*.84f-up*.48f-f*.15f).normalized,reach);
                var rot=Quaternion.AngleAxis(tilt*.50f,r)*transform.rotation*l.restRot;
                Solve(l,target,pole,rot);
            }
            // Fade very small initial excursions from the exact authored idle pose, ensuring
            // an analytic solve near a nearly straight limb never introduces an idle seam.
            float edge=Mathf.Min(Mathf.Clamp01(t/.28f),Mathf.Clamp01((T[T.Length-1]-t)/.24f));
            edge=edge*edge*(3f-2f*edge);
            for(int i=0;i<bones.Length;i++){
                bones[i].localPosition=Vector3.Lerp(initialP[i],bones[i].localPosition,edge);
                bones[i].localRotation=Quaternion.Slerp(initialQ[i],bones[i].localRotation,edge);
            }
        }
        // Illustrative fixed path only, not an input, speed or rule for the game.
        public static Vector3 DemoPath(float t,Vector3 direction)
        {
            float x=Mathf.Clamp01((t-1.35f)/(2.42f-1.35f));return direction*(.42f*x);
        }
    }
}
