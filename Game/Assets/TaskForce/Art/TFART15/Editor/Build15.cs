using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TaskForce.Art.EnvironmentPreview;
using TaskForce.Art.MotionPreview;
namespace TaskForce.Art.CalmMotion
{
    public static class Build15
    {
        [MenuItem("Task Force/Art/Build TF-ART-15 calm movement")]
        public static void Build()
        {
            var scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART14/TFART14_Preview.unity",OpenSceneMode.Single);
            EditorSceneManager.SaveScene(scene,"Assets/TaskForce/Art/TFART15/TFART15_Preview.unity",true);
            scene=EditorSceneManager.OpenScene("Assets/TaskForce/Art/TFART15/TFART15_Preview.unity",OpenSceneMode.Single);
            var actors=UnityEngine.Object.FindObjectsByType<VignetteActor>(FindObjectsSortMode.None).Where(a=>!a.Infected).OrderBy(a=>a.name).ToArray();
            for(int i=0;i<actors.Length;i++)
            {
                var a=actors[i];var old=a.GetComponent<MotionRoutePreview>();if(old!=null)UnityEngine.Object.DestroyImmediate(old);
                var route=a.gameObject.AddComponent<AmbientMotionPreview>();
                // Two diagnostic movement actors and four staggered quiet gestures. Identical visual scene.
                var style=i==0?AmbientMotionPreview.Route.Stroll:i==1?AmbientMotionPreview.Route.Jog:AmbientMotionPreview.Route.Idle;
                route.Configure(style,i*.62f,i==0?18:-16);
            }
            EditorSceneManager.SaveScene(scene);
            Debug.Log("TFART15_BUILD_PASS "+actors.Length+" human scene actors");
        }
    }
}
