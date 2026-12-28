using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TaskForce.Art.CompareBodies;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.LightingPreview;

namespace TaskForce.Art.SlicePreview
{
    // Read-only art-branch inspection. Opens only explicitly-listed art fixtures; never saves a
    // scene, imports/copies assets, changes production data, or resolves any gameplay bindings.
    public static class Art64CatalogInspection
    {
        [Serializable] sealed class Ref{public string path,guid,localId,name;}
        [Serializable] sealed class Budget{public int bones,renderers,nearTriangles,farTriangles,nearSubmeshes,farSubmeshes,materials;}
        [Serializable] sealed class Binding{public string rendererName;public Ref near,far;public Ref[] standardMaterials,reducedMaterials;}
        [Serializable] sealed class Actor{public string scene,objectName;public bool active;public Ref prefab,controller;public Ref[] nearMeshes,farMeshes,ordinaryClips;public Binding[] bindings;public Budget budget;}
        [Serializable] sealed class Module{public string scene,selector;public Ref[] nearMeshes,farMeshes;public Binding[] bindings;public int renderers,nearTriangles,farTriangles,nearSubmeshes,farSubmeshes,nearMaterials,farMaterials;}
        [Serializable] sealed class Inspection{public string unity;public Actor[] actors;public Module[] modules;}
        static Ref Asset(UnityEngine.Object obj){if(obj==null)return null;var p=AssetDatabase.GetAssetPath(obj);if(string.IsNullOrEmpty(p))return null;AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj,out string guid,out long local);return new Ref{path="Game/"+p,guid=guid,localId=local.ToString(),name=obj.name};}
        static void Open(string art)=>EditorSceneManager.OpenScene("Assets/TaskForce/Art/"+art+"/"+art+"_Preview.unity",OpenSceneMode.Single);
        static Actor InspectActor(string art,string name){
            var lod=UnityEngine.Object.FindObjectsByType<DistanceMeshPreview>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(x=>x.name==name);var g=lod.gameObject;var visible=lod.Parts.Where(p=>p.renderer!=null&&p.renderer.enabled&&p.renderer.gameObject.activeInHierarchy).ToArray();if(visible.Length==0)throw new Exception("No visible skin: "+art+"/"+name);
            var animator=g.GetComponentInChildren<Animator>(true);var gait=g.GetComponent<VisualGaitTransitionPreview>();var clips=gait!=null?new[]{gait.Idle,gait.Walk,gait.Jog}:animator?.runtimeAnimatorController?.animationClips.Where(c=>new[]{"Ambient","Idle","Walk","ContactWalk","Glide","Jog"}.Any(s=>c.name.Equals(s,StringComparison.OrdinalIgnoreCase))).ToArray()??Array.Empty<AnimationClip>();
            var prefabPath=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g);return new Actor{scene=art,objectName=name,active=g.activeInHierarchy,prefab=string.IsNullOrEmpty(prefabPath)?null:Asset(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)),controller=Asset(animator?.runtimeAnimatorController),nearMeshes=visible.Select(p=>Asset(p.nearMesh)).ToArray(),farMeshes=visible.Select(p=>Asset(p.farMesh)).ToArray(),ordinaryClips=clips.Select(Asset).Where(r=>r!=null).ToArray(),bindings=visible.Select(p=>new Binding{rendererName=p.renderer.name,near=Asset(p.nearMesh),far=Asset(p.farMesh),standardMaterials=p.renderer.sharedMaterials.Select(Asset).ToArray(),reducedMaterials=p.renderer.sharedMaterials.Select(Asset).ToArray()}).ToArray(),budget=new Budget{bones=visible.Max(p=>p.renderer.bones.Length),renderers=visible.Length,nearTriangles=visible.Sum(p=>p.nearMesh.triangles.Length/3),farTriangles=visible.Sum(p=>p.farMesh.triangles.Length/3),nearSubmeshes=visible.Sum(p=>p.nearMesh.subMeshCount),farSubmeshes=visible.Sum(p=>p.farMesh.subMeshCount),materials=visible.SelectMany(p=>p.renderer.sharedMaterials).Distinct().Count()}};
        }
        static Module StaticScope(string art,string selector,Mesh[] near,Mesh[] far,Material[][] nmat,Material[][] fmat,string[] names)=>new Module{scene=art,selector=selector,nearMeshes=near.Select(Asset).ToArray(),farMeshes=far.Select(Asset).ToArray(),bindings=Enumerable.Range(0,near.Length).Select(i=>new Binding{rendererName=names[i],near=Asset(near[i]),far=Asset(far[i]),standardMaterials=nmat[i].Select(Asset).ToArray(),reducedMaterials=fmat[i].Select(Asset).ToArray()}).ToArray(),renderers=near.Length,nearTriangles=near.Sum(m=>m.triangles.Length/3),farTriangles=far.Sum(m=>m.triangles.Length/3),nearSubmeshes=near.Sum(m=>m.subMeshCount),farSubmeshes=far.Sum(m=>m.subMeshCount),nearMaterials=nmat.SelectMany(a=>a).Distinct().Count(),farMaterials=fmat.SelectMany(a=>a).Distinct().Count()};
        public static void Inspect(){
            var actors=new List<Actor>();var modules=new List<Module>();
            Open("TFART60");foreach(string name in new[]{"Ethan51","Claire26","Noah33","Alex33","Marcus34","Owen34","Victor35","Raven35"})actors.Add(InspectActor("TFART60",name));
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();var look=UnityEngine.Object.FindFirstObjectByType<Art36LookPreview>();var patches=env.Select(r=>look.Patches.Single(p=>p.renderer==r)).ToArray();var meshes=env.Select(r=>r.GetComponent<MeshFilter>().sharedMesh).ToArray();modules.Add(StaticScope("TFART60","Map01_EnvironmentModules: combined urban/clinic/harbor",meshes,meshes,patches.Select(p=>p.revised).ToArray(),patches.Select(p=>p.original).ToArray(),env.Select(r=>r.name).ToArray()));
            Open("TFART35");actors.Add(InspectActor("TFART35","Logan35"));
            Open("TFART16");foreach(string n in new[]{"Hollow_Runner","Bulwark_Colossus"})actors.Add(InspectActor("TFART16",n));
            Open("TFART29");foreach(string n in new[]{"Mutant_Hound","Hive_Mother_Sculpt"})actors.Add(InspectActor("TFART29",n));
            Open("TFART39");actors.Add(InspectActor("TFART39","Carrier39"));Open("TFART40");actors.Add(InspectActor("TFART40","Wraith40"));
            Open("TFART46");var forest=UnityEngine.Object.FindFirstObjectByType<Art46ForestPreview>();var serialized=new SerializedObject(forest);Material[] Mats(string key){var a=serialized.FindProperty(key);return Enumerable.Range(0,a.arraySize).Select(i=>(Material)a.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();}modules.Add(StaticScope("TFART46","Art46ForestPreview revised Forest46_Near/Far",new[]{forest.NewNear},new[]{forest.NewFar},new[]{Mats("newNearMats")},new[]{Mats("newFarMats")},new[]{forest.Surface.name}));
            Open("TFART63");var warehouse=UnityEngine.Object.FindFirstObjectByType<Art63WarehousePreview>();modules.Add(StaticScope("TFART63","Art63WarehousePreview: five modules",warehouse.Parts.Select(p=>p.near).ToArray(),warehouse.Parts.Select(p=>p.far).ToArray(),warehouse.Parts.Select(p=>p.nearMats).ToArray(),warehouse.Parts.Select(p=>p.farMats).ToArray(),warehouse.Parts.Select(p=>p.filter.name).ToArray()));
            var report=new Inspection{unity=Application.unityVersion,actors=actors.ToArray(),modules=modules.ToArray()};Directory.CreateDirectory("../TestResults");File.WriteAllText("../TestResults/TFART64Inspection.json",JsonUtility.ToJson(report,true));Debug.Log("ART64_READ_ONLY_INSPECTION_PASS actors="+actors.Count+" scopes="+modules.Count);
        }
    }
}
