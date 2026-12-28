using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt46Build
    {
        const string Root="Assets/TaskForce/Art/TFART46";
        sealed class Geo
        {
            public List<Vector3> v=new(),n=new();public List<Vector2> uv=new();public Dictionary<Material,List<int>> ind=new();
            public Material[] Mats=>ind.Keys.ToArray();
            public int Count=>ind.Values.Sum(i=>i.Count/3);
            public void Add(Material m,Vector3[] a,Vector3[] b,Vector2[] c){int q=v.Count;v.AddRange(a);n.AddRange(b);uv.AddRange(c);if(!ind.TryGetValue(m,out var l)){l=new();ind[m]=l;}l.AddRange(new[]{q,q+1,q+2});}
            public void Tri(Material m,Vector3 a,Vector3 b,Vector3 c){var norm=Vector3.Cross(b-a,c-a).normalized;Add(m,new[]{a,b,c},new[]{norm,norm,norm},new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(.5f,1)});}
            public void Face(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {var norm=Vector3.Cross(b-a,c-a).normalized;Add(m,new[]{a,b,c},new[]{norm,norm,norm},new[]{Vector2.zero,Vector2.right,Vector2.one});Add(m,new[]{a,c,d},new[]{norm,norm,norm},new[]{Vector2.zero,Vector2.one,Vector2.up});}
            public void Card(Material m,Vector3 p,Vector3 right,Vector3 up)=>Face(m,p-right-up,p+right-up,p+right+up,p-right+up);
            public void Tube(Material m,Vector3 a,Vector3 b,float ra,float rb,int sides)
            {var axis=(b-a).normalized;var right=Vector3.Cross(axis,Mathf.Abs(axis.y)>.8f?Vector3.forward:Vector3.up).normalized;var up=Vector3.Cross(axis,right);for(int i=0;i<sides;i++){float t=i*Mathf.PI*2/sides,s=(i+1)*Mathf.PI*2/sides;var x=right*Mathf.Cos(t)+up*Mathf.Sin(t);var y=right*Mathf.Cos(s)+up*Mathf.Sin(s);Face(m,a+x*ra,a+y*ra,b+y*rb,b+x*rb);} }
            public Mesh Finish(string name){var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.subMeshCount=ind.Count;int k=0;foreach(var l in ind.Values)m.SetTriangles(l,k++);m.RecalculateBounds();m.RecalculateTangents();return m;}
        }
        sealed class Piece{public Material mat;public Vector3[] v,n;public Vector2[] uv;}
        static Material M(string name)=>AssetDatabase.FindAssets(name+" t:Material",new[]{"Assets/TaskForce/Art"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileNameWithoutExtension(p)==name).Select(AssetDatabase.LoadAssetAtPath<Material>).First();
        static Material Tint(string name,Material source,Color color){var m=new Material(source){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.13f);AssetDatabase.CreateAsset(m,Root+"/Materials/"+name+".mat");return m;}
        static float Trail(float z)=>-3.8f+Mathf.Sin(z*.135f)*5.7f+Mathf.Sin(z*.35f)*1.25f;
        static float H(float x,float z)=>.035f+Mathf.PerlinNoise(x*.11f+4,z*.11f+9)*.09f;
        static float RoadDist(float x,float z){var p=new Vector2(x,z);float Dist(Vector2 b){float t=Mathf.Clamp01(Vector2.Dot(p,b)/b.sqrMagnitude);return Vector2.Distance(p,b*t);}return Mathf.Min(Dist(new Vector2(18,-54)),Mathf.Min(Dist(new Vector2(-38,0)),Dist(new Vector2(24,23))));}
        static Material Landscape(Material source,List<Vector3> trees)
        {
            int n=1024;var tex=new Texture2D(n,n,TextureFormat.RGB24,false,false);var rgb=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float wx=(x/(float)(n-1)-.5f)*43,wz=(y/(float)(n-1)-.5f)*42;
                float coarse=Mathf.PerlinNoise(wx*.13f+21,wz*.13f+7),mid=Mathf.PerlinNoise(wx*.43f+11,wz*.43f+13),fine=Mathf.PerlinNoise(wx*2.5f+1,wz*2.5f+2);
                var moss=Color.Lerp(new Color(.12f,.17f,.09f),new Color(.32f,.38f,.20f),Mathf.SmoothStep(0,1,coarse*.7f+mid*.3f));
                var soil=Color.Lerp(new Color(.25f,.21f,.14f),new Color(.45f,.38f,.27f),mid);
                float litter=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.57f,.77f,coarse*.40f+mid*.60f));
                float distance=Mathf.Abs(wx-Trail(wz))+(fine-.5f)*.47f;float path=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,1.85f,distance));
                float clearing=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.5f,5.5f,Vector2.Distance(new Vector2(wx,wz),new Vector2(1,-7))));
                var c=Color.Lerp(moss,soil,Mathf.Max(litter*.7f,Mathf.Max(path*.86f,clearing*.74f)));c+=new Color((fine-.5f)*.10f,(fine-.5f)*.09f,(fine-.5f)*.06f,0);float shadow=0;foreach(var tr in trees){float dx=wx-tr.x,dz=wz-tr.z;float dist=dx*dx+dz*dz;if(dist<4f)shadow=Mathf.Max(shadow,(1-dist*.25f)*.25f);}rgb[y*n+x]=c*(1-shadow);
            }
            tex.SetPixels(rgb);tex.Apply();string p=Root+"/Textures/ForestFloor.png";File.WriteAllBytes(p,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
            var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=n;ti.SaveAndReimport();
            var mat=Tint("ForestFloor",source,Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(p));mat.SetTextureScale("_BaseMap",Vector2.one);mat.SetTextureOffset("_BaseMap",Vector2.zero);mat.SetTexture("_BumpMap",null);mat.DisableKeyword("_NORMALMAP");EditorUtility.SetDirty(mat);return mat;
        }
        static List<Piece>[] ReadTrees()
        {
            EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART24/TFART24_Preview.unity");var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
            Vector3[] pivots={new(-5,0,-9.5f),new(2,0,-9.6f),new(-3,0,-12.8f)};
            var all=pivots.Select(p=>new List<Piece>()).ToArray();
            foreach(var r in rs){var m=r.GetComponent<MeshFilter>().sharedMesh;var v=m.vertices;var n=m.normals;var uv=m.uv;for(int s=0;s<m.subMeshCount;s++){var mat=r.sharedMaterials[s];string name=mat.name;if(!(name=="Real_Bark"||name=="Real_LeafCard"||name.Contains("MatureLeaves")||name.Contains("AutumnLeaves")))continue;var t=m.GetTriangles(s);for(int j=0;j<t.Length;j+=3){int[] ids={t[j],t[j+1],t[j+2]};var w=ids.Select(k=>r.transform.TransformPoint(v[k])).ToArray();var c=(w[0]+w[1]+w[2])/3;int i=Enumerable.Range(0,3).OrderBy(k=>Vector2.Distance(new Vector2(c.x,c.z),new Vector2(pivots[k].x,pivots[k].z))).First();var pp=pivots[i];if(c.y<=.02f||Vector2.Distance(new Vector2(c.x,c.z),new Vector2(pp.x,pp.z))>2.1f)continue;all[i].Add(new Piece{mat=mat,v=w.Select(q=>q-pp).ToArray(),n=ids.Select(k=>r.transform.TransformDirection(n[k]).normalized).ToArray(),uv=ids.Select(k=>uv[k]).ToArray()});}}}
            if(all.Any(a=>a.Count<300))throw new Exception("ART24 tree extraction incomplete: "+string.Join(",",all.Select(a=>a.Count)));return all;
        }
        static void Cabin(Geo geo,Mesh mesh,Material[] mats)
        {var v=mesh.vertices;var n=mesh.normals;var u=mesh.uv;for(int s=0;s<mesh.subMeshCount;s++){var m=mats[s];if(m.name=="WoodlandFloor"||m.name=="Real_Bark"||m.name.StartsWith("Canopy"))continue;var t=mesh.GetTriangles(s);for(int j=0;j<t.Length;j+=3){int[] ids={t[j],t[j+1],t[j+2]};geo.Add(m,ids.Select(i=>v[i]).ToArray(),ids.Select(i=>n[i]).ToArray(),ids.Select(i=>u[i]).ToArray());}}}
        static void Terrain(Geo g,Material mat,int count)
        {for(int z=0;z<count;z++)for(int x=0;x<count;x++){Vector3 P(int i,int j){float xx=(i/(float)count-.5f)*43,zz=(j/(float)count-.5f)*42;return new(xx,H(xx,zz),zz);}Vector2 U(Vector3 p)=>new(p.x/43+.5f,p.z/42+.5f);var a=P(x,z);var b=P(x,z+1);var c=P(x+1,z+1);var d=P(x+1,z);g.Add(mat,new[]{a,b,c},new[]{Vector3.up,Vector3.up,Vector3.up},new[]{U(a),U(b),U(c)});g.Add(mat,new[]{a,c,d},new[]{Vector3.up,Vector3.up,Vector3.up},new[]{U(a),U(c),U(d)});}}
        static void Rock(Geo g,Material mat,Vector3 p,float r,float h,int sides,float seed)
        {var c=p+Vector3.up*h;for(int j=0;j<sides;j++){float a=j*Mathf.PI*2/sides,b=(j+1)*Mathf.PI*2/sides;var x=new Vector3(Mathf.Cos(a)*r*(.77f+.23f*Mathf.Sin(seed+j*2)),0,Mathf.Sin(a)*r);var y=new Vector3(Mathf.Cos(b)*r*(.77f+.23f*Mathf.Sin(seed+(j+1)*2)),0,Mathf.Sin(b)*r);g.Tri(mat,p+x,c,p+y);}}
        public static void Build()
        {
            var trees=ReadTrees();var oldScene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART38/TFART38_Preview.unity");EditorSceneManager.SaveScene(oldScene,Root+"/TFART46_Preview.unity",true);var scene=EditorSceneManager.OpenScene(Root+"/TFART46_Preview.unity");
            var ctrl=UnityEngine.Object.FindFirstObjectByType<Art38DistrictPreview>();var old=ctrl.Parts.Single(p=>p.filter.transform.IsChildOf(ctrl.Districts[4]));
            var bark=M("Real_Bark");var leaves=M("Real_LeafCard");var green=M("Art24_MatureLeaves");var ochre=M("Art24_AutumnLeaves");var stone=Tint("WeatheredStone",M("Real_Ground"),new Color(.46f,.47f,.40f));var wood=Tint("ExposedWood",bark,new Color(.90f,.76f,.51f));
            var near=new Geo();var far=new Geo();
            var rng=new System.Random(4603);float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);var points=new List<Vector3>();
            for(int attempt=0;attempt<720&&points.Count<32;attempt++)
            {
                float x=R(-19.5f,19.5f),z=R(-19,19);if(RoadDist(x,z)<3.5f||Mathf.Abs(x-Trail(z))<2.5f||Vector2.Distance(new Vector2(x,z),new Vector2(1,-7))<5.4f||points.Any(o=>Vector2.Distance(new Vector2(o.x,o.z),new Vector2(x,z))<2.8f))continue;
                points.Add(new Vector3(x,H(x,z),z));
            }
            var ground=Landscape(M("WoodlandFloor"),points);Terrain(near,ground,18);Terrain(far,ground,7);Cabin(near,old.near,old.nearMats);Cabin(far,old.far,old.farMats);int counter=0;foreach(var p in points)
            {
                int type=counter++%3;float scale=R(.95f,1.32f),rot=R(0,360);var q=Quaternion.Euler(0,rot,0);
                // Keep original bark, selectively retain paired leaf-card triangles for less dense repeated copies.
                var src=trees[type];for(int j=0;j<src.Count;j++){var piece=src[j];bool trunk=piece.mat.name=="Real_Bark";if(counter<=6||(!trunk&&(j/2)%2==0))near.Add(piece.mat,piece.v.Select(v=>p+q*(v*scale)).ToArray(),piece.n.Select(v=>q*v).ToArray(),piece.uv);if(!trunk&&(j/2)%7==0)far.Add(piece.mat,piece.v.Select(v=>p+q*(v*scale)).ToArray(),piece.n.Select(v=>q*v).ToArray(),piece.uv);}
                float h=(type==0?3.15f:type==1?4.18f:4.68f)*scale;if(counter>6){var stem=p+Vector3.up*h*.52f;near.Tube(bark,p,stem,.13f*scale,.075f*scale,7);near.Tube(bark,stem,p+Vector3.up*h*.88f,.075f*scale,.022f*scale,6);for(int j=0;j<6;j++){float a=j*Mathf.PI/3+rot;near.Tube(bark,stem,stem+new Vector3(Mathf.Cos(a)*h*.22f,h*.23f,Mathf.Sin(a)*h*.22f),.046f*scale,.012f*scale,5);}}far.Tube(bark,p,p+Vector3.up*h*.78f,.12f*scale,.04f*scale,5);
            }
            // Irregular low shrubs and sparse grass/leaf cards around the trail edges and under canopy.
            for(int k=0;k<120;k++)
            {
                float z=R(-20,20),x=R(-20,20);if(k<60)x=Trail(z)+Mathf.Sign(R(-1,1))*R(1.5f,3.7f);if(RoadDist(x,z)<2.5f||Mathf.Abs(x)>21||Vector2.Distance(new Vector2(x,z),new Vector2(1,-7))<4.6f)continue;
                var p=new Vector3(x,H(x,z),z);float h=R(.12f,.50f);for(int j=0;j<3;j++){float a=R(0,6.28f);var r=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*R(.18f,.40f);near.Card(j==0?ochre:leaves,p+Vector3.up*h,r,Vector3.up*h);if(k%5==0&&j<2)far.Card(leaves,p+Vector3.up*h,r,Vector3.up*h);}
            }
            for(int i=0;i<17;i++){float z=R(-18,18),x=R(-18,18);if(RoadDist(x,z)<2.5f||Mathf.Abs(x-Trail(z))<2.0f||Vector2.Distance(new Vector2(x,z),new Vector2(1,-7))<5.1f)continue;var p=new Vector3(x,H(x,z),z);float rad=R(.25f,1.0f),h=R(.20f,.65f);Rock(near,stone,p,rad,h,7,i);Rock(far,stone,p,rad,h,5,i);}
            for(int i=0;i<6;i++){float z=-15+i*5.4f,x=Trail(z)+(i%2==0?-4.4f:4.4f);if(RoadDist(x,z)<3f||Vector2.Distance(new Vector2(x,z),new Vector2(1,-7))<5f)continue;var p=new Vector3(x,H(x,z)+.13f,z);var end=p+new Vector3(R(-1.8f,1.8f),.08f,R(1.2f,2.1f));near.Tube(bark,p,end,.20f,.13f,10);far.Tube(bark,p,end,.20f,.13f,5);var tangent=(end-p).normalized;var side=Vector3.Cross(tangent,Vector3.up).normalized;var up=Vector3.Cross(side,tangent);for(int j=0;j<8;j++){float a=j*Mathf.PI/4,b=(j+1)*Mathf.PI/4;near.Tri(wood,end,end+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*.13f,end+(side*Mathf.Cos(b)+up*Mathf.Sin(b))*.13f);}}
            var n=near.Finish("Forest46_Near");var f=far.Finish("Forest46_Far");AssetDatabase.CreateAsset(n,Root+"/Meshes/Forest46_Near.asset");AssetDatabase.CreateAsset(f,Root+"/Meshes/Forest46_Far.asset");
            var change=new GameObject("ART46 woodland presentation").AddComponent<Art46ForestPreview>();change.Configure(ctrl,old,n,f,near.Mats,far.Mats);change.Apply(false,false);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            File.WriteAllText("../Docs/Art/TFART46/geometry_metrics.txt",$"Extracted source tree triangles {string.Join(",",trees.Select(t=>t.Count))}; trees {points.Count}\nBaseline {old.near.triangles.Length/3}/{old.far.triangles.Length/3}; revised {near.Count}/{far.Count}; material slots {near.Mats.Length}/{far.Mats.Length}; one replaced renderer\n");
        }
        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene(Root+"/TFART46_Preview.unity");var c=UnityEngine.Object.FindFirstObjectByType<Camera>();c.aspect=16f/9;var district=UnityEngine.Object.FindFirstObjectByType<Art38DistrictPreview>();district.Begin();var fx=UnityEngine.Object.FindFirstObjectByType<Art46ForestPreview>();var folder="../Docs/Art/TFART46";
            var sun=GameObject.Find("Art directional").GetComponent<Light>();var fill=GameObject.Find("Art fill").GetComponent<Light>();
            foreach(bool revised in new[]{false,true}){fx.Frame(revised,false);Render(c,folder+(revised?"/RTS_After.png":"/RTS_Before.png"));var center=district.Districts[4].position+new Vector3(0,.7f,-2f);c.transform.position=center+new Vector3(16,19,-21);c.transform.LookAt(center);c.orthographicSize=13;Render(c,folder+(revised?"/Close_After.png":"/Close_Before.png"));}
            fx.Frame(true,true);Render(c,folder+"/RTS_Low.png");fx.Frame(true,false);sun.color=new Color(.61f,.74f,.97f);sun.intensity=1.18f;fill.color=new Color(.64f,.77f,1);fill.intensity=1.02f;RenderSettings.ambientSkyColor=new Color(.34f,.43f,.56f);RenderSettings.ambientEquatorColor=new Color(.25f,.32f,.42f);RenderSettings.ambientGroundColor=new Color(.18f,.23f,.29f);Render(c,folder+"/RTS_Dusk.png");district.Restore();
            Debug.Log("TFART46_RENDER_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera c,string p){var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,1920,1080),0,0);im.Apply();File.WriteAllBytes(p,im.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);}
    }
}
