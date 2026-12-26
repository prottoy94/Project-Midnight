using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // East Harbour: housing estates in painted colours, a promenade with palms, a marina,
    // a breakwater and a floodlit cable bridge. All shapes are original.
    internal sealed partial class QuayStreets
    {
        static readonly int[,] EstatePaint={{0xD8C4B8,0xC4604A},{0xC4D0CC,0x2F8A80},{0xDCD3B4,0xD0902A},{0xC2CAD8,0x3862A8},{0xDAC6CC,0xB04E76},{0xCBD4BE,0x528A44}};

        static Vector3 Level(Vector3 v) { v.y=0;return v.normalized; }

        // A paved platform beside a road. Near and far are distances from its middle.
        void Shelf(RoadLine l,int side,float from,float to,float near,float far,string paving,float deep=0)
        {
            var top=Paint(paving,18);
            var wall=Paint("28334B",16);
            int n=Mathf.Max(1,Mathf.CeilToInt((to-from)/8));
            for(int i=0;i<n;i++)
            {
                float m=Mathf.Lerp(from,to,i/(float)n),k=Mathf.Lerp(from,to,(i+1f)/n);
                var drop=Up*.12f;
                Vector3 a=l.Lane(m,side*near)-drop,b=l.Lane(m,side*far)-drop,c=l.Lane(k,side*far)-drop,d=l.Lane(k,side*near)-drop;
                top.Quad(a,b,c,d,true);
                var down=Up*(deep>0?deep:a.y+8.5f);
                wall.Quad(b,c,c-down,b-down,true);
                if(i==0) wall.Quad(a,b,b-down,a-down,true);
                if(i==n-1) wall.Quad(d,c,c-down,d-down,true);
            }
        }

        void Promenade(RoadLine l,int side,float from,float to,float far,int seed)
        {
            Shelf(l,side,from,to,14.6f,far,"4F5458");
            var dice=new Dice(seed);
            int n=Mathf.RoundToInt((to-from)/6.5f);
            for(int i=0;i<n;i++)
            {
                float a=Mathf.Lerp(from,to,i/(float)n),b=Mathf.Lerp(from,to,(i+1f)/n),m=(a+b)*.5f;
                var drop=Up*.12f;
                var inward=Level(l.Side(m)*-side);
                yard.Railing(l.Lane(a,side*(far-.35f))-drop,l.Lane(b,side*(far-.35f))-drop,i);
                if(i%2==0) yard.Palm(l.Lane(m,side*(18.4f+.5f*(i%4)))-drop,dice.Between(.86f,1.12f),i+seed);
                else yard.Planter(l.Lane(m,side*18.4f)-drop,inward,i+seed);
                if(i%4==1) yard.QuayLamp(l.Lane(m,side*(far-1.3f))-drop,inward,6.4f,CityLamps.Warm,150,40);
                if(i%4==3) yard.Bench(l.Lane(m,side*(far-2.4f))-drop,-inward,i);
                if(i%34==17) yard.Kiosk(l.Lane(m,side*(far-4.6f))-drop,inward,i+seed);
                if(i%12==11) Settle();
            }
            Settle();
        }

        // A cross-shaped housing block. Its ends are painted in the colour of the estate,
        // with the number of the block near the top.
        void EstateTower(Vector3 ground,Vector3 face,int theme,int floors,int number,float deep,int seed)
        {
            theme%=EstatePaint.GetLength(0);
            var pale=new Plan(ground,face,ground.y,Skin(EstatePaint[theme,0],seed),false);
            var strong=new Plan(ground,face,ground.y,Skin(EstatePaint[theme,1],seed+5),false);
            const float arm=27,wide=9.2f;
            float low=ground.y,h=floors*2.95f,top=low+h;
            var plain=Paint("FFFFFF",TowerKind);
            void Block(float x,float y,float z,float w,float tall,float d,int rgb)
            {
                plain.Box(pale.Point(x,y,z),pale.Face,new Vector3(w,tall,d));
                plain.Coat(rgb,64);
            }
            Block(0,low-deep*.5f+.02f,0,arm-.2f,deep,wide+1.6f,0x5A5E62);
            Block(0,low-deep*.5f+.01f,0,wide+1.6f,deep,arm-.2f,0x5A5E62);
            Shaft(pale,0,0,arm,wide,low,top);
            Shaft(pale,0,0,wide,arm,low,top,4);
            Shaft(pale,0,0,16.2f,16.2f,low,top-2.95f,8);
            for(int s=-1;s<=1;s+=2)
            {
                Shaft(strong,s*(arm*.5f-1.8f),0,4.2f,wide+1.8f,low+2.95f,top-2.95f,12);
                Shaft(strong,0,s*(arm*.5f-1.8f),wide+1.8f,4.2f,low+2.95f,top-2.95f,16);
                Block(s*8.4f,top+.6f,0,1.2f,1.2f,wide-.4f,EstatePaint[theme,1]);
            }
            Block(0,top+2.6f,0,8.4f,5.2f,7,0x8C8F8E);
            Block(1.4f,top+6.2f,-.6f,3.2f,2.4f,3.2f,0x5A6066);
            TowerLights(pale.Point(0,(low+top)*.5f,0),face,arm*.8f,h,arm*.8f,false);
            if(h>112) Solid("FF2B24",pale.Point(0,top+7.8f,0),face,.7f,.7f,.7f,Lit);
            for(int i=0;i<4;i++)
            {
                var way=Quaternion.Euler(0,i*90,0)*pale.Face;
                yard.Stand(ground+way*(arm*.5f+.36f),way,seed+i);
                yard.BlockNumber(h-9.4f,number,EstatePaint[theme,1]);
            }
        }

        // Three blocks behind a row of shops, a ball court or a bus station.
        void Estate(RoadLine l,int side,float m,int k,int theme)
        {
            var dice=new Dice(k*173+theme*7);
            var outwards=Level(l.Side(m)*side);
            var at=l.At(m)-Up*.12f;
            var along=Vector3.Cross(-outwards,Up);
            int kind=k%3;
            int floors=27+dice.Pick(13);
            for(int i=-1;i<=1;i++)
            {
                var p=at+along*(i*36.5f)+outwards*(57+(i==0?9:0));
                // Stay clear of other roads and of the towers at the junctions.
                if(NearestRoad(p,out _,out _)<34 || CityLandscape.Reserved(p,20)) continue;
                EstateTower(p,-outwards,theme,floors-dice.Pick(4),1+(k*3+i+1)%24,8,k*31+i+5);
            }
            yard.Stand(at-outwards*0,-outwards,k*29+3);
            yard.EstateFront(kind,theme);
            for(int i=0;i<8;i++) yard.Tree(at+along*((i-3.5f)*13.6f)+outwards*19.6f,dice.Between(.80f,.98f),k*8+i);
            Settle();
        }

        IEnumerable<int> EastShore()
        {
            RoadLine Line(string id)=>CityRoads.Between(id[0],id[1]).Line;
            // Estates on both sides of the way to Glass Mile and beside the port road.
            foreach(var (id,side,from,to,first) in new[]{("RF",1,126f,1466f,0),("RF",-1,126f,1466f,2),("IS",-1,126f,1190f,4),("RS",-1,126f,520f,1)})
            {
                var l=Line(id);
                Shelf(l,side,from,to,14.6f,88,"4A4F54",id=="RF" || id=="IS"?11:0);
                int n=Mathf.RoundToInt((to-from)/114);
                for(int i=0;i<n;i++)
                {
                    Estate(l,side,Mathf.Lerp(from,to,(i+.5f)/n),i+first*5,first+i/2);
                    if(i%2==1) yield return 0;
                }
                for(float m=from+14;m<to-8;m+=28) yard.QuayLamp(l.Lane(m,side*21.4f)-Up*.12f,Level(l.Side(m)*side),7,CityLamps.Warm,130,40);
                Settle();
                yield return 0;
            }
            {
                var rs=Line("RS");var port=Line("IS");
                Promenade(port,1,126,port.Length-126,28,3);
                yield return 0;
                Promenade(rs,1,126,rs.Length-126,30,5);
                yield return 0;
                Promenade(rs,-1,524,rs.Length-126,27,7);
                Marina(rs,-1,560,1010);
                yield return 0;
            }
            foreach(string id in new[]{"RS","ST","RT","TU","RF","IS","SV","LX","QR"}) { Viaduct(CityRoads.Between(id[0],id[1]));yield return 0; }
            {
                var st=Line("ST");
                foreach(float m in new[]{545f,1085f}) { StayPylon(st,m,106,12);Settle(); }
                EdgeLights(st,"BFE4FF");
                var sv=Line("SV");
                foreach(float m in new[]{350f,650f,950f,1250f}) TwinMasts(sv,m);
                EdgeLights(sv,"FFD9A0");
                EdgeLights(Line("LX"),"BFE4FF");
                EdgeLights(Line("TU"),"FFD9A0");
                Settle();
            }
            yield return 0;
            Breakwater(Line("RT"));
            {
                // The light at the end of the breakwater.
                var t=CityRoads.Node('T');
                var way=Quaternion.Euler(0,150,0)*Vector3.forward;
                yard.Stand(t+way*138-Up*.1f,-way,5);
                yard.Lighthouse();
                Settle();
            }
            yield return 0;
            foreach(var _ in HillEstates()) yield return 0;
            // Ferries on their way across the bay, and ships that wait at anchor.
            int boat=0;
            foreach(var (x,z,turn) in new[]{(4060f,60f,70f),(4210f,-1150f,20f),(5080f,120f,150f),(5560f,-720f,60f),(5950f,320f,200f),(6700f,250f,320f),
                (6660f,820f,10f),(5160f,-1050f,300f),(3500f,-1050f,95f),(2350f,-1180f,100f),(1150f,-1240f,265f),(380f,-1330f,80f),(-620f,-1420f,170f),(5780f,760f,110f)})
            {
                yard.Stand(new Vector3(x,-6.9f,z),Quaternion.Euler(0,turn,0)*Vector3.forward,++boat);
                if(boat%4==3) yard.BoxShip(170,boat%8==3); else yard.Ferry(boat);
                Settle();
            }
        }

        // Piers and one long box beam below every bridge deck.
        void Viaduct(Street road)
        {
            var l=road.Line;
            int n=Mathf.CeilToInt((l.Length-200)/12);
            float next=140;
            for(int i=0;i<n;i++)
            {
                float a=Mathf.Lerp(100,l.Length-100,i/(float)n),b=Mathf.Lerp(100,l.Length-100,(i+1f)/n);
                var p=l.At(a);
                float ground=land.Elevation(p);
                bool high=p.y-ground>7;
                if(high) yard.BoxBeam(p,l.At(b),l.Side(a),l.Side(b));
                if(a>=next)
                {
                    next=a+(road.Id=="TU"?46:38);
                    if(high && FreePier(road,p)) yard.Pier(p,l.Side(a),p.y-Mathf.Max(ground,-9),ground<-6.19f);
                }
                if(i%24==23) Settle();
            }
            Settle();
        }

        // Anchors move outwards on a bend, so no cable crosses the carriageway near the ground.
        void StayPylon(RoadLine l,float m,float high,int cables)
        {
            var p=l.At(m);
            var side=Level(l.Side(m));
            yard.Stand(p,Vector3.Cross(side,Up),(int)m);
            yard.Pylon(high);
            for(int way=-1;way<=1;way+=2)
                for(int s=-1;s<=1;s+=2)
                    for(int k=0;k<cables;k++)
                    {
                        float at=m+way*(25+k*19.6f);
                        if(at<136 || at>l.Length-136) continue;
                        var top=p+Up*(high*Mathf.Lerp(.70f,.965f,k/(cables-1f)))+side*(s*1.3f);
                        float off=15.4f;
                        Vector3 foot=default;
                        for(;off<21;off+=.6f)
                        {
                            foot=l.Lane(at,s*off)-Up*.35f;
                            bool clear=true;
                            for(int i=1;i<=6 && clear;i++)
                            {
                                var q=Vector3.Lerp(foot,top,i*1.1f/(top.y-foot.y));
                                float near=l.Nearest(q,out _);
                                clear=Vector3.Distance(Flatten(q),Flatten(l.At(near)))>14.5f;
                            }
                            if(clear) break;
                        }
                        yard.Stay(foot,top,l.Lane(at,s*14.5f)-Up*.55f);
                    }
        }
        static Vector3 Flatten(Vector3 v) { v.y=0;return v; }

        // Low masts on both edges with short cables, for the bridge to the airport.
        void TwinMasts(RoadLine l,float m)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var foot=l.Lane(m,s*17)-Up*.4f;
                yard.Stand(foot,Level(l.Side(m)*-s),(int)m);
                yard.EdgeMast(30);
                for(int way=-1;way<=1;way+=2)
                    for(int k=0;k<7;k++)
                    {
                        float at=m+way*(18+k*13);
                        var end=l.Lane(at,s*15.7f)-Up*.35f;
                        yard.Stay(end,foot+Up*(14+k*2.3f),l.Lane(at,s*14.5f)-Up*.55f);
                    }
                Settle();
            }
        }

        void EdgeLights(RoadLine l,string hex)
        {
            var glow=Paint(hex,Lit);
            for(float m=112;m<l.Length-108;m+=7)
                for(int s=-1;s<=1;s+=2)
                    glow.Box(l.Lane(m,s*14.86f)-Up*.52f,Vector3.Cross(l.Side(m),Up),new Vector3(.10f,.16f,2.2f));
        }

        // Boats on five pontoons beside the promenade.
        void Marina(RoadLine l,int side,float from,float to)
        {
            const float water=-6.35f;
            int number=0;
            for(float m=from;m<=to;m+=45)
            {
                var way=Level(l.Side(m)*side);
                var root=l.Lane(m,side*27.4f);root.y=water;
                yard.Stand(root,way,(int)m);
                yard.Pontoon(74);
                for(int i=0;i<7;i++)
                    for(int s=-1;s<=1;s+=2)
                    {
                        var dice=new Dice(++number*37);
                        if(dice.Chance(.13f)) continue;
                        float length=dice.Between(10,19);
                        yard.Stand(root+way*(12+i*9.4f)+Vector3.Cross(way,Up)*(s*(length*.5f+2.2f)),Vector3.Cross(way,Up)*(dice.Chance(.7f)?s:-s),number);
                        yard.Yacht(length);
                    }
                Settle();
            }
        }

        // Rough stone on both sides of the road along the breakwater.
        void Breakwater(RoadLine l)
        {
            Shelf(l,1,120,l.Length-120,14.6f,20,"4A4F52",1);
            Shelf(l,-1,120,l.Length-120,14.6f,20,"4A4F52",1);
            for(int side=-1;side<=1;side+=2)
            {
                var dice=new Dice(side+71);
                int n=Mathf.CeilToInt((l.Length-240)/6);
                float Out(int i)=>33+3.4f*Mathf.PerlinNoise(i*.37f+side*9,3);
                for(int i=0;i<n;i++)
                {
                    float a=Mathf.Lerp(120,l.Length-120,i/(float)n),b=Mathf.Lerp(120,l.Length-120,(i+1f)/n);
                    Vector3 p=l.Lane(a,side*20)-Up*.12f,q=l.Lane(b,side*20)-Up*.12f,r=l.Lane(b,side*Out(i+1)),s=l.Lane(a,side*Out(i));
                    r.y=s.y=-8;
                    yard.Bank(p,q,r,s);
                    for(int k=0;k<3;k++)
                    {
                        float u=dice.Next();
                        yard.Boulder(Vector3.Lerp(Vector3.Lerp(p,q,dice.Next()),Vector3.Lerp(s,r,dice.Next()),u),dice.Between(.8f,1.9f),i*3+k);
                    }
                    if(i%5==2) yard.QuayLamp(l.Lane(a,side*19.2f)-Up*.12f,Level(l.Side(a)*-side),6,CityLamps.Neutral,120,36);
                    if(i%20==19) Settle();
                }
                Settle();
            }
        }

        // Blocks on the hills above the cuttings, and trees on their slopes.
        IEnumerable<int> HillEstates()
        {
            int group=0;
            foreach(string id in new[]{"QR","CQ","UQ"})
            {
                var road=CityRoads.Between(id[0],id[1]);
                var l=road.Line;
                for(int side=-1;side<=1;side+=2)
                {
                    var dice=new Dice(id[0]*13+id[1]*7+side);
                    int run=0;
                    for(float m=160;m<l.Length-150;m+=38)
                    {
                        // Groups of up to four, then a wooded gap.
                        if(run==4) { run=0;m+=dice.Between(40,120);group++;continue; }
                        var way=Level(l.Side(m)*side);
                        float off=dice.Between(100,116);
                        var p=l.At(m)+way*off;
                        float least=float.MaxValue,most=float.MinValue;
                        for(int i=0;i<9;i++)
                        {
                            float y=land.Elevation(p+way*((i%3-1)*12)+l.Forward(m)*((i/3-1)*12));
                            least=Mathf.Min(least,y);most=Mathf.Max(most,y);
                        }
                        if(least<l.At(m).y+5 || most-least>19 || NearestRoad(p,out _,out _)<82 || CityLandscape.Reserved(p,24)) continue;
                        p.y=Mathf.Lerp(least,most,.35f);
                        EstateTower(p,-way,group+2,24+dice.Pick(9)-run,1+(group*5+run)%24,p.y-least+6,group*41+run);
                        run++;
                        Lamps.Glow(p-way*24+Up*9,CityLamps.Warm,260,46);
                    }
                    Settle();
                    yield return 0;
                    int count=0;
                    for(float m=112;m<l.Length-110;m+=6.2f)
                        for(int k=0;k<3;k++)
                        {
                            float off=k==0?dice.Between(21,34):k==1?dice.Between(36,62):dice.Between(62,92);
                            var p=l.Lane(m+dice.Between(-3,3),side*off);
                            p.y=land.Elevation(p);
                            if(p.y<l.At(m).y-9 || k>0 && dice.Chance(k==1?.55f:.62f)) continue;
                            if(NearestRoad(p,out _,out _)<20 || CityLandscape.Reserved(p,6)) continue;
                            bool clear=true;
                            foreach(char node in id) clear&=(Flatten(CityRoads.Node(node)-p)).sqrMagnitude>122*122;
                            if(!clear) continue;
                            int tint=dice.Chance(.12f)?0xB8683A:dice.Chance(.5f)?0x55713C:0x446438;
                            yard.Grove(p-Up*.3f,dice.Between(.9f,1.5f),++count*3+k,tint,k>0);
                            if(count%26==25) Settle();
                        }
                    Settle();
                    yield return 0;
                }
            }
        }

        void BigWheel(CitySite site)
        {
            var b=new MarketBuilder(Lamps);
            b.Stand(site.Point+Up*1.31f,site.Facing,3);
            b.Wheel();
            b.shell.Build(streets,Kit.Tint("FFFFFF",24),world,false,LargeLayer);
            b.trim.Build(streets,Kit.Tint("FFFFFF",24),world,false,SmallLayer);
        }

        // Two office towers whose tops slope towards each other.
        void PrismTowers(CitySite site)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var side=Vector3.Cross(site.Facing,Up);
                var ground=site.Point+side*(s*21)-site.Facing*(s*5)+Up*1.3f;
                float h=s<0?158:204;
                var t=new Plan(ground,site.Facing,ground.y,Skin(s<0?0x3F5568:0x4A5A60,s+41),true);
                Shaft(t,0,0,29,27,ground.y,ground.y+h*.52f);
                Shaft(t,s*2.2f,0,24.6f,23.4f,ground.y+h*.52f,ground.y+h*.80f,4);
                Shaft(t,s*4.0f,0,20.4f,19.8f,ground.y+h*.80f,ground.y+h,8,-s*9);
                TowerLights(t.Point(0,ground.y+h*.5f,0),site.Facing,28,h,26,true);
                foreach(float y in new[]{.52f,.80f})
                    Solid("BFE4FF",t.Point(s*(y<.6f?2.2f:4),ground.y+h*y+.2f,0),t.Face,y<.6f?25.4f:21.2f,.26f,y<.6f?24.2f:20.6f,Lit);
                Solid(Steel,t.Point(s*6,ground.y+h+12,0),t.Face,.5f,22,.5f);
                Solid("FF2B24",t.Point(s*6,ground.y+h+23.4f,0),t.Face,.9f,.9f,.9f,Lit);
            }
            var b=new MarketBuilder(Lamps);
            b.Stand(site.Point+Up*1.3f,site.Facing,17);
            b.PrismCourt();
            b.shell.Build(streets,Kit.Tint("FFFFFF",24),world);
            b.trim.Build(streets,Kit.Tint("FFFFFF",24),world,false,SmallLayer);
        }

        sealed partial class MarketBuilder
        {
            const int Pale=0xB4B6B0;

            public void Railing(Vector3 a,Vector3 b,int k)
            {
                Stand((a+b)*.5f,Vector3.Cross(Up,(b-a).normalized),k);
                float half=Vector3.Distance(a,b)*.5f;
                Fence(-half,0,half,0,.10f,1.02f,0x8E9A9C);
                Box(0x8A6A48,Timber,0,1.16f,0,half*2,.09f,.16f);
                Box(0x6E7A7C,Alloy,half,.6f,0,.10f,1.16f,.14f);
                // A low line of light at the foot of the rail.
                if(k%2==0) Box(0xFFD9A0,Light,0,.16f,-.10f,1.2f,.07f,.05f);
            }

            public void Planter(Vector3 at,Vector3 face,int k)
            {
                Stand(at,face,k);
                Box(0xA39D90,Cement,0,.28f,0,3.8f,.56f,1.7f);
                for(int i=0;i<4;i++) Bush(At((i-1.5f)*.92f,.82f,0),.72f,.8f,k*5+i,i%2==0?0x4D6E3A:0x5F7F40);
            }

            public void Bench(Vector3 at,Vector3 face,int k)
            {
                Stand(at,face,k);
                Box(0x8A5A36,Timber,0,.48f,0,2.4f,.09f,.52f);
                Box(0x8A5A36,Timber,0,.84f,-.28f,2.4f,.34f,.07f);
                for(int s=-1;s<=1;s+=2) Box(0x4A4F55,Alloy,s*.95f,.24f,0,.09f,.46f,.5f);
                if(k%8==3) { Box(0x56626B,Alloy,2.1f,.7f,.7f,.15f,1.4f,.15f);Box(0x8FA3AD,Alloy,2.1f,1.5f,.75f,.42f,.3f,.52f); }
            }

            public void Kiosk(Vector3 at,Vector3 face,int k)
            {
                Stand(at,face,k);
                Box(k%2==0?0x2F5D57:0x7A3A30,Timber,0,1.35f,0,4.2f,2.7f,2.6f);
                Pane(0,1.72f,1.32f,3.6f,1.2f,0xFFD9A0,Dining,k%97);
                Box(0x8A5A36,Timber,0,1.06f,1.5f,4,.10f,.6f);
                Canopy(0,4.6f,2.95f,1.3f,1.7f,k%2==0?0xB8402E:0x2E7A5E,11);
                Board(At(0,3.3f,1.2f),lot.Face,2.6f,.6f,.12f,k%2==0?"CAFE":"NOODLES",Lightbox40,0xB02A2A,false,false);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(0x8A5A36,Timber,s*3.8f,.74f,1.8f,1,.07f,1);
                    Box(Iron,Alloy,s*3.8f,.37f,1.8f,.10f,.72f,.10f);
                    Cap(s*3.8f,2.3f,1.8f,1.5f,.06f,.5f,8,0,s<0?0xC23A28:0xE6DECB,Awning,1,1);
                    Box(Iron,Alloy,s*3.8f,1.5f,1.8f,.06f,1.7f,.06f);
                }
                lamps.Glow(At(0,2.3f,2.6f),0xFFC886,24,22);
            }

            public void BlockNumber(float y,int number,int rgb)
            {
                Pane(0,y,.04f,5.4f,5.8f,rgb,Painted);
                Lettering(At(0,y,.08f),lot.Face,number>9?4.8f:3,4.4f,number.ToString(),Painted,rgb,false);
            }

            // What stands between an estate and the road. Z is minus the distance from the road.
            public void EstateFront(int kind,int theme)
            {
                int tone=EstatePaint[theme%6,1],pale=EstatePaint[theme%6,0];
                if(kind==0)
                {
                    const float z=-23.5f,w=92;
                    Volume(0,0,z,w,5.2f,17.6f,0x77726B,Side,14,1,seed);
                    Shops(w-.4f,4.9f,0,z+.02f);
                    Box(pale,Cement,0,5.7f,z-8.6f,w+.6f,1.1f,18.2f);
                    Box(tone,Alloy,0,5.7f,z+.55f,w+.7f,.62f,.12f);
                    Box(0x8C8A84,Cement,0,5.1f,z+1.7f,w,.22f,3.4f);
                    for(int i=0;i<=14;i++) Column((i/14f-.5f)*(w-1),z+3.1f,0,5,.4f,pale,Tile);
                    for(int i=0;i<14;i++) Box(0xFFF1D8,Light,((i+.5f)/14-.5f)*w,4.94f,z+1.7f,2.4f,.06f,.2f);
                    for(int i=0;i<4;i++) lamps.Glow(At((i-1.5f)*24,3.6f,z+3.8f),0xFFE0B8,24,25);
                    int word=seed%4;
                    Board(At(0,8.2f,z+.2f),lot.Face,word<2?12:16,2.9f,.4f,word==0?CitySigns.Port[4]:word==1?CitySigns.Harbour[3]:word==2?"EASTLIGHT":"TIDEMARK",word%2==0?Neon:Enamel41,word%2==0?Tubes[(seed/3)%8]:tone,false,true,Tubes[(seed/3)%8]);
                    for(int i=-1;i<=1;i++) Bar(i*4.6f,6,z-.8f,i*4.6f,9.4f,z,.16f,Iron);
                    // A garden on the roof.
                    for(int i=0;i<9;i++) Blob(At((i-4)*9.8f,6.9f,z-9),1.2f,.8f,i);
                    for(int i=0;i<3;i++) Vehicle((i-1)*21+dice.Between(-3,3),-19.6f+1.2f,i==1?3:1,i==1?0xC8281E:0x1E8A5A,true,0);
                    return;
                }
                if(kind==1)
                {
                    // Two ball courts behind a high fence.
                    for(int s=-1;s<=1;s+=2)
                    {
                        float x=s*21,z=-33;
                        Level(x,.03f,z,32,18.5f,s<0?0x8A4A36:0x2C5470,Cement,true);
                        Level(x,.045f,z,28,15,s<0?0x2F6B57:0x356A8C,Cement,true);
                        foreach(float e in new[]{-14f,0f,14f}) Level(x+e,.06f,z,.10f,15,0xDCDCD2,Cement,true);
                        foreach(float e in new[]{-7.5f,7.5f}) Level(x,.06f,z+e,28,.10f,0xDCDCD2,Cement,true);
                        for(int t=-1;t<=1;t+=2)
                        {
                            Bar(x+t*14.8f,0,z,x+t*14.8f,3.4f,z,.18f,0x59646B);
                            Bar(x+t*14.8f,3.3f,z,x+t*13.4f,3.4f,z,.12f,0x59646B);
                            Box(0xE6E8E4,Alloy,x+t*13.3f,3.5f,z,.08f,1.1f,1.8f);
                            Box(0xD8501E,Alloy,x+t*12.9f,3.05f,z,.6f,.05f,.6f);
                            Fence(x-16,z+t*9.6f,x+16,z+t*9.6f,0,4.2f,0x4F6E60);
                            Fence(x+t*16,z-9.6f,x+t*16,z+9.6f,0,4.2f,0x4F6E60);
                        }
                        Box(0x59646B,Alloy,x,4.6f,z-10,.2f,9.2f,.2f);
                        Box(0x23282C,Alloy,x,9.2f,z-9.6f,2.6f,.4f,.8f);
                        Box(0xF4F8FF,Light,x,9.0f,z-9.4f,2.3f,.08f,.6f);
                        lamps.Street(At(x,8.9f,z-7),lot.Front.y,"F0F5FF",420,42);
                    }
                    for(int i=0;i<4;i++) Grow(At((i-1.5f)*24,0,-46.5f),Avenue,dice.Between(.8f,1),seed+i);
                    return;
                }
                // A small bus station: three islands under light roofs.
                for(int i=0;i<3;i++)
                {
                    float z=-25-i*7.2f;
                    Box(0x9AA0A0,Cement,0,.10f,z,66,.2f,2.6f);
                    Box(tone,Alloy,0,4.1f,z,68,.26f,3.8f);
                    for(int j=0;j<8;j++)
                    {
                        float x=((j+.5f)/8-.5f)*66;
                        Box(0x6E777C,Alloy,x,2.05f,z,.18f,4,.18f);
                        Box(0xF1F6FF,Light,x,3.93f,z,3.2f,.05f,.16f);
                        if(j%3==1) Pane(x+1.6f,1.7f,z+.1f,1.4f,1.5f,0xFFF0D0,Menu,seed%19+j);
                        if(dice.Chance(.55f)) Vehicle(x,z+3.6f,1,j%3==0?0xC8281E:0x1E8A5A,true,0);
                    }
                    for(int s=-1;s<=1;s++) lamps.Glow(At(s*22,3.6f,z+1),0xEAF2FF,17,20);
                }
                Board(At(-36,4.4f,-21),lot.Across,2,2.4f,.3f,CitySigns.Port[9],Enamel41,0x155FB5,true,true);
                Box(Iron,Alloy,-36,1.8f,-21,.16f,3.4f,.16f);
            }

            public void BoxBeam(Vector3 a,Vector3 b,Vector3 sideA,Vector3 sideB)
            {
                Stand(a,Vector3.forward,0);
                Vector3 P(bool first,float x,float y)=>(first?a+sideA*x:b+sideB*x)-Up*y;
                foreach(var (x0,y0,x1,y1) in new[]{(-9.6f,1.66f,-5.6f,4.1f),(-5.6f,4.1f,5.6f,4.1f),(5.6f,4.1f,9.6f,1.66f)})
                {
                    shell.Quad(P(true,x0,y0),P(true,x1,y1),P(false,x1,y1),P(false,x0,y0),true);
                    shell.Coat(0x8C908C,Cement);
                }
            }

            public void Pier(Vector3 p,Vector3 side,float depth,bool water)
            {
                Stand(p,Vector3.Cross(side,Up),0);
                Box(0x9A9D98,Cement,0,-4.9f,0,18,1.7f,3.4f);
                for(int s=-1;s<=1;s+=2) shell.Limb(At(s*5.4f,-5.6f,0),At(s*5.4f,-depth-1,0),1.35f,1.5f,8,0x94978F,Cement,0);
                if(water) Box(0x7E827C,Cement,0,-6.0f-p.y,0,18,1.8f,6.4f);
            }

            // Two legs that lean together high above the road and carry one mast.
            public void Pylon(float high)
            {
                float water=-7-lot.Front.y,joint=high*.62f;
                for(int s=-1;s<=1;s+=2)
                {
                    shell.Limb(At(s*22.5f,water,0),At(s*22.5f,-1.5f,0),3.1f,2.7f,8,Pale,Cement,0);
                    shell.Limb(At(s*22.5f,-1.5f,0),At(s*20.6f,high*.20f,0),2.6f,2.2f,8,Pale,Cement,0);
                    shell.Limb(At(s*20.6f,high*.20f,0),At(s*2.1f,joint,0),2.2f,1.8f,8,Pale,Cement,0);
                    // Strips of light on the inner edges of the legs.
                    Rod(shell,At(s*18.4f,high*.20f,0),At(s*.9f,joint-3,0),.32f,0x9FD8FF,Light);
                    lamps.Glow(At(s*37,12,9),0xDCEBFF,1050,92);
                    lamps.Glow(At(s*30,high*.56f,-14),0xDCEBFF,820,84);
                }
                Box(Pale,Cement,0,-4.4f,0,45,3.4f,4);
                Box(Pale,Cement,0,high*.20f,0,40,2.4f,2.8f);
                shell.Limb(At(0,joint-2,0),At(0,high,0),2.9f,1.9f,8,Pale,Cement,0);
                Box(0x7E827C,Cement,0,water+1.4f,0,58,2.8f,15);
                shell.Limb(At(0,high,0),At(0,high+7,0),.5f,.1f,5,0xC9CEC8,Alloy,0);
                Box(0xFF2B24,Light,0,high+7.3f,0,.9f,.9f,.9f);
                for(int s=-1;s<=1;s+=2) Box(0xFF2B24,Light,s*23.6f,high*.20f+1.8f,0,.6f,.6f,.6f);
                lamps.Glow(At(0,high+4,18),0xDCEBFF,520,58);
            }

            // One cable from the deck to a mast, and the bracket that holds it.
            public void Stay(Vector3 foot,Vector3 top,Vector3 edge)
            {
                Stand(foot,Vector3.forward,0);
                Rod(shell,foot,top,.17f,0x6E8CA0,Light);
                shell.Box(foot,Vector3.forward,new Vector3(.6f,.8f,.6f));
                shell.Coat(Pale,Alloy);
                if((foot-edge).sqrMagnitude>.5f) Girder(edge,foot,.55f,Pale,Alloy,.8f);
            }

            public void EdgeMast(float high)
            {
                shell.Limb(At(0,-8-lot.Front.y,0),At(0,0,0),1.7f,1.5f,8,Pale,Cement,0);
                shell.Limb(At(0,0,0),At(0,high,-.6f),1.35f,.75f,8,Pale,Cement,0);
                Box(Pale,Cement,0,-3.4f,9,3,2.4f,20);
                Box(0xFFD9A0,Light,0,high+.3f,-.6f,.9f,.5f,.9f);
                lamps.Glow(At(0,6,-12),0xFFE2B8,300,46);
            }

            public void Pontoon(float length)
            {
                Box(0x8A7458,Timber,0,.32f,length*.5f,2.6f,.34f,length);
                Box(0x5B6468,Alloy,0,.10f,length*.5f,2.4f,.3f,length-.4f);
                // The ramp down from the promenade.
                Bar(0,11.2f,-.4f,0,.8f,16,1.8f,0x8E9A9C,.22f);
                int n=Mathf.RoundToInt(length/9.4f);
                for(int i=0;i<n;i++)
                {
                    float z=8+i*9.4f;
                    for(int s=-1;s<=1;s+=2) Box(0x8A7458,Timber,s*3.6f,.30f,z,4.8f,.22f,.7f);
                    Box(0xD6D9D4,Alloy,.9f,1,z,.26f,1.1f,.26f);
                    Box(0xFFDDA6,Light,.9f,1.62f,z,.22f,.14f,.22f);
                    shell.Limb(At(-1.6f,-2,z+4),At(-1.6f,2.6f,z+4),.18f,.18f,6,0x4F565A,Alloy,0);
                    if(i%2==0) lamps.Glow(At(.9f,1.9f,z),0xFFDDA6,16,19);
                }
            }

            // A boat of any size. Z points to its bow.
            public void Yacht(float length)
            {
                float half=length*.5f,beam=length*.125f+.5f,deck=length*.085f+.35f;
                int[] hulls={0xE8EAE6,0xDDE2E4,0x20344C,0xE8EAE6,0x6A2424,0xD8D2C2};
                int hull=hulls[seed%6];
                float Wide(float u)=>beam*(u<.35f?Mathf.Lerp(.82f,1,u/.35f):Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow((u-.35f)/.65f,2.4f))));
                const int parts=7;
                for(int i=0;i<parts;i++)
                {
                    float u=i/(float)parts,v=(i+1f)/parts;
                    float Z(float t)=>(t-.5f)*length;
                    float Y(float t)=>deck*(1+.34f*t*t);
                    for(int s=-1;s<=1;s+=2)
                    {
                        shell.Quad(At(s*Wide(u)*.72f,-.3f,Z(u)*.94f),At(s*Wide(u),Y(u),Z(u)),At(s*Wide(v),Y(v),Z(v)),At(s*Wide(v)*.72f,-.3f,Z(v)*.94f),true);
                        shell.Coat(hull,Alloy);
                    }
                    shell.Quad(At(-Wide(u),Y(u)-.05f,Z(u)),At(-Wide(v),Y(v)-.05f,Z(v)),At(Wide(v),Y(v)-.05f,Z(v)),At(Wide(u),Y(u)-.05f,Z(u)),true);
                    shell.Coat(0xB79A6C,Timber);
                }
                shell.Quad(At(-beam*.6f,-.3f,-half*.94f),At(-Wide(0),deck,-half),At(Wide(0),deck,-half),At(beam*.6f,-.3f,-half*.94f),true);
                shell.Coat(hull,Alloy);
                float cabin=length*.36f,high=length*.075f+.45f;
                if(seed%5<2)
                {
                    // A sailing boat with its sail furled.
                    Box(0xE8EAE6,Alloy,0,deck+high*.35f,length*.02f,beam*1.05f,high*.7f,cabin);
                    for(int s=-1;s<=1;s+=2) Panel(shell,At(s*(beam*.525f+.02f),deck+high*.4f,length*.02f),lot.Across*s,cabin*.8f,high*.3f,0x39464E,Tinted);
                    float mast=length*1.25f;
                    shell.Limb(At(0,deck,length*.14f),At(0,deck+mast,length*.14f),.10f,.05f,5,0xD8DCDC,Alloy,0);
                    Bar(0,deck+1.5f,length*.12f,0,deck+1.6f,-length*.34f,.26f,0x2E4A6A);
                    foreach(float z in new[]{half*.96f,-half*.96f}) Rod(trim,At(0,deck+mast*.97f,length*.14f),At(0,deck,z),.03f,Iron);
                    for(int s=-1;s<=1;s+=2) Rod(trim,At(0,deck+mast*.7f,length*.14f),At(s*beam*.9f,deck,length*.1f),.03f,Iron);
                    if(seed%3==0) Box(0xFFF3DC,Light,0,deck+mast+.1f,length*.14f,.16f,.16f,.16f);
                    return;
                }
                Box(0xEEF0EC,Alloy,0,deck+high*.55f,-length*.04f,beam*1.45f,high*1.1f,cabin);
                bool lit=seed%3==0;
                for(int s=-1;s<=1;s+=2) Panel(shell,At(s*(beam*.725f+.02f),deck+high*.66f,-length*.04f),lot.Across*s,cabin*.88f,high*.46f,lit?0xFFDDA6:0x39464E,lit?Room:Tinted,seed%61);
                Panel(shell,At(0,deck+high*.7f,-length*.04f+cabin*.5f+.02f),lot.Face,beam*1.3f,high*.5f,0x39464E,Tinted);
                Box(0xEEF0EC,Alloy,0,deck+high*1.5f,-length*.09f,beam*1.15f,high*.62f,cabin*.5f);
                Box(0xD8DCDC,Alloy,0,deck+high*2.3f,-length*.14f,beam*.9f,.10f,cabin*.42f);
                for(int s=-1;s<=1;s+=2) Bar(s*beam*.4f,deck+high*1.8f,-length*.16f,s*beam*.4f,deck+high*2.3f,-length*.12f,.08f,0xD8DCDC);
                if(lit) lamps.Glow(At(0,deck+high*2,-length*.3f),0xFFDDA6,10,14);
            }

            public void Bank(Vector3 p,Vector3 q,Vector3 r,Vector3 s)
            {
                shell.Quad(p,q,r,s,true);
                shell.Coat(0x77736A,Rubble47);
            }
            public void Boulder(Vector3 at,float size,int k)
            {
                Stand(at,Quaternion.Euler(0,k*47,0)*Vector3.forward,k);
                Ball(at,new Vector3(size,size*.62f,size*.8f),k%3==0?0x8A857A:k%3==1?0x6E6A62:0x7C776C,Cement,5,3);
            }

            public void Lighthouse()
            {
                Drum(0,-9.5f,0,15,9.6f,14,0x77736A,Rubble47);
                Cap(0,.05f,0,15,14.6f,.12f,14,0,0x8A8F8C,Cement,1,1);
                Drum(0,.1f,0,4.6f,2.2f,10,0xA39D90,Cement);
                for(int i=0;i<6;i++) shell.Limb(At(0,2.2f+i*4.2f,0),At(0,6.4f+i*4.2f,0),3.4f-i*.22f,3.18f-i*.22f,12,i%2==0?0xE8E6DE:0xB42A20,Cement,0);
                Drum(0,27.4f,0,3.1f,.4f,12,0x3A454C,Alloy);
                Drum(0,27.8f,0,1.7f,2.6f,10,0xFFF1C8,Paper);
                Cap(0,30.4f,0,2.3f,.1f,1.8f,10,0,0xB42A20,Alloy,1,1);
                for(int i=0;i<10;i++)
                {
                    float a=i*Mathf.PI/5,c=(i+1)*Mathf.PI/5;
                    Vector3 P(float g,float y)=>At(Mathf.Sin(g)*3,y,Mathf.Cos(g)*3);
                    Rod(shell,P(a,27.8f),P(a,28.9f),.06f,0xE8E6DE);
                    Rod(shell,P(a,28.9f),P(c,28.9f),.06f,0xE8E6DE);
                }
                foreach(float y in new[]{9f,16f}) Pane(0,y,2.95f-y*.02f,.7f,1.3f,0xFFD59A,Room,3);
                lamps.Glow(At(0,29.2f,0),0xFFF1C8,420,70);
                for(int s=-1;s<=1;s+=2) lamps.Glow(At(s*8,1.6f,7),0xFFE2B8,150,34);
                for(int i=0;i<9;i++) Boulder(At(Mathf.Sin(i*.7f)*16,-6.4f-lot.Front.y*.2f,Mathf.Cos(i*.7f)*16),2.2f,i);
            }

            // A giant wheel with closed cabins, 126 m high, and the fair around its foot.
            public void Wheel()
            {
                const float hub=66,r=57;
                const int sides=48,cabins=32;
                Vector3 P(float a,float radius,float z)=>At(Mathf.Sin(a)*radius,hub+Mathf.Cos(a)*radius,z);
                for(int i=0;i<sides;i++)
                {
                    float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;
                    for(int s=-1;s<=1;s+=2)
                    {
                        Girder(P(a,r,s*2.6f),P(b,r,s*2.6f),.62f,0xD6DCDE);
                        Girder(P(a,r-4.4f,s*1.2f),P(b,r-4.4f,s*1.2f),.42f,0xD6DCDE);
                        Rod(shell,P(a,r,s*2.6f),P(b,r-4.4f,s*1.2f),.20f,0xC6CCD0);
                        // Coloured light runs around both rims.
                        int glow=Hue(i/(float)sides);
                        Rod(shell,P(a+.004f,r+.5f,s*3.1f),P(b-.004f,r+.5f,s*3.1f),.95f,glow,Light);
                        Rod(shell,P(a+.004f,r-4.4f,s*1.7f),P(b-.004f,r-4.4f,s*1.7f),.42f,glow,Light);
                    }
                    Rod(shell,P(a,r,-2.6f),P(a,r,2.6f),.24f,0xC6CCD0);
                    if(i%2==0) for(int s=-1;s<=1;s+=2) Rod(shell,P(a,r-4.4f,s*1.2f),P(a,3,s*4.4f),.24f,i%4==0?0xD8F2FF:Hue(i/(float)sides),Light);
                }
                for(int i=0;i<cabins;i++)
                {
                    float a=(i+.5f)*Mathf.PI*2/cabins;
                    var c=P(a,r+2.6f,0);
                    Ball(c,new Vector3(1.9f,1.75f,2.7f),0x7FA8B4,Tinted,8,4);
                    shell.Box(c-Up*1.2f,lot.Face,new Vector3(2.4f,.14f,3.4f));shell.Coat(0xFFE9C0,Light);
                    Rod(shell,P(a,r,-1.6f),c,.24f,0xD6DCDE);
                }
                shell.Limb(At(0,hub,-7),At(0,hub,7),3,3,12,0xD6DCDE,Alloy,0);
                for(int s=-1;s<=1;s+=2)
                {
                    Disk(At(0,hub,s*7.05f),lot.Face*s,3,0xD6DCDE,Alloy,16);
                    Disk(At(0,hub,s*7.12f),lot.Face*s,2.1f,0xBFE4FF,Light,16);
                    for(int leg=-1;leg<=1;leg+=2)
                    {
                        shell.Limb(At(leg*27,0,s*17),At(leg*1.4f,hub,s*6),1.35f,1.05f,8,0xE2E6E6,Alloy,0);
                        Box(0x9A9D98,Cement,leg*27,1,s*17,5,2,5);
                        lamps.Glow(At(leg*31,3,s*23),0xDCEBFF,360,52);
                    }
                    Bar(-13,hub*.52f,s*11.7f,13,hub*.52f,s*11.7f,.9f,0xE2E6E6);
                }
                // The boarding hall below the wheel.
                Box(0x8C8F8E,Cement,0,1.2f,0,34,2.4f,13);
                for(int s=-1;s<=1;s+=2)
                {
                    Pane(0,1.3f,6.52f,33,2,0xFFE7C4,Lobby,3);
                    Box(0xE2E6E6,Alloy,s*13,5.4f,0,12,.3f,14);
                    for(int t=-1;t<=1;t+=2) Column(s*17,t*6,2.4f,3,.3f,0xE2E6E6,Alloy);
                    Box(0xFFF1D8,Light,s*13,5.2f,0,10,.06f,.4f);
                    lamps.Glow(At(s*12,4.4f,8),0xFFE2B8,46,32);
                }
                Board(At(0,7.2f,7),lot.Face,16,2.6f,.4f,"EASTLIGHT",Neon,0x43D9FF,false,true,0x43D9FF);
                // A roundabout under a striped roof, and food stalls.
                const float x=-38,z=30;
                Drum(x,0,z,8,.6f,16,0x8A3A30,Timber);
                Drum(x,.6f,z,2.2f,4.6f,10,0xFFD59A,Paper);
                Cap(x,5,z,8.8f,.5f,3.4f,16,0,0xC23A28,Awning,1,1);
                Drum(x,4.6f,z,8.7f,.5f,16,0xFFD27A,Light);
                for(int i=0;i<10;i++)
                {
                    float a=i*Mathf.PI/5;
                    var way=lot.Across*Mathf.Sin(a)+lot.Face*Mathf.Cos(a);
                    var p=At(x,.6f,z)+way*6.2f;
                    Rod(shell,p,p+Up*4.3f,.09f,0xD9A441);
                    shell.Box(p+Up*(1.6f+.4f*(i%2)),Vector3.Cross(way,Up),new Vector3(.4f,.9f,1.5f));
                    shell.Coat(i%2==0?0xE8E6DE:0x2F6F8E,Enamel41);
                }
                lamps.Glow(At(x,4,z+9),0xFFD08A,60,34);
                for(int i=0;i<6;i++)
                {
                    float sx=16+i*6.4f,sz=36-i*2.2f;
                    Box(i%2==0?0x2F5D57:0x7A3A30,Timber,sx,1.3f,sz,4.4f,2.6f,3);
                    Pane(sx,1.7f,sz+1.52f,3.8f,1.2f,0xFFD9A0,Dining,i*7);
                    Canopy(sx,4.8f,2.95f,sz+1.5f,1.8f,i%2==0?0xB8402E:0x2E7A5E,11);
                    lamps.Glow(At(sx,2.3f,sz+2.6f),0xFFC886,18,18);
                }
                for(int i=0;i<10;i++) Palm(At(Mathf.Sin(i*.63f+1.9f)*56,0,Mathf.Cos(i*.63f+1.9f)*56),1,i+90);
            }

            static int Hue(float t)
            {
                // Blue, violet, pink and back.
                float k=.5f-.5f*Mathf.Cos(t*Mathf.PI*2);
                int r=(int)Mathf.Lerp(40,255,k),g=(int)Mathf.Lerp(150,70,k),b=(int)Mathf.Lerp(255,170,k);
                return r<<16|g<<8|b;
            }

            // The square between the two towers: a glass lobby, steps and trees.
            public void PrismCourt()
            {
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*21,z=-s*5+13.6f;
                    Pane(x,3.4f,z+.08f,27,6.2f,0xFFE9CC,Lobby,s+7);
                    Box(0x59646B,Alloy,x,7,z+2,30,.4f,5);
                    Box(0xFFF1D8,Light,x,6.76f,z+2,26,.06f,.4f);
                    lamps.Glow(At(x,4.4f,z+6),0xFFE2B8,50,34);
                    Grow(At(s*40,0,20),Avenue,1,s+3);Grow(At(s*30,0,32),Avenue,1.1f,s+9);
                }
                Board(At(0,9.4f,14),lot.Face,13,2.6f,.4f,"MERIDIAN",Neon,0xBFE4FF,false,true,0xBFE4FF);
                for(int s=-1;s<=1;s+=2) Column(s*5.6f,14,0,9,.4f,0x59646B,Alloy);
                for(int i=0;i<3;i++) Level(0,.02f+i*.02f,24-i*1.6f,18-i*3,14-i*3,i==1?0x2A4A5C:0x7C828A,i==1?Tinted:Cement,true);
                lamps.Glow(At(0,2,24),0xA8D8FF,40,28);
            }
        }
    }
}
