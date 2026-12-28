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
    public static class CaptureFoliage67
    {
        [Serializable] sealed class Row{public string scope,lighting;public int sceneRenderers,sourceUniqueMaterials,shaderUniqueMaterials,selectedTriangles,selectedSlots,cpuMeshes,cpuUploadedVertices,shaderRenderers,shaderSlots,shaderVariants,shaderRejected;public double cpuTickP95Ms,shaderTickP95Ms,cpuApplyMs,shaderApplyMs,staticCaptureMeanMs,cpuCaptureMeanMs,shaderCaptureMeanMs;public bool sameMeshRefs,unchangedNonFoliageMaterials,sourceMaterialsRestored,lowStatic;}
        [Serializable] sealed class Report{public string unity,gpu,device,gpuTiming;public int panelWidth,panelHeight;public float[] times;public Row[] rows;}
        static void NightForest(){var key=GameObject.Find("Art directional").GetComponent<Light>();var fill=GameObject.Find("Art fill").GetComponent<Light>();key.color=new Color(.61f,.74f,.97f);key.intensity=1.18f;fill.color=new Color(.64f,.77f,1);fill.intensity=1.02f;RenderSettings.ambientSkyColor=new Color(.34f,.43f,.56f);RenderSettings.ambientEquatorColor=new Color(.25f,.32f,.42f);RenderSettings.ambientGroundColor=new Color(.18f,.23f,.29f);}
        static int Unique(MeshRenderer[] rr)=>rr.SelectMany(x=>x.sharedMaterials).Where(x=>x!=null).Distinct().Count();
        static double P95(Action<float> tick){for(int i=0;i<20;i++)tick(i/60f);var samples=new long[180];for(int i=0;i<samples.Length;i++){long a=Stopwatch.GetTimestamp();tick(i/60f);samples[i]=Stopwatch.GetTimestamp()-a;}Array.Sort(samples);return samples[(int)Math.Ceiling(samples.Length*.95)-1]*1000.0/Stopwatch.Frequency;}
        public static void Capture()
        {
            const string folder="../TestResults/TFART67Frames";Directory.CreateDirectory(folder);ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/TaskForce/Art/TFART67/Art67Foliage.shader");if(shader==null||!shader.isSupported||ShaderUtil.ShaderHasError(shader))throw new Exception("Shader unsupported or compiler errors");var prior=QualitySettings.renderPipeline;var rows=new List<Row>();float[] times={0,.5f,1.17f,2.33f};
            try{foreach(string scope in new[]{"forest","city"})foreach(bool night in new[]{false,true}){
                Camera c;MeshFilter[] filters;MeshRenderer[] all;
                if(scope=="forest"){
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART46/TFART46_Preview.unity");var d=Object.FindFirstObjectByType<Art38DistrictPreview>();var f=Object.FindFirstObjectByType<Art46ForestPreview>();d.Begin();f.Frame(true,false);c=Object.FindFirstObjectByType<Camera>();if(night)NightForest();filters=new[]{f.Surface};all=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
                }else{
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity");var a=Object.FindFirstObjectByType<Art50Slice>();foreach(var g in a.Actors)g.SetActive(false);foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;var l=Object.FindFirstObjectByType<Art36LookPreview>();l.Apply(true,night,false);c=a.View;var center=new Vector3(-2f,0,-8f);c.transform.position=center+new Vector3(11,29,-19);c.transform.LookAt(center);c.orthographicSize=15.5f;all=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();filters=all.Where(x=>x.sharedMaterials.Any(Art65FoliagePreview.IsFoliage)).Select(x=>x.GetComponent<MeshFilter>()).ToArray();
                }
                c.aspect=16f/9;var planes=GeometryUtility.CalculateFrustumPlanes(c);filters=filters.Where(f=>GeometryUtility.TestPlanesAABB(planes,f.GetComponent<MeshRenderer>().bounds)).ToArray();var orig=filters.Select(f=>f.sharedMesh).ToArray();var mats=filters.Select(f=>f.GetComponent<MeshRenderer>().sharedMaterials).ToArray();var rt=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var im=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);string key=scope+"_"+(night?"night":"day");
                var p=new GameObject("ART67 comparison only");var cpu=p.AddComponent<Art65FoliagePreview>();cpu.Manual=true;cpu.Configure(filters);var gpu=p.AddComponent<Art67FoliagePreview>();gpu.Manual=true;gpu.Configure(filters,shader);
                var row=new Row{scope=scope,lighting=night?"night":"day",sceneRenderers=all.Length,sourceUniqueMaterials=Unique(all),selectedTriangles=orig.Sum(m=>m.triangles.Length/3),selectedSlots=mats.Sum(x=>x.Length)};
                double Render(string path){var t=Stopwatch.StartNew();var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();if(path!=null)File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;return t.Elapsed.TotalMilliseconds;}
                Render(null);Render(null);for(int i=0;i<times.Length;i++)row.staticCaptureMeanMs+=Render(folder+"/"+key+"_static_"+i+".png")/times.Length;
                var t=Stopwatch.StartNew();cpu.Apply(true,false);t.Stop();row.cpuApplyMs=t.Elapsed.TotalMilliseconds;row.cpuMeshes=cpu.ActiveMeshes;row.cpuUploadedVertices=cpu.UploadedVertices;row.cpuTickP95Ms=P95(cpu.Tick);Render(null);for(int i=0;i<times.Length;i++){cpu.Tick(times[i]);row.cpuCaptureMeanMs+=Render(folder+"/"+key+"_cpu_"+i+".png")/times.Length;}cpu.Restore();
                t.Restart();gpu.Apply(true,false);t.Stop();row.shaderApplyMs=t.Elapsed.TotalMilliseconds;row.shaderRenderers=gpu.ActiveRenderers;row.shaderSlots=gpu.AnimatedSlots;row.shaderVariants=gpu.TemporaryMaterials;row.shaderRejected=gpu.RejectedRenderers;row.shaderUniqueMaterials=Unique(all);if(!gpu.Moving||gpu.ActiveRenderers!=row.cpuMeshes||gpu.RejectedRenderers!=0)throw new Exception("Foliage subset mismatch "+key+" GPU="+gpu.ActiveRenderers+" CPU="+row.cpuMeshes+" rejected="+gpu.RejectedRenderers);
                gpu.SetStrength(0);Render(null);Render(folder+"/"+key+"_shader_zero.png");gpu.SetStrength(1);row.shaderTickP95Ms=P95(gpu.Tick);for(int i=0;i<times.Length;i++){gpu.Tick(times[i]);row.shaderCaptureMeanMs+=Render(folder+"/"+key+"_shader_"+i+".png")/times.Length;}
                row.sameMeshRefs=orig.SequenceEqual(filters.Select(f=>f.sharedMesh));if(!row.sameMeshRefs)throw new Exception("Shader changed mesh refs");for(int k=0;k<filters.Length;k++){var m=filters[k].GetComponent<MeshRenderer>().sharedMaterials;if(m.Length!=mats[k].Length)throw new Exception("Material slot count changed");for(int s=0;s<m.Length;s++)if(!Art65FoliagePreview.IsFoliage(mats[k][s])&&m[s]!=mats[k][s])throw new Exception("Non-foliage material changed");}
                row.unchangedNonFoliageMaterials=true;gpu.Apply(true,true);row.lowStatic=!gpu.Moving&&orig.SequenceEqual(filters.Select(f=>f.sharedMesh));row.sourceMaterialsRestored=mats.Select((m,i)=>m.SequenceEqual(filters[i].GetComponent<MeshRenderer>().sharedMaterials)).All(x=>x);if(!row.lowStatic||!row.sourceMaterialsRestored)throw new Exception("Static fallback restoration failed");rows.Add(row);c.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(im);Object.DestroyImmediate(p);
            }
            Directory.CreateDirectory("../Docs/Art/TFART67");File.WriteAllText("../Docs/Art/TFART67/metrics.json",JsonUtility.ToJson(new Report{unity=Application.unityVersion,gpu=SystemInfo.graphicsDeviceName,device=SystemInfo.graphicsDeviceType.ToString(),gpuTiming="N/A; Tick measures CPU wall time only; capture includes render + readback + PNG write, not GPU or live FPS",panelWidth=960,panelHeight=540,times=times,rows=rows.ToArray()},true));Debug.Log("ART67_CAPTURE_PASS 52 matched actual renders "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
    }
}
