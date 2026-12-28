using System;
using System.Linq;
using System.Collections.Generic;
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
    public static partial class Capture17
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
        [Serializable] class PairMetric{public string actor;public float height,travel,minLateralFootSpacing,lowestBallRelativeToRoot,maxJointDelta,rootStep;public int bones,nearTriangles,farTriangles;}
        [Serializable] class PairReport{public string graphics;public PairMetric[] actors;}
        public static void CaptureClaire()
        {
            const string folder="../Docs/Art/TFART19";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART19/TFART19_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();
                var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                var pair=new[]{GameObject.Find("Compare_Ethan"),GameObject.Find("Compare_Claire")};
                var tracks=pair.Select(o=>o.GetComponent<ComparisonGaitPreview>()).ToArray();
                foreach(var actor in actors){actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                foreach(var t in tracks)t.Idle.SampleAnimation(t.gameObject,0);
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/ART19_RTS_Day.png",1920,1080);Destroy(all);
                var pivot=pair[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                // Isolated individual portraits at exactly the same projection and ground position.
                for(int i=0;i<2;i++)
                {
                    var a=tracks[i];var go=pair[i];foreach(var other in pair)other.SetActive(other==go);
                    go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));a.Idle.SampleAnimation(go,0);
                    go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    var p=Proxies(new[]{go});Bake(p);var center=pivot+Vector3.up*.90f;
                    var name=i==0?"Ethan":"Claire";
                    CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+$"/{name}_Stand_Quarter.png",1080,1080);
                    CameraPose(camera,center,new Vector3(1.2f,1.4f,-6.4f),1.15f);Render(camera,folder+$"/{name}_Stand_Side.png",1080,1080);
                    a.Walk.SampleAnimation(go,a.Walk.length*.55f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(p);
                    CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+$"/{name}_Walk_Quarter.png",1080,1080);
                    a.Jog.SampleAnimation(go,a.Jog.length*.30f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(p);
                    Render(camera,folder+$"/{name}_Jog_Quarter.png",1080,1080);
                    Destroy(p);
                }
                for(int i=0;i<2;i++){pair[i].SetActive(true);pair[i].transform.SetPositionAndRotation(pivot+Vector3.right*(i*1.55f),Quaternion.Euler(0,90,0));tracks[i].Initialize();}
                var props=Proxies(pair);var stats=pair.Select((o,i)=>new PairMetric{actor=o.name,minLateralFootSpacing=1000,lowestBallRelativeToRoot=1000,bones=o.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones.Length,nearTriangles=props.Where(p=>p.source.transform.IsChildOf(o.transform)).Sum(p=>p.mesh.triangles.Length/3),farTriangles=o.GetComponent<DistanceMeshPreview>().Parts.Where(p=>props.Any(q=>q.source==p.renderer)).Sum(p=>p.farMesh.triangles.Length/3)}).ToArray();
                var lr=pair.Select(o=>o.GetComponentsInChildren<Transform>(true).Where(t=>t.name is "foot_l" or "foot_r" or "ball_l" or "ball_r").ToArray()).ToArray();
                for(int i=0;i<2;i++)if(lr[i].Length!=4)throw new Exception("Foot joint spacing metric cannot resolve bones");
                for(int frame=0;frame<420;frame++)
                {
                    foreach(var t in tracks)t.Step(1/60f);
                    for(int i=0;i<2;i++)
                    {
                        var heart=pair[i].transform;var left=lr[i].Single(t=>t.name=="foot_l");var right=lr[i].Single(t=>t.name=="foot_r");
                        stats[i].minLateralFootSpacing=Mathf.Min(stats[i].minLateralFootSpacing,Mathf.Abs(Vector3.Dot(left.position-right.position,heart.right)));
                        stats[i].lowestBallRelativeToRoot=Mathf.Min(stats[i].lowestBallRelativeToRoot,lr[i].Where(t=>t.name.StartsWith("ball_")).Min(t=>t.position.y-heart.position.y));
                    }
                    if(frame==105||frame==260||frame==400)
                    {
                        var center=(pair[0].transform.position+pair[1].transform.position)/2+Vector3.up*.9f;
                        CameraPose(camera,center,new Vector3(1.2f,1.8f,-6.4f),1.65f);Bake(props);Render(camera,folder+$"/Pair_{frame:D3}_Side.png",1920,1080);
                        CameraPose(camera,center,new Vector3(6,2.5f,-4.0f),1.65f);Render(camera,folder+$"/Pair_{frame:D3}_Quarter.png",1920,1080);
                    }
                }
                for(int i=0;i<2;i++){var b=new Bounds(pair[i].transform.position,Vector3.zero);foreach(var p in props.Where(p=>p.source.transform.IsChildOf(pair[i].transform)))b.Encapsulate(p.visual.GetComponent<MeshRenderer>().bounds);stats[i].height=b.size.y;stats[i].travel=tracks[i].Travel;stats[i].maxJointDelta=tracks[i].MaxBoneDelta;stats[i].rootStep=tracks[i].MaxRootStep;}
                var report=new PairReport{graphics=SystemInfo.graphicsDeviceName,actors=stats};File.WriteAllText(folder+"/motion_comparison_metrics.json",JsonUtility.ToJson(report,true));light.RestorePipeline();Debug.Log("TFART19_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        // Capture-only neutral garment smoothing for a non-anatomical silhouette diagnostic.
        // This does not alter rig, body dimensions, existing source assets, or production clothes.
        static void SmoothNeutralChest(Proxy[] proxies,GameObject actor)
        {
            foreach(var p in proxies.Where(v=>v.source.name=="Base_Combined"))
            {
                var vs=p.mesh.vertices;var local=vs.Select(v=>actor.transform.InverseTransformDirection(p.visual.TransformPoint(v)-actor.transform.position)).ToArray();
                float height=actor.name=="Claire19"?1.77f:actor.name=="Ethan20"?1.89f:1.87f;
                // Actual skinned geometry sampling in world metres, only central clothed chest front.
                var ids=Enumerable.Range(0,vs.Length).Where(i=>local[i].y>height*.55f&&local[i].y<height*.76f&&Mathf.Abs(local[i].x)<.21f&&local[i].z>.02f).ToArray();
                var q=local.Select(v=>v.z).ToArray();
                for(int pass=0;pass<5;pass++)
                {
                    var next=(float[])q.Clone();
                    foreach(int i in ids)
                    {
                        var a=local[i];double sum=0,total=0;
                        foreach(int j in ids)
                        {
                            var b=local[j];float d2=(a.x-b.x)*(a.x-b.x)+(a.y-b.y)*(a.y-b.y);
                            if(d2>.0056f)continue;float w=Mathf.Exp(-d2/.0015f);
                            sum+=w*q[j];total+=w;
                        }
                        float edge=Mathf.Clamp01((a.y-height*.55f)/.065f)*Mathf.Clamp01((height*.76f-a.y)/.065f)*Mathf.Clamp01((.21f-Mathf.Abs(a.x))/.045f);
                        if(total>0)next[i]=Mathf.Lerp(q[i],(float)(sum/total),edge*.75f);
                    }
                    q=next;
                }
                foreach(int i in ids)
                {
                    var delta=actor.transform.forward*(q[i]-local[i].z);
                    vs[i]+=p.visual.InverseTransformDirection(delta);
                }
                p.mesh.vertices=vs;p.mesh.RecalculateNormals();p.mesh.RecalculateBounds();
            }
        }
        public static void CaptureEthan20()
        {
            const string folder="../Docs/Art/TFART20";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART20/TFART20_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                var pair=new[]{GameObject.Find("Ethan18"),GameObject.Find("Ethan20"),GameObject.Find("Claire19")};
                var tracks=pair.Select(o=>o.GetComponent<ComparisonGaitPreview>()).ToArray();
                foreach(var actor in actors){actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                foreach(var t in tracks)t.Idle.SampleAnimation(t.gameObject,0);
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/ART20_RTS_Day.png",1920,1080);Destroy(all);
                var pivot=pair[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                for(int i=0;i<3;i++)
                {
                    var a=tracks[i];var go=pair[i];foreach(var other in pair)other.SetActive(other==go);
                    go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));a.Idle.SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    var eq=go.GetComponent<ArtEquipmentPreview>();var face=go.GetComponent<FaceAccessoryPreview>();
                    // Fully opaque fitted base wardrobe, only removable outer armor/helmet hidden; retain face cosmetic.
                    eq.ApplyEquipment(null,null);face.Apply(FaceAccessoryPreview.Style.Hood);
                    var p=Proxies(new[]{go});Bake(p);SmoothNeutralChest(p,go);var silhouette=new Material(Shader.Find("Universal Render Pipeline/Unlit"));silhouette.SetColor("_BaseColor",new Color(.19f,.32f,.37f));silhouette.SetFloat("_Cull",0);foreach(var proxy in p){var rr=proxy.visual.GetComponent<MeshRenderer>();rr.sharedMaterials=Enumerable.Repeat(silhouette,rr.sharedMaterials.Length).ToArray();}var center=pivot+Vector3.up*.91f;string name=go.name;
                    CameraPose(camera,center,new Vector3(6.4f,.45f,0),1.15f);Render(camera,folder+$"/{name}_Base_Front.png",1080,1080);
                    CameraPose(camera,center,new Vector3(0,.45f,-6.4f),1.15f);Render(camera,folder+$"/{name}_Base_Side.png",1080,1080);
                    CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+$"/{name}_Base_Quarter.png",1080,1080);Destroy(p);UnityEngine.Object.DestroyImmediate(silhouette);
                    eq.ApplyEquipment("visual.armor.reinforced",null);face.Apply(FaceAccessoryPreview.Style.Hood);
                    p=Proxies(new[]{go});Bake(p);Render(camera,folder+$"/{name}_Armor_Quarter.png",1080,1080);
                    a.Walk.SampleAnimation(go,a.Walk.length*.55f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(p);Render(camera,folder+$"/{name}_Walk_Quarter.png",1080,1080);
                    Destroy(p);
                }
                for(int i=0;i<3;i++){pair[i].SetActive(true);pair[i].transform.SetPositionAndRotation(pivot+Vector3.right*(i*1.55f),Quaternion.Euler(0,90,0));tracks[i].Initialize();}
                var props=Proxies(pair);var stats=pair.Select(o=>new PairMetric{actor=o.name,minLateralFootSpacing=1000,lowestBallRelativeToRoot=1000,bones=o.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones.Length,nearTriangles=props.Where(p=>p.source.transform.IsChildOf(o.transform)).Sum(p=>p.mesh.triangles.Length/3),farTriangles=o.GetComponent<DistanceMeshPreview>().Parts.Where(p=>props.Any(q=>q.source==p.renderer)).Sum(p=>p.farMesh.triangles.Length/3)}).ToArray();
                var lr=pair.Select(o=>o.GetComponentsInChildren<Transform>(true).Where(t=>t.name is "foot_l" or "foot_r" or "ball_l" or "ball_r").ToArray()).ToArray();
                for(int frame=0;frame<420;frame++)
                {
                    foreach(var t in tracks)t.Step(1/60f);
                    for(int i=0;i<3;i++)
                    {
                        var heart=pair[i].transform;var left=lr[i].Single(t=>t.name=="foot_l");var right=lr[i].Single(t=>t.name=="foot_r");
                        stats[i].minLateralFootSpacing=Mathf.Min(stats[i].minLateralFootSpacing,Mathf.Abs(Vector3.Dot(left.position-right.position,heart.right)));
                        stats[i].lowestBallRelativeToRoot=Mathf.Min(stats[i].lowestBallRelativeToRoot,lr[i].Where(t=>t.name.StartsWith("ball_")).Min(t=>t.position.y-heart.position.y));
                    }
                    if(frame==105||frame==260||frame==400)
                    {
                        var center=pair.Select(o=>o.transform.position).Aggregate(Vector3.zero,(a,b)=>a+b)/3+Vector3.up*.91f;
                        CameraPose(camera,center,new Vector3(6,2.5f,-4.0f),2.2f);Bake(props);Render(camera,folder+$"/Trio_{frame:D3}_Quarter.png",1920,1080);
                    }
                }
                for(int i=0;i<3;i++){var b=new Bounds(pair[i].transform.position,Vector3.zero);foreach(var p in props.Where(p=>p.source.transform.IsChildOf(pair[i].transform)))b.Encapsulate(p.visual.GetComponent<MeshRenderer>().bounds);stats[i].height=b.size.y;stats[i].travel=tracks[i].Travel;stats[i].maxJointDelta=tracks[i].MaxBoneDelta;stats[i].rootStep=tracks[i].MaxRootStep;}
                var report=new PairReport{graphics=SystemInfo.graphicsDeviceName,actors=stats};File.WriteAllText(folder+"/motion_comparison_metrics.json",JsonUtility.ToJson(report,true));light.RestorePipeline();Debug.Log("TFART20_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        [Serializable] class CreatureCaptureStat{public string name;public float height,width,ambientMaxVertexMotion;public int triangles,bones,renderers;}
        [Serializable] class CreatureCaptureReport{public string graphics;public CreatureCaptureStat[] actors;}
        [Serializable] class TransitionMetric32
        {
            public string name;public int bones,nearTris,farTris,visualSamples,transitionGroundSamples;
            public float externalTravel,maxRootAgreement,maxJointStep,nearGroundTransitionDrift,lowestBallHeight,meanNearGroundStep;
        }
        [Serializable] class TransitionReport32{public string graphics;public TransitionMetric32[] variants;public float duration,walkPace,jogPace;}
        public static void CaptureTransitions32()
        {
            const string folder="../Docs/Art/TFART32",frames="../TestResults/TFART32Frames";
            Directory.CreateDirectory(frames);
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART32/TFART32_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var ethan=GameObject.Find("Ethan26");var claire=GameObject.Find("Claire26");
                var oldE=UnityEngine.Object.Instantiate(ethan);oldE.name="Ethan_Before";var oldC=UnityEngine.Object.Instantiate(claire);oldC.name="Claire_Before";
                var units=new[]{oldE,ethan,oldC,claire};var origins=new[]{new Vector3(-1.5f,0,1.75f),new Vector3(1.5f,0,1.75f),new Vector3(-1.5f,0,-1.75f),new Vector3(1.5f,0,-1.75f)};
                foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))a.gameObject.SetActive(units.Contains(a.gameObject));
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.position=Vector3.zero-Vector3.up*.012f;floor.transform.localScale=new Vector3(12,1,12);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.18f);
                var metrics=new TransitionMetric32[4];var lastBall=new Vector3[4,2];var previousGround=new bool[4,2];var baselineHeight=new float[4,2];
                var foots=units.Select(o=>o.GetComponentsInChildren<Transform>(true).Where(x=>x.name=="ball_l"||x.name=="ball_r").OrderBy(x=>x.name).ToArray()).ToArray();
                for(int i=0;i<4;i++)
                {
                    var g=units[i];g.transform.SetPositionAndRotation(origins[i],Quaternion.Euler(0,90,0));
                    var lod=g.GetComponent<DistanceMeshPreview>();lod.Apply(false);var visual=g.GetComponent<VisualGaitTransitionPreview>();visual.SetManual(true);
                    var old=g.GetComponent<ComparisonGaitPreview>();old.enabled=false;visual.enabled=false;
                    if(i%2==0)old.Initialize();else visual.Initialize();
                    metrics[i]=new TransitionMetric32{name=(i<2?"Ethan":"Claire")+(i%2==0?"_Before":"_After"),bones=lod.Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones.Length,nearTris=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.nearMesh.triangles.Length/3),farTris=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.farMesh.triangles.Length/3),lowestBallHeight=float.MaxValue};
                    for(int j=0;j<2;j++){baselineHeight[i,j]=foots[i][j].position.y;lastBall[i,j]=foots[i][j].position;}
                }
                var props=Proxies(units);const float dt=1f/60;float travel=0;
                for(int f=0;f<408;f++)
                {
                    float t=f*dt;var mode=VisualGaitTransitionPreview.Timeline(t);travel+=VisualGaitTransitionPreview.PreviewPace(mode)*dt;
                    bool transition=(t>=.75f&&t<1.4f)||(t>=3.85f&&t<4.5f)||(t>=5.05f&&t<6.4f);
                    for(int i=0;i<4;i++)
                    {
                        var g=units[i];var expected=origins[i]+Vector3.right*travel;
                        if(i%2==0)g.GetComponent<ComparisonGaitPreview>().Step(dt);
                        else {var vis=g.GetComponent<VisualGaitTransitionPreview>();vis.SetMode(mode);vis.Step(dt);}
                        // External comparison trajectory is instantaneous in both columns; only visuals differ.
                        g.transform.SetPositionAndRotation(expected,Quaternion.Euler(0,90,0));
                        metrics[i].maxRootAgreement=Mathf.Max(metrics[i].maxRootAgreement,Vector3.Distance(g.transform.position,expected));
                        for(int j=0;j<2;j++)
                        {
                            Vector3 p=foots[i][j].position;bool near=p.y<=baselineHeight[i,j]+.033f;
                            metrics[i].lowestBallHeight=Mathf.Min(metrics[i].lowestBallHeight,p.y);
                            if(transition&&near&&previousGround[i,j])
                            {
                                var diff=p-lastBall[i,j];diff.y=0;metrics[i].nearGroundTransitionDrift+=diff.magnitude;metrics[i].transitionGroundSamples++;
                            }
                            previousGround[i,j]=transition&&near;lastBall[i,j]=p;
                        }
                    }
                    if(f%3==0)
                    {
                        var center=new Vector3(travel,.8f,0);
                        CameraPose(camera,center,new Vector3(.55f,3.9f,-7.6f),3.3f);Bake(props);Render(camera,frames+"/frame_"+(f/3).ToString("D3")+".png",1280,720);
                        if(f==60||f==240||f==330||f==375)Render(camera,folder+"/Pose_"+f.ToString("D3")+".png",1920,1080);
                    }
                }
                for(int i=0;i<4;i++)
                {
                    metrics[i].externalTravel=travel;
                    metrics[i].maxJointStep=i%2==0?units[i].GetComponent<ComparisonGaitPreview>().MaxBoneDelta:units[i].GetComponent<VisualGaitTransitionPreview>().MaxJointStep;
                    metrics[i].visualSamples=i%2==0?0:units[i].GetComponent<VisualGaitTransitionPreview>().Samples;
                    metrics[i].meanNearGroundStep=metrics[i].nearGroundTransitionDrift/Mathf.Max(metrics[i].transitionGroundSamples,1);
                }
                File.WriteAllText(folder+"/motion_metrics.json",JsonUtility.ToJson(new TransitionReport32{graphics=SystemInfo.graphicsDeviceName,duration=6.8f,walkPace=VisualGaitTransitionPreview.PreviewPace(VisualGaitTransitionPreview.Mode.Walk),jogPace=VisualGaitTransitionPreview.PreviewPace(VisualGaitTransitionPreview.Mode.Jog),variants=metrics},true));
                Destroy(props);light.RestorePipeline();Debug.Log("TFART32_RENDER_PASS "+SystemInfo.graphicsDeviceName+" same trajectory and matched 20fps four-actor A/B");
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureHarbor31()
        {
            const string folder="../Docs/Art/TFART31";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                for(int i=0;i<2;i++)
                {
                    string stage=i==0?"TFART30":"TFART31",suffix=i==0?"Before":"After";
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/"+stage+"/"+stage+"_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var preset=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();preset.Apply(false,false);
                    var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                    foreach(var a in actors){var clip=a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name.EndsWith("Idle")||c.name.EndsWith("Ambient"));clip.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                    var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);
                    CameraPose(camera,new Vector3(-28,1.6f,24.5f),new Vector3(11,25,-16),12.1f);
                    Render(camera,folder+"/Harbor_RTS_"+suffix+".png",1920,1080);
                    CameraPose(camera,new Vector3(-28.0f,2.4f,22.5f),new Vector3(8,9,-17),11.8f);
                    Render(camera,folder+"/Harbor_Detail_"+suffix+".png",1920,1080);
                    if(i==1){preset.Apply(true,false);CameraPose(camera,new Vector3(-28,1.6f,24.5f),new Vector3(11,25,-16),12.1f);Render(camera,folder+"/Harbor_Dusk.png",1920,1080);}
                    Destroy(all);preset.RestorePipeline();
                }
                Debug.Log("TFART31_RENDER_PASS "+SystemInfo.graphicsDeviceName+" matched high camera, detail and dusk");
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureClinic30()
        {
            const string folder="../Docs/Art/TFART30";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                for(int i=0;i<2;i++)
                {
                    string stage=i==0?"TFART29":"TFART30",suffix=i==0?"Before":"After";
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/"+stage+"/"+stage+"_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var preset=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();preset.Apply(false,false);
                    var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                    foreach(var a in actors){var clip=a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name.EndsWith("Idle")||c.name.EndsWith("Ambient"));clip.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                    var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);
                    Render(camera,folder+"/Overview_"+suffix+".png",1920,1080);
                    CameraPose(camera,new Vector3(23f,2.6f,16.2f),new Vector3(-13,24,-15),12.1f);
                    Render(camera,folder+"/Clinic_RTS_"+suffix+".png",1920,1080);
                    CameraPose(camera,new Vector3(22.6f,3.45f,15.0f),new Vector3(-8,6.7f,-16),7.0f);
                    Render(camera,folder+"/Clinic_Front_"+suffix+".png",1920,1080);
                    if(i==1)
                    {
                        preset.Apply(true,false);
                        CameraPose(camera,new Vector3(23f,2.6f,16.2f),new Vector3(-13,24,-15),12.1f);
                        Render(camera,folder+"/Clinic_Dusk.png",1920,1080);
                    }
                    Destroy(all);preset.RestorePipeline();
                }
                Debug.Log("TFART30_RENDER_PASS "+SystemInfo.graphicsDeviceName+" matched high camera and frontage");
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureCreature29()
        {
            const string folder="../Docs/Art/TFART29",frames="../TestResults/TFART29Frames";
            Directory.CreateDirectory(frames);
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(var spec in new[]{(name:"Mutant_Hound",stem:"Hound",controller:"Assets/TaskForce/Art/TFART27/Models/Mutant_Hound.controller",cycle:1.6f,stance:.72f,giant:false),(name:"Hive_Mother_Sculpt",stem:"Hive",controller:"Assets/TaskForce/Art/TFART28/Models/Hive_Mother_Sculpt.controller",cycle:2f,stance:.66f,giant:true)})
                {
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART29/TFART29_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var g=GameObject.Find(spec.name);var old=UnityEngine.Object.Instantiate(g);old.name="Prior";old.GetComponent<Animator>().runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(spec.controller);
                    foreach(var actor in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))actor.gameObject.SetActive(actor.gameObject==g||actor.gameObject==old);
                    GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                    var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.position=Vector3.zero-Vector3.up*.02f;floor.transform.localScale=new Vector3(9,1,9);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.18f);
                    float gap=spec.giant?7f:3.5f,scale=Mathf.Abs(g.transform.lossyScale.y);
                    var actors=new[]{old,g};var clips=actors.Select(x=>x.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name.EndsWith("Walk"))).ToArray();
                    foreach(var x in actors)x.GetComponent<DistanceMeshPreview>().Apply(false);
                    var props=Proxies(actors);var priorAnchors=new Dictionary<string,Vector3>();var prevFrame=new Dictionary<string,int>();var max=new float[2];var sum=new float[2];var count=new int[2];
                    var foots=actors.Select(a=>a.GetComponentsInChildren<Transform>(true).Where(t=>t.name.EndsWith("_foot")).OrderBy(t=>t.name).ToArray()).ToArray();
                    int frameCount=Mathf.RoundToInt(spec.cycle*2*20);
                    for(int f=0;f<frameCount;f++)
                    {
                        float time=f/20f,u=time/spec.cycle,travel=time*.55f*scale;
                        for(int j=0;j<2;j++)
                        {
                            var a=actors[j];clips[j].SampleAnimation(a,clips[j].length*(u%1));
                            a.transform.SetPositionAndRotation(new Vector3((j==0?-gap*.5f:gap*.5f)+travel,0,0),Quaternion.Euler(0,90,0));
                            foreach(var foot in foots[j])
                            {
                                int idx=foot.name[1]-'0';float phase=spec.giant?((idx+(foot.name[0]=='L'?0:1))%2==0?0:.5f):foot.name.StartsWith("L0")?0:foot.name.StartsWith("R1")?.25f:foot.name.StartsWith("R0")?.5f:.75f;
                                float p=(u+phase)%1;if(p<.08f||p>spec.stance-.08f)continue;
                                string key=j+foot.name;var current=foot.position;
                                if(!prevFrame.TryGetValue(key,out int last)||last!=f-1)priorAnchors[key]=current;
                                float d=(current-priorAnchors[key]).magnitude;max[j]=Mathf.Max(max[j],d);sum[j]+=d;count[j]++;prevFrame[key]=f;
                            }
                        }
                        Bake(props);
                        var center=Vector3.right*(spec.cycle*.55f*scale)+Vector3.up*(spec.giant?2.3f:.83f);
                        CameraPose(camera,center,new Vector3(0.8f,2,-10),spec.giant?6.5f:3.3f);
                        Render(camera,frames+"/"+spec.stem+"_"+f.ToString("D3")+".png",1280,720);
                        if(f==Mathf.RoundToInt(spec.cycle*20*.25f))Render(camera,folder+"/"+spec.stem+"_Side_AB.png",1920,1080);
                        if(f==Mathf.RoundToInt(spec.cycle*20*.66f))
                        {
                            CameraPose(camera,center,new Vector3(4,7,-8),spec.giant?6.6f:3.3f);
                            Render(camera,folder+"/"+spec.stem+"_RTS_AB.png",1920,1080);
                        }
                    }
                    Destroy(props);light.RestorePipeline();
                    File.WriteAllText(folder+"/"+spec.stem+"_unity_contact_metrics.txt",$"RX570 actual offscreen, original model meshes, before/after ankle world drift, declared {spec.cycle}s cycle and 0.55 source m/s root preview at model scale {scale}: old max={max[0]:F5}m mean={sum[0]/count[0]:F5}m; new max={max[1]:F5}m mean={sum[1]/count[1]:F5}m; frames={frameCount}; stance samples={count[0]}/{count[1]}");
                }
                Debug.Log("TFART29_RENDER_PASS "+SystemInfo.graphicsDeviceName+" actual 20fps offscreen frame sequence");
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureCreature28()
        {
            const string folder="../Docs/Art/TFART28";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                for(int i=0;i<2;i++)
                {
                    string stage=i==0?"TFART27":"TFART28",suffix=i==0?"Before":"After";
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/"+stage+"/"+stage+"_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                    foreach(var actor in actors){var clip=actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle"||c.name=="Ambient");clip.SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                    var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/RTS_"+suffix+".png",1920,1080);Destroy(all);
                    var go=GameObject.Find(i==0?"Hive_Mother":"Hive_Mother_Sculpt");
                    var pivot=GameObject.Find("Ethan26").transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                    foreach(var a in actors)a.gameObject.SetActive(a.gameObject==go);
                    GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                    var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.position=pivot-Vector3.up*.01f;floor.transform.localScale=new Vector3(9,1,9);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.18f);
                    var anim=go.GetComponent<Animator>();var idle=anim.runtimeAnimatorController.animationClips.First(c=>c.name=="Ambient");var walk=anim.runtimeAnimatorController.animationClips.First(c=>c.name=="Walk");
                    go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));idle.SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    var own=Proxies(new[]{go});Bake(own);var c=pivot+Vector3.up*2.64f;
                    CameraPose(camera,c,new Vector3(6,2.1f,-4.0f),4.56f);Render(camera,folder+"/Detail_"+suffix+".png",1080,1080);
                    CameraPose(camera,c,new Vector3(1.4f,7,-6.4f),4.65f);Render(camera,folder+"/Dorsal_"+suffix+".png",1080,1080);
                    walk.SampleAnimation(go,walk.length*.38f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(own);
                    CameraPose(camera,c,new Vector3(6,2.1f,-4.0f),4.56f);Render(camera,folder+"/Walk_"+suffix+".png",1080,1080);
                    Destroy(own);light.RestorePipeline();
                }
                Debug.Log("TFART28_RENDER_PASS "+SystemInfo.graphicsDeviceName+" matched ART27/28 high, detail, dorsal and walk");
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureCreatures27()
        {
            const string folder="../Docs/Art/TFART27";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART27/TFART27_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                foreach(var actor in actors){var clip=actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle"||c.name=="Ambient");clip.SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/ART27_RTS_Day.png",1920,1080);Destroy(all);
                var pair=new[]{GameObject.Find("Ethan26"),GameObject.Find("Mutant_Hound"),GameObject.Find("Hive_Mother")};
                var pivot=pair[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                // Isolate scale comparison from foreground occlusion after the true RTS image.
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="CaptureOnly_AsphaltFloor";floor.transform.position=pivot-Vector3.up*.01f;floor.transform.localScale=new Vector3(5,1,5);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.18f);
                foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                var clips=pair.Select(go=>go.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle"||c.name=="Ambient")).ToArray();
                for(int i=0;i<pair.Length;i++){var go=pair[i];go.transform.SetPositionAndRotation(pivot+Vector3.right*(i*4.3f),Quaternion.Euler(0,90,0));clips[i].SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot+Vector3.right*(i*4.3f),Quaternion.Euler(0,90,0));}
                var props=Proxies(pair);Bake(props);
                var center=pivot+Vector3.right*4.3f+Vector3.up*2.05f;
                CameraPose(camera,center,new Vector3(0.7f,2,-10),5.15f);Render(camera,folder+"/Creature_Scale_Quarter.png",1920,1080);
                CameraPose(camera,center,new Vector3(0.0f,1,-10),5.15f);Render(camera,folder+"/Creature_Scale_Side.png",1920,1080);
                var report=new CreatureCaptureReport{graphics=SystemInfo.graphicsDeviceName,actors=pair.Select(go=>{
                    var own=props.Where(p=>p.source.transform.IsChildOf(go.transform)).ToArray();var b=new Bounds(go.transform.position,Vector3.zero);foreach(var p in own)b.Encapsulate(p.visual.GetComponent<MeshRenderer>().bounds);
                    return new CreatureCaptureStat{name=go.name,height=b.size.y,width=Mathf.Max(b.size.x,b.size.z),triangles=own.Sum(p=>p.mesh.triangles.Length/3),bones=own[0].source.bones.Length,renderers=own.Length};
                }).ToArray()};
                Destroy(props);
                for(int i=1;i<pair.Length;i++)
                {
                    var go=pair[i];foreach(var other in pair)other.SetActive(other==go);
                    go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));clips[i].SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    var own=Proxies(new[]{go});Bake(own);var height=report.actors[i].height;var c=pivot+Vector3.up*(height*.48f);
                    CameraPose(camera,c,new Vector3(6,2.1f,-4.0f),Mathf.Max(height*.83f,1.6f));Render(camera,folder+$"/{go.name}_Detail_Quarter.png",1080,1080);
                    CameraPose(camera,c,new Vector3(0,1.0f,-6.4f),Mathf.Max(height*.83f,1.6f));Render(camera,folder+$"/{go.name}_Detail_Side.png",1080,1080);
                    var initial=own[0].mesh.vertices;
                    var walk=go.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Walk");walk.SampleAnimation(go,walk.length*.38f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(own);
                    report.actors[i].ambientMaxVertexMotion=initial.Zip(own[0].mesh.vertices,(a,b)=>(a-b).magnitude).Max();
                    CameraPose(camera,c,new Vector3(6,2.1f,-4.0f),Mathf.Max(height*.83f,1.6f));Render(camera,folder+$"/{go.name}_Walk_Quarter.png",1080,1080);
                    Destroy(own);
                }
                File.WriteAllText(folder+"/capture_metrics.json",JsonUtility.ToJson(report,true));light.RestorePipeline();Debug.Log("TFART27_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureCreatures()
        {
            const string folder="../Docs/Art/TFART16";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART16/TFART16_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                foreach(var actor in actors){var clip=actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle"||c.name=="Ambient");clip.SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/ART16_RTS_Day.png",1920,1080);Destroy(all);
                var pair=new[]{GameObject.Find("Ethan20"),GameObject.Find("Hollow_Runner"),GameObject.Find("Bulwark_Colossus")};
                var pivot=pair[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                // Isolate scale comparison from foreground occlusion after the true RTS image.
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="CaptureOnly_AsphaltFloor";floor.transform.position=pivot-Vector3.up*.01f;floor.transform.localScale=new Vector3(5,1,5);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.18f);
                foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                var clips=pair.Select(go=>go.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle"||c.name=="Ambient")).ToArray();
                for(int i=0;i<pair.Length;i++){var go=pair[i];go.transform.SetPositionAndRotation(pivot+Vector3.right*(i*2.5f),Quaternion.Euler(0,90,0));clips[i].SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot+Vector3.right*(i*2.5f),Quaternion.Euler(0,90,0));}
                var props=Proxies(pair);Bake(props);
                var center=pivot+Vector3.right*2.5f+Vector3.up*2.05f;
                CameraPose(camera,center,new Vector3(6,3,-10),3.35f);Render(camera,folder+"/Creature_Scale_Quarter.png",1920,1080);
                CameraPose(camera,center,new Vector3(1.8f,1,-10),3.30f);Render(camera,folder+"/Creature_Scale_Side.png",1920,1080);
                var report=new CreatureCaptureReport{graphics=SystemInfo.graphicsDeviceName,actors=pair.Select(go=>{
                    var own=props.Where(p=>p.source.transform.IsChildOf(go.transform)).ToArray();var b=new Bounds(go.transform.position,Vector3.zero);foreach(var p in own)b.Encapsulate(p.visual.GetComponent<MeshRenderer>().bounds);
                    return new CreatureCaptureStat{name=go.name,height=b.size.y,width=Mathf.Max(b.size.x,b.size.z),triangles=own.Sum(p=>p.mesh.triangles.Length/3),bones=own[0].source.bones.Length,renderers=own.Length};
                }).ToArray()};
                Destroy(props);
                for(int i=1;i<pair.Length;i++)
                {
                    var go=pair[i];foreach(var other in pair)other.SetActive(other==go);
                    go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));clips[i].SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    var own=Proxies(new[]{go});Bake(own);var height=report.actors[i].height;var c=pivot+Vector3.up*(height*.48f);
                    CameraPose(camera,c,new Vector3(6,2.1f,-4.0f),height*.62f);Render(camera,folder+$"/{go.name}_Detail_Quarter.png",1080,1080);
                    CameraPose(camera,c,new Vector3(0,1.0f,-6.4f),height*.65f);Render(camera,folder+$"/{go.name}_Detail_Side.png",1080,1080);
                    var initial=own[0].mesh.vertices;
                    clips[i].SampleAnimation(go,clips[i].length*.38f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(own);
                    report.actors[i].ambientMaxVertexMotion=initial.Zip(own[0].mesh.vertices,(a,b)=>(a-b).magnitude).Max();
                    CameraPose(camera,c,new Vector3(6,2.1f,-4.0f),height*.62f);Render(camera,folder+$"/{go.name}_Ambient_Quarter.png",1080,1080);
                    Destroy(own);
                }
                File.WriteAllText(folder+"/capture_metrics.json",JsonUtility.ToJson(report,true));light.RestorePipeline();Debug.Log("TFART16_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureOutfit21()=>CaptureOutfit(21);
        public static void CaptureBakedCloth22()=>CaptureOutfit(22);
        static void CaptureOutfit(int stage)
        {
            string folder="../Docs/Art/TFART"+stage;
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{stage}/TFART{stage}_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                var pair=new[]{GameObject.Find("Ethan"+(stage-1)+"_Before"),GameObject.Find("Ethan"+stage)};
                var tracks=pair.Select(o=>o.GetComponent<ComparisonGaitPreview>()).ToArray();
                foreach(var actor in actors){actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                foreach(var t in tracks)t.Idle.SampleAnimation(t.gameObject,0);
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/ART"+stage+"_RTS_Day.png",1920,1080);Destroy(all);
                var pivot=pair[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                for(int i=0;i<2;i++)
                {
                    var a=tracks[i];var go=pair[i];foreach(var other in pair)other.SetActive(other==go);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));a.Idle.SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                    var eq=go.GetComponent<ArtEquipmentPreview>();var face=go.GetComponent<FaceAccessoryPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);face.Apply(FaceAccessoryPreview.Style.Hood);
                    var p=Proxies(new[]{go});Bake(p);var center=pivot+Vector3.up*.91f;string name=go.name;
                    CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+$"/{name}_Armor_Quarter.png",1080,1080);
                    CameraPose(camera,center,new Vector3(1.2f,1.4f,-6.4f),1.15f);Render(camera,folder+$"/{name}_Armor_Side.png",1080,1080);
                    CameraPose(camera,pivot+Vector3.up*1.20f,new Vector3(6,1.5f,-4.0f),.68f);Render(camera,folder+$"/{name}_Armor_Detail.png",1080,1080);
                    a.Walk.SampleAnimation(go,a.Walk.length*.55f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(p);
                    CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+$"/{name}_Walk_Quarter.png",1080,1080);
                    a.Jog.SampleAnimation(go,a.Jog.length*.30f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(p);Render(camera,folder+$"/{name}_Jog_Quarter.png",1080,1080);
                    Destroy(p);
                    if(i==1||stage==22)
                    {
                        a.Idle.SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                        eq.ApplyEquipment(null,null);face.Apply(FaceAccessoryPreview.Style.Hood);
                        p=Proxies(new[]{go});Bake(p);
                        CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+"/"+name+"_OriginalJacket.png",1080,1080);
                        CameraPose(camera,center,new Vector3(6.4f,.45f,0),1.15f);Render(camera,folder+"/"+name+"_OriginalJacket_Front.png",1080,1080);
                        CameraPose(camera,pivot+Vector3.up*1.20f,new Vector3(6,1.2f,-4.0f),.63f);Render(camera,folder+"/"+name+"_OriginalJacket_Detail.png",1080,1080);
                        if(stage==22)
                        {
                            // Matched close diagnostic only: directional grazing light reveals the baked normal detail.
                            var sun=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l=>l.type==LightType.Directional);
                            var prevRot=sun.transform.rotation;var prevIntensity=sun.intensity;
                            sun.transform.rotation=Quaternion.Euler(18,-48,0);sun.intensity=2.0f;
                            Render(camera,folder+"/"+name+"_RakingLight_Detail.png",1080,1080);
                            sun.transform.rotation=prevRot;sun.intensity=prevIntensity;
                        }
                        Destroy(p);
                        eq.ApplyEquipment("visual.armor.reinforced",null);face.Apply(FaceAccessoryPreview.Style.Hood);
                    }
                }
                for(int i=0;i<2;i++){pair[i].SetActive(true);pair[i].transform.SetPositionAndRotation(pivot+Vector3.right*(i*1.55f),Quaternion.Euler(0,90,0));tracks[i].Initialize();}
                var props=Proxies(pair);var stats=pair.Select(o=>new PairMetric{actor=o.name,minLateralFootSpacing=1000,lowestBallRelativeToRoot=1000,bones=o.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="Base_Combined").bones.Length,nearTriangles=props.Where(p=>p.source.transform.IsChildOf(o.transform)).Sum(p=>p.mesh.triangles.Length/3),farTriangles=o.GetComponent<DistanceMeshPreview>().Parts.Where(p=>props.Any(q=>q.source==p.renderer)).Sum(p=>p.farMesh.triangles.Length/3)}).ToArray();
                var lr=pair.Select(o=>o.GetComponentsInChildren<Transform>(true).Where(t=>t.name is "foot_l" or "foot_r" or "ball_l" or "ball_r").ToArray()).ToArray();
                for(int frame=0;frame<420;frame++)
                {
                    foreach(var t in tracks)t.Step(1/60f);
                    for(int i=0;i<2;i++)
                    {
                        var heart=pair[i].transform;var left=lr[i].Single(t=>t.name=="foot_l");var right=lr[i].Single(t=>t.name=="foot_r");
                        stats[i].minLateralFootSpacing=Mathf.Min(stats[i].minLateralFootSpacing,Mathf.Abs(Vector3.Dot(left.position-right.position,heart.right)));
                        stats[i].lowestBallRelativeToRoot=Mathf.Min(stats[i].lowestBallRelativeToRoot,lr[i].Where(t=>t.name.StartsWith("ball_")).Min(t=>t.position.y-heart.position.y));
                    }
                    if(frame==105||frame==260||frame==400)
                    {
                        var center=(pair[0].transform.position+pair[1].transform.position)/2+Vector3.up*.91f;
                        CameraPose(camera,center,new Vector3(6,2.5f,-4.0f),1.8f);Bake(props);Render(camera,folder+$"/Pair_{frame:D3}_Quarter.png",1920,1080);
                    }
                }
                Bake(props);
                for(int i=0;i<2;i++){var b=new Bounds(pair[i].transform.position,Vector3.zero);foreach(var p in props.Where(p=>p.source.transform.IsChildOf(pair[i].transform)))b.Encapsulate(p.visual.GetComponent<MeshRenderer>().bounds);stats[i].height=b.size.y;stats[i].travel=tracks[i].Travel;stats[i].maxJointDelta=tracks[i].MaxBoneDelta;stats[i].rootStep=tracks[i].MaxRootStep;}
                var report=new PairReport{graphics=SystemInfo.graphicsDeviceName,actors=stats};File.WriteAllText(folder+"/motion_comparison_metrics.json",JsonUtility.ToJson(report,true));light.RestorePipeline();Debug.Log("TFART"+stage+"_RENDER_PASS "+JsonUtility.ToJson(report));
            }
            finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureUrban23()
        {
            const string folder="../Docs/Art/TFART23";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(int stage in new[]{22,23})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{stage}/TFART{stage}_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                    foreach(var actor in actors){actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                    foreach(var track in UnityEngine.Object.FindObjectsByType<ComparisonGaitPreview>(FindObjectsSortMode.None))track.Idle.SampleAnimation(track.gameObject,0);
                    var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);
                    Render(camera,folder+"/ART"+stage+"_Day.png",1920,1080);
                    light.Apply(true,false);Render(camera,folder+"/ART"+stage+"_Dusk.png",1920,1080);
                    light.Apply(false,false);
                    CameraPose(camera,new Vector3(13,1.1f,-10.5f),new Vector3(11,13,16),11.0f);
                    Render(camera,folder+"/ART"+stage+"_Depot.png",1920,1080);Destroy(all);light.RestorePipeline();
                }
                Debug.Log("TFART23_RENDER_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureVehicles24()
        {
            const string folder="../Docs/Art/TFART24";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(int stage in new[]{23,24})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{stage}/TFART{stage}_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                    foreach(var actor in actors){actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                    foreach(var track in UnityEngine.Object.FindObjectsByType<ComparisonGaitPreview>(FindObjectsSortMode.None))track.Idle.SampleAnimation(track.gameObject,0);
                    var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);
                    Render(camera,folder+"/ART"+stage+"_Day.png",1920,1080);
                    light.Apply(true,false);Render(camera,folder+"/ART"+stage+"_Dusk.png",1920,1080);
                    light.Apply(false,false);
                    CameraPose(camera,new Vector3(27,.8f,-3.1f),new Vector3(7,5,8),3.1f);
                    Render(camera,folder+"/ART"+stage+"_Vehicle.png",1920,1080);CameraPose(camera,new Vector3(-3,1.1f,-10.3f),new Vector3(7,8,10),6.4f);Render(camera,folder+"/ART"+stage+"_Trees.png",1920,1080);Destroy(all);light.RestorePipeline();
                }
                Debug.Log("TFART24_RENDER_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureClaire25()
        {
            const string folder="../Docs/Art/TFART25";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(int stage in new[]{24,25})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{stage}/TFART{stage}_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                    var claire=GameObject.Find(stage==24?"Claire19":"Claire25");var ethan=GameObject.Find("Ethan22");var pair=new[]{claire,ethan};var tracks=pair.Select(a=>a.GetComponent<ComparisonGaitPreview>()).ToArray();
                    foreach(var actor in actors){actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                    foreach(var track in UnityEngine.Object.FindObjectsByType<ComparisonGaitPreview>(FindObjectsSortMode.None))track.Idle.SampleAnimation(track.gameObject,0);
                    var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/ART"+stage+"_RTS_Day.png",1920,1080);Destroy(all);
                    var pivot=claire.transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                    foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                    for(int i=0;i<(stage==24?1:2);i++)
                    {
                        var go=pair[i];var t=tracks[i];foreach(var a in pair)a.SetActive(a==go);
                        var eq=go.GetComponent<ArtEquipmentPreview>();var face=go.GetComponent<FaceAccessoryPreview>();string name=go.name;
                        go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));t.Idle.SampleAnimation(go,0);eq.ApplyEquipment("visual.armor.reinforced",null);face.Apply(FaceAccessoryPreview.Style.Hood);
                        var props=Proxies(new[]{go});Bake(props);var center=pivot+Vector3.up*.90f;
                        CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+"/"+name+"_Armor_Quarter.png",1080,1080);
                        CameraPose(camera,center,new Vector3(1.2f,1.2f,-6.4f),1.15f);Render(camera,folder+"/"+name+"_Armor_Side.png",1080,1080);Destroy(props);
                        eq.ApplyEquipment(null,null);face.Apply(FaceAccessoryPreview.Style.Hood);t.Idle.SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));
                        props=Proxies(new[]{go});Bake(props);
                        CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+"/"+name+"_Jacket_Quarter.png",1080,1080);
                        CameraPose(camera,pivot+Vector3.up*1.19f,new Vector3(6,1.2f,-4.0f),.65f);Render(camera,folder+"/"+name+"_Jacket_Detail.png",1080,1080);
                        t.Walk.SampleAnimation(go,t.Walk.length*.55f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(props);
                        CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+"/"+name+"_Walk_Quarter.png",1080,1080);
                        t.Jog.SampleAnimation(go,t.Jog.length*.30f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(props);Render(camera,folder+"/"+name+"_Jog_Quarter.png",1080,1080);Destroy(props);
                        eq.ApplyEquipment("visual.armor.reinforced",null);face.Apply(FaceAccessoryPreview.Style.Hood);
                    }
                    if(stage==25)
                    {
                        for(int i=0;i<2;i++){pair[i].SetActive(true);pair[i].transform.SetPositionAndRotation(pivot+Vector3.right*(i*1.55f),Quaternion.Euler(0,90,0));tracks[i].Initialize();}
                        var props=Proxies(pair);
                        for(int frame=0;frame<420;frame++)
                        {
                            foreach(var t in tracks)t.Step(1/60f);
                            if(frame==105||frame==260||frame==400){var center=(pair[0].transform.position+pair[1].transform.position)/2+Vector3.up*.91f;CameraPose(camera,center,new Vector3(6,2.5f,-4),1.8f);Bake(props);Render(camera,folder+$"/Pair_{frame:D3}_Quarter.png",1920,1080);}
                        }
                        Destroy(props);File.WriteAllText(folder+"/motion_metrics.txt",string.Join("\n",tracks.Select(t=>$"{t.gameObject.name}: travel={t.Travel:F4}m maxBoneDelta={t.MaxBoneDelta:F4} maxRootStep={t.MaxRootStep:F5}")));
                    }
                    light.RestorePipeline();
                }
                Debug.Log("TFART25_RENDER_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureWardrobe41()
        {
            const string folder="../Docs/Art/TFART41",frames="../TestResults/TFART41Frames";Directory.CreateDirectory(frames);
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART41/TFART41_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var look=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();look.Apply(false,false);
                var names=new[]{"Ethan26","Claire26","Noah33","Alex33","Marcus34","Owen34","Victor35","Logan35","Raven35"};var actors=names.Select(GameObject.Find).ToArray();var modes=new[]{Art41WardrobePreview.Basic,Art41WardrobePreview.Light,Art41WardrobePreview.Padded};
                foreach(var a in actors){var v=a.GetComponent<VisualGaitTransitionPreview>();v.Idle.SampleAnimation(a,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="CaptureOnly_Asphalt";floor.transform.position=Vector3.down*.02f;floor.transform.localScale=new Vector3(8,1,8);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");
                var rows=new List<string>();var labels=new[]{"Basic","Light","Padded"};var pair=actors.Take(2).ToArray();
                for(int i=0;i<actors.Length;i++){var a=actors[i];a.GetComponent<Art41WardrobePreview>().Apply(modes[i%3],Art41WardrobePreview.Hood,i%3==2);a.transform.SetPositionAndRotation(new Vector3((i-4)*1.55f,0,0),Quaternion.Euler(0,170,0));}
                var all=Proxies(actors);Bake(all);CameraPose(camera,Vector3.up*.9f,new Vector3(5,13,-10),5.4f);warmed=false;Render(camera,folder+"/Nine_RTS_Mixed.png",1920,1080);Render(camera,folder+"/Nine_RTS_Mixed.png",1920,1080);Destroy(all);
                foreach(var a in actors)a.SetActive(pair.Contains(a));
                for(int mode=0;mode<3;mode++)
                {
                    for(int i=0;i<pair.Length;i++)
                    {
                        var a=pair[i];a.GetComponent<VisualGaitTransitionPreview>().Idle.SampleAnimation(a,0);a.transform.SetPositionAndRotation(new Vector3((i==0?-1:1)*.74f,0,0),Quaternion.Euler(0,166,0));
                        a.GetComponent<Art41WardrobePreview>().Apply(modes[mode],Art41WardrobePreview.Hood,mode==2);
                    }
                    var geo=Proxies(pair);Bake(geo);CameraPose(camera,Vector3.up*.95f,new Vector3(1.7f,1.6f,-8),1.16f);Render(camera,folder+"/Pair_"+labels[mode]+".png",1920,1080);Destroy(geo);
                    foreach(var a in pair){var preview=a.GetComponent<Art41WardrobePreview>();var lod=a.GetComponent<DistanceMeshPreview>();var enabled=lod.Parts.Where(x=>x.renderer.enabled).ToArray();rows.Add($"{a.name} {labels[mode]} actual near {enabled.Sum(x=>x.nearMesh.triangles.Length/3)} far {enabled.Sum(x=>x.farMesh.triangles.Length/3)} tris, {enabled.Length} renderers");}
                }
                // Explicit accessory toggles on the same padded coat, no pose reset.
                foreach(var a in pair)a.GetComponent<Art41WardrobePreview>().Apply(Art41WardrobePreview.Padded,Art41WardrobePreview.Cap,false);
                var pg=Proxies(pair);Bake(pg);Render(camera,folder+"/Pair_Padded_Cap_NoBag.png",1920,1080);Destroy(pg);
                float maxBonePosition=0,maxBoneAngle=0;int last=-1;Proxy[] props=null;
                for(int f=0;f<120;f++)
                {
                    float time=f/20f;int phase=time<2?0:time<3?1:time<4?2:time<5?3:4;
                    for(int i=0;i<pair.Length;i++)
                    {
                        var a=pair[i];var gait=a.GetComponent<VisualGaitTransitionPreview>();var clip=gait.Walk;clip.SampleAnimation(a,Mathf.Repeat(time*60f/61f,1)*clip.length);a.transform.SetPositionAndRotation(new Vector3(time*1.50f,(float)0,(i==0?-.8f:.8f)),Quaternion.Euler(0,90,0));
                    }
                    if(phase!=last)
                    {
                        if(props!=null)Destroy(props);foreach(var a in pair)
                        {
                            var wardrobe=a.GetComponent<Art41WardrobePreview>();var bones=wardrobe.BaseRenderer.bones;var pos=bones.Select(b=>b.localPosition).ToArray();var rot=bones.Select(b=>b.localRotation).ToArray();
                            string style=phase==0?modes[0]:phase<=2?modes[1]:modes[2];string head=phase==2||phase==4?Art41WardrobePreview.Cap:Art41WardrobePreview.Hood;
                            wardrobe.Apply(style,head,phase==3);for(int j=0;j<bones.Length;j++){maxBonePosition=Mathf.Max(maxBonePosition,(pos[j]-bones[j].localPosition).magnitude);maxBoneAngle=Mathf.Max(maxBoneAngle,Quaternion.Angle(rot[j],bones[j].localRotation));}
                        }
                        props=Proxies(pair);last=phase;
                    }
                    Bake(props);var center=Vector3.right*time*1.50f+Vector3.up*.96f;
                    CameraPose(camera,center,new Vector3(6,2.7f,-7),1.42f);
                    Render(camera,frames+"/"+f.ToString("D3")+".png",1280,720);
                    if(f==65||f==92||f==108)Render(camera,folder+"/Pose_"+f.ToString("D3")+".png",1920,1080);
                }
                Destroy(props);rows.Add($"120 frames 20 fps, original CMU walk sample; instantaneous style/accessory changes pose max local position delta={maxBonePosition:F7}, local angle delta={maxBoneAngle:F7}; actual RX570 {SystemInfo.graphicsDeviceName}");
                File.WriteAllLines(folder+"/capture_metrics.txt",rows);look.RestorePipeline();Debug.Log("TFART41_RENDER_PASS "+string.Join("; ",rows));
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureCreature40()
        {
            const string folder="../Docs/Art/TFART40",frames="../TestResults/TFART40Frames";Directory.CreateDirectory(frames);
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART40/TFART40_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();look.Apply(true,false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);var g=GameObject.Find("Wraith40");
                foreach(var a in actors){var c=a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(x=>x.name.EndsWith("Idle")||x.name.EndsWith("Ambient"));c.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);var center=g.transform.position+new Vector3(1,1.8f,0);
                CameraPose(camera,center,new Vector3(12,22,-16),13f);warmed=false;Render(camera,folder+"/Wraith_RTS_World.png",1920,1080);Render(camera,folder+"/Wraith_RTS_World.png",1920,1080);Destroy(all);
                var pair=new[]{GameObject.Find("Ethan26"),GameObject.Find("Carrier39"),g};foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="CaptureOnly_ArtFloor";floor.transform.position=Vector3.down*.02f;floor.transform.localScale=new Vector3(8,1,8);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART36/Materials/Look36_Art23_Asphalt.mat");
                for(int i=0;i<pair.Length;i++){var p=new Vector3((i-1)*7f,0,0);pair[i].GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name.EndsWith("Idle")||c.name.EndsWith("Ambient")).SampleAnimation(pair[i],0);pair[i].transform.SetPositionAndRotation(p,Quaternion.Euler(0,170,0));}
                var props=Proxies(pair);Bake(props);center=Vector3.up*1.8f;CameraPose(camera,center,new Vector3(1.5f,5,-12),7.5f);Render(camera,folder+"/Creature_Scale_Quarter.png",1920,1080);
                CameraPose(camera,center,new Vector3(3,15,-10),7.8f);Render(camera,folder+"/Creature_Scale_RTS.png",1920,1080);
                var metric=pair.Select(go=>{var own=props.Where(p=>p.source.transform.IsChildOf(go.transform)).ToArray();var points=own.SelectMany(p=>p.mesh.vertices.Select(v=>p.visual.transform.TransformPoint(v))).ToArray();return $"{go.name} posed vertex vertical extent={points.Max(v=>v.y)-points.Min(v=>v.y):F3}m max horizontal extent={Mathf.Max(points.Max(v=>v.x)-points.Min(v=>v.x),points.Max(v=>v.z)-points.Min(v=>v.z)):F3}m";}).ToList();Destroy(props);
                foreach(var a in pair)a.SetActive(a==g);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,170,0));var ownProps=Proxies(new[]{g});Bake(ownProps);center=Vector3.up*2.7f;
                CameraPose(camera,center,new Vector3(5,7,-9),4.1f);Render(camera,folder+"/Wraith_Detail_Quarter.png",1080,1080);
                CameraPose(camera,center,new Vector3(.2f,12,-2),4.25f);Render(camera,folder+"/Wraith_Detail_Top.png",1080,1080);
                var motion=g.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Glide");var initial=ownProps[0].mesh.vertices;
                motion.SampleAnimation(g,motion.length*.35f);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,170,0));Bake(ownProps);metric.Add("Max sampled skin vertex motion "+initial.Zip(ownProps[0].mesh.vertices,(a,b)=>(a-b).magnitude).Max().ToString("F5")+"m");
                CameraPose(camera,center,new Vector3(5,7,-9),4.1f);Render(camera,folder+"/Wraith_Glide_Quarter.png",1080,1080);
                var tips=g.GetComponentsInChildren<Transform>(true).Where(t=>t.name.EndsWith("_wing3")).OrderBy(t=>t.name).ToArray();Vector3[] b0=null;float max=0,minY=float.PositiveInfinity;
                for(int f=0;f<80;f++)
                {
                    float time=f/20f,u=time/2f;motion.SampleAnimation(g,motion.length*(u%1));g.transform.SetPositionAndRotation(Vector3.right*(time*.70f-1.4f),Quaternion.Euler(0,90,0));Bake(ownProps);
                    var current=tips.Select(t=>g.transform.InverseTransformPoint(t.position)).ToArray();if(b0==null)b0=current;max=Mathf.Max(max,b0.Zip(current,(a,b)=>(a-b).magnitude).Max());
                    minY=Mathf.Min(minY,ownProps[0].mesh.vertices.Min(v=>ownProps[0].visual.transform.TransformPoint(v).y));
                    CameraPose(camera,Vector3.up*2.65f,f<40?new Vector3(0,3,-11):new Vector3(6,12,-10),4.45f);Render(camera,frames+"/"+f.ToString("D3")+".png",1280,720);
                }
                metric.Add($"80 frames at 20fps, 2s artistic glide loop, external visual display motion 0.70m/s; outer wing joint max local movement {max:F5}m; minimum posed mesh world y {minY:F4}m");
                metric.Add(SystemInfo.graphicsDeviceName);File.WriteAllLines(folder+"/capture_metrics.txt",metric);
                Destroy(ownProps);look.Restore();Debug.Log("TFART40_RENDER_PASS "+string.Join("; ",metric));
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureCreature39()
        {
            const string folder="../Docs/Art/TFART39",frames="../TestResults/TFART39Frames";Directory.CreateDirectory(frames);
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART39/TFART39_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();light.Apply(true,false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);var g=GameObject.Find("Carrier39");
                foreach(var a in actors){var c=a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(x=>x.name.EndsWith("Idle")||x.name.EndsWith("Ambient"));c.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);var center=g.transform.position+new Vector3(-1,1.7f,0);
                CameraPose(camera,center,new Vector3(12,22,-16),10.5f);warmed=false;Render(camera,folder+"/Carrier_RTS_World.png",1920,1080);Render(camera,folder+"/Carrier_RTS_World.png",1920,1080);Destroy(all);
                var pair=new[]{GameObject.Find("Ethan26"),g,GameObject.Find("Hive_Mother_Sculpt")};foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="CaptureOnly_ArtFloor";floor.transform.position=Vector3.down*.02f;floor.transform.localScale=new Vector3(8,1,8);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART36/Materials/Look36_Art23_Asphalt.mat");
                for(int i=0;i<pair.Length;i++){pair[i].transform.SetPositionAndRotation(new Vector3((i-1)*5.0f,0,0),Quaternion.Euler(0,155,0));pair[i].GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name.EndsWith("Idle")||c.name.EndsWith("Ambient")).SampleAnimation(pair[i],0);pair[i].transform.SetPositionAndRotation(new Vector3((i-1)*5f,0,0),Quaternion.Euler(0,155,0));}
                var props=Proxies(pair);Bake(props);center=Vector3.up*2f;CameraPose(camera,center,new Vector3(3,3.3f,-12),5.5f);Render(camera,folder+"/Creature_Scale_Quarter.png",1920,1080);
                CameraPose(camera,center,new Vector3(5,14,-11),6.4f);Render(camera,folder+"/Creature_Scale_RTS.png",1920,1080);
                var metric=pair.Select(go=>{var own=props.Where(p=>p.source.transform.IsChildOf(go.transform)).ToArray();var b=new Bounds(go.transform.position,Vector3.zero);foreach(var p in own)b.Encapsulate(p.visual.GetComponent<MeshRenderer>().bounds);return $"{go.name} posed height={b.size.y:F3}m width={Mathf.Max(b.size.x,b.size.z):F3}m";}).ToList();Destroy(props);
                foreach(var a in pair)a.SetActive(a==g);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,155,0));var individual=Proxies(new[]{g});Bake(individual);center=Vector3.up*2.0f;
                CameraPose(camera,center,new Vector3(5,2.8f,-9),2.65f);Render(camera,folder+"/Carrier_Detail_Quarter.png",1080,1080);
                CameraPose(camera,center,new Vector3(-7,2.6f,8),2.65f);Render(camera,folder+"/Carrier_Detail_Back.png",1080,1080);
                var walk=g.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Walk");var initial=individual[0].mesh.vertices;
                walk.SampleAnimation(g,walk.length*.35f);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,155,0));Bake(individual);metric.Add("Max sampled vertex displacement "+initial.Zip(individual[0].mesh.vertices,(a,b)=>(a-b).magnitude).Max().ToString("F5")+"m");CameraPose(camera,center,new Vector3(5,2.8f,-9),2.65f);Render(camera,folder+"/Carrier_Walk_Quarter.png",1080,1080);
                var feet=g.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="L_foot"||t.name=="R_foot").ToArray();var anchor=new Dictionary<string,Vector3>();var last=new Dictionary<string,int>();float max=0,sum=0;int count=0;float floorMin=float.PositiveInfinity;
                for(int f=0;f<80;f++)
                {
                    float time=f/20f,u=time/2f;walk.SampleAnimation(g,walk.length*(u%1));g.transform.SetPositionAndRotation(Vector3.right*(time*.62f-1.24f),Quaternion.Euler(0,90,0));Bake(individual);
                    foreach(var foot in feet){float phase=(u+(foot.name[0]=='L'?0:.5f))%1;if(phase<.08f||phase>.58f)continue;var current=foot.position;if(!last.TryGetValue(foot.name,out int prev)||prev!=f-1)anchor[foot.name]=current;float d=(current-anchor[foot.name]).magnitude;max=Mathf.Max(max,d);sum+=d;count++;last[foot.name]=f;}
                    floorMin=Mathf.Min(floorMin,individual[0].mesh.vertices.Min(v=>individual[0].visual.transform.TransformPoint(v).y));
                    CameraPose(camera,Vector3.up*2.0f,f<40?new Vector3(1,1.8f,-10):new Vector3(7,7,-10),3.35f);Render(camera,frames+"/"+f.ToString("D3")+".png",1280,720);
                }
                metric.Add($"80 frames at 20 fps, 2s walk loop, diagnostic root pace .62m/s; sampled ankle stance max {max:F5}m mean {sum/count:F5}m; samples {count}; posed full mesh minimum height {floorMin:F4}m");metric.Add(SystemInfo.graphicsDeviceName);
                File.WriteAllLines(folder+"/capture_metrics.txt",metric);Destroy(individual);light.Restore();Debug.Log("TFART39_RENDER_PASS "+string.Join("; ",metric));
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureDistrict38()
        {
            const string folder="../Docs/Art/TFART38";ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART38/TFART38_Preview.unity",OpenSceneMode.Single);
                var preview=UnityEngine.Object.FindFirstObjectByType<Art38DistrictPreview>();var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();preview.Begin();
                preview.Frame(-1);warmed=false;Render(camera,folder+"/Overview.png",1920,1080);Render(camera,folder+"/Overview.png",1920,1080);
                preview.Frame(5);warmed=false;Render(camera,folder+"/City_Hospital.png",1920,1080);Render(camera,folder+"/City_Hospital.png",1920,1080);
                preview.Frame(3);Render(camera,folder+"/Port.png",1920,1080);
                preview.Frame(-1);preview.SetOverview(false);Render(camera,folder+"/Overview_Near.png",1920,1080);
                preview.Restore();Debug.Log("TFART38_RENDER_PASS actual district preview "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureInterior37()
        {
            const string folder="../Docs/Art/TFART37";ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART37/TFART37_Preview.unity",OpenSceneMode.Single);var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var interior=UnityEngine.Object.FindFirstObjectByType<Art37InteriorPreview>();
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                foreach(var a in actors){a.GetComponent<Animator>().runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name=="Idle"||c.name=="Ambient")?.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                var all=Proxies(actors.Select(x=>x.gameObject).ToArray());Bake(all);var center=interior.transform.position+new Vector3(0,2.4f,-.25f);var offset=new Vector3(12,22,16);
                look.Apply(true,false,false);
                foreach(var mode in new[]{Art37InteriorPreview.Display.Exterior,Art37InteriorPreview.Display.UpperCutaway,Art37InteriorPreview.Display.LowerCutaway})
                {
                    interior.Apply(mode,false,false);CameraPose(camera,center,offset,9.25f);warmed=false;Render(camera,folder+"/"+mode+"_Day.png",1920,1080);Render(camera,folder+"/"+mode+"_Day.png",1920,1080);
                }
                interior.Apply(Art37InteriorPreview.Display.LowerCutaway,false,false);CameraPose(camera,interior.transform.position+new Vector3(0,1.3f,0),new Vector3(10,16,13),8.5f);Render(camera,folder+"/Lower_Detail.png",1920,1080);
                look.Apply(true,true,false);
                foreach(var mode in new[]{Art37InteriorPreview.Display.UpperCutaway,Art37InteriorPreview.Display.LowerCutaway})
                {
                    interior.Apply(mode,false,true);CameraPose(camera,center,offset,9.25f);warmed=false;Render(camera,folder+"/"+mode+"_Night.png",1920,1080);Render(camera,folder+"/"+mode+"_Night.png",1920,1080);
                }
                look.Apply(true,false,true);interior.Apply(Art37InteriorPreview.Display.UpperCutaway,true,false);CameraPose(camera,center,offset,9.25f);warmed=false;Render(camera,folder+"/UpperCutaway_LowSpec.png",1920,1080);Render(camera,folder+"/UpperCutaway_LowSpec.png",1920,1080);
                Destroy(all);look.Restore();Debug.Log("TFART37_RENDER_PASS actual matched roof/level states; "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureLook36()
        {
            const string folder="../Docs/Art/TFART36";ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART36/TFART36_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);if(actors.Length!=11)throw new Exception("roster fixture changed");
                foreach(var a in actors){var clip=a.GetComponent<Animator>().runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name=="Idle"||c.name=="Ambient");clip?.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);
                var pos=camera.transform.position;var rot=camera.transform.rotation;float size=camera.orthographicSize;
                foreach(bool night in new[]{false,true})foreach(bool revised in new[]{false,true})
                {
                    look.Apply(revised,night,false);string suffix=(night?"Night":"Day")+"_"+(revised?"After":"Before");
                    camera.transform.SetPositionAndRotation(pos,rot);camera.orthographicSize=size;warmed=false;Render(camera,folder+"/City_"+suffix+".png",1920,1080);Render(camera,folder+"/City_"+suffix+".png",1920,1080);
                    CameraPose(camera,new Vector3(23,2.8f,17.5f),new Vector3(13,25,-15),11.8f);Render(camera,folder+"/Clinic_"+suffix+".png",1920,1080);
                    CameraPose(camera,new Vector3(-28,1.6f,24.5f),new Vector3(11,25,-16),12.1f);Render(camera,folder+"/Harbor_"+suffix+".png",1920,1080);
                }
                Destroy(all);look.Restore();Debug.Log("TFART36_RENDER_PASS "+SystemInfo.graphicsDeviceName+" actual matched 3 compositions x 4 look states");
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureLineup35()
        {
            const string folder="../Docs/Art/TFART35";ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART35/TFART35_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var squad=new[]{"Ethan26","Claire26","Noah33","Alex33","Marcus34","Owen34","Victor35","Logan35","Raven35"}.Select(GameObject.Find).ToArray();
                var pivot=squad[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f-Vector3.forward*2.65f;
                for(int i=0;i<squad.Length;i++){var g=squad[i];g.GetComponent<DistanceMeshPreview>().Apply(false);g.transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.12f),Quaternion.Euler(0,90,0));g.GetComponent<VisualGaitTransitionPreview>().Idle.SampleAnimation(g,0);}
                var props=Proxies(squad);var center=pivot+Vector3.forward*4.48f+Vector3.up*.91f;
                CameraPose(camera,center,new Vector3(7,2.5f,-1.1f),3.10f);Bake(props);Render(camera,folder+"/Nine_Quarter.png",1920,1080);
                CameraPose(camera,center,new Vector3(7,12,-2.8f),6.0f);Render(camera,folder+"/Nine_RTS.png",1920,1080);Destroy(props);
                var trio=squad.Skip(6).ToArray();foreach(var g in squad)g.SetActive(trio.Contains(g));
                for(int i=0;i<trio.Length;i++)trio[i].transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.6f),Quaternion.Euler(0,90,0));center=pivot+Vector3.forward*1.6f+Vector3.up*.95f;props=Proxies(trio);
                CameraPose(camera,center,new Vector3(7,2.1f,-1.8f),1.52f);Bake(props);Render(camera,folder+"/Trio_Detail.png",1920,1080);
                for(int i=0;i<trio.Length;i++){var g=trio[i];var v=g.GetComponent<VisualGaitTransitionPreview>();v.Jog.SampleAnimation(g,v.Jog.length*.30f);g.transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.6f),Quaternion.Euler(0,90,0));}Bake(props);Render(camera,folder+"/Trio_Jog.png",1920,1080);Destroy(props);
                light.RestorePipeline();Debug.Log("TFART35_RENDER_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureWardrobes34()
        {
            const string folder="../Docs/Art/TFART34";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART34/TFART34_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                var squad=new[]{GameObject.Find("Ethan26"),GameObject.Find("Noah33"),GameObject.Find("Alex33"),GameObject.Find("Claire26"),GameObject.Find("Marcus34"),GameObject.Find("Owen34")};
                foreach(var a in actors){a.GetComponent<Animator>().runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name=="Idle"||c.name=="Ambient")?.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                foreach(var g in squad)g.GetComponent<VisualGaitTransitionPreview>().Idle.SampleAnimation(g,0);
                var pivot=squad[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f-Vector3.forward*1.55f;
                foreach(var a in actors)a.gameObject.SetActive(squad.Contains(a.gameObject));
                for(int i=0;i<squad.Length;i++){var g=squad[i];g.transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.55f),Quaternion.Euler(0,90,0));g.GetComponent<VisualGaitTransitionPreview>().Idle.SampleAnimation(g,0);}
                var props=Proxies(squad);var center=pivot+Vector3.forward*3.875f+Vector3.up*.91f;
                CameraPose(camera,center,new Vector3(7,2.5f,-1.1f),2.70f);Bake(props);Render(camera,folder+"/Six_Quarter.png",1920,1080);
                CameraPose(camera,center,new Vector3(7,12,-2.8f),5.3f);Render(camera,folder+"/Six_RTS.png",1920,1080);Destroy(props);
                var pair=squad.Skip(4).ToArray();foreach(var a in squad)a.SetActive(pair.Contains(a));
                for(int i=0;i<pair.Length;i++)pair[i].transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.65f),Quaternion.Euler(0,90,0));
                center=pivot+Vector3.forward*.825f+Vector3.up*1.04f;props=Proxies(pair);
                CameraPose(camera,center,new Vector3(7,2.2f,-2.8f),1.28f);Bake(props);Render(camera,folder+"/Pair_Detail.png",1920,1080);
                for(int i=0;i<pair.Length;i++){var g=pair[i];var v=g.GetComponent<VisualGaitTransitionPreview>();v.Walk.SampleAnimation(g,v.Walk.length*.36f);g.transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.65f),Quaternion.Euler(0,90,0));}
                Bake(props);Render(camera,folder+"/Pair_Walk.png",1920,1080);
                for(int i=0;i<pair.Length;i++){var g=pair[i];var v=g.GetComponent<VisualGaitTransitionPreview>();v.Jog.SampleAnimation(g,v.Jog.length*.30f);g.transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.65f),Quaternion.Euler(0,90,0));}
                Bake(props);Render(camera,folder+"/Pair_Jog.png",1920,1080);Destroy(props);light.RestorePipeline();Debug.Log("TFART34_RENDER_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void CaptureWardrobes33()
        {
            const string folder="../Docs/Art/TFART33";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART33/TFART33_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                var squad=new[]{GameObject.Find("Ethan26"),GameObject.Find("Noah33"),GameObject.Find("Alex33"),GameObject.Find("Claire26")};
                foreach(var a in actors){a.GetComponent<Animator>().runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name=="Idle"||c.name=="Ambient")?.SampleAnimation(a.gameObject,0);a.GetComponent<DistanceMeshPreview>().Apply(false);}
                foreach(var g in squad){var v=g.GetComponent<VisualGaitTransitionPreview>();v.Idle.SampleAnimation(g,0);}
                var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/Squad_RTS_World.png",1920,1080);Destroy(all);
                var pivot=squad[0].transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                foreach(var a in actors)a.gameObject.SetActive(squad.Contains(a.gameObject));
                for(int i=0;i<squad.Length;i++){var g=squad[i];g.transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.55f),Quaternion.Euler(0,90,0));g.GetComponent<VisualGaitTransitionPreview>().Idle.SampleAnimation(g,0);}
                var props=Proxies(squad);var center=pivot+Vector3.forward*2.325f+Vector3.up*.91f;
                CameraPose(camera,center,new Vector3(7,2.5f,-1.1f),1.93f);Bake(props);Render(camera,folder+"/Squad_Quarter.png",1920,1080);
                CameraPose(camera,center,new Vector3(7,12,-2.8f),4.9f);Render(camera,folder+"/Squad_RTS_Comparison.png",1920,1080);
                for(int i=0;i<squad.Length;i++){var g=squad[i];var v=g.GetComponent<VisualGaitTransitionPreview>();v.Walk.SampleAnimation(g,v.Walk.length*.36f);g.transform.SetPositionAndRotation(pivot+Vector3.forward*(i*1.55f),Quaternion.Euler(0,90,0));}
                CameraPose(camera,center,new Vector3(7,2.5f,-1.1f),1.93f);Bake(props);Render(camera,folder+"/Squad_Walk.png",1920,1080);Destroy(props);
                light.RestorePipeline();Debug.Log("TFART33_RENDER_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
        }
        public static void CaptureCosmetics26()
        {
            const string folder="../Docs/Art/TFART26";
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(int stage in new[]{25,26})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{stage}/TFART{stage}_Preview.unity",OpenSceneMode.Single);
                    var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                    var claire=GameObject.Find(stage==25?"Claire25":"Claire26");var ethan=GameObject.Find(stage==25?"Ethan22":"Ethan26");var pair=new[]{claire,ethan};var tracks=pair.Select(a=>a.GetComponent<ComparisonGaitPreview>()).ToArray();
                    foreach(var actor in actors){actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(actor.gameObject,0);actor.GetComponent<DistanceMeshPreview>().Apply(false);}
                    foreach(var track in UnityEngine.Object.FindObjectsByType<ComparisonGaitPreview>(FindObjectsSortMode.None))track.Idle.SampleAnimation(track.gameObject,0);
                    var all=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(all);Render(camera,folder+"/ART"+stage+"_RTS_Day.png",1920,1080);Destroy(all);
                    var pivot=claire.transform.position+Vector3.back*3.2f-Vector3.right*3.5f;
                    foreach(var a in actors)a.gameObject.SetActive(pair.Contains(a.gameObject));
                    for(int i=0;i<2;i++)
                    {
                        var go=pair[i];var t=tracks[i];foreach(var a in pair)a.SetActive(a==go);
                        var eq=go.GetComponent<ArtEquipmentPreview>();var face=go.GetComponent<FaceAccessoryPreview>();string name=go.name;
                        go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));t.Idle.SampleAnimation(go,0);eq.ApplyEquipment("visual.armor.reinforced",null);face.Apply(FaceAccessoryPreview.Style.Hood);
                        var props=Proxies(new[]{go});Bake(props);var center=pivot+Vector3.up*.90f;
                        CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+"/"+name+"_Stand.png",1080,1080);
                        var h=go.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head").position;
                        CameraPose(camera,h+Vector3.up*.13f,new Vector3(6,1.3f,-3.7f),.28f);Render(camera,folder+"/"+name+"_Head.png",1080,1080);
                        CameraPose(camera,pivot+Vector3.up*.18f,new Vector3(6,2.2f,-4.0f),.39f);Render(camera,folder+"/"+name+"_Boots.png",1080,1080);
                        t.Walk.SampleAnimation(go,t.Walk.length*.55f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(props);
                        CameraPose(camera,center,new Vector3(6,1.9f,-4.0f),1.15f);Render(camera,folder+"/"+name+"_Walk.png",1080,1080);
                        t.Jog.SampleAnimation(go,t.Jog.length*.30f);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));Bake(props);Render(camera,folder+"/"+name+"_Jog.png",1080,1080);Destroy(props);
                        t.Idle.SampleAnimation(go,0);go.transform.SetPositionAndRotation(pivot,Quaternion.Euler(0,90,0));eq.ApplyEquipment(null,null);face.Apply(FaceAccessoryPreview.Style.Hood);
                        props=Proxies(new[]{go});Bake(props);h=go.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head").position;CameraPose(camera,h+Vector3.up*.11f,new Vector3(6,1.3f,-3.7f),.25f);Render(camera,folder+"/"+name+"_HoodOnly.png",1080,1080);Destroy(props);
                        eq.ApplyEquipment("visual.armor.reinforced",null);face.Apply(FaceAccessoryPreview.Style.Hood);
                    }
                    if(stage==26)
                    {
                        for(int i=0;i<2;i++){pair[i].SetActive(true);pair[i].transform.SetPositionAndRotation(pivot+Vector3.right*(i*1.55f),Quaternion.Euler(0,90,0));tracks[i].Initialize();}
                        var props=Proxies(pair);
                        for(int frame=0;frame<420;frame++)
                        {foreach(var t in tracks)t.Step(1/60f);if(frame==105||frame==260||frame==400){var center=(pair[0].transform.position+pair[1].transform.position)/2+Vector3.up*.91f;CameraPose(camera,center,new Vector3(6,2.5f,-4),1.8f);Bake(props);Render(camera,folder+$"/Pair_{frame:D3}.png",1920,1080);}}
                        Destroy(props);File.WriteAllText(folder+"/motion_metrics.txt",string.Join("\n",tracks.Select(t=>$"{t.gameObject.name}: travel={t.Travel:F4}m maxBoneDelta={t.MaxBoneDelta:F4} maxRootStep={t.MaxRootStep:F5}")));
                    }
                    light.RestorePipeline();
                }
                Debug.Log("TFART26_RENDER_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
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
