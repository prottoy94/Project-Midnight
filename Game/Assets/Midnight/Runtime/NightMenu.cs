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
        readonly LocalGarage garage;
        readonly Vector3 point,forward;
        GUIStyle font;
        Page page;
        int row,restore;
        bool listening,pad;
        string error="";
        static readonly Color Ink=new Color(.013f,.024f,.062f,.948f);
        static readonly Color Muted=new Color(.7f,.78f,.87f),Mint=new Color(.22f,.97f,.84f),Rose=new Color(1,.34f,.53f);
        static readonly string[] Options={"Graphics","HUD scale","Minimap","Steady camera","Reduce flashes",
            "Turn symbols","Steering assist","Brake assist","Pad buttons","Music","Engines","Effects","Interface","Keyboard bindings","Back"};
        static readonly string[] PadActions={"RT","LT","Stick","Stick","A","RB","Y","X","Start","Select","D-pad Up","D-pad Right","D-pad Left"};
        static NightOptions O=>NightOptions.Current;
        public NightMenu(Camera camera,Action<bool,bool> launch,bool testing=false)
        {
            view=camera;
            start=launch;
            NightOptions.StartSession(testing);
            string dir=testing?Path.Combine(Path.GetDirectoryName(Application.consoleLogPath),"FrontProfile"):NightOptions.Folder;
            garage=new LocalGarage(Path.Combine(dir,"garage.pm"));
            streets=new QuayStreets(Resources.Load<Material>("HarbourNight"),true);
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
            Animate();
        }
        internal void Animate()
        {
            var lateral=Vector3.Cross(Vector3.up,forward).normalized;
            float breathe=O.steady?0:Mathf.Sin(Time.unscaledTime*.17f)*.52f;
            view.transform.position=point-forward*5.28f-lateral*(3.6f+breathe)+Vector3.up*1.38f;
            view.transform.LookAt(point+forward*1.1f-lateral*1.39f+Vector3.up*1.12f);
            radio.Mix(null,garage.Data.Volume,true);
        }
        int Count=>page==Page.Main?MenuSize:page==Page.Options?Options.Length:
            page==Page.Bindings?NightOptions.Actions.Length+1:page==Page.Confirm?2:1;
        internal void InputStep()=>Read(Keyboard.current,Gamepad.current);
        void Read(Keyboard k,Gamepad g)
        {
            if(g!=null && (g.dpad.ReadValue().sqrMagnitude>0 || g.buttonSouth.wasPressedThisFrame)) pad=true;
            if(k?.anyKey.wasPressedThisFrame==true) pad=false;
            bool back=k?.escapeKey.wasPressedThisFrame==true || g?.buttonEast.wasPressedThisFrame==true;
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
            if(page==Page.Options && row<13)
            {
                if(k?.leftArrowKey.wasPressedThisFrame==true || g?.dpad.left.wasPressedThisFrame==true) Adjust(-1);
                if(k?.rightArrowKey.wasPressedThisFrame==true || g?.dpad.right.wasPressedThisFrame==true) Adjust(1);
            }
            if(k?.enterKey.wasPressedThisFrame==true || g?.buttonSouth.wasPressedThisFrame==true) Select();
        }

        void Move(int delta) { row=(row+Count+delta)%Count; radio.Signal(); }
        void Back()
        {
            if(page==Page.Main) {Application.Quit();return;}
            row=page==Page.Bindings?13:restore;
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
                    case 7: Application.Quit();return;
                }
                row=0;
            }
            else if(page==Page.Options)
            {
                if(row==13) {page=Page.Bindings;row=0;}
                else if(row==14) Back();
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
        void Adjust(int d)
        {
            switch(row)
            {
                case 0: O.high=!O.high;break;
                case 1: O.hud=(O.hud+3+d)%3;break;
                case 2: O.north=!O.north;break;
                case 3: O.steady=!O.steady;break;
                case 4: O.still=!O.still;break;
                case 5: O.shapes=!O.shapes;break;
                case 6: O.steerHelp=!O.steerHelp;break;
                case 7: O.brakeHelp=!O.brakeHelp;break;
                case 8: O.swapPad=!O.swapPad;break;
                case 9: O.music=(O.music+11+d)%11;break;
                case 10: O.engines=(O.engines+11+d)%11;break;
                case 11: O.effects=(O.effects+11+d)%11;break;
                case 12: O.ui=(O.ui+11+d)%11;break;
            }
            O.Apply(streets,view);
            NightOptions.Save();
            radio.Signal();
        }
        static void Fill(float x,float y,float width,float height,Color c)
        {
            var old=GUI.color;GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture);
            GUI.color=old;
        }
        void Text(int x,int y,string value,int size,Color c,bool italic=false)
        {
            font.fontSize=size; font.normal.textColor=c;
            font.fontStyle=italic?FontStyle.BoldAndItalic:size>=20?FontStyle.Bold:FontStyle.Normal;
            GUI.Label(new Rect(x,y,1150,size*1.65f),value,font);
        }
        bool Row(int x,int y,int w,int h,string value,int i,string detail="")
        {
            bool active=row==i;
            Fill(x,y,w,h,active?Mint:new Color(.06f,.09f,.16f,.85f));
            if(active) Fill(x-7,y,4,h,Rose);
            Text(x+17,y+5,value,h>=40?20:17,active?Ink:Color.white);
            Text(x+w-201,y+5,detail,17,active?Ink:Mint);
            if(!listening && GUI.Button(new Rect(x,y,w,h),GUIContent.none,GUIStyle.none))
            { row=i;Select();return true; }
            return false;
        }
        public void Draw()
        {
            if(font==null) font=new GUIStyle(GUI.skin.label);
            var old=GUI.matrix;
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-s*1280)/2,(Screen.height-s*720)/2,0),Quaternion.identity,new Vector3(s,s,1));
            try { Content(); } finally { GUI.matrix=old; }
        }
        void Content()
        {
            if(page==Page.Main)
            {
                Fill(30,29,444,660,Ink);
                Fill(30,29,5,138,Mint);
                Text(63,42,"P R O J E C T",19,Mint);
                Text(58,58,"MIDNIGHT",64,Color.white,true);
                Text(65,147,"D R A G O N   G A T E    /    N I G H T    1 4",15,Rose);
                string[] items={garage.Data.PaidFinishes>0?"Continue    /    Garage":"Start    /    Garage",
                    "Quick race","Settings","How to play","Handling lab","Credits","New career","Exit"};
                for(int i=0;i<items.Length;i++)
                    if(Row(62,207+i*50,378,43,items[i],i)) return;
                Text(64,624,pad?"D-pad   Select       A   Confirm":"Arrows   Select       Enter   Confirm",16,Muted);
                Text(64,652,garage.Notice!=""?garage.Notice:"M   Quick race       H   Handling lab",14,Muted);
                Fill(800,593,448,96,Ink);Fill(800,593,448,3,Rose);
                Text(823,606,pad?"D-PAD LEFT     /     NEXT TRACK":"N     /     NEXT TRACK",14,Mint);
                Text(822,631,radio.Title,23,Color.white);
                return;
            }
            Fill(56,24,1168,672,Ink);Fill(56,24,1168,4,Mint);
            string heading=page==Page.Options?"SETTINGS":page==Page.Bindings?"KEYBOARD":page==Page.Guide?"FIRST NIGHT":
                page==Page.Credits?"CREDITS":"NEW CAREER";
            Text(95,44,heading,37,Color.white,true);
            Text(921,61,pad?"B    /    BACK":"ESC    /    BACK",17,Muted);
            if(page==Page.Options || page==Page.Bindings)
            {
                string Toggle(bool on)=>on?"On":"Off";
                string[] values={O.high?"High":"Low",new[]{"Small","Standard","Large"}[O.hud],O.north?"North up":"Heading up",
                    Toggle(O.steady),Toggle(O.still),Toggle(O.shapes),Toggle(O.steerHelp),Toggle(O.brakeHelp),
                    O.swapPad?"RB slide, A boost":"A slide, RB boost",O.music*10+"%",O.engines*10+"%",O.effects*10+"%",O.ui*10+"%","Open",""};
                bool bind=page==Page.Bindings;
                for(int i=0;i<Count;i++)
                {
                    string name=bind?(i==Count-1?"Back":NightOptions.Actions[i]):Options[i];
                    string detail=bind?(i==Count-1?"":listening && row==i?"Press a key":NightOptions.KeyName(i)):values[i];
                    if(Row(96,113+i*36,555,33,name,i,detail)) return;
                }
                Text(698,126,bind?"GAMEPAD":"DRIVER PREFERENCES",24,Mint);
                if(bind)
                {
                    for(int i=0;i<PadActions.Length;i++)
                    {
                        Text(698,182+i*27,NightOptions.Actions[i],16,Muted);
                        Text(941,182+i*27,O.swapPad && i==4?"RB":O.swapPad && i==5?"A":PadActions[i],16,Color.white);
                    }
                    Text(698,551,"A key already in use swaps assignments.",17,Color.white);
                }
                else
                {
                    string[] help={"High adds road reflections and roadside detail.","Change the driving display size.",
                        "Follow the car or keep north at the top.","Use a fixed chase distance and slower turns.",
                        "Steady the water and soften lighting changes.","Add an arrow beside written directions.",
                        "Gently correct steering on marked routes.","Ease speed before corners during races.",
                        "Swap handbrake and boost on the controller.","Adjust music in the garage and on the road.",
                        "Adjust your car and nearby opponents.","Adjust road spray, tyre slip and ambience.","Adjust chimes and race cues.",
                        "Choose the keys used on the road.","Return to the title screen."};
                    Text(698,194,help[row],18,Color.white);
                    Text(698,254,"Left / Right    Change      Enter    Select",17,Muted);
                    Text(698,312,"Garage volume controls the full mix.",17,Muted);
                }
                Text(698,604,error!=""?error:NightOptions.Notice,17,Rose);
                return;
            }
            if(page==Page.Confirm)
            {
                Text(96,170,"Replace the current career?",28,Color.white);
                Text(96,229,"This resets your wallet, cars, upgrades, race records and progress.",19,Rose);
                Text(96,273,"Keep a copy of PlayerData if you want to return to this driver.",18,Muted);
                if(Row(96,375,440,46,"Keep my career",0)) return;
                if(Row(96,431,440,46,"Replace and start again",1)) return;
                Text(96,510,error,16,Rose);
                return;
            }
            if(page==Page.Guide)
            {
                Text(96,136,"01    Garage Quay",25,Mint);
                Text(96,180,"Select Career, choose Quay Lights and finish two laps. Try Relaxed pace for the first race.",19,Color.white);
                Text(96,238,"02    Follow the line",25,Mint);
                Text(96,282,"Use the arrows or triggers and left stick. Follow the written turns. The striped gate marks the finish.",19,Color.white);
                Text(96,324,$"{NightOptions.KeyName(6)}   Recover       {NightOptions.KeyName(8)}   Pause       {NightOptions.KeyName(11)}   Guide       {NightOptions.KeyName(10)}   Garage",19,Muted);
                Text(96,397,"03    Take the crown",25,Mint);
                Text(96,446,"Finish top three or earn a medal on two different routes. Win the crew race to open the next chapter.",19,Color.white);
                Text(96,485,"Replays pay credits. Quick races only update best times. Spend credits in My cars and Customise.",19,Muted);
                Text(96,542,"04    Explore the outer roads",25,Mint);
                Text(96,581,"In Free drive press Tab or LB to pick a destination. In Quick race filter for Outer roads.",18,Color.white);
            }
            else
            {
                Text(96,133,"PROJECT MIDNIGHT     /     Original game and soundtrack",25,Mint);
                Text(96,193,"Music supplied by the project owner",19,Color.white);
                string[] tracks={"The Silence Is The Motor","Tachometer in the Red","The Law of Acceleration","Highway Lights"};
                for(int i=0;i<4;i++) Text(96,241+i*42,"0"+(i+1)+"     "+tracks[i],19,Muted);
                Text(96,444,"Built with Unity Personal. Original street network, vehicle meshes, signs and synthesised effects.",18,Color.white);
                Text(96,490,"See Credits.md beside the game for original song titles and software notices.",17,Muted);
            }
            Row(96,596,305,46,"Back",0);
        }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        public System.Collections.IEnumerator VerifyNavigation()
        {
            using(var probe=new MenuProbe(Read))
            {
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Enter);
                if(page!=Page.Options) { Debug.LogError("MIDNIGHT MENU FAILED Keyboard options"); Application.Quit(3);yield break; }
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp);
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp);
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.South);
                if(page!=Page.Bindings) { Debug.LogError("MIDNIGHT MENU FAILED Controller bindings"); Application.Quit(3);yield break; }
                yield return probe.Tap(UnityEngine.InputSystem.LowLevel.GamepadButton.East);
                yield return probe.KeyTap(Key.Escape);
                if(page!=Page.Main || row!=2) { Debug.LogError("MIDNIGHT MENU FAILED Menu focus"); Application.Quit(3);yield break; }
            }
            Debug.Log("MIDNIGHT MENU PASS");
        }
        public void Inspect(string pageName)
        {
            page=Page.Main;row=0;
            if(pageName=="Title") return;
            Move(pageName=="Settings" || pageName=="Bindings"?2:pageName=="Guide"?3:pageName=="Credits"?5:6);
            Select();
            if(pageName=="Bindings") {Move(13);Select();}
        }
#endif
        public void Dispose()
        {
            radio.Dispose();
            streets.Dispose();
        }
    }
}
