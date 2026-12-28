using System.Linq;
using UnityEngine;

namespace TaskForce.Art.RealismPreview
{
    /// <summary>Presentation-only short walk on an already clear road. No navigation or gameplay rules.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class PreviewWalkDriver : MonoBehaviour
    {
        [SerializeField] bool animateWalk;
        [SerializeField] float maxTravel=1.25f;
        Animator animator;
        Transform footL,footR;
        Vector3 origin,prevLeft,prevRight;
        bool initialized;
        public bool Moving {get;private set;}
        public float Travel {get;private set;}
        public float MaxPlantResidual {get;private set;}
        public int PlantSamples {get;private set;}
        public bool WalkEnabled=>animateWalk;
        public void Configure(bool move)=>animateWalk=move;
        void Start()
        {
            animator=GetComponent<Animator>();
            var bones=GetComponentsInChildren<Transform>(true);
            footL=bones.FirstOrDefault(b=>b.name=="left_foot");
            footR=bones.FirstOrDefault(b=>b.name=="right_foot");
            origin=transform.position;Moving=animateWalk && footL!=null && footR!=null && animator!=null;
            if(animator!=null){animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.SetFloat("Speed",Moving?1:0);}
        }
        void LateUpdate()
        {
            if(!Moving)return;
            if(!initialized){prevLeft=footL.position;prevRight=footR.position;initialized=true;return;}
            // Select the foot sweeping backward relative to root and preserve its horizontal world anchor.
            Vector3 l=prevLeft-footL.position,r=prevRight-footR.position;
            l.y=0;r.y=0;
            float fl=Vector3.Dot(l,transform.forward),fr=Vector3.Dot(r,transform.forward);
            bool left=fl>fr;Vector3 correction=left?l:r;
            float forward=Mathf.Max(fl,fr);
            if(forward>0.0001f && correction.magnitude<.18f)
            {
                Vector3 prior=left?prevLeft:prevRight;
                transform.position+=correction;
                Vector3 residual=(left?footL.position:footR.position)-prior;residual.y=0;
                MaxPlantResidual=Mathf.Max(MaxPlantResidual,residual.magnitude);PlantSamples++;
            }
            prevLeft=footL.position;prevRight=footR.position;
            Travel=Vector3.Distance(transform.position,origin);
            if(Travel>=maxTravel)
            {
                Moving=false;animator.SetFloat("Speed",0); // preview stops on the road; no path or combat AI.
            }
        }
    }
}
