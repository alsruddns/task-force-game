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
namespace TaskForce.Art.MocapMotion
{
    public static class Capture15B
    {
        const string Folder="../Docs/Art/TFART15B";
        const string Frames="../TestResults/art15b-frames";
        [Serializable] class Metric{public string name;public float travel,rootStep,boneDelta,stride,lift,minGround,contactStep,handLateral,handTorso,upperArmSwing,elbowFlex;public int contacts;public bool settled;}
        [Serializable] class Report{public string graphics;public Metric[] actors;}
        class Proxy{public SkinnedMeshRenderer source;public Mesh mesh;public Transform visual;}
        static Proxy[] Proxies(GameObject[] units)
        {
            return units.SelectMany(u=>u.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled).Select(r=>{
                var go=new GameObject("CaptureBaked_"+r.name);go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);
                var m=new Mesh();r.BakeMesh(m,false);go.AddComponent<MeshFilter>().sharedMesh=m;
                var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;
                r.enabled=false;return new Proxy{source=r,mesh=m,visual=go.transform};
            }).ToArray();
        }
        static void Bake(Proxy[] p)
        {foreach(var v in p){v.source.BakeMesh(v.mesh,false);v.visual.SetPositionAndRotation(v.source.transform.position,v.source.transform.rotation);}}
        static void PoseCamera(Camera c,Vector3 center,Vector3 delta,float size)
        {c.orthographicSize=size;c.transform.position=center+delta;c.transform.LookAt(center);}
        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");
            Directory.CreateDirectory(Frames);var previous=QualitySettings.renderPipeline;
            try
            {
                // Same geometry, high camera and lighting as existing art preview.
                foreach(string id in new[]{"15","15B"})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{id}/TFART{id}_Preview.unity",OpenSceneMode.Single);
                    var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var c=UnityEngine.Object.FindFirstObjectByType<Camera>();
                    foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None)){a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(x=>x.name=="Idle").SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                    if(id=="15B")
                    {
                        foreach(var motion in UnityEngine.Object.FindObjectsByType<MocapMotionPreview>(FindObjectsSortMode.None)){for(int n=0;n<145;n++)motion.Step(1/60f);}
                        var p=Proxies(UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Select(a=>a.gameObject).ToArray());Bake(p);
                    }
                    Render(c,Folder+$"/ART{id}_RTS.png");light.RestorePipeline();
                }
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART15B/TFART15B_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var lighting=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();lighting.Apply(false,false);
                var pairs=UnityEngine.Object.FindObjectsByType<MocapMotionPreview>(FindObjectsSortMode.None).OrderBy(a=>a.name).ToArray();
                foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))a.gameObject.SetActive(pairs.Any(p=>p.gameObject==a.gameObject));
                var pivot=pairs[0].transform.position+Vector3.back*3.2f-Vector3.right*3f;
                pairs[0].transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                pairs[1].transform.SetPositionAndRotation(pivot+Vector3.right*1.45f+Vector3.forward*1.55f,Quaternion.Euler(0,90,0));
                foreach(var a in pairs){a.GetComponent<ArtEquipmentPreview>().ApplyEquipment("visual.armor.reinforced",null);a.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                // Matched comparison, same single actor/camera/visual equipment and normalized walk times.
                pairs[1].gameObject.SetActive(false);
                var e=pairs[0].gameObject;var old=e.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(x=>x.name=="Walk");
                var modern=pairs[0].WalkClip;
                var proxy=Proxies(new[]{e});var focus=e.transform.position+Vector3.up*.92f;
                foreach(var entry in new[]{(name:"Old",clip:old),(name:"Mocap",clip:modern)})
                {
                    entry.clip.SampleAnimation(e,entry.clip.length*.28f);e.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(proxy);
                    PoseCamera(camera,focus,new Vector3(1.8f,1.65f,-6.2f),1.30f);Render(camera,Folder+$"/{entry.name}_Walk_Side.png");
                    PoseCamera(camera,focus,new Vector3(6f,2.1f,-4.1f),1.30f);Render(camera,Folder+$"/{entry.name}_Walk_Quarter.png");
                }
                // Restore source renderers and remove temporary close comparison proxies before movie.
                foreach(var p in proxy){p.source.enabled=true;UnityEngine.Object.DestroyImmediate(p.visual.gameObject);UnityEngine.Object.DestroyImmediate(p.mesh);}
                pairs[1].gameObject.SetActive(true);
                foreach(var a in pairs)a.Initialize();
                proxy=Proxies(pairs.Select(a=>a.gameObject).ToArray());
                for(int frame=0;frame<192;frame++)
                {
                    for(int sub=0;sub<(frame%2==0?2:3);sub++)foreach(var a in pairs)a.Step(1f/60);
                    var focusPair=(pairs[0].transform.position+pairs[1].transform.position)*.5f+Vector3.up*.88f;
                    float turn=Mathf.SmoothStep(0,1,Mathf.Clamp01((frame/24f-3.0f)/1.7f));
                    var offset=Vector3.Lerp(new Vector3(1.7f,1.9f,-6.4f),new Vector3(6.0f,2.8f,-4.4f),turn);
                    PoseCamera(camera,focusPair,offset,2.1f);Bake(proxy);
                    Render(camera,$"{Frames}/frame_{frame:D3}.png");System.Threading.Thread.Sleep(12);
                    if(frame==54||frame==83||frame==110||frame==130||frame==170)File.Copy($"{Frames}/frame_{frame:D3}.png",Folder+$"/Mocap_Pose_{frame:D3}.png",true);
                }
                var report=new Report{graphics=SystemInfo.graphicsDeviceName,actors=pairs.Select(a=>new Metric{name=a.name,travel=a.Travel,rootStep=a.MaxRootStep,boneDelta=a.MaxBoneDelta,stride=a.MaxStride,lift=a.MaxFootLift,minGround=a.MinFootGroundOffset,contactStep=a.MaxContactStep,handLateral=a.MinHandLateral,handTorso=a.MinHandTorso,upperArmSwing=a.MaxUpperArmSwing,elbowFlex=a.MaxElbowFlex,contacts=a.ContactSamples,settled=a.Settled}).ToArray()};
                File.WriteAllText(Folder+"/unity_motion_metrics.json",JsonUtility.ToJson(report,true));lighting.RestorePipeline();
                Debug.Log("TFART15B_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        static bool warmed; static void Render(Camera c,string path)
        {
            var t=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);t.Create();c.targetTexture=t;
            var req=new RenderPipeline.StandardRequest{destination=t};RenderPipeline.SubmitRenderRequest(c,req);if(!warmed){RenderPipeline.SubmitRenderRequest(c,req);warmed=true;}
            RenderTexture.active=t;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,1920,1080),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());
            RenderTexture.active=null;c.targetTexture=null;t.Release();UnityEngine.Object.DestroyImmediate(t);UnityEngine.Object.DestroyImmediate(im);
        }
    }
}
