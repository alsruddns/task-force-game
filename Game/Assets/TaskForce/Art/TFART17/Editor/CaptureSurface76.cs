using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

using Debug=UnityEngine.Debug;
namespace TaskForce.Art.CompareBodies
{
    public static partial class Capture17
    {
        const string A76="Assets/TaskForce/Art/TFART76";
        const string D76="../Docs/Art/TFART76";
        [Serializable] sealed class Actor76 {public string actor,clip;public int uniqueBones,triangles,skins,materialSlots,materialTypes,vertices;public float projectedHeight;public string[] shaderNames;}
        [Serializable] sealed class Report76 {public string unity,device,gpu;public int captures,width,height;public Actor76[] actors;}
        static Material Mat76(string actor,string key,bool corrected,bool flat)
        {
            string tag=actor+(corrected?"76":"75")+"_"+key+(flat?"_Flat":"");
            string path=A76+"/Materials/"+tag+".mat";
            var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null||!shader.isSupported)throw new Exception("URP Lit unavailable");
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(shader){name=tag};AssetDatabase.CreateAsset(m,path);}
            m.SetFloat("_Metallic",0f);m.SetFloat("_Smoothness",key=="fold"?.45f:key=="hive"?.23f:key=="skin"?.31f:key=="eye"?.36f:.08f);
            m.SetColor("_EmissionColor",Color.black);m.DisableKeyword("_EMISSION");
            if(flat){m.SetColor("_BaseColor",key=="eye"?new Color(.15f,.19f,.11f):new Color(.145f,.145f,.13f));m.SetTexture("_BaseMap",null);m.SetTexture("_BumpMap",null);m.DisableKeyword("_NORMALMAP");}
            else{
                string color=A76+"/Textures/"+actor+(corrected?"76":"75")+"_"+key+"_Color.png";
                string normal=A76+"/Textures/"+actor+"75_"+key+"_Normal.png";
                foreach(var p in new[]{color,normal}){
                    var ti=AssetImporter.GetAtPath(p) as TextureImporter;if(ti==null)throw new Exception("Missing texture "+p);
                    bool isNormal=p.EndsWith("_Normal.png");var kind=isNormal?TextureImporterType.NormalMap:TextureImporterType.Default;
                    if(ti.textureType!=kind||ti.sRGBTexture==isNormal||!ti.mipmapEnabled){ti.textureType=kind;ti.sRGBTexture=!isNormal;ti.mipmapEnabled=true;ti.SaveAndReimport();}
                }
                var a=AssetDatabase.LoadAssetAtPath<Texture2D>(color);var n=AssetDatabase.LoadAssetAtPath<Texture2D>(normal);
                if(!a||!n||a.width!=256||n.width!=256||a.mipmapCount<2||n.mipmapCount<2)throw new Exception("Texture validation "+tag);
                m.SetColor("_BaseColor",Color.white);m.SetTexture("_BaseMap",a);m.SetTexture("_BumpMap",n);m.SetFloat("_BumpScale",key=="fold"?.32f:.25f);m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);return m;
        }
        static string Category76(Material m)
        {var keys=new[]{"skin","cloth","pants","trim","eye","fold","hive"};return keys.Single(k=>m.name.Contains("Study75_"+k));}
        static Vector3[] Geometry76(Proxy[] p)
        {return p.SelectMany(x=>x.mesh.vertices.Select(v=>x.visual.TransformPoint(v))).ToArray();}
        static (Vector3 center,float h,float w) Frame76(Camera c,Vector3[] pts,Vector3 off)
        {
            var n=off.normalized;var right=Vector3.Cross(Vector3.up,n).normalized;var up=Vector3.Cross(n,right).normalized;
            float x0=pts.Min(v=>Vector3.Dot(v,right)),x1=pts.Max(v=>Vector3.Dot(v,right)),y0=pts.Min(v=>Vector3.Dot(v,up)),y1=pts.Max(v=>Vector3.Dot(v,up));
            return (right*((x0+x1)*.5f)+up*((y0+y1)*.5f)+n*pts.Average(v=>Vector3.Dot(v,n)),y1-y0,x1-x0);
        }
        public static void CaptureSurface76()
        {
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");ShaderUtil.allowAsyncCompilation=false;
            Directory.CreateDirectory(A76+"/Materials");Directory.CreateDirectory(D76);
            AssetDatabase.Refresh();var prior=QualitySettings.renderPipeline;
            try{
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                QualitySettings.renderPipeline=AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/TaskForce/Art/TFART10/Art10_Standard.asset");
                if(QualitySettings.renderPipeline==null)throw new Exception("Missing existing art pipeline");
                var camera=new GameObject("ART76_Transient_Camera").AddComponent<Camera>();camera.orthographic=true;camera.aspect=16f/9f;camera.nearClipPlane=.1f;camera.farClipPlane=1000f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.31f,.34f,.35f);camera.allowHDR=false;camera.allowMSAA=false;
                var sun=new GameObject("ART76_Transient_Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.shadows=LightShadows.None;sun.transform.rotation=Quaternion.Euler(46,-39,0);sun.intensity=1.7f;sun.color=new Color(1,.96f,.90f);
                var fill=new GameObject("ART76_Transient_Fill").AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;fill.transform.rotation=Quaternion.Euler(40,145,0);fill.intensity=.55f;fill.color=new Color(.72f,.85f,1);
                RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.37f,.40f,.42f);RenderSettings.reflectionIntensity=0f;RenderSettings.sun=sun;
                var rows=new List<Actor76>();int shots=0;
                foreach(string actor in new[]{"Runner","Hive"}){
                    string path=A76+"/Models/"+actor+"_Study76.fbx";var mi=AssetImporter.GetAtPath(path) as ModelImporter;if(mi==null)throw new Exception("Missing FBX "+actor);
                    mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.SaveAndReimport();
                    var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                    var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(x=>!x.name.StartsWith("__preview")).ToArray();
                    var clip=clips.FirstOrDefault(x=>x.name.Contains("Ambient"))??clips.FirstOrDefault();if(!clip)throw new Exception("No pose clip "+actor);
                    clip.SampleAnimation(model,0);model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                    var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);if(skins.Length==0)throw new Exception("No skins");
                    var categories=skins.ToDictionary(x=>x,x=>x.sharedMaterials.Select(Category76).ToArray());
                    var bones=skins.SelectMany(x=>x.bones).Distinct().Count();int triangles=skins.Sum(x=>x.sharedMesh.triangles.Length/3);
                    if(bones!=(actor=="Runner"?22:23)||triangles!=(actor=="Runner"?11937:15540))throw new Exception($"Imported rig/triangles {actor}: {bones}/{triangles}");
                    // One pose and mesh are reused for both material conditions; only renderer materials differ.
                    var p=Proxies(new[]{model});Bake(p);var pts=Geometry76(p);
                    var rtsOff=new Vector3(-6,12,-8);var nearOff=new Vector3(-6,3,-8);var rts=Frame76(camera,pts,rtsOff);var near=Frame76(camera,pts,nearOff);
                    var variants=actor=="Runner"?new[]{"Original75","Corrected76"}:new[]{"Flat74","Material75"};
                    foreach(var variant in variants){
                        bool corrected=variant=="Corrected76",flat=variant=="Flat74";
                        for(int i=0;i<p.Length;i++)p[i].visual.GetComponent<MeshRenderer>().sharedMaterials=categories[p[i].source].Select(k=>Mat76(actor,k,corrected,flat)).ToArray();
                        if(Geometry76(p).Zip(pts,(x,y)=>(x-y).sqrMagnitude).Any(d=>d>1e-12f))throw new Exception("Material changed geometry");
                        camera.backgroundColor=new Color(.31f,.34f,.35f);sun.intensity=1.7f;fill.intensity=.55f;RenderSettings.ambientLight=new Color(.37f,.40f,.42f);
                        CameraPose(camera,rts.center,rtsOff,rts.h*1080f/(2*220));Render(camera,D76+$"/{actor}_{variant}_RTS.png",1920,1080);shots++;
                        CameraPose(camera,near.center,nearOff,Mathf.Max(near.h*1080f/(2*740),near.w*1080f/(2*1400)*16f/9f));Render(camera,D76+$"/{actor}_{variant}_Near.png",1920,1080);shots++;
                        CameraPose(camera,rts.center,rtsOff,rts.h*1080f/(2*18));Render(camera,D76+$"/{actor}_{variant}_FarDay.png",1920,1080);shots++;
                        camera.backgroundColor=new Color(.12f,.15f,.18f);sun.intensity=.52f;fill.intensity=.32f;RenderSettings.ambientLight=new Color(.23f,.29f,.37f);
                        Render(camera,D76+$"/{actor}_{variant}_FarNight.png",1920,1080);shots++;
                    }
                    var used=p.SelectMany(x=>x.visual.GetComponent<MeshRenderer>().sharedMaterials).Distinct().ToArray();
                    rows.Add(new Actor76{actor=actor,clip=clip.name,uniqueBones=bones,triangles=triangles,skins=skins.Length,materialSlots=skins.Sum(x=>x.sharedMaterials.Length),materialTypes=used.Length,vertices=skins.Sum(x=>x.sharedMesh.vertexCount),projectedHeight=rts.h,shaderNames=used.Select(x=>x.shader.name).Distinct().ToArray()});
                    Destroy(p);UnityEngine.Object.DestroyImmediate(model);
                }
                AssetDatabase.SaveAssets();File.WriteAllText(D76+"/unity_checks.json",JsonUtility.ToJson(new Report76{unity=Application.unityVersion,device=SystemInfo.graphicsDeviceType.ToString(),gpu=SystemInfo.graphicsDeviceName,captures=shots,width=1920,height=1080,actors=rows.ToArray()},true));Debug.Log("ART76_CAPTURE_PASS "+shots+" images");
            }finally{QualitySettings.renderPipeline=prior;}
        }
    }
}
