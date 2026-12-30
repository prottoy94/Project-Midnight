using System;
using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // What drives around the city. Sizes are in metres from the middle of the wheelbase.
    internal sealed class TrafficKind
    {
        public readonly string Name;
        public readonly float Front,Rear,Half,Height,Mass,Pull,Pace;
        TrafficKind(string name,float front,float rear,float half,float height,float mass,float pull,float pace)
        { Name=name;Front=front;Rear=rear;Half=half;Height=height;Mass=mass;Pull=pull;Pace=pace; }
        public static readonly TrafficKind[] All={
            new TrafficKind("Taxi",2.30f,2.34f,.88f,1.52f,1450,1.8f,1.04f),
            new TrafficKind("Saloon",2.30f,2.30f,.90f,1.46f,1480,1.8f,1),
            new TrafficKind("Compact",1.80f,1.78f,.80f,1.62f,980,1.6f,.98f),
            new TrafficKind("People carrier",2.42f,2.40f,.93f,1.86f,2050,1.6f,.98f),
            new TrafficKind("Van",2.34f,2.44f,.93f,2.02f,1900,1.4f,.98f),
            new TrafficKind("Minibus",3.42f,3.52f,1.03f,2.74f,4200,1.2f,1.06f),
            new TrafficKind("Lorry",3.50f,3.72f,1.10f,3.20f,5600,1,.92f),
            new TrafficKind("Double-decker",5.50f,5.50f,1.25f,4.36f,12500,.9f,.88f)};
        // How common each kind is in every district, in the order of NightDistrict.Names.
        static readonly byte[][] shares={
            new byte[]{14,30,14,20,8,8,3,3},new byte[]{34,12,12,8,14,10,8,2},new byte[]{28,30,6,18,6,4,2,6},
            new byte[]{12,12,8,6,20,4,36,2},new byte[]{18,30,8,16,12,4,10,2},new byte[]{22,22,8,12,12,6,10,8},
            new byte[]{30,14,16,8,12,10,4,6},new byte[]{8,30,24,16,12,6,4,0},new byte[]{10,16,10,8,18,2,36,0},
            new byte[]{34,22,4,16,8,8,4,4},new byte[]{30,12,16,8,18,10,5,1},new byte[]{8,28,28,14,12,6,4,0},
            new byte[]{6,34,32,14,6,6,2,0},new byte[]{26,24,18,6,12,6,8,0}};
        public static int Pick(string road,float roll)
        {
            var share=shares[NightDistrict.Zone(road)];
            roll*=100;
            for(int i=0;i<share.Length;i++) if((roll-=share[i])<0) return i;
            return 0;
        }
        public static int Total(int zone) { int sum=0;foreach(var x in shares[zone]) sum+=x;return sum; }
        public static int Zones=>shares.Length;
    }

    internal sealed class TrafficDriver
    {
        public const int Sight=24;
        public readonly int Index;
        public TrafficDriver(int index) { Index=index; }
        public bool Active,Knocked,Crossing,Granted,Braking,Blocked,Honk;
        public int Kind,Colour,Lane,Signal;   // Signal: -1 left, 1 right, 2 both
        public TrafficWay Way;
        public TrafficMove Move;              // the way through the next junction
        public float M,S;                     // metres along the street, or along the move while crossing
        public float Left,Slope,Dodge,Twist;  // place beside the path and how fast it changes
        public float Creep;                   // metres to go slowly while pulling out around something
        public float Speed,Nerve,Headway,Age;
        public float Room,Lead,Line;          // free metres ahead, speed of whatever is there, metres to a line to stop at
        public float Wait,Settled,Horn;
        public long Ticket;
        public Vector3 Position,Facing;
        public readonly Vector3[] Path=new Vector3[Sight],Heading=new Vector3[Sight];
        public float Stride;
        public int Seen;
        public int Serial;                    // changes when this place is used for another vehicle
        public int Guest=-1;                  // the rival who sits in it, or -1 for ordinary traffic
        public TrafficKind Size=>TrafficKind.All[Kind];
        public Vector3 Velocity=>Facing*Speed;
    }

    // What the traffic knows about the player and what the player can see.
    internal struct TrafficView
    {
        public bool Here;
        public Vector3 Car,Facing,Velocity,Eye,Look;
        public float Lights;                  // clock of the traffic lights. The traffic uses its own when it is zero
    }

    // Decides where every car of the city drives. It knows nothing about scenes or
    // physics, so the same code runs in the game and in quick tests.
    internal sealed class TrafficFlow
    {
        public const int Most=58;
        public const float Reach=480;
        const int Beat=6;                     // each driver looks around every sixth step
        const float Blink=Beat/60f;
        public readonly TrafficDriver[] Drivers=new TrafficDriver[Most];
        public int Goal=26;
        readonly TrafficRoads roads;
        readonly List<TrafficWay> ways;
        struct Spot { public short Way;public float M;public Vector3 At; }
        readonly Spot[] spots;
        Dice dice;
        TrafficView view;
        float clock;
        long tickets;
        int tick;
        Street here;                          // the road the player is on
        float turned;                         // when somebody last made room for others

        public TrafficFlow(TrafficRoads roads,int seed)
        {
            this.roads=roads;
            ways=roads.Ways;
            dice=new Dice(seed);
            for(int i=0;i<Most;i++) Drivers[i]=new TrafficDriver(i);
            var list=new List<Spot>();
            foreach(var way in ways)
                for(float m=way.First+12;m<way.Last-90;m+=30) list.Add(new Spot{Way=(short)way.Index,M=m,At=way.At(m,5)});
            spots=list.ToArray();
        }

        public int Count { get { int n=0;foreach(var d in Drivers) if(d.Active) n++;return n; } }
        // Rivals come on top of the traffic.
        int Rivals { get { int n=0;foreach(var d in Drivers) if(d.Active && d.Guest>=0) n++;return n; } }
        // Lets a rival join out of sight. Null when there is no good place at the moment.
        internal TrafficDriver Invite(int guest)
        {
            Locate();
            return Arrive(false,guest)?arrived:null;
        }
        TrafficDriver arrived;

        public void Clear() { foreach(var d in Drivers) d.Active=false; }
        public void Clear(Vector3 around,float radius)
        {
            foreach(var d in Drivers)
                if(d.Active && (d.Position-around).sqrMagnitude<radius*radius) d.Active=false;
        }
        // Puts traffic everywhere at once, for the moment when free drive begins.
        public void Fill(in TrafficView now)
        {
            view=now;
            Locate();
            for(int i=0;i<Goal*5 && Count<Goal;i++) Arrive(true);
        }

        public void Step(float dt,in TrafficView now)
        {
            view=now;
            clock+=dt;
            tick++;
            if(tick%Beat==0)
            {
                if(tick%30==0) Locate();
                Leave();
                if(Count<Goal+Rivals) Arrive(false);
            }
            for(int i=0;i<Most;i++)
            {
                var d=Drivers[i];
                if(d.Active && !d.Knocked && (tick+i)%Beat==0) Think(d);
            }
            for(int i=0;i<Most;i++)
            {
                var d=Drivers[i];
                if(!d.Active) continue;
                d.Age+=dt;
                if(d.Knocked) d.Wait+=dt; else Drive(d,dt);
            }
        }

        // ---- Coming and going ------------------------------------------------

        bool Visible(Vector3 p)
        {
            var to=p-view.Eye;
            float far=to.magnitude;
            return far<700 && Vector3.Dot(to,view.Look)>far*.55f;
        }

        // Most of the traffic belongs on the road in front of the player.
        void Locate()
        {
            float best=1e9f;
            foreach(var spot in spots)
            {
                float far=(spot.At-view.Car).sqrMagnitude;
                if(far<best) { best=far;here=ways[spot.Way].Road; }
            }
        }

        void Leave()
        {
            int spare=Count-Goal-Rivals;
            TrafficDriver idle=null;
            float most=170;
            foreach(var d in Drivers)
            {
                if(!d.Active) continue;
                float gap=(d.Position-view.Car).magnitude;
                bool seen=Visible(d.Position);
                if(gap>Reach+70 || !seen && gap>70 && (d.Wait>20 || d.Knocked && d.Wait>6) || d.Wait>60 && gap>140) d.Active=false;
                else if(d.Guest>=0) continue;
                else if(spare>0 && !seen && gap>90) { d.Active=false;spare--; }
                else if(!seen && gap>most && d.Way.Road!=here && Vector3.Dot(d.Facing,view.Car-d.Position)<0) { most=gap;idle=d; }
            }
            // Out of sight on another road and on its way out: the place is better used elsewhere.
            if(idle!=null && Count>=Goal && clock-turned>.8f) { idle.Active=false;turned=clock; }
        }

        bool Arrive(bool first,int guest=-1)
        {
            float total=0,speed=view.Velocity.magnitude;
            int pick=-1;
            for(int i=0;i<spots.Length;i++)
            {
                var to=spots[i].At-view.Car;
                float far=to.sqrMagnitude;
                if(far>Reach*Reach || far<45*45) continue;
                if(!first && far<400*400 && (far<130*130 || Visible(spots[i].At))) continue;
                // At speed the road ahead matters and the road behind does not.
                float share=speed>12 && Vector3.Dot(to,view.Velocity)<0?.12f:1;
                if(ways[spots[i].Way].Road==here) share*=first && Vector3.Dot(to,view.Look)>0?5:3;
                total+=share;
                if(dice.Next()*total<share) pick=i;
            }
            if(pick<0) return false;
            var way=ways[spots[pick].Way];
            float m=spots[pick].M+dice.Between(0,28);
            int kind=guest<0?TrafficKind.Pick(way.Road.Id,dice.Next()):1,lane=dice.Chance(.62f)?1:0,colour=dice.Pick(1024);
            float nerve=dice.Between(.88f,1.1f),headway=dice.Between(1.05f,1.6f);
            var size=TrafficKind.All[kind];
            var at=way.At(m,way.Offset(lane,m));
            float gone=(at-view.Car).sqrMagnitude;
            if(gone<42*42) return false;
            // The place itself counts, not only the spot it was picked from.
            if(!first && gone<400*400 && (gone<130*130 || Visible(at))) return false;
            foreach(var x in Drivers)
                if(x.Active && (x.Position-at).sqrMagnitude<Mathf.Pow(x.Size.Front+size.Front+13,2)) return false;
            var d=Put(kind,colour,way,lane,m);
            if(d==null) return false;
            d.Nerve=nerve*size.Pace;d.Headway=headway;
            // A rival is in a little more of a hurry than everybody else.
            if(guest>=0) { d.Guest=guest;d.Nerve=1.22f;d.Headway=1.1f; }
            arrived=d;
            d.Speed=way.Speed(m)*d.Nerve*.95f;
            Think(d);
            // Never appear nose to tail with someone who is standing.
            if(d.Room<d.Speed*1.6f+6) { d.Active=false;return false; }
            return true;
        }

        // Sets one vehicle on the road, standing still. Null when every place is taken.
        internal TrafficDriver Put(int kind,int colour,TrafficWay way,int lane,float m)
        {
            TrafficDriver d=null;
            foreach(var x in Drivers) if(!x.Active) { d=x;break; }
            if(d==null) return null;
            d.Active=true;
            d.Serial++;
            d.Guest=-1;
            d.Knocked=d.Crossing=d.Granted=d.Braking=d.Blocked=d.Honk=false;
            d.Kind=kind;d.Colour=colour;d.Lane=lane;d.Signal=0;
            d.Way=way;d.Move=null;d.M=m;d.S=0;
            d.Left=way.Offset(lane,m);d.Slope=d.Dodge=d.Twist=d.Creep=0;
            d.Nerve=d.Size.Pace;d.Headway=1.3f;
            d.Speed=0;
            d.Room=d.Line=1000;d.Lead=20;d.Wait=0;d.Settled=20;d.Horn=-20;d.Ticket=0;d.Age=0;
            Pose(d);
            return d;
        }

        // True when two vehicles stand closer than the given gap, seen from above.
        internal static bool Touch(TrafficDriver a,TrafficDriver b,float gap)=>
            Touch(a.Position,a.Facing,a.Size,b.Position,b.Facing,b.Size,gap);
        internal static bool Touch(Vector3 p,Vector3 f,TrafficKind a,Vector3 q,Vector3 g,TrafficKind b,float gap)
        {
            if(Mathf.Abs(p.y-q.y)>3) return false;
            Vector2 fa=new Vector2(f.x,f.z).normalized,fb=new Vector2(g.x,g.z).normalized,ra=new Vector2(fa.y,-fa.x),rb=new Vector2(fb.y,-fb.x);
            var d=new Vector2(q.x-p.x,q.z-p.z)+fb*((b.Front-b.Rear)*.5f)-fa*((a.Front-a.Rear)*.5f);
            float la=(a.Front+a.Rear)*.5f+gap,lb=(b.Front+b.Rear)*.5f,wa=a.Half+gap,wb=b.Half;
            for(int i=0;i<4;i++)
            {
                var x=i==0?fa:i==1?ra:i==2?fb:rb;
                float r=la*Mathf.Abs(Vector2.Dot(fa,x))+wa*Mathf.Abs(Vector2.Dot(ra,x))+lb*Mathf.Abs(Vector2.Dot(fb,x))+wb*Mathf.Abs(Vector2.Dot(rb,x));
                if(Mathf.Abs(Vector2.Dot(d,x))>r) return false;
            }
            return true;
        }

        // ---- Looking around ----------------------------------------------------

        void Think(TrafficDriver d)
        {
            d.Settled+=Blink;
            if(d.Move==null) d.Move=Choose(d,-1);
            Steer(d);
            Trace(d);
            Sense(d);
            GiveWay(d);
            if(d.Speed<.4f) d.Wait+=Blink; else if(d.Speed>2) d.Wait=0;
            // Nobody loses patience in front of a red light.
            if(Red(d)) d.Wait=Mathf.Min(d.Wait,1);
            if(d.Blocked && d.Wait>2.4f && clock-d.Horn>5+d.Nerve*4) { d.Horn=clock;d.Honk=true; }
            Lamps(d);
        }

        float Lights=>view.Lights>0?view.Lights:clock;
        bool Red(TrafficDriver d)
        {
            if(d.Knocked || CrossingLayout.Light(d.Way.End,d.Way.Group,Lights)==2) return false;
            // The path over the junction begins before the stop line.
            if(d.Crossing) return CrossingLayout.Is(d.Move.From.End) && d.S+d.Size.Front<d.Move.Hold+.6f;
            return CrossingLayout.Is(d.Way.End) && d.Way.Last-d.M<170;
        }
#if UNITY_EDITOR
        // For the tests: who or what holds somebody up at a square.
        internal string Why(TrafficDriver d)
        {
            var move=d.Move;
            if(move==null) return "no move";
            string s=Full(d,move)?"full ":"";
            float at=d.Crossing?d.S:d.M-d.Way.Last;
            foreach(var x in Drivers)
            {
                if(x==d || !x.Active || x.Move==null || x.Move.From.End!=move.From.End || x.Move.From==move.From) continue;
                var them=roads.Near(x.Move,move);
                if(them.x<0 || !x.Granted && x.Wait<1) continue;
                s+=$"[{x.Size.Name} {x.Move.From.Start}>{x.Move.To.End} s={(x.Crossing?x.S:x.M-x.Way.Last):F0} near={them} v={x.Speed:F1} wait={x.Wait:F0} ticket={x.Ticket} line={x.Line:F0} room={x.Room:F0} granted={x.Granted} knocked={x.Knocked}]";
            }
            return s;
        }
#endif

        // Straight on is the most usual, turning back nearly never happens.
        TrafficMove Choose(TrafficDriver d,int lane)
        {
            TrafficMove best=null;
            float total=0;
            foreach(var move in d.Way.Out)
            {
                if(lane>=0 && move.Lane!=lane) continue;
                float share=move.Sweep>300?.04f:move.Sweep>120 && move.Sweep<240?1:.62f;
                // Long vehicles stay out of very tight corners.
                if(d.Size.Front>3 && move.Sweep<45) share*=.02f;
                if(d.Kind==7 && (NightDistrict.Zone(move.To.Road.Id)==NightDistrict.Pass || NightDistrict.Zone(move.To.Road.Id)==NightDistrict.Crest)) share*=.05f;
                total+=share;
                if(dice.Next()*total<share) best=move;
            }
            return best;
        }

        void Steer(TrafficDriver d)
        {
            if(d.Crossing)
            {
                // In a junction there is only one path. Edge around whatever stands on it.
                if(d.Blocked && d.Wait>3) { if(d.Settled>7) { d.Settled=0;d.Creep=10;d.Dodge=d.Dodge>0?-3.1f:3.1f; } }
                else if(d.Settled>5 && d.Speed>1) d.Dodge=0;
                return;
            }
            float left=d.Way.Last-d.M;
            if(d.Dodge!=0 && d.Settled>4 && Open(d,d.Lane,0)) d.Dodge=0;
            if(d.Move==null) return;
            if(d.Move.Lane!=d.Lane && left<42) d.Move=Choose(d,d.Lane)??d.Move;
            int want=d.Lane;
            float need=0;
            if(d.Creep>0) return;
            if(d.Blocked) { if(d.Wait>1.4f && d.Settled>7) want=1-d.Lane; }
            else if(d.Move.Lane!=d.Lane && left<270) want=d.Move.Lane;
            else if(d.Settled>3 && d.Room<34 && d.Lead<Allowed(d)-2.6f && left>240) { want=1-d.Lane;need=d.Room+16; }
            else if(d.Lane==0 && d.Settled>7 && (left>320 || d.Move.Lane==1)) { want=1;need=46; }
            // Nose to tail there is no space to pull out.
            if(want==d.Lane || d.Speed<1 && d.Room<4.5f || !Open(d,want,need)) return;
            if(d.Speed<2) d.Creep=10;
            d.Lane=want;d.Settled=0;
        }

        // Is there space in the other lane, ahead and behind?
        bool Open(TrafficDriver d,int lane,float need)
        {
            float mid=d.Way.Offset(lane,d.M);
            // After a while people squeeze in, and those behind make room.
            float ahead=Mathf.Max(need,5+d.Speed*.6f),polite=Mathf.Lerp(1,.4f,(d.Wait-2)/7);
            bool Bad(float gap,float speed,float front,float rear,bool stands=false)
            {
                // Gap runs from my middle to the other one's middle.
                if(gap>0) return gap-rear-d.Size.Front<(stands?Mathf.Max(ahead,26):ahead)+Mathf.Max(0,d.Speed-speed)*1.8f;
                return -gap-front-d.Size.Rear<2+2*polite+(Mathf.Max(0,speed-d.Speed)*2.4f+speed*.35f)*polite;
            }
            foreach(var x in Drivers)
            {
                if(x==d || !x.Active) continue;
                if(x.Knocked)
                {
                    var to=x.Position-d.Position;
                    if(to.sqrMagnitude>60*60) continue;
                    float side=d.Left-Vector3.Dot(to,Right(d.Facing));
                    if(Mathf.Abs(side-mid)<x.Size.Front+d.Size.Half && Bad(Vector3.Dot(to,d.Facing),0,x.Size.Front,x.Size.Front,true)) return false;
                    continue;
                }
                float at;
                if(x.Crossing)
                {
                    if(x.Move.To!=d.Way || x.Move.Exit!=lane) continue;
                    at=x.Move.To.First-(x.Move.Length-x.S);
                }
                else
                {
                    if(x.Way!=d.Way || x.Lane!=lane && Mathf.Abs(x.Left-mid)>x.Size.Half+d.Size.Half+.4f) continue;
                    at=x.M;
                }
                if(Bad(at-d.M,x.Speed,x.Size.Front,x.Size.Rear)) return false;
            }
            if(view.Here)
            {
                var to=view.Car-d.Position;
                if(to.sqrMagnitude<90*90)
                {
                    float side=d.Left-Vector3.Dot(to,Right(d.Facing));
                    if(Mathf.Abs(side-mid)<2.4f && Bad(Vector3.Dot(to,d.Facing),Vector3.Dot(view.Velocity,d.Facing),2.3f,2.3f,view.Velocity.sqrMagnitude<2)) return false;
                }
            }
            return true;
        }

        // How far the car still is from the line it wants to drive on.
        static float Beside(TrafficDriver d)=>(d.Crossing?0:d.Way.Offset(d.Lane,d.M))+d.Dodge-d.Left;

        static Vector3 Right(Vector3 f)=>new Vector3(f.z,0,-f.x);

        // The place beside the path follows its goal in one smooth swing.
        static void Drift(ref float left,ref float slope,float goal,float ds,float most)
        {
            float want=Mathf.Clamp((goal-left)/6,-most,most);
            slope=Mathf.Lerp(slope,want,1-Mathf.Exp(-ds/2.2f));
            left+=slope*ds;
        }
        static float Steepest(float speed)=>speed<3?Mathf.Lerp(.75f,.40f,speed/3):Mathf.Lerp(.40f,.13f,(speed-3)/8);

        // Fills Path with the points this driver will pass next.
        void Trace(TrafficDriver d)
        {
            var size=d.Size;
            float v=d.Speed,range=size.Front+8+v*1.6f+v*v/6;
            float h=d.Stride=Mathf.Max(1.2f,range/TrafficDriver.Sight);
            var way=d.Way;var move=d.Move;
            bool crossing=d.Crossing;
            float m=d.M,s=d.S,left=d.Left,slope=d.Slope,most=Steepest(d.Creep>0?0:v);
            int lane=d.Lane,n=0;
            for(;n<TrafficDriver.Sight;n++)
            {
                if(crossing)
                {
                    s+=h;
                    Drift(ref left,ref slope,d.Dodge,h,most);
                    if(s>=move.Length)
                    {
                        way=move.To;lane=move.Exit;m=way.First+s-move.Length;
                        left+=way.Offset(lane,way.First);
                        crossing=false;move=null;
                    }
                }
                else
                {
                    m+=h;
                    Drift(ref left,ref slope,way.Offset(lane,m)+d.Dodge,h,most);
                    if(m>=way.Last)
                    {
                        if(move==null) break;
                        left-=way.Offset(move.Lane,way.Last);
                        s=m-way.Last;
                        crossing=true;
                    }
                }
                Vector3 f=crossing?move.Forward(s):way.Forward(m);
                var side=new Vector3(-f.z,0,f.x);
                d.Path[n]=crossing?move.At(s)+side*left:way.At(m,left);
                d.Heading[n]=(f+side*slope).normalized;
            }
            d.Seen=n;
        }

        // Finds the nearest thing on the path ahead.
        void Sense(TrafficDriver d)
        {
            d.Room=1000;d.Lead=30;d.Blocked=false;
            float range=d.Seen*d.Stride+9,score=1000;
            foreach(var x in Drivers)
            {
                if(x==d || !x.Active) continue;
                var to=x.Position-d.Position;
                if(to.sqrMagnitude>range*range || Mathf.Abs(to.y)>5 || Vector3.Dot(to,d.Facing)<0) continue;
                var size=x.Size;
                var velocity=x.Knocked?Vector3.zero:x.Velocity;
                Look(d,x.Position,x.Facing,size.Half,size.Front,size.Rear,velocity,x.Knocked,0,ref score);
                // Somebody ahead who is still pulling into this lane counts as if they were in it already.
                if(d.Crossing || x.Crossing || x.Knocked || x.Way!=d.Way || x.Lane!=d.Lane || Mathf.Abs(Beside(x))<.4f) continue;
                float room=x.M-size.Rear-d.M-d.Size.Front;
                if(room<0 || room+x.Speed*1.3f>=score) continue;
                score=room+x.Speed*1.3f;
                d.Room=room;d.Lead=x.Speed;d.Blocked=false;
            }
            if(!view.Here) return;
            var gap=view.Car-d.Position;
            if(gap.sqrMagnitude>Mathf.Pow(range+70,2) || Mathf.Abs(gap.y)>5) return;
            float pace=view.Velocity.magnitude;
            if(Vector3.Dot(gap,d.Facing)>0) Look(d,view.Car,view.Facing,.95f,2.25f,2.25f,view.Velocity,pace<1.5f,0,ref score);
            // Someone who crosses the path is met where they will be, not where they are.
            if(pace>4 && Vector3.Dot(view.Velocity,d.Facing)<pace*.75f)
                Look(d,view.Car,view.Facing,.95f,2.25f,2.25f,view.Velocity,false,1,ref score);
            float closing=-Vector3.Dot(view.Velocity,d.Facing);
            if(closing>5 && Facing(d,gap) && d.Room<closing*1.5f+d.Speed*1.5f+10 && d.Lead<1 && !d.Crossing && d.Dodge==0)
            {
                // The player comes the wrong way down this lane. Move aside, away from their line.
                float at=d.Left-Vector3.Dot(gap,Right(d.Facing));
                float edge=d.Way.Half(d.M)-d.Size.Half-.35f,mid=d.Way.Offset(d.Lane,d.M);
                d.Dodge=at<=mid+.3f?Mathf.Min(2.3f,edge-mid):-1.6f;
                d.Settled=0;
                if(clock-d.Horn>3) { d.Horn=clock;d.Honk=true; }
            }
        }

        // Does the player really come down this lane? A queue in front or a car on its own side
        // is no reason to swerve, and close to a junction there is no room to come back.
        bool Facing(TrafficDriver d,Vector3 gap)
        {
            float m=d.M+Vector3.Dot(gap,d.Facing);
            if(d.Crossing || m>d.Way.Last-70) return false;
            var off=view.Car-d.Way.At(m,0);
            return Mathf.Abs(off.y)<3 && Mathf.Abs(-Vector3.Dot(off,Right(d.Way.Forward(m)))-d.Way.Offset(d.Lane,m))<2.3f;
        }

        void Look(TrafficDriver d,Vector3 at,Vector3 f,float half,float front,float rear,Vector3 velocity,bool still,float ahead,ref float score)
        {
            var mine=d.Size;
            var r=Right(f);
            float pace=Mathf.Max(d.Speed,4);
            bool Inside(Vector3 p,Vector3 h,float s)
            {
                var q=p-at;
                if(ahead>0) q-=velocity*Mathf.Min(2,s/pace);
                float along=Mathf.Abs(Vector3.Dot(h,f)),across=Mathf.Sqrt(Mathf.Max(0,1-along*along));
                float x=Mathf.Abs(Vector3.Dot(q,r)),z=Vector3.Dot(q,f),reach=mine.Half*across+.3f;
                return x<half+mine.Half*along+.32f && z<front+reach && z>-rear-reach && Mathf.Abs(q.y)<4;
            }
            for(int k=0;k<d.Seen;k++)
            {
                if(!Inside(d.Path[k],d.Heading[k],(k+1)*d.Stride)) continue;
                float hit=(k+1)*d.Stride;
                if(k>0)
                {
                    float lo=0,hi=1;
                    for(int i=0;i<4;i++)
                    {
                        float t=(lo+hi)*.5f;
                        if(Inside(Vector3.Lerp(d.Path[k-1],d.Path[k],t),d.Heading[k],(k+t)*d.Stride)) hi=t; else lo=t;
                    }
                    hit=(k+hi)*d.Stride;
                }
                float room=hit-mine.Front,lead=Mathf.Max(0,Vector3.Dot(velocity,d.Heading[k]));
                if(room+lead*1.3f>=score) return;
                score=room+lead*1.3f;
                d.Room=room;d.Lead=lead;d.Blocked=still;
                return;
            }
        }

        // ---- Junctions -----------------------------------------------------------

        void GiveWay(TrafficDriver d)
        {
            d.Line=1000;
            var move=d.Move;
            if(move==null || move.Hold<0) return;
            float at=d.Crossing?d.S:d.M-d.Way.Last,left=move.Hold-at-d.Size.Front;
            if(left<-.6f || left>62) return;
            char node=move.From.End;
            if(CrossingLayout.Is(node))
            {
                int light=CrossingLayout.Light(node,move.From.Group,Lights);
                float need=d.Speed*d.Speed;
                // Amber: whoever can still stop without a jolt does, and nobody sets off any more.
                // This also takes back a turn that somebody got while the light was green.
                if(light==0 && (!d.Granted || left>need/9) || light==1 && (left>need/6 || d.Speed<7))
                {
                    d.Line=Mathf.Max(0,left);
                    d.Ticket=0;
                    d.Granted=false;
                    return;
                }
            }
            if(d.Granted) return;
            if(left>40) return;
            bool square=TrafficRoads.Square(node);
            if(square)
            {
                if(left>24) return;
                if(Queues(d,move,at)) { d.Line=Mathf.Max(0,left);return; }
                if(d.Ticket==0) d.Ticket=++tickets;
            }
            if(Full(d,move) || square && !Turn(d,move,at) || !square && !Gap(d,move,at) || PlayerNear(d,move,at)) d.Line=Mathf.Max(0,left);
            else if(square) d.Granted=true;
        }

        // Somebody in front still waits for a turn. Whoever stands behind must not get one first:
        // everybody else would wait for a car that cannot move.
        bool Queues(TrafficDriver d,TrafficMove move,float at)
        {
            foreach(var x in Drivers)
            {
                if(x==d || !x.Active || x.Granted || x.Move==null || x.Move.From!=move.From) continue;
                if((x.Crossing?x.Move.Lane:x.Lane)!=(d.Crossing?move.Lane:d.Lane)) continue;
                float place=x.Crossing?x.S:x.M-x.Way.Last;
                if(place>at && place+x.Size.Front<x.Move.Hold+.6f) return true;
            }
            return false;
        }

        // Nobody enters a junction when there is no space behind it.
        bool Full(TrafficDriver d,TrafficMove move)
        {
            foreach(var x in Drivers)
            {
                if(x==d || !x.Active || x.Way!=move.To || x.Crossing || x.Speed>2.5f) continue;
                if(Mathf.Abs(x.Left-move.To.Offset(move.Exit,x.M))<2 && x.M-x.Size.Rear<move.To.First+d.Size.Front+d.Size.Rear+3) return true;
            }
            return false;
        }

        // The Night Market: whoever came first goes first, together with everyone who is
        // not in the way or has passed by the time the paths meet.
        bool Turn(TrafficDriver d,TrafficMove move,float at)
        {
            foreach(var x in Drivers)
            {
                if(x==d || !x.Active || x.Move==null || x.Move.From.End!=move.From.End || x.Move.From==move.From) continue;
                // Someone who has waited long enough is let in by those who came later.
                if(!x.Granted && !(x.Ticket>0 && x.Ticket<d.Ticket && x.Wait>4 && x.Line<3 && d.Wait<x.Wait)) continue;
                var them=roads.Near(x.Move,move);
                if(them.x<0) continue;
                if(!x.Granted) return false;
                float mine=Reaches(roads.Near(move,x.Move).x-at-d.Size.Front,d.Speed,d.Size.Pull);
                float gone=them.y-(x.Crossing?x.S:x.M-x.Way.Last)+x.Size.Rear;
                if(gone<=1 || x.Speed>3 && gone/x.Speed<mine-.5f) continue;
                return false;
            }
            return true;
        }

        // The roundabouts: join when nobody on the circle arrives at the same time.
        bool Gap(TrafficDriver d,TrafficMove move,float at)
        {
            float slack=Mathf.Lerp(1,.25f,(d.Wait-3)/9),joined=Reaches(move.Join-at,d.Speed,d.Size.Pull);
            foreach(var x in Drivers)
            {
                if(x==d || !x.Active || x.Knocked || x.Move==null || x.Move.From.End!=move.From.End || x.Move.From==move.From) continue;
                var pass=roads.Pass(move,x.Move);
                if(pass.x<0) continue;
                float place=x.Crossing?x.S:x.M-x.Way.Last;
                if(place<-60 || place-x.Size.Rear>pass.y+.5f) continue;
                // Somebody who has to stop before that is not on the way yet.
                bool waits=x.Move.Hold>=0 && x.Move.Hold<pass.x && place+x.Size.Front<x.Move.Hold+.5f;
                if(waits && (x.Speed<1 || x.Line<900)) continue;
                float soon=Mathf.Max(0,pass.x-place-x.Size.Front)/Mathf.Max(x.Speed+1,8);
                float gone=x.Speed<1?99:(pass.y-place+x.Size.Rear)/x.Speed;
                float start=Reaches(pass.z-at-d.Size.Front,d.Speed,d.Size.Pull);
                // A queue on the circle lets one in.
                if(x.Speed<1 && d.Wait>5 && pass.x-place-x.Size.Front>1.5f) continue;
                if(gone<start-.2f || soon>joined+1.8f*slack) continue;
                return false;
            }
            return true;
        }
        static float Reaches(float metres,float speed,float pull)
        {
            if(metres<=0) return 0;
            float most=9;
            float t=(-speed+Mathf.Sqrt(speed*speed+2*pull*metres))/pull;
            return Mathf.Max(t,metres/most);
        }

        bool PlayerNear(TrafficDriver d,TrafficMove move,float at)
        {
            if(!view.Here || view.Velocity.sqrMagnitude<4) return false;
            var to=view.Car-move.At(move.Hold);
            if(to.sqrMagnitude>210*210 || Mathf.Abs(to.y)>5) return false;
            for(float t=.3f;t<3.8f;t+=.35f)
            {
                float s=at+d.Speed*t+.5f*d.Size.Pull*t*t;
                if(s+d.Size.Front<move.Hold) continue;
                var gap=view.Car+view.Velocity*t-move.At(s);
                gap.y=0;
                if(gap.sqrMagnitude<Mathf.Pow(3.4f+d.Size.Front,2)) return true;
            }
            return false;
        }

        void Lamps(TrafficDriver d)
        {
            int signal=0;
            var move=d.Move;
            if(d.Crossing)
            {
                if(TrafficRoads.Square(move.From.End)) signal=move.Sweep<135?-1:move.Sweep>225?1:0;
                else signal=move.Lane==1 || move.Length-d.S<72?-1:move.Sweep>200?1:0;
            }
            else
            {
                float goal=d.Way.Offset(d.Lane,d.M)-d.Left;
                if(Mathf.Abs(goal)>.7f) signal=goal>0?-1:1;
                else if(move!=null && d.Way.Last-d.M<70) signal=move.Sweep<135?-1:move.Sweep>(TrafficRoads.Square(d.Way.End)?225:200)?1:0;
            }
            d.Signal=signal;
        }

        // ---- Driving -----------------------------------------------------------

        float Allowed(TrafficDriver d)
        {
            if(d.Crossing) return d.Move.Speed(d.S)*Mathf.Lerp(1,d.Nerve,.5f);
            float v=d.Way.Speed(d.M)*d.Nerve;
            if(d.Move==null) return Mathf.Min(v,Mathf.Sqrt(2*1.5f*Mathf.Max(0,d.Way.Last-d.M)));
            // Whoever has swerved waits for a space in the lane before the junction.
            if(d.Dodge!=0) v=Mathf.Min(v,Mathf.Sqrt(3*Mathf.Max(0,d.Way.Last-d.M-14)));
            float enter=d.Move.Pace[0];
            return Mathf.Min(v,Mathf.Sqrt(enter*enter+2*1.5f*Mathf.Max(0,d.Way.Last-d.M)));
        }

        // The Intelligent Driver Model: keep a time gap, brake gently when there is
        // space and hard when there is none.
        internal static float Pedal(float v,float top,float room,float lead,float pull,float headway,float stand)
        {
            float a=v<=top?pull*(1-Mathf.Pow(v/Mathf.Max(top,.5f),4)):-Mathf.Min(2.4f,(v-top)*1.3f);
            if(room<900)
            {
                float want=stand+Mathf.Max(0,v*headway+v*(v-lead)/(2*Mathf.Sqrt(pull*2.2f)));
                float part=want/Mathf.Max(room,.15f);
                a-=pull*part*part;
            }
            return Mathf.Clamp(a,-7.8f,pull);
        }

        void Drive(TrafficDriver d,float dt)
        {
            var size=d.Size;
            float top=d.Creep>0?Mathf.Min(2.8f,Allowed(d)):Allowed(d);
            float a=Pedal(d.Speed,top,d.Room,d.Lead,size.Pull,d.Headway,!d.Blocked?2.2f:Mathf.Abs(Beside(d))>.5f?.5f:6.5f);
            if(d.Line<900)
            {
                float left=Mathf.Max(.05f,d.Line-.5f);
                float need=d.Speed*d.Speed/(2*left);
                if(need>1.5f) a=Mathf.Min(a,-Mathf.Min(need,7));
                else if(left<.3f) a=Mathf.Min(a,-3);
                else a=Mathf.Min(a,left*.5f-d.Speed*.35f);
            }
            d.Speed=Mathf.Max(0,d.Speed+a*dt);
            if(d.Speed<.12f && a<.05f) d.Speed=0;
            bool standing=d.Speed<.5f && a<.4f;
            d.Braking=a<-.8f || standing || d.Braking && a<-.25f;
            float ds=d.Speed*dt,most=Steepest(d.Creep>0?0:d.Speed);
            d.Creep=Mathf.Max(0,d.Creep-ds);
            d.Room-=(d.Speed-d.Lead)*dt;
            if(d.Line<900) d.Line=Mathf.Max(0,d.Line-ds);
            d.Twist*=Mathf.Exp(-ds/4.5f);
            if(d.Crossing)
            {
                d.S+=ds;
                Drift(ref d.Left,ref d.Slope,d.Dodge,ds,most);
                if(d.Granted && d.S-size.Rear>d.Move.Free) { d.Granted=false;d.Ticket=0; }
                if(d.S>=d.Move.Length)
                {
                    var move=d.Move;
                    d.Way=move.To;d.Lane=move.Exit;
                    d.M=d.Way.First+d.S-move.Length;
                    d.Left+=d.Way.Offset(d.Lane,d.Way.First);
                    d.Crossing=d.Granted=false;d.Ticket=0;d.Dodge=0;d.Settled=3;
                    d.Move=Choose(d,-1);
                }
            }
            else
            {
                d.M+=ds;
                Drift(ref d.Left,ref d.Slope,d.Way.Offset(d.Lane,d.M)+d.Dodge,ds,most);
                if(d.M>=d.Way.Last && d.Move!=null)
                {
                    d.Left-=d.Way.Offset(d.Move.Lane,d.Way.Last);
                    d.S=d.M-d.Way.Last;
                    d.Crossing=true;d.Dodge=0;
                }
            }
            Pose(d);
        }

        static void Pose(TrafficDriver d)
        {
            var f=d.Crossing?d.Move.Forward(d.S):d.Way.Forward(d.M);
            var side=new Vector3(-f.z,0,f.x);
            d.Position=d.Crossing?d.Move.At(d.S)+side*d.Left:d.Way.At(d.M,d.Left);
            f=(f+side*d.Slope).normalized;
            if(Mathf.Abs(d.Twist)>.0005f)
            {
                float c=Mathf.Cos(d.Twist),s=Mathf.Sin(d.Twist);
                f=new Vector3(f.x*c+f.z*s,f.y,f.z*c-f.x*s);
            }
            d.Facing=f;
        }

        // ---- After a bump --------------------------------------------------------

        public void Knock(TrafficDriver d)
        {
            d.Knocked=true;
            d.Granted=false;d.Ticket=0;
            d.Signal=2;d.Braking=true;
            d.Wait=0;
        }

        // The driver carries on from wherever the car came to rest, if that is possible.
        public bool Resume(TrafficDriver d)
        {
            float best=1e9f,at=0;
            for(float x=-24;x<=24;x+=.75f)
            {
                float s=(d.Crossing?d.S:d.M)+x;
                if(d.Crossing?s<0 || s>d.Move.Length-1:s<d.Way.First || s>d.Way.Last-1) continue;
                var gap=(d.Crossing?d.Move.At(s):d.Way.At(s,d.Way.Offset(d.Lane,s)))-d.Position;
                if(gap.sqrMagnitude<best) { best=gap.sqrMagnitude;at=s; }
            }
            if(best>13*13) return false;
            var f=d.Crossing?d.Move.Forward(at):d.Way.Forward(at);
            var to=d.Position-(d.Crossing?d.Move.At(at):d.Way.At(at,0));
            if(Mathf.Abs(to.y)>1.2f) return false;
            float left=-Vector3.Dot(to,Right(f)),turn=Mathf.Atan2(f.z*d.Facing.x-f.x*d.Facing.z,f.x*d.Facing.x+f.z*d.Facing.z);
            if(Mathf.Abs(turn)>1.15f || Mathf.Abs(left)>(d.Crossing?7:d.Way.Half(at)-d.Size.Half)) return false;
            if(d.Crossing) d.S=at; else d.M=at;
            d.Left=left;d.Slope=0;d.Twist=turn;d.Dodge=0;d.Creep=8;
            d.Speed=0;d.Wait=0;d.Settled=0;d.Signal=0;
            d.Knocked=false;
            Pose(d);
            return true;
        }
    }
}
