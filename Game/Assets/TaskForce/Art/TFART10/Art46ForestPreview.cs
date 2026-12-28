using UnityEngine;
namespace TaskForce.Art.LightingPreview
{
    // Standalone landscape study. No game terrain, collider, path, vision or simulation.
    public sealed class Art46ForestPreview : MonoBehaviour
    {
        [SerializeField] Art38DistrictPreview district;
        [SerializeField] MeshFilter surface;
        [SerializeField] Mesh oldNear,oldFar,newNear,newFar;
        [SerializeField] Material[] oldNearMats,oldFarMats,newNearMats,newFarMats;
        public MeshFilter Surface=>surface;
        public Mesh OldNear=>oldNear;public Mesh OldFar=>oldFar;public Mesh NewNear=>newNear;public Mesh NewFar=>newFar;
        public bool Revised{get;private set;} public bool Low{get;private set;}
        public void Configure(Art38DistrictPreview d,Art38DistrictPreview.Part prior,Mesh near,Mesh far,Material[] nm,Material[] fm)
        {district=d;surface=prior.filter;oldNear=prior.near;oldFar=prior.far;oldNearMats=prior.nearMats;oldFarMats=prior.farMats;newNear=near;newFar=far;newNearMats=nm;newFarMats=fm;}
        public void Apply(bool revised,bool low)
        {Revised=revised;Low=low;surface.sharedMesh=revised?(low?newFar:newNear):(low?oldFar:oldNear);surface.GetComponent<MeshRenderer>().sharedMaterials=revised?(low?newFarMats:newNearMats):(low?oldFarMats:oldNearMats);}
        public void Frame(bool revised,bool low){district.Frame(4);Apply(revised,low);}
        void OnGUI(){GUILayout.BeginArea(new Rect(Screen.width-235,15,220,135),GUI.skin.box);GUILayout.Label("ART46 / forest edge study");if(GUILayout.Button("Original district"))Frame(false,false);if(GUILayout.Button("Revised district"))Frame(true,false);if(GUILayout.Button("Revised lower detail"))Frame(true,true);GUILayout.EndArea();}
    }
}
