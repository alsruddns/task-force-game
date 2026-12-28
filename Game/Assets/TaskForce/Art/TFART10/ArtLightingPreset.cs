using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace TaskForce.Art.LightingPreview
{
    /// <summary>Scene-only art lighting. No gameplay or fog-of-war data is used.</summary>
    public sealed class ArtLightingPreset : MonoBehaviour
    {
        [SerializeField] Light sun, fill;
        [SerializeField] Camera view;
        [SerializeField] Light[] lamps;
        [SerializeField] UniversalRenderPipelineAsset standard, low;
        RenderPipelineAsset previous;
        bool ownsOverride;
        public bool Dusk {get;private set;}
        public bool LowSpec {get;private set;}
        public void Configure(Light light,Light fillLight,Camera cam,Light[] points,UniversalRenderPipelineAsset standardAsset,UniversalRenderPipelineAsset lowAsset)
        {sun=light;fill=fillLight;view=cam;lamps=points;standard=standardAsset;low=lowAsset;}
        public void Apply(bool dusk,bool lowSpec)
        {
            Dusk=dusk;LowSpec=lowSpec;
            if(!ownsOverride){previous=QualitySettings.renderPipeline;ownsOverride=true;}
            var desired=lowSpec?low:standard;
            if(QualitySettings.renderPipeline!=desired)QualitySettings.renderPipeline=desired;
            RenderSettings.sun=sun;sun.shadows=lowSpec?LightShadows.Hard:LightShadows.Soft;
            sun.shadowStrength=dusk?.59f:.76f;
            sun.shadowBias=.08f;sun.shadowNormalBias=.27f;
            sun.transform.rotation=Quaternion.Euler(dusk?21:49,-39,0);
            sun.color=dusk?new Color(1f,.78f,.57f):new Color(1f,.96f,.88f);
            sun.intensity=dusk?1.75f:3.05f; fill.color=dusk?new Color(.55f,.72f,1f):new Color(.72f,.85f,1f);fill.intensity=dusk?1.0f:.80f;fill.shadows=LightShadows.None;fill.transform.rotation=Quaternion.Euler(42,148,0);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=dusk?new Color(.36f,.46f,.60f):new Color(.48f,.55f,.62f);
            RenderSettings.ambientEquatorColor=dusk?new Color(.26f,.34f,.43f):new Color(.38f,.43f,.47f);
            RenderSettings.ambientGroundColor=dusk?new Color(.17f,.20f,.25f):new Color(.26f,.27f,.26f);
            RenderSettings.ambientIntensity=1f;
            RenderSettings.reflectionIntensity=dusk?.40f:.56f;
            // Atmospheric separation only beyond the road/actor view. Existing scene remains readable without simulated visibility changes.
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=dusk?102f:125f;RenderSettings.fogEndDistance=dusk?190f:220f;
            RenderSettings.fogColor=dusk?new Color(.18f,.23f,.32f):new Color(.47f,.54f,.59f);
            view.backgroundColor=RenderSettings.fogColor;
            foreach(var lamp in lamps){lamp.enabled=dusk;lamp.color=new Color(1f,.70f,.40f);lamp.intensity=7f;lamp.range=10f;lamp.shadows=LightShadows.None;}
        }
        public void RestorePipeline()
        {
            if(!ownsOverride)return;
            QualitySettings.renderPipeline=previous;ownsOverride=false;
        }
        void Start()=>Apply(false,false);
        void OnDisable()=>RestorePipeline();
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(15,15,210,115),GUI.skin.box);
            GUILayout.Label("TF-ART-10 | Art lighting");
            if(GUILayout.Button(Dusk?"Daylight":"Dusk"))Apply(!Dusk,LowSpec);
            if(GUILayout.Button(LowSpec?"Standard":"Low-spec shadows"))Apply(Dusk,!LowSpec);
            GUILayout.EndArea();
        }
    }
}
