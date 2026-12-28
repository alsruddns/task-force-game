using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace TaskForce.Art.LightingPreview
{
    // Manual art-study presentation. No game camera, map database or simulation access.
    public sealed class Art38DistrictPreview : MonoBehaviour
    {
        [Serializable] public sealed class Part {public MeshFilter filter;public Mesh near,far;public Material[] nearMats,farMats;}
        [SerializeField] Part[] parts;[SerializeField] Transform[] districts;[SerializeField] Camera view;[SerializeField] UniversalRenderPipelineAsset pipeline;
        RenderPipelineAsset previous;bool owns;public Part[] Parts=>parts;public Transform[] Districts=>districts;public bool Overview{get;private set;}
        public void Configure(Part[] p,Transform[] d,Camera c,UniversalRenderPipelineAsset a){parts=p;districts=d;view=c;pipeline=a;}
        public void Begin(){if(!owns){previous=QualitySettings.renderPipeline;owns=true;}QualitySettings.renderPipeline=pipeline;}
        static void Use(Part p,bool far){p.filter.sharedMesh=far?p.far:p.near;p.filter.GetComponent<MeshRenderer>().sharedMaterials=far?p.farMats:p.nearMats;} public void SetOverview(bool overview){Overview=overview;foreach(var p in parts)Use(p,overview);}
        public void Frame(int district)
        {if(district<0){SetOverview(true);view.transform.SetPositionAndRotation(new Vector3(0,420,0),Quaternion.Euler(90,0,0));view.orthographicSize=158;return;}Overview=false;foreach(var p in parts)Use(p,!p.filter.transform.IsChildOf(districts[district]));var center=districts[district].position+Vector3.up*1.5f;view.transform.position=center+new Vector3(29,42,-34);view.transform.rotation=Quaternion.LookRotation(center-view.transform.position);view.orthographicSize=24;}
        public void Restore(){if(owns){QualitySettings.renderPipeline=previous;owns=false;}}
        void Start(){Begin();Frame(-1);}void OnDisable()=>Restore();
        void OnGUI(){GUILayout.BeginArea(new Rect(10,10,185,260),GUI.skin.box);if(GUILayout.Button("Map01 / visual overview"))Frame(-1);for(int i=0;i<districts.Length;i++)if(GUILayout.Button(districts[i].name))Frame(i);GUILayout.EndArea();}
    }
}
