#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.MocapMotion.Tests
{
    public sealed class Art15BPlayMode
    {
        [UnityTest]
        public IEnumerator RetargetedOrdinaryWalkPreservesActualSkinAndLod()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART15B/TFART15B_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);
            var motion=Object.FindObjectsByType<MocapMotionPreview>(FindObjectsSortMode.None).OrderBy(a=>a.name).ToArray();Assert.AreEqual(2,motion.Length);
            foreach(var unit in motion)
            {
                Assert.Greater(unit.WalkClip.length,.95f);Assert.Greater(unit.JogClip.length,.65f);
                var lod=unit.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);
                var part=lod.Parts.Single(p=>p.renderer.name=="Base_Combined");Assert.AreEqual(22,part.renderer.bones.Length);
                var before=part.renderer.bones.Select(b=>b.position).ToArray();
                lod.SetAllowed(true);lod.Evaluate(12);
                Assert.AreSame(part.farMesh,part.renderer.sharedMesh);Assert.Less(before.Zip(part.renderer.bones,(p,b)=>(p-b.position).magnitude).Max(),.00001f);
                var eq=unit.GetComponent<ArtEquipmentPreview>();Assert.IsTrue(eq.ApplyEquipment("visual.armor.reinforced",null));
                Assert.IsTrue(unit.GetComponent<FaceAccessoryPreview>().Apply(FaceAccessoryPreview.Style.Hood));
                var a=new Mesh();var b=new Mesh();part.renderer.BakeMesh(a);
                for(int i=0;i<90;i++)unit.Step(1/60f);
                part.renderer.BakeMesh(b);Assert.IsTrue(a.vertices.Zip(b.vertices,(x,y)=>(x-y).magnitude).Any(x=>x>.01f));Object.Destroy(a);Object.Destroy(b);
                lod.SetAllowed(false);Assert.AreSame(part.nearMesh,part.renderer.sharedMesh);
                for(int i=90;i<480;i++)unit.Step(1f/60);
                Assert.IsTrue(unit.Settled);
                Assert.Greater(unit.Travel,4f);Assert.Less(unit.Travel,11f);
                Assert.Greater(unit.MaxStride,.55f);Assert.Greater(unit.MaxUpperArmSwing,.10f);
                Assert.Greater(unit.MaxElbowFlex,30f);Assert.Less(unit.MaxElbowFlex,110f);
                Assert.Greater(unit.MinHandLateral,unit==motion[0]?.15f:.08f);
                Assert.Greater(unit.MinHandTorso,.22f);
                Assert.Less(unit.MaxBoneDelta,30f);Assert.Less(unit.MaxRootStep,.08f);
                Assert.Greater(unit.ContactSamples,100);Assert.Greater(unit.MinFootGroundOffset,-.07f);
                Debug.Log($"TFART15B {unit.name} travel={unit.Travel:F3} stride={unit.MaxStride:F3} upperArmSwing={unit.MaxUpperArmSwing:F3} elbow={unit.MaxElbowFlex:F2} minHandLateral={unit.MinHandLateral:F3} delta={unit.MaxBoneDelta:F2} contactStep={unit.MaxContactStep:F3}");
            }
            Assert.AreEqual(44,GameObject.Find("Map01_EnvironmentModules").GetComponentsInChildren<MeshRenderer>().Length);
            Debug.Log("TFART15B_RUNTIME_PASS two retargeted ordinary locomotion rigs, skin deformation/LOD/gear and cadence checks");
        }
    }
}
#endif
