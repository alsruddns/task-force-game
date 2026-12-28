#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.CompareBodies.Tests
{
    public sealed class Art34PlayMode
    {
        [UnityTest]
        public IEnumerator TailoredClassVariantsKeepOriginalSurfaceAndRig()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART34/TFART34_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var original=GameObject.Find("Ethan26");var baseLod=original.GetComponent<DistanceMeshPreview>();baseLod.SetAllowed(false);var originalVisual=original.GetComponent<VisualGaitTransitionPreview>();originalVisual.SetManual(true);
            var basePart=baseLod.Parts.Single(p=>p.renderer.name=="Base_Combined");
            foreach(var name in new[]{"Marcus34","Owen34"})
            {
                var g=GameObject.Find(name);Assert.IsNotNull(g);var visual=g.GetComponent<VisualGaitTransitionPreview>();visual.SetManual(true);
                Assert.AreSame(originalVisual.Idle,visual.Idle);Assert.AreSame(originalVisual.Walk,visual.Walk);Assert.AreSame(originalVisual.Jog,visual.Jog);
                var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);Assert.AreEqual(baseLod.Parts.Length,lod.Parts.Length);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");Assert.AreEqual(53,part.renderer.bones.Length);
                foreach(var p in lod.Parts.Where(x=>x!=part)){var r=baseLod.Parts.Single(x=>x.renderer.name==p.renderer.name);Assert.AreSame(r.nearMesh,p.nearMesh);Assert.AreSame(r.farMesh,p.farMesh);}
                foreach(bool far in new[]{false,true})
                {
                    var a=far?basePart.farMesh:basePart.nearMesh;var b=far?part.farMesh:part.nearMesh;
                    Assert.AreEqual(a.bindposes,b.bindposes);Assert.AreEqual(a.vertices,b.vertices.Take(a.vertexCount).ToArray());Assert.AreEqual(a.boneWeights,b.boneWeights.Take(a.vertexCount).ToArray());Assert.AreEqual(a.uv,b.uv.Take(a.vertexCount).ToArray());
                    int added=b.triangles.Length/3-a.triangles.Length/3;Assert.Greater(added,name=="Marcus34"?0:far?88:176);Assert.Less(added,1000);Assert.AreEqual(b.subMeshCount,part.renderer.sharedMaterials.Length);
                }
                var eq=g.GetComponent<ArtEquipmentPreview>();var face=g.GetComponent<FaceAccessoryPreview>();string shell=eq.ArmorId;Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.IsTrue(eq.ApplyEquipment(shell,null));face.Apply(FaceAccessoryPreview.Style.Hood);
                lod.SetAllowed(true);lod.Apply(true);Assert.AreSame(part.farMesh,part.renderer.sharedMesh);lod.Apply(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                var pos=g.transform.position;var rot=g.transform.rotation;visual.Initialize();
                for(int f=0;f<408;f++){visual.SetMode(VisualGaitTransitionPreview.Timeline(f/60f));visual.Step(1f/60f);}
                Assert.Less(Vector3.Distance(pos,g.transform.position),.00001f);Assert.Less(Quaternion.Angle(rot,g.transform.rotation),.0001f);Assert.AreEqual(53,visual.BoneCount);Assert.Less(visual.MaxJointStep,30f);
                foreach(var clip in new[]{visual.Idle,visual.Walk,visual.Jog}){clip.SampleAnimation(g,clip.length*.31f);var baked=new Mesh();part.renderer.BakeMesh(baked,false);Assert.AreEqual(part.nearMesh.vertexCount,baked.vertexCount);Assert.IsFalse(baked.vertices.Any(p=>float.IsNaN(p.x)||float.IsInfinity(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.y)||float.IsNaN(p.z)||float.IsInfinity(p.z)));Object.Destroy(baked);}
            }
            Debug.Log("TFART34_RUNTIME_PASS exact original base vertices, weights, UVs, bind poses; original CMU clips and ART32 visual transition; both LODs and cosmetic group swaps");
        }
    }
}
#endif
