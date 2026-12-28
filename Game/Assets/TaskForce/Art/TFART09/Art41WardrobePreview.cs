using System;
using System.Linq;
using UnityEngine;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.DistancePreview
{
    /// <summary>Art-only garment and cosmetic accessory selection. No item database or game state.</summary>
    [DefaultExecutionOrder(190)]
    public sealed class Art41WardrobePreview : MonoBehaviour
    {
        [Serializable] public sealed class Surface {public Mesh near,far;public Material[] materials;}
        public const string Basic="appearance.basic",Light="appearance.light-jacket",Padded="appearance.padded-jacket";
        public const string DefaultHead="head.default",Hood="head.hood",Cap="head.cloth-cap";
        [SerializeField] DistanceMeshPreview lod;
        [SerializeField] ArtEquipmentPreview equipment;
        [SerializeField] FaceAccessoryPreview face;
        [SerializeField] SkinnedMeshRenderer baseRenderer,coatRenderer,bagRenderer,capRenderer;
        [SerializeField] Surface original,withoutCoat,padded,bag,cap;
        [SerializeField] new Surface light;
        [SerializeField] string originalDecorativeLayer,originalHeld;
        [SerializeField] FaceAccessoryPreview.Style originalHead;
        [SerializeField] bool originalBag;
        [SerializeField] string selected=Basic,selectedHead=DefaultHead;
        [SerializeField] bool selectedBag;
        [SerializeField] bool showControls;
        public Surface Original=>original;public Surface WithoutCoat=>withoutCoat;public Surface LightCoat=>light;public Surface PaddedCoat=>padded;public Surface Bag=>bag;public Surface CapSurface=>cap;
        public string Selected=>selected;public string SelectedHead=>selectedHead;public bool SelectedBag=>selectedBag;
        public SkinnedMeshRenderer BaseRenderer=>baseRenderer;public SkinnedMeshRenderer CoatRenderer=>coatRenderer;public SkinnedMeshRenderer BagRenderer=>bagRenderer;public SkinnedMeshRenderer CapRenderer=>capRenderer;
        public void Configure(DistanceMeshPreview d,ArtEquipmentPreview e,FaceAccessoryPreview f,SkinnedMeshRenderer b,SkinnedMeshRenderer c,SkinnedMeshRenderer accessories,SkinnedMeshRenderer headwear,Surface orig,Surface stripped,Surface thin,Surface thick,Surface satchel,Surface capSurface,string layer,string held,FaceAccessoryPreview.Style head,bool hasOriginalBag,bool gui)
        {lod=d;equipment=e;face=f;baseRenderer=b;coatRenderer=c;bagRenderer=accessories;capRenderer=headwear;original=orig;withoutCoat=stripped;light=thin;padded=thick;bag=satchel;cap=capSurface;originalDecorativeLayer=layer;originalHeld=held;originalHead=head;originalBag=hasOriginalBag;showControls=gui;}
        void Set(SkinnedMeshRenderer renderer,Surface src)
        {var p=lod.Parts.Single(x=>x.renderer==renderer);p.nearMesh=src.near;p.farMesh=src.far;renderer.sharedMaterials=src.materials;}
        public bool Apply(string style,string head,bool satchel)
        {
            bool known=style==Basic||style==Light||style==Padded;bool knownHead=head==DefaultHead||head==Hood||head==Cap;
            selected=known?style:Basic;selectedHead=knownHead?head:DefaultHead;selectedBag=satchel;
            bool baseline=selected==Basic;var chosen=selected==Padded?padded:light;
            // Existing cosmetic layer restored exactly in basic mode; alternative textiles replace that layer.
            equipment.ApplyEquipment(baseline?originalDecorativeLayer:null,baseline?originalHeld:null);
            Set(baseRenderer,baseline?original:withoutCoat);Set(coatRenderer,chosen);Set(bagRenderer,bag);Set(capRenderer,cap);
            baseRenderer.enabled=true;coatRenderer.enabled=!baseline;bagRenderer.enabled=satchel&&!(baseline&&originalBag);capRenderer.enabled=selectedHead==Cap&&!(baseline&&!string.IsNullOrEmpty(originalDecorativeLayer));
            bool faceOk=face.Apply(selectedHead==DefaultHead?originalHead:FaceAccessoryPreview.Style.Hood);
            lod.Apply(lod.IsFar);return known&&knownHead&&faceOk;
        }
        public void Restore()=>Apply(Basic,DefaultHead,false);
        void Start()=>Apply(selected,selectedHead,selectedBag);
        void OnGUI()
        {
            if(!showControls)return;
            GUILayout.BeginArea(new Rect(15,15,210,260),GUI.skin.box);GUILayout.Label("ART41 | Clothing preview only");
            if(GUILayout.Button("Original class outfit"))Apply(Basic,selectedHead,selectedBag);
            if(GUILayout.Button("Light textile jacket"))Apply(Light,selectedHead,selectedBag);
            if(GUILayout.Button("Padded textile jacket"))Apply(Padded,selectedHead,selectedBag);
            if(GUILayout.Button("Hood"))Apply(selected,Hood,selectedBag);
            if(GUILayout.Button("Hood + cosmetic cap"))Apply(selected,Cap,selectedBag);
            if(GUILayout.Button(selectedBag?"Remove satchel":"Display satchel"))Apply(selected,selectedHead,!selectedBag);
            GUILayout.EndArea();
        }
    }
}
