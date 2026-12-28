using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt52Build
    {
        const string Root="Assets/TaskForce/Art/TFART52",Report="../Docs/Art/TFART52";
        [Serializable] class Metrics{public int renderersBefore,renderersAfter,trianglesBefore,trianglesAfter,submeshesBefore,submeshesAfter,materialsBefore,materialsAfter,roofTriangles,wallTriangles,windows,addedTriangles,actors;}
        static void Count(GameObject env,out int r,out int tri,out int sub,out int mats)
        {var a=env.GetComponentsInChildren<MeshRenderer>();r=a.Length;tri=a.Sum(v=>v.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);sub=a.Sum(v=>v.GetComponent<MeshFilter>().sharedMesh.subMeshCount);mats=a.SelectMany(v=>v.sharedMaterials).Distinct().Count();}
        static Material Surface(string name,string albedo,string normal,Color tint,float smooth,float bump)
        {
            foreach(string map in new[]{albedo,normal}.Where(x=>x!=null))
            {
                var imp=(TextureImporter)AssetImporter.GetAtPath(Root+"/Textures/"+map+".png");
                imp.textureType=map==normal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=map!=normal;imp.mipmapEnabled=true;imp.maxTextureSize=1024;imp.filterMode=FilterMode.Trilinear;imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.wrapMode=name=="Window"?TextureWrapMode.Clamp:TextureWrapMode.Repeat;imp.SaveAndReimport();
            }
            string path=Root+"/Materials/Art52_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.name="Art52_"+name;m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+albedo+".png"));m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Cull",2);
            if(normal!=null){m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+normal+".png"));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",bump);}
            EditorUtility.SetDirty(m);return m;
        }
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART51/TFART51_Preview.unity");EditorSceneManager.SaveScene(scene,Root+"/TFART52_Preview.unity",true);scene=EditorSceneManager.OpenScene(Root+"/TFART52_Preview.unity");
            var env=GameObject.Find("Map01_EnvironmentModules");var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var metric=new Metrics();Count(env,out metric.renderersBefore,out metric.trianglesBefore,out metric.submeshesBefore,out metric.materialsBefore);
            var wall=Surface("Masonry","Masonry_Albedo","Masonry_Normal",new Color(.79f,.79f,.75f),.20f,.38f);
            var roof=Surface("Roof","Roof_Albedo","Roof_Normal",new Color(.71f,.75f,.72f),.21f,.60f);
            var window=Surface("Window","Window_Atlas",null,new Color(.95f,.99f,1f),.34f,0);
            var trim=look.Patches.SelectMany(p=>p.original).First(m=>m!=null&&m.name=="Art30_WeatheredTeal");var frame=look.Patches.SelectMany(p=>p.original).First(m=>m!=null&&m.name=="Real_Frame");
            var extras=new Dictionary<string,Dictionary<Material,Geo>>();
            string Cell(Vector3 p)=>p.z<12f?"1_0":"1_1";
            Geo G(Vector3 p,Material m){var cell=Cell(p);if(!extras.TryGetValue(cell,out var set)){set=new Dictionary<Material,Geo>();extras.Add(cell,set);}if(!set.TryGetValue(m,out var g)){g=new Geo();set.Add(m,g);}return g;}
            void Box(Vector3 p,Vector3 size,Material m)=>G(p,m).Box(p,size);
            void Wing(float cx,float cz,float w,float d,int floors,bool annex)
            {
                float height=floors*2.72f+.50f;float front=cz-d/2,left=cx-w/2,right=cx+w/2,back=cz+d/2;
                int nx=Mathf.Max(2,Mathf.RoundToInt(w/1.85f)),nz=Mathf.Max(3,Mathf.RoundToInt(d/1.85f));
                // Exact existing facade register; no footprint, clearance, structure, collision or path edit.
                for(int side=0;side<4;side++)
                {
                    bool xAxis=side<2;float len=xAxis?w:d,axis=side==0?front:side==1?back:side==2?left:right;
                    float outward=side==0||side==2?-1:1,step=len/(xAxis?nx:nz),start=(xAxis?cx:cz)-len/2;
                    Vector3 N=xAxis?Vector3.forward*outward:Vector3.right*outward;
                    Vector3 U=xAxis?Vector3.right:Vector3.forward;
                    Vector3 P(float a,float y,float protrude)=>xAxis?new Vector3(a,y,axis+outward*protrude):new Vector3(axis+outward*protrude,y,a);
                    Vector3 Size(float width,float h,float depth)=>xAxis?new Vector3(width,h,depth):new Vector3(depth,h,width);
                    for(int f=0;f<floors;f++)for(int j=0;j<(xAxis?nx:nz);j++){
                        float a=start+(j+.5f)*step,yy=.5f+2.72f*f,ww=step*.68f;
                        bool door=annex&&side==0&&f==0&&j==(xAxis?nx:nz)/2;if(door)continue;
                        // Opaque printed interior hint placed behind existing cross mullion/wood covers.
                        int variant=(j*3+f*5+side*2+(annex?1:0))%8;Vector3 p=P(a,yy+1.48f,.008f);
                        float ux=(variant%4*128+7)/512f,uy=1-(variant/4*128+121)/256f,uw=114/512f,uh=114/256f;
                        G(p,window).Quad(p-U*ww*.5f-Vector3.up*.50f,p+U*ww*.5f-Vector3.up*.50f,p+U*ww*.5f+Vector3.up*.50f,p-U*ww*.5f+Vector3.up*.50f,N,new[]{new Vector2(ux,uy),new Vector2(ux+uw,uy),new Vector2(ux+uw,uy+uh),new Vector2(ux,uy+uh)});
                        foreach(float offset in new[]{-.5f,.5f})Box(P(a+ww*offset,yy+1.48f,.025f),Size(.055f,1.03f,.09f),frame);
                        // Shallow projecting sill lip, original nonfunctional visual trim with natural contact shadow.
                        Box(P(a,yy+.987f,.176f),Size(ww+.17f,.052f,.084f),trim);
                        metric.windows++;
                    }
                }
                // restrained raised seam strips on already-existing opaque roof surface.
                int strips=annex?5:14;
                for(int i=1;i<strips;i++)Box(new Vector3(cx-w*.5f+w*i/strips,height+.174f,cz),new Vector3(.058f,.018f,d-.18f),roof);
                // Original trim around existing roof vent base, no functional roof system.
                Box(new Vector3(cx+.5f,height+.18f,cz+.48f),new Vector3(1.50f,.046f,1.35f),trim);
            }
            Wing(24.35f,17.05f,8.0f,7.9f,3,false);Wing(18.90f,16.80f,2.9f,7.4f,2,true);
            // Adjacent entrance: nonfunctional glazed foyer hints on existing geometry, leave exact doorway/mullions.
            for(int k=0;k<3;k++)
            {
                var p=new Vector3(20.05f+k*1.18f,1.17f,12.952f);int i=5+k;float u=(i%4*128+7)/512f,v=1-(i/4*128+121)/256f;
                G(p,window).Quad(p+new Vector3(-.49f,-.95f,0),p+new Vector3(.49f,-.95f,0),p+new Vector3(.49f,.95f,0),p+new Vector3(-.49f,.95f,0),Vector3.back,new[]{new Vector2(u,v),new Vector2(u+114/512f,v),new Vector2(u+114/512f,v+114/256f),new Vector2(u,v+114/256f)});
            }
            var dirt=look.Patches.SelectMany(p=>p.original).First(m=>m!=null&&m.name=="Art23_EdgeDirt");
            // Existing raised sidewalk only. Small irregular damp/soil marks around the original planters.
            foreach(var q in new[]{new Vector3(17.48f,.128f,11.42f),new Vector3(24.9f,.128f,11.47f),new Vector3(27.42f,.128f,11.48f),new Vector3(26.7f,.128f,10.8f),new Vector3(20.12f,.128f,10.1f)})
                G(q,dirt).Patch(q,.61f,.27f);
            foreach(string cell in new[]{"1_0","1_1"})
            {
                var renderer=env.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Batch_"+cell);var patch=look.Patches.Single(p=>p.renderer==renderer);
                var old=renderer.GetComponent<MeshFilter>().sharedMesh;var temp=new List<Mesh>();var group=new Dictionary<Material,List<CombineInstance>>();var materialPairs=patch.original.Select((m,i)=>(m,rev:patch.revised[i])).GroupBy(x=>x.m).ToDictionary(g=>g.Key,g=>g.First().rev);
                void Add(Material mat,Mesh mesh,int sub,Matrix4x4 matrix){if(!group.TryGetValue(mat,out var list)){list=new List<CombineInstance>();group.Add(mat,list);}list.Add(new CombineInstance{mesh=mesh,subMeshIndex=sub,transform=matrix});}
                var modified=UnityEngine.Object.Instantiate(old);temp.Add(modified);var vertices=old.vertices;var replacement=new List<(Material mat,Mesh mesh)>();
                for(int sub=0;sub<old.subMeshCount;sub++)
                {
                    var mat=patch.original[sub];bool isRoof=mat.name=="Art12_Roof",isWall=mat.name=="Art30_ClinicPlaster";
                    if(!isRoof&&!isWall)continue;
                    var indices=old.GetTriangles(sub);var keep=new List<int>();var chosen=new List<int>();
                    for(int j=0;j<indices.Length;j+=3){var p=renderer.transform.TransformPoint((vertices[indices[j]]+vertices[indices[j+1]]+vertices[indices[j+2]])/3);
                        bool select=p.x>16.8f&&p.x<29.15f&&p.z>11.0f&&p.z<21.2f&&p.y>2.70f;
                        if(isWall)select=p.x>16.8f&&p.x<29.15f&&p.z>12.35f&&p.z<21.25f&&p.y>.15f;
                        (select?chosen:keep).AddRange(new[]{indices[j],indices[j+1],indices[j+2]});}
                    if(chosen.Count==0)continue;
                    modified.SetTriangles(keep,sub,false);
                    var mesh=UnityEngine.Object.Instantiate(old);mesh.subMeshCount=1;mesh.SetTriangles(chosen,0,false);
                    var uv=old.uv;var normals=old.normals;foreach(int index in chosen.Distinct()){
                        var p=renderer.transform.TransformPoint(vertices[index]);var n=renderer.transform.TransformDirection(normals[index]);
                        uv[index]=isRoof?new Vector2(p.x,p.z)/7f:Mathf.Abs(n.y)>.7f?new Vector2(p.x,p.z)/10f:Mathf.Abs(n.x)>.7f?new Vector2(p.z,p.y)/10f:new Vector2(p.x,p.y)/10f;
                    }
                    mesh.uv=uv;mesh.RecalculateTangents();mesh.RecalculateBounds();temp.Add(mesh);
                    replacement.Add((isRoof?roof:wall,mesh));if(isRoof)metric.roofTriangles+=chosen.Count/3;else metric.wallTriangles+=chosen.Count/3;
                }
                for(int i=0;i<modified.subMeshCount;i++)if(modified.GetIndexCount(i)>0)Add(patch.original[i],modified,i,Matrix4x4.identity);
                foreach(var p in replacement)Add(p.mat,p.mesh,0,Matrix4x4.identity);
                if(extras.TryGetValue(cell,out var ex))foreach(var entry in ex){var m=entry.Value.Finish();temp.Add(m);Add(entry.Key,m,0,renderer.transform.worldToLocalMatrix);metric.addedTriangles+=m.triangles.Length/3;}
                var mergedSub=new List<Mesh>();foreach(var p in group){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(p.Value.ToArray(),true,true);mergedSub.Add(m);}
                var merged=new Mesh{indexFormat=IndexFormat.UInt32,name="Art52_Detail_"+cell};merged.CombineMeshes(mergedSub.Select(x=>new CombineInstance{mesh=x,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),false,false);merged.RecalculateBounds();
                var path=Root+"/Meshes/"+merged.name+".asset";var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(asset==null){AssetDatabase.CreateAsset(merged,path);asset=merged;}else{EditorUtility.CopySerialized(merged,asset);UnityEngine.Object.DestroyImmediate(merged);}
                renderer.GetComponent<MeshFilter>().sharedMesh=asset;renderer.sharedMaterials=group.Keys.ToArray();patch.original=group.Keys.ToArray();patch.revised=group.Keys.Select(m=>materialPairs.TryGetValue(m,out var rev)?rev:m).ToArray();
                foreach(var m in temp.Concat(mergedSub))UnityEngine.Object.DestroyImmediate(m);
            }
            EditorUtility.SetDirty(look);metric.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;Count(env,out metric.renderersAfter,out metric.trianglesAfter,out metric.submeshesAfter,out metric.materialsAfter);
            if(metric.renderersAfter!=44||metric.actors!=8||metric.trianglesAfter>metric.trianglesBefore*1.07f||metric.windows<60||metric.wallTriangles<80||metric.roofTriangles<50)throw new Exception("ART52 geometry budget "+JsonUtility.ToJson(metric));
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/geometry_metrics.json",JsonUtility.ToJson(metric,true));Debug.Log("ART52_BUILD_PASS "+JsonUtility.ToJson(metric));
        }
        sealed class Geo
        {
            readonly List<Vector3> v=new(),n=new();readonly List<Vector2> uv=new();readonly List<int> t=new();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal,Vector2[] map=null)
            {var p=new[]{a,b,c,d};var q=map??new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0){(p[1],p[3])=(p[3],p[1]);(q[1],q[3])=(q[3],q[1]);}int k=v.Count;v.AddRange(p);n.AddRange(Enumerable.Repeat(normal.normalized,4));uv.AddRange(q);t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
            public void Box(Vector3 p,Vector3 size)
            {var h=size*.5f;Vector3 P(float x,float y,float z)=>p+Vector3.Scale(h,new Vector3(x,y,z));
                Quad(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),Vector3.back);
                Quad(P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1),Vector3.forward);
                Quad(P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1),Vector3.left);
                Quad(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),Vector3.right);
                Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),Vector3.up);
                Quad(P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),P(-1,-1,1),Vector3.down);}
            public void Patch(Vector3 p,float w,float d)
            {int k=v.Count;v.Add(p);n.Add(Vector3.up);uv.Add(new Vector2(p.x,p.z)*.65f);for(int i=0;i<8;i++){float a=-i*Mathf.PI/4,rr=.82f+.18f*Mathf.Sin(i*2.77f+p.x);var q=p+new Vector3(Mathf.Cos(a)*w*.5f*rr,0,Mathf.Sin(a)*d*.5f*rr);v.Add(q);n.Add(Vector3.up);uv.Add(new Vector2(q.x,q.z)*.65f);}
             for(int i=0;i<8;i++)t.AddRange(new[]{k,k+1+i,k+1+(i+1)%8});}
            public Mesh Finish(){var m=new Mesh{indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetNormals(n);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateTangents();m.RecalculateBounds();return m;}
        }
    }
}
