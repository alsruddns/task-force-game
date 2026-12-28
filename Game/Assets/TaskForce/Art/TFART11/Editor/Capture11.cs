using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.EnvironmentPolish
{
    public static class Capture11
    {
        public static void Capture()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new System.Exception("No GPU");
            UnityEditor.ShaderUtil.allowAsyncCompilation=false;var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(var id in new[]{"10","11"})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{id}/TFART{id}_Preview.unity",OpenSceneMode.Single);
                    foreach(var a in Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
                    {
                        a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);
                        a.GetComponent<DistanceMeshPreview>().Apply(false);
                    }
                    var camera=Object.FindFirstObjectByType<Camera>();var current=Object.FindFirstObjectByType<ArtLightingPreset>();
                    foreach(bool dusk in new[]{false,true})
                    {current.Apply(dusk,false);Render(camera,$"ART{id}_{(dusk?"Dusk":"Day")}");}
                    current.Apply(false,false);
                    // Additionally inspect both complete shelters; regular RTS image intentionally crops one edge.
                    camera.transform.position+=new Vector3(0,0,12);
                    Render(camera,$"ART{id}_Shelters");
                    current.RestorePipeline();
                }
            }
            finally{QualitySettings.renderPipeline=previous;}
            Debug.Log("TFART11_RENDER_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera camera,string file)
        {
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
            var request=new RenderPipeline.StandardRequest{destination=target};RenderPipeline.SubmitRenderRequest(camera,request);RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
            File.WriteAllBytes($"../Docs/Art/TFART11/{file}.png",image.EncodeToPNG());
            RenderTexture.active=null;camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
        }
    }
}
