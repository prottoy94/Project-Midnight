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

        void Map(float x,float y,bool ferry,bool all)
        {
            const float scale=.119f;
            Box(x,y,282,170,Ink);
            float X(float world) => x+(all || ferry ? 16 : 91)+(world-1350)*scale;
            float Z(float world) => y+16+(480-world)*scale;
            for(int d=0;d<3600;d+=15)
            {
                if(all || !ferry)
                {
                    var q=QuayRoute.At(d);
                    if(d<3200) Box(X(q.X),Z(q.Z),3,3,all?Muted:Teal);
                }
                if(all || ferry)
                {
                    var p=QuayRoute.Point(d,true);
                    Box(X(p.X),Z(p.Z),3,3,all?Rose:Teal);
                }
            }
            var bay=QuayStreets.Bay;
            Box(X(bay.X)-3,Z(bay.Z)-3,9,9,Color.yellow);
            if(stage!=Stage.Garage)
            {
                if(stage==Stage.Live || stage==Stage.Grid)
                {
                    foreach(var bot in bots)
                    {
                        var q=bot.Car.Centre;
                        if(!bot.Progress.Done) Box(X(q.x)-2,Z(q.z)-2,6,6,Rose);
                    }
                }
                var v=player.Centre;
                Box(X(v.x)-3,Z(v.z)-3,8,8,Color.white);
            }
            Text(x+15,y+143,all?"YELLOW   /   GARAGE":stage==Stage.Garage?"HARBOUR DISTRICT":gamepad?"D-PAD UP   /   GARAGE":"G   /   GARAGE",14,Muted);
        }

        void GarageHud()
        {
            Box(30,28,456,658,Ink);
            Box(30,28,456,4,Teal);
            Text(56,52,"GARAGE QUAY",34,Color.white);
            Text(58,109,$"{Data.Wallet:N0} CR       /       STREET COMPACT",17,Teal);
            var names=new[]{"01    Quay Lights   /   2 laps",
                Data.FerryOpen?"02    Last Ferry   /   Sprint":"02    Finish Quay Lights to unlock",
                Data.Tyres?"Sport tyres   /   Fitted":"Sport tyres   /   600 CR",
                "Paint   /   "+new[]{"Amber","Rose","Lagoon"}[Data.Paint],
                "Volume   /   "+new[]{"Off","Low","Medium","High"}[Data.Volume],
                "Leave garage   /   Free drive"};
            for(int i=0;i<names.Length;i++)
            {
                int y=163+i*65;
                bool locked=i==1&&!Data.FerryOpen || i==2&&(Data.Tyres || Data.Wallet<GarageProfile.Price);
                var rect=new Rect(56,y,406,55);
                if(Event.current.type==EventType.MouseMove && rect.Contains(Event.current.mousePosition)) focus=i;
                var bg=focus==i?Teal:new Color(.10f,.145f,.22f);
                Box(56,y,406,55,bg);
                Text(72,y+13,names[i],i==1&&locked?18:20,focus==i?Ink:locked?Muted:Color.white);
                if(!locked && GUI.Button(rect,GUIContent.none,GUIStyle.none))
                { focus=i;Choose(i);return; }
            }
            Text(56,569,save.Notice,15,Rose);
            Text(56,611,gamepad?"D-PAD   Select     A   Confirm":"Arrows   Select     Enter   Confirm",16,Muted);
            Text(56,644,gamepad?"B   Main menu":"Esc   Main menu",16,Muted);
            bool ferry=focus==1;
            Map(962,30,ferry,false);
            Box(962,201,282,50,Ink);
            Text(977,214,"PB    "+TimeLabel(ferry?Data.SprintMs:Data.CircuitMs),17,Teal);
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
                bool free=stage==Stage.Roam;
                Map(28,28,sprint,free);
                Box(28,200,282,76,Ink);
                Text(43,208,free?"FREE DRIVE":Title,19,Teal);
                float metres=human?.Distance??0;
                string sector=sprint?(metres<900?"GARAGE QUAY":metres<1700?"FERRY PIER":
                    metres<2600?"NEON CROSS":metres<3400?"GLASS MILE":"CONTAINER YARD"):QuayRoute.District(metres);
                Text(43,239,free?$"HOME   {Vector3.Distance(player.Centre,QuayStreets.Pos(QuayStreets.Bay)):0} m":sector,16,Muted);
                Box(994,28,258,103,Ink);
                Text(1012,35,$"{player.Speed*3.6f:000}  KM/H",31,Color.white);
                string progress=sprint?$"{Mathf.Max(0,3600-metres):0} m":$"Lap {human?.Lap}/2";
                Text(1012,86,free?"G    /    Return home":$"{progress}     POS {Mathf.Max(1,place)}/4",18,Teal);
                if(paused || stage==Stage.Grid)
                {
                    Box(440,242,400,162,Ink);
                    Text(483,251,paused?"PAUSED":Mathf.CeilToInt(countdown).ToString("00"),54,Teal);
                    Text(482,347,paused?(gamepad?"START   Resume":"P    Resume"):sprint?"SPRINT    /    3.6 KM":"CIRCUIT    /    6.4 KM",20,Color.white);
                }
                else if(stage==Stage.Result)
                {
                    Box(328,140,624,410,Ink);
                    Box(328,140,624,5,Teal);
                    Text(369,173,$"FINISH    /    {place} OF 4",39,Teal);
                    Text(369,245,"YOU    "+TimeLabel(Mathf.RoundToInt(human.Finish*1000)),23,Color.white);
                    for(int i=0;i<bots.Length;i++)
                    {
                        var p=bots[i].Progress;
                        Text(370,294+i*26,"RIVAL "+(i+1)+"    "+(p.Done?TimeLabel(Mathf.RoundToInt(p.Finish*1000)):"DNF"),17,Muted);
                    }
                    Text(369,395,paid?$"+{GarageProfile.Reward(place)} CR    /    {Data.Wallet} CR":save.Notice,22,paid?Teal:Rose);
                    Text(369,435,paid?"PB    "+TimeLabel(sprint?Data.SprintMs:Data.CircuitMs):"Retry saving before leaving this screen",18,Color.white);
                    Text(369,489,(gamepad?"A":"ENTER")+(paid?"    GARAGE":"    RETRY SAVE"),18,Muted);
                }
                else if(!free)
                {
                    float bend=QuayRoute.Bend(metres,sprint);
                    string direction=sprint && metres<1200?"LEFT":"RIGHT";
                    string guide=human.Missed?"MISSED GATE   /   RESET":wrongWay?"WRONG WAY":clock<1?"GO":
                        bend<175?$"{direction}   {bend:0} m":TimeLabel(Mathf.RoundToInt(clock*1000));
                    Box(457,31,366,61,Ink);
                    Text(489,43,guide,23,wrongWay||human.Missed?Rose:Teal);
                    if(debug) Text(38,292,$"Next gate {human.Next} m    Rival {bots[0].Progress.Distance:0} m",16,Color.white);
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
