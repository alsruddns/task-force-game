using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt30Build
    {
        const string Root="Assets/TaskForce/Art/TFART30",Report="../Docs/Art/TFART30";
        [Serializable] class Metrics{public int beforeRenderers,afterRenderers,beforeTriangles,afterTriangles,beforeSubmeshes,afterSubmeshes,beforeMaterials,afterMaterials,actors,removedTriangles,clinicTriangles,storefrontTriangles,windows,signGlyphs;}
        static Material Existing(string name)
        {
            foreach(string dir in new[]{"TFART24/Materials","TFART23/Materials","TFART12/Materials","TFART11/Materials","TFART06","TFART05"}){var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/{dir}/{name}.mat");if(m!=null)return m;}
            throw new Exception("Missing "+name);
        }
        static Material Tint(string name,string source,Color tint,float bump=0.5f)
        {
            string path=Root+"/Materials/Art30_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Existing(source));m.name="Art30_"+name;AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(Existing(source));
            m.SetColor("_BaseColor",tint);m.SetFloat("_BumpScale",bump);EditorUtility.SetDirty(m);return m;
        }
        static void Count(GameObject env,out int renderers,out int tris,out int sub,out int mats)
        {
            var list=env.GetComponentsInChildren<MeshRenderer>();renderers=list.Length;tris=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);sub=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount);mats=list.SelectMany(r=>r.sharedMaterials).Distinct().Count();
        }
        public static void Build()
        {
            var src=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART29/TFART29_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(src,Root+"/TFART30_Preview.unity",true);var scene=EditorSceneManager.OpenScene(Root+"/TFART30_Preview.unity",OpenSceneMode.Single);
            var env=GameObject.Find("Map01_EnvironmentModules");var stats=new Metrics();Count(env,out stats.beforeRenderers,out stats.beforeTriangles,out stats.beforeSubmeshes,out stats.beforeMaterials);
            // Replace only old Office_C civic-block model in cloned art preview. No navmesh, collider,
            // gameplay floor or production Map01 scene changes. Retain all ground and vegetation triangles.
            foreach(var r in env.GetComponentsInChildren<MeshRenderer>())
            {
                var f=r.GetComponent<MeshFilter>();var old=f.sharedMesh;var pos=old.vertices;Mesh work=null;
                for(int j=0;j<old.subMeshCount;j++)
                {
                    var mat=r.sharedMaterials[j].name;
                    if(!(mat.Contains("Wall")||mat.Contains("Facade")||mat.Contains("Roof")||mat.Contains("Window")||mat.Contains("Frame")||mat.Contains("Steel")||mat.Contains("Glass")||mat.Contains("Brick")||mat.Contains("Wood")))continue;
                    var indices=old.GetTriangles(j);var kept=new List<int>(indices.Length);
                    for(int k=0;k<indices.Length;k+=3)
                    {
                        var c=r.transform.TransformPoint((pos[indices[k]]+pos[indices[k+1]]+pos[indices[k+2]])/3);
                        bool cut=c.y>.15f&&c.x>16.9f&&c.x<29.1f&&c.z>12.4f&&c.z<21.7f;
                        if(cut){stats.removedTriangles++;}else kept.AddRange(new[]{indices[k],indices[k+1],indices[k+2]});
                    }
                    if(kept.Count!=indices.Length){if(work==null)work=UnityEngine.Object.Instantiate(old);work.SetTriangles(kept,j,false);}
                }
                if(work!=null){work.RecalculateBounds();work.name="Art30_Trim_"+r.name;var path=Root+"/Meshes/"+work.name+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(asset==null){AssetDatabase.CreateAsset(work,path);asset=work;}else{EditorUtility.CopySerialized(work,asset);UnityEngine.Object.DestroyImmediate(work);}f.sharedMesh=asset;}
            }
            var cream=Tint("ClinicPlaster","Art23_Facade",new Color(.74f,.72f,.63f));
            var band=Tint("WeatheredTeal","Real_Steel",new Color(.40f,.54f,.50f),.30f);
            var foundation=Existing("Art23_FacadeDark");var stone=Existing("Art23_Brick");var roof=Existing("Art12_Roof");var metal=Existing("Real_Frame");var glass=Existing("Real_Window");var steel=Existing("Real_Steel");var wood=Existing("Env_Wood");
            var sign=Tint("SignInk","Real_GlassHighlight",new Color(.83f,.82f,.68f),0);
            var patched=new Dictionary<string,Dictionary<Material,Geo>>();
            // Spatial batches are preserved; modules are aggregated by material rather than one renderer per window.
            string Cell(Vector3 p)=>p.z<12f?"1_0":"1_1";
            Geo Get(Vector3 p,Material mat)
            {
                var cell=Cell(p);if(!patched.TryGetValue(cell,out var group)){group=new Dictionary<Material,Geo>();patched.Add(cell,group);}if(!group.TryGetValue(mat,out var g)){g=new Geo();group.Add(mat,g);}return g;
            }
            void Box(Material m,float x,float y,float z,float w,float h,float d)=>Get(new Vector3(x,y,z),m).Box(new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.identity);
            // Civic / clinic volumes: three-storey main ward, two-storey stepped public annex.
            // Solid exterior wall volume set back from true visible framed window niches.
            Box(foundation,23,.26f,17,11,.52f,8);
            void Wing(float cx,float cz,float w,float d,int floors,bool annex)
            {
                float height=floors*2.72f+.50f;float front=cz-d/2,left=cx-w/2,right=cx+w/2,back=cz+d/2;
                Box(foundation,cx,height*.5f,cz,w-.22f,height,d-.22f);
                Box(roof,cx,height+.08f,cz,w+.08f,.16f,d+.08f);
                // Wall modules with visible actual reveals; panels flank inset dark glazing.
                int nx=Mathf.Max(2,Mathf.RoundToInt(w/1.85f)),nz=Mathf.Max(3,Mathf.RoundToInt(d/1.85f));
                for(int side=0;side<4;side++)
                {
                    bool xAxis=side<2;float len=xAxis?w:d,fixedAxis=side==0?front:side==1?back:side==2?left:right;
                    float outward=side==0||side==2?-1:1,step=len/(xAxis?nx:nz),start=(xAxis?cx:cz)-len/2;
                    void Panel(Material m,float along,float y,float width,float h,float depth,float protrude)
                    {
                        if(xAxis)Box(m,along,y,fixedAxis+outward*protrude,width,h,depth);else Box(m,fixedAxis+outward*protrude,y,along,depth,h,width);
                    }
                    for(int f=0;f<floors;f++)
                    {
                        float y=.5f+2.72f*f;
                        Panel(f==0?stone:cream,start+len/2,y+.49f,len,.98f,.13f,0);
                        Panel(cream,start+len/2,y+2.36f,len,.72f,.13f,0);
                        Panel(band,start+len/2,y+2.69f,len,.12f,.22f,.03f);
                        for(int i=0;i<(xAxis?nx:nz);i++)
                        {
                            float a=start+(i+.5f)*step,ww=step*.68f;
                            bool entry=annex&&side==0&&f==0&&i==(xAxis?nx:nz)/2;
                            Panel(cream,a-step*.5f,y+1.49f,step*.29f,1.08f,.15f,0);
                            if(entry)
                            {
                                Panel(glass,a,y+.97f,ww,1.92f,.05f,-.025f);Panel(metal,a,y+1.02f,.075f,2.0f,.10f,.045f);
                            }
                            else
                            {
                                Panel(glass,a,y+1.48f,ww,1.02f,.055f,-.03f);
                                Panel(metal,a,y+1.48f,.07f,1.04f,.085f,.025f);
                                Panel(metal,a,y+1.52f,ww,.055f,.08f,.025f);
                                Panel(cream,a,y+.95f,ww+.18f,.12f,.26f,.075f);
                                Panel(cream,a,y+2.01f,ww+.12f,.11f,.25f,.075f);
                                // occasional wooden cover and lowered opaque blind, deliberately imperfect pattern
                                if((i+f*3+side)%9==2)Panel(wood,a,y+1.39f,ww*.88f,.56f,.07f,.065f);
                                stats.windows++;
                            }
                        }
                        Panel(cream,start+len,y+1.49f,step*.29f,1.08f,.15f,0);
                    }
                    Panel(foundation,start+len/2,height+.37f,len,.65f,.24f,.03f);
                    Panel(cream,start+len/2,height+.70f,len,.11f,.31f,.03f);
                }
                Box(steel,cx+.5f,height+.46f,cz+.48f,1.35f,.60f,1.18f);
                Box(metal,cx+.5f,height+.80f,cz+.48f,1.44f,.09f,1.24f);
                for(int i=0;i<4;i++)Box(metal,cx+.04f+i*.29f,height+.46f,cz-.12f,.14f,.30f,.045f);
                Box(foundation,cx-w*.24f,height+.54f,cz+d*.25f,.84f,.90f,.82f);
                Box(roof,cx-w*.24f,height+1.05f,cz+d*.25f,1.02f,.14f,.99f);
            }
            Wing(24.35f,17.05f,8.0f,7.9f,3,false);
            Wing(18.90f,16.80f,2.9f,7.4f,2,true);
            // Main entrance and canopied foyer across the ward facade, nonfunctional architectural dressing.
            Box(foundation,21.25f,.17f,12.35f,4.8f,.30f,1.2f);
            Box(band,21.25f,2.73f,12.16f,4.7f,.30f,1.90f);
            Box(roof,21.25f,2.92f,12.16f,4.85f,.12f,1.98f);
            foreach(float x in new[]{19.1f,23.4f})Box(foundation,x,1.42f,11.35f,.24f,2.65f,.26f);
            Box(glass,21.25f,1.17f,13.02f,3.50f,1.96f,.12f);
            foreach(float x in new[]{19.59f,20.8f,21.9f,22.91f})Box(metal,x,1.17f,12.945f,.08f,1.98f,.08f);
            Box(band,21.25f,3.20f,11.20f,5.3f,.62f,.16f);
            // Original hand-drawn 5x7 glyph signage; no fonts, real brand, or medical emblem.
            var glyph=new Dictionary<char,string[]>{
                ['N']=new[]{"10001","11001","11001","10101","10011","10011","10001"},
                ['O']=new[]{"01110","10001","10001","10001","10001","10001","01110"},
                ['R']=new[]{"11110","10001","10001","11110","10100","10010","10001"},
                ['T']=new[]{"11111","00100","00100","00100","00100","00100","00100"},
                ['H']=new[]{"10001","10001","10001","11111","10001","10001","10001"},
                ['C']=new[]{"01111","10000","10000","10000","10000","10000","01111"},
                ['L']=new[]{"10000","10000","10000","10000","10000","10000","11111"},
                ['I']=new[]{"11111","00100","00100","00100","00100","00100","11111"}
            };
            const string title="NORTH CLINIC";float pp=.065f;float sx=21.25f-(title.Length*6-1)*pp*.5f;
            for(int i=0;i<title.Length;i++)
            {
                if(!glyph.TryGetValue(title[i],out var rows))continue;stats.signGlyphs++;
                for(int y=0;y<7;y++)for(int x=0;x<5;x++)if(rows[y][x]=='1'){
                    float px=sx+(i*6+x)*pp,py=3.20f+(3-y)*pp;var o=new Vector3(px,py,11.11f);Get(o,sign).Face(o+new Vector3(-pp*.49f,-pp*.49f,0),o+new Vector3(pp*.49f,-pp*.49f,0),o+new Vector3(pp*.49f,pp*.49f,0),o+new Vector3(-pp*.49f,pp*.49f,0),Vector3.back);
                }
            }
            // Building scale and occupancy cues; civilian planters, seats and curb.
            foreach(float x in new[]{17.75f,24.7f,27.1f})
            {
                Box(foundation,x,.34f,11.92f,1.15f,.64f,.65f);Box(Existing("Art23_EdgeDirt"),x,.68f,11.92f,1.02f,.08f,.54f);
                Box(wood,x,.79f,11.52f,1.20f,.11f,.28f);
            }
            stats.clinicTriangles=patched.Values.SelectMany(x=>x.Values).Sum(g=>g.TriangleCount);
            // Small boarded civilian storefront annex beside clinic; visible trim and awning with no real brand.
            Box(cream,30.20f,1.82f,17.6f,2.6f,3.64f,5.9f);Box(roof,30.20f,3.72f,17.6f,2.82f,.16f,6.12f);
            Box(glass,30.20f,1.52f,14.62f,1.95f,1.95f,.07f);Box(metal,30.20f,1.52f,14.56f,.11f,1.99f,.09f);
            Box(wood,30.15f,1.42f,14.51f,1.72f,.47f,.06f);Box(band,30.2f,2.80f,14.32f,2.75f,.35f,.72f);
            Box(foundation,30.2f,.35f,14.60f,2.6f,.55f,.18f);Box(cream,30.2f,3.85f,14.65f,2.82f,.45f,.20f);
            stats.storefrontTriangles=patched.Values.SelectMany(x=>x.Values).Sum(g=>g.TriangleCount)-stats.clinicTriangles;
            foreach(var pair in patched)AddToBatch(env,pair.Key,pair.Value);
            stats.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;Count(env,out stats.afterRenderers,out stats.afterTriangles,out stats.afterSubmeshes,out stats.afterMaterials);
            if(stats.beforeRenderers!=stats.afterRenderers||stats.afterTriangles>stats.beforeTriangles*1.12f||stats.actors!=11||stats.removedTriangles<100||stats.windows<30)throw new Exception("ART30 budget/actor regression "+JsonUtility.ToJson(stats));
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(stats,true));Debug.Log("TFART30_BUILD_PASS "+JsonUtility.ToJson(stats));
        }
        static void AddToBatch(GameObject env,string cell,Dictionary<Material,Geo> extras)
        {
            var renderer=env.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Batch_"+cell);
            var filter=renderer.GetComponent<MeshFilter>();var source=filter.sharedMesh;
            var groups=new Dictionary<Material,List<CombineInstance>>();
            void Add(Material mat,Mesh mesh,int sub,Matrix4x4 matrix)
            {if(!groups.TryGetValue(mat,out var list)){list=new List<CombineInstance>();groups.Add(mat,list);}list.Add(new CombineInstance{mesh=mesh,subMeshIndex=sub,transform=matrix});}
            for(int i=0;i<source.subMeshCount;i++)if(source.GetIndexCount(i)>0)Add(renderer.sharedMaterials[i],source,i,Matrix4x4.identity);
            var temporary=new List<Mesh>();
            foreach(var p in extras){var m=p.Value.Finish();temporary.Add(m);Add(p.Key,m,0,renderer.transform.worldToLocalMatrix);}
            var mergedSub=new List<Mesh>();
            foreach(var p in groups){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(p.Value.ToArray(),true,true);mergedSub.Add(m);}
            var merged=new Mesh{indexFormat=IndexFormat.UInt32};merged.CombineMeshes(mergedSub.Select(m=>new CombineInstance{mesh=m,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),false,false);merged.RecalculateBounds();
            string path=Root+"/Meshes/Art30_Cell_"+cell+".asset";merged.name="Art30_Cell_"+cell;var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(asset==null){AssetDatabase.CreateAsset(merged,path);asset=merged;}else{EditorUtility.CopySerialized(merged,asset);UnityEngine.Object.DestroyImmediate(merged);}
            filter.sharedMesh=asset;renderer.sharedMaterials=groups.Keys.ToArray();
            foreach(var m in temporary.Concat(mergedSub))UnityEngine.Object.DestroyImmediate(m);
        }
        sealed class Geo
        {
            readonly List<Vector3> v=new(),n=new();readonly List<Vector2> uv=new();readonly List<int> tri=new();
            public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 norm)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),norm)<0)(b,d)=(d,b);
                int k=v.Count;v.AddRange(new[]{a,b,c,d});n.AddRange(Enumerable.Repeat(norm.normalized,4));
                foreach(var p in new[]{a,b,c,d})uv.Add(Mathf.Abs(norm.y)>.7f?new Vector2(p.x,p.z)*.65f:Mathf.Abs(norm.x)>.7f?new Vector2(p.z,p.y)*.65f:new Vector2(p.x,p.y)*.65f);
                tri.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Box(Vector3 center,Vector3 size,Quaternion q)
            {
                Vector3 h=size*.5f;Vector3 P(float x,float y,float z)=>center+q*Vector3.Scale(h,new Vector3(x,y,z));
                Face(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),q*Vector3.back);
                Face(P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),q*Vector3.forward);
                Face(P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),q*Vector3.left);
                Face(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),q*Vector3.right);
                Face(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),q*Vector3.up);
                Face(P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),q*Vector3.down);
            }
            public void Patch(float x,float z,float w,float d,float height)
            {
                // irregular rubble/repair patch, subtly uneven but no collider / gameplay geometry.
                int k=v.Count;v.Add(new Vector3(x,height,z));n.Add(Vector3.up);uv.Add(new Vector2(x,z)*.65f);
                for(int i=0;i<8;i++)
                {
                    float a=-i*Mathf.PI/4,rr=.84f+.16f*Mathf.Sin(i*3.7f+x);var p=new Vector3(x+Mathf.Cos(a)*w*.5f*rr,height,z+Mathf.Sin(a)*d*.5f*rr);
                    v.Add(p);n.Add(Vector3.up);uv.Add(new Vector2(p.x,p.z)*.65f);
                }
                for(int i=0;i<8;i++)tri.AddRange(new[]{k,k+1+i,k+1+(i+1)%8});
            }
            public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 norm)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),norm)<0)(b,c)=(c,b);
                int k=v.Count;v.AddRange(new[]{a,b,c});n.AddRange(Enumerable.Repeat(norm.normalized,3));
                foreach(var p in new[]{a,b,c})uv.Add(Mathf.Abs(norm.y)>.7f?new Vector2(p.x,p.z)*.65f:Mathf.Abs(norm.x)>.7f?new Vector2(p.z,p.y)*.65f:new Vector2(p.x,p.y)*.65f);
                tri.AddRange(new[]{k,k+1,k+2});
            }
            public void Polygon(Vector3[] p,Vector3 norm){for(int i=1;i<p.Length-1;i++)Tri(p[0],p[i],p[i+1],norm);}
            public void Card(Vector3 center, Vector3 u,Vector3 w)
            {
                Vector3 norm=Vector3.Cross(u,w).normalized;
                int k=v.Count;v.AddRange(new[]{center-u-w,center+u-w,center+u+w,center-u+w});
                n.AddRange(Enumerable.Repeat(norm,4));uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                tri.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Tube(Vector3 a,Vector3 b,float ra,float rb,int seg=10,bool caps=true)
            {
                var axis=(b-a).normalized;var u=Vector3.Cross(axis,Mathf.Abs(axis.y)<.8f?Vector3.up:Vector3.right).normalized;var w=Vector3.Cross(axis,u).normalized;
                for(int i=0;i<seg;i++)
                {
                    float t=i*Mathf.PI*2/seg,s=(i+1)*Mathf.PI*2/seg;
                    var d=u*Mathf.Cos(t)+w*Mathf.Sin(t);var e=u*Mathf.Cos(s)+w*Mathf.Sin(s);
                    Face(a+d*ra,a+e*ra,b+e*rb,b+d*rb,(d+e).normalized);
                    if(caps){Tri(a,a+e*ra,a+d*ra,-axis);Tri(b,b+d*rb,b+e*rb,axis);}
                }
            }
            public int TriangleCount=>tri.Count/3;
            public Mesh Finish(){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateTangents();m.RecalculateBounds();return m;}
        }
    }
}
