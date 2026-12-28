using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.LightingPreview;
namespace TaskForce.Art.CompareBodies
{
    public static partial class Capture17
    {
        // The source mesh remains exactly the approved Hollow Runner. Two matte views recover edge alpha without chroma-keying its colors.
        public static void CaptureImpostor48Sources()
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");
            var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART16/TFART16_Preview.unity",OpenSceneMode.Single);
                var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);c.aspect=1;RenderSettings.fog=false;c.clearFlags=CameraClearFlags.SolidColor;
                var runner=GameObject.Find("Hollow_Runner");if(runner==null)throw new Exception("Original Runner missing");
                foreach(var actor in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))actor.gameObject.SetActive(actor.gameObject==runner);
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);runner.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
                runner.GetComponent<DistanceMeshPreview>().Apply(false);var animator=runner.GetComponent<Animator>();var clip=animator.runtimeAnimatorController.animationClips.First(a=>a.name=="Ambient");
                clip.SampleAnimation(runner.gameObject,clip.length*.30f);
                var p=Proxies(new[]{runner});Bake(p);var dir="../TestResults/art48-mattes";Directory.CreateDirectory(dir);
                for(int i=0;i<8;i++)
                {
                    var offset=Quaternion.Euler(0,i*45,0)*Vector3.forward*4+Vector3.up*5.7f;
                    CameraPose(c,Vector3.up*.78f,offset,.90f);
                    c.backgroundColor=Color.black;warmed=false;Render(c,dir+$"/{i}_black.png",192,192);
                    c.backgroundColor=Color.white;warmed=false;Render(c,dir+$"/{i}_white.png",192,192);
                }
                Destroy(p);light.RestorePipeline();Debug.Log("ART48_MATTE_PASS eight original high-quarter directions");
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void BuildImpostor48()
        {
            const string root="Assets/TaskForce/Art/TFART48";
            string texpath=root+"/RunnerImpostor.png";var ti=(TextureImporter)AssetImporter.GetAtPath(texpath);ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.alphaIsTransparency=true;ti.mipmapEnabled=true;ti.mipMapsPreserveCoverage=true;ti.alphaTestReferenceValue=.30f;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.filterMode=FilterMode.Trilinear;ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=512;ti.SaveAndReimport();
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(texpath);var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Runner48 original silhouette"};
            m.SetTexture("_BaseMap",atlas);m.SetColor("_BaseColor",Color.white);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.30f);m.EnableKeyword("_ALPHATEST_ON");m.SetFloat("_Cull",0);m.renderQueue=(int)RenderQueue.AlphaTest;AssetDatabase.CreateAsset(m,root+"/RunnerImpostor.mat");
            var directions=new Mesh[8];for(int i=0;i<8;i++)
            {
                float x=(i%4*128+16)/512f,y=1-(i/4*128+112)/256f,w=96/512f,h=96/256f;
                var mesh=new Mesh{name="Runner48_Direction_"+i};
                mesh.vertices=new[]{new Vector3(-.9f,-.9f,0),new Vector3(.9f,-.9f,0),new Vector3(.9f,.9f,0),new Vector3(-.9f,.9f,0)};
                mesh.uv=new[]{new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h)};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,root+"/Meshes/Direction_"+i+".asset");directions[i]=mesh;
            }
            var s=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART16/TFART16_Preview.unity");EditorSceneManager.SaveScene(s,root+"/TFART48_Preview.unity",true);s=EditorSceneManager.OpenScene(root+"/TFART48_Preview.unity");
            var runner=GameObject.Find("Hollow_Runner");var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var lod=runner.GetComponent<DistanceMeshPreview>();var skin=lod.Parts.Single().renderer;
            var go=new GameObject("ART48 image-only silhouette");go.transform.SetParent(runner.transform,false);var filter=go.AddComponent<MeshFilter>();filter.sharedMesh=directions[0];var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=m;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            runner.AddComponent<Art48ImpostorPreview>().Configure(lod,skin,filter,mr,directions,c);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();
            File.WriteAllText("../Docs/Art/TFART48/geometry_metrics.txt",$"Existing near {lod.Parts[0].nearMesh.triangles.Length/3}, far {lod.Parts[0].farMesh.triangles.Length/3} tris; ultra 2 triangles, 4 vertices; 8 shared direction meshes; 1 shared 512x256 RGBA atlas; no live game model count test.");
        }
        public static void CaptureImpostor48Compare()
        {
            ShaderUtil.allowAsyncCompilation=false;var folder="../Docs/Art/TFART48";var prior=QualitySettings.renderPipeline;
            try
            {
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART48/TFART48_Preview.unity");var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);var runner=GameObject.Find("Hollow_Runner");var fx=runner.GetComponent<Art48ImpostorPreview>();
                var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);foreach(var a in actors){var clip=a.GetComponent<Animator>().runtimeAnimatorController.animationClips.FirstOrDefault(x=>x.name=="Idle"||x.name=="Ambient");clip?.SampleAnimation(a.gameObject,clip.length*.30f);}
                // Fair same-camera projection, original far mesh versus ultra silhouette. Fixed source animation sample; diagnostic enlargement is separate.
                var center=runner.transform.position+Vector3.up*.78f;var offset=new Vector3(4,5.7f,0);
                foreach(float size in new[]{48f,12f,2.4f})
                {
                    CameraPose(c,center,offset,size);fx.OriginalLod.Apply(true);fx.Apply(false);
                    var proxies=Proxies(actors.Select(a=>a.gameObject).ToArray());Bake(proxies);warmed=false;Render(c,folder+$"/Far_{size:0.0}.png",1920,1080);Destroy(proxies);
                    fx.Apply(true);var others=Proxies(actors.Where(a=>a.gameObject!=runner).Select(a=>a.gameObject).ToArray());Bake(others);warmed=false;Render(c,folder+$"/Ultra_{size:0.0}.png",1920,1080);Destroy(others);fx.Apply(false);
                }
                light.RestorePipeline();Debug.Log("TFART48_COMPARE_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
    }
}
