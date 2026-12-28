using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.LightingPreview
{
    public static class Capture10
    {
        public static void Capture()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new System.Exception("No GPU");
            UnityEditor.ShaderUtil.allowAsyncCompilation=false;var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(var id in new[]{"09","10"})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{id}/TFART{id}_Preview.unity",OpenSceneMode.Single);
                    foreach(var a in Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
                    {
                        a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);
                        a.GetComponent<DistanceMeshPreview>().Apply(false);
                    }
                    var camera=Object.FindFirstObjectByType<Camera>();
                    var old=Object.FindFirstObjectByType<VignetteLighting>();var current=Object.FindFirstObjectByType<ArtLightingPreset>();
                    foreach(bool dusk in new[]{false,true})
                    {
                        if(id=="09")old.Apply(dusk);else current.Apply(dusk,false);
                        Render(camera,$"ART{id}_{(dusk?"Dusk":"Day")}");
                    }
                    if(current!=null){current.Apply(false,true);Render(camera,"ART10_LowSpec_Day");current.RestorePipeline();}
                }
            }
            finally{QualitySettings.renderPipeline=previous;}
            Debug.Log("TFART10_RENDER_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera camera,string file)
        {
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
            var request=new RenderPipeline.StandardRequest{destination=target};
            RenderPipeline.SubmitRenderRequest(camera,request);RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
            File.WriteAllBytes($"../Docs/Art/TFART10/{file}.png",image.EncodeToPNG());
            RenderTexture.active=null;camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
        }
    }
}
