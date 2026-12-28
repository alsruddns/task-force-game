using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.LightingPreview;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;
namespace TaskForce.Art.SlicePreview
{
    public static class CaptureFoliage65
    {
        [Serializable] sealed class Shot{public string scope,lighting;public int sourceRenderers,animatedMeshes,animatedVertices,uploadedVertices,triangles,materialSlots;public float maxVertexShift,tipRmsShift,solidMaxShift;public double tickP95Ms,meanCaptureMs;public bool lowStatic,restored;}
        [Serializable] sealed class Report{public string unity,gpu,device;public int panelWidth,panelHeight,fps,framesPerLighting;public Shot[] shots;}
        static void NightForest(){var key=GameObject.Find("Art directional").GetComponent<Light>();var fill=GameObject.Find("Art fill").GetComponent<Light>();key.color=new Color(.61f,.74f,.97f);key.intensity=1.18f;fill.color=new Color(.64f,.77f,1);fill.intensity=1.02f;RenderSettings.ambientSkyColor=new Color(.34f,.43f,.56f);RenderSettings.ambientEquatorColor=new Color(.25f,.32f,.42f);RenderSettings.ambientGroundColor=new Color(.18f,.23f,.29f);}
        public static void Capture()
        {
            const string folder="../TestResults/TFART65Frames";Directory.CreateDirectory(folder);ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var prior=QualitySettings.renderPipeline;var shots=new List<Shot>();
            try{foreach(string scope in new[]{"forest","city"})foreach(bool night in new[]{false,true}){
                Camera c;MeshFilter[] filters;int rendererCount;
                if(scope=="forest"){
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART46/TFART46_Preview.unity");var d=Object.FindFirstObjectByType<Art38DistrictPreview>();var f=Object.FindFirstObjectByType<Art46ForestPreview>();d.Begin();f.Frame(true,false);c=Object.FindFirstObjectByType<Camera>();if(night)NightForest();filters=new[]{f.Surface};rendererCount=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Length;
                }else{
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity");var a=Object.FindFirstObjectByType<Art50Slice>();foreach(var g in a.Actors)g.SetActive(false);foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;var l=Object.FindFirstObjectByType<Art36LookPreview>();l.Apply(true,night,false);c=a.View;var center=new Vector3(-2f,0,-8f);c.transform.position=center+new Vector3(11,29,-19);c.transform.LookAt(center);c.orthographicSize=15.5f;var r=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();rendererCount=r.Length;filters=r.Where(x=>x.sharedMaterials.Any(Art65FoliagePreview.IsFoliage)).Select(x=>x.GetComponent<MeshFilter>()).ToArray();
                }
                c.aspect=16f/9;var planes=GeometryUtility.CalculateFrustumPlanes(c);filters=filters.Where(f=>GeometryUtility.TestPlanesAABB(planes,f.GetComponent<MeshRenderer>().bounds)).ToArray();var orig=filters.Select(f=>f.sharedMesh).ToArray();var mats=filters.Select(f=>f.GetComponent<MeshRenderer>().sharedMaterials).ToArray();var before=orig.Select(m=>m.vertices).ToArray();var ctrl=new GameObject("ART65 capture-only opt-in").AddComponent<Art65FoliagePreview>();ctrl.Manual=true;ctrl.Configure(filters);
                var rt=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var im=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);string key=scope+"_"+(night?"night":"day");
                void Render(string path){var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;}
                ctrl.Apply(false,false);Render(folder+"/"+key+"_static.png");ctrl.Apply(true,true);bool lowStatic=filters.Select(f=>f.sharedMesh).SequenceEqual(orig)&&!ctrl.Moving;ctrl.Apply(true,false);if(!ctrl.Moving)throw new Exception("No visible foliage "+key);
                var shot=new Shot{scope=scope,lighting=night?"night":"day",sourceRenderers=rendererCount,animatedMeshes=ctrl.ActiveMeshes,animatedVertices=ctrl.MovingVertices,uploadedVertices=ctrl.UploadedVertices,triangles=orig.Sum(m=>m.triangles.Length/3),materialSlots=mats.Sum(m=>m.Length),lowStatic=lowStatic};
                var ticks=new List<double>();double wall=0;for(int f=0;f<36;f++){var t=Stopwatch.StartNew();ctrl.Tick(f/12f);ticks.Add(t.Elapsed.TotalMilliseconds);Render(folder+"/"+key+"_"+f.ToString("D3")+".png");wall+=t.Elapsed.TotalMilliseconds;}
                ctrl.Tick(1.17f);double sq=0;int count=0;for(int k=0;k<filters.Length;k++){var current=filters[k].sharedMesh;var v=current.vertices;var solid=new HashSet<int>();for(int s=0;s<orig[k].subMeshCount;s++)if(!Art65FoliagePreview.IsFoliage(mats[k][s]))foreach(int i in orig[k].GetIndices(s))solid.Add(i);if(current.triangles.Length!=orig[k].triangles.Length||!mats[k].SequenceEqual(filters[k].GetComponent<MeshRenderer>().sharedMaterials))throw new Exception("Changed geometry budget/material assignment");for(int i=0;i<v.Length;i++){float dist=Vector3.Distance(filters[k].transform.TransformPoint(v[i]),filters[k].transform.TransformPoint(before[k][i]));shot.maxVertexShift=Mathf.Max(shot.maxVertexShift,dist);if(solid.Contains(i))shot.solidMaxShift=Mathf.Max(shot.solidMaxShift,dist);if(dist>0){sq+=dist*dist;count++;}}}
                shot.tipRmsShift=(float)Math.Sqrt(sq/Math.Max(1,count));ticks.Sort();shot.tickP95Ms=ticks[(int)Math.Ceiling(ticks.Count*.95)-1];shot.meanCaptureMs=wall/36;ctrl.Restore();shot.restored=filters.Select(f=>f.sharedMesh).SequenceEqual(orig);shots.Add(shot);if(!shot.restored||!shot.lowStatic||shot.solidMaxShift>1e-6f||shot.maxVertexShift>.15f||shot.maxVertexShift<.02f)throw new Exception("Visual motion validation failed "+key);c.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(im);Object.DestroyImmediate(ctrl.gameObject);
            }
            Directory.CreateDirectory("../Docs/Art/TFART65");File.WriteAllText("../Docs/Art/TFART65/motion_metrics.json",JsonUtility.ToJson(new Report{unity=Application.unityVersion,gpu=SystemInfo.graphicsDeviceName,device=SystemInfo.graphicsDeviceType.ToString(),panelWidth=960,panelHeight=540,fps=12,framesPerLighting=36,shots=shots.ToArray()},true));Debug.Log("ART65_CAPTURE_PASS 144 frames "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
    }
}
