using System;
using UnityEngine;
namespace TaskForce.Art.LightingPreview
{
    /// <summary>Original decorative scrolling UV study, no geometry deformation, world water or gameplay state.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class Art47WaterPreview : MonoBehaviour
    {
        [Serializable] public sealed class Slot {public MeshRenderer renderer;public int submesh;}
        [SerializeField] Slot[] slots;
        Material animated,source;
        Material[] fallback;
        public Slot[] Slots=>slots;
        public bool Moving{get;private set;}
        public Material Animated=>animated;
        public Material Source=>source;
        public void Configure(Slot[] surfaces){slots=surfaces;}
        public void Apply(bool animate)
        {
            if(!animate){Restore();return;}
            Restore();fallback=new Material[slots.Length];
            for(int i=0;i<slots.Length;i++)fallback[i]=slots[i].renderer.sharedMaterials[slots[i].submesh];
            source=fallback[0];animated=new Material(source){name="ART47 visual water (transient)"};
            // Existing albedo and normal map, plus an independently offset copy of that normal only.
            animated.SetTexture("_DetailNormalMap",source.GetTexture("_BumpMap"));animated.SetTexture("_DetailAlbedoMap",Texture2D.grayTexture);
            animated.SetTextureScale("_DetailAlbedoMap",source.GetTextureScale("_BaseMap")*1.71f);animated.SetTextureScale("_DetailNormalMap",source.GetTextureScale("_BaseMap")*1.71f);
            animated.SetFloat("_DetailAlbedoMapScale",0f);animated.SetFloat("_DetailNormalMapScale",.16f);animated.EnableKeyword("_DETAIL_SCALED");animated.DisableKeyword("_DETAIL_MULX2");
            animated.SetFloat("_BumpScale",.23f);
            for(int i=0;i<slots.Length;i++){var s=slots[i];var m=s.renderer.sharedMaterials;m[s.submesh]=animated;s.renderer.sharedMaterials=m;}
            Moving=true;Tick(0);
        }
        public void Tick(float seconds)
        {
            if(!Moving||animated==null)return;
            // Art texture coordinates only. No relation to actual water, time rules, flow or navigation.
            var a=new Vector2(Mathf.Repeat(seconds*.032f,1),Mathf.Repeat(seconds*.011f,1));
            var b=new Vector2(Mathf.Repeat(-seconds*.024f,1),Mathf.Repeat(seconds*.018f,1));
            animated.SetTextureOffset("_BaseMap",a);animated.SetTextureOffset("_BumpMap",a);
            animated.SetTextureOffset("_DetailAlbedoMap",b);animated.SetTextureOffset("_DetailNormalMap",b);
            animated.SetFloat("_Smoothness",.39f);
        }
        public void Restore()
        {
            Moving=false;
            if(animated==null)return;
            for(int i=0;i<slots.Length;i++){var s=slots[i];if(s.renderer==null)continue;var m=s.renderer.sharedMaterials;if(m[s.submesh]==animated){m[s.submesh]=fallback[i];s.renderer.sharedMaterials=m;}}
            if(Application.isPlaying)Destroy(animated);else DestroyImmediate(animated);animated=null;source=null;fallback=null;
        }
        void Start()=>Apply(true);
        void LateUpdate()=>Tick(Time.time);
        void OnDestroy()=>Restore();
        void OnGUI(){GUILayout.BeginArea(new Rect(Screen.width-230,15,215,80),GUI.skin.box);GUILayout.Label("ART47 / visual water");if(GUILayout.Button(Moving?"Static fallback":"Decorative ripple"))Apply(!Moving);GUILayout.EndArea();}
    }
}
