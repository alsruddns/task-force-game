using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.IconPreview
{
    public static class BuildIcons43
    {
        const string Root="Assets/TaskForce/Art/TFART43";
        public static void Build()
        {
            var path=Root+"/IconAtlas.png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.sRGBTexture=true;
            importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=256;importer.SaveAndReimport();
            var old=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART36/TFART36_Preview.unity");EditorSceneManager.SaveScene(old,Root+"/TFART43_Preview.unity",true);
            var scene=EditorSceneManager.OpenScene(Root+"/TFART43_Preview.unity");var c=Object.FindFirstObjectByType<Camera>();
            new GameObject("ART43 original icon preview").AddComponent<Art43HudPreview>().Configure(AssetDatabase.LoadAssetAtPath<Texture2D>(path),c);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        public static void Capture()
        {
            ShaderUtil.allowAsyncCompilation=false;EditorSceneManager.OpenScene(Root+"/TFART43_Preview.unity");
            var camera=Object.FindFirstObjectByType<Camera>();var look=Object.FindFirstObjectByType<Art36LookPreview>();var hud=Object.FindFirstObjectByType<Art43HudPreview>();look.Apply(true,false,false);
            var p="../Docs/Art/TFART43";Directory.CreateDirectory(p);
            Render(camera,hud,p+"/HUD_FHD.png",1920,1080,false,false);
            Render(camera,hud,p+"/HUD_960.png",960,720,false,false);
            Render(camera,hud,p+"/HUD_960_Light.png",960,720,false,true);
            Render(camera,hud,p+"/Catalog_Dark.png",960,720,true,false);
            Render(camera,hud,p+"/Catalog_Light.png",960,720,true,true);
            look.Restore();Debug.Log("TFART43_CAPTURE_PASS "+SystemInfo.graphicsDeviceName);
        }
        static void Render(Camera c,Art43HudPreview hud,string path,int w,int h,bool catalog,bool light)
        {
            c.aspect=(float)w/h;var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);rt.Create();c.targetTexture=rt;hud.Build(w,h,catalog,light);Canvas.ForceUpdateCanvases();
            var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
            RenderTexture.active=rt;var im=new Texture2D(w,h,TextureFormat.RGB24,false);im.ReadPixels(new Rect(0,0,w,h),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(im);
        }
    }
}
