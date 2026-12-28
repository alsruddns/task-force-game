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

namespace TaskForce.Art.CompareBodies
{
    public static partial class Capture17
    {
        [Serializable] sealed class FloorMetric58
        {
            public string actor;
            public int bones,nearTris,farTris;
            public float rootError,minimumBallHeight,minimumHandHeight,minimumKneeHeight,minimumMeshHeight,peakJointStep,travel;
        }
        [Serializable] sealed class FloorReport58
        {public string gpu;public FloorMetric58[] variants;public float duration;}
        public static void CaptureFloor58Draft()=>CaptureFloor58(false);
        public static void CaptureFloor58Movie()=>CaptureFloor58(true);
        static void CaptureFloor58(bool movie)
        {
            const string folder="../Docs/Art/TFART58",frames="../TestResults/TFART58Frames";
            Directory.CreateDirectory(folder);Directory.CreateDirectory(frames);
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var previous=QualitySettings.renderPipeline;
            try{
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART32/TFART32_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var ethan=GameObject.Find("Ethan26");var claire=GameObject.Find("Claire26");
                var oldE=UnityEngine.Object.Instantiate(ethan);var oldC=UnityEngine.Object.Instantiate(claire);
                var units=new[]{oldE,ethan,oldC,claire};
                foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))a.gameObject.SetActive(units.Contains(a.gameObject));
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.position=Vector3.down*.012f;floor.transform.localScale=new Vector3(4,1,4);
                floor.GetComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART12/Materials/Art12_Asphalt.mat");
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.18f,.18f);
                var poses=new VisualFloorPosePreview[4];var metrics=new FloorMetric58[4];var foots=new Transform[4][];var restBalls=new Vector3[4][];var bones=new Transform[4][];var priorQ=new Quaternion[4][];
                var origins=new Vector3[4];
                for(int i=0;i<4;i++){
                    var g=units[i];g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                    var lod=g.GetComponent<DistanceMeshPreview>();lod.Apply(false);
                    var gait=g.GetComponent<VisualGaitTransitionPreview>();gait.SetManual(true);gait.enabled=false;g.GetComponent<ComparisonGaitPreview>().enabled=false;
                    poses[i]=g.AddComponent<VisualFloorPosePreview>();poses[i].Initialize(gait.Idle);
                    bones[i]=lod.Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
                    priorQ[i]=bones[i].Select(b=>b.localRotation).ToArray();
                    foots[i]=bones[i].Where(b=>b.name=="ball_l"||b.name=="ball_r").OrderBy(b=>b.name).ToArray();
                    restBalls[i]=foots[i].Select(b=>g.transform.InverseTransformPoint(b.position)).ToArray();
                    metrics[i]=new FloorMetric58{actor=(i<2?"Ethan":"Claire")+(i%2==0?"_idlePath":"_floor"),bones=bones[i].Length,
                        nearTris=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.nearMesh.triangles.Length/3),
                        farTris=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.farMesh.triangles.Length/3),minimumBallHeight=float.MaxValue,minimumHandHeight=float.MaxValue,minimumKneeHeight=float.MaxValue,minimumMeshHeight=float.MaxValue};
                }
                var props=Proxies(units);
                int framesOut=0;
                for(int view=0;view<2;view++){
                    // Model forward is the same for both baselines and candidates. Layout fixed in camera screen-right.
                    var direction=poses[0].Forward;var right=Vector3.Cross(Vector3.up,direction).normalized;
                    Vector3 offset=view==0?right*8-direction*1.7f+Vector3.up*2.3f:right*6-direction*6+Vector3.up*11;
                    CameraPose(camera,new Vector3(0,.72f,0),offset,3.4f);
                    var across=camera.transform.right;
                    for(int i=0;i<4;i++)origins[i]=across*((i-1.5f)*2.25f)-direction*.36f;
                    for(int f=0;f<240;f++){
                        float t=f/60f-.15f;
                        for(int i=0;i<4;i++){
                            var g=units[i];var expected=origins[i];
                            g.transform.position=expected;
                            poses[i].Pose(i%2==0?0:t);
                            metrics[i].rootError=Mathf.Max(metrics[i].rootError,Vector3.Distance(g.transform.position,expected));
                            metrics[i].travel=0f; foreach(var b in bones[i]){if(b.name=="hand_l"||b.name=="hand_r")metrics[i].minimumHandHeight=Mathf.Min(metrics[i].minimumHandHeight,b.position.y);if(b.name=="calf_l"||b.name=="calf_r")metrics[i].minimumKneeHeight=Mathf.Min(metrics[i].minimumKneeHeight,b.position.y);}
                            for(int b=0;b<bones[i].Length;b++){if(f>0)metrics[i].peakJointStep=Mathf.Max(metrics[i].peakJointStep,Quaternion.Angle(priorQ[i][b],bones[i][b].localRotation));priorQ[i][b]=bones[i][b].localRotation;}
                            for(int b=0;b<2;b++){
                                var p=foots[i][b].position;metrics[i].minimumBallHeight=Mathf.Min(metrics[i].minimumBallHeight,p.y);

                            }
                        }
                        bool key=f==42||f==76||f==120||f==192;
                        if(key || f%3==0){
                            Bake(props); for(int i=0;i<4;i++){foreach(var p in props.Where(p=>p.source.transform.IsChildOf(units[i].transform)))foreach(var v in p.mesh.vertices)metrics[i].minimumMeshHeight=Mathf.Min(metrics[i].minimumMeshHeight,p.visual.TransformPoint(v).y);}
                            if(movie&&f%3==0)Render(camera,frames+"/frame_"+(framesOut++).ToString("D3")+".png",1280,720);
                            if(key)Render(camera,folder+$"/{(view==0?"Side":"RTS")}_{f:D3}.png",1920,1080);
                        }
                    }
                }
                File.WriteAllText(folder+"/motion_metrics.json",JsonUtility.ToJson(new FloorReport58{gpu=SystemInfo.graphicsDeviceName,duration=8,variants=metrics},true));
                Destroy(props);light.RestorePipeline();Debug.Log("ART58_RENDER_PASS "+framesOut);
            }finally{QualitySettings.renderPipeline=previous;}
        }
    }
}
