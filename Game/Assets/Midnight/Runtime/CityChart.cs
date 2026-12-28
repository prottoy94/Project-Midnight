using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // The road network as a metro map. Roads are smooth lines in their district colour, kept
    // as three small meshes that any screen can draw at any size, turned or cropped.
    internal sealed class CityChart
    {
        // Where the city sits inside a box on the interface sheet.
        public readonly struct View
        {
            public readonly Rect Box;
            public readonly float Zoom,X,Y;
            public View(Rect box,float zoom,Vector2 centre)
            { Box=box;Zoom=zoom;X=box.center.x-centre.x*zoom;Y=box.center.y+centre.y*zoom; }
            public Vector2 Plot(Vector3 p)=>new Vector2(X+p.x*Zoom,Y-p.z*Zoom);
        }
        readonly Mesh streets,decks;
        Mesh route;
        Course highlighted;
        string directions;
        Goal target;

        public CityChart()
        {
            var lines=new List<Vector4>();var tones=new List<Color32>();
            var upper=new List<Vector4>();var paint=new List<Color32>();
            foreach(var road in CityRoads.Links)
            {
                bool street=road.Level==Deck.Street;
                Trace(road.Line,Sign.Lines[NightDistrict.Zone(road.Id)],street?lines:upper,street?tones:paint);
            }
            streets=Sign.MapMesh(lines,tones);
            decks=Sign.MapMesh(upper,paint);
        }

        // Keep only the points a drawn line needs. A straight road becomes one stroke.
        public static List<Vector2> Outline(RoadLine path,float slack=2.5f)=>Outline(path,0,path.Length,slack);
        static List<Vector2> Outline(RoadLine path,float from,float to,float slack)
        {
            int n=Mathf.Max(2,Mathf.CeilToInt((to-from)/8));
            var all=new Vector2[n+1];
            for(int i=0;i<=n;i++) { var p=path.At(Mathf.Lerp(from,to,i/(float)n));all[i]=new Vector2(p.x,p.z); }
            var kept=new List<Vector2>{all[0]};
            void Split(int a,int b)
            {
                var d=(all[b]-all[a]).normalized;
                float worst=slack;int at=-1;
                for(int i=a+1;i<b;i++)
                {
                    var q=all[i]-all[a];
                    float off=d==Vector2.zero?q.magnitude:Mathf.Abs(q.x*d.y-q.y*d.x);
                    if(off>worst) { worst=off;at=i; }
                }
                if(at>=0) { Split(a,at);Split(at,b); }
                else kept.Add(all[b]);
            }
            // Halve first, so a circuit that returns to its start still has a direction.
            Split(0,n/2);Split(n/2,n);
            return kept;
        }

        static void Trace(RoadLine path,Color32 tone,List<Vector4> lines,List<Color32> tones)=>Trace(path,0,path.Length,tone,lines,tones);
        static void Trace(RoadLine path,float from,float to,Color32 tone,List<Vector4> lines,List<Color32> tones)
        {
            var points=Outline(path,from,to,2.5f);
            for(int i=1;i<points.Count;i++)
            { lines.Add(new Vector4(points[i-1].x,points[i-1].y,points[i].x,points[i].y));tones.Add(tone); }
        }

        public void Highlight(Course course,string path,Goal goal=null)
        {
            if(highlighted==course && directions==path && target==goal) return;
            highlighted=course;
            directions=path;
            target=goal;
            if(route) Object.Destroy(route);
            route=null;
            var lines=new List<Vector4>();var tones=new List<Color32>();
            if(course!=null) Trace(course.Line,Sign.Route,lines,tones);
            else if(path!=null)
            {
                for(int i=1;i<path.Length;i++)
                {
                    var road=CityRoads.Between(path[i-1],path[i]);
                    // The last road may end at a start line.
                    bool part=i==path.Length-1 && goal?.Road==road,first=path[i-1]==road.Id[0];
                    Trace(road.Line,part && !first?goal.Along:0,part && first?goal.Along:road.Line.Length,Sign.Route,lines,tones);
                }
                if(goal?.Place!=null && goal.Road==null)
                {
                    Vector3 a=CityRoads.Node(goal.Node),b=goal.Spot;
                    lines.Add(new Vector4(a.x,a.z,b.x,b.z));tones.Add(Sign.Route);
                }
            }
            if(lines.Count>0) route=Sign.MapMesh(lines,tones);
        }

        public static View Whole(Rect box)
        {
            var b=CityRoads.MapBounds;
            return new View(box,Mathf.Min(box.width/b.width,box.height/b.height),b.center);
        }
        public static View Around(Rect box,Course course)
        {
            var e=course.Line.Extent;
            // Room for the end stops and their names.
            float zoom=Mathf.Min((box.width-130)/Mathf.Max(1,e.size.x),(box.height-88)/Mathf.Max(1,e.size.z));
            return new View(box,Mathf.Min(zoom,.24f),new Vector2(e.center.x,e.center.z));
        }

        // Quiet dims the network so that a race route stands out.
        public void Draw(View v,float corner,float width,bool quiet=false)
        {
            float u=Sign.Unit;
            var at=Sign.Pixel(v.X,v.Y);
            var m=Matrix4x4.identity;
            m.m00=v.Zoom*u;m.m11=-v.Zoom*u;m.m03=at.x;m.m13=at.y;
            Layers(m,v.Zoom*u,width/v.Zoom,v.Box,corner,quiet);
        }

        // A round map that follows the car. Heading is the turn of the map in degrees.
        public void Radar(float x,float y,float r,Vector3 centre,float heading,float zoom,float width)
        {
            float u=Sign.Unit*zoom,c=Mathf.Cos(heading*Mathf.Deg2Rad),s=Mathf.Sin(heading*Mathf.Deg2Rad);
            var at=Sign.Pixel(x,y);
            var m=Matrix4x4.identity;
            m.m00=c*u;m.m01=-s*u;m.m10=-s*u;m.m11=-c*u;
            m.m03=at.x-(m.m00*centre.x+m.m01*centre.z);
            m.m13=at.y-(m.m10*centre.x+m.m11*centre.z);
            Layers(m,u,width/zoom,new Rect(x-r,y-r,2*r,2*r),r,false);
        }

        void Layers(Matrix4x4 m,float zoom,float width,Rect box,float corner,bool quiet)
        {
            var edge=Sign.Mix(Sign.Enamel,Sign.Night,.55f);
            Sign.Map(streets,m,zoom,width*1.75f,box,corner,edge);
            Sign.Map(streets,m,zoom,width,box,corner,Sign.None);
            Sign.Map(decks,m,zoom,width*1.75f,box,corner,edge);
            Sign.Map(decks,m,zoom,width,box,corner,Sign.None);
            if(quiet) Sign.Box(box.x,box.y,box.width,box.height,corner,Sign.Fade(Sign.Mix(Sign.Enamel,Sign.Night,.3f),.58f));
            Sign.Map(route,m,zoom,width*2.5f,box,corner,Sign.Night);
            Sign.Map(route,m,zoom,width*1.55f,box,corner,Sign.None);
        }

        public void Dispose()
        {
            foreach(var mesh in new[]{streets,decks,route}) if(mesh) Object.Destroy(mesh);
        }
    }

    // At a junction use the connected exits. A bridge or tunnel can be directly
    // above/below the same point, so only consider endpoints of the current street.
    public sealed class StreetPlan
    {
        public string Path { get; private set; }
        public string Cue { get; private set; }
        public float Metres { get; private set; }
        public bool Arrived { get; private set; }
        // The same instruction in parts. Turning is -1 left, 0 straight or arriving, 1 right.
        public int Turning { get; private set; }
        public float Gap { get; private set; }
        public char Next { get; private set; }
        public bool AtJunction { get; private set; }
        // Within sight of a place beside the junction. Gap is then the way to it.
        public bool Beside { get; private set; }
        // On the right road, but driving away from the goal.
        public bool Behind { get; private set; }
        Goal lastGoal;
        char lastFrom,lastNext;
        bool lastHere;
        float afterTurn;
        string turn;
        const float Reached=22;

        public void Follow(Vector3 pos,Vector3 heading,char goal)=>Follow(pos,heading,(Goal)goal);
        public void Follow(Vector3 pos,Vector3 heading,Goal goal)
        {
            var road=CityRoads.Closest(pos,out float d);
            bool forward=Vector3.Dot(road.Line.Forward(d),heading)>=0;
            char next=road.Id[forward?1:0];
            char from=road.Other(next);
            float left=forward?road.Line.Length-d:d;
            float rangeA=road.Id[0]==MarketRoad.Node?32:CityRoads.Junction;
            float rangeB=road.Id[1]==MarketRoad.Node?32:CityRoads.Junction;
            if(d<=rangeA || road.Line.Length-d<=rangeB)
            {
                next=road.Id[d<=rangeA?0:1];
                from='-';
                left=0;
            }
            bool here=goal.Road==road && from!='-';
            if(next!=lastNext || from!=lastFrom || goal!=lastGoal || here!=lastHere)
            {
                lastGoal=goal;
                lastNext=next;
                lastFrom=from;
                lastHere=here;
                string rest=here?""+next:goal.Road==null?CityRoads.Directions(next,goal.Node,from):To(goal,next,from);
                Path=from=='-'?rest:from+rest;
                afterTurn=Cost(rest,goal);
                turn="ARRIVE";
                Turning=0;
                if(rest.Length>1)
                {
                    if(from=='-') turn="EXIT TO   "+CityRoads.Name(rest[1]);
                    else
                    {
                        var a=CityRoads.Node(next)-road.From(next,50);
                        var b=CityRoads.Between(next,rest[1]).From(next,50)-CityRoads.Node(next);
                        float angle=Vector3.SignedAngle(a,b,Vector3.up);
                        turn=Mathf.Abs(angle)<25?"STRAIGHT":angle>0?"RIGHT":"LEFT";
                        Turning=Mathf.Abs(angle)<25?0:angle>0?1:-1;
                    }
                }
            }
            Beside=Behind=false;
            Metres=left+afterTurn;
            Gap=left;
            AtJunction=from=='-';
            Next=AtJunction && Path.Length>1?Path[1]:next;
            if(goal.Road!=null)
            {
                float off=(goal.Along-d)*(forward?1:-1);
                Arrived=goal.Road==road && Mathf.Abs(goal.Along-d)<Reached;
                if(here || Arrived) { Metres=Gap=Mathf.Abs(off);Behind=!Arrived && off<0; }
            }
            else
            {
                Arrived=next==goal.Node && left==0;
                if(goal.Place!=null)
                {
                    float way=Vector3.Distance(pos,goal.Spot);
                    if(Arrived) { Beside=true;Metres=Gap=way; }
                    else Metres+=CityPlaces.Ring;
                    Arrived&=way<Reached;
                }
            }
            Cue=Arrived?(goal==(Goal)'G'?"GARAGE   /   YELLOW MARKER":"ARRIVED   /   "+goal.Name):
                Behind?"TURN AROUND":Beside || here?$"AHEAD   {Gap:0} m":
                from=='-'?turn:$"{turn}   {left:0} m    /    {CityRoads.Name(next)}";
        }

        // The rest of a path in metres, without the road that the car is on.
        static float Cost(string path,Goal goal)
        {
            float sum=0;
            for(int i=1;i<path.Length;i++)
            {
                var e=CityRoads.Between(path[i-1],path[i]);
                sum+=i==path.Length-1 && goal.Road==e?(path[i-1]==e.Id[0]?goal.Along:e.Line.Length-goal.Along):e.Line.Length;
            }
            return sum;
        }

        // A point on a road can be reached from either end. Take the shorter way with legal turns.
        static string To(Goal goal,char start,char previous)
        {
            string best=null;
            float least=float.PositiveInfinity;
            for(int end=0;end<2;end++)
            {
                char enter=goal.Road.Id[end],exit=goal.Road.Id[1-end];
                string path=CityRoads.Directions(start,enter,previous,exit)+exit;
                float cost=Cost(path,goal);
                if(cost<least) { least=cost;best=path; }
            }
            return best;
        }
    }
}
