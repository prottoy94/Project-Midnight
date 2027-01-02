using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Midnight
{
    // Settings are independent of progression and are stored beside the profile.
    [Serializable]
    public sealed class NightOptions
    {
        public const int Gas=0, Brake=1, Left=2, Right=3, Hand=4, Boost=5, Recover=6,
            Restart=7, Pause=8, Free=9, Home=10, Guide=11, Skip=12;
        public static readonly string[] Actions={"Accelerate","Brake / reverse","Steer left","Steer right",
            "Handbrake","Boost","Recover","Restart","Pause","Free drive","Garage","Route guide","Next track"};
        public int version=1;
        public Key[] keys={Key.W,Key.S,Key.A,Key.D,Key.Space,Key.LeftShift,Key.R,Key.T,Key.P,Key.F,Key.G,Key.F3,Key.N};
        public bool high=true, north, steady, still, shapes=true, steerHelp, brakeHelp, swapPad, contrast;
        public int hud=1, music=5, engines=7, effects=6, ui=6;
        // Weather 0 changes by itself. The others keep one kind, in the order of Sky.
        public static readonly string[] Weathers={"Changing","Dry","Wet streets","Rain","Heavy rain","Mist"};
        public int weather;
        // Zero keeps the original night for settings written before time of day existed.
        public const int Cycle=7, Manual=8;
        public static readonly string[] Times={"Night","Sunrise","Morning","Day","Golden hour","Sunset","Twilight","Cycle","Manual"};
        public static readonly string[] Volumes={"Auto","Full","Soft","Off"};
        public int timeOfDay, volumetrics;
        public int manualMinute=12*60;
        [NonSerialized] internal float cycleHour=6.4f;
        internal int Samples=>volumetrics==3?0:volumetrics==2 || volumetrics==0 && !high?8:20;
        public bool mild;
        // Motion blur. 0 full, 1 soft, 2 off, so that older settings files get it.
        public int sharp;
        public float Shutter=>!high || sharp==2?0:sharp==1?SpeedBlur.Soft:SpeedBlur.Full;
        // Traffic in free drive, in the order of CityTraffic.Levels. 0 is the normal amount.
        public int traffic;
        // High takes about 9 ms a picture. On a fast screen that falls between two refreshes, so pictures
        // would arrive after 7 ms, then 14, then 17. Waiting for every second refresh keeps them even.
        public bool loose;
        internal static int Beat(double refresh,bool high,bool loose)=>!high || loose?1:Mathf.Clamp((int)(refresh/59),1,4);
        public static string Name(Sky sky)=>Weathers[1+(int)sky];
        public static NightOptions Current { get; private set; }=new NightOptions();
        public static string Notice { get; private set; }="";
        public static string Folder
        {
            get
            {
                var folder=Path.GetDirectoryName(Application.dataPath);
                if(Application.isEditor) folder=Path.GetFullPath(Path.Combine(folder,"../LocalOnly/QA"));
                else if(Directory.GetParent(folder)?.Name=="Builds")
                    folder=Path.GetFullPath(Path.Combine(folder,"../../QA"));
                return Path.Combine(folder,"PlayerData");
            }
        }
        public static bool Press(Keyboard k,int index)=>k!=null && k[Current.keys[index]].wasPressedThisFrame;
        public static bool Held(Keyboard k,int index)=>k!=null && k[Current.keys[index]].isPressed;
        // Set while the player uses a controller, so prompts show pad buttons.
        internal static bool PadShown;
        static readonly System.Collections.Generic.Dictionary<Key,string> labels=new System.Collections.Generic.Dictionary<Key,string>();
        public static string KeyName(int index)
        {
            var key=Current.keys[index];
            if(labels.TryGetValue(key,out var name)) return name;
            // LeftShift reads as Left Shift, and Digit1 as 1.
            string raw=key.ToString();
            if(raw.StartsWith("Digit")) raw=raw.Substring(5);
            var text=new System.Text.StringBuilder();
            for(int i=0;i<raw.Length;i++)
            {
                if(i>0 && char.IsUpper(raw[i]) && char.IsLower(raw[i-1])) text.Append(' ');
                text.Append(raw[i]);
            }
            return labels[key]=text.ToString();
        }
        public static bool Allowed(Key key)=>(int)key>0 && (int)key<=(int)Key.OEM5 &&
            key!=Key.Enter && key!=Key.Escape && key!=Key.Tab && key!=Key.UpArrow &&
            key!=Key.DownArrow && key!=Key.LeftArrow && key!=Key.RightArrow &&
            key!=Key.LeftMeta && key!=Key.RightMeta && key!=Key.PrintScreen;
        public bool Rebind(int index,Key key)
        {
            if(!Allowed(key) || (uint)index>=keys.Length) return false;
            int old=Array.IndexOf(keys,key);
            if(old>=0) keys[old]=keys[index];
            keys[index]=key;
            return true;
        }
        public static NightOptions Parse(string json)
        {
            if(string.IsNullOrEmpty(json)) return null;
            NightOptions x;
            try { x=JsonUtility.FromJson<NightOptions>(json); }
            catch(ArgumentException) {return null;}
            if(x==null || x.version!=1 || x.keys==null || x.keys.Length!=Actions.Length ||
                (uint)x.hud>2 || (uint)x.music>10 || (uint)x.engines>10 || (uint)x.effects>10 || (uint)x.ui>10 ||
                (uint)x.weather>=Weathers.Length || (uint)x.sharp>2 ||
                (uint)x.timeOfDay>=Times.Length || (uint)x.manualMinute>=1440 || (uint)x.volumetrics>=Volumes.Length ||
                (uint)x.traffic>=CityTraffic.Levels.Length) return null;
            for(int i=0;i<x.keys.Length;i++)
                if(!Allowed(x.keys[i]) || Array.IndexOf(x.keys,x.keys[i])!=i) return null;
            return x;
        }
        static string SettingsFile=>Path.Combine(Folder,"preferences.json");
        public static void StartSession(bool isolated)
        {
            float hour=Current.cycleHour;
            Current=new NightOptions();
            Notice="";
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(isolated && Curtain.TracingLow) Current.high=false;
#endif
            if(isolated) return;
            Current.timeOfDay=3;
            try
            {
                var files=new ProfileFiles();
                var raw=files.Get(SettingsFile);
                var prefs=Parse(raw);
                if(prefs==null && raw!=null) Notice="Settings reset. Check preferences.json";
                Current=prefs??Parse(files.Get(SettingsFile+".bak"))??Current;
            }
            catch(Exception) {Notice="Using default preferences";}
            Current.cycleHour=hour;
        }
        public static void Save()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(Sign.Probing) return;
#endif
            try
            {
                var f=new ProfileFiles();
                string path=SettingsFile;
                string data=JsonUtility.ToJson(Current,true);
                f.Write(path+".new",data);
                if(Parse(f.Get(path+".new"))==null) throw new IOException();
                f.Swap(path+".new",path,path+".bak");
                Notice="Settings saved";
            }
            catch(Exception) { Notice="Could not save settings. Check folder access."; }
        }
        internal void Apply(QuayStreets streets, Camera view)
        {
            streets.Detail(high);
            streets.Lighting(view,high,still);
            view.farClipPlane=high?1650:780;
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale=high?1:.75f;
                urp.shadowDistance=high?150:100;
            }
            Shader.SetGlobalFloat("_MidnightStill",still?1:0);
            // Checks that measure without a frame cap have set this to 0, which stays.
            if(QualitySettings.vSyncCount>0)
                QualitySettings.vSyncCount=Beat(Screen.currentResolution.refreshRateRatio.value,high,loose);
        }
    }
}
