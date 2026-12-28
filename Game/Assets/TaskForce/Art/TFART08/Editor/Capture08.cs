using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.OptimizationPreview
{
    public static class Capture08
    {
        public static void Capture()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new System.Exception("No graphics device");
            UnityEditor.ShaderUtil.allowAsyncCompilation=false; foreach(var id in new[]{"07","08"})
            {
                EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{id}/TFART{id}_Preview.unity",OpenSceneMode.Single);
                foreach(var a in Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
                    a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);
                var cam=Object.FindFirstObjectByType<Camera>();
                var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);
                target.Create();cam.targetTexture=target;
                var request=new RenderPipeline.StandardRequest{destination=target};
                if(!RenderPipeline.SupportsRenderRequest(cam,request))throw new System.Exception("URP render request unsupported");
                RenderPipeline.SubmitRenderRequest(cam,request); RenderPipeline.SubmitRenderRequest(cam,request);
                RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                File.WriteAllBytes($"../Docs/Art/TFART08/Unity_ART{id}.png",image.EncodeToPNG());
                RenderTexture.active=null;cam.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
            }
            Debug.Log("TFART08_RENDER_PASS "+SystemInfo.graphicsDeviceName);
        }
    }
}
