using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.LightingPreview;

namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt63Build
    {
        const string Root="Assets/TaskForce/Art/TFART63";
        [Serializable] sealed class Budget{public int renderers,triangles,submeshes,materials;}
        [Serializable] sealed class Module{public string name;public int nearTris,farTris,nearSlots,farSlots;}
        [Serializable] sealed class Metrics{public Budget standard,reduced;public Module[] modules;public int newMaterials,newTextures;}
        static Material M(string name)=>AssetDatabase.FindAssets(name+" t:Material",new[]{"Assets/TaskForce/Art"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault()??throw new Exception("Missing "+name);
        static Material Tint(string name,Material src,Color c,float smooth)
        {string p=Root+"/Materials/Art63_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(src);AssetDatabase.CreateAsset(m,p);}else m.CopyPropertiesFromMaterial(src);m.name="Art63_"+name;m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(m);return m;}
        static Material Sign()
        {
            string path=Root+"/Textures/Generic_Warehouse_Sign.png";var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Default;imp.sRGBTexture=true;imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;imp.maxTextureSize=512;imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.SaveAndReimport();
            string p=Root+"/Materials/Art63_Sign.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,p);}m.name="Art63_Sign";m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));m.SetColor("_BaseColor",Color.white);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(m);return m;
        }
        sealed class Geo
        {
            readonly List<Vector3> v=new(),n=new();readonly List<Vector2> uv=new();readonly Dictionary<Material,List<int>> indices=new();
            public Material[] Mats=>indices.Keys.ToArray();
            Vector2 U(Material m,Vector3 p,Vector3 normal){var q=Mathf.Abs(normal.y)>.65f?new Vector2(p.x,p.z):Mathf.Abs(normal.x)>.65f?new Vector2(p.z,p.y):new Vector2(p.x,p.y);if(m.name=="Art63_Roof")return q/7;if(m.name=="Art63_Cladding")return q/6;return Mathf.Abs(normal.y)>.65f?q:q*.45f;}
            void QuadRaw(Material m,Vector3[] p,Vector3 normal,Vector2[] map){if(Vector3.Dot(Vector3.Cross(p[1]-p[0],p[2]-p[0]),normal)<0){(p[1],p[3])=(p[3],p[1]);(map[1],map[3])=(map[3],map[1]);}int k=v.Count;v.AddRange(p);n.AddRange(Enumerable.Repeat(normal.normalized,4));uv.AddRange(map);if(!indices.TryGetValue(m,out var t))indices[m]=t=new();t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
            public void Quad(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,Vector2[] map=null){var p=new[]{a,b,c,d};QuadRaw(m,p,normal,map??p.Select(x=>U(m,x,normal)).ToArray());}
            public void Tri(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 normal){if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0)(b,c)=(c,b);int k=v.Count;var p=new[]{a,b,c};v.AddRange(p);n.AddRange(Enumerable.Repeat(normal.normalized,3));uv.AddRange(p.Select(x=>U(m,x,normal)));if(!indices.TryGetValue(m,out var t))indices[m]=t=new();t.AddRange(new[]{k,k+1,k+2});}
            public void Box(Material m,Vector3 c,Vector3 size,Quaternion q=default){if(q==default)q=Quaternion.identity;var h=size*.5f;Vector3 P(float x,float y,float z)=>c+q*Vector3.Scale(h,new Vector3(x,y,z));Quad(m,P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),q*Vector3.back);Quad(m,P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),q*Vector3.forward);Quad(m,P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),q*Vector3.left);Quad(m,P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),q*Vector3.right);Quad(m,P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),q*Vector3.up);Quad(m,P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),q*Vector3.down);}
            public void Tube(Material m,Vector3 a,Vector3 b,float rad,int sides){var axis=(b-a).normalized;var u=Vector3.Cross(axis,Vector3.forward).normalized;if(u.sqrMagnitude<.5f)u=Vector3.Cross(axis,Vector3.right).normalized;var v=Vector3.Cross(axis,u);for(int i=0;i<sides;i++){float p=i*2*Mathf.PI/sides,q=(i+1)*2*Mathf.PI/sides;var x=(u*Mathf.Cos(p)+v*Mathf.Sin(p))*rad;var y=(u*Mathf.Cos(q)+v*Mathf.Sin(q))*rad;Quad(m,a+x,b+x,b+y,a+y,(x+y).normalized);Tri(m,a,a+y,a+x,-axis);Tri(m,b,b+x,b+y,axis);}}
            public Mesh Finish(){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.subMeshCount=indices.Count;int i=0;foreach(var t in indices.Values)m.SetTriangles(t,i++);m.RecalculateTangents();m.RecalculateBounds();return m;}
        }
        static Mesh Save(Geo g,string name){var m=g.Finish();m.name=name;string path=Root+"/Meshes/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null){AssetDatabase.CreateAsset(m,path);return m;}EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);return old;}
        public static void Build()
        {
            var road=M("Art59_Road");var paving=M("Art59_Paving");var concrete=M("Art59_Concrete");var wood=M("Art53_Wood");var timber=M("Env_Wood");var paint=M("Art11_FadedPaint");var natural=M("Art12_Ground");
            var cladding=Tint("Cladding",M("Art52_Masonry"),new Color(.69f,.72f,.69f),.14f);var roof=Tint("Roof",M("Art52_Roof"),new Color(.53f,.61f,.65f),.23f);var trim=Tint("Trim",M("Real_Frame"),new Color(.31f,.38f,.40f),.18f);var glass=Tint("OpaqueGlazing",M("Art53_Glass"),new Color(.58f,.75f,.78f),.25f);var steel=Tint("Shutter",M("Real_Steel"),new Color(.60f,.65f,.66f),.20f);var lampGlass=M("Real_GlassHighlight");var accent=Tint("Accent",M("Art30_WeatheredTeal"),new Color(.53f,.64f,.58f),.18f);var sign=Sign();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("ART63 Original civilian warehouse exterior - visual only");var parts=new List<Art63WarehousePreview.Part>();var modules=new List<Module>();
            void Pair(string name,Action<Geo,bool> build){var high=new Geo();var low=new Geo();build(high,false);build(low,true);var go=new GameObject(name);go.transform.SetParent(root.transform,false);var f=go.AddComponent<MeshFilter>();var r=go.AddComponent<MeshRenderer>();var near=Save(high,name+"_Standard");var far=Save(low,name+"_Reduced");f.sharedMesh=near;r.sharedMaterials=high.Mats;parts.Add(new Art63WarehousePreview.Part{filter=f,near=near,far=far,nearMats=high.Mats,farMats=low.Mats});modules.Add(new Module{name=name,nearTris=near.triangles.Length/3,farTris=far.triangles.Length/3,nearSlots=high.Mats.Length,farSlots=low.Mats.Length});}
            // All dimensions below are arbitrary art units, unrelated to approved Map01 layout or operational routes.
            Pair("Lot",(g,low)=>{
                g.Box(natural,new(0,-.14f,0),new(42,.25f,30));g.Box(road,new(0,.015f,-2),new(35,.09f,23));g.Box(paving,new(0,.08f,0),new(27,.12f,15));g.Box(concrete,new(0,.12f,-7.6f),new(24,.10f,2.8f));
                // Printed pedestrian-strip appearance only; no marked game path or traffic behavior.
                g.Quad(accent,new(-11,.178f,-9.05f),new(11,.178f,-9.05f),new(11,.178f,-8.15f),new(-11,.178f,-8.15f),Vector3.up);
                for(int i=0;i<9;i++){float x=-10+i*2.5f;g.Quad(paint,new(x,.182f,-9.07f),new(x+.12f,.182f,-9.07f),new(x+.12f,.182f,-8.15f),new(x,.182f,-8.15f),Vector3.up);}
                if(!low){for(int i=0;i<5;i++)g.Box(trim,new(-10+i*5,.19f,-8.07f),new(.32f,.04f,.20f));}
            });
            Pair("Shell",(g,low)=>{
                g.Box(concrete,new(0,.29f,0),new(24.4f,.29f,12.4f));g.Box(cladding,new(0,2.42f,0),new(24,4.25f,12));
                // Upper horizontal cladding belt gives the long building its own industrial silhouette.
                g.Box(accent,new(0,4.20f,0),new(24.1f,.64f,12.1f));
                foreach(float x in new[]{-12f,12f})g.Tri(cladding,new(x,4.52f,-6),new(x,4.52f,6),new(x,5.52f,0),Vector3.right*Mathf.Sign(x));
                // Small offset administrative entry volume, attached to the front exterior only.
                g.Box(cladding,new(9.65f,1.37f,-6.25f),new(3.0f,2.50f,.65f));g.Box(roof,new(9.65f,2.68f,-6.55f),new(3.25f,.20f,1.25f));
                if(!low)for(int i=0;i<13;i++){float x=-11.55f+i*1.9f;g.Box(trim,new(x,4.18f,-6.056f),new(.035f,.58f,.035f));g.Box(trim,new(x,4.18f,6.056f),new(.035f,.58f,.035f));}
            });
            Pair("Roof",(g,low)=>{
                g.Quad(roof,new(-12.3f,4.57f,-6.28f),new(12.3f,4.57f,-6.28f),new(12.3f,5.58f,0),new(-12.3f,5.58f,0),new Vector3(0,1,-.16f).normalized);
                g.Quad(roof,new(-12.3f,5.58f,0),new(12.3f,5.58f,0),new(12.3f,4.57f,6.28f),new(-12.3f,4.57f,6.28f),new Vector3(0,1,.16f).normalized);
                g.Box(trim,new(0,5.61f,0),new(24.7f,.12f,.24f));
                foreach(int side in new[]{-1,1}){
                    float z=side*2.45f,y=5.58f-Mathf.Abs(z)*1.01f/6.28f;
                    // Two long raised opaque clerestory skylight bands, not structural or transparent systems.
                    g.Box(trim,new(0,y+.11f,z),new(19.8f,.36f,1.36f));g.Box(glass,new(0,y+.31f,z),new(19.4f,.13f,1.12f));
                    g.Box(trim,new(0,4.54f,side*6.27f),new(24.8f,.18f,.18f));
                    if(!low){for(int i=0;i<18;i++){float x=-9.35f+i*1.10f;g.Box(trim,new(x,y+.39f,z),new(.065f,.04f,1.16f));}
                        for(int i=0;i<24;i++){float x=-11.9f+i*1.0f;float a=side*.4f,b=side*5.98f;var A=new Vector3(x,5.58f-Mathf.Abs(a)*1.01f/6.28f+.025f,a);var B=new Vector3(x,5.58f-Mathf.Abs(b)*1.01f/6.28f+.025f,b);var center=(A+B)*.5f;g.Box(roof,center,new(.042f,.038f,(B-A).magnitude),Quaternion.LookRotation(B-A));}
                    }
                }
            });
            Pair("Frontage",(g,low)=>{
                foreach(float x in new[]{-8.8f,-4.0f,.8f,5.6f}){
                    g.Box(trim,new(x,1.68f,-6.06f),new(3.40f,2.92f,.13f));g.Box(steel,new(x,1.68f,-6.15f),new(3.12f,2.66f,.07f));
                    g.Box(accent,new(x,3.20f,-6.17f),new(3.45f,.18f,.28f));g.Box(concrete,new(x,.23f,-6.28f),new(3.50f,.12f,.48f));
                    if(!low){for(int i=0;i<13;i++)g.Box(trim,new(x,.53f+i*.19f,-6.193f),new(3.06f,.025f,.018f));g.Box(trim,new(x,1.68f,-6.22f),new(.035f,2.60f,.04f));}
                }
                // Fixed window panels above loading doors and the side wall, no actual interior.
                foreach(float x in new[]{-8.8f,-4.0f,.8f,5.6f}){g.Box(trim,new(x,3.75f,-6.07f),new(2.78f,.48f,.13f));g.Box(glass,new(x,3.75f,-6.15f),new(2.59f,.36f,.035f));if(!low)for(int k=-1;k<=1;k++)g.Box(trim,new(x+k*.66f,3.75f,-6.18f),new(.045f,.37f,.035f));}
                foreach(int side in new[]{-1,1})foreach(float z in new[]{-3.8f,0,3.8f}){g.Box(trim,new(side*12.055f,3.42f,z),new(.11f,.83f,2.2f));g.Box(glass,new(side*12.12f,3.42f,z),new(.04f,.67f,2.03f));if(!low)g.Box(trim,new(side*12.15f,3.42f,z),new(.035f,.70f,.05f));}
                g.Box(trim,new(9.8f,1.37f,-6.60f),new(1.17f,2.14f,.10f));g.Box(glass,new(9.8f,1.38f,-6.67f),new(.94f,1.93f,.03f));
                g.Box(roof,new(-1.6f,3.12f,-6.55f),new(19.5f,.18f,.94f));
                if(!low)foreach(float x in new[]{-10.9f,-6.1f,-1.3f,3.5f,8.3f})g.Box(trim,new(x,3.00f,-6.54f),new(.11f,.24f,.66f)); foreach(float x in new[]{-8.8f,.8f,9.65f}){float yy=x>8?2.60f:3.04f;g.Box(trim,new Vector3(x,yy,-7.04f),new Vector3(.34f,.14f,.18f));g.Box(lampGlass,new Vector3(x,yy-.076f,-7.065f),new Vector3(.26f,.025f,.13f));}
                // Original generic sign, geometric flat board and opaque printed texture.
                g.Box(trim,new(9.50f,3.80f,-6.07f),new(4.15f,1.15f,.12f));g.Quad(sign,new(7.52f,3.28f,-6.145f),new(11.48f,3.28f,-6.145f),new(11.48f,4.32f,-6.145f),new(7.52f,4.32f,-6.145f),Vector3.back,new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
                foreach(float x in new[]{-11.82f,11.82f}){g.Tube(trim,new(x,.55f,-6.15f),new(x,4.46f,-6.15f),.07f,low?4:8);if(!low){g.Tube(trim,new(x,.55f,-6.15f),new(x,.38f,-6.48f),.07f,8);for(int j=0;j<3;j++)g.Box(steel,new(x,.95f+j*1.17f,-6.15f),new(.19f,.08f,.19f));}}
            });
            Pair("Packing_Props",(g,low)=>{
                void Crate(Vector3 c,Vector3 size){g.Box(wood,c,size);if(!low){foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})g.Box(timber,c+new Vector3(x*(size.x*.5f+.015f),0,z*(size.z*.5f-.075f)),new(.075f,size.y,.075f));for(int i=1;i<4;i++)g.Box(timber,c+new Vector3(0,size.y*.5f+.012f,-size.z*.5f+i*size.z/4),new(size.x,.035f,.035f));}}
                void Pallet(Vector3 c){if(low){g.Box(wood,c+Vector3.up*.09f,new(1.25f,.14f,.92f));return;}for(int i=0;i<3;i++)g.Box(timber,c+new Vector3(-.42f+i*.42f,.06f,0),new(.12f,.12f,.90f));for(int i=0;i<5;i++)g.Box(wood,c+new Vector3(0,.15f,-.36f+i*.18f),new(1.20f,.07f,.12f));}
                foreach(var a in new[]{new Vector3(-13.2f,.13f,-3.9f),new Vector3(12.9f,.13f,-1.8f),new Vector3(-10.9f,.14f,-7.3f)}){Pallet(a);Crate(a+new Vector3(0,.52f,0),new(.85f,.68f,.78f));}
                var b=new Vector3(-13.2f,.13f,-2.55f);Pallet(b);Crate(b+new Vector3(0,.52f,0),new(.90f,.68f,.78f));Crate(b+new Vector3(.12f,1.07f,.02f),new(.65f,.42f,.65f));Pallet(new(12.8f,.13f,-.4f));
                if(!low){foreach(float x in new[]{-11.2f,11.0f})g.Box(accent,new(x,.52f,-6.85f),new(.13f,.80f,.13f));}
            });
            var camera=new GameObject("ART63 art camera").AddComponent<Camera>();camera.orthographic=true;camera.nearClipPlane=.1f;camera.farClipPlane=150;camera.clearFlags=CameraClearFlags.SolidColor;camera.allowHDR=true;
            var sun=new GameObject("Art key").AddComponent<Light>();sun.type=LightType.Directional;var fill=new GameObject("Art fill").AddComponent<Light>();fill.type=LightType.Directional;
            var lamps=new List<Light>();foreach(float x in new[]{-8.8f,.8f,9.65f}){var lamp=new GameObject("Decorative facade light").AddComponent<Light>();lamp.type=LightType.Point;lamp.transform.position=new Vector3(x,x>8?2.43f:2.87f,-7.20f);lamps.Add(lamp);}
            var preview=root.AddComponent<Art63WarehousePreview>();preview.Configure(parts.ToArray(),camera,sun,fill,lamps.ToArray());preview.Apply(false,false);preview.CameraPose(false);
            Budget Count(bool low){preview.Apply(low,false);var list=parts.Select(p=>p.filter.GetComponent<MeshRenderer>()).ToArray();return new Budget{renderers=list.Length,triangles=parts.Sum(p=>p.filter.sharedMesh.triangles.Length/3),submeshes=parts.Sum(p=>p.filter.sharedMesh.subMeshCount),materials=list.SelectMany(r=>r.sharedMaterials).Distinct().Count()};}
            var metrics=new Metrics{standard=Count(false),reduced=Count(true),modules=modules.ToArray(),newMaterials=7,newTextures=1};preview.Apply(false,false);
            if(metrics.standard.renderers!=5||metrics.reduced.renderers!=5||metrics.standard.triangles>6500||metrics.reduced.triangles>metrics.standard.triangles*.65f||metrics.standard.materials>16)throw new Exception("ART63 art budget "+JsonUtility.ToJson(metrics));
            EditorSceneManager.SaveScene(scene,Root+"/TFART63_Preview.unity");AssetDatabase.SaveAssets();File.WriteAllText("../Docs/Art/TFART63/geometry_metrics.json",JsonUtility.ToJson(metrics,true));Debug.Log("ART63_BUILD_PASS "+JsonUtility.ToJson(metrics));
        }
    }
}
