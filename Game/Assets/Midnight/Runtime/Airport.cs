using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // The Airport stands on its own island in the bay: one runway in the south-west,
        // cargo sheds in the north, hangars in the middle and a long terminal in the east.
        // The aircraft, their colours and their names are invented.
        const float Field=-.30f;
        internal static readonly Vector2[] Island={new Vector2(-130,-1985),new Vector2(4600,-1985),new Vector2(4600,-2250),new Vector2(2003,-3661),new Vector2(-269,-2241)};
        internal static readonly Vector3 RunwayStart=new Vector3(-123,Field,-2196),RunwayWay=new Vector3(.8478f,0,-.5304f);
        internal const float RunwayLength=2290;

        // A flat area. Corners run clockwise as seen from above.
        void Slab(int rgb,float lift,params Vector2[] c)
        {
            Vector3 P(int i)=>new Vector3(c[i].x,Field+lift,c[i].y);
            for(int i=1;i+1<c.Length;i+=2) yard.Ground4(P(0),P(i),P(i+1),i+2<c.Length?P(i+2):P(i+1),rgb);
        }

        // A band beside a road, between two distances from its middle.
        void Band(RoadLine l,int side,float from,float to,float near,float far,int rgb,float lift)
        {
            int n=Mathf.CeilToInt((to-from)/24);
            for(int i=0;i<n;i++)
            {
                float a=Mathf.Lerp(from,to,i/(float)n),b=Mathf.Lerp(from,to,(i+1f)/n);
                Vector3 p=l.Lane(a,side*near),q=l.Lane(b,side*near),r=l.Lane(b,side*far),s=l.Lane(a,side*far);
                p.y=q.y=r.y=s.y=Field+lift;
                yard.Ground4(p,q,r,s,rgb);
            }
        }

        // The fence between a road and the airfield.
        void AirFence(RoadLine l,int side,float from,float to,float off=22.4f)
        {
            int n=Mathf.CeilToInt((to-from)/9);
            for(int i=0;i<n;i++)
            {
                float a=Mathf.Lerp(from,to,i/(float)n),b=Mathf.Lerp(from,to,(i+1f)/n);
                yard.FencePart(l.Lane(a,side*off)+Up*Field,l.Lane(b,side*off)+Up*Field,i);
                if(i%30==29) Settle();
            }
            Settle();
        }

        bool Roomy(Vector3 p,float gap)=>NearestRoad(p,out _,out _)>gap && !CityLandscape.Reserved(p,gap*.5f);

        IEnumerable<int> AirportIsland()
        {
            RoadLine Line(string id)=>CityRoads.Between(id[0],id[1]).Line;
            var xw=Line("XW");var wv=Line("WV");var xy=Line("XY");var yv=Line("YV");var yw=Line("YW");
            const int grass=0x33402B,concrete=0x676A69,asphalt=0x34373A;

            Quay("3A4238",Field-.10f,Island);
            Slab(grass,0,Island);
            // Concrete in both halves of the airfield, with grass left along the roads.
            Slab(concrete,.05f,new Vector2(560,-2262),new Vector2(1960,-2312),new Vector2(2010,-2560),new Vector2(1990,-3010),new Vector2(1420,-2860));
            Slab(concrete,.05f,new Vector2(2160,-2330),new Vector2(3780,-2262),new Vector2(3080,-2540),new Vector2(2780,-2860),new Vector2(2150,-3080));
            Band(xw,-1,120,xw.Length-120,20,118,concrete,.04f);
            Band(wv,1,120,wv.Length-120,20,130,concrete,.045f);
            Band(wv,-1,120,wv.Length-120,20,70,concrete,.04f);
            Settle();
            yield return 0;

            Runway(asphalt);
            yield return 0;

            // Cargo sheds between the northern road and the shore.
            for(int i=0;i<9;i++)
            {
                float m=196+i*84;
                var way=Level(xw.Side(m));
                yard.Stand(xw.Lane(m,-44)+Up*(Field+.04f),way,i*7+1);
                yard.CargoShed(76,52,i);
                Settle();
            }
            yield return 0;
            // Beside the gate road: a fuel farm, the fire station and a car park.
            {
                float m=1040;
                yard.Stand(xw.Lane(m,-52)+Up*(Field+.04f),Level(xw.Side(m)),3);
                yard.FuelFarm();
                Settle();
                m=1290;
                yard.Stand(xw.Lane(m,-46)+Up*(Field+.04f),Level(xw.Side(m)),4);
                yard.FireStation();
                Settle();
                for(int i=0;i<2;i++)
                {
                    m=1480+i*190;
                    yard.Stand(xw.Lane(m,-48)+Up*(Field+.04f),Level(xw.Side(m)),5+i);
                    yard.CarDeck(150,46,4,i);
                    Settle();
                }
                foreach(float at in new[]{420f,760f,1130f,1500f})
                    { yard.Stand(wv.Lane(at,-40)+Up*(Field+.04f),Level(wv.Side(at)),(int)at);yard.CarDeck(170,44,5,(int)at/100);Settle(); }
            }
            yield return 0;

            foreach(var _ in Concourse(wv,1,330,1790)) yield return 0;

            // Hangars with open doors, their backs to the road between the two aprons.
            for(int i=0;i<3;i++)
            {
                float m=yw.Length-196-i*98;
                var way=Level(yw.Side(m)*-1);
                yard.Stand(yw.Lane(m,-100)+Up*(Field+.05f),way,i+3);
                yard.Hangar(86,70,25,i);
                yard.Stand(yw.Lane(m,-136)+Up*(Field+.05f),way,i+30);
                yard.Airliner(46,i*3+1,false);
                Settle();
            }
            yield return 0;

            // Parked aircraft on both aprons.
            int count=0;
            foreach(var (corner,across,down,columns,rows,face,size) in new[]
            {
                (new Vector3(760,0,-2370),new Vector3(104,0,-10),new Vector3(48,0,-118),11,4,new Vector3(.35f,0,.94f),58f),
                (new Vector3(2270,0,-2560),new Vector3(92,0,0),new Vector3(0,0,-112),8,4,new Vector3(-.5f,0,-.87f),52f),
            })
                for(int i=0;i<columns;i++)
                    for(int j=0;j<rows;j++)
                    {
                        var p=corner+across*i+down*j;p.y=Field+.05f;
                        var dice=new Dice(i*37+j*101+(int)size);
                        if(!Roomy(p,74) || p.x>1850 && p.x<2170 || dice.Chance(.14f)) continue;
                        bool cargo=size>55;
                        yard.Stand(p,face,++count);
                        yard.Airliner(size*dice.Between(.76f,1.12f),count*5+j,cargo);
                        yard.GroundCrew(count,cargo);
                        if(count%2==0) Settle();
                    }
            Settle();
            yield return 0;

            // Masts stand in rows between the aircraft, never close to a road.
            foreach(var (corner,columns,rows) in new[]{(new Vector3(700,Field,-2312),11,7),(new Vector3(2222,Field,-2400),13,6)})
                for(int i=0;i<columns;i++)
                    for(int j=0;j<rows;j++)
                    {
                        var p=corner+new Vector3(i*124+(j%2)*38,0,-j*118);
                        if(NearestRoad(p,out var near,out float m)<44 || p.x>1880 && p.x<2170) continue;
                        // The terminal and its gates have their own lamps.
                        if(near.Id=="WV" && NearestRoad(p,out _,out _)<150) continue;
                        if(!InsideIsland(p) || p.z<-3000) continue;
                        yard.FloodMast(p,27,CityLamps.Neutral,2300,112);
                    }
            Settle();

            AirFence(xw,1,118,xw.Length-118);
            AirFence(xy,1,118,xy.Length-118);
            AirFence(xy,-1,118,xy.Length-118);
            yield return 0;
            AirFence(yv,-1,118,yv.Length-118);
            AirFence(yw,1,118,yw.Length-118);
            AirFence(yw,-1,118,yw.Length-118);
            yield return 0;
            ViewingPark();
            ShoreRoad(yv);
            yield return 0;
            foreach(var (l,side,hex) in new[]{(xy,-1,CityLamps.Warm),(yv,1,CityLamps.Neutral),(yw,1,CityLamps.Neutral)})
            {
                for(float m=140;m<l.Length-130;m+=46) yard.QuayLamp(l.Lane(m,side*20.6f)+Up*Field,Level(l.Side(m)*side),7,hex,110,38);
                Settle();
            }
        }

        void Runway(int asphalt)
        {
            var side=Vector3.Cross(Up,RunwayWay).normalized;
            Vector3 P(float m,float x,float y=0)=>RunwayStart+RunwayWay*m+side*x+Up*y;
            void Strip(float from,float to,float x0,float x1,float y,int rgb)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt((to-from)/120));
                for(int i=0;i<n;i++)
                {
                    float a=Mathf.Lerp(from,to,i/(float)n),b=Mathf.Lerp(from,to,(i+1f)/n);
                    yard.Ground4(P(a,x0,y),P(b,x0,y),P(b,x1,y),P(a,x1,y),rgb);
                }
            }
            const int white=0xD8D8D0,yellow=0xC79A2A;
            Strip(0,RunwayLength,-31,31,.06f,0x4B4E4F);
            Strip(0,RunwayLength,-23,23,.10f,asphalt);
            // A taxiway beside it, with links at both ends and in the middle.
            Strip(60,RunwayLength-60,-86,-66,.07f,0x3E4143);
            Strip(60,RunwayLength-60,-76.2f,-75.8f,.12f,yellow);
            foreach(float m in new[]{70f,640f,1150f,1640f,RunwayLength-90}) Strip(m,m+22,-68,-22,.065f,0x3E4143);
            for(int s=-1;s<=1;s+=2) Strip(0,RunwayLength,s*21.4f-.45f,s*21.4f+.45f,.14f,white);
            for(float m=150;m<RunwayLength-150;m+=50) Strip(m,m+30,-.45f,.45f,.14f,white);
            for(int end=0;end<2;end++)
            {
                float M(float m)=>end==0?m:RunwayLength-m;
                void Mark(float a,float b,float x0,float x1) { float p=M(a),q=M(b);Strip(Mathf.Min(p,q),Mathf.Max(p,q),x0,x1,.14f,white); }
                for(int i=0;i<6;i++) for(int s=-1;s<=1;s+=2) { float x=s*(3.2f+i*3.1f);Mark(10,42,x-.9f,x+.9f); }
                for(int s=-1;s<=1;s+=2)
                {
                    Mark(330,378,s*9-3,s*9+3);
                    for(int g=0;g<3;g++) for(int k=0;k<3-g;k++) { float x=s*(7+k*2.6f);Mark(170+g*300,192+g*300,x-.8f,x+.8f); }
                }
            }
            Settle();
            var clear=Paint("FFF1D2",Lit);var blue=Paint("3E7BFF",Lit);var green=Paint("35E88A",Lit);var red=Paint("FF3426",Lit);
            void Dot(Surface s,Vector3 p,float size=.42f)=>s.Box(p+Up*.3f,RunwayWay,new Vector3(size,size*.8f,size));
            for(float m=0;m<=RunwayLength;m+=38)
                for(int s=-1;s<=1;s+=2) Dot(m>RunwayLength-600 && s>0?Paint("FFC24A",Lit):clear,P(m,s*24.6f),.9f);
            for(float m=15;m<RunwayLength;m+=30) Dot(m>RunwayLength-280?red:clear,P(m,0,-.12f),.5f);
            for(float m=60;m<RunwayLength-60;m+=40) for(int s=-1;s<=1;s+=2) Dot(blue,P(m,-76+s*11.4f),.75f);
            for(int i=-8;i<=8;i++) { Dot(green,P(-3,i*2.9f),.5f);Dot(red,P(RunwayLength+3,i*2.9f),.5f); }
            for(float m=60;m<RunwayLength;m+=114) for(int s=-1;s<=1;s+=2) Lamps.Glow(P(m,s*22,3.2f),CityLamps.Warm,85,38);
            // Four lamps beside the touchdown zone show the height of an approach.
            for(int i=0;i<4;i++) Dot(i<2?clear:red,P(330,36+i*7),1.1f);
            // Rows of lights on piles lead in from the water.
            for(int end=0;end<2;end++)
                for(int i=1;i<=12;i++)
                {
                    float m=end==0?-i*30:RunwayLength+i*30;
                    var p=P(m,0);
                    float ground=InsideIsland(p)?Field:-6.4f;
                    yard.Stand(new Vector3(p.x,ground,p.z),RunwayWay,i);
                    yard.ApproachLights(i==5?30:12,-ground+1.2f,end==0?0xFFF1D2:0xFFF1D2);
                }
            Settle();
            // One aircraft waits at the start of the runway and another one follows.
            yard.Stand(P(96,0,.10f),RunwayWay,2);yard.Airliner(60,3,false);
            yard.Stand(P(240,-76,.07f),-RunwayWay,2);yard.Airliner(44,11,false);
            yard.Stand(P(930,-76,.07f),-RunwayWay,2);yard.Airliner(56,6,false);
            yard.Stand(P(1500,-76,.07f),-RunwayWay,2);yard.Airliner(48,9,false);
            Settle();
            for(float m=180;m<RunwayLength;m+=310)
                if(NearestRoad(P(m,-104,0),out _,out _)>24) yard.FloodMast(P(m,-104,0),20,CityLamps.Neutral,700,82);
            // The landing beacon hut and a radar dish that stands above the field.
            yard.Stand(P(700,66),-side,9);yard.Radar();
            yard.Stand(P(1750,64),-side,10);yard.Radar();
            Settle();
        }

        internal static bool InsideIsland(Vector3 p)
        {
            for(int i=0;i<Island.Length;i++)
            {
                Vector2 a=Island[i],b=Island[(i+1)%Island.Length];
                if((b.x-a.x)*(p.z-a.y)-(b.y-a.y)*(p.x-a.x)>0) return false;
            }
            return true;
        }

        // The terminal follows the road: a glass front with a canopy, one long waved roof
        // and gates with aircraft on its far side.
        IEnumerable<int> Concourse(RoadLine l,int side,float from,float to)
        {
            const float front=44,back=92,step=14.6f;
            int n=Mathf.RoundToInt((to-from)/step);
            Vector3 At(float m,float off,float y) { var p=l.Lane(m,side*off);p.y=Field+y;return p; }
            float Wave(float m)=>2.2f*Mathf.Sin(m*.032f);
            for(int i=0;i<n;i++)
            {
                float a=Mathf.Lerp(from,to,i/(float)n),b=Mathf.Lerp(from,to,(i+1f)/n),m=(a+b)*.5f;
                var inward=Level(l.Side(m)*-side);
                bool gap=i%25==24;
                yard.Stand(At(m,front,0),inward,i+11);
                yard.TerminalBay(At(a,front,0),At(b,front,0),At(a,back,0),At(b,back,0),Wave(a),Wave(b),i,gap);
                if(i%5==4) Settle();
                if(i%25==12)
                {
                    yard.Stand(At(m,front,0),inward,i);
                    yard.TerminalSign(i/25);
                }
            }
            Settle();
            yield return 0;
            int gates=0;
            for(float m=from+40;m<to-30;m+=66)
            {
                var outwards=Level(l.Side(m)*side);
                float size=46+6*((gates*7)%3);
                var nose=At(m,back+16,0);
                var centre=nose+outwards*(size*.5f);
                if(NearestRoad(centre+outwards*(size*.5f),out _,out _)<44) continue;
                yard.Stand(centre,-outwards,++gates);
                yard.Airliner(size,gates*7+2,false);
                yard.GroundCrew(gates+40,false);
                yard.Stand(At(m,back,0),outwards,gates);
                yard.JetBridge(gates,size);
                Settle();
                if(gates%4==0) yield return 0;
            }
            for(float m=from+8;m<to;m+=33)
            {
                yard.Stand(At(m,24,0),Level(l.Side(m)*side),(int)m);
                yard.KerbSide((int)(m/33));
            }
            Settle();
        }

        // An old airliner on show in a small park south of the last junction.
        void ViewingPark()
        {
            yard.Stand(new Vector3(1992,Field,-3436),Vector3.right,61);yard.Airliner(46,2,false);
            Settle();
            yard.Stand(new Vector3(2108,Field,-3470),Vector3.forward,63);yard.RoadsideHotel(6);
            Settle();
            foreach(float x in new[]{1944f,2040f}) yard.FloodMast(new Vector3(x,Field,-3472),24,CityLamps.Neutral,1700,96);
            for(int i=0;i<9;i++)
            {
                var p=new Vector3(1884+i*31,Field,-3412-(i%2)*5);
                yard.Stand(p,Vector3.forward,i+640);
                if(i%2==0) yard.Palm(p,1.05f,i+640); else yard.Shrubs(p,1.3f,i+640);
            }
            Settle();
        }

        // Rock, a low wall and the sea to the right of the southern road.
        void ShoreRoad(RoadLine l)
        {
            const int tanks=0xC9CCC6;
            for(float m=170,i=0;m<l.Length-170;m+=8.5f,i++)
            {
                var dice=new Dice((int)i*17+5);
                if(dice.Chance(.42f)) continue;
                var p=l.Lane(m,dice.Between(25,42));p.y=Field;
                yard.Stand(p,Vector3.forward,(int)i);
                if((int)i%7==3) yard.Palm(p,dice.Between(.8f,1.1f),(int)i);
                else yard.Shrubs(p,dice.Between(.8f,1.5f),(int)i);
                if((int)i%40==39) Settle();
            }
            Settle();
            foreach(float m in new[]{520f,1180f,1840f})
            {
                yard.Stand(l.Lane(m,64)+Up*Field,Level(l.Side(m)*-1),(int)m);
                if(m<1000) yard.WaterTower(tanks); else yard.RoadsideHotel((int)m/100);
                Settle();
            }
        }

        // The control tower and arrival hall at Terminal One.
        void TerminalOne(CitySite site)
        {
            var b=new MarketBuilder(Lamps);
            b.Stand(site.Point+Up*1.31f,site.Facing,7);
            b.ControlTower();
            b.shell.Build(streets,Kit.Tint("FFFFFF",24),world,false,LargeLayer);
            b.trim.Build(streets,Kit.Tint("FFFFFF",24),world,false,SmallLayer);
        }

        sealed partial class MarketBuilder
        {
            // Halcyon and Meridian are real airlines, so those two tower names stay off aircraft and ships.
            static readonly (string name,int body,int tail,int trim)[] Liveries={
                ("TIDEMARK",0xE4E7E8,0x0F5A8A,0x39B5C8),("ORIEL",0xE6E3DC,0xA82A34,0xD9A441),("SORANO",0xDFE4EA,0x26347A,0xE07A2A),
                ("YORUMI",0xE8E9E6,0x1E7A5C,0x9CC84A),("KAIYO",0xDCE2E6,0x5A2E78,0xE46AA0),("EASTLIGHT",0xE8E6E0,0xD8601E,0xF0B43A)};

            public void Ground4(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int rgb)
            {
                // Seen from above only, whichever way round the corners come.
                if(Vector3.Cross(b-a,c-a).y<0) shell.Quad(d,c,b,a); else shell.Quad(a,b,c,d);
                shell.Coat(rgb,Cement);
            }

            public void FencePart(Vector3 a,Vector3 b,int k)
            {
                Stand((a+b)*.5f,Vector3.Cross(Up,(b-a).normalized),k);
                float half=Vector3.Distance(a,b)*.5f;
                // Wires between posts. Upright bars would shimmer along these long roads.
                foreach(float y in new[]{.35f,.85f,1.35f,1.85f,2.3f})
                {
                    trim.Quad(At(-half,y-.022f,0),At(-half,y+.022f,0),At(half,y+.022f,0),At(half,y-.022f,0),true);
                    trim.Coat(0x8E9A9C,Alloy);
                }
                for(int i=0;i<2;i++) Box(0x6A7678,Alloy,(i-1)*half,1.4f,0,.11f,2.8f,.11f);
                Box(0x8E9A9C,Alloy,0,2.62f,0,half*2,.09f,.09f);
                if(k%16==7) { Box(0xE6E3D8,Alloy,0,1.6f,.07f,1.1f,.75f,.03f);Box(0xC23A28,Alloy,0,1.6f,.095f,.8f,.14f,.03f); }
            }

            // An airliner. Z points to its nose, and the ground is at y 0.
            public void Airliner(float length,int k,bool cargo)
            {
                var (name,body,tail,line)=Liveries[k%Liveries.Length];
                bool wide=length>50;
                float r=length*(wide?.053f:.045f),axis=r*1.95f+.5f,nose=length*.5f;
                const int sides=14;
                void Ring(float z0,float y0,float r0,float z1,float y1,float r1,int rgb)=>
                    shell.Limb(At(0,axis+y0,z0),At(0,axis+y1,z1),r0,r1,sides,rgb,Alloy,0);
                Ring(nose,-r*.30f,r*.06f,nose-r*.45f,-r*.24f,r*.46f,body);
                Ring(nose-r*.45f,-r*.24f,r*.46f,nose-r*1.3f,-r*.11f,r*.78f,body);
                Ring(nose-r*1.3f,-r*.11f,r*.78f,nose-r*2.7f,0,r,body);
                Ring(nose-r*2.7f,0,r,-nose*.38f,0,r,body);
                Ring(-nose*.38f,0,r,-nose*.62f,r*.12f,r*.86f,tail);
                Ring(-nose*.62f,r*.12f,r*.86f,-nose*.86f,r*.42f,r*.46f,tail);
                Ring(-nose*.86f,r*.42f,r*.46f,-nose,r*.58f,r*.10f,tail);
                // Windscreen, windows and doors.
                for(int s=-1;s<=1;s+=2)
                {
                    var n=(lot.Across*(s*.72f)+lot.Face*.52f+Up*.46f).normalized;
                    Panel(shell,At(s*r*.44f,axis+r*.40f,nose-r*1.22f),n,r*.62f,r*.30f,0x20303A,Tinted);
                    float z0=nose-r*3.4f,z1=-nose*.52f;
                    var out2=(lot.Across*s+Up*.22f).normalized;
                    var row=At(s*r*.978f,axis+r*.235f,0);
                    if(!cargo)
                    {
                        int windows=Mathf.RoundToInt((z0-z1)/2.4f);
                        for(int i=0;i<windows;i++)
                        {
                            if(i%9==8) continue;
                            bool lit=(i*7+k)%5>0;
                            float z=Mathf.Lerp(z0,z1,(i+.5f)/windows);
                            for(int w=-1;w<=1;w++) Panel(shell,row+lot.Face*(z+w*.76f)+out2*.03f,out2,.34f,.46f,lit?0xFFE9C4:0x2A343B,lit?Light:Tinted);
                        }
                    }
                    Lettering(At(s*(r*.90f+.05f),axis+r*.62f,nose-r*(cargo?6.2f:5.6f))+(lot.Across*s+Up*.6f).normalized*.10f,(lot.Across*s+Up*.62f).normalized,r*(cargo?6.4f:4.6f),r*(cargo?.86f:.50f),name,Painted,body,false);
                    Box(line,Alloy,s*r*.955f,axis-r*.30f,(z0+z1)*.5f,.10f,r*.10f,z0-z1);
                    for(int d=0;d<3;d++) Panel(shell,At(s*r*1.0f,axis+r*.02f,Mathf.Lerp(z0+r*.9f,z1,d*.5f))+lot.Across*(s*.02f),lot.Across*s,1.0f,r*.86f,Shade(body,.86f),Alloy);
                }
                // Swept wings with raised tips.
                float span=length*(wide?.47f:.44f);
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 W(float x,float y,float z)=>At(s*x,axis+y,z);
                    void Wing(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float ta,float tb,int rgb)
                    {
                        // A and D are the front and back at the root, B and C at the tip.
                        shell.Quad(a+Up*ta,b+Up*tb,c+Up*tb,d+Up*ta,true);
                        shell.Quad(a-Up*ta,b-Up*tb,c-Up*tb,d-Up*ta,true);
                        shell.Quad(a-Up*ta,a+Up*ta,b+Up*tb,b-Up*tb,true);
                        shell.Coat(rgb,Alloy);
                    }
                    Wing(W(r*.5f,-r*.52f,length*.13f),W(span*.42f,r*.02f,-length*.015f),W(span*.42f,r*.02f,-length*.115f),W(r*.5f,-r*.52f,-length*.135f),r*.13f,r*.06f,0xB9C0C3);
                    Wing(W(span*.42f,r*.02f,-length*.015f),W(span,r*.72f,-length*.165f),W(span,r*.72f,-length*.205f),W(span*.42f,r*.02f,-length*.115f),r*.06f,r*.02f,0xB9C0C3);
                    Wing(W(span,r*.72f,-length*.165f),W(span+r*.24f,r*1.7f,-length*.212f),W(span+r*.24f,r*1.7f,-length*.232f),W(span,r*.72f,-length*.205f),r*.03f,r*.02f,tail);
                    Wing(W(r*.2f,r*.62f,-nose*.76f),W(length*.165f,r*.95f,-nose*.95f),W(length*.165f,r*.95f,-nose*1.02f),W(r*.2f,r*.62f,-nose*.95f),r*.06f,r*.02f,body);
                    // Engines below the wings.
                    float ex=span*.33f,ez=length*.075f,er=r*(wide?.56f:.50f);
                    var front=W(ex,-r*.92f,ez);var rear=W(ex,-r*.84f,ez-er*3.2f);
                    shell.Limb(front,Vector3.Lerp(front,rear,.3f),er*.92f,er,12,line,Alloy,0);
                    shell.Limb(Vector3.Lerp(front,rear,.3f),rear,er,er*.62f,12,body,Alloy,0);
                    Disk(front-lot.Face*(er*.18f),lot.Face,er*.88f,0x1A1E22,Alloy,12);
                    Disk(front-lot.Face*(er*.10f),lot.Face,er*.26f,0x8D9498,Alloy);
                    Girder(Vector3.Lerp(front,rear,.35f)+Up*er*.8f,W(ex,-r*.18f,ez-er*3),er*.24f,0xB9C0C3);
                    // Main wheels.
                    Bar(s*r*.62f,axis-r*.8f,-length*.055f,s*r*.62f,.6f,-length*.055f,.34f,0x8D9498);
                    for(int w=0;w<2;w++) Tyre(s*(r*.62f+.42f),.62f,-length*.055f+(w-.5f)*1.5f,.62f,.42f);
                    // Red on the left, green on the right.
                    Box(s>0?0x35E88A:0xFF3426,Light,s*span,axis+r*.74f,-length*.16f,.4f,.24f,.5f);
                }
                Bar(0,axis-r*.7f,nose-r*2.4f,0,.5f,nose-r*2.2f,.24f,0x8D9498);
                for(int s=-1;s<=1;s+=2) Tyre(s*.32f,.46f,nose-r*2.2f,.46f,.30f);
                // The fin, with a band in a second colour.
                Vector3 F(float y,float z)=>At(0,axis+y,z);
                for(int t=0;t<2;t++)
                {
                    float y0=r*(t==0?.55f:2.6f),y1=r*(t==0?2.6f:4.5f);
                    float a0=t==0?-nose*.60f:-nose*.775f,a1=t==0?-nose*.775f:-nose*.915f,b0=t==0?-nose*.95f:-nose*.985f,b1=t==0?-nose*.985f:-nose*1.03f;
                    float w0=r*(t==0?.12f:.08f),w1=r*(t==0?.08f:.03f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        shell.Quad(F(y0,a0),F(y1,a1),F(y1,b1)+lot.Across*(s*w1),F(y0,b0)+lot.Across*(s*w0),true);
                        shell.Coat(t==0?tail:line,Alloy);
                    }
                }
                // Lamps on the tailplane light the fin.
                for(int s=-1;s<=1;s+=2)
                {
                    lamps.Glow(At(s*r*4.6f,axis+r*3.4f,nose*.42f),0xF0F5FF,r*96,r*17);
                    lamps.Glow(At(s*r*3.2f,axis+r*3.6f,-nose*.80f),0xF0F5FF,r*52,r*12);
                }
                Box(0xFF2B24,Light,0,axis+r*1.05f,nose*.1f,.34f,.28f,.34f);
            }

            // Vehicles and steps around a parked aircraft.
            public void GroundCrew(int k,bool cargo)
            {
                if(dice.Chance(.3f)) return;
                for(int i=0;i<3;i++)
                {
                    float x=12+i*3.4f,z=6+i*7-dice.Next()*4;
                    Box(i==0?0xD9A02A:0x3A6E8A,Alloy,x,1.0f,z,1.9f,1.0f,3);
                    Box(0x23282C,Alloy,x,.42f,z,1.7f,.4f,2.8f);
                    if(cargo) Case(x+4,.4f,z-6,false,Cases[(k+i)%Cases.Length]);
                    else for(int j=0;j<3;j++) { Box(0x59646B,Alloy,x,.45f,z-3-j*2.6f,1.6f,.3f,2.1f);Box(Cases[(k+j+i)%Cases.Length],Paper,x,.95f,z-3-j*2.6f,1.3f,.8f,1.6f); }
                    Box(0xFFB02A,Light,x,1.62f,z,.24f,.18f,.24f);
                }
                // Cones around the wing tips.
                for(int s=-1;s<=1;s+=2) for(int i=0;i<3;i++) Box(0xE0601E,Alloy,s*(18+i*3),.35f,-9-i*2,.32f,.7f,.32f);
            }

            public void JetBridge(int k,float size)
            {
                // Z points away from the terminal. The door of the aircraft is on its left.
                float r=size*(size>50?.053f:.045f),door=r*1.95f+.9f;
                float reach=16+r*3.6f,x=r+1.6f;
                Box(0x9BA3A6,Alloy,7,5.2f,3,4.4f,4,6);
                var a=At(7,5.2f,5);var b=At(x+2.4f,door,reach);
                Girder(a,b,3,0xB9C0C3,Alloy,2.9f);
                var way=(b-a).normalized;var n=Vector3.Cross(Up,way).normalized;
                for(int s=-1;s<=1;s+=2) Panel(shell,(a+b)*.5f+n*(s*1.53f),n*s,Vector3.Distance(a,b)*.92f,1.2f,0xFFE4BC,s>0?Lobby:Room,k);
                Box(0x59646B,Alloy,x+1.8f,door,reach+.6f,4,3.2f,3.6f);
                Bar(x+3,door-1.4f,reach-3,x+3,.6f,reach-3,.7f,0x8D9498);
                for(int s=-1;s<=1;s+=2) Tyre(x+3+s*1,.55f,reach-3,.55f,.4f);
                // The number of the gate, high on the wall.
                Box(0xF0B43A,Alloy,-4,12.6f,.5f,4.2f,3,.5f);
                Lettering(At(-4,12.6f,.78f),lot.Face,3.6f,2.3f,(k%60+1).ToString(),Painted,0xF0B43A,false);
                lamps.Glow(At(x,6.4f,reach+7),0xEAF2FF,46,30);
            }

            // One bay of the terminal, 14.6 m along the road.
            public void TerminalBay(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float liftA,float liftB,int k,bool gap)
            {
                float w=Vector3.Distance(a,b);
                var n=lot.Face;
                Vector3 Y(Vector3 p,float y)=>p+Up*y;
                var mid=(a+b)*.5f;
                // Arrivals below and departures above, behind glass.
                Panel(shell,Y(mid,3.3f),n,w,6.6f,0xFFEBCF,Lobby,k%7);
                Panel(shell,Y(mid,12.2f)-n*.02f,n,w,10.4f,k%5==2?0xD8ECFF:0xFFEFD8,Lobby,k%11+3);
                for(int i=0;i<5;i++)
                {
                    var foot=Vector3.Lerp(a,b,(i+.5f)/5)+n*.10f;
                    shell.Box(foot+Up*3.1f,n,new Vector3(.16f,6.2f,.26f));shell.Coat(0x3A444A,Alloy);
                    shell.Box(foot+Up*12.2f,n,new Vector3(.16f,10.4f,.26f));shell.Coat(0x3A444A,Alloy);
                }
                foreach(float y in new[]{2.7f,10.2f,13.4f}) { shell.Box(Y(mid,y)+n*.10f,n,new Vector3(w,.14f,.22f));shell.Coat(0x3A444A,Alloy); }
                shell.Box(Y(mid,6.8f)+n*3.2f,n,new Vector3(w+.1f,.7f,7.2f));shell.Coat(0xC8CDCC,Cement);
                shell.Box(Y(mid,6.42f)+n*3.4f,n,new Vector3(w*.7f,.06f,.36f));shell.Coat(0xFFF1D8,Light);
                shell.Box(Y(b,8.6f)+n*.3f,n,new Vector3(.5f,17.2f,.9f));shell.Coat(0xD5DAD9,Alloy);
                shell.Limb(Y(b,7)+n*6.2f,Y(b,18.6f+liftB)+n*9.4f,.26f,.18f,6,0xE2E6E6,Alloy,0);
                shell.Limb(Y(b,0)+n*6.4f,Y(b,6.6f)+n*6.4f,.32f,.32f,8,0xC8CDCC,Cement,0);
                // The roof in five strips, from the canopy over the road side to the gates.
                float[] off={-13,-2,14,32,49.4f},high={19.4f,20.6f,25.4f,22.6f,15.6f};
                Vector3 R(bool left,int i)
                {
                    var p=left?a:b;var q=left?c:d;
                    float depth=Vector3.Distance(a,c);
                    return Y(p+(q-p)*(off[i]/depth),high[i]+(left?liftA:liftB)*(i==2||i==1?1:.5f));
                }
                for(int i=0;i<4;i++)
                {
                    shell.Quad(R(true,i),R(true,i+1),R(false,i+1),R(false,i),true);
                    shell.Coat(gap?0x59646B:0xBFC6C6,Alloy);
                    shell.Quad(R(true,i)-Up*.7f,R(true,i+1)-Up*.7f,R(false,i+1)-Up*.7f,R(false,i)-Up*.7f,true);
                    shell.Coat(0xDAD2C2,Timber);
                }
                shell.Quad(R(true,0)-Up*.7f,R(true,0),R(false,0),R(false,0)-Up*.7f,true);shell.Coat(0xE2E6E6,Alloy);
                // A line of light under the edge of the roof.
                Rod(shell,R(true,0)-Up*.85f-n*.5f,R(false,0)-Up*.85f-n*.5f,.22f,0xBFE4FF,Light);
                // The wall on the side of the apron.
                var far=(c+d)*.5f;
                Panel(shell,Y(far,2.6f),-n,w,5.2f,0x6E7678,Alloy);
                Panel(shell,Y(far,10),-n,w,9.6f,0xFFEBD0,Lobby,k%9+2);
                if(k%4==1) { Panel(shell,Y(far,2.3f)-n*.05f,-n,5,3.8f,0xFFDDA6,Dining,k);lamps.Glow(Y(far,5)-n*5,0xFFE2B8,36,28); }
                if(k%2==0) lamps.Glow(Y(mid,5.8f)+n*6,0xFFE9CC,70,32);
                if(k%4==2) lamps.Street(Y(mid,18)+n*8,lot.Front.y,"FFF1D8",240,40);
            }

            public void TerminalSign(int k)
            {
                bool left=k%2==0;
                Board(At(-15,9.6f,6.9f),lot.Face,9,3,.4f,CitySigns.Port[left?5:6],Enamel41,left?0x1E5FC4:0xD0902A,false,false);
                Board(At(3,9.6f,6.9f),lot.Face,24,3,.4f,left?"DEPARTURES":"ARRIVALS",Enamel41,left?0x1E5FC4:0xD0902A,false,false);
                Board(At(0,22.8f,13.2f),lot.Face,k==1?46:30,4.4f,.5f,k==1?"MIDNIGHT":CitySigns.Port[8],Neon,0xBFE4FF,false,true,0xBFE4FF);
                for(int i=-3;i<=3;i++) Bar(i*6.4f,19.6f,12.6f,i*6.4f,21.4f,12.8f,.22f,Iron);
            }

            // Taxis, buses, palms and bollards in front of the terminal.
            public void KerbSide(int k)
            {
                Box(0xA39D90,Cement,0,.14f,4.2f,33,.28f,3.4f);
                for(int i=0;i<3;i++) if(dice.Chance(.8f)) Vehicle((i-1)*8.6f,9.6f,k%4==3?1:3,k%4==3?0x2A6A9A:0xC8281E,true,0);
                if(k%2==0) { Palm(At(-8,.2f,4.2f),1,k+300);Palm(At(8,.2f,4.2f),.9f,k+400); }
                else
                {
                    Box(0x4A555C,Alloy,0,2.6f,4.2f,.18f,5.2f,.18f);
                    Board(At(0,4.6f,4.2f),lot.Across,2.6f,1.4f,.24f,k%4==1?"TAXI":"BUS",Lightbox40,k%4==1?0xC8281E:0x155FB5,false,true);
                }
                for(int i=0;i<8;i++) Box(0xE6E3D8,Alloy,(i-3.5f)*4.1f,.62f,5.6f,.18f,.8f,.18f);
            }

            public void CargoShed(float w,float d,int k)
            {
                int[] walls={0x8E9A9E,0x6F8796,0x9A9484,0x7C8B84};
                int wall=walls[k%4],band=Liveries[k%6].tail;
                Folds(At(0,6.4f,0),lot.Face,w,12.8f,wall);
                Folds(At(0,6.4f,-d),-lot.Face,w,12.8f,wall);
                for(int s=-1;s<=1;s+=2) Folds(At(s*w*.5f,6.4f,-d*.5f),lot.Across*s,d,12.8f,wall);
                for(int s=-1;s<=1;s+=2)
                {
                    shell.Quad(At(s*(w*.5f+.8f),12.6f,.8f),At(0,16.4f,.8f),At(0,16.4f,-d-.8f),At(s*(w*.5f+.8f),12.6f,-d-.8f),true);
                    shell.Coat(0x6A7478,Alloy);
                    shell.Quad(At(s*w*.5f,12.7f,.02f),At(0,16.2f,.02f),At(0,16.2f,.02f),At(0,12.7f,.02f),true);
                    shell.Coat(wall,Alloy);
                }
                Box(band,Alloy,0,11.2f,.08f,w,1.7f,.12f);
                Lettering(At(-w*.17f,11.2f,.16f),lot.Face,24,1.3f,k%3==0?"AIR CARGO":Liveries[k%6].name,Painted,band,false);
                Lettering(At(w*.36f,8.6f,.10f),lot.Face,5.4f,3.2f,(k+1).ToString("00"),Painted,wall,false);
                Box(0x8C8F8C,Cement,0,.6f,2,w,1.2f,4);
                Box(0x59646B,Alloy,0,7.2f,2.6f,w,.3f,5.4f);
                int doors=9;
                for(int i=0;i<doors;i++)
                {
                    float x=((i+.5f)/doors-.5f)*w;
                    bool open=(i*5+k)%3==0;
                    Pane(x,3.9f,.06f,5.4f,5.2f,open?0xFFE4BC:0xB9BFBF,open?Dining:Shutter,k*9+i);
                    Box(0xE0A92A,Alloy,x-3.1f,2.4f,.2f,.24f,2.4f,.3f);
                    if((i+k)%2==0) HaulTruck(x,13.5f,false,Enamel[(i+k)%5],(i+k)%3>0?i*3+k:-1,0);
                    if(i%3==1) { Box(0xF4F8FF,Light,x,6.98f,3.4f,2.6f,.08f,.4f);lamps.Glow(At(x,6.2f,4.4f),0xF0F5FF,54,30); }
                }
                for(int i=0;i<3;i++) Stack(-w*.36f+i*w*.36f,0,-d-10,1,1,2,k*3+i,false);
            }

            public void Hangar(float w,float d,float high,int k)
            {
                // Its door faces the apron. Behind it stands an aircraft in white light.
                int wall=0x8B979B;
                for(int s=-1;s<=1;s+=2)
                {
                    Folds(At(s*w*.5f,high*.5f,-d*.5f+d),lot.Across*s,d,high,wall);
                    Folds(At(s*(w*.5f-.5f),high*.5f,-d*.5f+d),-lot.Across*s,d,high,0xC9CDCB);
                    Box(0x59646B,Alloy,s*(w*.5f-5),high*.44f,d+.4f,9.6f,high*.88f,.5f);
                    for(int i=0;i<2;i++) Box(0x59646B,Alloy,s*(w*.5f-9-i*4.5f),high*.44f,d+.9f+i*.4f,8.4f,high*.86f,.24f);
                }
                Folds(At(0,high*.5f,0),-lot.Face,w,high,wall);
                Folds(At(0,high*.5f,.5f),lot.Face,w-1,high,0xC9CDCB);
                Level(0,.05f,d*.5f,w-1,d,0x8A908F,Cement,true);
                // A curved roof in eight strips.
                const int parts=8;
                for(int i=0;i<parts;i++)
                {
                    float a=i/(float)parts,b=(i+1f)/parts;
                    float X(float t)=>(t-.5f)*(w+1.6f);
                    float Y(float t)=>high+7.5f*(1-4*(t-.5f)*(t-.5f));
                    shell.Quad(At(X(a),Y(a),d+1),At(X(b),Y(b),d+1),At(X(b),Y(b),-1),At(X(a),Y(a),-1),true);
                    shell.Coat(0x737D81,Alloy);
                    foreach(float z in new[]{d+.6f,-.6f})
                    {
                        shell.Quad(At(X(a),high*.86f,z),At(X(b),high*.86f,z),At(X(b),Y(b),z),At(X(a),Y(a),z),true);
                        shell.Coat(wall,Alloy);
                    }
                }
                string name=Liveries[(k*2+1)%6].name;
                Lettering(At(0,high+1.4f,d+.72f),lot.Face,w*.44f,3.4f,name,Painted,wall,false);
                Lettering(At(0,high*.62f,-.10f),-lot.Face,w*.62f,7,name,Painted,wall,false);
                for(int i=0;i<4;i++)
                    for(int j=0;j<3;j++) Box(0xF4F8FF,Light,(i-1.5f)*w*.22f,high-.6f,d*(.2f+j*.3f),7,.12f,.5f);
                for(int i=-1;i<=1;i++)
                {
                    Box(0xF4F8FF,Light,i*w*.32f,high*.36f,-.9f,2.2f,.14f,.5f);
                    lamps.Glow(At(i*w*.32f,high*.40f,-6),0xDCE9FF,150,36);
                }
                for(int j=0;j<2;j++) lamps.Glow(At(0,high*.7f,d*(.35f+j*.6f)),0xF0F5FF,620,62);
                Box(0xFF2B24,Light,0,high+8.2f,d*.5f,.6f,.6f,.6f);
            }

            // The tower that the whole island sees, and the arrival hall at its foot.
            public void ControlTower()
            {
                const int white=0xD5DAD9;
                float[] y={0,8,30,58,66},r={8.4f,6.2f,4.6f,4.2f,6.6f};
                for(int i=0;i<4;i++) shell.Limb(At(0,y[i],0),At(0,y[i+1],0),r[i],r[i+1],16,white,Cement,0);
                // Four fins grow out of the shaft and carry the cab.
                for(int i=0;i<4;i++)
                {
                    float a=(i*90+45)*Mathf.Deg2Rad;
                    Vector3 P(float radius,float up)=>At(Mathf.Sin(a)*radius,up,Mathf.Cos(a)*radius);
                    shell.Limb(P(11,0),P(6.2f,34),1.1f,.7f,6,white,Cement,0);
                    shell.Limb(P(6.2f,34),P(10.6f,69),.7f,1.0f,6,white,Cement,0);
                    Rod(shell,P(12.2f,1),P(6.95f,34),.24f,0x9FD8FF,Light);
                    Rod(shell,P(6.95f,34),P(11.4f,67),.24f,0x9FD8FF,Light);
                    lamps.Glow(P(20,4),0xDCEBFF,340,56);
                }
                Drum(0,66,0,10.4f,3.4f,16,0x8C9698,Alloy);
                Drum(0,69.4f,0,12.6f,.8f,16,white,Alloy);
                Drum(0,70.2f,0,11.4f,.3f,16,0x9FD8FF,Light);
                // The cab: glass that leans outwards under a flat roof.
                shell.Limb(At(0,70.5f,0),At(0,76.4f,0),9.4f,11.4f,16,0x7FB4BE,Tinted,0);
                shell.Limb(At(0,70.6f,0),At(0,72,0),9.5f,9.98f,16,0xFFD9A0,Light,0);
                Drum(0,76.4f,0,12.4f,1.1f,16,0x59646B,Alloy);
                Drum(0,77.5f,0,6,2.2f,12,white,Alloy);
                shell.Limb(At(0,79.7f,0),At(0,96,0),.42f,.10f,6,0xC23A28,Alloy,0);
                for(int i=0;i<3;i++) Rod(shell,At((i-1)*3.4f,79.6f,1),At((i-1)*3.4f,84+i,1),.12f,0xC9CEC8);
                Box(0xFF2B24,Light,0,96.4f,0,.8f,.8f,.8f);
                for(int i=0;i<6;i++) { float a=i*60*Mathf.Deg2Rad;Box(0xFF2B24,Light,Mathf.Sin(a)*12.4f,77.8f,Mathf.Cos(a)*12.4f,.5f,.4f,.5f); }
                // The hall: a glass drum on each side and one long curved roof.
                for(int s=-1;s<=1;s+=2)
                {
                    const int parts=9;
                    for(int i=0;i<parts;i++)
                    {
                        float a=i/(float)parts,b=(i+1f)/parts;
                        float X(float t)=>s*(9+t*47);
                        float Z(float t)=>16-20*t*t;
                        float H(float t)=>17-5*t;
                        var p=At(X(a),0,Z(a));var q=At(X(b),0,Z(b));
                        var n=Vector3.Cross(Up,(s>0?p-q:q-p)).normalized;
                        if(Vector3.Dot(n,lot.Face)<0) n=-n;
                        float high=(H(a)+H(b))*.5f-1.2f,wide=Vector3.Distance(p,q);
                        Panel(shell,(p+q)*.5f+Up*(high*.5f),n,wide,high,0xFFEBD0,Lobby,i+2);
                        Panel(shell,(p+q)*.5f-lot.Face*22+Up*(high*.5f),-lot.Face,wide,high,0x7FA8B4,Curtain,i+2);
                        shell.Quad(At(X(a),H(a)+.8f,Z(a)+6),At(X(b),H(b)+.8f,Z(b)+6),At(X(b),H(b)-1.4f,Z(b)-24),At(X(a),H(a)-1.4f,Z(a)-24),true);
                        shell.Coat(0xC2C8C8,Alloy);
                        shell.Quad(At(X(a),H(a),Z(a)+6),At(X(b),H(b),Z(b)+6),At(X(b),H(b)-1.4f,Z(b)),At(X(a),H(a)-1.4f,Z(a)),true);
                        shell.Coat(0xDAD2C2,Timber);
                        Rod(shell,At(X(a),H(a)+.3f,Z(a)+6.1f),At(X(b),H(b)+.3f,Z(b)+6.1f),.24f,0x9FD8FF,Light);
                        shell.Limb(At(X(b),0,Z(b)+4),At(X(b),H(b)-.2f,Z(b)+4.6f),.24f,.18f,6,0xE2E6E6,Alloy,0);
                        if(i%2==0) lamps.Glow(At(X((a+b)*.5f),6,Z(a)+9),0xFFE9CC,70,34);
                    }
                    Vector3 end=At(s*56,0,-14);
                    Panel(shell,end+Up*5.4f,lot.Across*s,22,10.8f,0xFFEBD0,Lobby,5);
                    for(int i=0;i<4;i++) Palm(At(s*(18+i*11),0,34-i*4.4f),1.1f,i+s*7+500);
                }
                Pane(0,5.2f,9,16,10.4f,0xFFF1DC,Lobby,1);
                Box(white,Alloy,0,11.4f,13,20,1,10);
                Board(At(0,14.4f,18),lot.Face,34,3.6f,.5f,"TERMINAL ONE",Neon,0xBFE4FF,false,true,0xBFE4FF);
                for(int s=-1;s<=1;s+=2) Column(s*9,17,0,11,.6f,white,Alloy);
                Board(At(0,24,8.8f),lot.Face,9,4.4f,.4f,CitySigns.Port[8],Neon,0x43D9FF,false,true,0x43D9FF);
                Bar(0,20,5,0,26,8.6f,.3f,Iron);
            }

            public void CarDeck(float w,float d,int floors,int k)
            {
                const float floor=3.1f;
                for(int i=0;i<=floors;i++)
                {
                    float y=i*floor;
                    if(i>0) Box(0x9A9D98,Cement,0,y-.2f,-d*.5f,w,.4f,d);
                    if(i>0) { Box(0xB9BCB4,Cement,0,y+.45f,0,w,.95f,.2f);for(int s=-1;s<=1;s+=2) Box(0xB9BCB4,Cement,s*w*.5f,y+.45f,-d*.5f,.2f,.95f,d); }
                    if(i==floors) break;
                    int bays=Mathf.RoundToInt(w/2.7f);
                    for(int j=0;j<bays;j++)
                    {
                        float x=((j+.5f)/bays-.5f)*w;
                        if(j%3==0) Box(0x8C8F8C,Cement,x-1.35f,y+floor*.5f,-.6f,.5f,floor,.5f);
                        // Only the front of a parked car shows behind the wall.
                        if((j*7+i*11+k*3)%10<6)
                        {
                            int rgb=Cases[(j*3+i*5+k)%Cases.Length];
                            Box(rgb,Alloy,x,y+.75f,-3,1.75f,.7f,4);
                            Box(0x27323A,Tinted,x,y+1.32f,-3.3f,1.5f,.5f,2.1f);
                        }
                    }
                    Box(0xEFF6FF,Light,0,y+floor-.46f,-1.6f,w*.96f,.06f,.18f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(0xEFF6FF,Light,s*(w*.5f-1.6f),y+floor-.46f,-d*.5f,.18f,.06f,d*.92f);
                        for(int j=1;j<5;j++) Box(0x8C8F8C,Cement,s*(w*.5f-.5f),y+floor*.5f,-d*j/5,.5f,floor,.5f);
                    }
                    Pane(0,y+floor*.5f,-d+.4f,w,floor-.4f,0xC6CAC4,Cement);
                }
                for(int s=-1;s<=1;s++) lamps.Glow(At(s*w*.33f,5,3),0xEFF6FF,70,34);
                Box(0x155FB5,Alloy,-w*.5f+4,floors*floor*.55f,.7f,5.4f,floors*floor*.8f,1);
                Lettering(At(-w*.5f+4,floors*floor*.64f,1.22f),lot.Face,4,4.6f,"P",Painted,0x155FB5,false);
                Lettering(At(-w*.5f+4,floors*floor*.30f,1.22f),lot.Face,3,2.2f,(k%9+1).ToString(),Painted,0x155FB5,false);
            }

            public void FuelFarm()
            {
                for(int i=0;i<6;i++)
                {
                    float x=(i%3-1)*42,z=-18-(i/3)*40;
                    Drum(x,0,z,15,13,20,0xC9CCC6,Alloy);
                    Cap(x,13,z,15.2f,1,2.2f,20,0,0xB9BDB8,Alloy,1,1);
                    Drum(x,8.6f,z,15.1f,1.5f,20,i%2==0?0x1E7A5C:0x0F5A8A,Alloy);
                    // A stair that climbs around the tank.
                    for(int s=0;s<10;s++)
                    {
                        float a=s*.17f,b=(s+1)*.17f;
                        Vector3 P(float g,float up)=>At(x+Mathf.Sin(g)*15.7f,up,z+Mathf.Cos(g)*15.7f);
                        Girder(P(a,s*1.3f),P(b,s*1.3f+1.3f),1,0xE0A92A,Alloy,.12f);
                        Rod(shell,P(a,s*1.3f+1.1f)+(P(a,0)-At(x,0,z)).normalized*.4f,P(b,s*1.3f+2.4f)+(P(b,0)-At(x,0,z)).normalized*.4f,.07f,0xE0A92A);
                    }
                    Box(0xF4F8FF,Light,x,13.9f,z+15,1,.2f,.4f);
                    lamps.Glow(At(x,10,z+22),0xF0F5FF,190,40);
                }
                for(int i=0;i<3;i++) Bar(-66,1+i*.5f,2-i*.6f,66,1+i*.5f,2-i*.6f,.34f,i==1?0xE0A92A:0xB9C0C3);
                for(int i=0;i<9;i++) Box(0x59646B,Alloy,(i-4)*15,.8f,1.4f,.3f,1.8f,2);
            }

            public void FireStation()
            {
                Volume(0,0,0,74,9.6f,22,0xB4B6B0,Side,10,2,seed);
                Box(0xB42A20,Alloy,0,8.6f,.1f,74.2f,1.5f,.3f);
                for(int i=0;i<6;i++)
                {
                    float x=(i-3.1f)*9.2f;
                    bool open=i==1||i==4;
                    Pane(x,3.3f,.08f,7,6.2f,open?0xFFF1DC:0xB42A20,open?Dining:Shutter,i+4);
                    if(open) { Vehicle(x,4,2,0xD03020,false,0);lamps.Glow(At(x,5,5),0xFFF1DC,46,28); }
                }
                Lettering(At(-14,8.6f,.30f),lot.Face,16,1.1f,"FIRE",Painted,0xB42A20,false);
                Box(0xB4B6B0,Cement,30,9,-6,7,18,7);
                Box(0xB42A20,Alloy,30,17.4f,-6,7.3f,1.2f,7.3f);
                Pane(30,14.6f,-2.46f,5.6f,2.6f,0xFFE4BC,Room,8);
                Box(0xFF3426,Light,30,18.6f,-6,.9f,.7f,.9f);
            }

            public void Radar()
            {
                Box(0xC9CCC6,Cement,0,1.6f,-4,7,3.2f,5);
                Pane(0,1.8f,-1.48f,1.4f,2,0xFFE4BC,Room,5);
                for(int s=-1;s<=1;s+=2) for(int t=-1;t<=1;t+=2) Bar(s*2.4f,0,8+t*2.4f,s*1.2f,15,8+t*1.2f,.30f,s==t?0xC23A28:0xE6E3D8);
                for(int i=1;i<5;i++) { float u=1-i*.1f;for(int s=-1;s<=1;s+=2) Bar(-2.4f*u,i*3,8+s*2.4f*u,2.4f*u,i*3,8+s*2.4f*u,.16f,0xE6E3D8); }
                Drum(0,15,8,2.4f,.6f,10,0x8C9698,Alloy);
                Bar(-6,18,8,6,18,8.2f,.5f,0xC23A28,3.2f);
                Bar(0,15.4f,8,0,17,8,.7f,0x8C9698);
                Box(0xFF3426,Light,0,20,8,.6f,.5f,.6f);
            }

            public void ApproachLights(float wide,float high,int rgb)
            {
                for(int s=-1;s<=1;s+=2) Bar(s*wide*.3f,-2,0,s*wide*.3f,high-.2f,0,.5f,0x7E827C);
                Bar(-wide*.5f,high-.2f,0,wide*.5f,high-.2f,0,.4f,0x8D9498);
                int n=Mathf.RoundToInt(wide/2.4f);
                for(int i=0;i<=n;i++) Box(rgb,Light,(i/(float)n-.5f)*wide,high+.2f,0,.5f,.36f,.5f);
            }

            public void Shrubs(Vector3 at,float size,int k)
            {
                for(int i=0;i<3;i++) Bush(at+lot.Across*((i-1)*size*1.1f)+Up*(size*.35f),size*(.8f+.2f*(i%2)),size*.8f,k*3+i,i==1?0x3E5A30:0x55713C);
            }

            public void WaterTower(int rgb)
            {
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3;
                    shell.Limb(At(Mathf.Sin(a)*7,0,Mathf.Cos(a)*7),At(Mathf.Sin(a)*5,26,Mathf.Cos(a)*5),.5f,.42f,6,rgb,Alloy,0);
                }
                Ball(At(0,32,0),new Vector3(9.5f,7,9.5f),rgb,Alloy,16,8);
                Drum(0,30.8f,0,9.7f,2.2f,16,0xC23A28,Alloy);
                shell.Limb(At(0,0,0),At(0,27,0),1.1f,1.1f,8,rgb,Alloy,0);
                Box(0xFF3426,Light,0,39.6f,0,.6f,.6f,.6f);
                for(int s=-1;s<=1;s+=2) lamps.Glow(At(s*13,4,10),0xDCEBFF,230,46);
            }

            // A long low hotel for travellers, with a name in lights on its roof.
            public void RoadsideHotel(int k)
            {
                int tone=k%2==0?0xCDB9A2:0xB7C4C8;
                Volume(0,0,0,86,29,17,tone,Flats,24,8,seed);
                Volume(-34,0,1.6f,15,35,20,Shade(tone,.62f),Side,4,9,seed+3);
                Box(0x59646B,Alloy,8,4.7f,5,46,.4f,10);
                Pane(8,2.4f,.10f,44,4.2f,0xFFEBD0,Lobby,k);
                Box(0xFFF1D8,Light,8,4.46f,6,40,.06f,.4f);
                for(int s=-1;s<=1;s++) { Column(8+s*20,9,0,4.6f,.4f,0xE2E6E6,Alloy);lamps.Glow(At(8+s*15,3.8f,7),0xFFE2B8,50,30); }
                Board(At(10,32.4f,-1),lot.Face,26,4.4f,.5f,"HOTEL",Neon,k%2==0?0xFF7A5A:0x43D9FF,false,true,k%2==0?0xFF7A5A:0x43D9FF);
                for(int i=-2;i<=2;i++) Bar(10+i*5,29,-3,10+i*5,31,-1.2f,.2f,Iron);
                for(int i=0;i<4;i++) Palm(At(-20+i*18,0,15),1,k+i+600);
                for(int i=0;i<4;i++) Vehicle(-8+i*9,13,i%3==0?3:0,Cases[(k+i*3)%Cases.Length],true,0);
            }
        }
    }
}
