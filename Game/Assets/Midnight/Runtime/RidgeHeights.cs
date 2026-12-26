using UnityEngine;

namespace Midnight
{
    // Ridge Heights climbs the hill above the harbour. Uphill stand stone walls with
    // banyans on them, covered stairways and very thin towers on car-park podiums.
    // Downhill the street opens in terraces, so the harbour shows between low houses.
    internal sealed partial class QuayStreets
    {
        static readonly int[] RidgeSkins={0xD4BEAC,0xC6A8A0,0xB6C4BA,0xC2C8CE,0xD6CCAE,0xB4A2A2,0xD2CEC4,0xA2B4B8,0xC8B4C0};

        // One tall tower. Its plan is broken into bays with deep recesses between them,
        // because every room needs a window of its own.
        void RidgeTower(CityPlot plot)
        {
            var lot=plot.Lot;
            var dice=new Dice(lot.Seed*17+9);
            float low=lot.Front.y+MarketBuilder.PodiumTop(lot.Seed),h=lot.Floors*2.95f,top=low+h;
            float w=Mathf.Min(lot.Width-4.4f,dice.Between(13.6f,17.6f)),d=dice.Between(13.4f,15.6f);
            var middle=lot.Point(dice.Between(-.5f,.5f)*(lot.Width-w-1.2f),0,-lot.Depth*.5f-1.1f);
            var t=new Plan(middle,lot.Face,low,Skin(RidgeSkins[dice.Pick(RidgeSkins.Length)],lot.Seed),false);
            int form=dice.Pick(4);
            if(form==0)
            {
                // Four arms around a lift core, each with a bay at its end.
                Shaft(t,0,0,w*.94f,d*.34f,low,top);
                Shaft(t,0,0,w*.30f,d*.94f,low,top,4);
                for(int s=-1;s<=1;s+=2)
                {
                    Shaft(t,s*w*.375f,0,w*.17f,d*.60f,low+3,top-3,8);
                    Shaft(t,0,s*d*.385f,w*.56f,d*.15f,low+3,top-3,12);
                }
            }
            else if(form==1)
            {
                // Three stacks of bay windows on a slab.
                Shaft(t,0,0,w*.98f,d-2.6f,low,top);
                for(int i=-1;i<=1;i++) Shaft(t,i*w*.33f,0,w*.19f,d,low+3,top-(i==0?0:3),4+i);
            }
            else if(form==2)
            {
                // Two thin blocks joined by the lifts.
                Shaft(t,-w*.30f,d*.04f,w*.37f,d*.92f,low,top);
                Shaft(t,w*.30f,-d*.04f,w*.37f,d*.92f,low,top-dice.Pick(3)*2.95f,4);
                Shaft(t,0,-d*.06f,w*.24f,d*.42f,low,top+4.4f,8);
            }
            else
            {
                // A square plan with cut corners.
                Shaft(t,0,0,w*.90f,d*.62f,low,top);
                Shaft(t,0,0,w*.60f,d*.96f,low,top-3,4);
                for(int s=-1;s<=1;s+=2) Shaft(t,s*w*.17f,0,w*.13f,d,low+3,top-6,8);
            }
            var bands=Paint("FFFFFF",TowerKind);
            // An open refuge floor half way up.
            if(lot.Floors>38) { bands.Box(t.Point(0,low+h*.52f,0),t.Face,new Vector3(w*.72f,2.7f,d*.72f));bands.Coat(0x5A5E62,64); }
            if(form!=2)
            {
                float cap=dice.Between(3.6f,6.4f);
                bands.Box(t.Point(0,top+cap*.5f,0),t.Face,new Vector3(w*.36f,cap,d*.36f));bands.Coat(0x7C7F80,64);
                bands.Box(t.Point(w*.12f,top+cap+1.2f,-d*.06f),t.Face,new Vector3(2.4f,2.4f,2.4f));bands.Coat(0x5A6066,64);
                if(dice.Chance(.30f)) Solid(dice.Chance(.6f)?"FFE2B4":"D8EEFF",t.Point(0,top+.3f,0),t.Face,w*.40f,.2f,d*.40f,Lit);
            }
            TowerLights(t.Point(0,(low+top)*.5f,0),lot.Face,w*.8f,h,d*.8f,false);
            if(h>118) Solid("FF2B24",t.Point(0,top+8,0),t.Face,.7f,.7f,.7f,Lit);
        }

        // Seen from Ridge Heights the harbour lies above the roofs below. Towers in
        // these strips stay under a line from the street down to the water.
        // West, east, the height of the eye at the north end and where that is.
        static readonly float[,] Views={{1420,1880,50,1350},{2470,2660,43,1350},{2900,3150,58,1350}};
        static float Roofline(Vector3 p)
        {
            float limit=float.MaxValue;
            for(int i=0;i<Views.GetLength(0);i++)
            {
                float far=Views[i,3]-p.z;
                if(far<0 || far>900 || p.x<Views[i,0]-far*.05f || p.x>Views[i,1]+far*.05f) continue;
                limit=Mathf.Min(limit,Views[i,2]+2-.030f*far);
            }
            // The open side of Ridge Lookout faces East Harbour.
            var c=CityRoads.Node('C');
            float dx=p.x-c.x,dz=p.z-c.z,r=Mathf.Sqrt(dx*dx+dz*dz),turn=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg;
            if(r<1100 && turn>90 && turn<166) limit=Mathf.Min(limit,r<460?float.MinValue:c.y-.035f*r);
            return limit;
        }

        // Trees on the slope behind the towers, and low scrub below the terraces.
        void RidgeSlopes()
        {
            var finish=Kit.Tint("FFFFFF",24);
            var b=new MarketBuilder(Lamps);
            void Finish() { b.shell.Build(streets,finish,world,false,LargeLayer);b.Renew(); }
            foreach(string id in new[]{"AB","BC"})
            {
                var road=CityRoads.Between(id[0],id[1]);
                var l=road.Line;
                int step=0;
                for(float m=130;m<l.Length-130;m+=6.5f,step++)
                {
                    if(step%14==13) Finish();
                    var dice=new Dice(step*71+id[0]*37);
                    for(int k=0;k<3;k++)
                    {
                        float off=k==0?dice.Between(54,76):k==1?dice.Between(76,112):dice.Between(112,160);
                        var p=l.Lane(m+dice.Between(-3,3),-off);
                        p.y=land.Elevation(p);
                        if(p.y<l.At(m).y-3 || !DistrictLayout.Vacant(p,3.4f) || CityLandscape.Reserved(p,6)) continue;
                        if(NearestRoad(p,out _,out _)<40) continue;
                        b.Grove(p-Up*.3f,dice.Between(1.15f,1.75f),step*3+k,k==1?0x55713C:0x48653A,true);
                    }
                    var q=l.Lane(m+dice.Between(-3,3),dice.Between(37,58));
                    q.y=land.Elevation(q);
                    if(DistrictLayout.Vacant(q,2) && !CityLandscape.Reserved(q,4) && NearestRoad(q,out _,out _)>34)
                        b.Shrub(q-Up*.2f,dice.Between(1.3f,2.3f),step,0x4B6A3A);
                }
                Finish();
            }
            LookoutSlope();
        }

        // Trees and a footpath with lamps on the slope below Ridge Lookout.
        void LookoutSlope()
        {
            var b=new MarketBuilder(Lamps);
            var c=CityRoads.Node('C');
            Vector3 At(float turn,float r)
            {
                var p=c+Quaternion.Euler(0,turn,0)*Vector3.forward*r;
                p.y=land.Elevation(p);
                return p;
            }
            for(int i=0;i<260;i++)
            {
                var dice=new Dice(i*83+19);
                float size=dice.Between(1.2f,1.9f);
                var p=At(dice.Between(86,170),Mathf.Sqrt(dice.Between(126*126,480*480)));
                if(p.y<1 || p.y+size*6>c.y || !DistrictLayout.Vacant(p,3.4f) || CityLandscape.Reserved(p,6) || NearestRoad(p,out _,out _)<40) continue;
                b.Grove(p-Up*.3f,size,i,i%3==0?0x55713C:0x43603A,true);
                if(i%60==59) { b.shell.Build(streets,Kit.Tint("FFFFFF",24),world,false,LargeLayer);b.Renew(); }
            }
            b.shell.Build(streets,Kit.Tint("FFFFFF",24),world,false,LargeLayer);
            for(int i=0;i<14;i++)
            {
                var p=At(126+22*Mathf.Sin(i*.72f),138+i*23);
                if(p.y<1 || !DistrictLayout.Vacant(p,2) || NearestRoad(p,out _,out _)<34) continue;
                Solid("3A4148",p+Up*1.9f,Vector3.forward,.12f,3.9f,.12f);
                Solid(CityLamps.Warm,p+Up*3.95f,Vector3.forward,.34f,.26f,.34f,LampHead);
                Lamps.Glow(p+Up*3.6f,CityLamps.Warm,30,24);
            }
        }

        sealed partial class MarketBuilder
        {
            public static float PodiumTop(int seed)=>Shop+(2+seed%3)*2.9f;

            // Shops, a lobby and a car ramp at street level, with parking decks above.
            void HighPodium()
            {
                float w=lot.Width,d=lot.Depth,top=PodiumTop(seed);
                const float deck=2.9f,lobby=6.4f,ramp=4.4f;
                int decks=2+seed%3,wall=Plaster[(seed+1)%9],hand=seed%2==0?1:-1;
                Volume(0,0,-.3f,w,Shop,d-.34f,0x6F6C66,Side,3,1,seed);
                float x=hand*(w*.5f-lobby*.5f-.2f);
                Pane(x,2.05f,-.22f,lobby-.5f,3.8f,0xFFE0B6,Lobby,seed%40);
                for(int s=-1;s<=1;s+=2) Box(0x6A5442,Tile,x+s*(lobby*.5f-.18f),Shop*.5f,-.1f,.42f,Shop,.5f);
                Box(0x8F8A80,Alloy,x,Shop-.36f,1.2f,lobby+.2f,.24f,3);
                Box(0xFFEBCB,Light,x,Shop-.50f,1.3f,lobby-1.4f,.05f,.22f);
                lamps.Glow(At(x,2.9f,2.2f),0xFFDDB0,14,17);
                for(int s=-1;s<=1;s+=2) { Box(0x4A4F52,Cement,x+s*2.6f,.42f,2.6f,.9f,.56f,.9f);Blob(At(x+s*2.6f,1.05f,2.6f),.55f,1,s+3); }
                // The way down to the car park.
                float c=-hand*(w*.5f-ramp*.5f-.1f);
                Pane(c,1.75f,-.24f,ramp-.5f,3.4f,0x0C0E10,Cement);
                Box(0xE4F2EA,Light,c,3.2f,-.18f,ramp-1.4f,.08f,.08f);
                for(int i=0;i<6;i++) Box(i%2==0?0xE9B23C:0x16181C,Tile,c+(i-2.5f)*.66f,3.62f,-.08f,.66f,.30f,.18f);
                Board(At(c,4.2f,.12f),lot.Face,.95f,.82f,.16f,"P",Lightbox40,0x155FB5,false,false);
                lamps.Glow(At(c,2.6f,1.3f),0xE6F2E8,8,12);
                float a=c+hand*(ramp*.5f+.1f),e=x-hand*(lobby*.5f+.1f);
                var home=lot;
                lot=new MarketLot(home.Point((a+e)*.5f,0,-.26f),home.Face,0,0,0,seed,home.Name,0);
                Shops(Mathf.Abs(e-a),Shop,0);
                lot=home;
                int posts=Mathf.Max(3,Mathf.RoundToInt(w/5));
                for(int i=0;i<decks;i++)
                {
                    float y=Shop+i*deck;
                    Box(0x8C8A84,Cement,0,y+.10f,-d*.5f+.16f,w,.32f,d-.32f);
                    Box(seed%3==0?wall:0xA9A69C,Cement,0,y+.72f,.24f,w,1.02f,.24f);
                    Pane(0,y+1.95f,-3.4f,w-.5f,1.9f,0x6A6F6A,Cement);
                    for(int s=-1;s<=1;s+=2) Box(0x97948C,Cement,s*(w*.5f-.14f),y+deck*.5f,-d*.5f,.28f,deck,d-.5f);
                    for(int j=0;j<posts-1;j++) Box(0xE4F0E2,Light,((j+.5f)/(posts-1)-.5f)*(w-1),y+2.62f,-1.5f-.9f*(j%2),2.1f,.07f,.14f);
                    if(i%2==0) lamps.Glow(At((i%4==0?-.22f:.22f)*w,y+2.1f,-.9f),0xE2F0E0,7,10);
                    for(int j=0;j<2;j++)
                    {
                        // The roofs of parked cars behind the parapet.
                        float at=(((seed+i*3+j*5)%7)/7f-.45f)*(w-4);
                        Box(j==0?0x3A4650:0x8D9296,Alloy,at,y+1.24f,-1.3f,1.7f,.30f,1.6f);
                    }
                }
                for(int i=0;i<=posts;i++) Box(0x9A978E,Cement,(i/(float)posts-.5f)*(w-.5f),(Shop+top)*.5f,.02f,.44f,top-Shop,.44f);
                if(seed%3==1)
                    for(float f=-w*.5f+.4f;f<w*.5f-.2f;f+=.82f) Box(0x8E9A9E,Alloy,f,(Shop+top)*.5f+.3f,.50f,.08f,top-Shop-.4f,.30f,true);
                Box(0x8C8A84,Cement,0,top+.10f,-d*.5f+.16f,w,.34f,d-.32f);
                Pane(0,top+.78f,.26f,w,1.02f,0x7F9A98,Rail);
                for(int i=0;i<5;i++) Blob(At((i-2)*w*.21f,top+.72f,-.8f),.82f,.78f,i);
                for(int s=-1;s<=1;s+=2) if((seed+s)%3!=0) Grow(At(s*w*.40f,top+.2f,-1.7f),Young,dice.Between(.62f,.82f),seed+s);
            }

            const float Batter=.085f;

            // An old masonry wall that holds the hill, with banyans growing from its joints.
            void StoneWall()
            {
                float w=lot.Width,d=lot.Depth,h=5.4f+(seed%7)*.52f;
                float Z(float y)=>-.22f-y*Batter;
                Vector3 F(float x,float y)=>At(x,y,Z(y));
                shell.Quad(F(-w*.5f,0),F(-w*.5f,h),F(w*.5f,h),F(w*.5f,0));
                shell.Coat(0x8E887C,Rubble47);
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*(w*.5f-.01f);
                    shell.Quad(At(x,0,Z(0)),At(x,h,Z(h)),At(x,h,-d),At(x,0,-d),true);
                    shell.Coat(0x8E887C,Rubble47);
                }
                Level(0,h-.02f,(Z(h)-d)*.5f,w,d+Z(h),0x46603A,Leaves,true);
                Box(0xA39D90,Cement,0,h+.10f,Z(h)-.18f,w,.24f,.62f);
                Pane(0,h+.76f,Z(h)-.10f,w-.2f,1.05f,0x4C5C58,Rail);
                Box(0x4C5C58,Alloy,0,h+1.30f,Z(h)-.10f,w-.2f,.06f,.06f);
                // Buttresses, drain holes and the gutter along the foot.
                int ribs=w>16?3:2;
                if(seed%3!=2) for(int i=0;i<=ribs;i++) Box(0x86806F,Rubble47,(i/(float)ribs-.5f)*(w-1.1f),(h-1.1f)*.5f,-.34f,.94f,h-1.1f,.72f);
                for(int row=0;row<3;row++)
                    for(float x=-w*.5f+1.1f+row%2*1.1f;x<w*.5f-.6f;x+=2.2f)
                        Panel(trim,F(x,.95f+row*1.75f)+lot.Face*.015f,lot.Face,.13f,.15f,0x141312,Cement);
                Box(0x3A3D40,Cement,0,.17f,.12f,w,.06f,.42f);
                for(int i=0;i<ribs;i++)
                {
                    float x=((i+.5f)/ribs-.5f)*w;
                    Box(0x3A4144,Alloy,x,3.42f,Z(3.4f)+.12f,.52f,.26f,.22f);
                    Box(0xFFE0B0,Light,x,3.32f,Z(3.4f)+.20f,.42f,.12f,.16f);
                    lamps.Glow(At(x,3.1f,1.2f),0xFFC98E,10,14);
                }
                bool homes=seed%5<2 && w>12.5f;
                int trees=seed%5==1?0:w>16.5f?2:1;
                for(int i=0;i<trees;i++)
                {
                    float x=trees==1?((seed%5)-2)*.10f*w:(i==0?-.24f:.24f)*w;
                    WallTree(Mathf.Clamp(x,-w*.5f+2.9f,w*.5f-2.9f),h*dice.Between(.72f,.96f),dice.Between(.62f,.86f),seed+i*7);
                }
                if(homes)
                {
                    int n=2+seed%4;
                    float hw=w*.84f;
                    Volume(0,h,Z(h)-2.4f,hw,n*Rise,d-4.2f,Plaster[(seed+2)%9],seed%2==0?Homes:Block,Mathf.Max(3,Mathf.RoundToInt(hw/2.7f)),n,seed);
                    for(int f=1;f<=n;f++) Box(0xA89F8F,Cement,0,h+f*Rise,Z(h)-2.3f,hw+.2f,.16f,.4f);
                    Box(0x7C8B94,Alloy,hw*.25f,h+n*Rise+1,-d*.6f,1.7f,1.7f,1.7f);
                }
                else for(int i=0;i<3;i++)
                {
                    float x=((i+.5f)/3-.5f)*(w-4)+dice.Between(-.8f,.8f);
                    Grow(At(x,h-.1f,-d*dice.Between(.52f,.76f)),i==1?Evergreen:Avenue,dice.Between(.95f,1.35f),seed+i*3,null,true);
                }
                for(int i=0;i<4;i++) Blob(At(((i+.5f)/4-.5f)*(w-1.6f),h+.5f,Z(h)-1.15f),.78f,.72f,i);
            }

            // A banyan that has taken hold in a wall. Its roots run down the stones.
            void WallTree(float x,float y,float size,int k)
            {
                Vector3 On(float px,float py,float gap)=>At(px,py,-.22f-py*Batter+gap);
                Grow(On(x,y,.10f),Fig,size,k);
                var roots=new Dice(k*101+5);
                const int count=11;
                for(int i=0;i<count;i++)
                {
                    float way=i/(count-1f)*2-1,wide=way*roots.Between(1.1f,3.3f)*size/.8f;
                    float drop=y*roots.Between(.62f,1.02f)*(1-.34f*Mathf.Abs(way)),thick=roots.Between(.10f,.20f)*(1.1f-.4f*Mathf.Abs(way));
                    var last=On(x+way*.22f,y+.25f,.14f);
                    float lx=x+way*.22f;
                    const int parts=5;
                    for(int j=1;j<=parts;j++)
                    {
                        float t=j/(float)parts;
                        float px=Mathf.Clamp(x+way*.22f+wide*Mathf.Pow(t,.62f)+roots.Between(-.16f,.16f),-lot.Width*.5f+.2f,lot.Width*.5f-.2f);
                        float py=Mathf.Max(.16f,y-drop*Mathf.Pow(t,1.25f));
                        var next=On(px,py,.06f);
                        shell.Limb(last,next,thick*(1.05f-.72f*(t-1f/parts)),thick*(1.05f-.72f*t),4,0x7A6C5C,Bark,j);
                        if(j==3)
                        {
                            float turn=roots.Between(-1.1f,1.1f);
                            var end=On(Mathf.Clamp(px+turn,-lot.Width*.5f+.2f,lot.Width*.5f-.2f),Mathf.Max(.16f,py-roots.Between(.8f,2)),.05f);
                            shell.Limb(next,end,thick*.5f,thick*.16f,3,0x7A6C5C,Bark,j);
                        }
                        last=next;lx=px;
                    }
                }
                // Thin aerial roots hang from the crown.
                for(int i=0;i<7;i++)
                {
                    float px=Mathf.Clamp(x+roots.Between(-2.2f,2.2f)*size,-lot.Width*.5f+.2f,lot.Width*.5f-.2f),z=roots.Between(.7f,2.4f);
                    Rod(trim,At(px,y+2.6f*size,z),At(px+roots.Between(-.1f,.1f),y+roots.Between(-1.2f,.9f),z),.035f,0x5B4A3A,Timber);
                }
            }

            // Stone steps and an escalator under one stepped, lit roof.
            void HillStairs()
            {
                float w=lot.Width,d=lot.Depth;
                bool bridged=lot.Floors>0;
                const float climb=10.2f,foot=-1.4f;
                float run=d-5.4f,head=foot-run;
                float Y(float z)=>.14f+climb*Mathf.Clamp01((foot-z)/run);
                const int parts=6;
                float half=w*.5f-.46f,split=-.15f*w,steps=split-.2f+half;
                for(int i=0;i<parts;i++)
                {
                    float a=foot-run*i/parts,b=foot-run*(i+1)/parts,mid=(a+b)*.5f,y=Y(b)+1.02f;
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(0x8E887C,Rubble47,s*(w*.5f-.23f),y*.5f,mid,.45f,y,run/parts);
                        Box(0xA39D90,Cement,s*(w*.5f-.23f),y+.07f,mid,.46f,.14f,run/parts+.02f);
                    }
                    Box(0x9A958A,Cement,split,Y(mid)*.5f,mid,.34f,Y(mid)+.5f,run/parts);
                }
                const int count=26;
                for(int i=0;i<count;i++)
                {
                    float z=foot-run*i/count,y=.14f+climb*(i+1)/count,x=-half+steps*.5f,rise=climb/count;
                    var c=At(x,y-rise*.5f,z);
                    var side=lot.Across*(steps*.5f);
                    shell.Quad(c-side-Up*(rise*.5f),c-side+Up*(rise*.5f),c+side+Up*(rise*.5f),c+side-Up*(rise*.5f));
                    shell.Coat(0x7E796E,Cement);
                    Level(x,y,z-run/count*.5f,steps,run/count,i%13==12?0xC9B23C:0xB1AB9E,Cement,true);
                }
                // The escalator: moving treads between lit skirtings.
                float ex=(split+.3f+half)*.5f,ew=(half-split-.3f)*.5f;
                Slope(ex,.20f,head,ew-.25f,run,climb,0x59636A,Shutter);
                for(int s=-1;s<=1;s+=2)
                {
                    float x=ex+s*(ew-.16f);
                    Vector3 p=At(x,.14f,foot),q=At(x,.14f+climb,head);
                    shell.Quad(p,q,q+Up*.92f,p+Up*.92f,true);
                    shell.Coat(0x8FA3A6,Alloy);
                    Rod(shell,p+Up*.98f,q+Up*.98f,.11f,0x15181A);
                    Rod(shell,p+Up*.16f-lot.Across*(s*.08f),q+Up*.16f-lot.Across*(s*.08f),.05f,0xDDF2E6,Light);
                }
                Rod(shell,At(-half+.12f,1.05f,foot),At(-half+.12f,1.05f+climb,head),.06f,0xB9C4C8);
                Rod(shell,At(split-.24f,1.05f,foot),At(split-.24f,1.05f+climb,head),.06f,0xB9C4C8);
                // The roof follows the climb in steps. A bridge passes over the upper end.
                int green=seed%2==0?0x3F7A6C:0x5C7F8C;
                for(int i=0;i<parts;i++)
                {
                    float a=foot+1.6f-(run+1.6f)*i/parts,b=foot+1.6f-(run+1.6f)*(i+1)/parts,mid=(a+b)*.5f,y=Y(b)+2.72f;
                    if(bridged && y>6.7f) break;
                    Vault(0,y,mid,w*.5f-.12f,.62f,(run+1.6f)/parts+.35f,green);
                    for(int s=-1;s<=1;s+=2) Box(0x55646A,Alloy,s*(w*.5f-.30f),(y+Y(mid))*.5f,a-.2f,.13f,y-Y(mid)+.2f,.13f);
                    Box(0x55646A,Alloy,0,y-.02f,a-.2f,w-.6f,.12f,.12f);
                    Box(0xF6F4E2,Light,ex*.4f,y+.16f,mid,.16f,.06f,run/parts*.72f);
                    if(i%2==0) lamps.Glow(At(0,y-.45f,mid),0xF4F0DA,12,15);
                }
                // The upper landing, with a lit doorway and trees above the last wall.
                float up=.14f+climb;
                Level(0,up,(head-d)*.5f,w-.5f,head+d,0xA29C8F,Cement,true);
                Box(0x8E887C,Rubble47,0,(up+2.9f)*.5f,-d+.32f,w,up+2.9f,.6f);
                Pane(w*.18f,up+1.2f,-d+.65f,1.5f,2.3f,0xFFD49A,Room,seed%61);
                lamps.Glow(At(0,up+2.1f,-d+2),0xFFD9A8,11,15);
                if(!bridged) Board(At(0,Y(foot-run/parts)+3.0f,foot+1.75f),lot.Face,Mathf.Min(w*.62f,5),.92f,.18f,CitySigns.Heights[seed%2],Enamel41,0x0E7F4B,false,false);
                for(int i=0;i<2;i++) Grow(At((i-.5f)*w*.44f,up+2.4f,-d+.9f),i==0?Avenue:Evergreen,.9f,seed+i,null,true);
            }

            // A shallow curved roof whose ridge runs away from the street.
            void Vault(float x,float y,float z,float half,float rise,float length,int rgb)
            {
                const int cuts=5;
                Vector3 P(int i,float zz) { float u=2f*i/cuts-1;return At(x+u*half,y+rise*(1-u*u),zz); }
                for(int i=0;i<cuts;i++) shell.Quad(P(i,z+length*.5f),P(i,z-length*.5f),P(i+1,z-length*.5f),P(i+1,z+length*.5f),true);
                shell.Coat(rgb,Alloy);
            }

            // An open terrace. Nothing here stands higher than the rail except lamps and trees.
            void HarbourTerrace()
            {
                float w=lot.Width,d=lot.Depth,back=-d+.3f;
                bool small=w<15;
                Box(0x8E887C,Rubble47,0,.36f,back,w,.72f,.44f);
                Box(0xA39D90,Cement,0,.76f,back,w,.10f,.56f);
                Pane(0,1.16f,back+.02f,w,.70f,0x4C5C58,Rail);
                Box(0x4C5C58,Alloy,0,1.50f,back,w,.06f,.07f);
                // Paler stone where people walk.
                Level(0,.155f,-d*.5f+.6f,w-.4f,d-1.8f,0x7C766A,Tile,true);
                int seats=small?1:2+seed%2;
                for(int i=0;i<seats;i++)
                {
                    float x=((i+.5f)/seats-.5f)*(w-5);
                    Box(0x8A5A36,Timber,x,.56f,back+2.1f,2.5f,.09f,.52f);
                    Box(0x8A5A36,Timber,x,.92f,back+2.4f,2.5f,.34f,.07f);
                    for(int s=-1;s<=1;s+=2) Box(0x4A4F55,Alloy,x+s*1,.34f,back+2.1f,.09f,.42f,.46f);
                }
                if(small) return;
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*(w*.5f-3.4f);
                    Box(0x39424A,Alloy,x,1.75f,back+.9f,.13f,3.3f,.13f);
                    Box(0xFFD9A6,Light,x,3.5f,back+.9f,.40f,.40f,.40f);
                    Box(0x39424A,Alloy,x,3.76f,back+.9f,.52f,.09f,.52f);
                    lamps.Glow(At(x,3.1f,back+1.3f),0xFFCB92,15,19);
                }
                // Coin binoculars by the rail.
                float v=((seed%5)-2)*.12f*w;
                Box(0x56626B,Alloy,v,.75f,back+.75f,.15f,1.25f,.15f);
                Box(0x8FA3AD,Alloy,v,1.50f,back+.70f,.42f,.30f,.52f);
                int kind=seed%4;
                float end=(seed%2==0?-1:1)*(w*.5f-2.3f);
                Box(0x837A6A,Rubble47,end,.38f,-2.6f,3.4f,.5f,3);
                Grow(At(end,.6f,-2.6f),kind==1?Avenue:Young,dice.Between(.84f,1),seed);
                for(int i=0;i<3;i++) Blob(At(end+(i-1)*1,.92f,-1.6f),.55f,.7f,i);
                if(kind==0)
                {
                    // A kiosk with a striped awning.
                    float x=-end*.72f;
                    Box(0x2F5D57,Timber,x,1.28f,-3.4f,3.4f,2.4f,2.2f);
                    Pane(x,1.72f,-2.28f,2.9f,1.12f,0xFFD9A0,Dining,seed%97);
                    Box(0x8A5A36,Timber,x,1.05f,-2.1f,3.2f,.10f,.5f);
                    Canopy(x,3.6f,2.72f,-2.28f,1.4f,0xB8402E,9);
                    Box(0xFFF0D2,Light,x,2.5f,-2.2f,2.6f,.05f,.07f);
                    lamps.Glow(At(x,2.2f,-1.1f),0xFFC886,13,15);
                    Board(At(x,3.05f,-2.35f),lot.Face,2.6f,.56f,.12f,"CAFE",Lightbox40,0xB02A2A,false,false);
                }
                else if(kind==2) for(int i=0;i<2;i++) Vending(-end+(i-.5f)*1.3f,-3.2f,seed+i);
                else if(kind==3)
                {
                    float x=-end;
                    Box(0x3A454C,Alloy,x,1.6f,2.9f,.12f,3,.12f);
                    Board(At(x,2.9f,2.9f),lot.Across,1.05f,2.2f,.14f,CitySigns.Heights[2],Lightbox40,0x155FB5,true,true);
                    lamps.Glow(At(x,2.6f,3.7f),0xFFF0DA,5,10);
                }
            }

            // A covered crossing from the harbour side to the stairs. A lift stands at its
            // lower end, and the walkway runs on above the steps until they meet.
            public void RidgeBridge(CityBridge bridge,int id)
            {
                const float low=CityBridge.Clearance,floor=low+.62f,west=-CityBridge.Half,inner=36.4f;
                lot=new MarketLot(bridge.Road,bridge.Along,200,0,0,id,"Bridge",0);
                seed=id;
                float span=inner-west,middle=(inner+west)*.5f;
                Box(0x9C9A92,Cement,middle,low+.31f,0,span,.62f,4);
                Box(0x3F7A6C,Alloy,middle,low+.20f,0,span,.16f,4.1f);
                int parts=Mathf.RoundToInt(span/5);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int face=-1;face<=1;face+=2)
                        Panel(shell,At(middle,floor+.62f,s*1.92f)+lot.Face*(face*.02f),lot.Face*face,span,1.10f,0x3F6A60,Rail);
                    Box(0x3F7A6C,Alloy,middle,floor+1.20f,s*1.92f,span,.09f,.10f);
                    for(int i=0;i<=parts;i++) Box(0x46615C,Alloy,Mathf.Lerp(west+.2f,inner-.2f,i/(float)parts),floor+1.42f,s*1.92f,.14f,2.84f,.14f);
                    Box(0xA9A79F,Cement,s*17.6f,low*.5f,0,1.2f,low,2.2f);
                    lamps.Glow(At(s*8,floor+2,0),0xFFEBC6,12,21);
                }
                const int cuts=5;
                Vector3 P(int i,float x) { float u=2f*i/cuts-1;return At(x,floor+2.84f+.7f*(1-u*u),u*2.5f); }
                for(int i=0;i<cuts;i++) shell.Quad(P(i,west-.3f),P(i,inner),P(i+1,inner),P(i+1,west-.3f),true);
                shell.Coat(0x3F7A6C,Alloy);
                for(int i=0;i<parts;i++) Box(0xFFF2D6,Light,Mathf.Lerp(west,inner,(i+.5f)/parts),floor+2.95f,0,2.4f,.07f,.18f);
                // The lift.
                Box(0x6E8A8C,Tinted,west+1.5f,(floor+3.4f)*.5f,0,2.7f,floor+3.4f,2.9f);
                for(int s=-1;s<=1;s+=2)
                    for(int t=-1;t<=1;t+=2) Box(0x55646A,Alloy,west+1.5f+s*1.36f,(floor+3.4f)*.5f,t*1.46f,.16f,floor+3.4f,.16f);
                Box(0xFFF1DC,Light,west+1.5f,2.5f,0,2.2f,.12f,3);
                Box(0xFFF1DC,Light,west+1.5f,floor+2.6f,0,2.2f,.12f,3);
                Box(0x3F7A6C,Alloy,west+1.5f,floor+3.5f,0,3.2f,.24f,3.4f);
                lamps.Glow(At(west+1.5f,2.6f,2.4f),0xFFF1DC,10,14);
                for(int s=-1;s<=1;s+=2) Board(At(0,low+.34f,s*2.12f),lot.Face*s,5.6f,1.16f,.12f,CitySigns.Heights[3],Enamel41,0x0E7F4B,false,false);
            }
        }
    }
}
