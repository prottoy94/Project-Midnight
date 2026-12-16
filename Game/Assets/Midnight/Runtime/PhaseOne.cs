using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Midnight
{
    public sealed class PhaseOne : MonoBehaviour
    {
        public const string Boot = "Bootstrap";
        public const string Track = "TestTrack";
        const int Samples = 180;
        readonly float[] frameTimes = new float[Samples];
        bool atTrack, smoke, switching, failed, trial;
        int count, startFrame;
        static bool returned, enterQuay;
        public static bool OpenAtlas { get; private set; }
        GUIStyle title, detail, action;

        void Awake()
        {
            atTrack = gameObject.scene.name == Track;
            smoke = Array.IndexOf(Environment.GetCommandLineArgs(), "-midnightSmoke") >= 0;
            startFrame = Time.frameCount;
            trial = HandlingLab.TrialCap() != 0;
            if (!smoke)
            {
                if (atTrack)
                {
                    if (!trial && (enterQuay || QuayRace.Check || QuayRace.Journey)) gameObject.AddComponent<QuayRace>();
                    else gameObject.AddComponent<HandlingLab>();
                    enterQuay=false;
                }
                return;
            }
            Application.logMessageReceived += OnLog;
            Debug.Log($"MIDNIGHT scene={gameObject.scene.name} gpu={SystemInfo.graphicsDeviceName} " +
                      $"api={SystemInfo.graphicsDeviceType} size={Screen.width}x{Screen.height}");
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                failed = true;
        }

        void Switch()
        {
            if (switching) return;
            switching = true;
            SceneManager.LoadScene(atTrack ? Boot : Track);
        }

        void Update()
        {
            if (switching) return;
            if (smoke) { SmokeStep(); return; }

            if (trial || QuayRace.Check || QuayRace.Journey)
            {
                if (!atTrack) Switch();
                return;
            }
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            bool back = keys?.escapeKey.wasPressedThisFrame == true ||
                        pad?.buttonEast.wasPressedThisFrame == true;
            if (back && !atTrack) { Application.Quit(); return; }
            if (atTrack)
            {
                if (back) Switch();
                return;
            }
            if (keys?.hKey.wasPressedThisFrame == true || pad?.buttonWest.wasPressedThisFrame == true)
            {
                enterQuay=false;
                Switch();
                return;
            }
            OpenAtlas = keys?.mKey.wasPressedThisFrame == true;
            if (OpenAtlas || keys?.enterKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
            {
                enterQuay=true;
                Switch();
            }
        }

        void SmokeStep()
        {
            int elapsed = Time.frameCount - startFrame;
            if (elapsed < 30) return;
            if (failed || Camera.main == null ||
                !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset) ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                (atTrack && !Physics.Raycast(Vector3.up * 2, Vector3.down, 3)))
            {
                Debug.LogError("MIDNIGHT SMOKE FAILED: check rendering, scene and collision");
                switching = true;
                Application.Quit(2);
                return;
            }
            if (!atTrack)
            {
                if (!returned) { Switch(); return; }
                Debug.Log("MIDNIGHT SMOKE PASS");
                switching = true;
                Application.Quit(0);
                return;
            }

            frameTimes[count++] = Time.unscaledDeltaTime * 1000f;
            if (count < Samples) return;
            Array.Sort(frameTimes);
            Debug.Log($"MIDNIGHT frames={Samples} ms p50={frameTimes[89]:F2} " +
                      $"p95={frameTimes[170]:F2} p99={frameTimes[178]:F2}");
            returned = true;
            Switch();
        }

        void OnGUI()
        {
            if (switching || atTrack || smoke || trial) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold };
                title.normal.textColor = Color.white;
                detail = new GUIStyle(GUI.skin.label) { fontSize = 17 };
                detail.normal.textColor = new Color(.65f, .89f, .97f);
                action = new GUIStyle(GUI.skin.button) { fontSize = 18 };
            }
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var before = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.Label(new Rect(54, 45, 900, 35), "06   /   HARBOUR CROWN     •     WINDOWS x64", detail);
            GUI.Label(new Rect(50, 79, 950, 80), "PROJECT MIDNIGHT", title);
            GUI.Label(new Rect(54, 153, 1040, 40),
                "ENTER   Garage     /     M   City events     /     H   Handling lab     /     ESC   Exit", detail);
            if (GUI.Button(new Rect(54,603,246,54),"Garage   /   Events",action))
            {
                OpenAtlas=false;
                enterQuay=true;
                Switch();
            }
            if (GUI.Button(new Rect(318,603,210,54),"Handling lab",action))
            {
                enterQuay=false;
                Switch();
            }
            if (GUI.Button(new Rect(546,603,210,54),"City events",action))
            {
                enterQuay=true;
                OpenAtlas=true;
                Switch();
            }
            if (GUI.Button(new Rect(774,603,116,54),"Quit",action)) Application.Quit();
            GUI.matrix = before;
        }
    }
}
