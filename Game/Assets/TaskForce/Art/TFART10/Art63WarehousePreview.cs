using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaskForce.Art.LightingPreview
{
    // Isolated original civilian exterior art module. No gameplay, route, collision or building function.
    public sealed class Art63WarehousePreview : MonoBehaviour
    {
        [Serializable] public sealed class Part{public MeshFilter filter;public Mesh near,far;public Material[] nearMats,farMats;}
        [SerializeField] Part[] parts;
        [SerializeField] Camera view;
        [SerializeField] Light sun,fill;
        [SerializeField] Light[] decorativeLamps;
        public Part[] Parts=>parts;
        public Camera View=>view;
        public bool Reduced{get;private set;}
        public bool Night{get;private set;}
        public void Configure(Part[] data,Camera camera,Light key,Light bounce,Light[] lamps){parts=data;view=camera;sun=key;fill=bounce;decorativeLamps=lamps;}
        public void Apply(bool reduced,bool night)
        {
            Reduced=reduced;Night=night;
            foreach(var p in parts){p.filter.sharedMesh=reduced?p.far:p.near;p.filter.GetComponent<MeshRenderer>().sharedMaterials=reduced?p.farMats:p.nearMats;}
            RenderSettings.sun=sun;sun.shadows=LightShadows.Soft;sun.shadowStrength=night?.65f:.79f;sun.shadowBias=.065f;sun.shadowNormalBias=.20f;
            sun.transform.rotation=Quaternion.Euler(night?35f:51f,-39f,0);sun.color=night?new Color(.60f,.72f,.96f):new Color(1f,.97f,.91f);sun.intensity=night?1.05f:2.55f;
            fill.transform.rotation=Quaternion.Euler(42,148,0);fill.color=night?new Color(.64f,.76f,1f):new Color(.78f,.88f,1f);fill.intensity=night?.88f:.82f;fill.shadows=LightShadows.None;
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=night?new Color(.31f,.40f,.54f):new Color(.53f,.60f,.65f);RenderSettings.ambientEquatorColor=night?new Color(.24f,.30f,.40f):new Color(.39f,.44f,.45f);RenderSettings.ambientGroundColor=night?new Color(.17f,.21f,.28f):new Color(.24f,.26f,.27f);RenderSettings.ambientIntensity=1f;RenderSettings.reflectionIntensity=night?.30f:.50f;RenderSettings.fog=false;
            view.backgroundColor=night?new Color(.13f,.18f,.25f):new Color(.42f,.48f,.50f);
            foreach(var lamp in decorativeLamps){lamp.enabled=night;lamp.color=new Color(1f,.75f,.48f);lamp.intensity=5.5f;lamp.range=8.5f;lamp.shadows=LightShadows.None;}
        }
        public void CameraPose(bool near)
        {
            Vector3 center=near?new Vector3(0,2.3f,-3.6f):new Vector3(0,.75f,-1f);Vector3 offset=near?new Vector3(-14,25,-32):new Vector3(-20,39,-30);
            view.transform.position=center+offset;view.transform.LookAt(center);view.orthographicSize=near?9.5f:15.0f;view.aspect=16f/9;
        }
        void Start(){Apply(false,false);CameraPose(false);}
    }
}
