using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.LightingPreview
{
    public static class BuildWeather42
    {
        const string Root="Assets/TaskForce/Art/TFART42";
        public static void Build()
        {
            var old=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART36/TFART36_Preview.unity");EditorSceneManager.SaveScene(old,Root+"/TFART42_Preview.unity",true);
            var scene=EditorSceneManager.OpenScene(Root+"/TFART42_Preview.unity");
            var look=Object.FindFirstObjectByType<Art36LookPreview>();var cam=Object.FindFirstObjectByType<Camera>();var sun=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Single(l=>l.type==LightType.Directional&&l.name!="Cool sky fill");
            var layer=new GameObject("ART42 cosmetic weather layer");layer.AddComponent<MeshFilter>();var renderer=layer.AddComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.enabled=false;
            var m=new Material(Shader.Find("TaskForce/Art/Weather42"));AssetDatabase.CreateAsset(m,Root+"/Weather42.mat");renderer.sharedMaterial=m;
            var weather=new GameObject("ART42 visual weather comparison").AddComponent<Art42WeatherPreview>();weather.Configure(look,cam,sun,renderer);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene(Root+"/TFART42_Preview.unity");
            var camera=Object.FindFirstObjectByType<Camera>();camera.aspect=16f/9;var weather=Object.FindFirstObjectByType<Art42WeatherPreview>();var look=Object.FindFirstObjectByType<Art36LookPreview>();
            var folder="../Docs/Art/TFART42";var frames="../TestResults/art42-frames";Directory.CreateDirectory(frames);
            foreach(var mode in System.Enum.GetValues(typeof(Art42WeatherPreview.Weather)).Cast<Art42WeatherPreview.Weather>())
            {
                weather.Apply(mode,mode==Art42WeatherPreview.Weather.Rain,false);weather.Tick(.7f);Render(camera,folder+"/"+mode+".png",1920,1080);
                if(mode==Art42WeatherPreview.Weather.Snow||mode==Art42WeatherPreview.Weather.Rain){weather.Apply(mode,mode==Art42WeatherPreview.Weather.Rain,true);Render(camera,folder+"/"+mode+"_Low.png",1920,1080);}
            }
            weather.Apply(Art42WeatherPreview.Weather.Clear,true,false);Render(camera,folder+"/Clear_Night.png",1920,1080);
            for(int i=0;i<80;i++)
            {
                var mode=i<40?Art42WeatherPreview.Weather.Snow:Art42WeatherPreview.Weather.Rain;
                if(i==0||i==40)weather.Apply(mode,i>=40,false);
                weather.Tick(i*.05f);Render(camera,frames+"/"+i.ToString("D3")+".png",1280,720);System.Threading.Thread.Sleep(15);
            }
            look.Restore();Debug.Log("TFART42_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera c,string path,int w,int h)
        {
            var t=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);t.Create();c.targetTexture=t;var request=new RenderPipeline.StandardRequest{destination=t};RenderPipeline.SubmitRenderRequest(c,request);RenderPipeline.SubmitRenderRequest(c,request);RenderTexture.active=t;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;t.Release();Object.DestroyImmediate(t);Object.DestroyImmediate(im);
        }
    }
}
