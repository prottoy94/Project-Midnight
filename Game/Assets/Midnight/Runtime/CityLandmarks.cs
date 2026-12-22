using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Capped, tapered sections for eaves, observation decks and light bands.
        void Tier(Vector3 p, Vector3 f, float bottom,float top,float height,int segments,string tint,int kind=0)
        {
            var s=Paint(tint,kind);
            var r=Vector3.Cross(Up,f);
            Vector3 Corner(int i)
            {
                float a=(i+.5f)*Mathf.PI*2/segments;
                return f*Mathf.Cos(a)+r*Mathf.Sin(a);
            }
            Vector3 cap=p+Up*height;
            for(int i=0;i<segments;i++)
            {
                var a=Corner(i);var b=Corner(i+1);
                var l=p+a*bottom;var m=p+b*bottom;
                var u=cap+a*top;var v=cap+b*top;
                s.Quad(l,m,v,u,true);
                s.Quad(p,m,l,p);
                s.Quad(cap,u,v,cap);
            }
        }

        void Hoop(Vector3 centre,Vector3 r,float radius,float width,string tint,int count=48)
        {
            var s=Paint(tint,6);
            Vector3 At(int i)
            {
                float a=i*Mathf.PI*2/count;
                return r*Mathf.Cos(a)+Up*Mathf.Sin(a);
            }
            for(int i=0;i<count;i++)
            {
                var a=At(i);var b=At(i+1);
                s.Quad(centre+a*radius,centre+a*(radius+width),centre+b*(radius+width),centre+b*radius,true);
            }
        }

        void BuildLandmark(CitySite site)
        {
            var p=site.Point;
            var f=site.Facing;
            var r=Vector3.Cross(Up,f);
            Vector3 At(float x,float y,float z=0)=>p+r*x+Up*y+f*z;
            void Block(string tint,float x,float y,float z,float w,float h,float d,int kind=0)
                =>Solid(tint,At(x,y,z),f,w,h,d,kind);
            float bottom=p.y+34;
            Tier(At(0,-bottom),f,site.Radius-.3f,site.Radius-2,bottom+1,16,"213047",16);
            if(site.Name=="MoonGate")
            {
                for(int step=0;step<7;step++)
                {
                    float outer=site.Radius+2-step*.73f;
                    Tier(At(0,step*.18f),f,outer,outer,.18f,32,step%2==0?"777784":"606579",18);
                }
            }
            else if(site.Name=="Temple" || site.Name=="LanternHall") Tier(At(0,1),f,site.Radius-1,site.Radius-1,.31f,32,"847B6E",18);
            else Tier(At(0,1),f,site.Radius-2,site.Radius-2,.56f,16,Blue,6);
            for(int j=0;j<4;j++) // Floodlights around the base.
                Lamps.Glow(p+Quaternion.Euler(0,45+90*j,0)*f*(site.Radius*.86f)+Up*5,CityLamps.Warm,70,54);
            switch(site.Name)
            {
                case "Temple":case "LanternHall":ScenicHall(site);break;
                case "Shrine":
                    // Five broad roofs with lifted corners and diminishing floor plates.
                    for(int i=0;i<5;i++)
                    {
                        float height=1.5f+10*i;
                        float w=26-3*i;
                        Block("7B2737",0,height+4,0,w,8,w);
                        for(int j=-2;j<=2;j++)
                        {
                            Block(Honey,j*w*.189f,height+4.2f,w/2+.1f,w*.125f,3.9f,.4f,6);
                            Block("C53640",j*w*.225f,height+4,w/2+1,.66f,8,1.1f);
                        }
                        Tier(At(0,height+7),f,w,w,.55f,4,Coral,6);
                        Tier(At(0,height+7.55f),f,w,w*.41f,4.5f,4,"21213C");
                        for(int j=0;j<4;j++)
                        {
                            var corner=Quaternion.Euler(0,45+90*j,0)*f;
                            Beam(At(0,height+7.3f)+corner*(w-.8f),At(0,height+9.8f)+corner*(w+3),.84f,"822130");
                        }
                    }
                    Tier(At(0,50),f,1.5f,.28f,16,10,Honey,6);
                    break;
                case "MoonGate":
                    MarketHall(site);
                    break;
                case "Prism":
                    // Linked twin office towers with asymmetric crowns.
                    for(int j=-1;j<=1;j+=2)
                    {
                        float h=j<0?154:201;
                        float x=23*j;
                        Block("234572",x,h/2,0,30,h,43,19);
                        Block("213353",x,h+8,0,21,16,33,19);
                        Block(Blue,x,h+17,0,21.3f,2,33.3f,6);
                        Block(Ice,x,h+30,0,.9f,28,.9f,6);
                        for(int k=-1;k<=1;k+=2)
                            Block(j<0?Mint:Blue,x+14.9f*k,h/2,21.6f,.94f,h,.94f,6);
                        for(int k=0;k<4;k++)
                        {
                            var a=At(x+(k%2==0?-15:15),k*h/4,22);
                            var b=At(x+(k%2==0?15:-15),(k+1)*h/4,22);
                            Beam(a,b,.66f,Ice);
                        }
                    }
                    Block("243C60",0,81,0,32,11,28,19);
                    Block(Blue,0,75,0,32,1,28,6);
                    Sign("PRISM",At(0,37,22),f,1.05f,Mint);
                    break;
                case "TideClock":
                    Block("5D3945",0,12,0,52,22,30,1);
                    Block("272942",0,24,0,56,3,33);
                    Block("AC684C",0,38,0,18,42,18);
                    Block(Wall,0,48,0,20,20,20);
                    for(int j=0;j<4;j++)
                    {
                        var front=Quaternion.Euler(0,90*j,0)*f;
                        var axis=Vector3.Cross(Up,front);
                        var c=At(0,48)+front*10.2f;
                        Hoop(c,axis,8,.8f,Honey);
                        for(int hour=0;hour<12;hour++)
                        {
                            float a=hour*Mathf.PI/6;
                            Solid(Ice,c+(Up*Mathf.Cos(a)+axis*Mathf.Sin(a))*6.8f,front,.57f,.91f,.32f,6);
                        }
                        Beam(c,c+Up*3-axis*2,.45f,Honey);
                        Beam(c,c+Up*5+axis*3,.42f,Ice);
                    }
                    Tier(At(0,58),f,17,2,17,4,"196266");
                    Block(Honey,0,77,0,.5f,9,.5f,6);
                    Sign("FERRY PIER",At(0,19,15.4f),f,.64f,Honey);
                    break;
                case "Cinema":
                    for(int j=-2;j<=2;j++)
                    {
                        float h=47-10*Mathf.Abs(j);
                        Block("743E47",j*12,h/2,0,12,h,30,1);
                        Block(Honey,j*12,h,0,12.2f,.64f,30.2f,6);
                        Block(Coral,j*12-5,h/2,15.3f,.58f,h,.5f,6);
                    }
                    for(int j=-2;j<=2;j++) Sign("VISTA"[2-j].ToString(),At(0,31+5*j,15.8f),f,.51f,Pink);
                    Block("472038",0,12,20,60,6,12);
                    for(int j=-1;j<=1;j+=2)
                        Block(Honey,0,12+j*3,20,60.5f,.65f,12.5f,6);
                    Sign("MIDNIGHT SHOW",At(0,12,26.4f),f,.55f,Ice);
                    break;
                case "Relay":
                    for(int j=0;j<4;j++)
                    {
                        var a=Quaternion.Euler(0,45+90*j,0)*f;
                        var b=Quaternion.Euler(0,135+90*j,0)*f;
                        for(int k=0;k<9;k++)
                        {
                            float lo=30-3*k,hi=lo-3;
                            var basePoint=At(0,1+k*13);
                            Beam(basePoint+a*lo,basePoint+Up*13+a*hi,1.4f,"FF6441");
                            Beam(basePoint+a*lo,basePoint+Up*13+b*hi,.65f,Coral);
                            Beam(basePoint+b*lo,basePoint+Up*13+a*hi,.65f,"DB5537");
                        }
                    }
                    Tier(At(0,75),f,16,21,6,16,Wall);
                    Tier(At(0,81),f,21,21,2,16,Honey,6);
                    Tier(At(0,83),f,21,14,4,16,Steel);
                    Tier(At(0,115),f,7,5,4,12,Ice,6);
                    Tier(At(0,118),f,2,.4f,53,10,"EC2746",6);
                    break;
                case "Wheel":
                    var hub=At(0,67);
                    for(int j=-1;j<=1;j+=2)
                    {
                        var mid=hub+f*j*5;
                        Hoop(mid,r,57,1.28f,j<0?Blue:Pink,96);
                        Hoop(mid,r,51,.56f,Mint,96);
                        Hoop(mid,r,7,1.7f,Honey);
                        for(int leg=-1;leg<=1;leg+=2)
                            Beam(At(leg*28,1,j*17),mid,1.65f,Ice);
                        for(int k=0;k<32;k++)
                        {
                            float a=k*Mathf.PI/16;
                            var arm=r*Mathf.Cos(a)+Up*Mathf.Sin(a);
                            Beam(mid,mid+arm*57,.29f,k%2==0?Blue:Pink);
                            if(j<0) continue;
                            var pod=hub+arm*57;
                            Solid(Wall,pod,f,5,4,10);
                            Solid(k%4==0?Honey:Blue,pod+Up*.4f,f,5.1f,1.9f,10.1f,6);
                        }
                    }
                    Block(Pink,0,67,0,10,10,13,6);
                    break;
                case "Terminal":
                    Block("194063",0,11,0,126,21,46,19);
                    for(int k=-6;k<=6;k++)
                    {
                        var crown=At(k*10,27+Mathf.Cos(k*.8f)*3,34);
                        Beam(At(k*9,0,23),crown,1,Ice);
                        Beam(crown,At(k*10,20,-24),1.7f,Steel);
                        if(k<6) Beam(crown,At((k+1)*10,27+Mathf.Cos((k+1)*.8f)*3,34),.73f,Mint);
                    }
                    Tier(At(0,19),f,9,5,55,12,"657394");
                    Tier(At(0,74),f,8,20,9,12,Steel);
                    Tier(At(0,83),f,20,21,5,12,"264F62",19);
                    Tier(At(0,88),f,21,21,1.2f,12,Mint,6);
                    Tier(At(0,89),f,22,8,5,12,Steel);
                    Block(Coral,0,99,0,.62f,14,.62f,6);
                    Sign("TERMINAL ONE",At(0,14,24),f,1.1f,Mint);
                    break;
            }
        }
    }
}
