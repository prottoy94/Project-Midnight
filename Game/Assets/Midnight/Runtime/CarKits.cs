using System;
using UnityEngine;
using Face=Midnight.CarShape.Side;

namespace Midnight
{
    // Bolt-on parts. Every kit is laid out from the lines of the car that wears it.
    internal static partial class CarDesigns
    {
        static float BladeY(int model)=>new[]{-.135f,-.150f,-.145f,-.118f,-.060f,-.165f}[model];

        // 1 is a slim blade. 2 is a wide splitter with fences and two dive plates a side.
        public static CarShape Front(int model,int option)
        {
            var car=new CarShape(Lines(model));
            float y=BladeY(model);
            if(option==1) car.Lip(Coat.Gloss,y,model==3?.74f:.80f,model==0?.065f:.072f,.012f);
            else
            {
                float wide=model==3?.76f:.83f;
                car.Lip(Coat.Gloss,y-.008f,wide,.125f,.014f);
                car.Lip(Coat.Metal,y+.004f,wide-.05f,.040f,.010f);
                Vector3 On(float x,float h,out Vector3 n)
                {
                    var p=car.Hit(Face.Front,V(x,h));
                    n=car.Normal(p);n.y=0;n.Normalize();
                    return p;
                }
                var end=On(wide-.035f,y+.02f,out var away);
                float turn=Mathf.Atan2(away.x,away.z)*Mathf.Rad2Deg;
                car.Block(Coat.Gloss,end+away*.050f+Vector3.up*.018f,new Vector3(.006f,.052f,.075f),7,CarShape.Turn(0,turn*.5f,0),8);
                for(int i=0;i<2;i++)
                {
                    var p=On((model==3?.705f:.775f)-.012f*i,y+(model==4?.170f:.115f)+.085f*i,out var n);
                    float a=Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg;
                    car.Block(Coat.Gloss,p+n*.022f,new Vector3(.070f-.010f*i,.006f,.052f),5,CarShape.Turn(-14,a,-4),8);
                }
            }
            car.Mirror();
            return car;
        }

        // 1 is a low blade between the wheels. 2 stands wider and lifts a fin before the rear wheel.
        public static CarShape Sides(int model,int option)
        {
            var car=new CarShape(Lines(model));
            var l=car.L;
            float a=l.Axle-CarLines.Arch-.02f,wide=option==1?.034f:.062f,low=l.Sill[0]+(option==1?.004f:-.012f);
            var part=car[Coat.Gloss];
            int start=part.At.Count;
            const int n=30;
            for(int i=0;i<=n;i++)
            {
                float u=i/(float)n,z=Mathf.Lerp(-a,a,u);
                float x=car.Hit(Face.Right,V(z,l.Sill[0]+.050f)).x-.012f;
                // The blade leaves the body behind the front wheel and is widest at the back.
                float reach=.012f+wide*Mathf.SmoothStep(0,1,Mathf.Min(1,(1-u)*3))*(1-.35f*u);
                float lift=option==2?.050f*Mathf.Pow(1-u,6):.0f,t=.011f;
                Vector3 A=new Vector3(x,low+t+lift*.4f,z),B=new Vector3(x+reach,low+t+lift,z),C=new Vector3(x+reach,low-t+lift,z),D=new Vector3(x-.05f,low-t,z);
                part.Add(A,Vector3.up);part.Add(B,Vector3.up);
                part.Add(B,Vector3.right);part.Add(C,Vector3.right);
                part.Add(C,Vector3.down);part.Add(D,Vector3.down);
            }
            for(int i=0;i<n;i++)
                foreach(int k in new[]{0,2,4})
                { int j=start+6*i+k;part.Face(j,j+6,j+7);part.Face(j,j+7,j+1); }
            foreach(int s in new[]{0,1})
            {
                float z=s==0?-a:a;
                float x=car.Hit(Face.Right,V(z,l.Sill[0]+.050f)).x;
                car.Block(Coat.Gloss,new Vector3(x-.006f+(s==0?wide*.4f:0),low+.004f,z),new Vector3(s==0?wide*.62f:.022f,.013f,.010f),6,null,6);
            }
            if(option==2)
            {
                float z=-a+.075f,x=car.Hit(Face.Right,V(z,l.Sill[0]+.09f)).x;
                car.Block(Coat.Gloss,new Vector3(x+wide*.74f,low+.075f,z),new Vector3(.006f,.062f,.070f),6,CarShape.Turn(0,0,-10),8);
                car.Band(Coat.Metal,Face.Right,.010f,.005f,V(-a+.22f,l.Sill[0]+.075f),V(a-.10f,l.Sill[0]+.075f));
            }
            car.Mirror();
            return car;
        }

        // A cambered blade across the car. The middle can sit higher than the ends.
        static void Foil(CarShape car,Coat coat,float y,float z,float half,float chord,float angle,float arch=0,float sweep=0)
        {
            var part=car[coat];
            const int n=14,m=10;
            var ring=new Vector2[2*m];
            for(int i=0;i<m;i++)
            {
                float t=i/(float)(m-1),e=1-Mathf.Cos(t*Mathf.PI*.5f);
                // Leading edge first, over the top, then back underneath.
                float camber=-.10f*Mathf.Sin(Mathf.PI*e),thick=.105f*Mathf.Sqrt(Mathf.Max(0,e))*(1-e)+.010f;
                ring[i]=V(e-.5f,camber+thick);
                ring[2*m-1-i]=V(e-.5f,camber-thick*.55f);
            }
            float c=Mathf.Cos(angle*Mathf.Deg2Rad),s=Mathf.Sin(angle*Mathf.Deg2Rad);
            int start=part.At.Count,w=2*m+1;
            for(int i=0;i<=n;i++)
            {
                float u=i/(float)n,x=half*u,up=arch*(1-u*u*u),back=sweep*u*u;
                for(int j=0;j<w;j++)
                {
                    Vector2 q=ring[j%(2*m)],a=ring[(j+2*m-1)%(2*m)],b=ring[(j+1)%(2*m)],d=(b-a).normalized;
                    Vector2 o=V(d.y,-d.x);
                    if(j%(2*m)<m) { if(o.y<0) o=-o; } else if(o.y>0) o=-o;
                    if(j%(2*m)==0) o=V(-1,.15f);
                    // Rear is -z, so the profile runs backwards. The trailing edge climbs.
                    float pz=-(q.x*c-q.y*s),py=q.x*s+q.y*c,nz=-(o.x*c-o.y*s),ny=o.x*s+o.y*c;
                    part.Add(new Vector3(x,y+up+py*chord,z-back+pz*chord),new Vector3(0,ny,nz).normalized);
                }
            }
            for(int i=0;i<n;i++)
                for(int j=0;j<2*m;j++)
                {
                    int k=start+i*w+j;
                    part.Face(k,k+w,k+w+1);
                    part.Face(k,k+w+1,k+1);
                }
        }

        // Height, distance from the middle of the car and half width of the tall wing, then its feet.
        static readonly float[][] Wings={
            new[]{1.150f,-1.80f,.72f,-1.56f,.40f},new[]{.800f,-2.12f,.82f,-2.02f,.46f},new[]{.950f,-2.25f,.84f,-2.12f,.46f},
            new[]{1.315f,-1.62f,.66f,-1.42f,.38f},new[]{1.440f,-1.98f,.76f,-1.62f,.42f},new[]{.825f,-2.10f,.89f,-1.98f,.50f}};

        // 1 is the part drawn for that car. 2 is a tall wing on two necks.
        public static CarShape Aero(int model,int option=1)
        {
            var car=new CarShape(Lines(model));
            void End(float x,float y,float z,float h,float l)
                =>car.Block(Coat.Gloss,new Vector3(x,y,z),new Vector3(.008f,h,l),7,null,8);
            if(option==2)
            {
                var w=Wings[model];
                float y=w[0],z=w[1],half=w[2],x=w[4],foot=car.Hit(Face.Top,V(x,w[3])).y;
                Foil(car,Coat.Gloss,y,z,half,.270f,9,0,.02f);
                Foil(car,Coat.Gloss,y+.060f,z-.150f,half,.085f,30,0,.02f);
                End(half,y-.012f,z-.030f,.105f,.185f);
                car.Block(Coat.Red,new Vector3(half+.0085f,y+.050f,z-.030f),new Vector3(.001f,.005f,.120f),8,null,4);
                // The neck leans back from its foot and holds the wing from above the leading edge.
                var a=new Vector3(x,foot-.012f,w[3]);var b=new Vector3(x,y+.022f,z+.035f);
                var d=b-a;
                car.Block(Coat.Metal,(a+b)*.5f,new Vector3(.010f,d.magnitude*.5f+.012f,.044f),6,CarShape.Turn(Mathf.Atan2(d.z,d.y)*Mathf.Rad2Deg,0,0),10);
                car.Block(Coat.Gloss,new Vector3(x,foot+.004f,w[3]),new Vector3(.030f,.010f,.075f),5,null,8);
            }
            else switch(model)
            {
                case 0:
                    car.Block(Coat.Gloss,new Vector3(0,1.012f,-1.83f),new Vector3(.62f,.015f,.135f),5,CarShape.Turn(-9,0,0));
                    End(.615f,.985f,-1.83f,.062f,.15f);
                    End(.26f,.955f,-1.79f,.062f,.085f);
                    break;
                case 1:
                    // The tail rises out of the boot lid in body colour with a dark edge.
                    car.Block(Coat.Paint,new Vector3(0,.528f,-2.105f),new Vector3(.70f,.030f,.150f),4,CarShape.Turn(17,0,0));
                    car.Block(Coat.Gloss,new Vector3(0,.572f,-2.238f),new Vector3(.70f,.010f,.022f),5,CarShape.Turn(17,0,0),10);
                    break;
                case 2:
                    car.Block(Coat.Gloss,new Vector3(0,.875f,-2.235f),new Vector3(.80f,.016f,.140f),5,CarShape.Turn(9,0,0));
                    car.Block(Coat.Gloss,new Vector3(0,.918f,-2.350f),new Vector3(.79f,.007f,.045f),5,CarShape.Turn(28,0,0),10);
                    End(.80f,.868f,-2.245f,.090f,.165f);
                    car.Block(Coat.Metal,new Vector3(.46f,.735f,-2.17f),new Vector3(.011f,.155f,.052f),6,CarShape.Turn(-12,0,0),10);
                    break;
                case 3:
                    // A sun visor for the rear window.
                    Foil(car,Coat.Paint,1.135f,-1.700f,.600f,.300f,6,.012f);
                    End(.600f,1.095f,-1.690f,.060f,.150f);
                    break;
                case 4:
                    Foil(car,Coat.Paint,1.170f,-1.960f,.610f,.330f,4,.018f);
                    End(.610f,1.130f,-1.945f,.062f,.165f);
                    car.Block(Coat.Gloss,new Vector3(0,.822f,-2.215f),new Vector3(.70f,.014f,.085f),4,CarShape.Turn(16,0,0));
                    break;
                default:
                    Foil(car,Coat.Paint,.600f,-2.090f,.840f,.300f,7,.020f,.03f);
                    Foil(car,Coat.Gloss,.632f,-2.255f,.840f,.060f,24,.020f,.03f);
                    car.Block(Coat.Metal,new Vector3(.34f,.535f,-2.060f),new Vector3(.014f,.075f,.050f),6,CarShape.Turn(-10,0,0),8);
                    break;
            }
            car.Mirror();
            return car;
        }
    }
}
