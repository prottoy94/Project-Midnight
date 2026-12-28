using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    public enum CyberStyle { Hive, Corporate, Circuit, Glass, Plant, Media, Armour, Cells }
    // Where a building belongs: beside a road, behind that row, a giant, or between everything else.
    public enum CyberRow { Street, Second, Giant, Infill }

    public readonly struct CyberPlot
    {
        public readonly Vector3 At,Face;      // middle of the plan at ground level, and the side towards the road
        public readonly float Width,Depth,Height;
        public readonly CyberStyle Style;
        public readonly CyberRow Row;
        public readonly int Seed;
        public readonly string Road;          // the road that it faces, or nothing
        public Vector3 Across=>Vector3.Cross(Face,Vector3.up);
        public float Reach=>Mathf.Sqrt(Width*Width+Depth*Depth)*.5f;
        public CyberPlot(Vector3 at,Vector3 face,float width,float depth,float height,CyberStyle style,CyberRow row,int seed,string road="")
        {
            At=new Vector3(at.x,CyberLayout.Ground,at.z);Face=new Vector3(face.x,0,face.z).normalized;
            Width=width;Depth=depth;Height=height;Style=style;Row=row;Seed=seed;Road=road;
        }
        public Vector3 Point(float x,float y,float z)=>At+Across*x+Vector3.up*y+Face*z;
        // Distance in plan view from a point to the walls, and 0 inside.
        public float Clearance(float px,float pz)
        {
            float dx=px-At.x,dz=pz-At.z;
            var side=Across;
            float x=Mathf.Max(0,Mathf.Abs(dx*side.x+dz*side.z)-Width*.5f),z=Mathf.Max(0,Mathf.Abs(dx*Face.x+dz*Face.z)-Depth*.5f);
            return Mathf.Sqrt(x*x+z*z);
        }
        public bool Meets(in CyberPlot other,float gap)
        {
            float dx=other.At.x-At.x,dz=other.At.z-At.z,far=Reach+other.Reach+gap;
            if(dx*dx+dz*dz>far*far) return false;
            return !Apart(this,other,dx,dz,gap) && !Apart(other,this,dx,dz,gap);
        }
        static bool Apart(CyberPlot a,CyberPlot b,float dx,float dz,float gap)
        {
            Vector3 s=a.Across,f=a.Face,t=b.Across,g=b.Face;
            float Half(Vector3 axis)=>(Mathf.Abs(axis.x*t.x+axis.z*t.z)*b.Width+Mathf.Abs(axis.x*g.x+axis.z*g.z)*b.Depth)*.5f;
            return Mathf.Abs(dx*s.x+dz*s.z)>a.Width*.5f+Half(s)+gap || Mathf.Abs(dx*f.x+dz*f.z)>a.Depth*.5f+Half(f)+gap;
        }
    }

    // A walkway between two houses, or the great house that stands across the street.
    public readonly struct CyberBridge
    {
        public readonly Vector3 From,To;
        public readonly float Wide,Tall;
        public readonly int Seed;
        public CyberBridge(Vector3 from,Vector3 to,float wide,float tall,int seed) { From=from;To=to;Wide=wide;Tall=tall;Seed=seed; }
    }

    // The plan of the Cyberpunk District. It holds numbers only, so the tests can look for a
    // tower on a road without building the city.
    public static class CyberLayout
    {
        public const float Ground=4.8f;
        public static readonly Vector3 Centre=new Vector3(-2560,Ground,-2130);
        public const string Nodes="ΔΛΣΨ";
        public const string Street="ΔΣ",Deck="ΨΛ",East="ΛΣ",Docks="ΣΨ",Hives="ΨΔ",Causeway="4Δ",Bridge="LΛ";
        public static readonly Vector3 Spire=new Vector3(-2318,Ground,-2142);
        public const float SpireRadius=38,SpireHeight=404;
        // The great house across the street, measured from Floodgate.
        public const float GateFrom=1168,GateTo=1212;
        const int Cuts=144;
        static readonly float[] rim=new float[Cuts];
        static readonly List<(Vector3 at,float free)> samples=new List<(Vector3,float)>();
        static readonly Dictionary<long,List<int>> near=new Dictionary<long,List<int>>();
        static readonly Dictionary<long,List<int>> taken=new Dictionary<long,List<int>>();
        static readonly List<CyberPlot> plots=new List<CyberPlot>();
        static readonly List<CyberBridge> bridges=new List<CyberBridge>();
        static readonly List<Vector3[]> lanes=new List<Vector3[]>();
        public static IReadOnlyList<CyberPlot> Plots=>plots;
        public static IReadOnlyList<CyberBridge> Bridges=>bridges;
        // Ways through the air. Every way is closed and runs in one direction.
        public static IReadOnlyList<Vector3[]> Lanes=>lanes;
        public static IReadOnlyList<Vector3> Stacks=>stacks;
        static readonly List<Vector3> stacks=new List<Vector3>();

        public static Vector3 Around(float degrees,float radius,float y=Ground)=>
            new Vector3(Centre.x+Mathf.Sin(degrees*Mathf.Deg2Rad)*radius,y,Centre.z+Mathf.Cos(degrees*Mathf.Deg2Rad)*radius);
        public static float Bearing(float x,float z)=>Mathf.Repeat(Mathf.Atan2(x-Centre.x,z-Centre.z)*Mathf.Rad2Deg,360);
        // Distance from the middle to the edge of the made ground.
        public static float Rim(float degrees)
        {
            float k=Mathf.Repeat(degrees,360)*Cuts/360;
            int i=(int)k;
            return Mathf.Lerp(rim[i%Cuts],rim[(i+1)%Cuts],k-i);
        }
        // The water between Floodgate and Aurora Deck has an open front without a wall.
        public static bool Waterfront(float degrees)=>degrees>27 && degrees<78;
        // 1 in the district and 0 far from it. The air changes over the last 400 m.
        public static float Inside(Vector3 eye)
        {
            float x=eye.x-Centre.x,z=eye.z-Centre.z;
            return Mathf.SmoothStep(1,0,Mathf.InverseLerp(1130,1530,Mathf.Sqrt(x*x+z*z)));
        }
        public static bool OnLand(float x,float z,float inside)=>
            Mathf.Sqrt((x-Centre.x)*(x-Centre.x)+(z-Centre.z)*(z-Centre.z))<Rim(Bearing(x,z))-inside;

        static Street Road(string id)
        {
            foreach(var e in CityRoads.Links) if(e.Id==id) return e;
            return null;
        }
        static long Key(float x,float z)=>((long)Mathf.FloorToInt(x/64)<<32)^(uint)Mathf.FloorToInt(z/64);

        static CyberLayout()
        {
            Outline();
            foreach(var e in CityRoads.Links)
            {
                if(NightDistrict.Zone(e.Id)!=NightDistrict.Cyber) continue;
                for(float m=0;m<=e.Line.Length;m+=6) Keep(e.Line.At(m),19.5f);
            }
            foreach(char id in Nodes) Keep(CityRoads.Node(id),119);
            Keep(Spire,SpireRadius+16);
            Stacking();
            GreatHouse();
            Giants();
            foreach(string id in new[]{Street,Deck,East,Docks,Hives})
                for(int side=-1;side<=1;side+=2) Row(Road(id),side);
            Infill();
            Walkways();
            Airways();
        }

        static void Keep(Vector3 p,float free)
        {
            int id=samples.Count;
            samples.Add((p,free));
            float reach=free+58;
            for(float x=Mathf.Floor((p.x-reach)/64);x<=Mathf.Floor((p.x+reach)/64);x++)
                for(float z=Mathf.Floor((p.z-reach)/64);z<=Mathf.Floor((p.z+reach)/64);z++)
                {
                    long key=Key(x*64+1,z*64+1);
                    if(!near.TryGetValue(key,out var list)) near[key]=list=new List<int>();
                    list.Add(id);
                }
        }

        static void Outline()
        {
            var raw=new float[Cuts];
            void Reach(Vector3 p,float margin)
            {
                float r=Mathf.Sqrt((p.x-Centre.x)*(p.x-Centre.x)+(p.z-Centre.z)*(p.z-Centre.z))+margin;
                int i=Mathf.RoundToInt(Bearing(p.x,p.z)*Cuts/360);
                for(int k=-1;k<=1;k++) raw[(i+k+Cuts)%Cuts]=Mathf.Max(raw[(i+k+Cuts)%Cuts],r);
            }
            foreach(var (id,margin) in new[]{(East,42f),(Docks,150f),(Hives,104f)})
            {
                var line=Road(id).Line;
                for(float m=0;m<line.Length;m+=6) Reach(line.At(m),margin);
            }
            foreach(char id in Nodes)
                for(int k=0;k<72;k++) Reach(CityRoads.Node(id)+Quaternion.Euler(0,k*5,0)*Vector3.forward*118,0);
            for(int i=0;i<Cuts;i++)
            {
                // A bay with a curved front opens to the north-east.
                float g=i*360f/Cuts;
                if(g>14 && g<90) raw[i]=Mathf.Max(raw[i],Mathf.Lerp(960,585,Mathf.Sin(Mathf.InverseLerp(14,90,g)*Mathf.PI)));
            }
            for(int i=0;i<Cuts;i++)
            {
                float a=raw[(i+Cuts-1)%Cuts],b=raw[i],c=raw[(i+1)%Cuts];
                rim[i]=Mathf.Max(b,(a+2*b+c)*.25f);
            }
        }

        // Is the plot clear of roads, junctions and other houses, and does it stand on land?
        static bool Free(in CyberPlot p,float gap,float shore)
        {
            Vector3 s=p.Across*(p.Width*.5f),f=p.Face*(p.Depth*.5f);
            for(int i=0;i<4;i++)
            {
                var c=p.At+(i%2==0?s:-s)+(i<2?f:-f);
                if(!OnLand(c.x,c.z,shore)) return false;
            }
            if(near.TryGetValue(Key(p.At.x,p.At.z),out var list))
                foreach(int id in list)
                    if(p.Clearance(samples[id].at.x,samples[id].at.z)<samples[id].free) return false;
            for(int i=-1;i<=1;i++)
                for(int j=-1;j<=1;j++)
                    if(taken.TryGetValue(Key(p.At.x+i*64,p.At.z+j*64),out var there))
                        foreach(int id in there) if(p.Meets(plots[id],gap)) return false;
            return true;
        }
        static void Take(CyberPlot p)
        {
            long key=Key(p.At.x,p.At.z);
            if(!taken.TryGetValue(key,out var list)) taken[key]=list=new List<int>();
            list.Add(plots.Count);
            plots.Add(p);
        }

        // Chimneys with a flame stand on the dock side.
        static void Stacking()
        {
            foreach(var (degrees,back) in new[]{(214f,62f),(226f,70f),(239f,58f)})
            {
                var p=Around(degrees,Rim(degrees)-back);
                stacks.Add(p);
                Keep(p,22);
            }
        }

        // Two legs beside the street. The builder lays the body of the house over them.
        static void GreatHouse()
        {
            var line=Road(Street).Line;
            float mid=(GateFrom+GateTo)*.5f;
            for(int side=-1;side<=1;side+=2)
            {
                var inward=line.Side(mid)*-side;
                Take(new CyberPlot(line.Lane(mid,side*36.5f),inward,GateTo-GateFrom,30,112,CyberStyle.Media,CyberRow.Street,7001+side,Street));
            }
        }

        // Some thirty giants. They stand far apart and grow towards the middle.
        static void Giants()
        {
            var dice=new Dice(4711);
            int count=0;
            for(int k=0;k<2600 && count<32;k++)
            {
                float g=dice.Between(0,360),r=Mathf.Sqrt(dice.Next())*980;
                var at=Around(g,r);
                float middle=Mathf.Clamp01(1-r/1000);
                float w=dice.Between(40,62),d=dice.Between(38,54),h=Mathf.Lerp(150,330,middle)*dice.Between(.82f,1.18f);
                var p=new CyberPlot(at,Turn(dice.Between(0,360)),w,d,h,(CyberStyle)dice.Pick(4),CyberRow.Giant,9000+k);
                if((at-Spire).sqrMagnitude<150*150) continue;
                bool alone=true;
                foreach(var other in plots) if(other.Row==CyberRow.Giant && (other.At-at).sqrMagnitude<175*175) { alone=false;break; }
                if(!alone || !Free(p,16,40)) continue;
                Take(p);count++;
            }
        }
        static Vector3 Turn(float degrees)=>Quaternion.Euler(0,degrees,0)*Vector3.forward;

        static void Row(Street e,int side)
        {
            var line=e.Line;
            var dice=new Dice(e.Id[0]*31+e.Id[1]*7+side*5);
            bool street=e.Id==Street;
            for(float m=122;m<line.Length-122;)
            {
                float w=street?dice.Between(17,31):dice.Between(23,40),mid=m+w*.5f;
                var middle=line.At(mid);
                var inward=line.Side(mid)*-side;
                float rise=middle.y-Ground;
                bool outside=Vector3.Dot(line.Side(mid)*side,middle-Centre)>0;
                // The eastern seawall keeps its view of the water.
                if(outside && e.Id==East) break;
                CyberStyle style;
                float h;
                switch(e.Id)
                {
                    case Street:
                        style=dice.Chance(.40f)?CyberStyle.Hive:dice.Chance(.42f)?CyberStyle.Media:dice.Chance(.6f)?CyberStyle.Circuit:CyberStyle.Corporate;
                        h=dice.Between(38,104);
                        break;
                    case Deck:
                        style=dice.Chance(.55f)?CyberStyle.Glass:dice.Chance(.5f)?CyberStyle.Circuit:CyberStyle.Media;
                        h=dice.Between(66,176);
                        break;
                    case East:
                        style=dice.Chance(.74f)?CyberStyle.Corporate:CyberStyle.Circuit;
                        h=dice.Between(74,188);
                        break;
                    case Docks:
                        style=dice.Chance(outside?.86f:.42f)?CyberStyle.Plant:CyberStyle.Hive;
                        h=outside?rise+dice.Between(-6,20):dice.Between(34,96);
                        break;
                    default:
                        style=dice.Chance(.82f)?CyberStyle.Hive:CyberStyle.Circuit;
                        h=dice.Between(52,142);
                        break;
                }
                // Now and then one house stays low and lets the driver see what stands behind it.
                if(dice.Chance(.16f)) h=Mathf.Max(18,h*.46f);
                float d=street?dice.Between(19,27):dice.Between(20,32),front=street?21.4f:dice.Between(23,29);
                var p=new CyberPlot(line.Lane(mid,side*(front+d*.5f)),inward,w,d,Mathf.Max(16,h),style,CyberRow.Street,plots.Count*13+side,e.Id);
                if(!Free(p,.6f,14)) { m+=6;continue; }
                Take(p);
                m+=w+(dice.Chance(.30f)?dice.Between(4.5f,8):dice.Between(1,2.2f));
                float w2=dice.Between(24,40),d2=dice.Between(24,36);
                var q=new CyberPlot(line.Lane(mid,side*(front+d+d2*.5f+dice.Between(8,15))),inward,w2,d2,(street?1.5f:1.1f)*h+dice.Between(12,70),
                    dice.Chance(.55f)?style:(CyberStyle)dice.Pick(4),CyberRow.Second,plots.Count*13+3);
                if(!outside && Free(q,4,16)) Take(q);
            }
        }

        // Lower houses between the rest, so that the ground is never empty seen from above.
        static void Infill()
        {
            var dice=new Dice(2077);
            for(float x=-1240;x<1240;x+=43)
                for(float z=-1240;z<1240;z+=43)
                {
                    float px=Centre.x+x*.95f-z*.31f+dice.Between(-9,9),pz=Centre.z+x*.31f+z*.95f+dice.Between(-9,9);
                    float r=Mathf.Sqrt((px-Centre.x)*(px-Centre.x)+(pz-Centre.z)*(pz-Centre.z)),g=Bearing(px,pz);
                    float turn=dice.Chance(.7f)?18:dice.Between(0,90),w=dice.Between(19,34),d=dice.Between(18,31),h=dice.Between(15,64)*Mathf.Lerp(1.5f,.75f,r/1000);
                    if(dice.Chance(.14f)) h*=2.1f;
                    bool docks=g>196 && g<262 && r>640;
                    var style=docks?dice.Chance(.7f)?CyberStyle.Plant:CyberStyle.Hive:g<120?dice.Chance(.5f)?CyberStyle.Glass:CyberStyle.Corporate:
                        dice.Chance(.55f)?CyberStyle.Hive:(CyberStyle)dice.Pick(6);
                    if(docks) h=Mathf.Min(h,46);
                    if(!OnLand(px,pz,20) || g>92 && g<168 && !OnLand(px,pz,78)) continue;
                    for(int k=0;k<2;k++)
                    {
                        var p=new CyberPlot(new Vector3(px,0,pz),Turn(turn),w,d,h,style,CyberRow.Infill,plots.Count*13+5);
                        if(Free(p,3.5f,18)) { Take(p);break; }
                        w*=.62f;d*=.62f;h*=.8f;
                    }
                }
        }

        static CyberPlot? Facing(string road,RoadLine line,float m,int side)
        {
            var p=line.Lane(m,side*30);
            foreach(var plot in plots) if(plot.Road==road && plot.Clearance(p.x,p.z)<.01f) return plot;
            return null;
        }
        static void Walkways()
        {
            foreach(var (id,step,low,high) in new[]{(Street,97f,24f,46f),(Deck,226f,22f,40f)})
            {
                var line=Road(id).Line;
                var dice=new Dice(id[0]+id[1]*3);
                for(float m=168;m<line.Length-168;m+=step*.25f)
                {
                    if(id==Street && m>GateFrom-34 && m<GateTo+34) continue;
                    // The sky deck passes over the street here.
                    float over=1e9f;
                    foreach(var sample in samples)
                        if(Mathf.Abs(sample.at.y-line.At(m).y)>12) over=Mathf.Min(over,(sample.at.x-line.At(m).x)*(sample.at.x-line.At(m).x)+(sample.at.z-line.At(m).z)*(sample.at.z-line.At(m).z));
                    if(over<74*74) continue;
                    float y=line.At(m).y+dice.Between(low,high),wide=dice.Between(5,8.5f),tall=dice.Between(4,6.8f);
                    var a=Facing(id,line,m,-1);var b=Facing(id,line,m,1);
                    if(a==null || b==null || a.Value.Height+Ground<y+tall+3 || b.Value.Height+Ground<y+tall+3) continue;
                    bridges.Add(new CyberBridge(new Vector3(line.Lane(m,-24).x,y,line.Lane(m,-24).z),new Vector3(line.Lane(m,24).x,y,line.Lane(m,24).z),wide,tall,bridges.Count));
                    m+=step*.75f;
                }
            }
        }

        // Everything that flies along the street climbs over the great house.
        static float Over(float metre,float up)
        {
            float near=Mathf.Abs(metre-(GateFrom+GateTo)*.5f);
            float rise=Mathf.SmoothStep(1,0,Mathf.InverseLerp(48,230,near));
            return Mathf.Lerp(up,Mathf.Max(up,122+up*.10f),rise);
        }
        public static int WhaleLane { get; private set; }
        // Rings that stand in the sea: the middle, and the way that traffic flies through.
        public const float RingRadius=88,RingHeight=46;
        static readonly List<(Vector3 at,Vector3 way)> rings=new List<(Vector3,Vector3)>();
        public static IReadOnlyList<(Vector3 at,Vector3 way)> Rings=>rings;

        static void Airways()
        {
            // Above the street and above the deck, one way on each side and back again.
            foreach(var (id,up,off) in new[]{(Street,58f,8f),(Deck,46f,9f),(Street,80f,4f)})
            {
                var line=Road(id).Line;
                var way=new List<Vector3>();
                float High(float m,float over)=>id==Street?Over(m,up+over):up+over;
                for(float m=70;m<line.Length-70;m+=13) way.Add(line.Lane(m,off)+Vector3.up*(High(m,0)+3*Mathf.Sin(m*.011f)));
                for(float m=line.Length-70;m>70;m-=13) way.Add(line.Lane(m,-off)+Vector3.up*(High(m,9)+3*Mathf.Sin(m*.013f)));
                lanes.Add(way.ToArray());
            }
            // Wide rings between the towers. Each one looks for a height and a radius that is free.
            var dice=new Dice(88);
            for(int k=0;k<900 && lanes.Count<8;k++)
            {
                float r=dice.Between(260,930),y=dice.Between(96,250),turn=dice.Between(0,360),slant=dice.Between(0,.10f);
                var way=new Vector3[180];
                bool free=true;
                for(int i=0;i<way.Length && free;i++)
                {
                    float g=(lanes.Count%2==0?i:-i)*360f/way.Length;
                    way[i]=Around(g,r*(1+slant*Mathf.Cos((g+turn)*Mathf.Deg2Rad*2)),y+14*Mathf.Sin((g-turn)*Mathf.Deg2Rad*3));
                    if((way[i]-new Vector3(Spire.x,way[i].y,Spire.z)).sqrMagnitude<85*85) free=false;
                    foreach(var p in plots)
                        if(p.Height+Ground+8>way[i].y && p.Clearance(way[i].x,way[i].z)<9) { free=false;break; }
                }
                foreach(var other in lanes) if(free && lanes.IndexOf(other)>2 && Mathf.Abs((other[0]-new Vector3(Centre.x,other[0].y,Centre.z)).magnitude-r)<84 && Mathf.Abs(other[0].y-y)<34) free=false;
                if(free) lanes.Add(way);
            }
            // Out over the sea, through the three rings and back above the shore.
            {
                var line=Road(East).Line;
                var way=new List<Vector3>();
                const float off=-250,home=-104,up=44;
                float from=line.Length*.12f,to=line.Length*.90f;
                Vector3 On(float m,float x,float y) { var p=line.Lane(m,x);p.y=Mathf.Lerp(40,6,m/line.Length)+y;return p; }
                for(float m=from;m<to;m+=14) way.Add(new Vector3(line.Lane(m,off).x,RingHeight,line.Lane(m,off).z));
                for(int k=1;k<12;k++) { float g=k/12f*Mathf.PI;way.Add(On(to+Mathf.Sin(g)*70,Mathf.Lerp(off,home,.5f-.5f*Mathf.Cos(g)),Mathf.Lerp(RingHeight-6,up,k/12f))); }
                for(float m=to;m>from;m-=14) way.Add(On(m,home,up));
                for(int k=1;k<12;k++) { float g=k/12f*Mathf.PI;way.Add(On(from-Mathf.Sin(g)*70,Mathf.Lerp(home,off,.5f-.5f*Mathf.Cos(g)),Mathf.Lerp(up,RingHeight-36,k/12f))); }
                lanes.Add(way.ToArray());
                foreach(float part in new[]{.24f,.50f,.76f})
                {
                    float m=line.Length*part;
                    var at=line.Lane(m,off);
                    rings.Add((new Vector3(at.x,RingHeight,at.z),line.Forward(m)));
                }
            }
            // The whale swims down the middle of the street, turns over the junction and comes back higher.
            {
                var line=Road(Street).Line;
                var way=new List<Vector3>();
                void Turn(char node,float m,float high,float next)
                {
                    // A loop as wide as the junction, so that the long body never folds.
                    Vector3 start=line.At(m),f=line.Forward(m)*(node==Street[1]?1:-1),s=new Vector3(f.z,0,-f.x);
                    const float r=46;
                    var centre=start+f*(r*1.45f);
                    for(int k=1;k<18;k++)
                    {
                        // From the axis out to the right, round and back to the axis from the left.
                        float t=k/18f,g=Mathf.Lerp(-90,270,t)*Mathf.Deg2Rad,wide=r*Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)*5);
                        var p=centre+s*(Mathf.Cos(g)*wide)+f*(Mathf.Sin(g)*r*1.45f);
                        way.Add(new Vector3(p.x,line.At(m).y+Mathf.Lerp(high,next,t),p.z));
                    }
                }
                const float low=64,back=84;
                for(float m=60;m<line.Length-60;m+=12) way.Add(line.At(m)+Vector3.up*Over(m,low));
                Turn(Street[1],line.Length-60,low,back);
                for(float m=line.Length-60;m>60;m-=12) way.Add(line.At(m)+Vector3.up*(Over(m,back)+8));
                Turn(Street[0],60,back+8,low);
                WhaleLane=lanes.Count;
                lanes.Add(way.ToArray());
            }
        }
    }
}
