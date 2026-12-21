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
            "South Runway","Tea House"};
        public static readonly Vector3[] Nodes={
            new Vector3(1330,51,1350),new Vector3(2280,38,1350),new Vector3(3210,57,1350),
            new Vector3(1380,0,420),new Vector3(2220,0,420),new Vector3(3180,0,420),
            new Vector3(1380,0,-400),new Vector3(2220,0,-400),new Vector3(3180,0,-400),
            new Vector3(-510,34,1630),new Vector3(370,8,420),new Vector3(-500,0,-760),
            new Vector3(-1280,20,420),new Vector3(100,116,2890),new Vector3(1880,185,3320),
            new Vector3(3600,155,2800),new Vector3(5020,65,2040),new Vector3(4740,4,560),
            new Vector3(4680,6,-690),new Vector3(6210,6,-280),new Vector3(6420,50,1460),
            new Vector3(4230,0,-2150),new Vector3(2100,0,-2250),new Vector3(160,0,-2120),
            new Vector3(2030,0,-3290),new Vector3(2290,101,2230)};
        public static char Last => (char)('A'+Nodes.Length-1);
        public static readonly Rect MapBounds;
        public static readonly List<Street> Links=new List<Street>();
        public static Vector3 Node(char id)=>Nodes[id-'A'];
        public static string Name(char id)=>Names[id-'A'];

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

            var bounds=Links[0].Line.Extent;
            foreach(var link in Links) bounds.Encapsulate(link.Line.Extent);
            MapBounds=Rect.MinMaxRect(bounds.min.x-300,bounds.min.z-300,bounds.max.x+300,bounds.max.z+300);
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
        public static string Directions(char start,char goal,char previous='-')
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
                if(at==goal) return path.Substring(1);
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
