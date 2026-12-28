using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.SurfacePolish
{
    /// <summary>Original civic clinic architectural art module. No colliders, navigation, visibility logic or functionality.</summary>
    public static class TfArt37Build
    {
        const string Root="Assets/TaskForce/Art/TFART37";
        static readonly Vector3 Origin=new Vector3(24,.13f,30.5f);
        static Material Existing(string name)
        {
            foreach(string dir in new[]{"TFART36/Materials","TFART30/Materials","TFART24/Materials","TFART23/Materials","TFART12/Materials","TFART11/Materials","TFART06","TFART05"}){var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/{dir}/{name}.mat");if(m!=null)return m;}
            throw new Exception("Missing "+name);
        }
        static Material Tint(string name,string source,Color tint,float smooth=.25f)
        {
            string p=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);var original=Existing(source);
            if(m==null){m=new Material(original);AssetDatabase.CreateAsset(m,p);}else m.CopyPropertiesFromMaterial(original);m.name=name;m.SetColor("_BaseColor",tint);m.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(m);return m;
        }
        static Material Tile()
        {
            const int n=512;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false,false);var pixels=new Color[n*n];
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                float u=(i+.5f)/n*4,v=(j+.5f)/n*4;float x=u-Mathf.Floor(u),y=v-Mathf.Floor(v),d=Mathf.Min(Mathf.Min(x,1-x),Mathf.Min(y,1-y));
                float grain=Mathf.PerlinNoise(i*.13f,j*.13f)*.055f+Mathf.PerlinNoise(i*.014f,j*.014f)*.06f-.055f*Mathf.PerlinNoise(i*.025f+7,j*.025f+9);
                float tint=((Mathf.FloorToInt(u)+Mathf.FloorToInt(v))%3)*.015f;
                var c=new Color(.62f+grain+tint,.62f+grain+tint,.57f+grain+tint,1);pixels[j*n+i]=Color.Lerp(new Color(.29f,.31f,.29f),c,Mathf.SmoothStep(0,1,Mathf.Clamp01(d/.012f)));
            }
            var path=Root+"/Textures/OriginalVinylTile.png";tex.SetPixels(pixels);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.sRGBTexture=true;imp.wrapMode=TextureWrapMode.Repeat;imp.mipmapEnabled=true;imp.maxTextureSize=n;imp.SaveAndReimport();
            var m=Tint("Art37_VinylFloor","Art23_Paving",new Color(.63f,.65f,.61f),.27f);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));m.SetTextureScale("_BaseMap",new Vector2(.78f,.78f));m.SetTexture("_BumpMap",null);m.DisableKeyword("_NORMALMAP");m.SetTexture("_MetallicGlossMap",null);m.DisableKeyword("_METALLICSPECGLOSSMAP");EditorUtility.SetDirty(m);return m;
        }
        // One multi-material mesh per independently visible architectural group. Far asset omits tiny decorative pieces.
        sealed class Geo
        {
            readonly List<Vector3> v=new(),n=new();readonly List<Vector2> uv=new();readonly Dictionary<Material,List<int>> tris=new();
            public Material[] Materials=>tris.Keys.ToArray();
            public void Face(Material mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 norm)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),norm)<0)(b,d)=(d,b);int k=v.Count;v.AddRange(new[]{a,b,c,d});n.AddRange(Enumerable.Repeat(norm.normalized,4));
                foreach(var p in new[]{a,b,c,d})uv.Add(Mathf.Abs(norm.y)>.7f?new Vector2(p.x,p.z)*.65f:Mathf.Abs(norm.x)>.7f?new Vector2(p.z,p.y)*.65f:new Vector2(p.x,p.y)*.65f);
                if(!tris.TryGetValue(mat,out var list)){list=new List<int>();tris.Add(mat,list);}list.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Box(Material m,Vector3 c,Vector3 size,Quaternion q)
            {
                var h=size*.5f;Vector3 P(float x,float y,float z)=>c+q*Vector3.Scale(h,new Vector3(x,y,z));
                Face(m,P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),q*Vector3.back);Face(m,P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),q*Vector3.forward);
                Face(m,P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),q*Vector3.left);Face(m,P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),q*Vector3.right);
                Face(m,P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),q*Vector3.up);Face(m,P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),q*Vector3.down);
            }
            public void Tube(Material m,Vector3 a,Vector3 b,float radius,int sides)
            {
                var axis=(b-a).normalized;var u=Vector3.Cross(axis,Mathf.Abs(axis.y)<.8f?Vector3.up:Vector3.right).normalized;var w=Vector3.Cross(axis,u).normalized;
                for(int i=0;i<sides;i++){var d=u*Mathf.Cos(i*2*Mathf.PI/sides)+w*Mathf.Sin(i*2*Mathf.PI/sides);var e=u*Mathf.Cos((i+1)*2*Mathf.PI/sides)+w*Mathf.Sin((i+1)*2*Mathf.PI/sides);Face(m,a+d*radius,a+e*radius,b+e*radius,b+d*radius,(d+e).normalized);}
            }
            public Mesh Finish(Material[] palette)
            {
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);mesh.subMeshCount=palette.Length;
                for(int i=0;i<palette.Length;i++)mesh.SetTriangles(tris.TryGetValue(palette[i],out var data)?data:Array.Empty<int>().ToList(),i);mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
            }
        }
        static Mesh Save(Mesh m,string name)
        {
            string path=Root+"/Meshes/"+name+".asset";m.name=name;var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null){AssetDatabase.CreateAsset(m,path);return m;}EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);return old;
        }
        sealed class Groups
        {
            public readonly Geo[] near=Enumerable.Range(0,6).Select(_=>new Geo()).ToArray(),far=Enumerable.Range(0,6).Select(_=>new Geo()).ToArray();
            public void Box(int g,Material m,float x,float y,float z,float w,float h,float d,bool small=false,float angle=0){var c=new Vector3(x,y,z);var s=new Vector3(w,h,d);var q=Quaternion.Euler(0,angle,0);near[g].Box(m,c,s,q);if(!small)far[g].Box(m,c,s,q);}
            public void Rail(int g,Material m,Vector3 a,Vector3 b,float radius,bool small=false){near[g].Tube(m,a,b,radius,8);if(!small)far[g].Tube(m,a,b,radius,4);}
        }
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Textures");AssetDatabase.Refresh();
            var src=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART36/TFART36_Preview.unity",OpenSceneMode.Single);EditorSceneManager.SaveScene(src,Root+"/TFART37_Preview.unity",true);var scene=EditorSceneManager.OpenScene(Root+"/TFART37_Preview.unity",OpenSceneMode.Single);
            var wall=Tint("Art37_InteriorPlaster","Art30_ClinicPlaster",new Color(.83f,.81f,.73f),.21f);var exterior=Existing("Look36_Art30_ClinicPlaster");var baseboard=Existing("Art30_WeatheredTeal");var dark=Existing("Art23_FacadeDark");var roof=Existing("Look36_Art12_Roof");
            var floor=Tile();var wood=Existing("Env_Wood");var metal=Existing("Real_Frame");var glass=Existing("Real_Window");var paved=Existing("Look36_Art23_Paving");
            var cushion=Tint("Art37_Upholstery","Art11_RoofCanvas",new Color(.35f,.53f,.49f),.20f);var cloth=Tint("Art37_ClinicLinen","Art23_Facade",new Color(.82f,.82f,.75f),.18f);var cabinet=Tint("Art37_Laminate","Art23_Facade",new Color(.64f,.67f,.63f),.28f);var matScreen=Tint("Art37_DeskScreen","Real_GlassHighlight",new Color(.22f,.29f,.30f),.33f);
            var g=new Groups();const int site=0,lower=1,lowerHigh=2,upper=3,upperHigh=4,top=5;
            // Site slab, path and sheltered entrance. No colliders or actual architectural engineering.
            g.Box(site,paved,0,.04f,0,14.6f,.08f,11.2f);g.Box(site,paved,0,.055f,-6.1f,3.5f,.11f,2.0f);g.Box(site,dark,0,.14f,0,12.6f,.23f,9.3f);g.Box(site,dark,0,.16f,-4.9f,3.1f,.21f,.7f);g.Box(site,paved,0,.26f,-4.74f,2.8f,.13f,.58f);
            g.Box(lower,floor,0,.29f,0,12.05f,.12f,8.8f);
            const float lv1=.35f,lv2=3.20f,wallH=2.8f;
            // Real mesh opening in second floor, not painted stairwell: four floor rectangles around the stair void.
            g.Box(upper,dark,-1.55f,lv2-.17f,0,9.1f,.30f,9.0f);g.Box(upper,dark,5.60f,lv2-.17f,0,1.05f,.30f,9.0f);g.Box(upper,dark,4.05f,lv2-.17f,-2.2f,2.1f,.30f,4.6f);g.Box(upper,dark,4.05f,lv2-.17f,4.03f,2.1f,.30f,.93f);
            g.Box(upper,floor,-1.55f,lv2-.02f,0,9.1f,.06f,8.8f);g.Box(upper,floor,5.60f,lv2-.02f,0,1.05f,.06f,8.8f);g.Box(upper,floor,4.05f,lv2-.02f,-2.2f,2.1f,.06f,4.6f);g.Box(upper,floor,4.05f,lv2-.02f,4.03f,2.1f,.06f,.78f);
            // Exterior split-height panels: low wall outline remains when upper portions and roof are hidden.
            void Outer(int low,int high,float level,bool entry)
            {
                for(int side=0;side<4;side++)
                {
                    bool horizontal=side<2;float extent=horizontal?12.2f:8.9f;float edge=side==0?-4.5f:side==1?4.5f:side==2?-6.1f:6.1f;float step=extent/(horizontal?6:4);int count=horizontal?6:4;
                    void Panel(int group,Material m,float along,float y,float width,float height,float depth=.22f,float shift=0,bool small=false){if(horizontal)g.Box(group,m,along,y,edge+shift,width,height,depth,small);else g.Box(group,m,edge+shift,y,along,depth,height,width,small);}
                    for(int k=0;k<count;k++)
                    {
                        float start=-extent*.5f+k*step,center=start+step*.5f;
                        bool door=entry&&side==0&&(k==2||k==3);
                        if(door){Panel(high,exterior,center,level+2.58f,step,.44f);Panel(high,metal,start,level+1.13f,.065f,2.26f,.12f);continue;}
                        Panel(low,exterior,center,level+.40f,step,.80f);Panel(low,baseboard,center,level+.09f,step,.15f,.26f);
                        Panel(high,exterior,center,level+2.43f,step,.74f);Panel(high,exterior,start,level+1.54f,.34f,1.45f);
                        Panel(high,glass,center,level+1.52f,step-.34f,1.36f,.10f);Panel(high,metal,center,level+1.52f,.058f,1.40f,.16f,0,true);Panel(high,metal,center,level+1.01f,step-.28f,.06f,.18f,0,true);
                        Panel(high,exterior,center,level+.88f,step-.17f,.12f,.32f);Panel(low,baseboard,center,level+.79f,step,.075f,.29f);
                    }
                    Panel(high,exterior,extent*.5f,level+1.54f,.34f,1.45f);Panel(high,baseboard,0,level+2.77f,extent,.12f,.28f);
                }
            }
            Outer(lower,lowerHigh,lv1,true);Outer(upper,upperHigh,lv2,false);
            // First-floor lobby, front desk and waiting area. Cut partitions, actual empty doorway gaps and simple furniture.
            void Wall(int lo,int hi,float y,float x,float z,float w,float d){g.Box(lo,wall,x,y+.55f,z,w,1.1f,d);g.Box(lo,baseboard,x,y+.08f,z,w+.018f,.16f,d+.018f);g.Box(lo,dark,x,y+1.105f,z,w+.014f,.045f,d+.014f);g.Box(hi,wall,x,y+1.94f,z,w,1.68f,d);}
            Wall(lower,lowerHigh,lv1,-3.65f,0,4.6f,.14f);Wall(lower,lowerHigh,lv1,3.55f,-.26f,4.6f,.14f);Wall(lower,lowerHigh,lv1,-1.32f,2.12f,.15f,2.9f);Wall(lower,lowerHigh,lv1,1.42f,1.22f,.15f,1.7f);Wall(lower,lowerHigh,lv1,-3.6f,2.6f,4.8f,.15f);
            // Floor pattern and corridor boundaries, matte contrast not a gameplay marking.
            void Corridor(int f,float y){g.Box(f,baseboard,-1.07f,y+.014f,0,.07f,.028f,8.5f);g.Box(f,baseboard,1.07f,y+.014f,0,.07f,.028f,8.5f);}
            Corridor(lower,lv1);Corridor(upper,lv2+.01f);
            // Reception desk: rounded appearance by chamfered side ledges, wood laminate counter, ordinary monitor.
            g.Box(lower,cabinet,3.34f,lv1+.43f,-2.21f,3.25f,.86f,.88f);g.Box(lower,wood,3.34f,lv1+.92f,-2.21f,3.43f,.12f,1.02f);g.Box(lower,baseboard,3.34f,lv1+.28f,-2.68f,3.28f,.35f,.045f);g.Box(lower,cabinet,4.85f,lv1+.43f,-1.40f,.81f,.86f,1.53f);g.Box(lower,wood,4.85f,lv1+.92f,-1.4f,.98f,.12f,1.64f);
            void Screen(int f,float x,float y,float z){g.Box(f,metal,x,y+.11f,z,.22f,.07f,.19f);g.Box(f,metal,x,y+.25f,z,.05f,.24f,.05f);g.Box(f,matScreen,x,y+.43f,z,.59f,.36f,.075f);g.Box(f,glass,x,y+.43f,z-.042f,.52f,.29f,.012f,true);}
            Screen(lower,2.9f,lv1+.98f,-2.01f);
            void Seat(int f,float x,float y,float z,float angle=0)
            {
                g.Box(f,cushion,x,y+.45f,z,.56f,.15f,.54f,false,angle);g.Box(f,cushion,x,y+.73f,z+.24f,.56f,.47f,.13f,false,angle);
                foreach(float r in new[]{-.20f,.20f})foreach(float d in new[]{-.17f,.17f})g.Box(f,metal,x+r,y+.23f,z+d,.065f,.46f,.065f,true);
            }
            void Bench(int f,float y,float x,float z,int seats)
            {
                g.Box(f,metal,x,y+.33f,z,seats*.60f,.16f,.48f);for(int i=0;i<seats;i++){float a=x+(i-(seats-1)*.5f)*.60f;g.Box(f,cushion,a,y+.48f,z,.55f,.17f,.57f);g.Box(f,cushion,a,y+.75f,z+.24f,.55f,.49f,.15f);g.Box(f,metal,a+.28f,y+.60f,z,.035f,.16f,.46f,true);}
                foreach(float t in new[]{-1f,1f})g.Box(f,metal,x+t*(seats*.28f),y+.19f,z,.10f,.38f,.47f);
            }
            Bench(lower,lv1,-3.75f,-.52f,4);Bench(lower,lv1,-3.8f,-3.55f,3);Seat(lower,3.7f,lv1,-1.38f);
            g.Box(lower,wood,-3.8f,lv1+.36f,-2.05f,1.75f,.12f,.65f);foreach(float x in new[]{-4.45f,-3.13f})g.Box(lower,metal,x,lv1+.20f,-2.05f,.08f,.39f,.52f);
            void Desk(int f,float y,float x,float z)
            {
                g.Box(f,wood,x,y+.78f,z,1.36f,.12f,.67f);g.Box(f,cabinet,x-.46f,y+.37f,z,.35f,.72f,.58f);for(int k=0;k<3;k++)g.Box(f,metal,x-.46f,y+.19f+k*.20f,z-.31f,.16f,.04f,.05f,true);g.Box(f,metal,x+.52f,y+.38f,z,.075f,.75f,.59f);Seat(f,x,y,z+.75f);Screen(f,x+.31f,y+.84f,z-.09f);
            }
            void Cot(int f,float y,float x,float z)
            {
                g.Box(f,metal,x,y+.46f,z,.79f,.14f,1.95f);g.Box(f,cloth,x,y+.65f,z,.78f,.25f,1.92f);g.Box(f,cloth,x,y+.83f,z+.67f,.56f,.13f,.42f);g.Box(f,cushion,x,y+.80f,z-.49f,.77f,.06f,.84f);
                foreach(float a in new[]{-.29f,.29f})foreach(float b in new[]{-.69f,.69f})g.Box(f,metal,x+a,y+.25f,z+b,.065f,.5f,.065f,true);
            }
            void Cabinet(int f,float y,float x,float z)
            {
                g.Box(f,cabinet,x,y+.75f,z,.96f,1.5f,.45f);g.Box(f,wood,x,y+1.53f,z,1.03f,.08f,.50f);for(int k=0;k<4;k++){g.Box(f,metal,x,y+.24f+k*.34f,z-.24f,.36f,.045f,.05f,true);g.Box(f,baseboard,x,y+.08f+k*.37f,z-.23f,.93f,.025f,.018f,true);}
            }
            Desk(lower,lv1,-4.75f,1.13f);Cot(lower,lv1,-2.43f,1.45f);Cabinet(lower,lv1,-5.35f,2.18f);Desk(lower,lv1,-4.68f,3.15f);Cabinet(lower,lv1,1.91f,3.82f);
            // Stair flight and open upper deck edge, purely visible architecture, no navigation/collider.
            const int steps=14;float startZ=.22f,run=.235f,rise=(lv2-lv1)/steps;
            for(int i=0;i<steps;i++)
            {
                float y=lv1+rise*(i+1),z=startZ+run*(i+.5f);g.Box(lower,dark,4.03f,(lv1+y)*.5f,z,1.49f,y-lv1,run+.008f);g.Box(lower,floor,4.03f,y+.012f,z,1.51f,.035f,run+.015f);g.Box(lower,baseboard,4.03f,y+.036f,z-run*.4f,1.50f,.035f,.035f,true);
            }
            foreach(float x in new[]{3.26f,4.80f})
            {
                Vector3 a=new Vector3(x,lv1+.92f,startZ),b=new Vector3(x,lv2+.92f,startZ+steps*run);g.Rail(lower,metal,a,b,.044f);
                for(int i=0;i<=steps;i+=2){float z=startZ+run*i,y=lv1+rise*i;g.Rail(lower,metal,new Vector3(x,y,z),new Vector3(x,y+.92f,z),.032f,i%4!=0);}
            }
            // Upper consultation rooms and a compact shared reading area; visible from the cutaway camera.
            Wall(upper,upperHigh,lv2,-1.20f,.72f,.14f,4.9f);Wall(upper,upperHigh,lv2,-3.6f,-.70f,4.8f,.14f);Wall(upper,upperHigh,lv2,1.25f,-1.8f,.14f,3.0f);Wall(upper,upperHigh,lv2,3.63f,-.18f,4.62f,.14f);
            Bench(upper,lv2,-3.7f,3.62f,3);Desk(upper,lv2,-4.54f,-2.75f);Cot(upper,lv2,-2.6f,-2.62f);Cabinet(upper,lv2,-5.43f,-.10f);Desk(upper,lv2,-4.05f,1.17f);Cabinet(upper,lv2,-5.42f,2.75f);Desk(upper,lv2,3.72f,-3.0f);Cabinet(upper,lv2,5.28f,-1.05f);
            void EdgeRail(float ax,float az,float bx,float bz)
            {
                var a=new Vector3(ax,lv2+.94f,az);var b=new Vector3(bx,lv2+.94f,bz);g.Rail(upper,metal,a,b,.05f);int n=Mathf.Max(2,Mathf.CeilToInt(Vector3.Distance(a,b)/.55f));for(int i=0;i<=n;i++){var p=Vector3.Lerp(a,b,i/(float)n);g.Rail(upper,metal,p-Vector3.up*.94f,p,.033f,i%2!=0);}
            }
            EdgeRail(3.02f,.15f,3.02f,3.56f);EdgeRail(5.09f,.15f,5.09f,3.56f);EdgeRail(3.02f,.15f,5.09f,.15f);
            // Exterior canopy, lintel, opaque roof/ceiling and decorative rooftop ventilation silhouette.
            g.Box(lowerHigh,baseboard,0,lv1+2.66f,-5.0f,4.65f,.20f,1.60f);g.Box(lowerHigh,roof,0,lv1+2.80f,-5.0f,4.80f,.10f,1.72f);foreach(float x in new[]{-2.1f,2.1f})g.Box(lowerHigh,metal,x,lv1+1.25f,-5.55f,.12f,2.50f,.12f);
            g.Box(top,wall,0,lv2+wallH-.10f,0,12.55f,.18f,9.25f);g.Box(top,roof,0,lv2+wallH+.04f,0,12.6f,.16f,9.3f);
            foreach(float x in new[]{-6.2f,6.2f})g.Box(top,exterior,x,lv2+wallH+.35f,0,.22f,.62f,9.2f);foreach(float z in new[]{-4.6f,4.6f})g.Box(top,exterior,0,lv2+wallH+.35f,z,12.55f,.62f,.22f);
            g.Box(top,dark,-3.3f,lv2+wallH+.47f,1.6f,1.35f,.76f,1.1f);g.Box(top,metal,-3.3f,lv2+wallH+.89f,1.6f,1.42f,.10f,1.18f);for(int i=0;i<4;i++)g.Box(top,metal,-3.72f+i*.27f,lv2+wallH+.47f,1.02f,.08f,.39f,.07f,true);
            // Authored simple light bars only as architectural decor; two optional unshadowed pools below.
            foreach(float z in new[]{-2.4f,1.4f}){g.Box(lowerHigh,cloth,0,lv1+2.69f,z,1.25f,.07f,.24f,true);g.Box(upperHigh,cloth,0,lv2+2.69f,z,1.25f,.07f,.24f,true);}
            var fixture=new GameObject("ART37 North Clinic Interior Annex");fixture.transform.position=Origin;var modules=new List<Art37InteriorPreview.Module>();var rows=new List<string>();string[] names={"Site","Level1_Furniture_LowWalls_Stair","Level1_HighWalls_Canopy","Level2_Deck_Furniture_LowWalls","Level2_HighWalls","Roof_Ceiling"};
            for(int k=0;k<names.Length;k++)
            {
                var go=new GameObject(names[k]);go.transform.SetParent(fixture.transform,false);var filter=go.AddComponent<MeshFilter>();var r=go.AddComponent<MeshRenderer>();var palette=g.near[k].Materials;
                var near=Save(g.near[k].Finish(palette),names[k]+"_Near");var far=Save(g.far[k].Finish(palette),names[k]+"_Far");filter.sharedMesh=near;r.sharedMaterials=palette;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
                modules.Add(new Art37InteriorPreview.Module{filter=filter,near=near,far=far,group=k});rows.Add($"{names[k]}: {near.triangles.Length/3} near / {far.triangles.Length/3} far tris; {palette.Length} materials");
            }
            Light Pool(string n,Vector3 pos){var go=new GameObject(n);go.transform.SetParent(fixture.transform,false);go.transform.localPosition=pos;var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1f,.82f,.62f);l.intensity=8.2f;l.range=7f;l.shadows=LightShadows.None;l.enabled=false;return l;}
            var lowerPool=Pool("Interior art warm lobby pool",new Vector3(-1.3f,lv1+2.35f,-1.0f));var upperPool=Pool("Interior art warm upper pool",new Vector3(-1.2f,lv2+2.35f,-.5f));
            var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var controller=fixture.AddComponent<Art37InteriorPreview>();controller.Configure(modules.ToArray(),lowerPool,upperPool,look);controller.Apply(Art37InteriorPreview.Display.UpperCutaway,false,false);
            // Two existing character art samples for scale, no new models or gameplay behavior.
            var ethan=GameObject.Find("Ethan26");var claire=GameObject.Find("Claire26");ethan.transform.SetPositionAndRotation(Origin+new Vector3(-.5f,lv1,-2.7f),Quaternion.Euler(0,0,0));claire.transform.SetPositionAndRotation(Origin+new Vector3(-1.7f,.15f,-5.6f),Quaternion.Euler(0,0,0));
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();int actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            if(env.Length!=44||actors!=11||modules.Sum(x=>x.near.triangles.Length/3)>9000||fixture.GetComponentsInChildren<Collider>(true).Length!=0)throw new Exception("ART37 scene budget");
            rows.Add($"Original static environment {env.Length} renderers / {env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)} triangles unchanged; art actors {actors}");rows.Add($"Annex 6 grouped renderers; all modules {modules.Sum(x=>x.near.triangles.Length/3)} near / {modules.Sum(x=>x.far.triangles.Length/3)} far triangles; optional pools 2, at most 1 active");rows.Add("No colliders or gameplay components.");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines("../Docs/Art/TFART37/geometry_metrics.txt",rows);Debug.Log("TFART37_BUILD_PASS "+string.Join("\n",rows));
        }
    }
}
