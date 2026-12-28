using System;
using UnityEngine;
namespace TaskForce.Art.LightingPreview
{
    // Read-only baseline topology plus reversible civilian representative exterior alternatives.
    [DefaultExecutionOrder(100)] public sealed class Art69DistrictComparison : MonoBehaviour
    {
        [Serializable] public sealed class Patch{public MeshFilter filter;public Mesh near,far;public Material[] nearMats,farMats;}
        [SerializeField] Art38DistrictPreview baseline;
        [SerializeField] Camera view;
        [SerializeField] Patch[] patches;
        public Art38DistrictPreview Baseline=>baseline;public Camera View=>view;public Patch[] Patches=>patches;public bool Revised{get;private set;}public int District{get;private set;}
        public void Configure(Art38DistrictPreview original,Camera c,Patch[] changes){baseline=original;view=c;patches=changes;baseline.enabled=false;}
        public void Begin()=>baseline.Begin();
        public void Apply(bool revised,int district)
        {
            Revised=revised;District=district;baseline.Frame(district);if(!revised)return;
            foreach(var p in patches){bool low=district<0||!p.filter.transform.IsChildOf(baseline.Districts[district]);p.filter.sharedMesh=low?p.far:p.near;p.filter.GetComponent<MeshRenderer>().sharedMaterials=low?p.farMats:p.nearMats;}
        }
        public void Restore()=>baseline.Restore();
        void Start(){Begin();Apply(true,-1);}void OnDisable(){if(baseline)Restore();}
        void OnGUI(){GUILayout.BeginArea(new Rect(12,12,240,220),GUI.skin.box);GUILayout.Label("ART69 / VISUAL STUDY, NOT GAMEPLAY");if(GUILayout.Button(Revised?"Original overview art":"Civilian exterior samples"))Apply(!Revised,District);if(GUILayout.Button("Overview"))Apply(Revised,-1);if(GUILayout.Button("Civilian city"))Apply(Revised,5);if(GUILayout.Button("Civilian industry"))Apply(Revised,6);if(GUILayout.Button("Civilian harbor"))Apply(Revised,3);if(GUILayout.Button("Woodland (unchanged)"))Apply(Revised,4);GUILayout.EndArea();}
    }
}
