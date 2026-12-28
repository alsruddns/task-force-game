using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.LightingPreview
{
    public static class TfArt10Build
    {
        const string Root="Assets/TaskForce/Art/TFART10";
        [MenuItem("Task Force/Art/Build TF-ART-10 lighting preview")]
        public static void Build()
        {
            var source=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART09/TFART09_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(source,Root+"/TFART10_Preview.unity",true);
            var scene=EditorSceneManager.OpenScene(Root+"/TFART10_Preview.unity",OpenSceneMode.Single);
            var old=Object.FindFirstObjectByType<VignetteLighting>();Object.DestroyImmediate(old);
            var camera=Object.FindFirstObjectByType<Camera>();var sun=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Single(l=>l.type==LightType.Directional);
            var lamps=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l=>l.type==LightType.Point).ToArray();
            var standard=CopyPipeline("Standard",false);var low=CopyPipeline("LowSpec",true);
            var fill=new GameObject("Cool sky fill").AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;var lighting=new GameObject("Art lighting presets").AddComponent<ArtLightingPreset>();lighting.Configure(sun,fill,camera,lamps,standard,low);
            try{lighting.Apply(false,false);EditorSceneManager.SaveScene(scene);}finally{lighting.RestorePipeline();}
            AssetDatabase.SaveAssets();
            Debug.Log($"TFART10_BUILD_PASS standard={standard.shadowDistance}/{standard.shadowCascadeCount}/{standard.mainLightShadowmapResolution} low={low.shadowDistance}/{low.shadowCascadeCount}/{low.mainLightShadowmapResolution} lamps={lamps.Length}");
        }
        static UniversalRenderPipelineAsset CopyPipeline(string suffix,bool cheap)
        {
            var source=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var dest=Object.Instantiate(source);dest.name="Art10_"+suffix;
            var settings=new SerializedObject(dest);
            settings.FindProperty("m_ShadowDistance").floatValue=115;
            settings.FindProperty("m_ShadowCascadeCount").intValue=2;settings.FindProperty("m_Cascade2Split").floatValue=.75f;settings.FindProperty("m_SoftShadowQuality").intValue=1;
            settings.FindProperty("m_MainLightShadowmapResolution").intValue=cheap?1024:2048;
            settings.FindProperty("m_SoftShadowsSupported").boolValue=!cheap;
            settings.FindProperty("m_AdditionalLightShadowsSupported").boolValue=false;
            settings.FindProperty("m_AdditionalLightsPerObjectLimit").intValue=cheap?2:4;
            settings.ApplyModifiedPropertiesWithoutUndo();
            // Existing renderer and SSAO remain unmodified. Low spec changes only shadow/light budgets.
            var path=Root+"/Art10_"+suffix+".asset";var existing=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(existing!=null){EditorUtility.CopySerialized(dest,existing);Object.DestroyImmediate(dest);return existing;}
            AssetDatabase.CreateAsset(dest,path);return dest;
        }
    }
}
