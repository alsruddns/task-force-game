#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Diagnostics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using Object=UnityEngine.Object;

namespace TaskForce.Art.DistancePreview.Tests
{
    public sealed class Art55PlayMode
    {
        static void Ultra(GameObject g,bool value)
        {
            var r=g.GetComponent<Art48ImpostorPreview>();if(r!=null){r.Evaluate(value?12:18);return;}
            g.GetComponent<Art49HoundPreview>().Evaluate(value?12:18);
        }
        static SkinnedMeshRenderer Skin(GameObject g)=>g.GetComponent<DistanceMeshPreview>().Parts[0].renderer;
        static void Capture(Camera c,string path)
        {
            var prior=c.targetTexture;
            var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;
            var request=new RenderPipeline.StandardRequest{destination=rt};
            RenderPipeline.SubmitRenderRequest(c,request);RenderPipeline.SubmitRenderRequest(c,request);
            RenderTexture.active=rt;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            im.ReadPixels(new Rect(0,0,1920,1080),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());
            RenderTexture.active=null;c.targetTexture=prior;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(im);
        }
        [UnityTest] public IEnumerator FourteenHiddenPixelsRestoreOriginalLoopPhase()
        {
            bool diagnostic=Environment.GetEnvironmentVariable("TFART55_DIAGNOSTIC")=="1";
            var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Docs/Art/TFART55"));
            if(diagnostic)Directory.CreateDirectory(output);
            foreach(bool hound in new[]{false,true})
            {
                string name=hound?"Hound":"Runner";
                string scene=hound?"Assets/TaskForce/Art/TFART49/TFART49_Preview.unity":"Assets/TaskForce/Art/TFART48/TFART48_Preview.unity";
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));yield return null;
                var prototype=hound?Object.FindFirstObjectByType<Art49HoundPreview>().gameObject:Object.FindFirstObjectByType<Art48ImpostorPreview>().gameObject;
                var cam=Object.FindFirstObjectByType<Camera>();
                var root=GameObject.Find("Map01_EnvironmentModules");if(root!=null)root.SetActive(false);
                foreach(var actor in Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))if(actor.gameObject!=prototype)actor.gameObject.SetActive(false);
                var grid=new GameObject[16];var gates=new Art55VisualClockPreview[16];var anim=new Animator[16];
                // Two groups of eight with matched initial phases. Clones are visual-only and have no game systems.
                for(int i=0;i<16;i++)
                {
                    grid[i]=Object.Instantiate(prototype);grid[i].name=name+" visual "+i;
                    int k=i%8;grid[i].transform.SetPositionAndRotation(new Vector3((k%4-1.5f)*3,0,(k/4-1.5f)*3+(i>=8?6:0)),Quaternion.identity);
                    anim[i]=grid[i].GetComponent<Animator>();anim[i].applyRootMotion=false;anim[i].cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    var gate=grid[i].AddComponent<Art55VisualClockPreview>();gate.Configure(anim[i]);gates[i]=gate;
                }
                prototype.SetActive(false);
                yield return null;
                cam.orthographic=true;cam.orthographicSize=100;cam.transform.position=new Vector3(0,50,-40);cam.transform.LookAt(Vector3.zero);
                cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.30f,.33f,.35f);RenderSettings.fog=false;
                // Initialize same clip state for all matched pairs; no frame yields during timing/phase comparisons.
                var startingPositions=grid.Select(g=>g.transform.position).ToArray();
                var originalControllers=anim.Select(a=>a.runtimeAnimatorController).ToArray();
                for(int i=0;i<16;i++){
                    Ultra(grid[i],false);anim[i].Play(hound?"Base Layer.Walk":"Base Layer.Ambient",0,.14f+(i%8)*.061f);anim[i].Update(0);
                    grid[i].GetComponent<DistanceMeshPreview>().Apply(true);Ultra(grid[i],true);
                    gates[i].SetAllowed(i>=8,0);gates[i].Tick(0);
                }
                Assert.AreEqual(8,gates.Count(g=>g.Suspended));
                Assert.AreEqual(8,anim.Count(a=>a.enabled));
                Assert.IsTrue(grid.All(g=>!Skin(g).enabled));
                if(diagnostic && SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11)
                    Capture(cam,Path.Combine(output,name+"_Ultra.png"));
                const float step=1f/60f;const int count=90;
                var aTimes=new double[count];var bTimes=new double[count];var sw=new Stopwatch();
                for(int j=1;j<=count;j++)
                {
                    sw.Restart();for(int i=0;i<8;i++)anim[i].Update(step);sw.Stop();aTimes[j-1]=sw.Elapsed.TotalMilliseconds;
                    sw.Restart();for(int i=8;i<16;i++)gates[i].Tick(j*step);sw.Stop();bTimes[j-1]=sw.Elapsed.TotalMilliseconds;
                }
                float maxAngle=0,maxPos=0,maxPhase=0;
                for(int i=0;i<16;i++){Ultra(grid[i],false);gates[i].Tick(count*step);grid[i].GetComponent<DistanceMeshPreview>().Apply(false);}
                for(int i=0;i<8;i++){
                    float p0=anim[i].GetCurrentAnimatorStateInfo(0).normalizedTime,p1=anim[i+8].GetCurrentAnimatorStateInfo(0).normalizedTime;
                    maxPhase=Mathf.Max(maxPhase,Mathf.Abs(Mathf.DeltaAngle(p0*360,p1*360))/360);
                    var s=Skin(grid[i]);var t=Skin(grid[i+8]);Assert.AreEqual(s.bones.Length,t.bones.Length);
                    for(int b=0;b<s.bones.Length;b++){
                        maxAngle=Mathf.Max(maxAngle,Quaternion.Angle(s.bones[b].localRotation,t.bones[b].localRotation));
                        maxPos=Mathf.Max(maxPos,Vector3.Distance(s.bones[b].localPosition,t.bones[b].localPosition));
                    }
                }
                Assert.IsTrue(anim.All(a=>a.enabled));Assert.IsTrue(grid.All(g=>Skin(g).enabled));
                Assert.AreEqual(0,gates.Count(g=>g.Suspended));
                Assert.Less(maxPhase,.003f);Assert.Less(maxAngle,1f);Assert.Less(maxPos,.002f);
                for(int i=0;i<16;i++){Assert.AreSame(originalControllers[i],anim[i].runtimeAnimatorController);Assert.Less(Vector3.Distance(startingPositions[i],grid[i].transform.position),.0001f);}
                cam.orthographicSize=9.5f;cam.transform.position=new Vector3(0,24,-25);cam.transform.LookAt(new Vector3(0,.8f,0));
                if(diagnostic && SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11)
                    Capture(cam,Path.Combine(output,name+"_Restored.png"));
                for(int i=0;i<16;i++){gates[i].SetAllowed(false,2);Ultra(grid[i],true);gates[i].Tick(2);Assert.IsFalse(gates[i].Suspended);Assert.IsTrue(anim[i].enabled);Ultra(grid[i],false);}
                // Separate explicit CPU-only samples, not game/frame timings. No diagnostic files during routine regression.
                if(diagnostic){
                    string msg=$"{name}: 16 display-only actors (8 baseline + 8 gated), 90 manual ticks, advance 1.5s; baseline animator Update mean {aTimes.Average():F5} ms/p95 {aTimes.OrderBy(x=>x).ElementAt(85):F5}; gated Tick mean {bTimes.Average():F5} ms/p95 {bTimes.OrderBy(x=>x).ElementAt(85):F5}; max normalized phase delta {maxPhase:F8}; max bone rotation delta {maxAngle:F6} deg; max local bone position delta {maxPos:F8}m";
                    File.AppendAllText(Path.Combine(output,"metrics.txt"),msg+Environment.NewLine);UnityEngine.Debug.Log(msg);
                }
                foreach(var g in grid)Object.Destroy(g);
            }
        }
    }
}
#endif

