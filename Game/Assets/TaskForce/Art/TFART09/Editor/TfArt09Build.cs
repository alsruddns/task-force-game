using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TaskForce.Art.EnvironmentPreview;

namespace TaskForce.Art.DistancePreview
{
    public static class TfArt09Build
    {
        const string Root="Assets/TaskForce/Art/TFART09";
        const string Report="../Docs/Art/TFART09";
        static Dictionary<Mesh,Mesh> cached=new();
        [Serializable] class Stat{public string name;public int nearVerts,farVerts,nearTris,farTris;public float clusterSize;}
        [Serializable] class Metrics{public Stat[] meshes;public int nearTriangles,farTriangles,nearVertices,farVertices;}
        static List<Stat> stats=new();
        [MenuItem("Task Force/Art/Build TF-ART-09 distance preview")]
        public static void Build()
        {
            Directory.CreateDirectory(Report);
            var source=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART08/TFART08_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(source,Root+"/TFART09_Preview.unity",true);
            var scene=EditorSceneManager.OpenScene(Root+"/TFART09_Preview.unity",OpenSceneMode.Single);
            var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
            var result=new Metrics();
            foreach(var actor in actors)
            {
                var parts=new List<DistanceMeshPreview.Part>();
                foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh=r.sharedMesh;if(!cached.TryGetValue(mesh,out var far)){far=Reduce(mesh);cached.Add(mesh,far);}
                    parts.Add(new DistanceMeshPreview.Part{renderer=r,nearMesh=mesh,farMesh=far});
                    if(r.enabled){result.nearTriangles+=mesh.triangles.Length/3;result.farTriangles+=far.triangles.Length/3;result.nearVertices+=mesh.vertexCount;result.farVertices+=far.vertexCount;}
                }
                actor.gameObject.AddComponent<DistanceMeshPreview>().Configure(parts.ToArray(),camera);
            }
            result.meshes=stats.ToArray();
            if(result.farTriangles>=result.nearTriangles*.85f)throw new Exception("Far mesh reduction insufficient");
            var bench=new GameObject("Art-only benchmark");bench.AddComponent<ArtPlayerBenchmark>().Configure(camera);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            File.WriteAllText(Report+"/lod_metrics.json",JsonUtility.ToJson(result,true));
            Debug.Log("TFART09_ALL_PASS "+JsonUtility.ToJson(result));
        }
        static Mesh Reduce(Mesh src)
        {
            var bounds=src.bounds;float cell=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)*.033f;
            if(cell<=0||src.vertexCount<100)return src;
            var v=src.vertices;var n=src.normals;var t=src.tangents;var uv=src.uv;var bw=src.boneWeights;
            var positions=new List<Vector3>();var norms=new List<Vector3>();var tangents=new List<Vector4>();var tex=new List<Vector2>();var weights=new List<BoneWeight>();
            var groups=new List<int[]>();
            // Preserve independent material boundaries; coarse grouping only for projected height <24px.
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var map=new Dictionary<(int,int,int,int,int,int,int),int>();var output=new List<int>();var faces=new HashSet<(int,int,int)>();
                int[] old=src.GetTriangles(sub);int[] remap=new int[v.Length];Array.Fill(remap,-1);
                for(int i=0;i<old.Length;i++)
                {
                    int k=old[i];if(remap[k]>=0)continue;
                    var p=(v[k]-bounds.min)/cell;var normal=n[k];var q=uv[k];
                    int direction=(normal.x>0?1:0)|(normal.y>0?2:0)|(normal.z>0?4:0);
                    var key=(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),Mathf.RoundToInt(p.z),bw[k].boneIndex0,direction,Mathf.FloorToInt(q.x*4),Mathf.FloorToInt(q.y*4));
                    if(!map.TryGetValue(key,out int index))
                    {
                        index=positions.Count;map.Add(key,index);positions.Add(v[k]);norms.Add(n[k]);if(t.Length==v.Length)tangents.Add(t[k]);tex.Add(uv[k]);weights.Add(bw[k]);
                    }
                    remap[k]=index;
                }
                for(int i=0;i<old.Length;i+=3)
                {
                    int a=remap[old[i]],b=remap[old[i+1]],c=remap[old[i+2]];
                    if(a==b||b==c||a==c)continue;
                    var sorted=new[]{a,b,c};Array.Sort(sorted);
                    if(!faces.Add((sorted[0],sorted[1],sorted[2])))continue;
                    output.Add(a);output.Add(b);output.Add(c);
                }
                // Never remove an entire cosmetic/material group.
                if(output.Count==0)return src;
                groups.Add(output.ToArray());
            }
            var mesh=new Mesh{indexFormat=positions.Count<65535?IndexFormat.UInt16:IndexFormat.UInt32};
            mesh.SetVertices(positions);mesh.SetNormals(norms);if(tangents.Count==positions.Count)mesh.SetTangents(tangents);
            mesh.SetUVs(0,tex);mesh.boneWeights=weights.ToArray();mesh.bindposes=src.bindposes;mesh.subMeshCount=groups.Count;
            for(int i=0;i<groups.Count;i++)mesh.SetTriangles(groups[i],i);mesh.bounds=src.bounds;
            int original=src.triangles.Length/3,reduced=mesh.triangles.Length/3;
            // Keep existing geometry if the reduction does not justify the extra asset.
            if(reduced>=original*.85f){UnityEngine.Object.DestroyImmediate(mesh);return src;}
            string name=src.name+"_Far";var path=Root+"/Meshes/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);mesh.name=name;
            if(existing!=null){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
            else AssetDatabase.CreateAsset(mesh,path);
            stats.Add(new Stat{name=src.name,nearVerts=src.vertexCount,farVerts=mesh.vertexCount,nearTris=original,farTris=reduced,clusterSize=cell});
            return mesh;
        }
        public static void BuildPlayer()
        {
            var output="../Builds/TFART09/ArtPreview.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            bool oldTiming=PlayerSettings.enableFrameTimingStats; BuildReport result; try{PlayerSettings.enableFrameTimingStats=true;result=BuildPipeline.BuildPlayer(new[]{Root+"/TFART09_Preview.unity"},output,BuildTarget.StandaloneWindows64,BuildOptions.None);}finally{PlayerSettings.enableFrameTimingStats=oldTiming;AssetDatabase.SaveAssets();}
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Art player build failed "+result.summary.result);
            Debug.Log("TFART09_PLAYER_BUILT "+result.summary.totalSize);
        }
    }
}
