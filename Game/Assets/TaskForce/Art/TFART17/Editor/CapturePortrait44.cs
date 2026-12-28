using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.CompareBodies
{
    public static partial class Capture17
    {
        public static void CapturePortrait44()
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");
            var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART35/TFART35_Preview.unity",OpenSceneMode.Single);
                var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var lighting=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();lighting.Apply(false,false);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.22f,.27f,.31f);camera.aspect=1;RenderSettings.fog=false;
                var key=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Single(l=>l.type==LightType.Directional&&l.name!="Cool sky fill");
                var fill=GameObject.Find("Cool sky fill").GetComponent<Light>();key.color=new Color(1f,.95f,.86f);key.intensity=4.0f;key.transform.rotation=Quaternion.Euler(31,-75,0);key.shadows=LightShadows.None;
                fill.color=new Color(.66f,.80f,1f);fill.intensity=2.2f;fill.transform.rotation=Quaternion.Euler(19,75,0);fill.shadows=LightShadows.None;
                var rim=new GameObject("Portrait-only rim").AddComponent<Light>();rim.type=LightType.Directional;rim.color=new Color(.68f,.81f,1f);rim.intensity=1.2f;rim.transform.rotation=Quaternion.Euler(14,-160,0);rim.shadows=LightShadows.None;
                RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.58f,.63f,.68f);RenderSettings.ambientEquatorColor=new Color(.39f,.43f,.48f);RenderSettings.ambientGroundColor=new Color(.24f,.27f,.30f);
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);
                string[] names={"Ethan26","Claire26","Noah33","Alex33","Marcus34","Owen34","Victor35","Logan35","Raven35"};
                string[] ids={"Ethan","Claire","Noah","Alex","Marcus","Owen","Victor","Logan","Raven"};
                var roster=names.Select(GameObject.Find).ToArray();foreach(var a in roster)if(a==null)throw new Exception("Roster actor missing");
                Directory.CreateDirectory("../Docs/Art/TFART44");
                for(int i=0;i<roster.Length;i++)
                {
                    var a=roster[i];foreach(var g in roster)g.SetActive(g==a);
                    a.transform.SetPositionAndRotation(Vector3.zero,Quaternion.Euler(0,90,0));a.GetComponent<VisualGaitTransitionPreview>().Idle.SampleAnimation(a,0);
                    a.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood);a.GetComponent<DistanceMeshPreview>().Apply(false);
                    var head=a.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head").position;
                    var proxies=Proxies(new[]{a});Bake(proxies);CameraPose(camera,head+Vector3.down*.048f,new Vector3(6,.65f,-2.6f),.37f);
                    warmed=false;Render(camera,"../Docs/Art/TFART44/"+ids[i]+".png",384,384);Destroy(proxies);
                    Debug.Log("ART44 actual portrait "+ids[i]+" head "+head);
                }
                lighting.RestorePipeline();Debug.Log("TFART44_PORTRAITS_PASS "+SystemInfo.graphicsDeviceName);
            }
            finally{QualitySettings.renderPipeline=prior;}
        }
    }
}
