using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CalmMotion
{
    public static class Capture15
    {
        [Serializable] class Metric{public string name,route;public float travel,peakRootStep,peakBoneDegrees,anchorSlip,otherFootDelta,minimumHandTorsoDistance,lowestAnkleOffset,peakAnkleSpan,peakAirborneHeight;public int samples,switches;public bool settled;}
        [Serializable] class Report{public string graphics;public int simulationHz,videoHz;public Metric[] actors;}
        public static void Capture()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");
            ShaderUtil.allowAsyncCompilation=false;
            string folder="../Docs/Art/TFART15";
            Directory.CreateDirectory("../TestResults/art15-frames");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART14/TFART14_Preview.unity",OpenSceneMode.Single);
                foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
                {a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                Render(camera,folder+"/ART14_RTS.png",1920,1080);light.RestorePipeline();
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART15/TFART15_Preview.unity",OpenSceneMode.Single);
                camera=UnityEngine.Object.FindFirstObjectByType<Camera>();light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<AmbientMotionPreview>(FindObjectsSortMode.None).OrderBy(a=>a.name).ToArray();
                foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
                {a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                foreach(var a in actors)a.Initialize();
                for(int i=0;i<120;i++)foreach(var a in actors)a.Step(1f/60);
                Render(camera,folder+"/ART15_RTS.png",1920,1080);
                // Separate capture-only two-pilot diagnostic on the same road, same meshes and lighting.
                light.RestorePipeline();
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART15/TFART15_Preview.unity",OpenSceneMode.Single);
                camera=UnityEngine.Object.FindFirstObjectByType<Camera>();light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var pairs=UnityEngine.Object.FindObjectsByType<AmbientMotionPreview>(FindObjectsSortMode.None).Where(a=>a.Style!=AmbientMotionPreview.Route.Idle).OrderBy(a=>a.name).ToArray();
                var all=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                foreach(var a in all)a.gameObject.SetActive(pairs.Any(p=>p.gameObject==a.gameObject));
                var pivot=pairs[0].transform.position+Vector3.back*3.2f;
                // Equal headings and side-by-side at an open scenic road for a readable locomotion diagnostic.
                pairs[0].transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,65,0));
                pairs[1].transform.SetPositionAndRotation(pivot+Vector3.forward*1.7f,Quaternion.Euler(0,65,0));
                foreach(var a in pairs)
                {
                    a.GetComponent<ArtEquipmentPreview>().ApplyEquipment("visual.armor.reinforced",null);
                    a.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood);
                    a.GetComponent<DistanceMeshPreview>().Apply(false);
                    a.Initialize();
                }
                                // In edit-mode direct render requests Unity may retain a skinning buffer between renders.
                // Bake the actual current deformed meshes each frame into temporary same-transform render proxies.
                // This captures true skeletal poses rather than a cached skinned mesh. Never saved or used in gameplay.
                var skinProxies=pairs.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled).Select(r=>{
                    var go=new GameObject("CaptureOnly_Baked_"+r.name);
                    go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);go.transform.localScale=Vector3.one;
                    var mesh=new Mesh();r.BakeMesh(mesh,false);
                    go.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;
                    r.enabled=false;
                    Debug.Log($"TFART15_BAKE {r.name} meshBounds={mesh.bounds.size} rendererScale={r.transform.lossyScale}"); return (source:r,mesh:mesh,proxy:go.transform);
                }).ToArray();
                camera.orthographicSize=2.7f;
                var offset=new Vector3(6.8f,3.3f,3.9f);
                for(int frame=0;frame<192;frame++)
                {
                    for(int sub=0;sub<(frame%2==0?2:3);sub++)foreach(var a in pairs)a.Step(1f/60);
                    var center=(pairs[0].transform.position+pairs[1].transform.position)*.5f+Vector3.up*.85f;
                    camera.transform.position=center+offset;camera.transform.LookAt(center);
                    foreach(var proxy in skinProxies){proxy.source.BakeMesh(proxy.mesh,false);proxy.proxy.SetPositionAndRotation(proxy.source.transform.position,proxy.source.transform.rotation);} Render(camera,$"../TestResults/art15-frames/frame_{frame:D3}.png",1920,1080);
                    if(frame==16||frame==60||frame==96||frame==168)File.Copy($"../TestResults/art15-frames/frame_{frame:D3}.png",folder+$"/ART15_Pose_{frame:D3}.png",true);
                }
                var report=new Report{graphics=SystemInfo.graphicsDeviceName,simulationHz=60,videoHz=24,actors=pairs.Select(a=>new Metric{name=a.name,route=a.Style.ToString(),travel=a.Travel,peakRootStep=a.PeakFrameRootDelta,peakBoneDegrees=a.PeakBoneDegrees,anchorSlip=a.PeakAnchorSlip,otherFootDelta=a.PeakOtherFootSlip,minimumHandTorsoDistance=a.MinimumHandTorsoDistance,lowestAnkleOffset=a.LowestAnkleOffset,peakAnkleSpan=a.PeakAnkleSpan,peakAirborneHeight=a.PeakAirborneHeight,samples=a.PlantSamples,switches=a.PlantChanges,settled=a.Settled}).ToArray()};
                File.WriteAllText(folder+"/unity_motion_metrics.json",JsonUtility.ToJson(report,true));
                light.RestorePipeline();Debug.Log("TFART15_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        static void Render(Camera c,string path,int w,int h)
        {
            var target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);target.Create();c.targetTexture=target;
            var req=new RenderPipeline.StandardRequest{destination=target};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
            RenderTexture.active=target;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();
            File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;target.Release();UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(im);
        }
    }
}
