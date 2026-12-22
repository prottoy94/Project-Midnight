using UnityEngine;

namespace Midnight
{
    // Chinatown: four gates, tea houses, association halls, painted shops, open
    // markets and walled gardens. All shapes are original. The words on the signs
    // are everyday trades and good wishes, never the name of a real business.
    internal sealed partial class QuayStreets
    {
        // Street lamps with a red post, a gold dragon on the arm and a hanging lantern.
        void DragonLamp(Vector3 p,Vector3 inward,Vector3 f)
        {
            const string red="9E2418",gold="D9A441";
            Solid("8B857A",p+Up*.35f,f,.62f,.7f,.62f,18);
            Solid(gold,p+Up*.78f,f,.42f,.16f,.42f);
            Solid(red,p+Up*3.6f,f,.24f,5.6f,.24f);
            Solid(gold,p+Up*5.1f,f,.32f,.10f,.32f);
            var pole=p+Up*6.6f;
            Solid(red,pole-Up*.1f+inward*1.25f,f,.14f,.14f,2.7f);
            Tier(pole+Up*.02f,f,.36f,.06f,.5f,4,"2F6B5E");
            // The body follows an S along the arm and lifts its head at the end.
            Vector3 Body(float t)=>pole+inward*(.15f+2.55f*t)+Up*(.22f+.17f*Mathf.Sin(t*11)+.22f*t*t);
            for(int i=0;i<9;i++) Beam(Body(i/9f),Body((i+1)/9f),Mathf.Lerp(.08f,.19f,i/8f),gold);
            Solid(gold,Body(1)+inward*.12f+Up*.05f,f,.21f,.21f,.34f);
            var head=pole+inward*2.5f;
            Solid("2B2A2C",head-Up*.22f,f,.05f,.3f,.05f);
            Tier(head-Up*.42f,f,.52f,.12f,.22f,6,"2F6B5E");
            Solid("FFC98E",head-Up*.72f,f,.50f,.54f,.50f,LampHead);
            Solid(gold,head-Up*1.03f,f,.34f,.08f,.34f);
            Lamps.Street(head-Up*.5f,p.y,CityLamps.Warm,105,44);
        }

        void ScenicHall(CitySite site)
        {
            var b=new MarketBuilder(Lamps);
            if(site.Name=="Temple") b.Temple(site); else b.LanternHall(site);
            var parent=new GameObject("Hall / "+site.Name).transform;
            parent.SetParent(streets,false);
            var detail=new GameObject("Hall / small fittings").transform;
            detail.SetParent(parent,false);
            fine.Add(detail.gameObject);
            var finish=Kit.Tint("FFFFFF",24);
            b.shell.Build(parent,finish,world);
            b.trim.Build(detail,finish,world,false,SmallLayer);
        }

        sealed partial class MarketBuilder
        {
            public const int Beam49=49;
            const int Rubble47=47,Glazed=52,Gilded=53,Scales=54;
            const int RedPost=0xA92A1C,Gold=0xD9A441,Stone=0xA39D90;
            static readonly int[] Roofs={0x2F7A5C,0xC58A2A,0x2C5F86,0x3B6A66};
            static readonly int[] Paints={0xB5382A,0xE0B24A,0x2F7F78,0xD98C5E,0x4E8F5F,0xCFC09A,0x3F6E9A,0xC9707A};

            bool China(string name)
            {
                if(name=="4L") return (lot.Front-CityRoads.Node('4')).sqrMagnitude<760*760;
                return name=="13" || name=="12" || name=="14" || name=="M1" || name=="23" || name=="34" || name=="25" ||
                    name=="@1" || name=="@2" || name=="@3" || name=="@4";
            }

            // ----- Shapes -----

            // One slope of a curved tile roof with lifted corners. A negative run
            // faces away from the street.
            void Sweep(float x,float y,float z,float half,float run,float rise,int tile)
            {
                float draw=Mathf.Abs(run)*.46f;
                Vector3 Edge(float u,float t)
                {
                    float tip=u*u*u*u*u*u;
                    return At(x+u*(half-t*draw),y+rise*(.25f*t+.75f*t*t+.62f*tip*(1-t)),z+run*(1-t));
                }
                int count=Mathf.Clamp(Mathf.CeilToInt(half*1.1f),4,24);
                int ribs=Mathf.Max(1,Mathf.RoundToInt(2*half/count*2.6f));
                for(int i=0;i<count;i++)
                {
                    float u=2f*i/count-1,v=2f*(i+1)/count-1;
                    for(int band=0;band<3;band++)
                    {
                        float t=band/3f,h=(band+1)/3f;
                        shell.Quad(Edge(u,t),Edge(u,h),Edge(v,h),Edge(v,t),true);
                        shell.Coat(tile,Glazed,ribs);
                    }
                    var a=Edge(u,0);var b=Edge(v,0);
                    var drop=Up*Mathf.Min(.30f,.1f+.05f*Mathf.Abs(run));
                    shell.Quad(a,b,b-drop,a-drop,true);
                    shell.Coat(0x8E2A1C,Timber);
                    shell.Quad(a-drop,b-drop,b-drop*1.22f,a-drop*1.22f,true);
                    shell.Coat(0xFFB24E,Light);
                }
            }

            // Both slopes, the hipped ends, a ridge and its upturned tips.
            void Hip(float x,float y,float z,float half,float run,float rise,int tile)
            {
                Sweep(x,y,z,half,run,rise,tile);
                Sweep(x,y,z,half,-run,rise,tile);
                float draw=run*.46f;
                Vector3 End(float s,float t,float way)=>At(x+s*(half-t*draw),y+rise*(.25f*t+.75f*t*t+.62f*(1-t)),z+way*run*(1-t));
                for(int s=-1;s<=1;s+=2)
                    for(int band=0;band<3;band++)
                    {
                        float t=band/3f,h=(band+1)/3f;
                        shell.Quad(End(s,t,1),End(s,h,1),End(s,h,-1),End(s,t,-1),true);
                        shell.Coat(tile,Glazed,Mathf.Max(1,Mathf.RoundToInt(run*2*2.6f)));
                    }
                float ridge=half-draw;
                Box(tile,Glazed,x,y+rise+.10f,z,ridge*2,.42f,.36f);
                Box(Gold,Alloy,x,y+rise+.34f,z,ridge*2,.07f,.16f);
                for(int s=-1;s<=1;s+=2)
                {
                    var a=At(x+s*(ridge-.2f),y+rise+.16f,z);
                    var b=At(x+s*(ridge+rise*.10f+.12f),y+rise+.42f+rise*.10f,z);
                    var c=At(x+s*(ridge+rise*.13f+.14f),y+rise+.86f+rise*.24f,z);
                    Rod(shell,a,b,.34f,tile,Glazed);
                    Rod(shell,b,c,.24f,Gold);
                }
            }

            // A curved roof over a square or many-sided room.
            void Cap(float x,float y,float z,float half,float top,float rise,int sides,float turn,int tile,int finish,int across,int bands)
            {
                var c=At(x,y,z);
                Vector3 Corner(int i)
                {
                    float a=(i+.5f)*Mathf.PI*2/sides+turn;
                    return lot.Across*Mathf.Sin(a)+lot.Face*Mathf.Cos(a);
                }
                bool curved=bands>1;
                for(int i=0;i<sides;i++)
                {
                    Vector3 p=Corner(i),q=Corner(i+1);
                    Vector3 Edge(float u,float t)
                    {
                        float e=2*u-1,tip=e*e*e*e*e*e;
                        float r=Mathf.Lerp(half,top,t);
                        float h=rise*(curved?.3f*t+.7f*t*t:t)+(curved?half*.13f*tip*(1-t)*(1-t):0);
                        return c+Vector3.Lerp(p,q,u)*r+Up*h;
                    }
                    int ribs=Mathf.Max(1,Mathf.RoundToInt(half*2*Mathf.Sin(Mathf.PI/sides)/across*2.6f));
                    for(int k=0;k<across;k++)
                    {
                        float u=k/(float)across,v=(k+1)/(float)across;
                        for(int band=0;band<bands;band++)
                        {
                            float t=band/(float)bands,h=(band+1)/(float)bands;
                            shell.Quad(Edge(u,t),Edge(u,h),Edge(v,h),Edge(v,t),curved);
                            shell.Coat(tile,finish,finish==Glazed?ribs:0);
                        }
                        if(finish!=Glazed) continue;
                        var a=Edge(u,0);var b=Edge(v,0);
                        var drop=Up*.24f;
                        shell.Quad(a,b,b-drop,a-drop,true);
                        shell.Coat(0x8E2A1C,Timber);
                        shell.Quad(a-drop,b-drop,b-drop*1.25f,a-drop*1.25f,true);
                        shell.Coat(0xFFB24E,Light);
                    }
                    if(finish==Glazed) Rod(shell,Edge(0,0),Edge(0,.96f),.15f,Gold);
                }
            }

            // Upright walls of a many-sided room, turned like Cap.
            void Drum(float x,float y,float z,float r,float h,int sides,int rgb,int finish,int bays=1,int floors=0,int id=0)
            {
                var c=At(x,y,z);
                Vector3 Corner(int i)
                {
                    float a=(i+.5f)*Mathf.PI*2/sides;
                    return lot.Across*Mathf.Sin(a)+lot.Face*Mathf.Cos(a);
                }
                for(int i=0;i<sides;i++)
                {
                    Vector3 p=c+Corner(i)*r,q=c+Corner(i+1)*r;
                    // Left to right as seen from outside, like Elevation.
                    shell.Quad(p,p+Up*h,q+Up*h,q);
                    if(floors>0) shell.Coat(rgb,finish,((id+i*3)&31)+32*bays,floors);
                    else shell.Coat(rgb,finish,bays);
                }
            }

            void Ball(Vector3 c,Vector3 r,int rgb,int finish,int columns,int rows)
            {
                Vector3 P(float g,float e)=>c+lot.Across*(Mathf.Cos(e)*Mathf.Cos(g)*r.x)+Up*(Mathf.Sin(e)*r.y)+lot.Face*(Mathf.Cos(e)*Mathf.Sin(g)*r.z);
                for(int i=0;i<columns;i++)
                {
                    float a=i*Mathf.PI*2/columns,b=(i+1)*Mathf.PI*2/columns;
                    for(int j=0;j<rows;j++)
                    {
                        float u=j*Mathf.PI/rows-Mathf.PI*.5f,v=u+Mathf.PI/rows;
                        shell.Quad(P(a,u),P(a,v),P(b,v),P(b,u),true);
                    }
                }
                shell.Coat(rgb,finish);
            }

            // A round paper lantern. Light enough to hang by the hundred.
            void Globe(Vector3 c,float r,int rgb)
            {
                Vector3 P(int i,float e)
                {
                    float g=i*Mathf.PI*2/7;
                    return c+new Vector3(Mathf.Cos(e)*Mathf.Cos(g)*r,Mathf.Sin(e)*r*.86f,Mathf.Cos(e)*Mathf.Sin(g)*r);
                }
                for(int i=0;i<7;i++)
                    for(int j=0;j<3;j++)
                    {
                        float u=-1.2f+j*.8f,v=u+.8f;
                        shell.Quad(P(i,u),P(i,v),P(i+1,v),P(i+1,u));
                    }
                shell.Coat(rgb,Paper);
                shell.Box(c+Vector3.up*(r*.88f),lot.Face,new Vector3(r*.62f,r*.20f,r*.62f));
                shell.Coat(Gold,Alloy);
                trim.Box(c-Vector3.up*(r*1.25f),lot.Face,new Vector3(r*.16f,r*.8f,r*.16f));
                trim.Coat(0xE0452C,Timber);
            }

            void Lanterns(float y,float z,float w,int count,float r,int rgb=0xFF4A26)
            {
                for(int i=0;i<count;i++) Globe(At(count<2?0:(i/(count-1f)-.5f)*w,y,z),r,i%4==3?0xFFB347:rgb);
            }

            // A line of painted timber across the front.
            void BeamBand(float x,float y,float z,float w,float h,int repeat)
            {
                Box(0x8E2A1C,Timber,x,y,z-.12f,w,h,.22f);
                Pane(x,y,z,w-.04f,h-.04f,0xFFFFFF,Beam49,Mathf.Max(1,repeat));
            }

            // Lattice windows glowing between red posts.
            void Screens(float x,float y,float z,float w,float h,int bays,int rows,int id)
                =>Elevation(At(x,y,z),lot.Face,w,h,0xFFC47E,Paperwall,Mathf.Clamp(bays,1,31),rows,id);

            // ----- Buildings -----

            // Open galleries, one above another, each under its own eave.
            void TeaRooms()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,tile=Roofs[seed%4],wall=seed%3==0?0xE2D2AE:seed%3==1?0xB65A40:0xCDB88C;
                const float low=4.5f,up=3.35f;
                float top=low+n*up;
                Volume(0,0,-.1f,w,top,d-.2f,wall,Side,3,n+1,seed);
                int bays=Mathf.Max(3,Mathf.RoundToInt(w/3.7f));
                float pitch=(w-.5f)/bays;
                for(int i=0;i<bays;i++)
                {
                    float x=(i-(bays-1)*.5f)*pitch;
                    if((i+seed)%bays==bays/2 || bays==4 && i==1) Pane(x,1.72f,.02f,pitch-.42f,3.2f,0xFFBE78,Dining,(seed+i)%97);
                    else
                    {
                        Box(RedPost,Timber,x,.45f,.02f,pitch-.3f,.9f,.16f);
                        Screens(x,2.18f,.03f,pitch-.42f,2.5f,Mathf.RoundToInt(pitch*1.5f),4,seed+i);
                    }
                }
                for(int i=0;i<=bays;i++)
                {
                    float x=(i/(float)bays-.5f)*(w-.42f);
                    Box(Stone,Cement,x,.2f,1.9f,.56f,.4f,.56f);
                    Box(RedPost,Timber,x,low*.5f,1.9f,.36f,low,.36f);
                }
                BeamBand(0,low-.46f,2.1f,w-.04f,.66f,Mathf.RoundToInt(w/2));
                Level(0,low-.12f,1,w-.1f,2.1f,0x7A2A1E,Timber,false);
                Sweep(0,low-.1f,1.5f,w*.5f,2.1f,.98f,tile);
                Lanterns(low-1.35f,2.7f,w-2.4f,bays+1,.30f);
                for(int s=-1;s<=1;s+=2) lamps.Glow(At(s*w*.25f,low-1.5f,2.9f),0xFF9C58,9,16);
                for(int f=0;f<n;f++)
                {
                    float y=low+f*up+.52f;
                    Box(0x7A2A1E,Timber,0,y,1,w-.24f,.18f,1.9f);
                    Screens(0,y+1.42f,.03f,w-.4f,2.3f,Mathf.RoundToInt(w*1.05f),4,seed+f*3+7);
                    Pane(0,y+.55f,1.86f,w-.36f,.88f,seed%2==0?0xC8963C:RedPost,Rail);
                    Box(seed%2==0?Gold:RedPost,Timber,0,y+1.02f,1.86f,w-.3f,.10f,.13f);
                    for(int i=0;i<=bays;i++)
                        Box(RedPost,Timber,(i/(float)bays-.5f)*(w-.5f),y+up*.5f-.3f,1.84f,.22f,up-.6f,.22f);
                    BeamBand(0,y+up-.92f,1.98f,w-.3f,.42f,Mathf.RoundToInt(w/1.7f));
                    if(f<n-1) Sweep(0,y+up-.72f,1.4f,w*.5f,1.5f,.62f,tile);
                }
                float zc=-d*.42f;
                Hip(0,top+.28f,zc,w*.5f,d*.42f+2.15f,2.9f+w*.05f,tile);
                // The name of the house on a gilded board.
                Board(At(0,low+1.42f,2.16f),lot.Face,Mathf.Min(w*.42f,4.6f),1.24f,.16f,Trade(3,seed*3+2),Gilded,0x6A160E,false,false);
                if(seed%2==0) Blade(w*.5f-.36f,2.6f,low+1.9f,.86f,2.7f,3,seed+1);
            }

            // The meeting house of an association: brick, stone and a tiled crown.
            void GuildHall()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,tile=Roofs[(seed+1)%4],wall=seed%4==0?0xE3D6B4:seed%4==1?0xA6483A:seed%4==2?0x6F9A86:0xD8B06A;
                float h=n*Rise,top=Shop+h;
                Volume(0,0,-.02f,w,Shop,d-.04f,0x77726B,Side,3,1,seed);
                Shops(w-.3f,Shop-.2f,3);
                const float front=.7f;
                Volume(0,Shop,front,w,h,d+front-.1f,wall,Paperless,3,n,seed);
                int posts=3;
                for(int f=0;f<n;f++)
                {
                    float y=Shop+f*Rise;
                    Box(0xD8D0BC,Cement,0,y+.06f,2,w,.26f,2.66f);
                    // Green glazed balusters below a stone rail.
                    Pane(0,y+.62f,3.2f,w-.2f,.92f,0x3F8F72,Rail);
                    Box(0xD8D0BC,Cement,0,y+1.12f,3.2f,w,.12f,.26f);
                    Screens(0,y+1.5f,front+.03f,w-1,2.2f,Mathf.RoundToInt(w*.9f),3,seed+f*5);
                    if(f%2==0) Lanterns(y+2.35f,2.7f,w-2.6f,3,.27f);
                }
                for(int i=0;i<=posts;i++)
                {
                    float x=(i/(float)posts-.5f)*(w-.44f);
                    Box(seed%4==1?0xD8D0BC:RedPost,Tile,x,top*.5f,3.12f,.40f,top,.40f);
                    Box(Gold,Alloy,x,Shop-.2f,3.13f,.50f,.16f,.50f);
                }
                BeamBand(0,top-.34f,3.36f,w-.1f,.60f,Mathf.RoundToInt(w/1.8f));
                Sweep(0,top+.05f,1.5f,w*.5f,2.5f,1.05f,tile);
                Box(wall,Tile,0,top+1.2f,front-.5f,w-.1f,1.5f,.5f);
                // A gilded board under a small roof of its own.
                Board(At(0,top+2.05f,front+.05f),lot.Face,w*.62f,1.5f,.3f,seed%3==0?"會館":Trade(3,seed),Gilded,0x6A160E,false,false);
                Hip(0,top+2.95f,front-.6f,w*.42f,1.5f,1.15f,tile);
                for(int s=-1;s<=1;s+=2)
                {
                    Rod(shell,At(s*w*.44f,top+1.8f,front-.4f),At(s*w*.44f,top+6.2f,front-.4f),.09f,Iron);
                    Box(s<0?0xC4302A:0xE2B23C,Awning,s*(w*.44f-.55f),top+5.5f,front-.4f,1,.7f,.03f);
                }
                Level(0,top+.02f,-d*.5f,w-.2f,d-.4f,0x6B6A66,Cement,true);
                lamps.Glow(At(0,top+1.2f,3.6f),0xFFC27A,9,16);
                Blade((seed%2==0?-1:1)*(w*.5f-.32f),3.66f,Shop+2.1f,.8f,3,3,seed+2);
            }

            const int Paperless=33;

            // Narrow painted shops with an iron balcony on every floor.
            void Shoprow()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,wall=Paints[seed%8],second=Paints[(seed/3+3)%8];
                float h=n*Rise,top=Shop+h;
                Volume(0,0,-.02f,w,Shop,d-.04f,0x77726B,Side,2,1,seed);
                Shops(w-.2f,Shop,3);
                const float front=.9f;
                Volume(0,Shop,front,w,h,d+front-.1f,wall,seed%3==0?Block:Homes,Mathf.Max(2,Mathf.RoundToInt(w/2.5f)),n,seed);
                Level(0,Shop+.01f,.5f,w,1,0xA9A294,Cement,false);
                Canopy(0,w-.3f,Shop-.18f,front,2.2f,seed%4==0?0x2E7A5E:seed%4==1?0xB8402E:seed%4==2?0xD29A2E:0x35588C,Mathf.RoundToInt(w*1.1f));
                bool stairs=seed%3==1;
                for(int f=0;f<n;f++)
                {
                    float y=Shop+f*Rise;
                    Box(0x39424A,Alloy,0,y+.12f,front+.6f,w-.3f,.10f,1.16f);
                    Pane(0,y+.68f,front+1.16f,w-.3f,1.02f,seed%2==0?0x2F6F5E:0x39424A,Rail);
                    for(int s=-1;s<=1;s+=2) Panel(shell,At(s*(w*.5f-.16f),y+.68f,front+.6f),lot.Across*s,1.1f,1.02f,0x39424A,Rail);
                    if(stairs && f<n-1)
                    {
                        float way=f%2==0?1:-1;
                        Rod(shell,At(-way*w*.24f,y+.2f,front+.8f),At(way*w*.24f,y+Rise+.1f,front+.8f),.12f,0x39424A);
                        Rod(shell,At(-way*w*.24f,y+.9f,front+1),At(way*w*.24f,y+Rise+.8f,front+1),.05f,0x39424A);
                    }
                    // Washing, plants and lanterns on the balconies.
                    int k=seed+f*5;
                    if(k%4==1) for(int i=0;i<4;i++) Pane((i-1.5f)*w*.13f,y+1.75f,front+1,w*.09f,.8f,Paints[(k+i)%8],Net);
                    if(k%4==2) for(int i=0;i<3;i++) Crown(At((i-1)*w*.24f,y+1.02f,front+.9f),.34f,.8f,i,0x5E8A3C,5,3);
                    if(k%4==0) Lanterns(y+2.3f,front+1,w-2.2f,3,.24f);
                }
                Box(second,Tile,0,top+.55f,front-.18f,w,1.1f,.36f);
                Box(0xD8D0BC,Cement,0,top+1.14f,front-.12f,w,.14f,.52f);
                if(seed%2==0) Sweep(0,top+1.05f,front-.4f,w*.5f,1.7f,.8f,Roofs[seed/2%4]);
                else Board(At(0,top+1.75f,front-.1f),lot.Face,w*.8f,1.15f,.24f,Trade(3,seed+4),seed%4==1?Gilded:Neon,seed%4==1?0x6A160E:Tubes[seed%8],false,false);
                RoofClutter(top,w,d,seed%4==0);
                float edge=w*.5f-.34f;
                Blade(-edge,front+1.72f,Shop+1.6f+seed%3*.5f,.92f,2.9f,3,seed);
                if(n>2) Blade(edge,front+1.66f,Shop+4.9f,.86f,3.6f,3,seed+5);
                Lanterns(Shop-1.2f,front+2.05f,w-1.6f,3,.26f);
                lamps.Glow(At(0,Shop+1.2f,front+2.5f),0xFFA868,7,14);
                // Crates and baskets outside the shop.
                for(int i=0;i<4;i++)
                {
                    float x=(i-1.5f)*w*.22f;
                    if((seed+i)%3==0) continue;
                    Box(0x8A5A36,Timber,x,.62f,1.5f,w*.18f,.34f,.8f);
                    Box((seed+i)%4==0?0xE08A2A:(seed+i)%4==1?0x5F9A3C:(seed+i)%4==2?0xC23A2C:0xE6CF8A,Paper0,x,.86f,1.5f,w*.16f,.16f,.7f);
                }
            }
            const int Paper0=Tile;

            // A street market. Two rows of stalls under striped canvas.
            void MarketStalls()
            {
                float w=lot.Width,d=lot.Depth;
                Level(0,.14f,-d*.5f+2,w,d+4,0x54585C,Ground,true);
                Box(0x9A6A52,Brick,0,3.2f,-d+.2f,w,6.4f,.3f);
                Pane(0,2.9f,-d+.38f,w*.6f,3.6f,Lightbox[seed%5],Poster,seed);
                Board(At(0,5.8f,-d+.5f),lot.Face,w*.62f,1.5f,.24f,Trade(3,seed),Neon,Tubes[(seed+1)%8],false,false,Tubes[(seed+1)%8]);
                lamps.Glow(At(0,4.6f,-d+2.6f),0xFFB070,14,20);
                int across=Mathf.RoundToInt(w/3.5f);
                float pitch=w/across;
                int[] goods={0xE8842A,0x6FA03C,0xC9352A,0xE9D08E,0xD8672C,0x9A4F8A,0xE7E0CE,0x3F7F5C};
                for(int row=0;row<2;row++)
                    for(int i=0;i<across;i++)
                    {
                        float x=(i-(across-1)*.5f)*pitch,z=row==0?2.1f:-4.4f;
                        int k=seed+i*3+row*7;
                        int cloth=k%4==0?0xC23A28:k%4==1?0x2F7A5C:k%4==2?0xD29A2E:0x3B649A;
                        Slope(x,2.75f,z-1.5f,pitch*.48f,2.9f,-.55f,cloth,Awning,6);
                        Pane(x,2.62f,z+1.4f,pitch*.96f,.30f,cloth,Awning,6);
                        for(int s=-1;s<=1;s+=2)
                        {
                            Rod(shell,At(x+s*pitch*.45f,0,z+1.35f),At(x+s*pitch*.45f,2.8f,z+1.35f),.07f,0x8A8F92);
                            Rod(shell,At(x+s*pitch*.45f,0,z-1.4f),At(x+s*pitch*.45f,3.3f,z-1.4f),.07f,0x8A8F92);
                        }
                        Box(0x7A5236,Timber,x,.55f,z,pitch*.86f,.95f,1.5f);
                        // Trays of fruit, greens and dried goods on a sloping top.
                        for(int t=0;t<3;t++)
                            for(int r=0;r<2;r++)
                                Box(goods[(k+t*3+r*5)%8],Tile,x+(t-1)*pitch*.27f,1.10f+r*.16f,z+.36f-r*.62f,pitch*.24f,.18f,.54f);
                        Box(0xFFF0D0,Light,x-pitch*.2f,2.42f,z+.3f,.16f,.2f,.16f);
                        Box(0xFFF0D0,Light,x+pitch*.2f,2.42f,z+.3f,.16f,.2f,.16f);
                        if(i%2==row) lamps.Glow(At(x,2.2f,z+.8f),0xFFD49A,10,15);
                        if(k%2==0) Board(At(x,3.25f,z-1.2f),lot.Face,pitch*.8f,.72f,.12f,Trade(3,k),k%4==0?Enamel41:Lightbox40,Ink4(k%4==0?Enamel41:Lightbox40,k),false,false);
                    }
                for(int s=-1;s<=1;s+=2) Lanterns(3.9f,s*2.4f-1.4f,w-1.2f,across*2,.24f);
            }

            // A round gate in a white wall, with a garden behind.
            void MoonGarden()
            {
                float w=lot.Width,d=lot.Depth;
                const float h=3.7f,r=1.72f,cy=1.92f,panel=2.35f;
                const int white=0xE6E1D3;
                Level(0,.13f,-d*.5f,w-.1f,d-.1f,0x4E7D3E,Leaves,true);
                float side=(w-panel*2)*.5f;
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*(panel+side*.5f);
                    Box(white,Cement,x,h*.5f,0,side,h,.36f);
                    // Fan-shaped and square lattice windows.
                    Box(0x4A4F50,Cement,x,2.05f,0,1.7f,1.5f,.46f);
                    Screens(x,2.05f,.24f,1.44f,1.24f,5,4,seed+s+2);
                }
                Vector3 Ring(float a,float radius,float z)=>At(Mathf.Cos(a)*radius,cy+Mathf.Sin(a)*radius,z);
                Vector3 Frame(float a,float z)
                {
                    float c=Mathf.Cos(a),e=Mathf.Sin(a);
                    float t=Mathf.Min(Mathf.Abs(c)<.001f?99:panel/Mathf.Abs(c),Mathf.Abs(e)<.001f?99:(e>0?h-cy:cy)/Mathf.Abs(e));
                    return At(c*t,cy+e*t,z);
                }
                const int steps=28;
                for(int i=0;i<steps;i++)
                {
                    float a=i*Mathf.PI*2/steps,b=(i+1)*Mathf.PI*2/steps;
                    for(int s=-1;s<=1;s+=2) shell.Quad(Ring(a,r,s*.18f),Frame(a,s*.18f),Frame(b,s*.18f),Ring(b,r,s*.18f),true);
                    shell.Coat(white,Cement);
                    shell.Quad(Ring(a,r,-.3f),Ring(a,r,.3f),Ring(b,r,.3f),Ring(b,r,-.3f),true);
                    for(int s=-1;s<=1;s+=2) shell.Quad(Ring(a,r,s*.3f),Ring(a,r+.24f,s*.3f),Ring(b,r+.24f,s*.3f),Ring(b,r,s*.3f),true);
                    shell.Coat(0x6E7478,Cement);
                }
                // The tiled coping rises and falls like a wave.
                int parts=Mathf.RoundToInt(w);
                float Wave(float x)=>h+.10f+.24f*Mathf.Cos(x*Mathf.PI*2/w*2);
                for(int i=0;i<parts;i++)
                {
                    float x0=(i/(float)parts-.5f)*w,x1=((i+1)/(float)parts-.5f)*w;
                    shell.Quad(At(x0,h-.4f,.18f),At(x0,Wave(x0),.18f),At(x1,Wave(x1),.18f),At(x1,h-.4f,.18f),true);
                    shell.Quad(At(x0,h-.4f,-.18f),At(x0,Wave(x0),-.18f),At(x1,Wave(x1),-.18f),At(x1,h-.4f,-.18f),true);
                    shell.Coat(white,Cement);
                    for(int s=-1;s<=1;s+=2)
                    {
                        shell.Quad(At(x0,Wave(x0)+.02f,s*.44f),At(x0,Wave(x0)+.34f,0),At(x1,Wave(x1)+.34f,0),At(x1,Wave(x1)+.02f,s*.44f),true);
                        shell.Coat(0x3E4A50,Glazed,3);
                    }
                }
                Board(At(0,h+.72f,.1f),lot.Face,2.6f,.92f,.14f,seed%2==0?"如意":"平安",Gilded,0x20382E,false,false);
                // Rocks, bamboo, a maple and a pavilion around a path.
                Box(0x9A958A,Rubble47,0,.17f,-d*.35f,1.5f,.12f,d*.62f);
                var home=lot;
                Pavilion(home.Point(-w*.22f,.16f,-d*.62f),home.Face,1.75f);
                lot=home;
                Grove(home.Point(w*.25f,.1f,-d*.42f),.86f,seed,seed%2==0?0xCB4A22:0xEBA4BA);
                Bamboos(home.Point(-w*.33f,.1f,-1.9f),home.Face,seed,false);
                for(int i=0;i<4;i++) Ball(At(w*(.10f+.09f*i),.45f+.12f*(i%2),-2.2f-i*.7f),new Vector3(.55f,.8f-.1f*i,.5f),0x8E9490,Rubble47,6,4);
                for(int s=-1;s<=1;s+=2)
                {
                    Globe(At(s*2.6f,2.95f,.62f),.34f,0xFF4A26);
                    Rod(shell,At(s*2.6f,3.4f,.1f),At(s*2.6f,3.3f,.62f),.05f,Iron);
                }
                lamps.Glow(At(0,2.4f,1.8f),0xFFB070,12,17);
                lamps.Glow(At(w*.12f,2.2f,-d*.4f),0xFFD0A0,20,17);
            }

            // ----- Street pieces -----

            // A cable between two red posts. The lanterns hang clear of every car.
            public void LanternString(Vector3 road,Vector3 side,float half,int k)
            {
                lot=new MarketLot(road,Vector3.Cross(side,Vector3.up),0,0,0,k,"",0);
                const float high=10.3f,dip=8.62f;
                float Height(float x)=>dip+(high-dip)*x*x/(half*half);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Stone,Cement,s*half,.3f,0,.6f,.6f,.6f);
                    Box(RedPost,Timber,s*half,high*.5f+.2f,0,.26f,high,.26f);
                    Box(Gold,Alloy,s*half,high+.42f,0,.36f,.16f,.36f);
                    Ball(At(s*half,high+.68f,0),new Vector3(.17f,.22f,.17f),Gold,Alloy,5,3);
                    Globe(At(s*(half-.62f),4.1f,0),.36f,0xFF4A26);
                    Rod(shell,At(s*half,4.7f,0),At(s*(half-.62f),4.55f,0),.06f,Gold);
                }
                int count=Mathf.RoundToInt(half*2/2.25f);
                for(int i=0;i<count;i++)
                {
                    float a=(i/(float)count-.5f)*2*half,b=((i+1)/(float)count-.5f)*2*half;
                    Rod(shell,At(a,Height(a),0),At(b,Height(b),0),.04f,Ink);
                    if(i==0) continue;
                    bool gold=(i+k)%5==0;
                    Globe(At(a,Height(a)-.46f,0),.40f,gold?0xFFB347:0xFF4524);
                    if(i%4==2) lamps.Glow(At(a,Height(a)-1,0),gold?0xFFB260:0xFF7A46,7.5f,18);
                }
            }

            // Four columns, three openings and stacked roofs over the street.
            public void Gate(CityGate gate)
            {
                lot=new MarketLot(gate.Road,gate.Along,0,0,0,gate.Style*37+5,"",0);
                seed=lot.Seed;
                int tile=new[]{0x1F6F86,0x3A4350,0xB9C2C4,0xC2452A}[gate.Style];
                int plate=new[]{0x123E5E,0x1C2026,0x5C1812,0x6A160E}[gate.Style];
                float inner=gate.Half+1.42f,outer=inner+CityGate.Wing,middle=(inner+outer)*.5f;
                const float clear=CityGate.Clearance,tall=13.1f,small=9.2f;
                for(int s=-1;s<=1;s+=2)
                {
                    Pillar(s*inner,tall,1.06f,1.7f);
                    Pillar(s*outer,small,.84f,1.4f);
                    // Side openings above the pavement.
                    BothBands(s*middle,6.05f,.42f,CityGate.Wing-.8f,.8f,3);
                    Box(RedPost,Timber,s*middle,7.05f,0,CityGate.Wing-.8f,1.1f,.36f);
                    for(int way=-1;way<=1;way+=2)
                        Elevation(At(s*middle,7.05f,way*.2f),lot.Face*way,CityGate.Wing-1.1f,.92f,0xFFC47E,Paperwall,7,2,s+3);
                    BothBands(s*middle,7.95f,.5f,CityGate.Wing,.62f,3);
                    Brackets(s*middle,8.5f,CityGate.Wing+.6f);
                    Hip(s*(middle+.15f),9.1f,0,CityGate.Wing*.5f+1.1f,1.95f,1.5f,tile);
                    Lion(s*(inner+2.8f),2.9f,1);
                    Lion(s*(inner+2.8f),-2.9f,-1);
                    Globe(At(s*(inner-1.7f),6.75f,0),.52f,0xFF4524);
                    lamps.Glow(At(s*inner*.56f,6.2f,3.4f),0xFFC890,34,25);
                    lamps.Glow(At(s*inner*.56f,6.2f,-3.4f),0xFFC890,34,25);
                }
                float span=inner*2-1.06f;
                BothBands(0,clear+.55f,.5f,span,1.1f,Mathf.RoundToInt(span/2.4f));
                // Carved panels on both sides of the name board.
                Box(RedPost,Timber,0,clear+2.3f,0,span,2.4f,.42f);
                for(int way=-1;way<=1;way+=2)
                    for(int i=-3;i<=3;i++)
                    {
                        if(i==0) continue;
                        float x=i*(span/7.2f)+Mathf.Sign(i)*.35f;
                        if(Mathf.Abs(i)==2) Elevation(At(x,clear+2.3f,way*.24f),lot.Face*way,span/7.2f-.5f,1.86f,0xFFC47E,Paperwall,6,3,i+4);
                        else Panel(shell,At(x,clear+2.3f,way*.24f),lot.Face*way,span/7.2f-.5f,1.86f,0xFFFFFF,Beam49,1);
                    }
                Board(At(0,clear+2.32f,0),lot.Face,5.6f,2.5f,.78f,gate.Word,Gilded,plate,false,true);
                for(int e=-1;e<=1;e+=2) Box(Gold,Alloy,0,clear+2.32f+e*1.3f,0,5.9f,.14f,.94f);
                for(int e=-1;e<=1;e+=2) Box(Gold,Alloy,e*2.88f,clear+2.32f,0,.14f,2.7f,.94f);
                BothBands(0,clear+3.95f,.56f,span+1.4f,.84f,Mathf.RoundToInt(span/2.2f));
                Brackets(0,clear+4.62f,span+1.6f);
                Hip(0,clear+5.35f,0,inner+1.7f,2.75f,1.9f,tile);
                // The upper roof stands on short posts.
                float upper=inner*.55f;
                Box(RedPost,Timber,0,clear+7.3f,0,upper*2-1.2f,1.5f,1.1f);
                for(int way=-1;way<=1;way+=2) Panel(shell,At(0,clear+7.5f,way*.57f),lot.Face*way,upper*2-1.6f,.72f,0xFFFFFF,Beam49,Mathf.RoundToInt(upper));
                Brackets(0,clear+8.2f,upper*2);
                Hip(0,clear+8.75f,0,upper+1.1f,2.35f,1.75f,tile);
                // Two golden dragons reach for a glowing pearl.
                Globe(At(0,clear+11.75f,0),.46f,0xFFD070);
                lamps.Glow(At(0,clear+11.9f,2.2f),0xFFC060,12,16);
                for(int s=-1;s<=1;s+=2)
                {
                    int way=s;
                    Serpent(t=>At(way*Mathf.Lerp(upper-.4f,1.05f,t),clear+10.95f+.42f*Mathf.Sin(t*14)+.65f*t,.16f*Mathf.Cos(t*14)),26,.21f,Gold,Alloy);
                }
            }

            void Pillar(float x,float height,float t,float foot)
            {
                Box(Stone,Rubble47,x,.3f,0,foot,1.5f,foot*1.5f);
                Box(0xB8B2A4,Cement,x,1.2f,0,foot*.86f,.3f,foot*1.2f);
                Box(RedPost,Timber,x,height*.5f+.6f,0,t,height-1.2f,t);
                Box(Gold,Alloy,x,1.62f,0,t+.14f,.22f,t+.14f);
                Box(Gold,Alloy,x,height-.7f,0,t+.16f,.2f,t+.16f);
                for(int way=-1;way<=1;way+=2) Panel(shell,At(x,height-1.5f,way*(t*.5f+.012f)),lot.Face*way,t-.08f,1.2f,0xFFFFFF,Beam49,1);
            }

            void BothBands(float x,float y,float half,float w,float h,int repeat)
            {
                Box(0x8E2A1C,Timber,x,y,0,w,h,half*2);
                for(int way=-1;way<=1;way+=2) Panel(shell,At(x,y,way*(half+.012f)),lot.Face*way,w-.04f,h-.06f,0xFFFFFF,Beam49,Mathf.Max(1,repeat));
                Level(x,y-h*.5f-.01f,0,w,half*2,0x7A2A1E,Timber,false);
            }

            // Stepped timber brackets below an eave.
            void Brackets(float x,float y,float w)
            {
                int count=Mathf.Max(3,Mathf.RoundToInt(w/1.35f));
                for(int i=0;i<count;i++)
                {
                    float at=x+((i+.5f)/count-.5f)*w;
                    int rgb=i%2==0?0x2A6F8C:0x2F7F5A;
                    Box(rgb,Timber,at,y,0,.34f,.30f,1.5f);
                    Box(rgb,Timber,at,y+.30f,0,.72f,.26f,2.2f);
                    Box(Gold,Timber,at,y+.48f,0,.5f,.09f,2.6f);
                }
            }

            // A seated guardian lion in weathered stone.
            void Lion(float x,float z,int way)
            {
                var home=lot;
                lot=new MarketLot(home.Point(x,.12f,z),home.Face*way,0,0,0,seed,"",0);
                const int stone=0xB4AE9F;
                Box(Stone,Rubble47,0,.5f,0,1.15f,1,1.7f);
                Box(0xB8B2A4,Cement,0,1.06f,0,1.3f,.16f,1.85f);
                Ball(At(0,1.62f,-.36f),new Vector3(.42f,.50f,.55f),stone,Cement,8,5);
                Ball(At(0,2.02f,.10f),new Vector3(.38f,.62f,.36f),stone,Cement,8,5);
                Ball(At(0,2.72f,.26f),new Vector3(.46f,.44f,.42f),stone,Cement,8,5);
                Box(stone,Cement,0,2.60f,.68f,.44f,.32f,.28f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(stone,Cement,s*.25f,1.48f,.44f,.22f,.86f,.26f);
                    Box(stone,Cement,s*.25f,1.18f,.58f,.28f,.16f,.44f);
                    Ball(At(s*.36f,3.0f,.12f),new Vector3(.15f,.15f,.15f),stone,Cement,5,3);
                    Ball(At(s*.44f,2.62f,.05f),new Vector3(.16f,.22f,.2f),stone,Cement,5,3);
                }
                Ball(At(.27f,1.28f,.80f),new Vector3(.2f,.2f,.2f),stone,Cement,6,4);
                lot=home;
            }

            // A long body along a path, with a horned head at the end.
            void Serpent(System.Func<float,Vector3> path,int count,float radius,int rgb,int finish)
            {
                float Thick(float t)=>radius*(.35f+.65f*Mathf.Sin(Mathf.Clamp01(t*1.15f+.12f)*Mathf.PI*.62f+.35f));
                void Frame(float t,out Vector3 p,out Vector3 r,out Vector3 u)
                {
                    p=path(t);
                    var f=(path(Mathf.Min(1,t+.012f))-path(Mathf.Max(0,t-.012f))).normalized;
                    r=Vector3.Cross(Up,f).normalized;u=Vector3.Cross(f,r);
                }
                for(int i=0;i<count;i++)
                {
                    float a=i/(float)count,b=(i+1)/(float)count;
                    Frame(a,out var p,out var r,out var u);Frame(b,out var q,out var s,out var v);
                    float ra=Thick(a),rb=Thick(b);
                    for(int k=0;k<6;k++)
                    {
                        float g=k*Mathf.PI/3,h=(k+1)*Mathf.PI/3;
                        shell.Quad(p+(r*Mathf.Cos(g)+u*Mathf.Sin(g))*ra,q+(s*Mathf.Cos(g)+v*Mathf.Sin(g))*rb,
                            q+(s*Mathf.Cos(h)+v*Mathf.Sin(h))*rb,p+(r*Mathf.Cos(h)+u*Mathf.Sin(h))*ra,true);
                        shell.Coat(k==4?0xF2C84B:rgb,finish,1);
                    }
                    // Fins along the back.
                    shell.Quad(p+u*ra*.9f,(p+q)*.5f+(u+v)*(ra*.95f),q+v*rb*.9f,q+v*rb*.9f,true);
                    shell.Coat(finish==Scales?0x2FB08A:rgb,finish==Scales?Paper:finish);
                }
                Frame(1,out var tip,out var right,out var up);
                var face=Vector3.Cross(right,up);
                var home=lot;
                lot=new MarketLot(tip,face,0,0,0,0,"",0);
                int skin=finish==Scales?Paper:finish;
                float z=radius*(finish==Scales?1.55f:1.2f);
                Ball(At(0,.25f*z,.5f*z),new Vector3(1.35f,1.15f,1.4f)*z,rgb,skin,8,5);
                Box(rgb,skin,0,.28f*z,2.1f*z,1.5f*z,.72f*z,1.9f*z);
                Box(0xF2C84B,skin,0,-.48f*z,1.7f*z,1.2f*z,.36f*z,1.7f*z);
                Box(0xB3261A,skin,0,-.14f*z,2.0f*z,.9f*z,.16f*z,1.6f*z);
                for(int s=-1;s<=1;s+=2)
                {
                    Ball(At(s*.72f*z,.92f*z,1.05f*z),Vector3.one*(.34f*z),0xFFF2D0,Light,6,4);
                    Rod(shell,At(s*.5f*z,1.1f*z,.2f*z),At(s*1.05f*z,2.5f*z,-1.5f*z),.24f*z,0xF2C84B,skin);
                    Rod(shell,At(s*.8f*z,1.8f*z,-.7f*z),At(s*1.5f*z,2.2f*z,-.6f*z),.16f*z,0xF2C84B,skin);
                    Rod(shell,At(s*.6f*z,.4f*z,2.9f*z),At(s*2.1f*z,-.2f*z,3.5f*z),.09f*z,0xF2C84B,skin);
                    // A mane of flames round the neck and a frill below the jaw.
                    for(int k=0;k<5;k++)
                    {
                        float a=-.7f+k*.55f;
                        Vector3 M(float r,float back,float t)=>At(s*Mathf.Cos(t)*r*z,Mathf.Sin(t)*r*z+.2f*z,back*z);
                        shell.Quad(M(1.05f,.35f,a-.30f),M(2.05f+.25f*(k%2),-1.35f,a+.12f),M(2.05f+.25f*(k%2),-1.35f,a+.12f),M(1.05f,.35f,a+.30f),true);
                        shell.Coat(k%2==0?0x2FB08A:0xF2C84B,skin);
                    }
                    Ball(At(s*.34f*z,.62f*z,2.75f*z),Vector3.one*(.26f*z),0xF2C84B,skin,5,3);
                    for(int k=0;k<3;k++) Box(0xFFF6E0,skin,s*.62f*z,-.26f*z,(1.5f+.5f*k)*z,.10f*z,.28f*z,.12f*z);
                }
                lot=home;
            }

            // ----- Landmarks -----

            // A temple hall across a courtyard, at the end of Lantern Street.
            public void Temple(CitySite site)
            {
                lot=new MarketLot(site.Point+Up*1.3f,site.Facing,80,80,2,9,"TEMPLE",0);
                seed=9;
                const int tile=0xC58A2A,green=0x2F7A5C;
                // Marble terrace and steps.
                Box(0xC9C4B6,Cement,0,.8f,-14,50,1.6f,26);
                Box(0xB8B2A4,Cement,0,1.7f,-15,42,1.0f,21);
                for(int i=0;i<6;i++) Box(0xC9C4B6,Cement,0,.13f+i*.27f,1.5f-i*.42f,16,.27f,1);
                for(int s=-1;s<=1;s+=2)
                {
                    Pane(s*17,2.15f,-1.1f,16,1.05f,0xD8D3C6,Rail);
                    for(int i=0;i<6;i++) Box(0xD8D3C6,Cement,s*(9+i*3.2f),2.2f,-1.1f,.3f,1.3f,.3f);
                }
                Hall(0,2.2f,-15,33,17,7.4f,tile,true);
                for(int s=-1;s<=1;s+=2) Hall(s*29.5f,.9f,-13,15,11,5.2f,green,false);
                // Bell and drum towers at the corners of the court.
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*25,z=8;
                    Box(0x9A3426,Brick,x,1.9f,z,6.6f,3.8f,6.6f);
                    Drum(x,3.8f,z,4.1f,3.1f,4,0xFFC47E,Paperwall,5,4,s+3);
                    for(int i=0;i<4;i++) Box(RedPost,Timber,x+(i%2*2-1)*2.95f,5.4f,z+(i/2*2-1)*2.95f,.34f,3.3f,.34f);
                    Cap(x,6.9f,z,6.3f,1.4f,1.7f,4,0,green,Glazed,6,3);
                    Drum(x,8.3f,z,1.9f,1.2f,4,0xFFFFFF,Beam49,2);
                    Cap(x,9.4f,z,3.9f,.2f,2.2f,4,0,green,Glazed,5,3);
                    Ball(At(x,11.9f,z),new Vector3(.3f,.42f,.3f),Gold,Alloy,6,4);
                    lamps.Glow(At(x,3.4f,z+5.6f),0xFFB060,24,22);
                    Lion(s*10.5f,5.4f,1);
                }
                // A bronze urn between rows of lanterns.
                Drum(0,.1f,9,1.5f,.5f,8,0xA39D90,Cement);
                Drum(0,.6f,9,1.05f,1.25f,8,0x8A6A3C,Alloy);
                Cap(0,3.1f,9,1.75f,.2f,.8f,6,0,tile,Glazed,3,3);
                for(int i=0;i<6;i++) { float a=i*Mathf.PI/3;Box(0x8A6A3C,Alloy,Mathf.Sin(a)*1.15f,2.4f,9+Mathf.Cos(a)*1.15f,.12f,1.5f,.12f); }
                for(int row=0;row<4;row++)
                {
                    float z=3+row*5.4f;
                    for(int s=-1;s<=1;s+=2) Box(RedPost,Timber,s*19.5f,3.6f,z,.26f,7.2f,.26f);
                    for(int i=0;i<16;i++)
                    {
                        float x=(i-7.5f)*2.45f;
                        Globe(At(x,6.2f+.0028f*x*x*2,z),.42f,(i+row)%4==0?0xFFB347:0xFF4524);
                    }
                    for(int i=0;i<12;i++)
                    {
                        float a=(i/12f-.5f)*39,b=((i+1)/12f-.5f)*39;
                        Rod(shell,At(a,6.7f+.0056f*a*a*.5f,z),At(b,6.7f+.0056f*b*b*.5f,z),.04f,Ink);
                    }
                    lamps.Glow(At(row%2==0?-9:9,5.2f,z),0xFF8A50,22,24);
                }
                // The festival dragon, carried high on poles.
                Vector3 Path(float t)=>At(Mathf.Lerp(-23,19,t),3.7f+.95f*Mathf.Sin(t*17)+1.5f*t*t,27.5f+2.1f*Mathf.Sin(t*12+1));
                Serpent(Path,64,.86f,0xE0381E,Scales);
                for(int i=0;i<9;i++)
                {
                    var p=Path((i+.5f)/9);
                    Rod(shell,new Vector3(p.x,site.Point.y+1,p.z),p,.10f,0xB99354,Timber);
                }
                Globe(At(23.5f,7.1f,28.5f),.75f,0xFFE08A);
                Rod(shell,At(23.5f,0,28.5f),At(23.5f,6.4f,28.5f),.12f,Gold);
                lamps.Glow(At(-12,4.6f,32),0xFF9A58,34,26);
                lamps.Glow(At(8,5,32),0xFFA860,34,26);
                lamps.Glow(At(0,8,-2),0xFFC890,60,40);
            }

            // One hall: a colonnade, lattice doors and one or two curved roofs.
            void Hall(float x,float y,float z,float w,float d,float h,int tile,bool grand)
            {
                Box(0xA9382A,Tile,x,y+h*.5f,z,w-1.6f,h,d-3.4f);
                int bays=Mathf.RoundToInt(w/3.7f);
                float front=z+d*.5f-.4f,wall=z+d*.5f-1.68f,pitch=(w-1.2f)/bays;
                for(int i=0;i<bays;i++)
                    Screens(x+(i-(bays-1)*.5f)*pitch,y+h*.40f,wall,pitch-.5f,h*.74f,5,7,i+seed);
                for(int i=0;i<=bays;i++)
                {
                    float px=x+(i/(float)bays-.5f)*(w-1.2f);
                    Box(0xB8B2A4,Cement,px,y+.2f,front,.9f,.4f,.9f);
                    Box(RedPost,Timber,px,y+h*.5f,front,.52f,h,.52f);
                    if(i<bays) Globe(At(px+pitch*.5f,y+h-1.75f,front+.2f),.46f,0xFF4524);
                }
                BeamBand(x,y+h-.45f,front+.36f,w-.4f,.9f,Mathf.RoundToInt(w/2.4f));
                Hip(x,y+h,z,w*.5f+1.7f,d*.5f+1.9f,2.7f,tile);
                float top=y+h+2;
                if(!grand) return;
                Box(0xA9382A,Tile,x,top+1.5f,z,w*.72f,3,d*.52f);
                BeamBand(x,top+2.55f,z+d*.26f+.14f,w*.72f,.7f,Mathf.RoundToInt(w*.3f));
                Board(At(x,top+1.25f,z+d*.26f+.5f),lot.Face,5.4f,1.9f,.24f,"平安",Gilded,0x123E5E,false,false);
                Hip(x,top+3,z,w*.36f+2.7f,d*.26f+2.8f,4.6f,tile);
                for(int s=-1;s<=1;s+=2)
                {
                    int way=s;float ridge=top+7.9f;
                    Serpent(t=>At(x+way*Mathf.Lerp(w*.27f,1.2f,t),ridge+.4f*Mathf.Sin(t*13)+.5f*t,z),24,.22f,Gold,Alloy);
                }
                Globe(At(x,top+8.8f,z),.5f,0xFFD070);
            }

            // A seven-storey tower of lanterns over the last bend.
            public void LanternHall(CitySite site)
            {
                lot=new MarketLot(site.Point+Up*1.3f,site.Facing,80,80,2,4,"HALL",0);
                seed=4;
                const int tile=0x2F6B5E;
                Drum(0,-.4f,-6,17,1.9f,8,0x8E887C,Rubble47);
                Cap(0,1.5f,-6,17,.4f,.02f,8,0,0x9A958A,Cement,1,1);
                for(int i=0;i<5;i++) Box(0xB8B2A4,Cement,0,.15f+i*.3f,11.4f-i*.5f,8,.3f,1.2f);
                float y=1.5f;
                for(int f=0;f<7;f++)
                {
                    float r=7.6f-.74f*f,h=4.5f-.22f*f;
                    Drum(0,y,-6,r-1.15f,h,8,0xFFC47E,Paperwall,4,4,f*5);
                    for(int i=0;i<8;i++)
                    {
                        float a=(i+.5f)*Mathf.PI/4;
                        float x=Mathf.Sin(a),z=Mathf.Cos(a);
                        Box(RedPost,Timber,x*(r-.2f),y+h*.5f,-6+z*(r-.2f),.30f,h,.30f);
                        if(f<6 && i%2==f%2) Globe(At(x*(r+1.2f),y+h-1.15f,-6+z*(r+1.2f)),.36f,0xFF4A26);
                    }
                    if(f>0)
                        for(int i=0;i<8;i++)
                        {
                            float a=(i+.5f)*Mathf.PI/4,b=(i+1.5f)*Mathf.PI/4;
                            var p=At(Mathf.Sin(a)*r,y+.55f,-6+Mathf.Cos(a)*r);var q=At(Mathf.Sin(b)*r,y+.55f,-6+Mathf.Cos(b)*r);
                            var n=((p+q)*.5f-At(0,y+.55f,-6)).normalized;
                            Panel(shell,(p+q)*.5f,n,Vector3.Distance(p,q),.92f,RedPost,Rail);
                        }
                    Drum(0,y+h-.62f,-6,r+.05f,.6f,8,0xFFFFFF,Beam49,2);
                    Cap(0,y+h,-6,r+1.85f,Mathf.Max(.3f,r-1.0f),f==6?4.2f:1.35f,8,0,tile,Glazed,4,f==6?4:3);
                    y+=h+(f==6?4.2f:1.0f);
                    if(f%2==0) for(int s=-1;s<=1;s+=2) lamps.Glow(At(s*(r+3),y-1.5f,-6+r+3),0xFFB060,30,26);
                }
                for(int i=0;i<4;i++) Ball(At(0,y+.35f+i*.62f,-6),Vector3.one*(.46f-.07f*i),Gold,Alloy,7,4);
                Rod(shell,At(0,y+2,-6),At(0,y+5.4f,-6),.12f,Gold);
                // Long tea rooms on both sides, open to the view.
                for(int s=-1;s<=1;s+=2)
                {
                    Hall(s*27,.4f,-7,17,10,4.6f,0x3B6A66,false);
                    lamps.Glow(At(s*27,3.4f,1.5f),0xFFB46C,26,24);
                    StoneLanternAt(s*7,14);
                    StoneLanternAt(s*13,19);
                    var home=lot;
                    Grove(home.Point(s*18,.2f,14),1.25f,s+3,0xEFA9BF);
                    lot=home;
                }
                lamps.Glow(At(0,4,10),0xFFC088,40,30);
            }

            void StoneLanternAt(float x,float z)
            {
                var home=lot;
                StoneLantern(home.Point(x,.1f,z),home.Face,1.3f);
                lot=home;
                lamps.Glow(At(x,2.3f,z+.7f),0xFFB866,9,13);
            }
        }
    }
}
