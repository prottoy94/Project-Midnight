using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Akari Pass: wide mountain roads through tall cedar forest. Mossy walls hold the
    // uphill side and a steel guard rail follows the drop. On the way there are lay-bys
    // with vending machines, a shrine in the trees and a tea house with a car park.
    internal sealed partial class QuayStreets
    {
        // Places to stop, by part of the road. They always lie on the open side.
        static readonly (string road,float part)[] Rests={("JN",.60f),("NO",.29f),("NO",.63f),("OP",.46f),("PQ",.37f),("NA",.36f),("BZ",.60f),("ZO",.50f),("ZP",.46f),("PC",.44f)};
        // Red gates over the two roads that lead up to the shrine.
        static readonly (string road,float part)[] Torii={("NO",.80f),("ZO",.76f)};
        const float RestHalf=22.5f,RestEnd=24;

        // The trees and the walls change on the way.
        static Scenery PassScene(string id,float t)
        {
            switch(id)
            {
                case "JN":return t<.16f?Scenery.Wood:t<.46f?Scenery.Frame:t<.86f?Scenery.Forest:Scenery.Wood;
                case "NO":return t<.13f?Scenery.Wood:t<.42f?Scenery.Forest:t<.55f?Scenery.Frame:Scenery.Forest;
                case "OP":return t<.17f?Scenery.Forest:t<.66f?Scenery.Crest:Scenery.Forest;
                case "PQ":return t<.32f?Scenery.Forest:t<.52f?Scenery.Frame:t<.80f?Scenery.Autumn:Scenery.Wood;
                case "NA":return t<.28f?Scenery.Forest:t<.52f?Scenery.Autumn:t<.72f?Scenery.Forest:Scenery.Wood;
                case "BZ":return t<.40f?Scenery.Wood:Scenery.Autumn;
                case "ZO":return t<.22f?Scenery.Autumn:Scenery.Forest;
                case "ZP":return t<.18f?Scenery.Autumn:t<.55f?Scenery.Forest:t<.76f?Scenery.Frame:Scenery.Crest;
                default:return t<.26f?Scenery.Crest:t<.58f?Scenery.Forest:Scenery.Wood;
            }
        }

        // Metres of each lay-by on this road, and its side.
        List<(float at,int side)> RestStops(HillProfile hill)
        {
            var list=new List<(float,int)>();
            foreach(var (id,part) in Rests)
            {
                if(id!=hill.Road.Id) continue;
                int side=CityLandscape.Climb(id)>0?-1:1;
                float at=hill.Length*part;
                bool clear=true;
                for(float m=at-RestHalf;m<=at+RestHalf;m+=7)
                {
                    int i=Mathf.Clamp(Mathf.RoundToInt((m-98)/(hill.Length-196)*hill.Count),0,hill.Count);
                    clear&=!hill.Walled[side<0?0:1][i] && NearestRoad(hill.Line.Lane(m,side*RestEnd),out _,out _)>RestEnd-3;
                }
                if(clear) list.Add((at,side));
            }
            return list;
        }

        void PassRoad(Street e,Transform parent)
        {
            var l=e.Line;
            var hill=new HillProfile(e,land);
            var rests=RestStops(hill);
            var road=new Surface();var walls=new Surface();var barrier=new Surface();var pipe=new Surface();var steel=new Surface();
            var bank=Paint("223049",17);
            var paving=Paint("40444A",18);
            int count=hill.Count;
            for(int i=0;i<count;i++)
            {
                float a=hill.At(i),b=hill.At(i+1);
                Stripe(road,l,a,b,0,28,0);
                road.LaneUV(a,b);
                var f=l.Forward(a);
                float bend=hill.Bend(a);
                var kind=Along(e,a);
                // Two solid lines through a bend, one broken line on the straights.
                if(Mathf.Abs(bend)>1/240f) for(int j=-1;j<=1;j+=2) Stripe(Paint(RoadGold,Lining),l,a,b,j*.17f,.13f,.042f);
                else if(i%3==0) Stripe(Paint(RoadWhite,Lining),l,a,b,0,.17f,.042f);
                for(int s=0;s<2;s++)
                {
                    int j=s*2-1;
                    Vector3 p=l.Lane(a,14*j),q=l.Lane(b,14*j),outA=l.Side(a)*j,outB=l.Side(b)*j;
                    Stripe(Paint(RoadWhite,Lining),l,a,b,12.95f*j,.15f,.034f);
                    bool wall=hill.Walled[s][i] && hill.Walled[s][i+1];
                    float ya=hill.Height[s][i],yb=hill.Height[s][i+1];
                    bool concrete=kind==Scenery.Frame;
                    bool rest=rests.Exists(r=>r.side==j && Mathf.Abs((a+b)*.5f-r.at)<RestHalf);
                    if(i==0 || i==count-1)
                    {
                        // Seal the shoulder where the round junction joins the rail.
                        var seal=i==0?p:q;
                        var end=seal+(i==0?outA:outB)*6;
                        walls.Quad(seal,end,end+Up*1.12f,seal+Up*1.12f,true);
                        walls.Coat(0x7E806C,Rubble);
                    }
                    if(wall)
                    {
                        walls.Quad(p,q,q+Up*yb,p+Up*ya,true);
                        walls.Coat(concrete?0x8E8D86:0x767A64,concrete?MarketBuilder.Cement:Rubble);
                        if(!concrete) walls.Course(p,q,a,b);
                        Vector3 ca=p+Up*ya,cb=q+Up*yb,na=ca+outA*.45f,nb=cb+outB*.45f;
                        walls.Quad(ca,cb,nb,na,true);
                        walls.Coat(concrete?0xA2A199:0x7F876A,concrete?MarketBuilder.Cement:Rubble);
                        // A drain runs along the foot of the wall.
                        Stripe(Paint("2B2F34",Lining),l,a,b,13.72f*j,.44f,.030f);
                        var fa=l.Lane(a,BankEnd*j);fa.y=land.Elevation(fa)-.12f;
                        var fb=l.Lane(b,BankEnd*j);fb.y=land.Elevation(fb)-.12f;
                        bank.Quad(na,nb,fb,fa,true);
                        if(concrete) Lattice(steel,na,nb,fa,fb,f,i);
                        foreach(bool first in new[]{true,false})
                        {
                            if(hill.Walled[s][first?Mathf.Max(0,i-1):Mathf.Min(count,i+2)]) continue;
                            var near=first?na:nb;var far=first?fa:fb;
                            var foot=near-Up*((first?ya:yb)+.8f);
                            bank.Quad(near,far,far-Up*.6f,foot,true);
                            walls.Quad(foot,near,first?ca:cb,(first?p:q)-Up*.8f,true);
                            walls.Coat(0x767A64,Rubble);
                        }
                    }
                    else
                    {
                        // The rail that shows is thinner than the one that stops the car.
                        barrier.Quad(p,q,q+Up*1.12f,p+Up*1.12f,true);
                        if(rest)
                        {
                            pipe.Panel(p,q,1.06f);
                            Vector3 pe=l.Lane(a,RestEnd*j)-Up*.04f,qe=l.Lane(b,RestEnd*j)-Up*.04f;
                            paving.Quad(p-Up*.02f,q-Up*.02f,qe,pe,true);
                            steel.Quad(pe,qe,qe-Up*8,pe-Up*8,true);
                            steel.Coat(0x767A64,Rubble);
                            pipe.Panel(pe-outA*.2f,qe-outB*.2f,1.06f);
                            foreach(bool first in new[]{true,false})
                            {
                                float next=first?a-1.5f:b+1.5f;
                                if(rests.Exists(r=>r.side==j && Mathf.Abs(next-r.at)<RestHalf)) continue;
                                Vector3 u=first?p:q,v=first?pe:qe;
                                steel.Quad(u,v,v-Up*8,u-Up*8,true);
                                steel.Coat(0x767A64,Rubble);
                                pipe.Panel(u,v,1.06f);
                            }
                        }
                        else
                        {
                            GuardRail(steel,p,q,outA,outB,f,i);
                            Vector3 ma=p+outA*6.4f-Up*.80f,mb=q+outB*6.4f-Up*.80f;
                            bank.Quad(p-Up*.03f,q-Up*.03f,mb,ma,true);
                            var fa=l.Lane(a,BankEnd*j);fa.y=land.Elevation(fa)-.12f;
                            var fb=l.Lane(b,BankEnd*j);fb.y=land.Elevation(fb)-.12f;
                            bank.Quad(ma,mb,fb,fa,true);
                        }
                    }
                    if(i%2==0) Solid(j<0?Honey:Coral,wall?p-outA*.08f+Up*.84f:p-outA*.03f+Up*.63f,f,.13f,.13f,.05f,Reflector);
                    // Boards on the outside of a bend point the way round.
                    if(Mathf.Abs(bend)>1/210f && i%4==0 && j==(bend>0?-1:1) && !rest)
                        for(int way=-1;way<=1;way+=2)
                        {
                            var n=(-f*way*.82f-outA*.57f).normalized;
                            Chevron(p+outA*(wall?.22f:.5f)+f*way*.09f+Up*((wall?ya:1.0f)+.62f),n,bend*way>0?1:-1);
                        }
                    if((i+s*8)%16!=4 || a<118 || b>l.Length-118) continue;
                    PassLamp(p+outA*(wall?.22f:.42f)+Up*(wall?ya:-.1f),-outA,f,p.y);
                }
            }
            var plain=Kit.Tint("FFFFFF",24);
            road.Build(parent,Kit.Tint(RoadColour(e),10+RoadFinish(e)),world,true);
            walls.Build(parent,plain,world,true);
            barrier.Barrier(parent,world);
            pipe.Build(parent,Kit.Tint("657384",Railing),world);
            steel.Build(parent,plain,world);
            DirectionSigns(e);
            Flush(parent,world);
            PlantPass(hill,rests,parent);
        }

        // A steel rail with two waves, on posts, with a coloured marker every twelve metres.
        void GuardRail(Surface steel,Vector3 p,Vector3 q,Vector3 outA,Vector3 outB,Vector3 f,int i)
        {
            for(int k=0;k<4;k++)
            {
                float y0=.46f+k*.086f,y1=y0+.086f,x0=k%2==0?.11f:.02f,x1=k%2==0?.02f:.11f;
                steel.Quad(p+outA*x0+Up*y0,p+outA*x1+Up*y1,q+outB*x1+Up*y1,q+outB*x0+Up*y0,true);
            }
            steel.Coat(0xC2C7C4,MarketBuilder.Alloy);
            if(i%2!=0) return;
            steel.Box(p+outA*.20f+Up*.36f,f,new Vector3(.12f,.98f,.12f));
            steel.Coat(0x9AA09E,MarketBuilder.Alloy);
            if(i%4!=0) return;
            Solid("E9E7DE",p+outA*.16f+Up*1.02f,f,.10f,.44f,.05f);
            Solid("FF8A2A",p+outA*.16f+Up*1.10f,f,.115f,.17f,.062f,Reflector);
        }

        // Concrete beams hold a steep cutting in squares.
        static void Lattice(Surface s,Vector3 na,Vector3 nb,Vector3 fa,Vector3 fb,Vector3 f,int i)
        {
            var lift=Up*.20f;
            for(int k=0;k<5;k++)
            {
                float t=.02f+k*.23f,u=t+.034f;
                Vector3 a=Vector3.Lerp(na,fa,t)+lift,b=Vector3.Lerp(nb,fb,t)+lift,c=Vector3.Lerp(nb,fb,u)+lift,d=Vector3.Lerp(na,fa,u)+lift;
                s.Quad(a,b,c,d,true);
                s.Quad(a-Up*.34f,b-Up*.34f,b,a,true);
            }
            var wide=f*.42f;
            s.Quad(na+lift*1.05f,na+wide+lift*1.05f,Vector3.Lerp(fa,na,.03f)+wide+lift*1.05f,Vector3.Lerp(fa,na,.03f)+lift*1.05f,true);
            s.Coat(i%7<3?0xA8A79E:0xA09F96,MarketBuilder.Cement);
        }

        // A dark post with a round enamel shade. The forest between two lamps stays dark.
        void PassLamp(Vector3 foot,Vector3 inward,Vector3 f,float ground)
        {
            var top=foot+Up*(6.9f-(foot.y-ground));
            float h=top.y-foot.y;
            Solid("33291F",foot+Up*(h*.5f),f,.17f,h,.17f);
            var head=top+inward*2.1f-Up*.30f;
            Beam(top-Up*.9f,top+inward*1.2f-Up*.06f,.06f,"33291F");
            Solid("33291F",top+inward*1.05f-Up*.04f,f,.09f,.09f,2.4f);
            Tier(head-Up*.02f,f,.50f,.12f,.26f,8,"2C3A35");
            Solid(CityLamps.Warm,head-Up*.13f,f,.36f,.22f,.36f,LampHead);
            Lamps.Street(head-Up*.28f,ground,CityLamps.Warm,122,47);
        }

        // ----- Trees -----

        void PlantPass(HillProfile hill,List<(float at,int side)> rests,Transform parent)
        {
            var finish=Kit.Tint("FFFFFF",24);
            var e=hill.Road;var l=hill.Line;
            var detail=new GameObject("Pass / small plants").transform;
            detail.SetParent(parent,false);
            fine.Add(detail.gameObject);
            var b=new MarketBuilder(Lamps);
            void Finish()
            {
                b.shell.Build(parent,finish,world,false,LargeLayer);
                b.trim.Build(detail,finish,world,false,SmallLayer);
                b.Renew();
            }
            var gates=new List<float>();
            foreach(var (id,part) in Torii) if(id==e.Id) gates.Add(l.Length*part);
            bool Spot(float m,int side,float off,out Vector3 p)
            {
                p=l.Lane(m,side*off);
                p.y=hill.Ground(m,side,off);
                if(CityLandscape.Reserved(p,3)) return false;
                foreach(var r in rests) if(r.side==side && Mathf.Abs(m-r.at)<RestHalf+4) return false;
                foreach(float g in gates) if(Mathf.Abs(m-g)<6) return false;
                foreach(char id in e.Id) if((CityRoads.Node(id)-p).sqrMagnitude<127*127) return false;
                return NearestRoad(p,out _,out _)>off-1.6f;
            }
            int step=0;
            float next=170;
            for(float m=112;m<hill.Length-112;m+=2.4f,step++)
            {
                if(m>next) { Finish();next+=62; }
                var kind=Along(e,m);
                for(int side=-1;side<=1;side+=2)
                {
                    int k=step*2+(side+1)/2;
                    var dice=new Dice(k*37+e.Id[0]*911+e.Id[1]*57);
                    var inward=l.Side(m)*-side;
                    bool uphill=hill.Walled[side<0?0:1][Mathf.Clamp(Mathf.RoundToInt((m-98)/(hill.Length-196)*hill.Count),0,hill.Count)];
                    float Off(float a,float c)=>14+dice.Between(a,c);
                    Vector3 p;
                    if(kind!=Scenery.Frame && Spot(m,side,Off(1.3f,4.6f),out p))
                        b.Shrub(p,dice.Between(.30f,.80f),k,kind==Scenery.Autumn && k%4==0?0x8A5226:k%3==1?0x3A5230:0x30472A);
                    switch(kind)
                    {
                        case Scenery.Forest:
                            if(step%3==(side>0?0:1) && Spot(m,side,Off(3.2f,6.4f),out p)) b.Sugi(p,dice.Between(22,31),dice.Between(2.3f,3.1f),k,2);
                            if(step%2==0 && Spot(m,side,Off(7.4f,15),out p)) b.Sugi(p,dice.Between(20,30),dice.Between(2.3f,3.2f),k+5,1);
                            if(e.Id=="ZO" && m>l.Length*.77f && step%9==(side>0?0:4) && Spot(m,side,15.9f,out p)) { b.StoneLantern(p,inward,1.05f);Lamps.Glow(p+Up*1.8f+inward*.4f,"FFB866",13,16); }
                            break;
                        case Scenery.Wood:
                            if(step%4==(side>0?0:2) && Spot(m,side,Off(3.4f,6),out p)) b.Grove(p,dice.Between(1.35f,1.85f),k,k%3==0?0x6A7E3E:k%3==1?0x4B6A38:0x587238);
                            if(step%4==(side>0?2:0) && Spot(m,side,Off(8,15),out p)) b.Grove(p,dice.Between(1.5f,2),k+3,k%2==0?0x4A6636:0x5B7440,true);
                            if(step%6==1 && Spot(m,side,Off(9,15),out p)) b.Sugi(p,dice.Between(17,25),dice.Between(2.4f,3.2f),k,1);
                            break;
                        case Scenery.Autumn:
                            if(step%5==(side>0?0:2) && Spot(m,side,Off(2.8f,5),out p)) b.Grove(p,dice.Between(1.25f,1.7f),k,k%5==0?0xE0A02E:k%5<3?0xC23A1E:0xD5621F);
                            if(step%5==(side>0?3:0) && Spot(m,side,Off(7.5f,14),out p)) b.Grove(p,dice.Between(1.5f,1.9f),k+3,k%3==0?0xB5461F:0xD07A28,true);
                            if(step%5==4 && Spot(m,side,Off(9,15),out p)) b.Sugi(p,dice.Between(18,26),dice.Between(2.4f,3.1f),k,1);
                            break;
                        case Scenery.Crest:
                            if(Spot(m,side,Off(1.2f,5.6f),out p)) b.Grass(p,k);
                            if(step%2==1 && Spot(m,side,Off(4,9),out p)) b.Grass(p,k+3);
                            if((uphill?step%7:step%19)==2 && Spot(m,side,Off(6,13),out p)) b.Pine(p,dice.Between(7,11),inward,k);
                            break;
                        case Scenery.Frame:
                            if(uphill) { if(step%5==1 && Spot(m,side,Off(4,14),out p)) b.Shrub(p,dice.Between(.4f,.9f),k,0x54663A); }
                            else
                            {
                                if(step%2==0 && Spot(m,side,Off(1.3f,5),out p)) b.Shrub(p,dice.Between(.35f,.8f),k,0x3A5230);
                                if(step%4==1 && Spot(m,side,Off(6,14),out p)) b.Sugi(p-Up*2,dice.Between(12,18),dice.Between(2.2f,2.9f),k,1);
                            }
                            break;
                    }
                }
            }
            Finish();
            foreach(float g in gates) { b.RoadTorii(l.At(g),l.Forward(g));Finish(); }
            int number=0;
            foreach(var (at,side) in rests)
            {
                // Each piece stands on the slope of the road.
                b.RestStop(m=>l.Lane(at+m,side*17.5f),l.Side(at)*-side,e.Id[0]+e.Id[1]*3+number++);
                Finish();
            }
            // An orange mirror on the outside of every bend.
            for(int i=40;i<hill.Count-40;i++)
            {
                if(Mathf.Abs(hill.Bend(hill.At(i)))<1/190f) continue;
                int last=i;
                while(last<hill.Count && Mathf.Abs(hill.Bend(hill.At(last)))>1/230f) last++;
                float middle=hill.At((i+last)/2);
                int outside=hill.Bend(middle)>0?-1:1,s=outside<0?0:1,n=Mathf.Clamp((i+last)/2,0,hill.Count);
                bool wall=hill.Walled[s][n];
                if(!rests.Exists(r=>r.side==outside && Mathf.Abs(middle-r.at)<RestHalf+3))
                    b.CurveMirror(l.Lane(middle+1.7f,outside*(wall?14.24f:14.7f))+Up*(wall?hill.Height[s][n]:0),l.Side(middle)*-outside,l.Forward(middle));
                i=last+6;
            }
            Finish();
        }

        // The slopes of the passes beyond the trees at the road. One mesh for each
        // square of 224 m, so that most of the forest is out of the picture.
        HashSet<(int,int)> wooded;
        void Woods(int x,int z,int span)
        {
            const int block=8;
            const float reach=205,range=820;
            if(wooded==null)
            {
                wooded=new HashSet<(int,int)>();
                var origin=land.Vertex(0,0);
                foreach(var e in CityRoads.Links)
                {
                    if(NightDistrict.Zone(e.Id)!=NightDistrict.Pass) continue;
                    for(float m=0;m<=e.Line.Length;m+=48)
                    {
                        var at=e.Line.At(m);
                        int cx=Mathf.FloorToInt((at.x-origin.x)/CityLandscape.Step),cz=Mathf.FloorToInt((at.z-origin.z)/CityLandscape.Step);
                        const int cells=(int)(range/CityLandscape.Step);
                        for(int i=-cells;i<=cells;i++) for(int j=-cells;j<=cells;j++) wooded.Add((cx+i,cz+j));
                    }
                }
            }
            var finish=Kit.Tint("FFFFFF",24);
            var b=new MarketBuilder(Lamps);
            for(int bx=x;bx<x+span;bx+=block)
                for(int bz=z;bz<z+span;bz+=block)
                {
                    for(int i=bx;i<bx+block;i++)
                        for(int j=bz;j<bz+block;j++)
                        {
                            if(!wooded.Contains((i,j))) continue;
                            // Far from every road one look at the middle of the square is enough.
                            var middle=land.Vertex(i,j)+new Vector3(.5f,0,.5f)*CityLandscape.Step;
                            float about=NearestRoad(middle,out var nearby,out _);
                            if(about>range) continue;
                            for(int k=0;k<9;k++)
                            {
                                var dice=new Dice(i*1637+j*53+k*11);
                                var p=land.Vertex(i,j)+new Vector3((k%3+dice.Next())*9.33f,0,(k/3+dice.Next())*9.33f);
                                p.y=land.Elevation(p);
                                if(p.y<26 || CityLandscape.Lakeside(p) || Bare(p)) continue;
                                float m=0;
                                var road=nearby;
                                float gap=about>reach+25?about:NearestRoad(p,out road,out m);
                                if(gap>(NightDistrict.Zone(road.Id)==NightDistrict.Pass?reach:150))
                                {
                                    // The mountains behind: few, broad trees that only show as a dark edge.
                                    if(k%2==1 || gap>range || p.z<1420 || CityLandscape.Reserved(p,6) || !dice.Chance(gap<420?.80f:.62f)) continue;
                                    float high=dice.Between(15,26);
                                    if(!Hides(p,high)) b.Sugi(p-Up*.5f,high,dice.Between(4.6f,7.2f),k+i+j,gap<330?-1:-2);
                                    continue;
                                }
                                if(gap<30.5f || NightDistrict.Zone(road.Id)!=NightDistrict.Pass || CityLandscape.Reserved(p,6)) continue;
                                if(!dice.Chance(gap<66?.94f:gap<120?.62f:.40f)) continue;
                                bool clear=true;
                                foreach(char id in road.Id) clear&=(CityRoads.Node(id)-p).sqrMagnitude>128*128;
                                if(!clear) continue;
                                var kind=Along(road,m);
                                float tall=dice.Between(17,28);
                                bool open=kind==Scenery.Crest || kind==Scenery.Frame;
                                if((open && p.y+tall>road.Line.At(m).y+2 && p.y<road.Line.At(m).y) || Hides(p,tall)) continue;
                                if(kind==Scenery.Crest && dice.Chance(.55f)) continue;
                                if(gap<76 && (kind==Scenery.Wood || kind==Scenery.Autumn) && dice.Chance(.62f))
                                {
                                    if(dice.Chance(.42f)) b.Grove(p,dice.Between(1.6f,2.2f),k+i,kind==Scenery.Wood?(k%2==0?0x4A6636:0x5B7440):k%3==0?0xCF7F2A:k%3==1?0xB23A1C:0xC9551F,true);
                                }
                                else b.Sugi(p-Up*.3f,tall,dice.Between(2.8f,3.9f)*(gap<120?1:1.5f),k+i+j,gap<74?0:-1);
                            }
                        }
                    b.shell.Build(streets,finish,world,false,LargeLayer);
                    b.Renew();
                }
        }

        // True for a tree that would stand in the view from a lookout.
        static bool Hides(Vector3 p,float tall)
        {
            foreach(char node in "OPC56789")
            {
                var c=CityRoads.Node(node);
                float dx=p.x-c.x,dz=p.z-c.z;
                if(dx*dx+dz*dz<420*420 && p.y+tall>c.y-2 && Overlook(node,Mathf.Repeat(Mathf.Atan2(dx,dz)*Mathf.Rad2Deg,360))) return true;
            }
            return false;
        }

        // ----- Junctions -----

        const string PassNodes="NOPZ";
        // Where the ring wall of a junction gives way to a rail that shows what lies behind.
        static bool SeeThrough(char node,float degrees)=>Overlook(node,degrees) || node==CityLandscape.TeaYard.Node && CityLandscape.TeaYard.Faces(degrees) ||
            node==CityLandscape.ShrineYard.Node && CityLandscape.ShrineYard.Faces(degrees);

        // A gravel verge, lamps and forest around the four junctions in the mountains.
        void PassRim(char node,Vector3 centre,List<Vector3> exits)
        {
            var b=new MarketBuilder(Lamps);
            var gravel=Paint("4A443C",18);
            var bank=Paint("223049",17);
            for(int i=0;i<72;i++)
            {
                Vector3 a=Quaternion.Euler(0,i*5,0)*Vector3.forward,c=Quaternion.Euler(0,i*5+5,0)*Vector3.forward,f=(a+c).normalized;
                float turn=i*5+2.5f;
                if(exits.Exists(v=>Vector3.Dot(v,f)>.965f)) continue;
                if(Overlook(node,turn)) { ViewDeck(centre,a,c,i);continue; }
                if(SeeThrough(node,turn)) continue;
                Vector3 p=centre+a*99.9f-Up*.05f,q=centre+c*99.9f-Up*.05f,s=centre+a*108-Up*.3f,t=centre+c*108-Up*.3f;
                gravel.Quad(p,s,t,q,true);
                Vector3 u=centre+a*127,w=centre+c*127;
                u.y=land.Elevation(u)-.1f;w.y=land.Elevation(w)-.1f;
                bank.Quad(s,u,w,t,true);
                float Ground(float r) { var at=centre+f*r;return Mathf.Max(land.Elevation(at),Mathf.Lerp(centre.y-.3f,Mathf.Min(centre.y+30,(u.y+w.y)*.5f),(r-108)/19)); }
                var pivot=centre+f*106;
                if(i%3==1)
                {
                    Solid("33291F",pivot+Up*4.5f,f,.22f,9,.22f);
                    Solid("33291F",pivot+Up*9.1f-f*.7f,f,.13f,.12f,1.9f);
                    Solid(NodeLamp(node),pivot+Up*9-f*1.7f,f,1.2f,.12f,.56f,LampHead);
                    Lamps.Street(pivot+Up*8.8f-f*1.9f,centre.y,NodeLamp(node),330,96);
                }
                else if(i%6==(node=='O'?3:0))
                {
                    var at=centre+f*102.6f-Up*.1f;
                    b.StoneLantern(at,-f,1.35f);
                    Lamps.Glow(at+Up*2.4f-f*.4f,"FFB866",15,18);
                }
                for(int k=0;k<4;k++)
                {
                    var dice=new Dice(node*97+i*13+k*5);
                    float r=k==0?dice.Between(105,109):dice.Between(110,126);
                    var way=Quaternion.Euler(0,turn+dice.Between(-2.4f,2.4f),0)*Vector3.forward;
                    var at=centre+way*r;
                    at.y=r<108?centre.y-.25f:Ground(r);
                    if(CityLandscape.Reserved(at,4)) continue;
                    if(k==0) { b.Shrub(centre+way*103+Up*-.1f,dice.Between(.5f,.95f),i,0x3A5230);if(i%3==1) continue; }
                    if(node=='P') { if(k<2) b.Pine(at,dice.Between(7,12),-f,i*4+k); }
                    else if(node=='Z' && k==0) b.Grove(at,dice.Between(1.4f,1.9f),i,i%4==0?0xE0A02E:i%4==1?0xC23A1E:0xD5621F);
                    else if(node=='N' && k==0 && i%2==0) b.Grove(at,dice.Between(1.5f,1.9f),i,0x587238);
                    else b.Sugi(at,dice.Between(20,30),dice.Between(2.4f,3.2f),i*4+k,k==0?2:1);
                }
                if(i%12==11) { b.shell.Build(streets,Kit.Tint("FFFFFF",24),world,false,LargeLayer);b.trim.Build(streets,Kit.Tint("FFFFFF",24),world,false,SmallLayer);b.Renew(); }
            }
            b.shell.Build(streets,Kit.Tint("FFFFFF",24),world,false,LargeLayer);
            b.trim.Build(streets,Kit.Tint("FFFFFF",24),world,false,SmallLayer);
        }

        // The tea house with its car park, and the shrine in the forest.
        void PassYards()
        {
            var finish=Kit.Tint("FFFFFF",24);
            var b=new MarketBuilder(Lamps);
            void Finish() { b.shell.Build(streets,finish,world,false,LargeLayer);b.trim.Build(streets,finish,world,false,SmallLayer);b.Renew(); }
            foreach(var yard in new[]{CityLandscape.TeaYard,CityLandscape.ShrineYard})
            {
                bool tea=yard.Node=='Z';
                var c=CityRoads.Node(yard.Node);
                float to=yard.Far-3,low=.24f;
                var paving=Paint(tea?"3C4148":"57534A",18);
                var stone=new Surface();
                int parts=Mathf.CeilToInt(yard.Half/2);
                Vector3 At(float degrees,float r)=>c+Quaternion.Euler(0,yard.Bearing+degrees,0)*Vector3.forward*r;
                for(int i=-parts;i<parts;i++)
                {
                    float u=yard.Half*i/parts,v=yard.Half*(i+1)/parts;
                    Vector3 a=At(u,99.9f)-Up*.05f,d=At(v,99.9f)-Up*.05f,m=At(u,104)-Up*low,n=At(v,104)-Up*low,s=At(u,to)-Up*low,t=At(v,to)-Up*low;
                    paving.Quad(a,m,n,d,true);
                    paving.Quad(m,s,t,n,true);
                    stone.Quad(s,t,t-Up*3,s-Up*3,true);
                    stone.Coat(0x767A64,Rubble);
                    if(tea) Paint("657384",Railing).Panel(s-Up*.02f,t-Up*.02f,1.06f);
                }
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 a=At(s*yard.Half,99.9f)-Up*.05f,d=At(s*yard.Half,to)-Up*low;
                    stone.Quad(a,d,d-Up*3,a-Up*3,true);
                    stone.Coat(0x767A64,Rubble);
                }
                stone.Build(streets,finish,world);
                var front=c+yard.Way*100.5f-Up*low;
                if(tea) b.TeaHouse(front,-yard.Way,Finish); else b.ForestShrine(front,-yard.Way);
                Finish();
            }
            Flush(streets,world);
        }

        sealed partial class MarketBuilder
        {
            // A Japanese cedar: a tall bare trunk and a narrow crown. Detail 2 stands at
            // the road, 1 behind it, 0 on the slope and -1 and -2 far up the mountain.
            public void Sugi(Vector3 root,float height,float spread,int k,int detail)
            {
                int sides=detail==2?7:detail==1?6:detail==0?5:detail==-1?4:3,tiers=detail==2?7:detail==1?5:detail==0?3:detail==-1?2:1;
                float low=height*(detail>0?.19f+.025f*(k%5):detail==0?.15f:.06f),girth=.13f+height*.0095f;
                if(detail==2)
                {
                    shell.Limb(root-Up*.5f,root+Up*.7f,girth*1.7f,girth*1.12f,6,0x5C4A3D,Bark,0);
                    shell.Limb(root+Up*.7f,root+Up*(height*.80f),girth*1.12f,girth*.34f,6,0x5C4A3D,Bark,1.2f);
                }
                else if(detail==1) shell.Limb(root-Up*.8f,root+Up*(height*.76f),girth*1.15f,girth*.36f,4,0x54443A,Bark,0);
                else if(detail==0) shell.Limb(root-Up*.8f,root+Up*(height*.5f),girth*1.1f,girth*.7f,3,0x4C3E35,Bark,0);
                int rgb=k%4==0?0x3A5230:k%4==1?0x2E4A30:k%4==2?0x33502C:0x44562F;
                for(int t=0;t<tiers;t++)
                {
                    float at=t/(float)tiers;
                    float y=low+(height-low)*at,r=spread*(1-.80f*at)*Mathf.Lerp(.72f,1,Mathf.Min(1,at*4)),tall=(height-low)/tiers*1.7f;
                    // Every layer leans a little its own way.
                    var lean=Flat(k*1.3f+t*2.1f)*(r*.13f);
                    var tip=root+Up*Mathf.Min(height,y+tall);
                    var under=root+lean+Up*(y+r*.42f);
                    float turn=k+t*.7f;
                    if(detail==2 && t<5) CedarTips(root+lean+Up*y,r,turn,rgb,k*23+t);
                    Vector3 Rim(int i)
                    {
                        float g=turn+i*Mathf.PI*2/sides;
                        float reach=r*(.88f+.18f*Mathf.Sin(i*2.4f+turn*3));
                        return root+lean+new Vector3(Mathf.Cos(g)*reach,y-(i%2==0?.26f:0)*r,Mathf.Sin(g)*reach);
                    }
                    for(int i=0;i<sides;i++)
                    {
                        float g=turn+i*Mathf.PI*2/sides,h=turn+(i+1)*Mathf.PI*2/sides;
                        Vector3 a=Rim(i),b=Rim(i+1);
                        shell.Quad(a,tip,tip,b);
                        shell.Crown(rgb,Needles,new Vector2(g,-.1f),new Vector2(h,.75f));
                        if(detail<1) continue;
                        shell.Quad(b,under,under,a);
                        shell.Crown(rgb,Needles,new Vector2(h,-1.1f),new Vector2(g,-.75f));
                    }
                }
            }

            // A red pine on the windy crest: a leaning trunk with flat pads of needles.
            public void Pine(Vector3 root,float height,Vector3 wind,int k)
            {
                var dice=new Dice(k*61+7);
                var lean=(wind*dice.Between(.4f,1)+Flat(k*2.3f)*.4f).normalized;
                Vector3 a=root-Up*.3f,b=root+Up*(height*.42f)+lean*(height*.10f),c=root+Up*(height*.74f)+lean*(height*.05f),d=root+Up*height+lean*(height*.16f);
                float girth=.10f+height*.017f;
                shell.Limb(a,b,girth*1.4f,girth,5,0x8A5540,Bark,0);
                shell.Limb(b,c,girth,girth*.7f,5,0x94593F,Bark,height*.4f);
                shell.Limb(c,d,girth*.7f,girth*.2f,4,0x94593F,Bark,height*.7f);
                int pads=6+k%3;
                var greens=new[]{0x3C5634,0x46603A,0x334C30};
                for(int i=0;i<pads;i++)
                {
                    float t=i/(pads-1f);
                    var from=t<.5f?Vector3.Lerp(b,c,t*2):Vector3.Lerp(c,d,t*2-1);
                    var way=Flat(i*2.39996f+k);
                    var end=from+way*(height*Mathf.Lerp(.30f,.06f,t)*dice.Between(.8f,1.2f))+lean*(height*.07f)+Up*(height*.03f);
                    shell.Limb(from,end,girth*.35f,girth*.12f,3,0x7E5140,Bark,i);
                    float half=Mathf.Lerp(1.25f,.75f,t)*dice.Between(.85f,1.15f);
                    for(int j=0;j<5;j++)
                    {
                        var at=end+Flat(j*1.2566f+i)*(half*.55f)+Up*dice.Between(-.08f,.22f);
                        var up=(Flat(j*1.2566f+i)*.95f+Up*dice.Between(.25f,.6f)).normalized;
                        shell.Spray(at,Vector3.Cross(up,Flat(j*1.2566f+i+1.3f)).normalized*(half*.62f),up*(half*.55f),end-Up*.8f,Up*.9f,Shade(greens[(i+j)%3],dice.Between(.86f,1.1f)),Sprig,LeafSheet.Fine);
                    }
                }
            }

            // ----- Roadside -----

            // Two posts, a tie beam and a cap that lifts at both ends.
            void Gateway(float z,float w,float h,float t,string plaque,float foot=-.4f)
            {
                const int red=0xC2391F;
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*w*.5f;
                    shell.Limb(At(x*1.05f,foot,z),At(x*.97f,h*.93f,z),t*.56f,t*.48f,t>.5f?10:6,red,Timber,0);
                    Box(0x26282A,Cement,x*1.045f,t*.55f,z,t*1.5f,t*1.3f,t*1.5f);
                }
                Box(red,Timber,0,h*.76f,z,w*1.22f,t*.80f,t*.46f);
                for(int s=-1;s<=1;s+=2) Box(0x9E2C18,Timber,s*w*.445f,h*.76f,z,t*.36f,t*1.0f,t*.62f);
                const int cuts=8;
                for(int i=0;i<cuts;i++)
                {
                    float a=2f*i/cuts-1,b=2f*(i+1)/cuts-1;
                    Vector3 P(float u,float y,float d)=>At(u*w*.72f,h*.93f+y+h*.075f*Mathf.Pow(Mathf.Abs(u),2.6f),z+d);
                    void Strip(float y0,float y1,float d,int rgb)
                    {
                        shell.Quad(P(a,y0,d),P(a,y1,d),P(b,y1,d),P(b,y0,d),true);
                        shell.Quad(P(a,y0,-d),P(a,y1,-d),P(b,y1,-d),P(b,y0,-d),true);
                        shell.Quad(P(a,y1,d),P(a,y1,-d),P(b,y1,-d),P(b,y1,d),true);
                        shell.Quad(P(a,y0,d),P(a,y0,-d),P(b,y0,-d),P(b,y0,d),true);
                        shell.Coat(rgb,Timber);
                    }
                    Strip(0,t*.80f,t*.36f,red);
                    Strip(t*.80f,t*1.25f,t*.56f,0x23262A);
                }
                if(plaque==null) return;
                Box(red,Timber,0,h*.855f,z,t*.5f,h*.13f,t*.34f);
                Board(At(0,h*.86f,z+t*.42f),lot.Face,t*1.35f,h*.135f,t*.14f,plaque,Enamel41,0x26282A,true,false,0xE8B24A);
            }

            // A gate over the whole road. Its beam stays far above every car and sign.
            public void RoadTorii(Vector3 road,Vector3 forward)
            {
                foreach(int s in new[]{1,-1})
                {
                    lot=new MarketLot(road,forward*s,0,0,0,7,"",0);
                    if(s>0) Gateway(0,35.4f,14.6f,1.42f,CitySigns.Pass[3],-7);
                    for(int side=-1;side<=1;side+=2) lamps.Glow(At(side*15.2f,3.4f,2.6f),0xFFC79A,34,24);
                }
                Board(At(0,14.6f*.86f,.6f),lot.Face,1.9f,1.97f,.2f,CitySigns.Pass[3],Enamel41,0x26282A,true,false,0xE8B24A);
            }

            // An orange mirror that shows the road round the bend.
            public void CurveMirror(Vector3 foot,Vector3 inward,Vector3 forward)
            {
                lot=new MarketLot(foot,inward,0,0,0,0,"",0);
                Rod(shell,At(0,-.6f,0),At(0,3.5f,0),.12f,0xF07A1E);
                for(int s=-1;s<=1;s+=2)
                {
                    var n=(inward*.62f+forward*(s*.78f)-Up*.10f).normalized;
                    var c=At(0,2.85f,0)+forward*(s*.52f);
                    var side=Vector3.Cross(Up,n).normalized;var up=Vector3.Cross(n,side);
                    for(int i=0;i<12;i++)
                    {
                        Vector3 Ring(int k,float r)=>c+(side*Mathf.Cos(k*Mathf.PI/6)+up*Mathf.Sin(k*Mathf.PI/6))*r;
                        shell.Quad(Ring(i,.42f)+n*.05f,Ring(i+1,.42f)+n*.05f,c+n*.10f,c+n*.10f,true);
                        shell.Coat(0x8FA6B4,Alloy);
                        shell.Quad(Ring(i,.50f)-n*.02f,Ring(i+1,.50f)-n*.02f,Ring(i+1,.41f)+n*.07f,Ring(i,.41f)+n*.07f,true);
                        shell.Coat(0xF07A1E,Alloy);
                    }
                }
            }

            static readonly int[] CarPaint={0xE4E7E8,0x2B3138,0x8C1F22,0x26486E,0xA9AFB2,0x3E4A3C,0xB88A3A,0x1C1E22};

            // A lay-by with lit machines under a small roof, a bench and bins.
            public void RestStop(System.Func<float,Vector3> at,Vector3 inward,int k)
            {
                void Stand(float m) { lot=new MarketLot(at(m),inward,0,0,0,k,"",0);seed=k;dice=new Dice(k*31+5); }
                Stand(-6);
                Box(0x7E7C74,Cement,0,-.45f,-2.9f,7.6f,1.06f,2.6f);
                for(int s=-1;s<=1;s+=2)
                    for(int t=0;t<2;t++) Box(0x4A3626,Timber,s*3.5f,1.4f,-1.8f-t*2.2f,.16f,2.8f,.16f);
                Slope(0,2.72f,-2.9f,4.2f,1.9f,.62f,0x3E4A50,RoofTile);
                Slope(0,2.72f,-2.9f,4.2f,-1.9f,.62f,0x3E4A50,RoofTile);
                Box(0x4A3626,Timber,0,1.5f,-4.05f,7.2f,2.5f,.08f);
                int machines=3+k%2;
                for(int i=0;i<machines;i++) Vending(-2.7f+i*1.26f,-3.4f,k+i);
                Box(0xF4F7FF,Light,-.6f,2.62f,-2.5f,5,.06f,.12f);
                for(int i=0;i<2;i++) Drum(2.4f+i*.62f,.08f,-3.5f,.26f,.86f,8,i==0?0x2E6FA8:0x3E8A56,Alloy);
                lamps.Glow(At(-1,1.7f,-1.5f),0xE4F0FF,30,20);
                lamps.Glow(At(1.4f,2.4f,-.4f),0xFFE2B0,12,14);
                Board(At(0,3.24f,-1.0f),lot.Face,3.6f,.62f,.12f,CitySigns.Pass[2],Lightbox40,0x155FB5,false,false);
                Stand(1.4f);
                Box(0x7A5236,Timber,0,.50f,-3.7f,2.6f,.10f,.5f);
                for(int s=-1;s<=1;s+=2) Box(0x55585A,Cement,s*.95f,.2f,-3.7f,.2f,.56f,.42f);
                Stand(10.5f);
                Vehicle(0,-2.2f,k%5==4?2:0,CarPaint[k%8],true,0);
                if(k%2==0) { Stand(16.4f);Vehicle(0,-2.4f,0,CarPaint[(k+3)%8],true,0); }
                Stand(-15);
                Box(0x3A454C,Alloy,0,1.7f,0,.12f,3.6f,.12f);
                Board(At(0,3.3f,0),lot.Across,1,1,.14f,"P",Lightbox40,0x155FB5,false,true);
                lamps.Glow(At(0,2.9f,.9f),0xDCE8FF,5,9);
                Stand(5.4f);
                Box(0x33291F,Timber,0,2.6f,-3.9f,.15f,5.6f,.15f);
                Box(0xFFD9A6,Light,0,5.1f,-3.3f,.5f,.12f,.4f);
                Box(0x2C3A35,Alloy,0,5.25f,-3.4f,.66f,.12f,1.3f);
                lamps.Glow(At(0,4.8f,-2.9f),0xFFCB92,34,26);
                Stand(-10.8f);
                StoneLantern(lot.Point(0,0,-3.3f),inward,1);
                lamps.Glow(At(0,1.8f,.5f),0xFFB866,10,13);
            }

            // A hipped roof of dark tiles with deep eaves and a thick edge.
            void TileRoof(float x,float y,float z,float half,float run,float rise,float draw,int rgb)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    // The slope is a little hollow, so two pieces make each side.
                    Vector3 P(float u,float t)=>At(x+u*(half-t*draw),y+rise*(.40f*t+.60f*t*t),z+s*run*(1-t));
                    for(int band=0;band<2;band++)
                    {
                        float t=band*.5f,h=t+.5f;
                        shell.Quad(P(-1,t),P(-1,h),P(1,h),P(1,t),true);
                        shell.Coat(rgb,RoofTile);
                        Vector3 E(float v,float q)=>At(x+s*(half-q*draw),y+rise*(.40f*q+.60f*q*q),z+v*run*(1-q));
                        shell.Quad(E(-1,t),E(-1,h),E(1,h),E(1,t),true);
                        shell.Coat(rgb,RoofTile);
                    }
                    Box(0x4A3626,Timber,x,y-.10f,z+s*(run-.04f),half*2,.22f,.12f);
                    Box(0x4A3626,Timber,x+s*(half-.04f),y-.10f,z,.12f,.22f,run*2);
                }
                Box(0x2C3338,Tile,x,y+rise+.10f,z,(half-draw)*2+.5f,.44f,.46f);
                Level(x,y-.12f,z,half*2-.2f,run*2-.2f,0x5A4330,Timber,false);
            }

            // A long tea house with a veranda, paper doors, red benches and a car park.
            public void TeaHouse(Vector3 front,Vector3 face,System.Action finish)
            {
                var yard=new MarketLot(front,face,0,0,0,263,"",0);
                void Home() { lot=yard;seed=263; }
                Home();dice=new Dice(263);
                const int wood=0x3E2C20;
                const float x0=-3,z0=-42,w=30,d=12,floor=.62f,h=3.1f;
                Box(0x8E887C,Rubble47,x0,.10f,z0-d*.5f+.4f,w+3,1,d+3.4f);
                Box(0xCBBFA4,Cement,x0,floor+h*.5f,z0-d*.5f-.1f,w,h,d-.1f);
                for(int i=0;i<10;i++)
                {
                    float x=x0-w*.5f+1.5f+i*3;
                    bool dining=i>=3 && i<=6;
                    Pane(x,floor+1.22f,z0+.02f,2.8f,2.2f,dining?0xFFD9A0:0xFFE6BE,dining?Dining:Paper,40+i);
                    if(!dining) for(int j=1;j<6;j++) Box(wood,Timber,x,floor+.12f+j*.37f,z0+.05f,2.8f,.035f,.03f,true);
                    if(!dining) for(int j=0;j<5;j++) Box(wood,Timber,x+(j-2)*.56f,floor+1.22f,z0+.05f,j==2?.08f:.03f,2.2f,.03f,true);
                    Box(wood,Timber,x-1.5f,floor+h*.5f,z0+.1f,.20f,h,.20f);
                    Box(wood,Timber,x-1.5f,floor+h*.5f,z0+2.1f,.16f,h,.16f);
                    Pane(x,floor+2.72f,z0+.03f,2.8f,.56f,0xFFE9C8,Paper);
                    if(i%2==0) Lamp6(x,floor+2.45f,z0+2.2f,.24f,i%4==0?0xE8402A:0xF6E8CC);
                }
                Box(wood,Timber,x0+w*.5f,floor+h*.5f,z0+.1f,.20f,h,.20f);
                Box(wood,Timber,x0+w*.5f,floor+h*.5f,z0+2.1f,.16f,h,.16f);
                Box(wood,Timber,x0,floor+2.38f,z0+.1f,w,.14f,.16f);
                Box(0x7A5638,Timber,x0,floor-.06f,z0+1.15f,w+.4f,.14f,2.2f);
                Box(0x9A958A,Cement,x0,.18f,z0+2.75f,8,.36f,.9f);
                for(int s=-1;s<=1;s+=2)
                    for(int j=0;j<3;j++) { Panel(shell,At(x0+s*(w*.5f+.02f),floor+1.6f,z0-2.4f-j*3.4f),lot.Across*s,2,1.3f,0xFFD9A0,Room,60+j);Box(wood,Timber,x0+s*w*.5f,floor+h*.5f,z0-.7f-j*3.6f,.2f,h,.2f); }
                TileRoof(x0,floor+h+.12f,z0-d*.5f+.7f,w*.5f+2.1f,d*.5f+2.9f,4.7f,5.2f,0x48525A);
                // Indigo curtains at the entrance.
                for(int i=0;i<4;i++) Box(0x27406E,Awning,x0-1.05f+i*.72f,floor+2.02f,z0+2.16f,.68f,.86f,.03f);
                Lettering(At(x0,floor+2.04f,z0+2.19f),lot.Face,1.5f,.66f,CitySigns.Pass[1],Painted,0xF4EFE2,false);
                Board(At(x0,floor+h+.50f,z0+3.74f),lot.Face,4.8f,1.12f,.16f,CitySigns.Pass[0],Enamel41,0x33261C,false,false,0xE8B24A);
                for(int i=0;i<4;i++) lamps.Glow(At(x0-10.5f+i*7,2.5f,z0+3.4f),0xFFC27A,30,21);
                finish();Home();
                // A low kitchen wing sells buckwheat noodles.
                Box(0xCBBFA4,Cement,17,floor+1.5f,z0-4,9,3,8);
                Pane(17,floor+1.35f,z0+.02f,7.6f,1.9f,0xFFDCA8,Dining,71);
                for(int i=0;i<4;i++) Box(wood,Timber,13+i*2.67f,floor+1.5f,z0+.06f,.18f,3,.18f);
                Box(0x7A5638,Timber,17,floor+.36f,z0+.5f,7.8f,.12f,.8f);
                Canopy(17,9.4f,floor+3.05f,z0+.02f,1.9f,0x27406E,14);
                TileRoof(17,floor+3.1f,z0-4,5.4f,5,2.2f,3,0x4C565C);
                Board(At(17,floor+3.62f,z0+1.4f),lot.Face,5.2f,.86f,.14f,CitySigns.Pass[4],Lightbox40,0xB02A2A,false,false);
                lamps.Glow(At(17,2.3f,z0+2.6f),0xFFC07A,30,20);
                // Benches with red cloth below paper parasols.
                for(int i=0;i<4;i++)
                {
                    float x=-15+i*6.8f,z=z0+6.4f+(i%2)*1.1f;
                    if(Mathf.Abs(x-x0)<2.6f) x+=3.2f;
                    Box(0xB3261E,Awning,x,.44f,z,2.3f,.12f,1.1f);
                    Box(0xB3261E,Awning,x,.30f,z+.54f,2.3f,.30f,.03f);
                    for(int s=-1;s<=1;s+=2) Box(wood,Timber,x+s*.95f,.19f,z,.1f,.38f,.9f);
                    Rod(shell,At(x+1.35f,0,z-.2f),At(x+1.15f,2.75f,z-.1f),.07f,0x9A7A50,Timber);
                    Cap(x+1.1f,2.34f,z-.1f,1.55f,.06f,.52f,12,0,0xC8301F,Timber,1,1);
                }
                // The car park.
                for(int row=0;row<2;row++)
                    for(int i=0;i<=18;i++)
                    {
                        float x=(i-9)*3.1f,z=-11-row*13.5f;
                        Level(x,.03f,z,.11f,4.9f,0xD8D6CC,Cement,true);
                        if(i==18) continue;
                        var pick=new Dice(row*91+i*7+3);
                        if(!pick.Chance(row==0?.36f:.58f)) continue;
                        Vehicle(x+1.55f,z,pick.Chance(.10f)?1:0,CarPaint[pick.Pick(8)],false,0);
                    }
                finish();Home();
                // Machines beside the wing, bins and a shelter.
                for(int i=0;i<5;i++) Vending(25+i*1.26f,z0+.6f,i+2);
                Slope(27.5f,2.6f,z0+.4f,3.9f,1.8f,.5f,0x3E4A50,RoofTile);
                Slope(27.5f,2.6f,z0+.4f,3.9f,-1.4f,.5f,0x3E4A50,RoofTile);
                for(int s=-1;s<=1;s+=2) Box(wood,Timber,27.5f+s*3.7f,1.3f,z0+1.9f,.15f,2.7f,.15f);
                Box(0xF4F7FF,Light,27.5f,2.5f,z0+1,5,.06f,.12f);
                lamps.Glow(At(27.5f,1.8f,z0+2.4f),0xE4F0FF,32,20);
                // A tall sign at the road, lamps between the cars and stone lanterns.
                Box(wood,Timber,30,3.3f,-3.4f,.24f,6.8f,.24f);Box(wood,Timber,32.1f,3.3f,-3.4f,.24f,6.8f,.24f);
                Board(At(31.05f,4.5f,-3.4f),lot.Face,1.7f,3.5f,.24f,CitySigns.Pass[1],Lightbox40,0xB02A2A,true,true);
                TileRoof(31.05f,6.7f,-3.4f,1.7f,.9f,.5f,.8f,0x48525A);
                lamps.Glow(At(31,4.2f,-1.6f),0xFFE2B8,16,18);
                for(int i=0;i<5;i++)
                {
                    float x=(i-2)*17.5f,z=-17.8f;
                    Box(0x33291F,Timber,x,2.7f,z,.18f,5.6f,.18f);
                    Box(0x2C3A35,Alloy,x,5.5f,z,1.9f,.12f,.4f);
                    for(int s=-1;s<=1;s+=2) Box(0xFFD9A6,Light,x+s*.8f,5.38f,z,.46f,.10f,.34f);
                    lamps.Street(At(x,5.1f,z),yard.Front.y,CityLamps.Warm,120,44);
                }
                for(int s=-1;s<=1;s+=2) { StoneLantern(yard.Point(x0+s*5.4f,0,z0+4.4f),face,1.2f);Home();lamps.Glow(At(x0+s*5.4f,2.2f,z0+4.9f),0xFFB866,10,13); }
                finish();Home();
                // Maples between the cars and the house, and cedars behind it.
                foreach(var (x,z,size,rgb) in new[]{(-27f,-37f,1.9f,0xC6361C),(-36,-24,1.7f,0xD9591F),(36,-33,1.8f,0xC23A1E),(8,-35.4f,1.25f,0xE0A02E),(45,-19,1.6f,0xD5621F),(-46,-14,1.5f,0xC23A1E)})
                    Grove(yard.Point(x,0,z),size,(int)(x*3+z),rgb);
                for(int i=0;i<4;i++) Shrub(yard.Point(-21-i*1.2f,.1f,z0+2.6f+i%2),.72f,i,0x4A6A3A);
                finish();
                for(int i=0;i<16;i++)
                {
                    float x=(i-7.5f)*7.4f;
                    float back=Mathf.Sqrt(Mathf.Max(0,163*163-x*x))-100.5f;
                    if(back<56 && Mathf.Abs(x-x0)<20) continue;
                    Sugi(yard.Point(x,-.2f,-back+(i%3)),19+i*5%11,2.7f,i,1);
                }
            }

            // A path through small red gates to a shrine below old cedars.
            public void ForestShrine(Vector3 front,Vector3 face)
            {
                var yard=new MarketLot(front,face,0,0,0,311,"",0);
                void Home() { lot=yard;seed=311; }
                Home();dice=new Dice(311);
                const int wood=0x6A4A32;
                Box(0x8E8A7E,Rubble47,0,-.38f,-23,4.2f,.92f,45);
                Gateway(-3.6f,9.4f,8.8f,.62f,CitySigns.Pass[3]);
                for(int s=-1;s<=1;s+=2) lamps.Glow(At(s*3.6f,1.6f,-1.2f),0xFFC79A,20,17);
                for(int i=0;i<12;i++) Gateway(-10.5f-i*1.9f,3.5f,3.7f,.27f,null);
                for(int i=0;i<4;i++) lamps.Glow(At(i%2==0?.6f:-.6f,2.6f,-12-i*5.6f),0xFFB47A,17,14);
                for(int i=0;i<5;i++)
                    for(int s=-1;s<=1;s+=2)
                    {
                        StoneLantern(yard.Point(s*(i==0?6.2f:3.6f),0,-6.4f-i*6.6f),face,i==0?1.5f:1.05f);
                        Home();
                        if((i+(s+1)/2)%2==0) lamps.Glow(At(s*(i==0?5.4f:3),1.9f,-5.8f-i*6.6f),0xFFB866,11,13);
                    }
                // The hall: steps, a rope with paper strips, lit doors and a green copper roof.
                const float z0=-41;
                Box(0x8E8A7E,Rubble47,0,.30f,z0-4,12.4f,1.3f,10.4f);
                for(int i=0;i<4;i++) Box(0xA39D90,Cement,0,.12f+i*.12f,z0+2.6f-i*.42f,4.4f-.3f*i,.24f+i*.24f,.5f);
                Box(wood,Timber,0,2.75f,z0-5,8.6f,3.6f,6.4f);
                for(int i=0;i<4;i++)
                {
                    Pane((i-1.5f)*2.05f,2.45f,z0-1.77f,1.85f,2.5f,0xFFD79A,Paper);
                    for(int j=0;j<7;j++) Box(wood,Timber,(i-1.5f)*2.05f,1.35f+j*.36f,z0-1.74f,1.85f,.04f,.04f,true);
                    for(int j=0;j<4;j++) Box(wood,Timber,(i-1.5f)*2.05f+(j-1.5f)*.46f,2.45f,z0-1.74f,.04f,2.5f,.04f,true);
                }
                for(int i=0;i<4;i++) Box(0x7C5638,Timber,(i-1.5f)*2.9f,2.6f,z0+.6f,.32f,3.7f,.32f);
                Box(0x7C5638,Timber,0,4.15f,z0+.6f,9.6f,.34f,.30f);
                // The front slope is longer and covers the steps.
                Vector3 R(float u,float y,float z)=>At(u*6.6f,y,z);
                float ridge=8.4f,mid=z0-4.6f;
                Vector3[] line={R(1,4.25f,z0+2.9f),R(1,4.95f,z0+.6f),R(1,6.25f,z0-2),R(1,ridge,mid),R(1,6.2f,mid-2.6f),R(1,4.6f,mid-5)};
                for(int i=0;i<5;i++)
                {
                    Vector3 a=line[i],b=line[i+1],across=lot.Across*13.2f;
                    shell.Quad(a-across,b-across,b,a,true);shell.Coat(0x5C8A78,RoofTile);
                    shell.Quad(a-across-Up*.26f,b-across-Up*.26f,b-Up*.26f,a-Up*.26f,true);shell.Coat(0x55402E,Timber);
                    foreach(var side in new[]{Vector3.zero,-across}) { shell.Quad(a+side,b+side,b+side-Up*.34f,a+side-Up*.34f,true);shell.Coat(0x4A3626,Timber); }
                }
                shell.Quad(line[0],line[0]-lot.Across*13.2f,line[0]-lot.Across*13.2f-Up*.3f,line[0]-Up*.3f,true);shell.Coat(0x4A3626,Timber);
                for(int s=-1;s<=1;s+=2)
                {
                    shell.Quad(At(s*4.3f,4.5f,z0-1.8f),At(s*4.3f,ridge-.3f,mid),At(s*4.3f,ridge-.3f,mid),At(s*4.3f,4.5f,z0-8.2f),true);
                    shell.Coat(wood,Timber);
                    for(int t=-1;t<=1;t+=2) Rod(shell,At(s*5.9f,ridge-.3f,mid-t*.9f),At(s*5.9f,ridge+1.5f,mid+t*.9f),.20f,0x7C5638,Timber);
                }
                Box(0x3E5E52,Alloy,0,ridge+.12f,mid,12.6f,.42f,.6f);
                for(int i=0;i<5;i++) Rod(shell,At((i-2)*2,ridge+.50f,mid-.75f),At((i-2)*2,ridge+.50f,mid+.75f),.30f,0x7C5638,Timber);
                Vector3 Rope(float t)=>At(Mathf.Lerp(-4.2f,4.2f,t),3.86f-.42f*Mathf.Sin(t*Mathf.PI),z0+.84f);
                for(int i=0;i<8;i++) shell.Limb(Rope(i/8f),Rope((i+1)/8f),.13f+.06f*Mathf.Sin(i/8f*Mathf.PI),.13f+.06f*Mathf.Sin((i+1)/8f*Mathf.PI),6,0xCDB778,Timber,i);
                for(int i=1;i<5;i++)
                {
                    var p=Rope(i/5f)-Up*.1f;
                    for(int j=0;j<3;j++) { shell.Box(p+lot.Across*((j%2==0?-1:1)*.07f)-Up*(.16f+j*.24f),lot.Face,new Vector3(.17f,.26f,.02f));shell.Coat(0xF4F1E8,Paper); }
                }
                Box(0x55402E,Timber,0,1.30f,z0+.1f,1.9f,.72f,.8f);
                Box(0xD9A441,Alloy,0,3.55f,z0+.3f,.42f,.42f,.42f);
                Rod(shell,At(0,3.4f,z0+.3f),At(0,1.5f,z0+.5f),.10f,0xC2391F,Timber);
                for(int s=-1;s<=1;s+=2)
                {
                    Lamp6(s*3.6f,3.3f,z0+1,.34f,0xFFD9A0);
                    lamps.Glow(At(s*2.8f,2.8f,z0+2),0xFFC27A,28,20);
                    // Old trees with a rope around the trunk.
                    Sugi(yard.Point(s*8.4f,-.6f,-33),35,4.4f,s+4,2);
                    Drum(s*8.4f,1.9f,-33,.86f,.26f,8,0xCDB778,Timber);
                    for(int i=0;i<5;i++) Sugi(yard.Point(s*(8.6f+i%2*2.6f),-.6f,-13-i*8.6f),24+i*3%8,2.9f,i*3+s,i<3?2:1);
                }
                for(int i=0;i<3;i++) Sugi(yard.Point((i-1)*6,-.6f,-55.5f),29,3.2f,i+9,1);
            }
        }
    }
}
