using UnityEngine;

namespace Midnight
{
    // Keep one base map and one working copy, independent of the number of events.
    // Only upload the large texture when the player opens a full screen map.
    internal sealed class CityChart
    {
        const float Scale=.20f;
        public readonly int Width,Height;
        public readonly Color32[] Pixels;
        readonly Color32[] pavement;
        readonly Texture2D texture;
        Course highlighted;
        string directions;
        bool dirty;
        public static Vector2 Pixel(Vector3 p)
        {
            var bounds=CityRoads.MapBounds;
            return new Vector2(p.x-bounds.xMin,p.z-bounds.yMin)*Scale;
        }

        public CityChart()
        {
            Width=Mathf.CeilToInt(CityRoads.MapBounds.width*Scale);
            Height=Mathf.CeilToInt(CityRoads.MapBounds.height*Scale);
            texture=new Texture2D(Width,Height,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp};
            Pixels=new Color32[Width*Height];
            foreach(var road in CityRoads.Links)
                Stroke(road.Line,road.Level==Deck.Street?new Color32(98,127,166,255):new Color32(196,140,249,255),3);
            pavement=(Color32[])Pixels.Clone();
            dirty=true;
        }

        void Stroke(RoadLine path,Color32 color,int width)
        {
            for(float d=0;d<path.Length;d+=3)
            {
                var p=Pixel(path.At(d));
                int x=Mathf.RoundToInt(p.x),y=Mathf.RoundToInt(p.y);
                for(int row=-width;row<=width;row++)
                    for(int col=-width;col<=width;col++)
                        Pixels[(y+row)*Width+x+col]=color;
            }
        }

        public void Highlight(Course course,string path)
        {
            if(highlighted==course && directions==path) return;
            highlighted=course;
            directions=path;
            dirty=true;
            System.Array.Copy(pavement,Pixels,Pixels.Length);
            var active=new Color32(63,255,220,255);
            if(course!=null) Stroke(course.Line,active,4);
            else if(path!=null)
                for(int i=1;i<path.Length;i++) Stroke(CityRoads.Between(path[i-1],path[i]).Line,active,4);
        }

        public Rect Draw(Rect box,Course course=null)
        {
            if(dirty)
            {
                texture.SetPixels32(Pixels);
                texture.Apply(true,false);
                dirty=false;
            }
            var uv=new Rect(0,0,1,1);
            if(course!=null)
            {
                var bounds=course.Line.Extent;
                var min=Pixel(bounds.min);
                var max=Pixel(bounds.max);
                float extent=Mathf.Max((max.x-min.x+165)/Width,(max.y-min.y+145)/Height);
                extent=Mathf.Clamp(extent,.32f,1);
                float u=(min.x+max.x)*.5f/Width, v=(min.y+max.y)*.5f/Height;
                uv=new Rect(Mathf.Clamp(u-extent/2,0,1-extent),Mathf.Clamp(v-extent/2,0,1-extent),extent,extent);
            }
            GUI.DrawTextureWithTexCoords(box,texture,uv);
            return new Rect(uv.x*Width,uv.y*Height,uv.width*Width,uv.height*Height);
        }

        public void Dispose()=>Object.Destroy(texture);
    }

    // At a junction use the connected exits. A bridge or tunnel can be directly
    // above/below the same point, so only consider endpoints of the current street.
    public sealed class StreetPlan
    {
        public string Path { get; private set; }
        public string Cue { get; private set; }
        public float Metres { get; private set; }
        public bool Arrived { get; private set; }
        char lastGoal,lastFrom,lastNext;
        float afterTurn;
        string turn;

        public void Follow(Vector3 pos,Vector3 heading,char goal)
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
            Arrived=next==goal && left==0;
            if(next!=lastNext || from!=lastFrom || goal!=lastGoal)
            {
                lastGoal=goal;
                lastNext=next;
                lastFrom=from;
                string rest=CityRoads.Directions(next,goal,from);
                Path=from=='-'?rest:from+rest;
                afterTurn=0;
                for(int i=1;i<rest.Length;i++) afterTurn+=CityRoads.Between(rest[i-1],rest[i]).Line.Length;
                turn="ARRIVE";
                if(rest.Length>1)
                {
                    if(from=='-') turn="EXIT TO   "+CityRoads.Name(rest[1]);
                    else
                    {
                        var a=CityRoads.Node(next)-road.From(next,50);
                        var b=CityRoads.Between(next,rest[1]).From(next,50)-CityRoads.Node(next);
                        float angle=Vector3.SignedAngle(a,b,Vector3.up);
                        turn=Mathf.Abs(angle)<25?"STRAIGHT":angle>0?"RIGHT":"LEFT";
                    }
                }
            }
            Metres=left+afterTurn;
            Cue=Arrived?(goal=='G'?"GARAGE   /   YELLOW MARKER":"ARRIVED   /   "+CityRoads.Name(goal)):
                from=='-'?turn:$"{turn}   {left:0} m    /    {CityRoads.Name(next)}";
        }
    }
}
