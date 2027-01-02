using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Two-lane mountain roads. A stone wall holds the slope on the uphill side, an
    // open rail guards the drop, and each stretch has its own trees. Everything
    // beyond the walls and rails is decoration without colliders.
    internal sealed partial class QuayStreets
    {
        const float BankEnd=29;

        // Heights beside one hill road, sampled at every strip of pavement.
        sealed class HillProfile
        {
            public readonly Street Road;
            public readonly int Count;
            public readonly float Length;
            public readonly float[][] Height={null,null};
            public readonly bool[][] Walled={null,null};
            readonly CityLandscape land;
            public RoadLine Line=>Road.Line;
            public float At(int i)=>Mathf.Lerp(98,Length-98,(float)i/Count);

            public HillProfile(Street road,CityLandscape land)
            {
                Road=road;this.land=land;Length=road.Line.Length;
                Count=Mathf.CeilToInt((Length-196)/3);
                for(int s=0;s<2;s++)
                {
                    int side=s*2-1;
                    var raw=new float[Count+1];
                    for(int i=0;i<=Count;i++)
                    {
                        float m=At(i);
                        var p=Line.Lane(m,side*(Line.HalfWidth(m)+17));
                        raw[i]=land.Elevation(p)-p.y;
                    }
                    var height=new float[Count+1];
                    var walled=new bool[Count+1];
                    for(int i=0;i<=Count;i++)
                    {
                        float sum=0;
                        for(int k=-7;k<=7;k++) sum+=raw[Mathf.Clamp(i+k,0,Count)];
                        sum/=15;
                        float m=At(i);
                        // Keep the ends open for the junction, the gate and the tea houses.
                        walled[i]=sum>1.75f && m>196 && m<Length-160 && !Village(m);
                        height[i]=Mathf.Clamp(sum*.62f,1.12f,3.7f);
                    }
                    // Short stretches of wall look like mistakes.
                    for(int pass=0;pass<2;pass++)
                        for(int i=0;i<=Count;)
                        {
                            int end=i;
                            while(end<=Count && walled[end]==walled[i]) end++;
                            if(end-i<9 && i>0 && end<=Count)
                                for(int k=i;k<end;k++) { walled[k]=!walled[k];if(walled[k]) height[k]=Mathf.Max(1.12f,height[k]); }
                            i=end;
                        }
                    Height[s]=height;Walled[s]=walled;
                }
            }

            public bool Village(float m)=>Road.Id=="25" && m>Length*DistrictLayout.VillageFrom-12 && m<Length*DistrictLayout.VillageTo+12;

            // The visible ground beside the road, including the bank behind a wall.
            public float Ground(float m,int side,float off)
            {
                int i=Mathf.Clamp(Mathf.RoundToInt((m-98)/(Length-196)*Count),0,Count),s=side<0?0:1;
                float half=Line.HalfWidth(m),road=Line.At(m).y;
                float y=land.Elevation(Line.Lane(m,side*off));
                if(Walled[s][i])
                {
                    float t=(off-half-.45f)/(BankEnd-half-.45f);
                    if(t<1) y=Mathf.Max(y,Mathf.Lerp(road+Height[s][i],land.Elevation(Line.Lane(m,side*BankEnd)),t));
                }
                else if(off<half+6) y=Mathf.Max(y,road-.06f-.7f*(off-half)/6);
                return y;
            }

            // Signed turn per metre. Positive turns right.
            public float Bend(float m)
            {
                var a=Line.Forward(m-11);var b=Line.Forward(m+11);
                a.y=b.y=0;
                return Vector3.SignedAngle(a,b,Vector3.up)*Mathf.Deg2Rad/22;
            }
        }

        // Nearby road points, for trees that must keep clear of every bend.
        Dictionary<(int,int),List<(Vector3 at,Street road,float m)>> roadPins;
        float NearestRoad(Vector3 p,out Street road,out float m)
        {
            const float cell=64;
            if(roadPins==null)
            {
                roadPins=new Dictionary<(int,int),List<(Vector3,Street,float)>>();
                foreach(var e in CityRoads.Links)
                    for(float d=0;d<=e.Line.Length;d+=6)
                    {
                        var q=e.Line.At(d);
                        var key=(Mathf.FloorToInt(q.x/cell),Mathf.FloorToInt(q.z/cell));
                        if(!roadPins.TryGetValue(key,out var list)) roadPins[key]=list=new List<(Vector3,Street,float)>();
                        list.Add((q,e,d));
                    }
            }
            float best=float.MaxValue;
            road=null;m=0;
            int px=Mathf.FloorToInt(p.x/cell),pz=Mathf.FloorToInt(p.z/cell);
            // Search squares outwards. Nothing in a ring is closer than the rings inside it are wide.
            for(int ring=0;ring<160;ring++)
            {
                float inside=(ring-1)*cell;
                if(ring>0 && best<=inside*inside) break;
                for(int i=-ring;i<=ring;i++)
                    for(int j=-ring;j<=ring;j+=i==-ring || i==ring || ring==0?1:2*ring)
                    {
                        if(!roadPins.TryGetValue((px+i,pz+j),out var list)) continue;
                        foreach(var pin in list)
                        {
                            float x=pin.at.x-p.x,z=pin.at.z-p.z,d=x*x+z*z;
                            if(d<best) { best=d;road=pin.road;m=pin.m; }
                        }
                    }
            }
            return Mathf.Sqrt(best);
        }

        // Parts of the climb, by distance from its lower end.
        enum Scenery { Verge, Bamboo, Cedar, Tea, Village, Blossom, Ridge, Maple, Forest, Frame, Crest, Wood, Autumn,
            Momiji, Pampas, Pines, Bends, Gorge, Shore }
        static Scenery Along(Street road,float m)
        {
            float t=m/road.Line.Length;
            if(road.Id=="25") return t<.052f?Scenery.Verge:t<.28f?Scenery.Bamboo:t<.60f?Scenery.Cedar:t<.835f?Scenery.Tea:Scenery.Village;
            if(NightDistrict.Zone(road.Id)==NightDistrict.Pass) return PassScene(road.Id,t);
            if(NightDistrict.Zone(road.Id)==NightDistrict.Crest) return CrestScene(road.Id,t);
            if(road.Id=="5N") return t<.065f?Scenery.Verge:t<.37f?Scenery.Blossom:t<.60f?Scenery.Ridge:t<.92f?Scenery.Maple:Scenery.Verge;
            return Scenery.Verge;
        }

        void HillRoad(Street e,Transform parent)
        {
            var l=e.Line;
            var hill=new HillProfile(e,land);
            var road=new Surface();var walls=new Surface();var rail=new Surface();
            var bank=Paint("223049",17);
            var paving=Paint("4A443C",18);
            int count=hill.Count;
            for(int i=0;i<count;i++)
            {
                float a=hill.At(i),b=hill.At(i+1),ha=l.HalfWidth(a),hb=l.HalfWidth(b);
                road.Quad(l.Lane(a,-ha),l.Lane(b,-hb),l.Lane(b,hb),l.Lane(a,ha));
                road.LaneUV(a,b,-ha,ha);
                // Two solid lines through a bend, one broken line on the straights.
                bool tight=Mathf.Abs(hill.Bend(a))>1/190f;
                var kind=Along(e,a);
                var verge=kind==Scenery.Village || kind==Scenery.Verge?paving:bank;
                if(tight) for(int j=-1;j<=1;j+=2) Stripe(Paint(RoadGold,Lining),l,a,b,j*.16f,.12f,.040f);
                else if(i%4<2) Stripe(Paint(RoadGold,Lining),l,a,b,0,.14f,.040f);
                for(int s=0;s<2;s++)
                {
                    int j=s*2-1;
                    var p=l.Lane(a,ha*j);var q=l.Lane(b,hb*j);
                    var f=l.Forward(a);
                    var outA=l.Side(a)*j;var outB=l.Side(b)*j;
                    var edge=Paint(RoadWhite,Lining);
                    var lift=Up*.036f;
                    edge.Quad(p-outA*1.02f+lift,q-outB*1.02f+lift,q-outB*.88f+lift,p-outA*.88f+lift,true);
                    bool wall=hill.Walled[s][i] && hill.Walled[s][i+1];
                    float ya=hill.Height[s][i],yb=hill.Height[s][i+1];
                    if(i==0 || i==count-1)
                    {
                        // Seal the shoulder where the round junction joins the rail.
                        var seal=i==0?p:q;
                        var end=seal+(i==0?outA:outB)*6;
                        walls.Quad(seal,end,end+Up*1.12f,seal+Up*1.12f,true);
                        walls.Coat(0x8E887C,Rubble);
                    }
                    if(wall)
                    {
                        walls.Quad(p,q,q+Up*yb,p+Up*ya,true);
                        walls.Coat(0x8E887C,Rubble);
                        walls.Course(p,q,a,b);
                        var ca=p+Up*ya;var cb=q+Up*yb;
                        walls.Quad(ca,cb,cb+outB*.45f,ca+outA*.45f,true);
                        walls.Coat(0xA39D90,Rubble);
                        // Grass from the top of the wall up to the hillside.
                        var fa=l.Lane(a,BankEnd*j);fa.y=land.Elevation(fa)-.12f;
                        var fb=l.Lane(b,BankEnd*j);fb.y=land.Elevation(fb)-.12f;
                        bank.Quad(ca+outA*.45f,cb+outB*.45f,fb,fa,true);
                        foreach(bool first in new[]{true,false})
                        {
                            if(hill.Walled[s][first?Mathf.Max(0,i-1):Mathf.Min(count,i+2)]) continue;
                            var near=first?ca+outA*.45f:cb+outB*.45f;var far=first?fa:fb;
                            var foot=near-Up*((first?ya:yb)+.8f);
                            bank.Quad(near,far,far-Up*.6f,foot,true);
                            walls.Quad(foot,near,first?ca:cb,(first?p:q)-Up*.8f,true);
                            walls.Coat(0x8E887C,Rubble);
                        }
                    }
                    else
                    {
                        rail.Panel(p,q,1.06f);
                        verge.Quad(p-Up*.03f,q-Up*.03f,q+outB*6.4f-Up*.80f,p+outA*6.4f-Up*.80f,true);
                    }
                    if(i%2==0)
                        Solid(j<0?Honey:Coral,p-outA*.08f+Up*.84f,f,.13f,.13f,.05f,Reflector);
                    // Boards on the outside of a tight bend point the way round.
                    float bend=hill.Bend(a);
                    if(Mathf.Abs(bend)>1/98f && i%3==0 && j==(bend>0?-1:1))
                        for(int way=-1;way<=1;way+=2)
                        {
                            var n=(-f*way*.82f-outA*.57f).normalized;
                            Chevron(p+outA*(wall?.22f:.5f)+f*way*.09f+Up*((wall?ya:1.06f)+.62f),n,bend*way>0?1:-1);
                        }
                    if((i+s*5)%10!=4 || a<126 || b>l.Length-126) continue;
                    if(kind==Scenery.Village) DragonLamp(p+outA*.40f,-outA,f);
                    else HillLamp(p+outA*(wall?.22f:.42f)+Up*(wall?ya:0),-outA,f,p.y);
                }
            }
            road.Build(parent,Kit.Tint("263045",20),world,true);
            walls.Build(parent,Kit.Tint("FFFFFF",24),world,true);
            rail.Build(parent,Kit.Tint("657384",Railing),world,true);
            DirectionSigns(e);
            Flush(parent,world);
            Plant(hill,parent);
        }

        const int Rubble=47;

        void Chevron(Vector3 at,Vector3 n,int way)
        {
            Solid("0C1118",at,n,1.02f,1.02f,.05f);
            Solid(Steel,at-Up*.75f-n*.05f,n,.09f,1.1f,.09f);
            var r=Vector3.Cross(n,Up)*way;
            var paint=Paint("FFB92E",Reflector);
            var c=at+n*.04f;
            for(int s=-1;s<=1;s+=2)
                paint.Quad(c-r*.36f+Up*(s*.42f),c+r*.02f+Up*(s*.42f),c+r*.40f,c+r*.02f,true);
        }

        // A tapered post with a small tiled cap over a warm lantern.
        void HillLamp(Vector3 foot,Vector3 inward,Vector3 f,float ground)
        {
            var top=foot+Up*(5.7f-(foot.y-ground));
            float h=top.y-foot.y;
            Solid("2B2A2C",foot+Up*(h*.5f),f,.15f,h,.15f);
            Solid("4A3A2C",foot+Up*.3f,f,.34f,.6f,.34f);
            var head=top+inward*1.15f;
            Beam(top-Up*.55f,head+Up*.12f,.09f,"2B2A2C");
            Solid("2B2A2C",top+inward*.5f+Up*.10f,f,.10f,.10f,1.5f);
            Solid(CityLamps.Warm,head-Up*.30f,f,.40f,.46f,.40f,LampHead);
            Tier(head-Up*.03f,f,.50f,.10f,.26f,4,"27343A");
            Lamps.Street(head-Up*.35f,ground,CityLamps.Warm,92,43);
        }

        void Plant(HillProfile hill,Transform parent)
        {
            var finish=Kit.Tint("FFFFFF",24);
            var e=hill.Road;var l=hill.Line;
            var detail=new GameObject("Hill / small plants").transform;
            detail.SetParent(parent,false);
            fine.Add(detail.gameObject);
            var b=new MarketBuilder(Lamps);
            void Finish()
            {
                b.shell.Build(parent,finish,world,false,LargeLayer);
                b.trim.Build(detail,finish,world,false,SmallLayer);
                b.Renew();
            }
            // A planting spot, or false where another bend, a landmark or a house is close.
            bool Spot(float m,int side,float off,out Vector3 p)
            {
                p=l.Lane(m,side*off);
                p.y=hill.Ground(m,side,off);
                if(CityLandscape.Reserved(p,3)) return false;
                foreach(char id in e.Id) if((CityRoads.Node(id)-p).sqrMagnitude<124*124) return false;
                return NearestRoad(p,out _,out _)>off-1.6f;
            }
            int step=0;
            float nextFlush=170;
            for(float m=112;m<hill.Length-112;m+=1.7f,step++)
            {
                if(m>nextFlush) { Finish();nextFlush+=62; }
                var kind=Along(e,m);
                float half=l.HalfWidth(m);
                for(int side=-1;side<=1;side+=2)
                {
                    int k=step*2+(side+1)/2;
                    var dice=new Dice(k*37+e.Id[0]*911);
                    var inward=l.Side(m)*-side;
                    bool uphill=hill.Walled[side<0?0:1][Mathf.Clamp(Mathf.RoundToInt((m-98)/(hill.Length-196)*hill.Count),0,hill.Count)];
                    float Off(float a,float c)=>half+dice.Between(a,c);
                    Vector3 p;
                    if(kind!=Scenery.Tea && kind!=Scenery.Village && step%2==0 && Spot(m,side,Off(1.5f,5.5f),out p))
                        b.Shrub(p,dice.Between(.35f,.85f),k,kind==Scenery.Maple && k%3==0?0x8A5226:k%3==1?0x3A5230:0x34492A);
                    if((kind==Scenery.Cedar || kind==Scenery.Ridge || kind==Scenery.Blossom) &&
                        (step+side+1)%7<3 && Spot(m,side,half+1.65f+.36f*(k%4),out p))
                    {
                        if(kind==Scenery.Cedar) b.Fern(p,.87f,k);
                        else b.Wildflowers(p,k,kind==Scenery.Ridge);
                    }
                    if(kind==Scenery.Ridge && uphill && step%13<3 && Spot(m,side,half+6+k%3,out p))
                        b.Crag(p,.80f+.36f*(k%4),k);
                    switch(kind)
                    {
                        case Scenery.Bamboo:
                            if(step%2==0 && Spot(m,side,Off(2.2f,3.6f),out p)) b.Bamboos(p,inward,k,true);
                            if(step%2==1 && Spot(m,side,Off(5.6f,8.5f),out p)) b.Bamboos(p,inward,k,false);
                            if(step%3==1 && Spot(m,side,Off(11,17),out p)) b.Bamboos(p,inward,k,false);
                            if(step%9==side+1 && Spot(m,side,half+1.7f,out p)) { b.StoneLantern(p,inward,.8f);Lamps.Glow(p+Up*1.2f+inward*.2f-l.Forward(m)*.4f,"FFE0A0",17,19); }
                            break;
                        case Scenery.Cedar:
                            if(step%5==(side>0?1:3))
                            {
                                float offset=Off(2.8f,4.6f);
                                if(Spot(m,side,offset,out p))
                                    b.Conifer(p,dice.Between(17,24),dice.Between(2.7f,3.6f),k,true,inward,offset-half);
                            }
                            if(step%4==2 && Spot(m,side,Off(8,16),out p)) b.Conifer(p,dice.Between(15,23),dice.Between(2.6f,3.5f),k+7,true);
                            if(step%11==(side>0?0:5) && Spot(m,side,half+1.5f,out p)) { b.StoneLantern(p,inward,1);Lamps.Glow(p+Up*1.75f+inward*.3f,"FFB866",12,15); }
                            break;
                        case Scenery.Tea:
                            if(uphill && step%17==5 && Spot(m,side,Off(20,32),out p)) b.Grove(p,1.15f,k,0x6E8F42);
                            break;
                        case Scenery.Blossom:
                            if(step%5==(side>0?0:2) && Spot(m,side,half+3.1f,out p)) { b.Grove(p,1.28f,k,k%3==0?0xF7CBD8:0xEFA9BF);Lamps.Glow(p+Up*1.1f+inward*1.1f,"FFC6CF",15,16); }
                            if(step%6==3 && Spot(m,side,Off(8,15),out p)) b.Grove(p,1.4f,k+5,0xE59DB6,true);
                            break;
                        case Scenery.Maple:
                            if(step%6==(side>0?0:3) && Spot(m,side,half+3.2f,out p)) { b.Grove(p,1.35f,k,k%4==0?0xE39A2E:k%4==1?0xC6361C:0xD9591F);if(k%2==0) Lamps.Glow(p+Up*1.1f+inward*1.1f,"FFC48A",14,16); }
                            if(step%5==1 && Spot(m,side,Off(8,17),out p)) b.Conifer(p,dice.Between(13,20),dice.Between(2.5f,3.4f),k,true);
                            break;
                        case Scenery.Ridge:
                            if(step%2==0 && Spot(m,side,Off(1.4f,5.2f),out p)) b.Grass(p,k);
                            break;
                    }
                }
            }
            Finish();
            if(e.Id=="25") TeaTerraces(hill,b,Finish);
            if(e.Id=="25") foreach(var gate in DistrictLayout.Gates(e)) { b.Gate(gate);Finish(); }

            // Strings of lanterns lead through the tea houses to the summit.
            if(e.Id=="25")
            {
                int number=0;
                for(float m=l.Length*DistrictLayout.VillageFrom-20;m<l.Length-128;m+=15.5f)
                {
                    b.LanternString(l.At(m),l.Side(m),l.HalfWidth(m)+.9f,number);
                    if(++number%5==0) Finish();
                }
                Finish();
            }

            // Every bend has a name board, and three of them a place to rest.
            int bends=0;
            for(int i=30;i<hill.Count-30;i++)
            {
                if(e.Id!="25" || Mathf.Abs(hill.Bend(hill.At(i)))<1/88f) continue;
                float turn=0;int last=i;
                while(last<hill.Count && Mathf.Abs(hill.Bend(hill.At(last)))>1/110f) { turn+=hill.Bend(hill.At(last))*3;last++; }
                float middle=hill.At((i+last)/2);
                i=last;
                if(Mathf.Abs(turn)<1.05f || bends>8) continue;
                int inside=turn>0?1:-1;
                var at=l.Lane(middle,-inside*(l.HalfWidth(middle)+1.6f));
                at.y=Mathf.Max(l.At(middle).y,hill.Ground(middle,-inside,l.HalfWidth(middle)+1.6f));
                b.BendBoard(at,l.Side(middle)*inside,bends);
                if(bends%3==1)
                {
                    float off=l.HalfWidth(middle)+12;
                    var rest=l.Lane(middle,inside*off);
                    rest.y=Mathf.Max(land.Elevation(rest)+.35f,l.At(middle).y-.4f);
                    if(NearestRoad(rest,out _,out _)>off-4) b.Pavilion(rest,-inside*l.Side(middle),3.1f);
                }
                bends++;
                Finish();
            }
            if(e.Id=="5N")
            {
                float m=l.Length*.47f;
                var view=l.Lane(m,17);view.y=land.Elevation(view)+.4f;
                b.Pavilion(view,-l.Side(m),3.6f);
                Finish();
                Petals(hill);
                Flush(detail,world);
            }
        }

        // Clipped hedges in rows that follow the slope.
        void TeaTerraces(HillProfile hill,MarketBuilder b,System.Action finish)
        {
            var l=hill.Line;
            const float step=5.2f;
            float from=hill.Length*.606f,to=hill.Length*.832f;
            int columns=Mathf.FloorToInt((to-from)/step);
            for(int side=-1;side<=1;side+=2)
                for(int first=0;first<columns;first+=12)
                {
                    for(int row=0;row<17;row++)
                    {
                        Vector3 a=default,sideA=default;
                        bool open=false;
                        for(int c=first;c<=Mathf.Min(columns,first+12);c++)
                        {
                            float m=from+c*step,off=l.HalfWidth(m)+6.6f+row*2.35f;
                            var p=l.Lane(m,side*off);
                            p.y=hill.Ground(m,side,off)-.12f;
                            bool good=(c+row/6*5)%13!=0 && !CityLandscape.Reserved(p,2) && NearestRoad(p,out _,out _)>off-1;
                            var across=l.Side(m)*side;
                            if(good && open) b.Hedge(a,sideA,p,across,row*31+c);
                            a=p;sideA=across;open=good;
                        }
                    }
                    finish();
                }
        }

        // Fallen blossom along the edges of the road.
        void Petals(HillProfile hill)
        {
            var l=hill.Line;
            var dice=new Dice(515);
            for(float m=l.Length*.075f;m<l.Length*.38f;m+=.36f)
            {
                float edge=l.HalfWidth(m)-.25f-3.2f*dice.Next()*dice.Next();
                if(dice.Chance(.5f)) edge=-edge;
                float turn=dice.Between(0,6.28f),size=dice.Between(.035f,.075f);
                var p=l.Lane(m,edge)+Up*.022f;
                var u=new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn))*size;var v=new Vector3(-u.z,0,u.x)*.7f;
                Paint("F2B7C6",Lining).Quad(p-u,p+v,p+u,p-v,true);
            }
        }

        // The divided squares of the hillside share their corners, so light rolls
        // over the banks. Trees fill the slopes between the bends.
        void Hillsides(int x,int z,int span)
        {
            const int parts=CityLandscape.Parts;
            var index=new Dictionary<int,int>();
            var points=new List<Vector3>();var normals=new List<Vector3>();var tris=new List<int>();
            int Corner(int i,int j)
            {
                int key=i*4096+j;
                if(index.TryGetValue(key,out int id)) return id;
                id=points.Count;
                index[key]=id;
                points.Add(land.Corner(i,j));normals.Add(land.Normal(i,j));
                return id;
            }
            var b=new MarketBuilder(Lamps);
            for(int i=x;i<x+span;i++)
                for(int j=z;j<z+span;j++)
                {
                    if(!land.Split(i,j)) continue;
                    for(int u=0;u<parts;u++)
                        for(int v=0;v<parts;v++)
                        {
                            int cx=i*parts+u,cz=j*parts+v;
                            int a=Corner(cx,cz),c=Corner(cx+1,cz+1);
                            tris.Add(a);tris.Add(Corner(cx,cz+1));tris.Add(c);
                            tris.Add(a);tris.Add(c);tris.Add(Corner(cx+1,cz));
                        }
                    for(int k=0;k<4;k++)
                    {
                        var dice=new Dice(i*1637+j*53+k*7);
                        var p=land.Vertex(i,j)+new Vector3((k%2+dice.Next())*14,0,(k/2+dice.Next())*14);
                        p.y=land.Elevation(p);
                        float gap=NearestRoad(p,out var road,out float m);
                        if(gap<38 || CityLandscape.Reserved(p,7) || NightDistrict.Zone(road.Id)==NightDistrict.Pass || NightDistrict.Zone(road.Id)==NightDistrict.Crest) continue;
                        if(NightDistrict.Zone(road.Id)!=NightDistrict.Hills && gap<72) continue;
                        bool clear=true;
                        foreach(char id in road.Id) clear&=(CityRoads.Node(id)-p).sqrMagnitude>132*132;
                        if(!clear) continue;
                        var kind=Along(road,m);
                        // Hedges cover the tea slopes, and nothing hides the view from the ridge.
                        if(kind==Scenery.Tea && gap<56) continue;
                        float tall=dice.Between(10,17);
                        bool open=kind==Scenery.Tea || kind==Scenery.Village || kind==Scenery.Ridge || kind==Scenery.Blossom;
                        if(open && p.y+tall>road.Line.At(m).y+1) continue;
                        if(!dice.Chance(.72f)) continue;
                        if(kind==Scenery.Bamboo && gap<90) b.Shrub(p+Up*4,dice.Between(3.4f,5),k,0x6E8C3A);
                        else b.Conifer(p,tall,dice.Between(2.6f,4),k,false);
                    }
                }
            b.shell.Build(streets,Kit.Tint("FFFFFF",24),world,false,LargeLayer);
            if(tris.Count==0) return;
            vertexTotal+=points.Count;
            var mesh=new Mesh {name="Hillside",indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(points);mesh.SetNormals(normals);
            mesh.SetTriangles(tris,0);
            mesh.UploadMeshData(true);
            world.Add(mesh);
            var child=new GameObject("Hillside",typeof(MeshFilter),typeof(MeshRenderer));
            child.transform.SetParent(streets,false);
            child.GetComponent<MeshFilter>().sharedMesh=mesh;
            child.GetComponent<MeshRenderer>().sharedMaterial=Kit.Tint("223049",17);
        }

        // Four junctions are open towards the city or the sea.
        internal static bool Overlook(char node,float degrees)
        {
            switch(node)
            {
                case '5':return degrees>94 && degrees<214;
                case 'C':return degrees>88 && degrees<164;
                case 'O':return degrees>176 && degrees<240;
                case 'P':return degrees>134 && degrees<184;
                // The terraces of North Crest: the maple gorge, the lake, and Moon Terrace on both sides.
                case '6':return degrees>116 && degrees<166;
                case '7':return degrees<64 || degrees>338;
                case '8':return degrees<66 || degrees>344 || degrees>122 && degrees<216;
                case '9':return degrees>324 && degrees<358;
                default:return false;
            }
        }

        void ViewDeck(Vector3 centre,Vector3 a,Vector3 b,int i)
        {
            const float edge=113;
            Vector3 p=centre+a*99.9f-Up*.03f,q=centre+b*99.9f-Up*.03f,r=centre+b*edge-Up*.03f,s=centre+a*edge-Up*.03f;
            Paint("5A6470",18).Quad(p,s,r,q,true);
            float fall=centre.y<80?centre.y+30:38;
            Paint("28334B",16).Quad(s,r,r-Up*fall,s-Up*fall,true);
            Paint("657384",Railing).Panel(s,r,1.1f);
            var f=(a+b).normalized;
            var side=Vector3.Cross(Up,f);
            var spot=centre+f*(edge-1.3f);
            if(i%2==0)
            {
                Solid("3A4148",spot+Up*.45f,f,.22f,.9f,.22f);
                Solid(CityLamps.Warm,spot+Up*.98f,f,.26f,.16f,.26f,LampHead);
                Lamps.Glow(spot+Up*1.3f,CityLamps.Warm,13,15);
            }
            else if(i%4==1)
            {
                // Coin binoculars.
                Solid("56626B",spot+Up*.65f,f,.16f,1.3f,.16f);
                Solid("8FA3AD",spot+Up*1.45f,f,.42f,.30f,.52f);
                for(int k=-1;k<=1;k+=2) Solid("20262B",spot+Up*1.47f+side*(k*.11f)+f*.3f,f,.15f,.15f,.16f);
            }
            else
            {
                var seat=centre+f*(edge-5);
                Solid("8A5A36",seat+Up*.46f,f,2.8f,.10f,.5f);
                Solid("4A4F55",seat+Up*.2f,f,2.2f,.4f,.3f);
            }
        }

        // ------------------------------------------------------------------
        // The city as it looks from the hills. Buildings stop at the far edge of
        // the picture, so every lamp, tower and row of homes also leaves a point
        // of light. The shader shows them only to a camera high above them.
        readonly List<(Vector3 at,Color32 tint)> sparks=new List<(Vector3,Color32)>();
        static readonly Color32[] RoomTints={new Color32(255,176,104,130),new Color32(255,206,150,130),new Color32(255,226,190,120),new Color32(196,224,255,110)};

        void TowerLights(Vector3 pos,Vector3 f,float w,float h,float d,bool office)
        {
            var dice=new Dice((int)(pos.x*7.3f)+(int)(pos.z*13.1f)*31);
            var side=Vector3.Cross(Up,f).normalized;f.Normalize();
            float top=pos.y+h*.5f,range=Mathf.Min(h*.62f,96);
            int count=Mathf.Clamp(Mathf.RoundToInt(w*range/(office?190:240)),3,16);
            for(int i=0;i<count;i++)
            {
                int face=dice.Pick(4);
                float x=face<2?(face==0?-1:1)*(w*.5f+.4f):dice.Between(-.5f,.5f)*w;
                float z=face<2?dice.Between(-.5f,.5f)*d:(face==2?-1:1)*(d*.5f+.4f);
                var tint=RoomTints[office?1+dice.Pick(3):dice.Pick(4)];
                sparks.Add((new Vector3(pos.x,top-2-dice.Next()*range,pos.z)+side*x+f*z,tint));
            }
            if(h>120) sparks.Add((new Vector3(pos.x,top+5,pos.z),new Color32(255,60,44,210)));
        }

        void HomeLights(CityPlot plot)
        {
            var lot=plot.Lot;
            var dice=new Dice(lot.Seed*3+11);
            int count=1+Mathf.Min(3,lot.Floors/3);
            for(int i=0;i<count;i++)
                sparks.Add((lot.Point(dice.Between(-.4f,.4f)*lot.Width,4+dice.Next()*lot.Floors*CityPlot.Storey,3.4f),RoomTints[dice.Pick(4)]));
        }

        void Panorama()
        {
            int number=0;
            foreach(var lamp in Lamps.All)
            {
                float peak=Mathf.Max(.001f,Mathf.Max(lamp.Colour.x,Mathf.Max(lamp.Colour.y,lamp.Colour.z)));
                bool street=lamp.Drop>0;
                if(!street && (peak<7 || ++number%2==0)) continue;
                var c=lamp.Colour/peak;
                var tint=(Color32)new Color(Mathf.Sqrt(c.x),Mathf.Sqrt(c.y),Mathf.Sqrt(c.z),street?.86f:.62f);
                sparks.Add((lamp.At,tint));
            }
            var points=new Vector3[sparks.Count*4];
            var corners=new Vector2[points.Length];
            var tints=new Color32[points.Length];
            // Both windings, because the picture may be drawn upside down.
            var tris=new int[sparks.Count*12];
            var bounds=new Bounds(CityRoads.Node('E'),Vector3.one);
            for(int i=0;i<sparks.Count;i++)
            {
                bounds.Encapsulate(sparks[i].at);
                for(int k=0;k<4;k++)
                {
                    points[i*4+k]=sparks[i].at;
                    tints[i*4+k]=sparks[i].tint;
                    corners[i*4+k]=new Vector2(k==0 || k==3?-1:1,k<2?-1:1);
                }
                int t=i*12,v=i*4;
                tris[t]=v;tris[t+1]=v+2;tris[t+2]=v+1;tris[t+3]=v;tris[t+4]=v+3;tris[t+5]=v+2;
                for(int k=0;k<6;k+=3) { tris[t+6+k]=tris[t+k];tris[t+7+k]=tris[t+k+2];tris[t+8+k]=tris[t+k+1]; }
            }
            var mesh=new Mesh {name="City lights",indexFormat=IndexFormat.UInt32};
            mesh.vertices=points;mesh.uv=corners;mesh.colors32=tints;mesh.triangles=tris;
            mesh.bounds=bounds;
            mesh.UploadMeshData(true);
            world.Add(mesh);
            var child=new GameObject("City lights",typeof(MeshFilter),typeof(MeshRenderer));
            child.transform.SetParent(streets,false);
            child.GetComponent<MeshFilter>().sharedMesh=mesh;
            child.GetComponent<MeshRenderer>().sharedMaterial=Kit.Tint("FFFFFF",26);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"CITY LIGHTS points={sparks.Count} vertices={vertexTotal}");
#endif
            sparks.Clear();
        }

        sealed partial class MarketBuilder
        {
            const int Tinted46=46,Needles=55;

            public void Shrub(Vector3 p,float r,int k,int rgb)=>Bush(p+Vector3.up*(r*.45f),r,.80f,k,rgb);

            // A clump of bamboo. The front row arches over the road.
            public void Bamboos(Vector3 root,Vector3 inward,int k,bool front)
            {
                var dice=new Dice(k*19+3);
                int stems=front?6:4;
                var side=Vector3.Cross(Vector3.up,inward);
                for(int i=0;i<stems;i++)
                {
                    var foot=root+side*dice.Between(-1.5f,1.5f)+inward*dice.Between(-.9f,.9f)-Vector3.up*.3f;
                    float h=dice.Between(9.2f,12.6f),lean=dice.Between(.5f,front?2.6f:1.4f);
                    var middle=foot+Vector3.up*(h*.55f)+inward*(lean*.22f)+side*dice.Between(-.2f,.2f);
                    var top=foot+Vector3.up*h+inward*lean+side*dice.Between(-.7f,.7f);
                    float r=dice.Between(.052f,.085f);
                    for(int part=0;part<2;part++)
                    {
                        Vector3 a=part==0?foot:middle,b=part==0?middle:top;
                        float ra=part==0?r:r*.8f,rb=part==0?r*.8f:r*.45f;
                        for(int s=0;s<3;s++)
                        {
                            Vector3 Way(int n)=>new Vector3(Mathf.Cos(n*2.0944f),0,Mathf.Sin(n*2.0944f));
                            shell.Quad(a+Way(s)*ra,b+Way(s)*rb,b+Way(s+1)*rb,a+Way(s+1)*ra);
                        }
                        shell.Coat(i%3==0?0xA8B45C:0x7E9A48,Tinted46);
                    }
                    // Leaves start halfway up and hang from the stem.
                    int sprays=front?8:6;
                    for(int j=0;j<sprays;j++)
                    {
                        float t=(j+dice.Next())/sprays;
                        var at=Vector3.Lerp(middle,top,t);
                        var way=(Flat(dice.Next()*6.28f)+Vector3.up*dice.Between(-.25f,.5f)).normalized;
                        var across=Vector3.Cross(way,Flat(dice.Next()*6.28f)+Vector3.up*.4f).normalized;
                        float half=Mathf.Lerp(.95f,.66f,t)*dice.Between(.85f,1.15f);
                        shell.Spray(at+way*(half*.7f),across*half,way*half,foot+Vector3.up*(h*.6f),Vector3.up*.8f,Shade(j%3==0?0x8FB04C:0x7FA544,dice.Between(.80f,1.08f)),Sprig,LeafSheet.Bamboo);
                    }
                }
            }

            // Layers of drooping branches. Distant trees use fewer sides and no undersides.
            public void Conifer(Vector3 root,float height,float spread,int k,bool near,Vector3 toRoad=default,float setback=0)
            {
                int sides=near?8:5,tiers=near?6:3;
                if(near) Rod(shell,root-Vector3.up*.4f,root+Vector3.up*(height*.86f),.42f+height*.008f,0x59402E,Timber);
                float low=near?height*.17f:height*.08f;
                int rgb=k%3==0?0x35512F:k%3==1?0x2C4730:0x3D5730;
                for(int t=0;t<tiers;t++)
                {
                    float at=t/(float)tiers;
                    float y=low+(height-low)*at,r=spread*(1-.82f*at),tall=(height-low)/tiers*1.65f;
                    var tip=root+Vector3.up*Mathf.Min(height,y+tall);
                    var under=root+Vector3.up*(y+r*.34f);
                    float turn=k+t*.7f;
                    if(near && t<5) CedarTips(root+Up*y,r,turn,rgb,k*23+t,toRoad,t<2?setback:0);
                    Vector3 Rim(int i)
                    {
                        float g=turn+i*Mathf.PI*2/sides;
                        float reach=r*(.90f+.14f*Mathf.Sin(i*2.4f+turn*3));
                        return root+new Vector3(Mathf.Cos(g)*reach,y-(i%2==0?.18f:0)*r,Mathf.Sin(g)*reach);
                    }
                    for(int i=0;i<sides;i++)
                    {
                        float g=turn+i*Mathf.PI*2/sides,h=turn+(i+1)*Mathf.PI*2/sides;
                        Vector3 a=Rim(i),b=Rim(i+1);
                        shell.Quad(a,tip,tip,b);
                        shell.Crown(rgb,Needles,new Vector2(g,-.1f),new Vector2(h,.75f));
                        if(!near) continue;
                        shell.Quad(b,under,under,a);
                        shell.Crown(rgb,Needles,new Vector2(h,-1.1f),new Vector2(g,-.75f));
                    }
                }
            }

            // A cherry, a maple or a green tree in the colour of the season.
            public void Grove(Vector3 root,float size,int k,int rgb,bool far=false)
            {
                int r=rgb>>16,g=rgb>>8&255,b=rgb&255;
                bool pink=b>130,red=!pink && r>g*1.25f;
                var greens=pink?new[]{rgb,Shade(rgb,1.06f),0xF8DDE4,Shade(rgb,.94f)}:red?new[]{rgb,Shade(rgb,1.12f),Shade(rgb,.86f),0xD98A2C}:new[]{rgb,Shade(rgb,.88f),Shade(rgb,1.1f)};
                root-=Vector3.up*.15f;
                if(pink) Grow(root,Cherry,size,k,greens,far); else if(red) Grow(root,Acer,size,k,greens,far); else Grow(root,Avenue,size*.8f,k,greens,far);
            }

            // Pampas grass.
            public void Grass(Vector3 p,int k)
            {
                var dice=new Dice(k*5+1);
                for(int i=0;i<15;i++)
                {
                    float g=dice.Between(0,6.28f),r=dice.Between(.04f,.34f),h=dice.Between(.7f,1.25f);
                    var way=new Vector3(Mathf.Cos(g),0,Mathf.Sin(g));
                    var side=new Vector3(-way.z,0,way.x);
                    var foot=p+way*r;
                    var bend=foot+way*(h*.18f)+Vector3.up*(h*.72f);
                    var tip=foot+way*(h*.62f)+Vector3.up*(h*(.80f+.2f*dice.Next()));
                    trim.Quad(foot-side*.022f,bend-side*.018f,bend+side*.018f,foot+side*.022f,true);
                    trim.Quad(bend-side*.018f,tip,tip,bend+side*.018f,true);
                    trim.Coat(i%3==0?0x9C9A60:0x6E7C42,Tinted46);
                    if(i%3!=0) continue;
                    // A pale plume above the leaves.
                    var stem=foot+way*(h*.12f)+Vector3.up*(h*1.35f);
                    trim.Quad(foot-side*.010f,stem-side*.010f,stem+side*.010f,foot+side*.010f,true);
                    var end=stem+way*.16f+Vector3.up*.40f;
                    trim.Quad(stem-side*.01f,stem+Vector3.up*.2f+way*.03f-side*.07f,end,stem+Vector3.up*.12f+side*.06f,true);
                    trim.Coat(0xE6DABB,Tinted46);
                }
            }

            // A clipped hedge in a planter. On the summit a blossom tree stands in it.
            public void Planting(Vector3 p,Vector3 face,bool summit)
            {
                lot=new MarketLot(p,face,0,0,0,0,"",0);
                for(int i=0;i<6;i++) Bush(At((i-2.5f)*1.12f,.42f,.1f*(i%2)),1.02f,.80f,i*3+(int)p.x,i%2==0?0x4D6E3A:0x446434);
                if(summit) Grove(p+Vector3.up*.1f,1.42f,(int)(p.x+p.z),0xF2B4C6);
            }

            public void Hedge(Vector3 a,Vector3 sideA,Vector3 b,Vector3 sideB,int k)
            {
                float h=.86f+.10f*Mathf.Sin(k*1.7f);
                Vector3 P(Vector3 p,Vector3 s,float x,float y)=>p+s*x+Vector3.up*y;
                shell.Quad(P(a,sideA,-.80f,0),P(b,sideB,-.80f,0),P(b,sideB,-.44f,h),P(a,sideA,-.44f,h),true);
                shell.Quad(P(a,sideA,-.44f,h),P(b,sideB,-.44f,h),P(b,sideB,.44f,h),P(a,sideA,.44f,h),true);
                shell.Quad(P(a,sideA,.44f,h),P(b,sideB,.44f,h),P(b,sideB,.80f,0),P(a,sideA,.80f,0),true);
                shell.Coat(k%4==0?0x6D9440:0x5C8638,Tinted46);
            }

            public void StoneLantern(Vector3 p,Vector3 face,float size)
            {
                lot=new MarketLot(p-Vector3.up*.1f,face,0,0,0,0,"",0);
                const int stone=0x9A958A;
                Box(stone,Rubble47,0,.12f*size,0,.78f*size,.34f*size,.78f*size);
                Box(stone,Cement,0,.72f*size,0,.28f*size,.95f*size,.28f*size);
                Box(stone,Cement,0,1.24f*size,0,.66f*size,.13f*size,.66f*size);
                Box(0xFFB45E,Paper,0,1.51f*size,0,.40f*size,.42f*size,.40f*size);
                for(int i=0;i<4;i++) Box(stone,Cement,(i%2*2-1)*.21f*size,1.51f*size,(i/2*2-1)*.21f*size,.09f*size,.42f*size,.09f*size,true);
                Cap(0,1.72f*size,0,.62f*size,.10f*size,.34f*size,4,0,stone,Cement,1,2);
                Box(stone,Cement,0,2.13f*size,0,.15f*size,.2f*size,.15f*size);
            }

            // A lit board with the number of the bend.
            public void BendBoard(Vector3 p,Vector3 face,int number)
            {
                lot=new MarketLot(p,face,0,0,0,number,"",0);
                for(int s=-1;s<=1;s+=2) Box(0x7C261B,Timber,s*.86f,1.9f,0,.18f,4.2f,.18f);
                Board(At(0,2.75f,0),lot.Face,1.34f,2.15f,.22f,"一二三四五六七八九"[number]+"彎",Lightbox40,0xC2261A,true,false);
                Box(0x7C261B,Timber,0,3.92f,0,2.1f,.14f,.2f);
                Sweep(0,4.0f,-.05f,1.35f,.6f,.34f,0x2F6B5E);
                Sweep(0,4.0f,-.05f,1.35f,-.6f,.34f,0x2F6B5E);
                lamps.Glow(At(0,2.6f,1.3f),0xFFE2B8,9,15);
            }

            // Six red posts, a curved roof and a round table.
            public void Pavilion(Vector3 p,Vector3 face,float r)
            {
                lot=new MarketLot(p,face,0,0,0,0,"",0);
                Drum(0,-3.2f,0,r+.75f,3.2f,6,0x8E887C,Rubble47);
                Cap(0,0,0,r+.75f,.2f,.02f,6,0,0x8B867C,Cement,1,1);
                for(int i=0;i<6;i++)
                {
                    float a=i*Mathf.PI/3+Mathf.PI/6;
                    float x=Mathf.Sin(a)*r,z=Mathf.Cos(a)*r;
                    Box(0xA62B1E,Timber,x,1.65f,z,.26f,3.3f,.26f);
                    Box(0x9A958A,Cement,x,.14f,z,.44f,.28f,.44f);
                    if(i%2==0) Globe(At(x*.72f,2.62f,z*.72f),.25f,0xFF5A2C);
                }
                Drum(0,2.95f,0,r+.05f,.42f,6,0xFFFFFF,Beam49,3);
                Cap(0,3.3f,0,r+1.35f,.16f,1.9f,6,0,0x2F6B5E,Glazed,5,4);
                Ball(At(0,5.45f,0),new Vector3(.24f,.32f,.24f),0xD9A441,Alloy,6,4);
                Drum(0,0,0,.55f,.72f,6,0x9A958A,Cement);
                Cap(0,.72f,0,.8f,.1f,.02f,6,0,0x9A958A,Cement,1,1);
                lamps.Glow(At(0,2.5f,0),0xFFB56C,26,20);
            }
        }
    }
}
