using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.LightingPreview
{
    // Standalone decorative study. All source assets and shared materials remain intact.
    // Opt-in only. Reduced detail always restores the original mesh.
    public sealed class Art65FoliagePreview : MonoBehaviour
    {
        sealed class Patch
        {
            public MeshFilter filter; public Mesh original, transient;
            public Vector3[] rest, posed; public int[] indices;
            public Vector3[] sin, cos, sin2, cos2;
        }
        readonly List<Patch> patches=new();
        MeshFilter[] filters=Array.Empty<MeshFilter>();
        public int ActiveMeshes=>patches.Count;
        public int MovingVertices{get;private set;}
        public int UploadedVertices{get;private set;}
        public bool Moving=>patches.Count>0;
        public bool Manual{get;set;}
        public void Configure(MeshFilter[] selected){Restore();filters=selected??Array.Empty<MeshFilter>();}
        public static bool IsFoliage(Material m)=>m!=null&&(m.name=="Real_LeafCard"||m.name=="Art24_MatureLeaves"||m.name=="Art24_AutumnLeaves"||m.name=="Env_Foliage"||m.name=="Env_FoliageGold"||m.name=="Canopy"||m.name=="CanopyOchre");
        public void Apply(bool animate,bool low)
        {
            Restore();if(!animate||low)return;
            foreach(var f in filters){if(f==null||f.sharedMesh==null||!f.sharedMesh.isReadable)continue;var mesh=f.sharedMesh;var r=f.GetComponent<MeshRenderer>();if(r==null)continue;var mats=r.sharedMaterials;var rest=mesh.vertices;var leaf=new bool[rest.Length];var solid=new bool[rest.Length];
                for(int s=0;s<mesh.subMeshCount;s++){var mark=s<mats.Length&&IsFoliage(mats[s])?leaf:solid;foreach(int i in mesh.GetIndices(s))mark[i]=true;}
                var ids=new List<int>();var sin=new List<Vector3>();var cos=new List<Vector3>();var sin2=new List<Vector3>();var cos2=new List<Vector3>();
                for(int i=0;i<rest.Length;i++){if(!leaf[i]||solid[i])continue;var p=f.transform.TransformPoint(rest[i]);float h=p.y;if(h<=.16f)continue;float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1f,2f,h));float a=Mathf.Lerp(.055f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.85f,h)),.10f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,3.4f,h)),blend);float phase=p.x*.58f+p.z*.37f;float fine=p.x*1.1f-p.z*.84f+p.y*.33f;
                    var d=f.transform.InverseTransformVector(new Vector3(a,a*.065f,a*.30f));var d2=f.transform.InverseTransformVector(new Vector3(a*.19f,a*.09f,-a*.22f));ids.Add(i);sin.Add(d*Mathf.Cos(phase));cos.Add(d*Mathf.Sin(phase));sin2.Add(d2*Mathf.Cos(fine));cos2.Add(d2*Mathf.Sin(fine));}
                if(ids.Count==0)continue;var clone=Instantiate(mesh);clone.name=mesh.name+" / ART65 transient";clone.MarkDynamic();var b=mesh.bounds;b.Expand(.32f);clone.bounds=b;f.sharedMesh=clone;
                patches.Add(new Patch{filter=f,original=mesh,transient=clone,rest=rest,posed=(Vector3[])rest.Clone(),indices=ids.ToArray(),sin=sin.ToArray(),cos=cos.ToArray(),sin2=sin2.ToArray(),cos2=cos2.ToArray()});MovingVertices+=ids.Count;UploadedVertices+=rest.Length;
            }
        }
        public void Tick(float seconds)
        {
            float t=seconds*2.1f,u=seconds*3.65f;float s=Mathf.Sin(t),c=Mathf.Cos(t),s2=Mathf.Sin(u),c2=Mathf.Cos(u);
            foreach(var p in patches){if(p.filter==null||p.filter.sharedMesh!=p.transient)continue;for(int j=0;j<p.indices.Length;j++){int i=p.indices[j];p.posed[i]=p.rest[i]+p.sin[j]*s+p.cos[j]*c+p.sin2[j]*s2+p.cos2[j]*c2;}p.transient.SetVertices(p.posed,0,p.posed.Length,MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers);}
        }
        public void Restore(){foreach(var p in patches){if(p.filter!=null&&p.filter.sharedMesh==p.transient)p.filter.sharedMesh=p.original;if(p.transient!=null){if(Application.isPlaying)Destroy(p.transient);else DestroyImmediate(p.transient);}}patches.Clear();MovingVertices=UploadedVertices=0;}
        void LateUpdate(){if(!Manual)Tick(Time.unscaledTime);}
        void OnDisable()=>Restore();
    }
}
