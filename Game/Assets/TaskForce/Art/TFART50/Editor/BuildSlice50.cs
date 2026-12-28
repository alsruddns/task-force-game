using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.CompareBodies;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.SlicePreview
{
    public static class BuildSlice50
    {
        const string Root="Assets/TaskForce/Art/TFART50";
        const string Docs="../Docs/Art/TFART50";
        static readonly string[] ModelNames={"Ethan26","Claire26","Noah33","Alex33","Marcus34","Owen34","Victor35","Raven35"};
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART45/TFART45_Preview.unity");EditorSceneManager.SaveScene(scene,Root+"/TFART50_Preview.unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/TFART50_Preview.unity");
            var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var fx=UnityEngine.Object.FindFirstObjectByType<Art45FeedbackPreview>();
            var actors=ModelNames.Select(GameObject.Find).ToArray();if(actors.Any(a=>a==null))throw new Exception("Missing original prototype");
            foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))a.gameObject.SetActive(actors.Contains(a.gameObject));
            for(int i=0;i<actors.Length;i++)
            {
                var g=actors[i];g.transform.SetPositionAndRotation(new Vector3(8.6f+(i%4)*2.5f+(i/4)*.55f,.04f,.8f+(i/4)*2.2f+(i%3)*.28f),Quaternion.Euler(0,-90,0));
                var old=g.GetComponent<ComparisonGaitPreview>();if(old!=null)old.enabled=false;
                var track=g.GetComponent<VisualGaitTransitionPreview>();if(track==null)throw new Exception("Missing gait");
            }
            // Existing debug widgets are suppressed in this separate study; direct look and feedback still invoked.
            look.enabled=false;fx.enabled=false;
            var study=new GameObject("ART50 visual-only composition").AddComponent<Art50Slice>();
            study.Configure(actors,c,look,fx,AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TaskForce/Art/TFART44/PortraitAtlas.png"),AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TaskForce/Art/TFART43/IconAtlas.png"));
            PlaceCamera(c,false);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        static void PlaceCamera(Camera c,bool close)
        {
            Vector3 center=new Vector3(8.2f,.35f,2.1f);
            c.transform.position=center+(close?new Vector3(16,22,-30):new Vector3(11,29,-19));
            c.transform.LookAt(center);c.orthographicSize=close?6.8f:15.5f;c.aspect=16f/9;
        }
        class Proxy{public SkinnedMeshRenderer source;public Mesh mesh;public Transform visual;}
        static Proxy[] CaptureProxies(GameObject[] a)
        {
            return a.SelectMany(g=>g.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>{
                var g=new GameObject("Capture-only baked "+r.name);g.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);
                var m=new Mesh();r.BakeMesh(m,false);g.AddComponent<MeshFilter>().sharedMesh=m;var mr=g.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;r.enabled=false;
                return new Proxy{source=r,mesh=m,visual=g.transform};
            }).ToArray();
        }
        static void Bake(Proxy[] p){foreach(var r in p){r.source.BakeMesh(r.mesh,false);r.visual.SetPositionAndRotation(r.source.transform.position,r.source.transform.rotation);}}
        static void Dispose(Proxy[] p){foreach(var r in p){r.source.enabled=true;UnityEngine.Object.DestroyImmediate(r.mesh);UnityEngine.Object.DestroyImmediate(r.visual.gameObject);}}
        static void Render(Camera c,RenderTexture rt,Texture2D im,string path,bool warm=false)
        {
            c.targetTexture=rt;var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);if(warm)RenderPipeline.SubmitRenderRequest(c,req);
            RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;
        }
        public static void CaptureCloth51()
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var prior=QualitySettings.renderPipeline;
            const string output="../Docs/Art/TFART51";
            try{
                for(int i=0;i<2;i++){
                    string label=i==0?"Before":"After";EditorSceneManager.OpenScene(i==0?Root+"/TFART50_Preview.unity":"Assets/TaskForce/Art/TFART51/TFART51_Preview.unity");
                    var study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();var c=study.View;var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();look.Apply(true,false,false);
                    study.SetManual(true);study.Initialize();foreach(var g in study.Actors)g.GetComponent<DistanceMeshPreview>().Apply(false);
                    var proxies=CaptureProxies(study.Actors);var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                    study.BuildHud(1920,1080);Canvas.ForceUpdateCanvases();
                    for(int f=0;f<=125;f++){
                        study.Advance(f*.05f,.05f);
                        if(f==43){
                            Bake(proxies);var position=study.Actors[0].transform.position+Vector3.up*.94f;
                            c.transform.position=position+new Vector3(-18,12,-8);c.transform.LookAt(position);c.orthographicSize=1.45f;
                            study.BuildHud(1920,1080);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/Walk_"+label+".png",true);
                        }
                    }
                    Bake(proxies);PlaceCamera(c,false);study.BuildHud(1920,1080);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/RTS_"+label+".png",true);
                    var center=study.Actors[0].transform.position+Vector3.up*.91f;c.transform.position=center+new Vector3(-18,10,-8);c.transform.LookAt(center);c.orthographicSize=1.45f;
                    study.BuildHud(1920,1080);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/Idle_"+label+".png",true);
                    c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);Dispose(proxies);look.Restore();
                }
                Debug.Log("TFART51_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureClinic52()
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var prior=QualitySettings.renderPipeline;
            const string output="../Docs/Art/TFART52";
            try{
                for(int j=0;j<2;j++){
                    string label=j==0?"Before":"After";EditorSceneManager.OpenScene(j==0?"Assets/TaskForce/Art/TFART51/TFART51_Preview.unity":"Assets/TaskForce/Art/TFART52/TFART52_Preview.unity");
                    var study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();var c=study.View;var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();
                    study.SetManual(true);study.Initialize();foreach(var a in study.Actors)a.GetComponent<DistanceMeshPreview>().Apply(false);
                    for(int f=0;f<=126;f++)study.Advance(f*.05f,.05f);
                    var proxies=CaptureProxies(study.Actors);Bake(proxies);var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                    for(int i=0;i<2;i++){
                        bool night=i==1;string mode=night?"Night":"Day";look.Apply(true,night,false);
                        PlaceCamera(c,false);study.BuildHud(1920,1080,night);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/RTS_"+mode+"_"+label+".png",true);
                        var center=new Vector3(22.0f,3.8f,15.1f);c.transform.position=center+new Vector3(-18,27,-31);c.transform.LookAt(center);c.orthographicSize=8.8f;
                        study.BuildHud(1920,1080,night);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/Clinic_"+mode+"_"+label+".png",true);
                    }
                    c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);Dispose(proxies);look.Restore();
                }
                Debug.Log("TFART52_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureProps53()
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var prior=QualitySettings.renderPipeline;
            const string output="../Docs/Art/TFART53";
            try{
                for(int j=0;j<2;j++){
                    string label=j==0?"Before":"After";EditorSceneManager.OpenScene(j==0?"Assets/TaskForce/Art/TFART52/TFART52_Preview.unity":"Assets/TaskForce/Art/TFART53/TFART53_Preview.unity");
                    var study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();var c=study.View;var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();look.Apply(true,false,false);
                    study.SetManual(true);study.Initialize();foreach(var a in study.Actors)a.GetComponent<DistanceMeshPreview>().Apply(false);
                    for(int f=0;f<=126;f++)study.Advance(f*.05f,.05f);
                    var proxies=CaptureProxies(study.Actors);Bake(proxies);var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                    PlaceCamera(c,false);study.BuildHud(1920,1080);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/RTS_"+label+".png",true);
                    var center=new Vector3(27,.95f,-3.1f);c.transform.position=center+new Vector3(19,18,14);c.transform.LookAt(center);c.orthographicSize=3.7f;
                    study.BuildHud(1920,1080);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/Van_"+label+".png",true);
                    center=new Vector3(5.65f,.39f,8.75f);c.transform.position=center+new Vector3(10,16,-13);c.transform.LookAt(center);c.orthographicSize=1.65f;
                    study.BuildHud(1920,1080);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,output+"/Props_"+label+".png",true);
                    c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);Dispose(proxies);look.Restore();
                }
                Debug.Log("TFART53_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void Stills()=>Capture(false);
        public static void Movie()=>Capture(true);
        static void Capture(bool movie)
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var previous=QualitySettings.renderPipeline;
            try{
                EditorSceneManager.OpenScene(Root+"/TFART50_Preview.unity");var study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();var c=study.View;var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();look.Apply(true,false,false);
                study.SetManual(true);study.Initialize();
                foreach(var a in study.Actors)a.GetComponent<DistanceMeshPreview>().Apply(false);
                var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();
                var proxies=CaptureProxies(study.Actors);
                File.WriteAllText(Docs+"/geometry_metrics.txt",$"Visible actors {study.Actors.Length}, environment static renderers {env.Length}, {env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3)} tris; actor near skin renderers {proxies.Length}, {proxies.Sum(p=>p.mesh.triangles.Length/3)} tris; max 1 active abstract feedback mesh (48 tris low); HUD existing immutable 512² portrait and 256² icon atlases. Actual offscreen visual scene, not FPS.");
                int w=movie?1280:1920,h=movie?720:1080;
                var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;
                var im=new Texture2D(w,h,TextureFormat.RGB24,false);
                study.BuildHud(w,h);Canvas.ForceUpdateCanvases();
                if(movie){
                    var frames="../TestResults/art50-frames";Directory.CreateDirectory(frames);PlaceCamera(c,false);
                    for(int f=0;f<200;f++){
                        float t=f*.05f;
                        // Render actual walking/idle pose at each sampled frame, fixed elevated camera.
                        study.Advance(t,.05f);Bake(proxies);Render(c,rt,im,frames+"/"+f.ToString("D3")+".png",f==0);System.Threading.Thread.Sleep(12);
                    }
                }else{
                    for(int f=0;f<126;f++)study.Advance(f*.05f,.05f);
                    Bake(proxies);PlaceCamera(c,false);Render(c,rt,im,Docs+"/Slice_RTS.png",true);
                    PlaceCamera(c,true);study.BuildHud(w,h);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,Docs+"/Slice_Close.png",true);
                }
                c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);Dispose(proxies);look.Restore();
                Debug.Log("TFART50_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
        }
    }
}
