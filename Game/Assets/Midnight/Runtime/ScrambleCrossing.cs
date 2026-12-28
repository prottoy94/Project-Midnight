using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // The ground, the stripes, the lights and the corner buildings of the two great crossings.
    internal sealed partial class QuayStreets
    {
        // Lamps of the traffic lights: junction, group and colour. The last group is for people.
        readonly GameObject[,,] signals=new GameObject[2,3,3];
        readonly int[,] shown=new int[2,3];

        void ScrambleGround(char node)
        {
            var parent=new GameObject(CityRoads.Name(node)+" / crossing").transform;
            parent.SetParent(streets,false);
            var rail=new Surface();
            var guard=new Surface();
            var c=CityRoads.Node(node);
            var paving=Paint("48515F",18);
            foreach(var corner in CrossingLayout.Corners(node))
            {
                var line=new List<Vector3>();
                var into=new List<Vector3>();
                void Point(Vector3 p,Vector3 n) { line.Add(p);into.Add(n); }
                if(!corner.Island)
                    for(float d=99;d>83.5f;d-=5) Point(c+corner.A.Way*d+corner.A.Side*CrossingLayout.Half,corner.A.Side);
                int steps=Mathf.CeilToInt(corner.Radius*corner.Open*Mathf.Deg2Rad/2);
                for(int i=0;i<=steps;i++)
                {
                    float t=i*2f/steps-1;
                    var p=corner.At(t);
                    if(corner.Island && (p-c).magnitude>CrossingLayout.Outer-1.4f) continue;
                    Point(p,corner.Inward(t));
                }
                if(!corner.Island)
                    for(float d=84;d<99.5f;d+=5) Point(c+corner.B.Way*d-corner.B.Side*CrossingLayout.Half,-corner.B.Side);
                float back=corner.Island?CrossingLayout.Outer:CrossingLayout.Rim+.1f;
                Vector3 Behind(Vector3 p) { var way=p-c;way.y=0;return c+way.normalized*back; }
                int count=line.Count;
                for(int i=0;i+1<count;i++)
                {
                    Vector3 p=line[i],q=line[i+1],u=Behind(p),v=Behind(q),h=Up*.17f;
                    paving.Quad(p+h,u+h,v+h,q+h);
                    Kerb(p,q,into[i],into[i+1]);
                    if(corner.Island) Kerb(v,u,-(v-c).normalized,-(u-c).normalized);
                    bool gate=Crossed(corner,(p+q)*.5f);
                    if(gate) guard.Panel(p+into[i]*.3f,q+into[i+1]*.3f,1.04f);
                    else rail.Panel(p+into[i]*.3f,q+into[i+1]*.3f,1.04f);
                    if(corner.Island) rail.Panel(v-(v-c).normalized*.3f,u-(u-c).normalized*.3f,1.04f);
                }
                if(corner.Island)
                    foreach(int i in new[]{0,count-1})
                    {
                        Vector3 p=line[i],u=Behind(p),n=corner.Side*(i==0?1:-1);
                        if(Vector3.Dot(corner.Way*20+c-p,n)<0) n=-n;
                        if(i==0) Kerb(u,p,n,n); else Kerb(p,u,n,n);
                        rail.Panel(p+n*.3f,u+n*.3f,1.04f);
                    }
                Bollards(corner);
            }
            foreach(var link in CrossingLayout.Links(node)) Zebra(link);
            foreach(var exit in CrossingLayout.Exits(node)) Approach(node,exit);
            // The middle of the crossing over the middle is striped only once.
            rail.Build(parent,Kit.Tint("657384",Railing),world,true);
            guard.Barrier(parent,world);
            Flush(parent,world);
            Signals(node,parent);
            foreach(var corner in CrossingLayout.Corners(node))
                if(!corner.Wedge)
                    foreach(int s in new[]{-1,1})
                    {
                        float t=corner.Along(s*(corner.Gate*.5f));
                        CornerMast(corner.At(t),corner.Inward(t));
                    }
            Flush(parent,world);

            // Edge stone, a warning strip for the blind, and the gutter.
            void Kerb(Vector3 p,Vector3 q,Vector3 n,Vector3 m)
            {
                var h=Up*.172f;
                Paint("A0A3A6").Quad(p+Up*.17f,p,q,q+Up*.17f,true);
                Paint("A0A3A6").Quad(p+h,p+n*.24f+h,q+m*.24f+h,q+h);
                Paint("3A414C").Quad(p-n*.5f+Up*.012f,p+Up*.012f,q+Up*.012f,q-m*.5f+Up*.012f);
            }
        }

        // Does a zebra crossing meet the kerb here?
        static bool Crossed(CrossingLayout.Corner corner,Vector3 p)
        {
            foreach(var link in CrossingLayout.Links(corner.Node))
            {
                if(link.From!=corner && link.To!=corner) continue;
                var d=p-(link.From==corner?link.Start:link.End);
                if(d.magnitude<16 && Mathf.Abs(Vector3.Dot(d,link.Side))<CrossingLayout.Band*.5f+.4f) return true;
            }
            return false;
        }

        // Posts with a bright band keep cars off the pavement where the rail is open for people.
        void Bollards(CrossingLayout.Corner corner)
        {
            float half=corner.Radius*corner.Open*.5f*Mathf.Deg2Rad;
            for(float s=-half;s<=half;s+=1.55f)
            {
                float t=corner.Along(s);
                var p=corner.At(t);
                // Behind the end of an island lies the lane to the shop.
                if(!Crossed(corner,p) || corner.Island && (p-corner.Centre).magnitude>CrossingLayout.Outer-1) continue;
                var n=corner.Inward(t);
                p+=n*.3f;
                Solid("2F3742",p+Up*.62f,n,.17f,.92f,.17f);
                Solid("C9D3DE",p+Up*.92f,n,.19f,.13f,.19f,Reflector);
                Solid("59636F",p+Up*1.1f,n,.21f,.05f,.21f);
            }
        }

        void Zebra(CrossingLayout.Link link)
        {
            var paint=Paint(RoadWhite,Lining);
            const float pitch=.92f,stripe=.46f;
            var up=Up*.03f;
            CrossingLayout.Link first=null;
            foreach(var x in CrossingLayout.Links(link.Node)) if(x.Over) { first=x;break; }
            bool Open(Vector3 p)
            {
                if(CrossingLayout.Paved(link.Node,p,.32f)) return false;
                // The second band over the middle leaves out what the first one has painted.
                if(!link.Over || link==first) return true;
                return Mathf.Abs(Vector3.Dot(p-first.Start,first.Side))>CrossingLayout.Band*.5f+.05f;
            }
            const int parts=20;
            for(float d=-6;d<link.Length+6;d+=pitch)
            {
                int from=-1;
                for(int i=0;i<=parts;i++)
                {
                    float x=(i/(float)parts-.5f)*CrossingLayout.Band;
                    bool open=i<parts && Open(link.Start+link.Way*d+link.Side*x) && Open(link.Start+link.Way*(d+stripe)+link.Side*x);
                    if(open && from<0) from=i;
                    if(open || from<0) continue;
                    if(i-from>1)
                    {
                        float a=(from/(float)parts-.5f)*CrossingLayout.Band;
                        Vector3 l=link.Side*a,r=link.Side*x;
                        Vector3 near=link.Start+link.Way*d+up,far=near+link.Way*stripe;
                        paint.Quad(near+l,far+l,far+r,near+r);
                    }
                    from=-1;
                }
            }
        }

        // Stop line, lanes, arrows and two lamp posts on one road.
        void Approach(char node,CrossingLayout.Exit exit)
        {
            Vector3 c=CityRoads.Node(node),f=exit.Way,r=exit.Side;
            Vector3 At(float x,float d)=>c+r*x+f*d+Up*.031f;
            void Mark(float x,float d,float w,float length,string tint=RoadWhite)
            {
                var a=At(x-w*.5f,d);
                Paint(tint,Lining).Quad(a,a+f*length,a+f*length+r*w,a+r*w);
            }
            const float line=CrossingLayout.Stop-1.1f;
            Mark(6.95f,line,13.1f,.5f);
            for(int s=-1;s<=1;s+=2)
            {
                Mark(s*.14f,line,.11f,CrossingLayout.Rim-line-1,RoadGold);
                for(float d=line+1;d<CrossingLayout.Rim-3;d+=7) Mark(s*6.5f,d,.15f,4);
            }
            // Drivers come the other way: the lane beside the kerb turns left and goes straight,
            // the inner one goes straight and turns right.
            void Arrow(float x,int turn)
            {
                const float d=78;
                Mark(x,d+1.7f,.28f,4.6f);
                var paint=Paint(RoadWhite,Lining);
                paint.Triangle(At(x,d),At(x-.7f,d+1.9f),At(x+.7f,d+1.9f));
                Mark(x+turn*.55f,d+3.4f,.9f,.28f);
                Vector3 tip=At(x+turn*1.75f,d+3.54f),a=At(x+turn*.95f,d+3f),b=At(x+turn*.95f,d+4.1f);
                if(turn>0) paint.Triangle(tip,a,b); else paint.Triangle(tip,b,a);
            }
            Arrow(9.7f,1);Arrow(3.25f,-1);
            for(int s=-1;s<=1;s+=2)
            {
                var foot=c+f*88+r*(s*14.9f);
                if(!CrossingLayout.Paved(node,foot)) { foot=c+f*97+r*(s*14.6f); }
                Solid("2B333F",foot+Up*4.9f,f,.2f,9.6f,.2f);
                Solid("2B333F",foot+Up*9.7f-r*s*1.3f,f,2.8f,.12f,.14f);
                Solid(NodeLamp(node),foot+Up*9.6f-r*s*2.3f,f,1.1f,.09f,.42f,LampHead);
                Lamps.Street(foot+Up*9.4f-r*s*2.3f,c.y,NodeLamp(node),250,60);
            }
        }

        // Three lenses on an arm over the lanes, and a green and a red figure at every end of a crossing.
        void Signals(char node,Transform parent)
        {
            int j=CrossingLayout.Nodes.IndexOf(node);
            var lit=new Dictionary<(int group,int colour),Surface>();
            string[] tint={"FF2A1C","FFB02E","2DF5B4"};
            Surface Lens(int group,int colour)
            {
                if(!lit.TryGetValue((group,colour),out var s)) lit[(group,colour)]=s=new Surface();
                return s;
            }
            var c=CityRoads.Node(node);
            void Head(Vector3 at,Vector3 face,int group)
            {
                var side=Vector3.Cross(Up,face);
                Solid("1A212B",at,face,1.62f,.52f,.26f);
                // Green lies on the left of whoever looks at it, as in Japan.
                for(int k=0;k<3;k++)
                {
                    var p=at+side*((k-1)*.5f)+face*.15f;
                    Solid("0B0F15",p,face,.36f,.36f,.05f);
                    Solid("1A212B",p+Up*.22f+face*.12f,face,.42f,.05f,.26f);
                    Lens(group,k).Box(p+face*.03f,face,new Vector3(.31f,.31f,.03f));
                }
            }
            foreach(var exit in CrossingLayout.Exits(node))
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 f=exit.Way,r=exit.Side;
                    // On the kerb beside the stop line, or as close to it as there is one.
                    float d=CrossingLayout.Stop+.6f,x=14;
                    while(d<92 && !CrossingLayout.Paved(node,c+f*d+r*(s*17),0)) d+=1;
                    while(x<17 && !CrossingLayout.Paved(node,c+f*d+r*(s*x),-.7f)) x+=.2f;
                    var foot=c+f*d+r*(s*x);
                    Solid("38424F",foot+Up*3.4f,f,.22f,6.8f,.22f);
                    float reach=x-4.4f;
                    Solid("38424F",foot+Up*6.6f-r*(s*reach*.5f),f,reach,.13f,.13f);
                    Head(foot+Up*6.15f-r*(s*(reach-1)),f,exit.Group);
                    if(s>0) Head(foot+Up*6.15f-r*(s*(reach-6.4f)),f,exit.Group);
                }
            foreach(var link in CrossingLayout.Links(node))
                for(int e=0;e<2;e++)
                    foreach(int s in new[]{-1,1})
                    {
                        var corner=e==0?link.From:link.To;
                        var f=e==0?link.Way:-link.Way;
                        var foot=(e==0?link.Start:link.End)+link.Side*(s*(CrossingLayout.Band*.5f+.9f));
                        for(int i=0;i<40 && corner.Depth(foot)<.75f;i++) foot-=f*.3f;
                        for(int i=0;i<40 && corner.Depth(foot)>1.1f;i++) foot+=f*.3f;
                        // An island may end before the crossing does. The post on the other side is enough then.
                        if(corner.Depth(foot)<.5f) continue;
                        Solid("38424F",foot+Up*1.6f,f,.13f,3,.13f);
                        Solid("1A212B",foot+Up*2.75f,f,.42f,.86f,.24f);
                        for(int k=0;k<2;k++)
                        {
                            var p=foot+Up*(2.96f-k*.41f)+f*.13f;
                            Solid("0B0F15",p,f,.34f,.34f,.03f);
                            var s2=Lens(2,k==0?0:2);
                            // A standing figure above, a walking one below.
                            var side=Vector3.Cross(Up,f);
                            void Limb(float x0,float y0,float x1,float y1,float w)
                            {
                                Vector3 a=p+side*x0+Up*y0+f*.022f,b=p+side*x1+Up*y1+f*.022f,n=Vector3.Cross(f,(b-a).normalized)*w*.5f;
                                s2.Quad(a-n,b-n,b+n,a+n,true);
                            }
                            s2.Box(p+Up*.128f+f*.02f,f,new Vector3(.056f,.056f,.02f));
                            if(k==0)
                            {
                                Limb(0,.092f,0,-.03f,.075f);
                                foreach(int e2 in new[]{-1,1}) { Limb(e2*.052f,.088f,e2*.052f,-.03f,.022f);Limb(e2*.021f,-.03f,e2*.021f,-.15f,.032f); }
                            }
                            else
                            {
                                Limb(.004f,.092f,-.006f,-.035f,.06f);
                                Limb(-.01f,-.02f,.062f,-.085f,.034f);Limb(.058f,-.08f,.066f,-.15f,.03f);
                                Limb(-.004f,-.02f,-.07f,-.145f,.034f);
                                Limb(.01f,.082f,.066f,.03f,.024f);Limb(0,.082f,-.062f,.022f,.024f);
                            }
                        }
                    }
            Flush(parent,world);
            foreach(var pair in lit)
            {
                var item=new GameObject("Signal "+pair.Key.group+" "+pair.Key.colour);
                item.transform.SetParent(parent,false);
                pair.Value.Build(item.transform,Kit.Tint(tint[pair.Key.colour],Lit),world);
                signals[j,pair.Key.group,pair.Key.colour]=item;
            }
            for(int g=0;g<3;g++) { shown[j,g]=-1;Shine(j,g,g==2?0:1); }
        }

        void Shine(int j,int group,int colour)
        {
            if(shown[j,group]==colour) return;
            shown[j,group]=colour;
            for(int k=0;k<3;k++) if(signals[j,group,k]) signals[j,group,k].SetActive(k==colour);
        }
        // Races run on closed roads. The lights blink amber then, and people have to wait.
        public void Signal(float time,bool racing,bool still)
        {
            for(int j=0;j<2;j++)
            {
                char node=CrossingLayout.Nodes[j];
                bool blink=racing && (still || time%1.4f<.8f);
                for(int g=0;g<2;g++) Shine(j,g,racing?blink?1:3:CrossingLayout.Light(node,g,time));
                float t=racing?-1:CrossingLayout.Walking(node,time);
                // The green figure blinks for the last seconds.
                bool go=t>=0 && t<CrossingLayout.Walk;
                Shine(j,2,!go?0:t>CrossingLayout.Walk-7 && !still && t%1<.4f?3:2);
            }
        }

        // The buildings and gardens on the corners, in the finishes of the city.
        System.Collections.Generic.IEnumerable<int> ScrambleCorners(char node,MarketBuilder b,System.Action finish)
        {
            foreach(var building in CrossingLayout.Buildings(node))
            {
                b.Corner(building);
                finish();
                yield return 0;
            }
            foreach(var corner in CrossingLayout.Corners(node))
            {
                if(corner.Island) b.StationGarden(corner);
                else if(corner.Wedge) b.Refuge(corner);
                else b.Forecourt(corner);
                finish();
            }
            if(node!='E') yield break;
            // Light and lettering below the Skyway, which passes over the middle.
            var c=CityRoads.Node(node);
            for(int i=-3;i<=3;i++)
                foreach(int s in new[]{-1,1})
                {
                    var p=c+Vector3.right*(i*19)+Vector3.forward*(s*8)+Up*12.6f;
                    Solid("20262F",p+Up*.13f,Vector3.forward,6.4f,.2f,.5f);
                    Solid(CityLamps.Cool,p,Vector3.forward,6.1f,.07f,.34f,LampHead);
                    foreach(int e in new[]{-1,1}) Solid("20262F",p+Vector3.right*(e*2.6f)+Up*.95f,Vector3.forward,.07f,1.5f,.07f);
                    if(i%2!=0) Lamps.Street(p-Up*.1f,c.y,CityLamps.Cool,250,62);
                }
            Flush(streets,world);
            b.DeckName(c+Up*15.12f);
            finish();
        }
    }
}
