using System;
using UnityEngine;
using Face=Midnight.CarShape.Side;

namespace Midnight
{
    // Three original bodies. Proportions and lighting follow current production
    // cars. No badge, grille or lamp shape belongs to a real manufacturer.
    internal static class CarDesigns
    {
        // Wheels sit slightly inside the physics track so the tyres stay under the wings.
        public const float Inset=.02f,Radius=.34f;

        static Vector2 V(float x,float y)=>new Vector2(x,y);
        static Func<float,Vector2> Along(params Vector2[] path)=>u=>
        {
            float t=Mathf.Clamp01(u)*(path.Length-1);
            int i=Mathf.Min(path.Length-2,(int)t);
            return Vector2.Lerp(path[i],path[i+1],t-i);
        };

        public static CarLines Lines(int model)=>model==0?Kite():model==1?Veil():Sumit();

        public static CarShape Build(int model)
        {
            var car=new CarShape(Lines(model));
            car.Skin();
            car.Arches(model==0?Coat.Gloss:Coat.Paint,model==0?.036f:.012f);
            if(model==0) KiteDetails(car); else if(model==1) VeilDetails(car); else SumitDetails(car);
            car.Mirror();
            return car;
        }

        // Bolt-on parts for the rear aero slot. Each kit also adds a front blade.
        public static CarShape Aero(int model)
        {
            var car=new CarShape(Lines(model));
            void End(float x,float y,float z,float h,float l)
                =>car.Block(Coat.Gloss,new Vector3(x,y,z),new Vector3(.008f,h,l),7,null,8);
            if(model==0)
            {
                car.Block(Coat.Gloss,new Vector3(0,1.012f,-1.83f),new Vector3(.62f,.015f,.135f),5,CarShape.Turn(-9,0,0));
                End(.615f,.985f,-1.83f,.062f,.15f);
                foreach(float x in new[]{.26f}) End(x,.955f,-1.79f,.062f,.085f);
                car.Lip(Coat.Gloss,-.135f,.80f,.065f,.012f);
            }
            else if(model==1)
            {
                // The tail rises out of the boot lid in body colour with a dark edge.
                car.Block(Coat.Paint,new Vector3(0,.528f,-2.105f),new Vector3(.70f,.030f,.150f),4,CarShape.Turn(17,0,0));
                car.Block(Coat.Gloss,new Vector3(0,.572f,-2.238f),new Vector3(.70f,.010f,.022f),5,CarShape.Turn(17,0,0),10);
                car.Lip(Coat.Gloss,-.150f,.80f,.075f,.012f);
            }
            else
            {
                car.Block(Coat.Gloss,new Vector3(0,.875f,-2.235f),new Vector3(.80f,.016f,.140f),5,CarShape.Turn(9,0,0));
                car.Block(Coat.Gloss,new Vector3(0,.918f,-2.350f),new Vector3(.79f,.007f,.045f),5,CarShape.Turn(28,0,0),10);
                End(.80f,.868f,-2.245f,.090f,.165f);
                car.Block(Coat.Metal,new Vector3(.46f,.735f,-2.17f),new Vector3(.011f,.155f,.052f),6,CarShape.Turn(-12,0,0),10);
                car.Lip(Coat.Gloss,-.145f,.80f,.070f,.012f);
            }
            car.Mirror();
            return car;
        }

        // ---- Shared fittings ------------------------------------------------

        // Side glass runs from the windscreen pillar to its rear point and always
        // follows the roof. Pillars are thin gaps in one dark band.
        static void SideGlass(CarShape car,float rear,float front,float gap,float kick,params float[] pillars)
        {
            var l=car.L;
            float Belt(float z)
            {
                float t=Mathf.Clamp01((rear+.55f-z)/.55f);
                return l.Deck[z]+gap+kick*t*t;
            }
            float Eave(float z)
            {
                const float x=.66f;
                float wrap=l.ScreenBow*x*x*(float)Math.Tanh((z-l.RoofMid)/.35f);
                return l.Roof[z+wrap]-l.RoofCrown*x*x/.42f-.055f;
            }
            Func<float,Vector2> Low(float a,float b,float drop)=>u=>V(Mathf.Lerp(a,b,u),Belt(Mathf.Lerp(a,b,u))-drop);
            Func<float,Vector2> High(float a,float b,float rise)=>u=>
            { float z=Mathf.Lerp(a,b,u);return V(z,Mathf.Max(Belt(z)-.001f,Eave(z))+rise); };
            car.Sheet(Coat.Gloss,Face.Right,Low(rear-.02f,front+.02f,.012f),High(rear-.02f,front+.02f,.010f),44,6,.0022f);
            float from=rear;
            for(int i=0;i<=pillars.Length;i++)
            {
                float to=i<pillars.Length?pillars[i]-.022f:front;
                car.Sheet(Coat.Glass,Face.Right,Low(from,to,0),High(from,to,0),Mathf.CeilToInt((to-from)/.05f),6,.0045f);
                from=to+.044f;
            }
        }

        // Screens are seen from above. Both edges curve with the glass.
        static void Screen(CarShape car,float edge,float header,float wide,float narrow,bool front)
        {
            float bow=car.L.ScreenBow*(front?-1:1);
            Func<float,Vector2> Row(float z,float w)=>u=>V(w*u,z+bow*w*w*u*u);
            float o=front?.018f:-.018f;
            car.Sheet(Coat.Gloss,Face.Top,Row(edge+o,wide+.018f),Row(header-o,narrow+.018f),16,10,.0022f);
            car.Sheet(Coat.Glass,Face.Top,Row(edge,wide),Row(header,narrow),16,10,.0045f);
        }

        static void Skirt(CarShape car,Coat coat,float height)
        {
            var l=car.L;
            float a=l.Axle-CarLines.Arch-.012f;
            car.Sheet(coat,Face.Right,u=>V(Mathf.Lerp(-a,a,u),l.Sill[0]+.012f),
                u=>V(Mathf.Lerp(-a,a,u),l.Sill[0]+height),26,2,.004f);
        }

        static void Mirrors(CarShape car,float x,float y,float z)
        {
            car.Block(Coat.Paint,new Vector3(x,y,z),new Vector3(.098f,.056f,.066f),3.2f,CarShape.Turn(0,14,4));
            car.Block(Coat.Gloss,new Vector3(x-.004f,y-.022f,z-.006f),new Vector3(.099f,.043f,.066f),3.2f,CarShape.Turn(0,14,4));
            car.Block(Coat.Gloss,new Vector3(x-.115f,y-.052f,z+.012f),new Vector3(.075f,.014f,.03f),4,CarShape.Turn(0,0,18),8);
            car.Block(Coat.Amber,new Vector3(x+.052f,y-.006f,z+.056f),new Vector3(.034f,.006f,.006f),4,CarShape.Turn(0,30,4),6);
        }

        // Shut lines are dark gaps a few millimetres wide.
        static void Gap(CarShape car,Face side,params Vector2[] path)=>car.Band(Coat.Matte,side,.0095f,side==Face.Top?.005f:.0032f,path);
        static void Handle(CarShape car,float z,float y)
        {
            Gap(car,Face.Right,V(z-.085f,y-.016f),V(z+.085f,y-.016f),V(z+.085f,y+.016f),V(z-.085f,y+.016f),V(z-.085f,y-.016f));
        }
        static void Badge(CarShape car,float y,float z)
            =>car.Block(Coat.Metal,new Vector3(0,y,z),new Vector3(.034f,.018f,.007f),2.6f,null,8);

        static void Plate(CarShape car,float y,float z)
        {
            car.Block(Coat.Plate,new Vector3(0,y,z),new Vector3(.21f,.05f,.006f),14,null,8);
            car.Block(Coat.Matte,new Vector3(0,y,z+(z>0?-.008f:.008f)),new Vector3(.225f,.062f,.008f),14,null,8);
        }
        static void Fins(CarShape car,float z,float low,float high,params float[] at)
        {
            foreach(float x in at)
                car.Block(Coat.Matte,new Vector3(x,(low+high)*.5f,z),new Vector3(.007f,(high-low)*.5f,.11f),8,null,8);
        }

        // ---- Kite RS ---------------------------------------------------------
        // Compact hatch. Short overhangs, squared wings and a dark lamp panel.
        static CarLines Kite()=>new CarLines
        {
            End=2.09f,Axle=1.305f,Track=.82f,Spine=.2f,
            Plan=new Curve(-2.09f,.80f,-1.75f,.872f,-1.3f,.90f,-.6f,.885f,0,.88f,.6f,.885f,1.3f,.90f,1.75f,.868f,2.09f,.79f),
            Line=new Curve(-2.09f,.44f,-1.3f,.445f,0,.42f,1.3f,.39f,2.09f,.34f),
            Sill=new Curve(-2.09f,-.05f,-1.75f,-.12f,-1.3f,-.165f,1.3f,-.165f,1.75f,-.15f,2.09f,-.12f),
            Deck=new Curve(-2.12f,.57f,-1.9f,.595f,-1.3f,.60f,0,.57f,.95f,.565f,1.35f,.535f,1.75f,.475f,2.0f,.405f,2.12f,.35f),
            Nose=new Curve(-.2f,2.0f,-.05f,2.065f,.1f,2.09f,.28f,2.08f,.42f,2.03f,.55f,1.94f),
            Tail=new Curve(-.2f,1.96f,-.05f,2.05f,.1f,2.085f,.35f,2.08f,.55f,2.03f,.7f,1.96f),
            Cabin=new Curve(-2.1f,.70f,-1.6f,.765f,-.6f,.80f,.3f,.795f,1.1f,.745f),
            Roof=new Curve(-2.2f,.30f,-1.98f,.56f,-1.82f,.76f,-1.66f,.905f,-1.4f,.945f,-.9f,.98f,-.4f,.992f,0,.975f,.3f,.915f,.65f,.75f,1.02f,.555f,1.3f,.40f),
            Below=.05f,Flare=.045f,FlareReach=.12f,BowFront=.22f,BowRear=.15f,Shoulder=.06f,Fender=.018f
        };
        static void KiteDetails(CarShape car)
        {
            SideGlass(car,-1.42f,.80f,.03f,.10f,-.16f,-1.05f);
            Screen(car,.92f,.20f,.63f,.54f,true);
            Screen(car,-1.90f,-1.70f,.58f,.53f,false);
            Skirt(car,Coat.Gloss,.095f);
            Mirrors(car,.94f,.645f,.70f);

            // Lamp panel across the whole nose, with three square modules a side.
            car.Sheet(Coat.Gloss,Face.Front,Along(V(0,.215f),V(.80f,.215f)),Along(V(0,.322f),V(.80f,.318f)),22,4,.003f);
            car.Band(Coat.White,Face.Front,.011f,.006f,V(0,.30f),V(.40f,.30f),V(.775f,.296f));
            for(int i=0;i<3;i++)
                car.Sheet(Coat.White,Face.Front,Along(V(.485f+.094f*i,.232f),V(.555f+.094f*i,.232f)),
                    Along(V(.485f+.094f*i,.274f),V(.555f+.094f*i,.274f)),3,2,.006f);
            car.Pocket(Face.Front,.07f,Coat.Matte,Along(V(0,-.095f),V(.50f,-.095f)),Along(V(0,.055f),V(.57f,.055f)));
            for(int i=0;i<3;i++) car.Block(Coat.Gloss,new Vector3(0,-.062f+.040f*i,2.055f),new Vector3(.52f,.007f,.018f),8,null,8);
            car.Pocket(Face.Front,.06f,Coat.Matte,Along(V(.685f,-.09f),V(.755f,-.075f)),Along(V(.675f,.10f),V(.765f,.115f)),6,4);
            Badge(car,.258f,2.094f);
            car.Sheet(Coat.Gloss,Face.Front,Along(V(0,-.142f),V(.80f,-.125f)),Along(V(0,-.105f),V(.80f,-.088f)),20,2,.004f);

            car.Sheet(Coat.Gloss,Face.Rear,Along(V(0,.325f),V(.80f,.325f)),Along(V(0,.44f),V(.80f,.436f)),22,4,.003f);
            car.Band(Coat.Red,Face.Rear,.014f,.006f,V(0,.418f),V(.775f,.414f),V(.775f,.35f),V(.47f,.35f));
            for(int i=0;i<3;i++)
                car.Sheet(Coat.Brake,Face.Rear,Along(V(.485f+.094f*i,.366f),V(.555f+.094f*i,.366f)),
                    Along(V(.485f+.094f*i,.398f),V(.555f+.094f*i,.398f)),3,2,.006f);
            Badge(car,.375f,-2.088f);
            car.Pocket(Face.Rear,.03f,Coat.Matte,Along(V(0,.10f),V(.26f,.10f)),Along(V(0,.24f),V(.29f,.24f)),8,3);
            Plate(car,.17f,-2.062f);
            car.Sheet(Coat.Matte,Face.Rear,Along(V(0,-.045f),V(.80f,-.02f)),Along(V(0,.055f),V(.80f,.035f)),20,3,.004f);
            Fins(car,-2.02f,-.09f,.02f,.12f,.30f);
            car.Pipe(Coat.Metal,new Vector3(.55f,.0f,-2.115f),.052f,.036f,.12f);
            car.Block(Coat.Reflector,new Vector3(.67f,.075f,-1.985f),new Vector3(.055f,.009f,.012f),8,CarShape.Turn(0,-18,0),6);
            // Roof spoiler with the high stop lamp under its edge.
            car.Block(Coat.Gloss,new Vector3(0,.896f,-1.765f),new Vector3(.555f,.017f,.125f),5,CarShape.Turn(-7,0,0));
            car.Block(Coat.Brake,new Vector3(0,.884f,-1.885f),new Vector3(.17f,.006f,.006f),8,null,6);

            Gap(car,Face.Right,V(.80f,-.055f),V(.84f,.10f),V(.80f,.30f),V(.70f,.44f),V(.70f,.545f));
            Gap(car,Face.Right,V(-.15f,-.06f),V(-.17f,.20f),V(-.16f,.555f));
            Gap(car,Face.Right,V(-.80f,-.055f),V(-.92f,.12f),V(-.985f,.27f),V(-1.02f,.46f),V(-1.04f,.565f));
            Gap(car,Face.Top,V(.735f,.98f),V(.735f,1.5f),V(.70f,1.83f),V(.60f,1.93f),V(0,1.985f));
            Handle(car,-.04f,.375f);Handle(car,-.89f,.395f);
        }

        // ---- Veil S2 ---------------------------------------------------------
        // Sport coupe. Low nose, long fastback and wide rear hips.
        static CarLines Veil()=>new CarLines
        {
            End=2.235f,Axle=1.335f,Track=.84f,Spine=.12f,
            Plan=new Curve(-2.235f,.80f,-1.85f,.90f,-1.335f,.935f,-.5f,.885f,.3f,.875f,1.335f,.92f,1.85f,.87f,2.235f,.76f),
            Line=new Curve(-2.235f,.40f,-1.335f,.385f,-.3f,.33f,1.335f,.33f,2.235f,.235f),
            Sill=new Curve(-2.235f,-.04f,-1.8f,-.14f,-1.335f,-.175f,1.335f,-.18f,1.85f,-.175f,2.235f,-.16f),
            Deck=new Curve(-2.3f,.49f,-2.1f,.505f,-1.8f,.505f,-1.3f,.49f,-.4f,.42f,.6f,.44f,1.0f,.43f,1.45f,.40f,1.9f,.325f,2.15f,.255f,2.3f,.19f),
            Nose=new Curve(-.2f,2.15f,-.08f,2.22f,.05f,2.235f,.2f,2.20f,.32f,2.10f,.42f,1.95f),
            Tail=new Curve(-.2f,2.04f,-.05f,2.14f,.12f,2.20f,.35f,2.235f,.5f,2.235f,.6f,2.18f),
            Cabin=new Curve(-2.1f,.52f,-1.6f,.62f,-.8f,.73f,0,.76f,.6f,.745f,1.1f,.69f),
            Roof=new Curve(-2.3f,.36f,-2.0f,.475f,-1.6f,.60f,-1.1f,.725f,-.65f,.80f,-.25f,.822f,.1f,.79f,.5f,.665f,1.05f,.44f,1.35f,.31f),
            Below=.055f,Flare=.04f,FlareReach=.24f,Fender=.055f,BowFront=.34f,BowRear=.22f,Shoulder=.09f,Scallop=.036f,ScallopAt=.05f,
            Tumble=.42f,ScreenBow=.2f,Join=.09f,RoofMid=-.3f
        };
        static void VeilDetails(CarShape car)
        {
            SideGlass(car,-1.05f,.74f,.045f,.05f,-.62f);
            Screen(car,.90f,.10f,.60f,.47f,true);
            Screen(car,-1.78f,-.72f,.46f,.45f,false);
            Skirt(car,Coat.Gloss,.07f);
            Mirrors(car,.90f,.52f,.60f);

            // Thin running lights above, main lamps low in the outer ducts.
            car.Band(Coat.White,Face.Front,.013f,.005f,V(.37f,.148f),V(.40f,.178f),V(.62f,.205f),V(.80f,.245f));
            car.Pocket(Face.Front,.07f,Coat.Matte,Along(V(.50f,-.085f),V(.76f,-.055f)),Along(V(.57f,.095f),V(.80f,.145f)),10,5);
            for(int i=0;i<2;i++)
                car.Sheet(Coat.White,Face.Front,Along(V(.605f+.090f*i,.042f+.012f*i),V(.665f+.090f*i,.050f+.012f*i)),
                    Along(V(.605f+.090f*i,.078f+.012f*i),V(.665f+.090f*i,.086f+.012f*i)),3,2,0,.02f);
            car.Pocket(Face.Front,.08f,Coat.Matte,Along(V(0,-.105f),V(.40f,-.095f)),Along(V(0,.035f),V(.47f,.055f)));
            for(int i=0;i<4;i++) car.Block(Coat.Gloss,new Vector3(0,-.084f+.031f*i,2.165f),new Vector3(.44f,.005f,.014f),8,null,8);
            Badge(car,.132f,2.226f);
            car.Sheet(Coat.Gloss,Face.Front,Along(V(0,-.165f),V(.80f,-.15f)),Along(V(0,-.125f),V(.80f,-.105f)),20,2,.005f);
            car.Pocket(Face.Top,.03f,Coat.Matte,Along(V(.25f,1.30f),V(.41f,1.27f)),Along(V(.22f,1.52f),V(.37f,1.50f)),6,4);

            // One continuous tail lamp that turns down at its ends.
            car.Sheet(Coat.Gloss,Face.Rear,Along(V(0,.335f),V(.80f,.31f)),Along(V(0,.405f),V(.81f,.40f)),24,3,.003f);
            car.Band(Coat.Red,Face.Rear,.017f,.006f,V(0,.385f),V(.70f,.378f),V(.785f,.33f));
            car.Sheet(Coat.Brake,Face.Rear,Along(V(.38f,.343f),V(.70f,.336f)),Along(V(.38f,.366f),V(.71f,.360f)),12,2,.006f);
            Badge(car,.29f,-2.232f);
            car.Pocket(Face.Rear,.03f,Coat.Matte,Along(V(0,.085f),V(.25f,.085f)),Along(V(0,.215f),V(.28f,.215f)),8,3);
            Plate(car,.15f,-2.190f);
            car.Sheet(Coat.Matte,Face.Rear,Along(V(0,-.04f),V(.82f,.0f)),Along(V(0,.055f),V(.82f,.07f)),20,3,.004f);
            Fins(car,-2.10f,-.12f,.02f,.10f,.25f,.40f);
            car.Pipe(Coat.Metal,new Vector3(.58f,.015f,-2.165f),.055f,.045f,.14f);
            car.Pipe(Coat.Metal,new Vector3(.70f,.025f,-2.125f),.047f,.040f,.12f);
            car.Block(Coat.Brake,new Vector3(0,.755f,-.90f),new Vector3(.12f,.005f,.008f),8,CarShape.Turn(14,0,0),6);
            // Rear quarter duct ahead of the wheel.
            car.Pocket(Face.Right,.05f,Coat.Matte,Along(V(-.90f,.02f),V(-.76f,.05f)),Along(V(-.97f,.25f),V(-.74f,.12f)),6,4);

            Gap(car,Face.Right,V(.78f,-.10f),V(.84f,.05f),V(.80f,.25f),V(.66f,.37f),V(.64f,.44f));
            Gap(car,Face.Right,V(-.55f,-.10f),V(-.63f,.10f),V(-.66f,.30f),V(-.63f,.43f));
            Gap(car,Face.Top,V(.70f,1.02f),V(.69f,1.45f),V(.58f,1.88f),V(.40f,2.02f),V(0,2.08f));
            Gap(car,Face.Top,V(.57f,-1.66f),V(.59f,-1.86f),V(.54f,-1.97f),V(0,-2.02f));
            Handle(car,-.45f,.30f);
        }

        // ---- Sumit GT --------------------------------------------------------
        // Four-door fastback. Long wheelbase and a full-width tail lamp.
        static CarLines Sumit()=>new CarLines
        {
            End=2.38f,Axle=1.43f,Track=.85f,Spine=.2f,
            Plan=new Curve(-2.38f,.81f,-1.95f,.905f,-1.43f,.94f,-.6f,.915f,.3f,.91f,1.43f,.93f,1.95f,.89f,2.38f,.78f),
            Line=new Curve(-2.38f,.475f,-1.43f,.46f,0,.415f,1.43f,.395f,2.38f,.325f),
            Sill=new Curve(-2.38f,-.05f,-1.95f,-.13f,-1.43f,-.17f,1.43f,-.17f,1.95f,-.16f,2.38f,-.14f),
            Deck=new Curve(-2.45f,.585f,-2.2f,.605f,-1.8f,.605f,-1.4f,.59f,0,.56f,.95f,.565f,1.45f,.53f,1.95f,.455f,2.25f,.375f,2.42f,.31f),
            Nose=new Curve(-.2f,2.30f,-.05f,2.365f,.1f,2.38f,.28f,2.36f,.40f,2.29f,.52f,2.17f),
            Tail=new Curve(-.2f,2.2f,-.05f,2.30f,.15f,2.35f,.42f,2.38f,.58f,2.375f,.7f,2.32f),
            Cabin=new Curve(-2.2f,.58f,-1.7f,.68f,-.9f,.77f,0,.795f,.7f,.785f,1.25f,.72f),
            Roof=new Curve(-2.45f,.44f,-2.15f,.575f,-1.75f,.745f,-1.25f,.915f,-.7f,1.03f,-.2f,1.056f,.2f,1.02f,.6f,.875f,1.15f,.57f,1.45f,.40f),
            Below=.05f,Flare=.034f,FlareReach=.22f,Fender=.03f,BowFront=.28f,BowRear=.2f,Shoulder=.08f,Scallop=.028f,
            Tumble=.38f,ScreenBow=.18f,Join=.07f
        };
        static void SumitDetails(CarShape car)
        {
            SideGlass(car,-1.50f,.86f,.035f,.05f,-.02f,-.98f);
            Screen(car,1.00f,.22f,.63f,.53f,true);
            Screen(car,-1.92f,-1.10f,.52f,.50f,false);
            Skirt(car,Coat.Gloss,.08f);
            Mirrors(car,.955f,.645f,.74f);

            // Slim lamps joined by a fine light line under the bonnet edge.
            car.Pocket(Face.Front,.035f,Coat.Gloss,Along(V(.42f,.232f),V(.80f,.262f)),Along(V(.40f,.292f),V(.815f,.325f)),16,3);
            car.Band(Coat.White,Face.Front,.011f,.004f,V(0,.306f),V(.40f,.306f),V(.80f,.336f));
            for(int i=0;i<3;i++)
                car.Sheet(Coat.White,Face.Front,Along(V(.47f+.105f*i,.252f+.008f*i),V(.545f+.105f*i,.258f+.008f*i)),
                    Along(V(.47f+.105f*i,.277f+.008f*i),V(.545f+.105f*i,.283f+.008f*i)),3,2,0,.012f);
            car.Pocket(Face.Front,.08f,Coat.Matte,Along(V(0,-.10f),V(.58f,-.10f)),Along(V(0,.115f),V(.47f,.115f)));
            for(int i=0;i<5;i++) car.Block(Coat.Gloss,new Vector3(0,-.072f+.040f*i,2.33f),new Vector3(.55f-.014f*i,.006f,.016f),8,null,8);
            car.Pocket(Face.Front,.06f,Coat.Matte,Along(V(.70f,-.10f),V(.775f,-.085f)),Along(V(.69f,.12f),V(.79f,.135f)),6,4);
            Badge(car,.205f,2.374f);
            car.Sheet(Coat.Gloss,Face.Front,Along(V(0,-.155f),V(.80f,-.14f)),Along(V(0,-.118f),V(.80f,-.098f)),20,2,.005f);

            car.Sheet(Coat.Gloss,Face.Rear,Along(V(0,.385f),V(.81f,.385f)),Along(V(0,.475f),V(.82f,.465f)),24,3,.003f);
            car.Band(Coat.Red,Face.Rear,.015f,.006f,V(0,.458f),V(.79f,.448f));
            for(int i=0;i<7;i++)
                car.Sheet(Coat.Brake,Face.Rear,Along(V(.36f+.060f*i,.398f),V(.402f+.060f*i,.398f)),
                    Along(V(.372f+.060f*i,.436f),V(.414f+.060f*i,.435f)),2,2,.006f);
            Badge(car,.415f,-2.384f);
            car.Pocket(Face.Rear,.03f,Coat.Matte,Along(V(0,.12f),V(.26f,.12f)),Along(V(0,.26f),V(.29f,.26f)),8,3);
            Plate(car,.19f,-2.340f);
            car.Sheet(Coat.Matte,Face.Rear,Along(V(0,-.045f),V(.82f,-.01f)),Along(V(0,.065f),V(.82f,.055f)),20,3,.004f);
            Fins(car,-2.26f,-.10f,.02f,.14f,.32f);
            foreach(float x in new[]{.56f,.69f}) car.Pipe(Coat.Metal,new Vector3(x,.012f,-2.335f+.35f*(x-.56f)),.052f,.040f,.13f);
            car.Block(Coat.Brake,new Vector3(0,.945f,-1.235f),new Vector3(.14f,.005f,.008f),8,CarShape.Turn(18,0,0),6);
            car.Pocket(Face.Right,.03f,Coat.Matte,Along(V(.86f,.10f),V(.97f,.11f)),Along(V(.80f,.26f),V(.955f,.27f)),5,4);

            Gap(car,Face.Right,V(.84f,-.08f),V(.86f,.08f),V(.76f,.30f),V(.74f,.555f));
            Gap(car,Face.Right,V(-.01f,-.08f),V(-.03f,.25f),V(-.02f,.555f));
            Gap(car,Face.Right,V(-.88f,-.08f),V(-1.00f,.12f),V(-1.08f,.30f),V(-1.08f,.46f),V(-1.05f,.575f));
            Gap(car,Face.Top,V(.76f,1.08f),V(.755f,1.6f),V(.70f,2.0f),V(.55f,2.17f),V(0,2.23f));
            Gap(car,Face.Top,V(.59f,-1.98f),V(.60f,-2.07f),V(.55f,-2.14f),V(0,-2.18f));
            Handle(car,.12f,.385f);Handle(car,-.90f,.405f);
        }
    }
}
