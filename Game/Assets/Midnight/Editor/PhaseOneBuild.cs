using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Midnight.Editor
{
    public static class PhaseOneBuild
    {
        const string Root = "Assets/Midnight";
        const string Content = Root + "/Content";
        const string Scenes = Root + "/Scenes";
        static readonly string[] ScenePaths =
        {
            Scenes + "/" + PhaseOne.Boot + ".unity",
            Scenes + "/" + PhaseOne.Track + ".unity"
        };

        static T GetOrCreate<T>(string name, Func<T> create) where T : UnityEngine.Object
        {
            string path = Content + "/" + name;
            var found = AssetDatabase.LoadAssetAtPath<T>(path);
            if (found != null) return found;
            if (File.Exists(path)) throw new InvalidDataException("Unexpected asset at " + path);
            var asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        [MenuItem("Midnight/Phase 1/Prepare scenes")]
        public static void Prepare()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (!AssetDatabase.IsValidFolder(Content)) AssetDatabase.CreateFolder(Root, "Content");
            if (!AssetDatabase.IsValidFolder(Scenes)) AssetDatabase.CreateFolder(Root, "Scenes");
            var renderer = GetOrCreate("Forward.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>());
            if (!renderer.postProcessData)
            {
                const string path = "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(path);
                if (!renderer.postProcessData) throw new InvalidDataException("Missing URP post-processing data");
                EditorUtility.SetDirty(renderer);
            }
            var pipeline = GetOrCreate("MidnightURP.asset", () => UniversalRenderPipelineAsset.Create(renderer));
            PrepareHighRenderer(renderer, pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
            for (int i = 0; i < ScenePaths.Length; i++)
                if (!File.Exists(ScenePaths[i])) CreateScene(ScenePaths[i], i == 1);

            if (EditorBuildSettings.scenes.Any(s => !ScenePaths.Contains(s.path)))
                throw new InvalidOperationException("Existing additional scenes detected. Review build list before setup.");
            EditorBuildSettings.scenes = ScenePaths.Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
            if(!AssetDatabase.IsValidFolder(Content+"/Resources")) AssetDatabase.CreateFolder(Content,"Resources");
            GetOrCreate("Resources/HarbourNight.mat", () =>
                new Material(Shader.Find("Midnight/HarbourNight")));
            GetOrCreate("Resources/QuayWet.mat", () =>
            {
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor",new Color(.14f,.17f,.25f));
                mat.SetFloat("_Smoothness",.86f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",new Color(.015f,.022f,.04f));
                return mat;
            });
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePaths[0]);
            Debug.Log("MIDNIGHT PREPARE PASS");
        }

        // Low uses Forward. High uses a second renderer with contact shading, and
        // makes the depth image available before the wet roads draw.
        static void PrepareHighRenderer(UniversalRendererData low, UniversalRenderPipelineAsset pipeline)
        {
            var high = GetOrCreate("ForwardHigh.asset", () => ScriptableObject.CreateInstance<UniversalRendererData>());
            high.postProcessData = low.postProcessData;
            high.copyDepthMode = CopyDepthMode.AfterOpaques;
            // Contact shading draws the depth first. Reuse it, so hidden walls and leaves are never shaded.
            // Low draws it for that reason alone. One hidden wall costs more than all of the depth.
            high.depthPrimingMode = low.depthPrimingMode = DepthPrimingMode.Forced;
            var contact = high.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            if (!contact)
            {
                contact = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                contact.name = "Contact shading";
                AssetDatabase.AddObjectToAsset(contact, high);
                high.rendererFeatures.Add(contact);
                EditorUtility.SetDirty(high);
                AssetDatabase.SaveAssets();
            }
            var settings = new SerializedObject(contact);
            SerializedProperty Setting(string name) => settings.FindProperty("m_Settings." + name)
                ?? throw new InvalidDataException("URP occlusion setting missing: " + name);
            Setting("AOMethod").intValue = 1;      // Interleaved gradient, no extra textures
            Setting("Source").intValue = 0;        // Depth only
            Setting("NormalSamples").intValue = 1; // Medium
            Setting("Samples").intValue = 1;       // Eight
            Setting("AfterOpaque").boolValue = false;
            Setting("Downsample").boolValue = true; // Half size. The shading is soft, so it looks the same and costs less.
            Setting("Intensity").floatValue = 1.9f;
            Setting("Radius").floatValue = .55f;
            Setting("Falloff").floatValue = 140;
            settings.ApplyModifiedPropertiesWithoutUndo();
            // Motion blur follows the depth image, which Low does not keep.
            var blur = high.rendererFeatures.OfType<SpeedBlur>().FirstOrDefault();
            if (!blur)
            {
                blur = ScriptableObject.CreateInstance<SpeedBlur>();
                blur.name = "Speed blur";
                AssetDatabase.AddObjectToAsset(blur, high);
                high.rendererFeatures.Add(blur);
                EditorUtility.SetDirty(high);
                AssetDatabase.SaveAssets();
            }
            var list = new SerializedObject(high);
            var map = list.FindProperty("m_RendererFeatureMap");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(contact, out _, out long id))
                throw new InvalidDataException("Contact shading was not saved");
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(blur, out _, out long second))
                throw new InvalidDataException("Speed blur was not saved");
            map.arraySize = 2;
            map.GetArrayElementAtIndex(0).longValue = id;
            map.GetArrayElementAtIndex(1).longValue = second;
            list.ApplyModifiedPropertiesWithoutUndo();
            var urp = new SerializedObject(pipeline);
            var renderers = urp.FindProperty("m_RendererDataList");
            renderers.arraySize = 2;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = low;
            renderers.GetArrayElementAtIndex(1).objectReferenceValue = high;
            urp.ApplyModifiedPropertiesWithoutUndo();
            pipeline.colorGradingMode = ColorGradingMode.HighDynamicRange;
            EditorUtility.SetDirty(low);
            EditorUtility.SetDirty(high);
            EditorUtility.SetDirty(contact);
            EditorUtility.SetDirty(pipeline);
        }

        static Material Surface(string name, string hex)
        {
            return GetOrCreate(name + ".mat", () =>
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null || !ColorUtility.TryParseHtmlString("#" + hex, out Color colour))
                    throw new InvalidOperationException("Unable to create material " + name);
                var material = new Material(shader);
                material.SetColor("_BaseColor", colour);
                return material;
            });
        }

        static void Block(string name, Vector3 position, Vector3 size, Material material, bool solid = false)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.position = position;
            obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) UnityEngine.Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
        }

        static void CreateScene(string path, bool track)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            view.tag = "MainCamera";
            var camera = view.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.025f,.036f,.091f);
            camera.fieldOfView = 55;
            view.transform.SetPositionAndRotation(track ? new Vector3(0, 2, -85) : new Vector3(4, 1.3f, -86),
                Quaternion.Euler(track ? 7 : 2, track ? 0 : -12, 0));
            view.AddComponent<PhaseOne>();

            var asphalt = Surface("Asphalt", "1A2037");
            var cyan = Surface("Cyan", "40DDEC");
            var pink = Surface("Rose", "FA487E");
            var grey = Surface("Paint", "8995AF");
            Block("Test straight", new Vector3(0,-.1f,0), new Vector3(14,.2f,200), asphalt, true);
            for (int i = -1; i <= 1; i += 2)
            {
                var accent = i < 0 ? cyan : pink;
                Block("Edge line", new Vector3(6.7f*i,.011f,0), new Vector3(.13f,.02f,200), accent);
                for (int z = -90; z <= 90; z += 10)
                {
                    Block("Distance post", new Vector3(7*i,.7f,z), new Vector3(.12f,1.4f,.12f), accent);
                    Block("Lane dash", new Vector3(2.25f*i,.01f,z), new Vector3(.12f,.018f,3), grey);
                }
            }
            if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Cannot save " + path);
        }

        [MenuItem("Midnight/Phase 1/Build Windows x64")]
        public static void Build() => BuildWindows(true);

        [MenuItem("Midnight/Harbour/Build offline preview")]
        public static void Preview() => BuildWindows(false);

        static void BuildWindows(bool development)
        {
            if (!ScenePaths.SequenceEqual(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)))
                throw new InvalidOperationException("Prepare and validate the two setup scenes first.");
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                throw new InvalidOperationException("URP is missing.");
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../LocalOnly/Builds",
                "P1-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
            if (Directory.Exists(dir)) throw new IOException("Build directory already exists.");
            Directory.CreateDirectory(dir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = ScenePaths,
                locationPathName = Path.Combine(dir, "Midnight.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = development ? BuildOptions.Development : BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            Debug.Log("MIDNIGHT BUILD PASS " + report.summary.outputPath);
        }
    }
}
