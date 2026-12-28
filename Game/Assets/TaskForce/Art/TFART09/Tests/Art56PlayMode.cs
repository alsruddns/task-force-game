#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using Object=UnityEngine.Object;

namespace TaskForce.Art.DistancePreview.Tests
{
    public sealed class Art56PlayMode
    {
        [Serializable] sealed class Row
        {
            public string species,mode,original,marker;
            public int actors,frames,farPictureCount,farSkinVisible,nearSkinVisible,farAnimatorEnabled,markerSamples;
            public float visualElapsed,phaseAtStart,phaseAtFarEnd,phaseAtNear,phaseDeltaFromOriginal,hiddenBoneRotation,restoredBoneDifference;
            public double markerMeanMs,markerP95Ms;
        }
        [Serializable] sealed class Report
        {
            public string device,gpu,unity,markerCandidates;
            public Row[] rows;
        }
        static SkinnedMeshRenderer Skin(GameObject g)=>g.GetComponent<DistanceMeshPreview>().Parts[0].renderer;
        static bool Ultra(GameObject g)=>g.GetComponent<Art48ImpostorPreview>()!=null?g.GetComponent<Art48ImpostorPreview>().Ultra:g.GetComponent<Art49HoundPreview>().Ultra;
        static float Phase(Animator a)=>a.GetCurrentAnimatorStateInfo(0).normalizedTime;
        static float Delta(float a,float b)=>Mathf.Abs(Mathf.DeltaAngle(a*360,b*360))/360;
        static Quaternion[] Rotations(GameObject g)=>Skin(g).bones.Select(b=>b.localRotation).ToArray();
        static float MaxAngle(Quaternion[] a,Quaternion[] b)=>a.Zip(b,(x,y)=>Quaternion.Angle(x,y)).Max();
        static void Snapshot(Camera c,RenderTexture rt,string path)
        {
            var req=new RenderPipeline.StandardRequest{destination=rt};
            RenderPipeline.SubmitRenderRequest(c,req);
            RenderTexture.active=rt;var im=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();
            File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;Object.DestroyImmediate(im);
        }
        [UnityTest] public IEnumerator Art56AutomaticPresentationCullingComparison()
        {
            if(Environment.GetEnvironmentVariable("TFART56_DIAGNOSTIC")!="1" || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D11)
                Assert.Ignore("Optional actual D3D11 automatic animation comparison; run TFART56_DIAGNOSTIC=1.");
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Docs/Art/TFART56"));Directory.CreateDirectory(dir);
            var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);
            var candidates=handles.Select(ProfilerRecorderHandle.GetDescription).Where(d=>d.Name.IndexOf("animat",StringComparison.OrdinalIgnoreCase)>=0).Select(d=>d.Name).Distinct().OrderBy(n=>n).ToArray();
            var report=new Report{device=SystemInfo.graphicsDeviceType.ToString(),gpu=SystemInfo.graphicsDeviceName,unity=Application.unityVersion,markerCandidates=string.Join("; ",candidates)};
            var rows=new List<Row>();float prior=Time.captureDeltaTime;
            try{
                Time.captureDeltaTime=1f/60f;
                foreach(bool hound in new[]{false,true})
                {
                    string species=hound?"Hound":"Runner";
                    yield return EditorSceneManager.LoadSceneAsyncInPlayMode(hound?"Assets/TaskForce/Art/TFART49/TFART49_Preview.unity":"Assets/TaskForce/Art/TFART48/TFART48_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
                    var prototype=hound?Object.FindFirstObjectByType<Art49HoundPreview>().gameObject:Object.FindFirstObjectByType<Art48ImpostorPreview>().gameObject;
                    var cam=Object.FindFirstObjectByType<Camera>();var root=GameObject.Find("Map01_EnvironmentModules");if(root!=null)root.SetActive(false);
                    foreach(var v in Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))if(v.gameObject!=prototype)v.gameObject.SetActive(false);
                    foreach(var other in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))if(other!=cam)other.enabled=false;
                    var original=prototype.GetComponent<Animator>().cullingMode;
                    var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();cam.targetTexture=rt;cam.aspect=16f/9;
                    cam.orthographic=true;cam.transform.position=new Vector3(0,30,-30);cam.transform.LookAt(Vector3.zero);
                    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.30f,.33f,.35f);RenderSettings.fog=false;
                    Quaternion[] originalNear=null;float originalPhase=0;
                    var modeNames=new[]{"Original","CullUpdateTransforms","CullCompletely","Art55"};
                    foreach(string mode in modeNames){
                        cam.orthographicSize=9.5f;
                        var grid=new GameObject[16];var anim=new Animator[16];var gates=new Art55VisualClockPreview[16];
                        for(int i=0;i<16;i++){
                            var g=Object.Instantiate(prototype);g.SetActive(true);grid[i]=g;g.name=species+" decorative "+i;
                            g.transform.SetPositionAndRotation(new Vector3((i%4-1.5f)*3,0,(i/4-1.5f)*3),Quaternion.identity);
                            var a=g.GetComponent<Animator>();anim[i]=a;a.applyRootMotion=false;
                            a.cullingMode=mode=="CullUpdateTransforms"?AnimatorCullingMode.CullUpdateTransforms:mode=="CullCompletely"?AnimatorCullingMode.CullCompletely:original;
                            var gate=g.AddComponent<Art55VisualClockPreview>();gate.Configure(a);gates[i]=gate;
                        }
                        prototype.SetActive(false);
                        for(int j=0;j<4;j++)yield return null;
                        Assert.AreEqual(16,grid.Count(g=>Skin(g).enabled));
                        // Set the same phase only once; automatic player-loop updates thereafter.
                        for(int i=0;i<16;i++){anim[i].Play(hound?"Base Layer.Walk":"Base Layer.Ambient",0,.17f+(i%4)*.08f);anim[i].Update(0);gates[i].SetAllowed(mode=="Art55",Time.time);}
                        cam.orthographicSize=115;
                        for(int j=0;j<4;j++)yield return null;
                        var row=new Row{species=species,mode=mode,original=original.ToString(),actors=16,frames=60,farPictureCount=grid.Count(Ultra),farSkinVisible=grid.Count(g=>Skin(g).isVisible),farAnimatorEnabled=anim.Count(a=>a.enabled)};
                        Assert.AreEqual(16,row.farPictureCount);Assert.IsTrue(grid.All(g=>!Skin(g).enabled));
                        Assert.AreEqual(mode=="Art55"?0:16,row.farAnimatorEnabled);
                        row.phaseAtStart=anim[0].enabled?Phase(anim[0]):-1;var bone0=Rotations(grid[0]);float start=Time.time;
                        // Use only a real available Unity marker; no substitute frame timer asserted as Animator CPU.
                        string marker=new[]{"Animators.Update","Animator.ProcessAnimations","PreLateUpdate.DirectorUpdateAnimationBegin"}.FirstOrDefault(n=>candidates.Contains(n));
                        row.marker=marker??"N/A";var samples=new List<double>();
                        ProfilerRecorder recorder=default;
                        try{
                            if(marker!=null)recorder=ProfilerRecorder.StartNew(handles.Select(ProfilerRecorderHandle.GetDescription).First(d=>d.Name==marker).Category,marker,64);
                            for(int j=0;j<60;j++){
                                yield return null;
                                if(recorder.Valid && recorder.LastValue>0)samples.Add(recorder.LastValue/1000000d);
                            }
                        }finally{if(recorder.Valid)recorder.Dispose();}
                        row.markerSamples=samples.Count;if(samples.Count>0){row.markerMeanMs=samples.Average();row.markerP95Ms=samples.OrderBy(x=>x).ElementAt(Mathf.CeilToInt(samples.Count*.95f)-1);}
                        row.visualElapsed=Time.time-start;row.phaseAtFarEnd=anim[0].enabled?Phase(anim[0]):-1;row.hiddenBoneRotation=MaxAngle(bone0,Rotations(grid[0]));
                        cam.orthographicSize=9.5f;
                        for(int j=0;j<3;j++)yield return null;
                        row.nearSkinVisible=grid.Count(g=>Skin(g).isVisible);Assert.IsTrue(grid.All(g=>Skin(g).enabled));Assert.IsTrue(anim.All(a=>a.enabled));Assert.IsFalse(gates.Any(g=>g.Suspended));row.phaseAtNear=Phase(anim[0]);
                        var bones=Rotations(grid[0]);if(mode=="Original"){originalPhase=row.phaseAtNear;originalNear=bones;}
                        row.phaseDeltaFromOriginal=Delta(row.phaseAtNear,originalPhase);row.restoredBoneDifference=MaxAngle(bones,originalNear);
                        Snapshot(cam,rt,Path.Combine(dir,species+"_"+mode+"_Near.png"));
                        rows.Add(row);report.rows=rows.ToArray();File.WriteAllText(Path.Combine(dir,"comparison.json"),JsonUtility.ToJson(report,true));
                        UnityEngine.Debug.Log($"ART56 {species} {mode}: far {row.farPictureCount}, skin visible {row.farSkinVisible}, enabled Animator {row.farAnimatorEnabled}, phase near {row.phaseAtNear:F5}, drift {row.phaseDeltaFromOriginal:F5}, bone delta {row.restoredBoneDifference:F3}, marker {row.marker} n={row.markerSamples}");
                        foreach(var g in grid)Object.Destroy(g);yield return null;
                    }
                    cam.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);
                }
            }finally{Time.captureDeltaTime=prior;}
        }
    }
}
#endif
