#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.MotionPreview;
namespace TaskForce.Art.CharacterPolish.Tests
{
    public sealed class Art14PlayMode
    {
        [UnityTest]
        public IEnumerator TailoredGarmentsPreserveModularRigMotionAndDistanceMeshes()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART14/TFART14_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            var ethan=GameObject.Find("Operator_00");var claire=GameObject.Find("Operator_01");
            Assert.Less(claire.transform.localScale.magnitude,ethan.transform.localScale.magnitude);
            foreach(var unit in new[]{ethan,claire})
            {
                var lod=unit.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var controller=unit.GetComponent<Animator>().runtimeAnimatorController;CollectionAssert.IsSubsetOf(new[]{"Idle","Walk","Run","Attack","Hit"},controller.animationClips.Select(c=>c.name).Distinct());
                var basePart=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");Assert.AreEqual(22,basePart.renderer.bones.Length);
                Assert.Less(basePart.farMesh.vertexCount,basePart.nearMesh.vertexCount);
                Assert.IsTrue(basePart.renderer.sharedMaterials.Any(m=>m.name.EndsWith(unit==ethan?"_Olive":"_Slate"))); Assert.IsTrue(basePart.renderer.sharedMaterials.Any(m=>m.name.EndsWith(unit==ethan?"_OlivePants":"_SlatePants"))); Assert.IsTrue(basePart.renderer.sharedMaterials.Any(m=>m.name.EndsWith("_Glove")));
                var eq=unit.GetComponent<ArtEquipmentPreview>();var face=unit.GetComponent<FaceAccessoryPreview>();Assert.AreEqual(4,face.TotalParts);
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.light","visual.held.amber"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));Assert.AreEqual(1,face.ActiveParts);
                Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.AreEqual(0,eq.VisibleParts("Light"));Assert.AreEqual(1,face.ActiveParts);
                lod.SetAllowed(true);lod.Evaluate(12);Assert.IsTrue(lod.IsFar);Assert.AreSame(basePart.farMesh,basePart.renderer.sharedMesh);
                var clip=controller.animationClips.First(c=>c.name=="Walk");clip.SampleAnimation(unit,0);var a=new Mesh();basePart.renderer.BakeMesh(a);clip.SampleAnimation(unit,.31f);var b=new Mesh();basePart.renderer.BakeMesh(b);
                Assert.IsTrue(a.vertices.Zip(b.vertices,(v,w)=>(v-w).sqrMagnitude).Any(x=>x>.00000001f));Object.Destroy(a);Object.Destroy(b);
                lod.SetAllowed(false);Assert.AreSame(basePart.nearMesh,basePart.renderer.sharedMesh);
            }
            var cs=claire.GetComponentsInChildren<SkinnedMeshRenderer>(true);Assert.IsTrue(cs.SelectMany(r=>r.sharedMaterials).Any(m=>m.name=="Claire_MedicalTeal"));
            var rs=GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>();Assert.AreEqual(44,rs.Length);Assert.AreEqual(62800,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            yield return new WaitForSeconds(4.5f);
            var moving=Object.FindObjectsByType<MotionRoutePreview>(FindObjectsSortMode.None).Where(r=>r.Style!=MotionRoutePreview.Gait.Idle);
            foreach(var route in moving){Assert.IsTrue(route.Stopped);Assert.Greater(route.PlantSamples,3);Assert.Less(route.MaxPlantResidual,.001f);}
            Debug.Log("TFART14_RUNTIME Ethan/Claire 22-bone rigs, 5 clips, gear and 4 face variants; LOD mesh and 3 bounded routes valid");
        }
    }
}
#endif
