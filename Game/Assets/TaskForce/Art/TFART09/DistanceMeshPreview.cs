using System;
using UnityEngine;
namespace TaskForce.Art.DistancePreview
{
    // Only changes the presentation meshes of the existing renderer. Existing item / face enable states,
    // animator parameters, bones and root movement remain owned by the original preview.
    public sealed class DistanceMeshPreview : MonoBehaviour
    {
        [Serializable] public class Part {public SkinnedMeshRenderer renderer; public Mesh nearMesh,farMesh;}
        [SerializeField] Part[] parts;
        [SerializeField] Camera view;
        [SerializeField] bool allowFar=true;
        [SerializeField] float enterPixels=24,exitPixels=30; [SerializeField] float projectedHeight=1.8f; public float ProjectedHeight=>projectedHeight>0?projectedHeight:1.8f;
        public bool IsFar {get;private set;}
        public Part[] Parts=>parts;
        public void Configure(Part[] data,Camera camera,float height=1.8f){parts=data;view=camera;projectedHeight=Mathf.Max(.1f,height);}
        public void SetAllowed(bool allowed){allowFar=allowed;if(!allowed)Apply(false);}
        public void Evaluate(float pixelHeight)
        {
            if(!allowFar){Apply(false);return;}
            if(!IsFar&&pixelHeight<enterPixels)Apply(true);
            else if(IsFar&&pixelHeight>exitPixels)Apply(false);
        }
        void LateUpdate()
        {
            if(view==null||parts==null)return;
            // Project the fixed model's physical art height, not gameplay range or any individual equipped cosmetic.
            var a=view.WorldToScreenPoint(transform.position);
            var b=view.WorldToScreenPoint(transform.position+Vector3.up*ProjectedHeight);
            Evaluate(Vector2.Distance(a,b));
        }
        public void Apply(bool far)
        {
            if(parts==null)return; if(IsFar==far && Array.TrueForAll(parts,p=>p.renderer==null||p.renderer.sharedMesh==(far&&p.farMesh!=null?p.farMesh:p.nearMesh)))return;
            foreach(var p in parts)
                if(p.renderer!=null)p.renderer.sharedMesh=far&&p.farMesh!=null?p.farMesh:p.nearMesh;
            IsFar=far;
        }
        void OnDisable()=>Apply(false);
    }
}
