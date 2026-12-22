using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Distances are in metres. The five end tangents stay level and straight to
    // the 98 m mesh seam. Each street can still be driven in either direction.
    public static class MarketRoad
    {
        public const char Node='D';
        public const float HalfWidth=9, Lane=3.6f, Seam=98, TurnRadius=30;
        public static Vector3 Centre=>CityRoads.Node(Node);
        public static float Distance(Street road,float m)=>road.Id[0]==Node?m:road.Line.Length-m;
        public static float TaperEnd(Street road)=>NightDistrict.Zone(road.Id)==1?road.Line.Length-110:262;
        public static bool Active(Street road,float m)=>road.Id.Contains(Node) && Distance(road,m)<TaperEnd(road);
        public static float Width(Street road,float m)
        {
            if(!Active(road,m)) return road.Line.HalfWidth(m);
            float gap=TaperEnd(road)-Distance(road,m);
            return Mathf.SmoothStep(CityRoads.HalfWidth,HalfWidth,gap/120);
        }

        public static float Trim(char node,float angle)
        {
            if(node!=Node) return CityRoads.Trim;
            // Keep a consistent racing radius even where the bypass meets the grid.
            return Mathf.Max(12,TurnRadius*Mathf.Tan(Mathf.Abs(angle)*Mathf.Deg2Rad*.5f));
        }

        public readonly struct Corner
        {
            public readonly Vector3 Start,End,Pivot;
            public readonly float Tangent,Radius,Sweep;
            public Corner(Vector3 a, Vector3 b)
            {
                float gap=Vector3.Angle(a,b);
                float slope=Mathf.Tan(gap*Mathf.Deg2Rad*.5f);
                // The acute splitter between the hill and flyover has no direct
                // racing turn. Shorten its nose to keep the crossings separate.
                Tangent=Mathf.Min(58,(TurnRadius+3)/slope);
                Radius=Tangent*slope-HalfWidth;
                Sweep=gap-180;
                Start=Centre+a*Tangent+Vector3.Cross(Vector3.up,a)*HalfWidth;
                End=Centre+b*Tangent-Vector3.Cross(Vector3.up,b)*HalfWidth;
                Pivot=Start+Vector3.Cross(Vector3.up,a)*Radius;
            }

            public Vector3 At(float t)=>Pivot+Quaternion.AngleAxis(Sweep*t,Vector3.up)*(Start-Pivot);
        }

        public static List<Vector3> Exits()
        {
            var exits=new List<Vector3>();
            foreach(var road in CityRoads.Links)
                if(road.Id.Contains(Node)) exits.Add((road.From(Node,Seam)-Centre).normalized);
            exits.Sort((a,b)=>Mathf.Atan2(a.x,a.z).CompareTo(Mathf.Atan2(b.x,b.z)));
            return exits;
        }
    }
}
