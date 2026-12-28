using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Original buildings around the two great crossings. Their fronts look at the people who
        // wait there: shops below, wall-sized displays above and names on the roofs.
        sealed partial class MarketBuilder
        {
            public void Corner(CrossingLayout.Building plan)
            {
                lot=plan.Lot;seed=lot.Seed;
                dice=new Dice(seed*31+7);
                switch(plan.Kind)
                {
                    case CrossingLayout.Plot.Drum:RoundTower();break;
                    case CrossingLayout.Plot.Cube:GlassCube();break;
                    case CrossingLayout.Plot.Stack:StackedHalls();break;
                    case CrossingLayout.Plot.Prow:Prow();break;
                    default:TenantTower();Flanks();break;
                }
            }

            // A display in one piece, or one bent around a corner. Every part shows its share of the picture.
            void Show(Vector3 centre,Vector3 face,float w,float h,int tint,int id,float from=0,float to=1,float whole=0)
            {
                Elevation(centre,face,w,h,tint,Screen,1,1,id);
                if(whole<=0) whole=w;
                int bays=Mathf.Clamp(Mathf.RoundToInt(whole/1.1f),3,31),rows=Mathf.Clamp(Mathf.RoundToInt(h*bays/whole),3,60);
                float k=2*((id&31)+32*bays);
                shell.Grid(tint,Screen,k+from,k+to,2*rows,2*rows+1,2*rows+1);
            }

            // The side walls of the slim houses look at the crossing and at the roads that lead to it.
            // Windows, and on top of them a display, a painted wall or a stack of names.
            void Flanks()
            {
                float w=lot.Width,d=lot.Depth;
                const float floor=3.3f,low=4.4f,front=.7f;
                float h=lot.Floors*floor,deep=d+front-.1f,mid=front-deep*.5f;
                var node=CityRoads.Node(lot.Name[9]);
                var from=lot.Front-node;from.y=0;
                float along=Mathf.Abs(Vector3.Dot(from,lot.Across));
                for(int s=-1;s<=1;s+=2)
                {
                    var side=lot.Across*s;
                    bool inner=Vector3.Dot(side,from)<0;
                    // The neighbour covers this wall.
                    if(!inner && along<80 || inner && along>80 && !Alone) continue;
                    int k=seed*3+(inner?0:5),tint=Tubes[(k+2)%8];
                    var wall=At(s*(w*.5f+.07f),low+h*.5f,mid);
                    Elevation(wall,side,deep,h,Skin(k%2==0?0x474E57:0x5B534C,k),k%2==0?Curtain:Homes,Mathf.RoundToInt(deep/2.6f),lot.Floors,k);
                    Vector3 Out(float z,float y,float off)=>At(s*(w*.5f+off),y,z);
                    int look=k%3;
                    if(look==0)
                    {
                        float sw=8.8f,sh=Mathf.Min(13,h*.52f),y=low+h-1.4f-sh*.5f;
                        shell.Box(Out(mid,y,.3f),side,new Vector3(sw+.7f,sh+.7f,.45f));shell.Coat(0x14181D,Alloy);
                        Show(Out(mid,y,.55f),side,sw,sh,tint,k+3);
                        lamps.Glow(Out(mid,y-sh*.3f,6),tint,26,34);
                    }
                    else if(look==1)
                    {
                        // A name from the roof down to the shops, and small plates beside it.
                        float tall=h*.86f;
                        Board(Out(front-1.9f,low+h*.52f,.3f),side,2.5f,tall,.34f,Trade(2,k*2+1),Neon,tint,true,false,tint);
                        lamps.Glow(Out(front-1.9f,low+h*.35f,5),tint,22,30);
                        for(int f=1;f<lot.Floors;f+=2)
                        {
                            int finish=f%4==1?Lightbox40:Enamel41;
                            Board(Out(mid-1.6f,low+(f+.5f)*floor,.22f),side,6.4f,floor*.62f,.22f,Trade(2,k+f*3),finish,Ink4(finish,k+f),false,false);
                        }
                    }
                    else
                    {
                        float y=low+h-1.2f;
                        Board(Out(mid,y-2.9f,.24f),side,9.6f,5.6f,.3f,Trade(2,k+7),Enamel41,Faces[k%8],false,false);
                        Board(Out(mid,y-8.2f,.24f),side,9.6f,3.6f,.3f,Trade(2,k+12),Lightbox40,Ink4(Lightbox40,k),false,false);
                        for(int i=-1;i<=1;i+=2) { shell.Box(Out(mid+i*3,y+.4f,1),side,new Vector3(.4f,.16f,1.3f));shell.Coat(0x20262F,Alloy); }
                        lamps.Glow(Out(mid,y-5,6),0xFFE9CC,20,30);
                    }
                }
            }
            // Only one house stands on each road where two roads meet at a sharp angle.
            bool Alone
            {
                get
                {
                    foreach(var b in CrossingLayout.Buildings(lot.Name[9]))
                        if(b.Lot.Name==lot.Name && b.Kind==CrossingLayout.Plot.Prow) return true;
                    return false;
                }
            }

            void Crown(float y,float z,float w,float h,int k)
            {
                string word=CitySigns.Towers[k%CitySigns.Towers.Length];
                int tint=Tubes[(k*3+1)%8];
                Board(At(0,y+1.1f+h*.5f,z),lot.Face,w,h,.5f,word,k%2==0?Neon:Enamel41,k%2==0?tint:Faces[k%8],false,true,tint);
                int posts=Mathf.Max(2,Mathf.RoundToInt(w/5));
                for(int i=0;i<=posts;i++)
                {
                    float x=(i/(float)posts-.5f)*w*.92f;
                    Rod(shell,At(x,y,z-.6f),At(x,y+h+1,z-.45f),.16f,Iron);
                    Rod(shell,At(x,y,z-2.6f),At(x,y+h*.7f,z-.5f),.1f,Iron);
                }
                lamps.Glow(At(0,y+2,z+3),tint,18,34);
            }

            // Round glass tower with a display that follows its curve.
            void RoundTower()
            {
                const int sides=24;
                const float step=360f/sides,low=6.6f,floor=3.7f;
                float r=lot.Width*.5f,h=lot.Floors*floor,top=low+h;
                var core=At(0,0,-r);
                int skin=Skin(0x4A5964,seed),tint=Tubes[(seed+3)%8];
                Vector3 Out(float i)=>Quaternion.AngleAxis(i*step,Up)*lot.Face;
                float Span(float radius)=>2*radius*Mathf.Sin(step*.5f*Mathf.Deg2Rad);
                float Flat(float radius)=>radius*Mathf.Cos(step*.5f*Mathf.Deg2Rad);
                void Band(float y,float height,float radius,int rgb,int finish)
                {
                    for(int i=0;i<sides;i++)
                    {
                        var n=Out(i+.5f);
                        Panel(shell,core+n*Flat(radius)+Up*(y+height*.5f),n,Span(radius),height,rgb,finish);
                    }
                }
                void Ring(float y,float inner,float outer,int rgb,int finish)
                {
                    for(int i=0;i<sides;i++)
                    {
                        Vector3 a=Out(i),b=Out(i+1);
                        shell.Quad(core+a*inner+Up*y,core+a*outer+Up*y,core+b*outer+Up*y,core+b*inner+Up*y,true);
                        shell.Coat(rgb,finish);
                    }
                }
                for(int i=0;i<sides;i++)
                {
                    var n=Out(i+.5f);
                    var mid=core+n*Flat(r);
                    Panel(shell,mid+Up*3,n,Span(r)-.24f,5.6f,Glass[(seed+i)%5],i%3==1?Dining:Display,(seed+i*7)%97);
                    Panel(shell,mid-n*.05f+Up*(low*.5f),n,Span(r)+.02f,low,0x3A424B,Alloy);
                    Elevation(mid+Up*(low+h*.5f),n,Span(r),h,skin,Curtain,2,lot.Floors,seed+i%3);
                    // Slim fins break up the round wall.
                    if(i%2==0) { shell.Box(core+Out(i)*(r+.16f)+Up*(low+h*.5f),Out(i),new Vector3(.16f,h,.5f));shell.Coat(0x8C979E,Alloy); }
                }
                Ring(low-.35f,r,r+2.3f,0x222932,Alloy);
                Band(low-.35f,.7f,r+2.3f,0x222932,Alloy);
                Band(low-.12f,.16f,r+2.34f,tint,Light);
                Ring(low+.35f,r,r+2.3f,0x222932,Alloy);
                // The display, ten panes wide.
                const int from=-5,to=5;
                const float tall=15;
                float wide=r+.75f,whole=Span(wide)*(to-from),y0=low+2.4f;
                for(int i=from;i<to;i++)
                {
                    var n=Out(i+.5f);
                    // Seen from the crossing the picture runs from left to right.
                    float left=(to-1-i)/(float)(to-from),right=(to-i)/(float)(to-from);
                    Show(core+n*Flat(wide)+Up*(y0+tall*.5f),n,Span(wide),tall,tint,seed+1,left,right,whole);
                    foreach(float y in new[]{y0-.3f,y0+tall})
                    {
                        Panel(shell,core+n*Flat(wide+.05f)+Up*(y+.15f),n,Span(wide+.05f),.3f,0x14181D,Alloy);
                        shell.Quad(core+Out(i)*(r-.1f)+Up*(y+.15f),core+Out(i)*(wide+.05f)+Up*(y+.15f),core+Out(i+1)*(wide+.05f)+Up*(y+.15f),core+Out(i+1)*(r-.1f)+Up*(y+.15f),true);
                        shell.Coat(0x14181D,Alloy);
                    }
                }
                for(int i=-1;i<=1;i++) lamps.Glow(core+Out(i*3.4f)*(r+8)+Up*(y0+3),tint,42,48);
                // Rings of light, closer together towards the top.
                foreach(float share in new[]{.62f,.76f,.87f,.95f}) Band(low+h*share,.22f,r+.3f,0xEAF6FF,Light);
                Ring(top,0,r+.4f,0x5C6064,Cement);
                Band(top,1.2f,r+.4f,0x39424C,Alloy);
                Band(top+1.2f,6.2f,r*.72f,skin,Side);
                Ring(top+7.4f,0,r*.72f,0x5C6064,Cement);
                float z=-r+r*.80f;
                Crown(top+1.2f,z,Mathf.Min(17,r*1.25f),4.2f,seed);
                Rod(shell,core+Up*(top+7),core+Up*(top+26),.42f,Iron);
                for(int i=1;i<4;i++) { shell.Box(core+Up*(top+7+i*6),lot.Face,new Vector3(.6f,.5f,.6f));shell.Coat(0xFF2B24,Light); }
            }

            // Three floors of shops, then a wall that is one display from corner to corner.
            void GlassCube()
            {
                float w=lot.Width,d=lot.Depth;
                const float low=5.8f;
                float h=lot.Floors*3.8f,top=low+h,front=1.1f;
                int tint=Tubes[(seed+5)%8];
                Volume(0,0,-.02f,w,low,d-.04f,0x3D434B,Side,4,1,seed);
                Shops(w-.3f,low,2);
                Volume(0,low,front,w,h,d+front-.1f,Skin(0x35404B,seed),Curtain,Mathf.RoundToInt(w/2.4f),lot.Floors,seed,Curtain);
                Level(0,low+.01f,front*.5f,w,front,0x8C9094,Cement,false);
                Box(0x20252C,Alloy,0,low+.1f,1.9f,w,.5f,2.8f);
                Box(tint,Light,0,low+.1f,3.33f,w*.98f,.12f,.05f);
                float sw=w*.80f,sh=h*.62f,y=low+h*.52f;
                Box(0x14181D,Alloy,0,y,front+.35f,sw+.8f,sh+.8f,.7f);
                Show(At(0,y,front+.74f),lot.Face,sw,sh,tint,seed+2);
                for(int s=-1;s<=1;s+=2)
                {
                    // Tall displays around both corners, for the roads that come in beside it.
                    var side=lot.Across*s;
                    float tall=h*.80f;
                    var at=At(s*(w*.5f+.3f),low+h*.5f,-6.2f);
                    shell.Box(at,side,new Vector3(9.6f,tall+.8f,.6f));shell.Coat(0x14181D,Alloy);
                    Show(at+side*.34f,side,8.8f,tall,Tubes[(seed+s+6)%8],seed+5+s);
                    lamps.Glow(at+side*7,Tubes[(seed+s+6)%8],26,34);
                    Board(At(s*(w*.5f-1.5f),y,front+1.5f),lot.Across,2.3f,h*.8f,.34f,Trade(2,seed+s+4),Neon,Tubes[(seed+s+9)%8],true,true,Tubes[(seed+s+9)%8]);
                    lamps.Glow(At(s*w*.27f,y-sh*.2f,front+9),tint,46,50);
                    lamps.Glow(At(s*w*.3f,low+1,front+5),0xFFE6C8,18,26);
                }
                Crown(top,front-1.4f,w*.46f,4.4f,seed+1);
                Box(0x8E9296,Cement,0,top+.35f,front-.15f,w,.7f,.2f);
                Volume(w*.2f,top,-d*.4f,12,4,9,0x596068,Side,3,1,seed+3);
            }

            // Three halls on top of each other, each one set a little to the side.
            void StackedHalls()
            {
                float w=lot.Width,d=lot.Depth;
                const float low=5.8f,floor=3.6f;
                Volume(0,0,-.02f,w,low,d-.04f,0x3D434B,Side,4,1,seed);
                Shops(w-.3f,low,2);
                float y=low;
                int[] floors={5,5,4};
                float[] wide={w,w*.84f,w*.62f},off={0,w*.08f,-w*.10f},front={1.2f,2.2f,.4f};
                for(int k=0;k<3;k++)
                {
                    float h=floors[k]*floor,x=off[k],z=front[k];
                    int tint=Tubes[(seed+k*3)%8];
                    Volume(x,y,z,wide[k],h,d+z-1-k*4,Skin(k==1?0x6A5B52:0x3A434D,seed+k),k==1?Homes:Curtain,Mathf.RoundToInt(wide[k]/2.5f),floors[k],seed+k,Curtain);
                    Level(x,y+.01f,z*.5f,wide[k],z+.01f,0x8C9094,Cement,false);
                    Box(tint,Light,x,y+.16f,z+.05f,wide[k],.14f,.1f);
                    float sw=wide[k]*(k==0?.42f:k==1?.66f:.40f),sh=h*(k==2?.86f:.70f),sx=x+(k==0?-wide[k]*.22f:k==1?wide[k]*.08f:0),sy=y+h*.53f;
                    Box(0x14181D,Alloy,sx,sy,z+.3f,sw+.7f,sh+.7f,.6f);
                    Show(At(sx,sy,z+.64f),lot.Face,sw,sh,tint,seed+k*2+1);
                    lamps.Glow(At(sx,sy-sh*.3f,z+7),tint,k==1?44:30,46);
                    if(k==0)
                    {
                        // Beside it a board for every floor.
                        for(int f=0;f<floors[0];f++)
                            Board(At(wide[0]*.26f,y+(f+.5f)*floor+.1f,z+.16f),lot.Face,wide[0]*.40f,floor*.82f,.24f,Trade(2,seed+f*3),f%2==0?Enamel41:Lightbox40,Ink4(f%2==0?Enamel41:Lightbox40,seed+f),false,false);
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        var side=lot.Across*s;
                        var at=At(x+s*(wide[k]*.5f+.22f),y+h*.5f,z-5.5f);
                        if(k==1)
                        {
                            shell.Box(at,side,new Vector3(8.4f,h*.82f,.44f));shell.Coat(0x14181D,Alloy);
                            Show(at+side*.25f,side,7.8f,h*.76f,Tubes[(seed+s+4)%8],seed+8+s);
                        }
                        else Board(at,side,1.9f,h*.8f,.3f,Trade(2,seed*3+k+s),Neon,Tubes[(seed+k+s+8)%8],true,false,Tubes[(seed+k+s+8)%8]);
                    }
                    y+=h;
                }
                Crown(y,-1,w*.42f,3.6f,seed+2);
                Box(0x7C8B94,Alloy,off[2]+3,y+1.4f,-d*.4f,4,2.8f,5);
            }

            // A thin tower that points at the crossing where two roads meet at a sharp angle.
            void Prow()
            {
                float w=lot.Width,d=lot.Depth;
                const float low=6.4f,floor=3.7f,nose=10;
                float h=lot.Floors*floor,top=low+h;
                int skin=Skin(0x53616C,seed),tint=Tubes[(seed+2)%8];
                Vector3[] plan={At(-nose*.5f,0,0),At(nose*.5f,0,0),At(w*.5f,0,-d),At(-w*.5f,0,-d)};
                var core=At(0,0,-d*.55f);
                for(int i=0;i<4;i++)
                {
                    Vector3 a=plan[i],b=plan[(i+1)%4],mid=(a+b)*.5f;
                    var n=Vector3.Cross(Up,b-a).normalized;
                    if(Vector3.Dot(n,mid-core)<0) n=-n;
                    float span=Vector3.Distance(a,b);
                    Elevation(mid+Up*(low+h*.5f),n,span,h,skin,Curtain,Mathf.Max(3,Mathf.RoundToInt(span/2.4f)),lot.Floors,seed+i);
                    Panel(shell,mid+Up*(low*.5f),n,span,low,0x39414A,Alloy);
                    int panes=Mathf.Max(2,Mathf.RoundToInt(span/4.4f));
                    var along=(b-a)/span;
                    for(int k=0;k<panes;k++)
                        Panel(shell,a+along*((k+.5f)*span/panes)+n*.06f+Up*2.9f,n,span/panes-.4f,5.2f,Glass[(k+seed+i)%5],k%2==0?Display:Dining,(seed+k*5+i)%97);
                    shell.Quad(core+Up*top,a+Up*top,b+Up*top,core+Up*top,true);shell.Coat(0x5C6064,Cement);
                    foreach(float y in new[]{low-.2f,top})
                    {
                        shell.Box(mid+Up*y+n*(y<top?.7f:0),n,new Vector3(span+.6f,.5f,y<top?1.4f:.5f));shell.Coat(0x20262F,Alloy);
                    }
                    shell.Box(mid+Up*(low-.2f)+n*1.42f,n,new Vector3(span,.12f,.05f));shell.Coat(tint,Light);
                    if(i%2==0) continue;
                    // Names down both long sides, readable from the roads.
                    var at=Vector3.Lerp(i==1?a:b,i==1?b:a,.16f)+n*1.3f+Up*(low+h*.46f);
                    Board(at,Vector3.Cross(n,Up),2.4f,h*.62f,.34f,Trade(2,seed+i),Neon,Tubes[(seed+i+3)%8],true,true,Tubes[(seed+i+3)%8]);
                    lamps.Glow(at+n*4-Up*12,Tubes[(seed+i+3)%8],20,34);
                }
                float sh=h*.56f,sy=low+4+sh*.5f;
                Box(0x14181D,Alloy,0,sy,.3f,nose-.6f,sh+.6f,.6f);
                Show(At(0,sy,.64f),lot.Face,nose-1.2f,sh,tint,seed+4);
                lamps.Glow(At(0,sy-sh*.3f,8),tint,48,50);
                Board(At(0,low+4+sh+3,.4f),lot.Face,nose-.6f,3,.4f,CitySigns.Towers[(seed+5)%8],Enamel41,0x12324E,false,false);
                Rod(shell,core+Up*top,core+Up*(top+17),.34f,Iron);
                shell.Box(core+Up*(top+17),lot.Face,new Vector3(.5f,.5f,.5f));shell.Coat(0xFF2B24,Light);
            }

            // ---- On the pavement ---------------------------------------------------------

            void Stand(CrossingLayout.Corner corner,float r)
            {
                seed=(corner.Node=='E'?71:113)+corner.Index*17;
                lot=new MarketLot(corner.Centre+corner.Way*r+Up*.17f,-corner.Way,0,0,0,seed,"Crossing",0);
                dice=new Dice(seed);
            }

            public void Forecourt(CrossingLayout.Corner corner)
            {
                Stand(corner,59);
                if(corner.Open>110) return;
                for(int s=-1;s<=1;s+=2)
                {
                    Box(0x3A3E42,Alloy,s*15.2f,.02f,-.6f,1.6f,.05f,1.6f);
                    Grow(At(s*15.2f,0,-.6f),Young,1.05f,seed+s);
                    // Drinks from machines, a bin beside them.
                    for(int k=0;k<2;k++)
                    {
                        float x=s*(9.2f+k*1.25f);
                        Box(k==0?0xD9E2E8:0xB3262A,Alloy,x,.95f,-3.1f,1.1f,1.9f,.8f);
                        Pane(x,1.25f,-2.68f,.94f,1.05f,k==0?0xBFE8FF:0xFFE2C8,Display,seed+k*3);
                    }
                    Box(0x39434E,Alloy,s*12,.45f,-3.05f,.6f,.9f,.6f);
                }
            }

            public void Refuge(CrossingLayout.Corner corner)
            {
                Stand(corner,87);
                Box(0x20262F,Alloy,0,2.6f,0,1.5f,5.2f,.5f);
                Box(0x43D9FF,Light,0,5.3f,0,1.56f,.12f,.56f);
                Board(At(0,3.1f,.1f),lot.Face,1.3f,3.6f,.5f,CitySigns.Boards[4],Lightbox40,0x155FB5,true,true);
                for(int k=0;k<4;k++) Bush(At((k-1.5f)*.8f,.3f,-3.4f),.7f,.9f,seed+k,k%2==0?0x55783C:0x47683A);
                lamps.Glow(At(0,3,3),0x9FE2FF,9,16);
            }

            // Trees, a clock, a way down to the trains and a small bronze fox where people meet.
            public void StationGarden(CrossingLayout.Corner corner)
            {
                Stand(corner,58.3f);
                foreach(float x in new[]{-15.6f,-11.5f,-7.4f,15.6f})
                {
                    Box(0x6B6F73,Tile,x,.27f,0,2.1f,.55f,2.1f);
                    Box(0x8A7056,Timber,x,.58f,0,2.4f,.08f,2.4f);
                    Grow(At(x,.55f,0),Pruned,.86f,seed+(int)x);
                    Box(0xFFE0B0,Light,x,.52f,1.23f,1.9f,.05f,.04f);
                    lamps.Glow(At(x,1.1f,1.8f),0xFFD9A8,5,9);
                }
                Fox(.4f);
                // The clock.
                Rod(shell,At(4.4f,0,.6f),At(4.4f,4.1f,.6f),.17f,0x2C343E);
                Box(0x2C343E,Alloy,4.4f,4.5f,.6f,1.15f,1.15f,.36f);
                for(int s=-1;s<=1;s+=2)
                {
                    var face=lot.Face*s;
                    var c=At(4.4f,4.5f,.6f)+face*.2f;
                    Panel(shell,c,face,.98f,.98f,0xFFF3DC,Light);
                    var r=Vector3.Cross(Up,face);
                    for(int i=0;i<12;i++)
                    {
                        var way=Quaternion.AngleAxis(i*30,face)*Up;
                        shell.Box(c+way*.4f+face*.01f,face,new Vector3(.05f,.05f,.02f));shell.Coat(Ink,Alloy);
                    }
                    // Five to midnight.
                    Rod(shell,c+face*.03f,c+face*.03f+Up*.27f-r*.02f,.05f,Ink);
                    Rod(shell,c+face*.03f,c+face*.03f+Quaternion.AngleAxis(-30*s,face)*Up*.38f,.035f,Ink);
                }
                // Stairs under a glass roof.
                const float gate=10.6f;
                Box(0x2A313A,Alloy,gate,.55f,-1.55f,5.4f,1.1f,.12f);
                foreach(int s in new[]{-1,1})
                {
                    Box(0x2A313A,Alloy,gate+s*2.65f,.55f,0,.12f,1.1f,3.2f);
                    foreach(float z in new[]{-1.5f,1.5f}) Box(0xAEB9C2,Alloy,gate+s*2.65f,1.5f,z,.14f,3,.14f);
                }
                Box(0xBCD9E6,Tinted,gate,3.05f,.1f,6.2f,.1f,4);
                Box(0xFFF0D6,Light,gate,2.96f,0,4.6f,.05f,.3f);
                Box(0x12161B,Tile,gate,.05f,0,5.1f,.06f,3);
                for(int k=0;k<5;k++) Box(0x868B90,Tile,gate-2+k*.9f,.09f,0,.1f,.05f,3);
                Board(At(gate,3.62f,1.9f),lot.Face,5.4f,.86f,.2f,corner.Node=='E'?"NEON CROSS":"GLASS MILE",Lightbox40,0x155FB5,false,true);
                lamps.Glow(At(gate,2.5f,.8f),0xFFF0D6,12,16);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(0x8A7056,Timber,s*2.9f-.4f,.46f,1.1f,1.9f,.09f,.5f);
                    Box(0x2C343E,Alloy,s*2.9f-.4f,.22f,1.1f,1.6f,.42f,.1f);
                }
            }

            void Fox(float z)
            {
                const int bronze=0xA8794A;
                Box(0x7E8286,Tile,0,.45f,z,1.5f,.9f,1.9f);
                Box(0x5E6266,Tile,0,.06f,z,2.3f,.14f,2.7f);
                Box(0xE9C58E,Alloy,0,.55f,z+.96f,.8f,.26f,.03f);
                // Sitting upright, tail around its paws, looking at the crossing.
                Vector3 P(float x,float y,float f)=>At(x,.9f+y,z+f);
                void Limb(Vector3 a,Vector3 b,float ra,float rb) => shell.Limb(a,b,ra,rb,8,bronze,Alloy,0);
                Limb(P(0,.02f,-.42f),P(0,.34f,-.36f),.27f,.27f);
                Limb(P(0,.32f,-.38f),P(0,.78f,-.10f),.27f,.17f);
                Limb(P(0,.76f,-.12f),P(0,.98f,.0f),.17f,.12f);
                Limb(P(0,.98f,-.08f),P(0,1.10f,.12f),.10f,.155f);
                Limb(P(0,1.10f,.10f),P(0,1.05f,.27f),.155f,.085f);
                Limb(P(0,1.05f,.26f),P(0,1.00f,.44f),.08f,.03f);
                for(int s=-1;s<=1;s+=2)
                {
                    Limb(P(s*.09f,1.18f,.06f),P(s*.13f,1.40f,.03f),.065f,.008f);
                    Limb(P(s*.10f,.66f,.02f),P(s*.10f,.0f,.12f),.075f,.05f);
                    Limb(P(s*.10f,.04f,.08f),P(s*.10f,.03f,.24f),.055f,.04f);
                    Limb(P(s*.20f,.20f,-.36f),P(s*.23f,.05f,.02f),.14f,.06f);
                }
                Limb(P(.05f,.10f,-.62f),P(.30f,.10f,-.44f),.07f,.12f);
                Limb(P(.30f,.10f,-.46f),P(.38f,.10f,-.05f),.12f,.10f);
                Limb(P(.38f,.10f,-.07f),P(.24f,.09f,.26f),.10f,.02f);
                lamps.Glow(At(0,2.6f,z+2.2f),0xFFE2B8,8,10);
            }

            public void DeckName(Vector3 at)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    var n=Vector3.forward*s;
                    Board(at+n*15.1f,n,21,1.35f,.24f,"NEON CROSS",Neon,0xFF5DAA,false,false,0xFF5DAA);
                    foreach(int j in new[]{-1,1}) { Board(at+n*15.1f+Vector3.right*(j*17),n,9,1.1f,.2f,j<0?"GLASS MILE":"夜市",Dots,0xFFB23A,false,false); }
                    lamps.Glow(at+n*18-Up*1.5f,0xFF5DAA,24,36);
                }
            }
        }
    }
}
