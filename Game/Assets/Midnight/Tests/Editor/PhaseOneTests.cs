using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Midnight.Tests
{
    public class PhaseOneTests
    {
        [Test]
        public void SetupUsesTheWindowsMonoPlayerAndUrp()
        {
            Assert.AreEqual(BuildTarget.StandaloneWindows64, EditorUserBuildSettings.activeBuildTarget);
            Assert.AreEqual(ScriptingImplementation.Mono2x, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone));
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.defaultRenderPipeline);
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace);
            CollectionAssert.AreEqual(new[] { "Assets/Midnight/Scenes/Bootstrap.unity",
                    "Assets/Midnight/Scenes/TestTrack.unity" },
                EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray());
        }

        [TestCase(PhaseOne.Boot)]
        [TestCase(PhaseOne.Track)]
        public void HasOneCameraAndContinuousTestSurface(string sceneName)
        {
            string path = "Assets/Midnight/Scenes/" + sceneName + ".unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var camera = roots.SelectMany(r => r.GetComponentsInChildren<Camera>()).Single();
                Assert.IsTrue(camera.CompareTag("MainCamera"));
                Assert.IsNotNull(camera.GetComponent<PhaseOne>());
                var surface = roots.SelectMany(r => r.GetComponentsInChildren<BoxCollider>()).Single();
                Assert.That(surface.bounds.size.z, Is.EqualTo(200f).Within(.01f));
                Assert.That(surface.bounds.max.y, Is.EqualTo(0f).Within(.01f));
                foreach (var mesh in roots.SelectMany(r => r.GetComponentsInChildren<MeshRenderer>()))
                    Assert.IsNotNull(mesh.sharedMaterial);
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
