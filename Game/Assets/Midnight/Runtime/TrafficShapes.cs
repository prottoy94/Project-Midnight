using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Face=Midnight.CarShape.Side;

namespace Midnight
{
    // Everyday vehicles for the streets. All of them are original designs with invented
    // operators. They share the body builder of the race cars, with simpler details.
    // Each has a second, much lighter mesh for the distance.
    internal static class TrafficShapes
    {
        public const int Kind=28;
        public const float Lift=.352f;   // from the road to the origin of every vehicle
        // Wheel radius, half track, distance of both axles from the middle, tyre width.
        public static readonly Vector4[] Wheels={new Vector4(.33f,.745f,1.36f,.20f),new Vector4(.34f,.775f,1.36f,.21f),
            new Vector4(.30f,.70f,1.18f,.165f),new Vector4(.345f,.80f,1.44f,.215f),new Vector4(.335f,.80f,1.42f,.205f),
            new Vector4(.37f,.86f,1.90f,.21f),new Vector4(.41f,.92f,2.02f,.24f),new Vector4(.48f,1.06f,2.90f,.28f)};
        static readonly Task<CarShape>[] near=new Task<CarShape>[8],far=new Task<CarShape>[8];
        static readonly Mesh[] nearMesh=new Mesh[8],farMesh=new Mesh[8];

        public static void Prepare()
        {
            for(int i=0;i<near.Length;i++) { Start(i,true);Start(i,false); }
        }
        static Task<CarShape> Start(int kind,bool fine)
        {
            var list=fine?near:far;
            return list[kind]??=Task.Run(()=>Build(kind,fine));
        }
        static bool Done(int kind,bool fine)=>(fine?nearMesh:farMesh)[kind] || Start(kind,fine).IsCompleted;
        public static bool Ready(int kind)=>Done(kind,true) && Done(kind,false);
        // Hands one finished body at a time to the graphics card. True when all are there.
        public static bool Upload()
        {
            bool all=true;
            for(int i=0;i<16;i++)
            {
                int kind=i/2;
                bool fine=i%2==0;
                if((fine?nearMesh:farMesh)[kind]) continue;
                all=false;
                if(!Start(kind,fine).IsCompleted) continue;
                Body(kind,fine);
                return false;
            }
            return all;
        }
        public static Mesh Body(int kind,bool fine)
        {
            var list=fine?nearMesh:farMesh;
            if(!list[kind])
            {
                list[kind]=Pack(kind,fine,Start(kind,fine).Result);
                // The points now live on the graphics card.
                (fine?near:far)[kind]=null;
            }
            return list[kind];
        }

        // Where the lenses of the right side sit, front and rear, for the glow in front of them.
        static readonly Vector3[] headlamp=new Vector3[8],taillamp=new Vector3[8];
        public static Vector3 Lens(int kind,bool front)=>(front?headlamp:taillamp)[kind];

        static Vector2 V(float x,float y)=>new Vector2(x,y);
        static Func<float,Vector2> Line(float x0,float y0,float x1,float y1)=>u=>V(Mathf.Lerp(x0,x1,u),Mathf.Lerp(y0,y1,u));

        internal static CarLines Lines(int kind)
        {
            var w=Wheels[kind];
            var l=kind==0?Taxi():kind==1?Saloon():kind==2?Compact():kind==3?People():kind==4?Van():kind==5?Minibus():kind==6?Lorry():Bus();
            l.Axle=w.z;l.Track=w.y;l.HubY=w.x-Lift;l.Opening=w.x+.045f;
            return l;
        }

        internal static CarShape Build(int kind,bool fine)
        {
            var car=new CarShape(Lines(kind));
            var l=car.L;
            bool big=kind>=5;
            float ends=l.End-l.Core;
            if(fine) car.Wrap(big?52:kind<2?44:56,Mathf.CeilToInt(ends*2/(big?.12f:kind<2?.085f:.065f))+(big?44:40),true);
            else car.Wrap(16,Mathf.CeilToInt(ends*2/(big?.42f:.28f))+15,false);
            if(!fine) car.Rise=3;
            if(kind==6) car.Trim(p=>p.z-1.42f);
            if(kind==7) Sweep(car,fine);
            car.Arches(Coat.Paint,.012f,fine?22:9);
            if(kind<5) CarDetails(car,kind,fine);
            else if(kind==5) MinibusDetails(car,fine);
            else if(kind==6) LorryDetails(car,fine);
            else BusDetails(car,fine);
            car.Mirror();
            if(kind==0) RoofLamp(car,l.Roof[-.1f]+.035f);
            else if(kind==5) { Board(car,Face.Front,2.115f,1.24f,.21f);Board(car,Face.Rear,2.115f,.62f,.19f); }
            else if(kind==7) { Board(car,Face.Front,2.30f,1.72f,.34f);Board(car,Face.Rear,2.33f,.80f,.28f);KerbDoors(car,fine); }
            return car;
        }

        // ---- Shared fittings ---------------------------------------------------

        // A flat lit panel. Its colour channels carry the place on the panel and its kind.
        static void Lit(CarShape car,Vector3 at,Vector3 right,Vector3 up,int type)
        {
            var part=car[Coat.Sign];
            part.Tone??=new Dictionary<int,Color32>();
            var n=Vector3.Cross(up,right).normalized;
            int k=part.At.Count;
            for(int i=0;i<4;i++)
            {
                float u=i%2,v=i/2;
                part.Tone[part.Add(at+right*(u-.5f)+up*(v-.5f),n)]=new Color32((byte)(u*255),(byte)(v*255),(byte)type,0);
            }
            part.Face(k,k+1,k+3);part.Face(k,k+3,k+2);
        }
        // The lamp on a taxi roof has a sign in front and behind, and glows on every side.
        static void RoofLamp(CarShape car,float y)
        {
            const float w=.46f,h=.13f,d=.17f,z=-.085f;
            var mid=new Vector3(0,y+h*.5f,z);
            Lit(car,mid+Vector3.forward*d*.5f,Vector3.left*w,Vector3.up*h,0);
            Lit(car,mid+Vector3.back*d*.5f,Vector3.right*w,Vector3.up*h,0);
            Lit(car,mid+Vector3.right*w*.5f,Vector3.forward*d,Vector3.up*h,2);
            Lit(car,mid+Vector3.left*w*.5f,Vector3.back*d,Vector3.up*h,2);
            Lit(car,mid+Vector3.up*h*.5f,Vector3.right*w,Vector3.forward*d,2);
        }
        // A route display that follows the skin. The text reads towards the right from outside.
        static void Board(CarShape car,Face side,float y,float width,float height)
        {
            const int n=6;
            var part=car[Coat.Sign];
            part.Tone??=new Dictionary<int,Color32>();
            int k=part.At.Count,turn=side==Face.Front?-1:1;
            for(int i=0;i<=n;i++)
                for(int j=0;j<2;j++)
                {
                    float u=i/(float)n;
                    var p=car.Hit(side,V((u-.5f)*width*turn,y+(j-.5f)*height));
                    var o=car.Normal(p);
                    part.Tone[part.Add(p+o*(.013f*car.Rise),o)]=new Color32((byte)Mathf.RoundToInt(u*255),(byte)(j*255),1,0);
                }
            for(int i=0;i<n;i++) { part.Face(k+2*i,k+2*i+2,k+2*i+3);part.Face(k+2*i,k+2*i+3,k+2*i+1); }
        }

        static void Plate(CarShape car,float y,float z,bool fine)
        {
            var part=car[Coat.Plate];
            part.Tone??=new Dictionary<int,Color32>();
            int k=part.At.Count;
            car.Block(Coat.Plate,new Vector3(0,y,z),new Vector3(.21f,.05f,.006f),fine?14:8,null,fine?5:3);
            for(;k<part.At.Count;k++) part.Tone[k]=new Color32((byte)Mathf.RoundToInt(y*100),0,0,0);
        }
        static void Mirrors(CarShape car,float x,float y,float z,float size)
        {
            car.Block(Coat.Gloss,new Vector3(x,y,z),new Vector3(.075f,.07f,.05f)*size,3.4f,CarShape.Turn(0,12,0),6);
            car.Block(Coat.Gloss,new Vector3(x-.09f*size,y-.06f*size,z),new Vector3(.06f,.016f,.03f)*size,4,CarShape.Turn(0,0,22),4);
        }

        // ---- Cars and the van ---------------------------------------------------

        static CarLines Taxi()=>new CarLines
        {
            // An upright four-door with a separate boot.
            End=2.32f,High=1.5f,
            Plan=new Curve(-2.32f,.80f,-1.8f,.855f,-1.3f,.87f,0,.87f,1.3f,.865f,1.85f,.84f,2.32f,.77f),
            Line=new Curve(-2.32f,.42f,0,.44f,2.32f,.36f),
            Sill=new Curve(-2.32f,-.03f,-1.8f,-.10f,1.8f,-.12f,2.32f,-.09f),
            Deck=new Curve(-2.4f,.60f,-2.1f,.645f,-1.6f,.655f,0,.61f,.95f,.605f,1.5f,.575f,2.0f,.50f,2.4f,.41f),
            Nose=new Curve(-.2f,2.25f,0,2.31f,.25f,2.32f,.42f,2.28f,.6f,2.18f),
            Tail=new Curve(-.2f,2.24f,0,2.31f,.35f,2.32f,.6f,2.28f,.75f,2.2f),
            Cabin=new Curve(-2.1f,.60f,-1.6f,.72f,-.9f,.765f,.3f,.765f,1.1f,.71f),
            Roof=new Curve(-2.2f,.25f,-1.85f,.54f,-1.58f,.82f,-1.32f,1.06f,-1.05f,1.145f,-.5f,1.17f,0,1.16f,.28f,1.09f,.6f,.87f,.98f,.60f,1.3f,.40f),
            Tumble=.24f,RoofCrown=.03f,RoofEdge=.08f,Scallop=.012f,Fender=.008f,BowFront=.13f,BowRear=.10f,Flare=.018f,ScreenBow=.10f
        };
        static CarLines Saloon()=>new CarLines
        {
            // A smooth electric saloon with one arc from bonnet to tail.
            End=2.30f,High=1.45f,
            Plan=new Curve(-2.30f,.80f,-1.8f,.87f,-1.3f,.89f,0,.88f,1.3f,.885f,1.85f,.85f,2.30f,.76f),
            Line=new Curve(-2.30f,.44f,0,.40f,2.30f,.33f),
            Sill=new Curve(-2.30f,-.04f,-1.8f,-.11f,1.8f,-.13f,2.30f,-.11f),
            Deck=new Curve(-2.4f,.60f,-2.1f,.625f,-1.6f,.62f,0,.575f,.95f,.575f,1.5f,.54f,1.95f,.46f,2.35f,.34f),
            Nose=new Curve(-.2f,2.22f,0,2.29f,.18f,2.30f,.36f,2.24f,.5f,2.1f),
            Tail=new Curve(-.2f,2.18f,0,2.26f,.4f,2.30f,.62f,2.27f,.75f,2.2f),
            Cabin=new Curve(-2.2f,.55f,-1.7f,.66f,-.9f,.75f,.3f,.765f,1.2f,.70f),
            Roof=new Curve(-2.4f,.42f,-2.08f,.60f,-1.65f,.79f,-1.15f,.98f,-.6f,1.09f,-.15f,1.11f,.25f,1.05f,.65f,.86f,1.15f,.57f,1.5f,.38f),
            Tumble=.32f,BowFront=.24f,BowRear=.17f,Scallop=.022f,Fender=.02f
        };
        // The three tall bodies are one box. The deck line also draws the windscreen and the roof.
        static CarLines OneBox(CarLines l)
        {
            l.Cabin=new Curve(-1,-2,1,-2);l.Roof=new Curve(-1,-3,1,-3);
            l.Fender=0;l.Crown=.045f;l.Shoulder=.13f;l.FrontEdge=.13f;l.RearEdge=.12f;l.ScreenBow=0;
            return l;
        }
        static CarLines Compact()=>OneBox(new CarLines
        {
            // A tall city box with almost no bonnet.
            End=1.78f,High=1.6f,Spine=.45f,Core=.78f,
            Plan=new Curve(-1.78f,.75f,-1.3f,.785f,0,.79f,1.2f,.785f,1.78f,.735f),
            Line=new Curve(-1.78f,.60f,0,.60f,1.78f,.42f),
            Sill=new Curve(-1.78f,-.05f,-1.3f,-.11f,1.3f,-.11f,1.78f,-.08f),
            Deck=new Curve(-1.9f,1.235f,-1.5f,1.27f,-.6f,1.295f,.1f,1.27f,.5f,1.15f,.82f,.93f,1.12f,.70f,1.34f,.605f,1.62f,.53f,1.85f,.45f),
            Nose=new Curve(-.2f,1.70f,0,1.77f,.3f,1.78f,.5f,1.73f,.65f,1.64f),
            Tail=new Curve(-.2f,1.70f,0,1.76f,.45f,1.78f,.8f,1.75f,1.3f,1.60f),
            Above=.115f,Below=.10f,BowFront=.13f,BowRear=.08f,Scallop=.014f,Flare=.022f
        });
        static CarLines People()=>OneBox(new CarLines
        {
            End=2.41f,High=1.85f,Spine=.55f,Core=.9f,
            Plan=new Curve(-2.41f,.85f,-1.8f,.90f,0,.905f,1.4f,.90f,1.95f,.87f,2.41f,.78f),
            Line=new Curve(-2.41f,.68f,0,.66f,2.41f,.46f),
            Sill=new Curve(-2.41f,-.04f,-1.9f,-.10f,1.9f,-.12f,2.41f,-.10f),
            Deck=new Curve(-2.6f,1.44f,-2.1f,1.49f,-1.0f,1.525f,-.1f,1.505f,.36f,1.41f,.80f,1.15f,1.26f,.82f,1.56f,.71f,2.0f,.62f,2.5f,.46f),
            Nose=new Curve(-.2f,2.32f,0,2.40f,.35f,2.41f,.55f,2.34f,.7f,2.22f),
            Tail=new Curve(-.2f,2.32f,0,2.39f,.6f,2.41f,1.05f,2.36f,1.5f,2.22f),
            Above=.15f,Below=.09f,BowFront=.17f,BowRear=.09f,Scallop=.016f,Flare=.024f
        });
        static CarLines Van()=>OneBox(new CarLines
        {
            End=2.39f,High=2.0f,Spine=.62f,Core=1.0f,
            Plan=new Curve(-2.39f,.89f,-1.8f,.915f,1.4f,.915f,1.95f,.885f,2.39f,.80f),
            Line=new Curve(-2.39f,.80f,0,.80f,2.39f,.55f),
            Sill=new Curve(-2.39f,-.05f,-1.9f,-.09f,1.9f,-.11f,2.39f,-.09f),
            Deck=new Curve(-2.6f,1.65f,-1.5f,1.68f,.2f,1.67f,.70f,1.58f,1.08f,1.32f,1.48f,.96f,1.76f,.81f,2.1f,.71f,2.5f,.54f),
            Nose=new Curve(-.2f,2.32f,0,2.38f,.4f,2.39f,.62f,2.32f,.8f,2.2f),
            Tail=new Curve(-.2f,2.33f,0,2.38f,1.2f,2.39f,1.7f,2.33f),
            Above=.075f,Below=.06f,BowFront=.16f,BowRear=.05f,Scallop=.01f,Flare=.018f
        });

        static void CarDetails(CarShape car,int kind,bool fine)
        {
            var l=car.L;
            // Where the glass sits, for each body: rear and front end of the side windows,
            // foot and top of the windscreen, foot and top of the rear window.
            bool box=kind>=2;
            float[] g=kind==0?new[]{-1.36f,.72f,.90f,.32f,-1.74f,-1.30f}:kind==1?new[]{-1.45f,.90f,1.10f,.30f,-1.95f,-1.00f}:
                kind==2?new[]{-1.56f,.84f,1.12f,.44f,.78f,1.11f}:kind==3?new[]{-2.14f,.98f,1.30f,.36f,.90f,1.31f}:
                new[]{.36f,1.16f,1.50f,.68f,.98f,1.40f};
            float[] posts=kind==0?new[]{-1.02f,-.20f}:kind==1?new[]{-.98f,-.04f}:kind==2?new[]{-1.10f,-.10f}:
                kind==3?new[]{-1.35f,-.10f}:Array.Empty<float>();
            float belt=kind==2?.70f:kind==3?.83f:.95f;
            float Belt(float z)=>box?belt+.02f*(1-z*.25f):l.Deck[z]+.035f;
            float Eave(float z)
            {
                const float x=.66f;
                if(box) return Mathf.Min(l.Deck[z]-(kind==4?.13f:.11f),l.Deck[-.5f]-.14f);
                float wrap=l.ScreenBow*x*x*(float)Math.Tanh((z-l.RoofMid)/.35f);
                return l.Roof[z+wrap]-l.RoofCrown*x*x/.42f-.06f;
            }
            // Half width of the glass that faces up, so that it ends before the pillars.
            float Broad(float z)=>box?l.Plan[z]-l.Above*Mathf.Max(0,l.Deck[z]-l.Line[z])-.105f
                :l.Cabin[z]-l.Tumble*(l.Roof[z]-.45f)-.085f;
            void Pane(Coat coat,float a,float b,float grow,float lift)=>car.Sheet(coat,Face.Right,
                u=>V(Mathf.Lerp(a,b,u),Belt(Mathf.Lerp(a,b,u))-grow),
                u=>{ float z=Mathf.Lerp(a,b,u);return V(z,Mathf.Max(Belt(z)-.001f,Eave(z))+grow); },
                Mathf.Max(3,Mathf.CeilToInt((b-a)/(fine?.10f:.36f))),fine?4:2,lift);
            Pane(Coat.Gloss,g[0]-.02f,g[1]+.02f,.012f,.0025f);
            float from=g[0];
            for(int i=0;i<=posts.Length;i++)
            {
                float to=i<posts.Length?posts[i]-.025f:g[1];
                Pane(Coat.Glass,from,to,0,.006f);
                from=to+.05f;
            }
            void Screen(float edge,float header,bool front)
            {
                float bow=l.ScreenBow*(front?-1:1),o=front?.018f:-.018f;
                Func<float,Vector2> Row(float z,float grow) { float w=Broad(z)+grow;return u=>V(w*u,z+bow*w*w*u*u); }
                if(fine) car.Sheet(Coat.Gloss,Face.Top,Row(edge+o,.02f),Row(header-o,.02f),10,8,.0025f);
                car.Sheet(Coat.Glass,Face.Top,Row(edge,0),Row(header,0),fine?10:4,fine?8:4,.006f);
            }
            Screen(g[2],g[3],true);
            if(kind==4)
            {
                // Two rear doors with a window each.
                car.Sheet(Coat.Glass,Face.Rear,Line(.06f,g[4],.70f,g[4]),Line(.06f,g[5],.68f,g[5]),fine?5:2,3,.006f);
                if(fine) car.Band(Coat.Matte,Face.Rear,.012f,.004f,V(.006f,.10f),V(.006f,1.52f));
            }
            else if(box)
            {
                float w=l.Plan[-l.End]-.13f;
                if(fine) car.Sheet(Coat.Gloss,Face.Rear,Line(0,g[4]-.02f,w+.02f,g[4]-.02f),Line(0,g[5]+.02f,w-.03f,g[5]+.02f),8,4,.0025f);
                car.Sheet(Coat.Glass,Face.Rear,Line(0,g[4],w,g[4]),Line(0,g[5],w-.05f,g[5]),fine?8:3,fine?4:2,.006f);
            }
            else Screen(g[4],g[5],false);

            // Lamps. The two halves are lit by the brake pedal and the indicators.
            float x1=l.Plan[l.End]-.02f,h=kind==0?.30f:kind==1?.27f:kind==2?.31f:kind==3?.38f:.42f;
            float x0=x1-(kind==2?.20f:.27f),tall=kind==2?.13f:kind==1?.055f:.095f;
            if(fine) car.Sheet(Coat.Gloss,Face.Front,Line(x0-.03f,h-.02f,x1+.01f,h-.012f),Line(x0-.03f,h+tall+.02f,x1+.01f,h+tall+.026f),6,2,.003f);
            car.Sheet(Coat.White,Face.Front,Line(x0,h,x1-.09f,h+.004f),Line(x0,h+tall,x1-.09f,h+tall+.004f),fine?5:2,2,.007f);
            headlamp[kind]=car.Hit(Face.Front,V((x0+x1-.09f)*.5f,h+tall*.5f));
            car.Sheet(Coat.Blinker,Face.Front,Line(x1-.075f,h+.004f,x1,h+.01f),Line(x1-.075f,h+tall+.004f,x1,h+tall+.01f),2,2,.007f);
            // Grille and lower intake.
            float low=kind==1?-.03f:.0f;
            if(kind!=1) car.Sheet(Coat.Gloss,Face.Front,Line(0,h-.005f,x0-.05f,h+.005f),Line(0,h+tall*.95f,x0-.05f,h+tall*.95f),fine?6:2,2,.004f);
            else if(fine) car.Band(Coat.White,Face.Front,.010f,.007f,V(0,h+.066f),V(x0,h+.066f),V(x1-.01f,h+.075f));
            car.Sheet(Coat.Matte,Face.Front,Line(0,low-.05f,x1-.18f,low-.05f),Line(0,low+.11f,x1-.22f,low+.11f),fine?8:3,2,.004f);
            Plate(car,h-.09f,l.Nose[h-.09f]+.012f,fine);
            float t=kind==0?.36f:kind==1?.44f:kind==2?.42f:kind==3?.58f:.52f,up=kind==0?.16f:kind==1?.055f:kind==2?.26f:kind==3?.42f:.34f;
            float inner=kind==1?.30f:x1-(kind==0?.27f:.15f);
            if(fine) car.Sheet(Coat.Gloss,Face.Rear,Line(kind==1?0:inner-.02f,t-.02f,x1+.015f,t-.02f),Line(kind==1?0:inner-.02f,t+up+.02f,x1+.015f,t+up+.02f),kind==1?12:5,3,.003f);
            car.Sheet(Coat.Brake,Face.Rear,Line(inner,t+up*.30f,x1,t+up*.30f),Line(inner,t+up,x1-.005f,t+up),fine?6:2,2,.007f);
            taillamp[kind]=car.Hit(Face.Rear,V(kind==1?x1-.12f:(inner+x1)*.5f,t+up*.65f));
            car.Sheet(Coat.Blinker,Face.Rear,Line(kind==1?x1-.16f:inner,t,x1,t),Line(kind==1?x1-.16f:inner,t+up*.26f,x1,t+up*.26f),fine?4:2,2,.0085f);
            if(kind==1) car.Band(Coat.Red,Face.Rear,.013f,.0075f,V(0,t+up-.008f),V(inner,t+up-.008f));
            float py=kind==0?.24f:kind==1?.26f:kind==2?.30f:.34f;
            Plate(car,py,-l.Tail[py]-.014f,fine);
            car.Sheet(Coat.Matte,Face.Rear,Line(0,-.02f,x1,-.01f),Line(0,.09f,x1,.09f),fine?8:3,2,.004f);
            if(fine) car.Block(Coat.Reflector,new Vector3(x1-.10f,.115f,-l.Tail[.115f]+.02f),new Vector3(.05f,.012f,.02f),8,CarShape.Turn(0,-12,0),4);
            // Dark sills, doors and handles.
            float a=l.Axle-l.Opening-.015f;
            car.Sheet(Coat.Matte,Face.Right,Line(-a,l.Sill[0]+.012f,a,l.Sill[0]+.012f),Line(-a,l.Sill[0]+.085f,a,l.Sill[0]+.085f),fine?8:2,1,.004f);
            Mirrors(car,l.Plan[g[1]-.1f]+.055f,Belt(g[1]-.1f)+.075f,g[1]-.12f,kind>=3?1.15f:1);
            if(kind==0)
            {
                // The roof has the second colour, and the lamp stands on it.
                car.Sheet(Coat.Second,Face.Top,Line(0,-1.10f,.55f,-1.10f),Line(0,.20f,.55f,.18f),fine?6:3,fine?9:4,.006f);
                car.Block(Coat.Gloss,new Vector3(0,l.Roof[-.1f]+.012f,-.085f),new Vector3(.25f,.026f,.12f),6,null,fine?6:4);
            }
            if(kind==4) car.Sheet(Coat.Second,Face.Right,Line(-2.22f,.40f,1.95f,.40f),Line(-2.22f,.58f,1.95f,.52f),fine?26:9,2,.005f);
            if(!fine) return;
            void Gap(params Vector2[] path)=>car.Band(Coat.Matte,Face.Right,.010f,.005f,path);
            float sill=l.Sill[0]+.10f;
            float[] shuts=kind==0?new[]{.86f,-.17f,-1.0f}:kind==1?new[]{.92f,-.01f,-.96f}:kind==2?new[]{.92f,-.07f}:kind==3?new[]{1.02f,-.02f,-1.16f}:new[]{1.28f,.38f,-.85f};
            foreach(float z in shuts) Gap(V(z,sill),V(z-.02f,(sill+Belt(z))*.5f),V(z,Belt(z)-.02f));
            for(int i=1;i<shuts.Length;i++)
                car.Block(Coat.Gloss,new Vector3(car.Hit(Face.Right,V(shuts[i]+.16f,Belt(shuts[i])-.13f)).x,Belt(shuts[i])-.13f,shuts[i]+.16f),new Vector3(.016f,.014f,.075f),4,null,5);
            car.Band(Coat.Matte,Face.Top,.010f,.007f,V(l.Plan[1.7f]-.14f,g[2]+.10f),V(l.Plan[1.8f]-.16f,l.End-(kind==2?.30f:.42f)),V(0,l.End-(kind==2?.20f:.28f)));
            // A small lip over the rear window, with the third stop lamp under it.
            float ly=kind==0?.70f:kind==1?.985f:g[5]+.05f,lz=kind==0?-1.62f:kind==1?-1.12f:car.Hit(Face.Rear,V(0,ly)).z-.004f;
            if(kind==2 || kind==3) car.Block(Coat.Gloss,new Vector3(0,ly+.035f,lz+.015f),new Vector3(l.Plan[-l.End]-.20f,.014f,.055f),5,CarShape.Turn(-8,0,0),7);
            car.Block(Coat.Brake,new Vector3(0,ly,lz),new Vector3(.11f,.012f,.012f),8,null,4);
        }

        // ---- Minibus ------------------------------------------------------------

        static CarLines Minibus()=>new CarLines
        {
            End=3.47f,High=2.7f,Wide=1.4f,Spine=.95f,Core=1.25f,
            Plan=new Curve(-3.47f,.98f,-2.6f,1.015f,2.6f,1.015f,3.1f,1.0f,3.47f,.94f),
            Line=new Curve(-3.47f,.80f,3.47f,.80f),
            Sill=new Curve(-3.47f,-.04f,3.47f,-.06f),
            Deck=new Curve(-3.6f,2.36f,-2,2.385f,2,2.385f,3,2.34f,3.6f,2.22f),
            Nose=new Curve(-.2f,3.42f,.2f,3.47f,.75f,3.46f,1.1f,3.40f,1.9f,3.22f,2.4f,3.04f),
            Tail=new Curve(-.2f,3.44f,.4f,3.47f,1.6f,3.45f,2.4f,3.36f),
            Cabin=new Curve(-1,-2,1,-2),Roof=new Curve(-1,-3,1,-3),
            Above=.055f,Below=.02f,Flare=.012f,Scallop=.006f,ScallopAt=.35f,Crown=.03f,Fender=0,BowFront=.14f,BowRear=.05f,Shoulder=.20f,FrontEdge=.18f,RearEdge=.14f
        };
        static void MinibusDetails(CarShape car,bool fine)
        {
            var l=car.L;
            // The roof and a line below the windows carry the colour of the route.
            car.Sheet(Coat.Second,Face.Top,Line(0,-3.18f,.80f,-3.18f),Line(0,2.72f,.80f,2.72f),fine?6:3,fine?24:7,.006f);
            car.Sheet(Coat.Second,Face.Right,Line(-3.24f,1.94f,2.92f,1.94f),Line(-3.24f,2.24f,2.82f,2.24f),fine?26:8,fine?3:2,.006f);
            car.Sheet(Coat.Second,Face.Right,Line(-3.3f,.60f,3.3f,.60f),Line(-3.3f,.72f,3.3f,.72f),fine?28:9,1,.005f);
            car.Sheet(Coat.Gloss,Face.Right,Line(-3.16f,1.08f,3.02f,1.02f),Line(-3.10f,1.84f,2.80f,1.84f),fine?26:8,fine?4:2,.004f);
            float[] at={-3.12f,-2.02f,-.90f,.22f,1.34f};
            foreach(float z in at) car.Sheet(Coat.Saloon,Face.Right,Line(z,1.12f,z+1.04f,1.12f),Line(z,1.80f,z+1.04f,1.80f),fine?6:2,fine?3:1,.007f);
            car.Sheet(Coat.Glass,Face.Right,Line(2.44f,1.04f,3.00f,1.04f),Line(2.44f,1.80f,2.80f,1.80f),3,fine?4:2,.007f);
            car.Sheet(Coat.Gloss,Face.Front,Line(0,.94f,.92f,.96f),Line(0,1.88f,.86f,1.86f),fine?9:4,fine?6:3,.004f);
            car.Sheet(Coat.Glass,Face.Front,Line(0,1.00f,.88f,1.02f),Line(0,1.84f,.82f,1.82f),fine?9:4,fine?6:3,.007f);
            car.Sheet(Coat.Gloss,Face.Front,Line(0,1.98f,.70f,1.98f),Line(0,2.25f,.68f,2.25f),fine?6:3,2,.004f);
            car.Sheet(Coat.Glass,Face.Rear,Line(0,1.12f,.80f,1.12f),Line(0,1.80f,.78f,1.80f),fine?7:3,fine?4:2,.006f);
            Front(car,5,.30f,.90f,.44f,.20f,fine);
            Rear(car,5,.42f,.93f,.54f,.52f,.30f,fine);
            Mirrors(car,1.12f,1.34f,3.12f,1.5f);
            if(!fine) return;
            car.Band(Coat.Matte,Face.Right,.012f,.004f,V(2.30f,.06f),V(2.30f,1.0f));
            car.Band(Coat.Matte,Face.Right,.012f,.004f,V(1.32f,.06f),V(1.32f,1.06f));
            car.Block(Coat.Amber,new Vector3(.74f,2.29f,3.05f),new Vector3(.05f,.018f,.03f),4,null,4);
            car.Block(Coat.Red,new Vector3(.74f,2.27f,-3.33f),new Vector3(.05f,.018f,.03f),4,null,4);
        }

        // Lamps of the big vehicles: middle of the front lamp and its half size.
        static void Front(CarShape car,int kind,float inner,float outer,float y,float tall,bool fine)
        {
            float a=Mathf.Max(inner,outer-.34f);
            car.Sheet(Coat.Gloss,Face.Front,Line(a-.05f,y-.04f,outer+.02f,y-.04f),Line(a-.05f,y+tall+.03f,outer+.02f,y+tall+.03f),fine?5:2,2,.004f);
            car.Sheet(Coat.White,Face.Front,Line(a,y,outer-.10f,y),Line(a,y+tall*.62f,outer-.10f,y+tall*.62f),fine?4:2,2,.008f);
            headlamp[kind]=car.Hit(Face.Front,V((a+outer-.10f)*.5f,y+tall*.31f));
            car.Sheet(Coat.Blinker,Face.Front,Line(outer-.085f,y,outer,y),Line(outer-.085f,y+tall*.62f,outer,y+tall*.62f),2,2,.008f);
            car.Sheet(Coat.Matte,Face.Front,Line(0,.0f,outer-.12f,.0f),Line(0,.22f,outer-.12f,.22f),fine?7:3,2,.004f);
            Plate(car,.30f,car.L.Nose[.30f]+.014f,fine);
        }
        static void Rear(CarShape car,int kind,float y,float outer,float tall,float plate,float bumper,bool fine)
        {
            float a=outer-.14f;
            car.Sheet(Coat.Gloss,Face.Rear,Line(a-.02f,y-.02f,outer+.01f,y-.02f),Line(a-.02f,y+tall+.02f,outer+.01f,y+tall+.02f),2,2,.004f);
            car.Sheet(Coat.Brake,Face.Rear,Line(a,y+tall*.42f,outer-.01f,y+tall*.42f),Line(a,y+tall,outer-.01f,y+tall),2,2,.008f);
            taillamp[kind]=car.Hit(Face.Rear,V((a+outer)*.5f,y+tall*.71f));
            car.Sheet(Coat.Blinker,Face.Rear,Line(a,y,outer-.01f,y),Line(a,y+tall*.36f,outer-.01f,y+tall*.36f),2,2,.008f);
            car.Sheet(Coat.Matte,Face.Rear,Line(0,.03f,outer-.07f,.03f),Line(0,bumper,outer-.05f,bumper),fine?8:3,2,.006f);
            Plate(car,plate,-car.L.Tail[plate]-.014f,fine);
        }

        // ---- Lorry ---------------------------------------------------------------

        static CarLines Lorry()=>new CarLines
        {
            End=3.55f,High=2.3f,Wide=1.4f,Spine=.75f,Core=1.0f,
            Plan=new Curve(-3.55f,1.0f,1,1.02f,2.9f,1.02f,3.55f,.95f),
            Line=new Curve(-3.55f,.95f,3.55f,.95f),
            Sill=new Curve(-3.55f,.05f,3.55f,-.02f),
            Deck=new Curve(-3.6f,1.96f,1.5f,1.98f,2.4f,1.99f,3.0f,1.92f,3.6f,1.70f),
            Nose=new Curve(-.2f,3.47f,.2f,3.54f,.8f,3.55f,1.1f,3.50f,1.7f,3.30f,2.0f,3.14f),
            Tail=new Curve(-.2f,3.5f,2,3.5f),
            Cabin=new Curve(-1,-2,1,-2),Roof=new Curve(-1,-3,1,-3),
            Above=.10f,Below=.02f,Flare=.02f,Scallop=.004f,ScallopAt=.35f,Crown=.03f,Fender=0,BowFront=.12f,BowRear=.05f,Shoulder=.16f,FrontEdge=.16f,RearEdge=.1f
        };
        static void LorryDetails(CarShape car,bool fine)
        {
            var l=car.L;
            car.Block(Coat.Matte,new Vector3(0,.95f,1.42f),new Vector3(.96f,.98f,.03f),16,null,fine?8:4);
            // Cargo box with corner rails, on a dark frame.
            const float back=-3.70f,front=1.22f,foot=.62f,top=2.84f,half=1.09f;
            var mid=new Vector3(0,(foot+top)*.5f,(back+front)*.5f);
            Slab(car,Coat.Panel,mid,new Vector3(half-.03f,(top-foot)*.5f-.03f,(front-back)*.5f-.03f));
            foreach(float y in new[]{foot+.05f,top-.04f})
            {
                Slab(car,Coat.Metal,new Vector3(half-.02f,y,mid.z),new Vector3(.03f,.05f,(front-back)*.5f));
                Slab(car,Coat.Metal,new Vector3(0,y,back+.02f),new Vector3(half,.05f,.03f));
                Slab(car,Coat.Metal,new Vector3(0,y,front-.02f),new Vector3(half,.05f,.03f));
            }
            foreach(float z in new[]{back+.02f,front-.02f}) Slab(car,Coat.Metal,new Vector3(half-.02f,mid.y,z),new Vector3(.04f,(top-foot)*.5f,.04f));
            Slab(car,Coat.Second,new Vector3(half-.026f,mid.y-.35f,mid.z),new Vector3(.012f,.17f,(front-back)*.5f-.08f));
            Slab(car,Coat.Matte,new Vector3(.40f,.38f,-1.05f),new Vector3(.07f,.16f,2.55f));
            Slab(car,Coat.Matte,new Vector3(0,.50f,-1.2f),new Vector3(.95f,.06f,2.4f));
            // Side guards between the axles, and the bumper with the lamps.
            Slab(car,Coat.Metal,new Vector3(.98f,.30f,0),new Vector3(.02f,.05f,1.40f));
            Slab(car,Coat.Metal,new Vector3(.98f,.10f,0),new Vector3(.02f,.05f,1.40f));
            foreach(int i in new[]{-1,0,1}) if(fine) Slab(car,Coat.Matte,new Vector3(.95f,.32f,i*1.2f),new Vector3(.02f,.27f,.03f));
            Slab(car,Coat.Matte,new Vector3(0,.16f,-3.60f),new Vector3(1.0f,.09f,.05f));
            car.Block(Coat.Brake,new Vector3(.82f,.42f,-3.69f),new Vector3(.13f,.07f,.03f),10,null,fine?5:3);
            taillamp[6]=new Vector3(.82f,.42f,-3.72f);
            car.Block(Coat.Blinker,new Vector3(.62f,.42f,-3.69f),new Vector3(.06f,.07f,.03f),10,null,fine?5:3);
            Slab(car,Coat.Matte,new Vector3(.74f,.42f,-3.65f),new Vector3(.24f,.10f,.03f));
            Plate(car,.42f,-3.67f,fine);
            // Mudguards over the rear wheels.
            Slab(car,Coat.Matte,new Vector3(.88f,.555f,-l.Axle),new Vector3(.17f,.03f,.52f));

            car.Sheet(Coat.Gloss,Face.Front,Line(0,.98f,.94f,1.00f),Line(0,1.74f,.86f,1.72f),fine?9:4,fine?5:3,.004f);
            car.Sheet(Coat.Glass,Face.Front,Line(0,1.04f,.90f,1.06f),Line(0,1.70f,.82f,1.68f),fine?9:4,fine?5:3,.008f);
            car.Sheet(Coat.Gloss,Face.Right,Line(1.98f,1.00f,3.24f,.96f),Line(2.02f,1.70f,2.98f,1.70f),fine?8:4,fine?4:2,.004f);
            car.Sheet(Coat.Glass,Face.Right,Line(2.04f,1.05f,3.18f,1.01f),Line(2.06f,1.66f,2.95f,1.66f),fine?8:4,fine?4:2,.008f);
            car.Sheet(Coat.Gloss,Face.Front,Line(0,.56f,.62f,.56f),Line(0,.86f,.66f,.86f),fine?6:2,2,.004f);
            Front(car,6,.30f,.90f,.26f,.24f,fine);
            Mirrors(car,1.13f,1.30f,3.14f,1.7f);
            if(!fine) return;
            for(int i=0;i<3;i++) car.Block(Coat.Metal,new Vector3(0,.62f+.09f*i,l.Nose[.7f]+.012f),new Vector3(.56f,.012f,.012f),8,null,4);
            car.Band(Coat.Matte,Face.Right,.012f,.004f,V(1.94f,.50f),V(1.94f,1.76f));
            car.Band(Coat.Matte,Face.Right,.012f,.004f,V(3.26f,.94f),V(3.10f,.52f));
            car.Block(Coat.Amber,new Vector3(.62f,1.97f,2.9f),new Vector3(.05f,.02f,.03f),4,null,4);
            Slab(car,Coat.Matte,new Vector3(.01f,mid.y,back-.012f),new Vector3(.008f,1.0f,.008f));
            for(int i=0;i<2;i++) Slab(car,Coat.Metal,new Vector3(.30f+.36f*i,mid.y-.1f,back-.02f),new Vector3(.015f,.95f,.015f));
        }

        // A box with flat sides and hard edges.
        static void Slab(CarShape car,Coat coat,Vector3 at,Vector3 half)
        {
            var part=car[coat];
            foreach(var n in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back})
            {
                Vector3 a=new Vector3(n.y,n.z,n.x),b=new Vector3(n.z,n.x,n.y);
                int k=part.At.Count;
                for(int i=0;i<4;i++) part.Add(at+Vector3.Scale(n+a*(i%2*2-1)+b*(i/2*2-1),half),n);
                part.Face(k,k+1,k+3);part.Face(k,k+3,k+2);
            }
        }

        // ---- Double-decker ---------------------------------------------------------

        static CarLines Bus()=>new CarLines
        {
            End=5.48f,High=4.3f,Wide=1.6f,Spine=1.9f,Core=1.9f,
            Plan=new Curve(-5.48f,1.20f,-4.8f,1.245f,4.6f,1.245f,5.1f,1.22f,5.48f,1.13f),
            Line=new Curve(-5.48f,2.2f,5.48f,2.2f),
            Sill=new Curve(-5.48f,-.05f,5.48f,-.07f),
            Deck=new Curve(-5.6f,3.98f,-4,4.0f,4,4.0f,5.0f,3.97f,5.6f,3.88f),
            Nose=new Curve(-.2f,5.42f,.3f,5.48f,1.2f,5.47f,2.2f,5.42f,3.2f,5.30f,4.0f,5.08f),
            Tail=new Curve(-.2f,5.46f,.4f,5.48f,2.5f,5.47f,4,5.40f),
            Cabin=new Curve(-1,-2,1,-2),Roof=new Curve(-1,-3,1,-3),
            Above=.018f,Below=.012f,Flare=.006f,Scallop=0,Crown=.03f,Fender=0,BowFront=.12f,BowRear=.035f,Shoulder=.24f,FrontEdge=.30f,RearEdge=.16f
        };
        static void Sweep(CarShape car,bool fine)
        {
            // A broad sweep of the second colour rises towards the rear.
            car.Sheet(Coat.Second,Face.Right,u=>V(Mathf.Lerp(-5.28f,3.2f,u),-.01f),
                u=>{ float z=Mathf.Lerp(-5.28f,3.2f,u),t=Mathf.Clamp01((3.2f-z)/8);return V(z,Mathf.Lerp(.02f,1.98f,t*t*(3-2*t))); },fine?44:14,fine?6:3,.004f);
        }
        static void BusDetails(CarShape car,bool fine)
        {
            // Both rows of windows are one dark band with lit panes in it.
            car.Sheet(Coat.Gloss,Face.Right,Line(-4.9f,.98f,5.06f,.86f),Line(-4.9f,1.90f,5.02f,1.90f),fine?40:11,fine?4:2,.006f);
            car.Sheet(Coat.Gloss,Face.Right,Line(-5.2f,2.56f,4.98f,2.56f),Line(-5.12f,3.50f,4.74f,3.50f),fine?40:11,fine?4:2,.006f);
            for(int i=0;i<6;i++)
            {
                float z=-4.84f+i*1.46f;
                car.Sheet(Coat.Saloon,Face.Right,Line(z,1.03f,z+1.40f,1.03f),Line(z,1.85f,z+1.40f,1.85f),fine?6:2,fine?3:1,.010f);
            }
            car.Sheet(Coat.Glass,Face.Right,Line(4.0f,.92f,4.98f,.90f),Line(4.0f,1.85f,4.94f,1.85f),fine?5:2,fine?3:1,.010f);
            for(int i=0;i<7;i++)
            {
                float z=-5.12f+i*1.43f,w=i==6?1.18f:1.37f;
                car.Sheet(Coat.Saloon,Face.Right,Line(z,2.61f,z+w,2.61f),Line(z,3.45f,z+w-(i==6?.10f:0),3.45f),fine?6:2,fine?3:1,.010f);
            }
            car.Sheet(Coat.Gloss,Face.Front,Line(0,.78f,1.10f,.80f),Line(0,2.52f,1.06f,2.50f),fine?10:4,fine?9:4,.005f);
            car.Sheet(Coat.Glass,Face.Front,Line(0,.86f,1.06f,.88f),Line(0,2.06f,1.03f,2.04f),fine?10:4,fine?7:3,.009f);
            car.Sheet(Coat.Gloss,Face.Front,Line(0,2.58f,1.06f,2.58f),Line(0,3.56f,.98f,3.54f),fine?10:4,fine?6:3,.005f);
            car.Sheet(Coat.Saloon,Face.Front,Line(.03f,2.64f,1.02f,2.64f),Line(.03f,3.50f,.95f,3.48f),fine?9:4,fine?6:3,.009f);
            car.Sheet(Coat.Gloss,Face.Rear,Line(0,2.60f,1.05f,2.60f),Line(0,3.40f,1.0f,3.40f),fine?7:3,fine?4:2,.005f);
            car.Sheet(Coat.Saloon,Face.Rear,Line(0,2.68f,.98f,2.68f),Line(0,3.32f,.94f,3.32f),fine?7:3,fine?4:2,.009f);
            car.Sheet(Coat.Gloss,Face.Rear,Line(0,2.14f,.46f,2.14f),Line(0,2.52f,.46f,2.52f),fine?4:2,2,.005f);
            car.Sheet(Coat.Matte,Face.Rear,Line(0,.72f,.82f,.72f),Line(0,1.55f,.82f,1.55f),fine?6:2,fine?4:2,.004f);
            Front(car,7,.62f,1.10f,.36f,.26f,fine);
            Rear(car,7,.62f,1.17f,.72f,.42f,.30f,fine);
            car.Block(Coat.Gloss,new Vector3(1.36f,2.02f,5.32f),new Vector3(.11f,.20f,.07f),4,null,fine?6:4);
            car.Block(Coat.Gloss,new Vector3(1.20f,2.22f,5.26f),new Vector3(.16f,.03f,.04f),4,null,fine?5:3);
            if(!fine) return;
            for(int i=0;i<5;i++) Slab(car,Coat.Gloss,new Vector3(0,.84f+.15f*i,-5.478f),new Vector3(.80f,.018f,.012f));
            car.Block(Coat.Amber,new Vector3(.86f,3.80f,5.13f),new Vector3(.05f,.02f,.03f),4,null,4);
            car.Block(Coat.Red,new Vector3(.86f,3.78f,-5.40f),new Vector3(.05f,.02f,.03f),4,null,4);
            for(int i=0;i<4;i++) car.Block(Coat.Amber,new Vector3(1.236f,.12f,-3.9f+i*2.6f+(i==0 || i==3?.6f:0)),new Vector3(.012f,.018f,.05f),4,null,4);
            car.Band(Coat.Matte,Face.Right,.014f,.005f,V(-5.2f,2.28f),V(5.16f,2.28f));
        }
        // Doors stand on the kerb side only. The body itself is the same on both sides.
        static void KerbDoors(CarShape car,bool fine)
        {
            var side=new CarShape(car.L);
            foreach(float z in new[]{4.02f,-.62f})
            {
                side.Sheet(Coat.Gloss,Face.Right,Line(z,.02f,z+1.08f,.02f),Line(z,1.92f,z+1.08f,1.92f),fine?5:2,fine?6:2,.012f);
                for(int i=0;i<2;i++) side.Sheet(Coat.Saloon,Face.Right,Line(z+.05f+.52f*i,.12f,z+.51f+.52f*i,.12f),Line(z+.05f+.52f*i,1.86f,z+.51f+.52f*i,1.86f),2,fine?6:2,.017f);
            }
            side.Flip();
            for(int i=0;i<side.Parts.Length;i++)
            {
                var from=side.Parts[i];var to=car.Parts[i];
                int first=to.At.Count;
                for(int k=0;k<from.At.Count;k++) to.Add(from.At[k],from.Normal[k]);
                foreach(int k in from.Index) to.Index.Add(first+k);
            }
        }

        // ---- Wheels and the finished mesh ----------------------------------------------

        // The outside points along +X. Covers have five holes, so the eye sees them turn.
        static CarShape Wheel(int kind,bool fine)
        {
            var w=Wheels[kind];
            var car=new CarShape(null);
            float r=w.x,h=w.w*.5f,rim=r*(kind>=5?.60f:.68f);
            int sides=fine?28:10;
            car.Lathe(Coat.Rubber,sides,V(rim,-h),V(r*.93f,-h),V(r,-h*.8f),V(r,h*.8f),V(r*.93f,h),V(rim+.012f,h),V(rim,h*.86f));
            if(kind>=5)
            {
                // Pressed steel with a deep dish and a ring of nuts.
                car.Lathe(Coat.Metal,sides,V(rim,h*.86f),V(rim*.90f,h*.80f),V(rim*.70f,h*.15f),V(rim*.42f,h*.22f));
                car.Lathe(Coat.Gloss,fine?16:8,V(rim*.42f,h*.22f),V(rim*.38f,h*.62f),V(0,h*.66f));
            }
            else
            {
                car.Lathe(Coat.Metal,sides,V(rim,h*.86f),V(rim*.92f,h*.74f),V(rim*.45f,h*.82f),V(rim*.30f,h*.95f),V(0,h*.97f));
            }
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*.4f,at=rim*(kind>=5?.80f:.69f);
                car.Block(Coat.Matte,new Vector3(h*(kind>=5?.47f:.79f),Mathf.Sin(a)*at,Mathf.Cos(a)*at),
                    new Vector3(kind>=5?h*.16f:.012f,rim*.105f,rim*.17f),3,CarShape.Turn(-a*Mathf.Rad2Deg,0,0),fine?6:3);
            }
            return car;
        }

        // One mesh for the whole vehicle. The colour alpha names the material, and the texture
        // coordinates hold the hub that a wheel turns around.
        internal static void Join(int kind,bool fine,CarShape body,List<Vector3> at,List<Vector3> normal,List<Color32> finish,List<Vector2> hub,List<int> index)
        {
            var w=Wheels[kind];
            float roof=(kind<2?body.L.Roof:body.L.Deck)[-.3f]+.02f,seat=kind==0?-.12f:kind==1?-.10f:kind==2?.02f:kind==3?.05f:.22f;
            if(kind>=5) { roof=kind==5?1.86f:kind==6?1.80f:1.72f;seat=kind==5?2.15f:kind==6?2.05f:4.25f; }
            void Put(CarShape shape,Vector3 move,bool flip,Vector2 centre)
            {
                for(int k=0;k<shape.Parts.Length;k++)
                {
                    var part=shape.Parts[k];
                    var map=new Dictionary<int,int>();
                    for(int i=0;i<part.Index.Count;i++)
                    {
                        // A mirrored wheel also needs its triangles turned around.
                        int j=flip?(i%3==0?i:i%3==1?i+1:i-1):i,v=part.Index[j];
                        if(!map.TryGetValue(v,out int id))
                        {
                            id=map[v]=at.Count;
                            Vector3 p=part.At[v],n=part.Normal[v];
                            if(flip) { p.x=-p.x;n.x=-n.x; }
                            at.Add(p+move);normal.Add(n);hub.Add(centre);
                            // Windows know where the driver sits, and wheels know how far out they are.
                            var tone=centre.x<-50?new Color32((byte)Mathf.RoundToInt(roof*120),(byte)Mathf.RoundToInt((seat+1)*40),(byte)(kind<4?255:0),0)
                                :new Color32((byte)Mathf.RoundToInt(w.y*200),0,0,0);
                            if(part.Tone!=null && part.Tone.TryGetValue(v,out var sign)) tone=sign;
                            else if(k==(int)Coat.Saloon) tone=new Color32((byte)kind,0,0,0);
                            tone.a=(byte)k;
                            finish.Add(tone);
                        }
                        index.Add(id);
                    }
                }
            }
            Put(body,Vector3.zero,false,new Vector2(-99,0));
            var wheel=Wheel(kind,fine);
            foreach(int s in new[]{-1,1})
                foreach(int e in new[]{-1,1})
                {
                    var centre=new Vector3(s*w.y,w.x-Lift,e*w.z);
                    Put(wheel,centre,s<0,new Vector2(centre.z,centre.y));
                }
        }

        internal static Mesh Pack(int kind,bool fine,CarShape body)
        {
            var at=new List<Vector3>();var normal=new List<Vector3>();var finish=new List<Color32>();
            var hub=new List<Vector2>();var index=new List<int>();
            Join(kind,fine,body,at,normal,finish,hub,index);
            var mesh=new Mesh{name=TrafficKind.All[kind].Name+(fine?"":" far")};
            if(at.Count>65000) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(at);mesh.SetNormals(normal);mesh.SetColors(finish);mesh.SetUVs(0,hub);
            mesh.SetTriangles(index,0);
            mesh.Optimize();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
