using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // The people of one great crossing. Where each of them wants to be follows from the clock of
    // the lights alone. On top of that they step aside for cars and for each other, so that no
    // car ever touches anybody. Nothing here draws, and nothing is allocated while the game runs.
    internal sealed class CrowdWalk
    {
        public const int LongHair=1,Coat=2,Skirt=4,Pack=8,Bag=16,Umbrella=32,Phone=64,Cap=128;
        public const float Room=.62f;           // between two people who walk
        const float Clearance=.42f;             // between a person and the side of a car
        const float Raised=.17f;                // the pavement over the road
        public struct Car { public Vector3 At,Facing,Velocity;public float Half,Front,Rear; }

        public sealed class Person
        {
            // Walkers: a place to wait, both ends of the stripes, and a place on the other side.
            internal CrossingLayout.Corner From,To;
            internal Vector3 A,B,C,D;
            internal float First,Second,Total,Delay,Pace;
            internal int Group;
            // People who stroll up and down behind the kerb, or stand somewhere.
            internal CrossingLayout.Corner Along;
            internal float Deep,Reach,Start;
            internal Vector3 Look;
            // What anybody can see.
            public Vector3 At;
            public float Yaw,Phase,Speed;
            public bool OnRoad;
            internal Vector2 Aside;
            public int Flags,Seed;
            public float Tall,Shy;              // height, and the rain it takes to open the umbrella
            public uint Skin,Hair,Top,Legs;
            public bool Walks=>From!=null;
        }

        public readonly char Node;
        public readonly Vector3 Centre;
        public readonly Person[] People;
        public readonly Car[] Cars=new Car[24];
        public int CarCount;
        // Neighbours are looked up in squares of a little over a metre.
        const int Side=128;
        const float Cell=1.3f;
        readonly int[] heads=new int[Side*Side],next;
        bool fresh=true;

        public CrowdWalk(char node)
        {
            Node=node;
            Centre=CityRoads.Node(node);
            var list=new List<Person>();
            var dice=new Dice(node*97+5);
            var taken=new List<Vector3>();
            foreach(var link in CrossingLayout.Links(node))
            {
                const int lanes=14;
                for(int row=0;row<(link.Over?5:4);row++)
                    for(int lane=0;lane<lanes;lane++)
                    {
                        // Lanes in both directions lie side by side.
                        float x=((lane+.5f)/lanes-.5f)*(CrossingLayout.Band-.7f);
                        if(!Gate(link.From,link.Start+link.Side*x,-link.Way,out var b) || !Gate(link.To,link.End+link.Side*x,link.Way,out var c)) continue;
                        if(!Stand(link.From,b,ref dice,taken,out var a) || !Stand(link.To,c,ref dice,taken,out var d)) continue;
                        var p=new Person{From=link.From,To=link.To,A=a,B=b,C=c,D=d,Group=lane&1};
                        p.First=Vector3.Distance(a,b);
                        p.Second=p.First+Vector3.Distance(b,c);
                        p.Total=p.Second+Vector3.Distance(c,d);
                        // Whoever stands at the kerb leaves first. Some come late.
                        p.Delay=.4f+p.First*.22f+row*.5f+dice.Between(0,1.3f)+(!link.Over && dice.Chance(.34f)?dice.Between(5,13):0);
                        p.Pace=Mathf.Max(link.Over?dice.Between(2,2.25f):dice.Between(1.25f,1.68f),p.Total/(CrossingLayout.Walk-1-p.Delay));
                        Dress(p,ref dice,node);
                        list.Add(p);
                    }
            }
            foreach(var corner in CrossingLayout.Corners(node))
            {
                if(corner.Wedge) continue;
                // Friends who wait for somebody.
                for(int i=0;i<(corner.Island?15:11);i++)
                {
                    var middle=corner.At(0)+corner.Way*3.4f+corner.Side*dice.Between(-15,15);
                    if(!Stand(corner,middle,ref dice,taken,out var at)) continue;
                    var p=new Person{A=at,Look=Quaternion.Euler(0,dice.Between(0,360),0)*Vector3.forward};
                    Dress(p,ref dice,node);
                    if(dice.Chance(.55f)) p.Flags|=Phone;
                    list.Add(p);
                    // Two who talk look at each other.
                    var q=at+p.Look*.95f;
                    if(i%2!=0 || !Free(corner,q,taken,.55f)) continue;
                    taken.Add(q);
                    var other=new Person{A=q,Look=-p.Look};
                    Dress(other,ref dice,node);
                    list.Add(other);
                }
                if(corner.Island) continue;
                float half=corner.Radius*corner.Open*.5f*Mathf.Deg2Rad;
                for(int i=0;i<16;i++)
                {
                    var p=new Person{Along=corner,Deep=(i&1)==0?6.35f+dice.Between(0,.2f):7.1f+dice.Between(0,.25f),Reach=half*.95f,
                        Start=dice.Between(0,half*4),Pace=dice.Between(1.1f,1.5f)};
                    Dress(p,ref dice,node);
                    list.Add(p);
                }
            }
            // Fewer people on slower computers: any first part of the list is spread over the whole crossing.
            for(int i=list.Count-1;i>0;i--) { int k=dice.Pick(i+1);(list[i],list[k])=(list[k],list[i]); }
            People=list.ToArray();
            next=new int[People.Length];
        }

        // Where a lane reaches the pavement.
        static bool Gate(CrossingLayout.Corner corner,Vector3 p,Vector3 back,out Vector3 gate)
        {
            for(float d=-7;d<9;d+=.1f)
            {
                gate=p+back*d;
                if(corner.Depth(gate)>=.62f) return corner.Depth(gate+back*.8f)>.8f;
            }
            gate=p;
            return false;
        }
        static bool Free(CrossingLayout.Corner corner,Vector3 p,List<Vector3> taken,float gap)
        {
            float deep=corner.Depth(p);
            if(deep<.85f || deep>5.7f) return false;
            var q=p-corner.Centre;
            float x=Mathf.Abs(Vector3.Dot(q,corner.Side)),z=Vector3.Dot(q,corner.Way),r=q.magnitude;
            // The garden with the fox, and the trees in front of the shops.
            if(corner.Island && (r>60.6f || z>55.4f && x<19.5f)) return false;
            if(!corner.Island && z>57.4f && x>7.5f && x<17.5f) return false;
            foreach(int s in new[]{-1,1})
            {
                float t=corner.Along(s*corner.Gate*.5f);
                if((corner.At(t)+corner.Inward(t)-p).sqrMagnitude<1.7f*1.7f) return false;
            }
            foreach(var other in taken) if((other-p).sqrMagnitude<gap*gap) return false;
            return true;
        }
        static bool Stand(CrossingLayout.Corner corner,Vector3 gate,ref Dice dice,List<Vector3> taken,out Vector3 at)
        {
            for(int i=0;i<60;i++)
            {
                float reach=1.2f+i*.13f;
                at=gate+Quaternion.Euler(0,dice.Between(0,360),0)*Vector3.forward*(reach*Mathf.Sqrt(dice.Next()));
                if(!Free(corner,at,taken,.72f)) continue;
                taken.Add(at);
                return true;
            }
            at=gate;
            return false;
        }

        static readonly uint[] Skins={0xE8BFA0,0xDDB08E,0xF0CDB2,0xC99873,0xA87552,0x7A5138,0xE3B695},
            Hairs={0x17120F,0x1D1815,0x241B16,0x120F0E,0x3A2A1F,0x5A3D28,0x7A5A3C,0x8C8C90,0xB9A07A,0x6C3B52},
            Tops={0x20242B,0x2A2D33,0x3A3D42,0x59483A,0x8A7355,0xC9BDA8,0xDAD8D2,0x26344A,0x2F4A3E,0x5B2B30,0x8D2F2C,0xC48A2E,0x43618A,0xB9778A,0x6E6F74,0xE7E4DD},
            Pants={0x1B1D22,0x23262C,0x2C3546,0x33405A,0x4A4A4C,0x6C6152,0x9B8E78,0x1F1F21};

        static void Dress(Person p,ref Dice dice,char node)
        {
            p.Seed=dice.Pick(256);
            p.Tall=dice.Between(.90f,1.055f);
            p.Shy=dice.Chance(.80f)?dice.Between(.10f,.46f):9;
            p.Skin=Skins[dice.Pick(Skins.Length)];
            p.Hair=Hairs[dice.Pick(dice.Chance(.72f)?4:Hairs.Length)];
            p.Top=Tops[dice.Pick(dice.Chance(.5f)?8:Tops.Length)];
            p.Legs=Pants[dice.Pick(Pants.Length)];
            if(dice.Chance(.46f)) p.Flags|=LongHair;
            if(dice.Chance(.38f)) p.Flags|=Coat;
            else if((p.Flags&LongHair)!=0 && dice.Chance(.42f)) p.Flags|=Skirt;
            if(dice.Chance(.24f)) p.Flags|=Pack;
            else if(dice.Chance(.34f)) p.Flags|=Bag;
            if(p.Walks && dice.Chance(.13f)) p.Flags|=Phone;
            if((p.Flags&LongHair)==0 && dice.Chance(.14f)) p.Flags|=Cap;
        }

        public void Rest() { fresh=true; }

        // Where the clock wants somebody to be, and the way they look.
        void Wish(Person p,float time,float walking,int round,out Vector3 at,out Vector3 look)
        {
            if(p.Walks)
            {
                bool back=((round+p.Group)&1)!=0;
                float s=walking<0?0:Mathf.Clamp((walking-p.Delay)*p.Pace,0,p.Total),d=back?p.Total-s:s;
                Vector3 way;
                if(d<p.First) { at=Vector3.Lerp(p.A,p.B,d/p.First);way=p.B-p.A; }
                else if(d<p.Second) { at=Vector3.Lerp(p.B,p.C,(d-p.First)/(p.Second-p.First));way=p.C-p.B; }
                else { at=Vector3.Lerp(p.C,p.D,(d-p.Second)/Mathf.Max(.01f,p.Total-p.Second));way=p.D-p.C; }
                // Whoever stands looks over the road.
                if(s<=0) look=back?p.B-p.C:p.C-p.B;
                else if(s>=p.Total) look=back?p.C-p.B:p.B-p.C;
                else look=back?-way:way;
                return;
            }
            if(p.Along!=null)
            {
                float run=Mathf.Repeat(time*p.Pace+p.Start,p.Reach*4);
                bool forth=run<p.Reach*2;
                float t=p.Along.Along((forth?run:p.Reach*4-run)-p.Reach);
                var n=p.Along.Inward(t);
                at=p.Along.At(t)+n*p.Deep;
                look=Vector3.Cross(Vector3.up,n)*(forth?1:-1);
                // Along() counts from road A to road B.
                if(Vector3.Dot(look,p.Along.At(t+.02f)-p.Along.At(t-.02f))*(forth?1:-1)<0) look=-look;
                return;
            }
            at=p.A;look=p.Look;
        }

        // One picture. A race leaves everybody on the pavement.
        public void Step(float time,float dt,int count,bool racing)
        {
            count=Mathf.Min(count,People.Length);
            float walking=racing?-1:CrossingLayout.Walking(Node,time);
            int round=CrossingLayout.Round(Node,time);
            bool snap=fresh || dt<=0;
            fresh=false;
            bool busy=walking>=0;
            if(busy) Sort(count);
            for(int i=0;i<count;i++)
            {
                var p=People[i];
                Wish(p,time,walking,round,out var wish,out var look);
                if(snap) p.Aside=Vector2.zero;
                else if(p.Walks && busy)
                {
                    p.Aside*=Mathf.Exp(-.9f*dt);
                    if(p.OnRoad) Dodge(p,dt);
                    Apart(i,p,dt);
                    p.Aside=Vector2.ClampMagnitude(p.Aside,16);
                }
                else p.Aside=Vector2.MoveTowards(p.Aside,Vector2.zero,1.6f*dt);
                var at=new Vector3(wish.x+p.Aside.x,Centre.y,wish.z+p.Aside.y);
                float deep=-1;
                if(p.Walks)
                {
                    deep=Mathf.Max(p.From.Depth(at),p.To.Depth(at));
                    p.OnRoad=deep<.45f;
                    if(p.OnRoad) Clear(p,wish,ref at);
                }
                at.y+=p.Walks?Raised*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.28f,.06f,deep)):Raised;
                float turn=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
                if(snap)
                {
                    p.At=at;p.Yaw=turn;p.Speed=0;p.Phase=p.Seed;
                    continue;
                }
                var move=at-p.At;
                move.y=0;
                float gone=move.magnitude,speed=gone/dt;
                p.At=at;
                p.Speed=Mathf.Lerp(p.Speed,Mathf.Min(speed,6),1-Mathf.Exp(-9*dt));
                if(gone<2) p.Phase=Mathf.Repeat(p.Phase+gone/Stride(p.Speed,p.Tall),1);
                if(speed>.5f) turn=Mathf.Atan2(move.x,move.z)*Mathf.Rad2Deg;
                p.Yaw=Mathf.LerpAngle(p.Yaw,turn,1-Mathf.Exp(-(speed>.5f?7:3)*dt));
            }
        }
        // Swing of a leg to one side, and the metres that two steps cover. The shader uses the same swing.
        public static float Swing(float speed)=>speed<.05f?0:Mathf.Min(.66f,Mathf.Min(1,speed*2.2f)*(.22f+.135f*speed));
        static float Stride(float speed,float tall)=>Mathf.Max(.5f,3.52f*tall*Mathf.Sin(Swing(speed)));

        int Square(Vector3 p)
        {
            int x=(int)((p.x-Centre.x)/Cell+Side*.5f),z=(int)((p.z-Centre.z)/Cell+Side*.5f);
            return x<1 || z<1 || x>=Side-1 || z>=Side-1?-1:z*Side+x;
        }
        void Sort(int count)
        {
            System.Array.Clear(heads,0,heads.Length);
            for(int i=0;i<count;i++)
            {
                if(People[i].Speed<.2f && !People[i].OnRoad) continue;
                int s=Square(People[i].At);
                if(s<0) continue;
                next[i]=heads[s];heads[s]=i+1;
            }
        }
        // Keep an arm's length from whoever comes close.
        void Apart(int me,Person p,float dt)
        {
            int s=Square(p.At);
            if(s<0 || p.Speed<.2f && !p.OnRoad) return;
            for(int z=-Side;z<=Side;z+=Side)
                for(int x=-1;x<=1;x++)
                    for(int k=heads[s+z+x];k>0;k=next[k-1])
                    {
                        if(k-1==me) continue;
                        float dx=p.At.x-People[k-1].At.x,dz=p.At.z-People[k-1].At.z,d=dx*dx+dz*dz;
                        if(d>=Room*Room) continue;
                        d=Mathf.Sqrt(d);
                        if(d<.01f) { dx=me<k-1?.01f:-.01f;d=.01f; }
                        float push=(1-d/Room)*3.4f*dt/d;
                        p.Aside.x+=dx*push;p.Aside.y+=dz*push;
                    }
        }
        // Out of the way of a car that comes, as fast as it takes.
        void Dodge(Person p,float dt)
        {
            for(int k=0;k<CarCount;k++)
            {
                ref var car=ref Cars[k];
                var way=car.Velocity;way.y=0;
                float speed=way.magnitude;
                if(speed<.4f) continue;
                way/=speed;
                float dx=p.At.x-car.At.x,dz=p.At.z-car.At.z;
                float ahead=dx*way.x+dz*way.z,beside=dx*way.z-dz*way.x;
                float wide=car.Half+1.15f,reach=car.Front+1+speed*1.7f;
                if(ahead<-car.Rear-.6f || ahead>reach || Mathf.Abs(beside)>=wide) continue;
                float left=Mathf.Max(.05f,(ahead-car.Front-.5f)/speed);
                float rate=Mathf.Clamp((wide-Mathf.Abs(beside))/left*1.35f,.8f,7)*dt*(beside<0?-1:1);
                p.Aside.x+=way.z*rate;p.Aside.y-=way.x*rate;
            }
        }
        // The last word: nobody stands where a car is.
        void Clear(Person p,Vector3 wish,ref Vector3 at)
        {
            for(int k=0;k<CarCount;k++)
            {
                ref var car=ref Cars[k];
                var f=car.Facing;f.y=0;
                if(f.sqrMagnitude<.01f) continue;
                f.Normalize();
                float dx=at.x-car.At.x,dz=at.z-car.At.z;
                float ahead=dx*f.x+dz*f.z,beside=dx*f.z-dz*f.x,wide=car.Half+Clearance;
                if(ahead>car.Front+Clearance || ahead<-car.Rear-Clearance || Mathf.Abs(beside)>=wide) continue;
                float gap=wide-Mathf.Abs(beside);
                float front=car.Front+Clearance-ahead,rear=ahead+car.Rear+Clearance;
                if(gap<=Mathf.Min(front,rear))
                {
                    float s=beside<0?-gap:gap;
                    at.x+=f.z*s;at.z-=f.x*s;
                }
                else
                {
                    float s=front<rear?front:-rear;
                    at.x+=f.x*s;at.z+=f.z*s;
                }
                p.Aside=new Vector2(at.x-wish.x,at.z-wish.z);
            }
        }
    }
}
