using System;
using UnityEngine;
namespace TaskForce.Art.LightingPreview
{
    /// <summary>Standalone architectural display only: manually select visible scenic mesh groups.</summary>
    public sealed class Art37InteriorPreview : MonoBehaviour
    {
        public enum Display { Exterior, UpperCutaway, LowerCutaway }
        [Serializable] public sealed class Module {public MeshFilter filter;public Mesh near,far;public int group;}
        [SerializeField] Module[] modules;
        [SerializeField] Light lowerPool,upperPool;
        [SerializeField] Art36LookPreview look;
        public Module[] Modules=>modules;
        public Display Current{get;private set;}
        public bool Far{get;private set;}
        public bool Night{get;private set;}
        public void Configure(Module[] data,Light lower,Light upper,Art36LookPreview prior){modules=data;lowerPool=lower;upperPool=upper;look=prior;}
        public void Apply(Display mode,bool far,bool night)
        {
            Current=mode;Far=far;Night=night;
            foreach(var m in modules)
            {
                bool visible=mode==Display.Exterior||mode==Display.UpperCutaway&&m.group<=3||mode==Display.LowerCutaway&&m.group<=1;
                m.filter.sharedMesh=far?m.far:m.near;m.filter.GetComponent<MeshRenderer>().enabled=visible;
            }
            lowerPool.enabled=night&&mode==Display.LowerCutaway;upperPool.enabled=night&&mode==Display.UpperCutaway;
        }
        void Start()=>Apply(Display.UpperCutaway,false,false);
        void Update(){if(look!=null&&look.Night!=Night)Apply(Current,Far,look.Night);}
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(15,170,235,160),GUI.skin.box);GUILayout.Label("TF-ART-37 | Architectural display");
            if(GUILayout.Button("Full exterior"))Apply(Display.Exterior,Far,Night);
            if(GUILayout.Button("Upper floor cutaway"))Apply(Display.UpperCutaway,Far,Night);
            if(GUILayout.Button("Lower floor cutaway"))Apply(Display.LowerCutaway,Far,Night);
            if(GUILayout.Button(Far?"Full art mesh":"Reduced art mesh"))Apply(Current,!Far,Night);
            if(GUILayout.Button(Night?"Daylight":"Night / interior ambience")){look.Apply(true,!Night,Far);Apply(Current,Far,!Night);}
            GUILayout.EndArea();
        }
    }
}
