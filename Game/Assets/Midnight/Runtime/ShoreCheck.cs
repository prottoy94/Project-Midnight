#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // For the road check only: no scenery without a collider may stand inside the
        // room that a car and its camera need above a road or a junction. Every surface
        // of the city passes through here on its way to the graphics card.
        static readonly bool Guarding=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-quayCheck")>=0;
        // Along the harbour nothing hangs lower than 5.4 m. Elsewhere branches may reach over the
        // road from 3.3 m up, above the camera, and leaves may brush the last 1.8 m beside the
        // edge. Whatever stands on the ground there still has points below 0.9 m.
        const float Spare=.4f,Low=.25f,Open=5.4f,Bough=3.3f,Fringe=1.8f,Shrub=.9f,Disc=84,Cell=16;
        Dictionary<long,List<(Vector3 at,int road,float half)>> lanes;
        Dictionary<long,char> discs;
        float[] near,above,room;
        int guarded;
        public static string Obstacle { get; private set; }
        public static int Guarded { get; private set; }

        static long Square(float x,float z)=>((long)Mathf.FloorToInt(x/Cell)<<32)^(uint)Mathf.FloorToInt(z/Cell);

        void Guard(Surface s,string part)
        {
            var links=CityRoads.Links;
            if(lanes==null)
            {
                lanes=new Dictionary<long,List<(Vector3,int,float)>>();
                discs=new Dictionary<long,char>();
                near=new float[links.Count];above=new float[links.Count];room=new float[links.Count];
                for(int e=0;e<links.Count;e++)
                    for(float m=0;m<=links[e].Line.Length;m+=2)
                    {
                        var p=links[e].Line.At(m);
                        float half=Mathf.Min(MarketRoad.Width(links[e],m),CityRoads.HalfWidth)-Spare;
                        for(int i=-1;i<=1;i++)
                            for(int j=-1;j<=1;j++)
                            {
                                long key=Square(p.x+i*Cell,p.z+j*Cell);
                                if(!lanes.TryGetValue(key,out var list)) lanes[key]=list=new List<(Vector3,int,float)>();
                                list.Add((p,e,half));
                            }
                    }
                foreach(char node in CityRoads.Ids)
                    if(node!=MarketRoad.Node) for(float x=-Disc-Cell;x<=Disc+Cell;x+=Cell)
                        for(float z=-Disc-Cell;z<=Disc+Cell;z+=Cell)
                            discs[Square(CityRoads.Node(node).x+x,CityRoads.Node(node).z+z)]=node;
            }
            bool harbour=part.StartsWith("Harbour");
            float high=harbour?Open:Bough;
            foreach(var p in s.Samples())
            {
                guarded++;
                long here=Square(p.x,p.z);
                bool found=false;
                if(lanes.TryGetValue(here,out var close))
                {
                    // Compare with the nearest point of each road, because a hill road climbs.
                    for(int k=0;k<close.Count;k++) near[close[k].road]=float.MaxValue;
                    foreach(var (at,road,half) in close)
                    {
                        float far=(at.x-p.x)*(at.x-p.x)+(at.z-p.z)*(at.z-p.z);
                        if(far<near[road]) { near[road]=far;above[road]=p.y-at.y;room[road]=half; }
                    }
                    foreach(var (_,road,_) in close)
                        if(above[road]>Low && near[road]<room[road]*room[road] && above[road]<(harbour || near[road]<(room[road]-Fringe)*(room[road]-Fringe)?high:Shrub)) { Report(p,above[road],"road "+links[road].Id,part);found=true;break; }
                }
                if(found || !discs.TryGetValue(here,out char junction)) continue;
                var c=CityRoads.Node(junction);
                float up=p.y-c.y;
                if(up>Low && up<high && (c.x-p.x)*(c.x-p.x)+(c.z-p.z)*(c.z-p.z)<Disc*Disc && !CrossingLayout.Paved(junction,p) && (p-Bay).sqrMagnitude>20*20) Report(p,up,"junction "+junction,part);
            }
            Guarded=guarded;
        }

        // The lowest point at each place, so that one large object cannot hide another.
        readonly Dictionary<string,(float up,string line)> places=new Dictionary<string,(float,string)>();
        void Report(Vector3 p,float up,string place,string part)
        {
            Obstacle=Obstacle??$"{place} at {p}";
            string key=$"{place} {Mathf.RoundToInt(p.x/12)} {Mathf.RoundToInt(p.z/12)}";
            if(!places.TryGetValue(key,out var lowest) || up<lowest.up) places[key]=(up,$"{place} at {p} from {part}");
        }

        void Survey()
        {
            Surface.Inspect=null;
            foreach(var found in places.Values) Debug.Log("SCENERY IN THE WAY "+found.line);
            places.Clear();
        }
    }
}
#endif
