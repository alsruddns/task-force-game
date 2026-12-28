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
        [Serializable] sealed class JumpMetric57
        {
            public string actor;
            public int bones,nearTris,farTris;
            public float rootError,groundBallDrift,minimumBallHeight,peakJointStep,travel;
        }
        [Serializable] sealed class JumpReport57
        {public string gpu;public JumpMetric57[] variants;public float duration;}
        public static void CaptureJump57Draft()=>CaptureJump57(false);
        public static void CaptureJump57Movie()=>CaptureJump57(true);
        static void CaptureJump57(bool movie)
        {
            const string folder="../Docs/Art/TFART57",frames="../TestResults/TFART57Frames";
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
                var poses=new VisualJumpPosePreview[4];var metrics=new JumpMetric57[4];var foots=new Transform[4][];var restBalls=new Vector3[4][];var bones=new Transform[4][];var priorQ=new Quaternion[4][];
                var origins=new Vector3[4];
                for(int i=0;i<4;i++){
                    var g=units[i];g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                    var lod=g.GetComponent<DistanceMeshPreview>();lod.Apply(false);
                    var gait=g.GetComponent<VisualGaitTransitionPreview>();gait.SetManual(true);gait.enabled=false;g.GetComponent<ComparisonGaitPreview>().enabled=false;
                    poses[i]=g.AddComponent<VisualJumpPosePreview>();poses[i].Initialize(gait.Idle);
                    bones[i]=lod.Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
                    priorQ[i]=bones[i].Select(b=>b.localRotation).ToArray();
                    foots[i]=bones[i].Where(b=>b.name=="ball_l"||b.name=="ball_r").OrderBy(b=>b.name).ToArray();
                    restBalls[i]=foots[i].Select(b=>g.transform.InverseTransformPoint(b.position)).ToArray();
                    metrics[i]=new JumpMetric57{actor=(i<2?"Ethan":"Claire")+(i%2==0?"_idlePath":"_jump"),bones=bones[i].Length,
                        nearTris=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.nearMesh.triangles.Length/3),
                        farTris=lod.Parts.Where(p=>p.renderer.enabled).Sum(p=>p.farMesh.triangles.Length/3),minimumBallHeight=float.MaxValue};
                }
                var props=Proxies(units);
                int framesOut=0;
                for(int view=0;view<2;view++){
                    // Model forward is the same for both baselines and candidates. Layout fixed in camera screen-right.
                    var direction=poses[0].Forward;var right=Vector3.Cross(Vector3.up,direction).normalized;
                    Vector3 offset=view==0?right*8-direction*1.7f+Vector3.up*2.3f:right*6-direction*6+Vector3.up*11;
                    CameraPose(camera,new Vector3(0,.95f,0),offset,3.25f);
                    var across=camera.transform.right;
                    for(int i=0;i<4;i++)origins[i]=across*((i-1.5f)*2.25f)-direction*.36f;
                    for(int f=0;f<180;f++){
                        float t=f/60f-.40f;
                        for(int i=0;i<4;i++){
                            var g=units[i];var expected=origins[i]+VisualJumpPosePreview.DemoPath(t,direction);
                            g.transform.position=expected;
                            poses[i].Pose(i%2==0?0:t);
                            metrics[i].rootError=Mathf.Max(metrics[i].rootError,Vector3.Distance(g.transform.position,expected));
                            metrics[i].travel=.72f;
                            for(int b=0;b<bones[i].Length;b++){if(f>0)metrics[i].peakJointStep=Mathf.Max(metrics[i].peakJointStep,Quaternion.Angle(priorQ[i][b],bones[i][b].localRotation));priorQ[i][b]=bones[i][b].localRotation;}
                            for(int b=0;b<2;b++){
                                var p=foots[i][b].position;metrics[i].minimumBallHeight=Mathf.Min(metrics[i].minimumBallHeight,p.y);
                                if(t<.39f||t>=1.02f){var anchor=g.transform.TransformPoint(restBalls[i][b]);metrics[i].groundBallDrift=Mathf.Max(metrics[i].groundBallDrift,Vector3.Distance(anchor,p));}
                            }
                        }
                        bool key=f==38||f==66||f==94;
                        if(key || (movie&&f%3==0)){
                            Bake(props);
                            if(movie&&f%3==0)Render(camera,frames+"/frame_"+(framesOut++).ToString("D3")+".png",1280,720);
                            if(key)Render(camera,folder+$"/{(view==0?"Side":"RTS")}_{f:D3}.png",1920,1080);
                        }
                    }
                }
                File.WriteAllText(folder+"/motion_metrics.json",JsonUtility.ToJson(new JumpReport57{gpu=SystemInfo.graphicsDeviceName,duration=6,variants=metrics},true));
                Destroy(props);light.RestorePipeline();Debug.Log("ART57_RENDER_PASS "+framesOut);
            }finally{QualitySettings.renderPipeline=previous;}
        }
    }
}
