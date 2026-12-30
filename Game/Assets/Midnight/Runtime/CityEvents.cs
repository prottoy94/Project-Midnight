using System;
using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    [Serializable]
    public class EventSpec
    {
        public string id,title,path,format;
        public int laps,rivals;
        public float gold;
        // Picture and sound only. A route keeps its times in every weather.
        public string sky="Wet";
        public Sky Weather { get; private set; }=Midnight.Sky.Wet;
        // Empty for a plain race. See RaceRule.
        public string rule="";
        public RaceRule Rule { get; private set; }
        // Speed cameras count points, where more is better. Everything else counts time.
        public bool Points=>Rule==RaceRule.Cameras;
        public void Forecast()
        {
            if(Array.IndexOf(Enum.GetNames(typeof(Sky)),sky)<0) throw new ArgumentException($"Unknown weather {sky} for {id}");
            Weather=(Sky)Enum.Parse(typeof(Sky),sky);
            if(!string.IsNullOrEmpty(rule) && Array.IndexOf(Enum.GetNames(typeof(RaceRule)),rule)<0) throw new ArgumentException($"Unknown rule {rule} for {id}");
            Rule=string.IsNullOrEmpty(rule)?RaceRule.Race:(RaceRule)Enum.Parse(typeof(RaceRule),rule);
        }
        // Preserve records for the old curves in PM3. Only a through turn at D
        // changes the racing line. Starting or finishing on a straight does not.
        public string RecordKey=>path!=null && path.Length>2 &&
            (path.IndexOf(MarketRoad.Node,1,path.Length-2)>=0 || (format=="Circuit" && path[0]==MarketRoad.Node))
            ? id+"-M1" : id;
    }

    [Serializable]
    public class CityBook
    {
        public EventSpec[] events;
        public float[] pace;
        public int[] prizes;

        public static CityBook Load()
        {
            var data=Resources.Load<TextAsset>("CityEvents");
            var book=JsonUtility.FromJson<CityBook>(data.text);
            if(book.events.Length<12 || book.pace.Length!=3 || book.prizes.Length!=4)
                throw new ArgumentException("Incomplete event book");
            // Career bits refer to fixed event IDs. Appended quick races have no career bits.
            for(int i=0;i<12;i++)
                if(book.events[i].id!="R"+(i+1).ToString("00") ||
                    (i%4==3 && book.events[i].format=="Trial") || !string.IsNullOrEmpty(book.events[i].rule))
                    throw new ArgumentException("Invalid career slot "+(i+1));
            if(Array.Exists(book.pace,p=>!float.IsFinite(p) || p<=0 || p>1.25f) ||
                Array.Exists(book.prizes,v=>v<0 || v>1000000)) throw new ArgumentException("Invalid pace, prizes or garage slots");
            var ids=new HashSet<string>();
            foreach(var spec in book.events)
            {
                if(!ids.Add(spec.id)) throw new ArgumentException("Duplicate "+spec.id);
                spec.Forecast();
            }
            return book;
        }
    }

    public sealed class Course
    {
        public readonly EventSpec Spec;
        public readonly RoadLine Line;
        public readonly bool Circuit,Trial;
        public readonly int Gates;
        public readonly float Step,Total,Altitude;
        public readonly List<float> Turns=new List<float>();
        public readonly List<float> Splits=new List<float>();
        readonly List<float> bearings=new List<float>();
        readonly float[] speed;
        // Seconds that a countdown grants at the start and at every junction. Together they are a little
        // more than the silver time, so whoever gets home has a medal.
        public const float Slack=1.12f;
        public readonly float[] Grants=Array.Empty<float>();
        // Where the speed cameras of one lap stand, in metres.
        public readonly float[] Cameras=Array.Empty<float>();
        public float Camera(int index)=>Cameras[index%Cameras.Length]+Length*(index/Cameras.Length);
        public const float Start=125;
        public float Length=>Line.Length;

        public Course(EventSpec spec)
        {
            Spec=spec;
            Circuit=spec.format=="Circuit";
            Trial=spec.format=="Trial";
            string path=spec.path;
            if(string.IsNullOrWhiteSpace(spec.id) || string.IsNullOrWhiteSpace(spec.title) ||
                string.IsNullOrEmpty(path) || path.Length<2 || (!Trial && !Circuit && spec.format!="Sprint") ||
                Circuit!=(path[0]==path[path.Length-1]) || spec.laps<1 || spec.laps>5 ||
                (!Circuit && spec.laps!=1) || spec.rivals<0 || spec.rivals>3 ||
                (Trial ? spec.rivals!=0 || spec.gold<=0 : spec.rivals==0))
                throw new ArgumentException("Invalid event "+spec.id);
            // One car leaves after each lap, so the last lap is between two.
            if(spec.Rule==RaceRule.Knockout && (!Circuit || spec.laps!=spec.rivals) ||
                spec.Rule==RaceRule.Countdown && !Trial || spec.Rule==RaceRule.Cameras && Trial ||
                spec.Rule==RaceRule.Duel && (Circuit || spec.rivals!=1))
                throw new ArgumentException("The rule does not fit "+spec.id);
            var points=new List<Vector3>();
            var widths=new List<float>();
            float length=0;
            void Append(Vector3 p,float width)
            {
                if(points.Count>0)
                {
                    float d=Vector3.Distance(p,points[points.Count-1]);
                    if(d<.001f) return;
                    length+=d;
                }
                points.Add(p);
                widths.Add(width);
            }
            void Road(Street e,char from,float start,float end)
            {
                int n=Mathf.CeilToInt((end-start)/3);
                for(int i=0;i<=n;i++)
                {
                    float m=Mathf.Lerp(start,end,(float)i/n);
                    Append(e.From(from,m),MarketRoad.Width(e,from==e.Id[0]?m:e.Line.Length-m));
                }
            }
            float entry=Start;
            for(int j=0;j<path.Length-1;j++)
            {
                char a=path[j],b=path[j+1];
                var e=CityRoads.Between(a,b);
                bool last=j==path.Length-2;
                if(last && !Circuit)
                {
                    Road(e,a,entry,e.Line.Length-36);
                    break;
                }
                char next=last?path[1]:path[j+2];
                if(!CityRoads.Legal(a,b,next)) throw new ArgumentException($"{spec.id} illegal turn {a}{b}{next}");
                Vector3 centre=CityRoads.Node(b);
                Vector3 incoming=(centre-e.From(b,CityRoads.Trim)).normalized;
                Vector3 outgoing=(CityRoads.Between(b,next).From(b,CityRoads.Trim)-centre).normalized;
                float angle=Vector3.SignedAngle(incoming,outgoing,Vector3.up);
                float trim=MarketRoad.Trim(b,angle);
                Road(e,a,entry,e.Line.Length-trim);
                entry=trim;
                float width=b==MarketRoad.Node?MarketRoad.HalfWidth:CityRoads.HalfWidth;
                if(Mathf.Abs(angle)>1)
                {
                    Turns.Add(length);
                    bearings.Add(angle);
                    float radius=trim/Mathf.Tan(Mathf.Abs(angle)*Mathf.Deg2Rad/2);
                    Vector3 pivot=points[points.Count-1]+Vector3.Cross(Vector3.up,incoming)*(Mathf.Sign(angle)*radius);
                    var arm=points[points.Count-1]-pivot;
                    for(int k=1;k<=64;k++) Append(pivot+Quaternion.AngleAxis(angle*k/64,Vector3.up)*arm,width);
                }
                else Append(centre+outgoing*trim,width);
                Splits.Add(length);
            }
            if(Circuit) Road(CityRoads.Between(path[0],path[1]),path[0],entry,Start);
            Line=new RoadLine(points,widths);
            float low=points[0].y,high=low;
            foreach(var point in points) { low=Mathf.Min(low,point.y);high=Mathf.Max(high,point.y); }
            Altitude=high-low;
            Gates=Mathf.CeilToInt(Length/25);
            Step=Length/Gates;
            Total=Length*spec.laps;
            // Precompute a corner speed envelope, propagating conservative braking distances backwards.
            speed=new float[Mathf.CeilToInt(Length/4)+1];
            float cap=47;
            for(int pass=0;pass<(Circuit?2:1);pass++)
                for(int i=speed.Length-1;i>=0;i--)
                {
                    float m=Mathf.Min(Length,i*4);
                    float angle=Vector3.Angle(Line.Forward(Mathf.Max(0,m-9),5),
                        Line.Forward(Mathf.Min(Length,m+9),5))*Mathf.Deg2Rad;
                    float limit=Mathf.Clamp(Mathf.Sqrt(4.4f*18/Mathf.Max(.001f,angle)),12,47);
                    cap=Mathf.Min(limit,Mathf.Sqrt(cap*cap+32));
                    speed[i]=cap;
                }
            if(spec.Rule==RaceRule.Countdown) Grants=Share(spec.gold*Slack);
            if(spec.Rule==RaceRule.Cameras) Cameras=Spots(5);
        }

        // Seconds a quick car needs between two points, from its speed in the bends.
        float Seconds(float from,float to)
        {
            float sum=0;
            for(float m=from;m<to;m+=4) sum+=Mathf.Min(4,to-m)/Mathf.Min(43,speed[(int)(Local(m)/4)]);
            return sum;
        }
        // Splits the whole time by how long each stretch takes. The first one also covers pulling away.
        float[] Share(float whole)
        {
            const float launch=5;
            var part=new float[Splits.Count+1];
            float sum=0,from=0;
            for(int i=0;i<part.Length;i++)
            {
                float to=i<Splits.Count?Splits[i]:Length;
                sum+=part[i]=Seconds(from,to);
                from=to;
            }
            for(int i=0;i<part.Length;i++) part[i]=part[i]/sum*(whole-launch)+(i==0?launch:0);
            return part;
        }
        // The fastest place in each part of the route, away from the junctions.
        float[] Spots(int count)
        {
            var spots=new List<float>();
            float from=Length*.10f,wide=(Length*.96f-from)/count;
            for(int i=0;i<count;i++)
            {
                float middle=from+wide*(i+.5f),best=float.MinValue,at=-1;
                for(float m=from+wide*i;m<from+wide*(i+1);m+=4)
                {
                    if(Splits.Exists(s=>Mathf.Abs(s-m)<70)) continue;
                    float worth=speed[(int)(m/4)]-Mathf.Abs(m-middle)*.004f;
                    if(worth>best) { best=worth;at=m; }
                }
                if(at>0) spots.Add(at);
            }
            return spots.ToArray();
        }

        public float Local(float metres)=>Circuit?Mathf.Repeat(metres,Length):Mathf.Clamp(metres,0,Length);
        public Vector3 At(float metres,float lane=0)
        {
            float d=Local(metres);
            var result=Line.Lane(d,lane);
            if(!Circuit && metres<0) result+=Line.Forward(0)*metres;
            if(!Circuit && metres>Length) result+=Line.Forward(Length)*(metres-Length);
            return result;
        }
        public Vector3 Forward(float metres)=>Line.Forward(Local(metres));
        public float RacingLane(float metres,float lane)
        {
            float width=Line.HalfWidth(Local(metres));
            float scale=Mathf.InverseLerp(MarketRoad.HalfWidth,CityRoads.HalfWidth,width);
            return lane*Mathf.Lerp(.75f,1,scale);
        }
        public string Medal(float time)=>!Trial?"":time<=Spec.gold?"GOLD":time<=Spec.gold*1.10f?"SILVER":
            time<=Spec.gold*1.25f?"BRONZE":"FINISH";
        // The next marked turn within 200 m. -1 left, 1 right, 0 none.
        public int Turn(float distance,out float gap)
        {
            float m=Local(distance);
            for(int i=0;i<Turns.Count;i++)
            {
                gap=Turns[i]-m;
                if(gap < -44) continue;
                if(gap>200) break;
                return bearings[i]<0?-1:1;
            }
            gap=0;
            return 0;
        }
        public string Cue(float distance)
        {
            int way=Turn(distance,out float gap);
            return way==0?"":(way<0?"LEFT":"RIGHT")+(gap<5?"   NOW":$"   {gap:0} m");
        }
        public DriverCommand Drive(Vector3 position,Vector3 forward,float distance,float velocity,float lane,float top,float pace)
        {
            float look=Mathf.Clamp(8+velocity*.48f,9,32);
            Vector3 to=At(distance+look,RacingLane(distance+look,lane))-position;
            to.y=0;
            float across=Vector3.Dot(Vector3.Cross(Vector3.up,forward).normalized,to);
            float curve=2*across/Mathf.Max(4,to.sqrMagnitude);
            float steer=Mathf.Atan(2.61f*curve)*Mathf.Rad2Deg/33*(1+.0018f*velocity*velocity);
            int index=(int)(Local(distance+10)/4);
            float target=Mathf.Min(top,speed[index]*pace);
            if(Mathf.Abs(across)>look*.65f || Vector3.Dot(forward,to)<0) target=9;
            return new DriverCommand(steer,(target-velocity)*.31f,(velocity-target-.6f)*.3f);
        }
    }

    public sealed class CityProgress
    {
        public readonly Course Route;
        public int Passed { get; private set; }
        public int Recoveries { get; private set; }
        public float Finish { get; private set; }=-1;
        public float Distance { get; private set; }
        public float SplitTime { get; private set; }
        public int Sector { get; private set; }
        public bool Done=>Finish>=0;
        public bool Missed { get; private set; }
        readonly float[] laps;
        // When this car finished the lap. Only for laps that it has finished.
        public float LapClock(int lap)=>laps[lap-1];
        public int Lap=>Mathf.Min(Route.Spec.laps,1+Passed/Route.Gates);
        public float Next=>(Passed+1)*Route.Step;
        public Vector3 Target=>Route.At(Next);

        public CityProgress(Course route) { Route=route;laps=new float[route.Spec.laps]; }
        public void Sample(Vector3 last,Vector3 current,float clock,float dt)
        {
            if(Done || Missed) return;
            if((last-current).sqrMagnitude>100) { Missed=true;return; }
            Vector3 goal=Target, f=Route.Forward(Next);
            float a=Vector3.Dot(last-goal,f), b=Vector3.Dot(current-goal,f);
            if(a<0 && b>=0)
            {
                float t=-a/(b-a);
                var offset=Vector3.Lerp(last,current,t)-goal;
                if(Mathf.Abs(offset.y)>3 || Mathf.Abs(Vector3.Dot(offset,Vector3.Cross(Vector3.up,f).normalized))>
                    Route.Line.HalfWidth(Route.Local(Next))-.3f)
                { Missed=true;return; }
                Passed++;
                if(Passed%Route.Gates==0) laps[Passed/Route.Gates-1]=clock-dt*(1-t);
                if(Passed==Route.Gates*Route.Spec.laps)
                {
                    Finish=clock-dt*(1-t); Distance=Route.Total; return;
                }
            }
            float start=Passed*Route.Step;
            float progress=Vector3.Dot(current-Route.At(start),Route.Forward(start));
            if(progress>Route.Step+7 || (current-Route.At(start)).sqrMagnitude>75*75) Missed=true;
            Distance=start+Mathf.Clamp(progress,Passed==0?-25:0,Route.Step-.01f);
            if(Sector<Route.Splits.Count*Route.Spec.laps &&
                Distance>=Route.Splits[Sector%Route.Splits.Count]+Route.Length*(Sector/Route.Splits.Count))
            { Sector++;SplitTime=clock; }
        }
        public Vector3 Recover(float lane)
        {
            if(Done) return Route.At(Distance,lane);
            Recoveries++;Missed=false;Distance=Passed*Route.Step;
            return Route.At(Distance,lane);
        }
        public bool AheadOf(CityProgress other)=>Done?!other.Done||Finish<other.Finish:!other.Done&&Distance>other.Distance;
    }
}
