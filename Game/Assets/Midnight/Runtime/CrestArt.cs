using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Paintings on the four junctions of North Crest: a maple leaf, rings on water, the phases
    // of the moon and a folded paper crane. They are paint only and change nothing for a car.
    internal sealed partial class QuayStreets
    {
        // This paint drinks daylight and gives it back at night.
        const int Glowing=31;

        void CrestArt(char node,Vector3 centre,List<Vector3> exits)
        {
            // The picture stands upright for a driver who comes from this junction.
            var from=CityRoads.Node(node=='6'?'5':node=='7'?'6':node=='8'?'6':'8')-centre;
            from.y=0;
            Vector3 up=node=='8'?MoonWay:-from.normalized,right=Vector3.Cross(Up,up);
            Vector3 P(float x,float y,float h=.031f)=>centre+right*x+up*y+Up*h;
            void Tri(string tone,Vector2 a,Vector2 b,Vector2 c,float gap=.16f,float h=.031f)
            {
                // Each piece stops a hand short of its neighbours, so the road shows between them.
                var mid=(a+b+c)/3;
                Vector2 In(Vector2 v)=>v+(mid-v).normalized*Mathf.Min(gap*2,(mid-v).magnitude*.5f);
                Vector2 p=In(a),q=In(b),r=In(c);
                Paint(tone,Glowing).Quad(P(p.x,p.y,h),P(q.x,q.y,h),P(r.x,r.y,h),P(r.x,r.y,h),true);
            }
            void Arc(string tone,float x,float y,float r,float wide,float a,float b,float h=.031f)
            {
                int cuts=Mathf.Max(2,Mathf.CeilToInt((b-a)*Mathf.Deg2Rad*r/1.3f));
                for(int i=0;i<cuts;i++)
                {
                    float g=Mathf.Lerp(a,b,i/(float)cuts)*Mathf.Deg2Rad,k=Mathf.Lerp(a,b,(i+1)/(float)cuts)*Mathf.Deg2Rad,n=r-wide*.5f,o=r+wide*.5f;
                    Paint(tone,Glowing).Quad(P(x+Mathf.Sin(g)*n,y+Mathf.Cos(g)*n,h),P(x+Mathf.Sin(g)*o,y+Mathf.Cos(g)*o,h),P(x+Mathf.Sin(k)*o,y+Mathf.Cos(k)*o,h),P(x+Mathf.Sin(k)*n,y+Mathf.Cos(k)*n,h),true);
                }
            }
            // A disc that is lit from "k" of its half width to the right edge. Minus one is a full moon.
            void Moon(string tone,float x,float y,float r,float k,bool flip)
            {
                const int rows=22;
                for(int i=0;i<rows;i++)
                {
                    float a=-Mathf.Cos(i*Mathf.PI/rows),b=-Mathf.Cos((i+1)*Mathf.PI/rows),wa=Mathf.Sqrt(Mathf.Max(0,1-a*a)),wb=Mathf.Sqrt(Mathf.Max(0,1-b*b)),s=flip?-r:r;
                    Paint(tone,Glowing).Quad(P(x+k*wa*s,y+a*r),P(x+k*wb*s,y+b*r),P(x+wb*s,y+b*r),P(x+wa*s,y+a*r),true);
                }
            }
            float ring=31;
            string glow="FFC27A";
            switch(node)
            {
                case '6':
                {
                    // Seven slender lobes, each with a light and a dark half.
                    foreach(var (turn,length) in new[]{(0f,20f),(37f,18.4f),(-37f,18.4f),(75f,14.8f),(-75f,14.8f),(118f,8.6f),(-118f,8.6f)})
                    {
                        float g=turn*Mathf.Deg2Rad;
                        Vector2 way=new Vector2(Mathf.Sin(g),Mathf.Cos(g)),side=new Vector2(way.y,-way.x),root=way*1.1f,tip=way*length;
                        for(int s=-1;s<=1;s+=2)
                        {
                            string tone=s>0?"D2451E":"E07A2A";
                            Vector2 wide=way*(length*.44f)+side*(s*length*.155f),near=way*(length*.18f)+side*(s*length*.095f);
                            Vector2 vein=side*(s*.20f);
                            Tri(tone,root+vein,near,wide,.02f);
                            Tri(tone,root+vein,wide,tip+vein*.4f,.02f);
                            // Two small teeth on the edge.
                            Vector2 one=Vector2.Lerp(wide,tip,.24f),two=Vector2.Lerp(wide,tip,.50f);
                            Tri(tone,one,one+way*(length*.13f)+side*(s*length*.045f),Vector2.Lerp(wide,tip,.42f),.02f);
                            Tri(tone,two,two+way*(length*.12f)+side*(s*length*.036f),Vector2.Lerp(wide,tip,.68f),.02f);
                        }
                    }
                    for(int i=0;i<9;i++)
                    {
                        float a=i/9f,b=(i+1)/9f;
                        Vector2 S(float t)=>new Vector2(2.6f*t*t,-1.2f-11.5f*t);
                        Vector2 p=S(a),q=S(b);
                        Paint("B5391B",Glowing).Quad(P(p.x-.28f,p.y),P(p.x+.28f,p.y),P(q.x+.28f,q.y),P(q.x-.28f,q.y),true);
                    }
                    Arc("E8C79A",0,0,25,.34f,0,360);
                    break;
                }
                case '7':
                    // Two drops have fallen into still water.
                    foreach(var (r,wide,tone) in new[]{(2.2f,1.3f,"DDEBF0"),(6.5f,1.1f,"BFDCE6"),(11.5f,.9f,"9CC6D6"),(17f,.7f,"7FB0C6"),(23f,.5f,"6A9DB8")})
                        for(int i=0;i<4;i++) Arc(tone,-3,-2,r,wide,i*90+r*7,i*90+r*7+90-Mathf.Min(38,46f/Mathf.Sqrt(r)));
                    foreach(var (r,wide,tone) in new[]{(1.1f,.8f,"F4E3B4"),(3.4f,.55f,"E9D39A"),(6.2f,.4f,"CDBB8C")})
                        for(int i=0;i<3;i++) Arc(tone,14.5f,13.5f,r,wide,i*120+r*11,i*120+r*11+94);
                    glow="BFE4FF";
                    break;
                case '8':
                    // A crescent in the middle and the eight phases around it.
                    Moon("F0E0B4",0,0,10.5f,.34f,true);
                    Arc("B9C4D4",0,0,10.5f,.22f,0,360);
                    for(int i=0;i<8;i++)
                    {
                        float g=i*Mathf.PI/4,x=Mathf.Sin(g)*21,y=Mathf.Cos(g)*21;
                        Arc("B9C4D4",x,y,3.1f,.18f,0,360);
                        if(i==0) continue;
                        Moon(i==4?"FFF1C9":"DDE3EA",x,y,2.8f,i<=4?.5f*(2-i):.5f*(i-6),i>4);
                    }
                    Arc("8FA0B8",0,0,26.5f,.24f,0,360);
                    glow="DCE6FF";
                    break;
                default:
                {
                    // A paper crane, one tone for every fold.
                    const float k=17;
                    Vector2 V(float x,float y)=>new Vector2(x,y-.12f)*k;
                    Tri("B9C2CC",V(-.30f,.06f),V(-.34f,.86f),V(.04f,.30f));
                    Tri("F1EEE4",V(-.30f,.02f),V(.16f,1.04f),V(.06f,.04f));
                    Tri("D3D7DB",V(.06f,.04f),V(.16f,1.04f),V(.34f,.08f));
                    Tri("E3E3DE",V(-.34f,0),V(.05f,0),V(.02f,-.42f));
                    Tri("BFC6CE",V(.05f,0),V(.36f,.04f),V(.02f,-.42f));
                    Tri("F1EEE4",V(-.36f,-.02f),V(-1.10f,.52f),V(-.10f,-.30f));
                    Tri("D3D7DB",V(.38f,.02f),V(.96f,.62f),V(.14f,-.30f));
                    Tri("D2451E",V(.90f,.62f),V(1.24f,.40f),V(.86f,.48f),.08f);
                    Arc("9FB2C6",0,0,25,.26f,14,346);
                    glow="FFD9B0";
                    break;
                }
            }
            // Small lights in the road follow a ring around the picture.
            for(int i=0;i<40;i++)
            {
                float g=i*Mathf.PI/20;
                var f=(right*Mathf.Sin(g)+up*Mathf.Cos(g)).normalized;
                Solid("2E3134",centre+f*ring+Up*.035f,f,.42f,.05f,.30f);
                Solid(glow,centre+f*ring+Up*.050f,f,.28f,.036f,.18f,LampHead);
                if(i%4==0) Lamps.Glow(centre+f*ring+Up*1.2f,glow,7,13);
            }
        }
    }
}
