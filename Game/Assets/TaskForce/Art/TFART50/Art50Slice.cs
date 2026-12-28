using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TaskForce.Art.CompareBodies;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.PortraitPreview;
using TaskForce.Art.IconPreview;

namespace TaskForce.Art.SlicePreview
{
    // Standalone visual composition. No game state, input, stats, navigation, or gameplay rules.
    [DefaultExecutionOrder(240)]
    public sealed class Art50Slice : MonoBehaviour
    {
        public static readonly string[] Names={"Ethan","Claire","Noah","Alex","Marcus","Owen","Victor","Raven"};
        [SerializeField] GameObject[] actors;
        [SerializeField] Camera view;
        [SerializeField] Art36LookPreview look;
        [SerializeField] Art45FeedbackPreview feedback;
        [SerializeField] Texture2D portraits,icons;
        VisualGaitTransitionPreview[] tracks;
        Vector3[] initial;
        RectTransform root,roster;
        Font font;
        int width,height;
        float elapsed;
        bool setup,manual;
        public GameObject[] Actors=>actors;
        public Camera View=>view;
        public Art45FeedbackPreview Feedback=>feedback;
        public Texture2D Portraits=>portraits;
        public Texture2D Icons=>icons;
        public int Width=>width; public int Height=>height;
        public void Configure(GameObject[] models,Camera c,Art36LookPreview l,Art45FeedbackPreview f,Texture2D p,Texture2D i){actors=models;view=c;look=l;feedback=f;portraits=p;icons=i;}
        public void SetManual(bool state)=>manual=state;
        public void Initialize()
        {
            if(setup)return;
            tracks=actors.Select(a=>a.GetComponent<VisualGaitTransitionPreview>()).ToArray();initial=actors.Select(a=>a.transform.position).ToArray();
            foreach(var track in tracks){track.SetManual(true);track.Initialize();}
            feedback.Apply(false,true);setup=true;
        }
        public void Advance(float t,float dt)
        {
            Initialize();elapsed=t;
            for(int i=0;i<actors.Length;i++)
            {
                // A short authored, pedestrian-only display strip, no generated path or game controller.
                float start=1.1f+(i%3)*.23f,end=start+3.0f;
                var mode=t>=start&&t<end?VisualGaitTransitionPreview.Mode.Walk:VisualGaitTransitionPreview.Mode.Idle;
                tracks[i].SetMode(mode);tracks[i].Step(dt);
                float distance=Mathf.Clamp(t-start,0,3)*VisualGaitTransitionPreview.PreviewPace(VisualGaitTransitionPreview.Mode.Walk);
                actors[i].transform.position=initial[i]+Vector3.left*distance;
            }
            bool show=t>=5.2f&&t<7.9f;
            if(feedback.Enabled!=show)feedback.Apply(show,true);
            if(show){feedback.Anchors[0].position=actors[1].transform.position;feedback.Tick(t-5.2f);
                for(int i=1;i<feedback.Layers.Length;i++)feedback.Layers[i].enabled=false;}
        }
        static readonly Color PanelColor=new Color(.055f,.073f,.083f,.93f),Card=new Color(.105f,.133f,.15f,.94f),Fg=new Color(.93f,.95f,.94f),Muted=new Color(.70f,.77f,.78f),Mint=new Color(.55f,.81f,.73f),Gold=new Color(.85f,.75f,.49f);
        RectTransform Box(string label,RectTransform p,float x,float y,float w,float h)
        {var g=new GameObject(label,typeof(RectTransform));g.transform.SetParent(p,false);var r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;}
        RectTransform Panel(RectTransform p,float x,float y,float w,float h,Color c){var r=Box("Panel",p,x,y,w,h);var i=r.gameObject.AddComponent<Image>();i.color=c;i.raycastTarget=false;return r;}
        void TextLabel(RectTransform p,string s,float x,float y,float w,float h,int size,Color c,TextAnchor anchor=TextAnchor.MiddleLeft)
        {var r=Box("Label "+s,p,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=s;t.fontSize=size;t.alignment=anchor;t.color=c;t.raycastTarget=false;}
        void ImageAt(RectTransform p,string id,bool portrait,float x,float y,float size,Color tint)
        {var r=Box((portrait?"Portrait ":"Icon ")+id,p,x,y,size,size);var i=r.gameObject.AddComponent<RawImage>();i.texture=portrait?portraits:icons;i.uvRect=portrait?Art44PortraitPreview.Uv(id).Value:Art43HudPreview.Uv(id).Value;i.color=tint;i.raycastTarget=false;}
        public void ShowRoster(bool visible){if(roster!=null)roster.gameObject.SetActive(visible);}
        public void BuildHud(int w,int h,bool night=false)
        {
            width=w;height=h;
            if(root!=null){root.gameObject.SetActive(false);if(Application.isPlaying)Destroy(root.gameObject);else DestroyImmediate(root.gameObject);}
            var g=new GameObject("ART50 visual sample canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));g.transform.SetParent(transform,false);
            root=g.GetComponent<RectTransform>();var c=g.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=view;c.planeDistance=view.nearClipPlane+.5f;c.sortingOrder=100;
            g.GetComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            float s=h/720f,margin=16*s;
            Panel(root,margin,margin,286*s,57*s,PanelColor);
            Panel(root,margin,margin,3*s,57*s,Mint);
            TextLabel(root,"TASK FORCE  /  MAP 01",margin+12*s,margin+3*s,268*s,24*s,Mathf.RoundToInt(17*s),Fg);
            TextLabel(root,"VISUAL STUDY  •  NOT GAMEPLAY",margin+12*s,margin+29*s,268*s,19*s,Mathf.RoundToInt(12*s),Mint);
            float right=w-margin-195*s;
            var status=Panel(root,right,margin,195*s,57*s,PanelColor);
            if(!night)ImageAt(status,"sun",false,9*s,8*s,22*s,Gold);TextLabel(status,night?"NIGHT":"DAYLIGHT",36*s,7*s,100*s,24*s,Mathf.RoundToInt(13*s),Fg);
            ImageAt(status,"clock",false,9*s,31*s,18*s,Muted);TextLabel(status,"00:12  /  SAMPLE",35*s,30*s,155*s,18*s,Mathf.RoundToInt(11*s),Muted);
            roster=Box("Personnel illustrative strip",root,0,0,w,h);
            float cw=103*s,gap=6*s,strip=(cw+gap)*8-gap,left=(w-strip)/2,top=h-margin-57*s;
            for(int i=0;i<8;i++)
            {
                var card=Panel(roster,left+i*(cw+gap),top,cw,57*s,Card);
                ImageAt(card,Names[i],true,5*s,5*s,38*s,Color.white);
                TextLabel(card,Names[i],47*s,5*s,55*s,17*s,Mathf.RoundToInt(12*s),Fg);
                Panel(card,47*s,27*s,49*s,4*s,new Color(.23f,.30f,.31f));Panel(card,47*s,27*s,(i==1?33:49)*s,4*s,Mint);
                Panel(card,47*s,35*s,49*s,3*s,new Color(.23f,.30f,.31f));Panel(card,47*s,35*s,38*s,3*s,new Color(.53f,.70f,.86f));
            }
            TextLabel(roster,"8 PERSONNEL  /  ILLUSTRATIVE VALUES",left,top-23*s,strip,18*s,Mathf.RoundToInt(11*s),Fg,TextAnchor.MiddleCenter);
            Canvas.ForceUpdateCanvases();
        }
        void Start(){look.Apply(true,false,false);Initialize();if(!manual)BuildHud(Screen.width,Screen.height);}
        void OnDestroy(){if(look!=null)look.Restore();}
        void LateUpdate(){if(manual)return;if(width!=Screen.width||height!=Screen.height)BuildHud(Screen.width,Screen.height);Advance(Mathf.Min(10,elapsed+Time.deltaTime),Mathf.Min(.05f,Time.deltaTime));}
    }
}
