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


        Texture2D[] maps;
        float navigationAt;
        string directions;
        static readonly string[] Difficulty={"Relaxed","Sport","Expert"};
        static Vector2 Pixel(Vector3 p)=>new Vector2((p.x-1080)*.25f,(p.z+720)*.25f);
        void PrepareMaps()
        {
            if(Check) return;
            maps=new Texture2D[routes.Length+1];
            for(int i=0;i<maps.Length;i++)
            {
                var texture=maps[i]=new Texture2D(600,560,TextureFormat.RGBA32,true);
                var pixels=new Color32[600*560];
                void Stroke(RoadLine path,Color32 color,int width)
                {
                    for(float d=0;d<path.Length;d+=2)
                    {
                        var pos=Pixel(path.At(d));
                        int x=Mathf.RoundToInt(pos.x),y=Mathf.RoundToInt(pos.y);
                        for(int row=-width;row<=width;row++)
                            for(int col=-width;col<=width;col++)
                                if((uint)(x+col)<600 && (uint)(y+row)<560)
                                    pixels[(y+row)*600+x+col]=color;
                    }
                }
                foreach(var e in CityRoads.Links)
                    Stroke(e.Line,e.Level==Deck.Street?new Color32(82,104,143,255):new Color32(155,113,180,255),2);
                if(i<routes.Length) Stroke(routes[i].Line,Teal,3);
                texture.SetPixels32(pixels);
                texture.Apply(true,true);
            }
        }

        void ReleaseMaps()
        {
            if(maps!=null) foreach(var m in maps) if(m) Destroy(m);
        }

        void Map(float x,float y,int index)
        {
            Box(x,y,282,170,Ink);
            GUI.DrawTexture(new Rect(x+47,y+4,186,162),maps[index]);
            void Marker(Vector3 p,Color c,float r)
            {
                var q=Pixel(p);
                Box(x+47+q.x*186/600-r,y+166-q.y*162/560-r,r*2,r*2,c);
            }
            Marker(QuayStreets.Bay,Color.yellow,4);
            if(stage==Stage.Garage) return;
            if(stage==Stage.Live || stage==Stage.Grid)
                for(int i=0;i<Rivals;i++) if(!bots[i].Progress.Done) Marker(bots[i].Car.Centre,Rose,3);
            Marker(player.Centre,Color.white,4);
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
            Text(42,94,"EVENT",14,Muted);
            Text(333,94,quick?"FORMAT":"CAREER",14,Muted);
            Text(465,94,"DISTANCE",14,Muted);
            int first=selected/12*12;
            for(int i=first;i<Mathf.Min(first+12,routes.Length);i++)
            {
                var c=routes[i];
                int y=124+(i-first)*41;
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
            GUI.DrawTexture(new Rect(632,45,580,436),maps[selected]);
            Vector2 Plot(Vector3 p)
            {
                var q=Pixel(p);
                return new Vector2(632+q.x*580/600,481-q.y*436/560);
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
            for(char node='A';node<='I';node++)
            {
                var m=Plot(CityRoads.Node(node));
                Box(m.x-11,m.y-12,22,24,s.path[0]==node?Rose:Ink);
                Text(m.x-8,m.y-13,node.ToString(),16,Color.white);
                string name=CityRoads.Name(node);
                Box(m.x-59,m.y+13,119,22,Ink);
                Text(m.x-name.Length*3.6f-3,m.y+12,name,14,Muted);
            }
            Text(637,483,string.Join("  >  ",s.path.ToCharArray()),19,Teal);
            Text(1000,487,"PB   "+TimeLabel(Data.Best(s.id)),18,Color.white);
            Text(637,530,chosen.Trial?$"GOLD   {TimeLabel((int)(s.gold*1000))}     /     SILVER   {TimeLabel((int)(s.gold*1100))}     /     BRONZE   {TimeLabel((int)(s.gold*1250))}":
                $"RIVALS    {s.rivals}       /       PACE    {Difficulty[difficulty].ToUpperInvariant()}",16,Color.white);
            int reward=Data.Qualified(selected)?0:crew?Catalog.crewBonus:Catalog.firstClear;
            string goal=locked!=""?locked:reward==0?"Replay":(crew?"Win":chosen.Trial?"Bronze or better":"Podium")+$"   +{reward} CR";
            Text(637,562,quick?"TEAL   Route      /      PURPLE   Bypass and tunnel      /      PINK   Start":
                $"{s.format}    /    {goal}    /    Finish {book.prizes[3]} to {book.prizes[0]} CR",15,locked==""?Muted:Rose);
            if(!quick) Text(40,614,"Earn two marks per chapter on different routes, then win the crew race.",15,Teal);
            if(routes.Length>12 && GUI.Button(new Rect(722,639,170,40),"Next page"))
                selected=first+12<routes.Length?first+12:0;
            Text(40,647,gamepad?"D-PAD   Event and pace       Y   Garage":"Up / Down   Event        Left / Right   Pace        G   Garage",17,Muted);
            if(Button(939,635,301,49,locked!=""?"LOCKED":gamepad?"A     START EVENT":"ENTER     START EVENT",locked==""))
                Grid(selected,quick);
        }

        void Navigation()
        {
            if(Time.unscaledTime<navigationAt) return;
            navigationAt=Time.unscaledTime+.4f;
            var pos=player.Centre;
            if(Vector3.Distance(pos,CityRoads.Node('G'))<100)
            {
                directions="GARAGE   /   YELLOW MARKER";
                return;
            }
            var road=CityRoads.Closest(pos,out float d);
            bool forward=Vector3.Dot(road.Line.Forward(d),player.transform.forward)>=0;
            char next=road.Id[forward?1:0];
            string path=CityRoads.Directions(next,'G',road.Other(next));
            float left=forward?road.Line.Length-d:d;
            string turn="GARAGE";
            if(path.Length>1)
            {
                var a=CityRoads.Node(next)-road.From(next,50);
                var b=CityRoads.Between(next,path[1]).From(next,50)-CityRoads.Node(next);
                float angle=Vector3.SignedAngle(a,b,Vector3.up);
                turn=Mathf.Abs(angle)<25?"STRAIGHT":angle>0?"RIGHT":"LEFT";
            }
            directions=$"{turn}   {left:0} m    /    {CityRoads.Name(next)}";
        }

        void OnGUI()
        {
            if(Check || !player) return;
            if(label==null) label=new GUIStyle(GUI.skin.label){clipping=TextClipping.Clip};
            var old=GUI.matrix;
            float s=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-s*1280)/2,(Screen.height-s*720)/2,0),
                Quaternion.identity,new Vector3(s,s,1));
            try
            {
                if(stage==Stage.Garage) { GarageHud();return; }
                if(stage==Stage.Workshop) { WorkshopHud();return; }
                if(stage==Stage.Atlas) { Atlas();return; }
                bool free=stage==Stage.Roam;
                Map(28,28,free?routes.Length:selected);
                Box(28,200,282,76,Ink);
                Text(43,208,free?"FREE DRIVE":Title,18,Teal);
                float metres=human?.Distance??0;
                Text(43,239,free?$"HOME   {Vector3.Distance(player.Centre,QuayStreets.Bay):0} m":
                    route.Trial?$"GOLD   {TimeLabel((int)(route.Spec.gold*1000))}":quick?"QUICK RACE":"CAREER    /    "+Catalog.crews[selected/4],16,Muted);
                Box(994,28,258,103,Ink);
                Text(1012,35,$"{player.Speed*3.6f:000}  KM/H",31,Color.white);
                string progress=route.Circuit?$"Lap {human?.Lap}/{route.Spec.laps}":$"{Mathf.Max(0,route.Total-metres):0} m";
                Text(1012,86,free?"G    /    Return home":progress+(route.Trial?"    SOLO":$"     POS {Mathf.Max(1,place)}/{Rivals+1}"),18,Teal);
                if(player.BoostCapacity>0)
                {
                    Box(994,131,258,42,Ink);
                    Text(1012,134,gamepad?"RB":"SHIFT",15,Muted);
                    Box(1082,144,150,9,Row);
                    Box(1082,144,150*player.BoostLeft/player.BoostCapacity,9,player.Boosting?Rose:Teal);
                }
                if(paused || stage==Stage.Grid)
                {
                    Box(440,242,400,162,Ink);
                    Text(483,251,paused?"PAUSED":Mathf.CeilToInt(countdown).ToString("00"),54,Teal);
                    Text(482,347,paused?(gamepad?"START   Resume":"P    Resume"):$"{route.Spec.format.ToUpperInvariant()}    /    {route.Total/1000:F2} KM",20,Color.white);
                }
                else if(stage==Stage.Result)
                {
                    Box(328,140,624,470,Ink);
                    Box(328,140,624,5,Teal);
                    string result=route.Trial?route.Medal(human.Finish):$"{place} OF {Rivals+1}";
                    Text(369,173,finale?"HARBOUR CROWN":"FINISH    /    "+result,39,Teal);
                    Text(369,245,(finale?"CITY CHAMPION     ":"YOU    ")+TimeLabel(Mathf.RoundToInt(human.Finish*1000)),23,Color.white);
                    for(int i=0;i<Rivals;i++)
                    {
                        var p=bots[i].Progress;
                        Text(370,294+i*26,"RIVAL "+(i+1)+"    "+(p.Done?TimeLabel(Mathf.RoundToInt(p.Finish*1000)):"Behind"),17,Muted);
                    }
                    if(route.Trial)
                        Text(370,309,$"SPLITS  {human.Sector}     LAST  "+TimeLabel((int)(human.SplitTime*1000)),18,Muted);
                    string payout=$"+{earned:N0} CR     /     {Data.Wallet:N0} CR";
                    Text(369,390,paid?(quick?"QUICK RACE":payout):save.Notice,paid?22:16,paid?Teal:Rose);
                    string extra=bonus>0?$"     /     Includes {bonus} CR first clear":"";
                    Text(369,430,paid?"PB    "+TimeLabel(Data.Best(route.Spec.id))+extra:"Retry saving before leaving this screen",18,Color.white);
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
                        cue!=""?cue:TimeLabel(Mathf.RoundToInt(clock*1000));
                    Box(457,31,366,61,Ink);
                    Text(489,43,msg,23,wrongWay||human.Missed?Rose:Teal);
                    if(human.Sector>0 && clock-human.SplitTime<4)
                    {
                        Box(457,95,366,38,Ink);
                        Text(489,101,$"SPLIT {human.Sector}    "+TimeLabel((int)(human.SplitTime*1000)),17,Teal);
                    }
                    if(debug) Text(38,292,$"Next gate {human.Next:0} m   Height {player.Centre.y:0} m",16,Color.white);
                }
                else
                {
                    Navigation();
                    Box(386,30,508,54,Ink);
                    Text(408,43,directions,19,Teal);
                }
                if(stage==Stage.Result || (stage==Stage.Live && clock>8 && !paused && !debug)) return;
                Box(28,650,1224,44,Ink);
                Text(46,660,gamepad?"START  Pause    Y  Recover    X  Restart    SELECT  Free drive    UP  Garage    B  Menu":
                    "P  Pause      R  Recover      T  Restart      F  Free drive      G  Garage      F3  Guide      Esc  Menu",18,Color.white);
            }
            finally { GUI.matrix=old; }
        }
    }
}
