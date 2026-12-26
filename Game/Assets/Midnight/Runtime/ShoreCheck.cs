#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // For the road check only: nothing of the harbour and airport scenery may stand
        // inside the room that a car and its camera need above a road or a junction.
        static readonly bool Guarding=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-quayCheck")>=0;
        const float Clear=13.6f,Low=.25f,High=5.4f,Disc=84,Cell=16;
        Dictionary<(int,int),List<(Vector3 at,string road)>> lanes;
        int guarded;
        public static string Obstacle { get; private set; }
        public static int Guarded { get; private set; }

        void Guard(Surface s)
        {
            if(!Guarding) return;
            if(lanes==null)
            {
                lanes=new Dictionary<(int,int),List<(Vector3,string)>>();
                foreach(var e in CityRoads.Links)
                    for(float m=0;m<=e.Line.Length;m+=2)
                    {
                        var p=e.Line.At(m);
                        var key=(Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.z/Cell));
                        if(!lanes.TryGetValue(key,out var list)) lanes[key]=list=new List<(Vector3,string)>();
                        list.Add((p,e.Id));
                    }
            }
            foreach(var p in s.Samples())
            {
                guarded++;
                int x=Mathf.FloorToInt(p.x/Cell),z=Mathf.FloorToInt(p.z/Cell);
                for(int i=-1;i<=1;i++)
                    for(int j=-1;j<=1;j++)
                    {
                        if(!lanes.TryGetValue((x+i,z+j),out var list)) continue;
                        foreach(var (at,road) in list)
                        {
                            float up=p.y-at.y;
                            if(up<Low || up>High || (at.x-p.x)*(at.x-p.x)+(at.z-p.z)*(at.z-p.z)>=Clear*Clear) continue;
                            Report(p,"road "+road);
                            goto next;
                        }
                    }
                foreach(char node in CityRoads.Ids)
                {
                    var c=CityRoads.Node(node);
                    float up=p.y-c.y;
                    if(up>Low && up<High && (c.x-p.x)*(c.x-p.x)+(c.z-p.z)*(c.z-p.z)<Disc*Disc) { Report(p,"junction "+node);break; }
                }
                next:;
            }
            Guarded=guarded;
        }

        // One line for each place, so that one large object cannot hide another.
        readonly HashSet<string> places=new HashSet<string>();
        void Report(Vector3 p,string place)
        {
            Obstacle=Obstacle??$"{place} at {p}";
            if(places.Add($"{place} {Mathf.RoundToInt(p.x/12)} {Mathf.RoundToInt(p.z/12)}")) Debug.Log($"SCENERY IN THE WAY {place} at {p}");
        }
    }
}
#endif
