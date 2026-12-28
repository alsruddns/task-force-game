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
    public static class TfArt23Build
    {
        const string Root="Assets/TaskForce/Art/TFART23",Report="../Docs/Art/TFART23";
        [Serializable] class Metrics{public int beforeRenderers,afterRenderers,beforeTriangles,afterTriangles,beforeSubmeshes,afterSubmeshes,beforeMaterials,afterMaterials,actors;public string[] patchedCells;}
        static Material Existing(string name)
        {
            foreach(string dir in new[]{"TFART12/Materials","TFART11/Materials","TFART06","TFART05"}){var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/{dir}/{name}.mat");if(m!=null)return m;}
            throw new Exception("Missing "+name);
        }
        static Material Urban(string role,string source,string tex,Color color,float baseScale)
        {
            var path=Root+"/Materials/Art23_"+role+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Existing(source));m.name="Art23_"+role;AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(Existing(source));
            Texture2D Load(string suff,string ext,bool normal,bool srgb)
            {
                var p=Root+"/Textures/"+tex+"_"+suff+"."+ext;var i=(TextureImporter)AssetImporter.GetAtPath(p);
                i.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;i.sRGBTexture=srgb;i.maxTextureSize=2048;i.mipmapEnabled=true;i.anisoLevel=4;i.textureCompression=TextureImporterCompression.Compressed;i.wrapMode=TextureWrapMode.Repeat;i.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            m.SetTexture("_BaseMap",Load("Albedo","jpg",false,true));m.SetTexture("_BumpMap",Load("Normal","png",true,false));m.SetTexture("_MetallicGlossMap",Load("Mask","png",false,false));
            m.SetTextureScale("_BaseMap",Vector2.one*baseScale);m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.45f);m.SetFloat("_BumpScale",.85f);m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_METALLICSPECGLOSSMAP");EditorUtility.SetDirty(m);return m;
        }
        static Material Tint(string name,string source,Color tint)
        {
            string path=Root+"/Materials/Art23_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Existing(source));m.name="Art23_"+name;AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(Existing(source));
            m.SetColor("_BaseColor",tint);EditorUtility.SetDirty(m);return m;
        }
        static void Count(GameObject env,out int renderers,out int tris,out int sub,out int mats)
        {
            var list=env.GetComponentsInChildren<MeshRenderer>();renderers=list.Length;tris=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);sub=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount);mats=list.SelectMany(r=>r.sharedMaterials).Distinct().Count();
        }
        public static void Build()
        {
            var src=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART22/TFART22_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(src,Root+"/TFART23_Preview.unity",true);var scene=EditorSceneManager.OpenScene(Root+"/TFART23_Preview.unity",OpenSceneMode.Single);
            var env=GameObject.Find("Map01_EnvironmentModules");var stats=new Metrics();
            Count(env,out stats.beforeRenderers,out stats.beforeTriangles,out stats.beforeSubmeshes,out stats.beforeMaterials);
            var road=Urban("Asphalt","Art12_Asphalt","UrbanAsphalt",new Color(.45f,.46f,.44f),.045f);
            var pave=Urban("Paving","Art12_Pavement","UrbanPaving",new Color(.52f,.49f,.42f),.09f);
            var wall=Urban("Facade","Art12_Wall","UrbanFacade",new Color(.63f,.62f,.58f),.22f);
            var dark=Urban("FacadeDark","Art12_WallDark","UrbanFacade",new Color(.43f,.41f,.37f),.22f);
            var soil=Tint("EdgeDirt","Real_Soil",new Color(.24f,.26f,.19f));var leaf=Tint("EdgeMoss","Art12_Ground",new Color(.34f,.36f,.23f));var steel=Existing("Real_Steel");var wood=Existing("Env_Wood");var frame=Existing("Real_Frame");
            var brick=Urban("Brick","Art12_WallDark","UrbanBrick",new Color(.83f,.81f,.75f),.33f);var window=Existing("Real_Window");var roof=Existing("Art12_Roof");
            var repair=Tint("RoadRepair","Real_RoadPatch",new Color(.25f,.27f,.26f));var dict=new Dictionary<string,Material>{{"Real_RoadPatch",repair},{"Art12_Asphalt",road},{"Art12_Pavement",pave},{"Art12_Wall",wall},{"Art12_WallDark",dark}};
            foreach(var r in env.GetComponentsInChildren<MeshRenderer>())
            {var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)if(dict.TryGetValue(mats[i].name,out var m))mats[i]=m;r.sharedMaterials=mats;}
            var patched=new Dictionary<string,Dictionary<Material,Geo>>();
            Geo Get(string cell,Material mat)
            {
                if(!patched.TryGetValue(cell,out var group)){group=new Dictionary<Material,Geo>();patched.Add(cell,group);}
                if(!group.TryGetValue(mat,out var g)){g=new Geo();group.Add(mat,g);}return g;
            }
            // Grungy original depot frontage: weathered brick infill, mismatched boards, lintels and concrete base.
            var ware="1_-2";
            for(int i=0;i<4;i++)
            {
                float x=9.75f+i*3.5f;
                if(i==1)continue;
                Get(ware,brick).Box(new Vector3(x,.56f,-8.82f),new Vector3(2.75f,.75f,.10f),Quaternion.identity);
                Get(ware,wall).Box(new Vector3(x,.98f,-8.78f),new Vector3(2.83f,.15f,.23f),Quaternion.identity);
                Get(ware,dark).Box(new Vector3(x,4.89f,-8.78f),new Vector3(2.78f,.17f,.24f),Quaternion.identity);
                if(i==0||i==2)
                for(int b=0;b<3;b++)Get(ware,wood).Box(new Vector3(x+(b-1)*.52f,2.1f+.14f*b,-8.66f),new Vector3(.40f,1.95f,.065f),Quaternion.Euler(0,0,(b-1)*4));
            }
            // Rain streak collecting ledge and pilasters, original lower masonry sections.
            for(int i=0;i<6;i++)
            {
                float x=8.5f+i*2.45f;
                Get(ware,brick).Box(new Vector3(x,.55f,-7.78f),new Vector3(1.88f,.72f,.08f),Quaternion.identity);
                Get(ware,wall).Box(new Vector3(x,.97f,-7.74f),new Vector3(1.91f,.14f,.13f),Quaternion.identity);
            }
            // The previously blank visible side elevation is a distinct masonry/office frontage.
            // Exterior only: faux recessed window panels, chunky lintels, corroded frames and utility conduit.
            for(int i=0;i<4;i++)
            {
                float z=-17.8f+i*1.95f;
                Get(ware,brick).Box(new Vector3(22.19f,.72f,z),new Vector3(.11f,1.21f,1.83f),Quaternion.identity);
                Get(ware,wall).Box(new Vector3(22.25f,1.38f,z),new Vector3(.22f,.16f,1.88f),Quaternion.identity);
                Get(ware,dark).Box(new Vector3(22.18f,3.47f,z),new Vector3(.11f,1.39f,1.46f),Quaternion.identity);
                Get(ware,window).Box(new Vector3(22.24f,3.47f,z),new Vector3(.035f,1.10f,1.14f),Quaternion.identity);
                Get(ware,wall).Box(new Vector3(22.34f,4.14f,z),new Vector3(.30f,.15f,1.58f),Quaternion.identity);
                Get(ware,dark).Box(new Vector3(22.34f,2.79f,z),new Vector3(.32f,.14f,1.58f),Quaternion.identity);
                for(int j=0;j<3;j++)Get(ware,frame).Box(new Vector3(22.30f,3.47f,z+(j-1)*.40f),new Vector3(.09f,1.15f,.065f),Quaternion.identity);
                Get(ware,frame).Box(new Vector3(22.30f,3.45f,z),new Vector3(.09f,.065f,1.21f),Quaternion.identity);
                if(i==1)Get(ware,wood).Box(new Vector3(22.36f,3.47f,z),new Vector3(.065f,.80f,1.12f),Quaternion.Euler(18,0,0));
            }
            foreach(float z in new[]{-18.8f,-9.25f})
            {
                Get(ware,dark).Box(new Vector3(22.26f,2.84f,z),new Vector3(.20f,5.52f,.28f),Quaternion.identity);
                Get(ware,steel).Box(new Vector3(22.43f,2.80f,z+.16f),new Vector3(.10f,5.05f,.10f),Quaternion.identity);
            }
            // Three scenic roof vents/repair panels, old roof remains intact.
            foreach(float x in new[]{16.4f,18.6f,20.1f})
            {
                Get(ware,steel).Box(new Vector3(x,6.31f,-16.45f),new Vector3(.55f,.30f,1.14f),Quaternion.identity);
                Get(ware,frame).Box(new Vector3(x,6.49f,-16.45f),new Vector3(.66f,.09f,1.25f),Quaternion.identity);
            }
            // Discontinuous eroded roadside strips, tufts and dirt across the two paved edges.
            var rand=new System.Random(2315);
            for(int i=0;i<26;i++)
            {
                float x=1.1f+i*.81f;float z=5.39f+(float)rand.NextDouble()*.32f;
                string cell=x<12?"0_1":"1_0";
                float w=.8f+(float)rand.NextDouble()*.9f,d=.38f+(float)rand.NextDouble()*.28f;
                Get(cell,soil).Patch(x,z,w,d,.124f);
                if(i%3==0)Get(cell,leaf).Patch(x+.2f,z+.08f,w*.58f,d*.7f,.128f);
                if(i%4==0) Get(cell,dark).Box(new Vector3(x,.13f,z-.27f),new Vector3(.41f,.12f,.20f),Quaternion.Euler(0,(float)rand.NextDouble()*16-8,0));
            }
            for(int i=0;i<15;i++)
            {
                float x=2.5f+i*.88f,z=-6.87f+(float)rand.NextDouble()*.32f;
                Get("0_-1",soil).Patch(x,z,.85f,.51f,.125f);
                if(i%4==0)Get("0_-1",leaf).Patch(x+.13f,z+.05f,.65f,.38f,.129f);
            }
            // Low-cost civilian leftovers on pavement, collapsed crates and a bent fence panel.
            foreach(var p in new[]{new Vector3(5.2f,.31f,8.5f),new Vector3(6.1f,.31f,9.0f),new Vector3(7.4f,.28f,8.25f)})
            {
                Get("0_1",wood).Box(p,new Vector3(.65f,.40f,.82f),Quaternion.Euler(6,12,0));
                for(int j=0;j<3;j++)Get("0_1",wood).Box(p+new Vector3(0,.25f,-.25f+j*.22f),new Vector3(.75f,.07f,.12f),Quaternion.Euler(0,-13,0));
            }
            foreach(var pair in patched)AddToBatch(env,pair.Key,pair.Value);
            stats.patchedCells=patched.Keys.ToArray();stats.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            Count(env,out stats.afterRenderers,out stats.afterTriangles,out stats.afterSubmeshes,out stats.afterMaterials);
            if(stats.beforeRenderers!=stats.afterRenderers||stats.afterTriangles>stats.beforeTriangles*1.06f||stats.actors!=11)throw new Exception("ART23 budget/actor regression");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(stats,true));Debug.Log("TFART23_BUILD_PASS "+JsonUtility.ToJson(stats));
        }        static void AddToBatch(GameObject env,string cell,Dictionary<Material,Geo> extras)
        {
            var renderer=env.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Batch_"+cell);
            var filter=renderer.GetComponent<MeshFilter>();var source=filter.sharedMesh;
            var groups=new Dictionary<Material,List<CombineInstance>>();
            void Add(Material mat,Mesh mesh,int sub,Matrix4x4 matrix)
            {if(!groups.TryGetValue(mat,out var list)){list=new List<CombineInstance>();groups.Add(mat,list);}list.Add(new CombineInstance{mesh=mesh,subMeshIndex=sub,transform=matrix});}
            for(int i=0;i<source.subMeshCount;i++)Add(renderer.sharedMaterials[i],source,i,Matrix4x4.identity);
            var temporary=new List<Mesh>();
            foreach(var p in extras){var m=p.Value.Finish();temporary.Add(m);Add(p.Key,m,0,renderer.transform.worldToLocalMatrix);}
            var mergedSub=new List<Mesh>();
            foreach(var p in groups){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(p.Value.ToArray(),true,true);mergedSub.Add(m);}
            var merged=new Mesh{indexFormat=IndexFormat.UInt32};merged.CombineMeshes(mergedSub.Select(m=>new CombineInstance{mesh=m,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),false,false);merged.RecalculateBounds();
            string path=Root+"/Meshes/Art23_Cell_"+cell+".asset";merged.name="Art23_Cell_"+cell;var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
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
            public Mesh Finish(){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateTangents();m.RecalculateBounds();return m;}
        }
    }
}
