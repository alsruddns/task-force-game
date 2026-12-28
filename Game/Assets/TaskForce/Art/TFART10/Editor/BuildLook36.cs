using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.LightingPreview
{
    /// <summary>Original surface micro/macro detail and restrained scene-only grading, no production map changes.</summary>
    public static class BuildLook36
    {
        const string Root="Assets/TaskForce/Art/TFART36";
        static float Hash(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*1013904223);h=(h^(h>>13))*1274126177u;return (h^(h>>16))/4294967295f;}}
        static float Noise(float x,float y,int cells,int seed)
        {
            float u=x*cells,v=y*cells;int a=Mathf.FloorToInt(u),b=Mathf.FloorToInt(v);float t=u-a,s=v-b;t=t*t*(3-2*t);s=s*s*(3-2*s);
            int X(int n)=>(n%cells+cells)%cells;return Mathf.Lerp(Mathf.Lerp(Hash(X(a),X(b),seed),Hash(X(a+1),X(b),seed),t),Mathf.Lerp(Hash(X(a),X(b+1),seed),Hash(X(a+1),X(b+1),seed),t),s);
        }
        static Texture2D ImportTile(string name,Color[] pixels,int n,bool normal)
        {
            var path=Root+"/Textures/"+name+".png";var t=new Texture2D(n,n,TextureFormat.RGBA32,false,true);t.SetPixels(pixels);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=false;importer.wrapMode=TextureWrapMode.Repeat;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.maxTextureSize=n;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static (Texture2D albedo,Texture2D normal) Detail()
        {
            const int n=512;var height=new float[n*n];var albedo=new Color[n*n];var normal=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n,v=(y+.5f)/n;
                float macro=Noise(u,v,4,991)*.46f+Noise(u,v,10,219)*.28f+Noise(u,v,23,733)*.18f+Noise(u,v,56,639)*.08f-.5f;
                float grain=Noise(u,v,102,472)-.5f,fine=Noise(u,v,194,822)-.5f;
                float val=Mathf.Clamp(.5f+macro*.49f+grain*.055f+fine*.025f,.32f,.68f);albedo[y*n+x]=new Color(val,val,val,1);
                height[y*n+x]=macro*.42f+grain*.30f+fine*.08f;
            }
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=height[y*n+(x+1)%n]-height[y*n+(x+n-1)%n],dy=height[((y+1)%n)*n+x]-height[((y+n-1)%n)*n+x];var q=new Vector3(-dx*2.5f,-dy*2.5f,1).normalized;normal[y*n+x]=new Color(q.x*.5f+.5f,q.y*.5f+.5f,q.z*.5f+.5f,1);
            }
            return(ImportTile("SurfaceDetail_Albedo",albedo,n,false),ImportTile("SurfaceDetail_Normal",normal,n,true));
        }
        static Material Revised(Material old,Texture2D detailAlb,Texture2D detailNormal)
        {
            if(old==null||old.shader.name!="Universal Render Pipeline/Lit")return old;string n=old.name;
            bool road=n.Contains("Asphalt")||n.Contains("RoadRepair")||n.Contains("RoadPatch"),paving=n.Contains("Paving"),wall=n.Contains("Facade")||n.Contains("ClinicPlaster")||n.Contains("Concrete"),roof=n.Contains("Roof")||n.Contains("PortRust"),water=n.Contains("HarborWater"),metal=n.Contains("PortBlue")||n.Contains("PortOlive")||n.Contains("FadedCrane");
            if(!(road||paving||wall||roof||water||metal))return old;
            string path=Root+"/Materials/Look36_"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(old);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(old);
            m.name="Look36_"+n;
            if(road||paving||wall)
            {
                m.SetTexture("_DetailAlbedoMap",detailAlb);m.SetTexture("_DetailNormalMap",detailNormal);m.SetTextureScale("_DetailAlbedoMap",new Vector2(road?2.7f:paving?2f:3.2f,road?2.7f:paving?2f:3.2f));
                m.SetFloat("_DetailAlbedoMapScale",road?1f:paving?.75f:.60f);m.SetFloat("_DetailNormalMapScale",road?.63f:paving?.60f:.40f);m.DisableKeyword("_DETAIL_MULX2");m.EnableKeyword(road?"_DETAIL_MULX2":"_DETAIL_SCALED");
                // Retain all primary CC0/original surface maps; tune the existing roughness mask multiplier.
                m.SetFloat("_Smoothness",road?.26f:paving?.23f:.27f);if(m.HasProperty("_BumpScale"))m.SetFloat("_BumpScale",road?1.05f:paving?.88f:.72f);
            }
            if(n.Contains("RoadRepair")||n.Contains("RoadPatch")){m.SetColor("_BaseColor",new Color(.37f,.38f,.36f));m.SetFloat("_Smoothness",.33f);}
            if(roof||metal){m.SetFloat("_Smoothness",roof?.34f:.42f);if(m.HasProperty("_BumpScale"))m.SetFloat("_BumpScale",.90f);}
            if(water){m.SetFloat("_Smoothness",.35f);m.SetFloat("_BumpScale",.18f);m.SetColor("_BaseColor",new Color(.43f,.57f,.60f));}
            EditorUtility.SetDirty(m);return m;
        }
        static VolumeProfile Grade(string name,bool night)
        {
            string path=Root+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);if(old!=null)AssetDatabase.DeleteAsset(path);
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name=name;AssetDatabase.CreateAsset(profile,path);
            var c=profile.Add<ColorAdjustments>(true);c.postExposure.value=night?.23f:.08f;c.contrast.value=night?8f:6f;c.saturation.value=night?-10f:-6f;c.colorFilter.value=night?new Color(.97f,.99f,1f):Color.white;AssetDatabase.AddObjectToAsset(c,profile);
            var w=profile.Add<WhiteBalance>(true);w.temperature.value=night?-4f:1f;w.tint.value=0;AssetDatabase.AddObjectToAsset(w,profile);
            var tone=profile.Add<Tonemapping>(true);tone.mode.value=TonemappingMode.Neutral;AssetDatabase.AddObjectToAsset(tone,profile);EditorUtility.SetDirty(profile);return profile;
        }
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Textures");AssetDatabase.Refresh();
            var source=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART35/TFART35_Preview.unity",OpenSceneMode.Single);EditorSceneManager.SaveScene(source,Root+"/TFART36_Preview.unity",true);var scene=EditorSceneManager.OpenScene(Root+"/TFART36_Preview.unity",OpenSceneMode.Single);
            var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var old=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();var sourceCreatures=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART34/TFART34_Preview.unity",OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach(var name in new[]{"Mutant_Hound","Hive_Mother_Sculpt"})
            {
                var original=sourceCreatures.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==name).gameObject;
                var g=UnityEngine.Object.Instantiate(original);g.name=name;SceneManager.MoveGameObjectToScene(g,scene);g.transform.SetPositionAndRotation(original.transform.position,original.transform.rotation);g.transform.localScale=original.transform.lossyScale;
                var lod=g.GetComponent<DistanceMeshPreview>();lod.Configure(lod.Parts,camera,lod.ProjectedHeight);
            }
            EditorSceneManager.CloseScene(sourceCreatures,true);SceneManager.SetActiveScene(scene);
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();var originalMats=env.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();var maps=Detail();var table=originalMats.Where(m=>m!=null).ToDictionary(m=>m,m=>Revised(m,maps.albedo,maps.normal));
            var patches=env.Select(r=>new Art36LookPreview.Patch{renderer=r,original=r.sharedMaterials,revised=r.sharedMaterials.Select(m=>m!=null?table[m]:null).ToArray()}).ToArray();
            var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Single(l=>l.type==LightType.Directional&&l.name!="Cool sky fill");var fill=GameObject.Find("Cool sky fill").GetComponent<Light>();var lamps=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type==LightType.Point).ToArray();
            var day=Grade("DayGrade",false);var night=Grade("NightGrade",true);var volume=new GameObject("ART36 Scene Grade").AddComponent<Volume>();volume.isGlobal=true;volume.priority=11;volume.sharedProfile=day;volume.enabled=false;
            var look=new GameObject("ART36 Look Comparison").AddComponent<Art36LookPreview>();look.Configure(old,sun,fill,lamps,camera,volume,day,night,patches);old.enabled=false;
            var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);if(actors.Length!=11||env.Length!=44||env.Sum(x=>x.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)!=67775)throw new Exception("Environment/roster mismatch");
            int changed=table.Count(k=>k.Key!=k.Value);if(changed<6)throw new Exception("Insufficient material coverage");
            var rows=new List<string>{"Static renderers: "+env.Length,"Static triangles: "+env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),"Static submeshes: "+env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount),"Original unique static materials: "+originalMats.Length,"Revised unique static materials: "+patches.SelectMany(p=>p.revised).Distinct().Count(),"Actor count: "+actors.Length,"Original point lamps: "+lamps.Length,"Replaced material definitions: "+changed};rows.AddRange(table.Where(k=>k.Key!=k.Value).Select(k=>k.Key.name+" -> "+k.Value.name));
            // Store the pre-look defaults; the component activates the new look only within this scene.
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllLines("../Docs/Art/TFART36/look_metrics.txt",rows);Debug.Log("TFART36_BUILD_PASS "+string.Join("\n",rows));
        }
    }
}
