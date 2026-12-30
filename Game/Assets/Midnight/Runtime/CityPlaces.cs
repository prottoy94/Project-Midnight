using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal enum PlaceKind { Start,Meet,Shop }

    // Somewhere to stop in free drive. The streets, both maps and the direction signs share this table.
    internal sealed class CityPlace
    {
        public readonly PlaceKind Kind;
        public readonly string Id,Name,Hint,Tag;
        public readonly char Node;              // the junction it belongs to
        public readonly Street Road;            // starts only: the road, and the metres along it
        public readonly float Along;
        public readonly Vector3 At,Face;        // a start faces along the race, the others face their junction
        public readonly int[] Events,Slots;
        public readonly string Tone;
        public readonly Color32 Colour;
        public readonly Goal Goal;
        public string Record=>"place-"+Id;

        // The start line that several races may share.
        public CityPlace(Street road,char from,int[] events,string id,string name)
        {
            Kind=PlaceKind.Start;
            Road=road;Node=from;Events=events;
            Along=from==road.Id[0]?Course.Start:road.Line.Length-Course.Start;
            At=road.Line.At(Along);
            Face=road.Line.Forward(Along)*(from==road.Id[0]?1:-1);
            Id=id;Name=name;Tag="";Hint="";Slots=null;Tone="FFBF49";Colour=Shade(Tone);
            Goal=new Goal(this);
        }

        public CityPlace(PlaceKind kind,string id,string name,char node,float bearing,string tag,string hint,string tone,int[] list)
        {
            Kind=kind;Id=id;Name=name;Node=node;Tag=tag;Hint=hint;Tone=tone;Colour=Shade(tone);
            var way=Quaternion.Euler(0,bearing,0)*Vector3.forward;
            At=CityRoads.Node(node)+way*CityPlaces.Ring;
            Face=-way;
            if(kind==PlaceKind.Shop) Slots=list; else Events=list;
            Goal=new Goal(this);
        }

        static Color32 Shade(string hex)
        {
            int rgb=System.Convert.ToInt32(hex,16);
            return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        }

        // Whether a car stands where this place expects one.
        public bool Holds(Vector3 p)
        {
            var d=p-At;
            if(Mathf.Abs(d.y)>5) return false;
            if(Kind==PlaceKind.Start)
                return Mathf.Abs(Vector3.Dot(d,Face)+CityPlaces.Grid)<CityPlaces.Zone &&
                    Mathf.Abs(Vector3.Dot(d,Vector3.Cross(Vector3.up,Face)))<MarketRoad.Width(Road,Along)+1;
            d.y=0;
            return d.magnitude<(Kind==PlaceKind.Meet?CityPlaces.Lot:CityPlaces.Door);
        }
    }

    // Where a route ends: a junction, a point on a road or a place beside a junction.
    public sealed class Goal
    {
        public readonly char Node='-';
        public readonly Street Road;
        public readonly float Along;
        internal readonly CityPlace Place;
        static readonly Dictionary<char,Goal> stops=new Dictionary<char,Goal>();

        Goal(char node) { Node=node; }
        internal Goal(CityPlace place)
        {
            Place=place;
            if(place.Kind==PlaceKind.Start) { Road=place.Road;Along=place.Along; }
            else Node=place.Node;
        }
        public string Name=>Place!=null?Place.Name:CityRoads.Name(Node);
        public Vector3 Spot=>Place!=null?Place.At:CityRoads.Node(Node);

        // One goal for each junction, so that two of them can be compared.
        public static implicit operator Goal(char node)
        {
            if(!stops.TryGetValue(node,out var goal)) stops[node]=goal=new Goal(node);
            return goal;
        }
        public static bool operator==(Goal a,Goal b)=>ReferenceEquals(a,b);
        public static bool operator!=(Goal a,Goal b)=>!ReferenceEquals(a,b);
        public override bool Equals(object other)=>ReferenceEquals(this,other);
        public override int GetHashCode()=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }

    internal static class CityPlaces
    {
        // Meets and shops stand between two exits, outside the circle that traffic uses.
        public const float Ring=90.5f,Lot=17,Door=4.6f;
        // Cars line up this far before the line, and may stop within Zone of that point.
        public const float Grid=4,Zone=9;
        // A driver this close finds a place.
        public const float Sight=125;
        // The middle of the bay that a meet keeps free for the visitor.
        public const int Spaces=7;

        static List<CityPlace> all;
        public static List<CityPlace> All=>all??(all=Build(CityBook.Load().events));

        public static List<CityPlace> Build(EventSpec[] events)
        {
            var list=new List<CityPlace>();
            var starts=new List<string>();
            foreach(var e in events)
            {
                string road=e.path.Substring(0,2);
                if(!starts.Contains(road)) starts.Add(road);
            }
            foreach(string road in starts)
            {
                var races=new List<int>();
                for(int i=0;i<events.Length;i++) if(events[i].path.StartsWith(road,System.StringComparison.Ordinal)) races.Add(i);
                list.Add(new CityPlace(CityRoads.Between(road[0],road[1]),road[0],races.ToArray(),"start-"+road,events[races[0]].title));
            }
            int[] Races(int first,int last,int[] more)
            {
                var races=new List<int>();
                for(int i=first;i<=last && i<events.Length;i++) races.Add(i);
                foreach(int i in more) if(i<events.Length) races.Add(i);
                return races.ToArray();
            }
            void Meet(string id,string name,char node,float bearing,string tone,string hint,int first,int last,params int[] more)=>
                list.Add(new CityPlace(PlaceKind.Meet,id,name,node,bearing,"",hint,tone,Races(first,last,more)));
            void Shop(string id,string name,char node,float bearing,string tag,string tone,string hint,params int[] slots)=>
                list.Add(new CityPlace(PlaceKind.Shop,id,name,node,bearing,tag,hint,tone,slots));

            Meet("pier","Pier Nine meet",'H',180,"38ECD9","They wait where the ferries tie up.",0,3,38);
            Meet("ridge","Scarlet Ridge meet",'C',126,"FF5169","High up, with the harbour below.",4,7,36);
            Meet("crown","Crown Transit meet",'F',132,"FFBF49","Look between the glass towers.",8,11,35,39);
            Meet("pass","Akari Pass meet",'O',207,"FF9A4A","A view deck among the cedars.",12,16);
            Meet("flight","Terminal One meet",'V',130,"6BDFFF","Close enough to hear the jets.",17,21,37);
            Meet("gate","Dragon Gate meet",'1',155,"FF4A3A","Red lanterns and a painted gate.",22,26,34);
            Meet("moon","Moon Terrace meet",'8',168,"B9A2FF","The highest terrace in the city.",27,30);
            Meet("aurora","Aurora Deck meet",'Λ',108,"FF5DC8","The upper city, below a jellyfish of light.",31,33);

            Shop("tyres","Container Yard Tyres",'I',156,"TYRES","FFBF49","Rubber, stacked behind the containers.",GarageBook.Tyres,GarageBook.Rims,GarageBook.Wheels);
            Shop("paint","Neon Cross Paint",'E',225,"PAINT","FF5DAA","Colour, below the flyover.",GarageBook.Paint,GarageBook.Finish,GarageBook.Livery,GarageBook.Second,GarageBook.Glow);
            Shop("motors","Hangar West Motors",'X',228,"MOTORS","6BDFFF","Engines, next to the old hangars.",GarageBook.Engine,GarageBook.Boost,GarageBook.Weight);
            Shop("brakes","Quarry Bend Brakes",'N',345,"BRAKES","FF5A3C","Brakes and springs, where the climb begins.",GarageBook.Brakes,GarageBook.Springs);
            Shop("aero","Breakwater Aero",'T',131,"AERO","38ECD9","Wings, out where the wind is.",GarageBook.Front,GarageBook.Sides,GarageBook.Aero);
            return list;
        }
    }
}
