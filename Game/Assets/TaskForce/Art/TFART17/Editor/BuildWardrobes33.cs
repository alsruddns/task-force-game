using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.CompareBodies
{
    /// <summary>Art-only class wardrobe variants. Reuses the exact approved skinned meshes, textures and animations.</summary>
    public static class BuildWardrobes33
    {
        const string Root="Assets/TaskForce/Art/TFART33";
        static readonly Dictionary<string,Color> Noah=new(){
            {"Art22_JacketBaked",new Color(1.09f,.98f,.77f)}, {"Art21_Trousers",new Color(1.03f,.95f,.72f)},
            {"Art21_Vest",new Color(1.14f,1.02f,.61f)}, {"Art21_Panel",new Color(1.34f,1.12f,.70f)},
            {"Art26_CapEthan",new Color(1.18f,1.05f,.78f)}, {"Art26_CapAccent",new Color(1.82f,1.32f,.58f)},
            {"Art26_HoodEthan",new Color(1.25f,1.09f,.81f)}, {"Art21_Binding",new Color(1.24f,1.13f,.76f)},
            {"Art21_Stitch",new Color(1.55f,1.27f,.71f)}};
        static readonly Dictionary<string,Color> Alex=new(){
            {"Art22_JacketBaked",new Color(.69f,.73f,.85f)}, {"Art21_Trousers",new Color(.66f,.77f,1.05f)},
            {"Art21_Vest",new Color(.80f,.79f,.87f)}, {"Art21_Panel",new Color(1.40f,.85f,.67f)},
            {"Art26_CapEthan",new Color(.76f,.92f,1.23f)}, {"Art26_CapAccent",new Color(1.40f,.85f,.67f)},
            {"Art26_HoodEthan",new Color(.92f,.97f,1.15f)}, {"Art21_Binding",new Color(.78f,.86f,.99f)},
            {"Art21_Stitch",new Color(1.36f,.77f,.55f)}};
        static Material Variant(Material original,string who,Color tint)
        {
            string path=Root+"/Materials/"+who+"_"+original.name+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(existing==null){existing=new Material(original);AssetDatabase.CreateAsset(existing,path);}
            else existing.CopyPropertiesFromMaterial(original);
            existing.name=who+"_"+original.name;existing.SetColor("_BaseColor",tint);EditorUtility.SetDirty(existing);return existing;
        }
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART32/TFART32_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/TFART33_Preview.unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/TFART33_Preview.unity",OpenSceneMode.Single);
            var ethan=GameObject.Find("Ethan26");var rows=new List<string>();
            foreach(var spec in new[]{(who:"Noah",old:"Operator_01",armor:(string)null,palette:Noah),(who:"Alex",old:"Operator_03",armor:"visual.armor.reinforced",palette:Alex)})
            {
                var old=GameObject.Find(spec.old);if(old==null||ethan==null)throw new Exception("Missing approved art actor");
                var g=UnityEngine.Object.Instantiate(ethan,old.transform.parent);g.name=spec.who+"33";
                g.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);g.transform.localScale=ethan.transform.localScale;
                var eq=g.GetComponent<ArtEquipmentPreview>();var face=g.GetComponent<FaceAccessoryPreview>();
                if(!eq.ApplyEquipment(spec.armor,null))throw new Exception("Missing wardrobe group");face.Apply(FaceAccessoryPreview.Style.Hood);
                g.GetComponent<VignetteActor>().Configure(eq,face,spec.armor,null,FaceAccessoryPreview.Style.Hood,false);
                var used=new HashSet<string>();
                foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var materials=r.sharedMaterials;for(int i=0;i<materials.Length;i++)if(spec.palette.TryGetValue(materials[i].name,out var tint)){used.Add(materials[i].name);materials[i]=Variant(materials[i],spec.who,tint);}
                    r.sharedMaterials=materials;
                }
                if(used.Count<5)throw new Exception("Insufficient distinct wardrobe surfaces: "+string.Join(",",used));
                var lod=g.GetComponent<DistanceMeshPreview>();var visible=lod.Parts.Where(p=>p.renderer.enabled).ToArray();
                rows.Add($"{g.name}: {visible.Single(p=>p.renderer.name=="Base_Combined").renderer.bones.Length} bones, {visible.Length} skins, near {visible.Sum(p=>p.nearMesh.triangles.Length/3)} triangles, far {visible.Sum(p=>p.farMesh.triangles.Length/3)}, {visible.SelectMany(p=>p.renderer.sharedMaterials).Distinct().Count()} materials, {visible.Sum(p=>p.nearMesh.subMeshCount)} submeshes; variants {string.Join(",",used.OrderBy(x=>x))}");
                UnityEngine.Object.DestroyImmediate(old);
            }
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
            int actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            rows.Add($"Static renderers {rs.Length}; triangles {rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)}; actors {actors}");
            if(actors!=11||rs.Length!=44)throw new Exception("Preview budget changed");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines("../Docs/Art/TFART33/wardrobe_metrics.txt",rows);Debug.Log("TFART33_BUILD_PASS "+string.Join("\n",rows));
        }
    }
}
