using System;
using UnityEngine;
using Face=Midnight.CarShape.Side;

namespace Midnight
{
    // The cars that joined in P12: a small electric city car, a tall electric crossover
    // and a mid-engined hypercar. All shapes, lamps and names are our own.
    internal static partial class CarDesigns
    {
        // A closed outline with round corners, for lamps.
        static Vector2[] Tile(float x,float y,float w,float h,float r)
        {
            var path=new Vector2[21];
            for(int i=0;i<20;i++)
            {
                int q=i/5;
                float a=(q*90+(i%5)*22.5f)*Mathf.Deg2Rad;
                path[i]=V(x+(q==0 || q==3?w-r:r-w)+r*Mathf.Cos(a),y+(q<2?h-r:r-h)+r*Mathf.Sin(a));
            }
            path[20]=path[0];
            return path;
        }
        static void Lamp(CarShape car,Coat coat,Face side,float x,float y,float w,float h,float lift=.006f)
            =>car.Sheet(coat,side,Along(V(x-w,y-h),V(x+w,y-h)),Along(V(x-w,y+h),V(x+w,y+h)),4,2,lift);

        // ---- Inro E ----------------------------------------------------------
        // A box on wheels with soft corners. The lamps are nested tiles, like the
        // stacked cases that lent the car its name.
        static CarLines Inro()=>new CarLines
        {
            End=1.86f,Axle=1.22f,Track=.79f,Spine=.24f,
            Plan=new Curve(-1.86f,.78f,-1.55f,.845f,-1.22f,.868f,-.5f,.858f,.5f,.858f,1.22f,.868f,1.55f,.842f,1.86f,.765f),
            Line=new Curve(-1.86f,.52f,0,.50f,1.86f,.47f),
            Sill=new Curve(-1.86f,-.05f,-1.55f,-.12f,-1.22f,-.155f,1.22f,-.155f,1.55f,-.14f,1.86f,-.10f),
            Deck=new Curve(-1.9f,.655f,-1.2f,.675f,0,.655f,.85f,.645f,1.25f,.625f,1.6f,.585f,1.88f,.52f),
            Nose=new Curve(-.2f,1.77f,-.02f,1.84f,.2f,1.86f,.4f,1.852f,.56f,1.80f),
            Tail=new Curve(-.2f,1.76f,0,1.84f,.3f,1.86f,.6f,1.85f,.78f,1.81f),
            Cabin=new Curve(-1.86f,.715f,-1.4f,.755f,-.4f,.775f,.4f,.765f,1.0f,.72f),
            Roof=new Curve(-1.98f,.25f,-1.86f,.60f,-1.76f,.90f,-1.60f,1.075f,-1.2f,1.12f,-.6f,1.14f,-.05f,1.128f,.28f,1.07f,.55f,.93f,.90f,.68f,1.15f,.47f),
            Below=.045f,Flare=.036f,FlareReach=.11f,Scallop=.012f,Fender=.012f,BowFront=.15f,BowRear=.11f,Shoulder=.075f,
            FrontEdge=.10f,RearEdge=.10f,Tumble=.20f,RoofEdge=.09f,ScreenBow=.12f,Crown=.045f,Join=.07f
        };
        static void InroDetails(CarShape car)
        {
            SideGlass(car,-1.36f,.70f,.035f,.02f,-.20f,-1.06f);
            Screen(car,.80f,.24f,.63f,.57f,true);
            // The rear window stands almost upright, so it is laid on from behind.
            car.Sheet(Coat.Gloss,Face.Rear,u=>V(.640f*u,.705f),u=>V(.590f*u,1.020f),14,10,.0022f);
            car.Sheet(Coat.Glass,Face.Rear,u=>V(.622f*u,.722f),u=>V(.572f*u,1.003f),14,10,.0045f);
            // A dark glass roof between the screens.
            car.Sheet(Coat.Gloss,Face.Top,u=>V(.575f*u,-1.50f),u=>V(.575f*u,.16f-.12f*.33f*u*u),12,26,.0035f);
            Skirt(car,Coat.Matte,.125f);
            Mirrors(car,.925f,.725f,.60f);

            // Front: one dark lozenge with two nested tiles a side.
            car.Sheet(Coat.Gloss,Face.Front,u=>V(.715f*u,.262f+.055f*Mathf.Pow(u,9)),u=>V(.715f*u,.462f-.055f*Mathf.Pow(u,9)),30,5,.003f);
            car.Band(Coat.White,Face.Front,.014f,.006f,Tile(.575f,.362f,.082f,.070f,.034f));
            Lamp(car,Coat.White,Face.Front,.575f,.362f,.036f,.028f);
            Lamp(car,Coat.Lens,Face.Front,.395f,.362f,.055f,.045f,.004f);
            car.Band(Coat.White,Face.Front,.007f,.006f,V(0,.322f),V(.30f,.322f));
            Badge(car,.375f,1.863f);
            car.Pocket(Face.Front,.05f,Coat.Matte,Along(V(0,-.045f),V(.40f,-.045f)),Along(V(0,.045f),V(.44f,.045f)),12,3);
            for(int i=0;i<2;i++) car.Block(Coat.Gloss,new Vector3(0,-.016f+.034f*i,1.818f),new Vector3(.41f,.005f,.014f),8,null,8);
            car.Sheet(Coat.Matte,Face.Front,Along(V(0,-.125f),V(.76f,-.11f)),Along(V(0,-.075f),V(.76f,-.06f)),18,2,.004f);
            Lamp(car,Coat.White,Face.Front,.615f,.02f,.050f,.009f);
            // The charging lid sits on the bonnet.
            car.Band(Coat.Matte,Face.Top,.008f,.005f,Tile(.001f,1.30f,.17f,.11f,.05f));

            // Rear: the same lozenge, with the tiles in red.
            car.Sheet(Coat.Gloss,Face.Rear,u=>V(.725f*u,.355f+.055f*Mathf.Pow(u,9)),u=>V(.725f*u,.555f-.055f*Mathf.Pow(u,9)),30,5,.003f);
            car.Band(Coat.Red,Face.Rear,.015f,.006f,Tile(.580f,.455f,.082f,.070f,.034f));
            Lamp(car,Coat.Brake,Face.Rear,.580f,.455f,.036f,.028f);
            car.Band(Coat.Red,Face.Rear,.008f,.006f,V(0,.415f),V(.44f,.415f));
            Badge(car,.475f,-1.863f);
            car.Pocket(Face.Rear,.03f,Coat.Matte,Along(V(0,.12f),V(.25f,.12f)),Along(V(0,.25f),V(.27f,.25f)),8,3);
            Plate(car,.185f,-1.852f);
            car.Sheet(Coat.Matte,Face.Rear,Along(V(0,-.055f),V(.77f,-.03f)),Along(V(0,.055f),V(.77f,.055f)),18,3,.004f);
            car.Block(Coat.Reflector,new Vector3(.62f,.085f,-1.80f),new Vector3(.055f,.009f,.012f),8,CarShape.Turn(0,-12,0),6);
            car.Block(Coat.Gloss,new Vector3(0,1.062f,-1.665f),new Vector3(.56f,.014f,.085f),5,CarShape.Turn(-5,0,0));
            car.Block(Coat.Brake,new Vector3(0,1.050f,-1.748f),new Vector3(.14f,.005f,.005f),8,null,6);

            Gap(car,Face.Right,V(.74f,-.03f),V(.755f,.20f),V(.72f,.44f),V(.69f,.64f));
            Gap(car,Face.Right,V(-.19f,-.03f),V(-.20f,.30f),V(-.20f,.665f));
            Gap(car,Face.Right,V(-.76f,-.03f),V(-.84f,.12f),V(-.95f,.30f),V(-1.04f,.50f),V(-1.05f,.675f));
            Gap(car,Face.Top,V(.70f,.95f),V(.70f,1.45f),V(.66f,1.66f),V(.52f,1.73f),V(0,1.765f));
            Handle(car,-.07f,.47f);
        }

        // ---- Tarn X ----------------------------------------------------------
        // Tall electric crossover. A coupe roof over dark sills and corner lamps in stacks.
        static CarLines Tarn()=>new CarLines
        {
            End=2.35f,Axle=1.46f,Track=.85f,Spine=.24f,
            Plan=new Curve(-2.35f,.84f,-1.95f,.918f,-1.46f,.95f,-.6f,.928f,.4f,.925f,1.46f,.948f,1.95f,.912f,2.35f,.81f),
            Line=new Curve(-2.35f,.635f,-1.46f,.60f,0,.56f,1.46f,.55f,2.35f,.50f),
            Sill=new Curve(-2.35f,.03f,-1.95f,-.05f,-1.46f,-.10f,1.46f,-.10f,1.95f,-.075f,2.35f,-.03f),
            Deck=new Curve(-2.42f,.795f,-2.1f,.788f,-1.46f,.770f,0,.735f,.95f,.750f,1.46f,.725f,1.95f,.665f,2.25f,.595f,2.42f,.53f),
            Nose=new Curve(-.15f,2.25f,.04f,2.32f,.24f,2.35f,.46f,2.338f,.60f,2.28f,.72f,2.17f),
            Tail=new Curve(-.15f,2.18f,.05f,2.27f,.34f,2.335f,.66f,2.35f,.84f,2.32f),
            Cabin=new Curve(-2.2f,.68f,-1.7f,.755f,-.8f,.810f,.1f,.82f,.8f,.805f,1.3f,.745f),
            Roof=new Curve(-2.45f,.52f,-2.26f,.765f,-2.02f,.995f,-1.65f,1.150f,-1.0f,1.255f,-.3f,1.295f,.15f,1.265f,.55f,1.120f,1.12f,.800f,1.45f,.585f),
            Below=.035f,Flare=.040f,FlareReach=.13f,Scallop=.030f,ScallopAt=.13f,Fender=.028f,BowFront=.24f,BowRear=.18f,Shoulder=.075f,
            Tumble=.34f,ScreenBow=.17f,Join=.085f,RoofEdge=.10f
        };
        static void TarnDetails(CarShape car)
        {
            SideGlass(car,-1.70f,.84f,.035f,.055f,-.04f,-1.06f);
            Screen(car,1.00f,.22f,.61f,.52f,true);
            Screen(car,-2.19f,-1.80f,.52f,.47f,false);
            // Dark sills make the body look lighter.
            float sill=car.L.Axle-CarLines.Arch-.012f;
            car.Sheet(Coat.Matte,Face.Right,u=>V(Mathf.Lerp(-sill,sill,u),car.L.Sill[0]+.002f),u=>V(Mathf.Lerp(-sill,sill,u),car.L.Sill[0]+.185f),26,6,.004f);
            car.Band(Coat.Metal,Face.Right,.012f,.006f,V(-sill+.10f,.055f),V(sill-.10f,.055f));
            Mirrors(car,.985f,.835f,.74f);

            // Front: a fine line between two stacks of lamps in dark corner blades.
            car.Band(Coat.White,Face.Front,.012f,.005f,V(0,.545f),V(.45f,.545f),V(.78f,.562f));
            car.Pocket(Face.Front,.045f,Coat.Gloss,Along(V(.665f,.175f),V(.800f,.190f)),Along(V(.640f,.505f),V(.815f,.520f)),8,8);
            for(int i=0;i<3;i++)
                car.Sheet(Coat.White,Face.Front,Along(V(.690f-.008f*i,.222f+.095f*i),V(.778f+.004f*i,.228f+.095f*i)),
                    Along(V(.686f-.008f*i,.278f+.095f*i),V(.781f+.004f*i,.284f+.095f*i)),3,2,0,.015f);
            Badge(car,.455f,2.345f);
            car.Pocket(Face.Front,.08f,Coat.Matte,Along(V(0,.035f),V(.50f,.035f)),Along(V(0,.225f),V(.56f,.225f)));
            for(int i=0;i<4;i++) car.Block(Coat.Gloss,new Vector3(0,.072f+.042f*i,2.305f),new Vector3(.50f+.013f*i,.007f,.016f),8,null,8);
            car.Sheet(Coat.Matte,Face.Front,Along(V(0,-.055f),V(.82f,-.03f)),Along(V(0,.012f),V(.82f,.075f)),20,3,.005f);
            car.Block(Coat.Metal,new Vector3(0,-.030f,2.302f),new Vector3(.36f,.010f,.022f),6,null,8);
            car.Pocket(Face.Top,.028f,Coat.Matte,Along(V(.30f,1.42f),V(.47f,1.40f)),Along(V(.33f,1.56f),V(.46f,1.54f)),6,4);

            // Rear: a light bar that climbs at both ends, above a deep dark apron.
            car.Sheet(Coat.Gloss,Face.Rear,Along(V(0,.565f),V(.60f,.565f),V(.825f,.557f)),Along(V(0,.655f),V(.60f,.655f),V(.825f,.692f)),26,4,.003f);
            car.Band(Coat.Red,Face.Rear,.016f,.006f,V(0,.625f),V(.585f,.625f),V(.785f,.669f));
            for(int i=0;i<4;i++)
                car.Sheet(Coat.Brake,Face.Rear,Along(V(.50f+.075f*i,.580f),V(.556f+.075f*i,.580f)),
                    Along(V(.50f+.075f*i,.602f+.006f*i),V(.556f+.075f*i,.604f+.006f*i)),2,2,.006f);
            Badge(car,.605f,-2.352f);
            car.Pocket(Face.Rear,.03f,Coat.Matte,Along(V(0,.29f),V(.26f,.29f)),Along(V(0,.43f),V(.29f,.43f)),8,3);
            Plate(car,.36f,-2.322f);
            car.Sheet(Coat.Matte,Face.Rear,Along(V(0,.035f),V(.85f,.06f)),Along(V(0,.205f),V(.85f,.225f)),22,4,.004f);
            Fins(car,-2.20f,-.03f,.09f,.13f,.33f);
            car.Block(Coat.Metal,new Vector3(0,.062f,-2.278f),new Vector3(.42f,.010f,.022f),6,null,8);
            car.Block(Coat.Reflector,new Vector3(.69f,.165f,-2.225f),new Vector3(.055f,.009f,.012f),8,CarShape.Turn(0,-16,0),6);
            car.Block(Coat.Gloss,new Vector3(0,1.092f,-1.885f),new Vector3(.57f,.016f,.150f),5,CarShape.Turn(-10,0,0));
            car.Block(Coat.Brake,new Vector3(0,1.103f,-2.036f),new Vector3(.17f,.006f,.006f),8,null,6);

            Gap(car,Face.Right,V(.88f,.09f),V(.90f,.20f),V(.80f,.47f),V(.77f,.735f));
            Gap(car,Face.Right,V(-.03f,.09f),V(-.05f,.34f),V(-.04f,.735f));
            Gap(car,Face.Right,V(-.92f,.09f),V(-1.02f,.20f),V(-1.12f,.40f),V(-1.16f,.60f),V(-1.14f,.775f));
            Gap(car,Face.Top,V(.77f,1.12f),V(.77f,1.65f),V(.72f,2.02f),V(.56f,2.17f),V(0,2.23f));
            Handle(car,.10f,.53f);Handle(car,-.96f,.56f);
        }

        // ---- Nacre R ---------------------------------------------------------
        // Mid-engined hypercar. The cabin sits far forward between tall wings.
        static CarLines Nacre()=>new CarLines
        {
            End=2.29f,Axle=1.36f,Track=.87f,Spine=.06f,
            Plan=new Curve(-2.29f,.87f,-1.85f,.955f,-1.36f,.985f,-.65f,.905f,.2f,.870f,1.36f,.950f,1.85f,.895f,2.29f,.74f),
            Line=new Curve(-2.29f,.355f,-1.36f,.355f,-.4f,.27f,.4f,.24f,1.36f,.285f,2.29f,.17f),
            Sill=new Curve(-2.29f,-.02f,-1.85f,-.14f,-1.36f,-.19f,1.36f,-.195f,1.85f,-.19f,2.29f,-.18f),
            Deck=new Curve(-2.35f,.465f,-1.9f,.495f,-1.36f,.485f,-.6f,.400f,.3f,.350f,.9f,.385f,1.36f,.392f,1.8f,.305f,2.1f,.205f,2.35f,.10f),
            Nose=new Curve(-.22f,2.22f,-.10f,2.285f,.04f,2.285f,.15f,2.205f,.28f,2.02f),
            Tail=new Curve(-.2f,1.96f,0,2.10f,.2f,2.22f,.38f,2.29f,.5f,2.28f),
            Cabin=new Curve(-2.1f,.24f,-1.5f,.43f,-.9f,.60f,-.2f,.70f,.5f,.70f,1.0f,.64f),
            Roof=new Curve(-2.3f,.33f,-1.9f,.445f,-1.4f,.565f,-.8f,.695f,-.3f,.765f,.05f,.770f,.4f,.700f,.8f,.545f,1.25f,.355f,1.5f,.25f),
            Below=.045f,Flare=.034f,FlareReach=.26f,Fender=.092f,BowFront=.42f,BowRear=.20f,Shoulder=.085f,Scallop=.060f,ScallopAt=.055f,
            Tumble=.46f,ScreenBow=.26f,Join=.075f,RoofMid=.0f,FrontEdge=.09f,Crown=.035f
        };
        static void NacreDetails(CarShape car)
        {
            SideGlass(car,-.62f,.92f,.05f,.03f);
            Screen(car,1.12f,.30f,.60f,.44f,true);
            Skirt(car,Coat.Gloss,.060f);
            Mirrors(car,.905f,.500f,.80f);

            // Front: upright light blades in the wings and a low, wide mouth.
            car.Sheet(Coat.Gloss,Face.Front,Along(V(.520f,.112f),V(.660f,.098f),V(.815f,.088f)),Along(V(.560f,.150f),V(.640f,.300f),V(.760f,.300f)),14,8,.003f);
            car.Band(Coat.White,Face.Front,.014f,.006f,V(.655f,.282f),V(.685f,.165f),V(.790f,.112f));
            car.Band(Coat.White,Face.Front,.008f,.006f,V(.685f,.165f),V(.560f,.133f));
            for(int i=0;i<2;i++) Lamp(car,Coat.White,Face.Front,.735f,.196f+.042f*i,.024f-.004f*i,.012f);
            car.Pocket(Face.Front,.08f,Coat.Matte,Along(V(0,-.135f),V(.42f,-.130f),V(.74f,-.105f)),Along(V(0,-.040f),V(.42f,-.030f),V(.78f,.025f)),24,4);
            foreach(float x in new[]{.22f,.47f}) car.Block(Coat.Gloss,new Vector3(x,-.085f,2.215f-.45f*x*x),new Vector3(.007f,.055f,.05f),6,CarShape.Turn(0,0,-8),8);
            car.Sheet(Coat.Gloss,Face.Front,Along(V(0,-.185f),V(.80f,-.175f)),Along(V(0,-.148f),V(.80f,-.125f)),22,2,.006f);
            Badge(car,.065f,2.270f);
            // Air leaves the nose through the bonnet.
            car.Pocket(Face.Top,.045f,Coat.Matte,Along(V(.0f,1.58f),V(.34f,1.50f)),Along(V(.0f,1.76f),V(.40f,1.70f)),12,5);
            // Three slits let the pressure out above each front wheel.
            for(int i=0;i<3;i++) car.Band(Coat.Matte,Face.Top,.014f,.004f,V(.67f+.004f*i,1.30f-.050f*i),V(.80f-.004f*i,1.27f-.050f*i));

            // Side: one large intake feeds the engine behind the doors.
            car.Pocket(Face.Right,.085f,Coat.Matte,Along(V(-.90f,-.03f),V(-.42f,.02f)),Along(V(-.86f,.285f),V(-.50f,.215f)),12,6);
            car.Block(Coat.Gloss,new Vector3(.872f,.115f,-.665f),new Vector3(.012f,.010f,.20f),5,CarShape.Turn(-8,-8,0),8);

            // The engine lies under a slatted cover with a spine down the middle.
            car.Sheet(Coat.Glass,Face.Top,u=>V((.42f)*u,-.74f),u=>V((.27f)*u,-1.62f),12,20,.0045f);
            for(int i=0;i<5;i++)
            {
                float z=-.86f-.165f*i,y=car.Hit(Face.Top,V(0,z)).y;
                car.Block(Coat.Gloss,new Vector3(0,y+.012f,z),new Vector3(.40f-.030f*i,.007f,.040f),5,CarShape.Turn(-3,0,0),8);
            }
            car.Block(Coat.Paint,new Vector3(0,.735f,-.62f),new Vector3(.115f,.052f,.24f),2.6f,CarShape.Turn(-8,0,0));
            car.Block(Coat.Matte,new Vector3(0,.752f,-.400f),new Vector3(.085f,.030f,.035f),3,null,8);

            // Rear: a single thread of light above an open, dark tail.
            car.Pocket(Face.Rear,.06f,Coat.Matte,Along(V(0,.165f),V(.55f,.165f),V(.82f,.215f)),Along(V(0,.345f),V(.55f,.345f),V(.855f,.345f)),26,5);
            for(int i=0;i<4;i++) car.Block(Coat.Gloss,new Vector3(0,.200f+.038f*i,-2.165f-.014f*i),new Vector3(.62f,.004f,.012f),8,null,8);
            car.Band(Coat.Red,Face.Rear,.015f,.007f,V(0,.374f),V(.70f,.374f),V(.855f,.352f),V(.845f,.225f));
            for(int i=0;i<3;i++) car.Block(Coat.Brake,new Vector3(.50f+.085f*i,.300f,-2.222f+.030f*i),new Vector3(.032f,.016f,.008f),6,CarShape.Turn(0,-10,0),6);
            car.Block(Coat.Brake,new Vector3(0,.352f,-2.262f),new Vector3(.12f,.005f,.006f),8,null,6);
            Plate(car,.085f,-2.165f);
            car.Pipe(Coat.Metal,new Vector3(.105f,.255f,-2.275f),.062f,.050f,.16f);
            car.Sheet(Coat.Matte,Face.Rear,Along(V(0,-.03f),V(.86f,.015f)),Along(V(0,.035f),V(.86f,.11f)),22,3,.004f);
            Fins(car,-2.03f,-.15f,.03f,.12f,.30f,.48f,.66f);

            Gap(car,Face.Right,V(.86f,-.125f),V(.92f,.02f),V(.90f,.18f),V(.80f,.30f),V(.78f,.36f));
            Gap(car,Face.Right,V(-.30f,-.125f),V(-.36f,.02f),V(-.42f,.22f),V(-.40f,.36f));
            Gap(car,Face.Top,V(.60f,1.24f),V(.58f,1.44f),V(.0f,1.50f));
            Gap(car,Face.Top,V(.52f,-.72f),V(.66f,-1.10f),V(.64f,-1.85f),V(.50f,-2.05f),V(0,-2.10f));
            Handle(car,-.22f,.235f);
        }
    }
}
