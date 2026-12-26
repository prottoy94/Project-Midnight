using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // South Docks: warehouses, lorry parks and box depots on the city side, and a
    // container terminal with yard gantries, ship cranes and a ship on the water side.
    // Names on the boxes and hulls are invented.
    internal sealed partial class QuayStreets
    {
        const float QuayEdge=-604;   // north to south, where the terminal meets the water
        const float YardLevel=-.12f;

        // The terminal stands on the land beside the road. The roof of the ferry tunnel
        // comes up near Garage Quay and Container Yard, so the paving stops before it.
        static float YardEnd(float x)=>x>1702 && x<2846?QuayEdge:x>1532 && x<3042?-545:float.NaN;

        IEnumerable<int> ContainerPort()
        {
            var slab=Paint("3C4146",18);
            var edge=Paint("28334B",16);
            var tunnel=CityRoads.Between('G','I').Line;
            foreach(string id in new[]{"GH","HI"})
            {
                var l=CityRoads.Between(id[0],id[1]).Line;
                Vector3? last=null;float lastEnd=0;
                for(float m=100;m<=l.Length-100;m+=9)
                {
                    // Behind the warehouses, so that no gap between them shows the ground below.
                    if(m+9<=l.Length-100)
                    {
                        Vector3 a=l.Lane(m,-19.9f),b=l.Lane(m+9,-19.9f),c=l.Lane(m+9,-70),d=l.Lane(m,-70);
                        a.y=b.y=c.y=d.y=YardLevel;
                        slab.Quad(a,d,c,b,true);
                        edge.Quad(d,c,c-Up*7,d-Up*7,true);
                    }
                    var p=l.Lane(m,19.9f);p.y=YardLevel;
                    float end=YardEnd(p.x);
                    if(float.IsNaN(end) || new Vector2(p.x-2220,p.z+400).magnitude<114.5f) { last=null;continue; }
                    if(last is Vector3 q)
                    {
                        float far=Mathf.Max(end,lastEnd);
                        Vector3 a=new Vector3(q.x,YardLevel,far),b=new Vector3(p.x,YardLevel,far);
                        slab.Quad(q,p,b,a,true);
                        // Beside the tunnel the wall may only cover the edge of the paving.
                        var pipe=tunnel.At(tunnel.Nearest(new Vector3(b.x,-10,far),out _));
                        float fall=Mathf.Abs(pipe.z-far)<30 && far!=QuayEdge?.8f:11;
                        edge.Quad(a,b,b-Up*fall,a-Up*fall,true);
                        if(end!=lastEnd)
                        {
                            // The roof of the tunnel is just below the paving here.
                            float x=end<lastEnd?p.x:q.x;
                            var under=tunnel.At(tunnel.Nearest(new Vector3(x,-10,-565),out _));
                            void End(float from,float to,float deep)
                            {
                                Vector3 c=new Vector3(x,YardLevel,from),d=new Vector3(x,YardLevel,to);
                                edge.Quad(c,d,d-Up*deep,c-Up*deep,true);
                            }
                            End(QuayEdge,under.z-17,11);
                            End(under.z-17,far,.8f);
                        }
                    }
                    last=p;lastEnd=end;
                }
            }
            // The ferry pier between the two halves, and the paving that leads to it.
            Quay("4C5054",YardLevel,new Vector2(2096,-512),new Vector2(2384,-512),new Vector2(2384,QuayEdge),new Vector2(2096,QuayEdge));
            {
                var paving=Paint("4C5054",18);
                Vector3 P(float x,float z)=>new Vector3(x,YardLevel-.01f,z);
                paving.Quad(P(2096,-512),P(2096,-419),P(2384,-419),P(2384,-512),true);
            }
            Settle();
            yield return 0;

            var south=Vector3.back;
            foreach(var (from,to) in new[]{(1712f,2088f),(2392f,2838f)})
            {
                int n=Mathf.RoundToInt((to-from)/126);
                for(int i=0;i<n;i++)
                {
                    float x=Mathf.Lerp(from,to,(i+.5f)/n);
                    for(int row=0;row<2;row++)
                    {
                        float z=row==0?-478:-514;
                        // The road bends towards the water and leaves room for one row.
                        var dock=CityRoads.Between(from<2000?'G':'H',from<2000?'H':'I').Line;
                        float low=0;
                        for(int s=-1;s<=1;s++) low=Mathf.Min(low,dock.At(dock.Nearest(new Vector3(x+s*54,0,-410),out _)).z);
                        if(row==0 && low<-420) continue;
                        yard.Stand(new Vector3(x,YardLevel,z),south,(int)x+row*17);
                        yard.YardBlock(8,6,row==0?4:5,row);
                    }
                    Settle();
                    yard.FloodMast(new Vector3(x-58,YardLevel,-496),33,CityLamps.Neutral,1900,125);
                    yard.FloodMast(new Vector3(x+4,YardLevel,-539),36,CityLamps.Neutral,2300,130);
                    Settle();
                    yield return 0;
                }
                yard.Stand(new Vector3((from+to)*.5f,YardLevel,QuayEdge),south,(int)from);
                yard.QuayFront(to-from);
                int cranes=Mathf.RoundToInt((to-from)/88);
                for(int i=0;i<cranes;i++)
                {
                    float x=Mathf.Lerp(from+26,to-30,i/(cranes-1f));
                    yard.Stand(new Vector3(x,YardLevel,QuayEdge),south,i*7+(int)from);
                    yard.ShipCrane(-7,i%4==2,((i*5)%7)/7f,i+(from<2000?1:6));
                    if(i%2==1) Settle();
                }
                Settle();
                yard.Stand(new Vector3((from+to)*.5f+(from<2000?-14:10),-6.9f,QuayEdge-21),south,(int)from*3);
                yard.BoxShip(from<2000?226:262,from<2000);
                Settle();
                yield return 0;
            }
            // Ferries at the pier, and one on its way across the bay.
            foreach(var (x,z,turn,k) in new[]{(2170f,-619f,90f,0),(2262f,-619f,270f,1),(2010f,-742f,78f,2)})
            {
                yard.Stand(new Vector3(x,-6.9f,z),Quaternion.Euler(0,turn,0)*Vector3.forward,k*13+3);
                yard.Ferry(k);
            }
            for(int i=0;i<6;i++) yard.QuayLamp(new Vector3(2112+i*50,YardLevel,QuayEdge+3),Vector3.forward,7.4f,CityLamps.Warm,120,44);
            Settle();
        }

        void FerryHall(CitySite site)
        {
            var b=new MarketBuilder(Lamps);
            b.Stand(site.Point+Up*1.3f,site.Facing,41);
            b.FerryPier();
            b.shell.Build(streets,Kit.Tint("FFFFFF",24),world);
            b.trim.Build(streets,Kit.Tint("FFFFFF",24),world,false,SmallLayer);
        }

        sealed partial class MarketBuilder
        {
            const float CaseLong=12.2f,CaseWide=2.44f,CaseTall=2.6f;
            static readonly int[] Cases={0x8E3022,0x1F4C77,0x2C6A4A,0xB4642C,0x868C8E,0xC2BDAE,0x276770,0x6A3B2C,0x33475C,0xA68A32,0x5B6F3C,0x7B2B3A,0x2F5F93,0x994A28};
            static readonly string[] Lines={"KAIYO","TIDEMARK","ORIEL","NORTH PIER","SORANO","YORUMI","EASTLIGHT"};
            static readonly int[] CranePaint={0x2C68A0,0xC6CCD0,0xB4482E,0x2F7D78};

            void Disk(Vector3 c,Vector3 n,float r,int rgb,int finish,int sides=8)
            {
                var side=Vector3.Cross(Mathf.Abs(n.y)>.9f?Vector3.forward:Up,n).normalized;
                var up=Vector3.Cross(n,side);
                Vector3 P(int i) { float a=-(i%sides)*Mathf.PI*2/sides;return c+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*r; }
                bool turned=Vector3.Dot(Vector3.Cross(P(1)-P(0),P(2)-P(0)),n)<0;
                for(int i=0;i+3<=sides;i+=2)
                {
                    Vector3 a=P(0),b=P(i+1),d=P(i+2),e=P(i+3);
                    if(turned) shell.Quad(a,e,d,b); else shell.Quad(a,b,d,e);
                }
                shell.Coat(rgb,finish);
            }

            void Tyre(float x,float y,float z,float r,float wide)
            {
                int s=x>0?1:-1;
                shell.Limb(At(x-wide*.5f,y,z),At(x+wide*.5f,y,z),r,r,8,0x17191C,Timber,0);
                Disk(At(x+s*wide*.5f,y,z),lot.Across*s,r,0x17191C,Timber);
                Disk(At(x+s*(wide*.5f+.012f),y,z),lot.Across*s,r*.56f,0x8D9498,Alloy);
            }

            // One steel box with its long side along x or z.
            void Case(float x,float y,float z,bool along,int rgb)
            {
                float a=along?CaseLong:CaseWide,b=along?CaseWide:CaseLong;
                for(int s=-1;s<=1;s+=2)
                {
                    Folds(At(x,y+CaseTall*.5f,z+s*b*.5f),lot.Face*s,a,CaseTall-.05f,rgb);
                    Folds(At(x+s*a*.5f,y+CaseTall*.5f,z),lot.Across*s,b,CaseTall-.05f,rgb);
                }
                Level(x,y+CaseTall-.02f,z,a,b,rgb,Alloy,true);
            }

            // Rows of boxes along x. The front row stands at z and the others behind it.
            // Sides that touch another box are left out.
            void Stack(float x,float y,float z,int bays,int rows,int most,int k,bool names=true)
            {
                var pick=new Dice(k*37+11);
                const float pitch=CaseLong+.42f,row=CaseWide+.30f;
                var tall=new int[bays,rows];
                for(int i=0;i<bays;i++)
                {
                    int level=Mathf.Min(most,1+pick.Pick(most+1));
                    for(int j=0;j<rows;j++) tall[i,j]=pick.Chance(.05f)?0:Mathf.Clamp(level+(pick.Chance(.42f)?pick.Pick(3)-1:0),1,most);
                }
                int Tall(int i,int j)=>i<0 || j<0 || i>=bays || j>=rows?0:tall[i,j];
                int colour=pick.Pick(Cases.Length);
                for(int i=0;i<bays;i++)
                    for(int j=0;j<rows;j++)
                    {
                        float cx=x+(i-(bays-1)*.5f)*pitch,cz=z-CaseWide*.5f-j*row;
                        for(int t=0;t<tall[i,j];t++)
                        {
                            if(!pick.Chance(.30f)) colour=pick.Pick(Cases.Length);
                            int rgb=Shade(Cases[colour],pick.Between(.84f,1.10f));
                            float cy=y+(t+.5f)*CaseTall;
                            for(int s=-1;s<=1;s+=2)
                            {
                                if(Tall(i,j-s)<=t) Folds(At(cx,cy,cz+s*CaseWide*.5f),lot.Face*s,CaseLong,CaseTall-.06f,rgb);
                                if(Tall(i+s,j)<=t) Folds(At(cx+s*CaseLong*.5f,cy,cz),lot.Across*s,CaseWide,CaseTall-.06f,rgb,.42f);
                            }
                            if(t==tall[i,j]-1) Level(cx,cy+CaseTall*.5f-.03f,cz,CaseLong,CaseWide,rgb,Alloy,true);
                            if(names && j==0 && pick.Chance(.34f))
                                Lettering(At(cx-1.4f,cy+.25f,cz+CaseWide*.5f+.03f),lot.Face,6.6f,1.25f,Lines[(colour+k)%Lines.Length],Painted,rgb,false);
                        }
                    }
            }

            // Two of these stand side by side in the terminal: boxes six deep and the
            // gantry that lifts them. A lorry lane runs along the front.
            public void YardBlock(int bays,int rows,int most,int turn)
            {
                float width=bays*(CaseLong+.42f),z=8.4f;
                Stack(0,.02f,z,bays,rows,most,seed);
                // Painted lanes on both sides and the runways of the gantry.
                for(int s=-1;s<=1;s+=2) Level(0,.03f,s*12.6f,width+6,.18f,0xC9A23A,Cement,true);
                Level(0,.03f,z+2.6f,width+6,.14f,0xB9BCBA,Cement,true);
                float x=dice.Between(-.34f,.34f)*width;
                YardGantry(x,0,25.2f,most*CaseTall+7.4f,turn%2==0?0xC98A2A:0xC4CACC,dice.Between(-.8f,.8f));
                if(dice.Chance(.8f)) HaulTruck(dice.Between(-.4f,.4f)*width,z+4.6f,true,Enamel[seed%5],dice.Pick(Cases.Length),.02f);
            }

            // A gantry on rubber tyres. Its trolley runs across the rows.
            void YardGantry(float x,float z,float span,float high,int rgb,float trolley)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    float at=z+s*span*.5f;
                    for(int t=-1;t<=1;t+=2)
                    {
                        Bar(x+t*3.9f,1.7f,at,x+t*3.4f,high,at,.72f,rgb);
                        for(int w=0;w<2;w++) Tyre(x+t*(3.2f+w*1.7f),.76f,at+.01f*s,.74f,.5f);
                    }
                    Box(rgb,Alloy,x,1.72f,at,11.4f,.8f,.8f);
                    Box(rgb,Alloy,x,high-3.2f,at,7.2f,.55f,.55f);
                    Box(0x3A4247,Alloy,x+(s>0?-6:6)*.35f,3.1f,at,3.6f,2,1.3f);
                }
                for(int t=-1;t<=1;t+=2)
                {
                    Box(rgb,Alloy,x+t*3.4f,high+.6f,z,1,1.5f,span+3.4f);
                    for(int i=0;i<4;i++) Box(0xF6F1E4,Light,x+t*4.1f,high-.05f,z+((i+.5f)/4-.5f)*span,.5f,.08f,1.1f);
                    Panel(shell,At(x+t*3.92f,high+.6f,z),lot.Across*t,span*.5f,.9f,0x2A3036,Alloy);
                    Lettering(At(x+t*3.95f,high+.6f,z),lot.Across*t,6,.9f,"0"+(1+seed%9),Painted,rgb,false);
                }
                float c=z+trolley*span*.36f;
                Box(0x4A5358,Alloy,x,high+1.9f,c,7.4f,1.1f,4.6f);
                Box(0xD9DCD8,Alloy,x+2.2f,high-1.9f,c+3,2,2,2);
                Panel(shell,At(x+2.2f,high-1.8f,c+4.02f),lot.Face,1.8f,1.5f,0xFFE7BE,Room,seed%61);
                Panel(shell,At(x+3.22f,high-1.8f,c+3),lot.Across,1.8f,1.5f,0x39464E,Tinted);
                float hang=high-6.4f-2.2f*(seed%3);
                for(int s=-1;s<=1;s+=2)
                    for(int t=-1;t<=1;t+=2) Rod(trim,At(x+s*2.6f,high+1.4f,c+t*.9f),At(x+s*3.4f,hang+.3f,c+t*.9f),.06f,Iron);
                Box(0xC9A23A,Alloy,x,hang+.12f,c,CaseLong,.34f,CaseWide);
                if(seed%3!=1) Case(x,hang-CaseTall-.05f,c,true,Cases[(seed*5)%Cases.Length]);
                Box(0xFFB020,Light,x-3.4f,high+1.7f,z+span*.5f,.4f,.4f,.4f);
                lamps.Street(At(x,high-.6f,z),lot.Front.y,CityLamps.Neutral,900,62);
            }

            // A lorry with a long trailer. It faces along the yard or out of its bay.
            void HaulTruck(float x,float z,bool along,int paint,int load,float ground=.14f)
            {
                var home=lot;
                lot=new MarketLot(home.Point(x,ground,z),along?home.Across*((seed+(int)Mathf.Abs(x))%2==0?1:-1):home.Face,0,0,0,seed,"",0);
                foreach(float at in new[]{6.5f,3.5f,-4.7f,-6f})
                    for(int s=-1;s<=1;s+=2) Tyre(s*1.02f,.5f,at,.5f,at>6?.32f:.5f);
                Box(paint,Alloy,0,1.98f,6.7f,2.42f,2.4f,2.1f);
                Box(paint,Alloy,0,3.36f,6.4f,2.24f,.42f,1.5f);
                Box(0x23282C,Alloy,0,.72f,5.9f,2.34f,.5f,3.6f);
                Panel(shell,At(0,2.45f,7.77f),lot.Face,2.2f,.94f,0x39464E,Tinted);
                Box(0x2A2F33,Alloy,0,1.42f,7.77f,1.5f,.5f,.06f);
                for(int s=-1;s<=1;s+=2)
                {
                    Panel(shell,At(s*1.22f,2.45f,6.95f),lot.Across*s,1.1f,.8f,0x39464E,Tinted);
                    Box(0xE9EEF2,Tile,s*.92f,.86f,7.75f,.36f,.18f,.06f);
                    Box(0x8E120E,Tile,s*.98f,.98f,-7.72f,.3f,.2f,.05f);
                }
                Box(0x2A2F33,Alloy,0,1.12f,-1.3f,1.1f,.32f,12.8f);
                if(load>=0) Case(0,1.3f,-1.5f,false,Cases[load%Cases.Length]); else Box(0x4A4F52,Alloy,0,1.32f,-1.5f,CaseWide,.12f,CaseLong);
                lot=home;
            }

            // Rails, bollards and fenders along the water.
            public void QuayFront(float width)
            {
                foreach(float z in new[]{-7f,-33f})
                    for(int s=-1;s<=1;s+=2) Level(0,.04f,z+s*.45f,width,.10f,0x8A9296,Alloy,true);
                Box(0xC9A23A,Cement,0,.16f,-.35f,width,.34f,.5f);
                int n=Mathf.RoundToInt(width/15);
                for(int i=0;i<n;i++)
                {
                    float x=((i+.5f)/n-.5f)*width;
                    Box(0x17191C,Timber,x,-2.6f,.35f,1.3f,4,.8f);
                    if(i%2==0) shell.Limb(At(x+4,0,-1.4f),At(x+4,.7f,-1.4f),.26f,.36f,7,0x3E454A,Alloy,0);
                }
                // Lorries wait below the cranes.
                for(int i=0;i<5;i++) HaulTruck(((i+dice.Next()*.6f)/5-.42f)*width,-14-(i%2)*4.4f,true,Enamel[(seed+i)%5],i%3==1?-1:seed+i*3,.02f);
                for(int i=0;i<3;i++) Box(0x6A4A34,Alloy,((i+.4f)/3-.4f)*width,.9f,-25,12.4f,1.8f,9);
            }

            // A crane that reaches over the ship. Its rails run along the quay at z and 26 m behind.
            public void ShipCrane(float z,bool raised,float trolley,int number)
            {
                int rgb=CranePaint[seed%CranePaint.Length];
                const float half=8.6f,gauge=26,portal=15.5f,beam=42,apex=65,reach=56;
                float land=z-gauge;
                for(int s=-1;s<=1;s+=2)
                {
                    foreach(float at in new[]{z,land})
                    {
                        Bar(s*half,2.4f,at,s*half,beam,at,1.35f,rgb);
                        Box(0x33393E,Alloy,s*half,1.1f,at,5.2f,1.7f,1.3f);
                        for(int w=-1;w<=1;w+=2) Box(0x17191C,Alloy,s*half+w*1.5f,.42f,at,1.3f,.8f,.7f);
                    }
                    Bar(s*half,portal,land,s*half,portal,z,1.3f,rgb,1.7f);
                    Bar(s*half,beam,land,s*half,beam,z,1.1f,rgb,1.5f);
                    Bar(s*half,portal+.6f,z,s*half,beam-1,land,.75f,rgb);
                    Bar(s*half,beam,z,s*2.4f,apex,z-3,.95f,rgb);
                    Bar(s*2.4f,apex,z-3,s*half,beam,land,.7f,rgb);
                    // The fixed part of the main beam.
                    Bar(s*2.7f,beam+.2f,land-19,s*2.7f,beam+.2f,z+3,1.1f,rgb,2);
                    foreach(float at in new[]{z,land}) Bar(s*half,6,at,s*half,6.01f,at+.01f,.1f,rgb);
                }
                foreach(float at in new[]{z,land})
                {
                    Bar(-half,portal,at,half,portal,at,1.2f,rgb,1.7f);
                    Bar(-half,beam,at,half,beam,at,1.1f,rgb,1.6f);
                    Bar(-half,3,at,half,3,at,.9f,rgb,1.3f);
                }
                Bar(-2.6f,apex,z-3,2.6f,apex,z-3,.9f,rgb);
                float turn=raised?80*Mathf.Deg2Rad:0;
                Vector3 Boom(float x,float d)=>At(x,beam+.2f+Mathf.Sin(turn)*d,z+3+Mathf.Cos(turn)*d);
                for(int s=-1;s<=1;s+=2)
                {
                    Girder(Boom(s*2.7f,0),Boom(s*2.7f,reach),1,rgb,Alloy,1.9f);
                    Rod(shell,At(s*2.3f,apex,z-3),Boom(s*2.7f,reach*.48f),.34f,rgb);
                    if(!raised) Rod(shell,At(s*2.3f,apex,z-3),Boom(s*2.7f,reach*.93f),.34f,rgb);
                }
                for(int i=1;i<=5;i++) Girder(Boom(-2.7f,reach*i/5f-.5f),Boom(2.7f,reach*i/5f-.5f),.6f,rgb);
                for(int i=0;i<4;i++) Box(rgb,Alloy,0,beam+.2f,Mathf.Lerp(land-17,z-2,i/3f),5.4f,.6f,.6f);
                // The machinery house, its name and the ladder tower.
                Box(0xD3D8D8,Alloy,0,beam+4.2f,land-9,7.6f,5.4f,13);
                Box(rgb,Alloy,0,beam+7.1f,land-9,7.9f,.4f,13.4f);
                for(int s=-1;s<=1;s+=2)
                {
                    Lettering(At(s*3.84f,beam+4.4f,land-9),lot.Across*s,11,2.4f,Lines[seed%Lines.Length],Painted,0xD3D8D8,false);
                    Panel(shell,At(s*(half+.72f),portal+.05f,z-gauge*.5f),lot.Across*s,4,1.4f,rgb,Alloy);
                    Lettering(At(s*(half+.75f),portal,z-gauge*.5f),lot.Across*s,4,1.5f,(number<10?"0":"")+number,Painted,rgb,false);
                }
                for(int i=0;i<7;i++)
                {
                    float y=2.4f+i*5.6f,x0=half+(i%2==0?1:2.6f),x1=half+(i%2==0?2.6f:1);
                    Rod(shell,At(x0,y,land-1.3f),At(x1,y+5.6f,land-1.3f),.30f,0x8A9296);
                    Box(0x8A9296,Alloy,half+1.8f,y+5.6f,land-1.3f,2.6f,.10f,1.1f);
                }
                // Trolley, cab and spreader.
                float c=raised?z-12:Mathf.Lerp(z-10,z+42,trolley);
                Box(0x4A5358,Alloy,0,beam-1.3f,c,5,1,5.4f);
                Box(0xD9DCD8,Alloy,0,beam-3.4f,c-4.2f,2.3f,2.4f,2.5f);
                Panel(shell,At(0,beam-3.3f,c-2.93f),lot.Face,2,1.9f,0xFFE7BE,Room,seed%61);
                float hang=raised?beam-7:c>z?17+7*(seed%3):9;
                for(int s=-1;s<=1;s+=2)
                    for(int t=-1;t<=1;t+=2) Rod(shell,At(s*1.6f,beam-1.6f,c+t*1.6f),At(s*3.4f,hang+.4f,c+t*.9f),.08f,Iron);
                Box(0xC9A23A,Alloy,0,hang+.2f,c,CaseLong,.4f,CaseWide);
                if(!raised && seed%5!=2) Case(0,hang-CaseTall-.05f,c,true,Cases[(seed*3)%Cases.Length]);
                // Floodlights under the beam, and the lamps that warn aircraft.
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<4;i++) Box(0xF4F2EA,Light,s*4.4f,beam-1.1f,Mathf.Lerp(land+2,z,i/3f),.9f,.12f,1.3f);
                    for(int i=0;i<5 && !raised;i++) Box(0xF4F2EA,Light,s*3.4f,beam-1,z+7+i*11,.5f,.10f,1.1f);
                    Box(0xFF2B24,Light,s*2.5f,apex+.9f,z-3,.7f,.7f,.7f);
                }
                { var tip=Boom(0,reach);shell.Box(tip+Up*1.2f,lot.Face,Vector3.one*.7f);shell.Coat(0xFF2B24,Light); }
                lamps.Street(At(0,beam-1.6f,z-13),lot.Front.y,CityLamps.Neutral,2600,110);
                if(!raised) lamps.Street(At(0,beam-1.6f,z+26),lot.Front.y+20,CityLamps.Neutral,1300,96);
            }

            // A container ship beside the quay. X runs along the hull, and zero height is the water.
            public void BoxShip(float length,bool left)
            {
                const float beam=33,deck=14.5f,band=1.6f;
                int hull=left?0x24405E:0x7A2A24,way=left?-1:1;
                float bow=length*.5f*way;
                // Half the width of the hull at a place between stern (0) and bow (1).
                float Half(float u,float up)=>beam*.5f*(u>.80f?Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow((u-.80f)/(.20f+.035f*up),2))):u<.06f?Mathf.Lerp(.84f,1,u/.06f):1);
                float X(float u)=>(u-.5f)*length*way;
                const int parts=22;
                for(int i=0;i<parts;i++)
                {
                    float u=i/(float)parts,v=(i+1f)/parts;
                    if(i>=16) { u=.80f+(i-17)*.04f;v=u+.04f; }
                    u=Mathf.Clamp01(u);v=Mathf.Clamp01(v);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Vector3 P(float at,float y)=>At(X(at)+way*(at>.985f?y*.30f:0),y,s*Half(at,y/deck));
                        shell.Quad(P(u,-1.5f),P(u,band),P(v,band),P(v,-1.5f),true);
                        shell.Coat(0x6E1F1A,Alloy);
                        shell.Quad(P(u,band),P(u,deck),P(v,deck),P(v,band),true);
                        shell.Coat(hull,Alloy);
                        shell.Quad(P(u,deck),P(u,deck+1.1f),P(v,deck+1.1f),P(v,deck),true);
                        shell.Coat(0xC9CEC8,Alloy);
                    }
                    shell.Quad(At(X(u),deck,-Half(u,1)),At(X(u),deck,Half(u,1)),At(X(v),deck,Half(v,1)),At(X(v),deck,-Half(v,1)),true);
                    shell.Coat(0x5A3A30,Cement);
                }
                shell.Quad(At(X(0),-1.5f,-Half(0,0)),At(X(0),deck,-Half(0,1)),At(X(0),deck,Half(0,1)),At(X(0),-1.5f,Half(0,0)),true);
                shell.Coat(hull,Alloy);
                // Its name on both sides of the bow and in the middle of the hull.
                for(int s=-1;s<=1;s+=2)
                    Lettering(At(X(.42f),8.4f,s*(beam*.5f+.06f)),lot.Face*s,length*.34f,5.6f,left?"TIDEMARK":"YORUMI",Painted,hull,false);
                // Boxes on deck, with the bridge a quarter of the way from the stern.
                float house=X(.24f);
                const float pitch=CaseLong+.42f;
                int fore=Mathf.FloorToInt((length*.60f)/pitch),aft=Mathf.FloorToInt(length*.13f/pitch);
                Stack(X(.545f),deck+1.2f,beam*.5f-.5f,fore,11,6,seed+3);
                if(aft>0) Stack(X(.115f),deck+1.2f,beam*.5f-.5f,aft,11,4,seed+5);
                Volume(house,deck,13,11,27,26,0xD6D9D4,Homes,4,9,seed);
                Box(0xD6D9D4,Alloy,house,deck+28.4f,0,9,3,33.4f);
                for(int s=-1;s<=1;s+=2)
                {
                    Panel(shell,At(house+s*4.52f,deck+28.7f,0),lot.Across*s,31,1.5f,0xFFE2B0,Room,7);
                    Panel(shell,At(house,deck+28.7f,s*16.72f),lot.Face*s,8,1.5f,0xFFE2B0,Room,9);
                    Box(s*way>0?0x25E07A:0xFF3A2E,Light,house,deck+30.3f,s*16.2f,.6f,.6f,.6f);
                }
                Bar(house,deck+30,0,house,deck+41,0,.7f,0xC9CEC8);
                Bar(house,deck+37,-4,house,deck+37,4,.4f,0xC9CEC8);
                Box(0xFFF3DC,Light,house,deck+41.4f,0,.7f,.7f,.7f);
                Box(hull,Alloy,house-way*9.5f,deck+17,0,7,34,9);
                Box(0xD9A441,Alloy,house-way*9.5f,deck+30,0,7.2f,3,9.2f);
                Bar(bow-way*8,deck,0,bow-way*8,deck+13,0,.6f,0xC9CEC8);
                Box(0xFFF3DC,Light,bow-way*8,deck+13.4f,0,.6f,.6f,.6f);
                for(int s=-1;s<=1;s+=2)
                {
                    lamps.Glow(At(house+way*9,deck+20,s*15),0xFFE9C8,130,52);
                    lamps.Glow(At(bow-way*30,deck+6,s*13),0xFFE9C8,60,36);
                }
                // The way on board.
                Bar(house+way*14,deck+.4f,-beam*.5f,house+way*26,7,-beam*.5f-3.4f,.9f,0xB9BEBA,.4f);
            }

            // A double-ended ferry with two lit decks. Z runs along its hull.
            public void Ferry(int k)
            {
                const float half=17;
                int hull=k%2==0?0x1F6A4C:0x2A5D86;
                float Wide(float u)=>4.6f*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(u),3.2f)));
                const int parts=12;
                void Ring(float y0,float y1,float scale,int rgb,int finish,float lean=0)
                {
                    for(int i=0;i<parts;i++)
                    {
                        float u=i*2f/parts-1,v=(i+1)*2f/parts-1;
                        for(int s=-1;s<=1;s+=2)
                        {
                            Vector3 a=At(s*Wide(u)*scale,y0,u*half*scale),b=At(s*Wide(v)*scale,y0,v*half*scale);
                            Vector3 c=At(s*(Wide(v)*scale+lean),y1,v*(half*scale+lean)),d=At(s*(Wide(u)*scale+lean),y1,u*(half*scale+lean));
                            if(s>0) shell.Quad(b,c,d,a); else shell.Quad(a,d,c,b);
                            shell.Coat(rgb,finish,(i*3+k)%60);
                        }
                    }
                }
                void Deck(float y,float scale,int rgb)
                {
                    for(int i=0;i<parts;i++)
                    {
                        float u=i*2f/parts-1,v=(i+1)*2f/parts-1;
                        shell.Quad(At(-Wide(u)*scale,y,u*half*scale),At(-Wide(v)*scale,y,v*half*scale),At(Wide(v)*scale,y,v*half*scale),At(Wide(u)*scale,y,u*half*scale),true);
                    }
                    shell.Coat(rgb,Alloy);
                }
                Ring(-.6f,2.1f,1,hull,Alloy,.25f);
                Deck(2.0f,1.01f,0x8A7A62);
                Ring(2.1f,2.9f,.98f,0xE6E1D0,Alloy);
                Ring(2.9f,4.1f,.96f,0xFFDDA6,Room);
                Ring(4.1f,4.6f,1.0f,0xE6E1D0,Alloy);
                Deck(4.6f,1.02f,0x8A7A62);
                Ring(4.6f,5.4f,.86f,0xE6E1D0,Alloy);
                Ring(5.4f,6.6f,.84f,0xFFDDA6,Room);
                Ring(6.6f,6.9f,.92f,hull,Alloy);
                Deck(6.9f,.92f,0xD9D4C4);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(0xE6E1D0,Alloy,0,8,s*9.4f,3,2.2f,2.6f);
                    Panel(shell,At(0,8.2f,s*10.73f),lot.Face*s,2.6f,1,0x39464E,Tinted);
                    Box(0xFFF3DC,Light,0,9.4f,s*9.4f,.3f,.3f,.3f);
                    lamps.Glow(At(0,5.6f,s*7),0xFFDDA6,26,24);
                }
                shell.Limb(At(0,6.9f,0),At(0,10.6f,0),.9f,.8f,8,hull,Alloy,0);
                Box(0xE6E1D0,Alloy,0,9.4f,0,2,.6f,2);
                Lettering(At(4.9f,1.1f,0),lot.Across,9,.9f,"KAIYO",Painted,hull,false);
                Lettering(At(-4.9f,1.1f,0),-lot.Across,9,.9f,"KAIYO",Painted,hull,false);
            }

            // The ferry hall with its clock tower. Four lit dials face the four winds.
            public void FerryPier()
            {
                const int stone=0xCFC6B2,brick=0x8E4A38,copper=0x3E7F70;
                Volume(0,0,4,54,5.2f,17,stone,Side,9,1,3);
                for(int i=0;i<=9;i++) Column(-27+i*6,8.4f,0,5.2f,.62f,stone,Tile);
                for(int i=0;i<9;i++)
                {
                    float x=-24+i*6;
                    if(i==4) continue;
                    Pane(x,2.4f,4.05f,5,4,i%3==0?0xFFD9A0:0xFFE7C4,i%3==0?Dining:Lobby,i);
                    Box(0xFFF0D2,Light,x,4.9f,6.4f,2.6f,.06f,.18f);
                }
                Box(stone,Cement,0,5.4f,6.2f,55,.5f,5.2f);
                Pane(0,6.3f,8.7f,54.6f,1.2f,0xD8D3C6,Rail);
                Volume(0,5.6f,5.2f,50,4.4f,15,stone,Homes,18,1,5);
                Hip(0,10,-2.3f,26.6f,9.4f,4.6f,copper);
                for(int s=-1;s<=1;s+=2)
                {
                    Board(At(s*15,7.9f,5.5f),lot.Face,10,2,.3f,s<0?"FERRY":CitySigns.Port[1],Neon,s<0?0xFFB23A:0x43D9FF,false,false,s<0?0xFFB23A:0x43D9FF);
                    lamps.Glow(At(s*13,3.4f,9.4f),0xFFD9A8,34,30);
                    lamps.Glow(At(s*24,3.4f,9.4f),0xFFD9A8,24,26);
                }
                // The tower stands in front of the middle of the hall.
                const float z=4.4f,r=4.7f;
                Drum(0,0,z,r+.7f,2.2f,8,stone,Cement);
                Drum(0,2.2f,z,r,32,8,brick,Brick);
                foreach(float y in new[]{8f,16f,24f}) Drum(0,y,z,r+.16f,.7f,8,stone,Cement);
                for(int i=0;i<8;i++)
                {
                    float a=i*45*Mathf.Deg2Rad;
                    var way=lot.Across*Mathf.Sin(a)+lot.Face*Mathf.Cos(a);
                    foreach(float y in new[]{12f,20f,28f}) Panel(shell,At(0,y,z)+way*(r*.924f+.03f),way,1.1f,3.2f,0xFFD59A,Room,i);
                }
                Cap(0,34.2f,z,r+1.3f,r+1.3f,.9f,8,.5f,stone,Cement,1,1);
                Drum(0,35.1f,z,r+.5f,9.4f,8,stone,Tile);
                for(int i=0;i<4;i++)
                {
                    float a=i*90*Mathf.Deg2Rad;
                    var way=lot.Across*Mathf.Sin(a)+lot.Face*Mathf.Cos(a);
                    var c=At(0,39.8f,z)+way*((r+.5f)*.924f+.05f);
                    var side=Vector3.Cross(way,Up);
                    Disk(c,way,3.5f,0x33393E,Alloy,16);
                    Disk(c+way*.05f,way,3.2f,0xFFF2D4,Paper,16);
                    for(int h=0;h<12;h++)
                    {
                        float g=h*Mathf.PI/6;
                        var spoke=Up*Mathf.Cos(g)+side*Mathf.Sin(g);
                        Rod(shell,c+spoke*2.5f+way*.09f,c+spoke*2.95f+way*.09f,h%3==0?.24f:.13f,0x23282C);
                    }
                    Rod(shell,c+way*.12f,c+(Up*.35f+side*.94f)*1.7f+way*.12f,.26f,0x23282C);
                    Rod(shell,c+way*.14f,c+(Up*.98f-side*.2f)*2.6f+way*.14f,.17f,0x23282C);
                    lamps.Glow(c+way*3,0xFFE9C0,20,30);
                }
                Cap(0,44.5f,z,r+1.5f,r+1.5f,.7f,8,.5f,stone,Cement,1,1);
                Cap(0,45.2f,z,r+1.1f,1.7f,6.4f,8,.5f,copper,GlazedRoof,6,3);
                Drum(0,51.6f,z,1.5f,2.4f,8,0xFFDFA6,Paper);
                Cap(0,54,z,2,.12f,3.2f,8,.5f,copper,GlazedRoof,3,2);
                Rod(shell,At(0,57,z),At(0,61,z),.12f,0xD9A441);
                lamps.Glow(At(0,52.6f,z),0xFFDFA6,60,60);
                // Up-lighters wash the brickwork.
                for(int s=-1;s<=1;s+=2) lamps.Glow(At(s*7.4f,6.6f,z+6.4f),0xFFC890,46,34);
                // Queue rails, trees and taxis on the forecourt.
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<3;i++) Grow(At(s*(13+i*7),-.2f,17.5f-i*2.2f),Avenue,dice.Between(.8f,1),seed+i+s*7);
                    Vehicle(s*7,20.5f,3,0xC8281E,true,-.25f);
                }
                Vehicle(-14,21,3,0xC8281E,true,-.25f);
                Vending(22,9.4f,2);Vending(23.3f,9.4f,3);
            }
            const int GlazedRoof=52;

            // Industrial floors above a row of loading bays.
            void Godown()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,wall=new[]{0xB4AE9E,0x9FB0A8,0xC2A98C,0x8FA0AC,0xBBB6AE,0xA8947E,0x7F9A92}[seed%7];
                const float floor=4.1f,low=5.4f,dock=-4.9f,front=-2.4f;
                float h=n*floor,top=low+h;
                Level(0,.14f,-1.6f,w,11.6f,0x3A3E42,Cement,true);
                Volume(0,0,dock,w,low,d+dock-.02f,0x6F6D68,Side,3,1,seed);
                Box(0x8C8A84,Cement,0,.56f,dock+.9f,w-.2f,1.1f,1.8f);
                int bays=Mathf.Max(3,Mathf.RoundToInt(w/5.2f));
                float pitch=w/bays;
                int shutter=new[]{0x3E6F86,0x7F8A8C,0x2F6A54,0x8A5A34}[(seed/3)%4];
                for(int i=0;i<bays;i++)
                {
                    float x=((i+.5f)/bays-.5f)*w;
                    bool open=(seed+i*3)%5<2;
                    if(open) Pane(x,1.1f+1.7f,dock+.03f,pitch-1.3f,3.4f,0xFFE3B4,Room,(seed+i)%61);
                    else { Pane(x,1.1f+1.7f,dock+.03f,pitch-1.3f,3.4f,shutter,Shutter); }
                    Box(0xC9A23A,Cement,x-pitch*.5f+.3f,1.9f,dock+.12f,.34f,2.6f,.24f);
                    Box(0x17191C,Timber,x,.7f,dock+1.88f,1.7f,.5f,.16f);
                    if((seed+i*5)%7<3) Vehicle(x,-.2f,2,open?0xD9DCD8:Enamel[(seed+i)%5],false);
                    else if((seed+i)%6==4)
                        for(int j=0;j<3;j++) Box(j%2==0?0xA7743F:0x8A6238,Timber,x-.6f+j*.62f,1.42f+(j==1?.5f:0),dock+.8f,.6f,.6f,.7f,true);
                }
                Box(0x59646B,Alloy,0,low-.35f,-1.5f,w,.22f,6.6f);
                for(int i=0;i<bays;i+=2) Box(0xFFF1D8,Light,((i+.5f)/bays-.5f)*w,low-.50f,-1.4f,2.4f,.06f,.22f);
                for(int i=-1;i<=1;i+=2) lamps.Glow(At(i*w*.26f,low-1.1f,-.8f),0xFFEBCB,22,24);
                // Bands of dark steel windows between concrete sills. A few floors work at night.
                Volume(0,low,front,w,h,d+front-.02f,wall,Side,bays,n,seed,Side,0x6B6A66);
                for(int f=0;f<n;f++)
                {
                    float y=low+f*floor;
                    Pane(0,y+2.5f,front+.05f,w-.5f,2.2f,0x39464E,Tinted);
                    Box(wall,Cement,0,y+.66f,front+.12f,w,1.36f,.30f);
                    bool shift=dice.Chance(.26f);
                    for(int i=0;i<bays;i++)
                    {
                        float x=((i+.5f)/bays-.5f)*w;
                        if(shift?dice.Chance(.8f):dice.Chance(.06f)) Pane(x,y+2.5f,front+.08f,pitch-.7f,2.1f,shift?0xDCE9F2:0xFFDDA8,Room,(seed+f*7+i)%61);
                        if(dice.Chance(.16f)) Box(0xB2AEA2,Alloy,x+pitch*.2f,y+1.62f,front+.5f,1.1f,.7f,.6f,true);
                    }
                }
                for(int i=0;i<=bays;i++) Box(Shade(wall,.92f),Cement,Mathf.Clamp((i/(float)bays-.5f)*w,-w*.5f+.24f,w*.5f-.24f),low+h*.5f,front+.18f,.46f,h,.42f);
                Box(Shade(wall,1.06f),Cement,0,top+.5f,front+.05f,w,1.1f,.34f);
                float e=(seed%2==0?-1:1)*(w*.5f-1.7f);
                Box(0x7C8B94,Alloy,-e,low+h*.5f,front+.72f,1.1f,h-1,.7f);
                int k=seed%6;
                if(k<2)
                {
                    int rgb=k==0?0x43D9FF:0xFFB23A;
                    Board(At(0,top+2.9f,front-1.4f),lot.Face,Mathf.Min(w*.62f,15),3.4f,.4f,CitySigns.Port[k==0?3:0],k==0?Neon:Enamel41,k==0?rgb:0xE0261C,false,true,rgb);
                    for(int i=-1;i<=1;i++) Bar(i*w*.22f,top,front-2.4f,i*w*.22f,top+4.2f,front-1.7f,.16f,Iron);
                    lamps.Glow(At(0,top+2.6f,front+1.6f),rgb,20,30);
                }
                else if(k<5) Board(At(e,low+h*.46f,front+.44f),lot.Face,2.3f,Mathf.Min(h*.62f,13),.24f,k==2?CitySigns.Port[0]:k==3?CitySigns.Port[3]:"NORTH PIER",k==4?Painted:Enamel41,k==2?0x1E5FC4:k==3?0x0F9558:0x205059,true,false);
                Box(0x7C8B94,Alloy,w*.2f,top+1.3f,-d*.6f,3,2.6f,3);
                Volume(-w*.18f,top,-d*.5f,5,3.2f,4.4f,wall,Side,2,1,seed+2);
            }

            // Empty boxes behind a fence, the machine that stacks them and a site office.
            void BoxDepot()
            {
                float w=lot.Width,d=lot.Depth;
                Level(0,.14f,-d*.5f+1.4f,w,d+2.6f,0x3A3E42,Cement,true);
                YardFence(w,2.5f);
                Stack(0,.15f,-d+9.4f,Mathf.Max(1,Mathf.FloorToInt((w-.6f)/(CaseLong+.42f))),3,5,seed);
                // Two cabins, one on the other, with stairs outside.
                float side=seed%2==0?-1:1,x=side*(w*.5f-4.6f);
                for(int i=0;i<2;i++)
                {
                    Box(0xD6D9D4,Alloy,x,1.55f+i*2.8f,-3.2f,7.4f,2.7f,2.6f);
                    for(int j=0;j<2;j++) Pane(x-1.7f+j*3.4f,1.8f+i*2.8f,-1.88f,1.8f,1.2f,(i+j+seed)%3==0?0x39464E:0xFFE7BE,(i+j+seed)%3==0?Tinted:Room,seed%61+i);
                }
                Rod(shell,At(x+side*-3.9f,.2f,-1.5f),At(x+side*-1.2f,3,-1.5f),.16f,Iron);
                Board(At(x,6.3f,-3),lot.Face,5,1.3f,.2f,CitySigns.Port[2],Enamel41,0xE8432A,false,false);
                lamps.Glow(At(x,3.6f,.4f),0xFFEBCB,16,20);
                Reacher(-side*w*.16f,-5.4f);
                PostLamp(-side*(w*.5f-1.2f),1.2f,9);
            }

            // A stacking truck with a long arm.
            void Reacher(float x,float z)
            {
                int rgb=seed%2==0?0xC98A2A:0xB4482E;
                for(int s=-1;s<=1;s+=2) { Tyre(x+s*1.7f,.86f,z+1.8f,.84f,.7f);Tyre(x+s*1.5f,.7f,z-2.6f,.68f,.6f); }
                Box(rgb,Alloy,x,1.5f,z-.4f,2.7f,1.1f,6.2f);
                Box(rgb,Alloy,x,2.2f,z-2.8f,2.5f,1.2f,1.7f);
                Box(0x2A3036,Tinted,x-.8f,2.9f,z-.3f,1.3f,1.7f,1.7f);
                Bar(x+.3f,2.8f,z-2.6f,x+.3f,6.6f,z+3.1f,.7f,rgb,.9f);
                Box(0xC9A23A,Alloy,x+.3f,6.1f,z+3.3f,6.2f,.4f,1.2f);
                Box(0xFFB020,Light,x-.8f,3.85f,z-.3f,.24f,.2f,.24f);
            }

            void PostLamp(float x,float z,float high,int rgb=0xFFC68C)
            {
                Box(0x55646A,Alloy,x,high*.5f,z,.16f,high,.16f);
                Box(0x23282C,Alloy,x,high,z+.5f,.6f,.16f,1.1f);
                Box(rgb,Light,x,high-.10f,z+.55f,.46f,.05f,.86f);
                lamps.Street(At(x,high-.2f,z+.6f),lot.Front.y,rgb.ToString("X6"),230,48);
            }

            void YardFence(float w,float z)
            {
                Box(0x8C8A84,Cement,0,.36f,z,w,.58f,.26f);
                Fence(-w*.5f,z,w*.5f,z,.64f,1.9f,0x5F6E70);
                int posts=Mathf.Max(2,Mathf.RoundToInt(w/4.4f));
                for(int i=0;i<=posts;i++) Box(0x5F6E70,Alloy,Mathf.Clamp((i/(float)posts-.5f)*w,-w*.5f+.06f,w*.5f-.06f),1.65f,z,.09f,2.1f,.09f);
            }

            // Lorries side by side, with a lit board and a booth.
            void LorryPark()
            {
                float w=lot.Width,d=lot.Depth;
                Level(0,.14f,-d*.5f+1.4f,w,d+2.6f,0x3A3E42,Cement,true);
                Box(0x8C857A,Cement,0,1.5f,-d+.2f,w,3,.26f);
                for(int i=0;i<3;i++) Pane((i-1)*w*.3f,1.7f,-d+.36f,w*.27f,2,Lightbox[(seed+i)%5],Poster,seed+i);
                int bays=Mathf.FloorToInt((w-5)/3.7f);
                for(int i=0;i<=bays;i++)
                {
                    float x=-w*.5f+.9f+i*3.7f;
                    Level(x,.155f,-10.5f,.14f,16,0xC9C6BA,Cement,true);
                    if(i<bays && dice.Chance(.78f)) HaulTruck(x+1.85f,-9.4f-dice.Next()*1.6f,false,Enamel[(seed+i*3)%5],dice.Chance(.26f)?-1:seed+i*5);
                }
                float b=w*.5f-1.6f;
                Box(0xD6D9D4,Alloy,b,1.4f,.2f,2,2.6f,2.2f);
                Pane(b,1.8f,1.33f,1.6f,1.1f,0xFFE7BE,Room,seed%61);
                Box(0x55646A,Alloy,b,4.3f,2.2f,.22f,4,.22f);
                Board(At(b,6,2.2f),lot.Across,2,2,.3f,"P",Enamel41,0x1E5FC4,false,true,0xBFE4FF);
                Board(At(b,4.3f,2.2f),lot.Across,2,1,.24f,"24H",Lightbox40,0xD8241B,false,true);
                lamps.Glow(At(b,5,3.6f),0xBFD8FF,9,16);
                PostLamp(-w*.5f+.9f,-1.6f,9.5f);
                PostLamp(w*.12f,-d+1.2f,9.5f);
            }

            // A filling station: a broad lit canopy, two islands of pumps and a shop.
            void FuelStation()
            {
                float w=lot.Width,d=lot.Depth;
                int rgb=seed%2==0?0x0FA08C:0xE8622A;
                Level(0,.14f,-d*.5f+1.8f,w,d+3.4f,0x44494D,Cement,true);
                Volume(0,0,-d+5.6f,w-1,3.9f,5.5f,0xD6D8D4,Side,3,1,seed,Side,0x8A8D8C);
                for(int i=0;i<4;i++) Pane((i-1.5f)*w*.225f,1.6f,-d+5.65f,w*.215f,2.8f,0xF2F7FF,Display,seed%50+i);
                Box(rgb,Enamel41,0,3.5f,-d+5.9f,w-.9f,.8f,.5f);
                float cz=-3.6f,cw=w*.80f;
                Box(0xE4E8E8,Alloy,0,5.7f,cz,cw,.9f,10.6f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(rgb,Light,0,5.7f,cz+s*5.34f,cw+.06f,.42f,.06f);
                    Box(rgb,Light,s*(cw*.5f+.03f),5.7f,cz,.06f,.42f,10.6f);
                    float x=s*cw*.27f;
                    Box(0x9AA0A2,Cement,x,.26f,cz,1.3f,.26f,7);
                    for(int t=-1;t<=1;t+=2)
                    {
                        Column(x,cz+t*2.9f,.3f,5,.42f,0xE4E8E8,Alloy);
                        Box(0xE4E8E8,Alloy,x,1.2f,cz+t*1.2f,.8f,1.7f,.6f);
                        for(int u=-1;u<=1;u+=2) Panel(shell,At(x+u*.41f,1.6f,cz+t*1.2f),lot.Across*u,.5f,.6f,0x8FF0FF,Menu,seed%19);
                        for(int j=0;j<3;j++) Box(0xF6FAFF,Light,x+(j-1)*2.3f,5.22f,cz+t*2.4f,1.2f,.06f,1.2f);
                    }
                    lamps.Street(At(x,5.1f,cz),lot.Front.y,"EEF4FF",150,30);
                }
                Vehicle(cw*.27f+1.9f,cz,0,0x26486E,false);
                if(seed%3!=0) Vehicle(-cw*.27f-1.9f,cz-.4f,seed%2==0?3:1,seed%2==0?0xC8281E:0x1E8A5A,false);
                float p=-w*.5f+1.3f;
                Box(0x55646A,Alloy,p,3.4f,3.4f,.3f,6.8f,.3f);
                Board(At(p,6.2f,3.4f),lot.Across,2,1.6f,.36f,"24H",Enamel41,rgb,false,true,rgb);
                for(int i=0;i<3;i++) Board(At(p,4.7f-i*.95f,3.4f),lot.Across,2,.8f,.3f,(182+seed%9*3+i*11).ToString(),Dots,i==0?0xFFB23A:0x3DF08C,false,true);
                Vending(w*.5f-1.4f,-d+6.6f,seed);
            }

            // The fence of the terminal, with the first boxes behind it.
            void BoxYard()
            {
                float w=lot.Width,d=lot.Depth;
                Level(0,.13f,-d*.5f+1.4f,w,d+2.8f,0x3A3E42,Cement,true);
                YardFence(w,2.6f);
                int bays=Mathf.FloorToInt((w-.3f)/(CaseLong+.42f));
                if(bays>0) Stack(0,.14f,-d+11.4f,bays,4,4,seed);
                int k=seed%5;
                if(k==0 && w>20)
                {
                    // A gate: two booths under a roof with lit lane signs.
                    Box(0x59646B,Alloy,0,5.4f,-2.2f,15,.5f,4.4f);
                    Box(0xF1F6FF,Light,0,5.1f,-2.2f,13.4f,.06f,.3f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Column(s*7,-2.2f,.1f,5.2f,.4f,0x59646B,Alloy);
                        Box(0xD6D9D4,Alloy,s*2.2f,1.45f,-2.2f,1.5f,2.6f,2.4f);
                        Pane(s*2.2f,1.8f,-.98f,1.2f,1.1f,0xFFE7BE,Room,seed%61+s);
                        Board(At(s*4.8f,5.9f,.1f),lot.Face,2.2f,1.0f,.2f,s<0?"OPEN":CitySigns.Port[2],Dots,s<0?0x3DF08C:0xFFB23A,false,false);
                        Bar(s*3.2f,1.15f,-.6f,s*6.8f,1.2f,-.6f,.12f,0xD8D4C8);
                    }
                    lamps.Street(At(0,5,-1.6f),lot.Front.y,"F2F4FF",190,34);
                }
                else if(k<3 && w>18) HaulTruck(0,-3.4f,true,Enamel[(seed/3)%5],seed+3);
                else if(k==3) { for(int i=0;i<4;i++) Blob(At((i-1.5f)*w*.23f,.62f,1.2f),.9f,.8f,i); }
                if(seed%2==0) PostLamp((seed%4==0?-1:1)*(w*.5f-1),-1.4f,10);
            }
        }
    }
}
