using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace TaskForce.Art.LightingPreview
{
    /// <summary>Standalone art-study look toggles. No game state, simulation, fog-of-war or visibility feedback.</summary>
    public sealed class Art36LookPreview : MonoBehaviour
    {
        [Serializable] public sealed class Patch { public MeshRenderer renderer; public Material[] original,revised; }
        [SerializeField] ArtLightingPreset baseline;
        [SerializeField] Light sun,fill;
        [SerializeField] Light[] lamps;
        [SerializeField] Camera view;
        [SerializeField] Volume grading;
        [SerializeField] VolumeProfile dayGrade,nightGrade;
        [SerializeField] Patch[] patches;
        [SerializeField] bool priorPostProcessing;
        public Patch[] Patches=>patches;
        public bool Revised{get;private set;}
        public bool Night{get;private set;}
        public bool Cheap{get;private set;}
        public void Configure(ArtLightingPreset old,Light key,Light bounce,Light[] pools,Camera camera,Volume volume,VolumeProfile day,VolumeProfile night,Patch[] materials)
        {
            baseline=old;sun=key;fill=bounce;lamps=pools;view=camera;grading=volume;dayGrade=day;nightGrade=night;patches=materials;priorPostProcessing=view.GetUniversalAdditionalCameraData().renderPostProcessing;
        }
        public void Apply(bool revised,bool night,bool cheap)
        {
            Revised=revised;Night=night;Cheap=cheap;baseline.Apply(night,cheap);
            foreach(var p in patches)p.renderer.sharedMaterials=revised&&!cheap?p.revised:p.original;
            grading.enabled=revised&&!cheap;grading.sharedProfile=night?nightGrade:dayGrade;
            view.GetUniversalAdditionalCameraData().renderPostProcessing=revised&&!cheap||!revised&&priorPostProcessing;
            if(!revised)return;
            // Cooler overcast day, distinct night-blue ambient and localized amber light pools. The
            // actual scene-only fog remains beyond the comparison view: no gameplay visibility involved.
            sun.transform.rotation=Quaternion.Euler(night?35f:51f,-39f,0);
            sun.color=night?new Color(.61f,.74f,.97f):new Color(1f,.97f,.91f);
            sun.intensity=night?1.18f:2.55f;sun.shadowStrength=night?.66f:.79f;
            sun.shadowBias=.065f;sun.shadowNormalBias=.20f;
            fill.color=night?new Color(.64f,.77f,1f):new Color(.78f,.88f,1f);fill.intensity=night?1.02f:.82f;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=night?new Color(.34f,.43f,.56f):new Color(.53f,.60f,.65f);
            RenderSettings.ambientEquatorColor=night?new Color(.25f,.32f,.42f):new Color(.39f,.44f,.45f);
            RenderSettings.ambientGroundColor=night?new Color(.18f,.23f,.29f):new Color(.24f,.26f,.27f);
            RenderSettings.reflectionIntensity=night?.34f:.50f;
            RenderSettings.fogColor=night?new Color(.16f,.22f,.32f):new Color(.52f,.57f,.61f);
            RenderSettings.fogStartDistance=night?112f:128f;RenderSettings.fogEndDistance=night?205f:225f;
            view.backgroundColor=RenderSettings.fogColor;
            foreach(var lamp in lamps){lamp.enabled=night;lamp.color=new Color(1f,.77f,.51f);lamp.intensity=10.5f;lamp.range=11.5f;lamp.shadows=LightShadows.None;}
        }
        public void Restore()
        {
            if(baseline==null)return;
            foreach(var p in patches)if(p.renderer!=null)p.renderer.sharedMaterials=p.original;
            if(grading!=null)grading.enabled=false;
            if(view!=null)view.GetUniversalAdditionalCameraData().renderPostProcessing=priorPostProcessing;
            baseline.RestorePipeline();
        }
        void Start()=>Apply(true,false,false);
        void OnDisable()=>Restore();
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(15,15,225,145),GUI.skin.box);GUILayout.Label("TF-ART-36 | Art look study");
            if(GUILayout.Button(Revised?"Previous look":"Revised look"))Apply(!Revised,Night,Cheap);
            if(GUILayout.Button(Night?"Daylight":"Night / warm pools"))Apply(Revised,!Night,Cheap);
            if(GUILayout.Button(Cheap?"Standard look":"Low-spec look"))Apply(Revised,Night,!Cheap);
            GUILayout.EndArea();
        }
    }
}
