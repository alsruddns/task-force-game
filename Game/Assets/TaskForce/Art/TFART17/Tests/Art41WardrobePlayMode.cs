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
    public sealed class Art41WardrobePlayMode
    {
        [UnityTest]
        public IEnumerator NineApprovedRigsShareClothingSurfacesAndRestoreOriginalAppearance()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART41/TFART41_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var a=Object.FindObjectsByType<Art41WardrobePreview>(FindObjectsSortMode.None);Assert.AreEqual(9,a.Length);
            Assert.AreEqual(2,a.Select(w=>w.LightCoat.near).Distinct().Count());Assert.AreEqual(2,a.Select(w=>w.PaddedCoat.near).Distinct().Count());Assert.AreEqual(2,a.Select(w=>w.Bag.near).Distinct().Count());
            foreach(var w in a)
            {
                var g=w.gameObject;var lod=g.GetComponent<DistanceMeshPreview>();lod.SetAllowed(false);w.Restore();
                var bones=w.BaseRenderer.bones;Assert.AreEqual(53,bones.Length);Assert.AreSame(w.Original.near,w.BaseRenderer.sharedMesh);
                var gait=g.GetComponent<VisualGaitTransitionPreview>();Assert.IsNotNull(gait.Walk);Assert.IsNotNull(gait.Jog);gait.SetManual(true);
                gait.Walk.SampleAnimation(g,gait.Walk.length*.35f);var pos=bones.Select(b=>b.localPosition).ToArray();var rot=bones.Select(b=>b.localRotation).ToArray();
                var root=g.transform.position;var initialMaterial=w.BaseRenderer.sharedMaterials;
                Assert.IsTrue(w.Apply(Art41WardrobePreview.Light,Art41WardrobePreview.Hood,false));Assert.AreSame(w.WithoutCoat.near,w.BaseRenderer.sharedMesh);Assert.AreSame(w.LightCoat.near,w.CoatRenderer.sharedMesh);Assert.IsTrue(w.CoatRenderer.enabled);Assert.IsFalse(w.BagRenderer.enabled);
                Assert.IsNull(g.GetComponent<ArtEquipmentPreview>().ArmorId);Assert.Greater(w.WithoutCoat.near.triangles.Length,0);Assert.Less(w.WithoutCoat.near.triangles.Length,w.Original.near.triangles.Length);
                Assert.IsTrue(w.Apply(Art41WardrobePreview.Padded,Art41WardrobePreview.Cap,true));Assert.AreSame(w.PaddedCoat.near,w.CoatRenderer.sharedMesh);Assert.IsTrue(w.BagRenderer.enabled);Assert.AreEqual(FaceAccessoryPreview.Style.Hood,g.GetComponent<FaceAccessoryPreview>().Current);Assert.IsTrue(w.CapRenderer.enabled);Assert.AreEqual(2,a.Select(x=>x.CapSurface.near).Distinct().Count());
                for(int i=0;i<bones.Length;i++){Assert.AreEqual(pos[i],bones[i].localPosition);Assert.Less(Quaternion.Angle(rot[i],bones[i].localRotation),.001f);}Assert.AreEqual(root,g.transform.position);
                lod.SetAllowed(true);lod.Apply(true);Assert.AreSame(w.PaddedCoat.far,w.CoatRenderer.sharedMesh);Assert.AreSame(w.WithoutCoat.far,w.BaseRenderer.sharedMesh);Assert.AreSame(w.Bag.far,w.BagRenderer.sharedMesh);
                Assert.IsTrue(w.Apply(Art41WardrobePreview.Light,Art41WardrobePreview.Hood,true));Assert.AreSame(w.LightCoat.far,w.CoatRenderer.sharedMesh);Assert.IsTrue(w.BagRenderer.enabled);
                lod.SetAllowed(false);Assert.AreSame(w.LightCoat.near,w.CoatRenderer.sharedMesh);
                Assert.IsFalse(w.Apply("unknown-style","unknown-head",false));Assert.AreEqual(Art41WardrobePreview.Basic,w.Selected);Assert.AreSame(w.Original.near,w.BaseRenderer.sharedMesh);Assert.IsFalse(w.CoatRenderer.enabled);Assert.IsFalse(w.BagRenderer.enabled);CollectionAssert.AreEqual(initialMaterial,w.BaseRenderer.sharedMaterials);
                Assert.AreEqual(53,w.CoatRenderer.bones.Length);Assert.AreEqual(53,w.BagRenderer.bones.Length);Assert.AreEqual(0,w.CoatRenderer.GetComponentsInChildren<Collider>(true).Length);
            }
            Assert.AreEqual(9,Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Length);Debug.Log("TFART41_RUNTIME_PASS all nine native rigs, 2 shared cloth pairs by body, independent head and satchel, reversible basic appearance, unknown fallback, LOD, exact unchanged sampled pose");
        }
    }
}
#endif
