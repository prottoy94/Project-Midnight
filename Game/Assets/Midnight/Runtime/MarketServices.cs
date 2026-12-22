using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        sealed partial class MarketBuilder
        {
            // Paired strips give a slender cable or spoke thickness from either side.
            static void Rod(Surface dest,Vector3 a,Vector3 b,float diameter,int rgb,int finish=Alloy)
            {
                var f=(b-a).normalized;
                var r=Vector3.Cross(f,Mathf.Abs(f.y)>.9f?Vector3.forward:Up).normalized*(diameter*.5f);
                var s=Vector3.Cross(f,r);
                dest.Quad(a-r,a+r,b+r,b-r,true);
                dest.Quad(a-s,a+s,b+s,b-s,true);
                dest.Coat(rgb,finish);
            }

            void Cable(MarketPassage a,MarketPassage b)
            {
                Vector3 Line(float t,int i)
                {
                    var normal=Vector3.Lerp(a.Face,b.Face,t);
                    var top=a.Cable(b,t);
                    return i==0?top:top+Up*(.68f+t*(1-t)*1.4f)+normal*(i==1?.45f:-.45f);
                }
                for(int i=0;i<3;i++)
                {
                    var dest=i==0?shell:trim;
                    for(int j=0;j<12;j++)
                        Rod(dest,Line(j/12f,i),Line((j+1)/12f,i),i==0?.068f:.039f,0x191921);
                }
            }

            void Support(MarketPassage p)
            {
                lot=new MarketLot(p.Post,p.Face,0,0,0,p.Seed,"",0);
                Box(0x919089,Cement,0,4.5f,0,.198f,8.79f,.198f);
                Box(0x49535A,Alloy,0,.68f,0,.33f,1.04f,.33f);
                Box(Ink,Alloy,0,1.54f,0,.223f,.88f,.223f);
                for(int j=0;j<3;j++)
                    Box(0xFCA83F,Alloy,0,1.24f+.28f*j,0,.23f,.129f,.23f);
                Box(Iron,Alloy,0,8.72f,0,.14f,.15f,1.21f);
                Box(Iron,Alloy,0,MarketPassage.CableHeight,0,.34f,.13f,.31f);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(0x7E979D,Tile,0,8.93f,.45f*s,.145f,.31f,.16f,true);
                    for(int j=0;j<3;j++)
                        Box(0xC2B598,Tile,0,8.82f+j*.092f,.45f*s,.19f,.05f,.19f,true);
                }
                Box(0x889AA6,Alloy,0,6.5f,-.35f,.68f,1.14f,.58f,true);
                Box(Iron,Alloy,0,6.97f,-.35f,.73f,.14f,.64f,true);
                for(int j=-1;j<=1;j++)
                    Box(0xADB8B5,Alloy,j*.18f,7.19f,-.34f,.082f,.25f,.082f,true);
                Rod(trim,At(0,7.26f,-.34f),At(0,8.52f,-.07f),.058f,Ink);
                Box(Ink,Alloy,0,2.76f,0,.67f,.9f,.26f);
                Pane(0,2.76f,.142f,.59f,.82f,p.Seed%2==0?0xFF674F:Jade,Poster,p.Seed);
            }

            public void Passage(MarketPassage space,MarketPassage? previous)
            {
                if(previous.HasValue) Cable(previous.Value,space);
                Support(space);
                if(!space.HasAlley) return;
                int first=shell.Count,small=trim.Count;
                float w=space.Width;
                lot=new MarketLot(space.Mouth,space.Face,w,MarketPassage.Depth,0,space.Seed,"Service lane",0);
                int tone=space.Seed%3==0?Jade:space.Seed%3==1?Amber:Rose;
                int wall=space.Seed%2==0?0x865247:0x73695F;
                float x=w*.5f;
                // Raised paving at the kerb, concrete returns, covered loading door.
                Box(0x364055,Ground,0,-.12f,-5,w,.61f,14);
                Box(wall,Brick,0,3.35f,-11.64f,w,6.7f,.72f);
                Box(Iron,Alloy,0,6.75f,-11.59f,w,.16f,.82f);
                Pane(0,1.74f,-11.243f,3.38f,3.06f,0x777E87,Shutter);
                Box(Ink,Alloy,0,3.44f,-10.86f,3.86f,.24f,.99f);
                Box(Cream,Light,0,3.31f,-10.48f,2.54f,.078f,.14f);
                Box(0x383D47,Alloy,0,.194f,-2.75f,w-.22f,.015f,.54f);
                for(int j=0;j<12;j++)
                    Box(Iron,Alloy,0,.204f,-3+j*.044f,w-.24f,.013f,.012f,true);
                for(int s=-1;s<=1;s+=2)
                {
                    float edge=s*(x-.15f);
                    Box(wall,Brick,edge,2.39f,-6.61f,.29f,4.78f,9.38f);
                    Box(Iron,Alloy,edge,4.78f,-6.61f,.3f,.14f,9.45f);
                    Box(Iron,Alloy,edge-s*.23f,2.38f,-2.25f,.16f,4.66f,.18f,true);
                    Box(0x818384,Alloy,edge-s*.24f,3.15f,-6.72f,.28f,.39f,8.91f,true);
                    for(int j=0;j<4;j++)
                        Box(Bronze,Alloy,edge-s*.23f,.86f+j*1.1f,-2.25f,.21f,.091f,.23f,true);
                    Box(Iron,Alloy,edge-s*.17f,1.24f,-1.85f,.16f,2.12f,.14f);
                    Box(Amber,Light,edge-s*.17f,1.99f,-1.85f,.18f,.15f,.16f);
                    Box(0x2C4347,Alloy,s*(x-.92f),.73f,-5.89f,.93f,1.07f,1.45f);
                    Box(Iron,Alloy,s*(x-.92f),1.28f,-5.89f,1.02f,.115f,1.51f);
                    Box(Cream,Tile,s*(x-.92f),.94f,-5.14f,.55f,.16f,.05f,true);
                }
                Box(Ink,Alloy,0,4.12f,-2.04f,w-.21f,1,.28f);
                Box(tone,Light,0,3.69f,-1.84f,w-.28f,.059f,.09f);
                bool kitchen=(space.Seed/4)%2==0;
                LettersOn(At(0,4.14f,-1.87f),lot.Face,kitchen?"KITCHEN":"DELIVERY",.077f,tone);
                if(kitchen)
                {
                    for(int j=-1;j<=1;j++)
                    {
                        Box(Iron,Alloy,j*.89f,3.48f,-2.09f,.038f,.42f,.038f);
                        Lantern(j*.89f,3.01f,-2.09f,.38f,.59f,0xFF6129);
                    }
                }
                else
                {
                    for(int j=0;j<3;j++)
                    {
                        float cx=x-.83f-(j%2)*.81f;
                        Box(0xAF834C,Timber,cx,.49f+j/2*.61f,-3.95f,.74f,.6f,.85f,true);
                        Box(0xDCC094,Tile,cx,.49f+j/2*.61f,-3.95f,.11f,.618f,.86f,true);
                    }
                }
                AlleySigns(space);
                shell.CheckFit(first,lot,2,.12f);
                trim.CheckFit(small,lot,2);
            }
        }
    }
}
