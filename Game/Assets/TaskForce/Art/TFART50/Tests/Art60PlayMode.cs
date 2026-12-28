#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.CompareBodies;
using TaskForce.Art.DistancePreview;

namespace TaskForce.Art.SlicePreview.Tests
{
    public sealed class Art60PlayMode
    {
        sealed class PartState{public Mesh near,far;public Material[] mats;public string[] bones;public bool enabled;}
        sealed class ActorState{public AnimationClip[] clips;public RuntimeAnimatorController controller;public PartState[] parts;public List<Vector3[]> positions=new();public List<Quaternion[]> rotations=new();public List<Vector3[]> baked=new();}
        static AnimationClip[] Clips(GameObject g){var a=g.GetComponent<VisualGaitTransitionPreview>();return new[]{a.Idle,a.Walk,a.Jog};}
        static Transform[] Bones(GameObject g)=>g.GetComponent<DistanceMeshPreview>().Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones;
        static void Sample(GameObject g,ActorState data,bool compare)
        {
            var lod=g.GetComponent<DistanceMeshPreview>();lod.Apply(false);var gait=g.GetComponent<VisualGaitTransitionPreview>();gait.SetManual(true);gait.enabled=false;var bones=Bones(g);var main=lod.Parts.Single(p=>p.renderer.name=="Base_Combined").renderer;var pos=g.transform.position;var rot=g.transform.rotation;var scale=g.transform.localScale;int index=0;float maxBone=0,maxVertex=0;
            foreach(var clip in Clips(g))foreach(float t in new[]{.16f,.51f,.83f}){
                clip.SampleAnimation(g,clip.length*t);g.transform.SetPositionAndRotation(pos,rot);g.transform.localScale=scale;
                var p=bones.Select(b=>b.localPosition).ToArray();var q=bones.Select(b=>b.localRotation).ToArray();var m=new Mesh();main.BakeMesh(m,false);var v=m.vertices;Object.DestroyImmediate(m);
                Assert.IsTrue(v.All(x=>float.IsFinite(x.x)&&float.IsFinite(x.y)&&float.IsFinite(x.z)));
                if(compare){for(int i=0;i<bones.Length;i++){maxBone=Mathf.Max(maxBone,Vector3.Distance(p[i],data.positions[index][i]));Assert.Less(Quaternion.Angle(q[i],data.rotations[index][i]),.001f);}
                    Assert.AreEqual(data.baked[index].Length,v.Length);for(int i=0;i<v.Length;i++)maxVertex=Mathf.Max(maxVertex,Vector3.Distance(v[i],data.baked[index][i]));
                }else{data.positions.Add(p);data.rotations.Add(q);data.baked.Add(v);}index++;
            }
            if(compare){Assert.Less(maxBone,.00001f);Assert.Less(maxVertex,.00001f);Debug.Log(g.name+" ART60 nine matched pose samples max bone position / baked vertex delta "+maxBone+" / "+maxVertex);}
        }
        [UnityTest] public IEnumerator MaterialOnlyFemaleClothPreservesBodiesRigGaitAndLod()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART59/TFART59_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var study=Object.FindFirstObjectByType<Art50Slice>();study.SetManual(true);var old=new Dictionary<string,ActorState>();
            foreach(var g in study.Actors){var lod=g.GetComponent<DistanceMeshPreview>();var animator=g.GetComponentInChildren<Animator>();var d=new ActorState{clips=Clips(g),controller=animator.runtimeAnimatorController,parts=lod.Parts.Select(p=>new PartState{near=p.nearMesh,far=p.farMesh,mats=(Material[])p.renderer.sharedMaterials.Clone(),bones=p.renderer.bones.Select(b=>b.name).ToArray(),enabled=p.renderer.enabled}).ToArray()};old.Add(g.name,d);if(g.name=="Claire26"||g.name=="Raven35")Sample(g,d,false);}
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART60/TFART60_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            study=Object.FindFirstObjectByType<Art50Slice>();study.SetManual(true);Assert.AreEqual(8,study.Actors.Length);
            foreach(var g in study.Actors){var d=old[g.name];var lod=g.GetComponent<DistanceMeshPreview>();Assert.AreSame(d.controller,g.GetComponentInChildren<Animator>().runtimeAnimatorController);CollectionAssert.AreEqual(d.clips,Clips(g));Assert.AreEqual(d.parts.Length,lod.Parts.Length);Assert.AreEqual(53,Bones(g).Length);
                int changes=0;for(int i=0;i<lod.Parts.Length;i++){var p=lod.Parts[i];var prior=d.parts[i];Assert.AreSame(prior.near,p.nearMesh);Assert.AreSame(prior.far,p.farMesh);CollectionAssert.AreEqual(prior.bones,p.renderer.bones.Select(b=>b.name).ToArray());Assert.AreEqual(prior.enabled,p.renderer.enabled);var current=p.renderer.sharedMaterials;Assert.AreEqual(prior.mats.Length,current.Length);
                    for(int j=0;j<current.Length;j++)if(current[j]!=prior.mats[j]){Assert.AreEqual("Art60_"+prior.mats[j].name,current[j].name);Assert.AreEqual(prior.mats[j].GetColor("_BaseColor"),current[j].GetColor("_BaseColor"));Assert.IsNotNull(current[j].GetTexture("_BaseMap"));Assert.IsNotNull(current[j].GetTexture("_BumpMap"));changes++;}
                }
                Assert.AreEqual(g.name=="Claire26"?4:g.name=="Raven35"?6:0,changes);
                if(changes>0){Sample(g,d,true);lod.Apply(true);Assert.IsTrue(lod.Parts.All(p=>p.renderer.sharedMesh==p.farMesh));lod.Apply(false);Assert.IsTrue(lod.Parts.All(p=>p.renderer.sharedMesh==p.nearMesh));}
            }
            var env=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,env.Length);Assert.AreEqual(72483,env.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
        }
    }
}
#endif
