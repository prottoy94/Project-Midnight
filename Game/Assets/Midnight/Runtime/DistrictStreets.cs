using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Small fittings use this layer. The camera drops them after a few hundred metres.
        public const int SmallLayer=8,LargeLayer=9;

        // Everything planned by DistrictLayout. All of it is decoration without
        // colliders, and it stands behind the existing rails or above the road.
        void DistrictStreets(bool titleOnly)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var clock=System.Diagnostics.Stopwatch.StartNew();
            int before=vertexTotal;
#endif
            var parent=new GameObject("Old Quarter and Glass Mile").transform;
            parent.SetParent(streets,false);
            var detail=new GameObject("Districts / small fittings").transform;
            detail.SetParent(parent,false);
            fine.Add(detail.gameObject);
            var finish=Kit.Tint("FFFFFF",24);
            int plots=0,batches=0,signs=0;
            var b=new MarketBuilder(Lamps);
            void Finish()
            {
                if(b.shell.Count+b.trim.Count==0) return;
                b.shell.Build(parent,finish,world,false,LargeLayer);
                b.trim.Build(detail,finish,world,false,SmallLayer);
                batches+=b.trim.Count>0?2:1;
                b.Renew();
            }
            void Row(IReadOnlyList<CityPlot> row)
            {
                Vector3 first=default;
                foreach(var plot in row)
                {
                    // Keep each batch compact so the camera can skip the rest of the street.
                    if(b.shell.Count>0 && (b.shell.Count>16000 || (plot.Lot.Front-first).sqrMagnitude>75*75)) Finish();
                    if(b.shell.Count==0) first=plot.Lot.Front;
                    b.Raise(plot);
                    HomeLights(plot);
                    plots++;
                }
                Finish();
            }
            foreach(var road in CityRoads.Links)
            {
                if(titleOnly && NightDistrict.Zone(road.Id)>=6) continue;
                int count=0;
                foreach(var sign in DistrictLayout.Signs(road))
                {
                    b.Overhead(sign);
                    signs++;
                    if(++count%8==0) Finish();
                }
                Finish();
                if(!DistrictLayout.Rebuilt(road)) continue;
                Row(DistrictLayout.Row(road,-1));
                Row(DistrictLayout.Row(road,1));
                foreach(float m in DistrictLayout.LanternStrings(road))
                {
                    b.LanternString(road.Line.At(m),road.Line.Side(m),MarketRoad.Width(road,m)+1,(int)m);
                    if(++count%6==0) Finish();
                }
                Finish();
                foreach(var gate in DistrictLayout.Gates(road)) { b.Gate(gate);Finish(); }
                foreach(var tower in DistrictLayout.Backdrop(road)) Backdrop(tower);
                Flush(parent,world);
                int id=road.Id[0];
                foreach(var bridge in DistrictLayout.Bridges(road)) { b.Footbridge(bridge,id++);Finish(); }
                if(DistrictLayout.Tram(road)) Overline(road,b,Finish);
                if(DistrictLayout.Poles(road)) PowerLine(road,b,Finish);
                Finish();
            }
            foreach(char node in DistrictLayout.Rims)
            {
                if(titleOnly && CityRoads.Index(node)>8) continue;
                Row(DistrictLayout.Rim(node));
                foreach(var tower in DistrictLayout.Backdrop(node)) Backdrop(tower);
                Flush(parent,world);
            }
            if(!titleOnly) Row(DistrictLayout.Village());
            int number=0;
            for(int i=0;i<crowns.Count;i++)
            {
                b.Tree(crowns[i],1.15f+.1f*(i%3),i);
                if(i%8==7) Finish();
            }
            Finish();
            foreach(var (at,face,summit) in hedges)
            {
                b.Planting(at,face,summit);
                if(++number%10==0) Finish();
            }
            Finish();
            foreach(char node in DistrictLayout.Rims+(titleOnly?"":"5"))
                if(!titleOnly || CityRoads.Index(node)<=8) HangingLamps(node,b);
            Finish();
            Scramble('E');
            if(!titleOnly) TramCrossing();
            Flush(streets,world);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            foreach(var fit in MarketBuilder.Misfits) Debug.LogWarning($"CITY BUILD {fit.Key} reaches past its plot by {fit.Value:F2}");
            bool misfit=MarketBuilder.Misfits.Count>0;
            MarketBuilder.Misfits.Clear();
            if(misfit) throw new System.InvalidOperationException("A building reaches past its plot. See CITY BUILD above.");
            Debug.Log($"CITY FABRIC plots={plots} signs={signs} batches={batches} vertices={vertexTotal-before} ms={clock.ElapsedMilliseconds}");
#endif
        }

        void Backdrop(CityTower tower)
        {
            var lot=tower.Lot;
            float deep=lot.Front.y+30,h=tower.Height;
            string tint=tower.Office?(lot.Seed%2==0?"212845":"1C3040"):lot.Seed%3==0?"4A4038":lot.Seed%3==1?"3A4048":"40383E";
            var centre=lot.Point(0,0,-lot.Depth*.5f);
            Solid(tint,centre+Up*((h-deep)*.5f),lot.Face,lot.Width,h+deep,lot.Depth,tower.Office?19:1);
            Solid(Steel,centre+Up*(h+2),lot.Face,lot.Width*.5f,4,lot.Depth*.5f);
            if(lot.Seed%4==0) Solid(tower.Office?"BFE8FF":"FFD9A6",centre+Up*(h-.24f),lot.Face,lot.Width+.3f,.4f,lot.Depth+.3f,Lit);
            if(h>90) Solid("FF2B24",centre+Up*(h+4.6f),lot.Face,.8f,.8f,.8f,Lit);
        }

        // Contact wires on brackets, high enough for every camera.
        void Overline(Street road,MarketBuilder b,System.Action finish)
        {
            var line=road.Line;
            const float step=33,first=134;
            int count=Mathf.FloorToInt((line.Length-first*2)/step);
            for(int i=0;i<=count;i++)
            {
                float m=first+i*step;
                b.TramSpan(line.At(m),line.Side(m),MarketRoad.Width(road,m)+1.1f,
                    i<count?line.At(m+step):default,i<count?line.Side(m+step):default,i<count);
                if(i%8==7) finish();
            }
        }

        void PowerLine(Street road,MarketBuilder b,System.Action finish)
        {
            var line=road.Line;
            const float step=31,first=139;
            int count=Mathf.FloorToInt((line.Length-first*2)/step);
            for(int side=-1;side<=1;side+=2)
                for(int i=0;i<=count;i++)
                {
                    float m=first+i*step;
                    Vector3 Foot(float d)=>line.Lane(d,side*(MarketRoad.Width(road,d)+1.35f));
                    b.PowerPole(Foot(m),-side*line.Side(m),i,i<count?Foot(m+step):default,i<count?-side*line.Side(m+step):default,i<count,
                        i%4==1 && side<0?line.Lane(m,MarketRoad.Width(road,m)+1.35f):default);
                    if(i%8==7) finish();
                }
        }

        // Six lamps on wires over the middle of a wide junction. Their masts
        // stand on the raised pavement between the roads.
        void HangingLamps(char node,MarketBuilder b)
        {
            var centre=CityRoads.Node(node);
            float high=15;
            var exits=new List<Vector3>();
            foreach(var road in CityRoads.Links)
            {
                if(road.Id.Contains(node))
                {
                    var way=road.From(node,118)-centre;way.y=0;
                    exits.Add(way.normalized);
                }
                else if(road.Level==Deck.Bypass)
                {
                    // Hang below a flyover, clear of its beams.
                    float m=road.Line.Nearest(centre,out _);
                    for(float d=-110;d<=110;d+=10)
                    {
                        var p=road.Line.At(Mathf.Clamp(m+d,0,road.Line.Length));
                        if(new Vector2(p.x-centre.x,p.z-centre.z).magnitude<112) high=Mathf.Min(high,p.y-centre.y-4.6f);
                    }
                }
            }
            high=Mathf.Max(high,8.2f);
            var lamps=new Vector3[6];
            for(int i=0;i<6;i++)
            {
                float turn=i*60+30;
                Vector3 Way(float a)=>Quaternion.Euler(0,a,0)*Vector3.forward;
                var f=Way(turn);
                lamps[i]=centre+f*46+Up*high;
                // Move a mast sideways when a road leaves there.
                float shift=0;
                for(int k=1;k<9 && exits.Exists(v=>Vector3.Dot(v,Way(turn+shift))>.955f);k++) shift=(k%2==0?-1:1)*(k+1)/2*7;
                var mast=centre+Way(turn+shift)*108.6f;
                b.Mast(mast+Up*1.2f,high+1.4f,lamps[i]+Up*.5f);
                Solid(Steel,lamps[i]+Up*.28f,f,1.9f,.22f,.8f);
                Solid(NodeLamp(node),lamps[i]+Up*.10f,f,1.7f,.14f,.62f,LampHead);
                Lamps.Street(lamps[i]-Up*.1f,centre.y,NodeLamp(node),310,66);
            }
            for(int i=0;i<6;i++) b.Wire(lamps[i]+Up*.5f,lamps[(i+1)%6]+Up*.5f);
        }

        // Stripes along four sides and both diagonals. Paint only.
        void Scramble(char node)
        {
            var centre=CityRoads.Node(node)+Up*.036f;
            var road=CityRoads.Between('E','F');
            var f=road.From(node,100)-centre;f.y=0;f.Normalize();
            var r=Vector3.Cross(Up,f);
            var paint=Paint(RoadWhite,Lining);
            void Band(Vector3 from,Vector3 to,float width)
            {
                var along=(to-from).normalized;
                var side=Vector3.Cross(Up,along)*(width*.5f);
                float length=Vector3.Distance(from,to);
                for(float d=.45f;d+.8f<length;d+=1.7f)
                {
                    var p=from+along*d;var q=p+along*.85f;
                    paint.Quad(p-side,q-side,q+side,p+side,true);
                }
            }
            const float half=25;
            Vector3 P(float x,float z)=>centre+r*x+f*z;
            for(int s=-1;s<=1;s+=2)
            {
                Band(P(-half,s*half),P(half,s*half),6.4f);
                Band(P(s*half,-half),P(s*half,half),6.4f);
                // Leave the middle open where the diagonals cross.
                Band(P(-s*20.5f,-20.5f),P(-s*3.4f,-3.4f),5.2f);
                Band(P(s*3.4f,3.4f),P(s*20.5f,20.5f),5.2f);
            }
        }

        // Rails across Tin Street, with a turning loop at both ends of the line.
        void TramCrossing()
        {
            var rails=new Surface();
            var jk=CityRoads.Between('J','K');var kl=CityRoads.Between('K','L');
            void Track(List<Vector3> path,float centre,float half)
            {
                float d=0;
                for(int i=0;i+1<path.Count;i++)
                {
                    Vector3 Way(int k)
                    {
                        var v=path[Mathf.Min(path.Count-1,k+1)]-path[Mathf.Max(0,k-1)];
                        v.y=0;
                        return Vector3.Cross(Up,v.normalized)*half;
                    }
                    float next=d+Vector3.Distance(path[i],path[i+1]);
                    rails.Quad(path[i]-Way(i),path[i+1]-Way(i+1),path[i+1]+Way(i+1),path[i]+Way(i));
                    rails.LaneUV(d,next,centre-half,centre+half);
                    d=next;
                }
            }
            List<Vector3> Curve(Vector3 a,Vector3 b,Vector3 c,Vector3 e,int steps)
            {
                var path=new List<Vector3>();
                for(int i=0;i<=steps;i++)
                {
                    float t=i/(float)steps,u=1-t;
                    path.Add(u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*e);
                }
                return path;
            }
            var lift=Up*.03f;
            var k=CityRoads.Node('K');
            Vector3 In(Street road,char node,float m) { var p=road.From(node,m);p.y=CityRoads.Node(node).y;return p+lift; }
            Track(Curve(In(jk,'K',98.5f),In(jk,'K',34),In(kl,'K',34),In(kl,'K',98.5f),36),0,3.4f);
            foreach(var (road,node) in new[]{(jk,'J'),(kl,'L')})
            {
                var centre=CityRoads.Node(node)+lift;
                var way=(In(road,node,98.5f)-centre);way.y=0;way.Normalize();
                var side=Vector3.Cross(Up,way);
                Track(new List<Vector3>{In(road,node,98.5f),centre+way*70,centre+way*46},0,3.4f);
                // Out along one track, round the island and back on the other.
                var loop=new List<Vector3>();
                loop.AddRange(Curve(centre+way*46+side*1.6f,centre+way*34+side*1.6f,centre+way*24+side*22,centre+side*22,10));
                for(int i=1;i<12;i++)
                {
                    float a=i*Mathf.PI/12;
                    loop.Add(centre+side*(Mathf.Cos(a)*22)-way*(Mathf.Sin(a)*22));
                }
                loop.AddRange(Curve(centre-side*22,centre+way*24-side*22,centre+way*34-side*1.6f,centre+way*46-side*1.6f,10));
                Track(loop,1.6f,1.3f);
            }
            rails.Build(streets,Kit.Tint("283349",11),world);
        }

        sealed partial class MarketBuilder
        {
            // A trade sign on steel brackets above the carriageway.
            public void Overhead(RoadSign sign)
            {
                int k=sign.Seed;
                int finish=k%7<4?Neon:k%7<6?Enamel41:Lightbox40,rgb=Ink4(finish,k/7);
                string word=Trade(sign.Mood>0?sign.Mood:k%11==0?1:0,k/3);
                var c=sign.Centre;
                lot=new MarketLot(sign.Road,sign.Along,0,0,0,k,"",0);
                Board(c,sign.Along,sign.Width,sign.Height,.42f,word,finish,rgb,sign.Down,true,finish==Lightbox40?0xD8241B:rgb);
                float wall=sign.Wall,edge=sign.In+sign.Width;
                Vector3 Q(float x,float y)=>sign.Road+sign.Out*x+Vector3.up*y;
                float a=sign.Low+sign.Height*.18f,b=sign.Low+sign.Height*.82f;
                if(wall>edge+.2f)
                {
                    Rod(shell,Q(edge-.1f,a),Q(wall,a),.13f,Iron);
                    Rod(shell,Q(edge-.1f,b),Q(wall,b),.13f,Iron);
                }
                Rod(shell,Q(sign.In+.3f,sign.Low+sign.Height),Q(wall,sign.Low+sign.Height+2.4f),.05f,Iron);
                Rod(shell,Q((sign.In+edge)*.5f,sign.Low+sign.Height),Q(wall,sign.Low+sign.Height+1.6f),.05f,Iron);
                int glow=finish==Lightbox40?0xFFE9CC:rgb;
                lamps.Glow(c+sign.Along*1.6f-Vector3.up*(sign.Height*.3f),glow,finish==Neon?13:10,24);
                lamps.Glow(c-sign.Along*1.6f-Vector3.up*(sign.Height*.3f),glow,finish==Neon?13:10,24);
            }

            public void Mast(Vector3 foot,float height,Vector3 lamp)
            {
                var top=foot+Vector3.up*height;
                Rod(shell,foot,top,.3f,0x4A555C);
                Rod(shell,top-Vector3.up*.2f,lamp,.05f,0x59616A);
            }
            public void Wire(Vector3 a,Vector3 b)=>Rod(shell,a,b,.05f,0x59616A);

            public void TramSpan(Vector3 p,Vector3 side,float half,Vector3 next,Vector3 nextSide,bool more)
            {
                lot=new MarketLot(p,Vector3.Cross(side,Vector3.up),0,0,0,0,"",0);
                for(int s=-1;s<=1;s+=2)
                {
                    var foot=p+side*(s*half);
                    Rod(shell,foot,foot+Vector3.up*7.9f,.2f,0x3E5A54);
                    shell.Box(foot+Vector3.up*.5f,lot.Face,new Vector3(.4f,1,.4f));
                    shell.Coat(0x3E5A54,Alloy);
                    var wire=p+side*(s*1.6f)+Vector3.up*6.05f;
                    var hang=p+side*(s*1.6f)+Vector3.up*6.78f;
                    Rod(shell,foot+Vector3.up*7.5f,hang,.045f,Ink);
                    Rod(shell,hang,wire,.045f,Ink);
                    if(more) Rod(shell,wire,next+nextSide*(s*1.6f)+Vector3.up*6.05f,.05f,0xB98F62);
                }
                Rod(shell,p-side*1.6f+Vector3.up*6.78f,p+side*1.6f+Vector3.up*6.78f,.045f,Ink);
            }

            // Concrete pole, transformer, cross-arms and sagging cables.
            public void PowerPole(Vector3 foot,Vector3 inwards,int index,Vector3 next,Vector3 nextIn,bool more,Vector3 across)
            {
                lot=new MarketLot(foot,inwards,0,0,0,index,"",0);
                Box(0x9A968C,Cement,0,4.7f,0,.27f,9.4f,.27f);
                for(int i=0;i<3;i++) Box(i%2==0?0xE9B23C:Ink,Tile,0,.9f+i*.34f,0,.29f,.34f,.29f);
                Box(Iron,Alloy,0,8.9f,0,.12f,.12f,1.7f);
                Box(Iron,Alloy,0,8.1f,0,.12f,.12f,1.3f);
                if(index%3==0)
                {
                    Box(0x8D989C,Alloy,0,7,-.5f,.72f,1.05f,.62f);
                    Box(0x6F7A7F,Alloy,0,7.55f,-.5f,.8f,.1f,.7f);
                }
                if(index%2==1)
                {
                    Box(0xA9ADA8,Alloy,.02f,6.6f,1.05f,.34f,.16f,.9f);
                    Box(0xFFF2D8,Light,.02f,6.5f,1.2f,.22f,.05f,.5f);
                }
                if(index%5==2) Board(At(0,3.4f,.02f),lot.Across,.42f,1.5f,.32f,CitySigns.Lane[index%28],Enamel41,Faces[index%8],true,true);
                if(!more) return;
                float[] off={-.72f,.02f,.72f,-.5f,.5f};
                for(int w=0;w<5;w++)
                {
                    float y=w<3?9.05f:8.22f,sag=w<3?.55f:.85f;
                    Vector3 a=foot+inwards*off[w]+Vector3.up*y,b=next+nextIn*off[w]+Vector3.up*y;
                    for(int i=0;i<4;i++)
                    {
                        float t=i/4f,u=(i+1)/4f;
                        Rod(shell,Vector3.Lerp(a,b,t)-Vector3.up*(4*sag*t*(1-t)),Vector3.Lerp(a,b,u)-Vector3.up*(4*sag*u*(1-u)),w<3?.035f:.07f,0x343840);
                    }
                }
                if(across==default) return;
                for(int w=0;w<3;w++)
                {
                    Vector3 a=foot+Vector3.up*(8.6f-w*.22f),b=across+Vector3.up*(8.6f-w*.22f);
                    for(int i=0;i<6;i++)
                    {
                        float t=i/6f,u=(i+1)/6f;
                        Rod(shell,Vector3.Lerp(a,b,t)-Vector3.up*(3.2f*t*(1-t)),Vector3.Lerp(a,b,u)-Vector3.up*(3.2f*u*(1-u)),.045f,0x16181C);
                    }
                }
            }

            // Extra lettering and lanterns for the service lanes of Night Market.
            void AlleySigns(MarketPassage space)
            {
                float w=space.Width;
                for(int i=0;i<3;i++)
                {
                    float z=-3.4f-i*2.5f,s=(i+space.Seed)%2==0?-1:1;
                    int k=space.Seed+i*5,finish=k%3==0?Lightbox40:Neon,rgb=Ink4(finish,k/2);
                    Board(At(s*(w*.5f-.92f),5.4f+(k%2)*.5f,z),lot.Face,1.05f,2.1f,.2f,CitySigns.Harbour[k%32],finish,rgb,true,true,finish==Neon?rgb:0);
                    lamps.Glow(At(s*.4f,4.6f,z+.5f),finish==Lightbox40?0xFFE0B8:rgb,7,12);
                }
                for(int i=0;i<6;i++)
                {
                    float z=-1.2f-i*1.5f,x=(i%2==0?-1:1)*w*.16f;
                    Lamp6(x,5.15f+.12f*(i%3),z,.27f,i%3==1?0xFFB057:0xFF5128);
                }
            }
        }
    }
}
