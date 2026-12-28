using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
using Debug=UnityEngine.Debug;

namespace TaskForce.Art.SlicePreview
{
    public static class CaptureArt61
    {
        const string Output="../Docs/Art/TFART61",Frames="../TestResults/TFART61Frames";
        sealed class Proxy{public SkinnedMeshRenderer source;public Mesh mesh;public GameObject visual;}
        [Serializable] sealed class Budget{public int backgroundRenderers,backgroundTriangles,backgroundSubmeshes,backgroundMaterials,actors,visibleSkins,skinTriangles,skinSubmeshes,skinMaterials;}
        [Serializable] sealed class Metrics{public string gpu,device,unity;public int frames,width,height,fps,stillWidth,stillHeight;public float duration,averageCaptureMs,p95CaptureMs,maxCaptureMs;public double captureWallSeconds;public Budget baseline,latest;public string costScope;}
        static Proxy[] Proxies(GameObject[] actors)=>actors.SelectMany(g=>g.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>{
            var go=new GameObject("Capture-only baked "+r.name);go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);var m=new Mesh();r.BakeMesh(m,false);go.AddComponent<MeshFilter>().sharedMesh=m;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;r.enabled=false;return new Proxy{source=r,mesh=m,visual=go};
        }).ToArray();
        static void Bake(Proxy[] proxies){foreach(var p in proxies){p.source.BakeMesh(p.mesh,false);p.visual.transform.SetPositionAndRotation(p.source.transform.position,p.source.transform.rotation);}}
        static void Dispose(Proxy[] proxies){foreach(var p in proxies){p.source.enabled=true;UnityEngine.Object.DestroyImmediate(p.mesh);UnityEngine.Object.DestroyImmediate(p.visual);}}
        static Budget Count(Art50Slice study,Proxy[] p){var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();return new Budget{backgroundRenderers=env.Length,backgroundTriangles=env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),backgroundSubmeshes=env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.subMeshCount),backgroundMaterials=env.SelectMany(r=>r.sharedMaterials).Distinct().Count(),actors=study.Actors.Length,visibleSkins=p.Length,skinTriangles=p.Sum(x=>x.mesh.triangles.Length/3),skinSubmeshes=p.Sum(x=>x.mesh.subMeshCount),skinMaterials=p.SelectMany(x=>x.source.sharedMaterials).Distinct().Count()};}
        static void Hud(Art50Slice study,int w,int h,bool night){study.BuildHud(w,h,night);study.ShowRoster(false);foreach(var text in study.GetComponentsInChildren<Text>(true))if(text.text.StartsWith("VISUAL STUDY"))text.text="VISUAL STUDY - NOT GAMEPLAY";Canvas.ForceUpdateCanvases();}
        static void Render(Camera c,RenderTexture rt,Texture2D im,string file,bool warm){c.targetTexture=rt;var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);if(warm)RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();File.WriteAllBytes(file,im.EncodeToPNG());RenderTexture.active=null;}
        static void Still(Art50Slice study,string file,bool night){var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);Hud(study,1920,1080,night);Render(study.View,rt,im,file,true);study.View.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);}
        public static void Capture()
        {
            Directory.CreateDirectory(Output);Directory.CreateDirectory(Frames);ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var previous=QualitySettings.renderPipeline;
            var report=new Metrics{gpu=SystemInfo.graphicsDeviceName,device=SystemInfo.graphicsDeviceType.ToString(),unity=Application.unityVersion,frames=280,width=1280,height=720,fps=20,duration=14,stillWidth=1920,stillHeight=1080,costScope="Wall-clock batch capture including 60Hz presentation update, skin BakeMesh, offscreen GPU submission, readback and PNG encoding/write. Per-frame timings exclude FHD stills; captureWallSeconds includes the three timeline stills. Initialization, old comparison still, and separately encoded MP4 excluded. Not live FPS or isolated GPU timing."};
            try{
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART50/TFART50_Preview.unity");var study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();look.Apply(true,false,false);var old=new Art61PreviewSequence(study);
                for(int i=0;i<=129;i++)old.Step(i/60f,i==0?0:1/60f);var proxy=Proxies(study.Actors);report.baseline=Count(study,proxy);Art61PreviewSequence.CameraPose(study.View,0,old.Claire.transform.position);Still(study,Output+"/ART50_Before_Same_Angle.png",false);Dispose(proxy);look.Restore();
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity");study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();look.Apply(true,false,false);var sequence=new Art61PreviewSequence(study);proxy=Proxies(study.Actors);report.latest=Count(study,proxy);
                var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();var im=new Texture2D(1280,720,TextureFormat.RGB24,false);var captured=new List<double>();int lastShot=-1,lastTick=-1;var clock=Stopwatch.StartNew();
                for(int f=0;f<report.frames;f++){
                    var timer=Stopwatch.StartNew();float t=f/20f;int tick=f*3;for(int k=lastTick+1;k<=tick;k++)sequence.Step(k/60f,k==0?0:1/60f);lastTick=tick;
                    int shot=Art61PreviewSequence.Shot(t);bool changed=shot!=lastShot;if(changed){look.Apply(true,Art61PreviewSequence.Night(shot),false);Art61PreviewSequence.CameraPose(study.View,shot,sequence.Claire.transform.position);Hud(study,1280,720,Art61PreviewSequence.Night(shot));lastShot=shot;}
                    Bake(proxy);Render(study.View,rt,im,Frames+"/frame_"+f.ToString("D3")+".png",changed);timer.Stop();captured.Add(timer.Elapsed.TotalMilliseconds);
                    string still=f==43?"ART61_Urban_Day.png":f==140?"ART61_Low_Pose_Day.png":f==250?"ART61_Harbor_Night.png":null;
                    if(still!=null){Still(study,Output+"/"+still,Art61PreviewSequence.Night(shot));Hud(study,1280,720,Art61PreviewSequence.Night(shot));}
                }
                clock.Stop();report.captureWallSeconds=clock.Elapsed.TotalSeconds;report.averageCaptureMs=(float)captured.Average();report.maxCaptureMs=(float)captured.Max();report.p95CaptureMs=(float)captured.OrderBy(x=>x).ElementAt((int)Math.Ceiling(captured.Count*.95)-1);study.View.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);Dispose(proxy);look.Restore();File.WriteAllText(Output+"/capture_metrics.json",JsonUtility.ToJson(report,true));Debug.Log("ART61_CAPTURE_PASS "+JsonUtility.ToJson(report));
            }finally{QualitySettings.renderPipeline=previous;}
        }
    }
}
