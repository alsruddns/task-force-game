using UnityEngine;
namespace TaskForce.Art.DistancePreview
{
    /// <summary>Third, art-only silhouette display tier. Does not change actor transform, bones, animation, visibility rules or gameplay.</summary>
    [DefaultExecutionOrder(230)]
    public sealed class Art48ImpostorPreview : MonoBehaviour
    {
        [SerializeField] DistanceMeshPreview lod;
        [SerializeField] SkinnedMeshRenderer original;
        [SerializeField] MeshFilter picture;
        [SerializeField] MeshRenderer surface;
        [SerializeField] Mesh[] directions;
        [SerializeField] Camera view;
        [SerializeField] float centerHeight=.78f,enterPixels=14,exitPixels=17;
        public DistanceMeshPreview OriginalLod=>lod;
        public SkinnedMeshRenderer OriginalRenderer=>original;
        public MeshRenderer PictureRenderer=>surface;
        public Mesh[] DirectionMeshes=>directions;
        public bool Ultra{get;private set;}
        public int Direction{get;private set;}
        public bool Allowed{get;private set;}=true;
        bool originalEnabled;
        public void Configure(DistanceMeshPreview source,SkinnedMeshRenderer skin,MeshFilter quad,MeshRenderer display,Mesh[] poses,Camera camera)
        {lod=source;original=skin;picture=quad;surface=display;directions=poses;view=camera;surface.enabled=false;}
        public void SetAllowed(bool allowed){Allowed=allowed;if(!allowed)Apply(false);}
        public void Evaluate(float height){if(!Allowed){Apply(false);return;}if(!Ultra&&height<enterPixels)Apply(true);else if(Ultra&&height>exitPixels)Apply(false);}
        public void Apply(bool ultra)
        {
            if(ultra==Ultra){if(ultra)UpdateBillboard();return;}
            if(ultra){originalEnabled=original.enabled;original.enabled=false;surface.enabled=originalEnabled;Ultra=true;UpdateBillboard();}
            else{surface.enabled=false;original.enabled=originalEnabled;Ultra=false;}
        }
        public void UpdateBillboard()
        {
            Vector3 facing=view.orthographic?-view.transform.forward:(view.transform.position-transform.position).normalized;
            Vector3 ground=Vector3.ProjectOnPlane(facing,Vector3.up);if(ground.sqrMagnitude<1e-6f)ground=transform.forward;
            float a=Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward,Vector3.up),ground,Vector3.up);
            Direction=(Mathf.RoundToInt(a/45f)+8)%8;picture.sharedMesh=directions[Direction];
            picture.transform.SetPositionAndRotation(transform.position+Vector3.up*centerHeight,view.transform.rotation);
        }
        void LateUpdate()
        {if(view==null||lod==null)return;var a=view.WorldToScreenPoint(transform.position);var b=view.WorldToScreenPoint(transform.position+Vector3.up*lod.ProjectedHeight);Evaluate(Vector2.Distance(a,b));if(Ultra)UpdateBillboard();}
        void OnDisable(){if(Ultra)Apply(false);}
    }
}
