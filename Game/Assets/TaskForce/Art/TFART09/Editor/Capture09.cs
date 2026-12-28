using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
namespace TaskForce.Art.DistancePreview
{
    public static class Capture09
    {
        public static void Capture()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new System.Exception("No GPU");
            UnityEditor.ShaderUtil.allowAsyncCompilation=false;
            foreach(var zoom in new[]{13.78125f,42f})
            {
                foreach(bool far in new[]{false,true})
                {
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART09/TFART09_Preview.unity",OpenSceneMode.Single);
                    foreach(var a in Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
                    {
                        a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);
                        a.GetComponent<DistanceMeshPreview>().Apply(far);
                    }
                    var camera=Object.FindFirstObjectByType<Camera>();camera.orthographicSize=zoom;
                    var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
                    var request=new RenderPipeline.StandardRequest{destination=target};RenderPipeline.SubmitRenderRequest(camera,request);RenderPipeline.SubmitRenderRequest(camera,request);
                    RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                    string label=zoom<20?"RTS":"Far";File.WriteAllBytes($"../Docs/Art/TFART09/{label}_{(far?"LOD1":"LOD0")}.png",image.EncodeToPNG());
                    RenderTexture.active=null;camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
                }
            }
            Debug.Log("TFART09_RENDER_PASS "+SystemInfo.graphicsDeviceName);
        }
    }
}
