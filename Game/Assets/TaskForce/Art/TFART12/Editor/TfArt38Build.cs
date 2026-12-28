using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SurfacePolish
{
    // Standalone district art composition. Source geography is read-only, at a 1:10 visual study scale.
    public static class TfArt38Build
    {
        const string Root="Assets/TaskForce/Art/TFART38";
        static readonly Vector2[] Centers={new(-105,-103),new(-22,112),new(100,101),new(107,-103),new(-104,87),new(63,1.5f),new(-16,-100)};
        static readonly string[] Names={"forward-base","military","research","port","forest-checkpoint","city-hospital","industry-logistics"};
        static readonly Vector2[] River={new(-150,19),new(-100,18),new(-40,29),new(22,38),new(69,56),new(108,83),new(136,105)};
        static readonly Vector2[] Branch={new(22,38),new(33,-15),new(37,-68),new(57,-112),new(61,-150)};
        static readonly Vector2[] Bridges={new(-89.5f,11.5f),new(-86,33),new(48.5f,35.5f),new(45.5f,56),new(25.5f,-62),new(49,-66),new(-142,9),new(-142,29.5f),new(50,-142),new(71.5f,-142)};
        static Material M(string name)=>AssetDatabase.FindAssets(name+" t:Material",new[]{"Assets/TaskForce/Art"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault()??throw new Exception("Missing "+name);
        static Material Tint(string name,Material src,Color col)
        { string p=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(src);AssetDatabase.CreateAsset(m,p);}else m.CopyPropertiesFromMaterial(src);m.name=name;m.SetColor("_BaseColor",col);m.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(m);return m; }
        static Mesh Save(Mesh m,string name)
        { string p=Root+"/Meshes/"+name+".asset";m.name=name;var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old==null){AssetDatabase.CreateAsset(m,p);return m;}EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);return old; }
        sealed class Geo
        {
            readonly List<Vector3> vv=new(),nn=new();readonly List<Vector2> uu=new();readonly Dictionary<Material,List<int>> ii=new();
            public Material[] Mats=>ii.Keys.ToArray();
            public void Tri(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 n)
            {if(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0)(b,c)=(c,b);Add(m,new[]{a,b,c},new[]{n,n,n},new[]{UV(a,n),UV(b,n),UV(c,n)});}
            static Vector2 UV(Vector3 p,Vector3 n)=>Mathf.Abs(n.y)>.7f?new(p.x*.32f,p.z*.32f):Mathf.Abs(n.x)>.7f?new(p.z*.5f,p.y*.5f):new(p.x*.5f,p.y*.5f);
            public void Add(Material m,Vector3[] v,Vector3[] n,Vector2[] u)
            {int k=vv.Count;vv.AddRange(v);nn.AddRange(n);uu.AddRange(u);if(!ii.TryGetValue(m,out var list))ii[m]=list=new();list.AddRange(new[]{k,k+1,k+2});}
            public void Quad(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n){Tri(m,a,b,c,n);Tri(m,a,c,d,n);}
            public void Box(Material m,Vector3 c,Vector3 s,Quaternion q)
            {var h=s*.5f;Vector3 P(float x,float y,float z)=>c+q*Vector3.Scale(h,new Vector3(x,y,z));
             Quad(m,P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),q*Vector3.back);Quad(m,P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),q*Vector3.forward);
             Quad(m,P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),q*Vector3.left);Quad(m,P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),q*Vector3.right);
             Quad(m,P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),q*Vector3.up);Quad(m,P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),q*Vector3.down);}
            public Mesh Finish()
            {var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(vv);mesh.SetNormals(nn);mesh.SetUVs(0,uu);mesh.subMeshCount=ii.Count;int k=0;foreach(var list in ii.Values)mesh.SetTriangles(list,k++);mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;}
        }
        static Vector3 P(Vector2 p,float y=0)=>new(p.x,y,p.y);
        static void Strip(Geo g,Material m,Vector2[] points,float width,float y)
        {var l=new Vector3[points.Length];var r=new Vector3[points.Length];for(int i=0;i<points.Length;i++){var d=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(i-1,0)]).normalized;var n=new Vector2(-d.y,d.x)*width*.5f;l[i]=P(points[i]+n,y);r[i]=P(points[i]-n,y);}for(int i=0;i<points.Length-1;i++)g.Quad(m,l[i],r[i],r[i+1],l[i+1],Vector3.up);}
        static Geo Extract(MeshRenderer[] rs,Rect rect,Vector2 pivot,Dictionary<Material,Material> patches)
        {var g=new Geo();foreach(var r in rs){var mesh=r.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;var n=mesh.normals;var uv=mesh.uv;for(int s=0;s<mesh.subMeshCount;s++){var mat=r.sharedMaterials[s];if(mat.name.Contains("Water")||mat.name.Contains("Ground")||mat.name.Contains("Bark")||mat.name.Contains("Leaf")||mat.name.Contains("Grass")||mat.name.Contains("Foliage"))continue;if(patches.TryGetValue(mat,out var revised))mat=revised;var data=mesh.GetTriangles(s);for(int j=0;j<data.Length;j+=3){int[] ids={data[j],data[j+1],data[j+2]};var world=ids.Select(i=>r.transform.TransformPoint(v[i])).ToArray();if(!world.All(p=>rect.Contains(new Vector2(p.x,p.z)))||world.Max(p=>p.y)<.12f)continue;g.Add(mat,world.Select(p=>p-P(pivot)).ToArray(),ids.Select(i=>r.transform.TransformDirection(n[i]).normalized).ToArray(),ids.Select(i=>uv[i]).ToArray());}}}return g;}
        static GameObject Make(string name, Geo g,Vector3 at,Transform parent)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=at;var f=go.AddComponent<MeshFilter>();f.sharedMesh=Save(g.Finish(),name);var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=g.Mats;return go;}
        static Material MacroLandscape(Material src)
        {
            const int n=1024;var tex=new Texture2D(n,n,TextureFormat.RGB24,false,false);var pix=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                float broad=Mathf.PerlinNoise(u*5.8f+11,v*5.8f+3);
                float mid=Mathf.PerlinNoise(u*24+6,v*24+12),fine=Mathf.PerlinNoise(u*110+13,v*110+2);
                float q=Mathf.Clamp01(broad*.72f+mid*.23f+fine*.05f);
                var c=Color.Lerp(new Color(.19f,.23f,.13f),new Color(.38f,.37f,.22f),Mathf.SmoothStep(0,1,q));
                float delta=(fine-.5f)*.055f+(Mathf.PerlinNoise(x*.23f,y*.23f)-.5f)*.055f;pix[y*n+x]=c+new Color(delta,delta,delta,0);
            }
            tex.SetPixels(pix);tex.Apply();string p=Root+"/Textures/OriginalLandscapeMacro.png";File.WriteAllBytes(p,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
            var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.sRGBTexture=true;ti.wrapMode=TextureWrapMode.Clamp;ti.mipmapEnabled=true;ti.maxTextureSize=n;ti.SaveAndReimport();
            var m=Tint("LandscapeMacro",src,Color.white);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(p));m.SetTextureScale("_BaseMap",new Vector2(1/96f,1/96f));m.SetTextureOffset("_BaseMap",new Vector2(.5f,.5f));m.SetTexture("_BumpMap",null);m.DisableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);return m;
        }
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Meshes");Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Textures");AssetDatabase.Refresh();
            EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART37/TFART37_Preview.unity",OpenSceneMode.Single);
            var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var patch=new Dictionary<Material,Material>();foreach(var p in look.Patches)for(int i=0;i<p.original.Length;i++)patch[p.original[i]]=p.revised[i];
            var old=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
            var clinic=Extract(old,new Rect(15,10,18.5f,13),new Vector2(24,17),patch);
            var harbor=Extract(old,new Rect(-40,12,22,23),new Vector2(-29,22),patch);
            var annex=UnityEngine.Object.FindFirstObjectByType<Art37InteriorPreview>();
            var annexData=annex.Modules.Select(m=>(m.near,m.far,m.filter.GetComponent<MeshRenderer>().sharedMaterials,m.filter.name)).ToArray();
            var ground=M("Real_Ground");var road=M("Look36_Art23_Asphalt");var paving=M("Look36_Art23_Paving");var wall=M("Look36_Art30_ClinicPlaster");var roof=M("Look36_Art12_Roof");var dark=M("Look36_Art23_FacadeDark");var water=M("Look36_Art31_HarborWater");var glass=M("Real_Window");
            var turf=Tint("Meadow",ground,new Color(.61f,.69f,.48f));var woodland=Tint("WoodlandFloor",ground,new Color(.42f,.53f,.35f));var gravel=Tint("GravelLot",ground,new Color(.66f,.61f,.48f));var bank=Tint("RiverBank",ground,new Color(.62f,.58f,.43f));var lightwall=Tint("WarmPlaster",wall,new Color(.73f,.69f,.57f));var slate=Tint("SlateRoof",roof,new Color(.45f,.50f,.50f));var tree=Tint("Canopy",ground,new Color(.34f,.48f,.28f));var tree2=Tint("CanopyOchre",ground,new Color(.49f,.55f,.30f));var bark=M("Real_Bark");
            turf=MacroLandscape(turf);var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("ART38 District composition only");
            var geography=new Geo();geography.Quad(turf,new(-150,-.05f,-150),new(150,-.05f,-150),new(150,-.05f,150),new(-150,-.05f,150),Vector3.up);
            // Original main/branch centrelines exactly scaled. Width/bank palette are purely visual candidates.
            Strip(geography,bank,River,14,.10f);Strip(geography,bank,Branch,14,.11f);Strip(geography,water,River,10,.14f);Strip(geography,water,Branch,10,.15f);
            var ring=new[]{new Vector2(-142,-142),new(-142,142),new(142,142),new(142,-142),new(-142,-142)};
            Strip(geography,paving,ring,6,.19f);Strip(geography,road,ring,4.9f,.22f);
            for(int i=0;i<Bridges.Length;i+=2){var a=Bridges[i];var b=Bridges[i+1];var d=b-a;var q=Quaternion.LookRotation(P(d));geography.Box(dark,P((a+b)*.5f,.34f),new(6,.25f,d.magnitude),q);geography.Box(road,P((a+b)*.5f,.49f),new(5.4f,.10f,d.magnitude),q);}
            // Candidate visual street links, not approved production routes or navigation.
            void Link(params Vector2[] p){Strip(geography,paving,p,4.4f,.18f);Strip(geography,road,p,3.1f,.21f);}
            Link(new(-142,-103),new(-105,-103),new(-45,-100),new(-16,-100),new(5,-100),new(9,-82),new(25.5f,-62));
            Link(new(49,-66),new(66,-72),new(77,-108),new(86,-108));Link(new(128,-108),new(142,-108));
            Link(new(-105,-103),new(-107,-38),new(-89.5f,11.5f));Link(new(-86,33),new(-104,87),new(-142,87));
            Link(new(-104,87),new(-80,110),new(-22,112),new(-22,142));Link(new(-22,112),new(20,104),new(70,109),new(92,109),new(113,109),new(142,127));
            Link(new(45.5f,56),new(29,69),new(20,104));Link(new(48.5f,35.5f),new(54,24),new(54,23.5f));Link(new(87,-7.5f),new(142,-7.5f));Link(new(54,-20.5f),new(72,-30),new(66,-72));
            Make("Landscape_River_Ring_5Crossings",geography,Vector3.zero,root.transform);
            var rng=new System.Random(38);float R(float a,float b)=>(float)(a+(b-a)*rng.NextDouble());
            var rows=new List<string>();var parts=new List<Art38DistrictPreview.Part>();var groups=new List<Transform>();
            void Pair(string id,Geo near,Geo far,Vector3 at,Transform parent)
            {var obj=Make(id+"_Near",near,at,parent);var f=obj.GetComponent<MeshFilter>();var mr=obj.GetComponent<MeshRenderer>();var lo=Save(far.Finish(),id+"_Far");parts.Add(new Art38DistrictPreview.Part{filter=f,near=f.sharedMesh,nearMats=mr.sharedMaterials,far=lo,farMats=far.Mats});rows.Add(id+$": {f.sharedMesh.triangles.Length/3} near/{lo.triangles.Length/3} far, {mr.sharedMaterials.Length}/{far.Mats.Length} material slots");}
            void Tree(Geo g,float x,float z,float h,bool far)
            {g.Box(bark,new(x,h*.25f,z),new(.28f,h*.5f,.28f),Quaternion.identity);var c=new Vector3(x,h*.75f,z);var m=rng.NextDouble()>.35?tree:tree2;float rad=h*.42f;int sides=far?5:7;for(int j=0;j<sides;j++){float a=j*2*Mathf.PI/sides,b=(j+1)*2*Mathf.PI/sides;var u=c+new Vector3(Mathf.Cos(a)*rad,0,Mathf.Sin(a)*rad);var v=c+new Vector3(Mathf.Cos(b)*rad,0,Mathf.Sin(b)*rad);g.Tri(m,c+Vector3.up*h*.40f,u,v,(u+v-2*c+Vector3.up*h).normalized);g.Tri(m,c-Vector3.up*h*.20f,v,u,(u+v-2*c-Vector3.up*h*.5f).normalized);}}
            void Building(Geo g,float x,float z,float w,float d,float h,Material m,Material top,bool far)
            {g.Box(m,new(x,h*.5f+.12f,z),new(w,h,d),Quaternion.identity);g.Box(top,new(x,h+.24f,z),new(w+.35f,.23f,d+.35f),Quaternion.identity);
             if(far)return;for(int i=0;i<Mathf.FloorToInt(w/2);i++){float a=x-w*.5f+1+i*2;for(float y=1.4f;y<h-.5f;y+=2.3f)g.Box(glass,new(a,y,z-d*.5f-.025f),new(1.1f,.85f,.05f),Quaternion.identity);}g.Box(dark,new(x+.6f,.98f,z-d*.5f-.04f),new(1.1f,1.9f,.08f),Quaternion.identity);}
            for(int i=0;i<Names.Length;i++)
            {
                var district=new GameObject(Names[i]);district.transform.SetParent(root.transform,false);district.transform.localPosition=P(Centers[i]);groups.Add(district.transform);
                var near=new Geo();var far=new Geo();
                void Both(Action<Geo,bool> a){a(near,false);a(far,true);}
                var surface=i==4?woodland:i==3||i==6?gravel:paving;float W=i==5?49:43,D=i==5?44:42;
                Both((g,f)=>g.Quad(surface,new(-W/2,.02f,-D/2),new(W/2,.02f,-D/2),new(W/2,.02f,D/2),new(-W/2,.02f,D/2),Vector3.up));
                if(i==4){for(int j=0;j<105;j++){float x=R(-20,20),z=R(-19,19),h=R(2.8f,6);if(Mathf.Abs(x)<3)continue;Both((g,f)=>Tree(g,x,z,h,f));}Both((g,f)=>Building(g,1,-7,7,5,3.6f,lightwall,slate,f));}
                else if(i==5)
                {
                    // Existing clinic and cutaway annex centered on a civic block; candidate lots only.
                    Both((g,f)=>{Strip(g,road,new[]{new Vector2(-24,-9),new Vector2(24,-9)},4.2f,.07f);Strip(g,road,new[]{new Vector2(-9,-22),new Vector2(-9,22)},4.2f,.08f);Building(g,-18,7,8,11,6,lightwall,slate,f);Building(g,17,-16,9,6,4,wall,roof,f);Building(g,-19,-16,7,6,3,lightwall,roof,f);});
                    var cr=Make("Clinic30_ReusedSurface",clinic,new(3,.035f,3),district.transform);cr.name="Clinic30_OriginalSurface";
                    var cp=new Geo();Building(cp,0,0,13,8,7,wall,roof,true);parts.Add(new Art38DistrictPreview.Part{filter=cr.GetComponent<MeshFilter>(),near=cr.GetComponent<MeshFilter>().sharedMesh,nearMats=cr.GetComponent<MeshRenderer>().sharedMaterials,far=Save(cp.Finish(),"Clinic30_OverviewProxy"),farMats=cp.Mats});
                    var aroot=new GameObject("Annex37_OriginalModules");aroot.transform.SetParent(district.transform,false);aroot.transform.localPosition=new(4,.035f,16);
                    foreach(var a in annexData){var go=new GameObject(a.name);go.transform.SetParent(aroot.transform,false);var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=a.near;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=a.Item3;parts.Add(new Art38DistrictPreview.Part{filter=mf,near=a.near,far=a.far,nearMats=a.Item3,farMats=a.Item3});}
                }
                else if(i==3)
                {
                    Both((g,f)=>{g.Quad(water,new(-10,.16f,2),new(13,.16f,2),new(13,.16f,20),new(-10,.16f,20),Vector3.up);g.Box(dark,new(0,.24f,2.25f),new(23,.24f,.45f),Quaternion.identity);Building(g,-14,-11,10,7,4,lightwall,slate,f);Building(g,12,-13,10,7,4,dark,roof,f);Strip(g,road,new[]{new Vector2(-21,-5),new Vector2(21,-5)},4,.07f);});
                    var hr=Make("Harbor31_ReusedSurface",harbor,new(0,.025f,0),district.transform);var hp=new Geo();Building(hp,-4,-7,12,6,4,wall,slate,true);hp.Box(M("Look36_Art31_FadedCrane"),new(-3,3,0),new(.8f,6,.8f),Quaternion.identity);hp.Box(M("Look36_Art31_FadedCrane"),new(-3,6,0),new(6,.5f,1),Quaternion.identity);parts.Add(new Art38DistrictPreview.Part{filter=hr.GetComponent<MeshFilter>(),near=hr.GetComponent<MeshFilter>().sharedMesh,nearMats=hr.GetComponent<MeshRenderer>().sharedMaterials,far=Save(hp.Finish(),"Harbor31_OverviewProxy"),farMats=hp.Mats});
                }
                else
                {
                    Both((g,f)=>{Strip(g,road,new[]{new Vector2(-21,0),new Vector2(21,0)},4,.07f);Strip(g,road,new[]{new Vector2(0,-21),new Vector2(0,21)},4,.08f);});
                    for(int j=0;j<6;j++){float x=(j%3-1)*13,z=j<3?-12:12,w=R(7,10),d=R(6,9),h=R(3,6);var ma=j%2==0?wall:lightwall;var ro=j%3==0?roof:slate;Both((g,f)=>Building(g,x,z,w,d,h,ma,ro,f));}
                }
                if(i!=4)for(int j=0;j<13;j++){float x=R(-W/2+1,W/2-1),z=j%2==0?-D/2+1:D/2-1,h=R(2.5f,4.6f);Both((g,f)=>Tree(g,x,z,h,f));}
                Pair("District_"+Names[i],near,far,i==2?new Vector3(-8,0,8):Vector3.zero,district.transform);
            }
            var landscapeTrees=new Geo();
            float Dist(Vector2 p,Vector2 a,Vector2 b){var d=b-a;return Vector2.Distance(p,a+Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude)*d);}
            var natural=new[]{new Vector2(-112,-42),new(-67,-67),new(-45,-8),new(-121,126),new(-63,68),new(4,110),new(17,4),new(83,-37),new(116,46),new(124,-126),new(-67,132),new(-16,-45)};
            foreach(var cl in natural)for(int j=0;j<22;j++){var pt=cl+new Vector2(R(-13,13),R(-12,12));if(Mathf.Abs(pt.x)>136||Mathf.Abs(pt.y)>136||Centers.Any(c=>Mathf.Abs(pt.x-c.x)<27&&Mathf.Abs(pt.y-c.y)<26))continue;
              if(River.Zip(River.Skip(1),(a,b)=>Dist(pt,a,b)).Min()<11||Branch.Zip(Branch.Skip(1),(a,b)=>Dist(pt,a,b)).Min()<11)continue;
              Tree(landscapeTrees,pt.x,pt.y,R(1.9f,4.1f),true);}
            Make("LooseNaturalGroves",landscapeTrees,Vector3.zero,root.transform);
            var cg=new GameObject("Art overview camera");var camera=cg.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=158;camera.nearClipPlane=.1f;camera.farClipPlane=1200;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.22f,.25f,.27f);camera.transform.SetPositionAndRotation(new Vector3(0,420,0),Quaternion.Euler(90,0,0));cg.tag="MainCamera";
            var sun=new GameObject("Art directional").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(51,-39,0);sun.intensity=2.55f;sun.color=new Color(1,.97f,.91f);sun.shadows=LightShadows.Soft;sun.shadowStrength=.79f;
            var fill=new GameObject("Art fill").AddComponent<Light>();fill.type=LightType.Directional;fill.transform.rotation=Quaternion.Euler(42,148,0);fill.intensity=.82f;fill.color=new Color(.78f,.88f,1);fill.shadows=LightShadows.None;
            RenderSettings.sun=sun;RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.53f,.60f,.65f);RenderSettings.ambientEquatorColor=new Color(.39f,.44f,.45f);RenderSettings.ambientGroundColor=new Color(.24f,.26f,.27f);RenderSettings.fog=false;
            var vol=new GameObject("ART36 reusable grade").AddComponent<Volume>();vol.isGlobal=true;vol.sharedProfile=AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/TaskForce/Art/TFART36/DayGrade.asset");camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            var ctrl=root.AddComponent<Art38DistrictPreview>();ctrl.Configure(parts.ToArray(),groups.ToArray(),camera,AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/TaskForce/Art/TFART10/Art10_Standard.asset"));ctrl.SetOverview(true);
            rows.Add("Geography: 300 x 300 scene study units = 3000 x 3000 map m. Region centers, river control points, five crossing endpoints and ring inset exactly 1:10 from origin/develop 06572ee9a44192b05a47171c14c65b192e6309ad. All widths, district footprints, local streets, buildings and harbor decorative water candidate only.");
            rows.Add("Near/far switched geometry (all listed): "+parts.Sum(p=>p.near.triangles.Length/3)+"/"+parts.Sum(p=>p.far.triangles.Length/3)+" triangles, "+parts.Count+" same renderer slots; geography "+root.transform.GetChild(0).GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
            rows.Add("Natural grove scenic triangles "+root.transform.Find("LooseNaturalGroves").GetComponent<MeshFilter>().sharedMesh.triangles.Length/3+"; no gameplay actors, colliders or game navigation. No production scene used or amended.");
            File.WriteAllLines("../Docs/Art/TFART38/geometry_metrics.txt",rows);EditorSceneManager.SaveScene(scene,Root+"/TFART38_Preview.unity");AssetDatabase.SaveAssets();Debug.Log("TFART38_BUILD_PASS "+string.Join("\n",rows));
        }
    }
}
