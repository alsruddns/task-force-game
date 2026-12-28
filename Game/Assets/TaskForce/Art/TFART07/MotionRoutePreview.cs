using System.Linq;
using UnityEngine;
namespace TaskForce.Art.MotionPreview
{
    // Visual-only preview; no game speed, pathfinding, collisions or battle behavior.
    [DefaultExecutionOrder(100)]
    public sealed class MotionRoutePreview : MonoBehaviour
    {
        public enum Gait { Idle, Walk, Run }
        [SerializeField] Gait gait;
        [SerializeField] Vector3 direction=Vector3.right;
        [SerializeField] float maxTravel=1.6f;
        Animator animator;
        Transform leftFoot,rightFoot;
        Vector3 origin,priorL,priorR;
        float start,referenceHeight;
        bool sampled,stopping;
        public Gait Style=>gait;
        public float Travel {get;private set;}
        public float PeakSpeed {get;private set;}
        public float MaxPlantResidual {get;private set;}
        public float MaxYawChange {get;private set;}
        public int PlantSamples {get;private set;}
        Quaternion initialRotation;
        public bool Stopped=>stopping && animator!=null && animator.GetFloat("Speed")<.04f;
        public void Configure(Gait style,Vector3 heading,float length)
        {gait=style;direction=heading.normalized;maxTravel=length;}
        void Start()
        {
            animator=GetComponent<Animator>();var bones=GetComponentsInChildren<Transform>(true);
            leftFoot=bones.FirstOrDefault(b=>b.name=="left_foot");rightFoot=bones.FirstOrDefault(b=>b.name=="right_foot");
            origin=transform.position;initialRotation=transform.rotation;start=Time.time;
            if(animator!=null){animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.SetFloat("Speed",0);}
        }
        void Update()
        {
            if(animator==null)return;
            float elapsed=Time.time-start;
            if(gait==Gait.Idle || elapsed<.20f){animator.SetFloat("Speed",0,.10f,Time.deltaTime);return;}
            if(!stopping && Travel<maxTravel)
            {
                // Soft yaw interpolation during visual locomotion. No route search.
                Quaternion target=Quaternion.LookRotation(direction);
                transform.rotation=Quaternion.RotateTowards(transform.rotation,target,85*Time.deltaTime);
                MaxYawChange=Mathf.Max(MaxYawChange,Quaternion.Angle(initialRotation,transform.rotation));
            }
            else stopping=true;
            float targetSpeed=stopping?0:(gait==Gait.Run?2:1);
            animator.SetFloat("Speed",targetSpeed,.11f,Time.deltaTime);
            PeakSpeed=Mathf.Max(PeakSpeed,animator.GetFloat("Speed"));
        }
        void LateUpdate()
        {
            if(animator==null||leftFoot==null||rightFoot==null)return;
            if(!sampled){priorL=leftFoot.position;priorR=rightFoot.position;referenceHeight=Mathf.Min(priorL.y,priorR.y);sampled=true;return;}
            float speed=animator.GetFloat("Speed");
            if(gait!=Gait.Idle&&speed>.04f&&!stopping)
            {
                Vector3 l=priorL-leftFoot.position,r=priorR-rightFoot.position;l.y=0;r.y=0;
                float fl=Vector3.Dot(l,direction),fr=Vector3.Dot(r,direction);
                bool lGround=leftFoot.position.y<referenceHeight+.026f,rGround=rightFoot.position.y<referenceHeight+.026f;
                bool chooseL=lGround&&(!rGround||fl>=fr);
                bool grounded=lGround||rGround;
                Vector3 delta=chooseL?l:r;
                if(grounded && Vector3.Dot(delta,direction)>-.005f && delta.magnitude<.16f)
                {
                    Vector3 anchor=chooseL?priorL:priorR;
                    transform.position+=delta;
                    Vector3 residual=(chooseL?leftFoot.position:rightFoot.position)-anchor;residual.y=0;
                    MaxPlantResidual=Mathf.Max(MaxPlantResidual,residual.magnitude);PlantSamples++;
                }
                // Short airborne phase: preserve forward momentum rather than lock a swinging ankle.
                else if(!grounded)transform.position+=direction*(gait==Gait.Run?1.65f:.63f)*Time.deltaTime;
                Travel=Vector3.Distance(origin,transform.position);
                if(Travel>=maxTravel)stopping=true;
            }
            priorL=leftFoot.position;priorR=rightFoot.position;
        }
    }
}
