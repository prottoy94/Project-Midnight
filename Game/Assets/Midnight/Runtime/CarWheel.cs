using UnityEngine;

namespace Midnight
{
    // Low-profile tyres, three original alloy designs and the brakes behind them.
    // The outer face points along +X. Left wheels are turned around.
    internal static class CarWheel
    {
        static Vector2 V(float r,float x)=>new Vector2(r,x);
        public static CarShape Build(int model)
        {
            var w=new CarShape(null);
            w.Lathe(Coat.Rubber,56,V(.244f,-.095f),V(.262f,-.108f),V(.295f,-.112f),V(.322f,-.105f),V(.336f,-.088f),
                V(.340f,-.06f),V(.340f,-.028f),V(.334f,-.026f),V(.334f,-.018f),V(.340f,-.016f),V(.340f,.016f),V(.334f,.018f),
                V(.334f,.026f),V(.340f,.028f),V(.340f,.06f),V(.336f,.088f),V(.322f,.105f),V(.295f,.112f),V(.262f,.108f),V(.244f,.095f));
            w.Lathe(Coat.Alloy,56,V(.250f,.094f),V(.250f,.103f),V(.241f,.105f),V(.234f,.100f),V(.230f,.085f));
            w.Lathe(Coat.Matte,40,V(.230f,.085f),V(.222f,.03f),V(.218f,-.09f));
            if(model==0)
            {
                // Five broad blades with a dark inlay.
                for(int i=0;i<5;i++)
                {
                    float a=i*Mathf.PI*.4f;
                    w.Spoke(Coat.Alloy,Coat.Gloss,a,.045f,0,.030f,.074f,.035f, .11f,4,.036f,.080f,.030f, .18f,9,.050f,.088f,.026f, .236f,13,.066f,.098f,.022f);
                    w.Spoke(Coat.Gloss,Coat.Gloss,a,.10f,3.5f,.010f,.0815f,.01f, .17f,8,.018f,.0885f,.01f, .222f,12,.030f,.0972f,.01f);
                }
            }
            else if(model==1)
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
