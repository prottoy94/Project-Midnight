using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Neon Cross and Glass Mile as great city crossings: kerbs that follow the racing lines,
    // zebra crossings on every side and over the middle, and lights that stop all cars at once
    // so that people can walk in every direction. Metres from the middle of the junction.
    // Races turn on the same lines as before. Every kerb stays outside of them.
    internal static class CrossingLayout
    {
        public const string Nodes="EF";
        public const float Half=14,Tangent=83,Rim=100,Stop=70,Band=10,Outer=62;
        // One round of the lights. First two groups of roads, then everybody on foot.
        public const float Green=13,Amber=3,Clear=7,Walk=50,Empty=4,Turn=Green+Amber+Clear,Cycle=2*Turn+Walk+Empty;
        public static bool Is(char node)=>node=='E' || node=='F';

        public sealed class Exit
        {
            public Street Road;
            public Vector3 Way,Side;   // away from the middle, and to the right of that
            public float Bearing;
            public int Group;
        }
        // The pavement between two neighbouring roads, clockwise from A to B.
        public sealed class Corner
        {
            public char Node;
            public int Index;
            public Exit A,B;
            public Vector3 Centre,Way,Side,Pivot;
            public float Radius,Tip,Open;      // of the kerb, its nearest point, and degrees of the arc
            public bool Island,Wedge;
            public float Gate;                 // metres along the kerb from its tip to a crossing beside a road

            // The kerb from road A over the tip to road B. T runs from -1 to 1.
            public Vector3 At(float t)=>Pivot-Quaternion.AngleAxis(-t*Open*.5f,Vector3.up)*Way*Radius;
            public Vector3 Inward(float t)=>Quaternion.AngleAxis(-t*Open*.5f,Vector3.up)*Way;
            public float Along(float metres)=>metres/(Radius*Open*.5f*Mathf.Deg2Rad);
            // How deep a point lies in the pavement. Below zero it is on the road.
            public float Depth(Vector3 p)
            {
                var q=p-Centre;q.y=0;
                float a=Vector3.Dot(q,A.Way),b=Vector3.Dot(q,B.Way);
                float deep=a<Tangent && b<Tangent?
                    Vector3.Dot(q,Way)<=0?-100:Radius-new Vector2(p.x-Pivot.x,p.z-Pivot.z).magnitude:
                    Mathf.Min(Vector3.Dot(q,A.Side),-Vector3.Dot(q,B.Side))-Half;
                return Island?Mathf.Min(deep,Outer-q.magnitude):Mathf.Min(deep,Rim-q.magnitude);
            }
        }
        // A striped band for people. Both ends lie on a kerb.
        public sealed class Link
        {
            public char Node;
            public Corner From,To;
            public float A,B;                  // place on the two kerbs, as T
            public bool Over;                  // across the middle
            public Vector3 Start,End,Way,Side;
            public float Length;
        }
        public enum Plot { Drum, Cube, Stack, Prow, Tenants }
        public readonly struct Building
        {
            public readonly MarketLot Lot;
            public readonly Plot Kind;
            public Building(MarketLot lot,Plot kind) { Lot=lot;Kind=kind; }
            public bool Covers(Vector3 p,float margin)
            {
                var d=p-Lot.Front;
                float x=Vector3.Dot(d,Lot.Across),z=Vector3.Dot(d,Lot.Face);
                return Mathf.Abs(x)<Lot.Width*.5f+margin && z<margin && z>-Lot.Depth-margin;
            }
        }

        sealed class Plan
        {
            public List<Exit> Exits=new List<Exit>();
            public List<Corner> Corners=new List<Corner>();
            public List<Link> Links=new List<Link>();
            public List<Building> Buildings=new List<Building>();
        }
        static readonly Plan[] plans={Draw('E'),Draw('F')};
        static Plan Of(char node)=>plans[node=='E'?0:1];
        public static IReadOnlyList<Exit> Exits(char node)=>Of(node).Exits;
        public static IReadOnlyList<Corner> Corners(char node)=>Of(node).Corners;
        public static IReadOnlyList<Link> Links(char node)=>Of(node).Links;
        public static IReadOnlyList<Building> Buildings(char node)=>Of(node).Buildings;

        static float Bearing(Vector3 v)=>Mathf.Repeat(Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,360);

        static Plan Draw(char node)
        {
            var plan=new Plan();
            var centre=CityRoads.Node(node);
            foreach(var road in CityRoads.Links)
            {
                if(!road.Id.Contains(node)) continue;
                var way=road.From(node,Tangent)-centre;way.y=0;way.Normalize();
                float bearing=Bearing(way);
                plan.Exits.Add(new Exit{Road=road,Way=way,Side=Vector3.Cross(Vector3.up,way),Bearing=bearing,Group=Mathf.Abs(way.x)>.7f?1:0});
            }
            plan.Exits.Sort((a,b)=>a.Bearing.CompareTo(b.Bearing));
            int n=plan.Exits.Count;
            for(int i=0;i<n;i++)
            {
                Exit a=plan.Exits[i],b=plan.Exits[(i+1)%n];
                float gap=Mathf.Repeat(b.Bearing-a.Bearing,360),half=gap*.5f*Mathf.Deg2Rad;
                var way=Quaternion.Euler(0,a.Bearing+gap*.5f,0)*Vector3.forward;
                var corner=new Corner{Node=node,Index=i,A=a,B=b,Centre=centre,Way=way,Side=Vector3.Cross(Vector3.up,way),
                    Pivot=centre+way*(Tangent/Mathf.Cos(half)),Radius=Tangent*Mathf.Tan(half)-Half,Open=180-gap,Wedge=gap<40};
                corner.Tip=Tangent/Mathf.Cos(half)-corner.Radius;
                // A shop and a meeting point behind these two stay open for cars.
                corner.Island=node=='E' && Mathf.Abs(corner.A.Bearing-180)<20 || node=='F' && Mathf.Abs(corner.A.Bearing-85)<20;
                // Room for two groups of people who wait side by side.
                corner.Gate=Mathf.Clamp(corner.Radius*.366f,14,25.5f);
                plan.Corners.Add(corner);
            }
            var main=plan.Corners.FindAll(c=>!c.Wedge);
            void Join(Corner p,Corner q,float t,float u,bool over)
            {
                var link=new Link{Node=node,From=p,To=q,A=t,B=u,Over=over,Start=p.At(t),End=q.At(u)};
                link.Way=(link.End-link.Start).normalized;
                link.Side=Vector3.Cross(Vector3.up,link.Way);
                link.Length=Vector3.Distance(link.Start,link.End);
                plan.Links.Add(link);
            }
            for(int i=0;i<main.Count;i++)
            {
                Corner p=main[i],q=main[(i+1)%main.Count];
                Join(p,q,p.Along(p.Gate),-q.Along(q.Gate),false);
            }
            for(int i=0;i<2;i++) Join(main[i],main[i+2],0,0,true);
            foreach(var corner in main) if(!corner.Island) Build(plan,corner);
            return plan;
        }

        static void Build(Plan plan,Corner corner)
        {
            int seed=(corner.Node=='E'?31:57)+corner.Index*11;
            void Add(Vector3 front,Vector3 face,float w,float d,int floors,int k,Plot kind)=>
                plan.Buildings.Add(new Building(new MarketLot(front,face,w,d,floors,seed+k,"Crossing "+corner.Node+corner.Index,0),kind));
            bool narrow=corner.Open>110;
            var kind0=narrow?Plot.Prow:corner.Node=='E'?corner.Index==0?Plot.Drum:corner.Index==1?Plot.Stack:Plot.Cube:corner.Index==0?Plot.Cube:Plot.Drum;
            float front=narrow?72:64,wide=narrow?26:kind0==Plot.Drum?27:kind0==Plot.Cube?42:34;
            Add(corner.Centre+corner.Way*front,-corner.Way,wide,narrow?23:27,kind0==Plot.Stack?14:kind0==Plot.Cube?9:narrow?16:12,0,kind0);
            // Slim houses with a tenant on every floor stand along both roads.
            for(int s=0;s<2;s++)
                for(int j=narrow?1:0;j<2;j++)
                {
                    var exit=s==0?corner.A:corner.B;
                    var side=s==0?exit.Side:-exit.Side;
                    // The kerb bends away from the road here, and people walk behind it.
                    // The Skyway comes in beside the last house on the north side of Neon Cross.
                    float back=corner.Node=='E' && j==1 && Mathf.Abs(exit.Bearing-270)<20?26:narrow?22:24.2f;
                    Add(corner.Centre+exit.Way*(74+j*12)+side*back,-side,11.8f,11.6f,(seed+j*5+s*3)%4+7,1+s*2+j,Plot.Tenants);
                }
        }

        // ---- The lights. One clock for cars, people and lamps -------------------------

        // Seconds into the round. Neon Cross and Glass Mile do not change together.
        public static float Second(char node,float time)=>Mathf.Repeat(time+(node=='F'?37:0),Cycle);
        // Which round this is. People cross in one and come back in the next.
        public static int Round(char node,float time)=>Mathf.FloorToInt((time+(node=='F'?37:0))/Cycle);
        // 2 green, 1 amber, 0 red.
        public static int Light(char node,int group,float time)
        {
            float t=Second(node,time)-group*Turn;
            return t<0 || t>=Green+Amber?0:t<Green?2:1;
        }
        // Seconds since the people got their green light. Below zero they wait for it.
        public static float Walking(char node,float time)
        {
            float t=Second(node,time)-2*Turn;
            return t<Walk+Empty?t:-1;
        }

        public static Corner Around(char node,Vector3 p)
        {
            foreach(var corner in Corners(node)) if(corner.Depth(p)>0) return corner;
            return null;
        }
        // Everything raised above the road, with a little room for its rail.
        public static bool Paved(char node,Vector3 p,float margin=0)
        {
            if(!Is(node)) return false;
            foreach(var corner in Corners(node)) if(corner.Depth(p)>-margin) return true;
            return false;
        }
        // A shop or a meeting point behind an island. Cars reach it from the side.
        public static bool Behind(CityPlace place)
        {
            if(place.Road!=null || !Is(place.Node)) return false;
            foreach(var corner in Corners(place.Node))
                if(corner.Island && Vector3.Dot(corner.Way,-place.Face)>.8f) return true;
            return false;
        }
    }
}
