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
namespace TaskForce.Art.SurfacePolish
{
    public static class TfArt69Capture
    {
        [Serializable] sealed class Shot{public string name;public double wallMs;}
        [Serializable] sealed class Report{public string gpu,device,unity,scope;public int width,height;public Shot[] shots;}
        [Serializable] sealed class AssetRef{public string path,guid,localId,name;}
        [Serializable] sealed class Binding{public string rendererName;public AssetRef near,far;public AssetRef[] standardMaterials,reducedMaterials;}
        [Serializable] sealed class Bindings{public Binding[] rows;}
        static AssetRef Ref(UnityEngine.Object asset){if(asset==null||!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset,out string guid,out long id))throw new Exception("Missing actual asset identifier");return new AssetRef{path="Game/"+AssetDatabase.GetAssetPath(asset),guid=guid,localId=id.ToString(System.Globalization.CultureInfo.InvariantCulture),name=asset.name};}
        public static void Capture(){const string dir="../Docs/Art/TFART69";ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");var prior=QualitySettings.renderPipeline;try{
            EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART69/TFART69_Preview.unity");var view=UnityEngine.Object.FindFirstObjectByType<Art69DistrictComparison>();view.Begin();var c=view.View;c.aspect=16f/9;var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);var shots=new List<Shot>();File.WriteAllText(dir+"/asset_bindings.json",JsonUtility.ToJson(new Bindings{rows=view.Patches.Select(p=>new Binding{rendererName=p.filter.name,near=Ref(p.near),far=Ref(p.far),standardMaterials=p.nearMats.Select(Ref).ToArray(),reducedMaterials=p.farMats.Select(Ref).ToArray()}).ToArray()},true));
            foreach(int region in new[]{-1,5,6,3})foreach(bool revised in new[]{false,true}){view.Apply(revised,region);string name=(region==-1?"Overview":region==5?"City":region==6?"Industry":"Harbor")+"_"+(revised?"Revised":"Original");var t=Stopwatch.StartNew();var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();File.WriteAllBytes(dir+"/"+name+".png",im.EncodeToPNG());RenderTexture.active=null;shots.Add(new Shot{name=name,wallMs=t.Elapsed.TotalMilliseconds});}
            c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);view.Restore();File.WriteAllText(dir+"/capture_metrics.json",JsonUtility.ToJson(new Report{gpu=SystemInfo.graphicsDeviceName,device=SystemInfo.graphicsDeviceType.ToString(),unity=Application.unityVersion,width=1920,height=1080,scope="Actual same-camera isolated visual captures, original/revised. Wall time includes two render submissions, readback and PNG write; not GPU timing or game FPS.",shots=shots.ToArray()},true));Debug.Log("ART69_CAPTURE_PASS 8 FHD "+SystemInfo.graphicsDeviceName);
        }finally{QualitySettings.renderPipeline=prior;}}
    }
}
