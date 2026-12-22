using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Clockwise fan. Only the five openings and the area inside the kerbs
        // are driveable. Both racing and free drive use this collider.
        void MarketSquare()
        {
            var parent=new GameObject("Night Market / five ways").transform;
            parent.SetParent(streets,false);
            var p=MarketRoad.Centre;
            var exits=MarketRoad.Exits();
            var corners=new MarketRoad.Corner[exits.Count];
            var pavement=new Surface();
            var rail=new Surface();
            var paving=Paint("374154",18);
            for(int i=0;i<exits.Count;i++)
                corners[i]=new MarketRoad.Corner(exits[i],exits[(i+1)%exits.Count]);
            for(int i=0;i<exits.Count;i++)
            {
                var f=exits[i];var next=exits[(i+1)%exits.Count];
                var right=Vector3.Cross(Up,f);
                var left=Vector3.Cross(next,Up);
                var a=p+f*MarketRoad.Seam;
                var b=p+next*MarketRoad.Seam;
                var start=a+right*MarketRoad.HalfWidth;
                var end=b+left*MarketRoad.HalfWidth;
                pavement.Triangle(p,a-right*MarketRoad.HalfWidth,start);
                var corner=corners[i];
                var prior=corners[(i+corners.Length-1)%corners.Length];
                void Section(Vector3 x,Vector3 y,Vector3 nx,Vector3 ny)
                {
                    pavement.Triangle(p,x,y);
                    Verge(rail,x,y,nx,ny,Mathf.Min(corner.Radius-.25f,7.5f));
                    var strip=Paint(RoadWhite,Lining);
                    var h=Up*PaintLift;
                    strip.Quad(x-nx*1.54f+h,y-ny*1.54f+h,y-ny*1.4f+h,x-nx*1.4f+h,true);
                    var gutter=Paint("35404F");
                    gutter.Quad(x+h,y+h,y-ny*.6f+h,x-nx*.6f+h,true);
                }
                Section(start,corner.Start,right,right);
                int count=Mathf.CeilToInt(Mathf.Abs(corner.Sweep)/4);
                for(int j=0;j<count;j++)
                {
                    var u=corner.At((float)j/count);
                    var v=corner.At((float)(j+1)/count);
                    var n=(corner.Pivot-u).normalized;
                    Section(u,v,n,(corner.Pivot-v).normalized);
                    if(j==count/2)
                    {
                        var post=u+n*.48f;
                        Solid(Steel,post+Up*.94f,n,.22f,1.62f,.23f);
                        Solid(RoadGold,post+Up*1.53f,n,.36f,.52f,.25f,6);
                        Solid(Wall,post+Up*1.53f,n,.37f,.17f,.26f);
                        CornerMast(u,n);
                    }
                }
                Section(corner.End,end,left,left);
                // Infill is below the raised pavement and outside the collider.
                paving.Quad(p-Up*.11f,p+f*127-Up*.11f,p+(f+next)*127-Up*.11f,p+next*127-Up*.11f);
                float cross=Mathf.Max(corner.Tangent,prior.Tangent)+4;
                MarketApproach(f,cross);
            }
            pavement.JunctionUV(p);
            pavement.Build(parent,Kit.Tint("263045",21),world,true);
            rail.Build(parent,Kit.Tint("657384",Railing),world,true);
            Flush(parent,world);
        }

        // The street lamps stop at the crossings. One tall mast per corner
        // lights the open middle, the yellow box and the far kerbs.
        void CornerMast(Vector3 kerb,Vector3 n)
        {
            var root=kerb+n*1.06f;
            Solid(Wall,root+Up*.6f,n,.52f,1.1f,.52f);
            Solid("667182",root+Up*7.7f,n,.24f,15.2f,.24f);
            Solid(Steel,root+Up*15.1f-n*1.3f,n,.17f,.17f,3);
            var side=Vector3.Cross(Up,n);
            for(int j=-1;j<=1;j+=2)
            {
                var head=root+Up*14.98f-n*2.5f+side*j*.8f;
                Solid("21293D",head+Up*.1f,n,1.2f,.2f,.98f);
                Solid(CityLamps.Neutral,head-Up*.03f,n,1.06f,.07f,.84f,LampHead);
            }
            Solid("21293D",root+Up*15.08f-n*2.5f,n,2.6f,.13f,.2f);
            Lamps.Street(root+Up*14.8f-n*2.5f,kerb.y,CityLamps.Neutral,340,84);
        }

        void MarketApproach(Vector3 f,float cross)
        {
            var r=Vector3.Cross(Up,f);
            Vector3 At(float x,float d)=>MarketRoad.Centre+r*x+f*d;
            const float lane=MarketRoad.Lane;
            void Mark(float x,float d,float w,float len,string tint=RoadWhite)
            {
                var a=At(x-w*.5f,d-len*.5f)+Up*.027f;
                Paint(tint,Lining).Quad(a,a+f*len,a+f*len+r*w,a+r*w);
            }
            for(int j=-9;j<=9;j++) Mark(j*.79f,cross,.42f,3.76f);
            Mark(3.82f,cross+3.85f,7.14f,.45f);
            // Short guide lines carry the approach across the open apron.
            for(float d=cross-5.6f;d>15;d-=4.8f)
            {
                Mark(-3.78f,d,.17f,2.25f);
                Mark(3.78f,d,.17f,2.25f);
            }
            float begin=cross+3;
            float span=MarketRoad.Seam-begin;
            for(int j=-1;j<=1;j+=2)
            {
                Mark(j*.14f,begin+span*.5f,.11f,span,RoadGold);
                for(float d=begin+2;d<MarketRoad.Seam-1;d+=8)
                    Mark(j*3.78f,d,.14f,2.75f);
                for(float d=cross+9;d<MarketRoad.Seam-1;d+=16)
                    Drain(At(j*8.65f,d),f);
                MarketLight(At(j*9,cross-2.7f),r*j);
                MarketLight(At(j*9,MarketRoad.Seam-7),r*j);
            }
            // Left-hand traffic. Inbound lanes are on the right of the outward tangent.
            Street approach=CityRoads.Closest(At(0,80),out _);
            void Arrow(float x,float d,int branch)
            {
                var mat=Paint(RoadWhite,Lining);
                var z=Up*.028f;
                // No straight exit faces the descending ramp. Its two arrows
                // have a longer tail and only point toward the cross streets.
                bool ramp=approach.Level==Deck.Bypass;
                float bend=ramp?1.75f:3.88f;
                if(ramp) Mark(x,d+3.72f,.31f,4.19f);
                else
                {
                    Mark(x,d+3,.27f,5.4f);
                    mat.Triangle(At(x,d)+z,At(x-.82f,d+2.15f)+z,At(x+.82f,d+2.15f)+z);
                }
                Mark(x+branch*.49f,d+bend,.97f,.32f);
                var a=At(x+branch*1.67f,d+bend)+z;
                var b=a-r*branch*.94f;
                mat.Triangle(a,b-f*branch*.85f,b+f*branch*.85f);
            }
            // Drivers face -f. The inner lane turns to their right (-r),
            // and the outer lane turns left (+r).
            Arrow(lane*.56f,cross+10,-1);
            Arrow(lane*1.55f,cross+10,1);
            for(int j=-1;j<=1;j+=2)
            {
                var pole=At(j*9.64f,cross+2.8f);
                Solid(Steel,pole+Up*3.31f,f,.19f,6.3f,.2f);
                Solid(Steel,pole+Up*6.44f-r*j*2.72f,f,5.6f,.17f,.17f);
                var head=pole+Up*6.07f-r*j*5.3f;
                // A pair of static amber caution lamps. No simulated signal cycle.
                Solid("131C29",head,f,1.19f,.62f,.44f);
                for(int k=-1;k<=1;k+=2)
                {
                    Solid("FFAB2B",head+r*k*.27f+f*j*.236f,f,.29f,.27f,.036f,6);
                    Solid("142033",head+r*k*.27f+f*j*.31f+Up*.19f,f,.42f,.06f,.38f);
                }
                var bollard=At(j*9.4f,cross-2);
                Solid(Steel,bollard+Up*.74f,f,.33f,1.3f,.34f);
                Solid(Ice,bollard+Up*1.18f,f,.35f,.105f,.35f,6);
            }
            // One scaled exit sign on the far side, visible across the junction.
            var arm=At(-9.73f,cross+8.5f);
            var board=arm+Up*5.91f+r*5.45f;
            Solid(Steel,arm+Up*3.26f,f,.23f,6.5f,.26f);
            Solid(Steel,board-r*2.48f,f,6,.23f,.22f);
            string label=CityRoads.Name(approach.Other(MarketRoad.Node)).ToUpperInvariant();
            Solid("114669",board-f*.24f,f,7.88f,1.74f,.29f);
            Sign(label,board-f*.51f,-f,Mathf.Min(.15f,7.46f/(label.Length*6+2)),Ice);
            Solid("114669",board+f*.24f,f,7.88f,1.74f,.29f);
            Sign("NIGHT MARKET",board+f*.51f,f,.099f,Mint);
            for(int edge=-1;edge<=1;edge+=2)
                Solid(Steel,board+r*edge*3.9f,f,.13f,1.82f,.85f);
        }

    }
}
