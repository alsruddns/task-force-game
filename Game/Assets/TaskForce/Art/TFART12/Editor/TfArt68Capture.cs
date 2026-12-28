using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TaskForce.Art.LightingPreview;
using Debug=UnityEngine.Debug;

namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt68Capture
    {
        [Serializable] sealed class Shot{public string name;public double wallMs;}
        [Serializable] sealed class Report{public string gpu,device,unity,scope;public int width,height;public Shot[] shots;}
        [Serializable] sealed class AssetRef{public string path,guid,localId,name;}
        [Serializable] sealed class Binding{public string rendererName;public AssetRef near,far;public AssetRef[] standardMaterials,reducedMaterials;}
        [Serializable] sealed class Bindings{public Binding[] rows;}
        static AssetRef Ref(UnityEngine.Object asset){if(asset==null||!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset,out string guid,out long id))throw new Exception("Missing actual asset identifier");return new AssetRef{path="Game/"+AssetDatabase.GetAssetPath(asset),guid=guid,localId=id.ToString(System.Globalization.CultureInfo.InvariantCulture),name=asset.name};}
        public static void Capture()
        {
            const string dir="../Docs/Art/TFART68";Directory.CreateDirectory(dir);ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var prior=QualitySettings.renderPipeline;
            try{
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART68/TFART68_Preview.unity");var preview=UnityEngine.Object.FindFirstObjectByType<Art68UrbanPreview>();var c=preview.View;
                File.WriteAllText(dir+"/asset_bindings.json",JsonUtility.ToJson(new Bindings{rows=preview.Parts.Select(p=>new Binding{rendererName=p.filter.name,near=Ref(p.standard),far=Ref(p.reduced),standardMaterials=p.standardMats.Select(Ref).ToArray(),reducedMaterials=p.reducedMats.Select(Ref).ToArray()}).ToArray()},true));
                QualitySettings.renderPipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/TaskForce/Art/TFART10/Art10_Standard.asset");
                var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);var shots=new List<Shot>();
                foreach(bool low in new[]{false,true})foreach(bool night in new[]{false,true})foreach(bool close in new[]{false,true}){
                    preview.Apply(low,night);preview.CameraPose(close);string name=(close?"Close":"RTS")+"_"+(night?"Night":"Day")+"_"+(low?"Reduced":"Standard");var timer=Stopwatch.StartNew();
                    var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();File.WriteAllBytes(dir+"/"+name+".png",im.EncodeToPNG());RenderTexture.active=null;timer.Stop();shots.Add(new Shot{name=name,wallMs=timer.Elapsed.TotalMilliseconds});
                }
                c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);preview.Apply(false,false);var report=new Report{gpu=SystemInfo.graphicsDeviceName,device=SystemInfo.graphicsDeviceType.ToString(),unity=Application.unityVersion,width=1920,height=1080,scope="Each offscreen capture includes two render submissions, readback, PNG encode/write. Not live FPS or isolated GPU timing. Identical standard pipeline for both geometry variants.",shots=shots.ToArray()};File.WriteAllText(dir+"/capture_metrics.json",JsonUtility.ToJson(report,true));Debug.Log("ART68_CAPTURE_PASS 8 FHD "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
    }
}
