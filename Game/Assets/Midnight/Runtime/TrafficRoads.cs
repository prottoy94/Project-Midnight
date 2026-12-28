using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Midnight
{
    // One way through a junction, from a lane on one street to a lane on another.
    internal sealed class TrafficMove
    {
        public const float Gap=1.5f;
        public readonly TrafficWay From,To;
        public readonly int Lane,Exit;   // lane it starts from and lane it ends in, 0 beside the centre line
        public readonly float Sweep;     // degrees around the junction, clockwise. Under 180 turns left
        public Vector3[] Points;         // every Gap metres or a little less
        public float[] Pace;             // comfortable speed at each point
        public float Length,Step;
        public float Hold=-1;            // give way before this point. Below zero it never has to
        public float Free;               // the crossing is empty again behind this point
        public float Join=-1;            // here it is on the circle. Below zero it never joins one
        public int Index;                // place in the list of its junction
        public TrafficMove(TrafficWay from,TrafficWay to,int lane,int exit,float sweep)
        { From=from;To=to;Lane=lane;Exit=exit;Sweep=sweep; }

        public Vector3 At(float s)
        {
            float t=Mathf.Clamp(s/Step,0,Points.Length-1.001f);
            int i=(int)t;
            return Vector3.LerpUnclamped(Points[i],Points[i+1],t-i);
        }
        public Vector3 Forward(float s)
        {
            float t=Mathf.Clamp(s/Step,0,Points.Length-1.001f);
            int i=(int)t;
            var a=Points[Mathf.Min(i+1,Points.Length-1)]-Points[Mathf.Max(0,i-1)];
            var b=Points[Mathf.Min(i+2,Points.Length-1)]-Points[i];
            return Vector3.LerpUnclamped(a.normalized,b.normalized,t-i).normalized;
        }
        public float Speed(float s)
        {
            float t=Mathf.Clamp(s/Step,0,Points.Length-1.001f);
            int i=(int)t;
            return Mathf.LerpUnclamped(Pace[i],Pace[i+1],t-i);
        }
    }

    // One direction of one street. Metres count from the junction where it starts.
    internal sealed class TrafficWay
    {
        const float Gap=6;
        public readonly Street Road;
        public readonly bool Back;
        public readonly char Start,End;
        public readonly float Length,First,Last,Limit;
        public readonly int Index;
        public readonly int Group;       // which cars get their green light together, where there is one
        public readonly List<TrafficMove> Out=new List<TrafficMove>();
        readonly float[] pace;

        public TrafficWay(Street road,bool back,int index)
        {
            Road=road;Back=back;Index=index;
            Start=road.Id[back?1:0];End=road.Id[back?0:1];
            Length=road.Line.Length;
            if(CrossingLayout.Is(End))
                foreach(var exit in CrossingLayout.Exits(End)) if(exit.Road==road) Group=exit.Group;
            First=TrafficRoads.Rim(Start);Last=Length-TrafficRoads.Rim(End);
            Limit=road.Level!=Deck.Street?21:road.Line.HalfWidth(Length*.5f)<CityRoads.HalfWidth-1?13:
                MarketRoad.TaperEnd(road)>Length*.6f && road.Id.IndexOf(MarketRoad.Node)>=0?11.5f:
                Length>1450?17.5f:14.5f;
            pace=new float[Mathf.CeilToInt(Length/Gap)+1];
            for(int i=0;i<pace.Length;i++)
            {
                float m=Mathf.Clamp(i*Gap,8,Length-8);
                Vector3 a=road.Line.Forward(m-6),b=road.Line.Forward(m+6);
                float bend=Vector3.Angle(new Vector3(a.x,0,a.z),new Vector3(b.x,0,b.z))*Mathf.Deg2Rad/12;
                pace[Back?Mathf.Clamp(pace.Length-1-i,0,pace.Length-1):i]=
                    Mathf.Min(Limit,Mathf.Sqrt(TrafficRoads.Lean/Mathf.Max(bend,.0004f)));
            }
            TrafficRoads.Ease(pace,Gap);
        }

        public float Metre(float m)=>Back?Length-m:m;
        public float Half(float m)=>MarketRoad.Width(Road,Metre(m));
        // Metres to the left of the centre line for the middle of a lane.
        public float Offset(int lane,float m)
        {
            float t=(Half(m)-MarketRoad.HalfWidth)/(CityRoads.HalfWidth-MarketRoad.HalfWidth);
            return lane==0?Mathf.LerpUnclamped(2.05f,3.25f,t):Mathf.LerpUnclamped(5.6f,9.7f,t);
        }
        public Vector3 At(float m,float left)=>Road.Line.Lane(Metre(m),Back?left:-left);
        public Vector3 Forward(float m)
        {
            var f=Road.Line.Forward(Metre(m),3);
            return Back?-f:f;
        }
        public float Speed(float m)
        {
            float t=Mathf.Clamp(m/Gap,0,pace.Length-1.001f);
            int i=(int)t;
            return Mathf.LerpUnclamped(pace[i],pace[i+1],t-i);
        }
    }

    // Lanes and turns for the city's own traffic. Everybody keeps left. The open
    // junctions work as roundabouts: the outer lane takes the first exit, the inner lane
    // any later one, so only a car that joins the inner circle has to give way. At the
    // Night Market cars cross one by one instead, and two great crossings have lights.
    internal sealed class TrafficRoads
    {
        public const float Lean=2.6f;    // sideways pull that drivers accept, metres a second squared
        const float Clear=3.5f;          // two cars this close to each other's path are in each other's way
        public readonly List<TrafficWay> Ways=new List<TrafficWay>();
        public readonly Dictionary<char,TrafficMove[]> Junctions=new Dictionary<char,TrafficMove[]>();
        // Part of the first move that lies too close to the second. Empty when X is below zero.
        readonly Dictionary<char,Vector2[,]> near=new Dictionary<char,Vector2[,]>();

        static Task<TrafficRoads> work;
        public static void Prepare()=>work??=Task.Run(()=>new TrafficRoads());
        public static TrafficRoads Get() { Prepare();return work.Result; }

        public static bool Square(char node)=>node==MarketRoad.Node || CrossingLayout.Is(node);
        public static float Rim(char node)=>node==MarketRoad.Node?MarketRoad.Seam:Edge;
        const float Edge=92;
        public Vector2 Near(TrafficMove a,TrafficMove b)=>near[a.From.End][a.Index,b.Index];
        // The part of the second path that lies in the way of the first one until that has
        // joined the circle, and in Z where the first one gets there. X is below zero
        // when the two never meet.
        readonly Dictionary<char,Vector3[,]> pass=new Dictionary<char,Vector3[,]>();
        public Vector3 Pass(TrafficMove a,TrafficMove b)=>pass[a.From.End][a.Index,b.Index];

        struct Arm { public TrafficWay In,Out;public float Bearing; }

        internal TrafficRoads()
        {
            foreach(var road in CityRoads.Links)
                foreach(bool back in new[]{false,true}) Ways.Add(new TrafficWay(road,back,Ways.Count));
            foreach(char node in CityRoads.Ids) Junction(node);
        }

        // Slows down in time for every bend that follows.
        internal static void Ease(float[] pace,float gap)
        {
            for(int i=pace.Length-2;i>=0;i--) pace[i]=Mathf.Min(pace[i],Mathf.Sqrt(pace[i+1]*pace[i+1]+2*1.5f*gap));
        }

        static Vector2 Way(float bearing)
        {
            float a=bearing*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(a),Mathf.Cos(a));
        }

        void Junction(char node)
        {
            var centre=CityRoads.Node(node);
            var arms=new List<Arm>();
            foreach(var way in Ways)
            {
                if(way.End!=node) continue;
                var d=way.At(way.Last,0)-centre;
                arms.Add(new Arm{In=way,Out=Ways[way.Index^1],Bearing=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg});
            }
            arms.Sort((a,b)=>a.Bearing.CompareTo(b.Bearing));
            var moves=new List<TrafficMove>();
            int n=arms.Count;
            for(int i=0;i<n;i++)
                for(int k=1;k<n;k++)
                {
                    Arm a=arms[i],b=arms[(i+k)%n];
                    float sweep=Mathf.Repeat(b.Bearing-a.Bearing,360);
                    void Add(int lane,List<Vector2> path,float hold,float free)
                    {
                        var move=new TrafficMove(a.In,b.Out,lane,lane,sweep){Index=moves.Count,Hold=hold,Free=free};
                        Lay(move,path,centre,node==MarketRoad.Node?8:12);
                        // The square is free once the car has left the crossing on the far side.
                        move.Free=free>0?move.Length-(Rim(node)-free):move.Length;
                        moves.Add(move);
                        a.In.Out.Add(move);
                    }
                    if(Square(node))
                    {
                        if(sweep<50 || sweep>300) continue;
                        if(CrossingLayout.Is(node))
                        {
                            for(int lane=0;lane<2;lane++)
                                if(lane==1?sweep<=200:sweep>=140)
                                    Add(lane,Over(a.Bearing,b.Bearing,sweep,lane==0?3.25f:9.7f),Edge-CrossingLayout.Stop,CrossingLayout.Stop);
                            continue;
                        }
                        float before=Tangent(Mathf.Repeat(arms[(i+1)%n].Bearing-a.Bearing,360)),
                            after=Tangent(Mathf.Repeat(a.Bearing-arms[(i+n-1)%n].Bearing,360));
                        float leave=Mathf.Max(Tangent(Mathf.Repeat(arms[(i+k+1)%n].Bearing-b.Bearing,360)),
                            Tangent(Mathf.Repeat(b.Bearing-arms[(i+k+n-1)%n].Bearing,360)))+4;
                        float line=Mathf.Max(before,after)+4;
                        for(int lane=0;lane<2;lane++)
                        {
                            if(lane==1?sweep>200:sweep<140) continue;
                            Add(lane,Across(a.Bearing,b.Bearing,sweep,a.In.Offset(lane,a.In.Last),b.Out.Offset(lane,b.Out.First)),
                                MarketRoad.Seam-line-2.5f,leave+1);
                        }
                        continue;
                    }
                    bool quay=node=='G';
                    if(k==1) Add(1,Outer(a.Bearing,sweep,quay),-1,0);
                    if(k>1 || n==2) Add(0,Ring(a.Bearing,sweep,quay?24:52,3.25f,quay?40:27,quay?47:78),92-(quay?55:74),0);
                }
            var list=moves.ToArray();
            Junctions[node]=list;
            var table=near[node]=new Vector2[list.Length,list.Length];
            var by=pass[node]=new Vector3[list.Length,list.Length];
            foreach(var m in list)
                if(m.Hold>=0 && !Square(node))
                    for(float s=m.Hold;s<m.Length;s+=m.Step)
                    {
                        var p=m.At(s)-centre;
                        if(new Vector2(p.x,p.z).magnitude>(node=='G'?24:52)+.6f) continue;
                        m.Join=s;
                        break;
                    }
            for(int i=0;i<list.Length;i++)
            {
                float line=list[i].Length;
                for(int j=0;j<list.Length;j++)
                {
                    by[i,j]=list[i].From==list[j].From || list[i].Join<0?new Vector3(-1,-1,-1):Passes(list[i],list[j]);
                    table[i,j]=list[i].From==list[j].From?new Vector2(-1,-1):Close(list[i],list[j]);
                    if(by[i,j].x>=0) line=Mathf.Min(line,by[i,j].z);
                }
                if(list[i].Join>=0) list[i].Hold=line<list[i].Length?Mathf.Max(6,line-1):-1;
            }
        }

        static Vector3 Passes(TrafficMove a,TrafficMove b)
        {
            float lo=-1,hi=-1,mine=a.Length;
            for(int j=0;j<b.Points.Length;j++)
                for(int i=0;i*a.Step<=a.Join+1;i++)
                {
                    float x=a.Points[i].x-b.Points[j].x,z=a.Points[i].z-b.Points[j].z;
                    if(x*x+z*z>Clear*Clear) continue;
                    hi=j*b.Step;
                    if(lo<0) lo=hi;
                    mine=Mathf.Min(mine,i*a.Step);
                    break;
                }
            return lo<0?new Vector3(-1,-1,-1):new Vector3(lo,hi,mine);
        }

        static float Tangent(float gap)=>Mathf.Min(58,(MarketRoad.TurnRadius+3)/Mathf.Tan(gap*Mathf.Deg2Rad*.5f));

        static Vector2 Close(TrafficMove a,TrafficMove b)
        {
            float first=-1,last=-1;
            for(int i=0;i<a.Points.Length;i+=2)
                for(int j=0;j<b.Points.Length;j+=2)
                {
                    float x=a.Points[i].x-b.Points[j].x,z=a.Points[i].z-b.Points[j].z;
                    if(x*x+z*z>Clear*Clear) continue;
                    last=i*a.Step;
                    if(first<0) first=last;
                    break;
                }
            return new Vector2(first,last);
        }

        // ---- Shapes on the ground, seen from above around the middle of the junction ----

        static void Curve(List<Vector2> path,Vector2 a,Vector2 from,Vector2 b,Vector2 to,float pull=.40f)
        {
            float reach=Vector2.Distance(a,b)*pull;
            Vector2 p=a+from*reach,q=b-to*reach;
            for(int i=0;i<=28;i++)
            {
                float t=i/28f,s=1-t;
                path.Add(s*s*s*a+3*s*s*t*p+3*s*t*t*q+t*t*t*b);
            }
        }
        static Vector2 Left(Vector2 heading)=>new Vector2(-heading.y,heading.x);
        // In towards the middle on the left side of a street, or out again.
        static Vector2 Inward(float bearing,float r,float offset)=>Way(bearing)*r+Left(-Way(bearing))*offset;
        static Vector2 Outward(float bearing,float r,float offset)=>Way(bearing)*r+Left(Way(bearing))*offset;

        static List<Vector2> Ring(float a,float sweep,float r,float offset,float lead,float turn)
        {
            float rim=92,b=a+sweep;
            var path=new List<Vector2>{Inward(a,rim,offset)};
            float from=a+lead,to=b-lead;
            Vector2 Along(float bearing)=>Way(bearing+90);
            Curve(path,Inward(a,turn,offset),-Way(a),Way(from)*r,Along(from));
            for(float t=from+2;t<to-1;t+=2) path.Add(Way(t)*r);
            Curve(path,Way(to)*r,Along(to),Outward(b,turn,offset),Way(b));
            path.Add(Outward(b,rim,offset));
            return path;
        }

        static List<Vector2> Outer(float a,float sweep,bool quay)
        {
            const float offset=9.7f;
            float lead=quay?38:28;
            if(sweep>=lead*2 && !(quay && sweep<100)) return Ring(a,sweep,quay?31:62,offset,lead,quay?47:78);
            return Fillet(a,sweep,offset,offset,quay?72:80,92);
        }

        // Straight in, one even arc to the left and straight out.
        static List<Vector2> Fillet(float a,float sweep,float inside,float outside,float reach,float rim)
        {
            float b=a+sweep;
            var path=new List<Vector2>{Inward(a,rim,inside)};
            Vector2 p=Inward(a,reach,inside),q=Outward(b,reach,outside);
            if(Mathf.Abs(inside-outside)<.01f && sweep<175)
            {
                float radius=reach*Mathf.Tan(sweep*Mathf.Deg2Rad*.5f)-inside,turn=180-sweep;
                var pivot=p+Left(-Way(a))*radius;
                Vector2 arm=p-pivot;
                int steps=Mathf.CeilToInt(turn/3);
                for(int i=0;i<=steps;i++)
                {
                    // Anticlockwise, because it turns left.
                    float t=turn*Mathf.Deg2Rad*i/steps,c=Mathf.Cos(t),s=Mathf.Sin(t);
                    path.Add(pivot+new Vector2(arm.x*c-arm.y*s,arm.x*s+arm.y*c));
                }
            }
            else Curve(path,p,-Way(a),q,Way(b));
            path.Add(Outward(b,rim,outside));
            return path;
        }

        // Through the Night Market: left turns follow the kerb, the others cross the middle.
        static List<Vector2> Across(float a,float b,float sweep,float inside,float outside)
        {
            const float rim=MarketRoad.Seam;
            if(sweep<120) return Fillet(a,sweep,inside,outside,Tangent(sweep),rim);
            float turn=sweep>220?20:30;
            b=a+sweep;
            var path=new List<Vector2>{Inward(a,rim,inside)};
            Curve(path,Inward(a,turn,inside),-Way(a),Outward(b,turn,outside),Way(b),sweep>220?.42f:.36f);
            path.Add(Outward(b,rim,outside));
            return path;
        }

        // Over a crossing with lights: the same, on wide roads.
        static List<Vector2> Over(float a,float b,float sweep,float offset)
        {
            if(sweep<130) return Fillet(a,sweep,offset,offset,CrossingLayout.Tangent,Edge);
            float turn=sweep>220?34:44;
            b=a+sweep;
            var path=new List<Vector2>{Inward(a,Edge,offset)};
            Curve(path,Inward(a,turn,offset),-Way(a),Outward(b,turn,offset),Way(b),sweep>220?.44f:.36f);
            path.Add(Outward(b,Edge,offset));
            return path;
        }

        static void Lay(TrafficMove move,List<Vector2> path,Vector3 centre,float top)
        {
            var at=new List<float>{0};
            for(int i=1;i<path.Count;i++) at.Add(at[i-1]+Vector2.Distance(path[i-1],path[i]));
            float length=at[at.Count-1];
            int count=Mathf.CeilToInt(length/TrafficMove.Gap),k=1;
            move.Length=length;
            move.Step=length/count;
            move.Points=new Vector3[count+1];
            for(int i=0;i<=count;i++)
            {
                float want=Mathf.Min(length,i*move.Step);
                while(k<path.Count-1 && at[k]<want) k++;
                float gap=at[k]-at[k-1];
                var p=Vector2.Lerp(path[k-1],path[k],gap>0?(want-at[k-1])/gap:1);
                move.Points[i]=centre+new Vector3(p.x,0,p.y);
            }
            move.Pace=new float[count+1];
            for(int i=0;i<=count;i++)
            {
                Vector3 a=move.Points[Mathf.Max(0,i-3)],b=move.Points[i],c=move.Points[Mathf.Min(count,i+3)];
                float turn=i<3 || i>count-3?0:Vector3.Angle(b-a,c-b)*Mathf.Deg2Rad;
                float bend=turn/(3*move.Step);
                move.Pace[i]=Mathf.Min(top,Mathf.Sqrt(Lean/Mathf.Max(bend,.0004f)));
            }
            Ease(move.Pace,move.Step);
        }
    }
}
