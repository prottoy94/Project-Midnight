using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Each road gets readable destinations from both ends. Keep the centre of the
        // junction open so a driver can see the next sign before picking a branch.
        void DirectionSigns(Street e)
        {
            foreach(char start in e.Id)
            {
                if(start==MarketRoad.Node) continue;
                var centre=e.From(start,115);
                var f=(e.From(start,116)-centre).normalized;
                var side=Vector3.Cross(Up,f);
                string name=CityRoads.Name(e.Other(start)).ToUpperInvariant();
                string lit=DistrictColour(NightDistrict.Zone(e.Id));
                for(int j=-1;j<=1;j+=2)
                {
                    Solid(Steel,centre+side*j*15.2f+Up*4.8f,f,.45f,9.6f,.55f);
                    Solid(lit,centre+side*j*15.2f+Up*7.3f,f,.6f,1.25f,.65f,6);
                }
                Solid(Steel,centre+Up*9.6f,f,31,.51f,.66f);
                Sign(name,centre+Up*9.7f-f*.55f,-f,Mathf.Min(.42f,26f/(name.Length*6+2)),lit);
            }
        }

        static string DistrictColour(int zone)
        {
            switch(zone)
            {
                case 1:case 6:return "FF8566";
                case 0:case 5:case 7:return Honey;
                case 2:case 4:case 8:return "64D5FF";
                default:return Mint;
            }
        }

        static bool SafeVerge(Street e,Vector3 p,float radius)
        {
            foreach(var road in CityRoads.Links)
            {
                if(road==e || road.Line.Extent.SqrDistance(p)>radius*radius) continue;
                road.Line.Nearest(p,out float sq);
                if(sq<radius*radius) return false;
            }
            return true;
        }

        void OuterDistrict(Street e,int zone)
        {
            var l=e.Line;
            string lamp=DistrictColour(zone);
            bool span=zone==8 || e.Id=="LX" || e.Id=="SV";
            for(int k=0;145+36*k<l.Length-130;k++)
            {
                float m=145+36*k;
                var p=l.At(m);
                var side=l.Side(m);
                var f=Vector3.Cross(side,Up);
                float baseDepth=p.y+28;
                if(span)
                {
                    if(k%3==0)
                    {
                        Solid(Steel,p-Up*(baseDepth*.5f+1),f,7,baseDepth,5);
                        Solid(Steel,p-Up*1.8f,f,27,3,4);
                    }
                    if(k%12==5)
                    {
                        // Twin inward-sloping pylons with a fan of lit stays.
                        foreach(int j in new[]{-1,1})
                        {
                            var foot=p+side*(17*j);
                            var top=foot+Up*48-side*5*j;
                            Beam(foot-Up*6,top,1.5f,Steel);
                            Solid(lamp,top,f,2.7f,1.8f,2.7f,6);
                            for(int wire=-3;wire<=3;wire++)
                            {
                                if(wire==0) continue;
                                Beam(top-Up*(3-Mathf.Abs(wire))*3,
                                    l.Lane(m+wire*26,15.6f*j),.16f,lamp);
                            }
                        }
                    }
                }
                for(int j=-1;j<=1;j+=2)
                {
                    var outwards=side*j;
                    var anchor=p+outwards*36;
                    int idx=(k*37+e.Id[0]+e.Id[1]+j*19)%83;
                    if(!SafeVerge(e,anchor,52) || CityLandscape.Reserved(anchor,44)) continue;
                    if(zone==7)
                    {
                        // A cut slope on the uphill side, a low parapet looking out.
                        if(j==1 && k%7<5) continue;
                        float h=j==1?1:6+idx%15;
                        Solid("1B2942",anchor+Up*((h-baseDepth)*.5f),f,31,h+baseDepth,41);
                        for(int tree=-1;tree<=1;tree++)
                        {
                            var root=anchor+Up*h+f*tree*10;
                            Cedar(root,f,6+(idx+tree+2)%4);
                        }
                        if(k%9==4) Sign("AKARI",anchor-outwards*16+Up*5,-outwards,.41f,Honey);
                    }
                    else if(zone==6)
                    {
                        float h=12+idx%20;
                        Solid(idx%2==0?"363048":"332A40",anchor+Up*((h-baseDepth)*.5f),f,28,h+baseDepth,33,1);
                        var front=anchor-outwards*14.3f;
                        for(int floor=4;floor<h;floor+=4)
                            Solid("372841",front+Up*floor,f,3,.55f,33);
                        Solid(idx%2==0?Honey:Coral,front+Up*4.2f,f,4,.4f,31,6);
                        for(int a=-2;a<=2;a++)
                        {
                            var door=front+f*(6*a);
                            Solid("9A6354",door+Up*1.83f,f,.75f,3.6f,5.4f,7);
                            Solid(a%2==0?Coral:Honey,door+Up*3.4f-outwards*2,f,.84f,1.1f,.84f,6);
                        }
                        Arcade(front,f,outwards,idx,true);
                        if(k%2==0) Sign(idx%3==0?"NOODLES":idx%3==1?"RECORDS":"MOTOR",front+Up*6-outwards*1.1f,-outwards,.36f,lamp);
                    }
                    else if(zone==8)
                    {
                        if(j<0 || k%5>2) continue;
                        float h=46+idx;
                        var block=anchor+outwards*19;
                        Solid("1B3258",block+Up*((h-baseDepth)*.5f),f,26,h+baseDepth,30,19);
                        Solid(lamp,block+Up*h,f,27,1,31,6);
                        Solid("1D294B",block+Up*(h+5),f,16,10,19);
                        Solid(Pink,block+Up*(h+13),f,.85f,6,.85f,6);
                    }
                    else if(!span)
                    {
                        var edge=p+outwards*15;
                        for(int n=-2;n<=2;n++)
                            Solid(n==0?Honey:Mint,edge+f*n*6+Up*1.2f,f,.5f,.36f,1.7f,6);
                        if(j==1 || k%4==3) continue;
                        if(k%14==4)
                        {
                            Solid("323F5A",anchor+Up*((38-baseDepth)*.5f),f,6,38+baseDepth,6);
                            Solid(Wall,anchor+Up*38,f,17,6,17);
                            Solid(Mint,anchor+Up*39,f,17.4f,2,17.4f,6);
                            Solid(Coral,anchor+Up*46,f,.44f,11,.44f,6);
                        }
                        else
                        {
                            Solid("303A59",anchor+Up*((10-baseDepth)*.5f),f,30,10+baseDepth,33);
                            Solid("4D6182",anchor-outwards*15+Up*4,f,.85f,8,29,16);
                            for(int rib=-2;rib<3;rib++)
                            {
                                var apex=anchor+Up*15+f*rib*8;
                                var left=anchor-outwards*16+Up*10+f*rib*8;
                                var right=left+outwards*32;
                                Beam(left,apex,.56f,Steel);
                                Beam(right,apex,.56f,Steel);
                                if(rib<2)
                                {
                                    Paint("394767").Quad(left,apex,apex+8*f,left+8*f,true);
                                    Paint("293751").Quad(apex,right,right+8*f,apex+8*f,true);
                                }
                            }
                            if(k%4==2) Sign("AIR CARGO",anchor-outwards*15.6f+Up*6,-outwards,.49f,Honey);
                            Solid(Mint,anchor-outwards*15+Up*9,f,2,.36f,31,6);
                        }
                    }
                }
            }
        }
    }
}
