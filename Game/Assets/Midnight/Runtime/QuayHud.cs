using UnityEngine;

namespace Midnight
{
    // What the driver sees on the road. The middle of the picture stays clear. Direction
    // signs, the round speed sign and the line diagram follow the city's own signage.
    public sealed partial class QuayRace
    {
        static string TimeLabel(int ms) => ms<=0?"--:--.---":$"{ms/60000:00}:{ms/1000%60:00}.{ms%1000:000}";
        static string Km(float metres)=>$"{metres/1000:F2} km";
        static string Drivetrain(string code)=>code=="FWD"?"Front-wheel drive":code=="RWD"?"Rear-wheel drive":"All-wheel drive";
        static Color32 LineOf(string path)=>Sign.Lines[NightDistrict.Zone(CityRoads.Between(path[0],path[1]).Id)];
        float needle,standingsAt;
        int pauseRow;
        DriveConditions conditions;
        readonly int[] order4=new int[4];
        readonly string[] gaps=new string[4];
        const string ConditionsItem="Time and weather";
        static readonly string[] RaceMenu={"Resume","Restart race","Leave for a free drive",ConditionsItem,"Garage","Main menu"};
        static readonly string[] RoamMenu={"Resume","City map",ConditionsItem,"Garage","Main menu"};
        string[] PauseMenu=>stage==Stage.Roam?RoamMenu:RaceMenu;

        void PauseInput(bool up,bool down,bool select)
        {
            int n=PauseMenu.Length;
            if(up || down) { pauseRow=(pauseRow+n+(up?-1:1))%n;sound.Signal(); }
            if(select) PauseChoose(pauseRow);
        }

        void PauseChoose(int i)
        {
            string item=PauseMenu[i];
            if(item==ConditionsItem)
            {
                conditions=new DriveConditions(Preferences,EventWeather,false,CloseConditions);
                sound.Signal();
                return;
            }
            paused=false;
            Time.timeScale=1;
            input=default;
            sound.Signal();
            if(item=="Restart race") Again();
            else if(item=="City map") OpenChart();
            else if(item=="Garage") Garage();
            else if(item=="Main menu") GetComponent<PhaseOne>().Leave();
            else if(item!="Resume") Free();
        }

        void CloseConditions(bool apply)
        {
            if(apply) conditions.Apply(streets.Weather);
            conditions=null;
            WeatherStep(0);
            sound.Signal();
        }

        // A key on the keyboard or its button on the controller.
        float Hint(float x,float y,int action,string pad,string text,Color32 tone,float size=17)=>
            Sign.Key(x,y,gamepad?pad:NightOptions.KeyName(action),text,tone,size);
        float Hint(float x,float y,string key,string pad,string text,Color32 tone,float size=17)=>
            Sign.Key(x,y,gamepad?pad:key,text,tone,size);

        // Junctions of a route as stops on a line. At is the distance driven, or below zero.
        void Diagram(Course c,float x,float y,float w,float at,float r=10)
        {
            Sign.Line(x,y,x+w,y,6,Sign.Mix(Sign.Enamel,Sign.White,.34f));
            float done=at<0?1:Mathf.Clamp01((c.Circuit?Mathf.Repeat(Mathf.Min(at,c.Total-.1f),c.Length):at)/c.Length);
            if(done>.004f) Sign.Line(x,y,x+w*done,y,6,Sign.Route);
            float last=x-100;
            void Stop(char node,float part)
            {
                float p=x+w*part;
                bool tight=p-last<r*2+1;
                bool passed=part<=done;
                Sign.Disc(p,y,tight?r*.55f:r,passed?Sign.White:Sign.Mix(Sign.Enamel,Sign.White,.72f),Sign.Night,1.5f);
                if(!tight) Sign.Text(p,y,node.ToString(),r*1.36f,Sign.Ink,0,6.4f);
                last=p;
            }
            string path=c.Spec.path;
            Stop(path[0],0);
            for(int i=0;i<c.Splits.Count && i+1<path.Length;i++) Stop(path[i+1],c.Splits[i]/c.Length);
            if(!c.Circuit) Stop(path[path.Length-1],1);
        }

        void Trip(string path,float x,float y,float w)
        {
            int n=Mathf.Min(path.Length,10);
            float step=n>1?Mathf.Min(w/(n-1),46):0;
            Sign.Line(x,y,x+step*(n-1),y,6,Sign.Route);
            for(int i=0;i<n;i++)
            {
                Sign.Disc(x+i*step,y,10,Sign.White,Sign.Night,1.5f);
                Sign.Text(x+i*step,y,path[i==9 && path.Length>10?path.Length-1:i].ToString(),13.6f,Sign.Ink,0,6.4f);
            }
        }

        void Radar()
        {
            const float x=126,y=584,r=92;
            float turn=Preferences.north?0:player.transform.eulerAngles.y;
            const float zoom=.29f;
            var here=player.Centre;
            if(stage!=Stage.Roam) chart.Highlight(route,null);
            Sign.Disc(x,y,r+7,Sign.Fade(Sign.Enamel,Sign.Bold?1:.9f),Sign.White,1.8f);
            chart.Radar(x,y,r,here,turn,zoom,4.6f);
            float c=Mathf.Cos(turn*Mathf.Deg2Rad),s=Mathf.Sin(turn*Mathf.Deg2Rad);
            Vector2 Spot(Vector3 p,float limit)
            {
                float dx=p.x-here.x,dz=p.z-here.z;
                var d=new Vector2(dx*c-dz*s,-(dx*s+dz*c))*zoom;
                float far=d.magnitude;
                return new Vector2(x,y)+(far>limit?d*(limit/far):d);
            }
            if(stage==Stage.Roam)
            {
                if(traffic!=null && traffic.Open)
                    foreach(var car in traffic.Cars)
                    {
                        if(!car.Shown || car.Driver.Guest>=0 || (car.Centre-here).sqrMagnitude*zoom*zoom>(r-6)*(r-6)) continue;
                        var p=Spot(car.Centre,r);
                        Sign.Disc(p.x,p.y,3,Sign.Mist,Sign.Night,1);
                    }
                foreach(var camera in SpeedCamera.All)
                {
                    var gap=camera.At-here;
                    if(Mathf.Abs(gap.y)>60 || gap.sqrMagnitude*zoom*zoom>(r-9)*(r-9)) continue;
                    var p=Spot(camera.At,r);
                    CameraMark(p.x,p.y,7,Sign.Route,Sign.Ink);
                }
                // Rivals show at the rim too, so that they can be found.
                foreach(var other in cruisers)
                {
                    if(other.Who<0 || !other.Car || !other.Car.Shown) continue;
                    var p=Spot(other.Car.Centre,r-7);
                    Sign.Disc(p.x,p.y,6.4f,Sign.Alert,Sign.Night,1.6f);
                }
                foreach(var place in CityPlaces.All)
                {
                    var gap=place.At-here;
                    if(place==destination.Place || Mathf.Abs(gap.y)>60 || gap.sqrMagnitude*zoom*zoom>(r-9)*(r-9)) continue;
                    var p=Spot(place.At,r);
                    if(Known(place)) PlaceMark(place,p.x,p.y,place.Kind==PlaceKind.Start?6.4f:8.4f,place.Colour,Sign.Ink);
                    else
                    {
                        Sign.Disc(p.x,p.y,8,Sign.White,Sign.Night,1.4f);
                        Sign.Text(p.x,p.y,"?",13,Sign.Ink,0,6.4f);
                    }
                }
                var goal=Spot(destination=='G'?QuayStreets.Bay:destination.Spot,r-9);
                if(destination.Place!=null) PlaceMark(destination.Place,goal.x,goal.y,11,Sign.Amber,Sign.Ink);
                else
                {
                    Sign.Disc(goal.x,goal.y,11,Sign.Amber,Sign.Night,1.6f);
                    Sign.Text(goal.x,goal.y,destination.Node.ToString(),15,Sign.Ink,0,6.4f);
                }
            }
            else for(int i=0;i<Rivals;i++)
                if(!bots[i].Progress.Done && contest.Gone(i+1)==0)
                {
                    var p=Spot(bots[i].Car.Centre,r-7);
                    Sign.Disc(p.x,p.y,6.4f,Sign.Alert,Sign.Night,1.6f);
                }
            // The driver points up unless the map keeps north at the top.
            float a=(Preferences.north?player.transform.eulerAngles.y:0)*Mathf.Deg2Rad,ca=Mathf.Cos(a),sa=Mathf.Sin(a);
            void Edge(float x0,float y0,float x1,float y1,float w,Color32 tone)=>
                Sign.Line(x+x0*ca-y0*sa,y+x0*sa+y0*ca,x+x1*ca-y1*sa,y+x1*sa+y1*ca,w,tone);
            for(int pass=0;pass<2;pass++)
            {
                float w=pass==0?8.5f:4.6f;
                var tone=pass==0?Sign.Night:Sign.White;
                Edge(0,-7,-5.5f,6,w,tone);Edge(0,-7,5.5f,6,w,tone);Edge(-5.5f,6,0,3,w,tone);Edge(5.5f,6,0,3,w,tone);
            }
            float north=(Preferences.north?0:-turn)*Mathf.Deg2Rad;
            float nx=x+Mathf.Sin(north)*(r+4),ny=y-Mathf.Cos(north)*(r+4);
            Sign.Disc(nx,ny,9,Sign.White,Sign.Night,1.4f);
            Sign.Text(nx,ny,"N",12,Sign.Ink,0,7);
            string name=zone<0?"Garage Quay":NightDistrict.Names[zone];
            float width=SignFont.Measure(name)*.17f+34;
            Sign.Slab(x+r+2,660,width,28,8);
            Sign.Box(x+r+9,666,5,16,2.5f,Sign.Lines[Mathf.Max(0,zone)]);
            Sign.Text(x+r+22,674,name,17,Sign.White);
        }

        void SpeedSign()
        {
            const float x=1146,y=580,r=92;
            if(!paused) needle=Mathf.Lerp(needle,player.Rev,1-Mathf.Exp(-Time.unscaledDeltaTime*14));
            Sign.Disc(x,y,r+12,Sign.Fade(Sign.Enamel,Sign.Bold?1:.9f),Sign.White,1.8f);
            const float from=140,sweep=260;
            Sign.Arc(x,y,r-3,12,from,from+sweep,Sign.Mix(Sign.Enamel,Sign.Night,.6f));
            Sign.Arc(x,y,r-3,12,from+sweep*.86f,from+sweep,Sign.Fade(Sign.Alert,.38f));
            float full=from+sweep*Mathf.Clamp01(.06f+.94f*needle);
            Sign.Arc(x,y,r-3,12,from,Mathf.Min(full,from+sweep*.7f),Sign.White);
            Sign.Arc(x,y,r-3,12,from+sweep*.7f,Mathf.Min(full,from+sweep*.86f),Sign.Amber);
            Sign.Arc(x,y,r-3,12,from+sweep*.86f,full,Sign.Alert);
            for(int i=0;i<=10;i++)
            {
                float a=(from+sweep*i/10)*Mathf.Deg2Rad,ca=Mathf.Cos(a),sa=Mathf.Sin(a),depth=i%5==0?9:5;
                Sign.Line(x+ca*(r-13),y+sa*(r-13),x+ca*(r-13-depth),y+sa*(r-13-depth),1.7f,Sign.Mist);
            }
            Sign.Text(x,y-9,Sign.Number(Mathf.RoundToInt(player.Speed*3.6f)),68,Sign.White,0,5.8f);
            Sign.Text(x,y+30,"km/h",17,Sign.Mist,0);
            int gear=player.Gear;
            Sign.Glow(x-18,y+48,36,40,8,10,Sign.Fade(Sign.Lit,.3f));
            Sign.Box(x-18,y+48,36,40,8,Sign.Lit);
            Sign.Text(x,y+68,gear<0?"R":player.Electric?"D":Sign.Number(gear),32,Sign.Ink,0,6.2f);
            if(player.BoostCapacity<=0) return;
            // Boost sits on the rim, so it can be read with the speed.
            float left=player.BoostLeft/player.BoostCapacity;
            Sign.Arc(x,y,r+19,7,from,from+sweep,Sign.Fade(Sign.Night,.72f));
            Sign.Arc(x,y,r+19,5,from+1,from+1+(sweep-2)*left,player.Boosting?Sign.Alert:Sign.Amber);
            string cap=gamepad?(Preferences.swapPad?"A":"RB"):NightOptions.KeyName(5);
            float w=SignFont.Measure(cap)*.13f+60;
            Sign.Slab(x-w*.5f,y+105,w,24,7);
            Sign.Key(x-w*.5f+7,y+117,cap,"Boost",Sign.Amber,13);
        }

        void Standings()
        {
            if(Time.unscaledTime>=standingsAt || stage==Stage.Grid)
            {
                standingsAt=Time.unscaledTime+.2f;
                int n=Rivals+1;
                float Far(int i)=>i==0?human.Distance:bots[i-1].Progress.Distance;
                for(int i=0;i<n;i++)
                {
                    int j=i;
                    while(j>0 && contest.Ahead(i,order4[j-1])) { order4[j]=order4[j-1];j--; }
                    order4[j]=i;
                }
                for(int i=0;i<n;i++)
                {
                    float d=Far(order4[i])-human.Distance;
                    int lap=contest.Gone(order4[i]);
                    gaps[i]=lap>0?"Out":route.Spec.Points?Sign.Number(contest.Score(order4[i])):order4[i]==0 || stage==Stage.Grid?"":(d>0?"+":"-")+Sign.Number(Mathf.RoundToInt(Mathf.Abs(d)))+" m";
                }
            }
            var rule=route.Spec.Rule;
            Sign.Panel(26,26,206,84+(Rivals+1)*27+(rule==RaceRule.Race?0:rule==RaceRule.Duel?34:28),12,.88f);
            float at=42+Sign.Text(42,62,Sign.Number(Mathf.Max(1,place)),62,Sign.White,-1,6.4f);
            Sign.Text(at+5,73,"of "+Sign.Number(Rivals+1),24,Sign.Mist);
            for(int i=0;i<=Rivals;i++)
            {
                float y=113+i*27;
                bool you=order4[i]==0;
                if(you) Sign.Box(35,y-12,188,24,6,Sign.Lit);
                var tone=you?Sign.Ink:Sign.White;
                Sign.Text(52,y,Sign.Number(i+1),16,you?Sign.Ink:Sign.Mist,0,5.6f);
                bool out_=contest.Gone(order4[i])>0;
                // In a knockout the last car that is still in has to worry.
                if(rule==RaceRule.Knockout && i==contest.Still-1 && stage==Stage.Live)
                {
                    if(you) Sign.Box(35,y-12,188,24,6,Sign.Alert); else Sign.Box(35,y-12,188,24,6,Sign.Fade(Sign.Alert,.34f));
                    if(you) Sign.Text(52,y,Sign.Number(i+1),16,Sign.Ink,0,5.6f);
                }
                Sign.Text(70,y,Name(order4[i]),17,out_?Sign.Mist:tone,-1,you?6:0);
                Sign.Text(213,y,gaps[i],15,you?Sign.Ink:Sign.Mist,1);
            }
            float below=113+(Rivals+1)*27;
            if(rule==RaceRule.Knockout) Sign.Text(42,below+2,contest.LapsJudged+1>=route.Spec.laps?"Last lap, first one wins":"Last one after this lap is out",14.5f,Sign.Amber);
            else if(rule==RaceRule.Cameras) Sign.Text(42,below+2,$"Camera {Mathf.Min(contest.Passed(0)+1,contest.Cameras)} of {contest.Cameras}",15,Sign.Amber);
            else if(rule==RaceRule.Duel)
            {
                // How far the lead is from deciding the duel. The middle is level.
                float lead=Mathf.Clamp((human.Distance-bots[0].Progress.Distance)/Contest.Lead,-1,1);
                Sign.Line(44,below+2,214,below+2,8,Sign.Mix(Sign.Enamel,Sign.White,.3f));
                if(Mathf.Abs(lead)>.01f) Sign.Line(129,below+2,129+85*lead,below+2,8,lead>0?Sign.Route:Sign.Alert);
                Sign.Disc(129,below+2,5,Sign.White,Sign.Night,1.4f);
                Sign.Text(129,below+17,"200 m ahead wins",13,Sign.Mist,0);
            }
        }

        void CountdownPanel()
        {
            float left=stage==Stage.Grid?route.Grants[0]:contest.Left;
            bool short_=left<8 && stage==Stage.Live;
            Sign.Panel(26,26,206,128,12,.88f);
            Sign.Text(42,48,"Time left",18,Sign.Mist);
            Sign.Text(42,87,$"{(int)left}.{(int)(left*10)%10}",52,short_?Sign.Alert:Sign.White,-1,6);
            int next=human.Sector+1;
            if(human.Done) Sign.Text(42,130,"Home in time",16,Sign.Route);
            else if(next<route.Grants.Length)
            {
                int n=Mathf.Min(next,route.Spec.path.Length-1);
                Sign.Fit(42,130,CityRoads.Name(route.Spec.path[n]),16,120,Sign.White);
                Sign.Text(216,130,"+"+Sign.Number(Mathf.RoundToInt(route.Grants[next]))+" s",16,Sign.Amber,1);
            }
            else Sign.Text(42,130,"To the finish",16,Sign.White);
        }

        // What the rule has to say after a physics step.
        void Announce()
        {
            if(Check || Journey && !wandering) return;
            if(contest.Fallen>0) { Note(Name(contest.Fallen),contest.Still==2?"is out. Last lap":"is out");sound.Signal(true); }
            else if(contest.Added>0) { Note("+"+Sign.Number(Mathf.RoundToInt(contest.Added))+" seconds",CityRoads.Name(route.Spec.path[Mathf.Min(human.Sector,route.Spec.path.Length-1)]));sound.Signal(true); }
            else if(contest.Flash>0) { Note(Sign.Number(contest.Flash)+" km/h",$"Camera {contest.Passed(0)} of {contest.Cameras}");sound.Signal(true); }
        }

        void TrialTargets()
        {
            Sign.Panel(26,26,206,142,12,.88f);
            Sign.Text(42,50,"Beat the clock",18,Sign.White);
            float gold=route.Spec.gold,now=human.Done?human.Finish:clock;
            string[] names={"Gold","Silver","Bronze"};
            float[] limits={gold,gold*1.1f,gold*1.25f};
            for(int i=0;i<3;i++)
            {
                bool open=now<=limits[i];
                float y=82+i*28;
                Sign.Disc(50,y,7,i==0?Sign.Amber:i==1?Sign.Mist:Sign.Lines[11]);
                if(!open) Sign.Disc(50,y,4.6f,Sign.Enamel);
                Sign.Text(66,y,names[i],17,open?Sign.White:Sign.Mist);
                Sign.Text(216,y,TimeLabel((int)(limits[i]*1000)),16,open?Sign.White:Sign.Mist,1);
            }
        }

        void Clock(float metres)
        {
            Sign.Panel(988,26,266,122,12,.88f);
            Sign.Text(1006,54,stage==Stage.Grid?"00:00.000":TimeLabel(Mathf.RoundToInt((human.Done?human.Finish:clock)*1000)),36,Sign.White,-1,5.6f);
            string progress=route.Circuit?$"Lap {human.Lap} of {route.Spec.laps}":"Finish in";
            Sign.Text(1006,87,progress,17,Sign.Mist);
            Sign.Text(1238,87,Km(Mathf.Max(0,route.Total-Mathf.Max(0,metres))),18,Sign.White,1);
            const float x=1018,y=119,w=206;
            Diagram(route,x,y,w,Mathf.Max(0,metres),9);
            float Part(float d)=>x+w*Mathf.Clamp01((route.Circuit?Mathf.Repeat(Mathf.Clamp(d,0,route.Total-.1f),route.Length):d)/route.Length);
            foreach(float camera in route.Cameras) CameraMark(Part(camera),y-14,5.4f,Sign.Amber,Sign.Ink);
            if(stage==Stage.Live)
                for(int i=0;i<Rivals;i++)
                    if(!bots[i].Progress.Done && contest.Gone(i+1)==0) Sign.Disc(Part(bots[i].Progress.Distance),y-13,3.4f,Sign.Alert);
            float me=Part(Mathf.Max(0,metres));
            Sign.Line(me,y+11,me-4,y+18,3.4f,Sign.Lit);Sign.Line(me,y+11,me+4,y+18,3.4f,Sign.Lit);
        }

        void Journeying()
        {
            Sign.Panel(26,26,276,100,12,.88f);
            Sign.Text(44,52,"To",17,Sign.Mist);
            Sign.Fit(68,52,destination.Name,23,140,Sign.White);
            Sign.Text(286,52,Km(trip.Metres),18,Sign.Amber,1);
            Trip(trip.Path,56,94,212);
        }

        void NowPlaying(float x,float y,bool key)
        {
            float w=SignFont.Measure(sound.Title)*.18f+56;
            Sign.Slab(x-w,y,w,36,9);
            Note(x-w+20,y+18,Sign.Amber);
            Sign.Text(x-w+38,y+18,sound.Title,18,Sign.White);
            if(key) Sign.Key(x-w,y+54,gamepad?"Left":"N","Next track",Sign.Mist,14);
        }
        static void Note(float x,float y,Color32 tone)
        {
            Sign.Disc(x-4,y+6,3.6f,tone);Sign.Disc(x+6,y+4,3.6f,tone);
            Sign.Line(x-1.2f,y+6,x-1.2f,y-7,2,tone);Sign.Line(x+8.8f,y+4,x+8.8f,y-9,2,tone);
            Sign.Line(x-1.2f,y-7,x+8.8f,y-9,3,tone);
        }

        void Dashboard(bool free,float metres)
        {
            float scale=.9f+.1f*Preferences.hud;
            Sign.Pin(26,26,scale);
            if(free) { if(!trip.Arrived) Journeying();if(Offering && !paused) OfferCard(); }
            else if(route.Spec.Rule==RaceRule.Countdown) CountdownPanel();
            else if(route.Trial) TrialTargets();
            else Standings();
            Sign.Pin(1254,26,scale);
            if(!free) Clock(metres);
            if(Time.unscaledTime<radioUntil && Preferences.music>0) NowPlaying(1254,free?26:158,false);
            Sign.Pin(26,694,scale);
            Radar();
            Sign.Pin(1254,694,scale);
            SpeedSign();
            Sign.Rest();
        }

        // An overhead direction sign. It lights up when the turn is close.
        void Overhead(int way,string main,string side,bool near,bool alert=false,bool arrow=true)
        {
            float big=SignFont.Measure(main,5.6f)*.34f,small=SignFont.Measure(side)*.21f;
            bool shape=arrow && Preferences.shapes;
            float w=big+(side==""?0:small+20)+(shape?66:0)+48,x=640-w*.5f;
            var back=alert?Sign.Alert:near?Sign.Lit:Sign.Enamel;
            var ink=alert || near?Sign.Ink:Sign.White;
            if(near || alert) Sign.Glow(x,26,w,66,12,20,Sign.Fade(back,.4f));
            Sign.Box(x,26,w,66,12,Sign.Fade(back,near || alert || Sign.Bold?1:.92f),ink,4,1.7f);
            float at=x+24;
            if(shape) { Sign.Arrow(at+20,59,42,way,ink);at+=66; }
            Sign.Text(at,59,main,34,ink,-1,5.6f);
            if(side!="") Sign.Text(x+w-24,61,side,21,ink,1);
        }

        void Guidance(bool free,float metres)
        {
            if(free)
            {
                StreetNote();
                if(trip.Arrived)
                    Overhead(0,"Arrived",destination=='G'?"Garage at the yellow marker":destination.Name,true,false,false);
                else if(trip.Behind) Overhead(0,"Turn around",destination.Name,false,false,false);
                else if(trip.Beside) Overhead(Towards(destination.Spot),Sign.Number(Mathf.RoundToInt(trip.Gap/5)*5)+" m",destination.Name,true);
                else if(destination.Road!=null && trip.Path.Length==2 && !trip.AtJunction)
                    Overhead(0,Sign.Number(Mathf.RoundToInt(trip.Gap/10)*10)+" m","Ahead, "+destination.Name,trip.Gap<110);
                else if(trip.AtJunction) Overhead(trip.Path.Length>1?Exit(trip.Path[0],trip.Next):0,"Exit to",
                    CityRoads.Name(trip.Next),false,false,trip.Path.Length>1);
                else
                {
                    string gap=Sign.Number(Mathf.RoundToInt(trip.Gap/10)*10)+" m";
                    if(trip.Path.Length<3 && destination.Place!=null)
                    {
                        // A meet or a shop on the rim of the next junction. Say on which side.
                        int side=Towards(destination.Spot,11);
                        Overhead(side,gap,destination.Name+(side<0?", on the left":side>0?", on the right":", ahead"),trip.Gap<110);
                        return;
                    }
                    string way=trip.Path.Length<3?"Ahead":trip.Turning<0?"Left":trip.Turning>0?"Right":"Straight on";
                    Overhead(trip.Turning,gap,way+" at "+CityRoads.Name(trip.Next),trip.Turning!=0 && trip.Gap<110);
                }
                return;
            }
            if(human.Missed) Overhead(0,"Missed gate",(gamepad?"Y":NightOptions.KeyName(6))+" to recover",false,true,false);
            else if(wrongWay) Overhead(0,"Wrong way","Turn around",false,true,false);
            else if(clock<1.1f && stage==Stage.Live) Overhead(0,"Go","",true,false,false);
            else
            {
                int way=route.Turn(metres,out float gap);
                float flash=NextCamera(metres);
                if(flash<260 && (way==0 || gap>flash)) Overhead(0,Sign.Number(Mathf.RoundToInt(flash/10)*10)+" m","Speed camera",flash<90,false,false);
                else if(way!=0)
                {
                    int node=Turning(metres);
                    Overhead(way,gap<5?"Now":Sign.Number(Mathf.RoundToInt(gap/5)*5)+" m",
                        (way<0?"Left":"Right")+(node<0?"":" at "+CityRoads.Name(route.Spec.path[node])),gap<70);
                }
            }
            if(Time.unscaledTime<noteUntil) NoteBar(noteHead,noteBody);
            else if(human.Sector>0 && clock-human.SplitTime<4)
            {
                Sign.Slab(516,102,248,36,9);
                Sign.Text(534,120,"Split "+Sign.Number(human.Sector),18,Sign.Mist);
                Sign.Text(746,120,TimeLabel((int)(human.SplitTime*1000)),19,Sign.Amber,1);
            }
            if(debug) Sign.Text(38,300,$"Next gate {human.Next:0} m   Height {player.Centre.y:0} m",16,Sign.White);
        }
        float NextCamera(float metres)
        {
            int next=contest.Passed(0);
            return route.Spec.Points && next<contest.Cameras?route.Camera(next)-metres:float.MaxValue;
        }
        // A camera on its bracket.
        static void CameraMark(float x,float y,float s,Color32 back,Color32 ink)
        {
            Sign.Box(x-s,y-s*.72f,s*2,s*1.44f,s*.3f,back,Sign.Ink,0,1.2f);
            Sign.Disc(x+s*.15f,y,s*.46f,ink);
        }
        // Which way the driver has to turn, inside a junction, to reach the road out.
        int Exit(char from,char to)
        {
            var road=CityRoads.Between(from,to).Line;
            var centre=CityRoads.Node(from);
            bool start=(road.At(0)-centre).sqrMagnitude<(road.At(road.Length)-centre).sqrMagnitude;
            return Towards(road.At(start?30:road.Length-30));
        }
        int Towards(Vector3 spot,float straight=32)
        {
            var way=spot-player.Centre;
            float turn=Vector3.SignedAngle(player.transform.forward,new Vector3(way.x,0,way.z),Vector3.up);
            return Mathf.Abs(turn)<straight?0:turn<0?-1:1;
        }
        // Which junction of the path comes next.
        int Turning(float metres)
        {
            float m=route.Local(metres);
            for(int i=0;i<route.Splits.Count && i+1<route.Spec.path.Length;i++)
                if(route.Splits[i]>m-60) return i+1;
            return -1;
        }

        void StartLights()
        {
            int left=Mathf.CeilToInt(countdown);
            Sign.Panel(520,46,240,94,16);
            for(int i=0;i<3;i++)
            {
                bool on=i<=3-left;
                float x=572+i*68;
                if(on) Sign.Glow(x-24,69,48,48,24,18,Sign.Fade(Sign.Amber,.5f));
                Sign.Disc(x,93,24,on?Sign.Amber:Sign.Mix(Sign.Enamel,Sign.Night,.6f),Sign.Fade(Sign.White,.5f),1.5f);
                Sign.Text(x,93,Sign.Number(3-i),28,on?Sign.Ink:Sign.Fade(Sign.Mist,.5f),0,6);
            }
            string name=route.Spec.title;
            var rule=route.Spec.Rule;
            string info=rule!=RaceRule.Race?RuleHelp[(int)rule]:NightOptions.Name(streets.Weather.Current)+(route.Trial?". Solo run. Beat the target time for gold.":
                $". {route.Spec.format}, {Km(route.Total)} against {Name(1)}, {Name(2)} and {Name(3)}");
            if(duel>=0) name=$"{name}, {GarageBook.Current.cars[Rival(0).Car].name}";
            else if(rule!=RaceRule.Race) name=$"{name}, {RuleName(route).ToLowerInvariant()}";
            float w=Mathf.Max(SignFont.Measure(info)*.18f+50,SignFont.Measure(name,5.6f)*.36f+140),x0=640-w*.5f;
            Sign.Panel(x0,152,w,104,14);
            Sign.Box(x0+22,172,52,30,7,LineOf(route.Spec.path));
            Sign.Text(x0+48,187,duel>=0?"Duel":route.Spec.id,duel>=0?17:18,Sign.Ink,0,6);
            Sign.Text(x0+88,187,name,36,Sign.White,-1,5.6f);
            Sign.Text(x0+22,230,info,18,Sign.Mist);
        }

        void PauseScreen()
        {
            Sign.Box(-600,-400,2480,1520,0,Sign.Fade(Sign.Night,.62f));
            Sign.Page(40);
            string[] rows=PauseMenu;
            float x=440,h=100+rows.Length*54+58;
            float y=360-h*.5f;
            Sign.Panel(x,y,400,h,16,.97f);
            Sign.Text(x+34,y+52,"Paused",40,Sign.White,-1,5.8f);
            if(stage!=Stage.Roam) Sign.Fit(x+366,y+55,duel>=0?Title:route.Spec.title,19,180,Sign.Mist,1);
            else Sign.Text(x+366,y+55,DriveConditions.Clock(Daylight.Hour(Preferences,0)),22,Sign.Route,1);
            for(int i=0;i<rows.Length;i++)
            {
                float at=y+94+i*54;
                if(Sign.Over(x+28,at,344,46)) pauseRow=i;
                bool hit=Sign.Row(x+28,at,344,46,pauseRow==i,400+i,out var tone,out _);
                Sign.Text(x+48,at+23,rows[i],22,tone);
                if(hit) { pauseRow=i;PauseChoose(i);return; }
            }
            float k=Hint(x+34,y+h-34,"Enter","A","Select",Sign.Mist,15);
            Hint(k,y+h-34,8,"Start","Resume",Sign.Mist,15);
        }

        void ResultScreen()
        {
            Sign.Page(50+selected);
            Sign.Box(-600,-400,2480,1520,0,Sign.Fade(Sign.Night,.45f));
            float slide=Sign.Rise();
            Sign.Alpha=slide;
            Sign.Shift(0,(1-slide)*26);
            Sign.Panel(300,72,680,566,18,.96f);
            var rule=route.Spec.Rule;
            bool win=route.Trial?contest.Cleared && route.Medal(human.Finish)=="GOLD":place==1;
            string head=finale?"Harbour Crown":rule==RaceRule.Countdown && !contest.Cleared?"Out of time":rule==RaceRule.Knockout && contest.Gone(0)>0 && place>2?"Knocked out":
                duel>=0?place==1?"You win":Name(1)+" wins":route.Trial?new[]{"Gold","Silver","Bronze","Finished"}[System.Array.IndexOf(new[]{"GOLD","SILVER","BRONZE","FINISH"},route.Medal(human.Finish))]:
                place==1?"First":place==2?"Second":place==3?"Third":"Fourth";
            if(win) Sign.Text(338,136,head,76,Sign.Fade(Sign.Amber,.5f),-1,6,1);
            Sign.Text(338,136,head,76,win?Sign.Amber:Sign.White,-1,6);
            Sign.Text(340,192,Title,20,Sign.Mist);
            Sign.Text(944,192,rule!=RaceRule.Race?Rules[(int)rule]:quick?"Quick race":Catalog.crews[selected/4],19,Sign.Mist,1);
            float y=236;
            if(route.Trial)
            {
                Entry(y,1,"You",human.Done?TimeLabel(Mathf.RoundToInt(human.Finish*1000)):Sign.Number(Mathf.RoundToInt(route.Total-human.Distance))+" m to go",true);
                Sign.Text(358,y+46,"Gold target",18,Sign.Mist);
                Sign.Text(922,y+46,TimeLabel((int)(route.Spec.gold*1000)),20,Sign.White,1);
                if(human.Sector>0) Sign.Text(358,y+80,$"Split {human.Sector}",18,Sign.Mist);
                if(human.Sector>0) Sign.Text(922,y+80,TimeLabel((int)(human.SplitTime*1000)),20,Sign.White,1);
            }
            else
            {
                for(int racer=0;racer<=Rivals;racer++)
                {
                    int at=1;
                    for(int other=0;other<=Rivals;other++)
                        if(contest.Ahead(other,racer) || other<racer && !contest.Ahead(racer,other) && other!=racer) at++;
                    var p=racer==0?human:bots[racer-1].Progress;
                    string line=route.Spec.Points?Sign.Number(contest.Score(racer))+" km/h":contest.Gone(racer)>0?"Out after lap "+Sign.Number(contest.Gone(racer)):
                        p.Done?TimeLabel(Mathf.RoundToInt(p.Finish*1000)):Sign.Number(Mathf.RoundToInt(Mathf.Max(0,route.Total-p.Distance)))+" m to go";
                    Entry(y+(at-1)*40,at,Name(racer),line,racer==0);
                }
            }
            Sign.Box(338,410,604,2,1,Sign.Fade(Sign.White,.25f));
            if(!paid) Sign.Text(340,446,save.Notice,19,Sign.Alert);
            else if(duel>=0) Sign.Text(340,446,$"{Beaten()} of {StreetRival.All.Length} drivers beaten. Duels pay no credits.",19,Sign.Mist);
            else if(quick) Sign.Text(340,446,contest.Cleared?"Quick races update your best only.":"Reach the finish to set a best.",19,Sign.Mist);
            else
            {
                // Count the prize up once, unless transitions are off.
                float t=Sign.Instant || Preferences.still?1:Mathf.Clamp01((Sign.Age-.35f)/.9f);
                t=1-(1-t)*(1-t);
                float w=Sign.Text(340,448,$"+{Mathf.RoundToInt(earned*t):N0}",38,Sign.Amber,-1,5.8f);
                Sign.Text(348+w,454,bonus>0?$"credits, with {bonus} for a first clear":"credits",18,Sign.Mist);
                Sign.Text(942,454,$"{Data.Wallet:N0} in the wallet",18,Sign.White,1);
            }
            if(duel>=0)
            {
                int wins=Data.Best(StreetRival.All[duel].Record);
                Sign.Text(340,498,wins==0?$"You have not beaten {Name(1)} yet.":$"You have beaten {Name(1)} {(wins==1?"once":Sign.Number(wins)+" times")}.",20,Sign.White);
            }
            else
            {
                int best=Data.Best(route.Spec.RecordKey);
                Sign.Text(340,498,"Your best",18,Sign.Mist);
                Sign.Text(432,498,best>0?Result(route.Spec,best):"None yet",20,Sign.White);
            }
            if(paid && !quick)
            {
                string story=finale?"The ferry horn sounds. Three crews. One city champion.":
                    selected%4==3 && !Data.Won(selected)?"Win this crew race to take the chapter.":
                    !Data.Qualified(selected)?"For a mark, finish on the podium or earn a medal.":
                    Data.Champion?"Every route is open. Improve your best or take a free drive.":
                    "Next up: "+routes[Data.Recommended()].Spec.title;
                Sign.Text(340,536,story,19,Sign.White);
                if(finale) Sign.Text(340,562,"Thanks for racing. The city stays open.",17,Sign.Mist);
            }
            string next=!paid?"Try saving again":street?"Back to the street":quick?"City events":"Back to the garage";
            if(Sign.Over(338,578,370,44)) resultRow=0; else if(Sign.Over(720,578,222,44)) resultRow=1;
            bool go=Sign.Row(338,578,370,44,resultRow==0,500,out var ink,out _);
            if(resultRow==0) Hint(356,600,"Enter","A",next,ink,19); else Sign.Text(362,600,next,19,ink);
            bool again=Sign.Row(720,578,222,44,resultRow==1,501,out ink,out _);
            if(resultRow==1) Hint(738,600,"Enter","A","Race again",ink,19); else Hint(738,600,7,"X","Race again",ink,19);
            Sign.Alpha=1;
            Sign.Rest();
            if(again) Again(); else if(go) LeaveResult();

            void Entry(float at,int number,string name,string time,bool you)
            {
                if(you) Sign.Box(338,at-18,604,36,8,Sign.Lit);
                var tone=you?Sign.Ink:Sign.White;
                Sign.Text(366,at,Sign.Number(number),20,tone,0,6);
                Sign.Text(396,at,name,21,tone,-1,you?6:0);
                Sign.Text(922,at,time,20,tone,1,you?5.8f:0);
            }
        }
        int resultRow;
        int Beaten() { int n=0;foreach(var rival in StreetRival.All) if(Data.Best(rival.Record)>0) n++;return n; }

        void OnGUI()
        {
            if(Curtain.Up && !Check) { Curtain.Draw();return; }
            if(Check || !player) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(study || bare) return;
#endif
            Sign.Begin();
            try { Screens(); }
            finally { Sign.End(); }
        }

        void Screens()
        {
            if(conditions!=null) { conditions.Draw(gamepad);return; }
            if(planning) { WorldMap();return; }
            if(stage==Stage.Garage) { GarageHud();return; }
            if(stage==Stage.Workshop) { WorkshopHud();return; }
            if(stage==Stage.Atlas) { Atlas();return; }
            if(stage==Stage.Result) { ResultScreen();return; }
            bool free=stage==Stage.Roam;
            float metres=human?.Distance??0;
            if(!paused) Sign.Page(free?30:31);
            if(free) Navigation();
            Dashboard(free,metres);
            if(paused) { PauseScreen();return; }
            if(stage==Stage.Grid) StartLights();
            else Guidance(free,metres);
            // Prompts leave the screen once the car is moving.
            if(stage==Stage.Live && clock>6 && !debug || free && player.Speed>4 && Sign.Age>9) return;
            // The strip is as wide as the prompts were in the last frame.
            float x=640-prompts*.5f;
            Sign.Slab(x-14,656,prompts+28,36,10);
            float left=x;
            if(free)
            {
                x=Hint(x,674,"Tab","LB","City map",Sign.White,16);
                x=Hint(x,674,6,"Y","Recover",Sign.White,16);
                x=Hint(x,674,10,"Up","Garage",Sign.White,16);
                prompts=Hint(x,674,8,"Start","Pause",Sign.White,16)-22-left;
                return;
            }
            x=Hint(x,674,8,"Start","Pause",Sign.White,16);
            x=Hint(x,674,6,"Y","Recover",Sign.White,16);
            x=Hint(x,674,7,"X","Restart",Sign.White,16);
            prompts=Hint(x,674,11,"Right","Racing line",Sign.White,16)-22-left;
        }
        float prompts=500;
    }
}
