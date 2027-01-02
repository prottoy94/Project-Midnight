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
        NightMenu menu;
        bool inspecting,loading;
        QuayStreets rising;

        void Awake()
        {
            atTrack = gameObject.scene.name == Track;
            useGUILayout = false;
            smoke = Array.IndexOf(Environment.GetCommandLineArgs(), "-midnightSmoke") >= 0;
            startFrame = Time.frameCount;
            trial = HandlingLab.TrialCap() != 0;
            CityWeather.Rest();
            if(!atTrack && !trial && !QuayRace.Check)
            {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                inspecting=QuayRace.Journey && (Array.IndexOf(Environment.GetCommandLineArgs(),"-midnightLook")>=0 ||
                    Array.IndexOf(Environment.GetCommandLineArgs(),"-midnightScreens")>=0 || Curtain.Tracing);
                Curtain.Record();
#endif
                if(!QuayRace.Journey || inspecting)
                    StartCoroutine(Open(smoke || inspecting));
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if(inspecting) StartCoroutine(ReviewTitle());
#endif
            }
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

        // The title city goes up behind the loading picture.
        System.Collections.IEnumerator Open(bool testing)
        {
            loading=true;
            NightMenu.Begin(testing);
            // Exercise both lighting paths in the extracted preview, without
            // reading or writing the driver's preferences.
            if(smoke && !returned) NightOptions.Current.timeOfDay=3;
            if(!Curtain.Up) Curtain.Raise(false);
            var view=GetComponent<Camera>();
            int seen=view.cullingMask;
            view.cullingMask=0;
            yield return null;
            Curtain.Prepare(NightOptions.Current.high);
            rising=new QuayStreets(Resources.Load<Material>("HarbourNight"),true);
            while(!rising.Step(26)) { Curtain.Progress=rising.Progress;yield return null; }
            Curtain.Progress=1;
            while(!Curtain.Prepared) yield return null;
            view.cullingMask=seen;
            menu=new NightMenu(view,Launch,rising,testing);
            rising=null;
            // The first pictures of the street are drawn while the curtain still hangs.
            for(int i=0;i<3;i++) yield return null;
            Curtain.Lower();
            loading=false;
            startFrame=Time.frameCount;
        }

        void OnDestroy()
        {
            Application.logMessageReceived-=OnLog;
            menu?.Dispose();
            rising?.Dispose();
        }

        void Launch(bool city,bool map)
        {
            OpenAtlas=map;
            enterQuay=city;
            Switch();
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        System.Collections.IEnumerator ReviewTitle()
        {
            while(loading || menu==null) yield return null;
            yield return menu.VerifyNavigation();
            var folder=System.IO.Path.GetDirectoryName(Application.consoleLogPath);
            Curtain.Raise(false);
            Curtain.Progress=.62f;
            for(int i=0;i<4;i++) yield return null;
            yield return Curtain.Photograph(System.IO.Path.Combine(folder,"Loading.png"));
            Curtain.Lower();
            foreach(string name in new[]{"Title","TitlePad","Settings","Clock","Bindings","BindingsPad","Guide","Credits","Confirm"})
            {
                menu.Inspect(name);
                yield return new WaitForSecondsRealtime(.3f);
                yield return new WaitForEndOfFrame();
                var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name+".png"),ImageConversion.EncodeToPNG(image));
                Destroy(image);
            }
            inspecting=false;
        }
#endif

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                failed = true;
        }

        internal void Leave()=>Switch();
        void Switch()
        {
            if (switching) return;
            switching = true;
            if(!smoke && (atTrack ? GetComponent<QuayRace>() != null : enterQuay)) Curtain.Raise(atTrack);
            SceneManager.LoadScene(atTrack ? Boot : Track);
        }

        void Update()
        {
            if (switching || loading) return;
            menu?.Animate();
            if(inspecting) return;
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
            if(atTrack)
            {
                if(back && !(TryGetComponent<QuayRace>(out var race) && race.Back())) Switch();
                return;
            }
            menu?.InputStep();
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
                Farewell.Leave(2);
                return;
            }
            if (!atTrack)
            {
                float day=Shader.GetGlobalVector("_HarbourSun").w;
                if(!Mathf.Approximately(day,returned?0:1))
                {
                    Debug.LogError("MIDNIGHT SMOKE FAILED: unexpected sunlight on the title");
                    switching=true;
                    Farewell.Leave(2);
                    return;
                }
                Debug.Log("MIDNIGHT SKY "+(returned?"Night":"Day"));
                if (!returned) { Switch(); return; }
                Debug.Log("MIDNIGHT SMOKE PASS");
                switching = true;
                Farewell.Leave(0);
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
            if(Curtain.Up && !atTrack) Curtain.Draw();
            else if(!switching && !loading) menu?.Draw();
        }
    }
}
