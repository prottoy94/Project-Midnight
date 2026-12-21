using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        sealed partial class MarketBuilder
        {
            void Planter(float x,float z,float floor,int k)
            {
                Box(0x5C4335,Timber,x,floor+.266f,z,1.57f,.53f,.642f);
                Box(0xAB744A,Timber,x,floor+.53f,z,1.66f,.097f,.698f);
                Box(0x211726,Timber,x,floor+.58f,z,1.5f,.052f,.54f);
                for(int j=-2;j<=2;j++)
                {
                    float angle=k*2.3f+j*1.73f;
                    var root=At(x+.26f*j,floor+.54f,z+.089f*Mathf.Sin(angle));
                    var tip=root+Up*(.96f+.26f*Mathf.Sin(3*angle))+lot.Across*(j*.093f);
                    Rod(shell,root,tip,.062f,0x8A963B,Timber);
                    // Pointed, folded leaves in alternating clusters.
                    for(int n=0;n<10;n++)
                    {
                        var a=Vector3.Lerp(root,tip,.32f+.074f*n);
                        float spin=angle+2.4f*n;
                        var outwards=lot.Across*Mathf.Cos(spin)+lot.Face*Mathf.Sin(spin);
                        var half=Vector3.Cross(outwards,Up)*(.075f+.015f*(n%3));
                        var b=a+outwards*.247f+Up*.23f;
                        var dest=n%2==0?shell:trim;
                        dest.Quad(a,b-half,a+outwards*.503f+Up*(.122f+.023f*n),b+half,true);
                        dest.Coat(n%3==0?0x98C546:n%3==1?Leaf:0x168451,Tile);
                    }
                }
            }

            void Wheel(float x,float y,float z)
            {
                var centre=At(x,y,z);
                Vector3 Edge(int i,float radius)
                {
                    float theta=Mathf.PI*i/9;
                    return centre+radius*(Mathf.Cos(theta)*lot.Across+Mathf.Sin(theta)*Up);
                }
                for(int i=0;i<18;i++)
                {
                    shell.Quad(Edge(i,.339f),Edge(i+1,.339f),Edge(i+1,.289f),Edge(i,.289f),true);
                    if(i%2==0) Rod(trim,centre,Edge(i,.308f),.013f,0xD5D3C4);
                    trim.Quad(Edge(i,.291f),Edge(i+1,.291f),Edge(i+1,.268f),Edge(i,.268f),true);
                    trim.Coat(0xB1B5AE,Alloy);
                }
                shell.Coat(0x171728,Alloy);
                Box(Iron,Alloy,x,y,z,.092f,.092f,.156f);
            }

            void Bicycle(float x,float z,float floor,int colour)
            {
                float y=floor+.344f;
                Wheel(x-.54f,y,z);
                Wheel(x+.54f,y,z);
                var rear=At(x-.54f,y,z);
                var bar=At(x+.412f,y+.453f,z);
                var seat=At(x-.161f,y+.43f,z);
                var gear=At(x-.023f,y-.028f,z);
                Rod(shell,rear,gear,.036f,colour);
                Rod(shell,rear,seat,.041f,colour);
                Rod(shell,seat,bar,.052f,colour);
                Rod(shell,bar,gear,.052f,colour);
                Rod(shell,gear,seat,.051f,colour);
                Rod(shell,At(x+.54f,y,z),At(x+.364f,y+.641f,z),.042f,Iron);
                Rod(shell,seat,At(x-.19f,y+.575f,z),.043f,Iron);
                Box(Ink,Alloy,x-.185f,y+.587f,z,.244f,.073f,.17f);
                Box(Iron,Alloy,x+.369f,y+.64f,z,.043f,.038f,.466f);
                Box(Cream,Light,x+.515f,y+.483f,z,.084f,.076f,.071f,true);
                Rod(trim,gear,At(x-.14f,floor,z+.21f),.03f,Iron);
                Box(Rose,Light,x-.58f,y+.401f,z,.059f,.078f,.062f,true);
            }

            void FestivalStall(float x,float z,int variant)
            {
                int cloth=variant==0?0xD34C2F:variant==1?0x147B7A:variant==2?0xE39130:0x4A5785;
                int glow=variant==1?Jade:Amber;
                Box(0x693A28,Timber,x,.564f,z,4.56f,1.11f,1.74f);
                Box(0xD69F61,Timber,x,1.148f,z,5.05f,.15f,2.11f);
                Box(Ink,Alloy,x,.63f,z+.89f,4.31f,.809f,.095f);
                LettersOn(At(x,.641f,z+.953f),lot.Face,
                    variant==0?"KOME":variant==1?"SENCHA":variant==2?"YUZU":"SOBA",.081f,glow);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(Oak,Timber,x+s*2.22f,1.68f,z+.7f,.138f,3.34f,.138f);
                    Box(Oak,Timber,x+s*2.22f,1.68f,z-.69f,.138f,3.34f,.138f);
                    Box(Bronze,Alloy,x+s*1.81f,2.76f,z+1.06f,.037f,.63f,.037f);
                    Lantern(x+s*1.81f,2.21f,z+1.06f,.447f,.678f,0xFF7034);
                }
                Box(Cream,Light,x,2.73f,z,3.73f,.057f,.12f);
                for(int i=0;i<12;i++)
                {
                    float dx=x+(i-5.5f)*.451f;
                    var a=At(dx-.226f,3.51f,z-.21f);
                    var side=lot.Across*.452f;
                    var b=At(dx-.226f,2.87f,z+1.37f);
                    var c=At(dx-.226f,2.96f,z-1.52f);
                    int colour=i%3==0?Canvas:cloth;
                    shell.Quad(a,b,b+side,a+side,true);
                    shell.Quad(c,a,a+side,c+side,true);
                    shell.Coat(colour,Timber);
                    Box(colour,Timber,dx,2.76f,z+1.35f,.449f,.24f,.062f);
                }
                for(int j=-2;j<=2;j++)
                {
                    Box(0xAC7046,Timber,x+j*.621f,1.316f,z+.55f,.586f,.19f,.67f);
                    for(int i=0;i<3;i++)
                        Box((i+variant)%2==0?Canvas:0xEB7540,Tile,x+j*.621f+(i-1)*.17f,
                            1.467f,z+.51f,.149f,.161f,.271f,true);
                }
                Panel(shell,At(x,1.946f,z-.67f),lot.Face,1.24f,1.34f,glow,Menu,variant);
            }

            public void Seating(MarketLot area)
            {
                lot=area;
                int first=shell.Count,small=trim.Count;
                Box(0x848380,Cement,0,.422f,-1.21f,6.5f,.511f,1.28f);
                Box(0xBBB6A3,Tile,0,.68f,-1.21f,6.61f,.123f,1.38f);
                Box(0x472F26,Timber,0,.76f,-1.21f,6.28f,.084f,1.19f);
                for(int s=-1;s<=1;s+=2)
                {
                    Planter(s*2.05f,-1.21f,.788f,area.Seed+s+3);
                    Box(Iron,Alloy,s*3,.956f,-.56f,.36f,1.56f,.37f);
                    Box(Cream,Paper,s*3,1.832f,-.56f,.32f,.48f,.32f);
                    Box(Ink,Alloy,s*3,2.13f,-.56f,.447f,.145f,.447f);
                    Box(Iron,Alloy,s*.963f,.415f,-.091f,.138f,.51f,.49f);
                    Box(Iron,Alloy,s*.963f,.956f,-.474f,.118f,.833f,.11f);
                }
                Planter(0,-1.36f,.788f,area.Seed+7);
                for(int t=-1;t<=1;t++)
                {
                    Box(Oak,Timber,0,.682f,-.143f+.179f*t,2.65f,.108f,.159f);
                    Box(0xB26B44,Timber,0,1.113f+.156f*t,-.407f,2.65f,.131f,.104f);
                }
                for(int j=0;j<3;j++)
                {
                    int s=area.Seed%2==0?1:-1;
                    float x=s*(1.8f+j*.383f);
                    Box(0x637783,Alloy,x,.543f,.038f,.055f,.716f,.058f,true);
                    Box(0x637783,Alloy,x,.906f,-.213f,.055f,.072f,.56f,true);
                }
                shell.CheckFit(first,lot,.5f);
                trim.CheckFit(small,lot,.5f);
            }

            void Forecourt()
            {
                for(int s=-1;s<=1;s+=2)
                {
                    FestivalStall(s*10.35f,19,s>0?1:0);
                    FestivalStall(s*16.6f,19,s>0?2:3);
                    Planter(s*6.85f,22,0,s+3);
                    Planter(s*21.8f,22.55f,0,s+1);
                    Box(Bronze,Alloy,s*24.97f,4.38f,23.59f,.133f,8.76f,.133f);
                    Box(Bronze,Alloy,s*24.02f,8.51f,23.59f,2.42f,.104f,.124f);
                    Box(Lacquer,Timber,s*23.82f,5.34f,23.59f,1.94f,6.29f,.092f);
                    for(int j=-1;j<=1;j+=2)
                        Box(Amber,Light,s*23.82f+j*.907f,5.34f,23.65f,.058f,6.08f,.039f);
                    Glyph(At(s*23.82f,7.1f,23.67f),lot.Face,'夜',1.46f,Cream);
                    Glyph(At(s*23.82f,5.38f,23.67f),lot.Face,'市',1.46f,Cream);
                    Pane(s*23.82f,3.51f,23.67f,1.25f,1.25f,Amber,Icon,4);
                }
                Bicycle(-11.53f,23.78f,0,0x4EB5A0);
                Bicycle(-12.21f,24.54f,0,0xE8B056);
            }
        }
    }
}
