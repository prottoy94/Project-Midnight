using UnityEngine;
using Unity.Jobs;
using UnityEngine.Experimental.Rendering;

namespace Midnight
{
    // The picture shown while the city goes up. A tram rides the line on the title screen, stop by stop.
    // The graphics card prepares its surfaces meanwhile. That takes long on the very first start only.
    internal static class Curtain
    {
        static readonly string[] stops={"Quay","Market","Skyway","Chinatown","Harbour"};
        static readonly string[] works={"Laying the streets","Hanging the shop signs","Raising the towers","Lighting the lanterns","Wetting the roads"};
        static float shown;
        static bool home;
        static JobHandle job;
        static GraphicsStateCollection states;
        static bool working;
        static float asked;

        public static float Progress;
        public static bool Up { get; private set; }

        public static void Raise(bool toTitle)
        {
            Up=true;
            home=toTitle;
            Progress=shown=0;
        }
        public static void Lower()=>Up=false;

        // Surfaces of the chosen preset, recorded by -midnightTrace. Without the file everything
        // still works, and the pause comes with the first picture instead.
        public static void Prepare(bool high)
        {
            string name=high?"NightHigh":"NightLow";
            if(working || states && states.name==name) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // A recording must meet every surface itself.
            if(Tracing || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-midnightUnprepared")>=0) return;
#endif
            var list=Resources.Load<GraphicsStateCollection>(name);
            if(!list) return;
            states=list;
            asked=Time.realtimeSinceStartup;
            job=list.WarmUp();
            working=true;
        }
        public static bool Prepared
        {
            get
            {
                if(!working) return true;
                if(!job.IsCompleted) return false;
                job.Complete();
                working=false;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                Debug.Log($"NIGHT SURFACES {states.name} ready={states.completedWarmupCount} of {states.totalGraphicsStateCount} seconds={Time.realtimeSinceStartup-asked:F2}");
#endif
                return true;
            }
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        // -midnightTrace drives through the game and records every surface the graphics card has to prepare.
        // Add -midnightTraceLow for the Low preset. The result belongs in Content/Resources.
        public static readonly bool Tracing=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-midnightTrace")>=0;
        public static readonly bool TracingLow=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-midnightTraceLow")>=0;
        static GraphicsStateCollection record;
        public static void Record()
        {
            if(!Tracing || record) return;
            record=new GraphicsStateCollection();
            record.BeginTrace();
        }
        public static bool Keep(string folder)
        {
            if(!record) return false;
            record.EndTrace();
            string file=System.IO.Path.Combine(folder,(TracingLow?"NightLow":"NightHigh")+".graphicsstate");
            bool saved=record.SaveToFile(file);
            Debug.Log($"NIGHT TRACE {file} saved={saved} variants={record.variantCount} states={record.totalGraphicsStateCount}");
            return saved;
        }
        public static System.Collections.IEnumerator Photograph(string file)
        {
            yield return new WaitForEndOfFrame();
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            image.Apply();
            System.IO.File.WriteAllBytes(file,ImageConversion.EncodeToPNG(image));
            Object.Destroy(image);
        }
#endif

        public static void Draw()
        {
            Sign.Begin();
            try { Picture(); } finally { Sign.End(); }
        }

        static void Picture()
        {
            bool calm=NightOptions.Current.still || Sign.Instant;
            shown=calm?Progress:Mathf.MoveTowards(shown,Progress,Time.unscaledDeltaTime*.9f);
            Sign.Box(-1200,-800,3680,2320,0,Sign.Night);
            Sign.Text(640,212,"Project",30,Sign.White,0,5);
            // Every letter is a tube. More of them are lit as the work goes on.
            const string word="Midnight";
            const float size=128;
            var tube=new Color32(255,106,136,255);
            float x=640-SignFont.Measure(word,4.4f)*size*.005f;
            for(int i=0;i<word.Length;i++)
            {
                string letter=word.Substring(i,1);
                float on=Mathf.Clamp01(shown*word.Length*1.25f-i);
                Sign.Text(x,290,letter,size,Sign.Fade(Sign.White,.16f),-1,4.2f);
                if(on>0)
                {
                    Sign.Text(x,290,letter,size,Sign.Fade(tube,.62f*on),-1,4.2f,1);
                    Sign.Text(x,290,letter,size,Sign.Fade(tube,on),-1,4.4f);
                    Sign.Text(x,290,letter,size,Sign.Fade(new Color32(255,236,232,255),on),-1,2.1f);
                }
                x+=SignFont.Measure(letter,4.4f)*size*.01f;
            }
            const float left=290,width=700,line=424;
            Sign.Line(left,line,left+width,line,8,Sign.Fade(Sign.Lines[1],.28f));
            if(shown>.002f) Sign.Line(left,line,left+width*shown,line,8,Sign.Lines[1]);
            for(int i=0;i<stops.Length;i++)
            {
                float at=i/(stops.Length-1f);
                bool passed=shown>=at-.004f;
                Sign.Disc(left+width*at,line,11,passed?Sign.White:Sign.Enamel,passed?Sign.Ink:Sign.Mist,2);
                Sign.Text(left+width*at,line+34,stops[i],18,passed?Sign.White:Sign.Mist,0);
            }
            Sign.Disc(left+width*shown,line,6.5f,Sign.Alert);
            bool waiting=working && Progress>=.99f;
            string text=waiting?"Preparing the graphics card":home?"Back to the title":works[Mathf.Min(works.Length-1,(int)(Progress*works.Length))];
            Sign.Text(640,528,text,23,Sign.White,0);
            if(waiting && Time.realtimeSinceStartup-asked>3)
                Sign.Text(640,562,"This is only slow the first time on this PC.",18,Sign.Mist,0);
        }
    }
}
