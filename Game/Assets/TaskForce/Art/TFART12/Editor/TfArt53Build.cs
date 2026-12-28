using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt53Build
    {
        const string Root="Assets/TaskForce/Art/TFART53",Report="../Docs/Art/TFART53";
        [Serializable] class Metrics{public int beforeRenderers,afterRenderers,beforeTriangles,afterTriangles,beforeSubmeshes,afterSubmeshes,beforeMaterials,afterMaterials,removedVehicle,removedProps,vehicleTriangles,propTriangles,actors;}
        static void Count(GameObject env,out int r,out int t,out int sub,out int m)
        {var a=env.GetComponentsInChildren<MeshRenderer>();r=a.Length;t=a.Sum(v=>v.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);sub=a.Sum(v=>v.GetComponent<MeshFilter>().sharedMesh.subMeshCount);m=a.SelectMany(v=>v.sharedMaterials).Distinct().Count();}
        static Material Surface(string name,string albedo,string normal,float gloss,float bump)
        {
            foreach(string map in new[]{albedo,normal}.Where(x=>x!=null)){var imp=(TextureImporter)AssetImporter.GetAtPath(Root+"/Textures/"+map+".png");imp.textureType=map==normal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=map!=normal;imp.mipmapEnabled=true;imp.filterMode=FilterMode.Trilinear;imp.wrapMode=name=="Glass"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;imp.maxTextureSize=1024;imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.SaveAndReimport();}
            string path=Root+"/Materials/Art53_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.name="Art53_"+name;m.SetColor("_BaseColor",name=="Paint"?new Color(.70f,.71f,.63f):name=="Wood"?new Color(.67f,.63f,.56f):new Color(.85f,.91f,.93f));m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+albedo+".png"));m.SetFloat("_Smoothness",gloss);m.SetFloat("_Metallic",0);m.SetFloat("_Cull",2);
            if(normal!=null){m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+normal+".png"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",bump);}
            EditorUtility.SetDirty(m);return m;
        }
        public static void Build()
        {
            var s=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART52/TFART52_Preview.unity");EditorSceneManager.SaveScene(s,Root+"/TFART53_Preview.unity",true);s=EditorSceneManager.OpenScene(Root+"/TFART53_Preview.unity");
            var env=GameObject.Find("Map01_EnvironmentModules");var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var met=new Metrics();Count(env,out met.beforeRenderers,out met.beforeTriangles,out met.beforeSubmeshes,out met.beforeMaterials);
            Material Get(string name)=>look.Patches.SelectMany(p=>p.original).First(m=>m!=null&&m.name==name);
            var paint=Surface("Paint","VanPaint_Albedo","VanPaint_Normal",.27f,.68f);var glass=Surface("Glass","VanGlass_Albedo",null,.25f,0);var wood=Surface("Wood","Wood_Albedo","Wood_Normal",.14f,.63f);
            var frame=Get("Real_Frame");var tire=Get("Art24_MatteTire");var hub=Get("Art24_HubDust");var lamp=Get("Real_GlassHighlight");var red=Get("Real_Brick");var darkWood=Get("Env_Wood");
            var van=new Dictionary<Material,Geo>();var props=new Dictionary<Material,Geo>();
            Geo G(Dictionary<Material,Geo> dict,Material mat){if(!dict.TryGetValue(mat,out var g)){g=new Geo();dict.Add(mat,g);}return g;}
            var origin=new Vector3(27,0,-3.1f);var rot=Quaternion.Euler(0,180,0);
            Vector3 P(float x,float y,float z)=>origin+rot*new Vector3(x,y,z);
            Vector3 N(Vector3 v)=>rot*v;
            // Original rounded static exterior: eleven length sections, curved 15-point shoulders and roof crown.
            var layout=new[]{(-2.17f,.64f,1.00f),(-2.09f,.78f,1.07f),(-1.77f,.87f,1.16f),(-1.31f,.90f,1.24f),(-.71f,.91f,1.93f),(-.36f,.91f,2.055f),(.43f,.91f,2.10f),(1.14f,.89f,2.075f),(1.72f,.86f,2.00f),(1.98f,.77f,1.90f),(2.07f,.71f,1.79f)};
            var shape=new[]{(-.76f,0f),(-.94f,.13f),(-1f,.40f),(-.98f,.60f),(-.87f,.84f),(-.68f,.97f),(-.36f,1.0f),(0f,1.012f),(.36f,1.0f),(.68f,.97f),(.87f,.84f),(.98f,.60f),(1f,.40f),(.94f,.13f),(.76f,0f)};
            var local=layout.Select(row=>shape.Select(q=>new Vector3(row.Item1,.81f+(row.Item3-.81f)*q.Item2,row.Item2*q.Item1)).ToArray()).ToArray();
            Vector3 Normal(int i,int k){int last=shape.Length-1;var a=local[Mathf.Min(i+1,local.Length-1)][k]-local[Mathf.Max(i-1,0)][k];var b=local[i][(k+1)%shape.Length]-local[i][(k+last)%shape.Length];var n=Vector3.Cross(a,b).normalized;var radial=new Vector3(0,local[i][k].y-(layout[i].Item3+.81f)*.5f,local[i][k].z);if(Vector3.Dot(n,radial)<0)n=-n;return N(n);}
            bool GlassFace(int i,int k)
            {
                // Forward sloping opaque windscreen and four side window bands; only surface artwork.
                if(i==3&&k>=4&&k<=9)return true;
                return (i==4||i==5||i==6)&&(k==3||k==4||k==9||k==10);
            }
            for(int i=0;i<local.Length-1;i++)for(int k=0;k<shape.Length;k++){
                int next=(k+1)%shape.Length;var a=local[i][k];var b=local[i][next];var c=local[i+1][next];var d=local[i+1][k];var v=new[]{P(a.x,a.y,a.z),P(b.x,b.y,b.z),P(c.x,c.y,c.z),P(d.x,d.y,d.z)};
                var normals=new[]{Normal(i,k),Normal(i,next),Normal(i+1,next),Normal(i+1,k)};
                var material=GlassFace(i,k)?glass:paint;
                Vector2 U(Vector3 x)=>Mathf.Abs(normals[0].y)>.7f?new Vector2((x.x+2.2f)/4.4f,(x.z+.95f)/1.9f):new Vector2((x.x+2.2f)/4.4f,Mathf.Clamp01(x.y/2.1f));
                var uv=new[]{U(a),U(b),U(c),U(d)};
                if(material==glass){
                    // Coherent opaque UV gradient across cabin face, never a transparent cabin.
                    if(i==3)uv=new[]{new Vector2((k-4)/6f,0),new Vector2((k-3)/6f,0),new Vector2((k-3)/6f,1),new Vector2((k-4)/6f,1)};
                    else uv=new[]{new Vector2((a.x+.71f)/1.85f,(a.y-1.25f)/.8f),new Vector2((b.x+.71f)/1.85f,(b.y-1.25f)/.8f),new Vector2((c.x+.71f)/1.85f,(c.y-1.25f)/.8f),new Vector2((d.x+.71f)/1.85f,(d.y-1.25f)/.8f)};
                }
                G(van,material).Quad(v,normals,uv);
                if(material==glass){
                    // Framing ribbons follow the existing shell profile and stay visually flush.
                    bool[] edge={i==0||!GlassFace(i-1,k),!GlassFace(i,next),i==local.Length-2||!GlassFace(i+1,k),!GlassFace(i,(k+shape.Length-1)%shape.Length)};
                    for(int e=0;e<4;e++)if(edge[e]){int e1=(e+1)%4;var aa=v[e]+normals[e]*.006f;var bb=v[e1]+normals[e1]*.006f;
                        var ai=Vector3.Lerp(aa,v[(e+3)%4],.09f)+normals[e]*.005f;var bi=Vector3.Lerp(bb,v[(e+2)%4],.09f)+normals[e1]*.005f;
                        G(van,frame).Face(aa,bb,bi,ai,(normals[e]+normals[e1]).normalized);}
                }
            }
            // Dividing opaque window trim, solely a visual dark ribbon on the original curved shell.
            for(int side=0;side<2;side++)foreach(int k in side==0?new[]{3,4}:new[]{9,10})
            {
                int row=6;Vector3 A(int index,float t)=>Vector3.Lerp(local[row][index],local[row+1][index],t);
                var a=A(k,0);var b=A(k+1,0);var c=A(k+1,.055f);var d=A(k,.055f);var norm=Normal(row,k);
                G(van,frame).Face(P(a.x,a.y,a.z)+norm*.009f,P(b.x,b.y,b.z)+norm*.009f,P(c.x,c.y,c.z)+norm*.009f,P(d.x,d.y,d.z)+norm*.009f,norm);
            }
            G(van,paint).Cap(local[0].Select(v=>P(v.x,v.y,v.z)).ToArray(),N(Vector3.left));G(van,paint).Cap(local[^1].Select(v=>P(v.x,v.y,v.z)).ToArray(),N(Vector3.right));
            // Real curved visual wheel cutouts in side skirt, not painted wheels. No actual wheel/vehicle functionality.
            foreach(int side in new[]{-1,1}){
                float Z(float x)=>side*(.875f-.13f*Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(x)-1.75f)/.45f)));
                float Lower(float x){float y=.38f;foreach(float cx in new[]{-1.30f,1.28f}){float d=Mathf.Abs(x-cx);if(d<.47f)y=Mathf.Max(y,.405f+Mathf.Sqrt(.47f*.47f-d*d));}return y;}
                for(int k=0;k<68;k++){float x=-2.10f+4.08f*k/68,xx=-2.10f+4.08f*(k+1)/68;G(van,paint).Face(P(x,Lower(x),Z(x)),P(xx,Lower(xx),Z(xx)),P(xx,.97f,Z(xx)),P(x,.97f,Z(x)),N(Vector3.forward*side),new[]{new Vector2((x+2.2f)/4.4f,Lower(x)/2.1f),new Vector2((xx+2.2f)/4.4f,Lower(xx)/2.1f),new Vector2((xx+2.2f)/4.4f,.97f/2.1f),new Vector2((x+2.2f)/4.4f,.97f/2.1f)});}
                foreach(float cx in new[]{-1.30f,1.28f}){
                    // rounded tire profile, sculpted exterior sidewall only
                    var profile=new[]{(.77f,.326f),(.80f,.385f),(.85f,.409f),(.97f,.410f),(1.02f,.388f),(1.055f,.329f)};
                    int seg=22;
                    for(int j=0;j<profile.Length-1;j++)for(int k=0;k<seg;k++){
                        Vector3 Point(int row,int index){float a=index*Mathf.PI*2/seg;return P(cx+Mathf.Cos(a)*profile[row].Item2,.410f+Mathf.Sin(a)*profile[row].Item2,side*profile[row].Item1);}
                        Vector3 Norm(int row,int index){float a=index*Mathf.PI*2/seg;float bevel=row==0?-.65f:row>=profile.Length-2?.65f:0;return N(new Vector3(Mathf.Cos(a),Mathf.Sin(a),side*bevel).normalized);}
                        G(van,tire).Quad(new[]{Point(j,k),Point(j,k+1),Point(j+1,k+1),Point(j+1,k)},new[]{Norm(j,k),Norm(j,k+1),Norm(j+1,k+1),Norm(j+1,k)},null);
                    }
                    Vector3 C=P(cx,.410f,side*1.055f);G(van,tire).Disc(C,N(Vector3.forward*side),.329f,N(Vector3.right),N(Vector3.up),22);G(van,hub).Disc(C+N(Vector3.forward*side)*.007f,N(Vector3.forward*side),.245f,N(Vector3.right),N(Vector3.up),18);
                    G(van,frame).Disc(C+N(Vector3.forward*side)*.012f,N(Vector3.forward*side),.135f,N(Vector3.right),N(Vector3.up),18);
                    G(van,hub).Disc(C+N(Vector3.forward*side)*.016f,N(Vector3.forward*side),.085f,N(Vector3.right),N(Vector3.up),16);
                    for(int a=0;a<5;a++){float phi=a*Mathf.PI*2/5;var q=C+N(new Vector3(Mathf.Cos(phi)*.166f,Mathf.Sin(phi)*.166f,side*.012f));G(van,frame).Disc(q,N(Vector3.forward*side),.032f,N(Vector3.right),N(Vector3.up),8);}
                    // subdued arch trim follows the actual cutout edge.
                    for(int i=0;i<14;i++){float a=i*Mathf.PI/14,b=(i+1)*Mathf.PI/14;Vector3 F(float ang,float radius)=>P(cx+Mathf.Cos(ang)*radius,.405f+Mathf.Sin(ang)*radius,side*.891f);
                        G(van,frame).Face(F(a,.472f),F(b,.472f),F(b,.505f),F(a,.505f),N(Vector3.forward*side));}
                }
                // Subtle painted seams, one visual handle/mirror and lower molding; no functional mechanisms.
                foreach(float x in new[]{-.68f,.46f,1.72f})G(van,frame).Face(P(x-.011f,1.03f,side*.916f),P(x+.011f,1.03f,side*.916f),P(x+.011f,1.43f,side*.914f),P(x-.011f,1.43f,side*.914f),N(Vector3.forward*side));
                foreach(float x in new[]{-.20f,1.08f})G(van,frame).BevelBox(P(x,1.27f,side*.920f),new Vector3(.17f,.040f,.035f),rot,.013f);
                G(van,frame).BevelBox(P(-.71f,1.39f,side*1.015f),new Vector3(.19f,.14f,.17f),rot,.035f);
                G(van,lamp).BevelBox(P(-2.12f,.91f,side*.545f),new Vector3(.10f,.16f,.33f),rot,.035f);
                G(van,red).BevelBox(P(2.06f,1.30f,side*.61f),new Vector3(.065f,.39f,.11f),rot,.025f);
            }
            G(van,frame).BevelBox(P(-2.14f,.55f,0),new Vector3(.20f,.21f,1.52f),rot,.05f);
            G(van,frame).BevelBox(P(2.06f,.57f,0),new Vector3(.20f,.19f,1.53f),rot,.045f);
            G(van,frame).BevelBox(P(-2.184f,.80f,0),new Vector3(.049f,.15f,.72f),rot,.016f);
            // Plain opaque rear glass insert, rounded external rectangle painted on the existing rear silhouette.
            G(van,glass).Face(P(2.075f,1.28f,-.52f),P(2.075f,1.28f,.52f),P(2.075f,1.68f,.46f),P(2.075f,1.68f,-.46f),N(Vector3.right),new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
            met.vehicleTriangles=van.Values.Sum(g=>g.Triangles);
            // Replace two existing rustic scene props at their original centers; no collision or interaction objects.
            var crate=new Vector3(5.2f,.31f,8.5f);var pallet=new Vector3(6.1f,.31f,9f);var qrot=Quaternion.Euler(0,12,0);
            Vector3 Q(Vector3 p)=>crate+qrot*p;
            G(props,darkWood).BevelBox(crate,new Vector3(.59f,.38f,.76f),qrot,.016f);
            for(int j=0;j<4;j++){
                float yy=-.145f+j*.096f;
                foreach(int side in new[]{-1,1}){
                    G(props,wood).Board(Q(new Vector3(side*.312f,yy,0)),new Vector3(.044f,.087f,.79f),qrot,false);
                    G(props,wood).Board(Q(new Vector3(0,yy,side*.397f)),new Vector3(.62f,.087f,.045f),qrot,true);
                }
            }
            for(int j=0;j<4;j++)G(props,wood).Board(Q(new Vector3(-.232f+j*.154f,.203f,0)),new Vector3(.145f,.039f,.79f),qrot,false);
            foreach(int side in new[]{-1,1})foreach(int x in new[]{-1,1})G(props,wood).BevelBox(Q(new Vector3(x*.235f,0,side*.424f)),new Vector3(.075f,.39f,.029f),qrot,.011f);
            var pr=Quaternion.Euler(0,-13,0);Vector3 R(Vector3 p)=>new Vector3(pallet.x,.12f,pallet.z)+pr*p;
            for(int j=0;j<3;j++)G(props,darkWood).Board(R(new Vector3(-.26f+j*.26f,.052f,0)),new Vector3(.105f,.10f,.76f),pr,false);
            for(int j=0;j<5;j++)G(props,wood).Board(R(new Vector3(0,.137f,-.31f+j*.155f)),new Vector3(.66f,.072f,.137f),pr,true);
            for(int j=0;j<2;j++)G(props,wood).Board(R(new Vector3(0,.018f,-.23f+j*.46f)),new Vector3(.66f,.041f,.11f),pr,true);
            met.propTriangles=props.Values.Sum(g=>g.Triangles);
            Replace(env,look,"2_-1",van,true,ref met.removedVehicle);
            Replace(env,look,"0_1",props,false,ref met.removedProps);
            EditorUtility.SetDirty(look);Count(env,out met.afterRenderers,out met.afterTriangles,out met.afterSubmeshes,out met.afterMaterials);met.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            if(met.beforeRenderers!=met.afterRenderers||met.actors!=8||met.removedVehicle<500||met.removedProps<40||met.afterTriangles>met.beforeTriangles*1.07f)throw new Exception("ART53 budget "+JsonUtility.ToJson(met));
            EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(met,true));Debug.Log("ART53_BUILD_PASS "+JsonUtility.ToJson(met));
        }
        static void Replace(GameObject env,Art36LookPreview look,string cell,Dictionary<Material,Geo> extras,bool vehicle,ref int removed)
        {
            var r=env.GetComponentsInChildren<MeshRenderer>().Single(x=>x.name=="Batch_"+cell);var patch=look.Patches.Single(p=>p.renderer==r);var source=r.GetComponent<MeshFilter>().sharedMesh;var mesh=UnityEngine.Object.Instantiate(source);var v=source.vertices;
            var removeMaterials=new HashSet<string>{"Art24_FadedOchre","Art24_MatteTire","Art24_HubDust","Art24_OpaqueGlass","Real_Frame","Real_GlassHighlight","Real_Brick"};
            for(int sub=0;sub<source.subMeshCount;sub++){
                var mat=patch.original[sub];if(vehicle?!removeMaterials.Contains(mat.name):mat.name!="Env_Wood")continue;
                var tri=source.GetTriangles(sub);var keep=new List<int>();
                for(int i=0;i<tri.Length;i+=3){var p=r.transform.TransformPoint((v[tri[i]]+v[tri[i+1]]+v[tri[i+2]])/3);
                    bool cut=vehicle?p.y>.01f&&p.y<2.45f&&Mathf.Abs(p.x-27)<2.43f&&Mathf.Abs(p.z+3.1f)<1.17f:p.y>.09f&&p.y<.66f&&((Mathf.Abs(p.x-5.2f)<.46f&&Mathf.Abs(p.z-8.5f)<.55f)||(Mathf.Abs(p.x-6.1f)<.46f&&Mathf.Abs(p.z-9f)<.55f));
                    if(cut)removed++;else keep.AddRange(new[]{tri[i],tri[i+1],tri[i+2]});}
                if(keep.Count!=tri.Length)mesh.SetTriangles(keep,sub,false);
            }
            var groups=new Dictionary<Material,List<CombineInstance>>();var temp=new List<Mesh>{mesh};
            var priorMats=patch.original.Select((m,i)=>(m,rev:patch.revised[i])).GroupBy(x=>x.m).ToDictionary(x=>x.Key,x=>x.First().rev);
            void Add(Material mat,Mesh m,int sub,Matrix4x4 x){if(!groups.TryGetValue(mat,out var list)){list=new List<CombineInstance>();groups.Add(mat,list);}list.Add(new CombineInstance{mesh=m,subMeshIndex=sub,transform=x});}
            for(int i=0;i<mesh.subMeshCount;i++)if(mesh.GetIndexCount(i)>0)Add(patch.original[i],mesh,i,Matrix4x4.identity);
            foreach(var p in extras){var m=p.Value.Finish();temp.Add(m);Add(p.Key,m,0,r.transform.worldToLocalMatrix);}
            var subs=new List<Mesh>();foreach(var p in groups){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(p.Value.ToArray(),true,true);subs.Add(m);}
            var merged=new Mesh{indexFormat=IndexFormat.UInt32,name="Art53_Prop_"+cell};merged.CombineMeshes(subs.Select(x=>new CombineInstance{mesh=x,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),false,false);merged.RecalculateBounds();
            var path=Root+"/Meshes/"+merged.name+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(asset==null){AssetDatabase.CreateAsset(merged,path);asset=merged;}else{EditorUtility.CopySerialized(merged,asset);UnityEngine.Object.DestroyImmediate(merged);}
            r.GetComponent<MeshFilter>().sharedMesh=asset;r.sharedMaterials=groups.Keys.ToArray();patch.original=groups.Keys.ToArray();patch.revised=groups.Keys.Select(m=>priorMats.TryGetValue(m,out var revised)?revised:m).ToArray();
            foreach(var m in temp.Concat(subs))UnityEngine.Object.DestroyImmediate(m);
        }
        sealed class Geo
        {
            readonly List<Vector3> v=new(),n=new();readonly List<Vector2> uv=new();readonly List<int> t=new();public int Triangles=>t.Count/3;
            public void Quad(Vector3[] p,Vector3[] normals,Vector2[] map)
            {
                map=map??new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
                if(Vector3.Dot(Vector3.Cross(p[1]-p[0],p[2]-p[0]),normals.Aggregate(Vector3.zero,(a,b)=>a+b))<0){(p[1],p[3])=(p[3],p[1]);(normals[1],normals[3])=(normals[3],normals[1]);(map[1],map[3])=(map[3],map[1]);}
                int k=v.Count;v.AddRange(p);n.AddRange(normals.Select(x=>x.normalized));uv.AddRange(map);t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,Vector2[] map=null)=>Quad(new[]{a,b,c,d},Enumerable.Repeat(normal,4).ToArray(),map);
            void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 q){if(Vector3.Dot(Vector3.Cross(b-a,c-a),q)<0)(b,c)=(c,b);int k=v.Count;v.AddRange(new[]{a,b,c});n.AddRange(Enumerable.Repeat(q.normalized,3));uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one});t.AddRange(new[]{k,k+1,k+2});}
            public void Cap(Vector3[] a,Vector3 normal){var mid=a.Aggregate(Vector3.zero,(x,y)=>x+y)/a.Length;for(int i=0;i<a.Length;i++)Tri(mid,a[i],a[(i+1)%a.Length],normal);}
            public void Disc(Vector3 c,Vector3 normal,float radius,Vector3 u,Vector3 w,int count){for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;Tri(c,c+(u*Mathf.Cos(a)+w*Mathf.Sin(a))*radius,c+(u*Mathf.Cos(b)+w*Mathf.Sin(b))*radius,normal);}}
            public void BevelBox(Vector3 p,Vector3 s,Quaternion q,float bevel)
            {
                var h=s*.5f;float b=Mathf.Min(bevel,Mathf.Min(h.x,Mathf.Min(h.y,h.z))*.6f);
                var rings=new[]{(-h.y,b),(-h.y+b,0f),(h.y-b,0f),(h.y,b)};
                Vector3[] R((float Y,float Inset) k){float x=h.x-k.Inset,z=h.z-k.Inset,f=Mathf.Min(b,Mathf.Min(x,z)*.45f);return new[]{new Vector3(-x+f,k.Y,-z),new Vector3(x-f,k.Y,-z),new Vector3(x,k.Y,-z+f),new Vector3(x,k.Y,z-f),new Vector3(x-f,k.Y,z),new Vector3(-x+f,k.Y,z),new Vector3(-x,k.Y,z-f),new Vector3(-x,k.Y,-z+f)};}
                var rr=rings.Select(R).ToArray();for(int i=0;i<3;i++)for(int j=0;j<8;j++){int k=(j+1)%8;var a=rr[i][j];var c=rr[i+1][k];var normal=Vector3.Cross(rr[i][k]-a,rr[i+1][j]-a).normalized;var rad=(a+c)*.5f;if(Vector3.Dot(normal,rad)<0)normal=-normal;Face(p+q*a,p+q*rr[i][k],p+q*c,p+q*rr[i+1][j],q*normal);}
                Cap(rr[0].Select(x=>p+q*x).ToArray(),q*Vector3.down);Cap(rr[3].Select(x=>p+q*x).ToArray(),q*Vector3.up);
            }
            public void Board(Vector3 p,Vector3 s,Quaternion q,bool longX)
            {
                Vector3 h=s*.5f;Vector3 L(float x,float y,float z)=>Vector3.Scale(h,new Vector3(x,y,z));
                void F(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 norm)
                {
                    Vector2 U(Vector3 x){float offset=p.x*.71f+p.z*.93f+p.y*1.78f;return longX?new Vector2(x.z*3+x.y*2+offset,x.x*1.4f+offset*.47f):new Vector2(x.x*3+x.y*2+offset,x.z*1.4f+offset*.47f);}
                    Face(p+q*a,p+q*b,p+q*c,p+q*d,q*norm,new[]{U(a),U(b),U(c),U(d)});
                }
                F(L(-1,-1,-1),L(-1,1,-1),L(1,1,-1),L(1,-1,-1),Vector3.back);
                F(L(-1,-1,1),L(1,-1,1),L(1,1,1),L(-1,1,1),Vector3.forward);
                F(L(-1,-1,-1),L(-1,-1,1),L(-1,1,1),L(-1,1,-1),Vector3.left);
                F(L(1,-1,-1),L(1,1,-1),L(1,1,1),L(1,-1,1),Vector3.right);
                F(L(-1,1,-1),L(-1,1,1),L(1,1,1),L(1,1,-1),Vector3.up);
                F(L(-1,-1,-1),L(1,-1,-1),L(1,-1,1),L(-1,-1,1),Vector3.down);
            }
            public Mesh Finish(){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateTangents();m.RecalculateBounds();return m;}
        }
    }
}
