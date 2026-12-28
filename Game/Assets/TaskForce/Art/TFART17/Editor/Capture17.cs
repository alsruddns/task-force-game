using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CompareBodies
{
    public static class Capture17
    {
        static string Folder="../Docs/Art/TFART17",Frames="../TestResults/art17-frames",ScenePath="Assets/TaskForce/Art/TFART17/TFART17_Preview.unity"; static bool fitted;
        [Serializable] class Metric{public string variant;public float travel,rootStep,boneDelta,clothedHeight;public int bodyBones,skinRenderers,triangles;}
        [Serializable] class Report{public string graphics;public Metric[] variants;}
        class Proxy{public SkinnedMeshRenderer source;public Mesh mesh;public Transform visual;}
        static Proxy[] Proxies(GameObject[] units)
        {
            return units.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled).Select(r=>{
                var go=new GameObject("CaptureOnly_Baked_"+r.name);go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);
                var mesh=new Mesh();r.BakeMesh(mesh,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;r.enabled=false;
                return new Proxy{source=r,mesh=mesh,visual=go.transform};
            }).ToArray();
        }
        static void Bake(Proxy[] p)
        {foreach(var v in p){v.source.BakeMesh(v.mesh,false);v.visual.SetPositionAndRotation(v.source.transform.position,v.source.transform.rotation);}}
        static void Destroy(Proxy[] p){foreach(var v in p){v.source.enabled=true;UnityEngine.Object.DestroyImmediate(v.visual.gameObject);UnityEngine.Object.DestroyImmediate(v.mesh);}}
        static void CameraPose(Camera c,Vector3 center,Vector3 offset,float size){c.orthographicSize=size;c.transform.position=center+offset;c.transform.LookAt(center);}
        static bool warmed;
        public static void Capture(){Folder="../Docs/Art/TFART17";Frames="../TestResults/art17-frames";ScenePath="Assets/TaskForce/Art/TFART17/TFART17_Preview.unity";fitted=false;CaptureSelected();}
        public static void CaptureFitted(){Folder="../Docs/Art/TFART18";Frames="../TestResults/art18-frames";ScenePath="Assets/TaskForce/Art/TFART18/TFART18_Preview.unity";fitted=true;CaptureSelected();}
        static void CaptureSelected(){
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            Directory.CreateDirectory(Frames);var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var tracks=UnityEngine.Object.FindObjectsByType<ComparisonGaitPreview>(FindObjectsSortMode.None).OrderBy(a=>a.Style).ToArray();
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                if(tracks.Length!=3)throw new Exception("Comparison tracks missing");
                foreach(var a in actors){a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                foreach(var a in tracks)a.Idle.SampleAnimation(a.gameObject,0);
                var pAll=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(pAll);Render(camera,Folder+(fitted?"/ART18_RTS_Day.png":"/ART17_RTS_Day.png"),1920,1080);Destroy(pAll);
                var pivot=tracks[1].transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                foreach(var a in actors)a.gameObject.SetActive(tracks.Any(t=>t.gameObject==a.gameObject));
                foreach(var a in tracks)
                {
                    a.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    a.GetComponent<ArtEquipmentPreview>().ApplyEquipment("visual.armor.reinforced",null);a.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood);a.GetComponent<DistanceMeshPreview>().Apply(false);
                }
                // Body-only fair framing: one unit at a time, exact same position and same fixed lighting.
                foreach(var a in tracks)
                {
                    if(fitted && a.Style!=ComparisonGaitPreview.Variant.MocapMpfb)continue;
                    foreach(var t in tracks)t.gameObject.SetActive(t==a);
                    a.Idle.SampleAnimation(a.gameObject,0);a.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    var p=Proxies(new[]{a.gameObject});Bake(p);var center=pivot+Vector3.up*.90f;
                    CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,Folder+$"/{a.Style}_Stand_Quarter.png",1080,1080);
                    CameraPose(camera,center,new Vector3(1.2f,1.4f,-6.4f),1.15f);Render(camera,Folder+$"/{a.Style}_Stand_Side.png",1080,1080);
                    a.Walk.SampleAnimation(a.gameObject,a.Walk.length*.05f);a.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(p);
                    CameraPose(camera,center,new Vector3(1.2f,1.4f,-6.4f),1.15f);Render(camera,Folder+$"/{a.Style}_Walk_Side.png",1080,1080);
                    a.Walk.SampleAnimation(a.gameObject,a.Walk.length*.55f);a.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(p);
                    CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,Folder+$"/{a.Style}_Walk_Quarter.png",1080,1080);
                    if(fitted){a.Jog.SampleAnimation(a.gameObject,a.Jog.length*.3f);Bake(p);Render(camera,Folder+"/MocapMpfb_Jog_Quarter.png",1080,1080);}
                    Destroy(p);
                }
                if(fitted){light.RestorePipeline();Debug.Log("TFART18_RENDER_PASS matched static, walk and jog poses");return;}
                // Same path, speed, cadence, pose phase and stop. A/B/C from left to right in side view.
                for(int n=0;n<tracks.Length;n++)
                {
                    var a=tracks[n];a.gameObject.SetActive(true);a.transform.SetPositionAndRotation(pivot+Vector3.right*(n*1.85f)+Vector3.forward*(n*.15f),Quaternion.Euler(0,90,0));a.Initialize();
                }
                var pMovie=Proxies(tracks.Select(a=>a.gameObject).ToArray());
                for(int frame=0;frame<160;frame++)
                {
                    for(int sub=0;sub<(frame%2==0?2:3);sub++)foreach(var a in tracks)a.Step(1/60f);
                    var center=tracks.Select(x=>x.transform.position).Aggregate(Vector3.zero,(sum,v)=>sum+v)/3+Vector3.up*.9f;
                    float turn=Mathf.SmoothStep(0,1,Mathf.Clamp01((frame/24f-2.6f)/1.65f));
                    CameraPose(camera,center,Vector3.Lerp(new Vector3(1.0f,2.2f,-6.5f),new Vector3(5.3f,2.9f,-5.2f),turn),2.45f);
                    Bake(pMovie);Render(camera,$"{Frames}/frame_{frame:D3}.png",1920,1080);
                    if(frame==60||frame==105||frame==154)File.Copy($"{Frames}/frame_{frame:D3}.png",Folder+$"/Compare_Pose_{frame:D3}.png",true);
                    // Yield a little between offscreen submissions for the user's background game.
                    System.Threading.Thread.Sleep(15);
                }
                var report=new Report{graphics=SystemInfo.graphicsDeviceName,variants=tracks.Select(a=>{
                    var proxies=pMovie.Where(p=>p.source.transform.IsChildOf(a.transform)).ToArray();
                    var bounds=new Bounds(a.transform.position,Vector3.zero);
                    foreach(var p in proxies)bounds.Encapsulate(p.visual.GetComponent<MeshRenderer>().bounds);
                    return new Metric{variant=a.Style.ToString(),travel=a.Travel,rootStep=a.MaxRootStep,boneDelta=a.MaxBoneDelta,clothedHeight=bounds.size.y,bodyBones=a.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones.Length,skinRenderers=proxies.Length,triangles=proxies.Sum(p=>p.mesh.triangles.Length/3)};
                }).ToArray()};
                File.WriteAllText(Folder+"/motion_comparison_metrics.json",JsonUtility.ToJson(report,true));light.RestorePipeline();Debug.Log("TFART17_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        static void Render(Camera c,string path,int w,int h)
        {
            var t=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);t.Create();c.targetTexture=t;
            var req=new RenderPipeline.StandardRequest{destination=t};RenderPipeline.SubmitRenderRequest(c,req);if(!warmed){RenderPipeline.SubmitRenderRequest(c,req);warmed=true;}
            RenderTexture.active=t;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());
            RenderTexture.active=null;c.targetTexture=null;t.Release();UnityEngine.Object.DestroyImmediate(t);UnityEngine.Object.DestroyImmediate(im);
        }
    }
}
