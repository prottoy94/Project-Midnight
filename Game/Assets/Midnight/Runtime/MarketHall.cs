using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        void MarketHall(CitySite site)
        {
            var hall=new MarketBuilder(Lamps);
            hall.Hall(site);
            var parent=new GameObject("Moon Market / covered hall").transform;
            parent.SetParent(streets,false);
            var detail=new GameObject("Hall / small fittings");
            detail.transform.SetParent(parent,false);
            fine.Add(detail);
            var material=Kit.Tint("FFFFFF",24);
            hall.shell.Build(parent,material,world);
            hall.trim.Build(detail.transform,material,world);
        }

        sealed partial class MarketBuilder
        {
            // Bow the eave tips upwards and step the ridge back from the street.
            void Eaves(float x,float y,float z,float half,float run,float rise)
            {
                Vector3 Edge(float u,float t)
                {
                    float tip=u*u*u*u*u*u;
                    return At(x+u*(half-t*run*.46f),y+rise*(t*t+.74f*tip*(1-.39f*t)),z+run*(1-t));
                }
                int count=Mathf.CeilToInt(half*1.25f);
                for(int i=0;i<count;i++)
                {
                    float u=2f*i/count-1,v=2f*(i+1)/count-1;
                    var a=Edge(u,0);var b=Edge(v,0);
                    for(int band=0;band<4;band++)
                    {
                        float t=band*.25f,h=t+.25f;
                        shell.Quad(Edge(u,t),Edge(v,t),Edge(v,h),Edge(u,h),true);
                    }
                    shell.Coat(0x43636A,RoofTile);
                    shell.Quad(a,b,b-Up*.33f,a-Up*.33f,true);
                    shell.Coat(0x87352B,Timber);
                    shell.Quad(a-Up*.33f,b-Up*.33f,b-Up*.41f,a-Up*.41f,true);
                    shell.Coat(0xF6A34B,Light);
                }
            }

            public void Hall(CitySite site)
            {
                lot=new MarketLot(site.Point+Up*1.26f,site.Facing,54,26,5,0,"MOON MARKET",MarketStyle.TeaHouse);
                const int red=0xB83626, charcoal=0x272936;
                Box(0x643631,Brick,0,8.76f,-4.6f,54,17.6f,28);
                Box(0x304650,RoofTile,0,17.86f,-4,55,.93f,29);
                Box(0x5F3431,Timber,0,19.32f,-4,40,2.5f,24);
                Eaves(0,20.65f,-2,23,12,3.3f);
                Eaves(0,16.24f,7,31,9,2.68f);
                for(int floor=0;floor<3;floor++)
                {
                    float y=floor*4.91f;
                    for(int j=-5;j<=5;j++)
                    {
                        float x=j*4.78f;
                        Box(charcoal,Timber,x,y+2.5f,9.61f,4.66f,4.79f,.58f);
                        Pane(x,y+2.18f,9.93f,4.34f,3.61f,Glass[(j+floor+5)%5],
                             floor==0?Display:Room,60+floor*11+j);
                        for(int post=-1;post<=1;post++)
                            Box(Bronze,Alloy,x+post*1.19f,y+2.42f,10,.085f,3.9f,.16f);
                        Box(red,Timber,x-2.34f,y+2.36f,10.51f,.29f,4.92f,2.2f);
                        Box(0xF9C683,Light,x,y+4.09f,11.49f,4.37f,.12f,.16f);
                        if(floor>0)
                        {
                            Pane(x,y+.6f,13.4f,4.63f,1.18f,red,Rail);
                            Box(red,Timber,x-2.35f,y+.63f,13.41f,.2f,1.3f,.25f);
                        }
                    }
                    Box(0x594639,Timber,0,y+4.69f,11.85f,54,.45f,5.35f);
                    Box(Bronze,Alloy,0,y+4.75f,14.55f,54,.11f,.12f);
                    if(floor>0) Box(0xD59C55,Alloy,0,y+1.21f,13.45f,53.2f,.13f,.21f);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    float x=j*22;
                    for(int tier=0;tier<3;tier++)
                    {
                        float w=4.8f-tier*.85f;
                        Box(0xA9937B,Cement,x,.43f+tier*.74f,17,w,.84f,w);
                    }
                    Box(red,Timber,x,11.72f,17,2.74f,19.14f,2.74f);
                    Box(charcoal,Timber,x,12,18.42f,1.81f,15.11f,.17f);
                    for(int edge=-1;edge<=1;edge+=2)
                        Box(Amber,Light,x+edge*.78f,12,18.54f,.096f,15.13f,.095f);
                    Box(0xD49B54,Alloy,x,3.32f,17,3.08f,.55f,3.08f);
                    for(int k=0;k<5;k++)
                        Box(k%2==0?red:Bronze,Timber,x,16.1f+k*.8f,17,4+1.37f*k,.65f,4+k*.74f);
                    Glyph(At(x,13.5f,18.56f),lot.Face,'月',1.44f,Cream);
                    Glyph(At(x,11.35f,18.56f),lot.Face,'光',1.44f,Cream);
                    for(int k=0;k<5;k++)
                    {
                        float px=j*(8.2f+k*3.25f),pz=31-k*1.3f;
                        Box(charcoal,Timber,px,1.05f,pz,.5f,2.31f,.5f);
                        Box(Cream,Paper,px,2.48f,pz,.74f,.7f,.75f);
                        Box(charcoal,Alloy,px,2.91f,pz,.91f,.15f,.91f);
                    }
                }
                Box(red,Timber,0,16.64f,16.3f,52,1.24f,4.22f);
                Box(Bronze,Alloy,0,15.92f,16.3f,51,.16f,4.28f);
                Box(0x25484B,Tile,0,18.44f,16.18f,36,4.7f,4.42f);
                Box(0x251D24,Alloy,0,18.44f,18.42f,34.8f,4.24f,.2f);
                for(int side=-1;side<=1;side+=2)
                    Box(Amber,Light,0,18.44f+side*1.88f,18.55f,34.25f,.11f,.06f);
                LettersOn(At(0,18.42f,18.61f),lot.Face,lot.Name,.413f,Cream);
                Eaves(0,21.31f,12,30,9.42f,3.26f);
                for(int side=-1;side<=1;side+=2) lamps.Glow(At(side*11,12.4f,20.5f),0xFF8A4C,46,40);
                lamps.Glow(At(0,5.4f,22),0xFFD7A2,24,28);
                for(int k=-7;k<=7;k++)
                {
                    float x=k*2.62f;
                    Box(Bronze,Alloy,x,14.92f,17.15f,.078f,2,.078f);
                    Lantern(x,13.55f,17.15f,1.34f,2.17f,k%2==0?0xFF7336:0xFE4530);
                    Box(red,Timber,x,12.08f,17.15f,.12f,.85f,.12f);
                }
                // The main entrance sits beneath a projecting bronze lintel.
                Box(0x245351,Tile,0,3.86f,13.41f,13.26f,1.34f,6.35f);
                Box(Bronze,Alloy,0,4.5f,13.41f,13.54f,.16f,6.41f);
                Box(Amber,Light,0,3.29f,16.6f,13.26f,.097f,.086f);
                LettersOn(At(0,3.92f,16.65f),lot.Face,"EAST HALL",.122f,Cream);
                for(int j=-1;j<=1;j++)
                {
                    float x=j*3.74f;
                    Box(charcoal,Alloy,x,1.52f,13.22f,3.77f,3.3f,5.28f);
                    Pane(x,1.5f,15.9f,3.56f,2.94f,0xFFCE88,Dining,155+j);
                    Box(Bronze,Alloy,x,1.5f,15.94f,.12f,3.06f,.13f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Box(red,Timber,x+side*1.78f,1.5f,16,.18f,3.12f,.31f);
                        Box(Cream,Alloy,x+side*.19f,1.41f,16.04f,.062f,.96f,.114f);
                    }
                }
                for(int s=-1;s<=1;s+=2)
                    Box(red,Timber,s*6.16f,1.67f,16,.49f,3.42f,.56f);
                int first=shell.Count,small=trim.Count;
                Forecourt();
                // This 54 by 26 m envelope is entirely within the 43 m site.
                shell.CheckFit(first,lot,26);
                trim.CheckFit(small,lot,26);
                // Metal scaffolding behind a double ring of channel lights.
                for(int j=-2;j<=2;j++)
                    Box(Iron,Alloy,j*3f,26,10,.42f,10,.52f);
                var mid=At(0,29.15f,12.4f);
                Vector3 Circle(float t,float r)=>mid+(lot.Across*Mathf.Cos(t)+Up*Mathf.Sin(t))*r;
                for(int i=0;i<80;i++)
                {
                    float a=i*Mathf.PI/40,b=(i+1)*Mathf.PI/40;
                    void Band(float outer,float inner,int colour,int kind)
                    {
                        shell.Quad(Circle(a,outer),Circle(b,outer),Circle(b,inner),Circle(a,inner),true);
                        shell.Coat(colour,kind);
                    }
                    Band(9,8.44f,0xFF5449,Light);
                    Band(8.44f,7.87f,Ink,Alloy);
                    Band(7.87f,7.56f,Amber,Light);
                }
                for(int j=-6;j<=6;j++)
                {
                    float span=Mathf.Sqrt(49-j*j)*1.94f;
                    Box(j>0?0xFF6742:0xFFB34B,Light,0,29.15f+j,12.24f,span,.69f,.17f);
                }
            }
        }
    }
}
