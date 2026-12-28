#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Standalone artist proof; never edits gameplay prefabs or Map01.</summary>
internal static class TfArt01Import
{
    private const string Root = "Assets/TaskForce/Art/TFART01";
    private static readonly string[] Units = { "Rifleman_Ethan", "Infected_Grunt" };

    [MenuItem("Task Force/Art/Build TF-ART-01 preview")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        for (int i = 0; i < Units.Length; i++)
        {
            string name = Units[i], fbx = $"{Root}/{name}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true; importer.isReadable = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips) { clip.name = clip.name.Contains("Idle") ? "Idle" : "Walk"; clip.loopTime = true; clip.loopPose = true; }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var assets = AssetDatabase.LoadAllAssetsAtPath(fbx);
            var idle = assets.OfType<AnimationClip>().Single(a => a.name == "Idle");
            var walk = assets.OfType<AnimationClip>().Single(a => a.name == "Walk");
            if (!idle.isLooping || !walk.isLooping || idle.length < 1.9f || walk.length < .9f)
                throw new Exception($"{name}: clip validation failed");
            var instance = UnityEngine.Object.Instantiate(model);
            var sm = instance.GetComponentInChildren<SkinnedMeshRenderer>();
            if (sm == null || sm.bones.Length != 22 || sm.sharedMesh.vertexCount < 1000)
                throw new Exception($"{name}: skin validation failed");
            if (sm.bounds.size.y < 1.4f || sm.bounds.size.y > 2.0f)
                throw new Exception($"{name}: unit scale/axis invalid {sm.bounds.size}");
            // Explicit URP material assets; no reliance on Standard shader remapping.
            Material[] mats = sm.sharedMaterials;
            for (int m = 0; m < mats.Length; m++)
            {
                Material original = mats[m];
                string matPath = $"{Root}/{name}_{original.name}.mat";
                var urp = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (urp == null)
                {
                    urp = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    urp.name = name + "_" + original.name;
                    Color c = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") :
                        original.HasProperty("_Color") ? original.color : Color.gray;
                    urp.SetColor("_BaseColor", c);
                    urp.SetFloat("_Smoothness", .16f);
                    AssetDatabase.CreateAsset(urp, matPath);
                }
                mats[m] = urp;
            }
            sm.sharedMaterials = mats;

            var controllerPath = $"{Root}/{name}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null || controller.layers.Length == 0 || controller.parameters.Length == 0)
            {
                if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                if (controller.layers.Length == 0) controller.AddLayer("Base Layer");
                if (!controller.parameters.Any(p => p.name == "Speed")) controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                var state = controller.CreateBlendTreeInController("Locomotion", out BlendTree tree);
                tree.blendType = BlendTreeType.Simple1D;
                tree.blendParameter = "Speed";
                tree.useAutomaticThresholds = false;
                tree.AddChild(idle, 0);
                tree.AddChild(walk, 1);
                controller.layers[0].stateMachine.defaultState = state; EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
            }
            if (controller.layers.Length != 1 || !controller.parameters.Any(p => p.name == "Speed") || !(controller.layers[0].stateMachine.defaultState.motion is BlendTree bt) || bt.children.Length != 2) throw new Exception(name + ": blend controller validation failed");
            var animator = instance.GetComponent<Animator>(); if (animator == null) animator=instance.AddComponent<Animator>(); animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            // Validate the engine's imported clips actually move skinned vertices.
            Mesh meshA = new Mesh(), meshB = new Mesh();
            idle.SampleAnimation(instance, 0);
            sm.BakeMesh(meshA);
            idle.SampleAnimation(instance, idle.length * .25f);
            sm.BakeMesh(meshB);
            float idleDelta = MaxDelta(meshA, meshB);
            walk.SampleAnimation(instance, 0);
            sm.BakeMesh(meshA);
            walk.SampleAnimation(instance, walk.length * .25f);
            sm.BakeMesh(meshB);
            float walkDelta = MaxDelta(meshA, meshB);
            if (idleDelta < .001f || walkDelta < .01f)
                throw new Exception($"{name}: imported clips do not deform {idleDelta}/{walkDelta}");
            DestroyImmediateSafe(meshA); DestroyImmediateSafe(meshB);
            // Reset sample pose and save model wrapper prefab (no gameplay component).
            idle.SampleAnimation(instance, 0);
            instance.name = name;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            PrefabUtility.SaveAsPrefabAsset(instance, $"{Root}/{name}.prefab");
            instance.transform.position = new Vector3(i == 0 ? -.65f : .65f, 0, 0);
            Debug.Log($"TFART01_PASS {name} verts={sm.sharedMesh.vertexCount} tris={sm.sharedMesh.triangles.Length / 3} bones={sm.bones.Length} clips={idle.length:F2}/{walk.length:F2}s deformation={idleDelta:F4}/{walkDelta:F4}m");
        }
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Preview Ground";
        ground.transform.localScale = Vector3.one * .6f;
        var groundMat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/PreviewGround.mat");
        if (groundMat == null) { groundMat = new Material(Shader.Find("Universal Render Pipeline/Lit")); groundMat.color = new Color(.07f,.09f,.11f); AssetDatabase.CreateAsset(groundMat, $"{Root}/PreviewGround.mat"); }
        ground.GetComponent<Renderer>().sharedMaterial = groundMat;
        var light = new GameObject("Studio Key").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 2; light.transform.rotation = Quaternion.Euler(42,-25,0);
        RenderSettings.ambientLight = new Color(.37f,.43f,.51f);
        var camera = new GameObject("Quarter View").AddComponent<Camera>();
        camera.transform.position = new Vector3(2.2f,3.4f,-4.8f);
        camera.transform.LookAt(new Vector3(0,.85f,0)); camera.orthographic=true; camera.orthographicSize=1.55f;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.07f,.10f,.13f);
        EditorSceneManager.SaveScene(scene, $"{Root}/TFART01_Preview.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("TFART01_ALL_PASS");
    }

    private static void DestroyImmediateSafe(UnityEngine.Object o) => UnityEngine.Object.DestroyImmediate(o);
    private static float MaxDelta(Mesh a, Mesh b)
    {
        Vector3[] va = a.vertices, vb = b.vertices;
        if (va.Length != vb.Length) throw new Exception("Baked topology mismatch");
        float max = 0;
        for (int i=0; i<va.Length; i++) max=Mathf.Max(max,(va[i]-vb[i]).magnitude);
        return max;
    }
}
#endif
