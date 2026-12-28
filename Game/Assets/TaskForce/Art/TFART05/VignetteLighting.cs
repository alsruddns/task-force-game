using UnityEngine;
namespace TaskForce.Art.EnvironmentPreview
{
    public sealed class VignetteLighting : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Camera viewCamera;
        [SerializeField] Light[] streetLights;
        public bool Dusk {get;private set;}
        public void Configure(Light l,Camera c,Light[] lamps){sun=l;viewCamera=c;streetLights=lamps;}
        public void Apply(bool dusk)
        {
            Dusk=dusk;
            foreach(var lamp in streetLights)lamp.enabled=dusk;
            sun.transform.rotation=Quaternion.Euler(dusk?25:58,-35,0);
            sun.color=dusk?new Color(1,.64f,.38f):new Color(1,.91f,.78f);
            sun.intensity=dusk?1.6f:2.8f;
            RenderSettings.ambientLight=dusk?new Color(.22f,.30f,.44f):new Color(.48f,.55f,.62f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=55;RenderSettings.fogEndDistance=145;
            RenderSettings.fogColor=dusk?new Color(.24f,.29f,.39f):new Color(.50f,.56f,.61f);
            viewCamera.backgroundColor=RenderSettings.fogColor;
        }
        void Start()=>Apply(false);
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(15,15,220,92),GUI.skin.box);
            GUILayout.Label("TF-ART-05 | Environment proof");
            if(GUILayout.Button(Dusk?"Daylight":"Dusk"))Apply(!Dusk);
            GUILayout.EndArea();
        }
    }
}
