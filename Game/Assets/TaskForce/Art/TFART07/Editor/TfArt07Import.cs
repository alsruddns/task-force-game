using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.EnvironmentPreview;

namespace TaskForce.Art.MotionPreview
{
    public static class TfArt07Import
    {
        const string Root="Assets/TaskForce/Art/TFART07";
        [MenuItem("Task Force/Art/Build TF-ART-07 motion preview")]
        public static void Build()
        {
            var originals=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART06/TFART06_Preview.unity",OpenSceneMode.Single);
            Check(EditorSceneManager.SaveScene(originals,Root+"/TFART07_Preview.unity",true),"could not copy scene");
            var scene=EditorSceneManager.OpenScene(Root+"/TFART07_Preview.unity",OpenSceneMode.Single);
            var human=BuildModel("Rifleman_Ethan",false);
            var infected=BuildModel("Infected_Grunt",true);
            var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
            Check(actors.Length==11,"original art scene actors missing");
            foreach(var oldActor in actors)
            {
                var old=oldActor.gameObject;var equipment=old.GetComponent<ArtEquipmentPreview>();
                string a=equipment.ArmorId,h=equipment.HeldId;var style=oldActor.FaceStyle;bool enemy=oldActor.Infected;
                var unit=(GameObject)PrefabUtility.InstantiatePrefab(enemy?infected:human);
                unit.name=old.name;unit.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);
                var eq=unit.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment(a,h);
                var face=unit.GetComponent<FaceAccessoryPreview>();if(face!=null)Check(face.Apply(style),"preserved face style unavailable");
                var actor=unit.AddComponent<VignetteActor>();actor.Configure(eq,face,a,h,style,enemy);
                var route=unit.AddComponent<MotionRoutePreview>();
                bool run=unit.name=="Operator_04";bool walk=unit.name=="Operator_02"||unit.name=="Infected_00";
                Vector3 heading=Vector3.left;var mode=run?MotionRoutePreview.Gait.Run:walk?MotionRoutePreview.Gait.Walk:MotionRoutePreview.Gait.Idle;
                if(run||walk)unit.transform.rotation=Quaternion.Euler(0,20,0)*Quaternion.LookRotation(heading);
                route.Configure(mode,heading,run?2.25f:1.45f);
                UnityEngine.Object.DestroyImmediate(old); // only the new saved-as-copy art scene
            }
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("TFART07_ALL_PASS");
        }
        static GameObject BuildModel(string name,bool enemy)
        {
            string path=$"{Root}/{name}_Motion.fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(path);
            mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.SaveAndReimport();
            var labels=new[]{"Idle","Walk","Run","Attack","Hit"};var clips=mi.defaultClipAnimations;
            foreach(var c in clips)
            {
                c.name=labels.Single(n=>c.name.EndsWith("_"+n));c.loopTime=c.name is "Idle" or "Walk" or "Run";c.loopPose=c.loopTime;
            }
            mi.clipAnimations=clips;mi.SaveAndReimport();
            var clipMap=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>labels.Contains(c.name)).ToDictionary(c=>c.name);
            Check(clipMap.Count==5 && clipMap["Idle"].length>3.9f && clipMap["Run"].length>.7f,"five clips missing");
            var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));model.name=name;
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var body=skins.Single(s=>s.name.StartsWith("Base_ClothedBody"));Check(body.bones.Length==22,"22-bone rig missing");
            foreach(var s in skins)
            {
                var mats=s.sharedMaterials;
                for(int i=0;i<mats.Length;i++)mats[i]=ResolveMaterial(name,mats[i].name);
                s.sharedMaterials=mats;
            }
            var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
            animator.runtimeAnimatorController=BuildController(name,clipMap);animator.applyRootMotion=false;
            var visual=model.AddComponent<ArtEquipmentPreview>();
            visual.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);
            if(!enemy)
            {
                var face=model.AddComponent<FaceAccessoryPreview>();face.Configure(false);
                Check(face.TotalParts==4&&face.Apply(FaceAccessoryPreview.Style.Hood),"hood slot missing");
                Check(visual.ApplyEquipment("visual.armor.reinforced","visual.held.ice")&&face.ActiveParts==1,"gear change affected hood");
            }
            else visual.ApplyEquipment(null,null);
            foreach(var k in labels)
            {
                var clip=clipMap[k];var a=new Mesh();var b=new Mesh();
                clip.SampleAnimation(model,0);body.BakeMesh(a);
                clip.SampleAnimation(model,clip.length*.30f);body.BakeMesh(b);
                float delta=a.vertices.Zip(b.vertices,(x,y)=>(x-y).magnitude).Max();
                Check(delta>.001f,"animation skin unchanged: "+k);
                if(k is "Idle" or "Walk" or "Run")
                {
                    clip.SampleAnimation(model,clip.length);var last=new Mesh();body.BakeMesh(last);
                    float closure=a.vertices.Zip(last.vertices,(x,y)=>(x-y).magnitude).Max();Check(closure<.006f,"bad loop closure "+k);
                    UnityEngine.Object.DestroyImmediate(last);
                    Debug.Log($"TFART07_CLIP {name} {k} duration={clip.length:F3}msec_delta={delta:F4}m loopClosure={closure:F6}m");
                }
                UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);
            }
            clipMap["Idle"].SampleAnimation(model,0);
            var prefab=PrefabUtility.SaveAsPrefabAsset(model,$"{Root}/{name}_Preview.prefab");
            UnityEngine.Object.DestroyImmediate(model);return prefab;
        }
        static Material ResolveMaterial(string name,string material)
        {
            var paths=new[]{
                $"Assets/TaskForce/Art/TFART05/{material}.mat",
                $"Assets/TaskForce/Art/TFART04/{name}_{material}.mat",
                $"Assets/TaskForce/Art/TFART03/{name}_{material}.mat"};
            foreach(string p in paths){var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m!=null)return m;}
            throw new Exception("Existing character material missing: "+name+"/"+material);
        }
        static AnimatorController BuildController(string name,Dictionary<string,AnimationClip> clips)
        {
            string path=$"{Root}/{name}_Motion.controller";
            if(AssetDatabase.LoadAssetAtPath<AnimatorController>(path)!=null)AssetDatabase.DeleteAsset(path);
            var c=AnimatorController.CreateAnimatorControllerAtPath(path);if(c.layers.Length==0)c.AddLayer("Base Layer");
            c.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var locomotion=c.CreateBlendTreeInController("Locomotion",out BlendTree tree);
            tree.blendType=BlendTreeType.Simple1D;tree.blendParameter="Speed";tree.useAutomaticThresholds=false;
            tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],1);tree.AddChild(clips["Run"],2);
            var machine=c.layers[0].stateMachine;machine.defaultState=locomotion;
            foreach(string k in new[]{"Attack","Hit"})
            {
                string trigger=k+"Visual";c.AddParameter(trigger,AnimatorControllerParameterType.Trigger);
                var state=machine.AddState(k+"Animation");state.motion=clips[k];
                var enter=machine.AddAnyStateTransition(state);enter.hasExitTime=false;enter.duration=.08f;enter.canTransitionToSelf=false;enter.AddCondition(AnimatorConditionMode.If,0,trigger);
                var exit=state.AddTransition(locomotion);exit.hasExitTime=true;exit.exitTime=.95f;exit.duration=.12f;
            }
            EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();return c;
        }
        static void Check(bool state,string issue){if(!state)throw new Exception("TFART07: "+issue);}
    }
}
