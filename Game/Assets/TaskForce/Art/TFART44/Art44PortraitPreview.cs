using UnityEngine;
using UnityEngine.UI;
using TaskForce.Art.IconPreview;
namespace TaskForce.Art.PortraitPreview
{
    // Standalone presentation mockup: values/roles are illustrative labels, no save/game/account binding.
    public sealed class Art44PortraitPreview : MonoBehaviour
    {
        public static readonly string[] Names={"Ethan","Claire","Noah","Alex","Marcus","Owen","Victor","Logan","Raven"};
        static readonly string[] Roles={"Rifleman","Medical officer","Scout","Communications","Machine gunner","Engineer","Javelin","Suppression","Sniper"};
        [SerializeField] Texture2D portraits,icons;
        [SerializeField] Camera view;
        RectTransform root;
        Font font;
        public Texture2D Portraits=>portraits;
        public Texture2D Icons=>icons;
        public int Width{get;private set;} public int Height{get;private set;}
        static readonly Color Base=new Color(.072f,.094f,.112f),Card=new Color(.13f,.16f,.18f),Line=new Color(.24f,.30f,.34f),Fg=new Color(.92f,.95f,.96f),Muted=new Color(.65f,.72f,.75f),Accent=new Color(.49f,.76f,.76f);
        public static Rect? Uv(string name)
        {int i=System.Array.IndexOf(Names,name);return i<0?(Rect?)null:new Rect(((i%3)*160+8)/512f,1-((i/3)*160+152)/512f,144/512f,144/512f);}
        public void Configure(Texture2D portraitAtlas,Texture2D iconAtlas,Camera camera){portraits=portraitAtlas;icons=iconAtlas;view=camera;}
        RectTransform Element(string name,RectTransform parent,float x,float y,float w,float h)
        {var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        RectTransform Panel(RectTransform parent,float x,float y,float w,float h,Color color)
        {var r=Element("Panel",parent,x,y,w,h);var im=r.gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;return r;}
        void Label(RectTransform p,string s,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)
        {var r=Element("Label "+s,p,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.text=s;t.font=font;t.fontSize=size;t.color=color;t.alignment=align;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;}
        void Picture(RectTransform p,string id,float x,float y,float size,bool portrait)
        {var r=Element((portrait?"Portrait ":"Icon ")+id,p,x,y,size,size);var im=r.gameObject.AddComponent<RawImage>();im.texture=portrait?portraits:icons;im.uvRect=portrait?Uv(id).Value:Art43HudPreview.Uv(id).Value;im.raycastTarget=false;}
        public void Build(int w,int h)
        {
            Width=w;Height=h;
            if(root!=null){root.gameObject.SetActive(false);if(Application.isPlaying)Destroy(root.gameObject);else DestroyImmediate(root.gameObject);}
            var g=new GameObject("ART44 portrait canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));g.transform.SetParent(transform,false);
            var canvas=g.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view;canvas.planeDistance=view.nearClipPlane+.5f;canvas.sortingOrder=100;
            g.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            root=g.GetComponent<RectTransform>();font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Panel(root,0,0,w,h,Base);float content=Mathf.Min(w-48,1160),x=(w-content)*.5f,top=h>850?110:54,cw=(content-24)/3;
            Label(root,"TASK FORCE  /  PERSONNEL",x,top-36,content,30,24,Fg);Label(root,"ROSTER REFERENCE  •  9 CHARACTERS  •  ART PREVIEW",x,top,content,22,12,Muted);
            float rowH=h>850?145:108,gridY=top+34;
            for(int i=0;i<9;i++)
            {
                var p=Panel(root,x+i%3*(cw+12),gridY+i/3*(rowH+8),cw,rowH,Card);
                if(i==1)Panel(p,0,0,3,rowH,Accent);
                Picture(p,Names[i],8,(rowH-96)/2,96,true);
                Label(p,Names[i],116,10,cw-124,30,20,Fg);Label(p,Roles[i],116,41,cw-124,22,13,Muted);
            }
            float lower=gridY+3*(rowH+8)+7,recordH=110;
            var record=Panel(root,x,lower,content,recordH,Card);
            Picture(record,"Claire",12,7,96,true);Label(record,"PERSONAL RECORD  /  SAMPLE",122,5,content-144,24,13,Accent);
            Label(record,"Claire",122,31,170,28,21,Fg);Label(record,"Medical officer",122,65,170,20,13,Muted);
            Picture(record,"health",Mathf.Min(305,content*.34f),34,32,false);Label(record,"Healing  2,400",Mathf.Min(305,content*.34f)+39,30,170,34,15,Fg);
            Picture(record,"journal",Mathf.Min(500,content*.55f),34,32,false);Label(record,"Example  /  Returned",Mathf.Min(500,content*.55f)+39,30,250,34,15,Fg);
            Label(record,"Illustrative values and layout only",Mathf.Min(305,content*.34f),65,content*.55f,22,12,Muted);
            float strip=lower+recordH+10;Label(root,"HUD SCALE / 48 PX",x,strip,content,20,12,Muted);
            float sw=(content-8*6)/9;
            for(int i=0;i<9;i++){var p=Panel(root,x+i*(sw+6),strip+23,sw,70,Card);Picture(p,Names[i],(sw-48)/2,2,48,true);Label(p,Names[i],0,50,sw,18,11,Fg,TextAnchor.MiddleCenter);}
            Canvas.ForceUpdateCanvases();
        }
        void Start()=>Build(Screen.width,Screen.height);
        void Update(){if(Screen.width!=Width||Screen.height!=Height)Build(Screen.width,Screen.height);}
    }
}
