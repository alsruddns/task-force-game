using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;

namespace TaskForce.Art.SlicePreview
{
    public static class CaptureSurfaces59
    {
        sealed class Proxy { public SkinnedMeshRenderer source; public Mesh mesh; public GameObject visual; }
        static Proxy[] Bake(GameObject[] actors)
        {
            return actors.SelectMany(a=>a.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>{
                var go=new GameObject("Capture-only baked "+r.name);go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);var m=new Mesh();r.BakeMesh(m,false);go.AddComponent<MeshFilter>().sharedMesh=m;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;r.enabled=false;return new Proxy{source=r,mesh=m,visual=go};
            }).ToArray();
        }
        static void Dispose(Proxy[] p){foreach(var r in p){r.source.enabled=true;UnityEngine.Object.DestroyImmediate(r.mesh);UnityEngine.Object.DestroyImmediate(r.visual);}}
        static void Place(Camera c,Vector3 center,Vector3 offset,float size){c.transform.position=center+offset;c.transform.LookAt(center);c.orthographicSize=size;c.aspect=16f/9;}
        static void Render(Camera c,RenderTexture rt,Texture2D im,string file)
        {
            c.targetTexture=rt;var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);
            RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();File.WriteAllBytes(file,im.EncodeToPNG());RenderTexture.active=null;
        }
        public static void Capture()
        {
            const string dir="../Docs/Art/TFART59";Directory.CreateDirectory(dir);ShaderUtil.allowAsyncCompilation=false;
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var previous=QualitySettings.renderPipeline;
            try{
                for(int j=0;j<2;j++){
                    var label=j==0?"Before":"After";var art=j==0?"TFART53":"TFART59";
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/"+art+"/"+art+"_Preview.unity");var study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var c=study.View;
                    study.SetManual(true);study.Initialize();foreach(var a in study.Actors)a.GetComponent<DistanceMeshPreview>().Apply(false);
                    for(int f=0;f<=126;f++)study.Advance(f*.05f,.05f);
                    var proxies=Bake(study.Actors);var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                    for(int i=0;i<2;i++){
                        bool night=i==1;string mode=night?"Night":"Day";look.Apply(true,night,false);
                        Place(c,new Vector3(8.2f,.35f,2.1f),new Vector3(11,29,-19),15.5f);study.BuildHud(1920,1080,night);Canvas.ForceUpdateCanvases();Render(c,rt,im,$"{dir}/Urban_{mode}_{label}.png");
                        Place(c,new Vector3(-28f,.3f,21.8f),new Vector3(15,34,-22),13f);study.BuildHud(1920,1080,night);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,$"{dir}/Harbor_{mode}_{label}.png");
                    }
                    c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);Dispose(proxies);look.Restore();
                }
                Debug.Log("ART59_CAPTURE_PASS 8 FHD "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
        }
    }
}
