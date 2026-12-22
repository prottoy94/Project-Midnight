using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        const string RoadWhite="C3CBCE", RoadGold="E9AB43";
        const int Lining=22, Railing=23;
        const float PaintLift=.019f;

        // One cross-section drives pavement, paint, gutter, walking surface and
        // the physical edge. No projection of the paint onto an adjacent deck.
        void MarketBlock(Street road,float a,float b,int index,Surface pavement,Surface rail)
        {
            var line=road.Line;
            float wa=MarketRoad.Width(road,a),wb=MarketRoad.Width(road,b);
            var pa=line.At(a);var pb=line.At(b);
            var sa=line.Side(a);var sb=line.Side(b);
            void Band(Surface dst,float xa,float xb,float width,float height)
            {
                var p=pa+sa*xa+Up*height;
                var q=pb+sb*xb+Up*height;
                var left=sa*width*.5f;var right=sb*width*.5f;
                dst.Quad(p-left,q-right,q+right,p+left);
            }
            pavement.Quad(pa-sa*wa,pb-sb*wb,pb+sb*wb,pa+sa*wa);
            pavement.LaneUV(a,b,MarketRoad.HalfWidth);
            for(int j=-1;j<=1;j+=2)
            {
                float x=wa*j,y=wb*j;
                var p=pa+sa*x;var q=pb+sb*y;
                var n=sa*j;var m=sb*j;
                Verge(rail,p,q,n,m,road.Level==Deck.Bypass?1.25f:7.5f);
                Band(Paint(RoadGold,Lining),j*.14f,j*.14f,.11f,PaintLift);
                Band(Paint(RoadWhite,Lining),x*.836f,y*.836f,.14f,PaintLift);
                if(index%3==0) Band(Paint(RoadWhite,Lining),x*.42f,y*.42f,.14f,PaintLift);
                Band(Paint("34404C"),x-j*.34f,y-j*.34f,.59f,.012f);
                Band(Paint("89909A"),x-j*.62f,y-j*.62f,.057f,.016f);
                if(index%6==3)
                {
                    var centre=Vector3.Lerp(p,q,.5f)-n*.34f;
                    Drain(centre,(q-p).normalized);
                }
                if((index+(j<0?0:5))%10==2) MarketLight(p,n);
                if(index%4==1)
                {
                    var point=Vector3.Lerp(p,q,.5f)-n*1.12f;
                    Solid("D7953C",point+Up*.029f,(q-p).normalized,.097f,.027f,.16f,Reflector);
                }
            }
        }

        void Drain(Vector3 point,Vector3 f)
        {
            var plate=point+Up*.023f;
            Solid("151B26",plate,f,.47f,.012f,1.13f);
            for(int k=-5;k<=5;k++)
                Solid("53606F",plate+f*(k*.097f)+Up*.01f,f,.4f,.01f,.031f);
        }

        void MarketLight(Vector3 p,Vector3 n)
        {
            var root=p+n*.64f;
            Solid("1B2639",root+Up*.59f,n,.36f,.95f,.4f);
            Solid("667182",root+Up*4.14f,n,.135f,8,.135f);
            Beam(root+Up*7.15f,root+Up*8.17f-n*1.4f,.065f,Steel);
            Solid(Steel,root+Up*8.16f-n*1.65f,n,.13f,.14f,3.43f);
            Solid("21293D",root+Up*8.15f-n*3.1f,n,.64f,.2f,1.75f);
            Solid(CityLamps.Neutral,root+Up*8.03f-n*3.1f,n,.52f,.07f,1.55f,LampHead);
            Lamps.Street(root+Up*7.9f-n*3.1f,p.y,CityLamps.Neutral,88,40);
            Solid("E3BB75",root+Up*.95f,n,.37f,.083f,.41f);
        }

        // Rail panels share the collision mesh. The shader cuts the spaces
        // between the vertical bars without generating thousands of boxes.
        void Verge(Surface rail,Vector3 p,Vector3 q,Vector3 n,Vector3 m,float depth)
        {
            rail.Panel(p,q,1.04f);
            var a=p+Up*.17f;var b=q+Up*.17f;
            Paint("68727E",18).Quad(a,b,b+m*depth,a+n*depth,true);
            Paint("9A9D9E").Quad(a+Up*.004f,b+Up*.004f,b+m*.29f+Up*.004f,a+n*.29f+Up*.004f,true);
            if(depth<2) return;
            Paint("B68A45",18).Quad(a+n*1.06f+Up*.009f,b+m*1.06f+Up*.009f,
                b+m*1.42f+Up*.009f,a+n*1.42f+Up*.009f,true);
        }
    }
}
