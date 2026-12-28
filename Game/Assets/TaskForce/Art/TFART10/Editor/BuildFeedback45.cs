using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
namespace TaskForce.Art.LightingPreview
{
    public static class BuildFeedback45
    {
        const string Root="Assets/TaskForce/Art/TFART45";
        public static void Build()
        {
            var s=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART36/TFART36_Preview.unity");EditorSceneManager.SaveScene(s,Root+"/TFART45_Preview.unity",true);s=EditorSceneManager.OpenScene(Root+"/TFART45_Preview.unity");
            var c=Object.FindFirstObjectByType<Camera>();var group=new GameObject("ART45 decorative feedback only");
            var mat=new Material(Shader.Find("TaskForce/Art/Feedback45"));AssetDatabase.CreateAsset(mat,Root+"/Feedback45.mat");
            var names=new[]{"Claire26","Noah33","Owen34"};var centers=names.Select(n=>GameObject.Find(n).transform.position).ToList();
            centers.Add((centers[0]+centers[1]+centers[2])/3+new Vector3(0,0,-3f));
            var anchors=new Transform[4];var meshes=new MeshRenderer[4];
            for(int i=0;i<4;i++){var g=new GameObject(new[]{"Recovery visual","Pickup visual","Level visual","Warm ambience"}[i]);g.transform.SetParent(group.transform);g.transform.position=centers[i];anchors[i]=g.transform;var m=new GameObject("Transient mesh "+i);m.transform.SetParent(group.transform);m.AddComponent<MeshFilter>();var mr=m.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.enabled=false;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;meshes[i]=mr;}
            group.AddComponent<Art45FeedbackPreview>().Configure(c,anchors,meshes);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();
        }
        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene(Root+"/TFART45_Preview.unity");var c=Object.FindFirstObjectByType<Camera>();var look=Object.FindFirstObjectByType<Art36LookPreview>();look.Apply(true,false,false);
            var fx=Object.FindFirstObjectByType<Art45FeedbackPreview>();var folder="../Docs/Art/TFART45";var frames="../TestResults/art45-frames";Directory.CreateDirectory(frames);
            c.aspect=16f/9;var pos=c.transform.position;var rot=c.transform.rotation;float scale=c.orthographicSize;
            fx.Apply(false,false);Render(c,folder+"/Baseline_RTS.png",1920,1080);
            fx.Apply(true,false);fx.Tick(1.1f);Render(c,folder+"/Standard_RTS.png",1920,1080);
            fx.Apply(true,true);fx.Tick(1.1f);Render(c,folder+"/Low_RTS.png",1920,1080);
            var center=fx.Anchors.Select(a=>a.position).Aggregate(Vector3.zero,(sum,v)=>sum+v)/4+Vector3.up*.75f;
            c.transform.position=center+new Vector3(8,8,-12);c.transform.LookAt(center);c.orthographicSize=5.5f;
            fx.Apply(true,false);fx.Tick(1.1f);Render(c,folder+"/Standard_Close.png",1920,1080);
            fx.Apply(true,true);fx.Tick(1.1f);Render(c,folder+"/Low_Close.png",1920,1080);
            // Same camera/time in both 3-second sections. Use a medium elevated crop to show all four motifs.
            for(int i=0;i<120;i++)
            {if(i==0||i==60)fx.Apply(true,i>=60);fx.Tick((i%60)*.05f);Render(c,frames+"/"+i.ToString("D3")+".png",1280,720);System.Threading.Thread.Sleep(10);}
            c.transform.SetPositionAndRotation(pos,rot);c.orthographicSize=scale;look.Restore();Debug.Log("TFART45_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera c,string path,int w,int h)
        {var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(im);}
    }
}
