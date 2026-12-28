using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.MotionPreview;
using TaskForce.Art.CalmMotion;
using TaskForce.Art.MocapMotion;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.CompareBodies
{
    public static class Build17
    {
        static string Root="Assets/TaskForce/Art/TFART17",Report="../Docs/Art/TFART17",SceneName="TFART17_Preview";
        static bool claire; static void Check(bool ok,string message){if(!ok)throw new Exception("TFART17 "+message);}
        [Serializable] class Stat{public string name;public int nearVerts,farVerts,nearTris,farTris;public float clusterSize;}
        static List<Stat> stats=new();
        [Serializable] class ActorStat{public string name;public int bones,visibleSkins,nearTris,farTris,materials,submeshes;public float height;}
        [Serializable] class Metrics{public ActorStat[] actors;public int staticRenderers,staticTriangles;public float bindError,animationError;public bool avatarValid,avatarHuman;public Stat[] reducedMeshes;}
        static ActorStat Measure(GameObject model)
        {
            var lod=model.GetComponent<DistanceMeshPreview>();
            var parts=lod.Parts.Where(p=>p.renderer.enabled).ToArray();
            var b=new Bounds(model.transform.position,Vector3.zero);
            foreach(var p in parts)b.Encapsulate(p.renderer.bounds);
            return new ActorStat{name=model.name,bones=parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones.Length,visibleSkins=parts.Length,nearTris=parts.Sum(p=>p.nearMesh.triangles.Length/3),farTris=parts.Sum(p=>p.farMesh.triangles.Length/3),materials=parts.SelectMany(p=>p.renderer.sharedMaterials).Distinct().Count(),submeshes=parts.Sum(p=>p.nearMesh.subMeshCount),height=b.size.y};
        }
        [MenuItem("Task Force/Art/Build TF-ART-17 MPFB comparable body")]
        public static void Build()
        {
            Root="Assets/TaskForce/Art/TFART17";Report="../Docs/Art/TFART17";SceneName="TFART17_Preview";claire=false;BuildSelected();
        }
        [MenuItem("Task Force/Art/Build TF-ART-18 fitted native body")]
        public static void BuildFitted()
        {
            Root="Assets/TaskForce/Art/TFART18";Report="../Docs/Art/TFART18";SceneName="TFART18_Preview";claire=false;BuildSelected();
        }
        [MenuItem("Task Force/Art/Build TF-ART-19 Claire native body")]
        public static void BuildClaire()
        {
            Root="Assets/TaskForce/Art/TFART19";Report="../Docs/Art/TFART19";SceneName="TFART19_Preview";claire=true;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART18/TFART18_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var m=new Metrics();
            var male=GameObject.Find("Compare_C_MPFB");male.name="Compare_Ethan";
            var old=GameObject.Find("Compare_B_MocapGNM");
            var oldA=GameObject.Find("Compare_A_OldGNM");
            UnityEngine.Object.DestroyImmediate(oldA.GetComponent<ComparisonGaitPreview>());
            var prefab=BuildModel(ref m.bindError,ref m.animationError,out m.avatarValid,out m.avatarHuman,out var nativeClips);
            var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            native.name="Compare_Claire";
            native.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);native.transform.localScale=old.transform.localScale;
            var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
            var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
            native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
            var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,"MPFB")}).ToArray();
            native.AddComponent<DistanceMeshPreview>().Configure(parts,cam);
            native.AddComponent<ComparisonGaitPreview>().Configure(ComparisonGaitPreview.Variant.MocapMpfbClaire,nativeClips["Idle"],nativeClips["Walk"],nativeClips["Run"]);
            UnityEngine.Object.DestroyImmediate(old);
            nativeClips["Idle"].SampleAnimation(native,0);
            m.actors=new[]{Measure(male),Measure(native)};
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=rs.Length;m.staticTriangles=rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
            m.reducedMeshes=stats.ToArray();
            Check(m.staticRenderers==44&&m.staticTriangles==62800,"static scene changed");
            Check(m.actors[1].visibleSkins==m.actors[0].visibleSkins,"native batching count");
            Check(m.actors[1].nearTris<m.actors[0].nearTris*1.20f,"native geometry budget");
            Check(m.actors[1].farTris<m.actors[1].nearTris*.8f,"native far mesh reduction");
            Check(m.animationError<.01f&&m.avatarValid&&m.avatarHuman,"native rig merge/avatar");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));Debug.Log("TFART19_BUILD_PASS "+JsonUtility.ToJson(m));
        }
        [MenuItem("Task Force/Art/Build TF-ART-20 revised Ethan silhouette")]
        public static void BuildEthan20()
        {
            Root="Assets/TaskForce/Art/TFART20";Report="../Docs/Art/TFART20";SceneName="TFART20_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART19/TFART19_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var m=new Metrics();
            var prior=GameObject.Find("Compare_Ethan");prior.name="Ethan18";
            var medic=GameObject.Find("Compare_Claire");medic.name="Claire19";
            var old=GameObject.Find("Compare_A_OldGNM");
            var prefab=BuildModel(ref m.bindError,ref m.animationError,out m.avatarValid,out m.avatarHuman,out var nativeClips);
            var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);native.name="Ethan20";
            native.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);native.transform.localScale=old.transform.localScale;
            var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
            var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
            native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
            var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,"MPFB")}).ToArray();
            native.AddComponent<DistanceMeshPreview>().Configure(parts,cam);
            native.AddComponent<ComparisonGaitPreview>().Configure(ComparisonGaitPreview.Variant.MocapMpfbEthan20,nativeClips["Idle"],nativeClips["Walk"],nativeClips["Run"]);
            UnityEngine.Object.DestroyImmediate(old);
            nativeClips["Idle"].SampleAnimation(native,0);
            m.actors=new[]{Measure(prior),Measure(native),Measure(medic)};
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=rs.Length;m.staticTriangles=rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);m.reducedMeshes=stats.ToArray();
            Check(m.staticRenderers==44&&m.staticTriangles==62800,"static scene changed");
            Check(m.actors[1].visibleSkins==m.actors[0].visibleSkins,"batching count");
            Check(m.actors[1].nearTris<m.actors[0].nearTris*1.20f,"geometry budget");
            Check(m.actors[1].farTris<m.actors[1].nearTris*.8f,"far reduction");
            Check(m.animationError<.01f&&m.avatarValid&&m.avatarHuman,"rig merge/avatar");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));Debug.Log("TFART20_BUILD_PASS "+JsonUtility.ToJson(m));
        }
        [Serializable] class CreatureStat{public string name;public int bones,sourceParts,nearTriangles,farTriangles,skinRenderers,materials;public float expectedHeight,bindError,skinError;}
        [Serializable] class CreatureReport{public CreatureStat[] creatures;public int staticRenderers,staticTriangles,actors;}
        [MenuItem("Task Force/Art/Build TF-ART-16 original infected pilots")]
        public static void BuildCreatures()
        {
            Root="Assets/TaskForce/Art/TFART16";Report="../Docs/Art/TFART16";SceneName="TFART16_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART20/TFART20_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var r=new CreatureReport();
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            var palette=new Dictionary<string,Material>();
            foreach(string name in new[]{"InfectedSkin","InfectedCloth","InfectedPants","InfectedTrim","GiantHide","GiantPlate","GiantRidge","InfectedEye"})
            {
                string color=Root+"/Textures/"+name+"_Albedo.png",normal=Root+"/Textures/"+name+"_Normal.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(normal);importer.textureType=TextureImporterType.NormalMap;importer.mipmapEnabled=true;importer.SaveAndReimport();
                var path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(color));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",name=="GiantPlate"?.4f:.24f);mat.SetFloat("_Smoothness",name=="InfectedEye"?.35f:.13f);
                palette[name]=mat;EditorUtility.SetDirty(mat);
            }
            var specs=new[]{(name:"Hollow_Runner",old:"Infected_00",height:1.55f),(name:"Bulwark_Colossus",old:"Infected_02",height:4.43f)};
            var measures=new List<CreatureStat>();
            foreach(var spec in specs)
            {
                var modelPath=Root+"/Models/"+spec.name+".fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(modelPath);
                mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.SaveAndReimport();
                var defs=mi.defaultClipAnimations;foreach(var d in defs){d.name="Ambient";d.loopTime=true;d.loopPose=false;}mi.clipAnimations=defs;mi.SaveAndReimport();
                var clip=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Ambient");
                var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));model.name=spec.name;
                var parts=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach(var part in parts)part.sharedMaterials=part.sharedMaterials.Select(m=>palette[m.name]).ToArray();
                var sm=new CreatureStat{name=spec.name,expectedHeight=spec.height,sourceParts=parts.Length};
                var merged=MergeSkin(model,parts,"Base",ref sm.bindError);
                foreach(float t in new[]{0f,.23f,.61f})
                {
                    clip.SampleAnimation(model,clip.length*t);var b=new Mesh();merged.BakeMesh(b);var vs=b.vertices;int off=0;
                    foreach(var p in parts){var tmp=new Mesh();p.BakeMesh(tmp);var matrix=merged.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;foreach(var v in tmp.vertices)sm.skinError=Mathf.Max(sm.skinError,(matrix.MultiplyPoint3x4(v)-vs[off++]).magnitude);UnityEngine.Object.DestroyImmediate(tmp);}
                    UnityEngine.Object.DestroyImmediate(b);
                }
                foreach(var p in parts)UnityEngine.Object.DestroyImmediate(p.gameObject);
                var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
                string cp=Root+"/Models/"+spec.name+".controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(cp)!=null)AssetDatabase.DeleteAsset(cp);
                var controller=AnimatorController.CreateAnimatorControllerAtPath(cp);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);var state=controller.layers[0].stateMachine.AddState("Ambient");state.motion=clip;controller.layers[0].stateMachine.defaultState=state;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                var eq=model.AddComponent<ArtEquipmentPreview>();eq.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);eq.ApplyEquipment(null,null);
                model.AddComponent<VignetteActor>().Configure(eq,null,null,null,FaceAccessoryPreview.Style.Hood,true);
                var near=merged.sharedMesh;var far=Reduce(near,spec.name);
                var lod=model.AddComponent<DistanceMeshPreview>();
                clip.SampleAnimation(model,0);
                var old=GameObject.Find(spec.old);model.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);model.transform.localScale=old.transform.localScale;
                sm.expectedHeight=spec.height*Mathf.Abs(model.transform.lossyScale.y);lod.Configure(new[]{new DistanceMeshPreview.Part{renderer=merged,nearMesh=near,farMesh=far}},cam,sm.expectedHeight);
                UnityEngine.Object.DestroyImmediate(old);
                sm.bones=merged.bones.Length;sm.nearTriangles=near.triangles.Length/3;sm.farTriangles=far.triangles.Length/3;sm.skinRenderers=1;sm.materials=merged.sharedMaterials.Length;
                Check(sm.skinError<.01f&&sm.bones==22&&sm.farTriangles<sm.nearTriangles*.90f,"creature mesh/rig "+spec.name);
                measures.Add(sm);
                var prefab=PrefabUtility.SaveAsPrefabAsset(model,Root+"/Models/"+spec.name+".prefab");
            }
            r.creatures=measures.ToArray();var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();r.staticRenderers=rs.Length;r.staticTriangles=rs.Sum(x=>x.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);r.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            Check(r.staticRenderers==44&&r.staticTriangles==62800&&r.actors==11,"creature preview scene structure changed");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(r,true));Debug.Log("TFART16_BUILD_PASS "+JsonUtility.ToJson(r));
        }
        [MenuItem("Task Force/Art/Build TF-ART-39 original Carrier")]
        public static void BuildCreature39()
        {
            Root="Assets/TaskForce/Art/TFART39";Report="../Docs/Art/TFART39";SceneName="TFART39_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART36/TFART36_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Meshes");AssetDatabase.Refresh();foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var palette=new Dictionary<string,Material>();
            foreach(string name in new[]{"Carrier39_Hide","Carrier39_Mantle","Carrier39_Fold","Carrier39_Eye"})
            {
                var path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                foreach(var (suffix,normal,linear) in new[]{("Albedo",false,false),("Normal",true,true),("Mask",false,true)})
                {
                    var texPath=Root+"/Textures/"+name+"_"+suffix+".png";var imp=(TextureImporter)AssetImporter.GetAtPath(texPath);Check(imp!=null,"Carrier map missing "+texPath);
                    imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=!linear;imp.mipmapEnabled=true;imp.maxTextureSize=1024;imp.SaveAndReimport();
                    mat.SetTexture(suffix=="Albedo"?"_BaseMap":suffix=="Normal"?"_BumpMap":"_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
                }
                mat.SetColor("_BaseColor",Color.white);mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_BumpScale",name.EndsWith("Mantle")?.85f:.5f);mat.SetFloat("_Smoothness",1);mat.SetFloat("_Metallic",0);palette[name]=mat;EditorUtility.SetDirty(mat);
            }
            var modelPath=Root+"/Models/Carrier39.fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(modelPath);
            mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.SaveAndReimport();
            var defs=mi.defaultClipAnimations;foreach(var d in defs){d.name=d.takeName.Contains("Walk")?"Walk":"Ambient";d.loopTime=true;d.loopPose=false;}mi.clipAnimations=defs;mi.SaveAndReimport();
            var clip=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Ambient");var walkClip=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Walk");
            var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));model.name="Carrier39";var parts=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach(var part in parts)part.sharedMaterials=part.sharedMaterials.Select(m=>palette[m.name]).ToArray();
            var sm=new CreatureStat{name="Carrier39",expectedHeight=4.22f,sourceParts=parts.Length};
            var merged=MergeSkin(model,parts,"Base",ref sm.bindError);
            foreach(var c in new[]{clip,walkClip})foreach(float t in new[]{0f,.23f,.61f})
            {
                c.SampleAnimation(model,c.length*t);var b=new Mesh();merged.BakeMesh(b);var vs=b.vertices;int off=0;
                foreach(var p in parts){var tmp=new Mesh();p.BakeMesh(tmp);var matrix=merged.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;foreach(var v in tmp.vertices)sm.skinError=Mathf.Max(sm.skinError,(matrix.MultiplyPoint3x4(v)-vs[off++]).magnitude);UnityEngine.Object.DestroyImmediate(tmp);}
                UnityEngine.Object.DestroyImmediate(b);
            }
            foreach(var p in parts)UnityEngine.Object.DestroyImmediate(p.gameObject);
            var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
            string cp=Root+"/Models/Carrier39.controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(cp)!=null)AssetDatabase.DeleteAsset(cp);
            var controller=AnimatorController.CreateAnimatorControllerAtPath(cp);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);var state=controller.layers[0].stateMachine.AddState("Ambient");state.motion=clip;var walk=controller.layers[0].stateMachine.AddState("Walk");walk.motion=walkClip;controller.layers[0].stateMachine.defaultState=state;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
            var eq=model.AddComponent<ArtEquipmentPreview>();eq.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);eq.ApplyEquipment(null,null);model.AddComponent<VignetteActor>().Configure(eq,null,null,null,FaceAccessoryPreview.Style.Hood,true);
            var near=merged.sharedMesh;var far=Reduce(near,"Carrier39");var lod=model.AddComponent<DistanceMeshPreview>();clip.SampleAnimation(model,0);
            var old=GameObject.Find("Hive_Mother_Sculpt");Check(old!=null,"missing ART28 giant");model.transform.SetPositionAndRotation(old.transform.position+new Vector3(5.6f,0,-1.3f),old.transform.rotation);model.transform.localScale=Vector3.one;
            lod.Configure(new[]{new DistanceMeshPreview.Part{renderer=merged,nearMesh=near,farMesh=far}},UnityEngine.Object.FindFirstObjectByType<Camera>(),4.22f);
            sm.bones=merged.bones.Length;sm.nearTriangles=near.triangles.Length/3;sm.farTriangles=far.triangles.Length/3;sm.skinRenderers=1;sm.materials=merged.sharedMaterials.Length;
            Check(sm.skinError<.01f&&sm.bindError<.01f&&sm.bones==16&&sm.nearTriangles<25000&&sm.farTriangles<sm.nearTriangles*.90f,"Carrier mesh/rig");
            var before=merged.bones.Select(b=>b.position).ToArray();walkClip.SampleAnimation(model,walkClip.length*.34f);Check(before.Zip(merged.bones,(a,b)=>(a-b.position).magnitude).Max()>.05f,"Carrier walk deforms skeleton");clip.SampleAnimation(model,0);
            PrefabUtility.SaveAsPrefabAsset(model,Root+"/Models/Carrier39.prefab");
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();var r=new CreatureReport{creatures=new[]{sm},staticRenderers=rs.Length,staticTriangles=rs.Sum(x=>x.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length};
            Check(r.staticRenderers==44&&r.staticTriangles==67775&&r.actors==12,"Carrier preview environment unchanged");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(r,true));Debug.Log("TFART39_BUILD_PASS "+JsonUtility.ToJson(r));
        }
        [MenuItem("Task Force/Art/Build TF-ART-40 original Wraith")]
        public static void BuildCreature40()
        {
            Root="Assets/TaskForce/Art/TFART40";Report="../Docs/Art/TFART40";SceneName="TFART40_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART39/TFART39_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Meshes");AssetDatabase.Refresh();foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var palette=new Dictionary<string,Material>();
            foreach(string name in new[]{"Wraith40_Hide","Wraith40_Veil","Wraith40_Edge","Wraith40_Face"})
            {
                var path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                foreach(var (suffix,normal,linear) in new[]{("Albedo",false,false),("Normal",true,true),("Mask",false,true)})
                {
                    var texPath=Root+"/Textures/"+name+"_"+suffix+".png";var imp=(TextureImporter)AssetImporter.GetAtPath(texPath);Check(imp!=null,"Wraith map missing "+texPath);
                    imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=!linear;imp.mipmapEnabled=true;imp.maxTextureSize=1024;imp.SaveAndReimport();
                    mat.SetTexture(suffix=="Albedo"?"_BaseMap":suffix=="Normal"?"_BumpMap":"_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
                }
                mat.SetColor("_BaseColor",Color.white);mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_BumpScale",name.EndsWith("Veil")?.85f:.5f);mat.SetFloat("_Smoothness",1);mat.SetFloat("_Metallic",0);palette[name]=mat;EditorUtility.SetDirty(mat);
            }
            var modelPath=Root+"/Models/Wraith40.fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(modelPath);
            mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.SaveAndReimport();
            var defs=mi.defaultClipAnimations;foreach(var d in defs){d.name=d.takeName.Contains("Glide")?"Glide":"Ambient";d.loopTime=true;d.loopPose=false;}mi.clipAnimations=defs;mi.SaveAndReimport();
            var clip=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Ambient");var walkClip=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Glide");
            var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));model.name="Wraith40";var parts=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach(var part in parts)part.sharedMaterials=part.sharedMaterials.Select(m=>palette[m.name]).ToArray();
            var sm=new CreatureStat{name="Wraith40",expectedHeight=3.5f,sourceParts=parts.Length};
            var merged=MergeSkin(model,parts,"Base",ref sm.bindError);
            foreach(var c in new[]{clip,walkClip})foreach(float t in new[]{0f,.23f,.61f})
            {
                c.SampleAnimation(model,c.length*t);var b=new Mesh();merged.BakeMesh(b);var vs=b.vertices;int off=0;
                foreach(var p in parts){var tmp=new Mesh();p.BakeMesh(tmp);var matrix=merged.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;foreach(var v in tmp.vertices)sm.skinError=Mathf.Max(sm.skinError,(matrix.MultiplyPoint3x4(v)-vs[off++]).magnitude);UnityEngine.Object.DestroyImmediate(tmp);}
                UnityEngine.Object.DestroyImmediate(b);
            }
            foreach(var p in parts)UnityEngine.Object.DestroyImmediate(p.gameObject);
            var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
            string cp=Root+"/Models/Wraith40.controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(cp)!=null)AssetDatabase.DeleteAsset(cp);
            var controller=AnimatorController.CreateAnimatorControllerAtPath(cp);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);var state=controller.layers[0].stateMachine.AddState("Ambient");state.motion=clip;var walk=controller.layers[0].stateMachine.AddState("Glide");walk.motion=walkClip;controller.layers[0].stateMachine.defaultState=state;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
            var eq=model.AddComponent<ArtEquipmentPreview>();eq.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);eq.ApplyEquipment(null,null);model.AddComponent<VignetteActor>().Configure(eq,null,null,null,FaceAccessoryPreview.Style.Hood,true);
            var near=merged.sharedMesh;var far=Reduce(near,"Wraith40");var lod=model.AddComponent<DistanceMeshPreview>();clip.SampleAnimation(model,0);
            var old=GameObject.Find("Carrier39");Check(old!=null,"missing ART39 Carrier");model.transform.SetPositionAndRotation(old.transform.position+new Vector3(-7f,0,9.5f),old.transform.rotation);model.transform.localScale=Vector3.one;
            lod.Configure(new[]{new DistanceMeshPreview.Part{renderer=merged,nearMesh=near,farMesh=far}},UnityEngine.Object.FindFirstObjectByType<Camera>(),3.5f);
            sm.bones=merged.bones.Length;sm.nearTriangles=near.triangles.Length/3;sm.farTriangles=far.triangles.Length/3;sm.skinRenderers=1;sm.materials=merged.sharedMaterials.Length;
            Check(sm.skinError<.01f&&sm.bindError<.01f&&sm.bones==17&&sm.nearTriangles<28000&&sm.farTriangles<sm.nearTriangles*.90f,"Wraith mesh/rig");
            var before=merged.bones.Select(b=>b.position).ToArray();walkClip.SampleAnimation(model,walkClip.length*.34f);Check(before.Zip(merged.bones,(a,b)=>(a-b.position).magnitude).Max()>.05f,"Wraith glide deforms skeleton");clip.SampleAnimation(model,0);
            PrefabUtility.SaveAsPrefabAsset(model,Root+"/Models/Wraith40.prefab");
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();var r=new CreatureReport{creatures=new[]{sm},staticRenderers=rs.Length,staticTriangles=rs.Sum(x=>x.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3),actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length};
            Check(r.staticRenderers==44&&r.staticTriangles==67775&&r.actors==13,"Wraith preview environment unchanged");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(r,true));Debug.Log("TFART40_BUILD_PASS "+JsonUtility.ToJson(r));
        }
        [MenuItem("Task Force/Art/Build TF-ART-27 original creature pilots")]
        public static void BuildCreatures27()
        {
            Root="Assets/TaskForce/Art/TFART27";Report="../Docs/Art/TFART27";SceneName="TFART27_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART26/TFART26_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var r=new CreatureReport();
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            var palette=new Dictionary<string,Material>();
            foreach(string name in new[]{"HoundHide","HoundRidge","HiveHide","HivePlate","CreatureEye"})
            {
                string color=Root+"/Textures/"+name+"_Albedo.png",normal=Root+"/Textures/"+name+"_Normal.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(normal);importer.textureType=TextureImporterType.NormalMap;importer.mipmapEnabled=true;importer.SaveAndReimport();
                var path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(color));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",name=="HivePlate"?.4f:.24f);mat.SetFloat("_Smoothness",name=="CreatureEye"?.35f:.13f);
                palette[name]=mat;EditorUtility.SetDirty(mat);
            }
            var specs=new[]{(name:"Mutant_Hound",old:"Infected_00",height:1.54f,bones:17),(name:"Hive_Mother",old:"Infected_02",height:3.94f,bones:23)};
            var measures=new List<CreatureStat>();
            foreach(var spec in specs)
            {
                var modelPath=Root+"/Models/"+spec.name+".fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(modelPath);
                mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.SaveAndReimport();
                var defs=mi.defaultClipAnimations;foreach(var d in defs){d.name=d.takeName.Contains("Walk")?"Walk":"Ambient";d.loopTime=true;d.loopPose=false;}mi.clipAnimations=defs;mi.SaveAndReimport();
                var clip=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Ambient");
                var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));model.name=spec.name;
                var parts=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach(var part in parts)part.sharedMaterials=part.sharedMaterials.Select(m=>palette[m.name]).ToArray();
                var sm=new CreatureStat{name=spec.name,expectedHeight=spec.height,sourceParts=parts.Length};
                var merged=MergeSkin(model,parts,"Base",ref sm.bindError);
                foreach(float t in new[]{0f,.23f,.61f})
                {
                    clip.SampleAnimation(model,clip.length*t);var b=new Mesh();merged.BakeMesh(b);var vs=b.vertices;int off=0;
                    foreach(var p in parts){var tmp=new Mesh();p.BakeMesh(tmp);var matrix=merged.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;foreach(var v in tmp.vertices)sm.skinError=Mathf.Max(sm.skinError,(matrix.MultiplyPoint3x4(v)-vs[off++]).magnitude);UnityEngine.Object.DestroyImmediate(tmp);}
                    UnityEngine.Object.DestroyImmediate(b);
                }
                foreach(var p in parts)UnityEngine.Object.DestroyImmediate(p.gameObject);
                var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
                string cp=Root+"/Models/"+spec.name+".controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(cp)!=null)AssetDatabase.DeleteAsset(cp);
                var controller=AnimatorController.CreateAnimatorControllerAtPath(cp);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);var state=controller.layers[0].stateMachine.AddState("Ambient");state.motion=clip;var walk=controller.layers[0].stateMachine.AddState("Walk");walk.motion=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Walk");controller.layers[0].stateMachine.defaultState=state;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                var eq=model.AddComponent<ArtEquipmentPreview>();eq.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);eq.ApplyEquipment(null,null);
                model.AddComponent<VignetteActor>().Configure(eq,null,null,null,FaceAccessoryPreview.Style.Hood,true);
                var near=merged.sharedMesh;var far=Reduce(near,spec.name);
                var lod=model.AddComponent<DistanceMeshPreview>();
                clip.SampleAnimation(model,0);
                var old=GameObject.Find(spec.old);model.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);model.transform.localScale=old.transform.localScale;
                sm.expectedHeight=spec.height*Mathf.Abs(model.transform.lossyScale.y);lod.Configure(new[]{new DistanceMeshPreview.Part{renderer=merged,nearMesh=near,farMesh=far}},cam,sm.expectedHeight);
                UnityEngine.Object.DestroyImmediate(old);
                sm.bones=merged.bones.Length;sm.nearTriangles=near.triangles.Length/3;sm.farTriangles=far.triangles.Length/3;sm.skinRenderers=1;sm.materials=merged.sharedMaterials.Length;
                Check(sm.skinError<.01f&&sm.bones==spec.bones&&sm.farTriangles<sm.nearTriangles*.90f,"creature mesh/rig "+spec.name);
                measures.Add(sm);
                var prefab=PrefabUtility.SaveAsPrefabAsset(model,Root+"/Models/"+spec.name+".prefab");
            }
            r.creatures=measures.ToArray();var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();r.staticRenderers=rs.Length;r.staticTriangles=rs.Sum(x=>x.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);r.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            Check(r.staticRenderers==44&&r.staticTriangles==67506&&r.actors==11,"creature preview scene structure changed");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(r,true));Debug.Log("TFART27_BUILD_PASS "+JsonUtility.ToJson(r));
        }
        [MenuItem("Task Force/Art/Build TF-ART-32 visual gait transitions")]
        public static void BuildTransitions32()
        {
            Root="Assets/TaskForce/Art/TFART32";Report="../Docs/Art/TFART32";
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART31/TFART31_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/TFART32_Preview.unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/TFART32_Preview.unity",OpenSceneMode.Single);
            foreach(string name in new[]{"Ethan26","Claire26"})
            {
                var actor=GameObject.Find(name);var old=actor.GetComponent<ComparisonGaitPreview>();old.enabled=false;
                var visual=actor.AddComponent<VisualGaitTransitionPreview>();visual.Configure(old.Idle,old.Walk,old.Jog);
                var lod=actor.GetComponent<DistanceMeshPreview>();Check(lod.Parts.Single(x=>x.renderer.name=="Base_Combined").renderer.bones.Length==53,"prior rig unchanged");
                Debug.Log("TFART32 "+name+" uses prior motion clips "+AssetDatabase.GetAssetPath(old.Walk));
            }
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("TFART32_BUILD_PASS visual-only transition component, retained prior animation and meshes");
        }
        [MenuItem("Task Force/Art/Build TF-ART-29 creature contact walk")]
        public static void BuildCreature29()
        {
            Root="Assets/TaskForce/Art/TFART29";Report="../Docs/Art/TFART29";
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART28/TFART28_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/TFART29_Preview.unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/TFART29_Preview.unity",OpenSceneMode.Single);
            foreach(var spec in new[]{(name:"Mutant_Hound",stem:"Mutant_Hound",count:17),(name:"Hive_Mother_Sculpt",stem:"Hive_Mother",count:23)})
            {
                var path=Root+"/Clips/"+spec.stem+"_ContactWalk.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=true;importer.animationCompression=ModelImporterAnimationCompression.Off;importer.importCameras=false;importer.importLights=false;importer.preserveHierarchy=true;importer.SaveAndReimport();
                var defs=importer.defaultClipAnimations;foreach(var d in defs){d.name=d.takeName.Contains("Walk")?"Walk":"Ambient";d.loopTime=true;d.loopPose=false;}importer.clipAnimations=defs;importer.SaveAndReimport();
                var g=GameObject.Find(spec.name);var skins=g.GetComponent<DistanceMeshPreview>().Parts;var animator=g.GetComponent<Animator>();var old=animator.runtimeAnimatorController;
                var cp=Root+"/Clips/"+spec.stem+"_ContactWalk.controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(cp)!=null)AssetDatabase.DeleteAsset(cp);
                var controller=AnimatorController.CreateAnimatorControllerAtPath(cp);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);
                foreach(string role in new[]{"Ambient","Walk"})
                {
                    var source=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c=>c.name==role);
                    // Rig-only FBX may collapse its armature object; remap exported curve paths by the
                    // unique named existing bone, keeping the same original render meshes and animator.
                    var clip=new AnimationClip{name=role,frameRate=source.frameRate};var all=g.GetComponentsInChildren<Transform>(true);
                    foreach(var binding in AnimationUtility.GetCurveBindings(source))
                    {
                        string name=binding.path.Split('/').Last();var match=all.Where(t=>t.name==name).ToArray();
                        if(match.Length!=1||match[0]==g.transform)continue;
                        var mapped=binding;mapped.path=AnimationUtility.CalculateTransformPath(match[0],g.transform);AnimationUtility.SetEditorCurve(clip,mapped,AnimationUtility.GetEditorCurve(source,binding));
                    }
                    var settings=AnimationUtility.GetAnimationClipSettings(source);settings.loopTime=true;settings.loopBlend=false;AnimationUtility.SetAnimationClipSettings(clip,settings);
                    var asset=Root+"/Clips/"+spec.stem+"_"+role+".anim";if(AssetDatabase.LoadAssetAtPath<AnimationClip>(asset)!=null)AssetDatabase.DeleteAsset(asset);AssetDatabase.CreateAsset(clip,asset);clip.name=role;EditorUtility.SetDirty(clip);
                    var state=controller.layers[0].stateMachine.AddState(role);state.motion=clip;if(role=="Ambient")controller.layers[0].stateMachine.defaultState=state;
                    Check(AnimationUtility.GetCurveBindings(clip).Length>=spec.count*7,"incomplete creature clip binding "+spec.name+" "+role);
                }
                animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                var walk=(AnimationClip)controller.layers[0].stateMachine.states.Single(x=>x.state.name=="Walk").state.motion;walk.SampleAnimation(g,0);var before=skins[0].renderer.bones.Select(b=>b.localPosition).ToArray();
                var b0=skins[0].renderer.bones.Select(b=>b.position).ToArray();walk.SampleAnimation(g,walk.length*.25f);
                var motion=b0.Zip(skins[0].renderer.bones,(a,b)=>(a-b.position).magnitude).Max();Check(motion>.03f,"new walk does not deform original rig");
                ((AnimationClip)controller.layers[0].stateMachine.states.Single(x=>x.state.name=="Ambient").state.motion).SampleAnimation(g,0);Check(skins[0].renderer.bones.Length==spec.count,"rig count");
                Debug.Log("TFART29_BUILD "+spec.name+" bones="+spec.count+" motion="+motion+" walkSeconds="+walk.length+" near="+skins[0].nearMesh.triangles.Length/3+" far="+skins[0].farMesh.triangles.Length/3);
            }
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();Debug.Log("TFART29_BUILD_PASS original model/LOD references, independent visual animation");
        }
        [MenuItem("Task Force/Art/Build TF-ART-28 original creature sculpt")]
        public static void BuildCreature28()
        {
            Root="Assets/TaskForce/Art/TFART28";Report="../Docs/Art/TFART28";SceneName="TFART28_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART27/TFART27_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var r=new CreatureReport();
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            var palette=new Dictionary<string,Material>();
            foreach(string name in new[]{"Hive28_Hide","Hive28_Shell"})
            {
                string color=Root+"/Textures/"+name+"_Albedo.png",normal=Root+"/Textures/"+name+"_Normal.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(normal);importer.textureType=TextureImporterType.NormalMap;importer.mipmapEnabled=true;importer.SaveAndReimport();
                var path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_BaseColor",name=="Hive28_Shell"?new Color(.53f,.44f,.32f,1):new Color(.59f,.64f,.59f,1));mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(color));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.68f);mat.SetFloat("_Smoothness",1f);
                var maskPath=Root+"/Textures/"+name+"_Mask.png";var maskImporter=(TextureImporter)AssetImporter.GetAtPath(maskPath);maskImporter.sRGBTexture=false;maskImporter.alphaSource=TextureImporterAlphaSource.FromInput;maskImporter.SaveAndReimport();mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Metallic",0);palette[name]=mat;EditorUtility.SetDirty(mat);
            }
            palette["CreatureEye"]=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART27/Materials/CreatureEye.mat");var specs=new[]{(name:"Hive_Mother_Sculpt",old:"Hive_Mother",height:3.94f,bones:23)};
            var measures=new List<CreatureStat>();
            foreach(var spec in specs)
            {
                var modelPath=Root+"/Models/"+spec.name+".fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(modelPath);
                mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.SaveAndReimport();
                var defs=mi.defaultClipAnimations;foreach(var d in defs){d.name=d.takeName.Contains("Walk")?"Walk":"Ambient";d.loopTime=true;d.loopPose=false;}mi.clipAnimations=defs;mi.SaveAndReimport();
                var clip=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Ambient");
                var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));model.name=spec.name;
                var parts=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach(var part in parts)part.sharedMaterials=part.sharedMaterials.Select(m=>palette[m.name]).ToArray();
                var sm=new CreatureStat{name=spec.name,expectedHeight=spec.height,sourceParts=parts.Length};
                var merged=MergeSkin(model,parts,"Base",ref sm.bindError);
                foreach(float t in new[]{0f,.23f,.61f})
                {
                    clip.SampleAnimation(model,clip.length*t);var b=new Mesh();merged.BakeMesh(b);var vs=b.vertices;int off=0;
                    foreach(var p in parts){var tmp=new Mesh();p.BakeMesh(tmp);var matrix=merged.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;foreach(var v in tmp.vertices)sm.skinError=Mathf.Max(sm.skinError,(matrix.MultiplyPoint3x4(v)-vs[off++]).magnitude);UnityEngine.Object.DestroyImmediate(tmp);}
                    UnityEngine.Object.DestroyImmediate(b);
                }
                foreach(var p in parts)UnityEngine.Object.DestroyImmediate(p.gameObject);
                var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
                string cp=Root+"/Models/"+spec.name+".controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(cp)!=null)AssetDatabase.DeleteAsset(cp);
                var controller=AnimatorController.CreateAnimatorControllerAtPath(cp);controller.AddParameter("Speed",AnimatorControllerParameterType.Float);var state=controller.layers[0].stateMachine.AddState("Ambient");state.motion=clip;var walk=controller.layers[0].stateMachine.AddState("Walk");walk.motion=AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().Single(c=>c.name=="Walk");controller.layers[0].stateMachine.defaultState=state;animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
                var eq=model.AddComponent<ArtEquipmentPreview>();eq.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);eq.ApplyEquipment(null,null);
                model.AddComponent<VignetteActor>().Configure(eq,null,null,null,FaceAccessoryPreview.Style.Hood,true);
                var near=merged.sharedMesh;var far=Reduce(near,spec.name);
                var lod=model.AddComponent<DistanceMeshPreview>();
                clip.SampleAnimation(model,0);
                var old=GameObject.Find(spec.old);model.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);model.transform.localScale=old.transform.localScale;
                sm.expectedHeight=spec.height*Mathf.Abs(model.transform.lossyScale.y);lod.Configure(new[]{new DistanceMeshPreview.Part{renderer=merged,nearMesh=near,farMesh=far}},cam,sm.expectedHeight);
                var oldAnim=old.GetComponent<Animator>();var oldBones=old.GetComponent<DistanceMeshPreview>().Parts[0].renderer.bones.ToDictionary(x=>x.name);var newBones=merged.bones.ToDictionary(x=>x.name);float poseDelta=0;foreach(var clipName in new[]{"Ambient","Walk"}){var a=oldAnim.runtimeAnimatorController.animationClips.First(x=>x.name==clipName);var c=controller.animationClips.First(x=>x.name==clipName);foreach(var t in new[]{0f,.23f,.61f,.9f}){a.SampleAnimation(old,a.length*t);c.SampleAnimation(model,c.length*t);foreach(var n in oldBones.Keys){var x=old.transform.worldToLocalMatrix.MultiplyPoint3x4(oldBones[n].position);var y=model.transform.worldToLocalMatrix.MultiplyPoint3x4(newBones[n].position);poseDelta=Mathf.Max(poseDelta,(x-y).magnitude);}}}Check(poseDelta<.001f,"preserved prior creature bone poses "+poseDelta);Debug.Log("TFART28_POSE_DELTA "+poseDelta);clip.SampleAnimation(model,0);UnityEngine.Object.DestroyImmediate(old);
                sm.bones=merged.bones.Length;sm.nearTriangles=near.triangles.Length/3;sm.farTriangles=far.triangles.Length/3;sm.skinRenderers=1;sm.materials=merged.sharedMaterials.Length;
                Check(sm.skinError<.01f&&sm.bones==spec.bones&&sm.nearTriangles==17232&&sm.farTriangles<sm.nearTriangles*.90f,"creature mesh/rig "+spec.name);
                measures.Add(sm);
                var prefab=PrefabUtility.SaveAsPrefabAsset(model,Root+"/Models/"+spec.name+".prefab");
            }
            r.creatures=measures.ToArray();var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();r.staticRenderers=rs.Length;r.staticTriangles=rs.Sum(x=>x.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);r.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            Check(r.staticRenderers==44&&r.staticTriangles==67506&&r.actors==11,"creature preview scene structure changed");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(r,true));Debug.Log("TFART28_BUILD_PASS "+JsonUtility.ToJson(r));
        }
        [MenuItem("Task Force/Art/Build TF-ART-21 original outfit")]
        public static void BuildOutfit21()
        {
            Root="Assets/TaskForce/Art/TFART21";Report="../Docs/Art/TFART21";SceneName="TFART21_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART20/TFART20_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var m=new Metrics();
            var prior=GameObject.Find("Ethan20");prior.name="Ethan20_Before";
            var old=GameObject.Find("Ethan18");
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            foreach(string role in new[]{"Jacket","Trousers","Binding","Stitch","Vest","Panel","Boot","Sole","Helmet","Hood","Glove","Closure"})
            {
                string n="Art21_"+role,path=Root+"/Materials/"+n+".mat";
                string alb=Root+"/Textures/"+n+"_Albedo.png",norm=Root+"/Textures/"+n+"_Normal.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(norm);importer.textureType=TextureImporterType.NormalMap;importer.mipmapEnabled=true;importer.SaveAndReimport();
                var a=(TextureImporter)AssetImporter.GetAtPath(alb);a.mipmapEnabled=true;a.SaveAndReimport();
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(alb));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(norm));mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale",role=="Helmet"?.25f:.42f);mat.SetFloat("_Smoothness",role=="Helmet"?.32f:role=="Boot"?.25f:.13f);mat.SetFloat("_Cull",0);
                EditorUtility.SetDirty(mat);
            }
            var prefab=BuildModel(ref m.bindError,ref m.animationError,out m.avatarValid,out m.avatarHuman,out var nativeClips);
            var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);native.name="Ethan21";
            native.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);native.transform.localScale=old.transform.localScale;
            var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
            var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
            native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
            var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,"MPFB")}).ToArray();
            native.AddComponent<DistanceMeshPreview>().Configure(parts,cam);
            native.AddComponent<ComparisonGaitPreview>().Configure(ComparisonGaitPreview.Variant.MocapMpfbEthan21,nativeClips["Idle"],nativeClips["Walk"],nativeClips["Run"]);
            UnityEngine.Object.DestroyImmediate(old);nativeClips["Idle"].SampleAnimation(native,0);
            m.actors=new[]{Measure(prior),Measure(native)};
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=rs.Length;m.staticTriangles=rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);m.reducedMeshes=stats.ToArray();
            Check(m.staticRenderers==44&&m.staticTriangles==62800,"static scene changed");
            Check(m.actors[1].visibleSkins==m.actors[0].visibleSkins,"batching count");
            Check(m.actors[1].nearTris<m.actors[0].nearTris*1.40f,"geometry budget");
            Check(m.actors[1].farTris<m.actors[1].nearTris*.88f,"far reduction");
            Check(m.animationError<.01f&&m.avatarValid&&m.avatarHuman,"rig merge/avatar");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));Debug.Log("TFART21_BUILD_PASS "+JsonUtility.ToJson(m));
        }
        [MenuItem("Task Force/Art/Build TF-ART-22 high-to-low baked cloth")]
        public static void BuildBakedCloth22()
        {
            Root="Assets/TaskForce/Art/TFART22";Report="../Docs/Art/TFART22";SceneName="TFART22_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART21/TFART21_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var m=new Metrics();
            var prior=GameObject.Find("Ethan21");prior.name="Ethan21_Before";
            var old=GameObject.Find("Ethan20_Before");
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            string n="Art22_JacketBaked",path=Root+"/Materials/"+n+".mat";
            string alb=Root+"/Textures/"+n+"_Albedo.png",norm=Root+"/Textures/"+n+"_Normal.png",mask=Root+"/Textures/"+n+"_Mask.png";
            foreach(var (filename,isNormal,linear) in new[]{(alb,false,false),(norm,true,true),(mask,false,true)})
            {
                var imp=(TextureImporter)AssetImporter.GetAtPath(filename);Check(imp!=null,"baked texture missing "+filename);
                imp.textureType=isNormal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=!linear;imp.mipmapEnabled=true;imp.maxTextureSize=1024;imp.SaveAndReimport();
            }
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            mat.SetColor("_BaseColor",new Color(.52f,.56f,.50f,1));mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(alb));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(norm));mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_BumpScale",.82f);mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(mask));mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",1f);mat.SetFloat("_Cull",0);EditorUtility.SetDirty(mat);
            var prefab=BuildModel(ref m.bindError,ref m.animationError,out m.avatarValid,out m.avatarHuman,out var nativeClips);
            var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);native.name="Ethan22";
            native.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);native.transform.localScale=old.transform.localScale;
            var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
            var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
            native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
            var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,"MPFB")}).ToArray();
            native.AddComponent<DistanceMeshPreview>().Configure(parts,cam);
            native.AddComponent<ComparisonGaitPreview>().Configure(ComparisonGaitPreview.Variant.MocapMpfbEthan22,nativeClips["Idle"],nativeClips["Walk"],nativeClips["Run"]);
            UnityEngine.Object.DestroyImmediate(old);nativeClips["Idle"].SampleAnimation(native,0);
            m.actors=new[]{Measure(prior),Measure(native)};
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=rs.Length;m.staticTriangles=rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);m.reducedMeshes=stats.ToArray();
            Check(m.staticRenderers==44&&m.staticTriangles==62800,"static scene changed");
            Check(m.actors[1].nearTris==m.actors[0].nearTris,"baked geometry near triangle count changed");
            Check(m.actors[1].visibleSkins==m.actors[0].visibleSkins,"batching count");
            Check(m.actors[1].farTris<m.actors[1].nearTris*.88f,"far reduction");
            Check(m.animationError<.01f&&m.avatarValid&&m.avatarHuman,"rig merge/avatar");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));Debug.Log("TFART22_BUILD_PASS "+JsonUtility.ToJson(m));
        }
        [MenuItem("Task Force/Art/Build TF-ART-25 Claire original medical wardrobe")]
        public static void BuildClaire25()
        {
            Root="Assets/TaskForce/Art/TFART25";Report="../Docs/Art/TFART25";SceneName="TFART25_Preview";claire=true;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART24/TFART24_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var m=new Metrics();
            var prior=GameObject.Find("Claire19");var male=GameObject.Find("Ethan22");Check(prior!=null&&male!=null,"missing prior characters");
            var before=Measure(prior);
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            foreach(string role in new[]{"Jacket","Trousers","Binding","Stitch","Vest","Panel","Boot","Sole","Helmet","Hood","Glove","Closure","MedicalTeal","MedicalIvory"})
            {
                string n="Art25_"+role,path=Root+"/Materials/"+n+".mat";
                string alb=Root+"/Textures/"+n+"_Albedo.png",norm=Root+"/Textures/"+n+"_Normal.png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(norm);importer.textureType=TextureImporterType.NormalMap;importer.mipmapEnabled=true;importer.maxTextureSize=1024;importer.SaveAndReimport();
                var a=(TextureImporter)AssetImporter.GetAtPath(alb);a.mipmapEnabled=true;a.maxTextureSize=1024;a.SaveAndReimport();
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(alb));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(norm));mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale",role=="Helmet"?.25f:.55f);mat.SetFloat("_Smoothness",role=="Helmet"?.32f:role=="Boot"?.25f:.15f);mat.SetFloat("_Cull",0);
                EditorUtility.SetDirty(mat);
            }
            var prefab=BuildModel(ref m.bindError,ref m.animationError,out m.avatarValid,out m.avatarHuman,out var nativeClips);
            var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);native.name="Claire25";
            native.transform.SetPositionAndRotation(prior.transform.position,prior.transform.rotation);native.transform.localScale=prior.transform.localScale;
            var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
            var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
            native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
            var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,"MPFB")}).ToArray();
            native.AddComponent<DistanceMeshPreview>().Configure(parts,cam);
            native.AddComponent<ComparisonGaitPreview>().Configure(ComparisonGaitPreview.Variant.MocapMpfbClaire25,nativeClips["Idle"],nativeClips["Walk"],nativeClips["Run"]);
            UnityEngine.Object.DestroyImmediate(prior);nativeClips["Idle"].SampleAnimation(native,0);
            m.actors=new[]{before,Measure(native),Measure(male)};
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=rs.Length;m.staticTriangles=rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);m.reducedMeshes=stats.ToArray();
            Check(m.staticRenderers==44&&m.staticTriangles==67506,"static scene changed");
            Check(m.actors[1].visibleSkins==m.actors[0].visibleSkins,"batching count");
            Check(m.actors[1].nearTris<m.actors[0].nearTris*1.50f,"geometry budget");
            Check(m.actors[1].farTris<m.actors[1].nearTris*.88f,"far reduction");
            Check(m.animationError<.01f&&m.avatarValid&&m.avatarHuman,"rig merge/avatar");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));Debug.Log("TFART25_BUILD_PASS "+JsonUtility.ToJson(m));
        }
        [MenuItem("Task Force/Art/Build TF-ART-26 original character cosmetics")]
        public static void BuildCosmetics26()
        {
            Root="Assets/TaskForce/Art/TFART26";Report="../Docs/Art/TFART26";SceneName="TFART26_Preview";stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART25/TFART25_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();var m=new Metrics();m.avatarValid=m.avatarHuman=true;
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            foreach(string role in new[]{"HoodEthan","HoodClaire","HoodBinding","Lens","LensFrame","CapEthan","CapClaire","CapBinding","CapAccent","BootUpper","BootToe","BootSole","BootLace","BootStitch"})
            {
                string n="Art26_"+role,path=Root+"/Materials/"+n+".mat";
                string alb=Root+"/Textures/"+n+"_Albedo.png",norm=Root+"/Textures/"+n+"_Normal.png";
                foreach(var (filename,isNormal) in new[]{(alb,false),(norm,true)})
                {var imp=(TextureImporter)AssetImporter.GetAtPath(filename);imp.textureType=isNormal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=!isNormal;imp.mipmapEnabled=true;imp.maxTextureSize=1024;imp.SaveAndReimport();}
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(alb));mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(norm));mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale",role=="Lens"?.10f:.68f);mat.SetFloat("_Smoothness",role=="Lens"?.24f:role.StartsWith("Boot")?.16f:.13f);mat.SetFloat("_Cull",0);EditorUtility.SetDirty(mat);
            }
            var results=new List<ActorStat>();
            foreach(bool isClaire in new[]{false,true})
            {
                claire=isClaire;string who=claire?"Claire":"Ethan";var old=GameObject.Find(claire?"Claire25":"Ethan22");Check(old!=null,"missing "+who);var before=Measure(old);results.Add(before);
                var prefab=BuildModel(ref m.bindError,ref m.animationError,out bool valid,out bool human,out var nativeClips);m.avatarValid&=valid;m.avatarHuman&=human;
                var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);native.name=who+"26";
                native.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);native.transform.localScale=old.transform.localScale;
                var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
                var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
                native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
                var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,who+"26")}).ToArray();
                native.AddComponent<DistanceMeshPreview>().Configure(parts,cam);
                native.AddComponent<ComparisonGaitPreview>().Configure(claire?ComparisonGaitPreview.Variant.MocapMpfbClaire26:ComparisonGaitPreview.Variant.MocapMpfbEthan26,nativeClips["Idle"],nativeClips["Walk"],nativeClips["Run"]);
                UnityEngine.Object.DestroyImmediate(old);nativeClips["Idle"].SampleAnimation(native,0);
                var after=Measure(native);results.Add(after);Check(after.bones==53&&after.visibleSkins==before.visibleSkins,"rig/skin budget");Check(after.nearTris<before.nearTris*1.45f&&after.farTris<after.nearTris*.85f,"cosmetic LOD budget");
            }
            m.actors=results.ToArray();var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=rs.Length;m.staticTriangles=rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);m.reducedMeshes=stats.ToArray();
            Check(m.staticRenderers==44&&m.staticTriangles==67506,"static scene changed");Check(m.animationError<.01f&&m.avatarValid&&m.avatarHuman,"rig merge/avatar");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));Debug.Log("TFART26_BUILD_PASS "+JsonUtility.ToJson(m));
        }
        static void BuildSelected()
        {
            stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART15B/TFART15B_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);
            scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var m=new Metrics();
            var existing=GameObject.Find("Operator_04");
            var oldA=GameObject.Find("Operator_02");var oldB=GameObject.Find("Operator_00");
            var oldClips=oldA.GetComponent<Animator>().runtimeAnimatorController.animationClips;
            var gnmMocap=oldB.GetComponent<MocapMotionPreview>();
            var prefab=BuildModel(ref m.bindError,ref m.animationError,out m.avatarValid,out m.avatarHuman,out var nativeClips);
            var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            native.name="Compare_C_MPFB";
            native.transform.SetPositionAndRotation(existing.transform.position,existing.transform.rotation);
            native.transform.localScale=existing.transform.localScale;
            var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
            var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
            native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
            var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,"MPFB")}).ToArray();
            native.AddComponent<DistanceMeshPreview>().Configure(parts,cam);
            UnityEngine.Object.DestroyImmediate(existing);
            var a=oldA.AddComponent<ComparisonGaitPreview>();a.Configure(ComparisonGaitPreview.Variant.OldGnm,oldClips.Single(c=>c.name=="Idle"),oldClips.Single(c=>c.name=="Walk"),oldClips.Single(c=>c.name=="Run"));
            var b=oldB.AddComponent<ComparisonGaitPreview>();b.Configure(ComparisonGaitPreview.Variant.MocapGnm,oldB.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name=="Idle"),gnmMocap.WalkClip,gnmMocap.JogClip);
            var c=native.AddComponent<ComparisonGaitPreview>();c.Configure(ComparisonGaitPreview.Variant.MocapMpfb,nativeClips["Idle"],nativeClips["Walk"],nativeClips["Run"]);
            UnityEngine.Object.DestroyImmediate(oldA.GetComponent<AmbientMotionPreview>());UnityEngine.Object.DestroyImmediate(gnmMocap);
            foreach(var pair in new[]{oldA,oldB,native})
            {
                pair.GetComponent<ArtEquipmentPreview>().ApplyEquipment("visual.armor.reinforced",null);pair.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood);
            }
            oldA.name="Compare_A_OldGNM";oldB.name="Compare_B_MocapGNM";
            // Native prefab height match is measured from actual baked clothed skin, not arbitrary crop.
            var nativeIdle=nativeClips["Idle"];nativeIdle.SampleAnimation(native,0);
            var nativeStat=Measure(native);var bStat=Measure(oldB);
            m.actors=new[]{Measure(oldA),bStat,nativeStat};
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=rs.Length;m.staticTriangles=rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
            m.reducedMeshes=stats.ToArray();
            Check(m.staticRenderers==44&&m.staticTriangles==62800,"static scene changed");
            Check(nativeStat.visibleSkins==bStat.visibleSkins,"native batching count");
            Check(nativeStat.nearTris<bStat.nearTris*1.20f,"native geometry budget");
            Check(nativeStat.farTris<nativeStat.nearTris*.8f,"native far mesh reduction");
            Check(m.animationError<.01f,"native merged skin mismatch "+m.animationError);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));Debug.Log("TFART17_BUILD_PASS "+JsonUtility.ToJson(m));
        }
        public static void BuildCloth51()
        {
            Root="Assets/TaskForce/Art/TFART51";Report="../Docs/Art/TFART51";SceneName="TFART51_Preview";claire=false;stats.Clear();
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART50/TFART50_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,Root+"/"+SceneName+".unity",true);scene=EditorSceneManager.OpenScene(Root+"/"+SceneName+".unity",OpenSceneMode.Single);
            var prior=GameObject.Find("Ethan26");Check(prior!=null,"missing original Ethan");
            var before=Measure(prior);var oldTrack=prior.GetComponent<VisualGaitTransitionPreview>();var oldAnimator=prior.GetComponent<Animator>();
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            foreach(string role in new[]{"Jacket","Trousers","Pocket"})
            {
                string n="Art51_"+role,path=Root+"/Materials/"+n+".mat";
                foreach(string map in role=="Pocket"?new[]{"Albedo","Normal"}:new[]{"Albedo","Normal","Mask","AO"})
                {
                    var imp=(TextureImporter)AssetImporter.GetAtPath(Root+"/Textures/"+n+"_"+map+".png");Check(imp!=null,"missing bake "+map);
                    imp.textureType=map=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=map=="Albedo";imp.mipmapEnabled=true;imp.maxTextureSize=role=="Pocket"?512:1024;imp.SaveAndReimport();
                }
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
                mat.SetColor("_BaseColor",role=="Pocket"?new Color(.73f,.77f,.68f,1):new Color(.57f,.61f,.52f,1));mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+n+"_Albedo.png"));
                mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+n+"_Normal.png"));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",role=="Pocket"?.8f:1.12f);
                if(role!="Pocket"){mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+n+"_Mask.png"));mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Smoothness",1f);
                    mat.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/Textures/"+n+"_AO.png"));mat.EnableKeyword("_OCCLUSIONMAP");mat.SetFloat("_OcclusionStrength",.7f);}
                else mat.SetFloat("_Smoothness",.12f);
                mat.SetFloat("_Metallic",0);mat.SetFloat("_Cull",0);EditorUtility.SetDirty(mat);
            }
            var m=new Metrics();var prefab=BuildModel(ref m.bindError,ref m.animationError,out m.avatarValid,out m.avatarHuman,out var clips);
            var native=(GameObject)PrefabUtility.InstantiatePrefab(prefab);native.name="Ethan51";native.transform.SetPositionAndRotation(prior.transform.position,prior.transform.rotation);native.transform.localScale=prior.transform.localScale;
            var eq=native.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment("visual.armor.reinforced",null);
            var face=native.GetComponent<FaceAccessoryPreview>();face.Apply(FaceAccessoryPreview.Style.Hood);
            native.AddComponent<VignetteActor>().Configure(eq,face,"visual.armor.reinforced",null,FaceAccessoryPreview.Style.Hood,false);
            var camera=UnityEngine.Object.FindFirstObjectByType<Camera>();var parts=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(s=>new DistanceMeshPreview.Part{renderer=s,nearMesh=s.sharedMesh,farMesh=Reduce(s.sharedMesh,"Ethan51")}).ToArray();
            native.AddComponent<DistanceMeshPreview>().Configure(parts,camera);native.GetComponent<Animator>().runtimeAnimatorController=oldAnimator.runtimeAnimatorController;
            native.AddComponent<VisualGaitTransitionPreview>().Configure(oldTrack.Idle,oldTrack.Walk,oldTrack.Jog);oldTrack.Idle.SampleAnimation(native,0);
            var oldBones=prior.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s=>s.name=="Base_Combined").bones.ToDictionary(b=>b.name);
            var newBones=native.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s=>s.name=="Base_Combined").bones.ToDictionary(b=>b.name);
            float pose=0,position=0;foreach(var clip in new[]{oldTrack.Idle,oldTrack.Walk,oldTrack.Jog})foreach(float t in new[]{0f,.25f,.5f,.75f,1f}){clip.SampleAnimation(prior,clip.length*t);clip.SampleAnimation(native,clip.length*t);foreach(var b in oldBones){pose=Mathf.Max(pose,Quaternion.Angle(b.Value.localRotation,newBones[b.Key].localRotation));position=Mathf.Max(position,Vector3.Distance(b.Value.localPosition,newBones[b.Key].localPosition));}}
            Check(pose<.1f&&position<.001f,"original gait pose mismatch");
            oldTrack.Idle.SampleAnimation(native,0);
            var slice=GameObject.Find("ART50 visual-only composition").GetComponents<MonoBehaviour>().Single(x=>x.GetType().Name=="Art50Slice");var so=new SerializedObject(slice);var actors=so.FindProperty("actors");actors.GetArrayElementAtIndex(0).objectReferenceValue=native;so.ApplyModifiedPropertiesWithoutUndo();
            UnityEngine.Object.DestroyImmediate(prior);
            var after=Measure(native);m.actors=new[]{before,after};var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();m.staticRenderers=env.Length;m.staticTriangles=env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);m.reducedMeshes=stats.ToArray();
            Check(after.bones==53&&after.visibleSkins==before.visibleSkins&&after.nearTris<before.nearTris*1.13f&&after.farTris<after.nearTris*.70f,"cloth LOD budget");
            Check(m.avatarValid&&m.avatarHuman&&m.animationError<.01f,"native body");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            File.WriteAllText(Report+"/unity_metrics.json",JsonUtility.ToJson(m,true));File.WriteAllText(Report+"/pose_metrics.txt",$"Same source controller and three clip references; 15 samples, 53 bones, max local rotation delta {pose} deg, max local position delta {position}m.");
        }

        static Material ResolveMaterial(string material)
        {
            if(material.StartsWith("Art51_")){var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART51/Materials/"+material+".mat");Check(m!=null,"missing original cloth 51 "+material);return m;}
            if(material.StartsWith("Art26_")){var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART26/Materials/"+material+".mat");Check(m!=null,"missing cosmetic material "+material);return m;}
            if(material.StartsWith("Art25_")){var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART25/Materials/"+material+".mat");Check(m!=null,"missing Claire outfit material "+material);return m;}
            if(material.StartsWith("Art22_")){var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART22/Materials/"+material+".mat");Check(m!=null,"missing baked cloth material "+material);return m;}
            if(material.StartsWith("Art21_")){var m=AssetDatabase.LoadAssetAtPath<Material>("Assets/TaskForce/Art/TFART21/Materials/"+material+".mat");Check(m!=null,"missing original outfit material "+material);return m;}
            string role=material switch{
              "Tailored_Jacket" or "Tailored_Seam" or "Jacket" or "Trousers" or "Field_Textile" or "Fabric_Wear"=>"Olive",
              "Tailored_Trousers"=>"OlivePants",
              "Tailored_Hem" or "Dark webbing" or "Seams" or "Trim_Binding" or "RaisedSeam" or "Stitched_Edge" or "Reinforced_Edge"=>"Webbing",
              "Tailored_HelmetCover" or "Belt" or "Reinforced_Slate" or "Boots_Gloves"=>"Helmet",
              "Tailored_Boot"=>"Boot","Tailored_Glove"=>"Glove","Face_HoodCloth"=>"Hood",_=>null};
            if(material is "MedicalTeal" or "MedicalIvory")role=material;
            if(claire && material.StartsWith("Claire_")){
                foreach(var path in new[]{"Assets/TaskForce/Art/TFART14/Materials/","Assets/TaskForce/Art/TFART13/Materials/"}){
                    var exact=AssetDatabase.LoadAssetAtPath<Material>(path+material+".mat");if(exact!=null)return exact;
                }
            }
            if(claire && role=="Olive")role="Slate";
            if(claire && role=="OlivePants")role="SlatePants";
            if(role!=null)
            {
                var p=AssetDatabase.LoadAssetAtPath<Material>($"Assets/TaskForce/Art/TFART14/Materials/{(claire?"Claire":"Ethan")}_{role}.mat");Check(p!=null,"missing palette "+role);return p;
            }
            foreach(var p in new[]{$"Assets/TaskForce/Art/TFART05/{material}.mat",$"Assets/TaskForce/Art/TFART04/Rifleman_Ethan_{material}.mat",$"Assets/TaskForce/Art/TFART03/Rifleman_Ethan_{material}.mat"})
            {var a=AssetDatabase.LoadAssetAtPath<Material>(p);if(a!=null)return a;}
            throw new Exception("Missing existing material "+material);
        }
        static GameObject BuildModel(ref float bindError,ref float animationError,out bool valid,out bool human,out Dictionary<string,AnimationClip> clipMap)
        {
            string path=Root+"/Models/"+(claire?"MPFB_Claire_Comparison.fbx":"MPFB_Ethan_Comparison.fbx");var mi=(ModelImporter)AssetImporter.GetAtPath(path);
            mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.animationCompression=ModelImporterAnimationCompression.Off;mi.SaveAndReimport();
            var clipDefs=mi.defaultClipAnimations;
            foreach(var c in clipDefs){c.name=c.name.EndsWith("NaturalWalk")?"Walk":c.name.EndsWith("NaturalJog")?"Run":"Idle";c.loopTime=true;c.loopPose=false;}
            mi.clipAnimations=clipDefs;mi.SaveAndReimport();
            clipMap=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>c.name is "Walk" or "Run" or "Idle").ToDictionary(c=>c.name);
            Check(clipMap.Count==3,"native motions missing");
            var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));model.name=claire?"MPFB_Claire":"MPFB_Ethan";
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var body=skins.Single(s=>s.name=="Base_MpfbClothedBody");Check(skins.SelectMany(r=>r.bones).Distinct().Count()>=50,"native GameEngine rig missing bones");
            foreach(var s in skins){var mats=s.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=ResolveMaterial(mats[i].name);s.sharedMaterials=mats;}
            var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
            animator.runtimeAnimatorController=BuildController(clipMap);animator.applyRootMotion=false;
            // Generic animation is kept for identical comparison; build and validate separate Unity human avatar.
            var avatar=BuildAvatar(model);valid=avatar!=null&&avatar.isValid;human=avatar!=null&&avatar.isHuman;
            if(avatar!=null)
            {
                string av=Root+"/Models/MPFB_GameEngine_Humanoid"+(Root.EndsWith("TFART26")?(claire?"_Claire":"_Ethan"):"")+".asset";
                if(AssetDatabase.LoadAssetAtPath<Avatar>(av)!=null)AssetDatabase.DeleteAsset(av);
                avatar.name="MPFB GameEngine Humanoid";AssetDatabase.CreateAsset(avatar,av);
            }
            foreach(var group in skins.Where(s=>!s.name.StartsWith("Face_")).GroupBy(s=>s.name.Split('_')[0]))
            {
                var pieces=group.ToArray();if(pieces.Length<2)continue;
                var merged=MergeSkin(model,pieces,group.Key,ref bindError);
                foreach(var clip in clipMap.Values)
                {
                    clip.SampleAnimation(model,clip.length*.31f);var baked=new Mesh();merged.BakeMesh(baked);var vs=baked.vertices;int off=0;
                    foreach(var p in pieces){var tmp=new Mesh();p.BakeMesh(tmp);var matrix=merged.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;foreach(var v in tmp.vertices)animationError=Mathf.Max(animationError,(matrix.MultiplyPoint3x4(v)-vs[off++]).magnitude);UnityEngine.Object.DestroyImmediate(tmp);}
                    UnityEngine.Object.DestroyImmediate(baked);
                }
                foreach(var p in pieces)UnityEngine.Object.DestroyImmediate(p);
            }
            model.AddComponent<ArtEquipmentPreview>().Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);
            var face=model.AddComponent<FaceAccessoryPreview>();face.Configure(false);Check(face.Apply(FaceAccessoryPreview.Style.Hood),"hood");
            Check(model.GetComponent<ArtEquipmentPreview>().ApplyEquipment("visual.armor.reinforced",null),"armor");
            clipMap["Idle"].SampleAnimation(model,0);
            var prefab=PrefabUtility.SaveAsPrefabAsset(model,Root+"/Models/"+(claire?"MPFB_Claire.prefab":"MPFB_Ethan.prefab"));UnityEngine.Object.DestroyImmediate(model);return prefab;
        }
        static AnimatorController BuildController(Dictionary<string,AnimationClip> clips)
        {
            var p=Root+"/Models/MPFB_Comparison"+(Root.EndsWith("TFART26")?(claire?"_Claire":"_Ethan"):"")+".controller";if(AssetDatabase.LoadAssetAtPath<AnimatorController>(p)!=null)AssetDatabase.DeleteAsset(p);
            var c=AnimatorController.CreateAnimatorControllerAtPath(p);c.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var state=c.CreateBlendTreeInController("Locomotion",out var tree);tree.blendType=BlendTreeType.Simple1D;tree.blendParameter="Speed";tree.useAutomaticThresholds=false;
            tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],1);tree.AddChild(clips["Run"],2);c.layers[0].stateMachine.defaultState=state;return c;
        }
        static Avatar BuildAvatar(GameObject model)
        {
            var names=new Dictionary<string,string>{{"Hips","pelvis"},{"Spine","spine_01"},{"Chest","spine_02"},{"UpperChest","spine_03"},{"Neck","neck_01"},{"Head","head"}};
            foreach(var (side,suffix) in new[]{("Left","l"),("Right","r")})
            {
                foreach(var (h,b) in new[]{("Shoulder","clavicle"),("UpperArm","upperarm"),("LowerArm","lowerarm"),("Hand","hand"),("UpperLeg","thigh"),("LowerLeg","calf"),("Foot","foot"),("Toes","ball")})names[side+h]=b+"_"+suffix;
                foreach(var (f,b) in new[]{("Thumb","thumb"),("Index","index"),("Middle","middle"),("Ring","ring"),("Little","pinky")})
                    for(int n=0;n<3;n++)names[side+f+new[]{"Proximal","Intermediate","Distal"}[n]]=b+"_0"+(n+1)+"_"+suffix;
            }
            var desc=new HumanDescription{human=names.Select(x=>new HumanBone{humanName=x.Key,boneName=x.Value,limit=new HumanLimit{useDefaultValues=true}}).ToArray(),skeleton=model.GetComponentsInChildren<Transform>(true).Select(x=>new SkeletonBone{name=x.name,position=x.localPosition,rotation=x.localRotation,scale=x.localScale}).ToArray(),upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.05f,legStretch=.05f,feetSpacing=0,hasTranslationDoF=false};
            var a=AvatarBuilder.BuildHumanAvatar(model,desc);
            Debug.Log($"TFART17_NATIVE_AVATAR valid={a.isValid} human={a.isHuman}");
            return a;
        }
        static Mesh SaveMesh(Mesh mesh,string name)
        {
            string path=Root+"/Meshes/"+name+".asset";mesh.name=name;var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old!=null){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static SkinnedMeshRenderer MergeSkin(GameObject unit,SkinnedMeshRenderer[] pieces,string group,ref float bindDifference)
        {
            var first=pieces[0];var go=new GameObject(group+"_Combined");go.transform.SetParent(first.transform.parent,false);
            go.transform.localPosition=first.transform.localPosition;go.transform.localRotation=first.transform.localRotation;go.transform.localScale=first.transform.localScale;
            var dest=go.AddComponent<SkinnedMeshRenderer>();
            var bones=new List<Transform>();var binds=new List<Matrix4x4>();var vertices=new List<Vector3>();var normals=new List<Vector3>();var tangents=new List<Vector4>();var uv=new List<Vector2>();var weights=new List<BoneWeight>();
            var materials=new List<Material>();var indices=new List<List<int>>();
            foreach(var src in pieces)
            {
                var mesh=src.sharedMesh;var matrix=dest.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
                var remap=new int[src.bones.Length];
                for(int i=0;i<remap.Length;i++)
                {
                    var bone=src.bones[i];var bind=mesh.bindposes[i]*matrix.inverse;
                    int found=bones.IndexOf(bone);
                    if(found<0){found=bones.Count;bones.Add(bone);binds.Add(bind);}
                    else for(int k=0;k<16;k++)bindDifference=Mathf.Max(bindDifference,Mathf.Abs(binds[found][k]-bind[k]));
                    remap[i]=found;
                }
                int start=vertices.Count;
                foreach(var v in mesh.vertices)vertices.Add(matrix.MultiplyPoint3x4(v));
                foreach(var n in mesh.normals)normals.Add(normalMatrix.MultiplyVector(n).normalized);
                foreach(var t in mesh.tangents){var v=matrix.MultiplyVector(new Vector3(t.x,t.y,t.z)).normalized;tangents.Add(new Vector4(v.x,v.y,v.z,t.w));}
                uv.AddRange(mesh.uv);
                foreach(var w0 in mesh.boneWeights){var w=w0;w.boneIndex0=remap[w0.boneIndex0];w.boneIndex1=remap[w0.boneIndex1];w.boneIndex2=remap[w0.boneIndex2];w.boneIndex3=remap[w0.boneIndex3];weights.Add(w);}
                for(int i=0;i<mesh.subMeshCount;i++)
                {
                    var material=src.sharedMaterials[i];int mi=materials.IndexOf(material);
                    if(mi<0){mi=materials.Count;materials.Add(material);indices.Add(new List<int>());}
                    indices[mi].AddRange(mesh.GetIndices(i).Select(x=>x+start));
                }
            }
            Check(bindDifference<.001f,"incompatible bind pose "+group+" "+bindDifference);
            var merged=new Mesh{indexFormat=IndexFormat.UInt32};merged.SetVertices(vertices);merged.SetNormals(normals);
            if(tangents.Count==vertices.Count)merged.SetTangents(tangents);
            if(uv.Count==vertices.Count)merged.SetUVs(0,uv);
            merged.boneWeights=weights.ToArray();merged.bindposes=binds.ToArray();merged.subMeshCount=indices.Count;
            for(int i=0;i<indices.Count;i++)merged.SetTriangles(indices[i],i);
            merged.RecalculateBounds();
            string tag=unit.name;
            dest.sharedMesh=SaveMesh(merged,tag+"_"+group);dest.sharedMaterials=materials.ToArray();dest.bones=bones.ToArray();dest.rootBone=first.rootBone;
            var bounds=dest.sharedMesh.bounds; foreach(var src in pieces){var m=dest.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;var b=src.localBounds;for(int i=0;i<8;i++)bounds.Encapsulate(m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));} dest.localBounds=bounds;dest.updateWhenOffscreen=first.updateWhenOffscreen;dest.shadowCastingMode=first.shadowCastingMode;dest.receiveShadows=first.receiveShadows;dest.enabled=first.enabled;
            return dest;
        }

        static Mesh Reduce(Mesh src,string tag)
        {
            var bounds=src.bounds;float cell=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)*.044f;
            if(cell<=0||src.vertexCount<100)return src;
            var v=src.vertices;var n=src.normals;var t=src.tangents;var uv=src.uv;var bw=src.boneWeights;
            var positions=new List<Vector3>();var norms=new List<Vector3>();var tangents=new List<Vector4>();var tex=new List<Vector2>();var weights=new List<BoneWeight>();
            var groups=new List<int[]>();
            // Preserve independent material boundaries; coarse grouping only for projected height <24px.
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var map=new Dictionary<(int,int,int,int,int,int,int),int>();var output=new List<int>();var faces=new HashSet<(int,int,int)>();
                int[] old=src.GetTriangles(sub);int[] remap=new int[v.Length];Array.Fill(remap,-1);
                for(int i=0;i<old.Length;i++)
                {
                    int k=old[i];if(remap[k]>=0)continue;
                    var p=(v[k]-bounds.min)/cell;var normal=n[k];var q=uv[k];
                    int direction=(normal.x>0?1:0)|(normal.y>0?2:0)|(normal.z>0?4:0);
                    var key=(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),Mathf.RoundToInt(p.z),bw[k].boneIndex0,direction,Mathf.FloorToInt(q.x*4),Mathf.FloorToInt(q.y*4));
                    if(!map.TryGetValue(key,out int index))
                    {
                        index=positions.Count;map.Add(key,index);positions.Add(v[k]);norms.Add(n[k]);if(t.Length==v.Length)tangents.Add(t[k]);tex.Add(uv[k]);weights.Add(bw[k]);
                    }
                    remap[k]=index;
                }
                for(int i=0;i<old.Length;i+=3)
                {
                    int a=remap[old[i]],b=remap[old[i+1]],c=remap[old[i+2]];
                    if(a==b||b==c||a==c)continue;
                    var sorted=new[]{a,b,c};Array.Sort(sorted);
                    if(!faces.Add((sorted[0],sorted[1],sorted[2])))continue;
                    output.Add(a);output.Add(b);output.Add(c);
                }
                // Never remove an entire cosmetic/material group.
                if(output.Count==0)
                {
                    // Preserve tiny isolated medical patch/material group at full geometry instead of cancelling entire actor LOD.
                    var exact=new Dictionary<int,int>();
                    foreach(int k in old)
                    {
                        if(!exact.TryGetValue(k,out int index))
                        {
                            index=positions.Count;exact.Add(k,index);positions.Add(v[k]);norms.Add(n[k]);if(t.Length==v.Length)tangents.Add(t[k]);tex.Add(uv[k]);weights.Add(bw[k]);
                        }
                        output.Add(index);
                    }
                }
                groups.Add(output.ToArray());
            }
            var mesh=new Mesh{indexFormat=positions.Count<65535?IndexFormat.UInt16:IndexFormat.UInt32};
            mesh.SetVertices(positions);mesh.SetNormals(norms);if(tangents.Count==positions.Count)mesh.SetTangents(tangents);
            mesh.SetUVs(0,tex);mesh.boneWeights=weights.ToArray();mesh.bindposes=src.bindposes;mesh.subMeshCount=groups.Count;
            for(int i=0;i<groups.Count;i++)mesh.SetTriangles(groups[i],i);mesh.bounds=src.bounds;
            int original=src.triangles.Length/3,reduced=mesh.triangles.Length/3;
            // Keep existing geometry if the reduction does not justify the extra asset.
            if(reduced>=original*.85f){UnityEngine.Object.DestroyImmediate(mesh);return src;}
            string name=tag+"_"+src.name+"_Far";var path=Root+"/Meshes/"+name+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);mesh.name=name;
            if(existing!=null){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
            else AssetDatabase.CreateAsset(mesh,path);
            stats.Add(new Stat{name=src.name,nearVerts=src.vertexCount,farVerts=mesh.vertexCount,nearTris=original,farTris=reduced,clusterSize=cell});
            return mesh;
        }

    }
}
