#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CompareBodies.Tests
{
    public sealed class Art35PlayMode
    {
        [UnityTest]
        public IEnumerator NineClassRosterUsesApprovedFemaleAndMaleBasesWithVisualOnlyMotion()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART35/TFART35_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var roster=new[]{"Ethan26","Claire26","Noah33","Alex33","Marcus34","Owen34","Victor35","Logan35","Raven35"};
            Assert.AreEqual(9,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);foreach(var name in roster)Assert.IsNotNull(GameObject.Find(name));
            foreach(var name in roster.Skip(6))
            {
                bool female=name.StartsWith("Raven");var template=GameObject.Find(female?"Claire26":"Ethan26");var g=GameObject.Find(name);
                var visual=g.GetComponent<VisualGaitTransitionPreview>();var original=template.GetComponent<VisualGaitTransitionPreview>();visual.SetManual(true);original.SetManual(true);
                Assert.AreSame(original.Idle,visual.Idle);Assert.AreSame(original.Walk,visual.Walk);Assert.AreSame(original.Jog,visual.Jog);
                var lod=g.GetComponent<DistanceMeshPreview>();var templateLod=template.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);templateLod.SetAllowed(false);
                var part=lod.Parts.Single(x=>x.renderer.name=="Base_Combined");var prior=templateLod.Parts.Single(x=>x.renderer.name=="Base_Combined");Assert.AreEqual(53,part.renderer.bones.Length);
                foreach(bool far in new[]{false,true})
                {
                    var a=far?prior.farMesh:prior.nearMesh;var b=far?part.farMesh:part.nearMesh;
                    Assert.AreEqual(a.bindposes,b.bindposes);Assert.AreEqual(a.vertices,b.vertices.Take(a.vertexCount).ToArray());Assert.AreEqual(a.boneWeights,b.boneWeights.Take(a.vertexCount).ToArray());Assert.AreEqual(a.uv,b.uv.Take(a.vertexCount).ToArray());
                    int delta=b.triangles.Length/3-a.triangles.Length/3;Assert.Greater(delta,0);Assert.Less(delta,1500);Assert.AreEqual(b.subMeshCount,part.renderer.sharedMaterials.Length);
                }
                foreach(var p in lod.Parts.Where(x=>x!=part)){var r=templateLod.Parts.Single(x=>x.renderer.name==p.renderer.name);if(female&&(p.renderer.name=="Light_Combined"||p.renderer.name=="Heavy_Combined")){Assert.AreEqual(r.nearMesh.vertices,p.nearMesh.vertices);Assert.AreEqual(r.farMesh.vertices,p.farMesh.vertices);Assert.Less(p.nearMesh.triangles.Length,r.nearMesh.triangles.Length);Assert.Less(p.farMesh.triangles.Length,r.farMesh.triangles.Length);}else {Assert.AreSame(r.nearMesh,p.nearMesh);Assert.AreSame(r.farMesh,p.farMesh);}}
                var eq=g.GetComponent<ArtEquipmentPreview>();var face=g.GetComponent<FaceAccessoryPreview>();string shell=eq.ArmorId;Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.IsTrue(eq.ApplyEquipment(shell,null));face.Apply(FaceAccessoryPreview.Style.Hood);
                lod.SetAllowed(true);lod.Apply(true);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);lod.Apply(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                var pos=g.transform.position;var rot=g.transform.rotation;visual.Initialize();for(int f=0;f<408;f++){visual.SetMode(VisualGaitTransitionPreview.Timeline(f/60f));visual.Step(1f/60f);}
                Assert.Less(Vector3.Distance(pos,g.transform.position),.00001f);Assert.Less(Quaternion.Angle(rot,g.transform.rotation),.0001f);Assert.AreEqual(53,visual.BoneCount);Assert.Less(visual.MaxJointStep,30f);
                foreach(var clip in new[]{visual.Idle,visual.Walk,visual.Jog}){clip.SampleAnimation(g,clip.length*.31f);var baked=new Mesh();part.renderer.BakeMesh(baked,false);Assert.AreEqual(part.nearMesh.vertexCount,baked.vertexCount);Assert.IsFalse(baked.vertices.Any(p=>float.IsNaN(p.x)||float.IsInfinity(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.y)||float.IsNaN(p.z)||float.IsInfinity(p.z)));Object.Destroy(baked);}
            }
            Debug.Log("TFART35_RUNTIME_PASS nine roster, original male/female surfaces, bones, weights, UV, LOD, cosmetics and CMU visual transitions unchanged");
        }
    }
}
#endif
