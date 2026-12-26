using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    public enum CityStyle
    {
        Tenement,   // shops behind an arcade, homes built over the pavement
        Composite,  // ten floors of metal windows and small extensions
        Pencil,     // a thin tower on a podium of shops
        Shophouse,  // two or three floors under a tiled roof
        Townhouse,  // timber lattice, curtains and paper lanterns
        Flats,      // concrete balconies and a lit stair
        Mart,       // one very bright shop, open all night
        Parking,
        TramStop,
        Garden,
        Viaduct,    // low shops and bars under an elevated road
        Lane,
        Tenants,    // a narrow building with a sign for every floor
        Screens,    // a wall-sized display above the shops
        Office,     // a glass tower behind a small plaza
        TeaRooms,   // red columns, carved balconies and a curved tile roof
        Guild,      // an association hall with a loggia and gilded boards
        Shoprow,    // painted shops with iron balconies and crowded signs
        Stalls,     // an open market under striped canopies
        MoonGarden, // a walled garden behind a round gate
        Highrise,   // a very thin tower on a podium of parking decks
        StoneWall,  // a masonry wall that holds the hill, with banyans
        HillStairs, // covered steps and an escalator between two buildings
        HarbourTerrace, // open paving with a rail towards the harbour
        Godown,     // a warehouse with loading bays and floors of workshops
        Depot,      // stacks of empty containers behind a fence
        LorryPark,
        Fuel,       // a filling station under a lit canopy
        BoxYard     // the fence and gates of the container terminal
    }

    // Small repeatable random numbers. The same street always grows the same city.
    public struct Dice
    {
        uint state;
        public Dice(int seed)
        {
            state=(uint)seed*2654435761u+0x9E3779B9u;
            if(state==0) state=1;
            for(int i=0;i<3;i++) Next();
        }
        public float Next()
        {
            state^=state<<13;state^=state>>17;state^=state<<5;
            return (state>>8)/16777216f;
        }
        public float Between(float a,float b)=>a+(b-a)*Next();
        public int Pick(int count)=>Mathf.Min(count-1,(int)(Next()*count));
        public bool Chance(float odds)=>Next()<odds;
    }

    public readonly struct CityPlot
    {
        // Balconies and brackets stay inside this distance from the shop windows.
        public const float Reach=4.6f, Storey=3.05f, Ground=4.6f;
        public readonly MarketLot Lot;
        public readonly CityStyle Style;
        public readonly bool Scaffold;
        public CityPlot(MarketLot lot,CityStyle style,bool scaffold) { Lot=lot;Style=style;Scaffold=scaffold; }
    }

    // A single tower behind the first row of buildings.
    public readonly struct CityTower
    {
        public readonly MarketLot Lot;
        public readonly float Height;
        public readonly bool Office;
        public CityTower(MarketLot lot,float height,bool office) { Lot=lot;Height=height;Office=office; }
    }

    // A sign on brackets over the carriageway. In is the distance from the
    // centre of the road to its inner edge, Low is the height of its lower edge.
    public readonly struct RoadSign
    {
        public readonly Vector3 Road,Out,Along;
        // Wall is where the brackets meet the building.
        public readonly float In,Width,Low,Height,Wall;
        public readonly bool Down;
        public readonly int Seed,Mood;
        public RoadSign(Vector3 road,Vector3 outwards,float inner,float width,float low,float height,float wall,bool down,int seed,int mood=0)
        {
            Mood=mood;
            Road=road;Out=outwards;Along=Vector3.Cross(outwards,Vector3.up);
            In=inner;Width=width;Low=low;Height=height;Wall=wall;Down=down;Seed=seed;
        }
        public Vector3 Centre=>Road+Out*(In+Width*.5f)+Vector3.up*(Low+Height*.5f);
    }

    // One of the four gates of Chinatown. Two columns stand behind the rails and
    // two more on the pavement, so nothing narrows the carriageway.
    public readonly struct CityGate
    {
        public readonly Vector3 Road,Along;
        public readonly float Half,Distance;
        public readonly string Word;
        public readonly int Style;
        public const float Clearance=7.6f, Wing=5.6f, Depth=5.2f;
        public CityGate(Vector3 road,Vector3 along,float half,float distance,string word,int style)
        { Road=road;Along=along;Half=half;Distance=distance;Word=word;Style=style; }
    }

    // A covered crossing between two buildings.
    public readonly struct CityBridge
    {
        public readonly Vector3 Road,Along;
        public readonly float Distance;
        public const float Clearance=7.4f, Half=23.1f;
        public CityBridge(Vector3 road,Vector3 along,float distance) { Road=road;Along=along;Distance=distance; }
    }

    // Plans the Old Quarter and Glass Mile from the road network. Everything is
    // data, so the tests can measure clearances without building a mesh.
    public static class DistrictLayout
    {
        // Width of the plots at both ends of a bridge in Ridge Heights.
        const float RidgeLanding=11.2f;
        public const float Setback=6.2f, RimRadius=121, Deck=1.3f;
        public const string Rims="JKLMEF1234ABC";
        static Dictionary<string,List<CityPlot>> rows;
        static Dictionary<string,List<CityTower>> towers;
        static readonly List<MarketLot> placed=new List<MarketLot>();
        static readonly Dictionary<(int,int),List<int>> squares=new Dictionary<(int,int),List<int>>();
        static List<MarketLot> market;

        public static bool Rebuilt(Street road)
        {
            int zone=NightDistrict.Zone(road.Id);
            return zone==6 || zone==2 || zone==NightDistrict.Chinatown || zone==NightDistrict.Ridge || Docks(road.Id);
        }
        public static bool Docks(string id)=>id=="GH" || id=="HI";
        // The ferry tunnel runs so far below the docks that buildings stand above it.
        public static bool Buried(Street road,Vector3 p)=>road.Level==Midnight.Deck.Tunnel &&
            road.Line.At(road.Line.Nearest(p,out _)).y<p.y-13.4f;
        public static bool Tram(Street road)=>road.Id=="JK" || road.Id=="KL";
        // The two streets along the hillside, open towards the harbour on their right.
        static bool Contour(string id)=>id=="AB" || id=="BC";
        static bool Heights(string id)=>id[0]=='@'?"ABC".IndexOf(id[1])>=0:NightDistrict.Zone(id)==NightDistrict.Ridge;
        // Tokyo's back lanes carry their power on poles.
        public static bool Poles(Street road)=>road.Id=="LM" || road.Id=="MK" || road.Id=="MJ" || road.Id=="GL";
        static float SignOdds(string id)=>id=="13"?.62f:id=="12" || id=="14"?.46f:id=="M1" || id=="34"?.38f:id=="23"?.3f:id=="4L"?.34f:id=="KD"?.88f:id=="JK"?.64f:id=="KL"?.66f:id=="AD" || id=="BE" || id=="CF"?.26f:0;

        public static IReadOnlyList<CityPlot> Row(Street road,int side) { Plan();return rows[road.Id+(side<0?"-":"+")]; }
        public static IReadOnlyList<CityPlot> Rim(char node) { Plan();return rows["@"+node]; }
        public static IReadOnlyList<CityTower> Backdrop(Street road) { Plan();return towers[road.Id]; }
        public static IReadOnlyList<CityTower> Backdrop(char node) { Plan();return towers["@"+node]; }

        public static float Front(Street road,float m)=>MarketRoad.Width(road,m)+Setback;

        static void Plan()
        {
            if(rows!=null) return;
            var made=new Dictionary<string,List<CityPlot>>();
            var tall=new Dictionary<string,List<CityTower>>();
            placed.Clear();squares.Clear();
            market=new List<MarketLot>(MarketLayout.Corners());
            foreach(char end in "EG")
                for(int side=-1;side<=1;side+=2)
                    market.AddRange(MarketLayout.Row(CityRoads.Between('D',end),side));
            foreach(char node in Rims) made["@"+node]=Around(node);
            foreach(var road in CityRoads.Links)
            {
                if(!Rebuilt(road)) continue;
                for(int side=-1;side<=1;side+=2) made[road.Id+(side<0?"-":"+")]=Terrace(road,side);
            }
            foreach(var road in CityRoads.Links) if(Rebuilt(road)) tall[road.Id]=Behind(road);
            foreach(char node in Rims) tall["@"+node]=Behind(node);
            tall["DF"]=Beside(CityRoads.Between('D','F'));
            towers=tall;
            rows=made;
        }

        static (CityStyle,float)[] Mix(string id,float part,int side=0)
        {
            if(Contour(id)) return side<0?
                new[]{(CityStyle.Highrise,3.4f),(CityStyle.StoneWall,3.6f),(CityStyle.HillStairs,1.1f),(CityStyle.Pencil,1.1f),(CityStyle.Flats,.9f),(CityStyle.Tenement,.7f)}:
                new[]{(CityStyle.HarbourTerrace,12f),(CityStyle.Shophouse,1.6f),(CityStyle.Flats,.9f),(CityStyle.Townhouse,.8f)};
            // Boxes and gates towards the water, workshops and lorries towards the city.
            if(Docks(id)) return side>0?
                new[]{(CityStyle.BoxYard,9f),(CityStyle.Shophouse,.4f),(CityStyle.LorryPark,.8f)}:
                new[]{(CityStyle.Godown,6.4f),(CityStyle.Depot,1.7f),(CityStyle.LorryPark,1.3f),(CityStyle.Fuel,.8f),(CityStyle.Composite,.6f),(CityStyle.Shophouse,.7f),(CityStyle.Tenement,.3f)};
            switch(id)
            {
                case "AD":case "BE":case "CF":return part<.6f?
                    new[]{(CityStyle.Highrise,2.6f),(CityStyle.StoneWall,2.4f),(CityStyle.Tenement,1.8f),(CityStyle.Pencil,1.6f),(CityStyle.HillStairs,.9f),(CityStyle.Flats,1.2f),(CityStyle.Garden,.5f)}:
                    new[]{(CityStyle.Tenement,3f),(CityStyle.Pencil,1.8f),(CityStyle.Composite,1.6f),(CityStyle.Highrise,1.4f),(CityStyle.Shophouse,1.2f),(CityStyle.StoneWall,.8f),(CityStyle.Mart,.3f)};
                case "@A":return new[]{(CityStyle.Highrise,2.6f),(CityStyle.StoneWall,1.6f),(CityStyle.Tenement,1.8f),(CityStyle.Pencil,1.2f)};
                case "@B":return new[]{(CityStyle.StoneWall,2.6f),(CityStyle.Highrise,1.8f),(CityStyle.Tenement,1.2f),(CityStyle.Garden,.8f)};
                case "@C":return new[]{(CityStyle.Highrise,2.2f),(CityStyle.StoneWall,2.2f),(CityStyle.Flats,1.2f)};
                case "KD":return new[]{(CityStyle.Composite,5f),(CityStyle.Tenement,3f),(CityStyle.Pencil,2.2f),(CityStyle.Shophouse,.8f)};
                case "JK":return new[]{(CityStyle.Tenement,6f),(CityStyle.Composite,1.8f),(CityStyle.Pencil,1.9f),(CityStyle.Shophouse,1.4f),(CityStyle.Garden,.35f)};
                case "KL":return new[]{(CityStyle.Tenement,4f),(CityStyle.Composite,3.4f),(CityStyle.Pencil,1.2f),(CityStyle.Shophouse,2f),(CityStyle.Garden,.25f)};
                case "LM":return new[]{(CityStyle.Townhouse,5f),(CityStyle.Flats,3.4f),(CityStyle.Shophouse,2.4f),(CityStyle.Mart,.45f),(CityStyle.Parking,.8f),(CityStyle.Garden,.7f)};
                case "MK":return new[]{(CityStyle.Townhouse,3.6f),(CityStyle.Flats,4f),(CityStyle.Shophouse,1.8f),(CityStyle.Tenants,1.2f),(CityStyle.Mart,.5f),(CityStyle.Parking,.8f)};
                case "MJ":return new[]{(CityStyle.Townhouse,4.4f),(CityStyle.Flats,2.6f),(CityStyle.Shophouse,2.2f),(CityStyle.Garden,1.1f),(CityStyle.Parking,.7f),(CityStyle.Mart,.35f)};
                case "JA":return new[]{(CityStyle.Pencil,2.4f),(CityStyle.Tenement,2.4f),(CityStyle.Flats,2f),(CityStyle.Garden,1.7f)};
                case "GL":return new[]{(CityStyle.Shophouse,3.6f),(CityStyle.Tenement,2.6f),(CityStyle.Flats,2.2f),(CityStyle.Garden,1.2f),(CityStyle.Parking,.6f),(CityStyle.Mart,.4f)};
                case "EF":return part<.52f?new[]{(CityStyle.Tenants,6f),(CityStyle.Screens,1.2f),(CityStyle.Pencil,.7f)}:
                    new[]{(CityStyle.Office,5f),(CityStyle.Screens,.7f),(CityStyle.Tenants,.5f)};
                case "EH":return new[]{(CityStyle.Tenants,6f),(CityStyle.Screens,.8f),(CityStyle.Flats,1.6f),(CityStyle.Mart,.35f),(CityStyle.Parking,.4f)};
                case "FI":return new[]{(CityStyle.Office,5f),(CityStyle.Screens,.5f),(CityStyle.Tenants,1f),(CityStyle.Garden,.4f)};
                // Lantern Street runs from Dragon Gate to the temple.
                case "13":return new[]{(CityStyle.TeaRooms,3.4f),(CityStyle.Shoprow,4.6f),(CityStyle.Guild,2.2f),(CityStyle.Stalls,.7f)};
                case "12":return new[]{(CityStyle.Shoprow,4f),(CityStyle.TeaRooms,2.4f),(CityStyle.Guild,2f),(CityStyle.Tenement,1.4f),(CityStyle.MoonGarden,.6f)};
                case "14":return new[]{(CityStyle.Shoprow,4.2f),(CityStyle.TeaRooms,1.8f),(CityStyle.Tenement,2.2f),(CityStyle.Guild,1.2f),(CityStyle.Stalls,1.1f)};
                case "M1":return part<.45f?new[]{(CityStyle.Tenement,3f),(CityStyle.Shoprow,3f),(CityStyle.Flats,1.6f),(CityStyle.Shophouse,1.4f)}:
                    new[]{(CityStyle.Shoprow,4f),(CityStyle.TeaRooms,1.8f),(CityStyle.Guild,1.6f),(CityStyle.Tenement,1f)};
                case "23":return new[]{(CityStyle.TeaRooms,2.6f),(CityStyle.MoonGarden,1.3f),(CityStyle.Townhouse,2.2f),(CityStyle.Guild,1.6f),(CityStyle.Shoprow,1.6f)};
                case "34":return new[]{(CityStyle.Shoprow,3.4f),(CityStyle.Tenement,2.6f),(CityStyle.Stalls,1.2f),(CityStyle.Flats,1.4f),(CityStyle.TeaRooms,1f)};
                case "4L":return part<.34f?new[]{(CityStyle.Shoprow,3.6f),(CityStyle.Tenement,2.4f),(CityStyle.Stalls,1f),(CityStyle.TeaRooms,1f)}:
                    part<.7f?new[]{(CityStyle.Composite,2.6f),(CityStyle.Flats,3f),(CityStyle.Garden,1.2f),(CityStyle.Parking,.8f),(CityStyle.Mart,.4f)}:
                    new[]{(CityStyle.Tenement,3f),(CityStyle.Shophouse,2.4f),(CityStyle.Composite,1.6f),(CityStyle.Flats,1.4f)};
                case "25":return new[]{(CityStyle.TeaRooms,5f),(CityStyle.Townhouse,2.4f)};
                case "@1":return new[]{(CityStyle.Shoprow,3f),(CityStyle.Guild,2f),(CityStyle.TeaRooms,2f)};
                case "@2":return new[]{(CityStyle.TeaRooms,3f),(CityStyle.Guild,1.6f),(CityStyle.Shoprow,1.6f)};
                case "@3":return new[]{(CityStyle.TeaRooms,3.4f),(CityStyle.Guild,2.4f),(CityStyle.Shoprow,1f)};
                case "@4":return new[]{(CityStyle.Shoprow,3.4f),(CityStyle.Tenement,2f),(CityStyle.TeaRooms,1f)};
                case "@J":return new[]{(CityStyle.Tenement,5f),(CityStyle.Shophouse,2f),(CityStyle.Pencil,1.5f)};
                case "@K":return new[]{(CityStyle.Composite,4f),(CityStyle.Pencil,2.4f),(CityStyle.Tenement,2f)};
                case "@L":return new[]{(CityStyle.Tenement,3f),(CityStyle.Shophouse,3f),(CityStyle.Flats,1f)};
                case "@M":return new[]{(CityStyle.Flats,3f),(CityStyle.Townhouse,3f),(CityStyle.Shophouse,1f)};
                case "@E":return new[]{(CityStyle.Tenants,4f),(CityStyle.Screens,3f)};
                default:return new[]{(CityStyle.Office,4f),(CityStyle.Screens,1f)};
            }
        }

        static bool Open(CityStyle s)=>s==CityStyle.Mart || s==CityStyle.Parking || s==CityStyle.Garden ||
            s==CityStyle.TramStop || s==CityStyle.Screens || s==CityStyle.Stalls || s==CityStyle.MoonGarden ||
            s==CityStyle.HarbourTerrace || s==CityStyle.HillStairs || s==CityStyle.Depot || s==CityStyle.LorryPark || s==CityStyle.Fuel;

        static CityStyle Choose((CityStyle,float)[] mix,CityStyle last,ref Dice dice)
        {
            float total=0;
            foreach(var (style,weight) in mix) if(!(Open(style) && Open(last))) total+=weight;
            float pick=dice.Next()*total;
            foreach(var (style,weight) in mix)
            {
                if(Open(style) && Open(last)) continue;
                pick-=weight;
                if(pick<=0) return style;
            }
            return mix[0].Item1;
        }

        static (float width,float depth,int floors) Size(CityStyle style,ref Dice d)
        {
            switch(style)
            {
                case CityStyle.Tenement:return (d.Between(9.2f,13.4f),14,4+d.Pick(3));
                case CityStyle.Composite:return (d.Between(14.6f,20.5f),16,8+d.Pick(4));
                case CityStyle.Pencil:return (d.Between(11,14.2f),15,17+d.Pick(11));
                case CityStyle.Shophouse:return (d.Between(6.8f,10),12,1+d.Pick(2));
                case CityStyle.Townhouse:return (d.Between(6.2f,9),11,1);
                case CityStyle.Flats:return (d.Between(12.6f,17.5f),13,3+d.Pick(5));
                case CityStyle.Mart:return (17,13,0);
                case CityStyle.Parking:return (d.Between(15,19),13,0);
                case CityStyle.TramStop:return (27,11,0);
                case CityStyle.Garden:return (d.Between(12.5f,17),13,0);
                case CityStyle.Lane:return (3.5f,14,0);
                case CityStyle.Tenants:return (d.Between(7.4f,11.6f),15,6+d.Pick(5));
                case CityStyle.Screens:return (d.Between(23,29),18,6+d.Pick(3));
                case CityStyle.TeaRooms:return (d.Between(11.5f,16.5f),14,1+d.Pick(3));
                case CityStyle.Guild:return (d.Between(9.4f,13),14,2+d.Pick(3));
                case CityStyle.Shoprow:return (d.Between(6.8f,10.6f),13,2+d.Pick(3));
                case CityStyle.Stalls:return (d.Between(14,18),12,0);
                case CityStyle.MoonGarden:return (d.Between(13,17),13,0);
                case CityStyle.Highrise:return (d.Between(18.5f,24),20,34+d.Pick(17));
                case CityStyle.StoneWall:return (d.Between(12,21),14,0);
                case CityStyle.HillStairs:return (d.Between(8.6f,10),24,0);
                case CityStyle.HarbourTerrace:return (d.Between(25,35),11,0);
                case CityStyle.Godown:return (d.Between(23,35),24,4+d.Pick(5));
                case CityStyle.Depot:return (d.Between(26,38),24,0);
                case CityStyle.LorryPark:return (d.Between(24,33),20,0);
                case CityStyle.Fuel:return (d.Between(22,26),17,0);
                case CityStyle.BoxYard:return (d.Between(26,40),22,0);
                default:return (d.Between(27,35),27,17+d.Pick(20));
            }
        }

        // Walk along the line of shop windows, so neighbours always share a wall
        // even where the road bends.
        static List<CityPlot> Terrace(Street road,int side)=>Terrace(road,side,125,road.Line.Length-125);
        static List<CityPlot> Terrace(Street road,int side,float begin,float end)
        {
            var row=new List<CityPlot>();
            var line=road.Line;
            var dice=new Dice(road.Id[0]*131+road.Id[1]*17+(side+2)*7);
            bool hill=NightDistrict.Zone(road.Id)==NightDistrict.Hills;
            Vector3 Wall(float m)=>line.Lane(m,side*Front(road,m));
            var last=CityStyle.Lane;
            int run=0,until=3+dice.Pick(3),count=0;
            bool stopped=!(Tram(road) && side==(road.Id=="JK"?1:-1));
            float at=begin;
            var bridges=Bridges(road);
            var gates=Gates(road);
            bool contour=Contour(road.Id),port=Docks(road.Id) && side>0;
            while(at<end)
            {
                bool gated=false;
                foreach(var gate in gates)
                    if(at+7>gate.Distance-GateGap && at<gate.Distance+GateGap) { at=gate.Distance+GateGap+.05f;gated=true; }
                if(gated) { last=CityStyle.Lane;continue; }
                var style=Choose(Mix(road.Id,at/line.Length,side),last,ref dice);
                if(run>=until && !hill && !contour && !port && !Open(last)) { style=CityStyle.Lane;run=0;until=4+dice.Pick(4); }
                if(!stopped && at>line.Length*.44f) { style=CityStyle.TramStop;stopped=true; }
                // Both ends of a footbridge land in front of an office lobby.
                float fixedWidth=0;
                if(!contour)
                {
                    foreach(var bridge in bridges)
                        if(at<bridge.Distance+4 && at+27>bridge.Distance-4) style=CityStyle.Office;
                }
                else foreach(var bridge in bridges)
                {
                    // Stairs on the uphill side and a terrace below meet the bridge exactly.
                    float edge=bridge.Distance-RidgeLanding*.5f;
                    if(at>=bridge.Distance || at+34<edge) continue;
                    if(edge-at>.6f)
                    {
                        fixedWidth=Flat(Wall(edge)-Wall(at)).magnitude;
                        style=side<0?CityStyle.StoneWall:CityStyle.HarbourTerrace;
                    }
                    else { fixedWidth=RidgeLanding;style=side<0?CityStyle.HillStairs:CityStyle.HarbourTerrace; }
                }
                bool done=false;
                for(int attempt=0;attempt<3 && !done;attempt++)
                {
                    var (width,depth,floors)=Size(style,ref dice);
                    if(fixedWidth>0) { width=fixedWidth;if(style==CityStyle.HillStairs) floors=1; }
                    // On the inside of a bend only a shorter terrace fits.
                    else if(style==CityStyle.HarbourTerrace || style==CityStyle.BoxYard) width*=attempt==0?1:attempt==1?.60f:.42f;
                    else if(attempt==2 && width>12) { style=Tight(style);(width,depth,floors)=Size(style,ref dice); }
                    var from=Wall(at);
                    float to=at+width;
                    for(int i=0;i<4;i++) to+=width-Flat(Wall(to)-from).magnitude;
                    if(to>end) continue;
                    bool blocked=false;
                    foreach(var gate in gates) blocked|=at<gate.Distance && to>gate.Distance-GateGap;
                    if(blocked) continue;
                    var edge=Flat(Wall(to)-from).normalized;
                    var face=Vector3.Cross(Vector3.up,edge)*-side;
                    if(Vector3.Dot(face,line.At((at+to)*.5f)-from)<0) face=-face;
                    var front=(from+Wall(to))*.5f;
                    front.y=Mathf.Max(line.At(at).y,line.At(to).y);
                    int seed=(road.Id[0]*7+road.Id[1]*3+count*31+(side>0?413:0))&0x7FFF;
                    var lot=new MarketLot(front,face,width,depth,floors,seed,road.Id,0);
                    if(!Free(lot,road)) continue;
                    bool works=(style==CityStyle.Tenement || style==CityStyle.Composite) && dice.Chance(.075f);
                    row.Add(new CityPlot(lot,style,works));
                    Keep(lot);
                    at=to;
                    last=style;
                    if(style!=CityStyle.Lane) run++;
                    count++;
                    done=true;
                }
                // Where a flyover crosses above, use the space below its deck.
                if(!done && !hill && Fit(road,side,at,8.4f+dice.Next()*2.6f,5.5f,count,true,out var low,out float past))
                {
                    row.Add(new CityPlot(low,CityStyle.Viaduct,false));
                    Keep(low);
                    at=past;last=CityStyle.Viaduct;count++;
                    done=true;
                }
                if(!done) { at+=5;last=CityStyle.Lane; }
            }
            return row;
        }

        static bool Fit(Street road,int side,float at,float width,float depth,int count,bool low,out MarketLot lot,out float to)
        {
            var line=road.Line;
            Vector3 Wall(float m)=>line.Lane(m,side*Front(road,m));
            var from=Wall(at);
            to=at+width;
            for(int i=0;i<4;i++) to+=width-Flat(Wall(to)-from).magnitude;
            lot=default;
            if(to>line.Length-125) return false;
            var edge=Flat(Wall(to)-from).normalized;
            var face=Vector3.Cross(Vector3.up,edge)*-side;
            if(Vector3.Dot(face,line.At((at+to)*.5f)-from)<0) face=-face;
            var front=(from+Wall(to))*.5f;
            front.y=Mathf.Max(line.At(at).y,line.At(to).y);
            int seed=(road.Id[0]*7+road.Id[1]*3+count*31+(side>0?413:0))&0x7FFF;
            lot=new MarketLot(front,face,width,depth,0,seed,road.Id,0);
            return Free(lot,road,low);
        }

        // The deck is 1.7 m thick and its beams hang lower.
        public const float UnderDeck=10.5f;
        public static bool Above(Street road,Vector3 p)=>road.Level==Midnight.Deck.Bypass &&
            road.Line.At(road.Line.Nearest(p,out _)).y>p.y+UnderDeck;

        static CityStyle Tight(CityStyle style)=>style==CityStyle.Office || style==CityStyle.Screens?CityStyle.Tenants:
            style==CityStyle.Flats || style==CityStyle.Mart || style==CityStyle.Parking?CityStyle.Townhouse:
            style==CityStyle.Godown?CityStyle.Composite:style>CityStyle.Godown?CityStyle.Shophouse:
            style==CityStyle.Highrise || style==CityStyle.StoneWall?CityStyle.Pencil:style==CityStyle.HarbourTerrace?CityStyle.Shophouse:
            style>=CityStyle.TeaRooms?CityStyle.Shoprow:CityStyle.Tenement;

        // Clear space on both sides of a gate, measured along the road.
        const float GateGap=3.6f;
        public static List<CityGate> Gates(Street road)
        {
            var list=new List<CityGate>();
            foreach(var (id,node,word,style) in new[]{("M1",'1',"青龍",0),("25",'2',"玄武",1),("13",'3',"白虎",2),("4L",'4',"朱鳳",3)})
            {
                if(road.Id!=id) continue;
                float m=id[0]==node?168:road.Line.Length-168;
                list.Add(new CityGate(road.Line.At(m),Flat(road.Line.Forward(m)).normalized,MarketRoad.Width(road,m),m,word,style));
            }
            return list;
        }

        // Where strings of lanterns cross the street, clear of the gates and boards.
        public static List<float> LanternStrings(Street road)
        {
            var list=new List<float>();
            if(NightDistrict.Zone(road.Id)!=NightDistrict.Chinatown) return list;
            float step=road.Id=="13"?17:road.Id=="4L"?34:road.Id=="12" || road.Id=="14"?25:30;
            float end=road.Id=="4L"?road.Line.Length*.36f:road.Line.Length-140;
            for(float m=140;m<end;m+=step)
            {
                bool clear=true;
                foreach(var gate in Gates(road)) if(Mathf.Abs(m-gate.Distance)<8) clear=false;
                if(clear) list.Add(m);
            }
            return list;
        }

        // Tea houses beside the last bend below Lantern Summit.
        public const float VillageFrom=.845f,VillageTo=.955f;
        static List<CityPlot> village;
        public static IReadOnlyList<CityPlot> Village()
        {
            Plan();
            if(village!=null) return village;
            var road=CityRoads.Between('2','5');
            float length=road.Line.Length;
            village=Terrace(road,-1,length*VillageFrom,length*VillageTo);
            village.AddRange(Terrace(road,1,length*(VillageFrom+.012f),length*(VillageTo-.02f)));
            return village;
        }

        // A curved street wall around a junction, facing its centre.
        static List<CityPlot> Around(char node)
        {
            var row=new List<CityPlot>();
            var centre=CityRoads.Node(node);
            var angles=new List<float>();
            foreach(var road in CityRoads.Links)
            {
                if(!road.Id.Contains(node)) continue;
                var f=road.From(node,118)-centre;
                angles.Add(Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg);
            }
            angles.Sort();
            var dice=new Dice(node*977);
            int count=0;
            for(int i=0;i<angles.Count;i++)
            {
                float a=angles[i]+10.6f,b=(i+1<angles.Count?angles[i+1]:angles[0]+360)-10.6f;
                var last=CityStyle.Lane;
                while(a<b)
                {
                    var style=Choose(Mix("@"+node,0),last,ref dice);
                    bool done=false;
                    for(int attempt=0;attempt<4 && !done;attempt++)
                    {
                        if(attempt==2) style=Tight(style);
                        var (width,depth,floors)=Size(style,ref dice);
                        float sweep=2*Mathf.Asin(width*.5f/RimRadius)*Mathf.Rad2Deg;
                        if(a+sweep>b || QuayStreets.Overlook(node,a) || QuayStreets.Overlook(node,a+sweep)) continue;
                        var outwards=Quaternion.Euler(0,a+sweep*.5f,0)*Vector3.forward;
                        float radius=RimRadius*Mathf.Cos(sweep*.5f*Mathf.Deg2Rad);
                        var lot=new MarketLot(centre+outwards*radius+Vector3.up*Deck,-outwards,width,depth,floors,
                            (node*41+count*29)&0x7FFF,"@"+node,0);
                        if(!Free(lot,null)) continue;
                        row.Add(new CityPlot(lot,style,style==CityStyle.Tenement && dice.Chance(.08f)));
                        Keep(lot);
                        a+=sweep;last=style;count++;
                        done=true;
                    }
                    if(!done) { a+=2.4f;last=CityStyle.Lane; }
                }
            }
            return row;
        }

        static Vector3 Flat(Vector3 v) { v.y=0;return v; }

        public static float PlanDistance(RoadLine line,Vector3 p)
        {
            float best=float.PositiveInfinity;
            foreach(var q in line.Points)
            {
                float x=q.x-p.x,z=q.z-p.z,d=x*x+z*z;
                if(d<best) best=d;
            }
            return Mathf.Sqrt(best);
        }

        static bool Near(Bounds b,Vector3 p,float r)=>p.x>b.min.x-r && p.x<b.max.x+r && p.z>b.min.z-r && p.z<b.max.z+r;

        static bool Free(MarketLot lot,Street own,bool low=false)
        {
            var middle=lot.Point(0,0,-lot.Depth*.5f);
            float radius=.5f*Mathf.Sqrt(lot.Width*lot.Width+lot.Depth*lot.Depth)+CityPlot.Reach;
            foreach(var road in CityRoads.Links)
            {
                if(road==own) continue;
                float need=CityRoads.HalfWidth+7;
                if(!Near(road.Line.Extent,middle,radius+need) || PlanDistance(road.Line,middle)>radius+need) continue;
                for(int i=-2;i<=2;i++)
                for(int j=0;j<3;j++)
                {
                    var p=lot.Point(i*.25f*lot.Width,0,j==0?CityPlot.Reach:-lot.Depth*.5f*j);
                    if(PlanDistance(road.Line,p)<need && !(low && Above(road,p)) && !Buried(road,p)) return false;
                }
            }
            // A wide plot inside a bend would push its pavement through the rail.
            if(own!=null)
                for(int i=-2;i<=2;i++)
                {
                    var p=lot.Point(i*.25f*lot.Width,0,CityPlot.Reach);
                    float m=own.Line.Nearest(p,out _);
                    if(PlanDistance(own.Line,p)<MarketRoad.Width(own,m)+1.3f) return false;
                }
            for(int i=-1;i<=1;i++)
            for(int j=0;j<2;j++)
            {
                var p=lot.Point(i*.5f*lot.Width,0,j==0?CityPlot.Reach:-lot.Depth);
                foreach(var node in CityRoads.Nodes) if(Flat(node-p).sqrMagnitude<115.6f*115.6f) return false;
                if(CityLandscape.Reserved(p,2)) return false;
                foreach(var stall in market) if(stall.Clearance(p)<1) return false;
            }
            foreach(var stall in market)
                if(Flat(stall.Front-lot.Front).sqrMagnitude<60*60 && Overlap(stall,lot,.4f)) return false;
            return !Touches(lot,own!=null && placed.Count>0?placed.Count-1:-1);
        }

        static (int,int) Square(Vector3 p)=>(Mathf.FloorToInt(p.x/50),Mathf.FloorToInt(p.z/50));
        static void Keep(MarketLot lot)
        {
            var key=Square(lot.Point(0,0,-lot.Depth*.5f));
            if(!squares.TryGetValue(key,out var list)) squares[key]=list=new List<int>();
            list.Add(placed.Count);
            placed.Add(lot);
        }

        // The previous building shares a wall, so allow for the small wedge where
        // two backs meet on the inside of a bend.
        static bool Touches(MarketLot lot,int neighbour)
        {
            var (x,z)=Square(lot.Point(0,0,-lot.Depth*.5f));
            for(int i=x-1;i<=x+1;i++)
            for(int j=z-1;j<=z+1;j++)
            {
                if(!squares.TryGetValue((i,j),out var list)) continue;
                foreach(int id in list) if(Overlap(placed[id],lot,id==neighbour?-1.6f:.1f)) return true;
            }
            return false;
        }

        // True where no building has its place, for trees between them.
        public static bool Vacant(Vector3 p,float r)
        {
            Plan();
            return !Touches(new MarketLot(p+Vector3.forward*r,Vector3.forward,r*2,r*2,0,0,"",0),-1);
        }

        public static bool Overlap(MarketLot a,MarketLot b,float gap)
        {
            var between=a.Point(0,0,-a.Depth*.5f)-b.Point(0,0,-b.Depth*.5f);
            bool Apart(Vector3 axis)
            {
                float Half(MarketLot l)=>.5f*(Mathf.Abs(Vector3.Dot(l.Face,axis))*l.Depth+Mathf.Abs(Vector3.Dot(l.Across,axis))*l.Width);
                return Mathf.Abs(Vector3.Dot(between,axis))>Half(a)+Half(b)+gap;
            }
            return !(Apart(a.Face) || Apart(a.Across) || Apart(b.Face) || Apart(b.Across));
        }

        static float TowerHeight(string id,ref Dice d)
        {
            switch(id)
            {
                case "AB":case "BC":case "@A":case "@B":case "@C":return d.Between(74,148);
                case "AD":case "BE":case "CF":return d.Between(42,112);
                case "GH":case "HI":return d.Between(26,62);
                // Measured from the deck, which is 16 m above the ground.
                case "DF":return d.Between(12,104);
                case "KD":case "JK":case "KL":case "@K":return d.Between(46,98);
                case "JA":case "@J":return d.Between(48,104);
                case "GL":case "@L":return d.Between(26,64);
                case "LM":case "MK":case "MJ":case "@M":return d.Between(19,44);
                case "13":case "12":case "23":case "@1":case "@2":case "@3":return d.Between(14,30);
                case "14":case "34":case "M1":case "4L":case "@4":return d.Between(18,46);
                default:return d.Between(68,168);
            }
        }

        static void Raise(List<CityTower> list,string id,Vector3 at,Vector3 face,bool office,ref Dice d)
        {
            float height=TowerHeight(id,ref d);
            float width=office?d.Between(24,33):d.Between(13,24),depth=office?d.Between(22,29):d.Between(13,18);
            // Land on the hill is dear, so its towers are thin.
            if(Heights(id)) { width=Mathf.Min(width,17.5f);depth=Mathf.Min(depth,16); }
            var lot=new MarketLot(at,face,width,depth,0,(int)(d.Next()*32000),id,0);
            var middle=lot.Point(0,0,-depth*.5f);
            float reach=.5f*Mathf.Sqrt(width*width+depth*depth);
            foreach(var road in CityRoads.Links)
            {
                // Nothing stands between the Skyway and its towers, so they may come close.
                float need=reach+(id=="DF" && road.Id==id?19.5f:24);
                if(Near(road.Line.Extent,middle,need) && PlanDistance(road.Line,middle)<need) return;
            }
            foreach(var node in CityRoads.Nodes) if(Flat(node-middle).magnitude<reach+137) return;
            if(CityLandscape.Reserved(middle,reach+3)) return;
            foreach(var stall in market) if(Overlap(stall,lot,3)) return;
            if(Touches(lot,-1)) return;
            Keep(lot);
            list.Add(new CityTower(lot,height,office));
        }

        static List<CityTower> Behind(Street road)
        {
            var list=new List<CityTower>();
            var line=road.Line;
            var dice=new Dice(road.Id[0]*53+road.Id[1]*7);
            bool office=NightDistrict.Zone(road.Id)==2;
            bool contour=Contour(road.Id),docks=Docks(road.Id);
            for(int side=-1;side<=1;side+=2)
            {
                // Nothing tall stands between the hillside streets or the docks and the harbour.
                if((contour || docks) && side>0) continue;
                for(float m=138+dice.Next()*14;m<line.Length-134;m+=contour?dice.Between(19,30):dice.Between(24,41))
                {
                    var outwards=line.Side(m)*side;outwards.y=0;outwards.Normalize();
                    var at=line.At(m)+outwards*(Front(road,m)+dice.Between(office?31:docks?27:contour?24:19,office?50:docks?46:contour?33:37));
                    Raise(list,road.Id,at,-outwards,office,ref dice);
                    if(!contour || dice.Chance(.35f)) continue;
                    // More towers farther up the slope, each on its own terrace.
                    float up=dice.Between(66,112);
                    at=line.At(m)+outwards*(Front(road,m)+up)+Vector3.up*((up-40)*.42f);
                    Raise(list,road.Id,at,-outwards,false,ref dice);
                }
            }
            return list;
        }

        // Two rows of towers along the Skyway. The first stands so close that its
        // windows are level with the deck.
        const float SkyRow=36;
        public static bool Close(Street road,MarketLot lot)=>PlanDistance(road.Line,lot.Front)<SkyRow;
        static List<CityTower> Beside(Street road)
        {
            var list=new List<CityTower>();
            var line=road.Line;
            var dice=new Dice(9127);
            for(int row=0;row<2;row++)
            for(int side=-1;side<=1;side+=2)
                for(float m=150+dice.Next()*16;m<line.Length-146;)
                {
                    var outwards=Flat(line.Side(m)*side).normalized;
                    float off=row==0?dice.Between(24,31):dice.Between(62,86);
                    int before=list.Count;
                    Raise(list,road.Id,line.At(m)+outwards*off,-outwards,dice.Chance(.68f),ref dice);
                    m+=list.Count>before?list[before].Lot.Width+dice.Between(4,15):7;
                }
            return list;
        }

        static List<CityTower> Behind(char node)
        {
            var list=new List<CityTower>();
            var dice=new Dice(node*71);
            bool office=node=='E' || node=='F';
            for(float a=dice.Next()*8;a<360;a+=dice.Between(8,14))
            {
                var outwards=Quaternion.Euler(0,a,0)*Vector3.forward;
                if("ABC".IndexOf(node)>=0 && outwards.z<.1f) continue;
                Raise(list,"@"+node,CityRoads.Node(node)+outwards*dice.Between(office?152:142,office?176:164),-outwards,office,ref dice);
            }
            return list;
        }

        // Signs hang above the tram wires and lamps, and stay well away from the
        // green and gold direction boards at each junction.
        public static List<RoadSign> Signs(Street road)
        {
            var list=new List<RoadSign>();
            if(NightDistrict.Zone(road.Id)==1) { MarketSigns(road,list);return list; }
            float odds=SignOdds(road.Id);
            if(odds<=0) return list;
            var strings=LanternStrings(road);
            bool china=NightDistrict.Zone(road.Id)==NightDistrict.Chinatown;
            for(int side=-1;side<=1;side+=2)
            {
                var dice=new Dice(road.Id[0]*19+road.Id[1]*5+side);
                float lastLow=0;
                foreach(var plot in Row(road,side))
                {
                    if(plot.Style!=CityStyle.Tenement && plot.Style!=CityStyle.Composite && plot.Style!=CityStyle.Pencil &&
                        plot.Style!=CityStyle.Shoprow && plot.Style!=CityStyle.Guild) continue;
                    if(plot.Scaffold || !dice.Chance(odds)) continue;
                    float m=road.Line.Nearest(plot.Lot.Front,out _);
                    if(m<(china?182:176) || m>road.Line.Length-(china?182:176)) continue;
                    if(strings.Exists(s=>Mathf.Abs(s-m)<1.5f)) continue;
                    var at=road.Line.At(m);
                    float half=MarketRoad.Width(road,m);
                    var outwards=Flat(plot.Lot.Front-at).normalized;
                    float edge=half+1.3f;
                    bool down=dice.Chance(.42f);
                    float width=down?dice.Between(1.5f,2.1f):dice.Between(3.4f,6.6f);
                    float height=down?width*dice.Between(2.8f,3.9f):width*dice.Between(.36f,.62f);
                    float inner=Mathf.Max(half-8.6f,edge-width-dice.Between(.3f,down?5.4f:2.6f));
                    float low=dice.Between(7.4f,11.5f);
                    if(Mathf.Abs(low-lastLow)<1.4f) low=Mathf.Max(7.4f,low+(lastLow<9?2.3f:-1.9f));
                    float roof=CityPlot.Ground+plot.Lot.Floors*CityPlot.Storey;
                    if(low+height>roof+1.5f) low=Mathf.Max(7.4f,roof+1.5f-height);
                    lastLow=low;
                    list.Add(new RoadSign(at,outwards,inner,width,low,height,half+Setback-2.7f,down,plot.Lot.Seed,china?3:0));
                }
            }
            return list;
        }

        // Night Market keeps its buildings. These hang between its lantern strings.
        static void MarketSigns(Street road,List<RoadSign> list)
        {
            for(int side=-1;side<=1;side+=2)
            {
                var dice=new Dice(road.Id[1]*23+side);
                foreach(var lot in MarketLayout.Row(road,side))
                {
                    float shift=dice.Chance(.5f)?12.4f:-12.4f;
                    bool down=dice.Chance(.5f),skip=dice.Chance(.18f);
                    float m=road.Line.Nearest(lot.Front,out _)+shift;
                    if(skip || lot.Floors<4 || m<176 || m>road.Line.Length-176) continue;
                    var at=road.Line.At(m);
                    float half=MarketRoad.Width(road,m);
                    float wall=Vector3.Dot(lot.Front-at,road.Line.Side(m)*side)-1.2f;
                    float width=down?dice.Between(1.5f,1.9f):dice.Between(3.2f,5.2f);
                    float height=down?width*dice.Between(2.8f,3.5f):width*dice.Between(.4f,.6f);
                    float inner=Mathf.Max(half-5.4f,half+2.4f-width);
                    list.Add(new RoadSign(at,Flat(road.Line.Side(m)*side).normalized,inner,width,dice.Between(9.6f,12.4f),height,wall,down,lot.Seed*5+3));
                }
            }
        }

        public static List<CityBridge> Bridges(Street road)
        {
            var list=new List<CityBridge>();
            foreach(float part in road.Id=="EF"?new[]{.47f,.72f}:road.Id=="FI"?new[]{.36f,.62f}:road.Id=="AB"?new[]{.50f}:road.Id=="BC"?new[]{.45f}:new float[0])
                for(int shift=0;shift<9;shift++)
                {
                    // Move along the street until both landings are clear of other roads.
                    float m=road.Line.Length*part+(shift+1)/2*14*(shift%2==0?1:-1);
                    var at=road.Line.At(m);
                    bool clear=m>185 && m<road.Line.Length-185;
                    foreach(var other in CityRoads.Links)
                    {
                        if(other==road || !clear) continue;
                        for(int j=-3;j<=3;j++)
                            if(PlanDistance(other.Line,at+road.Line.Side(m)*(j*CityBridge.Half/3))<CityRoads.HalfWidth+8) clear=false;
                    }
                    if(!clear) continue;
                    list.Add(new CityBridge(at,Flat(road.Line.Forward(m)).normalized,m));
                    break;
                }
            return list;
        }
    }
}
