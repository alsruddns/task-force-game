using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TaskForce.Tests.EditMode
{
    public sealed class ProjectBootstrapTests
    {
        [Test]
        public void ProjectUsesUrpAndTextSerialization()
        {
            Assert.That(GraphicsSettings.defaultRenderPipeline, Is.InstanceOf<UniversalRenderPipelineAsset>());
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
        }

        [Test]
        public void PrototypeSoldierDefersNativeAgentActivationUntilRuntime()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TaskForce/Prefabs/PrototypeSoldier.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<NavMeshAgent>().enabled, Is.False);
            Assert.That(prefab.GetComponent<CapsuleCollider>(), Is.Not.Null);
            Assert.That(prefab.transform.Find("VisualModel"), Is.Not.Null);
        }

        [Test]
        public void Phase1SceneStartsTheBuildAndBootstrapRemainsAvailable()
        {
            const string phase1Path = "Assets/TaskForce/Scenes/Phase1Rts.unity";
            const string bootstrapPath = "Assets/TaskForce/Scenes/Bootstrap.unity";
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(phase1Path), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(bootstrapPath), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes[0].enabled, Is.True);
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo(phase1Path));
            Assert.That(System.Array.Exists(EditorBuildSettings.scenes, scene => scene.enabled && scene.path == bootstrapPath), Is.True);
        }
    }
}
