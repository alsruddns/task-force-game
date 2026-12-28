using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using TaskForce.Art.LightingPreview;

namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt59Build
    {
        const string Root="Assets/TaskForce/Art/TFART59", Source="Assets/TaskForce/Art/TFART53/TFART53_Preview.unity";
        [Serializable] sealed class Budget
        {
            public int renderers,triangles,submeshes,materialCount;
            public long textureRuntimeBytes;
        }
        [Serializable] sealed class Role
        {
            public string source,replacement;
            public int slots,triangles;
        }
        [Serializable] sealed class Metrics
        {
            public Budget standardBefore,standardAfter,lowBefore,lowAfter;
            public Role[] roles;
            public int changedRenderers,newTextures;
            public long newTextureRuntimeBytes;
        }
        static Budget Count(MeshRenderer[] renderers,Material[][] arrays)
        {
            var mats=arrays.SelectMany(a=>a).Where(m=>m!=null).Distinct().ToArray();
            var textures=mats.SelectMany(m=>m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t=>t!=null).Distinct();
            return new Budget{renderers=renderers.Length,triangles=renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),submeshes=renderers.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount),materialCount=mats.Length,textureRuntimeBytes=textures.Sum(t=>Profiler.GetRuntimeMemorySizeLong(t))};
        }
        static Material Original(string role,string tex,Color color,float scale,float gloss,float bump)
        {
            foreach(var suffix in new[]{"Albedo","Normal"}){
                var path=Root+"/Textures/"+tex+"_"+suffix+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=suffix=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=suffix!="Normal";importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.wrapMode=TextureWrapMode.Repeat;
                importer.anisoLevel=4;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
            var pathMat=Root+"/Materials/Art59_"+role+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(pathMat);
            if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,pathMat);}
            mat.name="Art59_"+role;mat.SetColor("_BaseColor",color);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+tex+"_Albedo.png"));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+tex+"_Normal.png"));mat.SetTextureScale("_BaseMap",Vector2.one*scale);mat.SetTextureScale("_BumpMap",Vector2.one*scale);
            mat.SetFloat("_Smoothness",gloss);mat.SetFloat("_Metallic",0);mat.SetFloat("_BumpScale",bump);mat.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(mat);return mat;
        }
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene(Source);EditorSceneManager.SaveScene(scene,Root+"/TFART59_Preview.unity",true);scene=EditorSceneManager.OpenScene(Root+"/TFART59_Preview.unity");
            var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var env=GameObject.Find("Map01_EnvironmentModules");
            var renderers=env.GetComponentsInChildren<MeshRenderer>();var patches=renderers.Select(r=>look.Patches.Single(p=>p.renderer==r)).ToArray();
            var met=new Metrics{standardBefore=Count(renderers,patches.Select(p=>p.revised).ToArray()),lowBefore=Count(renderers,patches.Select(p=>p.original).ToArray())};
            var replacement=new Dictionary<string,Material>{
                {"Art23_Asphalt",Original("Road","Road",new Color(.40f,.43f,.44f),.045f,.16f,.45f)},
                {"Art23_Paving",Original("Paving","Paving",new Color(.50f,.48f,.44f),.09f,.14f,.57f)},
                {"Art23_RoadRepair",Original("RoadPatch","Road",new Color(.35f,.37f,.37f),.045f,.14f,.38f)},
                {"Art12_PavementRepair",Original("Concrete","Concrete",new Color(.49f,.49f,.47f),.333333f,.13f,.40f)}
            };
            var role=replacement.ToDictionary(p=>p.Key,p=>new Role{source=p.Key,replacement=p.Value.name});
            // Only standard/revised material references are replaced. Every original/cheap slot,
            // mesh, transform, index, object, and collider remains the exact prior asset.
            foreach(var patch in patches){
                var mesh=patch.renderer.GetComponent<MeshFilter>().sharedMesh;bool modified=false;
                for(int i=0;i<patch.original.Length;i++){
                    var old=patch.original[i];if(old==null||!replacement.TryGetValue(old.name,out var material))continue;
                    patch.revised[i]=material;var r=role[old.name];r.slots++;r.triangles+=(int)mesh.GetIndexCount(i)/3;modified=true;
                }
                if(modified)met.changedRenderers++;
            }
            met.roles=role.Values.ToArray();met.standardAfter=Count(renderers,patches.Select(p=>p.revised).ToArray());met.lowAfter=Count(renderers,patches.Select(p=>p.original).ToArray());
            var newTextures=replacement.Values.SelectMany(m=>new[]{m.GetTexture("_BaseMap"),m.GetTexture("_BumpMap")}).Distinct().ToArray();met.newTextures=newTextures.Length;met.newTextureRuntimeBytes=newTextures.Sum(t=>Profiler.GetRuntimeMemorySizeLong(t));
            if(met.standardBefore.renderers!=44||met.standardBefore.triangles!=72483||met.standardBefore.submeshes!=met.standardAfter.submeshes||met.standardBefore.triangles!=met.standardAfter.triangles||met.lowBefore.materialCount!=met.lowAfter.materialCount||met.standardAfter.materialCount>met.standardBefore.materialCount+1||met.roles.Any(r=>r.slots==0))throw new Exception("ART59 budget/role mismatch "+JsonUtility.ToJson(met));
            EditorUtility.SetDirty(look);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText("../Docs/Art/TFART59/material_metrics.json",JsonUtility.ToJson(met,true));Debug.Log("ART59_BUILD_PASS "+JsonUtility.ToJson(met));
        }
    }
}
