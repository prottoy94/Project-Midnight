using System;
using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Arc-length sampling is shared by the pavement, overlays, navigation and drivers.
    public sealed class RoadLine
    {
        public readonly Vector3[] Points;
        readonly float[] lengths;
        readonly float[] widths;
        public Bounds Extent { get; }
        public float Length => lengths[lengths.Length-1];

        public RoadLine(List<Vector3> points,List<float> halfWidths=null)
        {
            if(halfWidths!=null && halfWidths.Count!=points.Count) throw new ArgumentException("Missing road widths");
            widths=halfWidths?.ToArray();
            if(points.Count<2) throw new ArgumentException("Road needs two endpoints");
            Points=points.ToArray();
            var bounds=new Bounds(Points[0],Vector3.zero);
            foreach(var point in Points) bounds.Encapsulate(point);
            Extent=bounds;
            lengths=new float[Points.Length];
            for(int i=1;i<Points.Length;i++)
            {
                float gap=Vector3.Distance(Points[i-1],Points[i]);
                if(gap<.0001f || !float.IsFinite(gap)) throw new ArgumentException("Invalid segment "+i);
                lengths[i]=lengths[i-1]+gap;
            }
        }

        int Segment(float m,out float t)
        {
            int a=0,b=Points.Length-1;
            while(b-a>1)
            {
                int mid=(a+b)/2;
                if(lengths[mid]<m) a=mid;
                else b=mid;
            }
            t=Mathf.Clamp01((m-lengths[a])/(lengths[b]-lengths[a]));
            return a;
        }

        public Vector3 At(float m)
        {
            int a=Segment(m,out float t);
            return Vector3.Lerp(Points[a],Points[a+1],t);
        }

        public float HalfWidth(float m)
        {
            if(widths==null) return CityRoads.HalfWidth;
            int a=Segment(m,out float t);
            return Mathf.Lerp(widths[a],widths[a+1],t);
        }

        public Vector3 Forward(float m,float radius=2) => (At(m+radius)-At(m-radius)).normalized;
        public Vector3 Side(float m) => Vector3.Cross(Vector3.up,Forward(m)).normalized;
        public Vector3 Lane(float m,float offset) => At(m)+Side(m)*offset;
        public Vector3 Directed(float m,bool reverse) => At(reverse?Length-m:m);
        public float Nearest(Vector3 pos,out float squared)
        {
            float result=0;
            squared=float.PositiveInfinity;
            for(int k=1;k<Points.Length;k++)
            {
                Vector3 delta=Points[k]-Points[k-1];
                float t=Mathf.Clamp01(Vector3.Dot(pos-Points[k-1],delta)/delta.sqrMagnitude);
                float d=(Points[k-1]+delta*t-pos).sqrMagnitude;
                if(d>=squared) continue;
                squared=d;
                result=Mathf.Lerp(lengths[k-1],lengths[k],t);
            }
            return result;
        }
    }

    public enum Deck { Street, Bypass, Tunnel }

    public sealed class Street
    {
        public readonly string Id;
        public readonly RoadLine Line;
        public readonly Deck Level;
        public Street(string id,RoadLine line,Deck level) { Id=id;Line=line;Level=level; }
        public Vector3 From(char node,float m) => Line.Directed(m,Id[1]==node);
        public char Other(char node) => node==Id[0]?Id[1]:Id[0];
    }

    public static class CityRoads
    {
        public const float HalfWidth=14, Junction=100, Trim=83;
        public static readonly string[] Names={"Ridge Gate","Shrine Bend","Lookout","Night Market",
            "Neon Cross","Glass Mile","Garage Quay","Ferry Pier","Container Yard",
            "Old Town","Tin Street","Canal Steps","Paper Mill","Quarry Bend",
            "Akari Pass","Cloud Peak","North Point","East Marina","Ocean Park",
            "Breakwater","Beacon Hill","Terminal One","Cargo Gate","Hangar West",
            "South Runway","Tea House",
            // The alphabet is used up, so later junctions carry the digits 1 to 9.
            "Dragon Gate","Tortoise Gate","Tiger Gate","Phoenix Gate","Lantern Summit",
            "Maple Rise","Mirror Lake","Moon Terrace","Crane Saddle",
            // Then Greek capitals for the Cyberpunk District.
            "Floodgate","Aurora Deck","Reactor Quay","Static Heights"};
        public static readonly Vector3[] Nodes={
            new Vector3(1330,51,1350),new Vector3(2280,38,1350),new Vector3(3210,57,1350),
            new Vector3(1380,0,420),new Vector3(2220,0,420),new Vector3(3180,0,420),
            new Vector3(1380,0,-400),new Vector3(2220,0,-400),new Vector3(3180,0,-400),
            new Vector3(-510,34,1630),new Vector3(370,8,420),new Vector3(-500,0,-760),
            new Vector3(-1280,20,420),new Vector3(100,116,2890),new Vector3(1880,185,3320),
            new Vector3(3600,155,2800),new Vector3(5020,65,2040),new Vector3(4740,4,560),
            new Vector3(4680,6,-690),new Vector3(6210,6,-280),new Vector3(6420,50,1460),
            new Vector3(4230,0,-2150),new Vector3(2100,0,-2250),new Vector3(160,0,-2120),
            new Vector3(2030,0,-3290),new Vector3(2290,101,2230),
            new Vector3(-1930,26,470),new Vector3(-2330,60,1170),new Vector3(-2830,42,540),
            new Vector3(-2370,4,-140),new Vector3(-1390,232,2330),
            new Vector3(-1150,250,3130),new Vector3(330,166,4230),new Vector3(250,270,3600),new Vector3(1480,212,3960),
            new Vector3(-2330,6,-1290),new Vector3(-1640,40,-2090),new Vector3(-2540,6,-2990),new Vector3(-3500,40,-2170)};
        const string Alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ123456789ΔΛΣΨ";
        // Every junction in the order of Nodes. Compare positions with Index, never the characters.
        public static readonly string Ids=Alphabet.Substring(0,Nodes.Length);
        public static int Index(char id)=>Ids.IndexOf(id);
        public static readonly Rect MapBounds;
        public static readonly List<Street> Links=new List<Street>();
        public static Vector3 Node(char id)=>Nodes[Index(id)];
        public static string Name(char id)=>Names[Index(id)];

        static CityRoads()
        {
            // Horizontal deflections are zero near each junction. Each link can be reversed.
            Add("AB",124); Add("BC",-90);
            Add("AD",112); Add("BE",-75); Add("CF",-124);
            Add("DE",-40); Add("EF",-47);
            Add("DG",0); Add("EH",47); Add("FI",-64);
            Add("GH",31); Add("HI",-59);
            Add("DF",0,Deck.Bypass);
            Add("GI",0,Deck.Tunnel);

            // The four outer loops share the original junctions. Keep a level
            // approach at both ends for grids, overlays and reverse travel.
            Add("JK",96); Add("KL",94); Add("LM",-168); Add("MJ",130);
            Add("MK",-108); Add("KD",76); Add("JA",-117); CanalRoad();
            Add("JN",-146); Add("NO",205); Add("OP",-195); Add("PQ",171);
            Add("NA",215); Add("BZ",62); Add("ZO",-122); Add("ZP",147); Add("PC",170);
            Add("CQ",115); Add("QR",-160); Add("RS",-110); Add("ST",112); Add("TU",-128);
            Add("UQ",175); Add("RT",-120); Add("RF",86); Add("IS",92);
            Add("LX",-135); Add("XW",74); Add("WV",-65); Add("SV",135);
            Add("XY",-124); Add("YV",150); Add("YW",-33);

            // Chinatown stands on four gates west of Paper Mill. Its north gate
            // opens onto the climb to Lantern Summit.
            Add("M1",34); Add("12",-46); Add("13",26); Add("14",38);
            Add("23",-44); Add("34",52); Add("4L",-120);
            Winding("25",140,new[]{
                new Vector3(-2290,90,1400),new Vector3(-2110,110,1486),new Vector3(-1735,62,1500),new Vector3(-1690,50,1610),
                new Vector3(-1790,70,1650),new Vector3(-2330,60,1640),new Vector3(-2480,46,1700),new Vector3(-2440,46,1800),
                new Vector3(-1990,90,1800),new Vector3(-1760,46,1850),new Vector3(-1790,46,1945),new Vector3(-2180,80,1950),
                new Vector3(-2385,46,2035),new Vector3(-2340,46,2130),new Vector3(-1960,120,2110),new Vector3(-1700,110,2210)});
            Winding("5N",178,new[]{
                new Vector3(-1160,120,2440),new Vector3(-1010,85,2690),new Vector3(-800,90,2720),new Vector3(-610,95,2560),
                new Vector3(-360,110,2560),new Vector3(-210,110,2800)});

            // North Crest. The high road runs along the ridge from Maple Rise to Crane
            // Saddle, the low road crosses the gorge and follows the lake.
            Winding("56",241,new[]{new Vector3(-1480,120,2575),new Vector3(-1270,130,2840)});
            Winding("68",262,new[]{new Vector3(-820,300,3180),new Vector3(-480,320,3360),new Vector3(-120,300,3400)},CrestHalf);
            Winding("89",256,new[]{new Vector3(560,300,3590),new Vector3(860,280,3780),new Vector3(1180,300,3800)},CrestHalf);
            Winding("9O",198,new[]{new Vector3(1650,90,3900),new Vector3(1790,90,3720),new Vector3(1930,80,3620)});
            Winding("67",206,new[]{
                new Vector3(-1125,100,3380),new Vector3(-900,90,3490),new Vector3(-800,80,3700),new Vector3(-430,110,3735),
                new Vector3(-330,130,3900),new Vector3(-60,150,4040),new Vector3(120,110,4215)});
            Winding("79",172,new[]{new Vector3(620,240,4258),new Vector3(905,220,4274),new Vector3(1175,120,4205),new Vector3(1300,90,4070)});
            Winding("87",218,new[]{
                new Vector3(100,60,3800),new Vector3(450,49,3796),new Vector3(460,49,3900),new Vector3(92,49,3902),
                new Vector3(82,49,4004),new Vector3(330,80,4004)});

            // The Cyberpunk District stands in the sea west of the airport. A causeway and a
            // climbing bridge lead to it. The sky deck crosses the street at its heart.
            Add("4Δ",-52); Add("LΛ",116);
            Winding("ΔΣ",6,new[]{new Vector3(-2225,420,-1730),new Vector3(-2640,430,-2260),new Vector3(-2520,380,-2660)},HalfWidth);
            Winding("ΨΛ",40,new[]{new Vector3(-2960,420,-2150),new Vector3(-2400,520,-1985),new Vector3(-2030,420,-2120)},HalfWidth);
            Winding("ΛΣ",26,new[]{new Vector3(-1590,320,-2640),new Vector3(-1790,290,-3020),new Vector3(-2130,300,-2965)},HalfWidth);
            Winding("ΣΨ",20,new[]{new Vector3(-3060,290,-3060),new Vector3(-3560,300,-2890)},HalfWidth);
            Winding("ΨΔ",28,new[]{new Vector3(-3470,290,-1640),new Vector3(-3190,290,-1270),new Vector3(-2760,320,-1330)},HalfWidth);

            var bounds=Links[0].Line.Extent;
            foreach(var link in Links) bounds.Encapsulate(link.Line.Extent);
            MapBounds=Rect.MinMaxRect(bounds.min.x-300,bounds.min.z-300,bounds.max.x+300,bounds.max.z+300);
        }

        // Straight legs joined by arcs. Each corner holds x, the radius of its arc and
        // z. The ends stay level, straight and full width as far as the junction needs.
        public const float HillHalf=10,CrestHalf=12;
        static void Winding(string id,float halfway,Vector3[] corners,float half=HillHalf)
        {
            Vector3 a=Node(id[0]),b=Node(id[1]);
            Vector2 Plan(Vector3 v)=>new Vector2(v.x,v.z);
            var path=new List<Vector2>{Plan(a)};
            for(int i=0;i<corners.Length;i++)
            {
                Vector2 p=i==0?Plan(a):Plan(corners[i-1]),q=Plan(corners[i]),r=i+1<corners.Length?Plan(corners[i+1]):Plan(b);
                Vector2 u=(q-p).normalized,w=(r-q).normalized;
                float turn=Mathf.Atan2(u.x*w.y-u.y*w.x,Vector2.Dot(u,w)),radius=corners[i].y;
                if(Mathf.Abs(turn)<.01f) { path.Add(q);continue; }
                var start=q-u*(radius*Mathf.Tan(Mathf.Abs(turn)*.5f));
                var pivot=start+new Vector2(-u.y,u.x)*(Mathf.Sign(turn)*radius);
                var arm=start-pivot;
                int steps=Mathf.Max(2,Mathf.CeilToInt(Mathf.Abs(turn)*radius/2));
                for(int k=0;k<=steps;k++)
                {
                    float t=turn*k/steps,cos=Mathf.Cos(t),sin=Mathf.Sin(t);
                    path.Add(pivot+new Vector2(arm.x*cos-arm.y*sin,arm.x*sin+arm.y*cos));
                }
            }
            path.Add(Plan(b));
            path=Even(path,2);
            // Ease in and out of every arc.
            const int keep=55;
            for(int pass=0;pass<60;pass++)
            {
                var last=path.ToArray();
                for(int i=keep;i<path.Count-keep;i++) path[i]=(last[i-1]+2*last[i]+last[i+1])*.25f;
            }
            path=Even(path,3);
            int n=path.Count;
            float length=0;
            for(int i=1;i<n;i++) length+=Vector2.Distance(path[i-1],path[i]);
            float Climb(int i)
            {
                float u=(length*Mathf.Clamp(i,0,n-1)/(n-1)-150)/(length-300);
                return u<.5f?Mathf.Lerp(a.y,halfway,u*2):Mathf.Lerp(halfway,b.y,u*2-1);
            }
            var points=new List<Vector3>();
            var widths=new List<float>();
            for(int i=0;i<n;i++)
            {
                float y=0,end=length*Mathf.Min(i,n-1-i)/(n-1);
                for(int k=-15;k<=15;k++) y+=Climb(i+k)/31;
                points.Add(new Vector3(path[i].x,y,path[i].y));
                widths.Add(Mathf.SmoothStep(HalfWidth,half,(end-118)/70));
            }
            points[0]=a;points[n-1]=b;
            Links.Add(new Street(id,new RoadLine(points,widths),Deck.Street));
        }

        static List<Vector2> Even(List<Vector2> path,float step)
        {
            float length=0;
            for(int i=1;i<path.Count;i++) length+=Vector2.Distance(path[i-1],path[i]);
            int count=Mathf.CeilToInt(length/step),at=1;
            var result=new List<Vector2>{path[0]};
            float done=0;
            for(int i=1;i<count;i++)
            {
                float want=length*i/count;
                while(at<path.Count-1 && done+Vector2.Distance(path[at-1],path[at])<want) { done+=Vector2.Distance(path[at-1],path[at]);at++; }
                result.Add(Vector2.Lerp(path[at-1],path[at],(want-done)/Vector2.Distance(path[at-1],path[at])));
            }
            result.Add(path[path.Count-1]);
            return result;
        }

        // Exit southwest past the workshop, turning west along the canal.
        static void CanalRoad()
        {
            Vector3 g=Node('G'), l=Node('L');
            var f=new Vector3(-.68f,0,-.733f).normalized;
            var a=g+f*140;
            var b=a+f*235;
            var d=l+Vector3.right*140;
            var c=d+Vector3.right*595;
            var points=new List<Vector3>{g};
            for(int i=0;i<=640;i++)
            {
                float t=i/640f,s=1-t;
                points.Add(s*s*s*a+3*s*s*t*b+3*s*t*t*c+t*t*t*d);
            }
            points.Add(l);
            Links.Add(new Street("GL",new RoadLine(points),Deck.Street));
        }

        static void Add(string id,float bow,Deck deck=Deck.Street)
        {
            var a=Node(id[0]); var b=Node(id[1]);
            Vector3 right=Vector3.Cross(Vector3.up,b-a).normalized;
            var points=new List<Vector3>();
            if(deck==Deck.Street)
            {
                float distance=Vector3.Distance(a,b);
                int steps=Mathf.CeilToInt(distance/3);
                for(int j=0;j<=steps;j++)
                {
                    float t=(float)j/steps;
                    float u=Mathf.Clamp01((distance*t-132)/(distance-264));
                    var p=Vector3.Lerp(a,b,t);
                    p.y=Mathf.SmoothStep(a.y,b.y,u);
                    float wave=Mathf.Sin(Mathf.PI*u);
                    p+=right*(bow*wave*wave*Mathf.Sin(2*Mathf.PI*u+.63f));
                    points.Add(p);
                }
            }
            else
            {
                float sign=deck==Deck.Bypass?1:-1;
                Vector3 mid=Node(deck==Deck.Bypass?'E':'H');
                Vector3 exit=new Vector3(.53f,0,.848f*sign).normalized;
                // Glass Mile needs room for the turn from the hills onto the westbound flyover.
                Vector3 entry=deck==Deck.Bypass ? new Vector3(.87f,0,-.49f).normalized :
                    new Vector3(.53f,0,.848f).normalized;
                Vector3 start=a+exit*135, end=b-entry*135;
                points.Add(a);
                void Curve(Vector3 x,Vector3 y,Vector3 z,Vector3 w)
                {
                    for(int i=0;i<=320;i++)
                    {
                        if(i==0 && points.Count>1) continue;
                        float t=i/320f,s=1-t;
                        var p=s*s*s*x+3*s*s*t*y+3*s*t*t*z+t*t*t*w;
                        float gap=Mathf.Min(Vector3.Distance(p,a),Vector3.Distance(p,b));
                        p.y=sign*Mathf.SmoothStep(0,16,Mathf.Clamp01((gap-140)/380));
                        points.Add(p);
                    }
                }
                Curve(start,start+exit*248,mid-Vector3.right*315,mid);
                Curve(mid,mid+Vector3.right*315,end-entry*248,end);
                points.Add(b);
            }
            Links.Add(new Street(id,new RoadLine(points),deck));
        }

        public static Street Between(char a,char b)
        {
            foreach(var e in Links)
                if((e.Id[0]==a && e.Id[1]==b)||(e.Id[1]==a && e.Id[0]==b)) return e;
            throw new ArgumentException($"No link {a}-{b}");
        }

        public static bool Legal(char a,char b,char c)
        {
            if(a==c) return false;
            Vector3 before=(Node(b)-Between(a,b).From(b,Trim)).normalized;
            Vector3 after=(Between(b,c).From(b,Trim)-Node(b)).normalized;
            return Vector3.Dot(before,after)>-.60f;
        }

        // Dijkstra over incoming directed links. No turn is possible inside a link.
        // With an exit, the last turn from the goal into that road has to be legal too.
        public static string Directions(char start,char goal,char previous='-',char exit='-')
        {
            var pending=new List<(string path,float cost)> { (""+previous+start,0) };
            var seen=new HashSet<string>();
            while(pending.Count>0)
            {
                int best=0;
                for(int i=1;i<pending.Count;i++) if(pending[i].cost<pending[best].cost) best=i;
                var (path,cost)=pending[best];
                pending.RemoveAt(best);
                if(!seen.Add(path.Substring(path.Length-2))) continue;
                char at=path[path.Length-1],from=path[path.Length-2];
                if(at==goal && (exit=='-' || from=='-' || Legal(from,at,exit))) return path.Substring(1);
                foreach(var e in Links)
                {
                    if(!e.Id.Contains(at)) continue;
                    char to=e.Other(at);
                    if(from=='-' || Legal(from,at,to)) pending.Add((path+to,cost+e.Line.Length));
                }
            }
            throw new ArgumentException($"No legal route from {start} to {goal}");
        }

        public static Street Closest(Vector3 p,out float along)
        {
            Street road=null;
            along=0;
            float best=float.PositiveInfinity;
            foreach(var e in Links)
            {
                if(e.Line.Extent.SqrDistance(p)>=best) continue;
                float m=e.Line.Nearest(p,out float d);
                if(d>=best) continue;
                best=d; along=m; road=e;
            }
            return road;
        }
    }
}
