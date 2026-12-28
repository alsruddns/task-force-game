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
    public static class CaptureCloth60
    {
        sealed class Proxy{public SkinnedMeshRenderer source;public Mesh mesh;public GameObject visual;}
        static Proxy[] Bake(GameObject[] a)=>a.SelectMany(g=>g.GetComponentsInChildren<SkinnedMeshRenderer>(true)).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).Select(r=>{
            var go=new GameObject("Capture-only baked "+r.name);go.transform.SetPositionAndRotation(r.transform.position,r.transform.rotation);var m=new Mesh();r.BakeMesh(m,false);go.AddComponent<MeshFilter>().sharedMesh=m;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterials=r.sharedMaterials;mr.shadowCastingMode=r.shadowCastingMode;mr.receiveShadows=r.receiveShadows;r.enabled=false;return new Proxy{source=r,mesh=m,visual=go};
        }).ToArray();
        static void Dispose(Proxy[] a){foreach(var p in a){p.source.enabled=true;UnityEngine.Object.DestroyImmediate(p.mesh);UnityEngine.Object.DestroyImmediate(p.visual);}}
        static void Place(Camera c,Vector3 center,Vector3 offset,float size){c.transform.position=center+offset;c.transform.LookAt(center);c.orthographicSize=size;c.aspect=16f/9;}
        static void Render(Camera c,RenderTexture rt,Texture2D im,string path){c.targetTexture=rt;var req=new RenderPipeline.StandardRequest{destination=rt};RenderPipeline.SubmitRenderRequest(c,req);RenderPipeline.SubmitRenderRequest(c,req);RenderTexture.active=rt;im.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);im.Apply();File.WriteAllBytes(path,im.EncodeToPNG());RenderTexture.active=null;}
        public static void Capture(){
            const string folder="../Docs/Art/TFART60";Directory.CreateDirectory(folder);ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No graphics device");var previous=QualitySettings.renderPipeline;
            try{
                for(int i=0;i<2;i++){
                    string art=i==0?"TFART59":"TFART60",label=i==0?"Before":"After";
                    EditorSceneManager.OpenScene("Assets/TaskForce/Art/"+art+"/"+art+"_Preview.unity");var study=UnityEngine.Object.FindFirstObjectByType<Art50Slice>();var c=study.View;var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();
                    study.SetManual(true);study.Initialize();foreach(var g in study.Actors)g.GetComponent<DistanceMeshPreview>().Apply(false);
                    for(int f=0;f<=43;f++)study.Advance(f*.05f,.05f);
                    var proxies=Bake(study.Actors);var rt=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32);rt.Create();var im=new Texture2D(1920,1080,TextureFormat.RGB24,false);
                    foreach(bool night in new[]{false,true}){
                        string mode=night?"Night":"Day";look.Apply(true,night,false);Place(c,new Vector3(8.2f,.35f,2.1f),new Vector3(11,29,-19),15.5f);study.BuildHud(1920,1080,night);Canvas.ForceUpdateCanvases();Render(c,rt,im,$"{folder}/RTS_{mode}_{label}.png");
                        foreach(string name in new[]{"Claire26","Raven35"}){
                            var actor=study.Actors.Single(a=>a.name==name);var center=actor.transform.position+Vector3.up*.92f;
                            Place(c,center,new Vector3(-18,10,-8),1.25f);study.BuildHud(1920,1080,night);study.ShowRoster(false);Canvas.ForceUpdateCanvases();Render(c,rt,im,$"{folder}/{(name=="Claire26"?"Claire":"Raven")}_{mode}_{label}.png");
                        }
                    }
                    c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(im);Dispose(proxies);look.Restore();
                }
                Debug.Log("ART60_CAPTURE_PASS 12 FHD "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=previous;}
        }
    }
}
