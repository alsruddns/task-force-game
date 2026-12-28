#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TaskForce.Art.LightingPreview;
using TaskForce.Art.DistancePreview;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.Preview;
using TaskForce.Art.FacePreview;
namespace TaskForce.Art.EnvironmentPolish.Tests
{
    public class Art11PlayMode
    {
        // Geometry-only top-down triangle test; no physics or gameplay collider modifications.
        static List<(float height,Vector3 normal)> Surface(MeshRenderer renderer,float x,float z,string material)
        {
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;var result=new List<(float,Vector3)>();
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                if(renderer.sharedMaterials[sub].name!=material)continue;
                int[] ts=mesh.GetTriangles(sub);
                for(int k=0;k<ts.Length;k+=3)
                {
                    var a=renderer.transform.TransformPoint(v[ts[k]]);var b=renderer.transform.TransformPoint(v[ts[k+1]]);var c=renderer.transform.TransformPoint(v[ts[k+2]]);
                    var q=new Vector2(x-a.x,z-a.z);var e=new Vector2(b.x-a.x,b.z-a.z);var f=new Vector2(c.x-a.x,c.z-a.z);
                    float det=e.x*f.y-e.y*f.x;if(Mathf.Abs(det)<.00001f)continue;
                    float u=(q.x*f.y-q.y*f.x)/det,w=(e.x*q.y-e.y*q.x)/det;
                    if(u>=0&&w>=0&&u+w<=1)result.Add((a.y+u*(b.y-a.y)+w*(c.y-a.y),Vector3.Cross(b-a,c-a).normalized));
                }
            }
            return result;
        }
        [UnityTest]
        public IEnumerator ActualSceneRepairsVisibleRoofsRoadAndRetainsPriorArtSystems()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/TaskForce/Art/TFART11/TFART11_Preview.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var env=GameObject.Find("Map01_EnvironmentModules");var rs=env.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(44,rs.Length);Assert.AreEqual(62184,rs.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3));
            foreach(var shelter in new[]{(x:6f,z:16f),(x:-1f,z:17.5f)})
            {
                // Sample both slopes, not just ridge; actual exterior top triangle must face upwards.
                foreach(float offset in new[]{-.95f,.95f})
                {
                    var hits=rs.SelectMany(r=>Surface(r,shelter.x+offset,shelter.z+.27f,"Art11_RoofCanvas")).OrderByDescending(t=>t.height).ToArray();
                    Assert.IsNotEmpty(hits);Assert.Greater(hits[0].height,2.55f);Assert.Greater(hits[0].normal.y,.5f);
                }
            }
            var road=rs.Single(r=>r.name=="Batch_Env_Road");var hit=Surface(road,-12.17f,1.37f,"Real_Asphalt");
            Assert.AreEqual(1,hit.Count);Assert.AreEqual(.004f,hit[0].height,.0005f);Assert.Greater(hit[0].normal.y,.99f);
            var marks=rs.Single(r=>r.name=="Batch_Env_Markings");var paint=Surface(marks,6.23f,.02f,"Art11_FadedPaint");
            Assert.AreEqual(1,paint.Count);Assert.AreEqual(.039f,paint[0].height,.0005f);Assert.Greater(paint[0].normal.y,.99f);
            var lighting=Object.FindFirstObjectByType<ArtLightingPreset>();Assert.IsNotNull(lighting);lighting.Apply(true,false);Assert.IsTrue(lighting.Dusk);lighting.Apply(false,true);Assert.IsTrue(lighting.LowSpec);
            var actors=Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None);Assert.AreEqual(11,actors.Length);var unit=actors.First(a=>!a.Infected);
            var equipment=unit.GetComponent<ArtEquipmentPreview>();var face=unit.GetComponent<FaceAccessoryPreview>();var lod=unit.GetComponent<DistanceMeshPreview>();
            Assert.IsTrue(equipment.ApplyEquipment("visual.armor.reinforced","visual.held.ice"));Assert.IsTrue(face.Apply(FaceAccessoryPreview.Style.Hood));lod.Evaluate(12);Assert.IsTrue(lod.IsFar);Assert.AreEqual(1,face.ActiveParts);lod.SetAllowed(false);Assert.IsFalse(lod.IsFar);
            Debug.Log("TFART11_RUNTIME static=44 triangles=62184 roofs=4 outward surface checks intersectionLayers=1 markSurface=above-road actors=11");
        }
    }
}
#endif
