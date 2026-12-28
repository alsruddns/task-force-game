using System;
using System.Linq;
using UnityEngine;
using TaskForce.Art.Preview;

namespace TaskForce.Art.FacePreview
{
    /// <summary>Independent cosmetic appearance slot. No stats or protective function.</summary>
    public sealed class FaceAccessoryPreview : MonoBehaviour
    {
        public enum Style { None, Shades, Goggles, Cover, Hood }
        [SerializeField] private Style selected = Style.Shades;
        [SerializeField] private bool showControls;
        Renderer[] parts;
        Renderer[] Parts => parts ??= GetComponentsInChildren<Renderer>(true)
            .Where(r=>r.name.StartsWith("Face_",StringComparison.Ordinal)).ToArray();
        public Style Current => selected;
        public int TotalParts => Parts.Length;
        public int ActiveParts => Parts.Count(r=>r.enabled);
        public void Configure(bool controls) => showControls=controls;
        public bool Apply(Style style)
        {
            bool known=Enum.IsDefined(typeof(Style),style);
            selected=known && (style==Style.None || Parts.Any(r=>r.name=="Face_"+style))?style:Style.None;
            foreach(var r in Parts)r.enabled=selected!=Style.None && r.name=="Face_"+selected;
            return known && (style==Style.None || ActiveParts==1);
        }
        void Awake()=>Apply(selected);
        void OnEnable()=>Apply(selected);
        void OnGUI()
        {
            if(!showControls)return;
            GUILayout.BeginArea(new Rect(Mathf.Max(15,Screen.width-245),15,230,210),GUI.skin.box);
            GUILayout.Label("TF-ART-04 | Face cosmetic");
            GUILayout.Label("Style: "+selected);
            if(GUILayout.Button("Opaque shades"))Apply(Style.Shades);
            if(GUILayout.Button("Goggles"))Apply(Style.Goggles);
            if(GUILayout.Button("Full face cover"))Apply(Style.Cover);
            if(Parts.Any(r=>r.name=="Face_Hood") && GUILayout.Button("Cloth hood"))Apply(Style.Hood);
            if(GUILayout.Button("Remove"))Apply(Style.None);
            if(GUILayout.Button("Hit reaction"))GetComponent<ArtEquipmentPreview>().TriggerHitVisual();
            GUILayout.EndArea();
        }
    }
}
