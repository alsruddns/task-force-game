using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

using TaskForce.Art.Preview;
using TaskForce.Art.InventoryPreview;
namespace TaskForce.Art.FacePreview
{
    /// <summary>Imports only TFART04 and constructs an isolated preview. No Gameplay dependencies.</summary>
    internal static class TfArt04Import
    {
        const string Root = "Assets/TaskForce/Art/TFART04";
        const string Light="visual.armor.light", Heavy="visual.armor.reinforced", Amber="visual.held.amber", Ice="visual.held.ice";
        static readonly string[] Names={"Rifleman_Ethan"};
        [MenuItem("Task Force/Art/Build TF-ART-04 preview")]
        public static void Build()
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var path=$"{Root}/VisualCatalog.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>(path);
            if(catalog==null) {catalog=ScriptableObject.CreateInstance<ArtVisualCatalog>();AssetDatabase.CreateAsset(catalog,path);}
            catalog.Configure(new[] {
                Entry(Light,"Light",ArtVisualCatalog.Slot.Armor),Entry(Heavy,"Heavy",ArtVisualCatalog.Slot.Armor),
                Entry(Amber,"Amber",ArtVisualCatalog.Slot.Held),Entry(Ice,"Ice",ArtVisualCatalog.Slot.Held)});
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            for(int i=0;i<Names.Length;i++)
            {
                string name=Names[i], fbx=$"{Root}/{name}_Face.fbx";
                var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);
                importer.animationType=ModelImporterAnimationType.Generic;
                importer.importAnimation=true;importer.isReadable=true;importer.importCameras=false;importer.importLights=false;
                importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
                importer.SaveAndReimport();
                var clips=importer.defaultClipAnimations;
                foreach(var c in clips)
                {
                    c.name=new[]{"Idle","Walk","Attack","Hit"}.Single(n=>c.name.EndsWith("_"+n));
                    c.loopTime=c.name=="Idle" || c.name=="Walk";c.loopPose=c.loopTime;
                }
                importer.clipAnimations=clips;importer.SaveAndReimport();
                var clipMap=AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c=>new[]{"Idle","Walk","Attack","Hit"}.Contains(c.name)).ToDictionary(c=>c.name);
                Check(clipMap.Count==4 && clipMap["Attack"].length>.65f && clipMap["Hit"].length>.65f && !clipMap["Attack"].isLooping && !clipMap["Hit"].isLooping,"clips missing");
                var controller=BuildController(name,clipMap);
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                var instance=UnityEngine.Object.Instantiate(asset);instance.name=name;
                var skins=instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var body=skins.Single(r=>r.name.StartsWith("Base_ClothedBody"));
                Check(body.bones.Length==22 && body.sharedMesh.vertexCount>1000,"body skin invalid");
                Check(skins.Length>10,"modular imported skins absent");
                foreach(var skin in skins)
                {
                    var mats=skin.sharedMaterials;
                    for(int m=0;m<mats.Length;m++)mats[m]=Urp(mats[m],name);
                    skin.sharedMaterials=mats;
                }
                var materials=skins.SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
                int textured=materials.Count(m=>m.GetTexture("_BaseMap")!=null && m.GetTexture("_BumpMap")!=null && m.IsKeywordEnabled("_NORMALMAP"));
                Check(textured>=5,"procedural maps failed to bind");
                Debug.Log($"TFART04_MATERIAL_PASS {name} textured={textured}/{materials.Length}");
                var animator=instance.GetComponent<Animator>();if(animator==null)animator=instance.AddComponent<Animator>();
                animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
                var visual=instance.AddComponent<ArtEquipmentPreview>();visual.Configure(catalog,false);
                int all=visual.ModelPartCount, baseCount=skins.Count(r=>r.name.StartsWith("Base_"));
                if(i==0)
                {
                    Check(visual.ApplyEquipment(Light,Amber),"light IDs unmapped");
                    Check(visual.VisibleParts("Base")==baseCount && visual.VisibleParts("Light")>0 && visual.VisibleParts("Amber")>0 && visual.VisibleParts("Heavy")==0 && visual.VisibleParts("Ice")==0,"light exclusivity");
                    int lc=visual.VisibleParts("Light"),ac=visual.VisibleParts("Amber");
                    Check(visual.ApplyEquipment(Heavy,Ice),"reinforced IDs unmapped");
                    Check(visual.VisibleParts("Heavy")>lc && visual.VisibleParts("Ice")>0 && visual.VisibleParts("Light")==0 && visual.VisibleParts("Amber")==0,"reinforced exclusivity");
                    int hc=visual.VisibleParts("Heavy"),ic=visual.VisibleParts("Ice");
                    Check(visual.ApplyEquipment(Heavy,Ice) && all==visual.ModelPartCount && instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(r=>!r.name.StartsWith("Face_"))==all,"repeat duplicated models");
                    Check(visual.ApplyEquipment(null,null) && visual.VisibleParts("Base")==baseCount && skins.Count(r=>r.enabled && !r.name.StartsWith("Face_"))==baseCount,"removal must expose base only");
                    Check(!visual.ApplyEquipment("invalid","invalid") && skins.Count(r=>r.enabled && !r.name.StartsWith("Face_"))==baseCount,"unknown ID fallback");
                    Check(!visual.ApplyEquipment(Amber,Ice) && visual.VisibleParts("Heavy")==0 && visual.VisibleParts("Light")==0 && visual.VisibleParts("Ice")==ic,"cross-slot validation");
                    visual.ApplyEquipment(Light,Amber);
                    Debug.Log($"TFART04_SWAP_PASS all={all} base={baseCount} light={lc} reinforced={hc} amber={ac} ice={ic} repeated/removal/unknown/cross-slot=pass");
                }
                else Check(visual.ApplyEquipment(null,null) && all==baseCount,"infected base config");
                foreach(var n in new[]{"Idle","Walk","Attack","Hit"})
                {
                    var clip=clipMap[n];var a=new Mesh();var b=new Mesh();
                    clip.SampleAnimation(instance,0);body.BakeMesh(a);
                    clip.SampleAnimation(instance,clip.length*(n=="Attack"||n=="Hit"?.43f:.25f));body.BakeMesh(b);
                    float delta=MaxDelta(a,b);UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);
                    Check(delta>.001f,$"{name} {n} deformation failed");
                    Debug.Log($"TFART04_CLIP_PASS {name} {n} seconds={clip.length:F3} delta={delta:F4}m");
                }
                var face=instance.AddComponent<FaceAccessoryPreview>();face.Configure(false);
                Check(face.TotalParts==3,"missing independent face meshes");
                foreach(var style in new[]{FaceAccessoryPreview.Style.Shades,FaceAccessoryPreview.Style.Goggles,FaceAccessoryPreview.Style.Cover})
                {
                    Check(face.Apply(style) && face.ActiveParts==1,"accessory swap failed");
                    var part=skins.Single(r=>r.name=="Face_"+style);
                    Check(part.bones.Any(b=>b.name=="head"),"head bone absent");
                    foreach(var n in new[]{"Idle","Walk","Hit"})
                    {
                        var clip=clipMap[n];var a=new Mesh();var b=new Mesh();
                        clip.SampleAnimation(instance,0);part.BakeMesh(a);
                        var head=part.bones.Single(bone=>bone.name=="head");
                        var localA=a.vertices.Select(v=>head.InverseTransformPoint(part.transform.position+part.transform.rotation*v)).ToArray();
                        clip.SampleAnimation(instance,clip.length*(n=="Hit"?.43f:.25f));part.BakeMesh(b);
                        var localB=b.vertices.Select(v=>head.InverseTransformPoint(part.transform.position+part.transform.rotation*v)).ToArray();
                        float drift=localA.Zip(localB,(x,y)=>(x-y).magnitude).Max()*head.lossyScale.x;
                        Check(drift<.001f,$"accessory head-local drift {drift:F6}m");
                        Check(part.sharedMesh.boneWeights.All(w=>w.weight0>.999f && part.bones[w.boneIndex0]==head),"accessory weights must be rigid head");
                        float delta=MaxDelta(a,b);UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);
                        Check(delta>.0001f,$"face {style} {n} movement failed");
                        Debug.Log($"TFART04_FACE_MOTION {style} {n} delta={delta:F4}m headLocalDrift={drift:F6}m");
                    }
                    visual.ApplyEquipment(Heavy,Ice);
                    Check(face.Current==style && face.ActiveParts==1 && part.enabled,"gear changes accessory");
                }
                Check(face.Apply(FaceAccessoryPreview.Style.None) && face.ActiveParts==0,"remove failed");
                Check(!face.Apply((FaceAccessoryPreview.Style)99) && face.ActiveParts==0,"invalid style fallback");
                face.Apply(FaceAccessoryPreview.Style.Shades);
                Debug.Log($"TFART04_FACE_SWAP_PASS groups={face.TotalParts} body={all} exclusive/removed/invalid/gear-independent=pass");
                clipMap["Idle"].SampleAnimation(instance,0);
                instance.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                PrefabUtility.SaveAsPrefabAsset(instance,$"{Root}/{name}_Preview.prefab");
                if(i==0)
                {
                    var binding=instance.AddComponent<InventoryAppearanceBinding>(); binding.Configure(visual);
                    var fixture=instance.AddComponent<InventoryAppearanceFixture>();fixture.Configure(binding,visual);face.Configure(true);
                }
                instance.transform.position=Vector3.zero;
            }
            var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);ground.name="Preview Floor";ground.transform.localScale=Vector3.one*.6f;
            var groundMat=AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Ground.mat");
            if(groundMat==null){groundMat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.06f,.08f,.10f)};AssetDatabase.CreateAsset(groundMat,$"{Root}/Ground.mat");}
            ground.GetComponent<Renderer>().sharedMaterial=groundMat;
            var light=new GameObject("Studio Key").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(42,-25,0);
            RenderSettings.ambientLight=new Color(.37f,.43f,.51f);
            var cam=new GameObject("Quarter View").AddComponent<Camera>();cam.transform.position=new Vector3(2.2f,3.4f,-4.8f);cam.transform.LookAt(new Vector3(0,.85f,0));cam.orthographic=true;cam.orthographicSize=1.15f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.07f,.1f,.13f);
            EditorSceneManager.SaveScene(scene,$"{Root}/TFART04_Preview.unity");AssetDatabase.SaveAssets();Debug.Log("TFART04_ALL_PASS");
        }
        static ArtVisualCatalog.Entry Entry(string id,string prefix,ArtVisualCatalog.Slot slot)=>new(){id=id,rendererPrefix=prefix,slot=slot};
        static void Check(bool ok,string issue){if(!ok)throw new Exception("TFART04: "+issue);}
        static Material Urp(Material m,string name)
        {
            var previous=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/TFART03/{name}_{m.name}.mat");
            if(previous!=null)return previous;
            string p=$"{Root}/{name}_{m.name}.mat";var result=AssetDatabase.LoadAssetAtPath<Material>(p);
            if(result==null)
            { result=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(result,p); }
            string k=$"Assets/TaskForce/Art/TFART03/Textures/{name}_{m.name.Replace(' ','_')}";
            var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(k+"_Albedo.png");
            var normalPath=k+"_Normal.png";
            var ti=AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if(ti!=null && ti.textureType!=TextureImporterType.NormalMap){ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();}
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if(albedo!=null){result.SetTexture("_BaseMap",albedo);result.SetColor("_BaseColor",Color.white);}
            else result.SetColor("_BaseColor",m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.HasProperty("_Color")?m.color:Color.gray);
            if(normal!=null){result.SetTexture("_BumpMap",normal);result.SetFloat("_BumpScale",.48f);result.EnableKeyword("_NORMALMAP");}
            result.SetFloat("_Smoothness",m.name.Contains("Lens")?.60f:.18f);EditorUtility.SetDirty(result);return result;

        }
        static AnimatorController BuildController(string name,Dictionary<string,AnimationClip> clips)
        {
            string path=$"{Root}/{name}_Visual.controller";
            var c=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(c!=null) {AssetDatabase.DeleteAsset(path); }
            c=AnimatorController.CreateAnimatorControllerAtPath(path);
            if(c.layers.Length==0)c.AddLayer("Base Layer");
            c.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var loco=c.CreateBlendTreeInController("Locomotion",out BlendTree tree);
            tree.blendType=BlendTreeType.Simple1D;tree.blendParameter="Speed";tree.useAutomaticThresholds=false;tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],1);
            var machine=c.layers[0].stateMachine;machine.defaultState=loco;
            foreach(string name2 in new[]{"Attack","Hit"})
            {
                string trigger=name2+"Visual";
                c.AddParameter(trigger,AnimatorControllerParameterType.Trigger);
                var state=machine.AddState(name2+"Animation");state.motion=clips[name2];
                var enter=machine.AddAnyStateTransition(state);enter.hasExitTime=false;enter.duration=.08f;enter.canTransitionToSelf=false;enter.AddCondition(AnimatorConditionMode.If,0,trigger);
                var exit=state.AddTransition(loco);exit.hasExitTime=true;exit.exitTime=.95f;exit.duration=.08f;
            }
            Check(machine.anyStateTransitions.Length==2 && c.parameters.Length==3,"visual controller states");
            EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();return c;
        }
        static float MaxDelta(Mesh a,Mesh b){var x=a.vertices;var y=b.vertices;Check(x.Length==y.Length,"topology mismatch");float max=0;for(int i=0;i<x.Length;i++)max=Mathf.Max(max,(x[i]-y[i]).magnitude);return max;}
    }
}
