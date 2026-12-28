using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
using Debug=UnityEngine.Debug;

namespace TaskForce.Art.CompareBodies
{
    public static partial class Capture17
    {
        [Serializable] sealed class TurnMetric62
        {
            public string actor;
            public int bones,nearTriangles,farTriangles,skinRenderers,materials;
            public float maxPlantError,minBallHeight,peakTurnStep,peakWalkStep,rootError,rootRotationError,minimumMeshHeight;
        }
        [Serializable] sealed class TurnReport62{public string gpu;public int frames,width,height,fps;public float duration,avgCaptureMs,p95CaptureMs;public TurnMetric62[] variants;}
        static Proxy[] TurnProxies(GameObject[] units)=>units.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>{var go=new GameObject("Turn capture-only baked "+r.name);go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);var mesh=new Mesh();r.BakeMesh(mesh,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;r.enabled=false;return new Proxy{source=r,mesh=mesh,visual=go.transform};}).ToArray();
        public static void CaptureTurn62(){CaptureTurn62Impl(true);}
        public static void CaptureTurn62Draft(){CaptureTurn62Impl(false);}
        static void CaptureTurn62Impl(bool movie)
        {
            const string folder="../Docs/Art/TFART62",frames="../TestResults/TFART62Frames";
            Directory.CreateDirectory(folder);Directory.CreateDirectory(frames);ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var previous=QualitySettings.renderPipeline;
            var metrics=new TurnMetric62[4];var captureTimes=new List<double>();int frameOut=0;
            try{
                for(int view=0;view<2;view++){
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity");var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                    var ethan=GameObject.Find("Ethan51");var claire=GameObject.Find("Claire26");var baselineE=UnityEngine.Object.Instantiate(ethan);var baselineC=UnityEngine.Object.Instantiate(claire);var units=new[]{baselineE,ethan,baselineC,claire};
                    foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))a.gameObject.SetActive(units.Contains(a.gameObject));
                    GameObject.Find("Map01_EnvironmentModules").SetActive(false);var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.position=Vector3.down*.012f;floor.transform.localScale=new Vector3(4,1,4);floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.18f);
                    var poses=new VisualTurnPosePreview[4];var gait=new VisualGaitTransitionPreview[4];var bones=new Transform[4][];var priorQ=new Quaternion[4][];var origins=new Vector3[4];
                    CameraPose(camera,new Vector3(.0f,.8f,.3f),view==0?new Vector3(11,29,-19):new Vector3(7,3.1f,-8),view==0?6f:3.5f);var across=camera.transform.right;
                    Vector3 finalDirection=Vector3.zero;
                    for(int i=0;i<4;i++){
                        var g=units[i];origins[i]=across*((i-1.5f)*2.4f);g.transform.SetPositionAndRotation(origins[i],Quaternion.identity);
                        var lod=g.GetComponent<DistanceMeshPreview>();lod.Apply(false);gait[i]=g.GetComponent<VisualGaitTransitionPreview>();gait[i].SetManual(true);gait[i].Initialize();var oldGait=g.GetComponent<ComparisonGaitPreview>();if(oldGait!=null)oldGait.enabled=false;
                        poses[i]=g.AddComponent<VisualTurnPosePreview>();poses[i].Initialize(gait[i].Idle);bones[i]=lod.Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;priorQ[i]=bones[i].Select(b=>b.localRotation).ToArray();
                        if(i==0){Vector3 f=Vector3.ProjectOnPlane((bones[i].Single(b=>b.name=="ball_l").position-bones[i].Single(b=>b.name=="foot_l").position+bones[i].Single(b=>b.name=="ball_r").position-bones[i].Single(b=>b.name=="foot_r").position)*.5f,Vector3.up).normalized;finalDirection=Quaternion.Euler(0,VisualTurnPosePreview.Angle,0)*f;}
                        if(view==0){var visible=lod.Parts.Where(p=>p.renderer.enabled&&p.renderer.gameObject.activeInHierarchy).ToArray();metrics[i]=new TurnMetric62{actor=(i<2?"Ethan":"Claire")+(i%2==0?"_rigidIdle":"_plantedTurn"),bones=bones[i].Length,nearTriangles=visible.Sum(p=>p.nearMesh.triangles.Length/3),farTriangles=visible.Sum(p=>p.farMesh.triangles.Length/3),skinRenderers=visible.Length,materials=visible.SelectMany(p=>p.renderer.sharedMaterials).Distinct().Count(),minBallHeight=float.MaxValue,minimumMeshHeight=float.MaxValue};}
                    }
                    var proxies=TurnProxies(units);
                    for(int f=0;f<216;f++){
                        float t=f/60f,turn=t-.35f;var timer=Stopwatch.StartNew();
                        for(int i=0;i<4;i++){
                            var g=units[i];var expected=origins[i]+finalDirection*Mathf.Clamp(t-2f,0,1.05f)*VisualGaitTransitionPreview.PreviewPace(VisualGaitTransitionPreview.Mode.Walk);var rotation=Quaternion.Euler(0,VisualTurnPosePreview.Yaw(turn),0);g.transform.SetPositionAndRotation(expected,rotation);
                            if(t<2f)poses[i].Pose(turn,i%2!=0);else{gait[i].SetMode(t<3.05f?VisualGaitTransitionPreview.Mode.Walk:VisualGaitTransitionPreview.Mode.Idle);gait[i].Step(1/60f);}
                            var m=metrics[i];m.rootError=Mathf.Max(m.rootError,Vector3.Distance(g.transform.position,expected));m.rootRotationError=Mathf.Max(m.rootRotationError,Quaternion.Angle(rotation,g.transform.rotation));
                            if(turn>=0&&turn<=VisualTurnPosePreview.Duration){for(int b=0;b<2;b++){var marker=poses[i].BallMarkers[b];m.minBallHeight=Mathf.Min(m.minBallHeight,marker.position.y);if(poses[i].IsPlant(b,turn))m.maxPlantError=Mathf.Max(m.maxPlantError,Vector3.Distance(marker.position,poses[i].PlantBall(b,turn)));}}
                            for(int j=0;j<bones[i].Length;j++){float a=Quaternion.Angle(priorQ[i][j],bones[i][j].localRotation);if(t<2)m.peakTurnStep=Mathf.Max(m.peakTurnStep,a);else m.peakWalkStep=Mathf.Max(m.peakWalkStep,a);priorQ[i][j]=bones[i][j].localRotation;}
                        }
                        bool key=f==51||f==79||f==150;
                        if(f%3==0||key){Bake(proxies);if(turn>=0&&turn<=VisualTurnPosePreview.Duration)for(int i=0;i<4;i++)foreach(var p in proxies.Where(p=>p.source.transform.IsChildOf(units[i].transform)))foreach(var v in p.mesh.vertices)metrics[i].minimumMeshHeight=Mathf.Min(metrics[i].minimumMeshHeight,p.visual.TransformPoint(v).y);
                            if(movie&&f%3==0){Render(camera,frames+"/frame_"+(frameOut++).ToString("D3")+".png",1280,720);captureTimes.Add(timer.Elapsed.TotalMilliseconds);}
                            if(key)Render(camera,folder+$"/{(view==0?"RTS":"Close")}_{f:D3}.png",1920,1080);
                        }
                    }
                    Destroy(proxies);light.RestorePipeline();
                }
                var report=new TurnReport62{gpu=SystemInfo.graphicsDeviceName,frames=frameOut,width=1280,height=720,fps=20,duration=frameOut/20f,avgCaptureMs=captureTimes.Count>0?(float)captureTimes.Average():0,p95CaptureMs=captureTimes.Count>0?(float)captureTimes.OrderBy(x=>x).ElementAt((int)Math.Ceiling(captureTimes.Count*.95)-1):0,variants=metrics};File.WriteAllText(folder+"/motion_metrics.json",JsonUtility.ToJson(report,true));Debug.Log("ART62_CAPTURE_PASS "+JsonUtility.ToJson(report));
            }finally{QualitySettings.renderPipeline=previous;}
        }
    }
}
