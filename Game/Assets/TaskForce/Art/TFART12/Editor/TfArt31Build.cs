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
    public static class TfArt31Build
    {
        const string Root="Assets/TaskForce/Art/TFART31",Report="../Docs/Art/TFART31";
        [Serializable] class Metrics{public int beforeRenderers,afterRenderers,beforeTriangles,afterTriangles,beforeSubmeshes,afterSubmeshes,beforeMaterials,afterMaterials,actors,removedTriangles,harborTriangles,craneTriangles,containerTriangles,warehouseTriangles,waterTriangles;}
        static Material Existing(string name)
        {
            foreach(string dir in new[]{"TFART30/Materials","TFART24/Materials","TFART23/Materials","TFART12/Materials","TFART11/Materials","TFART06","TFART05"}){var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/{dir}/{name}.mat");if(m!=null)return m;}
            throw new Exception("Missing "+name);
        }
        static Material Tint(string name,string source,Color tint,float bump=.4f)
        {
            string path=Root+"/Materials/Art31_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Existing(source));m.name="Art31_"+name;AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(Existing(source));
            m.SetColor("_BaseColor",tint);m.SetFloat("_BumpScale",bump);EditorUtility.SetDirty(m);return m;
        }
        static void Count(GameObject env,out int renderers,out int tris,out int sub,out int mats)
        {
            var list=env.GetComponentsInChildren<MeshRenderer>();renderers=list.Length;tris=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);sub=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount);mats=list.SelectMany(r=>r.sharedMaterials).Distinct().Count();
        }
        static Material Water()
        {
            // Original periodic procedural surface; opaque low-cost URP material, no simulation, reflection camera,
            // dynamic ocean, water physics or vehicle controls.
            int n=512;var height=new float[n*n];var colors=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x/(float)n*2*Mathf.PI,v=y/(float)n*2*Mathf.PI;
                float swell=.42f*Mathf.Sin(u*3+v*2+Mathf.Sin(v*2+u)*1.4f)+.22f*Mathf.Cos(u*7-v*4+Mathf.Sin(u*2)*.9f)+.09f*Mathf.Sin(u*17+v*9)+.05f*Mathf.Cos(u*31-v*17);
                height[y*n+x]=swell;float q=.5f+.36f*swell;colors[y*n+x]=Color.Lerp(new Color(.065f,.16f,.18f),new Color(.17f,.29f,.30f),q);
            }
            var norm=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                var d=new Vector3(-(height[y*n+(x+1)%n]-height[y*n+(x+n-1)%n])*.85f,-(height[((y+1)%n)*n+x]-height[((y+n-1)%n)*n+x])*.85f,1).normalized;
                norm[y*n+x]=new Color(d.x*.5f+.5f,d.y*.5f+.5f,d.z*.5f+.5f,1);
            }
            void Save(string role,Color[] pix,bool normal)
            {
                var tex=new Texture2D(n,n,TextureFormat.RGBA32,false,normal);tex.SetPixels(pix);tex.Apply();string p=Root+"/Textures/HarborWater_"+role+".png";File.WriteAllBytes(p,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(p);
                var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=!normal;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Repeat;ti.maxTextureSize=512;ti.textureCompression=TextureImporterCompression.Compressed;ti.SaveAndReimport();
            }
            Save("Albedo",colors,false);Save("Normal",norm,true);
            string path=Root+"/Materials/Art31_HarborWater.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",new Color(.52f,.64f,.65f,1));m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/HarborWater_Albedo.png"));m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/HarborWater_Normal.png"));m.EnableKeyword("_NORMALMAP");
            m.SetTextureScale("_BaseMap",new Vector2(.16f,.16f));m.SetTextureScale("_BumpMap",new Vector2(.16f,.16f));m.SetFloat("_BumpScale",.25f);m.SetFloat("_Smoothness",.40f);m.SetFloat("_Metallic",0);EditorUtility.SetDirty(m);return m;
        }
        public static void Build()
        {
            var src=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART30/TFART30_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(src,Root+"/TFART31_Preview.unity",true);var scene=EditorSceneManager.OpenScene(Root+"/TFART31_Preview.unity",OpenSceneMode.Single);
            var env=GameObject.Find("Map01_EnvironmentModules");var stats=new Metrics();Count(env,out stats.beforeRenderers,out stats.beforeTriangles,out stats.beforeSubmeshes,out stats.beforeMaterials);
            // Remove only foliage inside this new decorative shoreline and wharf footprint, retaining city geometry.
            foreach(var r in env.GetComponentsInChildren<MeshRenderer>())
            {
                var f=r.GetComponent<MeshFilter>();var old=f.sharedMesh;var pos=old.vertices;Mesh work=null;
                for(int j=0;j<old.subMeshCount;j++)
                {
                    string m=r.sharedMaterials[j].name;if(!(m.Contains("Leaf")||m.Contains("Bark")||m.Contains("Grass")||m.Contains("Foliage")))continue;
                    var idx=old.GetTriangles(j);var kept=new List<int>();
                    for(int k=0;k<idx.Length;k+=3)
                    {
                        var p=r.transform.TransformPoint((pos[idx[k]]+pos[idx[k+1]]+pos[idx[k+2]])/3);bool cut=p.x> -41f&&p.x< -18.1f&&p.z>16.2f;foreach(var t in new[]{new Vector2(-23,17),new Vector2(-20,24),new Vector2(-33,21),new Vector2(-31,9)})cut|=Vector2.Distance(new Vector2(p.x,p.z),t)<3.8f;
                        if(cut)stats.removedTriangles++;else kept.AddRange(new[]{idx[k],idx[k+1],idx[k+2]});
                    }
                    if(kept.Count!=idx.Length){if(work==null)work=UnityEngine.Object.Instantiate(old);work.SetTriangles(kept,j,false);}
                }
                if(work!=null){work.RecalculateBounds();work.name="Art31_Trim_"+r.name;var path=Root+"/Meshes/"+work.name+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(asset==null){AssetDatabase.CreateAsset(work,path);asset=work;}else{EditorUtility.CopySerialized(work,asset);UnityEngine.Object.DestroyImmediate(work);}f.sharedMesh=asset;}
            }
            var water=Water();var foam=Tint("WaterEdge","Real_GlassHighlight",new Color(.31f,.45f,.43f,1),0);
            var concrete=Existing("Art23_FacadeDark");var pavement=Existing("Art23_Paving");var wall=Existing("Art23_Facade");var roof=Existing("Art12_Roof");var frame=Existing("Real_Frame");var wood=Existing("Env_Wood");var steel=Existing("Real_Steel");var glass=Existing("Real_Window");
            var ochre=Tint("FadedCrane","Real_Steel",new Color(.72f,.57f,.25f));var blue=Tint("PortBlue","Real_Steel",new Color(.34f,.47f,.57f));var rust=Tint("PortRust","Real_Steel",new Color(.59f,.33f,.25f));var olive=Tint("PortOlive","Real_Steel",new Color(.43f,.48f,.28f));
            var patched=new Dictionary<string,Dictionary<Material,Geo>>();
            string Cell(Vector3 p)=>p.x< -23?"-2_2":"-2_1";
            Geo Get(Vector3 p,Material m){string cell=Cell(p);if(!patched.TryGetValue(cell,out var grp))patched[cell]=grp=new Dictionary<Material,Geo>();if(!grp.TryGetValue(m,out var g))grp[m]=g=new Geo();return g;}
            void Box(Material m,float x,float y,float z,float w,float h,float d)=>Get(new Vector3(x,y,z),m).Box(new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.identity);
            void Beam(Material m,Vector3 a,Vector3 b,float w,float d){var v=b-a;Get((a+b)*.5f,m).Box((a+b)*.5f,new Vector3(w,v.magnitude,d),Quaternion.FromToRotation(Vector3.up,v.normalized));}
            int Total()=>patched.Values.SelectMany(x=>x.Values).Sum(g=>g.TriangleCount);
            // Broad water plane extends beyond art-camera boundary; straight quay with weathered retaining fascia.
            var wg=Get(new Vector3(-22,.15f,34),water);
            wg.Face(new Vector3(-60,.16f,23.75f),new Vector3(-18.4f,.16f,23.75f),new Vector3(-18.4f,.16f,70),new Vector3(-60,.16f,70),Vector3.up);
            stats.waterTriangles=wg.TriangleCount;
            Box(pavement,-28.0f,.24f,20,19.0f,.38f,7.5f);Box(pavement,-28.0f,.11f,13.3f,19f,.18f,6.0f);Box(concrete,-48.75f,.22f,23.50f,22.5f,.45f,.54f);Box(pavement,-18.73f,.10f,15.1f,.65f,.14f,6.3f);
            Box(concrete,-28.0f,.29f,23.73f,19,.55f,.62f);
            Box(wall,-28.0f,.53f,23.59f,19,.15f,.40f);Box(concrete,-18.34f,.28f,45.5f,.46f,.55f,44.2f);Box(wall,-18.24f,.59f,45.5f,.32f,.15f,44.2f);
            for(int i=0;i<10;i++)Box(concrete,-36.5f+i*1.9f,.40f,23.98f,.75f,.39f,.16f);
            // Broken strips of pale shoreline surface, not animated foam mechanics.
            for(int i=0;i<10;i++){float x=-36.5f+i*1.82f,z=24.12f+.11f*Mathf.Sin(i*1.91f);Get(new Vector3(x,.175f,z),foam).Patch(x,z,1.3f,.18f,.175f);}
            // Scenic wood boarding pier, deck with irregular plank tone and bulky end cap.
            Box(concrete,-23.5f,.39f,28.6f,5.5f,.63f,9.6f);
            for(int j=0;j<20;j++)Box(j%4==0?concrete:wood,-23.5f,.74f,24.1f+j*.47f,5.6f,.12f,.45f);
            foreach(float x in new[]{-26.25f,-20.75f})
            for(int i=0;i<4;i++){float z=25.5f+i*2.2f;Box(frame,x,.86f,z,.16f,1.00f,.18f);}
            Box(concrete,-23.5f,.79f,33.4f,5.65f,.20f,.32f);
            for(int i=0;i<5;i++)Box(frame,-36+i*4.0f,.70f,23.15f,.30f,.44f,.30f);
            // Tall original stationary civilian gantry silhouette. It is a single decorative model,
            // without machinery, mechanical detail or interactive controls.
            var start=Total();float gx=-31,gz=21.0f;
            foreach(float x in new[]{gx-3.1f,gx+3.1f})foreach(float z in new[]{gz-1.55f,gz+1.55f})
            {
                Box(ochre,x,4.00f,z,.38f,7.5f,.40f);Box(concrete,x,.53f,z,.90f,.44f,.86f);
                Beam(ochre,new Vector3(x,3.8f,z),new Vector3(gx,7.35f,z),.18f,.21f);
            }
            foreach(float z in new[]{gz-1.55f,gz+1.55f})
            {
                Box(ochre,gx,7.66f,z,7.4f,.48f,.55f);
                for(int i=0;i<4;i++)Beam(frame,new Vector3(gx-3.2f+i*1.6f,7.91f,z),new Vector3(gx-2.4f+i*1.6f,8.65f,z),.12f,.13f);
                Box(ochre,gx,8.61f,z,7.3f,.22f,.28f);
            }
            foreach(float x in new[]{gx-3.15f,gx,gx+3.15f})Box(ochre,x,7.82f,gz,.28f,.28f,3.46f);Box(blue,gx+2.44f,7.12f,gz-1.84f,.98f,.85f,.79f);Box(glass,gx+2.44f,7.25f,gz-2.25f,.71f,.48f,.055f);
            stats.craneTriangles=Total()-start;start=Total();
            // Original compact freight container modules with ribbed side silhouette, no brands or text.
            void Container(float x,float y,float z,Material paint)
            {
                Box(paint,x,y+1.08f,z,5.05f,2.15f,2.18f);
                foreach(int side in new[]{-1,1})for(int i=0;i<10;i++)Box(paint,x-2.27f+i*.5f,y+1.08f,z+side*1.12f,.085f,2.08f,.07f);
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1})Box(frame,x+end*2.49f,y+1.08f,z+side*1.07f,.15f,2.22f,.14f);
                Box(frame,x+2.56f,y+1.08f,z,.08f,2.12f,.07f);
            }
            Container(-22.1f,.43f,19.8f,rust);Container(-22.1f,2.62f,19.8f,blue);Container(-22.1f,.43f,17.2f,olive);Container(-33.5f,.43f,17.9f,blue);
            stats.containerTriangles=Total()-start;start=Total();
            // Modest gabled civilian freight shed, independent wall panels, glazing and shutter-like recess.
            float cx=-29.2f,cz=13.9f,w=8.4f,d=5.1f,h=3.9f;
            Box(wall,cx,h*.5f+.2f,cz,w,h,d);Box(concrete,cx,.27f,cz,w+.14f,.54f,d+.14f);
            var rg=Get(new Vector3(cx,h,cz),roof);
            foreach(int s in new[]{-1,1})
            {
                var a=new Vector3(cx-w*.5f-.18f,h+.93f,cz);var b=new Vector3(cx+w*.5f+.18f,h+.93f,cz);
                var c=new Vector3(cx+w*.5f+.18f,h+.25f,cz+s*(d*.5f+.15f));var e=new Vector3(cx-w*.5f-.18f,h+.25f,cz+s*(d*.5f+.15f));
                rg.Face(a,b,c,e,new Vector3(0,1,s*.3f));Get(a,wall).Tri(a,e,new Vector3(e.x,h+.25f,cz),Vector3.left);Get(b,wall).Tri(b,new Vector3(c.x,h+.25f,cz),c,Vector3.right);
            }
            Box(frame,cx,h+.98f,cz,w+.4f,.18f,.27f);
            foreach(float x in new[]{cx-2.3f,cx+2.3f})
            {
                Box(frame,x,1.60f,cz+d*.5f+.03f,2.45f,2.75f,.12f);Box(blue,x,1.60f,cz+d*.5f+.105f,2.22f,2.53f,.085f);
                for(int j=0;j<7;j++)Box(frame,x,.52f+j*.36f,cz+d*.5f+.158f,2.24f,.055f,.04f);
                Box(concrete,x,3.14f,cz+d*.5f+.12f,2.68f,.17f,.30f);Box(frame,x,1.60f,cz-d*.5f-.03f,2.45f,2.75f,.12f);Box(blue,x,1.60f,cz-d*.5f-.105f,2.22f,2.53f,.085f);for(int j=0;j<7;j++)Box(frame,x,.52f+j*.36f,cz-d*.5f-.158f,2.24f,.055f,.04f);Box(concrete,x,3.14f,cz-d*.5f-.12f,2.68f,.17f,.30f);
            }
            foreach(int side in new[]{-1,1})foreach(float z in new[]{cz-.95f,cz+1.2f})
            {
                Box(frame,cx+side*(w/2+.03f),2.52f,z,.12f,1.22f,1.24f);Box(glass,cx+side*(w/2+.11f),2.52f,z,.05f,1.00f,1.05f);
                Box(wall,cx+side*(w/2+.16f),1.94f,z,.27f,.14f,1.39f);
            }
            stats.warehouseTriangles=Total()-start;stats.harborTriangles=Total();
            foreach(var p in patched)AddToBatch(env,p.Key,p.Value);
            stats.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            Count(env,out stats.afterRenderers,out stats.afterTriangles,out stats.afterSubmeshes,out stats.afterMaterials);
            if(stats.beforeRenderers!=stats.afterRenderers||stats.afterTriangles>stats.beforeTriangles*1.12f||stats.actors!=11||stats.waterTriangles!=2||stats.craneTriangles<100)throw new Exception("ART31 budget/actor regression "+JsonUtility.ToJson(stats));
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(stats,true));Debug.Log("TFART31_BUILD_PASS "+JsonUtility.ToJson(stats));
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
            string path=Root+"/Meshes/Art31_Cell_"+cell+".asset";merged.name="Art31_Cell_"+cell;var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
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
