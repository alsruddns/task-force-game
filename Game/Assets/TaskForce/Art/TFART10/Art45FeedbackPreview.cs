using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.LightingPreview
{
    /// <summary>Decorative standalone demonstration. No health, item, level, illumination or fire simulation.</summary>
    public sealed class Art45FeedbackPreview : MonoBehaviour
    {
        [SerializeField] Camera view;
        [SerializeField] Transform[] anchors;
        [SerializeField] MeshRenderer[] layers;
        Mesh[] meshes;
        List<Vector3> verts=new List<Vector3>(1024);
        List<Color> colors=new List<Color>(1024);
        List<int> indices=new List<int>(2048);
        public Transform[] Anchors=>anchors;
        public MeshRenderer[] Layers=>layers;
        public bool Low{get;private set;}
        public int[] TriangleCounts{get;private set;}=new int[4];
        public bool Enabled{get;private set;}
        static Color Heal=new Color(.52f,.95f,.78f,1),Pickup=new Color(.70f,.86f,1,1),Level=new Color(1,.89f,.51f,1),Warm=new Color(1,.61f,.26f,1);
        public void Configure(Camera camera,Transform[] origins,MeshRenderer[] surface){view=camera;anchors=origins;layers=surface;}
        void Start()=>Apply(true,false);
        public void Apply(bool visible,bool low){Enabled=visible;Low=low;foreach(var r in layers)r.enabled=visible;Tick(.65f);}
        public void Tick(float seconds)
        {
            if(!Enabled){for(int i=0;i<4;i++)TriangleCounts[i]=0;return;}
            if(meshes==null){meshes=new Mesh[4];for(int i=0;i<4;i++){meshes[i]=new Mesh{name="ART45 transient feedback "+i};meshes[i].MarkDynamic();layers[i].GetComponent<MeshFilter>().sharedMesh=meshes[i];}}
            float t=Mathf.Repeat(seconds,3f)/3f,pulse=Mathf.Sin(t*Mathf.PI);
            for(int i=0;i<4;i++)
            {
                verts.Clear();colors.Clear();indices.Clear();Vector3 p=anchors[i].position;Vector3 at=p+Vector3.up*.07f;
                if(i==0)
                {
                    Ring(at,.65f+.50f*t,.075f,Low?20:36,Alpha(Heal,.48f*pulse),0,1);
                    Heart(p+Vector3.up*(2.0f+.46f*t),.35f,Alpha(Heal,.9f*pulse));
                    if(!Low)for(int j=0;j<5;j++)Diamond(p+Orbit(j,5,.63f,seconds*.25f)+Vector3.up*(.4f+Mathf.Repeat(t+j*.2f,1)*1.5f),.085f,Alpha(Heal,.65f*pulse));
                }
                else if(i==1)
                {
                    Ring(at,.46f,.07f,Low?16:28,Alpha(Pickup,.54f*pulse),.12f,.30f);
                    Ring(at,.46f,.07f,Low?16:28,Alpha(Pickup,.54f*pulse),.62f,.30f);
                    Diamond(p+Vector3.up*(1.9f+.55f*t),.36f,Alpha(Pickup,.94f*pulse),true);
                    if(!Low)for(int j=0;j<4;j++)Diamond(p+Orbit(j,4,.42f,seconds*.4f)+Vector3.up*(.55f+t*1.5f),.07f,Alpha(Pickup,.62f*pulse));
                }
                else if(i==2)
                {
                    Ring(at,.67f+t*.40f,.075f,Low?20:36,Alpha(Level,.60f*pulse),0,1);
                    if(!Low)Ring(at,.90f+t*.44f,.055f,28,Alpha(Level,.28f*pulse),0,1);
                    for(int j=0;j<2;j++)
                    {
                        Vector3 c=p+Vector3.up*(1.95f+t*.6f+j*.23f);
                        var r=view.transform.right;var u=view.transform.up;Line(c-r*.27f-u*.10f,c+u*.13f,.065f,Alpha(Level,.92f*pulse));Line(c+u*.13f,c+r*.27f-u*.10f,.065f,Alpha(Level,.92f*pulse));
                    }
                    if(!Low)for(int j=0;j<6;j++)Diamond(p+Orbit(j,6,.65f,0)+Vector3.up*(.55f+Mathf.Repeat(t+j*.16f,1)*1.25f),.065f,Alpha(Level,.55f*pulse));
                }
                else
                {
                    // Abstract warm ambience at an empty presentation marker; no actual flame physics or lighting.
                    Ring(at,.42f,.10f,Low?16:28,Alpha(Warm,.48f),0,1);
                    for(int j=0;j<(Low?3:7);j++)
                    {
                        float f=Mathf.Repeat(seconds*.75f+j*.31f,1),angle=j*2.399f;
                        Vector3 c=p+new Vector3(Mathf.Cos(angle)*.20f*(1-f),.15f+f*.74f,Mathf.Sin(angle)*.20f*(1-f));
                        Wisp(c,(.09f+(.15f*(1-f))),Alpha(Warm,Mathf.Sin(f*Mathf.PI)*.74f));
                    }
                    if(!Low)Ring(at,.84f,.04f,32,Alpha(Warm,.15f+.04f*Mathf.Sin(seconds*2)),0,1);
                }
                var m=meshes[i];m.Clear();m.SetVertices(verts);m.SetColors(colors);m.SetTriangles(indices,0,true);TriangleCounts[i]=indices.Count/3;
            }
        }
        static Color Alpha(Color c,float a){c.a=a;return c;}
        static Vector3 Orbit(int i,int count,float r,float phase){float a=(i/(float)count+phase)*Mathf.PI*2;return new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);}
        void Tri(Vector3 a,Vector3 b,Vector3 c,Color color){int n=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);colors.Add(color);colors.Add(color);colors.Add(color);indices.Add(n);indices.Add(n+1);indices.Add(n+2);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color){int n=verts.Count;verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);for(int i=0;i<4;i++)colors.Add(color);indices.Add(n);indices.Add(n+1);indices.Add(n+2);indices.Add(n);indices.Add(n+2);indices.Add(n+3);}
        void Ring(Vector3 p,float r,float width,int segments,Color c,float start,float length)
        {
            for(int j=0;j<segments;j++){float a=(start+length*j/segments)*Mathf.PI*2,b=(start+length*(j+1)/segments)*Mathf.PI*2;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var e=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));Quad(p+d*(r-width),p+d*r,p+e*r,p+e*(r-width),c);}
        }
        void Line(Vector3 a,Vector3 b,float w,Color c)
        {var side=Vector3.Cross(view.transform.forward,b-a).normalized*w*.5f;Quad(a-side,a+side,b+side,b-side,c);}
        void Diamond(Vector3 p,float s,Color c,bool outline=false)
        {var r=view.transform.right*s;var u=view.transform.up*s;if(outline){Line(p+u,p+r,.075f,c);Line(p+r,p-u,.075f,c);Line(p-u,p-r,.075f,c);Line(p-r,p+u,.075f,c);}else Quad(p+u,p+r,p-u,p-r,c);}
        void Wisp(Vector3 p,float s,Color c){var r=view.transform.right*s;var u=view.transform.up*s;Quad(p-u*.40f-r*.58f,p+r*.58f-u*.40f,p+u*.35f+r*.24f,p+u*1.9f-r*.20f,c);}
        void Heart(Vector3 p,float s,Color c)
        {
            var r=view.transform.right*s;var u=view.transform.up*s;
            Vector2[] coords={new Vector2(0,-.85f),new Vector2(-.92f,.10f),new Vector2(-.72f,.65f),new Vector2(-.30f,.82f),new Vector2(0,.48f),new Vector2(.30f,.82f),new Vector2(.72f,.65f),new Vector2(.92f,.10f)};
            for(int i=0;i<coords.Length;i++){var a=coords[i];var b=coords[(i+1)%coords.Length];Tri(p,p+r*a.x+u*a.y,p+r*b.x+u*b.y,c);}
        }
        void LateUpdate()=>Tick(Time.time);
        void OnDestroy(){if(meshes!=null)foreach(var m in meshes)if(m!=null)Destroy(m);}
        void OnGUI(){GUILayout.BeginArea(new Rect(Screen.width-235,15,220,100),GUI.skin.box);GUILayout.Label("ART45 / decorative feedback");if(GUILayout.Button(Enabled?"Hide effects":"Show effects"))Apply(!Enabled,Low);if(GUILayout.Button(Low?"Standard FX":"Low FX"))Apply(Enabled,!Low);GUILayout.EndArea();}
    }
}
