using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        const int Cyan=0x35E8FF,Rose=0xFF2E88,Amber=0xFFB429,Violet=0x8A5BFF,Alarm=0xFF2A35,Lime=0xB9F23C;

        // Builds with one material. The code of each surface is in its colour, see CyberMaterials.hlsl.
        sealed class CyberBuilder
        {
            public const int Panel=128,Tube=129,Pulse=130,Plates=131,Rail=132,Sea=133,Girders=134,Painted=136,Shop=137,Bulb=138;
            static readonly float[] Bays={2.6f,2.6f,3.0f,2.4f,3.4f,2.8f,3.0f,3.4f},Floors={3.0f,3.9f,3.6f,3.9f,4.2f,3.6f,3.6f,3.4f};
            public Surface shell=new Surface(),trim=new Surface();
            public Vector3 At,Face,Side;
            public int Skin;
            public void Stand(Vector3 at,Vector3 face,int skin=0)
            {
                At=at;Face=new Vector3(face.x,0,face.z).normalized;Side=Vector3.Cross(Face,Up);Skin=skin;
            }
            public Vector3 P(float x,float y,float z)=>At+Side*x+Up*y+Face*z;
            public static float Storey(CyberStyle style)=>Floors[(int)style];
            // A pane with something that glows behind it. Its width and height go to the shader in tenths of a metre.
            public static void Glass(Surface s,int rgb,int id,float w,float h)=>
                s.Coat(rgb,Shop,(id%31+31)%31+32*Mathf.Clamp(Mathf.RoundToInt(w*10),4,63),Mathf.Clamp(Mathf.RoundToInt(h*10),4,63));
            // A height that ends with a whole floor, so that the crown of light sits on the roof line.
            public static float Whole(CyberStyle style,float h)=>Mathf.Clamp(Mathf.Round(h/Floors[(int)style]),1,125)*Floors[(int)style];

            // One wall with windows. Left and right are as seen by somebody in front of it.
            public void Wall(Vector3 foot,Vector3 n,float width,float low,float top,CyberStyle style,int face,float ground)
            {
                int k=(int)style,bays=Mathf.Clamp(Mathf.RoundToInt(width/Bays[k]),1,60),floors=Mathf.Clamp(Mathf.RoundToInt((top-ground)/Floors[k]),1,126);
                var r=Vector3.Cross(n,Up)*(width*.5f);
                foot.y=0;
                float V(float y)=>128*floors+1+(y-ground)/Floors[k];
                shell.Quad(foot-r+Up*low,foot-r+Up*top,foot+r+Up*top,foot+r+Up*low);
                shell.Grid(Skin,k*16+(face&15),64*bays+1,65*bays+1,V(low),V(top),V(top));
            }
            // An upright block. Low and top are metres above the place where the builder stands.
            public void Shaft(float x,float z,float w,float d,float low,float top,CyberStyle style,int id=0,bool roof=true)
            {
                float a=At.y+low,b=At.y+top;
                Wall(P(x,0,z+d*.5f),Face,w,a,b,style,id,At.y);
                Wall(P(x,0,z-d*.5f),-Face,w,a,b,style,id+2,At.y);
                Wall(P(x+w*.5f,0,z),Side,d,a,b,style,id+1,At.y);
                Wall(P(x-w*.5f,0,z),-Side,d,a,b,style,id+3,At.y);
                if(!roof) return;
                Flat(x,top,z,w,d);
                shell.Grid(Skin,(int)style*16,65,66,129,130,130);
            }
            // Looks up. Coat it afterwards.
            public void Flat(float x,float y,float z,float w,float d)
            {
                Vector3 a=P(x-w*.5f,y,z-d*.5f),b=P(x-w*.5f,y,z+d*.5f),c=P(x+w*.5f,y,z+d*.5f),e=P(x+w*.5f,y,z-d*.5f);
                if(Vector3.Cross(b-a,c-a).y>0) shell.Quad(a,b,c,e); else shell.Quad(a,e,c,b);
            }
            public void Box(int rgb,int code,float x,float y,float z,float w,float h,float d,bool fine=false)=>Block(fine?trim:shell,rgb,code,P(x,y,z),Face,w,h,d);
            public static void Block(Surface s,int rgb,int code,Vector3 centre,Vector3 f,float w,float h,float d)
            {
                s.Box(centre,f,new Vector3(w,h,d));
                s.Coat(rgb,code);
            }
            // A square bar between two points.
            public static void Bar(Surface s,Vector3 a,Vector3 b,float wide,int rgb,int code,float tall=0)
            {
                var f=(b-a).normalized;
                var r=Vector3.Cross(Mathf.Abs(f.y)>.97f?Vector3.forward:Up,f).normalized*(wide*.5f);
                var u=Vector3.Cross(f,r).normalized*((tall>0?tall:wide)*.5f);
                s.Quad(a-r+u,b-r+u,b+r+u,a+r+u);
                s.Quad(a+r-u,b+r-u,b-r-u,a-r-u);
                s.Quad(a+r+u,b+r+u,b+r-u,a+r-u);
                s.Quad(a-r-u,b-r-u,b-r+u,a-r+u);
                s.Coat(rgb,code);
            }
            public void Bar(float x0,float y0,float z0,float x1,float y1,float z1,float wide,int rgb,int code,bool fine=false)=>
                Bar(fine?trim:shell,P(x0,y0,z0),P(x1,y1,z1),wide,rgb,code);
            public void Build(Transform parent,QuayStreets city,bool layered=true)
            {
                var paint=city.Kit.Tint("FFFFFF",32);
                shell.Build(parent,paint,city.world,false,layered?LargeLayer:0);
                trim.Build(parent,paint,city.world,false,SmallLayer);
                shell=new Surface();trim=new Surface();
            }
        }

        static string Hex(int rgb)=>rgb.ToString("X6");
        static int Mix(int a,int b,float t)
        {
            int c=0;
            for(int s=0;s<24;s+=8) c|=Mathf.RoundToInt(Mathf.Lerp(a>>s&255,b>>s&255,t))<<s;
            return c;
        }
        static int NeonTone(char node)=>node=='Δ'?Cyan:node=='Λ'?Violet:node=='Σ'?Amber:Rose;
        // Barrier on the left and on the right of a driver who leaves the first junction.
        static (int left,int right,int strip) NeonLines(string id)
        {
            switch(id)
            {
                case CyberLayout.Causeway:return (Cyan,Cyan,0xBFF6FF);
                case CyberLayout.Bridge:return (Violet,Cyan,Violet);
                case CyberLayout.Street:return (Cyan,Rose,Rose);
                case CyberLayout.Deck:return (Violet,Cyan,Cyan);
                case CyberLayout.East:return (Alarm,Alarm,Alarm);
                case CyberLayout.Docks:return (Amber,Lime,Amber);
                default:return (Rose,Amber,0xFF7A4A);
            }
        }

        void NeonRoad(Street e,Transform parent)
        {
            var l=e.Line;
            var (left,right,strip)=NeonLines(e.Id);
            var road=new Surface();var walls=new Surface();
            var b=new CyberBuilder();
            bool street=e.Id==CyberLayout.Street;
            int count=Mathf.CeilToInt((l.Length-196)/3);
            float At(int i)=>Mathf.Lerp(98,l.Length-98,(float)i/count);
            for(int i=0;i<count;i++)
            {
                float a=At(i),c=At(i+1);
                Stripe(road,l,a,c,0,28,0);
                road.LaneUV(a,c);
                if(i%3==0) Stripe(Paint(RoadWhite,Lining),l,a,c,0,.17f,.042f);
                var f=l.Forward(a);
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 p=l.Lane(a,14*j),q=l.Lane(c,14*j),top=Up*1.12f,out1=l.Side(a)*j,out2=l.Side(c)*j;
                    int tone=j<0?left:right;
                    walls.Quad(p,q,q+top,p+top,true);
                    walls.Coat(tone,CyberBuilder.Rail);walls.Run(a,c,0,1.12f);
                    // The top of the barrier, then its back.
                    Vector3 u=(j>0?p:q)+top,v=(j>0?q:p)+top,w=(j>0?out1:out2)*.34f,x=(j>0?out2:out1)*.34f;
                    b.shell.Quad(u,v,v+x,u+w);b.shell.Coat(0x2A3442,CyberBuilder.Panel);
                    if(i==0 || i==count-1)
                    {
                        // Seal the narrow shoulder where the round junction joins a straight barrier.
                        var edge=i==0?p:q;
                        var end=edge+(i==0?out1:out2)*6;
                        walls.Quad(edge,end,end+top,edge+top,true);
                        walls.Coat(tone,CyberBuilder.Rail);walls.Run(0,6,0,1.12f);
                    }
                    Stripe(Paint(RoadWhite,Lining),l,a,c,12.95f*j,.15f,.034f);
                    // Light runs along the foot of the barrier in the direction of the lane.
                    Vector3 m=l.Lane(a,13.62f*j)+Up*.05f,n=l.Lane(c,13.62f*j)+Up*.05f,g1=l.Side(a)*.11f,g2=l.Side(c)*.11f;
                    b.shell.Quad(m-g1,n-g2,n+g2,m+g1,true);
                    b.shell.Coat(street?tone:strip,CyberBuilder.Pulse);
                    if(j<0) b.shell.Run(a,c,0,1); else b.shell.Run(-a,-c,0,1);
                    if(i%2==0) Solid(Hex(tone),p-out1*.08f+Up*.52f,f,.13f,.13f,.05f,Reflector);
                }
                if(i>5 && i<count-5) NeonLamps(e,b,i,a,f);
            }
            NeonSides(e,b);
            if(e.Id==CyberLayout.Causeway) FloodGate(e,b);
            if(e.Id==CyberLayout.Bridge) LightBridge(e,b);
            road.Build(parent,Kit.Tint(RoadColour(e),10+RoadFinish(e)),world,true);
            walls.Build(parent,Kit.Tint("FFFFFF",32),world,true);
            b.Build(parent,this,false);
            DirectionSigns(e);
            Flush(parent,world);
        }

        // Every road has a lamp of its own. All of them light the road about as well as elsewhere.
        void NeonLamps(Street e,CyberBuilder b,int i,float metre,Vector3 f)
        {
            var l=e.Line;
            var at=l.At(metre);
            var side=l.Side(metre);
            const int steel=0x222B36;
            switch(e.Id)
            {
                case CyberLayout.Deck:
                {
                    // Ribs of light over the sky deck.
                    if(i%14!=7) return;
                    const int cuts=12;
                    Vector3 Rib(int k,float wide,float high)
                    {
                        float g=Mathf.PI*k/cuts;
                        return at+side*(Mathf.Cos(g)*wide)+Up*(Mathf.Sin(g)*high);
                    }
                    for(int k=0;k<cuts;k++)
                    {
                        CyberBuilder.Bar(b.shell,Rib(k,16.1f,12.1f),Rib(k+1,16.1f,12.1f),.62f,steel,CyberBuilder.Panel,1.3f);
                        // Light on both faces and on the inside, so the whole row glows from either end.
                        int glow=Mix(i%28==7?Violet:Rose,Cyan,(k+.5f)/cuts);
                        for(int s=-1;s<=1;s+=2) CyberBuilder.Bar(b.shell,Rib(k,15.95f,11.95f)+f*(s*.69f),Rib(k+1,15.95f,11.95f)+f*(s*.69f),.10f,glow,CyberBuilder.Tube,.26f);
                        CyberBuilder.Bar(b.shell,Rib(k,15.72f,11.72f),Rib(k+1,15.72f,11.72f),.08f,glow,CyberBuilder.Tube,.4f);
                    }
                    for(int j=-1;j<=1;j+=2)
                    {
                        var lamp=at+side*(j*6.6f)+Up*10.1f;
                        CyberBuilder.Block(b.trim,0xE4ECFF,CyberBuilder.Bulb,lamp,f,2.4f,.1f,.4f);
                        Lamps.Street(lamp-Up*.2f,at.y,j<0?"C2AAFF":"A8E8FF",150,52);
                    }
                    return;
                }
                case CyberLayout.Street:
                {
                    // Slim posts with a glowing arm. One side of the street is cyan and the other magenta.
                    if(i%12!=0) return;
                    for(int j=-1;j<=1;j+=2)
                    {
                        Vector3 foot=at+side*(j*14.5f),inward=side*-j;
                        CyberBuilder.Block(b.shell,steel,CyberBuilder.Panel,foot+Up*3.5f,f,.24f,7,.34f);
                        CyberBuilder.Bar(b.shell,foot+Up*6.9f,foot+inward*3.5f+Up*7.7f,.2f,steel,CyberBuilder.Panel);
                        CyberBuilder.Bar(b.shell,foot+inward*.3f+Up*6.82f,foot+inward*3.3f+Up*7.5f,.09f,j<0?Cyan:Rose,CyberBuilder.Tube);
                        CyberBuilder.Block(b.shell,j<0?Cyan:Rose,CyberBuilder.Tube,foot+inward*.14f+Up*3.9f,f,.05f,3.2f,.10f);
                        var lamp=foot+inward*3.1f+Up*7.42f;
                        CyberBuilder.Block(b.trim,0xF0F6FF,CyberBuilder.Bulb,lamp,f,1.1f,.07f,.4f);
                        Lamps.Street(lamp-Up*.1f,at.y,j<0?"92E4FF":"FF9ECC",106,44);
                    }
                    return;
                }
                case CyberLayout.Docks:
                {
                    // Frames of a loading yard with pipes on top and yellow work lamps below.
                    if(i%36==18)
                    {
                        for(int j=-1;j<=1;j+=2)
                        {
                            CyberBuilder.Bar(b.shell,at+side*(j*16.6f)-Up*2,at+side*(j*16.2f)+Up*11.6f,.8f,0x4A3A1C,CyberBuilder.Painted);
                            CyberBuilder.Bar(b.shell,at+side*(j*16.2f)+Up*7.6f,at+side*(j*11.4f)+Up*11.4f,.34f,0x4A3A1C,CyberBuilder.Painted);
                        }
                        for(int k=0;k<2;k++) CyberBuilder.Bar(b.shell,at-side*17+Up*(11.4f+k*1.7f),at+side*17+Up*(11.4f+k*1.7f),.5f,0x4A3A1C,CyberBuilder.Painted);
                        for(int k=0;k<3;k++) b.shell.Limb(at-side*21+f*(k*1.1f-1.1f)+Up*12.3f,at+side*21+f*(k*1.1f-1.1f)+Up*12.3f,.42f,.42f,7,k==1?0x7A3A1E:0x39444C,CyberBuilder.Painted,0);
                        for(int k=-1;k<=1;k++)
                        {
                            var lamp=at+side*(k*7.4f)+Up*10.8f;
                            CyberBuilder.Block(b.shell,0xFFD9A0,CyberBuilder.Bulb,lamp,f,1.5f,.12f,.5f);
                            Lamps.Street(lamp-Up*.1f,at.y,"FFC27A",92,46);
                        }
                        return;
                    }
                    if(i%12!=6 || i%36==18) return;
                    for(int j=-1;j<=1;j+=2)
                    {
                        Vector3 foot=at+side*(j*14.7f),inward=side*-j;
                        CyberBuilder.Block(b.shell,0x4A3A1C,CyberBuilder.Painted,foot+Up*4.2f,f,.26f,8.4f,.26f);
                        CyberBuilder.Block(b.shell,Amber,CyberBuilder.Tube,foot+inward*.16f+Up*2.2f,f,.05f,1.5f,.12f);
                        var lamp=foot+inward*1.6f+Up*8.3f;
                        CyberBuilder.Bar(b.shell,foot+Up*8.3f,lamp,.18f,0x4A3A1C,CyberBuilder.Painted);
                        CyberBuilder.Block(b.shell,0xFFD9A0,CyberBuilder.Bulb,lamp-Up*.12f,f,1,.1f,.5f);
                        Lamps.Street(lamp-Up*.3f,at.y,"FFC27A",104,44);
                    }
                    return;
                }
                case CyberLayout.Hives:
                {
                    // Strings of lamps between the houses, as in a lane, and low posts.
                    if(i%12!=0) return;
                    bool strings=i%24==0;
                    for(int j=-1;j<=1;j+=2)
                    {
                        Vector3 foot=at+side*(j*14.6f);
                        CyberBuilder.Block(b.shell,steel,CyberBuilder.Panel,foot+Up*4.6f,f,.22f,9.2f,.22f);
                        CyberBuilder.Block(b.shell,j<0?Rose:Amber,CyberBuilder.Tube,foot-side*(j*.14f)+Up*4.4f,f,.05f,5.4f,.1f);
                        if(strings) continue;
                        var lamp=foot-side*(j*2.4f)+Up*8.7f;
                        CyberBuilder.Bar(b.shell,foot+Up*9,lamp+Up*.1f,.14f,steel,CyberBuilder.Panel);
                        CyberBuilder.Block(b.shell,0xFFE2BC,CyberBuilder.Bulb,lamp,f,1.1f,.09f,.42f);
                        Lamps.Street(lamp-Up*.1f,at.y,"FFD3A0",104,44);
                    }
                    if(!strings) return;
                    Vector3 last=at-side*14.6f+Up*9.1f;
                    for(int k=1;k<=16;k++)
                    {
                        float t=k/16f;
                        var next=Vector3.Lerp(at-side*14.6f,at+side*14.6f,t)+Up*(9.1f-4*t*(1-t)*1.5f);
                        CyberBuilder.Bar(b.trim,last,next,.03f,0x14181E,CyberBuilder.Panel);
                        if(k<16) CyberBuilder.Block(b.trim,k%4==1?Rose:k%4==3?Cyan:0xFFCF90,CyberBuilder.Tube,next-Up*.17f,f,.2f,.28f,.2f);
                        last=next;
                    }
                    for(int k=-1;k<=1;k+=2) Lamps.Street(at+side*(k*6)+Up*7.5f,at.y,"FFD3A0",96,44);
                    return;
                }
                default:
                {
                    // Blades of steel that lean over the road, with a line of light on the inside.
                    if(i%12!=0) return;
                    bool cause=e.Id==CyberLayout.Causeway,bridge=e.Id==CyberLayout.Bridge;
                    for(int j=-1;j<=1;j+=2)
                    {
                        int tone=cause?0xBFF6FF:bridge?(j<0?Violet:Cyan):Alarm;
                        Vector3 foot=at+side*(j*14.7f),knee=at+side*(j*14.9f)+Up*5.6f,tip=at+side*(j*11.6f)+Up*9;
                        CyberBuilder.Bar(b.shell,foot-Up*.4f,knee,.4f,steel,CyberBuilder.Panel,.9f);
                        CyberBuilder.Bar(b.shell,knee-Up*.2f,tip,.3f,steel,CyberBuilder.Panel,.7f);
                        CyberBuilder.Bar(b.shell,foot-side*(j*.24f)+Up*1.2f,knee-side*(j*.24f),.09f,tone,CyberBuilder.Tube);
                        CyberBuilder.Bar(b.shell,knee-side*(j*.24f)-Up*.1f,tip-Up*.24f,.09f,tone,CyberBuilder.Tube);
                        CyberBuilder.Block(b.shell,0xF0F6FF,CyberBuilder.Bulb,tip+side*(j*.5f)-Up*.34f,f,.9f,.08f,.34f);
                        Lamps.Street(tip-Up*.5f,at.y,cause?"D2F2FF":bridge?"D6D6FF":"E2E8F4",105,44);
                    }
                    return;
                }
            }
        }

        // What stands below and beside a road: pavement at ground level, a deck on columns above it.
        void NeonSides(Street e,CyberBuilder b)
        {
            var l=e.Line;
            var (left,right,_)=NeonLines(e.Id);
            const int dark=0x232C38;
            bool street=e.Id==CyberLayout.Street;
            int count=Mathf.CeilToInt((l.Length-196)/9);
            int since=0;
            for(int i=0;i<count;i++)
            {
                float a=Mathf.Lerp(98,l.Length-98,(float)i/count),c=Mathf.Lerp(98,l.Length-98,(float)(i+1)/count);
                Vector3 pa=l.At(a),pc=l.At(c),sa=l.Side(a),sc=l.Side(c);
                bool land0=CyberLayout.OnLand(pa.x,pa.z,20) && CyberLayout.OnLand(pc.x,pc.z,20);
                float ground=land0?CyberLayout.Ground-.4f:-31,rise=Mathf.Min(pa.y,pc.y)-ground;
                bool deck=rise>4.4f;
                float edge=deck?14.75f:street?21.7f:19;
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 p=pa+sa*(j*14),q=pc+sc*(j*14),r=pa+sa*(j*edge),s=pc+sc*(j*edge);
                    float up=street && !deck?.14f:-.04f;
                    // Order the corners so that every face looks up or out.
                    Vector3 p1=j>0?p:q,q1=j>0?q:p,r1=j>0?r:s,s1=j>0?s:r;
                    b.shell.Quad(p1+Up*up,q1+Up*up,s1+Up*up,r1+Up*up);b.shell.Coat(street?0x3A4350:dark,deck?CyberBuilder.Girders:CyberBuilder.Plates);
                    float drop=deck?1.75f:rise+.6f;
                    b.shell.Quad(r1+Up*up,s1+Up*up,s1-Up*drop,r1-Up*drop);b.shell.Coat(0x2B3542,deck?CyberBuilder.Girders:CyberBuilder.Sea);
                    if(!deck) continue;
                    var off=sa*(j*(edge+.02f));var off2=sc*(j*(edge+.02f));
                    Vector3 t=(j>0?pa+off:pc+off2),u=(j>0?pc+off2:pa+off);
                    b.shell.Quad(t-Up*.62f,u-Up*.62f,u-Up*.84f,t-Up*.84f,true);b.shell.Coat(j<0?left:right,CyberBuilder.Tube);
                }
                if(!deck) { since=0;continue; }
                b.shell.Quad(pa-sa*edge-Up*1.75f,pa+sa*edge-Up*1.75f,pc+sc*edge-Up*1.75f,pc-sc*edge-Up*1.75f,true);
                b.shell.Coat(dark,CyberBuilder.Girders);
                if(++since%5!=3 || rise<6 || !FreePier(e,pa)) continue;
                NeonPier(b,pa-Up*1.75f,sa,ground,j:left,k:right,wide:rise>30);
            }
            if(e.Id!=CyberLayout.Docks) return;
            // Two pipes follow the road through the yard.
            for(int j=-1;j<=1;j+=2)
                for(int k=0;k<2;k++)
                    for(float m=126;m<l.Length-126;m+=12)
                    {
                        float n=Mathf.Min(m+12,l.Length-126),off=j*(16.6f+k*1.25f);
                        if(n-m<1) continue;
                        float h=.1f+k*.75f;
                        Vector3 p=l.Lane(m,off)-Up*h,q=l.Lane(n,off)-Up*h;
                        b.shell.Limb(p,q,.5f,.5f,7,k==0?0x6A3520:0x46525A,CyberBuilder.Painted,m);
                        if(k==0) CyberBuilder.Bar(b.trim,l.Lane(m,j*14.6f)-Up*1.2f,l.Lane(m,j*18.6f)-Up*1.2f,.3f,0x2A323C,CyberBuilder.Panel);
                    }
        }

        // A column that opens into two arms, with a line of light on both faces.
        void NeonPier(CyberBuilder b,Vector3 top,Vector3 side,float ground,int j,int k,bool wide)
        {
            const int body=0x2C3643;
            var f=Vector3.Cross(side,Up);
            float w=wide?4.6f:3.4f,fork=Mathf.Min(9,(top.y-ground)*.45f);
            Vector3 mid=top-Up*fork;
            CyberBuilder.Block(b.shell,body,CyberBuilder.Panel,new Vector3(top.x,(mid.y+1+ground)*.5f,top.z),f,w,mid.y+1-ground,3.2f);
            CyberBuilder.Block(b.shell,body,CyberBuilder.Panel,top-Up*.6f,f,27,1.2f,3);
            for(int n=-1;n<=1;n+=2)
            {
                CyberBuilder.Bar(b.shell,mid+side*(n*w*.2f),top+side*(n*11)-Up*.8f,1.9f,body,CyberBuilder.Panel,2.6f);
                CyberBuilder.Block(b.shell,n<0?j:k,CyberBuilder.Tube,new Vector3(top.x,(mid.y+Mathf.Max(ground,0))*.5f,top.z)+f*(n*1.63f),f,.22f,Mathf.Max(1,mid.y-Mathf.Max(ground,0)-2),.06f);
            }
            if(ground>0) Lamps.Glow(new Vector3(top.x,ground+5,top.z)+f*3,Hex(j),26,30);
        }

        // The way into the district: a tide gate as high as a house, with its door pulled up.
        void FloodGate(Street e,CyberBuilder b)
        {
            var l=e.Line;
            float m=e.Id[0]=='Δ'?134:l.Length-134;
            var at=l.At(m);
            var f=l.Forward(m)*(e.Id[0]=='Δ'?1:-1);
            b.Stand(at,f);
            const int wall=0x333E4C,steel=0x1D2631;
            for(int j=-1;j<=1;j+=2)
            {
                float x=j*27.5f;
                // A leg in three steps, down to the sea bed.
                b.Box(wall,CyberBuilder.Sea,x,-13,0,19,46,26);
                b.Box(steel,CyberBuilder.Panel,x+j*1.5f,28,0,13,38,18);
                b.Box(steel,CyberBuilder.Panel,x+j*2.5f,56,0,9,22,13);
                for(int s=-1;s<=1;s+=2)
                {
                    b.Box(Cyan,CyberBuilder.Tube,x-j*4.4f,28,s*9.06f,.34f,34,.1f);
                    b.Box(Alarm,CyberBuilder.Tube,x+j*6.4f,56,s*6.56f,.3f,18,.1f);
                    for(int k=0;k<5;k++) b.Box(0xCFE9FF,CyberBuilder.Tube,x+j*1.2f,14+k*7,s*9.05f,4.2f,.36f,.1f);
                }
                b.Box(Cyan,CyberBuilder.Tube,x-j*9.55f,5.2f,0,.1f,.3f,25);
                b.Box(Alarm,CyberBuilder.Tube,x+j*2.5f,67.6f,0,1.2f,1.2f,1.2f);
                Lamps.Glow(b.P(x-j*10,6,0),"9FEAFF",60,46);
                Lamps.Glow(b.P(x-j*6,16,14),"9FEAFF",70,60);
                Lamps.Glow(b.P(x-j*6,16,-14),"9FEAFF",70,60);
            }
            // The door hangs between the legs.
            b.Box(0x39434E,CyberBuilder.Painted,0,34,0,37,17,3.4f);
            b.Box(steel,CyberBuilder.Panel,0,47,0,46,6,9);
            b.Box(steel,CyberBuilder.Panel,0,60,0,50,4,7);
            for(int k=0;k<7;k++) b.Box(0x2A333D,CyberBuilder.Panel,(k-3)*5.6f,34,0,.9f,17.2f,4.4f);
            for(int s=-1;s<=1;s+=2)
            {
                b.Box(0xFFC629,CyberBuilder.Tube,0,25.9f,s*1.8f,36,.5f,.12f);
                b.Box(Cyan,CyberBuilder.Tube,0,44.2f,s*4.6f,44,.3f,.12f);
                b.Box(Rose,CyberBuilder.Tube,0,62.2f,s*3.6f,48,.34f,.12f);
                for(int k=0;k<12;k++) b.Bar((k-5.5f)*3-1,26.8f,s*1.78f,(k-5.5f)*3+.6f,29,s*1.78f,.42f,0xE8A21C,CyberBuilder.Painted);
            }
            for(int k=-1;k<=1;k++)
            {
                b.Box(0xE8F6FF,CyberBuilder.Bulb,k*10,25.2f,0,3,.16f,1);
                Lamps.Street(b.P(k*10,24.8f,0),at.y,"D2F2FF",420,74);
            }
            var words=new MarketBuilder(Lamps);
            for(int s=-1;s<=1;s+=2) words.Neon4(b.P(0,53.4f,s*4.7f),f*s,34,6.4f,"電脳未来都市",Cyan);
            words.shell.Build(streets,Kit.Tint("FFFFFF",24),world);
        }

        // Two masts carry the bridge to the upper city on lit cables.
        void LightBridge(Street e,CyberBuilder b)
        {
            var l=e.Line;
            const int steel=0x27313D;
            int built=0;
            for(float m=l.Length*.24f;m<l.Length*.8f && built<2;m+=6)
            {
                if(built==1 && m<l.Length*.60f) continue;
                var at=l.At(m);
                if(!FreePier(e,at)) continue;
                built++;
                var f=l.Forward(m);var side=l.Side(m);
                b.Stand(at,f);
                float tall=86;
                for(int j=-1;j<=1;j+=2)
                {
                    CyberBuilder.Bar(b.shell,new Vector3(at.x,-31,at.z)+side*(j*21),at+side*(j*18.6f),4.2f,steel,CyberBuilder.Panel,5);
                    CyberBuilder.Bar(b.shell,at+side*(j*18.6f)-Up*1,at+side*(j*6)+Up*tall,3,steel,CyberBuilder.Panel,3.8f);
                    for(int s=-1;s<=1;s+=2) CyberBuilder.Bar(b.shell,at+side*(j*18.6f)+f*(s*1.95f)+Up*2,at+side*(j*6)+f*(s*1.95f)+Up*tall,.3f,j<0?Violet:Cyan,CyberBuilder.Tube);
                    for(int s=-1;s<=1;s+=2)
                        for(int k=1;k<=9;k++)
                        {
                            float n=m+s*(12+k*15);
                            if(n<120 || n>l.Length-120) continue;
                            var high=at+side*(j*(6+(9-k)*.55f))+Up*(tall-4-(9-k)*4.2f);
                            CyberBuilder.Bar(b.shell,high,l.Lane(n,j*15.1f)-Up*.3f,.16f,j<0?Violet:Cyan,k%2==0?CyberBuilder.Tube:CyberBuilder.Panel);
                        }
                }
                CyberBuilder.Bar(b.shell,at-side*17+Up*16,at+side*17+Up*16,2.4f,steel,CyberBuilder.Panel,3);
                CyberBuilder.Bar(b.shell,at-side*8+Up*(tall-3),at+side*8+Up*(tall-3),2.4f,steel,CyberBuilder.Panel,5);
                CyberBuilder.Block(b.shell,Alarm,CyberBuilder.Tube,at+Up*(tall+1.6f),f,1.4f,1.4f,1.4f);
                for(int s=-1;s<=1;s+=2) CyberBuilder.Block(b.shell,0xD6D6FF,CyberBuilder.Tube,at+Up*14.4f+f*(s*1.3f),f,30,.24f,.1f);
                Lamps.Street(at+Up*13.8f,at.y,"D6D6FF",260,64);
            }
        }

        // The rim of a junction: a ring of machine deck, a line of light and tall lamps.
        void CyberRim(char node,Vector3 centre,List<Vector3> exits)
        {
            var b=new CyberBuilder();
            int tone=NeonTone(node),second=node=='Δ'?Rose:node=='Λ'?Cyan:node=='Σ'?Lime:Amber;
            string lamp=NodeLamp(node);
            const float inner=99.9f,outer=112.5f,high=1.3f;
            for(int i=0;i<72;i++)
            {
                Vector3 a=Quaternion.Euler(0,i*5,0)*Vector3.forward,c=Quaternion.Euler(0,i*5+5,0)*Vector3.forward,f=(a+c).normalized;
                // A ring of light on the road below the hologram, and one at the rim.
                foreach(var (r,wide,rgb,gap) in new[]{(12f,.20f,second,99),(30f,.34f,tone,6),(33f,.12f,second,6),(52f,.16f,tone,12),(54.5f,.55f,second,4),(72f,.14f,tone,18)})
                {
                    // Every circle is broken in its own rhythm.
                    if(i%gap==gap-1 || gap==4 && i%4!=0) continue;
                    b.shell.Quad(centre+a*r+Up*.045f,centre+a*(r+wide)+Up*.045f,centre+c*(r+wide)+Up*.045f,centre+c*r+Up*.045f,true);
                    b.shell.Coat(rgb,CyberBuilder.Pulse);b.shell.Run(i*2.7f,i*2.7f+2.7f,0,1);
                }
                if(i%6==2)
                {
                    // Tracks run out from the middle like the lines of a circuit.
                    var turn=Quaternion.Euler(0,5,0)*f;
                    foreach(var (g,h) in new[]{(centre+f*36,centre+f*44),(centre+f*44,centre+turn*51),(centre+turn*56,centre+turn*70)})
                    {
                        var wide=Vector3.Cross(Up,(h-g).normalized)*.09f;
                        b.shell.Quad(g-wide+Up*.045f,h-wide+Up*.045f,h+wide+Up*.045f,g+wide+Up*.045f,true);
                        b.shell.Coat(i%12==2?tone:second,CyberBuilder.Pulse);b.shell.Run(0,(h-g).magnitude,0,1);
                    }
                }
                if(exits.Exists(v=>Vector3.Dot(v,f)>.965f)) continue;
                Vector3 p=centre+a*inner+Up*high,q=centre+c*inner+Up*high,s=centre+a*outer+Up*high,t=centre+c*outer+Up*high;
                b.shell.Quad(p,s,t,q);b.shell.Coat(0x323C49,CyberBuilder.Plates);
                Vector3 u=centre+a*98.8f+Up*.05f,w=centre+c*98.8f+Up*.05f;
                b.shell.Quad(u,u+a*.2f,w+c*.2f,w,true);b.shell.Coat(tone,CyberBuilder.Pulse);b.shell.Run(i*8.6f,i*8.6f+8.6f,0,1);
                // A parapet towards the city.
                b.shell.Quad(s,s+Up*1.1f,t+Up*1.1f,t);b.shell.Coat(0x2A3442,CyberBuilder.Panel);
                b.shell.Quad(t,t+Up*1.1f,s+Up*1.1f,s);b.shell.Coat(0x2A3442,CyberBuilder.Panel);
                b.shell.Quad(s+Up*1.1f,s+a*.3f+Up*1.1f,t+c*.3f+Up*1.1f,t+Up*1.1f);b.shell.Coat(second,CyberBuilder.Tube);
                var pivot=centre+f*106+Up*high;
                var side=Vector3.Cross(Up,f);
                if(i%3==1)
                {
                    CyberBuilder.Block(b.shell,0x222B36,CyberBuilder.Panel,pivot+Up*4.2f,f,.3f,8.4f,.5f);
                    CyberBuilder.Block(b.shell,tone,CyberBuilder.Tube,pivot-f*.28f+Up*4.4f,f,.08f,6.4f,.06f);
                    CyberBuilder.Bar(b.shell,pivot+Up*8.2f,pivot-f*2.6f+Up*8.4f,.24f,0x222B36,CyberBuilder.Panel);
                    CyberBuilder.Block(b.shell,0xEFF5FF,CyberBuilder.Bulb,pivot-f*2+Up*8.16f,f,1.7f,.1f,.7f);
                    Lamps.Street(pivot+Up*8f-f*2.1f,centre.y,lamp,330,96);
                }
                else if(i%3==2)
                {
                    // Cooling machines with a lit grille.
                    CyberBuilder.Block(b.shell,0x2C3642,CyberBuilder.Panel,pivot+Up*1.2f,f,5.8f,2.4f,3.6f);
                    CyberBuilder.Block(b.shell,i%2==0?tone:second,CyberBuilder.Tube,pivot-f*1.83f+Up*1.9f,f,4.6f,.14f,.06f);
                    CyberBuilder.Block(b.shell,0x46525E,CyberBuilder.Painted,pivot+Up*2.7f+side*1.4f,f,1.6f,.6f,1.6f);
                }
                if(i%18!=9) continue;
                // Four tall blades mark the junction from afar.
                var blade=centre+f*110+Up*high;
                CyberBuilder.Block(b.shell,0x1D2530,CyberBuilder.Panel,blade+Up*14,f,1.1f,28,3);
                for(int j=-1;j<=1;j+=2) CyberBuilder.Block(b.shell,j<0?tone:second,CyberBuilder.Tube,blade+side*(j*.58f)+Up*14.6f,f,.06f,26,.22f);
                Lamps.Glow(blade-f*3+Up*9,Hex(tone),60,60);
            }
            CyberDrum(node,centre,exits,b);
            b.Build(streets,this,false);
        }

        // The body of the junction. The two high ones stand on the roof of a round house.
        void CyberDrum(char node,Vector3 centre,List<Vector3> exits,CyberBuilder b)
        {
            const int sides=72;
            const float r=112.5f;
            float ground=CyberLayout.Ground-.3f;
            bool tall=centre.y>20;
            var style=node=='Λ'?CyberStyle.Glass:CyberStyle.Hive;
            b.Stand(new Vector3(centre.x,ground,centre.z),Vector3.forward,Skin(node=='Λ'?0x2A3A4E:0x3A3A40,node));
            float roof=ground+CyberBuilder.Whole(style,centre.y-3.4f-ground);
            for(int i=0;i<sides;i++)
            {
                Vector3 a=Quaternion.Euler(0,i*5,0)*Vector3.forward*r,c=Quaternion.Euler(0,i*5+5,0)*Vector3.forward*r,n=(a+c).normalized;
                // The wall stays below the road where a road leaves.
                bool open=exits.Exists(v=>Vector3.Dot(v,n)>.965f);
                Vector3 p=centre+a,q=centre+c;
                float low=CyberLayout.OnLand(p.x,p.z,2) && CyberLayout.OnLand(q.x,q.z,2)?ground:-31;
                void Band(float from,float to,int rgb,int code,float push=0)
                {
                    Vector3 u=p+n*push,w=q+n*push;
                    u.y=w.y=0;
                    b.shell.Quad(w+Up*from,w+Up*to,u+Up*to,u+Up*from);
                    b.shell.Coat(rgb,code);
                }
                if(tall) b.Wall((p+q)*.5f,n,Vector3.Distance(p,q),ground,roof,style,i%4,ground);
                Band(tall?roof:low,centre.y+(open?-.25f:1.3f),0x2C3642,tall?CyberBuilder.Girders:CyberBuilder.Sea);
                Band(centre.y-.6f,centre.y-.2f,NeonTone(node),CyberBuilder.Tube,.06f);
                if(tall && low<0) Band(low,ground,0x323D4A,CyberBuilder.Sea);
            }
        }
    }
}
