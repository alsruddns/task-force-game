using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.LightingPreview
{
    public static class BuildWater47
    {
        const string Root="Assets/TaskForce/Art/TFART47";
        static string Source(bool river)=>river?"Assets/TaskForce/Art/TFART38/TFART38_Preview.unity":"Assets/TaskForce/Art/TFART36/TFART36_Preview.unity";
        static string PathFor(bool river)=>Root+(river?"/TFART47_River.unity":"/TFART47_Harbor.unity");
        public static void Build()
        {
            foreach(bool river in new[]{false,true})
            {
                var s=EditorSceneManager.OpenScene(Source(river));EditorSceneManager.SaveScene(s,PathFor(river),true);s=EditorSceneManager.OpenScene(PathFor(river));
                var all=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);var slots=all.SelectMany(r=>r.sharedMaterials.Select((m,i)=>(m,i)).Where(x=>x.m!=null&&x.m.name.Contains("HarborWater")).Select(x=>new Art47WaterPreview.Slot{renderer=r,submesh=x.i})).ToArray();
                if(slots.Length==0)throw new System.Exception("No water surface");
                new GameObject("ART47 decorative water only").AddComponent<Art47WaterPreview>().Configure(slots);EditorSceneManager.SaveScene(s);
                Debug.Log("ART47 "+(river?"river":"harbor")+" "+slots.Length+" water slots "+slots.Sum(x=>x.renderer.GetComponent<MeshFilter>().sharedMesh.GetTriangles(x.submesh).Length/3)+" triangles, "+all.Length+" static renderers");
            }
            AssetDatabase.SaveAssets();
        }
        static void CameraPose(Camera c,Vector3 center,Vector3 off,float size){c.transform.position=center+off;c.transform.LookAt(center);c.orthographicSize=size;c.aspect=16f/9;}
        static void DayNight(bool night,bool river,Art36LookPreview look)
        {
            if(!river){look.Apply(true,night,false);return;}
            var sun=GameObject.Find("Art directional").GetComponent<Light>();var fill=GameObject.Find("Art fill").GetComponent<Light>();
            sun.color=night?new Color(.61f,.74f,.97f):new Color(1,.97f,.91f);sun.intensity=night?1.18f:2.55f;
            fill.color=night?new Color(.64f,.77f,1):new Color(.78f,.88f,1);fill.intensity=night?1.02f:.82f;
            RenderSettings.ambientSkyColor=night?new Color(.34f,.43f,.56f):new Color(.53f,.60f,.65f);
            RenderSettings.ambientEquatorColor=night?new Color(.25f,.32f,.42f):new Color(.39f,.44f,.45f);
            RenderSettings.ambientGroundColor=night?new Color(.18f,.23f,.29f):new Color(.24f,.26f,.27f);
        }
        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;var folder="../Docs/Art/TFART47";var frames="../TestResults/art47-frames";Directory.CreateDirectory(frames);
            foreach(bool river in new[]{false,true})
            {
                EditorSceneManager.OpenScene(PathFor(river));var c=Object.FindFirstObjectByType<Camera>();var fx=Object.FindFirstObjectByType<Art47WaterPreview>();var look=Object.FindFirstObjectByType<Art36LookPreview>();var d=Object.FindFirstObjectByType<Art38DistrictPreview>();if(river){d.Begin();d.Frame(-1);}
                string kind=river?"River":"Harbor";var center=river?new Vector3(37,.2f,-47):new Vector3(-28,1.6f,24.5f);
                foreach(bool night in new[]{false,true})
                {
                    fx.Restore();DayNight(night,river,look);CameraPose(c,center,river?new Vector3(24,38,-28):new Vector3(11,25,-16),river?23:12.1f);
                    string mode=night?"Night":"Day";Render(c,folder+"/"+kind+"_"+mode+"_Static.png",1920,1080);
                    fx.Apply(true);fx.Tick(2.4f);Render(c,folder+"/"+kind+"_"+mode+"_Moving.png",1920,1080);
                }
                fx.Restore();DayNight(false,river,look);CameraPose(c,river?new Vector3(37,.1f,-43):new Vector3(-28,1.8f,24.5f),river?new Vector3(11,14,-15):new Vector3(8,9,-17),river?10f:9.4f);
                Render(c,folder+"/"+kind+"_Close_Static.png",1920,1080);fx.Apply(true);fx.Tick(2.4f);Render(c,folder+"/"+kind+"_Close_Moving.png",1920,1080);
                // Matched close view of each surface. First 2.5 seconds harbor, final 2.5 river.
                for(int i=0;i<50;i++){fx.Tick(i*.05f);Render(c,frames+"/"+(i+(river?50:0)).ToString("D3")+".png",1280,720);System.Threading.Thread.Sleep(10);}
                fx.Restore();if(river)d.Restore();else look.Restore();
            }
            Debug.Log("TFART47_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera c,string p,int w,int h){var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(p,im.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(im);}
    }
}
