using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Tokyo's entertainment blocks near Neon Cross, giving way to a business
        // district like Hong Kong's towards the water. All designs are original.
        sealed partial class MarketBuilder
        {
            // Every floor has its own business and its own sign.
            void TenantTower()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,wall=Skin(seed%3==0?0x5E6468:seed%3==1?0xB9B4AA:0x3E444C,seed);
                const float floor=3.3f,low=4.4f;
                float h=n*floor,front=.7f,top=low+h;
                bool glassy=seed%4!=1;
                Volume(0,0,-.02f,w,low,d-.04f,0x55585C,Side,2,1,seed);
                Shops(w-.2f,low,2);
                Volume(0,low,front,w,h,d+front-.1f,wall,glassy?Curtain:Homes,Mathf.Max(2,Mathf.RoundToInt(w/(glassy?2.2f:2.7f))),n,seed);
                Level(0,low+.01f,front*.5f,w,front,0x8C9094,Cement,false);
                float s=seed%2==0?-1:1,edge=s*(w*.5f-.28f);
                // The stack of tenants beside the stairs. Both directions can read it.
                Box(0x2A2F36,Alloy,edge,low+h*.5f+.2f,front+.16f,.4f,h+.4f,.32f);
                for(int f=0;f<n;f++)
                {
                    int k=seed+f*5,finish=k%4==0?Neon:k%4==1?Lightbox40:Enamel41,rgb=Ink4(finish,k/2);
                    float y=low+(f+.5f)*floor+.1f;
                    Board(At(edge,y,front+1.36f),lot.Across,2.1f,floor*.88f,.26f,Trade(2,k*3+1),finish,rgb,false,true,finish==Neon?rgb:0);
                    if(f%3==1) lamps.Glow(At(edge,y,front+2.6f),finish==Lightbox40?0xFFEBCB:rgb,9,18);
                    // Some tenants also take the full width of their window.
                    if((k+f)%3!=0) continue;
                    int face=(k/2)%3==0?Neon:(k/2)%3==1?Enamel41:Dots,ink=Ink4(face,k);
                    Board(At(-s*.3f,low+f*floor+.52f,front+.14f),lot.Face,w-1.5f,.98f,.2f,Trade(2,k*7+2),face,ink,false,false);
                }
                Box(0x8E9296,Cement,0,top+.4f,front-.15f,w,.8f,.2f);
                if(seed%3!=2)
                {
                    int rgb=Tubes[(seed/2)%8];
                    float tall=dice.Between(3.4f,5.2f);
                    Board(At(0,top+1.4f+tall*.5f,front-.5f),lot.Face,w*.94f,tall,.4f,Trade(2,seed*5),seed%2==0?Neon:Enamel41,seed%2==0?rgb:Faces[seed%8],false,true,rgb);
                    for(int i=-1;i<=1;i++) Rod(shell,At(i*w*.36f,top,front-.9f),At(i*w*.36f,top+tall+1,front-.8f),.14f,Iron);
                    lamps.Glow(At(0,top+2,front+2),rgb,14,26);
                }
                Box(0x7C8B94,Alloy,w*.2f,top+1.1f,-d*.5f,2,2.2f,3);
            }

            // Shops below a display that fills the wall. Pictures move slowly and
            // stop when flashes are reduced in the options.
            void ScreenHall()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors;
                const float low=5.6f;
                float h=n*3.5f,top=low+h,front=.8f;
                int tint=Tubes[seed%8];
                Volume(0,0,-.02f,w,low,d-.04f,0x3D434B,Side,4,1,seed);
                Shops(w-.3f,low,2);
                Volume(0,low,front,w,h,d+front-.1f,Skin(0x39414A,seed),Curtain,Mathf.RoundToInt(w/2.5f),n,seed);
                Level(0,low+.01f,front*.5f,w,front,0x8C9094,Cement,false);
                Box(0x20252C,Alloy,0,low+.1f,1.5f,w,.5f,2.6f);
                Box(tint,Light,0,low+.1f,2.83f,w*.98f,.12f,.05f);
                float sw=w*.80f,sh=h*.74f,y=low+h*.53f,x=(seed%2==0?-1:1)*w*.07f;
                Box(0x14181D,Alloy,x,y,front+.35f,sw+.7f,sh+.7f,.7f);
                Elevation(At(x,y,front+.72f),lot.Face,sw,sh,tint,Screen,Mathf.RoundToInt(sw/1.1f),Mathf.RoundToInt(sh/1.1f),seed);
                lamps.Glow(At(x,y-sh*.2f,front+7),tint,46,46);
                lamps.Glow(At(x,low+1,front+5),tint,18,28);
                float ex=-Mathf.Sign(x)*(w*.5f-.4f);
                Board(At(ex,low+h*.5f,front+1.4f),lot.Across,2.3f,h*.84f,.34f,Trade(2,seed+1),Neon,Tubes[(seed+3)%8],true,true,Tubes[(seed+3)%8]);
                Board(At(0,top+2.1f,front-.4f),lot.Face,w*.62f,3,.5f,Trade(2,seed*3),seed%2==0?Enamel41:Neon,seed%2==0?Faces[seed%8]:tint,false,true,tint);
                Box(0x8E9296,Cement,0,top+.35f,front-.15f,w,.7f,.2f);
                Box(0x7C8B94,Alloy,-w*.2f,top+1.4f,-d*.5f,4,2.8f,5);
            }

            // Trees stand where the paving allows, in pits, planters or not at all.
            void Trees(float z,int count)
            {
                var row=new Dice(seed*17+3);
                // One forecourt is planted at one time, so its trees share a kind.
                bool green=row.Chance(.45f),planters=row.Chance(.5f);
                float room=lot.Width-3,step=room/count;
                for(int i=0;i<count;i++)
                {
                    float x=((i+.5f)/count-.5f)*room+row.Between(-.24f,.24f)*step,at=z+row.Between(-.5f,.35f);
                    float roll=row.Next(),size=row.Between(.84f,1.16f);
                    if(roll<.16f)
                    {
                        // A long bed of low plants takes the place of a tree.
                        Box(0x6B6F73,Tile,x,.36f,at,3.4f,.5f,1.3f);
                        for(int j=0;j<4;j++) Bush(At(x+(j-1.5f)*.8f,.78f,at),.62f,.9f,seed+i*7+j,j%2==0?0x55783C:0x47683A);
                        continue;
                    }
                    if(planters)
                    {
                        Box(0x6B6F73,Tile,x,.42f,at,1.9f,.6f,1.9f);
                        for(int j=0;j<3;j++) Bush(At(x+(j-1)*.52f,.86f,at+(j%2)*.4f-.2f),.42f,.8f,seed+i*5+j,0x4F7238);
                        Box(0xFFE0B0,Light,x+.7f,.78f,at+.7f,.16f,.1f,.16f);
                    }
                    else Box(0x3A3E42,Alloy,x,.135f,at,1.5f,.05f,1.5f);
                    var foot=At(x,planters?.6f:.08f,at);
                    int k=seed*5+i*13;
                    if(roll<.30f) Grow(foot,Young,size*1.1f,k);
                    else if(green) Grow(foot,Evergreen,size*1.08f,k);
                    else Grow(foot,Avenue,size*1.08f,k);
                }
            }

            void OfficeTower()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,shape=seed%4;
                int skin=Skin(OfficeSkins[(seed*5+seed/7)%OfficeSkins.Length],seed);
                const float floor=3.7f,lobby=8.4f,set=-3;
                float h=n*floor,tw=w-3,td=d-6;
                // Lobby glass with a lit ceiling and a stone frame.
                Box(0x8F8A80,Tile,0,lobby*.5f,set-.8f-td*.5f,tw-.6f,lobby,td);
                int panes=Mathf.RoundToInt(tw/4.4f);
                for(int i=0;i<panes;i++)
                {
                    float x=((i+.5f)/panes-.5f)*(tw-1);
                    Pane(x,3.7f,set-.36f,tw/panes-.36f,6.9f,seed%3==0?0xFFD9A8:seed%3==1?0xFFEBD2:0xE6F2FF,Lobby,seed%40+i);
                    Column((i/(float)panes-.5f)*(tw-1),set-.1f,0,lobby,.5f,0xB9B2A4);
                }
                Box(0x32383F,Alloy,0,lobby-.5f,set+1.1f,tw*.52f,.36f,3.4f);
                Box(0xFFF0D6,Light,0,lobby-.72f,set+1.1f,tw*.48f,.06f,2.9f);
                lamps.Glow(At(-tw*.22f,5.6f,set+2.6f),0xFFE9CC,26,28);
                lamps.Glow(At(tw*.22f,5.6f,set+2.6f),0xFFE9CC,26,28);
                Board(At(0,lobby+1,set+.4f),lot.Face,tw*.46f,1.35f,.24f,CitySigns.Towers[seed%8],Enamel41,seed%2==0?0x12324E:0x20303A,false,false);
                Trees(2.3f,2+dice.Pick(3));
                int bays=Mathf.RoundToInt(tw/2.3f);
                float roof=lobby+h;
                if(shape==1)
                {
                    // Three setbacks.
                    int a=Mathf.RoundToInt(n*.45f),b=Mathf.RoundToInt(n*.32f),c=n-a-b;
                    Volume(0,lobby,set,tw,a*floor,td,skin,Curtain,bays,a,seed,Curtain);
                    Volume(tw*.06f,lobby+a*floor,set-2,tw*.8f,b*floor,td-4,skin,Curtain,Mathf.RoundToInt(bays*.8f),b,seed+1,Curtain);
                    Volume(tw*.12f,lobby+(a+b)*floor,set-4,tw*.58f,c*floor,td-8,skin,Curtain,Mathf.RoundToInt(bays*.58f),c,seed+2,Curtain);
                    Box(0xFFE6BE,Light,0,lobby+a*floor+.4f,set+.02f,tw,.16f,.1f);
                    Box(0xFFE6BE,Light,tw*.06f,lobby+(a+b)*floor+.4f,set-1.98f,tw*.8f,.16f,.1f);
                    Box(0xFFE6BE,Light,tw*.12f,roof+.4f,set-3.98f,tw*.58f,.3f,.1f);
                }
                else if(shape==2)
                {
                    // Two slabs with a lit slot between them.
                    for(int s=-1;s<=1;s+=2)
                        Volume(s*tw*.265f,lobby,set-(s>0?2.4f:0),tw*.46f,h*(s>0?1:.86f),td-(s>0?2.4f:0),skin,Curtain,bays/2,s>0?n:Mathf.RoundToInt(n*.86f),seed+s+3,Curtain);
                    Volume(0,lobby,set-3.4f,tw*.09f,h*.84f,td-6,0x9FD8E8,Side,1,n,seed+9);
                    Box(0x8FE4FF,Light,0,lobby+h*.42f,set-3.3f,.24f,h*.82f,.1f);
                    Box(0xE8F6FF,Light,tw*.265f,roof+.4f,set-2.38f,tw*.46f,.3f,.1f);
                }
                else if(shape==3)
                {
                    // Chamfered corners and a lantern on the roof.
                    float cut=tw*.17f,zb=set-td;
                    Vector3[] ring={At(-tw*.5f+cut,0,set),At(tw*.5f-cut,0,set),At(tw*.5f,0,set-cut),At(tw*.5f,0,zb+cut),
                        At(tw*.5f-cut,0,zb),At(-tw*.5f+cut,0,zb),At(-tw*.5f,0,zb+cut),At(-tw*.5f,0,set-cut)};
                    var core=At(0,0,set-td*.5f);
                    for(int i=0;i<8;i++)
                    {
                        var a=ring[i];var b=ring[(i+1)%8];
                        var mid=(a+b)*.5f;
                        var face=Vector3.Cross(Up,b-a).normalized;
                        if(Vector3.Dot(face,mid-core)<0) face=-face;
                        float span=Vector3.Distance(a,b);
                        Elevation(mid+Up*(lobby+h*.5f),face,span,h,skin,Curtain,Mathf.Max(1,Mathf.RoundToInt(span/2.3f)),n,seed+(i%2));
                        shell.Quad(core+Up*roof,a+Up*roof,b+Up*roof,core+Up*roof,true);
                        shell.Coat(0x5C6064,Cement);
                    }
                    Volume(0,roof,set-td*.28f,tw*.5f,6,td*.44f,0xBFE8F2,Curtain,6,1,seed+4,Curtain);
                    Box(0xBDEFFF,Light,0,roof+6.2f,set-td*.28f+.1f,tw*.5f,.3f,.1f);
                }
                else
                {
                    Volume(0,lobby,set,tw,h,td,skin,Curtain,bays,n,seed,Curtain);
                    for(int i=0;i<=4;i++)
                        Box(0x9AA4AA,Alloy,(i*.25f-.5f)*(tw-.3f),lobby+h*.5f,set+.35f,.3f,h,.9f);
                    for(int s=-1;s<=1;s+=2) Box(0xCFEFFF,Light,s*(tw*.5f-.15f),lobby+h*.5f,set+.84f,.1f,h,.08f);
                    Volume(0,roof,set-1.6f,tw*.8f,7,td-4,0x3C4650,Side,3,2,seed+3);
                    Board(At(0,roof+4,set-1.3f),lot.Face,tw*.6f,3.2f,.3f,CitySigns.Towers[(seed+3)%8],Neon,0xCFEFFF,false,false);
                }
                // Aviation lamp and mast.
                Rod(shell,At(tw*.1f,roof,set-td*.5f),At(tw*.1f,roof+15,set-td*.5f),.3f,Iron);
                Box(0xFF2B24,Light,tw*.1f,roof+15.2f,set-td*.5f,.5f,.5f,.5f);
            }

            // A glazed walkway from lobby to lobby over the whole road.
            public void Footbridge(CityBridge bridge,int id)
            {
                lot=new MarketLot(bridge.Road,bridge.Along,CityBridge.Half*2,0,0,id,"Bridge",0);
                seed=id;
                const float low=CityBridge.Clearance,deck=.7f,room=3;
                float span=CityBridge.Half*2;
                Box(0x8E9498,Alloy,0,low+deck*.5f,0,span,deck,4.4f);
                Box(0x596268,Alloy,0,low+deck+room+.16f,0,span,.32f,4.8f);
                Box(0xFFF1DA,Light,0,low+deck+room-.05f,0,span-1,.07f,.5f);
                for(int s=-1;s<=1;s+=2)
                {
                    int panes=12;
                    for(int i=0;i<panes;i++)
                    {
                        float x=((i+.5f)/panes-.5f)*span;
                        Panel(shell,At(x,low+deck+room*.5f,s*2.1f),lot.Face*s,span/panes-.14f,room-.1f,i%4==0?0xFFE7C4:0xF2F0E4,Room,7);
                    }
                    for(int i=0;i<=12;i++) Box(0x3A4249,Alloy,(i/12f-.5f)*(span-.2f),low+deck+room*.5f,s*2.16f,.16f,room,.16f);
                    Box(0x59D8F2,Light,0,low+.1f,s*2.22f,span,.1f,.05f);
                    // Piers stand behind the rail with a lift beside each.
                    Box(0xA9A79F,Cement,s*17.6f,low*.5f,0,1.5f,low,2.6f);
                    lamps.Glow(At(s*8,low+2,0),0xFFF0D8,10,20);
                }
                Board(At(0,low+.62f,2.42f),lot.Face,9.4f,.96f,.12f,"GLASS MILE",Dots,0xFFB23A,false,false);
                Board(At(0,low+.62f,-2.42f),-lot.Face,9.4f,.96f,.12f,"GLASS MILE",Dots,0xFFB23A,false,false);
            }
        }
    }
}
