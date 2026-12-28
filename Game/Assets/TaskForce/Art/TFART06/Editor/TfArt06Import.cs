using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;

using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.RealismPreview
{
    internal static class TfArt06Import
    {
        const string Root="Assets/TaskForce/Art/TFART06";
        [Serializable] class Unit { public string name,armor,held,face;public float x,y,angle;public bool infected; }
        [Serializable] class Placement {public int modules,triangles;public Unit[] units;}
        [Serializable] class Recipe {public string name,role;public float[] tint;public bool cutout;}
        [Serializable] class RecipeList {public Recipe[] entries;}
        static Recipe[] recipes;
        [MenuItem("Task Force/Art/Build TF-ART-06 environment")]
        public static void Build()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var details=JsonUtility.FromJson<Placement>(File.ReadAllText(Root+"/Placement.json"));
            Check(details.units.Length==11,"expected 11 placed models");
            recipes=JsonUtility.FromJson<RecipeList>(File.ReadAllText(Root+"/MaterialRecipes.json")).entries;
            var hood=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART05/HoodOperator.prefab");Check(hood!=null,"prior actual hood prefab missing");
            var infected=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART03/Infected_Grunt_Preview.prefab");
            Check(infected!=null,"real infected prefab missing");
            var path=Root+"/Map01_Realism.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.None;importer.importAnimation=false;importer.isReadable=true;
            importer.importCameras=false;importer.importLights=false;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var env=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));env.name="Map01_EnvironmentModules";
            var renderers=env.GetComponentsInChildren<MeshRenderer>(true);
            Check(renderers.Length==details.modules,"module count mismatch "+renderers.Length+"/"+details.modules);
            foreach(var renderer in renderers)
            {
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)mats[i]=EnvironmentMaterial(mats[i]);
                renderer.sharedMaterials=mats;
            }
            int textured=renderers.SelectMany(r=>r.sharedMaterials).Distinct().Count(m=>m.GetTexture("_BaseMap")!=null&&m.GetTexture("_BumpMap")!=null);
            Check(textured>=10,"environment textures missing");
            var leaf=renderers.SelectMany(r=>r.sharedMaterials).First(m=>m.name=="Real_LeafCard");Check(leaf.IsKeywordEnabled("_ALPHATEST_ON") && leaf.GetTexture("_BaseMap")!=null,"leaf cutout missing");
            var warehouse=renderers.Single(r=>r.name=="Env_Warehouse_A");
            float zSign=Mathf.Sign(warehouse.bounds.center.z);float xSign=-Mathf.Sign(warehouse.bounds.center.x);
            Check(Mathf.Abs(Mathf.Abs(warehouse.bounds.center.x)-15)<2 && Mathf.Abs(Mathf.Abs(warehouse.bounds.center.z)-14)<3,"unexpected FBX world scale/orientation "+warehouse.bounds);
            var ground=renderers.Single(r=>r.name=="Env_Ground");
            Check(ground.bounds.size.x>100 && ground.bounds.size.z>100,"ground dimension mismatch");
            Debug.Log($"TFART06_ENV_IMPORT modules={renderers.Length} triangles={details.triangles} textured={textured} width={ground.bounds.size.x:F1} xSign={xSign} zSign={zSign}");
            foreach(var u in details.units)
            {
                var unit=(GameObject)PrefabUtility.InstantiatePrefab(u.infected?infected:hood);
                unit.name=u.name;
                unit.transform.position=new Vector3(u.x*xSign,.04f,u.y*zSign);
                unit.transform.rotation=Quaternion.LookRotation(new Vector3(Mathf.Sin(u.angle)*xSign,0,-Mathf.Cos(u.angle)*zSign));
                var appearance=unit.GetComponent<ArtEquipmentPreview>();
                var face=unit.GetComponent<FaceAccessoryPreview>();
                var fStyle=u.infected?FaceAccessoryPreview.Style.None:Enum.Parse<FaceAccessoryPreview.Style>(u.face);
                string armor=u.armor=="Heavy"?"visual.armor.reinforced":u.armor=="Light"?"visual.armor.light":null;
                string held=u.held=="Ice"?"visual.held.ice":u.held=="Amber"?"visual.held.amber":null;
                appearance.ApplyEquipment(armor,held);
                if(face!=null)Check(face.Apply(fStyle),"face selection missing "+u.face);
                var actor=unit.AddComponent<VignetteActor>();actor.Configure(appearance,face,armor,held,fStyle,u.infected);
                var anim=unit.GetComponent<Animator>();anim.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
                // Two figures on clear central road show short natural visual locomotion.
                var walk=unit.AddComponent<PreviewWalkDriver>();walk.Configure(u.name=="Operator_02"||u.name=="Infected_00");
                if(u.name=="Operator_02"||u.name=="Infected_00")unit.transform.rotation=Quaternion.LookRotation(Vector3.right*xSign);
            }
            var light=new GameObject("Daylight").AddComponent<Light>();light.type=LightType.Directional;light.shadows=LightShadows.Soft;
            var cam=new GameObject("RTS Quarter Camera").AddComponent<Camera>();
            cam.transform.position=new Vector3(25*xSign,54,-47*zSign);cam.transform.LookAt(new Vector3(-1*xSign,.6f,2*zSign));cam.orthographic=true;cam.orthographicSize=49f/2f*9f/16f;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.farClipPlane=200;
            RenderSettings.ambientMode=AmbientMode.Flat;
            var streetLights=new System.Collections.Generic.List<Light>();
            foreach(float x in new[]{-24f,-2f,21f})foreach(float y in new[]{-6.6f,6.6f})
            {
                var lamp=new GameObject("Dusk Street Glow").AddComponent<Light>();lamp.type=LightType.Point;lamp.transform.position=new Vector3(x*xSign,4.10f,y*.82f*zSign);
                lamp.color=new Color(1,.68f,.35f);lamp.intensity=2.2f;lamp.range=9;lamp.shadows=LightShadows.None;streetLights.Add(lamp);
            }
            var controls=new GameObject("Vignette Lighting").AddComponent<VignetteLighting>();controls.Configure(light,cam,streetLights.ToArray());controls.Apply(false);
            EditorSceneManager.SaveScene(scene,Root+"/TFART06_Preview.unity");
            AssetDatabase.SaveAssets();Debug.Log("TFART06_ALL_PASS");
        }
        static Material EnvironmentMaterial(Material source)
        {
            string name=source.name;
            if(!name.StartsWith("Real_"))
            {
                var previous=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/TFART05/{name}.mat");
                Check(previous!=null,"original material missing "+name);return previous;
            }
            var recipe=recipes.Single(r=>r.name==name);
            string p=$"{Root}/{name}.mat";
            var result=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(result==null){result=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(result,p);}
            var tint=new Color(recipe.tint[0],recipe.tint[1],recipe.tint[2],1);
            if(!string.IsNullOrEmpty(recipe.role))
            {
                string k=$"{Root}/Textures/{recipe.role}";
                var colorPath=k+"_Albedo."+(recipe.cutout?"png":"jpg");
                var color=AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath);
                Check(color!=null,"missing source albedo "+colorPath);
                result.SetTexture("_BaseMap",color);
                result.SetColor("_BaseColor",recipe.cutout?Color.white:tint);
                var normalPath=k+"_Normal.jpg";var ti=AssetImporter.GetAtPath(normalPath) as TextureImporter;
                if(ti!=null&&ti.textureType!=TextureImporterType.NormalMap){ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();}
                var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                if(normal!=null){result.SetTexture("_BumpMap",normal);result.SetFloat("_BumpScale",.75f);result.EnableKeyword("_NORMALMAP");}
                var roughPath=k+"_Rough.jpg";
                if(File.Exists(roughPath))
                {
                    var smooth=BuildSmoothness(recipe.role,roughPath);
                    result.SetTexture("_MetallicGlossMap",smooth);
                    result.EnableKeyword("_METALLICSPECGLOSSMAP");result.SetFloat("_Smoothness",1);
                }
                else result.SetFloat("_Smoothness",.17f);
                if(recipe.cutout){result.SetFloat("_AlphaClip",1);result.SetFloat("_Cutoff",.48f);result.SetFloat("_Cull",0);result.EnableKeyword("_ALPHATEST_ON");result.renderQueue=(int)RenderQueue.AlphaTest;result.SetOverrideTag("RenderType","TransparentCutout");}
            }
            else{result.SetColor("_BaseColor",tint);result.SetFloat("_Smoothness",name.Contains("Window")?.65f:.20f);}
            EditorUtility.SetDirty(result);return result;
        }
        static Texture2D BuildSmoothness(string role,string roughPath)
        {
            string dest=$"{Root}/Textures/{role}_MetalSmooth.png";
            var cached=AssetDatabase.LoadAssetAtPath<Texture2D>(dest);if(cached!=null)return cached;
            var importer=(TextureImporter)AssetImporter.GetAtPath(roughPath);
            importer.isReadable=true;importer.sRGBTexture=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var rough=AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);var bytes=rough.GetPixels32();
            byte metal=(byte)(role.Contains("Steel")||role=="Roof"?40:0);
            for(int i=0;i<bytes.Length;i++){byte smooth=(byte)(255-bytes[i].r);bytes[i]=new Color32(metal,0,0,smooth);}
            var converted=new Texture2D(rough.width,rough.height,TextureFormat.RGBA32,false,true);converted.SetPixels32(bytes);converted.Apply();
            File.WriteAllBytes(dest,converted.EncodeToPNG());UnityEngine.Object.DestroyImmediate(converted);
            importer.isReadable=false;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
            AssetDatabase.ImportAsset(dest);
            var ti=(TextureImporter)AssetImporter.GetAtPath(dest);ti.sRGBTexture=false;ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
        }
        static void Check(bool state,string error){if(!state)throw new Exception("TFART06: "+error);}
    }
}
