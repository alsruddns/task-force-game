using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.LightingPreview;
using Debug=UnityEngine.Debug;
namespace TaskForce.Art.CompareBodies
{
    public static partial class Capture17
    {
        [Serializable] sealed class WardrobeAudit71{public string actor,pose,appearance;public int bones,nearTriangles,farTriangles,skins,materials;public float rootError,rootAngle,localBoneDelta,localBoneAngle,minBakedY;public bool selected;}
        [Serializable] sealed class WardrobeReport71{public string unity,gpu,device;public int shots,width,height;public WardrobeAudit71[] samples;}
        public static void CaptureWardrobeAudit71(){const string dir="../Docs/Art/TFART71";Directory.CreateDirectory(dir);ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var prior=QualitySettings.renderPipeline;try{
            EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART41/TFART41_Preview.unity");var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var lighting=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();lighting.Apply(false,false);var names=new[]{"Ethan26","Claire26","Raven35"};var units=names.Select(GameObject.Find).ToArray();foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))a.gameObject.SetActive(units.Contains(a.gameObject));GameObject.Find("Map01_EnvironmentModules").SetActive(false);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.transform.position=Vector3.down*.012f;floor.transform.localScale=new Vector3(4,1,4);var floorMat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="ART71 transient neutral display floor"};floorMat.SetColor("_BaseColor",new Color(.28f,.30f,.31f));floorMat.SetFloat("_Smoothness",.12f);floor.GetComponent<MeshRenderer>().sharedMaterial=floorMat;
            CameraPose(c,new Vector3(0,.9f,0),new Vector3(5,20,-13),4.4f);var across=c.transform.right;var rootQ=Quaternion.Euler(0,180,0);var roots=new Vector3[3];var gait=new VisualGaitTransitionPreview[3];var turn=new VisualTurnPosePreview[3];var seated=new VisualFloorPosePreview[3];var rows=new List<WardrobeAudit71>();
            for(int i=0;i<3;i++){var g=units[i];roots[i]=across*((i-1)*1.42f);g.transform.SetPositionAndRotation(roots[i],rootQ);g.GetComponent<DistanceMeshPreview>().Apply(false);gait[i]=g.GetComponent<VisualGaitTransitionPreview>();gait[i].SetManual(true);gait[i].enabled=false;var old=g.GetComponent<ComparisonGaitPreview>();if(old)old.enabled=false;turn[i]=g.AddComponent<VisualTurnPosePreview>();turn[i].Initialize(gait[i].Idle);seated[i]=g.AddComponent<VisualFloorPosePreview>();seated[i].Initialize(gait[i].Idle);}
            string[] poses={"Idle","Walk","Turn","Seated"};string[] styles={Art41WardrobePreview.Basic,Art41WardrobePreview.Light,Art41WardrobePreview.Padded};string[] labels={"Basic","Light","Padded"};int shots=0;
            foreach(string pose in poses)for(int style=0;style<3;style++){
                var sampleRows=new List<WardrobeAudit71>();for(int i=0;i<3;i++){var g=units[i];g.transform.SetPositionAndRotation(roots[i],rootQ);if(pose=="Idle")gait[i].Idle.SampleAnimation(g,.62f);else if(pose=="Walk")gait[i].Walk.SampleAnimation(g,gait[i].Walk.length*.27f);else if(pose=="Turn"){g.transform.rotation=Quaternion.AngleAxis(VisualTurnPosePreview.Yaw(.72f),Vector3.up)*rootQ;turn[i].Pose(.72f,true);}else seated[i].Pose(2f);var expected=pose=="Turn"?Quaternion.AngleAxis(VisualTurnPosePreview.Yaw(.72f),Vector3.up)*rootQ:rootQ;g.transform.SetPositionAndRotation(roots[i],expected);var w=g.GetComponent<Art41WardrobePreview>();var b=w.BaseRenderer.bones;var bp=b.Select(z=>z.localPosition).ToArray();var bq=b.Select(z=>z.localRotation).ToArray();bool selected=w.Apply(styles[style],style==0?Art41WardrobePreview.DefaultHead:Art41WardrobePreview.Cap,style!=0);var lod=g.GetComponent<DistanceMeshPreview>();lod.Apply(false);var active=lod.Parts.Where(z=>z.renderer.enabled&&z.renderer.gameObject.activeInHierarchy).ToArray();var m=new WardrobeAudit71{actor=names[i],pose=pose,appearance=labels[style],selected=selected,bones=b.Length,nearTriangles=active.Sum(z=>z.nearMesh.triangles.Length/3),farTriangles=active.Sum(z=>z.farMesh.triangles.Length/3),skins=active.Length,materials=active.SelectMany(z=>z.renderer.sharedMaterials).Distinct().Count(),rootError=Vector3.Distance(roots[i],g.transform.position),rootAngle=Quaternion.Angle(expected,g.transform.rotation),minBakedY=float.MaxValue};for(int j=0;j<b.Length;j++){m.localBoneDelta=Mathf.Max(m.localBoneDelta,Vector3.Distance(bp[j],b[j].localPosition));m.localBoneAngle=Mathf.Max(m.localBoneAngle,Quaternion.Angle(bq[j],b[j].localRotation));}sampleRows.Add(m);rows.Add(m);}
                var geo=TurnProxies(units);Bake(geo);for(int i=0;i<3;i++)foreach(var q in geo.Where(q=>q.source.transform.IsChildOf(units[i].transform)))foreach(var v in q.mesh.vertices)sampleRows[i].minBakedY=Mathf.Min(sampleRows[i].minBakedY,q.visual.TransformPoint(v).y);
                CameraPose(c,new Vector3(0,.87f,0),new Vector3(5,20,-13),4.4f);Render(c,dir+"/RTS_"+pose+"_"+labels[style]+".png",1920,1080);shots++;CameraPose(c,new Vector3(0,.87f,0),new Vector3(5,3.4f,-13),1.80f);Render(c,dir+"/Close_"+pose+"_"+labels[style]+".png",1920,1080);shots++;Destroy(geo);
            }
            UnityEngine.Object.DestroyImmediate(floorMat);lighting.RestorePipeline();File.WriteAllText(dir+"/audit_metrics.json",JsonUtility.ToJson(new WardrobeReport71{unity=Application.unityVersion,gpu=SystemInfo.graphicsDeviceName,device=SystemInfo.graphicsDeviceType.ToString(),shots=shots,width=1920,height=1080,samples=rows.ToArray()},true));Debug.Log("ART71_AUDIT_PASS samples="+rows.Count+" shots="+shots);
        }finally{QualitySettings.renderPipeline=prior;}}
    }
}
