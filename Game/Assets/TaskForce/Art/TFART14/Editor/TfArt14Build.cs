using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.MotionPreview;
using TaskForce.Art.DistancePreview;
namespace TaskForce.Art.CharacterPolish
{
    public static class TfArt14Build
    {
        const string Root="Assets/TaskForce/Art/TFART14",Report="../Docs/Art/TFART14";
        static void Check(bool b,string s){if(!b)throw new Exception("TFART14: "+s);}
        [Serializable] class Stat{public string name;public int nearVerts,farVerts,nearTris,farTris;public float clusterSize;}
        static List<Stat> stats=new();
        [Serializable] class Metrics{public int actors,beforeVisibleSkins,afterVisibleSkins,beforeVisibleTriangles,afterVisibleTriangles,beforeFarTriangles,afterFarTriangles,beforeSubmeshes,afterSubmeshes;public float maxBindPoseDifference,maxAnimatedVertexDifference;public string[] appearances;public Stat[] reducedMeshes;}
        static Mesh SaveMesh(Mesh mesh,string name)
        {
            string path=Root+"/Meshes/"+name+".asset";mesh.name=name;var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old!=null){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static void Count(out int near,out int far,out int skins,out int sub)
        {
            var all=UnityEngine.Object.FindObjectsByType<DistanceMeshPreview>(FindObjectsSortMode.None);
            var parts=all.SelectMany(a=>a.Parts).Where(p=>p.renderer.enabled).ToArray();
            near=parts.Sum(p=>p.nearMesh.triangles.Length/3);far=parts.Sum(p=>p.farMesh.triangles.Length/3);skins=parts.Length;sub=parts.Sum(p=>p.nearMesh.subMeshCount);
        }
        [MenuItem("Task Force/Art/Build TF-ART-14 tailored clothing")]
        public static void Build()
        {
            var source=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART13/TFART13_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(source,Root+"/TFART14_Preview.unity",true);
            var scene=EditorSceneManager.OpenScene(Root+"/TFART14_Preview.unity",OpenSceneMode.Single);
            foreach(var guid in AssetDatabase.FindAssets("t:Mesh",new[]{Root+"/Meshes"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid)); foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{Root+"/Materials"}))AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid)); var metrics=new Metrics();Count(out metrics.beforeVisibleTriangles,out metrics.beforeFarTriangles,out metrics.beforeVisibleSkins,out metrics.beforeSubmeshes);
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var ethan=BuildModel("Ethan_Tailored",false,ref metrics.maxBindPoseDifference,ref metrics.maxAnimatedVertexDifference);
            var claire=BuildModel("Claire_Tailored",true,ref metrics.maxBindPoseDifference,ref metrics.maxAnimatedVertexDifference);
            var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);
            var farCache=new Dictionary<Mesh,Mesh>();
            foreach(var oldActor in actors.Where(a=>!a.Infected))
            {
                var old=oldActor.gameObject;bool medic=old.name is "Operator_01" or "Operator_03";
                var equipment=old.GetComponent<ArtEquipmentPreview>();string armor=equipment.ArmorId,held=equipment.HeldId;
                var unit=(GameObject)PrefabUtility.InstantiatePrefab(medic?claire:ethan);
                unit.name=old.name;unit.transform.SetPositionAndRotation(old.transform.position,old.transform.rotation);
                unit.transform.localScale=old.transform.localScale;
                var eq=unit.GetComponent<ArtEquipmentPreview>();eq.ApplyEquipment(armor,held);
                var face=unit.GetComponent<FaceAccessoryPreview>();var style=oldActor.FaceStyle;
                Check(face.Apply(style),"hood missing");
                var a=unit.AddComponent<VignetteActor>();a.Configure(eq,face,armor,held,style,false);
                var route=unit.AddComponent<MotionRoutePreview>();bool run=unit.name=="Operator_04";bool walk=unit.name=="Operator_02";
                route.Configure(run?MotionRoutePreview.Gait.Run:walk?MotionRoutePreview.Gait.Walk:MotionRoutePreview.Gait.Idle,Vector3.left,run?2.25f:1.45f);
                var parts=new List<DistanceMeshPreview.Part>();
                foreach(var s in unit.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh=s.sharedMesh;
                    if(!farCache.TryGetValue(mesh,out var far)){far=Reduce(mesh,medic?"Claire":"Ethan");farCache.Add(mesh,far);}
                    parts.Add(new DistanceMeshPreview.Part{renderer=s,nearMesh=mesh,farMesh=far});
                }
                unit.AddComponent<DistanceMeshPreview>().Configure(parts.ToArray(),cam);
                UnityEngine.Object.DestroyImmediate(old);
            }
            metrics.actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length;
            metrics.appearances=new[]{"Ethan_Tailored","Claire_Tailored"};metrics.reducedMeshes=stats.ToArray();
            Count(out metrics.afterVisibleTriangles,out metrics.afterFarTriangles,out metrics.afterVisibleSkins,out metrics.afterSubmeshes);
            Check(metrics.actors==11 && metrics.afterVisibleSkins==metrics.beforeVisibleSkins,"actor/renderer count changed");
            Check(metrics.afterVisibleTriangles<metrics.beforeVisibleTriangles*1.12f,"triangle budget");
            Check(metrics.afterFarTriangles<metrics.afterVisibleTriangles*.70f,"far geometry budget");
            Check(metrics.maxAnimatedVertexDifference<.01f,"merged animation mismatch "+metrics.maxAnimatedVertexDifference);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(Report+"/unity_geometry_metrics.json",JsonUtility.ToJson(metrics,true));Debug.Log("TFART14_BUILD_PASS "+JsonUtility.ToJson(metrics));
        }
        static GameObject BuildModel(string name,bool medic,ref float bindError,ref float animationError)
        {
            string path=Root+"/Models/"+name+".fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(path);
            mi.animationType=ModelImporterAnimationType.Generic;mi.importAnimation=true;mi.isReadable=true;mi.importCameras=false;mi.importLights=false;mi.SaveAndReimport();
            var labels=new[]{"Idle","Walk","Run","Attack","Hit"};var clips=mi.defaultClipAnimations;
            foreach(var c in clips){c.name=labels.Single(n=>c.name.EndsWith("_"+n));c.loopTime=c.name is "Idle" or "Walk" or "Run";c.loopPose=c.loopTime;}
            mi.clipAnimations=clips;mi.SaveAndReimport();
            var clipMap=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>labels.Contains(c.name)).ToDictionary(c=>c.name);
            Check(clipMap.Count==5,"animation clips missing "+name);
            var model=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));model.name=name;
            var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Check(skins.Single(s=>s.name=="Base_ClothedBody").bones.Length==22,"rig changed");
            foreach(var s in skins){var mats=s.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=ResolveMaterial(mats[i].name,medic);s.sharedMaterials=mats;}
            var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
            animator.runtimeAnimatorController=BuildController(name,clipMap);animator.applyRootMotion=false;
            foreach(var group in skins.Where(s=>!s.name.StartsWith("Face_")).GroupBy(s=>s.name.Split('_')[0]))
            {
                var pieces=group.ToArray();if(pieces.Length<2)continue;
                var result=MergeSkin(model,pieces,group.Key,ref bindError);
                foreach(var clip in clipMap.Values)
                {
                    clip.SampleAnimation(model,clip.length*.31f);var baked=new Mesh();result.BakeMesh(baked);var vs=baked.vertices;int off=0;
                    foreach(var p in pieces)
                    {
                        var m=new Mesh();p.BakeMesh(m);var matrix=result.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;
                        foreach(var v in m.vertices)animationError=Mathf.Max(animationError,(matrix.MultiplyPoint3x4(v)-vs[off++]).magnitude);
                        UnityEngine.Object.DestroyImmediate(m);
                    }
                    UnityEngine.Object.DestroyImmediate(baked);
                }
                Debug.Log($"TFART14_MERGE {name} {group.Key} maxErr={animationError}");foreach(var p in pieces)UnityEngine.Object.DestroyImmediate(p);
            }
            var visual=model.AddComponent<ArtEquipmentPreview>();visual.Configure(AssetDatabase.LoadAssetAtPath<ArtVisualCatalog>("Assets/TaskForce/Art/TFART04/VisualCatalog.asset"),false);
            var face=model.AddComponent<FaceAccessoryPreview>();face.Configure(false);Check(face.Apply(FaceAccessoryPreview.Style.Hood),"face slot");Check(visual.ApplyEquipment("visual.armor.reinforced","visual.held.ice"),"gear slots");
            clipMap["Idle"].SampleAnimation(model,0);
            var prefab=PrefabUtility.SaveAsPrefabAsset(model,Root+"/Models/"+name+".prefab");UnityEngine.Object.DestroyImmediate(model);return prefab;
        }
        static Dictionary<string,Material> materialCache=new();
        static Material ResolveMaterial(string material,bool medic)
        {
            string role=null;
            string sourceName=material;
            if(material=="Tailored_Jacket" || material=="Tailored_Seam"){role=medic?"Slate":"Olive";sourceName="Jacket";}
            else if(material=="Tailored_Trousers"){role=medic?"SlatePants":"OlivePants";sourceName="Trousers";}
            else if(material=="Tailored_Hem"){role="Webbing";sourceName="Trim_Binding";}
            else if(material=="Tailored_HelmetCover"){role="Helmet";sourceName="Jacket";}
            else if(material=="Tailored_Boot"){role="Boot";sourceName="Boots_Gloves";}
            else if(material=="Tailored_Glove"){role="Glove";sourceName="Boots_Gloves";}
            else if(material is "Jacket" or "Trousers" or "Field_Textile" or "Fabric_Wear")role=medic?"Slate":"Olive";
            else if(material is "Dark webbing" or "Seams" or "Trim_Binding" or "RaisedSeam" or "Stitched_Edge" or "Reinforced_Edge")role="Webbing";
            else if(material is "Belt" or "Reinforced_Slate" or "Boots_Gloves")role="Helmet";
            else if(material=="Face_HoodCloth")role="Hood";
            string key=(medic?"Claire_":"Ethan_")+(role??material.Replace(' ','_'));
            if(materialCache.TryGetValue(key,out var cached))return cached;
            if(material.StartsWith("Claire_Medical"))
            {
                var accent=new Material(Shader.Find("Universal Render Pipeline/Lit"));accent.name=material;accent.SetColor("_BaseColor",material.EndsWith("Teal")?new Color(.16f,.38f,.35f):new Color(.65f,.69f,.59f));accent.SetFloat("_Smoothness",.12f);
                var path2=Root+"/Materials/"+material+".mat";var old=AssetDatabase.LoadAssetAtPath<Material>(path2);if(old!=null){old.CopyPropertiesFromMaterial(accent);UnityEngine.Object.DestroyImmediate(accent);accent=old;}else AssetDatabase.CreateAsset(accent,path2);
                materialCache.Add(key,accent);return accent;
            }
            Material original=null;
            foreach(var p in new[]{$"Assets/TaskForce/Art/TFART05/{sourceName}.mat",$"Assets/TaskForce/Art/TFART04/Rifleman_Ethan_{sourceName}.mat",$"Assets/TaskForce/Art/TFART03/Rifleman_Ethan_{sourceName}.mat"})
            {original=AssetDatabase.LoadAssetAtPath<Material>(p);if(original!=null)break;}
            Check(original!=null,"existing material missing "+material);
            if(role==null)return original;
            string path=Root+"/Materials/"+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(original);m.name=key;AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(original);
            string colorPath=Root+"/Textures/"+role+"_Albedo.png",normalPath=Root+"/Textures/"+role+"_Normal.png";
            var normalImporter=(TextureImporter)AssetImporter.GetAtPath(normalPath);
            if(normalImporter.textureType!=TextureImporterType.NormalMap){normalImporter.textureType=TextureImporterType.NormalMap;normalImporter.SaveAndReimport();}
            m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath));m.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));m.EnableKeyword("_NORMALMAP");
            m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",role=="Helmet"?.24f:.13f);m.SetFloat("_BumpScale",.6f);EditorUtility.SetDirty(m);
            materialCache.Add(key,m);return m;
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

        static AnimatorController BuildController(string name,Dictionary<string,AnimationClip> clips)
        {
            string path=$"{Root}/Models/{name}_Motion.controller";
            if(AssetDatabase.LoadAssetAtPath<AnimatorController>(path)!=null)AssetDatabase.DeleteAsset(path);
            var c=AnimatorController.CreateAnimatorControllerAtPath(path);if(c.layers.Length==0)c.AddLayer("Base Layer");
            c.AddParameter("Speed",AnimatorControllerParameterType.Float);
            var locomotion=c.CreateBlendTreeInController("Locomotion",out BlendTree tree);
            tree.blendType=BlendTreeType.Simple1D;tree.blendParameter="Speed";tree.useAutomaticThresholds=false;
            tree.AddChild(clips["Idle"],0);tree.AddChild(clips["Walk"],1);tree.AddChild(clips["Run"],2);
            var machine=c.layers[0].stateMachine;machine.defaultState=locomotion;
            foreach(string k in new[]{"Attack","Hit"})
            {
                string trigger=k+"Visual";c.AddParameter(trigger,AnimatorControllerParameterType.Trigger);
                var state=machine.AddState(k+"Animation");state.motion=clips[k];
                var enter=machine.AddAnyStateTransition(state);enter.hasExitTime=false;enter.duration=.08f;enter.canTransitionToSelf=false;enter.AddCondition(AnimatorConditionMode.If,0,trigger);
                var exit=state.AddTransition(locomotion);exit.hasExitTime=true;exit.exitTime=.95f;exit.duration=.12f;
            }
            EditorUtility.SetDirty(c);AssetDatabase.SaveAssets();return c;
        }

    }
}
