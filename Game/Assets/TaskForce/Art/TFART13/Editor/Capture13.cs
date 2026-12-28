using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.CharacterPolish
{
    public static class Capture13
    {
        public static void Capture()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new System.Exception("No GPU");
            UnityEditor.ShaderUtil.allowAsyncCompilation=false;var previous=QualitySettings.renderPipeline;
            try
            {
                foreach(var id in new[]{"12","13"})
                {
                    EditorSceneManager.OpenScene($"Assets/TaskForce/Art/TFART{id}/TFART{id}_Preview.unity",OpenSceneMode.Single);
                    foreach(var a in Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))
                    {
                        a.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Idle").SampleAnimation(a.gameObject,0);
                        a.GetComponent<DistanceMeshPreview>().Apply(false);
                    }
                    var camera=Object.FindFirstObjectByType<Camera>();var current=Object.FindFirstObjectByType<ArtLightingPreset>();current.Apply(false,false);
                    Render(camera,$"ART{id}_RTS_Day",1920,1080);
                    if(id=="13"){current.Apply(true,false);Render(camera,"ART13_RTS_Dusk",1920,1080);current.Apply(false,false);}
                    // Identical visual equipment and close inspection camera for each pilot.
                    foreach(string actor in id=="12"?new[]{"Operator_00"}:new[]{"Operator_00","Operator_01"})
                    {
                        var all=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsInactive.Include,FindObjectsSortMode.None);foreach(var v in all)v.gameObject.SetActive(v.name==actor);var unit=GameObject.Find(actor);var eq=unit.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
                        unit.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood);
                        var pos=unit.transform.position;
                        camera.transform.position=pos+unit.transform.forward*4+unit.transform.right*2.1f+Vector3.up*2.4f;
                        camera.transform.LookAt(pos+Vector3.up*.91f);camera.orthographicSize=1.06f;
                        Render(camera,$"ART{id}_{(actor=="Operator_00"?"Ethan":"Claire")}_Close",1200,1200);
                    }
                    current.RestorePipeline();
                }
            }
            finally{QualitySettings.renderPipeline=previous;}
            Debug.Log("TFART13_RENDER_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera camera,string file,int width,int height)
        {
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
            var request=new RenderPipeline.StandardRequest{destination=target};RenderPipeline.SubmitRenderRequest(camera,request);RenderPipeline.SubmitRenderRequest(camera,request);
            RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
            File.WriteAllBytes($"../Docs/Art/TFART13/{file}.png",image.EncodeToPNG());
            RenderTexture.active=null;camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(image);
        }
    }
}
