using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        readonly List<Vector3> crowns=new List<Vector3>();
        readonly List<(Vector3 at,Vector3 face,bool summit)> hedges=new List<(Vector3,Vector3,bool)>();
        // A ring of lamps hangs on wires over Garage Quay, where the street lamps at the rim
        // do not reach. The whole width below stays open to drive.
        void LightRing(Vector3 centre)
        {
            const float radius=33,high=13.2f,mast=17;
            const int count=8;
            string lamp=CityLamps.Neutral;
            Vector3 Around(float turn,float r,float h)=>centre+Quaternion.Euler(0,turn,0)*Vector3.forward*r+Up*h;
            for(int i=0;i<count;i++)
            {
                float turn=i*360f/count+22.5f;
                Vector3 at=Around(turn,radius,high),next=Around(turn+360f/count,radius,high),mid=(at+next)*.5f-Up*.5f;
                Beam(at+Up*.45f,mid+Up*.45f,.022f,Steel);
                Beam(mid+Up*.45f,next+Up*.45f,.022f,Steel);
                var f=(centre+Up*high-at).normalized;
                Solid("21293D",at+Up*.16f,f,1.5f,.22f,.62f);
                Solid(lamp,at+Up*.02f,f,1.24f,.07f,.46f,LampHead);
                Lamps.Street(at-Up*.1f,centre.y,lamp,250,60);
                // Every other lamp hangs from a mast behind the rail.
                if(i%2==1) continue;
                var foot=Around(turn,104,1.2f);
                Solid(Steel,foot+Up*mast*.5f,f,.36f,mast,.36f);
                var top=foot+Up*(mast-.3f);
                Vector3 low=Vector3.Lerp(top,at+Up*.45f,.55f)-Up*.7f;
                Beam(top,low,.026f,Steel);
                Beam(low,at+Up*.45f,.026f,Steel);
                // Across the ring to a single lamp over the middle.
                Beam(at+Up*.45f,centre+Up*(high+.05f),.022f,Steel);
            }
            Solid("21293D",centre+Up*(high-.24f),Vector3.forward,.9f,.24f,.9f);
            Solid(lamp,centre+Up*(high-.38f),Vector3.forward,.74f,.07f,.74f,LampHead);
            Lamps.Street(centre+Up*(high-.5f),centre.y,lamp,270,60);
        }

        void Streetside(char node,Vector3 centre,List<Vector3> exits)
        {
            bool ridge="ABCJNOPZ56789".Contains(node),crest=CrestNodes.IndexOf(node)>=0,neon=CyberLayout.Nodes.IndexOf(node)>=0,pass=crest || neon || PassNodes.IndexOf(node)>=0;
            bool harbour="GHILQRSTUVXYW".Contains(node);
            var accent=ridge?Honey:harbour?Mint:Pink;
            var concrete=Paint("364359",18);
            var kerb=Paint("8996A9");
            var trim=Paint(accent,Reflector);
            // Raised pavement beyond the rails. Leave the full width of every
            // opening and its sight triangle clear in both directions.
            if(crest) CrestRim(node,centre,exits);
            else if(neon) CyberRim(node,centre,exits);
            else if(pass) PassRim(node,centre,exits);
            for(int i=0;i<72 && !pass;i++)
            {
                Vector3 a=Quaternion.Euler(0,i*5,0)*Vector3.forward;
                Vector3 b=Quaternion.Euler(0,i*5+5,0)*Vector3.forward;
                var f=(a+b).normalized;
                if(exits.Exists(v=>Vector3.Dot(v,f)>.965f)) continue;
                if(Overlook(node,i*5+2.5f)) { ViewDeck(centre,a,b,i);continue; }
                var p=centre+a*99.9f+Up*1.3f;
                var q=centre+b*99.9f+Up*1.3f;
                concrete.Quad(p,p+a*14,q+b*14,q);
                kerb.Quad(p,q,q-Up*1.28f,p-Up*1.28f,true);
                trim.Quad(p-a*.06f,q-b*.06f,q-b*.06f-Up*.18f,p-a*.06f-Up*.18f,true);
                var pivot=centre+f*106;
                var side=Vector3.Cross(Up,f);
                // Ridge Heights has no light boxes or huts on its pavements.
                bool quiet="ABC".Contains(node) || harbour;
                if(i%3==1)
                {
                    Solid(Steel,pivot+Up*5,f,.28f,8,.28f);
                    Solid(Steel,pivot+Up*9.1f-f*.7f,f,.16f,.14f,1.9f);
                    Solid(NodeLamp(node),pivot+Up*9-f*1.7f,f,1.5f,.12f,.62f,LampHead);
                    Lamps.Street(pivot+Up*8.8f-f*1.9f,centre.y,NodeLamp(node),330,96);
                    if(!quiet)
                    {
                        Solid(Wall,pivot+Up*6.7f+side,f,1.44f,3.5f,.35f);
                        Solid(accent,pivot+Up*7.9f+side-f*.2f,f,1.21f,.45f,.12f,6);
                        Solid(accent,pivot+Up*6.3f+side-f*.2f,f,.39f,2.1f,.12f,6);
                    }
                }
                if(i%3==2)
                {
                    Solid("263043",pivot+Up*1.94f,f,6.9f,1.35f,4);
                    bool rebuilt=DistrictLayout.Rims.IndexOf(node)>=0 || node=='5';
                    if(rebuilt || harbour) hedges.Add((pivot+Up*2.55f,-f,node=='5'));
                    else Solid("20504F",pivot+Up*3,f,6.5f,1.16f,3.5f);
                    if(harbour) palms.Add(pivot+Up*2.4f);
                    else if(node!='5')
                    {
                        // The rebuilt districts grow street trees here instead.
                        if(DistrictLayout.Rims.IndexOf(node)<0) Cedar(pivot+Up*2.4f,f,3.2f);
                        else crowns.Add(pivot+Up*3.4f);
                    }
                }
                if(i%6==3 && harbour && !CityLandscape.Reserved(pivot,8)) shelters.Add((pivot+Up*1.3f,-f,node));
                if(i%6!=3 || quiet || node=='5' || CityLandscape.Reserved(pivot,24)) continue;
                Solid(Wall,pivot+Up*3.8f,f,8,5.2f,7);
                Solid("D88162",pivot+Up*3.47f-f*3.6f,f,7.3f,3.4f,.34f,7);
                Solid(accent,pivot+Up*5.3f-f*3.8f,f,8.1f,.3f,1.5f,6);
                Lamps.Glow(pivot+Up*3.2f-f*5.6f,"FFC48A",13,18);
                Tier(pivot+Up*6.2f,f,6.6f,3.8f,2.2f,4,"3A3F48");
            }

            // Broken approach lines and exit arrows are paint only. They do
            // not give the player a false solid barrier or affect AI turns.
            var markings=Paint(RoadWhite,Lining);
            foreach(var f in exits)
            {
                if(CrossingLayout.Is(node)) break;
                var right=Vector3.Cross(Up,f);
                for(int row=0;row<5;row++)
                    for(int j=-1;j<=1;j++)
                    {
                        var p=centre+f*(39+row*9)+right*(j*6.5f)+Up*.031f;
                        markings.Quad(p-right*.096f,p+f*4-right*.096f,p+f*4+right*.096f,p+right*.096f,true);
                    }
                var head=centre+f*80+Up*.035f-right*3.3f;
                markings.Quad(head-right*.3f,head-f*8-right*.3f,head-f*8+right*.3f,head+right*.3f,true);
                for(int j=-1;j<=1;j+=2)
                {
                    var wing=head-f*3+right*(j*1.9f);
                    markings.Quad(head,wing,wing-f*1.1f,head-f*1.1f,true);
                }
            }
        }
    }
}
