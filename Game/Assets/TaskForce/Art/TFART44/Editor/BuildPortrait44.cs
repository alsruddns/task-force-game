using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
namespace TaskForce.Art.PortraitPreview
{
    public static class BuildPortrait44
    {
        const string Root="Assets/TaskForce/Art/TFART44";
        public static void Build()
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(Root+"/PortraitAtlas.png");importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=512;importer.SaveAndReimport();
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var c=new GameObject("Portrait presentation camera").AddComponent<Camera>();c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.07f,.09f,.11f);c.orthographic=true;c.orthographicSize=5;c.nearClipPlane=.1f;c.farClipPlane=10;
            new GameObject("ART44 personnel reference").AddComponent<Art44PortraitPreview>().Configure(AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/PortraitAtlas.png"),AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TaskForce/Art/TFART43/IconAtlas.png"),c);
            EditorSceneManager.SaveScene(s,Root+"/TFART44_Preview.unity");AssetDatabase.SaveAssets();
        }
        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene(Root+"/TFART44_Preview.unity");
            var c=Object.FindFirstObjectByType<Camera>();var p=Object.FindFirstObjectByType<Art44PortraitPreview>();
            Render(c,p,"../Docs/Art/TFART44/Personnel_960.png",960,720);
            Render(c,p,"../Docs/Art/TFART44/Personnel_FHD.png",1920,1080);
            Debug.Log("TFART44_UI_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera c,Art44PortraitPreview p,string path,int w,int h)
        {c.aspect=(float)w/h;var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;p.Build(w,h);Canvas.ForceUpdateCanvases();var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(im);}
    }
}
