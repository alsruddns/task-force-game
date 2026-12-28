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
    public sealed class Art33PlayMode
    {
        [UnityTest]
        public IEnumerator ClassWardrobesReuseApprovedMeshRigAndVisualGait()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART33/TFART33_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var e=GameObject.Find("Ethan26");var baseline=e.GetComponent<DistanceMeshPreview>();baseline.SetAllowed(false);
            var ev=e.GetComponent<VisualGaitTransitionPreview>();ev.SetManual(true);
            foreach(var name in new[]{"Noah33","Alex33"})
            {
                var g=GameObject.Find(name);Assert.IsNotNull(g);var v=g.GetComponent<VisualGaitTransitionPreview>();v.SetManual(true);
                Assert.AreSame(ev.Idle,v.Idle);Assert.AreSame(ev.Walk,v.Walk);Assert.AreSame(ev.Jog,v.Jog);
                var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);Assert.AreEqual(baseline.Parts.Length,lod.Parts.Length);
                foreach(var part in lod.Parts){var reference=baseline.Parts.Single(p=>p.renderer.name==part.renderer.name);Assert.AreSame(reference.nearMesh,part.nearMesh);Assert.AreSame(reference.farMesh,part.farMesh);}
                Assert.AreEqual(53,lod.Parts.Single(p=>p.renderer.name=="Base_Combined").renderer.bones.Length);
                var visible=lod.Parts.Where(p=>p.renderer.enabled).ToArray();Assert.AreEqual(name=="Noah33"?2:3,visible.Length);
                Assert.IsTrue(visible.SelectMany(p=>p.renderer.sharedMaterials).Count(m=>m.name.StartsWith(name.Substring(0,4)+"_"))>=5);
                Assert.LessOrEqual(visible.Sum(p=>p.nearMesh.triangles.Length/3),20426);
                var eq=g.GetComponent<ArtEquipmentPreview>();var face=g.GetComponent<FaceAccessoryPreview>();string original=eq.ArmorId;
                if(name=="Noah33")Assert.IsTrue(string.IsNullOrEmpty(original));else Assert.AreEqual("visual.armor.reinforced",original);
                Assert.IsTrue(eq.ApplyEquipment(null,null));Assert.AreEqual(0,eq.VisibleParts("Heavy"));Assert.AreEqual(0,eq.VisibleParts("Light"));
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.light",null));Assert.AreEqual(1,eq.VisibleParts("Light"));Assert.IsTrue(eq.ApplyEquipment(original,null));face.Apply(FaceAccessoryPreview.Style.Hood);
                lod.SetAllowed(true);lod.Apply(true);foreach(var p in lod.Parts)Assert.AreSame(p.farMesh,p.renderer.sharedMesh);lod.Apply(false);
                var pos=g.transform.position;var rot=g.transform.rotation;v.Initialize();for(int f=0;f<408;f++){v.SetMode(VisualGaitTransitionPreview.Timeline(f/60f));v.Step(1f/60f);}
                Assert.Less(Vector3.Distance(pos,g.transform.position),.00001f);Assert.Less(Quaternion.Angle(rot,g.transform.rotation),.0001f);Assert.AreEqual(53,v.BoneCount);Assert.Less(v.MaxJointStep,30f);
            }
            Debug.Log("TFART33_RUNTIME_PASS both new class designs reuse exact meshes, LOD, clips and transition; no equipment/glue or root change");
        }
    }
}
#endif
