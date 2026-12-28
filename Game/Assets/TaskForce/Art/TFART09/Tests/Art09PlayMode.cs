#if UNITY_EDITOR
using System.Linq;
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
using TaskForce.Art.MotionPreview;
namespace TaskForce.Art.DistancePreview.Tests
{
    public sealed class Art09PlayMode
    {
        [UnityTest]
        public IEnumerator DistanceLodRemainsVisualOnlyWithSameGearAndMotion()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART09/TFART09_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var all=Object.FindObjectsByType<DistanceMeshPreview>(FindObjectsSortMode.None);Assert.AreEqual(11,all.Length);
            foreach(var a in all)
            {
                a.Evaluate(40);Assert.IsFalse(a.IsFar);
                a.Evaluate(23);Assert.IsTrue(a.IsFar);
                a.Evaluate(27);Assert.IsTrue(a.IsFar); // hysteresis
                a.Evaluate(31);Assert.IsFalse(a.IsFar);
                foreach(var p in a.Parts){Assert.AreSame(p.nearMesh,p.renderer.sharedMesh);Assert.AreEqual(p.nearMesh.subMeshCount,p.farMesh.subMeshCount);Assert.AreEqual(p.nearMesh.bindposes.Length,p.farMesh.bindposes.Length);}
            }
            var operatorUnit=all.First(a=>!a.GetComponent<VignetteActor>().Infected);
            var eq=operatorUnit.GetComponent<ArtEquipmentPreview>();var face=operatorUnit.GetComponent<FaceAccessoryPreview>();
            operatorUnit.Evaluate(10);
            Assert.IsTrue(eq.ApplyEquipment("visual.armor.light","visual.held.amber"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));
            Assert.AreEqual(1,face.ActiveParts);Assert.Greater(eq.VisibleParts("Light"),0);
            Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.AreEqual(0,eq.VisibleParts("Light"));Assert.AreEqual(1,face.ActiveParts);
            var skin=operatorUnit.Parts.First(p=>p.nearMesh!=p.farMesh);Assert.Less(skin.farMesh.vertexCount,skin.nearMesh.vertexCount);
            var clip=operatorUnit.GetComponent<Animator>().runtimeAnimatorController.animationClips.First(c=>c.name=="Walk"); clip.SampleAnimation(operatorUnit.gameObject,0); var start=new Mesh();skin.renderer.BakeMesh(start);clip.SampleAnimation(operatorUnit.gameObject,.31f);
            var end=new Mesh();skin.renderer.BakeMesh(end);
            Assert.IsTrue(start.vertices.Zip(end.vertices,(a,b)=>(a-b).sqrMagnitude).Any(x=>x>0.00000001f));
            Object.Destroy(start);Object.Destroy(end);
            operatorUnit.SetAllowed(false);Assert.IsFalse(operatorUnit.IsFar);Assert.AreSame(skin.nearMesh,skin.renderer.sharedMesh);
            yield return new WaitForSeconds(4.1f);
            foreach(var route in Object.FindObjectsByType<MotionRoutePreview>(FindObjectsSortMode.None).Where(r=>r.Style!=MotionRoutePreview.Gait.Idle)){Assert.IsTrue(route.Stopped);Assert.Greater(route.PlantSamples,3);Assert.Less(route.MaxPlantResidual,.001f);}
        }
    }
}
#endif
