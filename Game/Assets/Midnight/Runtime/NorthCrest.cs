using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // North Crest: a tunnel of red maples, a gorge with a waterfall and an arched bridge,
    // a gallery cut into a cliff, a lake with a pavilion on the water, and a fast road
    // along the top with the city on one side and the mist on the other.
    internal sealed partial class QuayStreets
    {
        const int Water=29,Falling=30;
        const string CrestNodes="6789";
        // The part of the lake road below the gallery, as a share of its length.
        const float ShedFrom=.455f,ShedTo=.625f;
        public const float ShedHeight=6.9f;
        static bool InShed(string id,float m,float length)=>id=="79" && m>length*ShedFrom && m<length*ShedTo;
        // Both ends of the gallery in metres, for the rain and the checks.
        public static Vector2 Shed { get { float l=CityRoads.Between('7','9').Line.Length;return new Vector2(l*ShedFrom,l*ShedTo); } }

        static Scenery CrestScene(string id,float t)
        {
            switch(id)
            {
                case "56":return Scenery.Momiji;
                case "68":return t<.17f?Scenery.Momiji:Scenery.Pampas;
                case "89":return t<.86f?Scenery.Pampas:Scenery.Pines;
                case "87":return Scenery.Bends;
                case "67":return t<.13f?Scenery.Momiji:t<.80f?Scenery.Gorge:Scenery.Shore;
                case "79":return t<.70f?Scenery.Shore:Scenery.Pines;
                default:return t<.30f?Scenery.Pines:Scenery.Forest;
            }
        }

        // Lights that show from the crest far above them.
        void Twinkle(Vector3 at,byte strength=150,bool warm=true)=>sparks.Add((at,warm?new Color32(255,186,112,strength):new Color32(214,232,255,strength)));

        void CrestRoad(Street e,Transform parent)
        {
            var l=e.Line;
            var hill=new HillProfile(e,land);
            var road=new Surface();var walls=new Surface();var barrier=new Surface();var steel=new Surface();
            var bank=Paint("223049",17);
            var gravel=Paint("4A443C",18);
            int count=hill.Count;
            bool open=e.Id=="68" || e.Id=="89" || e.Id=="79";
            for(int i=0;i<count;i++)
            {
                float a=hill.At(i),b=hill.At(i+1),middle=(a+b)*.5f,ha=l.HalfWidth(a),hb=l.HalfWidth(b);
                road.Quad(l.Lane(a,-ha),l.Lane(b,-hb),l.Lane(b,hb),l.Lane(a,ha));
                road.LaneUV(a,b,-ha,ha);
                var f=l.Forward(a);
                float bend=hill.Bend(a);
                bool deck=CityLandscape.OnBridge(e.Id,middle),shed=InShed(e.Id,middle,l.Length);
                var kind=Along(e,a);
                // Two solid lines through a bend, one broken line on the straights.
                if(Mathf.Abs(bend)>1/190f) for(int j=-1;j<=1;j+=2) Stripe(Paint(RoadGold,Lining),l,a,b,j*.16f,.12f,.040f);
                else if(i%4<2) Stripe(Paint(RoadGold,Lining),l,a,b,0,.14f,.040f);
                for(int s=0;s<2;s++)
                {
                    int j=s*2-1;
                    Vector3 p=l.Lane(a,ha*j),q=l.Lane(b,hb*j),outA=l.Side(a)*j,outB=l.Side(b)*j;
                    var lift=Up*.036f;
                    Paint(RoadWhite,Lining).Quad(p-outA*1.02f+lift,q-outB*1.02f+lift,q-outB*.88f+lift,p-outA*.88f+lift,true);
                    bool wall=hill.Walled[s][i] && hill.Walled[s][i+1];
                    float ya=hill.Height[s][i],yb=hill.Height[s][i+1];
                    if(i==0 || i==count-1)
                    {
                        // Seal the shoulder where the round junction joins the rail.
                        var seal=i==0?p:q;
                        var end=seal+(i==0?outA:outB)*6;
                        walls.Quad(seal,end,end+Up*1.12f,seal+Up*1.12f,true);
                        walls.Coat(0x807C70,Rubble);
                    }
                    if(shed && j>0) { barrier.Quad(p,q,q+Up*2.4f,p+Up*2.4f,true);continue; }
                    if(wall && !deck)
                    {
                        walls.Quad(p,q,q+Up*yb,p+Up*ya,true);
                        walls.Coat(0x7C7A6A,Rubble);
                        walls.Course(p,q,a,b);
                        Vector3 ca=p+Up*ya,cb=q+Up*yb,na=ca+outA*.45f,nb=cb+outB*.45f;
                        walls.Quad(ca,cb,nb,na,true);
                        walls.Coat(0x86876F,Rubble);
                        var fa=l.Lane(a,BankEnd*j);fa.y=land.Elevation(fa)-.12f;
                        var fb=l.Lane(b,BankEnd*j);fb.y=land.Elevation(fb)-.12f;
                        bank.Quad(na,nb,fb,fa,true);
                        foreach(bool first in new[]{true,false})
                        {
                            if(hill.Walled[s][first?Mathf.Max(0,i-1):Mathf.Min(count,i+2)]) continue;
                            var near=first?na:nb;var far=first?fa:fb;
                            var foot=near-Up*((first?ya:yb)+.8f);
                            bank.Quad(near,far,far-Up*.6f,foot,true);
                            walls.Quad(foot,near,first?ca:cb,(first?p:q)-Up*.8f,true);
                            walls.Coat(0x7C7A6A,Rubble);
                        }
                    }
                    else
                    {
                        barrier.Quad(p,q,q+Up*1.12f,p+Up*1.12f,true);
                        if(!deck)
                        {
                            if(open) PipeRail(steel,p,q,outA,outB,f,i); else GuardRail(steel,p,q,outA,outB,f,i);
                            Vector3 ma=p+outA*2.2f-Up*.16f,mb=q+outB*2.2f-Up*.16f,oa=p+outA*6.6f-Up*.84f,ob=q+outB*6.6f-Up*.84f;
                            gravel.Quad(p-Up*.03f,q-Up*.03f,mb,ma,true);
                            bank.Quad(ma,mb,ob,oa,true);
                        }
                    }
                    if(i%2==0) Solid(j<0?Honey:Coral,wall?p-outA*.08f+Up*.84f:p-outA*.03f+Up*.63f,f,.13f,.13f,.05f,Reflector);
                    // Boards on the outside of a tight bend point the way round.
                    if(Mathf.Abs(bend)>1/128f && i%3==0 && j==(bend>0?-1:1) && !deck && !shed)
                        for(int way=-1;way<=1;way+=2)
                        {
                            var n=(-f*way*.82f-outA*.57f).normalized;
                            Chevron(p+outA*(wall?.22f:.5f)+f*way*.09f+Up*((wall?ya:1.0f)+.62f),n,bend*way>0?1:-1);
                        }
                    if(deck || shed || a<118 || b>l.Length-118) continue;
                    CrestLamps(e,kind,i,j,p+outA*(wall?.22f:.46f)+Up*(wall?ya:-.05f),-outA,f,p.y,wall);
                }
            }
            var plain=Kit.Tint("FFFFFF",24);
            road.Build(parent,Kit.Tint(RoadColour(e),20),world,true);
            walls.Build(parent,plain,world,true);
            barrier.Barrier(parent,world);
            steel.Build(parent,plain,world);
            DirectionSigns(e);
            Flush(parent,world);
            PlantCrest(hill,parent);
            if(e.Id=="79") Gallery(hill,parent);
            if(e.Id=="67") GorgeBridge(hill,parent);
        }

        // The top of the mountain stays dark for the view: low lights at the edge and few posts.
        void CrestLamps(Street e,Scenery kind,int i,int j,Vector3 foot,Vector3 inward,Vector3 f,float ground,bool wall)
        {
            int s=(j+1)/2;
            switch(kind)
            {
                case Scenery.Pampas:
                    if(i%5==2+s && !wall) EdgeLight(foot,inward,f);
                    if((i+s*12)%24==6) { HillLamp(foot,inward,f,ground);Twinkle(foot+Up*5,120); }
                    break;
                case Scenery.Bends:
                    if((i+s*9)%18==4) { HillLamp(foot,inward,f,ground);Twinkle(foot+Up*5,190); }
                    break;
                case Scenery.Shore:
                    if(i%5==2 && !wall) EdgeLight(foot,inward,f);
                    if((i+s*7)%14==4 && j>0) { HillLamp(foot,inward,f,ground);Twinkle(foot+Up*5,170); }
                    break;
                case Scenery.Momiji:
                    if((i+s*6)%12==4) HillLamp(foot,inward,f,ground);
                    break;
                default:
                    if((i+s*6)%12==4) { HillLamp(foot,inward,f,ground);Twinkle(foot+Up*5,150); }
                    break;
            }
        }

        // A knee-high post with a hooded light. It shows the edge and leaves the view free.
        void EdgeLight(Vector3 foot,Vector3 inward,Vector3 f)
        {
            Solid("2E3134",foot+Up*.52f,f,.15f,1.04f,.15f);
            Solid("2E3134",foot+Up*1.10f+inward*.05f,f,.26f,.07f,.30f);
            Solid(CityLamps.Warm,foot+Up*1.0f+inward*.05f,f,.17f,.10f,.21f,LampHead);
            Lamps.Glow(foot+Up*.95f+inward*.32f,CityLamps.Warm,9,15);
        }

        // Two slim white pipes on round posts.
        void PipeRail(Surface steel,Vector3 p,Vector3 q,Vector3 outA,Vector3 outB,Vector3 f,int i)
        {
            for(int k=0;k<2;k++)
            {
                float y=.48f+k*.42f;
                Vector3 a=p+outA*.06f+Up*y,b=q+outB*.06f+Up*y;
                steel.Quad(a-Up*.045f,a+Up*.045f,b+Up*.045f,b-Up*.045f,true);
                steel.Quad(a-outA*.045f,a+outA*.045f,b+outB*.045f,b-outB*.045f,true);
            }
            steel.Coat(0xD2D3CC,MarketBuilder.Alloy);
            steel.Box(p+outA*.10f+Up*.46f,f,new Vector3(.09f,.98f,.09f));
            steel.Coat(0xC6C8C2,MarketBuilder.Alloy);
        }

        // ----- Planting beside the roads -----

        static readonly int[] Reds={0xC6321A,0xD9551C,0xB3261A,0xE07A22,0xCB3E1E,0xE39A2E};

        void PlantCrest(HillProfile hill,Transform parent)
        {
            var finish=Kit.Tint("FFFFFF",24);
            var e=hill.Road;var l=hill.Line;
            var detail=new GameObject("Crest / small plants").transform;
            detail.SetParent(parent,false);
            fine.Add(detail.gameObject);
            var b=new MarketBuilder(Lamps);
            void Finish()
            {
                b.shell.Build(parent,finish,world,false,LargeLayer);
                b.trim.Build(detail,finish,world,false,SmallLayer);
                b.Renew();
            }
            bool Spot(float m,int side,float off,out Vector3 p)
            {
                p=l.Lane(m,side*off);
                p.y=hill.Ground(m,side,off);
                if(CityLandscape.Reserved(p,3) || CityLandscape.OnBridge(e.Id,m,5)) return false;
                if(e.Id=="79" && m>l.Length*ShedFrom-5 && m<l.Length*ShedTo+5) return false;
                foreach(char id in e.Id) if((CityRoads.Node(id)-p).sqrMagnitude<127*127) return false;
                return NearestRoad(p,out _,out _)>off-1.6f;
            }
            int step=0;
            float next=170;
            for(float m=112;m<hill.Length-112;m+=2.1f,step++)
            {
                if(m>next) { Finish();next+=62; }
                var kind=Along(e,m);
                float half=l.HalfWidth(m);
                for(int side=-1;side<=1;side+=2)
                {
                    int k=step*2+(side+1)/2;
                    var dice=new Dice(k*37+e.Id[0]*911+e.Id[1]*57);
                    var inward=l.Side(m)*-side;
                    bool uphill=hill.Walled[side<0?0:1][Mathf.Clamp(Mathf.RoundToInt((m-98)/(hill.Length-196)*hill.Count),0,hill.Count)];
                    float Off(float a,float c)=>half+dice.Between(a,c);
                    Vector3 p;
                    if((kind==Scenery.Shore || kind==Scenery.Momiji || kind==Scenery.Gorge) &&
                        (step+side+1)%8<3 && Spot(m,side,half+1.72f+.34f*(k%3),out p))
                        b.Wildflowers(p,k,kind==Scenery.Momiji);
                    switch(kind)
                    {
                        case Scenery.Momiji:
                            if(step%2==0 && Spot(m,side,Off(1.4f,5),out p)) b.Shrub(p,dice.Between(.3f,.62f),k,k%5==0?0x9A4A22:k%3==0?0x52663A:0x3E5632);
                            if(step%4==(side>0?0:2) && Spot(m,side,Off(2.5f,3.2f),out p))
                            {
                                b.Arbour(p,dice.Between(1.12f,1.32f),k,Reds[(k/2+k/14)%6]);
                                if(step%8<4) Lamps.Glow(p+Up*.6f+inward*2.1f,"FFBE80",24,22);
                            }
                            if(step%8==(side>0?2:6) && Spot(m,side,half+1.6f,out p)) { b.StoneLantern(p,inward,1.05f);Lamps.Glow(p+Up*1.75f+inward*.35f,"FFB866",12,15); }
                            if(step%5==(side>0?1:3) && Spot(m,side,Off(9,16),out p)) b.Grove(p,dice.Between(1.7f,2.2f),k+3,Reds[(k+2)%6],true);
                            if(step%6==4 && Spot(m,side,Off(12,20),out p)) b.Sugi(p,dice.Between(17,24),dice.Between(2.4f,3.1f),k,1);
                            break;
                        case Scenery.Pampas:
                            if(Spot(m,side,Off(1.1f,3.2f),out p)) b.Pampas(p,1,k);
                            if(Spot(m,side,Off(3,7),out p)) b.Pampas(p,1.15f,k+3);
                            if(step%2==0 && Spot(m,side,Off(6,13),out p)) b.Pampas(p,1.3f,k+5);
                            // Groups of wind-bent pines with wide gaps between them.
                            if(step%31<7 && step%31%3==(side>0?0:1) && step/31%2==(side>0?0:1) && Spot(m,side,Off(4.6f,12),out p)) b.Pine(p,dice.Between(6.4f,10.5f),l.Forward(m)*.7f+inward*.5f,k);
                            if(step%17==9 && Spot(m,side,Off(4,9),out p)) b.Crag(p,dice.Between(.7f,1.7f),k);
                            break;
                        case Scenery.Bends:
                            if(Spot(m,side,Off(1.3f,5.5f),out p)) { if(k%3==0) b.Shrub(p,dice.Between(.35f,.8f),k,k%9==0?0x9A4A22:0x47603A); else b.Pampas(p,.9f,k); }
                            // Lantern posts draw every hairpin as a line of light.
                            if(step%5==1 && !uphill && Spot(m,side,half+1.2f,out p)) { b.LanternPost(p,inward,k);Lamps.Glow(p+Up*1.7f+inward*.3f,"FFB45E",13,16);Twinkle(p+Up*1.8f,140); }
                            if(uphill && step%7==3 && Spot(m,side,Off(5,9),out p)) { b.Grove(p,dice.Between(1.3f,1.7f),k,Reds[k%6]);if(k%2==0) Lamps.Glow(p+Up*.7f+inward*1.6f,"FFBE80",14,17); }
                            break;
                        case Scenery.Gorge:
                            if(Spot(m,side,Off(1.3f,4.8f),out p)) { if(k%2==0) b.Shrub(p,dice.Between(.35f,.85f),k,k%5==0?0x9A4A22:0x3E5A34); else b.Fern(p,dice.Between(.5f,.9f),k); }
                            // Only low plants stand where the road looks at the falls.
                            if(step%6==(side>0?0:3) && Spot(m,side,Off(2.8f,5.2f),out p) && !CityLandscape.HidesFalls(p,9)) { b.Grove(p,dice.Between(1.4f,1.9f),k,Reds[(k/3)%6]);if(step%12<6) Lamps.Glow(p+Up*.7f+inward*1.6f,"FFBE80",15,18); }
                            if(step%5==2 && Spot(m,side,Off(8,16),out p) && !CityLandscape.HidesFalls(p,28)) b.Sugi(p,dice.Between(19,28),dice.Between(2.3f,3.1f),k,1);
                            if(step%13==5 && Spot(m,side,Off(2,6),out p)) b.Crag(p,dice.Between(.7f,1.6f),k);
                            break;
                        case Scenery.Shore:
                            if(Spot(m,side,Off(1.2f,4.6f),out p)) { if(k%3==0) b.Shrub(p,dice.Between(.3f,.7f),k,0x44603A); else b.Pampas(p,.85f,k); }
                            if(side<0)
                            {
                                // A few pines frame the lake and leave most of it open.
                                if(step%23==5 && Spot(m,side,Off(4.5f,8),out p)) b.Pine(p,dice.Between(7,10),inward,k);
                                if(step%19==11 && Spot(m,side,Off(3,8),out p)) b.Crag(p,dice.Between(.6f,1.4f),k);
                            }
                            else
                            {
                                if(step%6==1 && Spot(m,side,Off(3,6),out p)) { b.Grove(p,dice.Between(1.4f,1.9f),k,Reds[(k/3+1)%6]);if(step%12<6) Lamps.Glow(p+Up*.7f+inward*1.6f,"FFBE80",15,18); }
                                if(step%4==3 && Spot(m,side,Off(8,17),out p)) b.Sugi(p,dice.Between(18,27),dice.Between(2.3f,3.1f),k,1);
                            }
                            break;
                        case Scenery.Pines:
                            if(Spot(m,side,Off(1.2f,5),out p)) { if(k%2==0) b.Pampas(p,.9f,k); else b.Shrub(p,dice.Between(.3f,.7f),k,0x3E5A34); }
                            if(step%6==(side>0?0:3) && Spot(m,side,Off(3.4f,8),out p)) b.Pine(p,dice.Between(8,13),inward,k);
                            if(step%5==2 && Spot(m,side,Off(8,16),out p)) b.Sugi(p,dice.Between(16,24),dice.Between(2.3f,3),k,1);
                            break;
                        case Scenery.Forest:
                            if(Spot(m,side,Off(1.3f,4.6f),out p)) { if(k%3==0) b.Fern(p,dice.Between(.5f,.9f),k); else b.Shrub(p,dice.Between(.3f,.8f),k,0x3A5230); }
                            if(step%3==(side>0?0:1) && Spot(m,side,Off(3.2f,6.4f),out p)) b.Sugi(p,dice.Between(22,31),dice.Between(2.3f,3.1f),k,2);
                            if(step%2==0 && Spot(m,side,Off(7.4f,15),out p)) b.Sugi(p,dice.Between(20,30),dice.Between(2.3f,3.2f),k+5,1);
                            break;
                    }
                }
            }
            Finish();
            // Fallen leaves gather at the edges below the maples.
            if(e.Id=="56" || e.Id=="67" || e.Id=="68") { Drift(hill);Flush(detail,world); }
        }

        void Drift(HillProfile hill)
        {
            var l=hill.Line;
            var dice=new Dice(907+hill.Road.Id[1]);
            var tones=new[]{"C8401E","E0862A","A83018","D9A23C"};
            for(float m=118;m<l.Length-118;m+=.26f)
            {
                var kind=Along(hill.Road,m);
                if(kind!=Scenery.Momiji && (kind!=Scenery.Gorge || dice.Chance(.72f))) continue;
                float edge=l.HalfWidth(m)-.2f-4.4f*dice.Next()*dice.Next();
                if(dice.Chance(.5f)) edge=-edge;
                float turn=dice.Between(0,6.28f),size=dice.Between(.05f,.105f);
                var p=l.Lane(m,edge)+Up*.024f;
                var u=new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn))*size;var v=new Vector3(-u.z,0,u.x)*.8f;
                Paint(tones[dice.Pick(4)],Lining).Quad(p-u,p+v,p+u,p-v,true);
            }
        }

        // ----- The gallery in the cliff -----

        // A concrete roof keeps falling stones off the road. Columns stand on the lake side.
        void Gallery(HillProfile hill,Transform parent)
        {
            var l=hill.Line;
            var s=new Surface();
            var bank=Paint("223049",17);
            var b=new MarketBuilder(Lamps);
            int first=-1,last=-1;
            for(int i=0;i<hill.Count;i++) if(InShed("79",(hill.At(i)+hill.At(i+1))*.5f,l.Length)) { if(first<0) first=i;last=i; }
            const int concrete=0xA6A298,dark=0x8B887F;
            const float high=ShedHeight;
            for(int i=first;i<=last;i++)
            {
                float a=hill.At(i),c=hill.At(i+1);
                Vector3 f=l.Forward(a),sa=l.Side(a),sc=l.Side(c);
                Vector3 P(float m,Vector3 side,float x,float y)=>l.At(m)+side*x+Up*y;
                float ha=l.HalfWidth(a);
                float lip=-ha-2.1f,back=ha;
                // The wall below the mountain, with a darker foot.
                s.Quad(P(a,sa,back,0),P(c,sc,back,0),P(c,sc,back,1.1f),P(a,sa,back,1.1f),true);s.Coat(dark,MarketBuilder.Cement);
                s.Quad(P(a,sa,back,1.1f),P(c,sc,back,1.1f),P(c,sc,back,high),P(a,sa,back,high),true);s.Coat(concrete,MarketBuilder.Cement);
                // Ceiling, edge and roof.
                s.Quad(P(a,sa,lip,high),P(c,sc,lip,high),P(c,sc,back,high),P(a,sa,back,high),true);s.Coat(0x9A968C,MarketBuilder.Cement);
                s.Quad(P(a,sa,lip,high-.35f),P(c,sc,lip,high-.35f),P(c,sc,lip,high+1.0f),P(a,sa,lip,high+1.0f),true);s.Coat(concrete,MarketBuilder.Cement);
                s.Quad(P(a,sa,lip,high-.35f),P(c,sc,lip,high-.35f),P(c,sc,lip+.7f,high-.35f),P(a,sa,lip+.7f,high-.35f),true);s.Coat(concrete,MarketBuilder.Cement);
                // Earth and grass from the roof up to the hillside.
                Vector3 ea=l.Lane(a,41),ec=l.Lane(c,41),ma=P(a,sa,back+7,high+3.2f),mc=P(c,sc,back+7,high+3.2f);
                ea.y=Mathf.Max(land.Elevation(ea)-.2f,ma.y+1);ec.y=Mathf.Max(land.Elevation(ec)-.2f,mc.y+1);
                bank.Quad(P(a,sa,lip+.2f,high+.95f),P(c,sc,lip+.2f,high+.95f),mc,ma,true);
                bank.Quad(ma,mc,ec,ea,true);
                bool end=i==first || i==last;
                if((i-first)%2==0 || i==last)
                {
                    float m=i==last?c-.35f:a+.35f;var side=l.Side(m);
                    // A column that leans out a little, its foot and the beam across the road.
                    Vector3 foot=P(m,side,-ha-1.0f,-.5f),top=P(m,side,-ha-1.45f,high);
                    s.Box((foot+top)*.5f,f,new Vector3(.62f,high+.5f,.70f));s.Coat(concrete,MarketBuilder.Cement);
                    s.Box(P(m,side,-ha-1.2f,-.9f),f,new Vector3(1.6f,1.8f,1.5f));s.Coat(dark,MarketBuilder.Cement);
                    s.Box(P(m,side,(back+lip)*.5f,high-.28f),f,new Vector3(back-lip,.56f,.46f));s.Coat(0x94908A,MarketBuilder.Cement);
                    if(!end && (i-first)%4==0)
                    {
                        // Warm light runs up the wall and across the ceiling.
                        var lamp=P(m+3,side,back-.32f,high-1.5f);
                        s.Box(lamp,f,new Vector3(.24f,.30f,2.2f));s.Coat(0x33363A,MarketBuilder.Alloy);
                        Solid(CityLamps.Warm,lamp-side*.15f,f,.06f,.18f,2.0f,LampHead);
                        Lamps.Glow(lamp-side*.9f-Up*.2f,"FFC58A",62,27);
                        Twinkle(P(m,side,lip,high-1),210);
                    }
                    // Low lights between the columns.
                    if(!end && (i-first)%4==2)
                    {
                        var low=P(m+3,side,-ha-1.0f,.35f);
                        Solid(CityLamps.Warm,low,f,.10f,.10f,.7f,LampHead);
                        Lamps.Glow(low+side*.5f+Up*.2f,"FFC58A",10,14);
                    }
                }
                // Ivy and small maples hang over the edge.
                var dice=new Dice(i*71+13);
                if(dice.Chance(.72f)) b.Trail(P(a,sa,lip-.05f,high+1.0f),sa*-1,dice.Between(.7f,2.4f),i);
                if(i%2==0) b.Shrub(P(a,sa,lip+dice.Between(.8f,3),high+1.1f),dice.Between(.4f,.9f),i,i%6==0?0x9A4A22:0x47603A);
                if((i-first)%7==3) b.Grove(P(a,sa,lip+dice.Between(4,8),high+1.8f),dice.Between(.9f,1.3f),i,Reds[i%6]);
                if((i-first)%3==1) { var tree=l.Lane(a,dice.Between(24,38));tree.y=Mathf.Lerp(ma.y,ea.y,.45f);b.Sugi(tree,dice.Between(12,19),dice.Between(2.2f,2.9f),i,1); }
                if(!end) continue;
                // The portal: a deep frame, wing walls and stone at the mountain side.
                float g=i==first?a:c,way=i==first?-1:1;var across=l.Side(g);var face=l.Forward(g)*way;
                s.Box(P(g,across,(back+lip)*.5f,high+.35f)+face*.35f,f,new Vector3(back-lip+1.6f,1.7f,1.1f));s.Coat(concrete,MarketBuilder.Cement);
                s.Box(P(g,across,-ha-1.35f,high*.5f-.4f)+face*.35f,f,new Vector3(1.3f,high+.8f,1.3f));s.Coat(concrete,MarketBuilder.Cement);
                s.Box(P(g,across,back+1.7f,high*.5f+.4f)+face*.35f,f,new Vector3(3.4f,high+1.6f,1.3f));s.Coat(concrete,MarketBuilder.Cement);
                Vector3 ra=P(g,across,back+3.2f,-.4f)+face*.4f,rb=l.Lane(g,29);rb.y=land.Elevation(rb)-1;rb+=face*2;
                s.Quad(ra,rb,new Vector3(rb.x,P(g,across,0,high+4.6f).y,rb.z),ra+Up*(high+2.4f),true);s.Coat(0x7C7A6A,Rubble);
                bank.Quad(P(g,across,lip+.2f,high+.95f),P(g,across,back+7,high+3.2f),P(g,across,back+7,high-1),P(g,across,lip+.2f,high-.2f),true);
                bank.Quad(P(g,across,back+3,high+2.2f),P(g,across,back+7,high+3.2f),i==first?ea:ec,rb,true);
                for(int k=0;k<5;k++) b.Shrub(P(g,across,lip+2+k*4.6f,high+1.4f+k*.35f),dice.Between(.6f,1.1f),i+k,k%2==0?0x9A4A22:0x47603A);
            }
            var plain=Kit.Tint("FFFFFF",24);
            s.Build(parent,plain,world);
            b.shell.Build(parent,plain,world,false,LargeLayer);
            b.trim.Build(parent,plain,world,false,SmallLayer);
            Flush(parent,world);
        }

        // ----- The bridge over the gorge -----

        // A vermilion steel arch below the road, with lanterns on the parapets.
        void GorgeBridge(HillProfile hill,Transform parent)
        {
            var l=hill.Line;
            var s=new Surface();
            const int red=0xB5341F,deep=0x8C2616,bronze=0x8A7A52;
            float from=CityLandscape.Span.x-2,to=CityLandscape.Span.y+2,half=l.HalfWidth((from+to)*.5f);
            const float walk=2.6f;
            int parts=Mathf.CeilToInt((to-from)/4);
            var paving=Paint("6E6A62",18);
            for(int i=0;i<parts;i++)
            {
                float a=Mathf.Lerp(from,to,(float)i/parts),b=Mathf.Lerp(from,to,(i+1f)/parts);
                var f=l.Forward((a+b)*.5f);
                Vector3 P(float m,float x,float y)=>l.Lane(m,x)+Up*y;
                float w=half+walk;
                s.Quad(P(a,-w,-1.0f),P(b,-w,-1.0f),P(b,w,-1.0f),P(a,w,-1.0f),true);s.Coat(0x6A5148,MarketBuilder.Alloy);
                for(int j=-1;j<=1;j+=2)
                {
                    // A footway outside the rail, the red edge beam and its bronze line.
                    paving.Quad(P(a,j*half,.02f),P(b,j*half,.02f),P(b,j*w,.02f),P(a,j*w,.02f),true);
                    s.Quad(P(a,j*w,-1.45f),P(b,j*w,-1.45f),P(b,j*w,.20f),P(a,j*w,.20f),true);s.Coat(red,MarketBuilder.Alloy);
                    s.Quad(P(a,j*(w+.02f),-.28f),P(b,j*(w+.02f),-.28f),P(b,j*(w+.02f),-.14f),P(a,j*(w+.02f),-.14f),true);s.Coat(bronze,MarketBuilder.Alloy);
                    // Kerb rail beside the lanes, then the tall parapet at the edge.
                    for(int k=0;k<2;k++)
                    {
                        Vector3 u=P(a,j*(half+.06f),.40f+k*.34f),v=P(b,j*(half+.06f),.40f+k*.34f);
                        s.Quad(u-Up*.05f,u+Up*.05f,v+Up*.05f,v-Up*.05f,true);
                    }
                    s.Coat(red,MarketBuilder.Alloy);
                    s.Box(P(a,j*(half+.12f),.40f),f,new Vector3(.12f,.80f,.12f));s.Coat(deep,MarketBuilder.Alloy);
                    foreach(float y in new[]{.42f,.80f,1.18f})
                    {
                        Vector3 u=P(a,j*(w-.12f),y),v=P(b,j*(w-.12f),y);
                        float thick=y>1?.075f:.045f;
                        s.Quad(u-Up*thick,u+Up*thick,v+Up*thick,v-Up*thick,true);
                        s.Quad(u-l.Side(a)*thick,u+l.Side(a)*thick,v+l.Side(b)*thick,v-l.Side(b)*thick,true);
                    }
                    s.Coat(red,MarketBuilder.Timber);
                    var post=P(a,j*(w-.12f),.66f);
                    s.Box(post,f,new Vector3(.22f,1.32f,.22f));s.Coat(red,MarketBuilder.Timber);
                    if(i%3!=1)
                    {
                        // A bronze cap in the shape of an onion.
                        s.Box(post+Up*.72f,f,new Vector3(.26f,.12f,.26f));s.Box(post+Up*.84f,f,new Vector3(.20f,.16f,.20f));s.Box(post+Up*.97f,f,new Vector3(.09f,.14f,.09f));
                        s.Coat(0xA9925A,MarketBuilder.Alloy);
                        continue;
                    }
                    s.Box(post+Up*1.0f,f,new Vector3(.12f,.80f,.12f));s.Coat(0x2B2A2C,MarketBuilder.Timber);
                    s.Box(post+Up*1.62f,f,new Vector3(.40f,.50f,.40f));s.Coat(0xFFC27A,MarketBuilder.Paper);
                    Tier(post+Up*1.90f,f,.42f,.06f,.22f,4,"27343A");
                    Lamps.Glow(post+Up*1.62f-l.Side(a)*(j*.5f),"FFBC72",30,24);
                    Twinkle(post+Up*1.7f,180);
                }
            }
            // The arch: two box ribs, posts up to the deck and ties between them.
            float centre=(from+to)*.5f;
            const float reach=46,rise=16.5f;
            const int cuts=22;
            Vector3 Rib(float t,int j) { float x=t*reach;return l.Lane(centre+x,j*7.2f)+Up*(-2.6f-rise*t*t+l.At(centre).y-l.At(centre+x).y); }
            for(int i=0;i<cuts;i++)
            {
                float t=2f*i/cuts-1,u=2f*(i+1)/cuts-1;
                for(int j=-1;j<=1;j+=2)
                {
                    Vector3 a=Rib(t,j),b=Rib(u,j),side=l.Side(centre)*.55f,up=Up*Mathf.Lerp(.75f,1.15f,Mathf.Abs(t));
                    s.Quad(a-side-up,b-side-up,b-side+up,a-side+up,true);s.Quad(a+side-up,b+side-up,b+side+up,a+side+up,true);
                    s.Quad(a-side+up,b-side+up,b+side+up,a+side+up,true);s.Quad(a-side-up,b-side-up,b+side-up,a+side-up,true);
                    s.Coat(red,MarketBuilder.Alloy);
                    if(i%2==0 && Mathf.Abs(t)>.2f)
                    {
                        float m=centre+t*reach,top=l.At(m).y-1.4f;
                        s.Box(new Vector3(a.x,(a.y+top)*.5f,a.z),l.Forward(m),new Vector3(.52f,Mathf.Max(.2f,top-a.y),.52f));s.Coat(red,MarketBuilder.Alloy);
                    }
                }
                if(i%2!=0) continue;
                Vector3 c=Rib(t,-1),d=Rib(t,1),e=Rib(Mathf.Min(1,2f*(i+2)/cuts-1),1);
                s.Quad(c-Up*.3f,d-Up*.3f,d+Up*.3f,c+Up*.3f,true);
                s.Quad(c-Up*.12f,e-Up*.12f,e+Up*.12f,c+Up*.12f,true);
                s.Coat(deep,MarketBuilder.Alloy);
            }
            for(int way=-1;way<=1;way+=2)
            {
                var foot=(Rib(way,-1)+Rib(way,1))*.5f;
                s.Box(foot-Up*3.4f+l.Forward(centre)*(way*2.4f),l.Forward(centre),new Vector3(19,8,6));s.Coat(0x807C70,Rubble);
                // Stone abutments carry both ends of the deck.
                var end=l.At(way<0?from:to);
                s.Box(end-Up*7+l.Forward(centre)*(way*3),l.Forward(centre),new Vector3((half+walk)*2+.6f,12,7));s.Coat(0x807C70,Rubble);
                for(int j=-1;j<=1;j+=2)
                {
                    // Lights at the springing shine up along the ribs.
                    var lamp=Rib(way*.94f,j)+Up*1.6f-l.Forward(centre)*(way*3)+l.Side(centre)*(j*2.4f);
                    Lamps.Glow(lamp,"FFB070",190,52);
                    var pillar=l.Lane(way<0?from-1.4f:to+1.4f,j*(half+walk-.2f));
                    s.Box(pillar+Up*1.5f,l.Forward(centre),new Vector3(1.1f,3.4f,1.1f));s.Coat(0x8E8A7E,Rubble);
                    s.Box(pillar+Up*3.3f,l.Forward(centre),new Vector3(1.35f,.22f,1.35f));s.Coat(0xA39D90,MarketBuilder.Cement);
                    s.Box(pillar+Up*3.85f,l.Forward(centre),new Vector3(.62f,.86f,.62f));s.Coat(0xFFC27A,MarketBuilder.Paper);
                    Tier(pillar+Up*4.3f,l.Forward(centre),.66f,.08f,.36f,4,"27343A");
                    Lamps.Glow(pillar+Up*3.9f-l.Side(centre)*(j*.8f),"FFBC72",48,30);
                }
            }
            s.Build(parent,Kit.Tint("FFFFFF",24),world);
            Flush(parent,world);
        }
    }
}
