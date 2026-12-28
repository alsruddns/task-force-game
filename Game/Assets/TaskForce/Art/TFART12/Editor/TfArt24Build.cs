using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt24Build
    {
        const string Root="Assets/TaskForce/Art/TFART24",Report="../Docs/Art/TFART24";
        [Serializable] class Metrics{public int beforeRenderers,afterRenderers,beforeTriangles,afterTriangles,beforeSubmeshes,afterSubmeshes,beforeMaterials,afterMaterials,actors,removedTriangles,replacedTrees,newVehicleTriangles,newVegetationTriangles;}
        static Material Existing(string name)
        {
            foreach(string dir in new[]{"TFART23/Materials","TFART12/Materials","TFART11/Materials","TFART06","TFART05"}){var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/{dir}/{name}.mat");if(m!=null)return m;}
            throw new Exception("Missing "+name);
        }
        static Material Tint(string name,string source,Color tint,float scale=1)
        {
            string path=Root+"/Materials/Art24_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Existing(source));m.name="Art24_"+name;AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(Existing(source));
            m.SetColor("_BaseColor",tint);if(scale!=1)m.SetTextureScale("_BaseMap",Vector2.one*scale);EditorUtility.SetDirty(m);return m;
        }
        static void Count(GameObject env,out int renderers,out int tris,out int sub,out int mats)
        {
            var list=env.GetComponentsInChildren<MeshRenderer>();renderers=list.Length;tris=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);sub=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount);mats=list.SelectMany(r=>r.sharedMaterials).Distinct().Count();
        }
        static readonly Vector3[] Vehicles={new Vector3(-23,0,2.5f),new Vector3(27,0,-3.1f)};
        static readonly Vector3[] Trees={new Vector3(-5,0,-9.5f),new Vector3(2,0,-9.6f),new Vector3(-3,0,-12.8f)};
        public static void Build()
        {
            var src=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART23/TFART23_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(src,Root+"/TFART24_Preview.unity",true);var scene=EditorSceneManager.OpenScene(Root+"/TFART24_Preview.unity",OpenSceneMode.Single);
            var env=GameObject.Find("Map01_EnvironmentModules");var stats=new Metrics();Count(env,out stats.beforeRenderers,out stats.beforeTriangles,out stats.beforeSubmeshes,out stats.beforeMaterials);
            // Remove original vehicle triangles and three tree sets from an isolated duplicate,
            // retaining all non-targeted ground/architecture triangles.
            var vehicleNames=new HashSet<string>{"Real_Vehicle","Real_Rubber","Real_Window","Real_Frame","Real_GlassHighlight","Real_Brick"};
            var treeNames=new HashSet<string>{"Real_Bark","Real_LeafCard"};
            var trimmed=new List<MeshRenderer>();
            foreach(var r in env.GetComponentsInChildren<MeshRenderer>())
            {
                var f=r.GetComponent<MeshFilter>();var old=f.sharedMesh;var pos=old.vertices;Mesh work=null;
                for(int j=0;j<old.subMeshCount;j++)
                {
                    var mat=r.sharedMaterials[j].name;bool vehicle=vehicleNames.Contains(mat),tree=treeNames.Contains(mat);if(!vehicle&&!tree)continue;
                    var indices=old.GetTriangles(j);var kept=new List<int>(indices.Length);
                    for(int k=0;k<indices.Length;k+=3)
                    {
                        var c=r.transform.TransformPoint((pos[indices[k]]+pos[indices[k+1]]+pos[indices[k+2]])/3);
                        bool cut=vehicle&&c.y>.015f&&c.y<2.45f&&Vehicles.Any(p=>Mathf.Abs(c.x-p.x)<2.43f&&Mathf.Abs(c.z-p.z)<1.15f);
                        cut|=tree&&c.y>0&&Trees.Any(p=>Vector2.Distance(new Vector2(c.x,c.z),new Vector2(p.x,p.z))<1.88f);
                        if(cut){stats.removedTriangles++;}else kept.AddRange(new[]{indices[k],indices[k+1],indices[k+2]});
                    }
                    if(kept.Count!=indices.Length){if(work==null)work=UnityEngine.Object.Instantiate(old);work.SetTriangles(kept,j,false);}
                }
                if(work!=null){work.RecalculateBounds();work.name="Art24_Trim_"+r.name;var path=Root+"/Meshes/"+work.name+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(asset==null){AssetDatabase.CreateAsset(work,path);asset=work;}else{EditorUtility.CopySerialized(work,asset);UnityEngine.Object.DestroyImmediate(work);}f.sharedMesh=asset;trimmed.Add(r);}
            }
            var slate=Tint("SlatePaint","Real_Vehicle",new Color(.68f,.76f,.78f),1.4f);
            var cream=Tint("FadedOchre","Real_Vehicle",new Color(.74f,.65f,.47f),1.4f);
            Texture2D PaintMap(string kind,string ext,bool normal,bool srgb)
            {
                string p=Root+"/Textures/NeglectedPaint_"+kind+"."+ext;var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;ti.sRGBTexture=srgb;ti.maxTextureSize=1024;ti.mipmapEnabled=true;ti.textureCompression=TextureImporterCompression.Compressed;ti.anisoLevel=4;ti.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            var paintTex=PaintMap("Albedo","jpg",false,true);var paintNormal=PaintMap("Normal","png",true,false);var paintMask=PaintMap("Mask","png",false,false);
            foreach(var mat in new[]{slate,cream}){mat.SetTexture("_BaseMap",paintTex);mat.SetTexture("_BumpMap",paintNormal);mat.SetTexture("_MetallicGlossMap",paintMask);mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Smoothness",.32f);EditorUtility.SetDirty(mat);}
            var rubber=Tint("MatteTire","Real_Rubber",new Color(.052f,.052f,.049f));rubber.SetFloat("_Smoothness",.05f);EditorUtility.SetDirty(rubber);var frame=Existing("Real_Frame");var glass=Tint("OpaqueGlass","Real_Window",new Color(.045f,.068f,.074f));var hub=Tint("HubDust","Real_Steel",new Color(.46f,.45f,.39f));
            var light=Existing("Real_GlassHighlight");var rust=Existing("Real_Brick");
            var leaf=Existing("Real_LeafCard");var shade=Tint("MatureLeaves","Real_LeafCard",new Color(.70f,.81f,.61f));var golden=Tint("AutumnLeaves","Real_LeafCard",new Color(.98f,.89f,.47f));var bark=Existing("Real_Bark");
            var soil=Existing("Art23_EdgeDirt");var ground=Existing("Art23_EdgeMoss");
            var patched=new Dictionary<string,Dictionary<Material,Geo>>();
            Geo Get(string cell,Material mat)
            {if(!patched.TryGetValue(cell,out var group)){group=new Dictionary<Material,Geo>();patched.Add(cell,group);}if(!group.TryGetValue(mat,out var g)){g=new Geo();group.Add(mat,g);}return g;}
            string Cell(Vector3 p)=>$"{Mathf.FloorToInt(p.x/12)}_{Mathf.FloorToInt(p.z/12)}";
            void Vehicle(Vector3 origin,bool tall,float yaw,Material paint)
            {
                string cell=Cell(origin);var rot=Quaternion.Euler(0,yaw,0);Vector3 P(float x,float y,float z)=>origin+rot*new Vector3(x,y,z);
                var g=Get(cell,paint);var dark=Get(cell,frame);var windows=Get(cell,glass);var tires=Get(cell,rubber);var hubs=Get(cell,hub);var lamps=Get(cell,light);var red=Get(cell,rust);
                // Sculpted exterior ring loft: chamfered bonnet, rake into cabin, rounded upper shoulders and rear liftgate.
                // Wheel openings are real gaps in lower side trim, not black triangles or wheel-painted texture.
                float roof=tall?2.10f:1.60f,waist=tall?1.24f:1.10f;
                var rows=new[]{(-2.18f,.69f,.86f,1.02f),(-1.94f,.86f,.83f,1.15f),(-1.29f,.89f,.84f,1.31f),(-.64f,.9f,.84f,roof-.04f),(.64f,.90f,.84f,roof),(1.66f,.87f,.84f,roof-.04f),(2.04f,.76f,.87f,roof-.18f)};
                Vector3[] Ring((float x,float w,float bottom,float top) row)
                {var(a,w,b,t)=row;return new[]{P(a,b,-w*.88f),P(a,b,w*.88f),P(a,Mathf.Min(waist,t-.12f),w),P(a,t-.18f,w*.93f),P(a,t,w*.76f),P(a,t,-w*.76f),P(a,t-.18f,-w*.93f),P(a,Mathf.Min(waist,t-.12f),-w)};}
                var rr=rows.Select(Ring).ToArray();
                for(int i=0;i<rr.Length-1;i++)for(int k=0;k<8;k++)
                {var a=rr[i][k];var b=rr[i][(k+1)%8];var c=rr[i+1][(k+1)%8];var d=rr[i+1][k];var normals=new[]{Vector3.down,new Vector3(0,-.05f,1),Vector3.forward,new Vector3(0,.7f,.7f),Vector3.up,new Vector3(0,.7f,-.7f),Vector3.back,new Vector3(0,-.05f,-1)};g.Face(a,b,c,d,rot*normals[k]);}
                g.Polygon(rr[0],rot*Vector3.left);g.Polygon(rr[^1],rot*Vector3.right);
                // Lower side skin follows rounded arches, tire silhouette remains visible.
                foreach(int side in new[]{-1,1})
                {
                    float z=side*.885f;
                    float Lower(float x){float v=.38f;foreach(float axle in new[]{-1.28f,1.28f}){float d=Mathf.Abs(x-axle);if(d<.48f)v=Mathf.Max(v,.43f+Mathf.Sqrt(.48f*.48f-d*d));}return v;}
                    for(int k=0;k<54;k++)
                    {float x=-2.04f+k*4.02f/54,xx=-2.04f+(k+1)*4.02f/54;g.Face(P(x,Lower(x),z),P(xx,Lower(xx),z),P(xx,.91f,z),P(x,.91f,z),rot*Vector3.forward*side);}
                    foreach(float axle in new[]{-1.28f,1.28f})
                    {
                        var c=P(axle,.405f,side*.84f);var o=P(axle,.405f,side*1.02f);
                        tires.Tube(c,o,.405f,.405f,26);tires.Tube(o,P(axle,.405f,side*1.075f),.405f,.34f,26);
                        hubs.Tube(P(axle,.405f,side*1.078f),P(axle,.405f,side*1.085f),.235f,.215f,16);
                        dark.Tube(P(axle,.405f,side*1.09f),P(axle,.405f,side*1.095f),.095f,.084f,12);
                    }
                    // Pane quadrilaterals follow the cabin profile; trim is visible in the silhouette.
                    windows.Face(P(-1.15f,waist+.055f,side*.922f),P(-.55f,waist+.055f,side*.922f),P(-.55f,roof-.23f,side*.895f),P(-.76f,roof-.34f,side*.899f),rot*Vector3.forward*side);
                    if(!tall)windows.Face(P(-.48f,waist+.055f,side*.922f),P(.72f,waist+.055f,side*.922f),P(.72f,roof-.24f,side*.898f),P(-.48f,roof-.24f,side*.898f),rot*Vector3.forward*side);
                    else windows.Face(P(-.48f,waist+.055f,side*.922f),P(.14f,waist+.055f,side*.922f),P(.14f,roof-.24f,side*.898f),P(-.48f,roof-.24f,side*.898f),rot*Vector3.forward*side);
                    dark.Box(P(-.47f,waist-.10f,z*1.03f),new Vector3(.13f,.045f,.045f),rot);
                    dark.Box(P(.80f,waist-.10f,z*1.03f),new Vector3(.20f,.045f,.045f),rot);
                    dark.Box(P(-.57f,1.12f,z*1.16f),new Vector3(.22f,.13f,.20f),rot);
                    lamps.Box(P(-2.10f,.93f,side*.58f),new Vector3(.09f,.15f,.30f),rot);
                    red.Box(P(2.01f,1.10f,side*.67f),new Vector3(.075f,.28f,.18f),rot);
                }
                // Front windscreen and rear glazed liftgate, shown as opaque dusty glass, never transparent cabin.
                windows.Face(P(-1.27f,1.36f,-.60f),P(-1.27f,1.36f,.60f),P(-.64f,roof+.009f,.64f),P(-.64f,roof+.009f,-.64f),rot*new Vector3(-.8f,.4f,0));
                windows.Face(P(2.055f,waist+.12f,-.58f),P(2.055f,waist+.12f,.58f),P(2.055f,roof-.30f,.58f),P(2.055f,roof-.30f,-.58f),rot*Vector3.right);
                dark.Box(P(0,.53f,0),new Vector3(3.08f,.21f,1.30f),rot);dark.Box(P(-2.20f,.55f,0),new Vector3(.14f,.16f,1.58f),rot);dark.Box(P(2.08f,.55f,0),new Vector3(.14f,.17f,1.52f),rot);
                dark.Box(P(-2.215f,.87f,0),new Vector3(.055f,.19f,.80f),rot);
                for(int i=0;i<3;i++)hubs.Box(P(-2.25f,.80f+i*.055f,0),new Vector3(.03f,.025f,.73f),rot);

            }
            Vehicle(Vehicles[0],false,180,slate);Vehicle(Vehicles[1],true,180,cream);
            stats.newVehicleTriangles=patched.Values.SelectMany(x=>x.Values).Sum(g=>g.TriangleCount);
            var rng=new System.Random(2417);float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
            void Tree(Vector3 o,float h,float spread,bool yellow)
            {
                string cell=Cell(o);var g=Get(cell,bark);var main=Get(cell,yellow?golden:shade);var secondary=Get(cell,leaf);
                Vector3 stem=o+new Vector3(R(-.28f,.28f),h*.46f,R(-.15f,.15f)),top=stem+new Vector3(R(-.38f,.38f),h*.46f,R(-.33f,.33f));
                g.Tube(o,stem,h*.047f,h*.027f,9);g.Tube(stem,top,h*.028f,h*.009f,8);
                for(int k=0;k<14;k++)
                {
                    float a=k*Mathf.PI*2/14+R(-.23f,.23f);float rad=spread*R(.39f,1f),y=h*R(.57f,1.01f);
                    var tip=o+new Vector3(Mathf.Cos(a)*rad,y,Mathf.Sin(a)*rad);var start=Vector3.Lerp(stem,top,R(.02f,.48f));var elbow=Vector3.Lerp(start,tip,.56f)+Vector3.down*.13f;
                    g.Tube(start,elbow,h*.014f,h*.008f,7);g.Tube(elbow,tip,h*.008f,h*.003f,6);
                    // Original uneven crown clusters, larger card groups and irregular gaps.
                    int count=R(0,1)>.28f?37:20;
                    for(int j=0;j<count;j++)
                    {
                        float phi=R(0,6.283f),tilt=R(-.9f,.9f);var c=tip+new Vector3(R(-.45f,.45f),R(-.28f,.42f),R(-.45f,.45f));
                        var u=new Vector3(Mathf.Cos(phi),R(-.16f,.16f),Mathf.Sin(phi)).normalized*R(.20f,.39f);
                        var w=new Vector3(-Mathf.Sin(phi)*Mathf.Sin(tilt),Mathf.Cos(tilt),Mathf.Cos(phi)*Mathf.Sin(tilt)).normalized*R(.22f,.44f);
                        (j%5==0?secondary:main).Card(c,u,w);
                    }
                }
                // Root litter and small patch transitions outside the street.
                Get(cell,soil).Patch(o.x,o.z,spread*1.9f,spread*1.65f,.018f);
                for(int k=0;k<11;k++)
                {float x=o.x+R(-1.2f,1.2f),z=o.z+R(-1.2f,1.2f);if(Vector2.Distance(new Vector2(x,z),new Vector2(o.x,o.z))<.35f)continue;
                 float a=R(0,6.28f);Get(cell,ground).Patch(x,z,R(.24f,.56f),R(.20f,.42f),.023f);
                 for(int j=0;j<3;j++){var center=new Vector3(x+R(-.11f,.11f),R(.16f,.28f),z+R(-.10f,.10f));var u=new Vector3(Mathf.Cos(a+j),0,Mathf.Sin(a+j))*R(.08f,.16f);var w=Vector3.up*center.y;secondary.Card(center,u,w);}
                }
            }
            Tree(Trees[0],3.15f,1.15f,true);Tree(Trees[1],4.18f,1.55f,false);Tree(Trees[2],4.68f,1.45f,false);
            stats.replacedTrees=3;stats.newVegetationTriangles=patched.Values.SelectMany(x=>x.Values).Sum(g=>g.TriangleCount)-stats.newVehicleTriangles;
            foreach(var pair in patched)AddToBatch(env,pair.Key,pair.Value);
            stats.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            Count(env,out stats.afterRenderers,out stats.afterTriangles,out stats.afterSubmeshes,out stats.afterMaterials);
            if(stats.beforeRenderers!=stats.afterRenderers||stats.afterTriangles>stats.beforeTriangles*1.12f||stats.actors!=11||stats.removedTriangles<100)throw new Exception("ART24 budget/actor regression "+JsonUtility.ToJson(stats));
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(stats,true));Debug.Log("TFART24_BUILD_PASS "+JsonUtility.ToJson(stats));
        }        static void AddToBatch(GameObject env,string cell,Dictionary<Material,Geo> extras)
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
            string path=Root+"/Meshes/Art24_Cell_"+cell+".asset";merged.name="Art24_Cell_"+cell;var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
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
