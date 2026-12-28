using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt12Build
    {
        const string Root="Assets/TaskForce/Art/TFART12",Report="../Docs/Art/TFART12";
        [Serializable] class Metrics{public int beforeRenderers,afterRenderers,beforeTriangles,afterTriangles,beforeSubmeshes,afterSubmeshes,beforeMaterials,afterMaterials;public string[] patchedCells;}
        static void Check(bool b,string s){if(!b)throw new Exception("TFART12: "+s);}
        static Material Existing(string name)
        {
            foreach(string dir in new[]{"TFART11/Materials","TFART06","TFART05"}){var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/{dir}/{name}.mat");if(m!=null)return m;}
            throw new Exception("Missing "+name);
        }
        static Material Clone(string name,Material source,Color tint,Texture2D tex=null)
        {
            var path=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(source);m.name=name;AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(source);
            m.SetColor("_BaseColor",tint);
            if(tex!=null){m.SetTexture("_BaseMap",tex);m.SetTextureScale("_BaseMap",Vector2.one/3);m.SetFloat("_BumpScale",.9f);}
            EditorUtility.SetDirty(m);return m;
        }
        static Material Weathered(string original,string role,Color tint)
        {
            var path=Root+"/Textures/"+role+"_Weathered.jpg";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize=1024;importer.textureCompression=TextureImporterCompression.Compressed;importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.anisoLevel=4;importer.SaveAndReimport();
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return Clone("Art12_"+original.Replace("Real_",""),Existing(original),tint,texture);
        }
        static void Count(GameObject env,out int renderers,out int tris,out int sub,out int mats)
        {
            var list=env.GetComponentsInChildren<MeshRenderer>();renderers=list.Length;
            tris=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);sub=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount);
            mats=list.SelectMany(r=>r.sharedMaterials).Distinct().Count();
        }
        [MenuItem("Task Force/Art/Build TF-ART-12 surface polish")]
        public static void Build()
        {
            var src=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART11/TFART11_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(src,Root+"/TFART12_Preview.unity",true);
            var scene=EditorSceneManager.OpenScene(Root+"/TFART12_Preview.unity",OpenSceneMode.Single);
            var env=GameObject.Find("Map01_EnvironmentModules");var stats=new Metrics();
            Count(env,out stats.beforeRenderers,out stats.beforeTriangles,out stats.beforeSubmeshes,out stats.beforeMaterials);
            var materialMap=new Dictionary<string,Material>{
                ["Real_Asphalt"]=Weathered("Real_Asphalt","Asphalt",new Color(.40f,.44f,.46f)),
                ["Real_Pavement"]=Weathered("Real_Pavement","Pavement",new Color(.53f,.52f,.48f)),
                ["Real_Wall"]=Weathered("Real_Wall","Wall",new Color(.65f,.65f,.60f)),
                ["Real_WallDark"]=Weathered("Real_WallDark","Wall",new Color(.40f,.41f,.37f)),
                ["Real_Ground"]=Weathered("Real_Ground","Ground",new Color(.46f,.49f,.36f)),
                ["Real_Roof"]=Weathered("Real_Roof","Roof",new Color(.57f,.51f,.45f))
            };
            foreach(var r in env.GetComponentsInChildren<MeshRenderer>())
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(materialMap.TryGetValue(mats[i].name,out var m))mats[i]=m;
                r.sharedMaterials=mats;
            }
            // Add original exterior detail only in two existing spatial chunks; reuse same renderer allocation.
            var patched=new Dictionary<string,Dictionary<Material,Geo>>();
            var floor=materialMap["Real_Pavement"];var concrete=materialMap["Real_WallDark"];var wall=materialMap["Real_Wall"];
            var steel=Existing("Real_Steel");var frame=Existing("Real_Frame");var window=Existing("Real_Window");var wood=Existing("Env_Wood");
            var repaired=Clone("Art12_PavementRepair",floor,new Color(.37f,.36f,.32f));
            var earth=materialMap["Real_Ground"];var roof=materialMap["Real_Roof"];
            Geo Get(string cell,Material mat)
            {
                if(!patched.TryGetValue(cell,out var group)){group=new Dictionary<Material,Geo>();patched.Add(cell,group);}
                if(!group.TryGetValue(mat,out var g)){g=new Geo();group.Add(mat,g);}return g;
            }
            // Large asphalt/yard repairs and broken-edge strips. Keep the route and silhouettes open.
            foreach(var item in new[]{(x:10f,z:12f,w:2.8f,d:1.7f),(x:15f,z:9.2f,w:3.6f,d:1.2f),(x:3f,z:15.3f,w:2.3f,d:1.1f),(x:-3.5f,z:14.2f,w:2.6f,d:1.5f)})
            {
                string cell=item.x>=0?"0_1":"-1_1";if(item.x>=12)cell="1_0";
                Get(cell,repaired).Patch(item.x,item.z,item.w,item.d,.036f);
            }
            // Narrow broken kerb/edge chips and dirt encroaching at the plaza boundary.
            for(int i=0;i<7;i++)
            {
                float x=8.5f+i*.92f,z=7.13f+(i%2)*.10f;
                Get("0_1",concrete).Box(new Vector3(x,.12f,z),new Vector3(.44f+(i%3)*.13f,.10f,.26f),Quaternion.Euler(0,(i-3)*4,0));
                Get("0_1",earth).Patch(x,z+.33f,.67f,.48f,.041f);
            }
            // Existing visually prominent north warehouse: layered facade trim and substantial roof fixtures.
            // Original source coordinates (-15,14) convert to (+15,-14). Partial roof on +X side, intact opening retained.
            string ware="1_-2";
            for(int i=0;i<4;i++)
            {
                float x=9.75f+i*3.5f;
                if(i==1)continue; // preserve broken bay of original warehouse
                Get(ware,wall).Box(new Vector3(x,1.05f,-8.76f),new Vector3(2.68f,.18f,.22f),Quaternion.identity);
                Get(ware,concrete).Box(new Vector3(x,4.79f,-8.77f),new Vector3(2.78f,.12f,.22f),Quaternion.identity);
                foreach(int side in new[]{-1,1})Get(ware,frame).Box(new Vector3(x+side*1.38f,2.88f,-8.72f),new Vector3(.12f,3.45f,.12f),Quaternion.identity);
            }
            // Plausible exterior air vent and access cover (decorative building details only).
            Get(ware,concrete).Box(new Vector3(18.65f,6.09f,-15.5f),new Vector3(2.15f,.18f,1.50f),Quaternion.identity);
            Get(ware,steel).Box(new Vector3(18.65f,6.43f,-15.5f),new Vector3(1.85f,.55f,1.18f),Quaternion.identity);
            Get(ware,frame).Box(new Vector3(18.65f,6.74f,-15.5f),new Vector3(2.0f,.10f,1.28f),Quaternion.identity);
            for(int i=0;i<5;i++)Get(ware,window).Box(new Vector3(17.91f+i*.37f,6.43f,-14.89f),new Vector3(.20f,.29f,.035f),Quaternion.identity);
            Get(ware,roof).Box(new Vector3(17.9f,6.10f,-11.75f),new Vector3(2.8f,.06f,1.25f),Quaternion.identity);
            // Two visible plaza pallets and scattered timber, scaled to building rather than tiny clutter.
            foreach(var v in new[]{new Vector3(11,.16f,12.7f),new Vector3(12.45f,.16f,13.28f)})
            {
                var g=Get("0_1",wood);for(int i=0;i<5;i++)g.Box(v+new Vector3(-.50f+i*.25f,.08f,0),new Vector3(.19f,.10f,.92f),Quaternion.Euler(0,-7,0));
                for(int i=0;i<3;i++)g.Box(v+new Vector3(0,-.04f,-.34f+i*.34f),new Vector3(1.17f,.12f,.11f),Quaternion.Euler(0,-7,0));
            }
            foreach(var pair in patched)AddToBatch(env,pair.Key,pair.Value);
            stats.patchedCells=patched.Keys.ToArray();
            Count(env,out stats.afterRenderers,out stats.afterTriangles,out stats.afterSubmeshes,out stats.afterMaterials);
            Check(stats.beforeRenderers==stats.afterRenderers,"renderer increase");
            Check(stats.afterTriangles<stats.beforeTriangles*1.025f,"geometry budget");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(stats,true));
            Debug.Log("TFART12_BUILD_PASS "+JsonUtility.ToJson(stats));
        }
        static void AddToBatch(GameObject env,string cell,Dictionary<Material,Geo> extras)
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
            string path=Root+"/Meshes/Art12_Cell_"+cell+".asset";merged.name="Art12_Cell_"+cell;var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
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
