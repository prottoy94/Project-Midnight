using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // The list of races with a map, a line diagram and the climb of the chosen route.
    public sealed partial class QuayRace
    {
        const int EventRows=12;
        readonly float[] climb=new float[72];
        Course climbed;

        static void Backdrop()
        {
            Sign.Box(-600,-400,2480,1520,0,Sign.Mix(Sign.Enamel,Sign.Night,.62f));
            Sign.Shade(-600,-400,2480,900,Sign.Fade(Sign.Plate,.34f),Sign.Fade(Sign.Plate,0),true);
        }

        static void Tick(float x,float y,float s,Color32 tone)
        {
            Sign.Line(x-s*.5f,y,x-s*.12f,y+s*.38f,s*.22f,tone);
            Sign.Line(x-s*.12f,y+s*.38f,x+s*.55f,y-s*.42f,s*.22f,tone);
        }
        static void Padlock(float x,float y,Color32 tone)
        {
            Sign.Arc(x,y-3,4.4f,2.2f,180,360,tone);
            Sign.Box(x-6.5f,y-2,13,10,2.5f,tone);
        }

        void SetFilter(int index)
        {
            for(int guard=0;guard<Filters.Length && filter!=index;guard++)
            {
                Filter(1);
                if(filter==0 && index!=0 && guard>0) break;
            }
            sound.Signal();
        }

        void Atlas()
        {
            Sign.Page(10);
            var chosen=routes[selected];
            var s=chosen.Spec;
            Backdrop();
            int chapter=Mathf.Min(2,selected/4);
            string locked=quick?"":Data.Lock(selected);
            Sign.Text(44,52,quick?"Quick race":"Career",42,Sign.White,-1,5.8f);
            float after=44+SignFont.Measure(quick?"Quick race":"Career",5.8f)*.42f+22;
            Sign.Text(after,57,quick?"Any route, any time. Quick races update your best times only.":
                $"Chapter {chapter+1}, {Catalog.crews[chapter]}. Earn two marks, then win the crew race.",19,Sign.Mist);
            Wallet(1236,54);

            // Filters read as tabs. The shoulder buttons step through them.
            float x=44;
            for(int i=0;i<Filters.Length;i++)
            {
                bool any=false;
                int keep=filter;
                filter=i;
                for(int r=0;r<routes.Length && !any;r++) any=Matches(routes[r],r);
                filter=keep;
                if(!any && i!=0) continue;
                float w=SignFont.Measure(Filters[i],5.2f)*.17f+26;
                bool on=i==filter;
                if(on) Sign.Box(x,88,w,30,15,Sign.Lit);
                else Sign.Box(x,88,w,30,15,Sign.Fade(Sign.Plate,.6f));
                Sign.Text(x+w*.5f,103,Filters[i],17,on?Sign.Ink:Sign.White,0,5.2f);
                if(Sign.Hit(x,88,w,30) && !on) { SetFilter(i);return; }
                x+=w+8;
            }
            Hint(x+6,103,"Tab","RB","",Sign.Mist,15);

            int at=visible.IndexOf(selected),first=Mathf.Clamp(at/EventRows*EventRows,0,Mathf.Max(0,visible.Count-EventRows));
            for(int j=first;j<Mathf.Min(first+EventRows,visible.Count);j++)
            {
                int i=visible[j];
                var c=routes[i];
                float y=134+(j-first)*42;
                bool shut=!quick && Data.Lock(i)!="",crew=i<12 && i%4==3;
                if(Sign.Row(40,y,532,38,i==selected,300+i,out var text,out var value)) selected=i;
                if(shut && i!=selected) text=value=Sign.Fade(Sign.Mist,.7f);
                Sign.Box(48,y+7,44,24,6,shut?Sign.Fade(LineOf(c.Spec.path),.5f):LineOf(c.Spec.path));
                Sign.Text(70,y+19,c.Spec.id,15,Sign.Ink,0,6);
                Sign.Fit(106,y+19,c.Spec.title,20,196,text);
                string kind=crew && !quick?"Crew race":RuleName(c);
                Sign.Text(312,y+20,kind,16,value);
                Sign.Text(498,y+20,(c.Circuit?c.Spec.laps+" x ":"")+Km(c.Length),16,value,1);
                float mark=542;
                if(shut) Padlock(mark,y+19,value);
                else if(!quick && Data.Won(i))
                {
                    Sign.Disc(mark,y+19,9.5f,Sign.Amber);
                    Tick(mark,y+19,11,Sign.Ink);
                }
                else if(!quick && Data.Qualified(i)) Tick(mark,y+19,15,i==selected?Sign.Ink:Sign.Route);
                else if(quick && Data.Best(c.Spec.RecordKey)>0) Tick(mark,y+19,13,value);
            }
            if(visible.Count>EventRows)
                Sign.Text(306,650,$"{at+1} of {visible.Count}",16,Sign.Mist,0);

            RouteMap(chosen);
            Sign.Panel(592,424,648,240,16);
            Sign.Box(614,446,52,30,7,LineOf(s.path));
            Sign.Text(640,461,s.id,18,Sign.Ink,0,6);
            Sign.Fit(682,461,s.title,32,330,Sign.White,-1,5.6f);
            int best=Data.Best(s.RecordKey);
            float bw=Sign.Text(1216,462,best>0?Result(s,best):s.Points?"No score yet":"No time yet",19,best>0?Sign.Amber:Sign.Mist,1);
            if(best>0) Sign.Text(1208-bw,462,"Best",16,Sign.Mist,1);
            Diagram(chosen,632,503,560,-1,12);

            Climb(chosen,614,528,250,52);
            Sign.Text(614,598,chosen.Altitude<1?"Level all the way":$"{chosen.Altitude:0} m of climb",16,Sign.Mist);
            string shape=chosen.Trial?RuleName(chosen):s.format=="Circuit"?(s.laps==1?"1 lap":s.laps+" laps"):"Sprint";
            Sign.Text(888,540,$"{shape}, {Km(chosen.Total)}",20,Sign.White);
            Sign.Text(1216,540,NightOptions.Name(Preferences.weather>0?(Sky)(Preferences.weather-1):s.Weather),19,Sign.Mist,1);
            if(chosen.Trial)
            {
                string[] medal={"Gold","Silver","Bronze"};
                for(int i=0;i<3;i++)
                {
                    float mx=896+i*110;
                    Sign.Disc(mx,572,6.5f,i==0?Sign.Amber:i==1?Sign.Mist:Sign.Lines[11]);
                    Sign.Text(mx+13,572,TimeLabel((int)(s.gold*(1000+(i==0?0:i==1?100:250)))).Substring(0,8),16,Sign.White);
                }
                Sign.Text(888,598,s.Rule==RaceRule.Countdown?"Run alone. The clock counts down.":"Run alone against the clock.",16,Sign.Mist);
            }
            else
            {
                Sign.Text(888,578,$"{s.rivals} rivals",19,Sign.Mist);
                for(int i=0;i<3;i++)
                {
                    bool on=i==difficulty;
                    float w=84,px=964+i*(w+4);
                    Sign.Box(px,564,w,28,14,on?Sign.Amber:Sign.Fade(Sign.Plate,.8f));
                    Sign.Text(px+w*.5f,578,Difficulty[i],16,on?Sign.Ink:Sign.White,0,on?5.8f:0);
                    if(Sign.Hit(px,564,w,28)) { difficulty=i;sound.Signal(); }
                }
            }
            bool crewRace=selected%4==3;
            int reward=Data.Qualified(selected)?0:crewRace?Catalog.crewBonus:Catalog.firstClear;
            string goal=quick && s.Rule!=RaceRule.Race?RuleHelp[(int)s.Rule]:quick?"Start from "+CityRoads.Name(s.path[0])+" and follow the signs.":locked!=""?locked:
                reward==0?$"Replay for {book.prizes[3]} to {book.prizes[0]} credits.":
                (crewRace?"Win":chosen.Trial?"Take bronze or better":"Reach the podium")+$" for {reward} extra credits.";
            Sign.Fit(614,636,goal,18,380,locked==""?Sign.White:Sign.Alert);
            bool go=Sign.Row(1010,612,212,42,locked=="",390,out var ink,out _);
            if(locked=="") Hint(1026,633,"Enter","A","Start race",ink,19);
            else Sign.Text(1116,633,"Locked",19,Sign.Mist,0);

            float k=Hint(44,692,"Up Down","D-pad","Event",Sign.Mist,16);
            k=Hint(k,692,"Left Right","Left Right","Rival pace",Sign.Mist,16);
            Hint(k,692,"G","Y","Garage",Sign.Mist,16);
            if(go && locked=="") Grid(selected,quick);
        }

        void RouteMap(Course c)
        {
            var box=new Rect(592,134,648,278);
            Sign.Box(box.x,box.y,box.width,box.height,16,Sign.Mix(Sign.Enamel,Sign.Night,.3f));
            var inner=new Rect(box.x+4,box.y+4,box.width-8,box.height-8);
            var view=CityChart.Around(inner,c);
            chart.Highlight(c,null);
            chart.Draw(view,13,5,true);
            // Chevrons show the way round.
            float step=78/view.Zoom;
            for(float d=step*.6f;d<c.Length-step*.2f;d+=step)
            {
                var a=view.Plot(c.At(d));
                var f=(view.Plot(c.At(d+6))-a).normalized;
                var n=new Vector2(-f.y,f.x);
                for(int side=-1;side<=1;side+=2)
                {
                    var tail=a-f*4+n*(5*side);
                    Sign.Line(a.x+f.x*3,a.y+f.y*3,tail.x,tail.y,2.6f,Sign.Ink);
                }
            }
            string path=c.Spec.path;
            foreach(char node in CityRoads.Ids)
            {
                var p=view.Plot(CityRoads.Node(node));
                if(p.x<box.x+20 || p.x>box.xMax-20 || p.y<box.y+18 || p.y>box.yMax-18) continue;
                bool stop=path.IndexOf(node)>=0,start=path[0]==node;
                if(!stop) { Sign.Disc(p.x,p.y,4,Sign.Mix(Sign.Enamel,Sign.White,.45f));continue; }
                Sign.Disc(p.x,p.y,12,start?Sign.Amber:Sign.White,Sign.Ink,2);
                Sign.Text(p.x,p.y,node.ToString(),15.5f,Sign.Ink,0,6.4f);
            }
            if(named!=c) Name(c,view,box);
            foreach(var (at,name) in names)
            {
                Sign.Box(at.x,at.y,at.width,at.height,6,Sign.Fade(Sign.Enamel,.9f));
                Sign.Text(at.center.x,at.center.y,name,15,Sign.White,0);
            }
            Sign.Box(box.x,box.y,box.width,box.height,16,Sign.None,Sign.Fade(Sign.White,Sign.Bold?1:.82f),4,1.6f);
        }

        Course named;
        readonly List<(Rect,string)> names=new List<(Rect,string)>();
        // Each name goes on whichever side of its stop hides the least of the route.
        void Name(Course c,CityChart.View view,Rect box)
        {
            named=c;
            names.Clear();
            string path=c.Spec.path;
            var line=new Vector2[160];
            for(int i=0;i<line.Length;i++) line[i]=view.Plot(c.At(c.Length*i/(line.Length-1f)));
            for(int i=0;i<path.Length;i++)
            {
                if(path.IndexOf(path[i])<i) continue;
                var p=view.Plot(CityRoads.Node(path[i]));
                string name=CityRoads.Name(path[i]);
                float w=SignFont.Measure(name)*.15f+14,least=float.MaxValue;
                Rect best=default;
                for(int side=0;side<4;side++)
                {
                    var r=new Rect(side==2?p.x+16:side==3?p.x-16-w:p.x-w*.5f,side==0?p.y+15:side==1?p.y-35:p.y-10,w,20);
                    float cost=side*.4f;
                    if(r.x<box.x+8 || r.xMax>box.xMax-8 || r.y<box.y+8 || r.yMax>box.yMax-8) cost+=90;
                    foreach(var q in line) if(r.Contains(q)) cost++;
                    foreach(char other in path)
                    {
                        var q=view.Plot(CityRoads.Node(other));
                        if(q.x>r.x-12 && q.x<r.xMax+12 && q.y>r.y-12 && q.y<r.yMax+12) cost+=20;
                    }
                    foreach(var (taken,_) in names) if(taken.Overlaps(r)) cost+=30;
                    if(cost<least) { least=cost;best=r; }
                }
                names.Add((best,name));
            }
        }

        void Climb(Course c,float x,float y,float w,float h)
        {
            if(climbed!=c)
            {
                climbed=c;
                float low=float.MaxValue,high=float.MinValue;
                for(int i=0;i<climb.Length;i++)
                {
                    climb[i]=c.At(c.Length*i/(climb.Length-1f)).y;
                    low=Mathf.Min(low,climb[i]);high=Mathf.Max(high,climb[i]);
                }
                float range=Mathf.Max(60,high-low);
                for(int i=0;i<climb.Length;i++) climb[i]=(climb[i]-low)/range;
            }
            float step=w/(climb.Length-1);
            for(int i=0;i<climb.Length-1;i++)
            {
                float a=y+h-4-climb[i]*(h-8),b=y+h-4-climb[i+1]*(h-8),top=Mathf.Min(a,b);
                Sign.Shade(x+i*step,top,step+.4f,y+h-top,Sign.Fade(Sign.Route,.32f),Sign.Fade(Sign.Route,.05f),true);
                Sign.Line(x+i*step,a,x+(i+1)*step,b,2.6f,Sign.Route);
            }
        }
    }
}
