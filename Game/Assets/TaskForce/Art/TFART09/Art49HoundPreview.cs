using UnityEngine;
namespace TaskForce.Art.DistancePreview
{
    // Optional presentation-only flipbook. No gameplay state, position or animator changes.
    [DefaultExecutionOrder(230)]
    public sealed class Art49HoundPreview : MonoBehaviour
    {
        [SerializeField] DistanceMeshPreview lod;
        [SerializeField] SkinnedMeshRenderer skin;
        [SerializeField] MeshFilter filter;
        [SerializeField] MeshRenderer surface;
        [SerializeField] Mesh[] meshes;
        [SerializeField] Camera view;
        [SerializeField] float centerHeight, thresholdEnter=14, thresholdExit=17;
        bool originalEnabled;
        public bool Ultra {get;private set;}
        public bool Animate {get;private set;}
        public bool Allowed {get;private set;}=true;
        public int Frame {get;private set;}
        public int Direction {get;private set;}
        public Mesh[] Frames=>meshes;
        public DistanceMeshPreview OriginalLod=>lod;
        public SkinnedMeshRenderer OriginalRenderer=>skin;
        public MeshRenderer PictureRenderer=>surface;
        public void Configure(DistanceMeshPreview source, SkinnedMeshRenderer original, MeshFilter quad, MeshRenderer display, Mesh[] poses, Camera camera,float height)
        {lod=source;skin=original;filter=quad;surface=display;meshes=poses;view=camera;centerHeight=height;surface.enabled=false;}
        public void SetAllowed(bool allowed){Allowed=allowed;if(!allowed)Apply(false);}
        public void SetAnimated(bool animated){Animate=animated;if(Ultra)Sample(0);}
        public void Evaluate(float pixels){if(!Allowed){Apply(false);return;} if(!Ultra&&pixels<thresholdEnter)Apply(true);else if(Ultra&&pixels>thresholdExit)Apply(false);}
        public void Apply(bool ultra)
        {
            if(ultra==Ultra)return;
            if(ultra){originalEnabled=skin.enabled;skin.enabled=false;surface.enabled=originalEnabled;Ultra=true;Sample(0);}
            else{surface.enabled=false;skin.enabled=originalEnabled;Ultra=false;}
        }
        public void Sample(float time)
        {
            Vector3 facing=view.orthographic?-view.transform.forward:(view.transform.position-transform.position).normalized;
            Vector3 ground=Vector3.ProjectOnPlane(facing,Vector3.up);if(ground.sqrMagnitude<1e-6f)ground=transform.forward;
            Direction=(Mathf.RoundToInt(Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward,Vector3.up),ground,Vector3.up)/45f)+8)%8;
            Frame=Animate?Mathf.FloorToInt(Mathf.Repeat(time,1.6f)/.8f):0;
            filter.sharedMesh=meshes[Frame*8+Direction];
            filter.transform.SetPositionAndRotation(transform.position+Vector3.up*centerHeight,view.transform.rotation);
        }
        void LateUpdate()
        {if(view==null||lod==null)return;var a=view.WorldToScreenPoint(transform.position);var b=view.WorldToScreenPoint(transform.position+Vector3.up*lod.ProjectedHeight);Evaluate(Vector2.Distance(a,b));if(Ultra)Sample(Time.time);}
        void OnDisable(){if(Ultra)Apply(false);}
    }
}
