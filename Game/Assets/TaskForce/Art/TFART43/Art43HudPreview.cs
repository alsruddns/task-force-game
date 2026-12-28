using UnityEngine;
using UnityEngine.UI;
namespace TaskForce.Art.IconPreview
{
    /// <summary>Standalone art mock-up. Static illustrative values, no binding or gameplay input.</summary>
    public sealed class Art43HudPreview : MonoBehaviour
    {
        public static readonly string[] IconIds={"health","energy","stamina","clock","sun","fog","snow","rain","inventory","campfire","recovery","settings","save","map","journal","sound"};
        [SerializeField] Texture2D atlas;
        [SerializeField] Camera view;
        public Texture2D Atlas=>atlas;
        Canvas canvas;RectTransform root;Font font;
        public int Width{get;private set;} public int Height{get;private set;}
        public bool Catalog{get;private set;} public bool Light{get;private set;}
        static Color Dark=new Color(.075f,.095f,.115f,.93f),Shade=new Color(.14f,.17f,.20f,.97f),TextLight=new Color(.90f,.93f,.95f),TextDark=new Color(.12f,.16f,.20f),PanelLight=new Color(.86f,.88f,.89f,.96f);
        static Color[] LightAccents={new Color(.50f,.18f,.16f),new Color(.15f,.34f,.53f),new Color(.32f,.39f,.12f)};
        static Color[] Accents={new Color(.86f,.49f,.46f),new Color(.59f,.78f,.96f),new Color(.77f,.84f,.56f)};
        public static Rect? Uv(string id)
        {int i=System.Array.IndexOf(IconIds,id);return i<0?(Rect?)null:new Rect((i%4)*.25f,(3-i/4)*.25f,.25f,.25f);}
        public void Configure(Texture2D texture,Camera camera){atlas=texture;view=camera;}
        public void Build(int width,int height,bool catalog,bool light)
        {
            Width=width;Height=height;Catalog=catalog;Light=light;
            if(root!=null){root.gameObject.SetActive(false);if(Application.isPlaying)Destroy(root.gameObject);else DestroyImmediate(root.gameObject);}
            var g=new GameObject("ART43 preview canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));g.transform.SetParent(transform,false);
            canvas=g.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=view;canvas.planeDistance=view.nearClipPlane+.5f;canvas.sortingOrder=100;
            g.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;g.GetComponent<CanvasScaler>().scaleFactor=1;
            root=g.GetComponent<RectTransform>();font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if(catalog)BuildCatalog(width,height);else BuildHud(width,height);
            Canvas.ForceUpdateCanvases();
        }
        RectTransform Element(string name,RectTransform parent,float x,float y,float w,float h)
        {
            var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);
            var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        RectTransform Panel(RectTransform parent,float x,float y,float w,float h,Color color)
        {var r=Element("Panel",parent,x,y,w,h);var im=r.gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;return r;}
        void Label(RectTransform parent,string label,float x,float y,float w,float h,int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft)
        {var r=Element("Label "+label,parent,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.text=label;t.font=font;t.fontSize=size;t.color=color;t.alignment=anchor;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;}
        void Icon(RectTransform parent,string id,float x,float y,float px,Color color)
        {var r=Element("Icon "+id,parent,x,y,px,px);var im=r.gameObject.AddComponent<RawImage>();im.texture=atlas;im.uvRect=Uv(id).Value;im.color=color;im.raycastTarget=false;}
        void BuildCatalog(int w,int h)
        {
            var bg=Light?new Color(.86f,.88f,.89f):new Color(.075f,.095f,.115f);var fg=Light?TextDark:TextLight;var card=Light?new Color(.94f,.95f,.96f):Shade;
            Panel(root,0,0,w,h,bg);Label(root,"TASK FORCE / SYMBOL LIBRARY",32,18,w-64,38,24,fg);
            Label(root,Light?"LIGHT SURFACE  •  ORIGINAL ICONS":"DARK SURFACE  •  ORIGINAL ICONS",32,54,w-64,28,15,fg);
            float cw=(w-64-3*12)/4f,ch=(h-112-3*10)/4f;
            for(int i=0;i<IconIds.Length;i++)
            {
                var p=Panel(root,32+(i%4)*(cw+12),96+(i/4)*(ch+10),cw,ch,card);
                Label(p,IconIds[i].ToUpperInvariant(),12,7,cw-20,22,15,fg);
                float y=Mathf.Max(30,(ch-48)*.55f);
                Icon(p,IconIds[i],12,y+12,24,fg);Icon(p,IconIds[i],57,y+8,32,fg);Icon(p,IconIds[i],112,y,48,fg);
                Label(p,"24",12,y+48,30,20,11,fg);Label(p,"32",57,y+48,30,20,11,fg);Label(p,"48",112,y+48,40,20,11,fg);
            }
        }
        void BuildHud(int w,int h)
        {
            const int margin=18;var fg=Light?TextDark:TextLight;var bg=Light?PanelLight:Dark;var barbg=Light?new Color(.70f,.73f,.76f):Shade;
            var status=Panel(root,margin,margin,244,114,bg);Label(status,"SQUAD / PREVIEW",12,5,220,23,13,fg);
            string[] keys={"health","energy","stamina"};string[] values={"HP  250 / 300","MP  170 / 200","STA  72 / 100"};float[] fill={.83f,.85f,.72f};
            for(int i=0;i<3;i++){float y=29+i*26;var accent=Light?LightAccents[i]:Accents[i];Icon(status,keys[i],8,y,24,accent);Label(status,values[i],38,y,124,24,13,fg);Panel(status,161,y+9,70,5,barbg);Panel(status,161,y+9,70*fill[i],5,accent);}
            var clock=Panel(root,w/2f-99,margin,198,44,bg);Icon(clock,"clock",9,6,32,fg);Label(clock,"18:40",45,0,63,44,17,fg);Icon(clock,"sun",112,6,32,fg);Label(clock,"CLEAR",146,0,50,44,11,fg);
            var utility=Panel(root,w-margin-134,margin,134,44,bg);Icon(utility,"settings",4,6,32,fg);Icon(utility,"save",48,6,32,fg);Icon(utility,"sound",92,6,32,fg);
            var inv=Panel(root,margin,h-margin-83,240,83,bg);Label(inv,"ITEMS / SAMPLE",12,3,190,21,12,fg);string[] icons={"inventory","campfire","recovery"};string[] names={"Bag","Campfire","Recovery"};
            for(int i=0;i<3;i++){float x=16+i*78;Icon(inv,icons[i],x+15,24,32,fg);Label(inv,names[i],x,56,64,23,11,fg,TextAnchor.MiddleCenter);}
            var right=Panel(root,w-margin-126,h-margin-58,126,58,bg);Icon(right,"map",9,5,32,fg);Icon(right,"journal",74,5,32,fg);Label(right,"Map",3,34,44,19,11,fg,TextAnchor.MiddleCenter);Label(right,"Journal",64,34,56,19,11,fg,TextAnchor.MiddleCenter);
            Label(root,"ART MOCKUP / NOT GAMEPLAY",w/2f-130,h-29,260,22,11,fg,TextAnchor.MiddleCenter);
        }
        void Start()=>Build(Screen.width,Screen.height,false,false);
        void Update(){if(Screen.width!=Width||Screen.height!=Height)Build(Screen.width,Screen.height,Catalog,Light);}
        public void ToggleCatalog()=>Build(Width,Height,!Catalog,Light);
        public void TogglePalette()=>Build(Width,Height,Catalog,!Light);
    }
}
