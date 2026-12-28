using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // One body for everybody on the crossings. It holds every coat, bag and umbrella, and the
    // shader folds away what a person does not wear. Metres, standing straight, looking along Z.
    // UV0: what it is made of, which part moves it, how far it follows the knee or elbow, and the
    // flag it needs (0 when everybody has it).
    internal sealed class CrowdShapes
    {
        const int Skin=0,Hair=1,Top=2,Legs=3,Shoe=4,Goods=5,Canopy=6,Dark=7;
        const int Trunk=0,LeftLeg=1,LeftArm=3,RightArm=4,Head=5,Hem=6,Held=7;
        readonly List<Vector3> at=new List<Vector3>(),normal=new List<Vector3>();
        readonly List<Vector4> part=new List<Vector4>();
        readonly List<int> order=new List<int>();

        struct Ring
        {
            public Vector3 C;public float X,Z,Bend;
            public Ring(float x,float y,float z,float rx,float rz,float bend=0) { C=new Vector3(x,y,z);X=rx;Z=rz;Bend=bend; }
        }

        int Point(Vector3 p,Vector3 n,int stuff,int limb,float bend,int flag)
        {
            at.Add(p);normal.Add(n.normalized);part.Add(new Vector4(stuff,limb,bend,flag));
            return at.Count-1;
        }
        void Face(int a,int b,int c)
        {
            var n=Vector3.Cross(at[b]-at[a],at[c]-at[a]);
            if(n.sqrMagnitude<1e-12f) return;
            order.Add(a);
            if(Vector3.Dot(n,normal[a]+normal[b]+normal[c])<0) { order.Add(c);order.Add(b); }
            else { order.Add(b);order.Add(c); }
        }
        // Rings from top to bottom with a skin around them.
        void Tube(int sides,int stuff,int limb,int flag,bool closed,params Ring[] rings)
        {
            int first=at.Count;
            for(int r=0;r<rings.Length;r++)
            {
                var o=rings[r];
                // The slope of the side tips the normal up or down.
                var a=rings[Mathf.Max(0,r-1)];var b=rings[Mathf.Min(rings.Length-1,r+1)];
                float slope=((b.X+b.Z)-(a.X+a.Z))*.5f/Mathf.Max(.02f,Mathf.Abs(a.C.y-b.C.y));
                for(int i=0;i<sides;i++)
                {
                    float g=(i+.5f)*Mathf.PI*2/sides,x=Mathf.Cos(g),z=Mathf.Sin(g);
                    Point(o.C+new Vector3(x*o.X,0,z*o.Z),new Vector3(x/Mathf.Max(o.X,.01f),0,z/Mathf.Max(o.Z,.01f)).normalized+Vector3.up*slope,stuff,limb,o.Bend,flag);
                }
            }
            for(int r=0;r+1<rings.Length;r++)
                for(int i=0;i<sides;i++)
                {
                    int a=first+r*sides+i,b=first+r*sides+(i+1)%sides;
                    Face(a,b,b+sides);Face(a,b+sides,a+sides);
                }
            if(!closed) return;
            foreach(int r in new[]{0,rings.Length-1})
            {
                var up=Vector3.up*(rings[0].C.y>=rings[rings.Length-1].C.y==(r==0)?1:-1);
                int base0=at.Count;
                for(int i=0;i<sides;i++) Point(at[first+r*sides+i],up,stuff,limb,rings[r].Bend,flag);
                for(int i=1;i+1<sides;i++) Face(base0,base0+i,base0+i+1);
            }
        }
        void Ball(Vector3 c,Vector3 r,int sides,int rows,int stuff,int limb,int flag,System.Func<Vector3,Vector3> shape=null)
        {
            int first=at.Count;
            for(int j=0;j<=rows;j++)
                for(int i=0;i<sides;i++)
                {
                    float e=Mathf.PI*(j/(float)rows-.5f),g=(i+.5f)*Mathf.PI*2/sides;
                    var d=new Vector3(Mathf.Cos(e)*Mathf.Cos(g),Mathf.Sin(e),Mathf.Cos(e)*Mathf.Sin(g));
                    var p=shape!=null?shape(d):d;
                    Point(c+Vector3.Scale(p,r),new Vector3(d.x/r.x,d.y/r.y,d.z/r.z),stuff,limb,1,flag);
                }
            for(int j=0;j<rows;j++)
                for(int i=0;i<sides;i++)
                {
                    int a=first+j*sides+i,b=first+j*sides+(i+1)%sides;
                    Face(a,b,b+sides);Face(a,b+sides,a+sides);
                }
        }
        void Box(Vector3 c,Vector3 size,int stuff,int limb,float bend,int flag)
        {
            for(int k=0;k<6;k++)
            {
                var n=k==0?Vector3.right:k==1?Vector3.left:k==2?Vector3.up:k==3?Vector3.down:k==4?Vector3.forward:Vector3.back;
                Vector3 u=k<2?Vector3.forward:Vector3.right,v=Vector3.Cross(n,u);
                int a=at.Count;
                for(int i=0;i<4;i++)
                    Point(c+Vector3.Scale(size*.5f,n+u*(i==0 || i==3?-1:1)+v*(i<2?-1:1)),n,stuff,limb,bend,flag);
                Face(a,a+1,a+2);Face(a,a+2,a+3);
            }
        }

        public static Mesh Body(bool near)
        {
            var s=new CrowdShapes();
            int round=near?10:5,limb=near?7:4;
            for(int k=0;k<2;k++)
            {
                float x=k==0?-1:1;
                int leg=LeftLeg+k,arm=LeftArm+k;
                if(near)
                {
                    s.Tube(limb,Legs,leg,0,false,new Ring(x*.086f,.95f,-.005f,.088f,.102f),new Ring(x*.088f,.82f,0,.086f,.098f),new Ring(x*.086f,.66f,.004f,.068f,.077f),
                        new Ring(x*.084f,.54f,.006f,.057f,.063f,.12f),new Ring(x*.084f,.48f,.006f,.055f,.061f,.5f),new Ring(x*.084f,.42f,0,.054f,.060f,.88f),
                        new Ring(x*.084f,.30f,-.010f,.053f,.062f,1),new Ring(x*.084f,.15f,-.008f,.044f,.051f,1),new Ring(x*.084f,.075f,-.004f,.047f,.056f,1));
                    s.Ball(new Vector3(x*.088f,.045f,.045f),new Vector3(.049f,.047f,.135f),8,4,Shoe,leg,0,d=>new Vector3(d.x,Mathf.Max(d.y,-.92f)*(d.z>.2f?.80f:1),d.z));
                    s.Tube(limb,Top,arm,0,false,new Ring(x*.150f,1.455f,0,.030f,.040f),new Ring(x*.180f,1.435f,0,.050f,.060f),new Ring(x*.196f,1.37f,0,.053f,.062f),
                        new Ring(x*.206f,1.24f,0,.045f,.052f),new Ring(x*.212f,1.16f,0,.041f,.046f,.15f),new Ring(x*.215f,1.12f,0,.040f,.045f,.5f),new Ring(x*.218f,1.08f,0,.039f,.044f,.85f),
                        new Ring(x*.224f,.97f,0,.036f,.040f,1),new Ring(x*.229f,.875f,0,.032f,.036f,1));
                    s.Ball(new Vector3(x*.231f,.825f,.006f),new Vector3(.020f,.062f,.036f),6,4,Skin,arm,0);
                }
                else
                {
                    s.Tube(limb,Legs,leg,0,false,new Ring(x*.086f,.95f,0,.088f,.102f),new Ring(x*.086f,.66f,.004f,.068f,.077f),new Ring(x*.084f,.48f,.006f,.056f,.062f,.5f),
                        new Ring(x*.084f,.30f,-.01f,.053f,.062f,1),new Ring(x*.084f,.06f,0,.046f,.055f,1));
                    s.Box(new Vector3(x*.088f,.04f,.045f),new Vector3(.085f,.08f,.25f),Shoe,leg,1,0);
                    s.Tube(limb,Top,arm,0,false,new Ring(x*.170f,1.455f,0,.045f,.055f),new Ring(x*.200f,1.33f,0,.050f,.058f),new Ring(x*.215f,1.12f,0,.040f,.045f,.5f),new Ring(x*.229f,.875f,0,.032f,.036f,1));
                    s.Box(new Vector3(x*.231f,.825f,.006f),new Vector3(.036f,.11f,.06f),Skin,arm,1,0);
                }
            }
            if(near)
            {
                s.Tube(round,Legs,Trunk,0,true,new Ring(0,1.05f,0,.136f,.098f),new Ring(0,.97f,-.004f,.158f,.114f),new Ring(0,.90f,-.006f,.160f,.116f),new Ring(0,.84f,-.002f,.140f,.100f));
                s.Tube(round,Top,Trunk,0,false,new Ring(0,1.535f,-.004f,.060f,.060f),new Ring(0,1.495f,-.004f,.078f,.070f),new Ring(0,1.462f,-.004f,.150f,.088f),new Ring(0,1.40f,0,.172f,.108f),
                    new Ring(0,1.29f,.006f,.170f,.120f),new Ring(0,1.17f,.002f,.152f,.108f),new Ring(0,1.08f,0,.148f,.106f),new Ring(0,.97f,-.004f,.168f,.124f),new Ring(0,.93f,-.004f,.170f,.126f));
                s.Tube(7,Skin,Head,0,false,new Ring(0,1.60f,.004f,.048f,.054f),new Ring(0,1.47f,-.004f,.054f,.058f));
                // The face narrows towards the chin, and a nose stands out of it.
                s.Ball(new Vector3(0,1.632f,.010f),new Vector3(.077f,.112f,.095f),12,9,Skin,Head,0,d=>
                {
                    float chin=Mathf.Clamp01(-d.y),nose=d.z>.9f && d.y<.1f && d.y>-.45f?1.13f:1;
                    return new Vector3(d.x*(1-.34f*chin),d.y,d.z*nose*(1-.10f*chin));
                });
                s.Ball(new Vector3(0,1.650f,-.002f),new Vector3(.090f,.114f,.110f),14,12,Hair,Head,0,Fringe);
            }
            else
            {
                s.Tube(round,Legs,Trunk,0,true,new Ring(0,1.04f,0,.138f,.100f),new Ring(0,.90f,-.006f,.160f,.116f),new Ring(0,.84f,0,.140f,.100f));
                s.Tube(round,Top,Trunk,0,false,new Ring(0,1.53f,0,.060f,.060f),new Ring(0,1.45f,0,.160f,.095f),new Ring(0,1.29f,.004f,.170f,.118f),new Ring(0,1.08f,0,.148f,.106f),new Ring(0,.93f,-.004f,.170f,.126f));
                s.Ball(new Vector3(0,1.620f,.010f),new Vector3(.075f,.122f,.092f),6,4,Skin,Head,0);
                s.Ball(new Vector3(0,1.650f,-.004f),new Vector3(.088f,.108f,.104f),6,4,Hair,Head,0,Fringe);
            }
            s.Tube(near?9:5,Hair,Head,CrowdWalk.LongHair,false,new Ring(0,1.70f,-.035f,.080f,.070f),new Ring(0,1.60f,-.042f,.090f,.066f),new Ring(0,1.49f,-.056f,.094f,.056f),new Ring(0,1.38f,-.082f,.088f,.038f),new Ring(0,1.33f,-.088f,.060f,.020f));
            // A coat and a skirt share their shape. The coat keeps the colour of the jacket.
            foreach(int flag in new[]{CrowdWalk.Coat,CrowdWalk.Skirt})
            {
                bool coat=flag==CrowdWalk.Coat;
                s.Tube(round,coat?Top:Goods,Hem,flag,false,new Ring(0,1.08f,0,.154f,.114f),new Ring(0,.96f,-.004f,.178f,.136f,.1f),new Ring(0,.80f,-.004f,.190f,.150f,.45f),
                    new Ring(0,coat?.60f:.58f,-.004f,coat?.200f:.225f,coat?.165f:.190f,1));
            }
            s.Tube(near?8:5,Dark,Head,CrowdWalk.Cap,true,new Ring(0,1.768f,-.004f,.060f,.070f),new Ring(0,1.735f,-.002f,.094f,.108f),new Ring(0,1.672f,0,.097f,.111f));
            s.Box(new Vector3(0,1.683f,.135f),new Vector3(.13f,.012f,.09f),Dark,Head,1,CrowdWalk.Cap);
            s.Box(new Vector3(0,1.25f,-.185f),new Vector3(.27f,.38f,.14f),Goods,Trunk,0,CrowdWalk.Pack);
            if(near) s.Box(new Vector3(0,1.19f,-.27f),new Vector3(.20f,.18f,.05f),Goods,Trunk,0,CrowdWalk.Pack);
            s.Box(new Vector3(-.24f,.61f,.01f),new Vector3(.09f,.26f,.24f),Goods,LeftArm,1,CrowdWalk.Bag);
            s.Box(new Vector3(-.236f,.765f,.01f),new Vector3(.012f,.10f,.12f),Dark,LeftArm,1,CrowdWalk.Bag);
            s.Box(new Vector3(.232f,.79f,.040f),new Vector3(.070f,.135f,.012f),Dark,RightArm,1,CrowdWalk.Phone);
            var hand=new Vector3(.195f,1.27f,.30f);
            var tip=new Vector3(.10f,2.12f,.12f);
            s.Tube(4,Dark,Held,CrowdWalk.Umbrella,false,new Ring(tip.x,tip.y+.05f,tip.z,.008f,.008f),new Ring(hand.x,hand.y-.05f,hand.z,.010f,.010f));
            int ribs=near?10:7;
            foreach(int side in new[]{1,-1})
            {
                int peak=s.Point(tip,Vector3.up*side,Canopy,Held,0,CrowdWalk.Umbrella),ring=s.at.Count;
                for(int r=1;r<=2;r++)
                    for(int i=0;i<ribs;i++)
                    {
                        float g=i*Mathf.PI*2/ribs;
                        var d=new Vector3(Mathf.Cos(g),0,Mathf.Sin(g));
                        s.Point(tip+d*(r==1?.30f:.53f)-Vector3.up*(r==1?.065f:.225f),(Vector3.up*(r==1?1:.62f)+d*(r==1?.4f:.8f))*side,Canopy,Held,r*.5f,CrowdWalk.Umbrella);
                    }
                for(int i=0;i<ribs;i++)
                {
                    int j=(i+1)%ribs;
                    s.Face(peak,ring+i,ring+j);
                    s.Face(ring+i,ring+ribs+i,ring+ribs+j);s.Face(ring+i,ring+ribs+j,ring+j);
                }
            }
            var mesh=new Mesh{name=near?"Person":"Person far away"};
            mesh.SetVertices(s.at);mesh.SetNormals(s.normal);mesh.SetUVs(0,s.part);
            mesh.SetTriangles(s.order,0);
            mesh.bounds=new Bounds(Vector3.up,Vector3.one*3);
            mesh.UploadMeshData(true);
            return mesh;
        }
        // Hair over the back and the top. In front it ends above the eyes, inside the head.
        static Vector3 Fringe(Vector3 d)
        {
            // The line of the hair falls from a parting on one side towards both temples.
            float front=Mathf.InverseLerp(.05f,.55f,d.z),parting=Mathf.Abs(d.x-.32f);
            float low=Mathf.Lerp(d.z>-.25f?-.46f:-.78f,.47f-.36f*parting,Mathf.SmoothStep(0,1,front));
            // A little body on top, less at the neck.
            if(d.y>=low) return d*(1+.05f*Mathf.Clamp01(d.y)*Mathf.Clamp01(1.2f-parting));
            var p=d*Mathf.Lerp(.82f,.70f,front);
            if(front>.4f) p.y=Mathf.Max(p.y,-.1f);
            return p;
        }
    }
}
