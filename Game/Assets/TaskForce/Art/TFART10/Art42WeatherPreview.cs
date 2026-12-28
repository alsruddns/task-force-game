using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.LightingPreview
{
    /// <summary>Scene-only illustrative weather. No simulation, collision, visibility, weather gameplay or shared state.</summary>
    public sealed class Art42WeatherPreview : MonoBehaviour
    {
        public enum Weather { Clear, Fog, Snow, Rain }
        [SerializeField] Art36LookPreview look;
        [SerializeField] Camera view;
        [SerializeField] Light sun;
        [SerializeField] MeshRenderer surface;
        Mesh mesh;
        Vector3[] vertices;
        Color[] colors;
        Vector2[] uv;
        int[] indices;
        const int Capacity=420;
        public Weather Current{get;private set;}
        public bool Low{get;private set;}
        public bool Night{get;private set;}
        public int Count{get;private set;}
        public MeshRenderer Surface=>surface;
        public void Configure(Art36LookPreview source,Camera camera,Light key,MeshRenderer layer)
        {look=source;view=camera;sun=key;surface=layer;}
        public void Apply(Weather weather,bool night,bool low)
        {
            Current=weather;Night=night;Low=low;
            look.Apply(true,night,low);
            Count=low?0:weather==Weather.Snow?320:weather==Weather.Rain?420:0;
            surface.enabled=Count>0;
            float fogNear=RenderSettings.fogStartDistance,fogFar=RenderSettings.fogEndDistance;
            if(weather!=Weather.Clear)
            {
                // Static atmospheric tint only, not a weather visibility rule.
                float start=weather==Weather.Fog?58:weather==Weather.Snow?74:80;
                RenderSettings.fogStartDistance=Mathf.Min(fogNear,start);
                RenderSettings.fogEndDistance=Mathf.Min(fogFar,weather==Weather.Fog?180:weather==Weather.Snow?205:200);
                RenderSettings.fogColor=night?new Color(.24f,.30f,.38f):weather==Weather.Snow?new Color(.66f,.70f,.73f):new Color(.51f,.57f,.61f);
                view.backgroundColor=RenderSettings.fogColor;
                sun.intensity*=weather==Weather.Fog?.79f:weather==Weather.Snow?.90f:.68f;
            }
            Tick(0);
        }
        static float Rand(int i,int salt)
        {
            uint x=unchecked((uint)(i*747796405+salt*2891336453L));x=(x^(x>>16))*2246822519u;x^=x>>13;return (x&0xffffff)/16777216f;
        }
        void Init()
        {
            if(mesh!=null)return;
            mesh=new Mesh{name="ART42 transient illustrative weather"};mesh.MarkDynamic();surface.GetComponent<MeshFilter>().sharedMesh=mesh;
            vertices=new Vector3[Capacity*4];colors=new Color[Capacity*4];uv=new Vector2[Capacity*4];indices=new int[Capacity*6];
            for(int i=0;i<Capacity;i++){int b=i*4,j=i*6;uv[b]=new Vector2(0,0);uv[b+1]=new Vector2(0,1);uv[b+2]=new Vector2(1,1);uv[b+3]=new Vector2(1,0);indices[j]=b;indices[j+1]=b+1;indices[j+2]=b+2;indices[j+3]=b;indices[j+4]=b+2;indices[j+5]=b+3;}
        }
        public void Tick(float seconds)
        {
            if(Count==0)return;Init();
            bool snow=Current==Weather.Snow;float h=view.orthographicSize,w=h*view.aspect;
            surface.transform.SetPositionAndRotation(view.transform.position+view.transform.forward*(view.nearClipPlane+.8f),view.transform.rotation);
            for(int i=0;i<Count;i++)
            {
                float depth=Rand(i,3),speed=snow?(.04f+.08f*depth):(.45f+.3f*depth);
                float x=(Mathf.Repeat(Rand(i,1)+seconds*(snow?.10f:.15f)+ (snow?Mathf.Sin(seconds*1.4f+i)*.008f:0),1)*2-1)*w*1.06f;
                float y=(Mathf.Repeat(Rand(i,2)-seconds*speed,1)*2-1)*h*1.08f;
                float width=h*(snow?Mathf.Lerp(.0018f,.0047f,depth):.00145f),length=h*(snow?Mathf.Lerp(.0025f,.0065f,depth):Mathf.Lerp(.015f,.040f,depth));
                var axis=new Vector3(snow?-.28f:-.30f,1,0)*length;var side=new Vector3(1,snow?.28f:.30f,0)*width;
                var c=new Vector3(x,y,0);int b=i*4;
                vertices[b]=c-axis-side;vertices[b+1]=c+axis-side;vertices[b+2]=c+axis+side;vertices[b+3]=c-axis+side;
                var tint=snow?new Color(.93f,.96f,1,.40f+.45f*depth):new Color(.70f,.81f,.94f,.27f+.27f*depth);
                for(int j=0;j<4;j++)colors[b+j]=tint;
            }
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetIndices(indices,0,Count*6,MeshTopology.Triangles,0,true);
        }
        void Start()=>Apply(Weather.Clear,false,false);
        void OnGUI(){GUILayout.BeginArea(new Rect(Screen.width-235,15,220,195),GUI.skin.box);GUILayout.Label("TF-ART-42 visual weather");foreach(Weather w in System.Enum.GetValues(typeof(Weather)))if(GUILayout.Button(w.ToString()))Apply(w,Night,Low);if(GUILayout.Button(Night?"Day":"Night"))Apply(Current,!Night,Low);if(GUILayout.Button(Low?"Standard FX":"Low FX"))Apply(Current,Night,!Low);GUILayout.EndArea();}
        void LateUpdate()=>Tick(Time.time);
        void OnDestroy(){if(mesh!=null)Destroy(mesh);}
    }
}
