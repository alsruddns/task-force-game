using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using TaskForce.Art.DistancePreview;

namespace TaskForce.Art.SlicePreview
{
    public static class BuildCloth60
    {
        const string Root="Assets/TaskForce/Art/TFART60";
        [Serializable] sealed class ActorBudget
        {
            public string actor;
            public int bones,nearTriangles,farTriangles,visibleSkins,nearSubmeshes,farSubmeshes,materialsBefore,materialsAfter,changedSlots;
            public long textureBytesBefore,textureBytesAfter;
        }
        [Serializable] sealed class Metrics{public ActorBudget[] actors;public int environmentRenderers,environmentTriangles,newMaterials,newTextures;public long newTextureBytes;}
        static Texture2D Map(string role,string suffix)
        {
            var path=Root+"/Textures/"+role+"_"+suffix+".png";var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=suffix=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
            imp.sRGBTexture=suffix!="Normal";imp.mipmapEnabled=true;imp.filterMode=FilterMode.Trilinear;imp.wrapMode=TextureWrapMode.Repeat;imp.maxTextureSize=1024;imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.anisoLevel=2;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static Material Replace(Material prior,Texture2D albedo,Texture2D normal)
        {
            string name="Art60_"+prior.name;var path=Root+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(prior);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(prior);
            m.name=name;m.SetTexture("_BaseMap",albedo);m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",.82f);m.SetFloat("_Smoothness",.20f);m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);return m;
        }
        static long TextureSize(IEnumerable<Material> materials)=>materials.SelectMany(m=>m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t=>t!=null).Distinct().Sum(t=>Profiler.GetRuntimeMemorySizeLong(t));
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART59/TFART59_Preview.unity");EditorSceneManager.SaveScene(scene,Root+"/TFART60_Preview.unity",true);scene=EditorSceneManager.OpenScene(Root+"/TFART60_Preview.unity");
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();var metrics=new Metrics{environmentRenderers=env.Length,environmentTriangles=env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)};
            var jacketA=Map("Jacket","Albedo");var jacketN=Map("Jacket","Normal");var trouserA=Map("Trousers","Albedo");var trouserN=Map("Trousers","Normal");
            var panelA=Map("Panel","Albedo");var panelN=Map("Panel","Normal");var newMaps=new[]{jacketA,jacketN,trouserA,trouserN,panelA,panelN};var newMats=new Dictionary<Material,Material>();var budgets=new List<ActorBudget>();
            foreach(string name in new[]{"Claire26","Raven35"}){
                var g=GameObject.Find(name);var lod=g.GetComponent<DistanceMeshPreview>();var parts=lod.Parts.Where(p=>p.renderer.enabled&&p.renderer.gameObject.activeInHierarchy).ToArray();var main=parts.Single(p=>p.renderer.name=="Base_Combined");var old=parts.SelectMany(p=>p.renderer.sharedMaterials).Distinct().ToArray();var prior=main.renderer.sharedMaterials;
                var b=new ActorBudget{actor=name,bones=main.renderer.bones.Length,nearTriangles=parts.Sum(p=>p.nearMesh.triangles.Length/3),farTriangles=parts.Sum(p=>p.farMesh.triangles.Length/3),visibleSkins=parts.Length,nearSubmeshes=parts.Sum(p=>p.nearMesh.subMeshCount),farSubmeshes=parts.Sum(p=>p.farMesh.subMeshCount),materialsBefore=old.Length,textureBytesBefore=TextureSize(old)};
                foreach(var part in parts){ prior=part.renderer.sharedMaterials;var newArray=(Material[])prior.Clone();
                for(int i=0;i<prior.Length;i++){
                    var m=prior[i];bool jacket=name=="Claire26"?m.name=="Art25_Jacket":new[]{"Raven_Jacket","Raven_CutPanel","Raven_Sleeve"}.Contains(m.name);
                    bool pants=m.name==(name=="Claire26"?"Art25_Trousers":"Raven_Trousers");bool panel=m.name=="Art25_Panel"||(name=="Raven35"&&m.name=="Raven_Drape");if(!jacket&&!pants&&!panel)continue;
                    if(!newMats.TryGetValue(m,out var replacement)){replacement=Replace(m,jacket?jacketA:pants?trouserA:panelA,jacket?jacketN:pants?trouserN:panelN);newMats.Add(m,replacement);}
                    if(replacement.GetColor("_BaseColor")!=m.GetColor("_BaseColor"))throw new Exception("Identity tint changed");newArray[i]=replacement;b.changedSlots++;
                }
                part.renderer.sharedMaterials=newArray;EditorUtility.SetDirty(part.renderer); } var after=parts.SelectMany(p=>p.renderer.sharedMaterials).Distinct().ToArray();b.materialsAfter=after.Length;b.textureBytesAfter=TextureSize(after);budgets.Add(b);
                if(b.bones!=53||b.materialsAfter!=b.materialsBefore||b.changedSlots<(name=="Claire26"?3:6))throw new Exception("ART60 actor budget "+JsonUtility.ToJson(b));
            }
            metrics.actors=budgets.ToArray();metrics.newMaterials=newMats.Count;metrics.newTextures=newMaps.Length;metrics.newTextureBytes=newMaps.Sum(t=>Profiler.GetRuntimeMemorySizeLong(t));
            if(metrics.environmentRenderers!=44||metrics.environmentTriangles!=72483||metrics.newMaterials!=8)throw new Exception("ART60 environment budget");
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText("../Docs/Art/TFART60/material_metrics.json",JsonUtility.ToJson(metrics,true));Debug.Log("ART60_BUILD_PASS "+JsonUtility.ToJson(metrics));
        }
    }
}
