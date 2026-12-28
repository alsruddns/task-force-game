using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CompareBodies
{
    // Original textile-only preview. Existing MPFB native rigs/CMU and unrelated art are retained.
    public static class BuildWardrobes41
    {
        const string Root="Assets/TaskForce/Art/TFART41";
        static string[] Names={"Ethan26","Claire26","Noah33","Alex33","Marcus34","Owen34","Victor35","Logan35","Raven35"};
        static bool Female(string name)=>name.StartsWith("Claire")||name.StartsWith("Raven");
        static void Check(bool ok,string msg){if(!ok)throw new Exception("ART41 "+msg);}
        static bool CoatSlot(Material m)=>m.name.Contains("Jacket")||m.name.EndsWith("_Yoke")||m.name.EndsWith("_CutPanel")||m.name.EndsWith("_Sleeve");
        static bool FixedToOriginalCoat(Material m)=>m.name.EndsWith("_Drape")||m.name.EndsWith("_Canvas")||m.name.EndsWith("_Flap")||m.name.EndsWith("_Strap");
        static Material Variant(Material src,string id,Color tint,float smooth,float bump)
        {
            string p=Root+"/Materials/"+id+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(src);AssetDatabase.CreateAsset(m,p);}else m.CopyPropertiesFromMaterial(src);m.name=id;
            var c=src.GetColor("_BaseColor");m.SetColor("_BaseColor",c*tint);m.SetFloat("_Smoothness",smooth);m.SetFloat("_BumpScale",bump);EditorUtility.SetDirty(m);return m;
        }
        static Mesh Save(Mesh mesh,string name)
        {string p=Root+"/Meshes/"+name+".asset";mesh.name=name;var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old==null){AssetDatabase.CreateAsset(mesh,p);return mesh;}EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
        // Compact selected submeshes; preserve all retained coordinates, UV, skin weights and bind matrices exactly.
        static Mesh Compact(Mesh src,int[] slots,Func<Vector3,Vector3,Vector3> shape=null,Func<Vector3,BoneWeight> retarget=null,Matrix4x4[] bind=null)
        {
            var sv=src.vertices;var sn=src.normals;var st=src.tangents;var su=src.uv;var sw=src.boneWeights;
            var v=new List<Vector3>();var n=new List<Vector3>();var uv=new List<Vector2>();var ta=new List<Vector4>();var w=new List<BoneWeight>();var idx=new List<int[]>();var map=new Dictionary<int,int>();
            foreach(int slot in slots)
            {
                var t=src.GetTriangles(slot);var next=new int[t.Length];
                for(int i=0;i<t.Length;i++)
                {
                    int k=t[i];if(!map.TryGetValue(k,out int j)){j=v.Count;map[k]=j;var p=shape==null?sv[k]:shape(sv[k],sn[k]);v.Add(p);n.Add(sn[k]);uv.Add(su[k]);ta.Add(st[k]);w.Add(retarget==null?sw[k]:retarget(p));}next[i]=j;
                }idx.Add(next);
            }
            var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetTangents(ta);m.SetUVs(0,uv);m.boneWeights=w.ToArray();m.bindposes=bind??src.bindposes;m.subMeshCount=idx.Count;for(int i=0;i<idx.Count;i++)m.SetTriangles(idx[i],i);
            m.RecalculateBounds();return m;
        }
        static Art41WardrobePreview.Surface Surface(Mesh near,Mesh far,Material[] mats)=>new Art41WardrobePreview.Surface{near=near,far=far,materials=mats};
        static DistanceMeshPreview.Part Base(GameObject g)=>g.GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined");
        static bool SameBind(Mesh a,Mesh b)=>a.bindposes.SequenceEqual(b.bindposes);
        static Vector3 Shape(Vector3 p,bool thick)
        {
            // Identical input coordinates receive identical displacement, including duplicated UV/seam vertices.
            Vector3 q=p*100;
            float sleeve=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.53f,Mathf.Abs(q.x)));
            float collar=Mathf.SmoothStep(1,.55f,Mathf.InverseLerp(1.39f,1.55f,q.z));
            float hem=1-Mathf.InverseLerp(.88f,1.02f,q.z);
            float quilt=(.5f+.5f*Mathf.Cos((q.z-.85f)*67))*collar;
            if(thick){float x=q.x*(1+.073f*collar+.018f*quilt);float sleeveX=Mathf.Sign(q.x)*.43f+(q.x-Mathf.Sign(q.x)*.43f)*1.10f+Mathf.Sign(q.x)*.012f;q.x=Mathf.Lerp(x,sleeveX,sleeve);q.y*=1+.17f*collar+.037f*quilt;q.z-=.028f*hem;}
            else{q.x*=1.012f;q.y*=1.022f;}
            return q*.01f;
        }
        static float Front(Mesh m,int[] slots,float x,float z)
        {
            var tri=slots.SelectMany(m.GetTriangles).ToArray();var v=m.vertices;float best=float.PositiveInfinity;
            for(int i=0;i<tri.Length;i+=3)
            {
                var a=v[tri[i]]*100;var b=v[tri[i+1]]*100;var c=v[tri[i+2]]*100;
                float den=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);if(Mathf.Abs(den)<1e-7f)continue;
                float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/den,vv=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/den,w=1-u-vv;
                if(u<-.001f||vv<-.001f||w<-.001f)continue;best=Mathf.Min(best,u*a.y+vv*b.y+w*c.y);
            }
            if(!float.IsInfinity(best))return best;
            return tri.Select(i=>v[i]*100).OrderBy(p=>(p.x-x)*(p.x-x)+(p.z-z)*(p.z-z)).First().y;
        }
        static Mesh Coat(Mesh source,int slot,bool thick,string name)
        {
            var shape=Compact(source,new[]{slot},(p,n)=>Shape(p,thick));var v=shape.vertices.ToList();var n=shape.normals.ToList();var uv=shape.uv.ToList();var tan=shape.tangents.ToList();var w=shape.boneWeights.ToList();var t=new List<int>();var coat=shape.GetTriangles(0);
            var refv=source.vertices;var refw=source.boneWeights;var refi=source.GetTriangles(slot).Distinct().ToArray();var center=refi.Select(i=>refv[i]*100).Where(x=>Mathf.Abs(x.x)<.16f).ToArray();
            float low=center.Min(p=>p.z)+.045f,high=center.Max(p=>p.z)-.05f;
            int V(float x,float z,float u,float vv)
            {
                float y=Front(source,new[]{slot},x,z);var p=new Vector3(x,y,z)*.01f;int near=refi.OrderBy(i=>(refv[i]-p).sqrMagnitude).First();
                var q=Shape(p,thick);q.y-=.000045f;int k=v.Count;v.Add(q);n.Add(Vector3.back);uv.Add(new Vector2(u,vv));tan.Add(new Vector4(1,0,0,1));w.Add(refw[near]);return k;
            }
            // Decorative textile binding on the fitted front. This is not a functional fastener.
            void Ribbon(Vector2 a,Vector2 b,float width,int segments)
            {
                var d=(b-a).normalized;var side=new Vector2(-d.y,d.x)*width*.5f;int prevA=-1,prevB=-1;
                for(int i=0;i<=segments;i++){float u=i/(float)segments;var point=Vector2.Lerp(a,b,u);int aa=V(point.x-side.x,point.y-side.y,0,u),bb=V(point.x+side.x,point.y+side.y,1,u);if(i>0){t.AddRange(new[]{prevA,aa,bb,prevA,bb,prevB});}prevA=aa;prevB=bb;}
            }
            Ribbon(new Vector2(0,low),new Vector2(0,high),.012f,16);
            if(thick){for(int j=1;j<=3;j++){float z=Mathf.Lerp(low,high,j/4f);Ribbon(new Vector2(-.15f,z),new Vector2(.15f,z),.0055f,12);}}
            else{float z=Mathf.Lerp(low,high,.76f);Ribbon(new Vector2(-.14f,z),new Vector2(.14f,z),.008f,12);}
            var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTangents(tan);m.boneWeights=w.ToArray();m.bindposes=shape.bindposes;m.subMeshCount=2;m.SetTriangles(coat,0);m.SetTriangles(t,1);m.RecalculateBounds();UnityEngine.Object.DestroyImmediate(shape);return Save(m,name);
        }        static Art41WardrobePreview.Surface CreateBag(GameObject owen,GameObject template,string sex)
        {
            var source=Base(owen);var dest=Base(template);var m=source.renderer.sharedMaterials;var slots=Enumerable.Range(0,m.Length).Where(i=>m[i].name.EndsWith("_Canvas")||m[i].name.EndsWith("_Flap")||m[i].name.EndsWith("_Strap")).ToArray();Check(slots.Length==3,"original satchel surface unavailable");
            var coatSlot=Array.FindIndex(dest.renderer.sharedMaterials,CoatSlot);Check(coatSlot>=0,"template jacket");
            var refv=dest.nearMesh.vertices;var refw=dest.nearMesh.boneWeights;var refi=dest.nearMesh.GetTriangles(coatSlot).Distinct().ToArray();
            bool female=sex=="Female";
            var sourceCoat=Enumerable.Range(0,m.Length).Where(i=>CoatSlot(m[i])).ToArray();Func<Vector3,Vector3,Vector3> fit=(p,n)=>{var original=p*100;var q=original;if(female){q.x*=.89f;q.z=.94f*q.z+.015f;}float from=Front(source.nearMesh,sourceCoat,original.x,original.z),to=Front(dest.nearMesh,new[]{coatSlot},q.x,q.z);q.y=to+(original.y-from)*(female?.9f:1f)-.061f;return q*.01f;};
            BoneWeight Retarget(Vector3 p){var q=p*100;q.y=Front(dest.nearMesh,new[]{coatSlot},q.x,q.z);int index=refi.OrderBy(i=>(refv[i]-q*.01f).sqrMagnitude).First();return refw[index];}
            var n=Save(Compact(source.nearMesh,slots,fit,female?Retarget:null,dest.nearMesh.bindposes),"Satchel_"+sex+"_Near");var f=Save(Compact(source.farMesh,slots,fit,female?Retarget:null,dest.farMesh.bindposes),"Satchel_"+sex+"_Far");
            Check(n.triangles.Length>0&&f.triangles.Length>0,"empty accessory");return Surface(n,f,slots.Select(i=>m[i]).ToArray());
        }
        static SkinnedMeshRenderer NewSkin(GameObject g,SkinnedMeshRenderer source,Art41WardrobePreview.Surface surface,string id)
        {
            var go=new GameObject(id);go.transform.SetParent(source.transform.parent,false);go.transform.localPosition=source.transform.localPosition;go.transform.localRotation=source.transform.localRotation;go.transform.localScale=source.transform.localScale;
            var r=go.AddComponent<SkinnedMeshRenderer>();r.sharedMesh=surface.near;r.sharedMaterials=surface.materials;r.bones=source.bones;r.rootBone=source.rootBone;r.quality=source.quality;r.updateWhenOffscreen=true;r.shadowCastingMode=source.shadowCastingMode;r.receiveShadows=source.receiveShadows;
            var bounds=source.localBounds;bounds.Encapsulate(surface.near.bounds);r.localBounds=bounds;r.enabled=false;return r;
        }
        [MenuItem("Task Force/Art/Build TF-ART-41 textile variants")]
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Meshes");AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART35/TFART35_Preview.unity",OpenSceneMode.Single);EditorSceneManager.SaveScene(scene,Root+"/TFART41_Preview.unity",true);scene=EditorSceneManager.OpenScene(Root+"/TFART41_Preview.unity",OpenSceneMode.Single);
            var actors=Names.Select(GameObject.Find).ToArray();Check(actors.All(g=>g!=null),"missing approved actor");var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var templates=new[]{actors[0],actors[1]};var thin=new Mesh[2,2];var thick=new Mesh[2,2];var bag=new Art41WardrobePreview.Surface[2];var cap=new Art41WardrobePreview.Surface[2];
            for(int i=0;i<2;i++)
            {
                var b=Base(templates[i]);var mats=b.renderer.sharedMaterials;int slot=Array.FindIndex(mats,CoatSlot);Check(slot>=0,"template coat");
                string sex=i==0?"Male":"Female";thin[i,0]=Coat(b.nearMesh,slot,false,sex+"_Light_Near");thin[i,1]=Coat(b.farMesh,slot,false,sex+"_Light_Far");thick[i,0]=Coat(b.nearMesh,slot,true,sex+"_Padded_Near");thick[i,1]=Coat(b.farMesh,slot,true,sex+"_Padded_Far");bag[i]=CreateBag(actors[5],templates[i],sex);var shell=templates[i].GetComponent<DistanceMeshPreview>().Parts.Single(x=>x.renderer.name=="Heavy_Combined");var sm=shell.renderer.sharedMaterials;var capSlots=Enumerable.Range(0,sm.Length).Where(j=>sm[j].name.Contains("Cap")||sm[j].name.Contains("Helmet")).ToArray();Check(capSlots.Length>0,"approved cap geometry missing");cap[i]=Surface(Save(Compact(shell.nearMesh,capSlots),"Cap_"+sex+"_Near"),Save(Compact(shell.farMesh,capSlots),"Cap_"+sex+"_Far"),capSlots.Select(j=>sm[j]).ToArray());
            }
            var strippedCache=new Dictionary<Mesh,Mesh>();var metrics=new List<string>();
            foreach(var g in actors)
            {
                var p=Base(g);var orig=Surface(p.nearMesh,p.farMesh,p.renderer.sharedMaterials);int idx=Female(g.name)?1:0;Check(SameBind(p.nearMesh,thin[idx,0])&&SameBind(p.farMesh,thin[idx,1])&&p.renderer.bones.Length==53,"native bind table mismatch "+g.name);
                int jacket=Array.FindIndex(orig.materials,CoatSlot);Check(jacket>=0,"original jacket missing "+g.name);
                var keep=Enumerable.Range(0,orig.materials.Length).Where(i=>!CoatSlot(orig.materials[i])&&!FixedToOriginalCoat(orig.materials[i])).ToArray();
                Mesh Strip(Mesh original,string suffix)
                {
                    // Shared unmodified body references deduplicate compatible classes. Material partition must match.
                    if(strippedCache.TryGetValue(original,out var cached))return cached;
                    var m=Compact(original,keep);strippedCache.Add(original,Save(m,g.name+"_NonCoat_"+suffix));return strippedCache[original];
                }
                var stripped=Surface(Strip(orig.near,"Near"),Strip(orig.far,"Far"),keep.Select(i=>orig.materials[i]).ToArray());
                Check(stripped.near.subMeshCount==stripped.materials.Length&&stripped.far.subMeshCount==stripped.materials.Length,"noncoat material partition");
                var color=orig.materials[jacket];var lm=Variant(color,g.name+"_LightTextile",new Color(.76f,.96f,1.16f,1),.23f,.43f);
                var hm=Variant(color,g.name+"_PaddedTextile",idx==1?new Color(.92f,.99f,1.04f,1):new Color(1.12f,.89f,.68f,1),.10f,.76f);
                var lt=Variant(lm,g.name+"_LightDecorativeBinding",new Color(.79f,.79f,.79f,1),.16f,.33f);var ht=Variant(hm,g.name+"_PaddedDecorativeBinding",new Color(.81f,.81f,.81f,1),.14f,.33f);var thinSurface=Surface(thin[idx,0],thin[idx,1],new[]{lm,lt});var thickSurface=Surface(thick[idx,0],thick[idx,1],new[]{hm,ht});
                var coat=NewSkin(g,p.renderer,thinSurface,"Wardrobe41_OptionalCoat");var satchel=NewSkin(g,p.renderer,bag[idx],"Wardrobe41_OptionalSatchel");var shellMats=g.GetComponent<DistanceMeshPreview>().Parts.Single(x=>x.renderer.name=="Heavy_Combined").renderer.sharedMaterials.Where(m=>m.name.Contains("Cap")||m.name.Contains("Helmet")).ToArray();Check(shellMats.Length==cap[idx].materials.Length,"cap role surface consistency");var capSurface=Surface(cap[idx].near,cap[idx].far,shellMats);var headwear=NewSkin(g,p.renderer,capSurface,"Wardrobe41_OptionalCap");
                var lod=g.GetComponent<DistanceMeshPreview>();var all=lod.Parts.Concat(new[]{new DistanceMeshPreview.Part{renderer=coat,nearMesh=thinSurface.near,farMesh=thinSurface.far},new DistanceMeshPreview.Part{renderer=satchel,nearMesh=bag[idx].near,farMesh=bag[idx].far},new DistanceMeshPreview.Part{renderer=headwear,nearMesh=capSurface.near,farMesh=capSurface.far}}).ToArray();lod.Configure(all,camera,lod.ProjectedHeight);
                var eq=g.GetComponent<ArtEquipmentPreview>();var face=g.GetComponent<FaceAccessoryPreview>();var a=g.AddComponent<Art41WardrobePreview>();a.Configure(lod,eq,face,p.renderer,coat,satchel,headwear,orig,stripped,thinSurface,thickSurface,bag[idx],capSurface,eq.ArmorId,eq.HeldId,face.Current,g.name.StartsWith("Owen"),g==actors[0]);
                foreach(var style in new[]{Art41WardrobePreview.Basic,Art41WardrobePreview.Light,Art41WardrobePreview.Padded})
                {Check(a.Apply(style,Art41WardrobePreview.DefaultHead,style==Art41WardrobePreview.Padded),"wardrobe change "+g.name);var visible=all.Where(x=>x.renderer.enabled).ToArray();metrics.Add($"{g.name} {style}: {visible.Length} skins, {visible.Sum(x=>x.nearMesh.triangles.Length/3)} near / {visible.Sum(x=>x.farMesh.triangles.Length/3)} far triangles, {visible.SelectMany(x=>x.renderer.sharedMaterials).Distinct().Count()} material assets");}
                a.Restore();Check(a.BaseRenderer.sharedMesh==orig.near&&!coat.enabled&&!satchel.enabled&&!headwear.enabled,"original restoration");
            }
            metrics.Add($"Original body meshes preserved; two light and two padded coat shapes (one per sex), two satchel and two cap shapes, {strippedCache.Count} unique compact noncoat near/far mesh assets.");
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();metrics.Add($"Existing {actors.Length} approved actors, {rs.Length} static renderers, {rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)} static triangles; no game state.");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines("../Docs/Art/TFART41/geometry_metrics.txt",metrics);Debug.Log("TFART41_BUILD_PASS "+string.Join("\n",metrics));
        }
    }
}
