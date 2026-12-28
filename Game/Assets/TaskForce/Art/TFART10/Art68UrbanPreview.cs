using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.LightingPreview
{
    // Original standalone civilian architectural visual study. No actual map, building function or physics.
    public sealed class Art68UrbanPreview : MonoBehaviour
    {
        [Serializable] public sealed class Part{public MeshFilter filter;public Mesh standard,reduced;public Material[] standardMats,reducedMats;}
        [SerializeField] Part[] parts;
        [SerializeField] Camera view;
        [SerializeField] Light key,bounce;
        [SerializeField] Light[] lamps;
        public Part[] Parts=>parts;public Camera View=>view;public bool Reduced{get;private set;}public bool Night{get;private set;}
        public void Configure(Part[] p,Camera c,Light k,Light b,Light[] l){parts=p;view=c;key=k;bounce=b;lamps=l;}
        public void Apply(bool reduced,bool night)
        {
            Reduced=reduced;Night=night;foreach(var p in parts){p.filter.sharedMesh=reduced?p.reduced:p.standard;p.filter.GetComponent<MeshRenderer>().sharedMaterials=reduced?p.reducedMats:p.standardMats;}
            RenderSettings.sun=key;key.shadows=LightShadows.Soft;key.shadowStrength=night?.65f:.79f;key.shadowBias=.065f;key.shadowNormalBias=.20f;key.transform.rotation=Quaternion.Euler(night?35f:51f,-39f,0);key.color=night?new Color(.60f,.72f,.96f):new Color(1f,.97f,.91f);key.intensity=night?1.05f:2.55f;
            bounce.transform.rotation=Quaternion.Euler(42,148,0);bounce.color=night?new Color(.64f,.76f,1f):new Color(.78f,.88f,1f);bounce.intensity=night?.88f:.82f;bounce.shadows=LightShadows.None;
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=night?new Color(.31f,.40f,.54f):new Color(.53f,.60f,.65f);RenderSettings.ambientEquatorColor=night?new Color(.24f,.30f,.40f):new Color(.39f,.44f,.45f);RenderSettings.ambientGroundColor=night?new Color(.17f,.21f,.28f):new Color(.24f,.26f,.27f);RenderSettings.ambientIntensity=1;RenderSettings.reflectionIntensity=night?.30f:.50f;RenderSettings.fog=false;view.backgroundColor=night?new Color(.13f,.18f,.25f):new Color(.42f,.48f,.50f);
            foreach(var l in lamps){l.enabled=night;l.color=new Color(1f,.76f,.52f);l.intensity=4.2f;l.range=8;l.shadows=LightShadows.None;}
        }
        public void CameraPose(bool closer){var center=closer?new Vector3(0,2.40f,-1.0f):new Vector3(0,1.6f,-.5f);var offset=closer?new Vector3(-7,18,-32):new Vector3(-13,38,-31);view.transform.position=center+offset;view.transform.LookAt(center);view.orthographicSize=closer?10.6f:14.4f;view.aspect=16f/9;}
        void Start(){Apply(true,false);CameraPose(false);}
    }
}
