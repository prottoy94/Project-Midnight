using UnityEngine;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        static readonly Color Teal=new Color(.25f,1,.86f);
        static readonly Color Rose=new Color(1,.33f,.54f);
        static readonly Color Ink=new Color(.025f,.04f,.095f,.94f);
        static readonly Color Muted=new Color(.69f,.77f,.89f);
        GUIStyle label;

        static void Box(float x,float y,float w,float h,Color color)
        {
            Color old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=old;
        }

        void Text(float x,float y,string message,int size,Color color,int width=800)
        {
            label.fontSize=size;
            label.fontStyle=size>=20?FontStyle.Bold:FontStyle.Normal;
            label.normal.textColor=color;
            GUI.Label(new Rect(x,y,width,size*1.6f),message,label);
        }

        static string TimeLabel(int ms) => ms<=0?"--:--.---":$"{ms/60000:00}:{ms/1000%60:00}.{ms%1000:000}";




        void Map(float x,float y,int index)
        {
            Box(x,y,268,182,Ink);
            if(stage!=Stage.Roam) chart.Highlight(route,null);
            var origin=CityChart.Pixel(player.Centre);
            var centre=new Vector2(x+134,y+91);
            var old=GUI.matrix;
            float rotation=Preferences.north?0:-player.transform.eulerAngles.y;
            // Rotate the sampled coordinates inside a fixed rectangle. Rotating a GUI group
            // also rotates its clipping rectangle and allows roads to spill over the HUD.
            const float zoom=1.35f;
            if(Event.current.type==EventType.Repaint && (index!=lastChart || Time.unscaledTime>=nextMapTick))
            {
                nextMapTick=Time.unscaledTime+1/30f;
                lastChart=index;
                var source=chart.Pixels;
                float a=rotation*Mathf.Deg2Rad;
                float c=Mathf.Cos(a)/(.75f*zoom),s=Mathf.Sin(a)/(.75f*zoom);
                int pixel=0;
                for(int j=-64;j<=64;j++)
                {
                    float u=origin.x-c*96-s*j,v=origin.y-s*96+c*j;
                    for(int i=0;i<192;i++,u+=c,v+=s)
                    {
                        int col=(int)u,line=(int)v;
                        crop[pixel++]=(uint)col<chart.Width && (uint)line<chart.Height?source[col+line*chart.Width]:default;
                    }
                }
                radar.SetPixels32(crop);
                radar.Apply(false,false);
            }
            GUI.DrawTexture(new Rect(x+6,y+5,256,172),radar);
            void Marker(Vector3 p,string code,Color color)
            {
                var q=(CityChart.Pixel(p)-origin)*zoom;
                q.y=-q.y;
                Vector2 d=Quaternion.Euler(0,0,rotation)*q;
                float edge=Mathf.Max(1,Mathf.Max(Mathf.Abs(d.x)/113,Mathf.Abs(d.y)/71));
                if(d.sqrMagnitude<470 && d.sqrMagnitude>.01f) d=d.normalized*22;
                var pos=centre+d/edge;
                Box(pos.x-9,pos.y-9,19,19,Ink);
                Text(pos.x-6,pos.y-12,code,15,color,20);
            }
            if(stage==Stage.Roam) Marker(destination=='G'?QuayStreets.Bay:CityRoads.Node(destination),destination.ToString(),Color.yellow);
            else for(int i=0;i<Rivals;i++)
                if(!bots[i].Progress.Done) Marker(bots[i].Car.Centre,(i+1).ToString(),Rose);
            GUIUtility.RotateAroundPivot(Preferences.north?player.transform.eulerAngles.y:0,centre);
            Box(centre.x-6,centre.y-5,12,14,Ink);
            Box(centre.x-3,centre.y-6,6,14,Color.white);
            for(int j=0;j<5;j++) Box(centre.x-j-1,centre.y-10+j,2+2*j,1.5f,Color.white);
            GUI.matrix=old;
            Text(x+12,y+8,Preferences.north?"N":"UP",13,Muted);
        }

        void Dashboard(bool free,float metres)
        {
            float scale=.9f+.1f*Preferences.hud;
            var before=GUI.matrix;
            void Anchor(float x,float y)
            {
                GUI.matrix=before;
                GUIUtility.ScaleAroundPivot(Vector2.one*scale,new Vector2(x,y));
            }
            if(!free || !trip.Arrived)
            {
                Anchor(26,26);
                Box(26,26,302,86,Ink);Box(26,26,4,86,Rose);
                Text(44,36,free?"FREE DRIVE":Title,18,Color.white);
                Text(44,71,free?$"{CityRoads.Name(destination)}    /    {trip.Metres/1000:F2} km":
                    route.Trial?$"GOLD   {TimeLabel((int)(route.Spec.gold*1000))}":quick?"QUICK RACE":"CAREER    /    "+Catalog.crews[selected/4],16,Teal);
            }
            Anchor(1254,26);
            if(!free)
            {
                Box(964,26,290,98,Ink);
                string progress=route.Circuit?$"LAP  {human.Lap}/{route.Spec.laps}":$"{Mathf.Max(0,route.Total-metres):0} m";
                Text(980,32,stage==Stage.Grid?"00:00.000":TimeLabel(Mathf.RoundToInt((human.Done?human.Finish:clock)*1000)),30,Color.white);
                Text(980,81,progress+(route.Trial?"      SOLO":$"      POS  {Mathf.Max(1,place)}/{Rivals+1}"),18,Teal);
                Box(964,121,290*Mathf.Clamp01(metres/route.Total),3,Teal);
            }
            if(Time.unscaledTime<radioUntil && Preferences.music>0)
            {
                int top=free?26:137;
                Box(964,top,290,60,Ink);
                Text(979,top+5,"NOW PLAYING",13,Rose);
                Text(979,top+27,sound.Title,17,Color.white);
            }
            Anchor(26,625);
            Map(26,406,free?routes.Length:selected);
            Box(26,588,268,37,Ink);
            Text(40,594,zone<0?"GARAGE QUAY":NightDistrict.Names[zone],16,Teal);
            Anchor(1254,625);
            Box(997,490,257,135,Ink);
            int gear=player.Gear;
            Text(1014,491,$"{player.Speed*3.6f:000}",54,Color.white);
            Text(1121,526,"KM/H",16,Muted);
            Box(1190,508,46,42,Teal);
            Text(1203,509,gear<0?"R":gear.ToString(),27,Ink);
            float fill=Mathf.Clamp01(player.Speed/(5+Mathf.Abs(gear)*9));
            for(int i=0;i<20;i++)
                Box(1016+i*11,565,9,8,i<fill*20?(i<16?Teal:Rose):new Color(.16f,.22f,.34f));
            if(player.BoostCapacity>0)
            {
                Text(1013,584,gamepad?(Preferences.swapPad?"A":"RB"):NightOptions.KeyName(5),15,Muted);
                Box(1120,592,114,9,Row);
                Box(1120,592,114*player.BoostLeft/player.BoostCapacity,9,player.Boosting?Rose:Teal);
            }
            else Text(1014,585,Catalog.cars[player.Model].name+"     /     "+Catalog.cars[player.Model].drive,16,Muted);
            GUI.matrix=before;
        }

        void CueShape(string text,int x,int y)
        {
            if(!Preferences.shapes) return;
            int dir=text.StartsWith("LEFT")?-1:text.StartsWith("RIGHT")?1:0;
            if(dir==0) return;
            for(int i=0;i<11;i++)
            {
                Box(x+i*dir,y-i,5,4,Teal);
                Box(x+i*dir,y-20+i,5,4,Teal);
            }
        }

        void Atlas()
        {
            var chosen=routes[selected];
            var s=chosen.Spec;
            Box(0,0,1280,720,new Color(.019f,.032f,.075f,.98f));
            Box(40,34,6,38,Teal);
            Text(60,31,"MIDNIGHT CITY",33,Color.white);
            string locked=quick?"":Data.Lock(selected);
            int chapter=Mathf.Min(2,selected/4);
            bool crew=selected%4==3;
            Text(350,42,quick?"QUICK RACE   /   NO CREDITS":$"0{chapter+1}   /   "+Catalog.crews[chapter].ToUpperInvariant(),16,Teal);
            Text(42,94,gamepad?"EVENT      /      RB   FILTER":"EVENT      /      TAB   FILTER",14,Muted);
            Text(333,94,quick?"FORMAT":"CAREER",14,Muted);
            Text(465,94,"DISTANCE",14,Muted);
            int first=visible.IndexOf(selected)/12*12;
            for(int k=first;k<Mathf.Min(first+12,visible.Count);k++)
            {
                int i=visible[k];
                var c=routes[i];
                int y=124+(k-first)*41;
                Color fg=i==selected?Ink:Color.white;
                Box(40,y,546,37,i==selected?Teal:new Color(.07f,.103f,.178f));
                Text(53,y+5,c.Spec.id,16,i==selected?Ink:Teal);
                Text(111,y+4,c.Spec.title,18,fg);
                string status=Data.Lock(i)!=""?"Locked":Data.Won(i)?(c.Trial?"Gold":"Winner"):
                    Data.Qualified(i)?"Cleared":i%4==3?"Crew race":c.Trial?"Time trial":c.Spec.format;
                Text(333,y+5,quick?(c.Trial?"Time trial":c.Spec.format):status,16,
                    i==selected?Ink:quick?fg:Data.Qualified(i)?Teal:Data.Lock(i)!=""?Muted:i%4==3?Rose:fg);
                Text(465,y+5,$"{c.Length/1000:F2} km"+(c.Circuit?" x"+c.Spec.laps:""),16,fg);
                if(GUI.Button(new Rect(40,y,546,37),GUIContent.none,GUIStyle.none)) selected=i;
            }
            Box(614,33,626,580,new Color(.041f,.066f,.123f));
            for(int n=0;n<14;n++) Box(626+n*46,43,1,440,new Color(.08f,.116f,.178f));
            for(int n=0;n<10;n++) Box(626,43+n*46,600,1,new Color(.08f,.116f,.178f));
            chart.Highlight(chosen,null);
            Rect region=chart.Draw(new Rect(632,86,580,395),chosen);
            Vector2 Plot(Vector3 p)
            {
                var q=CityChart.Pixel(p)-region.position;
                return new Vector2(632+q.x*580/region.width,481-q.y*395/region.height);
            }
            for(float d=180;d<chosen.Length;d+=390)
            {
                var m=Plot(chosen.At(d));
                var ahead=Plot(chosen.At(d+5))-m;
                var old=GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(ahead.y,ahead.x)*Mathf.Rad2Deg,m);
                Box(m.x-8,m.y-9,17,18,Ink);
                Text(m.x-7,m.y-14,">",17,Teal);
                GUI.matrix=old;
            }
            for(char node='A';node<=CityRoads.Last;node++)
            {
                var m=Plot(CityRoads.Node(node));
                if(m.x<647 || m.x>1200 || m.y<99 || m.y>467) continue;
                Box(m.x-11,m.y-12,22,24,s.path[0]==node?Rose:Ink);
                Text(m.x-8,m.y-13,node.ToString(),16,Color.white);
                if(!s.path.Contains(node) || region.width>chart.Width*.5f || m.x<682 || m.x>1179 || m.y>444) continue;
                string name=CityRoads.Name(node);
                Box(m.x-59,m.y+13,119,22,Ink);
                Text(m.x-name.Length*3.6f-3,m.y+12,name,14,Muted);
            }
            Box(633,47,570,33,Ink);
            Text(645,51,$"START   {s.path[0]}     /     {s.format.ToUpperInvariant()}     /     {chosen.Total/1000:F2} KM     /     {chosen.Altitude:F0} M ELEVATION RANGE",16,Color.white);
            Text(637,483,string.Join("  >  ",s.path.ToCharArray()),19,Teal);
            Text(1000,487,"PB   "+TimeLabel(Data.Best(s.RecordKey)),18,Color.white);
            Text(637,530,chosen.Trial?$"GOLD   {TimeLabel((int)(s.gold*1000))}     /     SILVER   {TimeLabel((int)(s.gold*1100))}     /     BRONZE   {TimeLabel((int)(s.gold*1250))}":
                $"RIVALS    {s.rivals}       /       PACE    {Difficulty[difficulty].ToUpperInvariant()}",16,Color.white);
            int reward=Data.Qualified(selected)?0:crew?Catalog.crewBonus:Catalog.firstClear;
            string goal=locked!=""?locked:reward==0?"Replay":(crew?"Win":chosen.Trial?"Bronze or better":"Podium")+$"   +{reward} CR";
            Text(637,562,quick?"Follow the arrows from "+CityRoads.Name(s.path[0])+"     /     PB only":
                $"{s.format}    /    {goal}    /    Finish {book.prizes[3]} to {book.prizes[0]} CR",15,locked==""?Muted:Rose);
            if(quick) Text(40,614,$"Event {visible.IndexOf(selected)+1} of {visible.Count}    /    Filter by Outer roads for R13 to R22.",15,Teal);
            else Text(40,614,"Earn two marks per chapter on different routes, then win the crew race.",15,Teal);
            if(Button(638,635,280,49,"Filter    /    "+Filters[filter],false)) { Filter(1);return; }
            Text(40,647,gamepad?"D-PAD   Event and pace       Y   Garage":"Up / Down   Event        Left / Right   Pace        G   Garage",17,Muted);
            if(Button(939,635,301,49,locked!=""?"LOCKED":gamepad?"A     START EVENT":"ENTER     START EVENT",locked==""))
                Grid(selected,quick);
        }



        void OnGUI()
        {
            if(Check || !player) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(study) return;
#endif
            if(label==null) label=new GUIStyle(GUI.skin.label){clipping=TextClipping.Clip};
            var old=GUI.matrix;
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-s*1280)/2,(Screen.height-s*720)/2,0),
                Quaternion.identity,new Vector3(s,s,1));
            try
            {
                if(planning) { WorldMap();return; }
                if(stage==Stage.Garage) { GarageHud();return; }
                if(stage==Stage.Workshop) { WorkshopHud();return; }
                if(stage==Stage.Atlas) { Atlas();return; }
                bool free=stage==Stage.Roam;
                float metres=human?.Distance??0;
                if(free) Navigation();
                if(stage!=Stage.Result) Dashboard(free,metres);
                if(paused || stage==Stage.Grid)
                {
                    Box(440,242,400,162,Ink);
                    Text(483,251,paused?"PAUSED":Mathf.CeilToInt(countdown).ToString("00"),54,Teal);
                    Text(482,347,paused?(gamepad?"START   Resume":NightOptions.KeyName(8)+"    Resume"):$"{route.Spec.format.ToUpperInvariant()}    /    {route.Total/1000:F2} KM",20,Color.white);
                }
                else if(stage==Stage.Result)
                {
                    Box(328,140,624,470,Ink);
                    Box(328,140,624,5,Teal);
                    string result=route.Trial?route.Medal(human.Finish):$"{place} OF {Rivals+1}";
                    Text(369,173,finale?"HARBOUR CROWN":"FINISH    /    "+result,39,Teal);
                    Text(369,219,Title+"    /    "+(quick?"Quick race":Catalog.crews[selected/4]),15,Muted);
                    Text(369,245,(finale?"CITY CHAMPION     ":"YOU    ")+TimeLabel(Mathf.RoundToInt(human.Finish*1000)),23,Color.white);
                    for(int i=0;i<Rivals;i++)
                    {
                        var p=bots[i].Progress;
                        Text(370,294+i*26,Drivers[CrewIndex+i].ToUpperInvariant()+"    /    "+(p.Done?TimeLabel(Mathf.RoundToInt(p.Finish*1000)):"Behind"),17,Muted);
                    }
                    if(route.Trial)
                        Text(370,309,$"SPLITS  {human.Sector}     LAST  "+TimeLabel((int)(human.SplitTime*1000)),18,Muted);
                    string payout=$"+{earned:N0} CR     /     {Data.Wallet:N0} CR";
                    Text(369,390,paid?(quick?"QUICK RACE":payout):save.Notice,paid?22:16,paid?Teal:Rose);
                    string extra=bonus>0?$"     /     Includes {bonus} CR first clear":"";
                    Text(369,430,paid?"PB    "+TimeLabel(Data.Best(route.Spec.RecordKey))+extra:"Retry saving before leaving this screen",18,Color.white);
                    if(paid && !quick)
                    {
                        string story=finale?"The ferry horn sounds. Three crews. One city champion.":
                            selected%4==3 && !Data.Won(selected)?"Win this crew race to take the chapter.":
                            !Data.Qualified(selected)?"For a mark, finish on the podium or earn a medal.":
                            Data.Champion?"Every route is open. Improve your best or take a free drive.":
                            "UP NEXT    /    "+routes[Data.Recommended()].Spec.title;
                        Text(369,476,story,17,Teal);
                        if(finale) Text(369,506,"PROJECT MIDNIGHT    /    Thanks for racing. The city stays open.",15,Muted);
                    }
                    Text(369,550,(gamepad?"A":"ENTER")+(paid?(quick?"    CITY EVENTS":"    GARAGE"):"    RETRY SAVE"),18,Muted);
                }
                else if(!free)
                {
                    string cue=route.Cue(metres);
                    string msg=human.Missed?"MISSED GATE   /   RESET":wrongWay?"WRONG WAY":clock<1?"GO":
                        cue;
                    if(msg!="")
                    {
                        Box(457,31,366,61,Ink);
                        CueShape(msg,476,69);
                        Text(510,43,msg,23,wrongWay||human.Missed?Rose:Teal);
                    }
                    if(human.Sector>0 && clock-human.SplitTime<4)
                    {
                        Box(457,95,366,38,Ink);
                        Text(489,101,$"SPLIT {human.Sector}    "+TimeLabel((int)(human.SplitTime*1000)),17,Teal);
                    }
                    if(debug) Text(38,292,$"Next gate {human.Next:0} m   Height {player.Centre.y:0} m",16,Color.white);
                }
                else
                {
                    if(trip.Arrived)
                    {
                        Box(26,314,313,48,Ink);
                        Text(40,324,directions,17,Teal);
                    }
                    else
                    {
                        Box(386,30,508,54,Ink);
                        CueShape(directions,405,67);
                        Text(436,43,directions,19,Teal);
                    }
                }
                if(stage==Stage.Result || (stage==Stage.Live && clock>8 && !paused && !debug)) return;
                if(stage==Stage.Grid)
                {
                    Box(355,562,570,63,Ink);
                    Text(377,570,quick?"QUICK RACE     /     "+route.Spec.title:Catalog.crews[selected/4].ToUpperInvariant()+"     /     "+route.Spec.title,17,Teal);
                    Text(377,596,route.Trial?"Solo run. Beat the target for gold.":
                        $"Grid   /   {Drivers[CrewIndex]}   +   {Drivers[CrewIndex+1]}   +   {Drivers[CrewIndex+2]}",16,Color.white);
                }
                Box(28,650,1224,44,Ink);
                if(free)
                {
                    Text(46,660,gamepad?"LB  City map      Y  Recover      UP  Garage      LEFT  Radio      START  Pause      B  Menu":
                        $"Tab  City map      {NightOptions.KeyName(6)}  Recover      {NightOptions.KeyName(10)}  Garage      {NightOptions.KeyName(12)}  Radio      {NightOptions.KeyName(8)}  Pause      Esc  Menu",17,Color.white);
                    return;
                }
                Text(46,660,gamepad?"START  Pause    Y  Recover    X  Restart    SELECT  Free drive    UP  Garage    B  Menu":
                    $"{NightOptions.KeyName(8)}  Pause     {NightOptions.KeyName(6)}  Recover     {NightOptions.KeyName(7)}  Restart     {NightOptions.KeyName(9)}  Free drive     {NightOptions.KeyName(10)}  Garage     {NightOptions.KeyName(11)}  Guide     {NightOptions.KeyName(12)}  Radio     Esc  Menu",16,Color.white,1200);
            }
            finally { GUI.matrix=old; }
        }
    }
}
