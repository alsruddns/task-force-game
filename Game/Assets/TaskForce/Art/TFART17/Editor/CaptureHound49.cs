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
        const string Art49Root="Assets/TaskForce/Art/TFART49";
        public static void CaptureHound49Sources()
        {
            ShaderUtil.allowAsyncCompilation=false;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)throw new Exception("No GPU");
            var prior=QualitySettings.renderPipeline;
            try{
                EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART29/TFART29_Preview.unity");
                var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);RenderSettings.fog=false;c.clearFlags=CameraClearFlags.SolidColor;
                var g=GameObject.Find("Mutant_Hound");foreach(var a in UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None))a.gameObject.SetActive(a.gameObject==g);
                GameObject.Find("Map01_EnvironmentModules").SetActive(false);g.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);g.GetComponent<DistanceMeshPreview>().Apply(false);
                var clip=g.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(x=>x.name.EndsWith("Walk"));
                var folder="../TestResults/art49-mattes";Directory.CreateDirectory(folder);
                var p=Proxies(new[]{g});
                for(int f=0;f<2;f++){
                    clip.SampleAnimation(g,clip.length*(.125f+f*.5f));Bake(p);
                    for(int i=0;i<8;i++){
                        var offset=Quaternion.Euler(0,i*45,0)*Vector3.forward*4+Vector3.up*5.7f;
                        CameraPose(c,Vector3.up*.77f,offset,1.65f);
                        c.backgroundColor=Color.black;warmed=false;Render(c,folder+$"/{f}_{i}_black.png",192,192);
                        c.backgroundColor=Color.white;warmed=false;Render(c,folder+$"/{f}_{i}_white.png",192,192);
                    }
                }
                Destroy(p);light.RestorePipeline();Debug.Log("ART49_MATTE_PASS");
            }finally{QualitySettings.renderPipeline=prior;}
        }
        public static void BuildHound49()
        {
            var root=Art49Root;
            var ti=(TextureImporter)AssetImporter.GetAtPath(root+"/HoundImpostor.png");ti.textureType=TextureImporterType.Default;ti.sRGBTexture=true;ti.alphaIsTransparency=true;ti.mipmapEnabled=true;ti.mipMapsPreserveCoverage=true;ti.alphaTestReferenceValue=.30f;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.filterMode=FilterMode.Trilinear;ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=512;ti.SaveAndReimport();
            var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name="Hound49 original two-pose silhouette"};
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(root+"/HoundImpostor.png"));m.SetColor("_BaseColor",Color.white);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.30f);m.EnableKeyword("_ALPHATEST_ON");m.SetFloat("_Cull",0);m.renderQueue=(int)RenderQueue.AlphaTest;AssetDatabase.CreateAsset(m,root+"/HoundImpostor.mat");
            var meshes=new Mesh[16];
            for(int j=0;j<16;j++){
                float x=(j%4*128+16)/512f,y=1-(j/4*128+112)/512f,w=96/512f;
                var mesh=new Mesh{name="Hound49_"+j};
                mesh.vertices=new[]{new Vector3(-1.65f,-1.65f,0),new Vector3(1.65f,-1.65f,0),new Vector3(1.65f,1.65f,0),new Vector3(-1.65f,1.65f,0)};
                mesh.uv=new[]{new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+w),new Vector2(x,y+w)};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateBounds();mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh,root+"/Meshes/Frame_"+j+".asset");meshes[j]=mesh;
            }
            var s=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART29/TFART29_Preview.unity");EditorSceneManager.SaveScene(s,root+"/TFART49_Preview.unity",true);s=EditorSceneManager.OpenScene(root+"/TFART49_Preview.unity");
            var g=GameObject.Find("Mutant_Hound");var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var lod=g.GetComponent<DistanceMeshPreview>();var skin=lod.Parts.Single().renderer;
            var go=new GameObject("ART49 image-only Hound");go.transform.SetParent(g.transform,false);var filter=go.AddComponent<MeshFilter>();filter.sharedMesh=meshes[0];var surface=go.AddComponent<MeshRenderer>();surface.sharedMaterial=m;surface.shadowCastingMode=ShadowCastingMode.Off;surface.receiveShadows=false;
            g.AddComponent<Art49HoundPreview>().Configure(lod,skin,filter,surface,meshes,c,.77f);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();
            File.WriteAllText("../Docs/Art/TFART49/geometry_metrics.txt",$"Original {lod.Parts[0].nearMesh.triangles.Length/3}/{lod.Parts[0].farMesh.triangles.Length/3} tris, {skin.bones.Length} bones, optional ultra 2 tris / 4 vertices, 16 shared quads, one 512x512 RGBA atlas, no live FPS test.");
        }
        public static void CaptureHound49Compare()
        {
            ShaderUtil.allowAsyncCompilation=false;var prior=QualitySettings.renderPipeline;var folder="../Docs/Art/TFART49";
            try{
                EditorSceneManager.OpenScene(Art49Root+"/TFART49_Preview.unity");var c=UnityEngine.Object.FindFirstObjectByType<Camera>();var light=UnityEngine.Object.FindFirstObjectByType<ArtLightingPreset>();light.Apply(false,false);
                var g=GameObject.Find("Mutant_Hound");var fx=g.GetComponent<Art49HoundPreview>();var clip=g.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(x=>x.name.EndsWith("Walk"));var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
                var center=g.transform.position+Vector3.up*.77f;var offset=new Vector3(4,5.7f,0);fx.OriginalLod.Apply(true);
                foreach(var size in new[]{48f,6f}){
                    CameraPose(c,center,offset,size);
                    for(int f=0;f<2;f++){
                        clip.SampleAnimation(g,clip.length*(.125f+f*.5f));fx.Apply(false);
                        var p=Proxies(actors.Select(x=>x.gameObject).ToArray());Bake(p);warmed=false;Render(c,folder+$"/Far_{size:0}_{f}.png",1920,1080);Destroy(p);
                        fx.Apply(true);fx.SetAnimated(true);fx.Sample(f*.8f);
                        p=Proxies(actors.Where(x=>x.gameObject!=g).Select(x=>x.gameObject).ToArray());Bake(p);warmed=false;Render(c,folder+$"/Ultra_{size:0}_{f}.png",1920,1080);Destroy(p);fx.Apply(false);
                    }
                }
                light.RestorePipeline();Debug.Log("ART49_COMPARE_PASS "+SystemInfo.graphicsDeviceName);
            }finally{QualitySettings.renderPipeline=prior;}
        }
    }
}
