using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;

namespace TaskForce.Art.CompareBodies
{
    public static partial class Capture17
    {
        // Camera-facing static visual cards only. No gameplay objects, scripts, AI or simulation.
        [Serializable] public sealed class Art54Row
        {
            public int width,height,objects,inFrustum,pixelCells,triangles,renderers,sharedMeshes,sharedMaterials,samples;
            public double cpuMeanMs,cpuP95Ms,cpuP99Ms,cpuMaxMs,readbackMeanMs,renderTotalMs;
            public long threadAllocatedBytes,monoUsedBytes,totalAllocatedBytes,totalReservedBytes;
            public int gc0,gc1,gc2;
        }
        [Serializable] public sealed class Art54Report
        {
            public string gpu,device,driver,cpu,unity,gpuTiming="N/A: synchronous editor render requests, not player frame timings";
            public int gpuMemoryMB,systemMemoryMB,seed=54001,warmups=6;
            public Art54Row[] rows;
        }
        static double Percentile(double[] a,double q)
        { var s=a.OrderBy(x=>x).ToArray();return s[Math.Max(0,(int)Math.Ceiling(s.Length*q)-1)]; }

        public static void CaptureBillboards54()
        {
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D11)throw new Exception("D3D11 required");
            ShaderUtil.allowAsyncCompilation=false;
            var output="../Docs/Art/TFART54";Directory.CreateDirectory(output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            RenderSettings.fog=false;
            var c=new GameObject("ART54 isolated pixel grid").AddComponent<Camera>();
            c.orthographic=true;c.orthographicSize=104;c.nearClipPlane=.1f;c.farClipPlane=600;
            c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.60f,.64f,.67f);
            c.transform.position=new Vector3(0,90,-130);c.transform.LookAt(Vector3.zero);
            c.allowHDR=false;c.allowMSAA=false;
            var mats=new[]{AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART48/RunnerImpostor.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART49/HoundImpostor.mat")};
            var meshes=new Mesh[2,8];
            for(int k=0;k<2;k++)for(int d=0;d<8;d++)
                meshes[k,d]=AssetDatabase.LoadAssetAtPath<Mesh>(k==0?$"Assets/TaskForce/Art/TFART48/Meshes/Direction_{d}.asset":$"Assets/TaskForce/Art/TFART49/Meshes/Frame_{d}.asset");
            var rng=new System.Random(54001);
            int[] slots=Enumerable.Range(0,2500).ToArray();
            for(int i=slots.Length-1;i>0;i--){int j=rng.Next(i+1);(slots[i],slots[j])=(slots[j],slots[i]);}
            var cards=new GameObject[2500];var rs=new MeshRenderer[2500];
            for(int i=0;i<cards.Length;i++){
                int slot=slots[i],k=i%2,d=rng.Next(8);
                var o=new GameObject("Visual card "+i);cards[i]=o;
                o.transform.SetPositionAndRotation(c.transform.right*((slot%50-24.5f)*4)+c.transform.up*((slot/50-24.5f)*4),c.transform.rotation);
                o.AddComponent<MeshFilter>().sharedMesh=meshes[k,d];var r=o.AddComponent<MeshRenderer>();rs[i]=r;
                r.sharedMaterial=mats[k];r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;o.SetActive(false);
            }
            var report=new Art54Report{gpu=SystemInfo.graphicsDeviceName,device=SystemInfo.graphicsDeviceType.ToString(),driver=SystemInfo.graphicsDeviceVersion,cpu=SystemInfo.processorType,unity=Application.unityVersion,gpuMemoryMB=SystemInfo.graphicsMemorySize,systemMemoryMB=SystemInfo.systemMemorySize};
            var rows=new System.Collections.Generic.List<Art54Row>();
            foreach(var res in new[]{new Vector2Int(1920,1080),new Vector2Int(2560,1440)}){
                var rt=new RenderTexture(res.x,res.y,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;c.aspect=(float)res.x/res.y;
                var im=new Texture2D(res.x,res.y,TextureFormat.RGB24,false);
                var tiny=new Texture2D(1,1,TextureFormat.RGB24,false);
                var req=new RenderPipeline.StandardRequest{destination=rt};
                foreach(int n in new[]{300,500,1000,2500}){
                    for(int i=0;i<cards.Length;i++)cards[i].SetActive(i<n);
                    var planes=GeometryUtility.CalculateFrustumPlanes(c);
                    int inside=rs.Take(n).Count(r=>GeometryUtility.TestPlanesAABB(planes,r.bounds));
                    if(inside!=n)throw new Exception("unexpected offscreen card");
                    var row=new Art54Row{width=res.x,height=res.y,objects=n,inFrustum=inside,triangles=n*2,renderers=n,
                        sharedMaterials=rs.Take(n).Select(r=>r.sharedMaterial).Distinct().Count(),
                        sharedMeshes=cards.Take(n).Select(o=>o.GetComponent<MeshFilter>().sharedMesh).Distinct().Count(),samples=24};
                    Action drain=()=>{RenderTexture.active=rt;tiny.ReadPixels(new Rect(0,0,1,1),0,0,false);RenderTexture.active=null;};
                    for(int j=0;j<report.warmups;j++){RenderPipeline.SubmitRenderRequest(c,req);drain();}
                    var a=new double[row.samples];var b=new double[row.samples];int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);long bytes=GC.GetAllocatedBytesForCurrentThread();
                    var sw=new Stopwatch();
                    for(int j=0;j<row.samples;j++){
                        sw.Restart();RenderPipeline.SubmitRenderRequest(c,req);sw.Stop();a[j]=sw.Elapsed.TotalMilliseconds;
                        sw.Restart();drain();sw.Stop();b[j]=sw.Elapsed.TotalMilliseconds;
                    }
                    row.threadAllocatedBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;row.gc0=GC.CollectionCount(0)-g0;row.gc1=GC.CollectionCount(1)-g1;row.gc2=GC.CollectionCount(2)-g2;
                    row.cpuMeanMs=a.Average();row.cpuP95Ms=Percentile(a,.95);row.cpuP99Ms=Percentile(a,.99);row.cpuMaxMs=a.Max();row.readbackMeanMs=b.Average();row.renderTotalMs=a.Sum()+b.Sum();
                    row.monoUsedBytes=Profiler.GetMonoUsedSizeLong();row.totalAllocatedBytes=Profiler.GetTotalAllocatedMemoryLong();row.totalReservedBytes=Profiler.GetTotalReservedMemoryLong();
                    // Full capture outside timing. Disjoint camera-space cells independently checked against measured background.
                    RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,res.x,res.y),0,0);im.Apply();RenderTexture.active=null;
                    var pix=im.GetPixels32();var bg=pix[0];int visible=0;float step=res.y/208f*4;
                    for(int i=0;i<n;i++){
                        var sp=c.WorldToScreenPoint(cards[i].transform.position);int radius=Mathf.FloorToInt(step*.47f);bool found=false;
                        for(int y=(int)sp.y-radius;y<=(int)sp.y+radius&&!found;y++)for(int x=(int)sp.x-radius;x<=(int)sp.x+radius;x++){
                            var v=pix[y*res.x+x];if(Math.Abs(v.r-bg.r)+Math.Abs(v.g-bg.g)+Math.Abs(v.b-bg.b)>30){found=true;break;}
                        }
                        if(found)visible++;
                    }
                    row.pixelCells=visible;if(visible!=n)throw new Exception($"Only {visible}/{n} distinct visible cells");
                    if(n==2500)File.WriteAllBytes(output+$"/Grid_{res.x}x{res.y}.png",im.EncodeToPNG());
                    rows.Add(row);report.rows=rows.ToArray();File.WriteAllText(output+"/measurements.json",JsonUtility.ToJson(report,true));
                    UnityEngine.Debug.Log($"ART54 {res.x}x{res.y} {n} pixel cells {visible} CPU p95 {row.cpuP95Ms:F2}ms readback mean {row.readbackMeanMs:F2}ms");
                    if(row.cpuMaxMs>1000||row.totalReservedBytes>8L*1024*1024*1024)throw new Exception("Bounded test safety limit exceeded");
                }
                c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);UnityEngine.Object.DestroyImmediate(tiny);
            }
            UnityEngine.Debug.Log("ART54_COMPLETE actual static billboard rendering only");
        }
    }
}
