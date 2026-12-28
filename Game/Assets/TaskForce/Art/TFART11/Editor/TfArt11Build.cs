using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TaskForce.Art.EnvironmentPolish
{
    public static class TfArt11Build
    {
        const string Root="Assets/TaskForce/Art/TFART11";
        const string Report="../Docs/Art/TFART11";
        [Serializable] class Metrics{public int beforeRenderers,afterRenderers,beforeTriangles,afterTriangles,beforeSubmeshes,afterSubmeshes;public string[] replacedCells;}
        static void Check(bool b,string s){if(!b)throw new Exception("TFART11: "+s);}
        static Material MaterialAt(string name)
        {
            foreach(string dir in new[]{"TFART06","TFART05"}){var m=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/{dir}/{name}.mat");if(m!=null)return m;}
            throw new Exception("Original material missing "+name);
        }
        static Material Tint(string name,Material source,Color tint)
        {
            var path=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(source);m.name=name;AssetDatabase.CreateAsset(m,path);}
            else m.CopyPropertiesFromMaterial(source);
            m.SetColor("_BaseColor",tint);EditorUtility.SetDirty(m);return m;
        }
        static string Cell(MeshRenderer r)
        {
            var b=r.bounds;return b.size.magnitude>25?r.name:$"{Mathf.FloorToInt(b.center.x/12)}_{Mathf.FloorToInt(b.center.z/12)}";
        }
        [MenuItem("Task Force/Art/Build TF-ART-11 environment repairs")]
        public static void Build()
        {
            Directory.CreateDirectory(Report);
            var baseline=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART10/TFART10_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(baseline,Root+"/TFART11_Preview.unity",true);
            var scene=EditorSceneManager.OpenScene(Root+"/TFART11_Preview.unity",OpenSceneMode.Single);
            var env=scene.GetRootGameObjects().Single(g=>g.name=="Map01_EnvironmentModules");
            var legacy=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART06/TFART06_Preview.unity",OpenSceneMode.Additive);
            var original=legacy.GetRootGameObjects().Single(g=>g.name=="Map01_EnvironmentModules");
            var source=original.GetComponentsInChildren<MeshRenderer>(true);
            var replacements=new Dictionary<string,Dictionary<Material,Mesh>>();
            replacements.Add("Env_Road",BuildRoad());
            replacements.Add("Env_Markings",BuildMarkings());
            replacements.Add("Env_Shelter_A",BuildShelter(6,16,5,5.5f,false));
            replacements.Add("Env_Shelter_B",BuildShelter(-1,17.5f,5,5.2f,true));
            Check(replacements.Keys.All(k=>source.Count(r=>r.name==k)==1),"source module lookup failed");
            var affected=source.Where(r=>replacements.ContainsKey(r.name)).Select(Cell).Distinct().ToArray();
            var metrics=new Metrics{replacedCells=affected};
            Count(env,out metrics.beforeRenderers,out metrics.beforeTriangles,out metrics.beforeSubmeshes);
            foreach(string cell in affected)
            {
                var surfaces=new Dictionary<Material,List<CombineInstance>>();
                void Add(Material m,Mesh mesh,int sub,Matrix4x4 matrix)
                {
                    if(!surfaces.TryGetValue(m,out var list)){list=new List<CombineInstance>();surfaces.Add(m,list);}
                    list.Add(new CombineInstance{mesh=mesh,subMeshIndex=sub,transform=matrix});
                }
                foreach(var r in source.Where(r=>Cell(r)==cell))
                {
                    if(replacements.TryGetValue(r.name,out var replacement))
                    {
                        foreach(var p in replacement)Add(p.Key,p.Value,0,env.transform.worldToLocalMatrix);
                    }
                    else
                    {
                        var mesh=r.GetComponent<MeshFilter>().sharedMesh;
                        for(int i=0;i<mesh.subMeshCount;i++)Add(r.sharedMaterials[i],mesh,i,env.transform.worldToLocalMatrix*r.localToWorldMatrix);
                    }
                }
                var interim=new List<Mesh>();
                foreach(var surface in surfaces)
                {
                    var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(surface.Value.ToArray(),true,true);interim.Add(mesh);
                }
                var merged=new Mesh{indexFormat=IndexFormat.UInt32};merged.CombineMeshes(interim.Select(m=>new CombineInstance{mesh=m,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),false,false);merged.RecalculateBounds();
                string path=Root+"/Meshes/Env_Cell_"+cell+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);merged.name="Art11_Cell_"+cell;
                if(asset==null){AssetDatabase.CreateAsset(merged,path);asset=merged;}
                else{EditorUtility.CopySerialized(merged,asset);UnityEngine.Object.DestroyImmediate(merged);}
                var batch=env.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Batch_"+cell);
                batch.GetComponent<MeshFilter>().sharedMesh=asset;batch.sharedMaterials=surfaces.Keys.ToArray();
                foreach(var m in interim)UnityEngine.Object.DestroyImmediate(m);
            }
            foreach(var replacement in replacements.Values)foreach(var m in replacement.Values)UnityEngine.Object.DestroyImmediate(m);
            EditorSceneManager.CloseScene(legacy,true);SceneManager.SetActiveScene(scene);
            Count(env,out metrics.afterRenderers,out metrics.afterTriangles,out metrics.afterSubmeshes);
            Check(metrics.beforeRenderers==metrics.afterRenderers,"renderer count changed");
            Check(metrics.afterTriangles<metrics.beforeTriangles*1.025f,"geometry budget exceeded");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(metrics,true));
            Debug.Log("TFART11_BUILD_PASS "+JsonUtility.ToJson(metrics));
        }
        static void Count(GameObject env,out int renderers,out int tris,out int submeshes)
        {
            var list=env.GetComponentsInChildren<MeshRenderer>();renderers=list.Length;tris=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);submeshes=list.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount);
        }
        // Original geometry helpers: faces wound explicitly against requested exterior normal, no double-sided shortcut.
        sealed class Geo
        {
            readonly List<Vector3> vertices=new(), normals=new();readonly List<Vector2> uv=new();readonly List<int> indices=new();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,float tile=.65f)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0){(b,d)=(d,b);}
                int k=vertices.Count;vertices.AddRange(new[]{a,b,c,d});normals.AddRange(Enumerable.Repeat(normal.normalized,4));
                // Project along dominant face axis for original CC0 repeat textures.
                var n=normal;float x=Mathf.Abs(n.x),y=Mathf.Abs(n.y),z=Mathf.Abs(n.z);
                foreach(var p in new[]{a,b,c,d})uv.Add(y>=x&&y>=z?new Vector2(p.x,p.z)*tile:x>z?new Vector2(p.z,p.y)*tile:new Vector2(p.x,p.y)*tile);
                indices.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            public void Tri(Vector3 a,Vector3 b,Vector3 c,Vector3 normal,float tile=.65f)
            {
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0)(b,c)=(c,b);
                int k=vertices.Count;vertices.AddRange(new[]{a,b,c});normals.AddRange(Enumerable.Repeat(normal.normalized,3));
                foreach(var p in new[]{a,b,c})uv.Add(new Vector2(p.x,p.y)*tile);indices.AddRange(new[]{k,k+1,k+2});
            }
            public void Box(Vector3 center,Vector3 size,Quaternion rotation)
            {
                Vector3 h=size*.5f;Vector3 P(float x,float y,float z)=>center+rotation*Vector3.Scale(h,new Vector3(x,y,z));
                Quad(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),rotation*Vector3.back);
                Quad(P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),rotation*Vector3.forward);
                Quad(P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),rotation*Vector3.left);
                Quad(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),rotation*Vector3.right);
                Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),rotation*Vector3.up);
                Quad(P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),rotation*Vector3.down);
            }
            public void Floor(float x0,float x1,float z0,float z1,float height,float tile)
            {Quad(new Vector3(x0,height,z0),new Vector3(x0,height,z1),new Vector3(x1,height,z1),new Vector3(x1,height,z0),Vector3.up,tile);}
            public Mesh Finish()
            {
                var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        static Dictionary<Material,Mesh> BuildRoad()
        {
            // Three non-overlapping quads at one height, no coplanar road intersection.
            var g=new Geo();g.Floor(-75,75,-4.9f,4.9f,.004f,.41f);g.Floor(-16,-8,-75,-4.9f,.004f,.41f);g.Floor(-16,-8,4.9f,75,.004f,.41f);
            return new Dictionary<Material,Mesh>{{MaterialAt("Real_Asphalt"),g.Finish()}};
        }
        static Dictionary<Material,Mesh> BuildMarkings()
        {
            var original=MaterialAt("Real_Marking");var faded=Tint("Art11_FadedPaint",original,new Color(.37f,.34f,.25f));var pale=Tint("Art11_CrosswalkPaint",original,new Color(.44f,.43f,.36f));
            var texture=PaintTexture();faded.SetTexture("_BaseMap",texture);pale.SetTexture("_BaseMap",texture);EditorUtility.SetDirty(faded);EditorUtility.SetDirty(pale);var lane=new Geo();var cross=new Geo();
            for(int x=-34;x<34;x+=4){if(x>=5&&x<=19)continue;lane.Floor(-x-1.12f,-x+1.12f,-.085f,.085f,.039f,1);}
            for(int z=-28;z<=28;z+=4){if(Mathf.Abs(z)<6||z==-8)continue;lane.Floor(-12.085f,-11.915f,-z-1.12f,-z+1.12f,.039f,1);}
            foreach(float x in new[]{-6.4f,-17f})for(int i=0;i<7;i++)
            {float z=3.7f-i*1.1f;cross.Floor(x-.31f,x+.31f,z-.34f,z+.34f,.039f,1);}
            return new Dictionary<Material,Mesh>{{faded,lane.Finish()},{pale,cross.Finish()}};
        }
        static Texture2D PaintTexture()
        {
            string path=Root+"/Materials/Original_PaintWear.asset";
            var texture=new Texture2D(128,128,TextureFormat.RGB24,true,true);texture.name="Original faded paint wear";var pixels=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {
                float fine=Mathf.PerlinNoise(x*.29f+19,y*.29f+8);
                float broad=Mathf.PerlinNoise(x*.055f+2,y*.055f+6);
                float value=Mathf.Clamp01(.69f+broad*.25f+fine*.13f-(fine<.22f?.22f:0));
                pixels[y*128+x]=new Color(value,value,value,1);
            }
            texture.SetPixels(pixels);texture.Apply(true,false);texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Bilinear;
            var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(old!=null){EditorUtility.CopySerialized(texture,old);UnityEngine.Object.DestroyImmediate(texture);return old;}
            AssetDatabase.CreateAsset(texture,path);return texture;
        }
        static Dictionary<Material,Mesh> BuildShelter(float x,float z,float w,float d,bool variant)
        {
            var canvas=MaterialAt("Env_Canvas");var roof=Tint("Art11_RoofCanvas",canvas,new Color(1.12f,1.10f,.90f));
            var wall=Tint("Art11_SideCanvas",canvas,new Color(.77f,.85f,.67f));
            var seam=Tint("Art11_CanvasSeam",canvas,new Color(.56f,.64f,.50f));
            var frame=MaterialAt("Real_Frame");var concrete=MaterialAt("Real_Pavement");
            var panels=new Geo();var roofGeo=new Geo();var trim=new Geo();var frameGeo=new Geo();var foundation=new Geo();
            float hw=w/2,hd=d/2,eave=2f,ridge=3.15f;
            Vector3 P(float a,float b,float c)=>new Vector3(x+a,b,z+c);
            var I=Quaternion.identity; foundation.Box(P(0,.075f,0),new Vector3(w+.16f,.15f,d+.16f),I);
            // Genuine opaque walls, front and rear gables with explicit outward normals.
            foreach(int sign in new[]{-1,1})
            {
                panels.Box(P(sign*(hw-.035f),1.05f,0),new Vector3(.07f,1.96f,d),I);
                panels.Box(P(0,1.05f,sign*(hd-.035f)),new Vector3(w,1.96f,.07f),I);
                panels.Tri(P(-hw,eave,sign*hd),P(hw,eave,sign*hd),P(0,ridge,sign*hd),Vector3.forward*sign);
                float slope=Mathf.Atan2(ridge-eave,hw)*Mathf.Rad2Deg;
                float length=Mathf.Sqrt(hw*hw+(ridge-eave)*(ridge-eave));var rotation=Quaternion.Euler(0,0,-sign*slope);
                roofGeo.Box(P(sign*hw*.5f, (ridge+eave)*.5f+.035f,0),new Vector3(length+.16f,.09f,d+.20f),rotation);
                // Roof seams and lower edge trims follow pitch; no decals or coplanar faces.
                for(int i=1;i<5;i++){float zz=-hd+i*d/5;trim.Box(P(sign*hw*.5f,(ridge+eave)*.5f+.088f,zz),new Vector3(length+.04f,.025f,.046f),rotation);}
                trim.Box(P(sign*(hw+.055f),eave+.027f,0),new Vector3(.085f,.12f,d+.18f),I);
                for(int i=1;i<4;i++)trim.Box(P(sign*(hw+.011f),1.07f,-hd+i*d/4),new Vector3(.024f,1.88f,.036f),I);
                foreach(int s in new[]{-1,1})frameGeo.Box(P(sign*(hw+.025f),1.06f,s*(hd+.025f)),new Vector3(.08f,1.96f,.08f),I);
                // restrained opaque window-like fabric inset on side wall
                frameGeo.Box(P(sign*(hw+.048f),1.33f,variant?.78f:-.55f),new Vector3(.04f,.62f,1.04f),I);
                trim.Box(P(sign*(hw+.079f),1.61f,variant?.78f:-.55f),new Vector3(.04f,.085f,1.16f),I);
            }
            trim.Box(P(0,ridge+.10f,0),new Vector3(.14f,.065f,d+.24f),I);
            // Front recessed closed entry and clearly outlined flap, no floating black quad.
            frameGeo.Box(P(0,1.08f,hd+.032f),new Vector3(1.85f,1.90f,.035f),I);
            trim.Box(P(0,2.03f,hd+.065f),new Vector3(2.02f,.11f,.10f),I);
            foreach(int s in new[]{-1,1})trim.Box(P(s*.94f,1.04f,hd+.065f),new Vector3(.105f,1.98f,.08f),I);
            trim.Box(P(0,1.04f,hd+.059f),new Vector3(.035f,1.89f,.018f),I);
            foundation.Box(P(0,.12f,hd+.33f),new Vector3(2.03f,.15f,.58f),I);
            return new Dictionary<Material,Mesh>{{wall,panels.Finish()},{roof,roofGeo.Finish()},{seam,trim.Finish()},{frame,frameGeo.Finish()},{concrete,foundation.Finish()}};
        }
    }
}
