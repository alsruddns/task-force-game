using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TaskForce.Art.CalmMotion;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.MocapMotion
{
    public static class Build15B
    {
        const string Root="Assets/TaskForce/Art/TFART15B";
        [MenuItem("Task Force/Art/Build TF-ART-15B mocap locomotion")]
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART15/TFART15_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/TFART15B_Preview.unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/TFART15B_Preview.unity",OpenSceneMode.Single);
            var model=GameObject.Find("Operator_00");var bones=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones;
            var path=Root+"/Clips/RetargetedLocomotion.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=true;importer.animationCompression=ModelImporterAnimationCompression.Off;importer.SaveAndReimport();
            var clips=importer.defaultClipAnimations;
            foreach(var clip in clips){clip.name=clip.name.EndsWith("NaturalWalk")?"NaturalWalk":"NaturalJog";clip.loopTime=true;}
            importer.clipAnimations=clips;importer.SaveAndReimport();
            var assets=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(a=>a.name is "NaturalWalk" or "NaturalJog").ToArray();
            if(assets.Length!=2)throw new Exception("Missing imported motion clips");
            var made=new Dictionary<string,AnimationClip>();
            foreach(var clip in assets)
            {
                var file=Root+"/Clips/"+clip.name+".anim";
                var asset=new AnimationClip{name=clip.name,frameRate=60,wrapMode=WrapMode.Loop};
                var map=bones.ToDictionary(b=>b.name,b=>AnimationUtility.CalculateTransformPath(b,model.transform));
                int curves=0;var mappedBones=new HashSet<string>();
                foreach(var binding in AnimationUtility.GetCurveBindings(clip))
                {
                    string name=binding.path.Split('/').Last();
                    if(!map.TryGetValue(name,out var dest))continue;
                    if(binding.type!=typeof(Transform))continue;
                    var target=EditorCurveBinding.FloatCurve(dest,typeof(Transform),binding.propertyName);
                    AnimationUtility.SetEditorCurve(asset,target,AnimationUtility.GetEditorCurve(clip,binding));curves++;mappedBones.Add(name);
                }
                asset.EnsureQuaternionContinuity();
                var settings=AnimationUtility.GetAnimationClipSettings(asset);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(asset,settings);
                if(mappedBones.Count!=22||curves<140)throw new Exception($"Clip binding incomplete: {clip.name} bones={mappedBones.Count} curves={curves}");
                if(AssetDatabase.LoadAssetAtPath<AnimationClip>(file)!=null)AssetDatabase.DeleteAsset(file);
                AssetDatabase.CreateAsset(asset,file);made.Add(clip.name,asset);
                // Validate actual original character skin changes under the copied animation curves.
                asset.SampleAnimation(model,0);var sk=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined");
                var a=new Mesh();var b=new Mesh();sk.BakeMesh(a);asset.SampleAnimation(model,asset.length*.37f);sk.BakeMesh(b);
                float diff=a.vertices.Zip(b.vertices,(x,y)=>(x-y).magnitude).Max();UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);
                Debug.Log($"TFART15B_CLIP {clip.name} curves={curves} bones={mappedBones.Count} duration={asset.length} vertexDelta={diff}");
                if(diff<.1f||diff>2.0f)throw new Exception("Retargeted pose does not deform original skin plausibly "+diff);
            }
            foreach(var actor in UnityEngine.Object.FindObjectsByType<AmbientMotionPreview>(FindObjectsSortMode.None).Where(a=>a.Style!=AmbientMotionPreview.Route.Idle))
            {
                var go=actor.gameObject;var run=actor.Style==AmbientMotionPreview.Route.Jog;
                UnityEngine.Object.DestroyImmediate(actor);
                var visual=go.AddComponent<MocapMotionPreview>();visual.Configure(made["NaturalWalk"],made["NaturalJog"],run,run?.54f:0);
            }
            // Do not persist the sampled temporary joint transforms in the scene.
            var original=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Art/TFART14/Models/Ethan_Tailored.prefab");
            model.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Idle").SampleAnimation(model,0);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("TFART15B_BUILD_PASS");
        }
    }
}
