using UnityEngine;

namespace Midnight
{
    // Low-profile tyres, original alloy designs and the brakes behind them.
    // The outer face points along +X. Left wheels are turned around.
    internal static class CarWheel
    {
        static Vector2 V(float r,float x)=>new Vector2(r,x);
        public const int Designs=8;
        public static CarShape Build(int design)
        {
            var w=new CarShape(null);
            w.Lathe(Coat.Rubber,56,V(.244f,-.095f),V(.262f,-.108f),V(.295f,-.112f),V(.322f,-.105f),V(.336f,-.088f),
                V(.340f,-.06f),V(.340f,-.028f),V(.334f,-.026f),V(.334f,-.018f),V(.340f,-.016f),V(.340f,.016f),V(.334f,.018f),
                V(.334f,.026f),V(.340f,.028f),V(.340f,.06f),V(.336f,.088f),V(.322f,.105f),V(.295f,.112f),V(.262f,.108f),V(.244f,.095f));
            w.Lathe(Coat.Alloy,56,V(.250f,.094f),V(.250f,.103f),V(.241f,.105f),V(.234f,.100f),V(.230f,.085f));
            w.Lathe(Coat.Matte,40,V(.230f,.085f),V(.222f,.03f),V(.218f,-.09f));
            if(design==0)
            {
                // Five broad blades with a dark inlay.
                for(int i=0;i<5;i++)
                {
                    float a=i*Mathf.PI*.4f;
                    w.Spoke(Coat.Alloy,Coat.Gloss,a,.045f,0,.030f,.074f,.035f, .11f,4,.036f,.080f,.030f, .18f,9,.050f,.088f,.026f, .236f,13,.066f,.098f,.022f);
                    w.Spoke(Coat.Gloss,Coat.Gloss,a,.10f,3.5f,.010f,.0815f,.01f, .17f,8,.018f,.0885f,.01f, .222f,12,.030f,.0972f,.01f);
                }
            }
            else if(design==1)
            {
                // Seven split spokes.
                for(int i=0;i<7;i++)
                {
                    float a=i*2*Mathf.PI/7;
                    w.Spoke(Coat.Alloy,Coat.Alloy,a,.040f,0,.017f,.060f,.034f, .105f,0,.015f,.068f,.030f, .14f,0,.017f,.074f,.028f);
                    foreach(int s in new[]{-1,1})
                        w.Spoke(Coat.Alloy,Coat.Alloy,a,.128f,s*2.2f,.0095f,.072f,.028f, .18f,s*7.5f,.0095f,.083f,.025f, .238f,s*11.5f,.013f,.099f,.022f);
                }
            }
            else if(design==3) Slots(w);
            else if(design==4) Forks(w);
            else if(design==5) Turbine(w);
            else if(design==6) Mesh(w);
            else if(design==7) Dish(w);
            else
            {
                // Ten directional vanes, alternately bright and dark.
                for(int i=0;i<10;i++)
                {
                    var face=i%2==0?Coat.Alloy:Coat.Gloss;
                    w.Spoke(face,Coat.Gloss,i*Mathf.PI*.2f,.045f,0,.013f,.068f,.034f, .10f,7,.017f,.076f,.030f, .165f,17,.022f,.086f,.026f, .237f,28,.031f,.099f,.022f);
                }
            }
            w.Lathe(Coat.Alloy,28,V(.062f,.058f),V(.055f,.077f),V(.036f,.081f));
            w.Lathe(Coat.Gloss,24,V(.036f,.081f),V(.030f,.086f),V(0,.087f));
            return w;
        }

        // A nearly closed disc for low drag, with six slots near the rim.
        static void Slots(CarShape w)
        {
            w.Lathe(Coat.Alloy,48,V(.172f,.090f),V(.120f,.095f),V(.055f,.090f));
            w.Lathe(Coat.Matte,48,V(.176f,.060f),V(.176f,.086f),V(.172f,.090f));
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                w.Spoke(Coat.Alloy,Coat.Gloss,a,.160f,0,.052f,.0895f,.03f, .200f,0,.060f,.094f,.028f, .238f,0,.074f,.098f,.024f);
                w.Spoke(Coat.Gloss,Coat.Gloss,a,.105f,0,.007f,.0965f,.008f, .222f,0,.012f,.0975f,.008f);
            }
        }
        // Five heavy forks for the tall car.
        static void Forks(CarShape w)
        {
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*.4f;
                w.Spoke(Coat.Alloy,Coat.Gloss,a,.040f,0,.030f,.078f,.036f, .095f,0,.026f,.086f,.034f, .130f,0,.034f,.092f,.030f);
                foreach(int s in new[]{-1,1})
                    w.Spoke(Coat.Alloy,Coat.Gloss,a,.122f,s*7f,.017f,.0915f,.030f, .180f,s*13f,.017f,.097f,.026f, .238f,s*17f,.026f,.101f,.024f);
                w.Spoke(Coat.Gloss,Coat.Gloss,a+Mathf.PI*.2f,.060f,0,.008f,.070f,.02f, .236f,0,.012f,.088f,.02f);
            }
        }
        // Thin blades that lean into the turn, around a single centre nut.
        static void Turbine(CarShape w)
        {
            for(int i=0;i<12;i++)
                w.Spoke(Coat.Alloy,Coat.Alloy,i*Mathf.PI/6,.048f,0,.0085f,.052f,.026f, .095f,9,.0080f,.066f,.024f, .150f,16,.0080f,.082f,.022f, .200f,20,.0095f,.094f,.020f, .239f,22,.0135f,.1005f,.018f);
            w.Lathe(Coat.Caliper,6,V(.034f,.060f),V(.030f,.092f),V(.020f,.094f));
        }
        // Crossed fine spokes behind a stepped lip.
        static void Mesh(CarShape w)
        {
            w.Lathe(Coat.Alloy,56,V(.232f,.078f),V(.226f,.082f),V(.214f,.074f));
            for(int i=0;i<14;i++)
                foreach(int s in new[]{-1,1})
                    w.Spoke(Coat.Alloy,Coat.Gloss,i*Mathf.PI/7,.050f,0,.0075f,.062f,.024f, .130f,s*9f,.0068f,.070f,.022f, .220f,s*18f,.0080f,.078f,.020f);
        }
        // Six thick spokes set deep inside a polished lip.
        static void Dish(CarShape w)
        {
            w.Lathe(Coat.Alloy,56,V(.232f,.092f),V(.224f,.050f),V(.200f,.040f));
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                w.Spoke(Coat.Alloy,Coat.Gloss,a,.040f,0,.022f,.066f,.036f, .110f,0,.024f,.060f,.032f, .205f,0,.032f,.046f,.026f);
                w.Block(Coat.Metal,new Vector3(.054f,Mathf.Sin(a+.5236f)*.212f,Mathf.Cos(a+.5236f)*.212f),new Vector3(.006f,.007f,.007f),3,null,5);
            }
        }

        // Discs and calipers steer with the wheel and do not spin.
        public static CarShape Brakes()
        {
            var w=new CarShape(null);
            w.Lathe(Coat.Disc,48,V(.182f,.008f),V(.182f,.030f),V(.095f,.030f));
            w.Lathe(Coat.Matte,32,V(.095f,.030f),V(.090f,.046f),V(0,.048f));
            w.Lathe(Coat.Matte,40,V(.216f,-.02f),V(0,-.021f));
            for(int i=-2;i<=2;i++)
            {
                float a=(158+i*11.5f)*Mathf.Deg2Rad;
                w.Block(Coat.Caliper,new Vector3(.034f,Mathf.Sin(a)*.160f,Mathf.Cos(a)*.160f),new Vector3(.027f,.021f,.042f),4.5f,
                    CarShape.Turn(-a*Mathf.Rad2Deg,0,0),8);
            }
            return w;
        }
    }
}
