using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TaskForce.Art.LightingPreview
{
    // Opt-in decoration only; static default/low. Never alters the source mesh or material assets.
    public sealed class Art67FoliagePreview : MonoBehaviour
    {
        sealed class Patch{public MeshRenderer renderer;public Material[] original,alternative;public Bounds bounds;public bool customBounds;}
        readonly List<Patch> patches=new();readonly Dictionary<Material,Material> variants=new();
        MeshFilter[] filters=Array.Empty<MeshFilter>();Shader shader;float oldTime,oldStrength;bool owns;
        static readonly int TimeId=Shader.PropertyToID("_TFArt67VisualSeconds"),StrengthId=Shader.PropertyToID("_TFArt67VisualStrength");
        static readonly HashSet<string> supportedKeywords=new(){"_ALPHATEST_ON","_NORMALMAP","_METALLICSPECGLOSSMAP","_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A","_OCCLUSIONMAP","_SPECULARHIGHLIGHTS_OFF","_ENVIRONMENTREFLECTIONS_OFF","_RECEIVE_SHADOWS_OFF"};
        public bool Manual{get;set;} public bool Moving=>owns; public int ActiveRenderers=>patches.Count;public int TemporaryMaterials=>variants.Count;public int AnimatedSlots{get;private set;}public int RejectedRenderers{get;private set;}
        public void Configure(MeshFilter[] selection,Shader candidate){Restore();filters=selection??Array.Empty<MeshFilter>();shader=candidate;}
        public void Apply(bool animate,bool low)
        {
            Restore();if(!animate||low||shader==null||!shader.isSupported)return;
            oldTime=Shader.GetGlobalFloat(TimeId);oldStrength=Shader.GetGlobalFloat(StrengthId);owns=true;
            foreach(var f in filters){if(!f||!f.sharedMesh||!f.sharedMesh.isReadable)continue;var r=f.GetComponent<MeshRenderer>();if(!r)continue;var mesh=f.sharedMesh;var mats=r.sharedMaterials;var alt=(Material[])mats.Clone();var leaf=new HashSet<int>();var solid=new HashSet<int>();bool have=false,compatible=true;
                for(int s=0;s<mesh.subMeshCount;s++){bool foliage=s<mats.Length&&Art65FoliagePreview.IsFoliage(mats[s]);if(foliage){have=true;var m=mats[s];compatible&=m.shader.name=="Universal Render Pipeline/Lit"&&m.GetFloat("_Surface")==0&&m.shaderKeywords.All(supportedKeywords.Contains);}var set=foliage?leaf:solid;foreach(int i in mesh.GetIndices(s))set.Add(i);}
                if(!have)continue;if(!compatible||leaf.Overlaps(solid)){RejectedRenderers++;continue;}
                for(int s=0;s<Math.Min(mesh.subMeshCount,mats.Length);s++){var m=mats[s];if(!Art65FoliagePreview.IsFoliage(m))continue;if(!variants.TryGetValue(m,out var copy)){copy=new Material(shader){name=m.name+" / ART67 temporary"};copy.CopyPropertiesFromMaterial(m);copy.shaderKeywords=m.shaderKeywords;copy.renderQueue=m.renderQueue;copy.SetOverrideTag("RenderType",m.GetTag("RenderType",false,"Opaque"));variants.Add(m,copy);}alt[s]=copy;AnimatedSlots++;}
                var b=r.localBounds;patches.Add(new Patch{renderer=r,original=mats,alternative=alt,bounds=b,customBounds=b!=mesh.bounds});b.Expand(.32f);r.localBounds=b;r.sharedMaterials=alt;
            }
            if(patches.Count==0){Restore();return;}SetStrength(1);Tick(0);
        }
        public void Tick(float seconds){if(owns)Shader.SetGlobalFloat(TimeId,seconds);}
        public void SetStrength(float factor){if(owns)Shader.SetGlobalFloat(StrengthId,Mathf.Clamp01(factor));}
        public void Restore(){foreach(var p in patches){if(!p.renderer)continue;var m=p.renderer.sharedMaterials;for(int i=0;i<Math.Min(m.Length,p.alternative.Length);i++)if(m[i]==p.alternative[i]&&p.alternative[i]!=p.original[i])m[i]=p.original[i];p.renderer.sharedMaterials=m;if(p.customBounds)p.renderer.localBounds=p.bounds;else p.renderer.ResetLocalBounds();}patches.Clear();foreach(var m in variants.Values)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}variants.Clear();AnimatedSlots=RejectedRenderers=0;if(owns){Shader.SetGlobalFloat(TimeId,oldTime);Shader.SetGlobalFloat(StrengthId,oldStrength);}owns=false;}
        void LateUpdate(){if(!Manual)Tick(Time.unscaledTime);}
        void OnDisable()=>Restore();
    }
}
