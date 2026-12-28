using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;

namespace TaskForce.Art.EnvironmentPreview
{
    internal static class TfArt05Import
    {
        const string Root="Assets/TaskForce/Art/TFART05";
        [Serializable] class Unit { public string name,armor,held,face;public float x,y,angle;public bool infected; }
        [Serializable] class Placement {public int modules,triangles;public Unit[] units;}
        [MenuItem("Task Force/Art/Build TF-ART-05 environment")]
        public static void Build()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var details=JsonUtility.FromJson<Placement>(File.ReadAllText(Root+"/Placement.json"));
            Check(details.units.Length==11,"expected 11 placed models");
            var hood=BuildHood();
            var infected=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART03/Infected_Grunt_Preview.prefab");
            Check(infected!=null,"real infected prefab missing");
            var path=Root+"/Map01_Vignette.fbx";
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
            var warehouse=renderers.Single(r=>r.name=="Env_Warehouse_A");
            float zSign=Mathf.Sign(warehouse.bounds.center.z);float xSign=-Mathf.Sign(warehouse.bounds.center.x);
            Check(Mathf.Abs(Mathf.Abs(warehouse.bounds.center.x)-15)<2 && Mathf.Abs(Mathf.Abs(warehouse.bounds.center.z)-14)<3,"unexpected FBX world scale/orientation "+warehouse.bounds);
            var ground=renderers.Single(r=>r.name=="Env_Ground");
            Check(ground.bounds.size.x>100 && ground.bounds.size.z>100,"ground dimension mismatch");
            Debug.Log($"TFART05_ENV_IMPORT modules={renderers.Length} triangles={details.triangles} textured={textured} width={ground.bounds.size.x:F1} xSign={xSign} zSign={zSign}");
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
            EditorSceneManager.SaveScene(scene,Root+"/TFART05_Preview.unity");
            AssetDatabase.SaveAssets();Debug.Log("TFART05_ALL_PASS");
        }
        static GameObject BuildHood()
        {
            var path=Root+"/Rifleman_Ethan_Hood.fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(path);
            mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;
            mi.SaveAndReimport();
            var clips=mi.defaultClipAnimations;
            foreach(var c in clips){c.name=new[]{"Idle","Walk","Attack","Hit"}.Single(n=>c.name.EndsWith("_"+n));c.loopTime=c.name=="Idle"||c.name=="Walk";c.loopPose=c.loopTime;}
            mi.clipAnimations=clips;mi.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var model=UnityEngine.Object.Instantiate(source);model.name="HoodOperator";
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var hood=skins.Single(r=>r.name=="Face_Hood");Check(hood.bones.Length==22,"hood rig mismatch");
            var head=hood.bones.Single(b=>b.name=="head");Check(hood.sharedMesh.boneWeights.All(w=>w.weight0>.999f && hood.bones[w.boneIndex0]==head),"hood must follow head");
            foreach(var skin in skins)
            {
                var mats=skin.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var previous=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/TFART04/Rifleman_Ethan_{mats[i].name}.mat");
                    if(previous==null)previous=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/TFART03/Rifleman_Ethan_{mats[i].name}.mat");
                    mats[i]=previous!=null?previous:EnvironmentMaterial(mats[i]);
                }
                skin.sharedMaterials=mats;
            }
            var anim=model.GetComponent<Animator>();if(anim==null)anim=model.AddComponent<Animator>();
            anim.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/TaskForce/Art/TFART04/Rifleman_Ethan_Visual.controller");
            anim.applyRootMotion=false;
            var eq=model.AddComponent<ArtEquipmentPreview>();
            eq.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);
            var face=model.AddComponent<FaceAccessoryPreview>();face.Configure(false);
            Check(face.TotalParts==4&&face.Apply(FaceAccessoryPreview.Style.Hood)&&face.ActiveParts==1,"hood selection failed");
            eq.ApplyEquipment("visual.armor.reinforced","visual.held.ice");Check(hood.enabled,"equipment changed hood");
            var map=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>new[]{"Idle","Walk","Attack","Hit"}.Contains(c.name)).ToDictionary(c=>c.name);
            Check(map.Count==4,"four clips missing");
            foreach(var key in new[]{"Idle","Walk","Hit"})
            {
                var clip=map[key];var a=new Mesh();var b=new Mesh();
                clip.SampleAnimation(model,0);hood.BakeMesh(a);
                var va=a.vertices.Select(v=>head.InverseTransformPoint(hood.transform.position+hood.transform.rotation*v)).ToArray();
                clip.SampleAnimation(model,clip.length*(key=="Hit"?.43f:.25f));hood.BakeMesh(b);
                var vb=b.vertices.Select(v=>head.InverseTransformPoint(hood.transform.position+hood.transform.rotation*v)).ToArray();
                float drift=va.Zip(vb,(x,y)=>(x-y).magnitude).Max()*head.lossyScale.x;
                float motion=a.vertices.Zip(b.vertices,(x,y)=>(x-y).magnitude).Max();
                Check(drift<.001f&&motion>.0001f,"hood head animation error");
                Debug.Log($"TFART05_HOOD_MOTION {key} move={motion:F4}m drift={drift:F6}m");
                UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);
            }
            map["Idle"].SampleAnimation(model,0);
            var prefab=PrefabUtility.SaveAsPrefabAsset(model,Root+"/HoodOperator.prefab");
            UnityEngine.Object.DestroyImmediate(model);return prefab;
        }
        static Material EnvironmentMaterial(Material m)
        {
            string p=$"{Root}/{m.name}.mat";
            var result=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(result==null){result=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(result,p);}
            string k=$"{Root}/Textures/{m.name}";
            var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(k+"_Albedo.png");
            var ti=AssetImporter.GetAtPath(k+"_Normal.png") as TextureImporter;
            if(ti!=null&&ti.textureType!=TextureImporterType.NormalMap){ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();}
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(k+"_Normal.png");
            result.SetColor("_BaseColor",albedo!=null?Color.white:m.HasProperty("_Color")?m.color:Color.gray);
            if(albedo!=null)result.SetTexture("_BaseMap",albedo);
            if(normal!=null){result.SetTexture("_BumpMap",normal);result.SetFloat("_BumpScale",.65f);result.EnableKeyword("_NORMALMAP");}
            result.SetFloat("_Smoothness",m.name.Contains("Glass")?.6f:.18f);
            EditorUtility.SetDirty(result);return result;
        }
        static void Check(bool state,string error){if(!state)throw new Exception("TFART05: "+error);}
    }
}
