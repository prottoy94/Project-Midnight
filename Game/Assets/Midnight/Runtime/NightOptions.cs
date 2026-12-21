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
        public bool high=true, north, steady, still, shapes=true, steerHelp, brakeHelp, swapPad;
        public int hud=1, music=5, engines=7, effects=6, ui=6;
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
        public static string KeyName(int index)=>Current.keys[index].ToString().ToUpperInvariant();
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
                (uint)x.hud>2 || (uint)x.music>10 || (uint)x.engines>10 || (uint)x.effects>10 || (uint)x.ui>10) return null;
            for(int i=0;i<x.keys.Length;i++)
                if(!Allowed(x.keys[i]) || Array.IndexOf(x.keys,x.keys[i])!=i) return null;
            return x;
        }
        static string SettingsFile=>Path.Combine(Folder,"preferences.json");
        public static void StartSession(bool isolated)
        {
            Current=new NightOptions();
            Notice="";
            if(isolated) return;
            try
            {
                var files=new ProfileFiles();
                var raw=files.Get(SettingsFile);
                var prefs=Parse(raw);
                if(prefs==null && raw!=null) Notice="Settings reset. Check preferences.json";
                Current=prefs??Parse(files.Get(SettingsFile+".bak"))??Current;
            }
            catch(Exception) {Notice="Using default preferences";}
        }
        public static void Save()
        {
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
                urp.renderScale=high?1:.75f;
            Shader.SetGlobalFloat("_MidnightStill",still?1:0);
        }
    }
}
