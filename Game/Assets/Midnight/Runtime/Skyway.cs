using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // The Skyway: noise walls, large overhead boards and office windows level with the
    // deck. The city floor below closes the open cuts beside the road.
    internal sealed partial class QuayStreets
    {
        // Level city ground north of Glass Mile, where the bare land would lie below the sea.
        public const float CityFloor=-2.4f;
        static readonly Rect Floor=new Rect(1404,436,1756,420);
        float CityGround(Vector3 p)
        {
            float y=land.Elevation(p);
            return Floor.Contains(new Vector2(p.x,p.z))?Mathf.Max(y,CityFloor):y;
        }

        IEnumerable<int> SkywayTowers()
        {
            var ground=Paint("223049",17);
            Vector3 F(float x,float z)=>new Vector3(x,CityFloor,z);
            ground.Quad(F(Floor.xMin,Floor.yMin),F(Floor.xMin,Floor.yMax),F(Floor.xMax,Floor.yMax),F(Floor.xMax,Floor.yMin));
            var road=CityRoads.Between('D','F');
            var l=road.Line;
            int count=0;
            foreach(var tower in DistrictLayout.Backdrop(road))
            {
                var lot=tower.Lot;
                var middle=lot.Point(0,0,-lot.Depth*.5f);
                middle.y=CityGround(middle)-.2f;
                float deck=lot.Front.y;
                Tower(middle,lot.Face,lot.Width,tower.Height+deck-middle.y,lot.Depth,9,tower.Office,lot.Seed);
                if(DistrictLayout.Close(road,lot) && lot.Seed%5<2 && deck>7)
                {
                    var front=lot.Front;front.y=deck;
                    yard.Stand(front,lot.Face,lot.Seed);
                    yard.DeckBoard(Mathf.Min(lot.Width-3,13));
                }
                if(++count%7==0) { Settle();yield return 0; }
            }
            Settle();
            // Long screens of three kinds, with open stretches between them for the view.
            var dice=new Dice(4711);
            for(int side=-1;side<=1;side+=2)
            {
                float at=176+(side>0?64:0);
                int kind=side>0?1:0;
                while(at<l.Length-190)
                {
                    float to=Mathf.Min(at+dice.Between(84,170),l.Length-176);
                    int n=Mathf.Max(1,Mathf.RoundToInt((to-at)/4));
                    for(int i=0;i<n;i++)
                    {
                        float a=Mathf.Lerp(at,to,i/(float)n),b=Mathf.Lerp(at,to,(i+1f)/n);
                        yard.NoiseWall(l.Lane(a,side*14.42f),l.Lane(b,side*14.42f),-side*l.Side(a),-side*l.Side(b),kind%3,i==0?1:i==n-1?2:0,i);
                        if(i%40==39) Settle();
                    }
                    Settle();
                    kind++;
                    at=to+dice.Between(46,96);
                }
                yield return 0;
            }
            // Steel beams carry the deck between its piers.
            int parts=Mathf.CeilToInt((l.Length-320)/9);
            for(int i=0;i<parts;i++)
            {
                float a=Mathf.Lerp(160,l.Length-160,i/(float)parts),b=Mathf.Lerp(160,l.Length-160,(i+1f)/parts);
                if(l.At(a).y<4) continue;
                yard.DeckBeams(l.Lane(a,0),l.Lane(b,0),l.Side(a),l.Side(b),i);
                if(i%40==39) Settle();
            }
            Settle();
            // Boards over the road, for both directions.
            int number=0;
            for(float m=262;m<l.Length-230;m+=205)
            {
                yard.SkySign(l.At(m),Vector3.Cross(l.Side(m),Up).normalized,number++);
                Settle();
            }
            // Arrows on the outside of the bends, and emergency telephones.
            for(float m=190;m<l.Length-180;m+=8)
            {
                Vector3 a=l.Forward(m-22),b=l.Forward(m+22);
                a.y=b.y=0;
                float bend=Vector3.SignedAngle(a,b,Up);
                if(Mathf.Abs(bend)>4.2f)
                {
                    // The road turns right for a positive angle, so its outside is on the left.
                    int s=bend>0?-1:1;
                    yard.Chevron(l.Lane(m,s*14.2f),-s*l.Side(m),s>0);
                }
                if((int)(m/8)%37==5) yard.CallBox(l.Lane(m,-14.3f),l.Side(m),(int)m);
            }
            Settle();
            yield return 0;
        }

        sealed partial class MarketBuilder
        {
            // Four metres of screen above the barrier. The top leans over the road a little.
            public void NoiseWall(Vector3 a,Vector3 b,Vector3 inA,Vector3 inB,int kind,int end,int k)
            {
                Stand((a+b)*.5f,((inA+inB)*.5f).normalized,k);
                Vector3 P(bool first,float inward,float y)=>(first?a+inA*inward:b+inB*inward)+Up*y;
                void Strip(float y0,float z0,float y1,float z1,int rgb,int finish,float ribs)
                {
                    // Ribs run along the road, like the slats of a real sound screen.
                    shell.Quad(P(true,z0,y0),P(false,z0,y0),P(false,z1,y1),P(true,z1,y1));
                    if(ribs>0) shell.Grid(rgb,finish,0,ribs,0,1,1); else shell.Coat(rgb,finish);
                    shell.Quad(P(false,z0-.12f,y0),P(true,z0-.12f,y0),P(true,z1-.12f,y1),P(false,z1-.12f,y1));
                    if(ribs>0) shell.Grid(rgb,finish,0,ribs,0,1,1); else shell.Coat(rgb,finish);
                }
                float top;
                if(kind==0)
                {
                    Strip(1.02f,0,2.5f,0,0x9AA79E,RoofTile,2.2f);
                    Strip(2.5f,0,3.9f,0,0x9FC7C4,Tinted,0);
                    Strip(3.9f,0,4.62f,.34f,0xB9BEB6,Alloy,0);
                    top=4.62f;
                }
                else if(kind==1)
                {
                    Strip(1.02f,0,3.3f,0,k%9<2?0x6E8F94:0xA7A89C,RoofTile,3.2f);
                    Strip(3.3f,0,3.52f,0,0x2E6B66,Alloy,0);
                    top=3.52f;
                }
                else
                {
                    Strip(1.02f,0,1.9f,0,0x7D8C92,RoofTile,1.4f);
                    Strip(1.9f,0,3.2f,.02f,0x86AEB4,Tinted,0);
                    top=3.2f;
                }
                shell.Quad(P(true,kind==0?.34f:0,top),P(true,kind==0?.22f:-.12f,top),P(false,kind==0?.22f:-.12f,top),P(false,kind==0?.34f:0,top),true);
                shell.Coat(0xC3C7C0,Alloy);
                Girder(P(true,-.05f,-.4f),P(true,-.05f,kind==0?3.95f:top+.05f),.20f,0x6C777A,Alloy);
                if(end>0)
                {
                    bool first=end==1;
                    shell.Quad(P(first,0,1.02f),P(first,-.12f,1.02f),P(first,-.12f,kind==0?3.9f:top),P(first,0,kind==0?3.9f:top),true);
                    shell.Coat(0xE0A93A,Tile);
                }
            }

            public void DeckBeams(Vector3 a,Vector3 b,Vector3 sideA,Vector3 sideB,int k)
            {
                Stand(a,Vector3.forward,k);
                foreach(float x in new[]{-12.4f,-4.2f,4.2f,12.4f})
                    Girder(a+sideA*x-Up*2.42f,b+sideB*x-Up*2.42f,.62f,0x5E7C80,Alloy,1.5f);
                if(k%2==0) Girder(a-sideA*12.4f-Up*2.3f,a+sideA*12.4f-Up*2.3f,.35f,0x5E7C80,Alloy,.9f);
                // A drain pipe and a line of small service lamps below the edge.
                for(int s=-1;s<=1;s+=2)
                {
                    Rod(shell,a+sideA*(s*14.2f)-Up*1.95f,b+sideB*(s*14.2f)-Up*1.95f,.30f,0x8C979A);
                    if(k%3==0) { shell.Box(a+sideA*(s*14.78f)-Up*.9f,Vector3.Cross(sideA,Up),new Vector3(.08f,.16f,1.3f));shell.Coat(0x9FE3FF,Light); }
                }
            }

            static readonly string[] Ways={"KAIYO","TIDEMARK","EASTLIGHT","MERIDIAN","SORANO","HALCYON"};
            void Arrow(Vector3 tip,Vector3 n,Vector3 way,float size,int rgb,int finish)
            {
                var side=Vector3.Cross(n,way).normalized;
                Vector3 back=tip-way*size,neck=tip-way*(size*.46f);
                // Two halves of the head and a straight stem.
                shell.Quad(tip,neck-side*(size*.42f),neck,tip,true);shell.Coat(rgb,finish);
                shell.Quad(tip,neck,neck+side*(size*.42f),tip,true);shell.Coat(rgb,finish);
                shell.Quad(neck-side*(size*.13f),back-side*(size*.13f),back+side*(size*.13f),neck+side*(size*.13f),true);shell.Coat(rgb,finish);
            }

            // A steel portal with one large green board for each direction.
            public void SkySign(Vector3 centre,Vector3 forward,int k)
            {
                const float beam=8.6f,edge=15.5f;
                for(int way=-1;way<=1;way+=2)
                {
                    Stand(centre,forward*way,k*2+(way+1)/2);
                    if(way<0)
                    {
                        for(int s=-1;s<=1;s+=2)
                        {
                            Box(0x7C888C,Alloy,s*edge,3.9f,0,.52f,11.2f,.60f);
                            Box(0x7C888C,Alloy,s*(edge-.4f),-1,0,1.6f,.7f,1.1f);
                        }
                        foreach(float y in new[]{beam,beam+1.7f})
                            for(int s=-1;s<=1;s+=2) Bar(-edge,y,s*.45f,edge,y,s*.45f,.20f,0x7C888C);
                        for(int i=0;i<14;i++)
                        {
                            float x0=-edge+i*edge/7,x1=x0+edge/7;
                            for(int s=-1;s<=1;s+=2) Bar(x0,i%2==0?beam:beam+1.7f,s*.45f,x1,i%2==0?beam+1.7f:beam,s*.45f,.11f,0x7C888C);
                        }
                    }
                    int green=0x0B6B46,white=0xDCE8E2;
                    float w=11.4f,h=3.7f,x=-7.4f,yc=7.45f+h*.5f,z=.86f;
                    Box(0x9AA3A2,Alloy,x,yc,z-.10f,w+.12f,h+.12f,.16f);
                    Pane(x,yc,z,w,h,white,Tile);
                    Pane(x,yc,z+.012f,w-.22f,h-.22f,green,Tile);
                    var n=lot.Face;
                    int kind=seed%4;
                    // The route number in a shield, the name in two scripts and lane arrows.
                    Pane(x-w*.5f+1.25f,yc+.62f,z+.03f,1.5f,1.5f,white,Tile);
                    Lettering(At(x-w*.5f+1.25f,yc+.62f,z+.045f),n,1.3f,1.2f,(1+(k*3+kind)%8).ToString(),Painted,white,false);
                    Lettering(At(x+.25f,yc+.72f,z+.03f),n,5,1.75f,CitySigns.Expressway[kind],Enamel41,green,false);
                    Lettering(At(x+.25f,yc-.86f,z+.03f),n,5.4f,.95f,kind==2?"EXIT":Ways[(k+kind)%Ways.Length],Enamel41,green,false);
                    if(kind==2) Arrow(At(x+w*.5f-.8f,yc+.9f,z+.03f),n,(Up*.8f+lot.Across*-.6f).normalized,2.3f,white,Tile);
                    else
                    {
                        Arrow(At(x+w*.5f-1.55f,yc-1.15f,z+.03f),n,-Up,2.2f,white,Tile);
                        Lettering(At(x-w*.5f+1.3f,yc-1.0f,z+.03f),n,1.9f,.8f,(2+(k*5+kind)%7)+"00",Enamel41,green,false);
                    }
                    // Lamps below the lower edge light the board.
                    for(int i=0;i<3;i++)
                    {
                        Box(0x59646B,Alloy,x+(i-1)*3.6f,yc-h*.5f-.05f,z+.5f,.12f,.10f,1.1f);
                        Box(0xF4F8FF,Light,x+(i-1)*3.6f,yc-h*.5f+.02f,z+1.05f,1.3f,.12f,.22f);
                    }
                    lamps.Glow(At(x,yc-1.2f,z+2.4f),0xF0F6FF,30,15);
                    // A dot-matrix message board over the other half.
                    if(seed%3!=1)
                    {
                        Box(0x15181B,Alloy,3.6f,8.65f,.75f,6.6f,1.9f,.34f);
                        Lettering(At(3.6f,8.65f,.94f),n,6,1.5f,seed%3==0?"OPEN 80":"24H OPEN",Dots,seed%3==0?0x3DF08C:0xFFB23A,false);
                    }
                }
            }

            public void Chevron(Vector3 at,Vector3 inward,bool left)
            {
                Stand(at,inward,0);
                Pane(0,1.98f,.02f,1.7f,1.24f,0xE9A21E,Lightbox40);
                float s=left?-1:1;
                for(int i=0;i<2;i++)
                {
                    float x=(i-.5f)*.74f;
                    Vector3 tip=At(x+s*.30f,1.98f,.05f);
                    for(int t=-1;t<=1;t+=2)
                    {
                        var end=At(x-s*.12f,1.98f+t*.52f,.05f);
                        shell.Quad(tip,end,end-lot.Across*(s*.30f),tip-lot.Across*(s*.30f),true);
                        shell.Coat(0x14161A,Tile);
                    }
                }
            }

            public void CallBox(Vector3 at,Vector3 inward,int k)
            {
                Stand(at,inward,k);
                Box(0x0E7F4B,Alloy,0,2.1f,-.1f,.9f,1.5f,.34f);
                Board(At(0,3.25f,0),lot.Across,.62f,.62f,.16f,"SOS",Lightbox40,0x0F8A50,false,true);
                lamps.Glow(At(0,2.9f,.8f),0xBFFFDC,5,9);
            }

            // Advertising that faces the traffic, on a frame in front of a tower.
            public void DeckBoard(float w)
            {
                float h=w*dice.Between(.34f,.52f),y=dice.Between(4.2f,9.5f)+h*.5f;
                int kind=seed%4,rgb=kind==0?Tubes[(seed/3)%8]:kind==1?Faces[(seed/3)%8]:Lightbox[(seed/3)%5];
                int finish=kind==0?Neon:kind==1?Enamel41:kind==2?Screen:Poster;
                for(int i=-1;i<=1;i++) Bar(i*w*.38f,y-h*.5f-1.4f,-.6f,i*w*.38f,y+h*.5f+.2f,.55f,.16f,Iron);
                if(finish==Screen)
                {
                    Box(0x14181D,Alloy,0,y,.75f,w+.5f,h+.5f,.4f);
                    Elevation(At(0,y,.98f),lot.Face,w,h,Tubes[(seed/3)%8],Screen,Mathf.RoundToInt(w/1.1f),Mathf.RoundToInt(h/1.1f),seed);
                }
                else if(finish==Poster)
                {
                    Box(0x59646B,Alloy,0,y,.75f,w+.3f,h+.3f,.3f);
                    Pane(0,y,.92f,w,h,rgb,Poster,seed);
                    for(int i=0;i<3;i++) Box(0xFFF1D8,Light,(i-1)*w*.3f,y+h*.5f+.5f,1.9f,.9f,.10f,.24f);
                }
                else Board(At(0,y,.8f),lot.Face,w,h,.35f,Trade(2,seed*3+1),finish,rgb,false,false,rgb);
                lamps.Glow(At(0,y,4.6f),finish==Poster?0xFFF1D8:rgb,30,28);
            }
        }
    }
}
