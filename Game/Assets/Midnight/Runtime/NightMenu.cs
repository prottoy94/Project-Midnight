using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Midnight
{
    // A live car and street backdrop. Navigation always keeps a visible keyboard / pad focus.
    internal sealed class NightMenu
    {
        enum Page { Main, Options, Bindings, Guide, Credits, Confirm }
        const int MenuSize=8;
        readonly Action<bool,bool> start;
        readonly QuayStreets streets;
        readonly QuaySound radio;
        readonly Camera view;
        readonly TrainingCar hero;
        readonly TrainingCar[] parked;
        readonly LocalGarage garage;
        readonly Vector3 point,forward;
        Page page;
        DriveConditions conditions;
        int row,restore;
        bool listening,pad;
        string error="";
        static readonly string[] Options={"Graphics","Time of day","Volumetric lighting","Weather","Weather effects","Traffic","Motion blur","Frame pace","HUD scale","Minimap","Steady camera","Reduce flashes",
            "Turn symbols","High contrast","Steering assist","Brake assist","Pad buttons","Music","Engines","Effects","Interface","Buttons and keys","Back"};
        const int SoundRow=17,KeysRow=21,BackRow=22;
        static readonly string[] PadActions={"RT","LT","Stick","Stick","A","RB","Y","X","Start","Select","Up","Right","Left"};
        static NightOptions O=>NightOptions.Current;
        static int routes;
        static int Events=>routes>0?routes:routes=CityBook.Load().events.Length;
        // Reads the settings, so that the loading picture already follows them.
        public static void Begin(bool testing)
        {
            Sign.Instant=testing;
            NightOptions.StartSession(testing);
        }
        public NightMenu(Camera camera,Action<bool,bool> launch,QuayStreets city,bool testing)
        {
            view=camera;
            start=launch;
            streets=city;
            string dir=testing?Path.Combine(Path.GetDirectoryName(Application.consoleLogPath),"FrontProfile"):NightOptions.Folder;
            garage=new LocalGarage(Path.Combine(dir,"garage.pm"));
            view.nearClipPlane=.1f;
            O.Apply(streets,view);
            var link=CityRoads.Between('D','E').Line;
            point=link.Lane(244,-3.2f);
            forward=link.Forward(244);
            hero=new GameObject("Title car").AddComponent<TrainingCar>();
            hero.Create(streets.Kit);
            var data=garage.Data;
            hero.Configure(streets.Kit,data.Active,data.Build(data.Active));
            hero.Crewed=false;
            hero.Place(point+Vector3.up*.55f,Quaternion.LookRotation(-forward));
            hero.Apply(default,true);
            radio=new QuaySound(camera.gameObject);
            parked=new[]{hero};
            Animate();
        }
        internal void Animate()
        {
            var lateral=Vector3.Cross(Vector3.up,forward).normalized;
            float breathe=O.steady?0:Mathf.Sin(Time.unscaledTime*.17f)*.52f;
            view.transform.position=point-forward*5.28f-lateral*(3.6f+breathe)+Vector3.up*1.38f;
            view.transform.LookAt(point+forward*1.1f-lateral*1.39f+Vector3.up*1.12f);
            // The title shows the weather that is set, and a new choice arrives within seconds.
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            CityWeather.Pass(dt);
            streets.Weather.Step(view,CityWeather.Choose(O.weather,null),dt,false,parked,8,preview:conditions);
            streets.Bleed(O.still);
            radio.Weather(streets.Weather.Heard*.7f,streets.Weather.Now.Wet);
            radio.Mix(null,garage.Data.Volume,true);
        }
        int Count=>page==Page.Main?MenuSize:page==Page.Options?Options.Length:
            page==Page.Bindings?NightOptions.Actions.Length+1:page==Page.Confirm?2:1;
        internal void InputStep()=>Read(Keyboard.current,Gamepad.current);
        void Read(Keyboard k,Gamepad g)
        {
            if(g!=null && (g.dpad.ReadValue().sqrMagnitude>0 || g.buttonSouth.wasPressedThisFrame)) pad=true;
            if(k?.anyKey.wasPressedThisFrame==true) pad=false;
            NightOptions.PadShown=pad;
            bool back=k?.escapeKey.wasPressedThisFrame==true || g?.buttonEast.wasPressedThisFrame==true;
            if(conditions!=null)
            {
                if(back) CloseConditions(false);
                else conditions.Read(k,g);
                return;
            }
            if(listening)
            {
                if(back) { listening=false;error="";return; }
                if(k!=null) foreach(var key in k.allKeys) if(key.wasPressedThisFrame)
                {
                    if(O.Rebind(row,key.keyCode)) { listening=false;NightOptions.Save();error=""; }
                    else error="Reserved key. Pick a different key.";
                    break;
                }
                return;
            }
            if(back) {Back();return;}
            if(page==Page.Main)
            {
                if(k?.mKey.wasPressedThisFrame==true) {start(true,true);return;}
                if(k?.hKey.wasPressedThisFrame==true || g?.buttonWest.wasPressedThisFrame==true) {start(false,false);return;}
                if(k?.nKey.wasPressedThisFrame==true || g?.dpad.left.wasPressedThisFrame==true) radio.Next();
            }
            if(k?.downArrowKey.wasPressedThisFrame==true || g?.dpad.down.wasPressedThisFrame==true) Move(1);
            if(k?.upArrowKey.wasPressedThisFrame==true || g?.dpad.up.wasPressedThisFrame==true) Move(-1);
            if(page==Page.Options && row<KeysRow)
            {
                if(k?.leftArrowKey.wasPressedThisFrame==true || g?.dpad.left.wasPressedThisFrame==true) Adjust(-1);
                if(k?.rightArrowKey.wasPressedThisFrame==true || g?.dpad.right.wasPressedThisFrame==true) Adjust(1);
            }
            if(k?.enterKey.wasPressedThisFrame==true || g?.buttonSouth.wasPressedThisFrame==true) Select();
        }

        void Move(int delta) { row=(row+Count+delta)%Count; radio.Signal(); }
        void Back()
        {
            if(page==Page.Main) {Farewell.Leave();return;}
            row=page==Page.Bindings?KeysRow:restore;
            page=page==Page.Bindings?Page.Options:Page.Main;
            error="";
        }
        void Select()
        {
            radio.Signal();
            if(page==Page.Main)
            {
                restore=row;
                switch(row)
                {
                    case 0: start(true,false);return;
                    case 1: start(true,true);return;
                    case 2: page=Page.Options;break;
                    case 3: page=Page.Guide;break;
                    case 4: start(false,false);return;
                    case 5: page=Page.Credits;break;
                    case 6: page=Page.Confirm;break;
                    case 7: Farewell.Leave();return;
                }
                row=0;
            }
            else if(page==Page.Options)
            {
                if(row==1 || row==3) conditions=new DriveConditions(O,null,row==3,CloseConditions);
                else if(row==KeysRow) {page=Page.Bindings;row=0;}
                else if(row==BackRow) Back();
                else Adjust(1);
            }
            else if(page==Page.Bindings && row<NightOptions.Actions.Length) listening=true;
            else if(page==Page.Confirm && row==1)
            {
                if(garage.Commit(new GarageProfile())) start(true,false);
                else error=garage.Notice;
            }
            else Back();
        }
        void CloseConditions(bool apply)
        {
            if(apply) conditions.Apply(streets.Weather);
            conditions=null;
            radio.Signal();
        }
        static readonly int[] Amounts={3,2,0,1};
        void Adjust(int d)
        {
            switch(row)
            {
                case 0: O.high=!O.high;break;
                case 1: O.timeOfDay=(O.timeOfDay+NightOptions.Times.Length+d)%NightOptions.Times.Length;break;
                case 2: O.volumetrics=(O.volumetrics+NightOptions.Volumes.Length+d)%NightOptions.Volumes.Length;break;
                case 3: O.weather=(O.weather+NightOptions.Weathers.Length+d)%NightOptions.Weathers.Length;break;
                case 4: O.mild=!O.mild;break;
                // From off through light and normal to busy.
                case 5: O.traffic=Amounts[(System.Array.IndexOf(Amounts,O.traffic)+4+d)%4];break;
                case 6: O.sharp=(O.sharp+3+d)%3;break;
                case 7: O.loose=!O.loose;break;
                case 8: O.hud=(O.hud+3+d)%3;break;
                case 9: O.north=!O.north;break;
                case 10: O.steady=!O.steady;break;
                case 11: O.still=!O.still;break;
                case 12: O.shapes=!O.shapes;break;
                case 13: O.contrast=!O.contrast;break;
                case 14: O.steerHelp=!O.steerHelp;break;
                case 15: O.brakeHelp=!O.brakeHelp;break;
                case 16: O.swapPad=!O.swapPad;break;
                case 17: O.music=(O.music+11+d)%11;break;
                case 18: O.engines=(O.engines+11+d)%11;break;
                case 19: O.effects=(O.effects+11+d)%11;break;
                case 20: O.ui=(O.ui+11+d)%11;break;
            }
            O.Apply(streets,view);
            NightOptions.Save();
            radio.Signal();
        }
        float Hint(float x,float y,string key,string button,string text,Color32 tone,float size=17)=>
            Sign.Key(x,y,pad?button:key,text,tone,size);

        // One row. True when it was clicked, after it has been selected.
        bool Row(float x,float y,float w,float h,string name,int i,out Color32 value,float size=22)
        {
            if(!listening && Sign.Over(x,y,w,h)) row=i;
            bool hit=Sign.Row(x,y,w,h,row==i,(int)page*100+i,out var text,out value);
            Sign.Text(x+20,y+h*.5f,name,size,text,-1,5.2f);
            return hit && !listening;
        }

        static void Switch(float right,float y,bool on,bool lit)
        {
            var edge=lit?Sign.Ink:Sign.White;
            Sign.Box(right-46,y-11,46,22,11,on?lit?Sign.Ink:Sign.Route:Sign.None,edge,0,1.6f);
            Sign.Disc(on?right-11:right-35,y,6.5f,on?lit?Sign.Lit:Sign.Ink:edge);
        }

        static void Bars(float right,float y,int level,Color32 tone)
        {
            for(int i=0;i<10;i++)
                Sign.Box(right-126+i*13,y-3-i*.9f,8,6+i*1.8f,2,i<level?tone:Sign.Fade(tone,.25f));
        }

        public void Draw()
        {
            Sign.Begin();
            try { Content(); } finally { Sign.End(); }
        }

        // The name of the game in glass tubes that light one after another.
        static void Wordmark(float x,float y,float size)
        {
            const string word="Midnight";
            var tube=new Color32(255,106,136,255);
            for(int i=0;i<word.Length;i++)
            {
                string letter=word.Substring(i,1);
                float t=O.still?10:Sign.Age-.25f-i*.13f;
                float on=t<0?0:t<.05f?.7f:t<.12f?.15f:t<.17f?.8f:t<.22f?.35f:1;
                Sign.Text(x,y,letter,size,Sign.Fade(Sign.White,.20f),-1,4.2f);
                if(on>0)
                {
                    Sign.Text(x,y,letter,size,Sign.Fade(tube,.62f*on),-1,4.2f,1);
                    Sign.Text(x,y,letter,size,Sign.Fade(tube,on),-1,4.4f);
                    Sign.Text(x,y,letter,size,Sign.Fade(new Color32(255,236,232,255),on),-1,2.1f);
                }
                x+=SignFont.Measure(letter,4.4f)*size*.01f;
            }
        }

        void Content()
        {
            if(conditions!=null) { conditions.Draw(pad);return; }
            Sign.Page(100+(int)page);
            if(page==Page.Main) { Title();return; }
            float open=Sign.Rise();
            Sign.Box(-600,-400,2480,1520,0,Sign.Fade(Sign.Night,.55f*open));
            Sign.Alpha=open;
            Sign.Shift(0,(1-open)*24);
            bool ask=page==Page.Confirm;
            Sign.Panel(48,28,ask?800:1184,ask?500:664,18,.96f);
            string heading=page==Page.Options?"Settings":page==Page.Bindings?"Buttons and keys":page==Page.Guide?"How to play":
                page==Page.Credits?"Credits":"New career";
            Sign.Text(84,76,heading,42,Sign.White,-1,5.8f);
            float w=SignFont.Measure(pad?"B":"Esc")*.17f+62;
            Hint((ask?806:1190)-w,76,"Esc","B","Back",Sign.Mist);
            if(page==Page.Options) Settings();
            else if(page==Page.Bindings) Keys();
            else if(page==Page.Guide) Guide();
            else if(page==Page.Credits) Credits();
            else Confirm();
            Sign.Alpha=1;
            Sign.Rest();
        }

        void Title()
        {
            Sign.Shade(-700,-400,1500,1520,Sign.Fade(Sign.Night,.9f),Sign.Fade(Sign.Night,0));
            Sign.Text(70,60,"Project",30,Sign.White,-1,5);
            Wordmark(62,128,122);
            // The phase name rides on its own little line.
            Sign.Line(74,214,424,214,6,Sign.Lines[1]);
            string[] stops={"Quay","Market","Skyway","Chinatown","Harbour"};
            for(int i=0;i<stops.Length;i++) Sign.Disc(74+i*87.5f,214,8,Sign.White,Sign.Ink,1.6f);
            float ride=O.still || O.steady || Sign.Instant?.75f:Mathf.PingPong(Time.unscaledTime*.045f,1);
            Sign.Disc(74+350*ride,214,5,Sign.Alert);
            Sign.Text(446,214,"City Clock",20,Sign.White);
            string[] items={garage.Data.PaidFinishes>0?"Continue":"Start","Quick race","Settings","How to play","Handling lab","Credits","New career","Exit"};
            string[] notes={"Garage",$"{Events} routes","","","Open ground","","",""};
            for(int i=0;i<items.Length;i++)
            {
                float open=Sign.Rise(.05f*i);
                Sign.Alpha=open;
                Sign.Shift((open-1)*50,0);
                bool hit=Row(62,246+i*49,340,43,items[i],i,out var value,23);
                Sign.Text(382,268+i*49,notes[i],17,value,1);
                if(hit) { Sign.Rest();Sign.Alpha=1;Select();return; }
            }
            Sign.Rest();
            Sign.Alpha=1;
            Sign.Slab(62,648,340,36,8,.72f);
            float k=Hint(76,666,"Up Down","D-pad","Choose",Sign.Mist);
            k=Hint(k,666,"Enter","A","Select",Sign.Mist);
            if(garage.Notice!="")
            {
                Sign.Slab(416,648,SignFont.Measure(garage.Notice)*.16f+28,36,8);
                Sign.Text(430,666,garage.Notice,16,Sign.Mist);
            }
            string song=radio.Title;
            float w=SignFont.Measure(song)*.21f+70;
            Sign.Panel(1248-w,612,w,76,14);
            Sign.Text(1248-w+26,636,"On the radio",16,Sign.Mist);
            Sign.Text(1248-w+26,662,song,21,Sign.White);
            Sign.Slab(1248-w-154,632,146,36,8,.72f);
            Hint(1248-w-140,650,"N","Left","Next track",Sign.Mist,16);
        }

        static readonly string[] Help={"High adds road reflections and roadside detail. Low is faster.",
            "Open the clock to set an exact time. Left and Right browse presets. Cycle runs a full day in 24 minutes.",
            "Sunbeams in the haze and headlights in the mist. Auto follows Graphics. Soft takes fewer samples. Off keeps surface shadows.",
            "Open the weather picker to preview a choice. Changing follows the city forecast in free drive and the event weather in races.",
            "Reduced thins the rain, the mist and the spray for a clearer view.",
            "How many cars, taxis and buses share the streets in a free drive. Races close the roads to them.",
            "Streaks the street at speed, as a film camera would. Your car stays sharp. High graphics only.",
            "Even shows every picture for the same time, which looks calmest on fast screens. Fastest shows as many as it can. High graphics only.",
            "Makes the driving display smaller or larger.",
            "Turn the small map with the car, or keep north at the top.",
            "Keeps the camera level and at one distance, and turns it more slowly. The garage turntable stops too.",
            "Steadies the water, softens lighting changes and stops signs from flickering on.",
            "Shows the arrow on direction signs beside the words.",
            "Makes every sign solid with a stronger outline.",
            "Helps you steer on marked routes.","Slows the car before corners in races.",
            "Swaps handbrake and boost on the controller.","The radio, in the garage and on the road.",
            "Your car and the cars near you.","Rain, road spray, tyres and the sound of the city.","Menu chimes and race signals.",
            "See every control and choose your own keys.","Return to the title."};

        void Settings()
        {
            const int pitch=32;
            Sign.Text(86,122,"Picture and driving",18,Sign.Mist);
            Sign.Text(666,122,"Sound",18,Sign.Mist);
            string clock=NightOptions.Times[O.timeOfDay]+"  "+DriveConditions.Clock(Daylight.Hour(O,0));
            string[] choices={O.high?"High":"Low",clock,NightOptions.Volumes[O.volumetrics],
                NightOptions.Weathers[O.weather],O.mild?"Reduced":"Full",CityTraffic.Levels[O.traffic],
                !O.high?"High only":O.sharp==0?"Full":O.sharp==1?"Soft":"Off",!O.high?"High only":O.loose?"Fastest":"Even",
                O.hud==0?"Small":O.hud==1?"Standard":"Large",O.north?"North up":"Turns with car"};
            for(int i=0;i<Options.Length;i++)
            {
                bool first=i<SoundRow;
                float x=first?80:660,y=140+(first?i*pitch:(i-SoundRow)*36),w=first?540:532;
                if(i>=KeysRow) y+=22;
                bool hit=Row(x,y,w,30,Options[i],i,out var value,19),on=row==i;
                float right=x+w-20,mid=y+15;
                if(i<choices.Length || i==SoundRow-1)
                {
                    string text=i==SoundRow-1?(O.swapPad?"RB slides, A boosts":"A slides, RB boosts"):choices[i];
                    if(on)
                    {
                        Sign.Line(right-7,mid-6,right-1,mid,2.6f,value);Sign.Line(right-1,mid,right-7,mid+6,2.6f,value);
                        float edge=right-18-SignFont.Measure(text)*.18f-12;
                        Sign.Line(edge,mid-6,edge-6,mid,2.6f,value);Sign.Line(edge-6,mid,edge,mid+6,2.6f,value);
                    }
                    Sign.Text(right-18,mid,text,18,value,1);
                }
                else if(first) Switch(right,mid,i==10?O.steady:i==11?O.still:i==12?O.shapes:i==13?O.contrast:i==14?O.steerHelp:O.brakeHelp,on);
                else if(i<KeysRow) Bars(right,mid,i==17?O.music:i==18?O.engines:i==19?O.effects:O.ui,on?Sign.Ink:Sign.Amber);
                if(hit) { Select();return; }
            }
            Sign.Slab(660,440,532,162,12,.5f);
            Sign.Box(660,440,532,162,12,Sign.Fade(Sign.Night,.45f));
            Sign.Text(682,470,Options[row],20,Sign.White,-1,5.8f);
            Paragraph(682,501,Help[row],18,Sign.Mist,480);
            if(row==1 || row==3)
                Hint(662,640,"Enter","A","Time and weather",Sign.Route);
            else
            {
                float k=Hint(662,640,"Left Right","Left Right","Change",Sign.Mist);
                Hint(k,640,"Up Down","D-pad","Choose",Sign.Mist);
            }
            Sign.Text(1190,640,error!=""?error:NightOptions.Notice,17,error!=""?Sign.Alert:Sign.Amber,1);
        }

        // Breaks a sentence at spaces so that it fits the width.
        static float Paragraph(float x,float y,string text,float size,Color32 tone,float width)
        {
            var words=text.Split(' ');
            string line="";
            foreach(string word in words)
            {
                string longer=line==""?word:line+" "+word;
                if(line!="" && SignFont.Measure(longer,4.9f)*size*.01f>width)
                { Sign.Text(x,y,line,size,tone);y+=size*1.4f;longer=word; }
                line=longer;
            }
            Sign.Text(x,y,line,size,tone);
            return y+size*1.4f;
        }

        void Keys()
        {
            int n=NightOptions.Actions.Length;
            Sign.Text(420,122,"Keyboard",18,Sign.Mist);
            Sign.Text(610,122,"Controller",18,Sign.Mist);
            for(int i=0;i<=n;i++)
            {
                bool last=i==n;
                float y=138+i*37+(last?6:0);
                bool hit=Row(80,y,680,33,last?"Back":NightOptions.Actions[i],i,out var value,19);
                if(!last)
                {
                    bool wait=listening && row==i;
                    if(wait) Sign.Text(420,y+17,"Press a key",18,value,-1,5.8f);
                    else Sign.Key(420,y+17,NightOptions.KeyName(i),"",value,16);
                    Sign.Key(610,y+17,O.swapPad && i==4?"RB":O.swapPad && i==5?"A":PadActions[i],"",value,16);
                }
                if(hit) { Select();return; }
            }
            Sign.Box(796,138,396,196,12,Sign.Fade(Sign.Night,.45f));
            Sign.Text(820,170,listening?"Waiting for a key":"Change a key",22,Sign.White,-1,5.8f);
            float next=Paragraph(820,204,listening?"Press the key you want. Escape cancels.":
                "Choose an action, then press the new key. If another action uses that key, the two swap.",18,Sign.Mist,348);
            Paragraph(820,next+8,"The arrow keys always drive too.",18,Sign.Mist,348);
            Sign.Text(798,364,error!=""?error:NightOptions.Notice,17,error!=""?Sign.Alert:Sign.Amber);
        }

        void Guide()
        {
            string K(int i)=>pad?PadActions[i]:NightOptions.KeyName(i);
            string[] titles={"Start at Garage Quay","Follow the signs","Win the chapter","Explore the city"};
            string[] texts={"Choose Career, then Quay Lights, and finish two laps. Relaxed is a good pace for the first race.",
                pad?"Use the triggers and the left stick. The sign at the top shows the next turn and how far away it is.":
                    "Drive with the arrow keys or your own keys. The sign at the top shows the next turn and how far away it is.",
                "Finish in the top three, or earn a medal, on two routes. Then win the crew race to open the next chapter. Career races pay credits for cars and parts.",
                $"In a free drive, press {(pad?"LB":"Tab")} for the city map and pick a race, a meet or a shop. The signs lead you there. Stop at a start line or a meet to race, and you come back to the same spot."};
            // Four stops on one line, because each step leads to the next.
            Sign.Line(108,160,108,160+3*112,7,Sign.Lines[1]);
            for(int i=0;i<4;i++)
            {
                float y=160+i*112;
                Sign.Disc(108,y,17,Sign.White,Sign.Ink,2);
                Sign.Text(108,y,Sign.Number(i+1),21,Sign.Ink,0,6.4f);
                Sign.Text(146,y,titles[i],26,Sign.White,-1,5.6f);
                Paragraph(146,y+31,texts[i],19,Sign.Mist,980);
            }
            float k=Sign.Key(400,630,K(6),"Recover",Sign.White);
            k=Sign.Key(k,630,K(8),"Pause",Sign.White);
            k=Sign.Key(k,630,K(11),"Racing line",Sign.White);
            Sign.Key(k,630,K(10),"Garage",Sign.White);
            if(Row(80,608,280,46,"Back",0,out _)) Select();
        }

        void Credits()
        {
            Sign.Text(86,150,"Project Midnight",28,Sign.White,-1,5.6f);
            Sign.Text(86,184,"An original game with an original soundtrack.",19,Sign.Mist);
            Sign.Text(86,246,"Music from the project owner",19,Sign.Mist);
            string[] tracks={"The Silence Is The Motor","Tachometer in the Red","The Law of Acceleration","Highway Lights"};
            for(int i=0;i<4;i++)
            {
                Sign.Box(86,268+i*46,480,38,9,Sign.Fade(Sign.Plate,.74f));
                Sign.Disc(110,287+i*46,8,Sign.None,Sign.Amber,3.4f);
                Sign.Text(134,287+i*46,tracks[i],20,Sign.White);
            }
            float y=Paragraph(620,246,"Built with Unity Personal. The streets, cars, signs, lettering and sound effects were made for this game.",19,Sign.White,560);
            Paragraph(620,y+16,"Credits.md beside the game lists the original song titles and software notices.",19,Sign.Mist,560);
            if(Row(80,608,280,46,"Back",0,out _)) Select();
        }

        void Confirm()
        {
            Sign.Text(86,176,"Replace the current career?",32,Sign.White,-1,5.6f);
            Sign.Text(86,228,"This clears your credits, cars, parts, race times and progress.",20,Sign.Alert);
            Sign.Text(86,264,"Copy the PlayerData folder first if you want to come back to this driver.",19,Sign.Mist);
            if(Row(80,330,440,48,"Keep my career",0,out _)) { Select();return; }
            if(Row(80,388,440,48,"Replace it and start again",1,out _)) { Select();return; }
            Sign.Text(86,470,error,18,Sign.Alert);
        }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        public System.Collections.IEnumerator VerifyNavigation()
        {
            using(var probe=new MenuProbe(Read))
            {
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Enter);
                if(page!=Page.Options) { Debug.LogError($"MIDNIGHT MENU FAILED Keyboard options page={page} row={row} focus={Application.isFocused}"); Farewell.Leave(3);yield break; }
                yield return probe.KeyTap(Key.DownArrow);
                for(int i=0;i<3;i++) yield return probe.KeyTap(Key.RightArrow);
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadDown);
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadLeft);
                if(O.timeOfDay!=3 || O.Samples!=0) { Debug.LogError("MIDNIGHT MENU FAILED Day and beams"); Farewell.Leave(3);yield break; }
                yield return probe.KeyTap(Key.RightArrow);
                yield return probe.KeyTap(Key.UpArrow);
                if(O.volumetrics!=0) { Debug.LogError("MIDNIGHT MENU FAILED Auto beams"); Farewell.Leave(3);yield break; }
                yield return probe.KeyTap(Key.Enter);
                yield return probe.KeyTap(Key.RightArrow);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.LeftArrow);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.RightArrow);
                if(conditions==null || conditions.DisplayMinute!=13*60+41 || conditions.Weather!=1 || O.timeOfDay!=3 || O.weather!=0)
                { Debug.LogError("MIDNIGHT MENU FAILED Clock preview"); Farewell.Leave(3);yield break; }
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
                if(conditions!=null || O.timeOfDay!=3 || O.weather!=0)
                { Debug.LogError("MIDNIGHT MENU FAILED Clock cancel"); Farewell.Leave(3);yield break; }
                yield return probe.KeyTap(Key.UpArrow);
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp);
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp);
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
                if(page!=Page.Bindings) { Debug.LogError("MIDNIGHT MENU FAILED Controller bindings"); Farewell.Leave(3);yield break; }
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
                yield return probe.KeyTap(Key.Escape);
                if(page!=Page.Main || row!=2) { Debug.LogError("MIDNIGHT MENU FAILED Menu focus"); Farewell.Leave(3);yield break; }
            }
            Debug.Log("MIDNIGHT MENU PASS");
        }
        public void Inspect(string pageName)
        {
            // A name ending in Pad shows the controller's labels.
            pad=pageName.EndsWith("Pad");
            pageName=pageName.Replace("Pad","");
            conditions=null;
            page=Page.Main;row=0;
            if(pageName=="Title") return;
            if(pageName=="Clock")
            {
                Move(2);Select();Move(1);Select();
                conditions.SetMinute(17*60+8);
                return;
            }
            Move(pageName=="Settings" || pageName=="Bindings"?2:pageName=="Guide"?3:pageName=="Credits"?5:6);
            Select();
            if(pageName=="Settings") Move(1);
            if(pageName=="Bindings") {Move(KeysRow);Select();}
        }
#endif
        public void Dispose()
        {
            radio.Dispose();
            streets.Dispose();
        }
    }
}
