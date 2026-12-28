using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TaskForce.Art.EnvironmentPreview;

namespace TaskForce.Art.OptimizationPreview
{
    public static class TfArt08Build
    {
        const string Root="Assets/TaskForce/Art/TFART08";
        const string Report="../Docs/Art/TFART08";
        static void Check(bool condition,string issue){if(!condition)throw new Exception("TFART08: "+issue);}
        static Mesh SaveMesh(Mesh mesh,string name)
        {
            string path=Root+"/Meshes/"+name+".asset"; mesh.name=name;
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old!=null){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        [Serializable] class Count {public int staticRenderers,staticSubmeshes,staticTriangles,visibleSkins,visibleSkinSubmeshes,visibleSkinTriangles,totalSkins;}
        [Serializable] class Pair { public Count before,after;public float maxBindPoseDifference,maxAnimatedVertexDifference; }
        static Count Measure()
        {
            var c=new Count();
            foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if(r is SkinnedMeshRenderer s){c.totalSkins++;if(!s.enabled)continue;c.visibleSkins++;c.visibleSkinSubmeshes+=s.sharedMesh.subMeshCount;c.visibleSkinTriangles+=s.sharedMesh.triangles.Length/3;}
                else if(r is MeshRenderer && r.enabled){var m=r.GetComponent<MeshFilter>().sharedMesh;c.staticRenderers++;c.staticSubmeshes+=m.subMeshCount;c.staticTriangles+=m.triangles.Length/3;}
            }
            return c;
        }
        [MenuItem("Task Force/Art/Build TF-ART-08 optimization preview")]
        public static void Build()
        {
            Directory.CreateDirectory(Report);var source=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART07/TFART07_Preview.unity",OpenSceneMode.Single);
            var stats=new Pair{before=Measure()};
            Check(EditorSceneManager.SaveScene(source,Root+"/TFART08_Preview.unity",true),"copy failed");
            var scene=EditorSceneManager.OpenScene(Root+"/TFART08_Preview.unity",OpenSceneMode.Single);
            foreach(var actor in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
            {
                var unit=actor.gameObject;
                if(PrefabUtility.IsPartOfPrefabInstance(unit))PrefabUtility.UnpackPrefabInstance(unit,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                var skins=unit.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var groups=skins.Where(s=>!s.name.StartsWith("Face_")).GroupBy(s=>s.name.Split('_')[0]).ToArray();
                foreach(var group in groups)
                {
                    var pieces=group.ToArray();if(pieces.Length<2)continue;
                    var anchor=pieces[0];var result=MergeSkin(unit,pieces,group.Key,ref stats.maxBindPoseDifference);
                    // Check the original and combined actual deformed vertices in each clip before removing source renderers.
                    foreach(var clip in unit.GetComponent<Animator>().runtimeAnimatorController.animationClips)
                    {
                        clip.SampleAnimation(unit,clip.length*.31f);
                        var baked=new Mesh();result.BakeMesh(baked);
                        var verts=baked.vertices;int offset=0;
                        foreach(var original in pieces)
                        {
                            var sample=new Mesh();original.BakeMesh(sample);
                            var matrix=result.transform.worldToLocalMatrix*original.transform.localToWorldMatrix;
                            foreach(var v in sample.vertices)
                            {
                                // BakeMesh vertices already include source/Dest scale consistently when applyScale=false.
                                var delta=(matrix.MultiplyPoint3x4(v)-verts[offset++]).magnitude;
                                stats.maxAnimatedVertexDifference=Mathf.Max(stats.maxAnimatedVertexDifference,delta);
                            }
                            UnityEngine.Object.DestroyImmediate(sample);
                        }
                        UnityEngine.Object.DestroyImmediate(baked);
                    }
                    foreach(var original in pieces)UnityEngine.Object.DestroyImmediate(original);
                }
                var idle=unit.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle");idle.SampleAnimation(unit,0);
            }
            MergeEnvironment();
            stats.after=Measure();
            Check(stats.before.visibleSkinTriangles==stats.after.visibleSkinTriangles && stats.before.staticTriangles==stats.after.staticTriangles,"triangle mismatch");
            Check(stats.after.visibleSkins<stats.before.visibleSkins*.4f,"insufficient skin consolidation");
            Check(stats.maxAnimatedVertexDifference<.01f,"deformed skin comparison exceeded 1cm in local mesh coordinates: "+stats.maxAnimatedVertexDifference);
            File.WriteAllText(Report+"/optimization_metrics.json",JsonUtility.ToJson(stats,true));Debug.Log("TFART08_COUNTS "+JsonUtility.ToJson(stats));
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("TFART08_ALL_PASS");
        }
        static SkinnedMeshRenderer MergeSkin(GameObject unit,SkinnedMeshRenderer[] pieces,string group,ref float bindDifference)
        {
            var first=pieces[0];var go=new GameObject(group+"_Combined");go.transform.SetParent(first.transform.parent,false);
            go.transform.localPosition=first.transform.localPosition;go.transform.localRotation=first.transform.localRotation;go.transform.localScale=first.transform.localScale;
            var dest=go.AddComponent<SkinnedMeshRenderer>();
            var bones=new List<Transform>();var binds=new List<Matrix4x4>();var vertices=new List<Vector3>();var normals=new List<Vector3>();var tangents=new List<Vector4>();var uv=new List<Vector2>();var weights=new List<BoneWeight>();
            var materials=new List<Material>();var indices=new List<List<int>>();
            foreach(var src in pieces)
            {
                var mesh=src.sharedMesh;var matrix=dest.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
                var remap=new int[src.bones.Length];
                for(int i=0;i<remap.Length;i++)
                {
                    var bone=src.bones[i];var bind=mesh.bindposes[i]*matrix.inverse;
                    int found=bones.IndexOf(bone);
                    if(found<0){found=bones.Count;bones.Add(bone);binds.Add(bind);}
                    else for(int k=0;k<16;k++)bindDifference=Mathf.Max(bindDifference,Mathf.Abs(binds[found][k]-bind[k]));
                    remap[i]=found;
                }
                int start=vertices.Count;
                foreach(var v in mesh.vertices)vertices.Add(matrix.MultiplyPoint3x4(v));
                foreach(var n in mesh.normals)normals.Add(normalMatrix.MultiplyVector(n).normalized);
                foreach(var t in mesh.tangents){var v=matrix.MultiplyVector(new Vector3(t.x,t.y,t.z)).normalized;tangents.Add(new Vector4(v.x,v.y,v.z,t.w));}
                uv.AddRange(mesh.uv);
                foreach(var w0 in mesh.boneWeights){var w=w0;w.boneIndex0=remap[w0.boneIndex0];w.boneIndex1=remap[w0.boneIndex1];w.boneIndex2=remap[w0.boneIndex2];w.boneIndex3=remap[w0.boneIndex3];weights.Add(w);}
                for(int i=0;i<mesh.subMeshCount;i++)
                {
                    var material=src.sharedMaterials[i];int mi=materials.IndexOf(material);
                    if(mi<0){mi=materials.Count;materials.Add(material);indices.Add(new List<int>());}
                    indices[mi].AddRange(mesh.GetIndices(i).Select(x=>x+start));
                }
            }
            Check(bindDifference<.001f,"incompatible bind pose "+group+" "+bindDifference);
            var merged=new Mesh{indexFormat=IndexFormat.UInt32};merged.SetVertices(vertices);merged.SetNormals(normals);
            if(tangents.Count==vertices.Count)merged.SetTangents(tangents);
            if(uv.Count==vertices.Count)merged.SetUVs(0,uv);
            merged.boneWeights=weights.ToArray();merged.bindposes=binds.ToArray();merged.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++)merged.SetTriangles(indices[i],i);
            merged.RecalculateBounds();
            string tag=unit.name.StartsWith("Operator")?"Operator":"Infected";
            dest.sharedMesh=SaveMesh(merged,tag+"_"+group);dest.sharedMaterials=materials.ToArray();dest.bones=bones.ToArray();dest.rootBone=first.rootBone;
            var bounds=dest.sharedMesh.bounds; foreach(var src in pieces){var m=dest.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;var b=src.localBounds;for(int i=0;i<8;i++)bounds.Encapsulate(m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));} dest.localBounds=bounds;dest.updateWhenOffscreen=first.updateWhenOffscreen;dest.shadowCastingMode=first.shadowCastingMode;dest.receiveShadows=first.receiveShadows;dest.enabled=first.enabled;
            return dest;
        }
        static void MergeEnvironment()
        {
            var env=GameObject.Find("Map01_EnvironmentModules");Check(env!=null,"environment missing");
            var renderers=env.GetComponentsInChildren<MeshRenderer>(true);
            var chunks=new Dictionary<string,Dictionary<Material,List<CombineInstance>>>();
            foreach(var r in renderers)
            {
                var mesh=r.GetComponent<MeshFilter>().sharedMesh;var center=r.bounds.center;
                var cell=r.bounds.size.magnitude>25?r.name:$"{Mathf.FloorToInt(center.x/12)}_{Mathf.FloorToInt(center.z/12)}";
                if(!chunks.TryGetValue(cell,out var surfaces)){surfaces=new Dictionary<Material,List<CombineInstance>>();chunks.Add(cell,surfaces);}
                for(int i=0;i<mesh.subMeshCount;i++)
                {
                    var mat=r.sharedMaterials[i];
                    if(!surfaces.TryGetValue(mat,out var list)){list=new List<CombineInstance>();surfaces.Add(mat,list);}
                    list.Add(new CombineInstance{mesh=mesh,subMeshIndex=i,transform=env.transform.worldToLocalMatrix*r.localToWorldMatrix});
                }
            }
            // One renderer per spatial cell, one submesh per exact material, no raster/triangle changes.
            var used=new HashSet<string>();
            foreach(var pair in chunks)
            {
                var interim=new List<Mesh>();
                foreach(var surface in pair.Value)
                {
                    var m=new Mesh{indexFormat=IndexFormat.UInt32};m.CombineMeshes(surface.Value.ToArray(),true,true);interim.Add(m);
                }
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(interim.Select(m=>new CombineInstance{mesh=m,subMeshIndex=0,transform=Matrix4x4.identity}).ToArray(),false,false);mesh.RecalculateBounds();
                var go=new GameObject("Batch_"+pair.Key);go.transform.SetParent(env.transform,false);
                string label="Env_Cell_"+pair.Key;used.Add(label);
                go.AddComponent<MeshFilter>().sharedMesh=SaveMesh(mesh,label);go.AddComponent<MeshRenderer>().sharedMaterials=pair.Value.Keys.ToArray();
                foreach(var m in interim)UnityEngine.Object.DestroyImmediate(m);
            }
            foreach(string guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))
            {
                var path=AssetDatabase.GUIDToAssetPath(guid);var stem=Path.GetFileNameWithoutExtension(path);
                if(stem.StartsWith("Env_")&&!used.Contains(stem))AssetDatabase.DeleteAsset(path);
            }
            foreach(var r in renderers)UnityEngine.Object.DestroyImmediate(r);
        }
    }
}
