using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.MotionPreview;
namespace TaskForce.Art.DistancePreview
{
    public sealed class ArtPlayerBenchmark : MonoBehaviour
    {
        [SerializeField] Camera view;
        public void Configure(Camera camera)=>view=camera;
        [Serializable] class Run {public string mode;public int actors,frames,vertices,triangles,gpuSamples,cpuSamples;public double frameMedianMs,frameP95Ms,cpuMainMedianMs,gpuMedianMs; }
        [Serializable] class Report {public string device,api,processor;public int width,height,graphicsMemoryMB;public Run[] runs;}
        static double P(double[] a,double percentile){if(a.Length==0)return 0;Array.Sort(a);return a[Math.Min(a.Length-1,(int)Math.Floor((a.Length-1)*percentile))];}
        IEnumerator Start()
        {
            if(!Environment.GetCommandLineArgs().Contains("-art09-benchmark"))yield break;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=-1;Screen.SetResolution(1920,1080,FullScreenMode.Windowed);
            view.orthographicSize=42; // same far framing for both modes
            var originals=FindObjectsByType<DistanceMeshPreview>(FindObjectsSortMode.None);
            // Warm shader variants and finish existing short routes before measuring.
            yield return new WaitForSecondsRealtime(5);
            var report=new Report{device=SystemInfo.graphicsDeviceName,api=SystemInfo.graphicsDeviceType.ToString(),processor=SystemInfo.processorType,graphicsMemoryMB=SystemInfo.graphicsMemorySize,width=Screen.width,height=Screen.height};
            var result=new List<Run>();
            for(int tier=0;tier<2;tier++)
            {
                if(tier==1)
                {
                    foreach(var actor in originals)for(int i=0;i<2;i++)
                    {
                        var clone=Instantiate(actor.gameObject,actor.transform.position+new Vector3(i==0?17:-17,0,i==0?6:-6),actor.transform.rotation);
                        var driver=clone.GetComponent<MotionRoutePreview>();if(driver!=null){driver.Configure(MotionRoutePreview.Gait.Idle,Vector3.right,0);}
                    }
                    yield return new WaitForSecondsRealtime(1);
                }
                var all=FindObjectsByType<DistanceMeshPreview>(FindObjectsSortMode.None);
                // Alternate to limit thermal/order effects; modest 11/33 actor runs, no gameplay or mass crowd.
                foreach(bool far in new[]{false,true,false,true})
                {
                    foreach(var a in all){a.SetAllowed(far);a.Apply(far);}
                    yield return new WaitForSecondsRealtime(1.5f);
                    var frame=new List<double>();var main=new List<double>();var gpu=new List<double>();var ft=new FrameTiming[1];
                    float until=Time.realtimeSinceStartup+2.5f;
                    while(Time.realtimeSinceStartup<until)
                    {
                        FrameTimingManager.CaptureFrameTimings();yield return null;
                        frame.Add(Time.unscaledDeltaTime*1000);
                        if(FrameTimingManager.GetLatestTimings(1,ft)>0)
                        {
                            if(ft[0].cpuMainThreadFrameTime>0)main.Add(ft[0].cpuMainThreadFrameTime);
                            if(ft[0].gpuFrameTime>0)gpu.Add(ft[0].gpuFrameTime);
                        }
                    }
                    var skins=all.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>()).Where(r=>r.enabled).ToArray();
                    result.Add(new Run{mode=far?"far":"near",actors=all.Length,frames=frame.Count,vertices=skins.Sum(s=>s.sharedMesh.vertexCount),triangles=skins.Sum(s=>s.sharedMesh.GetIndexCount(0)>0?(int)Enumerable.Range(0,s.sharedMesh.subMeshCount).Sum(k=>(long)s.sharedMesh.GetIndexCount(k))/3:0),frameMedianMs=P(frame.ToArray(),.5),frameP95Ms=P(frame.ToArray(),.95),cpuMainMedianMs=P(main.ToArray(),.5),gpuMedianMs=P(gpu.ToArray(),.5),gpuSamples=gpu.Count,cpuSamples=main.Count});
                }
            }
            report.runs=result.ToArray();string outPath=Environment.GetCommandLineArgs().SkipWhile(x=>x!="-art09-output").Skip(1).FirstOrDefault();
            if(!string.IsNullOrEmpty(outPath))File.WriteAllText(outPath,JsonUtility.ToJson(report,true));
            Debug.Log("TFART09_BENCHMARK "+JsonUtility.ToJson(report));Application.Quit();
        }
    }
}
