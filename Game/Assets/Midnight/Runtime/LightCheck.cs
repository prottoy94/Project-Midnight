#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Midnight
{
    // Repeats the same views on both presets with the frame cap off, for
    // before-and-after comparisons. Player builds do not include it.
    public sealed partial class QuayRace
    {
        IEnumerator Meter(string name)
        {
            yield return Snap(name);
            for(int n=0;n<16;n++) yield return null;
            var frame=new float[120];
            for(int n=0;n<frame.Length;n++)
            {
                yield return null;
                frame[n]=Time.unscaledDeltaTime*1000;
            }
            System.Array.Sort(frame);
            Debug.Log($"MIDNIGHT GLANCE {name} ms p50={frame[59]:F2} p95={frame[113]:F2} max={frame[119]:F2}");
            Load(name);
        }

        // What the camera has to draw in this view: the meshes inside it, their corners and the heaviest ones.
        void Load(string name)
        {
            var eye=GetComponent<Camera>();
            var planes=GeometryUtility.CalculateFrustumPlanes(eye);
            var seen=FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r=>r.enabled && GeometryUtility.TestPlanesAABB(planes,r.bounds))
                .Select(r=>(r,mesh:r.GetComponent<MeshFilter>()?.sharedMesh)).Where(s=>s.mesh)
                .OrderByDescending(s=>s.mesh.vertexCount).ToArray();
            var text=new System.Text.StringBuilder($"MIDNIGHT LOAD {name} far={eye.farClipPlane:F0} meshes={seen.Length} corners={seen.Sum(s=>(long)s.mesh.vertexCount)}");
            foreach(var (r,mesh) in seen.Take(6))
                text.Append($" | {mesh.name} {r.sharedMaterial?.name} {mesh.vertexCount} size={r.bounds.size.x:F0}x{r.bounds.size.z:F0}");
            Debug.Log(text);
        }

        IEnumerator Stand(string name,Vector3 point,Vector3 heading,float settle=.6f)
        {
            Free();
            Place(player,point,heading);
            yaw=Quaternion.LookRotation(heading).eulerAngles.y;
            yield return new WaitForSecondsRealtime(settle);
            yield return Meter(name);
        }

        // Two districts from the driver's seat and from the pavement. Every pose comes
        // from the road network, so a rebuilt street is photographed from the same spot.
        static readonly (string name,string way,float part)[] Drives={
            ("Lantern","13",.30f),("LanternBack","31",.42f),("LanternTemple","13",.62f),("Porcelain","12",.45f),
            ("Herbs","14",.45f),("Canal","34",.45f),("Garden","23",.40f),("Mill","M1",.40f),("Canton","4L",.20f),
            ("Bamboo","25",.12f),("BambooDown","52",.79f),("Cedar","25",.36f),("CedarBend","25",.50f),("Tea","25",.66f),
            ("TeaDown","52",.22f),("TeaUpper","25",.78f),("Village","25",.88f),("VillageDown","52",.08f),
            ("Blossom","5N",.16f),("BlossomBack","N5",.76f),("Ridge","5N",.47f),("Maple","5N",.72f),("MapleBack","N5",.30f),
            ("OldTram","JK",.33f),("OldLane","LM",.40f),("GlassNeon","EF",.24f)};
        // Metres before the end of the road.
        static readonly (string way,float far)[] Arrivals={("M1",236),("52",236),("13",240),("L4",236),("13",118),("25",118),("N5",118),("DK",118),("FE",118)};
        static readonly (string name,string way,float part)[] Walks={
            ("WalkLantern","13",.40f),("WalkHerbs","14",.52f),("WalkGarden","23",.55f),("WalkBamboo","25",.16f),("WalkCedar","25",.42f),
            ("WalkVillage","25",.89f),("WalkBlossom","5N",.22f),("WalkMaple","5N",.80f),("WalkTram","JK",.52f)};

        IEnumerator CheckTour()
        {
            int sync=QualitySettings.vSyncCount;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            foreach(bool high in new[]{true,false})
            {
                string tag=high?"High":"Low";
                Preferences.high=high;
                Preferences.still=Preferences.steady=false;
                Preferences.Apply(streets,GetComponent<Camera>());
                yield return new WaitForSecondsRealtime(.4f);
                for(int i=0;i<Drives.Length;i++)
                {
                    var (name,way,part)=Drives[i];
                    if(!high && i%3!=0) continue;
                    var road=CityRoads.Between(way[0],way[1]);
                    float m=road.Line.Length*part;
                    var at=road.From(way[0],m);
                    var f=(road.From(way[0],m+2)-road.From(way[0],m-2)).normalized;
                    yield return Stand(tag+name,at-Vector3.Cross(Vector3.up,f)*2.8f,f);
                }
                foreach(var (way,far) in high?Arrivals:new[]{("M1",236f)})
                {
                    var road=CityRoads.Between(way[0],way[1]);
                    var at=road.From(way[1],far);
                    var f=far>120?(road.From(way[1],far-3)-at).normalized:(CityRoads.Node(way[1])-at).normalized;
                    yield return Stand(tag+(far>120?"Gate":"Arrive")+way,at-Vector3.Cross(Vector3.up,f)*2.8f,f);
                }
                if(!high) break;
                foreach(var (name,way,part) in Walks)
                {
                    var road=CityRoads.Between(way[0],way[1]);
                    float m=road.Line.Length*part;
                    Vector3 Spot(float ahead,float left)
                    {
                        var at=road.From(way[0],m+ahead);
                        var f=(road.From(way[0],m+ahead+2)-road.From(way[0],m+ahead-2)).normalized;
                        return at-Vector3.Cross(Vector3.up,f)*left;
                    }
                    Place(player,Spot(22,2.8f),(Spot(24,2.8f)-Spot(22,2.8f)).normalized);
                    studyEye=Spot(0,9.5f)+Vector3.up*1.9f;
                    studyTarget=Spot(34,17)+Vector3.up*5.6f;
                    study=true;
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return Meter(tag+name);
                    study=false;
                }
            }
            Preferences.high=true;
            Preferences.Apply(streets,GetComponent<Camera>());
            // Wide pictures of the new places. The car waits at the nearest junction.
            var summit=CityRoads.Node('5');var town=CityRoads.Node('1');
            foreach(var (name,node,eye,look) in new[]{
                ("SummitView",'5',summit+Quaternion.Euler(0,137,0)*Vector3.forward*105+Vector3.up*3.4f,CityRoads.Node('E')+Vector3.up*20),
                ("SummitHall",'5',Court("LanternHall",44,2.6f),Court("LanternHall",0,17)),
                ("Temple",'3',Court("Temple",56,8.5f),Court("Temple",0,8)),
                ("TownAbove",'1',town+new Vector3(210,105,-250),CityRoads.Node('3')+Vector3.up*10),
                ("BendsAbove",'2',new Vector3(-1500,330,1250),new Vector3(-2050,120,1820)),
                ("TeaAbove",'5',summit+new Vector3(-60,70,-330),new Vector3(-2050,150,1980))})
            {
                Place(player,CityRoads.Node(node),Vector3.forward);
                studyEye=eye;studyTarget=look;study=true;
                yield return new WaitForSecondsRealtime(.6f);
                yield return Meter("High"+name);
            }
            foreach(var (name,at,look,up) in new[]{("Scramble",'E','F',11f),("TownCross",'1','3',9f),("SummitCross",'5','2',9f)})
            {
                var centre=CityRoads.Node(at);
                var f=(CityRoads.Between(at,look).From(at,90)-centre).normalized;
                Place(player,centre+f*8+Vector3.Cross(Vector3.up,f)*-3,f);
                studyEye=centre-f*52+Vector3.up*up;
                studyTarget=centre+f*24+Vector3.up;
                study=true;
                yield return new WaitForSecondsRealtime(.5f);
                yield return Meter("High"+name);
            }
            study=false;
            foreach(var (name,way,part) in new[]{("NightMarket","DE",.40f),("NightMarketBack","DG",.55f)})
            {
                var road=CityRoads.Between(way[0],way[1]);
                float m=road.Line.Length*part;
                var f=road.Line.Forward(m);
                yield return Stand("High"+name,road.Line.Lane(m,-2.8f),f);
            }
            // One close picture of every kind of building.
            foreach(CityStyle style in System.Enum.GetValues(typeof(CityStyle)))
            {
                CityPlot found=default;
                bool any=false;
                foreach(string id in new[]{"13","12","14","23","34","GH","HI","JK","LM","MK","EF","KD","GL","FI","AB","BC"})
                {
                    var road=CityRoads.Between(id[0],id[1]);
                    for(int side=-1;side<=1 && !any;side+=2)
                        foreach(var plot in DistrictLayout.Row(road,side))
                            if(plot.Style==style) { found=plot;any=true;break; }
                    if(any) break;
                }
                if(!any) continue;
                var lot=found.Lot;
                float back=Mathf.Clamp(lot.Width*.62f+4,11.5f,19);
                Place(player,lot.Point(-lot.Width*.5f-16,0,13),lot.Across);
                studyEye=lot.Point(-lot.Width*.34f,2.4f,back);
                studyTarget=lot.Point(lot.Width*.04f,style==CityStyle.Lane?2.8f:4.6f,0);
                study=true;
                yield return new WaitForSecondsRealtime(.4f);
                yield return Meter("Style"+style);
            }
            study=false;
            QualitySettings.vSyncCount=sync;
            ended=true;
            Debug.Log("MIDNIGHT TOUR PASS");
            Farewell.Leave(0);
        }

        static string ViewFilter()
        {
            // -midnightViews Heavy takes only the pictures with a matching name.
            var said=System.Environment.GetCommandLineArgs();
            int views=System.Array.IndexOf(said,"-midnightViews");
            return views>=0 && views+1<said.Length?said[views+1]:"";
        }

        // Towers, the far skyline and street trees. The first number is the part of the
        // road, then metres left of its centre, eye height, and the pitch and turn of the view.
        static readonly (string name,string way,float part,float left,float up,float pitch,float turn)[] Outlooks={
            ("DockStart","GD",.10f,0,0,0,0),("DockAhead","GD",.32f,0,0,0,0),("Quay","GH",.28f,0,0,0,0),
            ("GlassStart","EF",.14f,0,0,0,0),("GlassMid","EF",.36f,0,0,0,0),("GlassFar","EF",.58f,0,0,0,0),("GlassBack","FE",.30f,0,0,0,0),
            ("GlassSouth","FI",.34f,0,0,0,0),("GlassPort","EH",.40f,0,0,0,0),("Skyway","DF",.45f,0,0,0,0),("Bridge","ST",.33f,0,0,0,0),
            ("Port","RS",.40f,0,0,0,0),("Heights","AB",.33f,0,0,0,0),("OldTown","KD",.50f,0,0,0,0),("Blossom","5N",.16f,0,0,0,0),("Maple","5N",.72f,0,0,0,0),
            ("WalkGlass","EF",.30f,11.5f,1.75f,-7,-6),("WalkGlassUp","EF",.45f,10,1.75f,-38,-14),("WalkPlaza","FI",.40f,11,1.75f,-9,-14),
            ("WalkGarden","23",.55f,9.5f,1.75f,-6,-16),("Balcony","GD",.30f,30,46,-1,8),("AboveDocks","GH",.5f,-60,120,3,-70)};

        // Ridge Heights and Akari Pass, in the same form.
        static readonly (string name,string way,float part,float left,float up,float pitch,float turn)[] Slopes={
            ("RidgeStart","AB",.18f,0,0,0,0),("RidgeMid","AB",.42f,0,0,0,0),("RidgeFar","AB",.68f,0,0,0,0),("RidgeBack","BA",.30f,0,0,0,0),
            ("RidgeCrest","BC",.28f,0,0,0,0),("RidgeBend","BC",.62f,0,0,0,0),("RidgeCrestBack","CB",.24f,0,0,0,0),
            ("RidgeFall","AD",.34f,0,0,0,0),("RidgeClimb","EB",.60f,0,0,0,0),("RidgeEast","CF",.36f,0,0,0,0),("RidgeEastBack","FC",.52f,0,0,0,0),
            ("RidgeWalk","AB",.36f,9.5f,1.75f,-9,-18),("RidgeWalkUp","BC",.40f,10,1.75f,-26,-34),("RidgeHarbour","AB",.55f,-11,2.6f,1,62),
            ("RidgeAbove","AB",.46f,-150,84,4,-62),("RidgeOver","BC",.50f,60,58,8,48),
            ("AkariLow","NO",.16f,0,0,0,0),("AkariForest","NO",.40f,0,0,0,0),("AkariHigh","NO",.72f,0,0,0,0),("AkariBack","ON",.34f,0,0,0,0),
            ("AkariPeak","OP",.30f,0,0,0,0),("AkariPeakFar","OP",.66f,0,0,0,0),("AkariTea","OZ",.48f,0,0,0,0),("AkariTeaNear","OZ",.84f,0,0,0,0),
            ("AkariShrine","BZ",.38f,0,0,0,0),("AkariCloud","ZP",.42f,0,0,0,0),("AkariEast","PC",.40f,0,0,0,0),("AkariDown","PQ",.36f,0,0,0,0),
            ("AkariGate","JN",.46f,0,0,0,0),("AkariSouth","NA",.44f,0,0,0,0),
            ("AkariWalk","NO",.44f,9.5f,1.75f,-7,-18),("AkariWalkTea","ZO",.20f,9.5f,1.75f,-7,-18),("AkariOver","NO",.52f,-90,62,8,-58),
            ("AkariTorii","NO",.735f,0,0,0,0),("AkariCrest","OP",.42f,0,0,0,0),("AkariRest","NO",.612f,0,0,0,0),("AkariAutumn","BZ",.66f,0,0,0,0),("AkariFrame","JN",.30f,0,0,0,0)};
        // South Docks, the Skyway, East Harbour and the Airport.
        static readonly (string name,string way,float part,float left,float up,float pitch,float turn)[] Shores={
            ("DocksStart","GH",.20f,0,0,0,0),("DocksMid","GH",.46f,0,0,0,0),("DocksBack","HG",.34f,0,0,0,0),("DocksYard","HI",.22f,0,0,0,0),
            ("DocksFar","HI",.56f,0,0,0,0),("DocksYardBack","IH",.32f,0,0,0,0),("DocksWalk","GH",.40f,9.5f,1.75f,-9,-18),("DocksWater","HI",.40f,-10,1.75f,-7,34),
            ("DocksAbove","HI",.36f,-120,64,10,-52),("DocksOver","GH",.42f,70,52,12,46),
            ("SkyStart","DF",.16f,0,0,0,0),("SkyEast","DF",.34f,0,0,0,0),("SkyCurve","DF",.62f,0,0,0,0),("SkyEnd","DF",.80f,0,0,0,0),
            ("SkyBack","FD",.24f,0,0,0,0),("SkyBackMid","FD",.44f,0,0,0,0),("SkyWalk","DF",.38f,9.5f,1.75f,-9,-16),("SkyAbove","DF",.40f,-70,48,14,40),("SkyUnder","EH",.12f,0,0,0,0),
            ("EastHills","CQ",.30f,0,0,0,0),("EastHillsFar","CQ",.66f,0,0,0,0),("EastFall","QR",.34f,0,0,0,0),("EastFallFar","QR",.72f,0,0,0,0),
            ("EastClimb","RQ",.40f,0,0,0,0),("EastMarina","RS",.24f,0,0,0,0),("EastPark","RS",.66f,0,0,0,0),("EastParkBack","SR",.30f,0,0,0,0),
            ("EastBridge","ST",.50f,0,0,0,0),("EastBridgeBack","TS",.24f,0,0,0,0),("EastBeacon","TU",.40f,0,0,0,0),("EastBeaconDown","UT",.36f,0,0,0,0),
            ("EastRidge","UQ",.44f,0,0,0,0),("EastCross","RT",.42f,0,0,0,0),("EastPrism","RF",.50f,0,0,0,0),("EastGlass","FR",.34f,0,0,0,0),("EastPort","IS",.42f,0,0,0,0),("EastPortBack","SI",.40f,0,0,0,0),
            ("EastWalk","RS",.38f,-10,1.75f,-7,22),("EastWalkBridge","ST",.40f,9.5f,1.75f,-9,-14),("EastAbove","RS",.44f,-150,70,8,-58),("EastOver","ST",.44f,130,40,3,62),
            ("AirCanal","LX",.42f,0,0,0,0),("AirSheds","XW",.26f,0,0,0,0),("AirGate","XW",.66f,0,0,0,0),("AirGateBack","WX",.34f,0,0,0,0),
            ("AirTerminal","WV",.30f,0,0,0,0),("AirTerminalFar","WV",.68f,0,0,0,0),("AirTerminalBack","VW",.36f,0,0,0,0),("AirSea","SV",.36f,0,0,0,0),("AirSeaFar","SV",.74f,0,0,0,0),
            ("AirRunway","XY",.40f,0,0,0,0),("AirRunwayFar","YX",.30f,0,0,0,0),("AirApron","YV",.36f,0,0,0,0),("AirApronFar","VY",.30f,0,0,0,0),("AirCargo","YW",.42f,0,0,0,0),
            ("AirWalk","WV",.44f,9.5f,1.75f,-8,-18),("AirWalkField","XY",.52f,-10,1.75f,-6,24),("AirAbove","WV",.46f,-130,72,10,40),("AirOver","XW",.48f,130,64,12,48)};
        // North Crest.
        static readonly (string name,string way,float part,float left,float up,float pitch,float turn)[] Crests={
            ("NorthMaples","56",.24f,0,0,0,0),("NorthMaplesFar","56",.55f,0,0,0,0),("NorthMaplesBack","65",.30f,0,0,0,0),("NorthMaplesWalk","56",.40f,9.2f,1.75f,-9,-16),
            ("NorthGorge","67",.20f,0,0,0,0),("NorthBridgeNear","67",.385f,0,0,0,0),("NorthBridge","67",.425f,0,0,0,0),("NorthBridgeBack","76",.515f,0,0,0,0),("NorthFallsAhead","76",.433f,0,0,0,0),("NorthFallsAheadFar","76",.392f,0,0,0,0),("NorthFallsSide","67",.366f,0,0,0,36),
            ("NorthFalls","67",.443f,2,2.0f,0,84),("NorthValley","67",.441f,-10.4f,1.75f,2,-70),
            ("NorthWoods","67",.62f,0,0,0,0),("NorthShore","67",.86f,0,0,0,0),
            ("NorthLake","79",.17f,0,0,0,0),("NorthLakeWalk","79",.22f,10.4f,1.75f,0,-48),("NorthGalleryIn","79",.435f,0,0,0,0),("NorthGallery","79",.53f,0,0,0,0),
            ("NorthGalleryView","79",.55f,9.4f,1.75f,0,-66),("NorthGalleryOut","97",.36f,0,0,0,0),("NorthGalleryOver","79",.50f,92,18,4,64),("NorthPines","79",.82f,0,0,0,0),
            ("NorthBends","87",.22f,0,0,0,0),("NorthBendsMid","87",.50f,0,0,0,0),("NorthBendsUp","78",.40f,0,0,0,0),("NorthBendsOver","87",.30f,-70,90,24,30),
            ("NorthCrest","68",.36f,0,0,0,0),("NorthCrestFar","68",.70f,0,0,0,0),("NorthCrestBack","86",.34f,0,0,0,0),("NorthCrestWalk","68",.52f,-10.4f,1.75f,0,24),
            ("NorthRidge","89",.36f,0,0,0,0),("NorthRidgeFar","89",.68f,0,0,0,0),("NorthRidgeBack","98",.40f,0,0,0,0),("NorthRidgeSea","89",.44f,10.6f,1.9f,6,-52),
            ("NorthSaddle","9O",.14f,0,0,0,0),("NorthCedars","9O",.55f,0,0,0,0),("NorthCedarsBack","O9",.40f,0,0,0,0),
            // The same drive without the display, for the picture scroll.
            ("NorthScrollMaples","56",.20f,1.2f,2.7f,2,0),("NorthScrollGorge","67",.18f,1.2f,2.7f,2,0),("NorthScrollBridge","67",.400f,1.2f,2.9f,2,0),("NorthScrollFalls","76",.425f,1.2f,2.7f,1,0),
            ("NorthScrollLake","79",.15f,1.2f,2.7f,2,-6),("NorthScrollGallery","79",.50f,.6f,2.7f,2,0),("NorthScrollRidge","98",.38f,1.2f,3.2f,3,0),("NorthScrollCrest","86",.46f,1.2f,2.7f,2,0)};
        // Cyberpunk District.
        static readonly (string name,string way,float part,float left,float up,float pitch,float turn)[] Neons={
            ("NeonCauseway","4Δ",.24f,0,0,0,0),("NeonGateFar","4Δ",.55f,0,0,0,0),("NeonGate","4Δ",.78f,0,0,0,0),("NeonGateBack","Δ4",.05f,0,0,0,0),
            ("NeonStreet","ΔΣ",.10f,0,0,0,0),("NeonStreetB","ΔΣ",.24f,0,0,0,0),("NeonStreetC","ΔΣ",.40f,0,0,0,0),("NeonHouseNear","ΔΣ",.52f,0,0,0,0),("NeonHouse","ΔΣ",.60f,0,0,0,0),("NeonHouseIn","ΔΣ",.655f,0,0,0,0),("NeonStreetD","ΔΣ",.76f,0,0,0,0),
            ("NeonStreetBack","ΣΔ",.16f,0,0,0,0),("NeonHouseBack","ΣΔ",.24f,0,0,0,0),("NeonStreetBackB","ΣΔ",.55f,0,0,0,0),("NeonStreetBackC","ΣΔ",.78f,0,0,0,0),
            ("NeonWalk","ΔΣ",.21f,16.8f,1.75f,-9,-14),("NeonWalkB","ΔΣ",.45f,-17,1.75f,-12,16),("NeonWalkC","ΣΔ",.42f,16.8f,1.75f,-14,-10),("NeonShops","ΔΣ",.30f,4,1.8f,-6,-62),
            ("NeonDeck","ΨΛ",.12f,0,0,0,0),("NeonDeckB","ΨΛ",.35f,0,0,0,0),("NeonDeckC","ΨΛ",.60f,0,0,0,0),("NeonDeckD","ΨΛ",.82f,0,0,0,0),("NeonDeckBack","ΛΨ",.20f,0,0,0,0),("NeonDeckBackB","ΛΨ",.50f,0,0,0,0),
            ("NeonDeckWalk","ΨΛ",.52f,12,1.9f,-4,-40),
            ("NeonEast","ΛΣ",.20f,0,0,0,0),("NeonEastB","ΛΣ",.55f,0,0,0,0),("NeonEastBack","ΣΛ",.30f,0,0,0,0),("NeonEastSea","ΛΣ",.45f,9,2,-2,-50),
            ("NeonDocks","ΣΨ",.18f,0,0,0,0),("NeonDocksB","ΣΨ",.50f,0,0,0,0),("NeonDocksC","ΣΨ",.78f,0,0,0,0),("NeonDocksBack","ΨΣ",.40f,0,0,0,0),
            ("NeonHives","ΨΔ",.16f,0,0,0,0),("NeonHivesB","ΨΔ",.45f,0,0,0,0),("NeonHivesC","ΨΔ",.75f,0,0,0,0),("NeonHivesBack","ΔΨ",.30f,0,0,0,0),
            ("NeonBridge","LΛ",.18f,0,0,0,0),("NeonBridgeB","LΛ",.44f,0,0,0,0),("NeonBridgeC","LΛ",.72f,0,0,0,0),("NeonBridgeBack","ΛL",.30f,0,0,0,0),
            ("NeonAbove","ΔΣ",.30f,-90,150,24,24),("NeonAboveB","ΣΔ",.12f,40,205,20,-6),("NeonAboveC","ΨΛ",.10f,-60,130,14,10),("NeonAboveSea","ΛΣ",.30f,-420,120,8,100),
            // The driver looks up at the towers.
            ("NeonUp","ΔΣ",.17f,2.8f,2.4f,-24,0),("NeonUpB","ΔΣ",.46f,2.8f,2.4f,-24,0),("NeonUpC","ΣΔ",.14f,2.8f,2.4f,-24,0),
            ("NeonUpDeck","ΨΛ",.24f,2.8f,2.4f,-14,-26),("NeonUpDeckB","ΛΨ",.30f,2.8f,2.4f,-14,-28),("NeonUpEast","ΛΣ",.36f,2.8f,2.4f,-16,26),
            ("NeonUpHives","ΨΔ",.30f,2.8f,2.4f,-18,-14),("NeonUpDocks","ΣΨ",.62f,2.8f,2.4f,-14,14)};
        // Free places for the camera in the Cyberpunk District.
        static (string name,char node,Vector3 eye,Vector3 look)[] NeonScenes()
        {
            Vector3 d=CityRoads.Node('Δ'),l=CityRoads.Node('Λ'),s=CityRoads.Node('Σ'),p=CityRoads.Node('Ψ'),needle=CyberLayout.Spire;
            return new[]{
                ("NeonFromAirport",'X',CityRoads.Node('X')+new Vector3(-60,24,40),needle+Vector3.up*150),
                ("NeonFromHill",'C',CityRoads.Node('C')+new Vector3(-90,95,-90),needle+Vector3.up*120),
                ("NeonFromSea",'Λ',new Vector3(-700,9,-2500),needle+Vector3.up*150),
                ("NeonFromSeaHigh",'Λ',new Vector3(-900,210,-1300),needle+Vector3.up*110),
                ("NeonFromSouth",'Σ',new Vector3(-2300,160,-4000),needle+Vector3.up*110),
                ("NeonFromWest",'Ψ',new Vector3(-4300,120,-2700),needle+Vector3.up*120),
                ("NeonNeedle",'Δ',needle+new Vector3(-250,225,230),needle+Vector3.up*200),
                ("NeonWhale",'Δ',new Vector3(-2520,92,-1750),new Vector3(-2440,70,-2016)),
                ("NeonPlanetD",'Δ',d+new Vector3(46,5,52),d+Vector3.up*30),
                ("NeonJellyL",'Λ',l+new Vector3(70,4,-24),l+Vector3.up*30),
                ("NeonKoiS",'Σ',s+new Vector3(20,5,-66),s+Vector3.up*26),
                ("NeonEyeP",'Ψ',p+new Vector3(-66,5,10),p+Vector3.up*32),
                ("NeonMeet",'Λ',l+Quaternion.Euler(0,108,0)*Vector3.forward*66+Vector3.up*3,l+Quaternion.Euler(0,108,0)*Vector3.forward*92+Vector3.up*2.4f),
                ("NeonMeetView",'Λ',l+Quaternion.Euler(0,108,0)*Vector3.forward*98+Vector3.up*3.4f,l+Vector3.up*22),
                ("NeonAirways",'Δ',new Vector3(-2560,150,-1700),new Vector3(-2320,120,-2100))};
        }
        // Free places for the camera in North Crest: the eye and what it looks at.
        static (string name,char node,Vector3 eye,Vector3 look)[] Scenes()
        {
            var hall=CityLandscape.Pavilion;var lake=CityRoads.Node('7');var moon=CityRoads.Node('8');var foot=CityLandscape.StreamAt(0);
            var bridge=CityRoads.Between('6','7').Line.At((CityLandscape.Span.x+CityLandscape.Span.y)*.5f);
            return new[]{
                ("NorthPavilion",'7',lake+QuayStreets.MoonWay*108+Vector3.up*2.2f,hall+Vector3.up*9),
                ("NorthPavilionNear",'7',hall+new Vector3(-46,5,-40),hall+Vector3.up*6),
                ("NorthPavilionAbove",'7',hall+new Vector3(-120,62,-150),hall),
                ("NorthMoonGate",'8',moon+QuayStreets.MoonWay*92+Vector3.up*2.4f,moon+QuayStreets.MoonWay*120+Vector3.up*6.5f),
                ("NorthLakeAbove",'8',moon+new Vector3(40,52,170),new Vector3(560,150,4500)),
                ("NorthCityView",'8',moon+Quaternion.Euler(0,170,0)*Vector3.forward*108+Vector3.up*3,CityRoads.Node('E')+Vector3.up*60),
                ("NorthCranes",'9',CityRoads.Node('9')+Quaternion.Euler(0,341,0)*Vector3.forward*96+Vector3.up*2,CityRoads.Node('9')+Quaternion.Euler(0,341,0)*Vector3.forward*110+Vector3.up*3.4f),
                ("NorthFallsFoot",'6',new Vector3(-604,172,3634),new Vector3(-613,199,3546)),
                ("NorthBridgeBelow",'6',new Vector3(-600,181,3842),new Vector3(-612,203,3546)),
                ("NorthBridgeOver",'6',bridge+new Vector3(118,34,-92),bridge+new Vector3(-26,-14,6)),
                ("NorthSky",'7',lake+QuayStreets.MoonWay*104+Vector3.up*2.2f,lake+QuayStreets.MoonWay*104+new Vector3(-30,34,85)),
                ("NorthArt6",'6',CityRoads.Node('6')+new Vector3(-26,58,-26),CityRoads.Node('6')),
                ("NorthArt7",'7',lake+new Vector3(-34,58,-14),lake),
                ("NorthArt8",'8',moon-QuayStreets.MoonWay*36+Vector3.up*58,moon),
                ("NorthArt9",'9',CityRoads.Node('9')+new Vector3(-36,58,-10),CityRoads.Node('9')),
                ("NorthBridgeWide",'6',bridge+new Vector3(120,26,70),bridge+new Vector3(-20,4,-60)),
                ("NorthIslet",'7',new Vector3(690,162,4392),new Vector3(744,160,4452))};
        }
        // Junctions of the rebuilt districts from the middle: degrees to look at, then the eye's distance on the other side and its height.
        static readonly (string name,char node,float look,float back,float up)[] Rounds={
            ("RidgeGateA",'A',0,60,6),("RidgeShrineB",'B',45,60,6),("RidgeLookoutC",'C',200,60,6),
            ("AkariQuarryN",'N',0,60,6),("AkariPassO",'O',150,60,6),("AkariPeakP",'P',30,60,6),("AkariTeaZ",'Z',262,60,6),("AkariTeaPark",'Z',262,-62,3.4f),
            ("AkariViewO",'O',206,-109.5f,2f),("AkariViewP",'P',160,-109.5f,2f),("AkariShrineO",'O',312,-97,2.6f),("AkariTeaHouse",'Z',262,-116,2.4f),("RidgeViewC",'C',126,-109.5f,2f),
            ("DocksQuayG",'G',180,60,6),("DocksPierH",'H',133,60,6),("DocksPierNorth",'H',20,60,6),("DocksYardI",'I',165,60,6),
            ("EastPointQ",'Q',100,60,6),("EastMarinaR",'R',110,60,6),("EastParkS",'S',157,60,6),("EastWaterT",'T',120,60,6),("EastBeaconU",'U',70,60,6),
            ("AirTerminalV",'V',97,60,6),("AirGateW",'W',180,60,6),("AirHangarX",'X',215,60,6),("AirSouthY",'Y',180,60,6),
            ("NorthRise6",'6',140,60,6),("NorthRiseTrees6",'6',290,60,6),("NorthLake7",'7',18,60,6),("NorthMoon8",'8',18,60,6),("NorthMoonSouth8",'8',170,60,6),("NorthSaddle9",'9',341,60,6),
            ("NeonRoundD",'Δ',216,60,6),("NeonRoundL",'Λ',250,60,6),("NeonRoundS",'Σ',340,60,6),("NeonRoundP",'Ψ',95,60,6)};

        IEnumerator CheckOutlook()
        {
            int sync=QualitySettings.vSyncCount;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            string only=ViewFilter();
            bool Want(string name)=>only=="" || System.Text.RegularExpressions.Regex.IsMatch(name,only);
            var stops=Outlooks.Concat(Slopes).Concat(Shores).Concat(Crests).Concat(Neons).ToArray();
            foreach(bool high in new[]{true,false})
            {
                string tag=high?"High":"Low";
                Preferences.high=high;
                Preferences.still=Preferences.steady=false;
                Preferences.Apply(streets,GetComponent<Camera>());
                yield return new WaitForSecondsRealtime(.4f);
                for(int i=0;i<stops.Length;i++)
                {
                    var (name,way,part,left,up,pitch,turn)=stops[i];
                    if(!high && i%4!=0 || !Want(tag+name)) continue;
                    var road=CityRoads.Between(way[0],way[1]);
                    float m=road.Line.Length*part;
                    var at=road.From(way[0],m);
                    var f=(road.From(way[0],m+2)-road.From(way[0],m-2)).normalized;
                    var side=Vector3.Cross(Vector3.up,f);
                    study=false;
                    if(up<=0) { yield return Stand(tag+name,at-side*2.8f,f,.5f);continue; }
                    Place(player,at+f*24-side*2.8f,f);
                    studyEye=at-side*left+Vector3.up*up;
                    studyTarget=studyEye+Quaternion.AngleAxis(turn,Vector3.up)*Quaternion.AngleAxis(pitch,side)*f*20;
                    study=true;
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Meter(tag+name);
                }
                foreach(var (name,node,look,back,up) in Rounds)
                {
                    if(!high || !Want(tag+name)) continue;
                    var centre=CityRoads.Node(node);
                    var f=Quaternion.Euler(0,look,0)*Vector3.forward;
                    Place(player,centre+f*14,f);
                    studyEye=centre-f*back+Vector3.up*up;
                    studyTarget=centre+f*(back<-90?250-back:110)+Vector3.up*(back<-90?up:up+3);
                    study=true;
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Meter(tag+name);
                }
                foreach(var (name,node,eye,look) in Scenes().Concat(NeonScenes()))
                {
                    if(!Want(tag+name)) continue;
                    Place(player,CityRoads.Node(node),Vector3.forward);
                    studyEye=eye;studyTarget=look;study=true;
                    yield return new WaitForSecondsRealtime(.6f);
                    yield return Meter(tag+name);
                }
            }
            // The harbour from the terraces of Ridge Heights, and one stop on every pass.
            Preferences.high=true;
            Preferences.Apply(streets,GetComponent<Camera>());
            foreach(string id in new[]{"AB","BC"})
            {
                int number=0;
                var road=CityRoads.Between(id[0],id[1]);
                foreach(var plot in DistrictLayout.Row(road,1))
                {
                    if(plot.Style!=CityStyle.HarbourTerrace || plot.Lot.Width<22 || number++%3!=0 || !Want($"HighRidgeSea{id}{number}")) continue;
                    Place(player,plot.Lot.Point(0,0,14),plot.Lot.Across);
                    studyEye=plot.Lot.Point(-2,2.3f,3.5f);
                    studyTarget=plot.Lot.Point(2,1.5f,-20);
                    study=true;
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Meter($"HighRidgeSea{id}{number}");
                }
            }
            study=false;
            QualitySettings.vSyncCount=sync;
            ended=true;
            Debug.Log("MIDNIGHT OUTLOOK PASS");
            Farewell.Leave(0);
        }

        // Every kind of weather from the same places. A true at the end also takes the time of 120 frames.
        static readonly (string name,string way,float part,bool timed)[] Skies={("Docks","GD",.32f,true),("Market","DE",.40f,true),
            ("Glass","EF",.36f,true),("Lantern","13",.30f,false),("Hill","5N",.47f,false),("Skyway","DF",.45f,false),
            ("Falls","76",.433f,true),("Lake","79",.17f,false),("Maples","56",.24f,false)};

        IEnumerator CheckWeather()
        {
            string only=ViewFilter();
            bool Want(string name)=>only=="" || only=="Daylight" || System.Text.RegularExpressions.Regex.IsMatch(name,only);
            int sync=QualitySettings.vSyncCount;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            void Turn(Sky sky,bool high,bool mild=false)
            {
                Preferences.weather=1+(int)sky;
                Preferences.high=high;
                Preferences.mild=mild;
                Preferences.still=Preferences.steady=false;
                Preferences.Apply(streets,lens);
                streets.Weather.Cut();
            }
            IEnumerator Look(string name,string way,float metres,bool timed)
            {
                if(!Want(name)) yield break;
                var road=CityRoads.Between(way[0],way[1]);
                var at=road.From(way[0],metres);
                var f=(road.From(way[0],metres+2)-road.From(way[0],metres-2)).normalized;
                Free();
                Place(player,at-Vector3.Cross(Vector3.up,f)*2.8f,f);
                yaw=Quaternion.LookRotation(f).eulerAngles.y;
                yield return new WaitForSecondsRealtime(.45f);
                if(timed) yield return Meter(name); else yield return Snap(name);
            }
            if(only=="Daylight")
            {
                IEnumerator Photo(string name,string way,float part,int time,Sky sky=Sky.Dry,bool high=true,int volume=0)
                {
                    Preferences.timeOfDay=time;
                    Preferences.volumetrics=volume;
                    Turn(sky,high);
                    yield return Look(name,way,CityRoads.Between(way[0],way[1]).Line.Length*part,true);
                }
                foreach(var (name,way,part,_) in Skies)
                    yield return Photo("Day"+name,way,part,3);
                yield return Photo("DayTunnel","GI",.5f,3);
                yield return Photo("DayNeon","4Δ",.89f,3,Sky.Wet);
                yield return Photo("DayHeavy","EF",.36f,3,Sky.Heavy);
                yield return Photo("DayLow","DE",.40f,3,Sky.Wet,false);
                yield return Photo("Morning","DE",.45f,2);
                yield return Photo("MorningOff","DE",.45f,2,Sky.Dry,true,3);
                yield return Photo("MorningTrees","25",.36f,2);
                yield return Photo("Golden","FE",.67f,4,Sky.Wet);
                yield return Photo("GoldenOff","FE",.67f,4,Sky.Wet,true,3);
                yield return Photo("GoldenLow","FE",.67f,4,Sky.Wet,false);
                yield return Photo("Sunrise","GH",.28f,1);
                yield return Photo("Sunset","BA",.62f,5);
                yield return Photo("Twilight","HG",.55f,6);
                yield return Photo("Mist","13",.30f,3,Sky.Mist);
                yield return Photo("NightMist","DE",.40f,0,Sky.Mist);
                yield return Photo("NightMistOff","DE",.40f,0,Sky.Mist,true,3);
                // The same framing with and without scattering. Hold the
                // foliage still so a moving branch cannot hide a difference.
                IEnumerator Along(string name,string way,float part,int time,Sky sky)
                {
                    Preferences.timeOfDay=time;
                    Preferences.volumetrics=1;
                    Turn(sky,true);
                    Preferences.still=true;
                    Preferences.Apply(streets,lens);
                    var road=CityRoads.Between(way[0],way[1]);
                    float m=road.Line.Length*part;
                    Vector3 pos=road.From(way[0],m),f=(road.From(way[0],m+3)-pos).normalized;
                    Free();
                    Place(player,pos-Vector3.Cross(Vector3.up,f)*2.8f,f);
                    yield return new WaitForSecondsRealtime(.5f);
                    var sun=Daylight.Direction(Daylight.Hour(Preferences,0));
                    studyEye=player.Centre-f*6+Vector3.up*1.75f;
                    studyTarget=studyEye+Vector3.Slerp(f,sun,.36f);
                    study=true;
                    yield return new WaitForSecondsRealtime(.35f);
                    yield return Snap(name);
                    Preferences.volumetrics=3;
                    yield return new WaitForSecondsRealtime(.2f);
                    yield return Snap(name+"Off");
                    study=false;
                }
                yield return Along("Cedars","25",.36f,2,Sky.Dry);
                yield return Along("Maples","56",.20f,4,Sky.Dry);
                yield return Along("Hill","5N",.47f,1,Sky.Wet);
                yield return Along("Harbour","GH",.28f,1,Sky.Dry);
                yield return Along("Tram","DE",.40f,2,Sky.Dry);
                yield return Along("Peak","79",.17f,1,Sky.Dry);
                yield return Along("Dusk","BA",.62f,5,Sky.Wet);
                yield return Along("SunsetQuay","HG",.55f,5,Sky.Dry);
                // Unobstructed views of the sunlit crowns, windows and ridge.
                Preferences.timeOfDay=3;
                Preferences.volumetrics=0;
                Turn(Sky.Dry,true);
                foreach(var (name,way,part) in new[]{("Avenue","DE",.40f),("Gardens","EF",.36f),
                    ("Ridge","5N",.47f),("Forest","25",.36f),("Lanterns","13",.30f),("Lakeside","79",.17f)})
                {
                    var line=CityRoads.Between(way[0],way[1]).Line;
                    float at=part*line.Length;
                    var head=line.Forward(at);
                    Free();
                    Place(player,line.Lane(at,-2.8f),head);
                    yield return new WaitForSecondsRealtime(.45f);
                    studyEye=player.Centre-head*6.4f+Vector3.up*1.95f;
                    studyTarget=player.Centre+head*11+Vector3.up*1.55f;
                    study=true;
                    yield return new WaitForSecondsRealtime(.30f);
                    yield return Snap("Sunlit"+name);
                    study=false;
                }
                yield return Photo("Cycle","GH",.28f,7,Sky.Wet);
                if(!Expect(Preferences.cycleHour>6.4f,"Day cycle stopped")) yield break;
                float stopped=Preferences.cycleHour;
                Halt(true);
                yield return new WaitForSecondsRealtime(.3f);
                if(!Expect(Preferences.cycleHour==stopped,"Day cycle advanced in pause")) yield break;
                Halt(false);
                Preferences.timeOfDay=3;
                Turn(Sky.Wet,true);
                Garage();
                yield return new WaitForSecondsRealtime(.6f);
                yield return Meter("DayGarage");
                Choose(3);Grid(0,true);
                yield return new WaitForSecondsRealtime(.7f);
                yield return Meter("DayGrid");
                // A moving clock and fixed rain must also work together in
                // an event with its own forecast. Exercise the pause menu.
                Halt(true);
                using(var probe=new MenuProbe(ReadControls))
                {
                    for(int i=0;i<3;i++) yield return probe.KeyTap(Key.DownArrow);
                    yield return probe.KeyTap(Key.Enter);
                    if(!Expect(conditions!=null,"Time and weather on race grid")) yield break;
                    yield return probe.KeyTap(Key.UpArrow);
                    yield return probe.KeyTap(Key.RightArrow);
                    yield return probe.KeyTap(Key.UpArrow);
                    yield return probe.KeyTap(Key.RightArrow);
                    yield return probe.KeyTap(Key.RightArrow);
                    yield return Snap("ClockInRain");
                    yield return probe.KeyTap(Key.Enter);
                    float start=Preferences.cycleHour;
                    if(!Expect(conditions==null && paused && Preferences.timeOfDay==NightOptions.Cycle &&
                        streets.Weather.Current==Sky.Heavy,"Fixed rain and automatic clock")) yield break;
                    Halt(false);
                    yield return new WaitForSecondsRealtime(.48f);
                    if(!Expect(Preferences.cycleHour>start && streets.Weather.Current==Sky.Heavy &&
                        streets.Weather.Now.Rain==1,"Rain holds during cycle")) yield break;
                    yield return Snap("RainOnGrid");
                    Debug.Log("MIDNIGHT CLOCK AND WEATHER PASS");
                }
                QualitySettings.vSyncCount=sync;
                ended=true;
                Debug.Log("MIDNIGHT WEATHER PASS");
                Farewell.Leave(0);
                yield break;
            }
            foreach(Sky sky in System.Enum.GetValues(typeof(Sky)))
            {
                Turn(sky,true);
                foreach(var (name,way,part,timed) in Skies)
                    yield return Look(sky+name,way,CityRoads.Between(way[0],way[1]).Line.Length*part,timed);
            }
            foreach(Sky sky in new[]{Sky.Dry,Sky.Heavy,Sky.Mist})
            {
                Turn(sky,false);
                foreach(var (name,way,part,timed) in Skies)
                    if(timed) yield return Look("Low"+sky+name,way,CityRoads.Between(way[0],way[1]).Line.Length*part,true);
            }
            foreach(Sky sky in new[]{Sky.Heavy,Sky.Mist})
            {
                Turn(sky,true,true);
                yield return Look("Reduced"+sky+"Glass","EF",CityRoads.Between('E','F').Line.Length*.36f,true);
                // The last look at the signs before a turn.
                Turn(sky,true);
                var road=CityRoads.Between('D','E').Line;
                yield return Look(sky+"Turn","DE",road.Length-236,false);
                yield return Look(sky+"Turn2","13",CityRoads.Between('1','3').Line.Length-236,false);
            }
            Turn(Sky.Heavy,true);
            var tunnel=CityRoads.Between('G','I').Line;
            yield return Look("HeavyTunnel","GI",tunnel.Length*.47f,false);
            yield return Look("HeavyTunnelEnd","GI",tunnel.Length-262,false);
            yield return Look("HeavyTunnelStart","GI",205,false);
            yield return Look("HeavyUnder","FI",70,false);
            if(Want("HeavyBay"))
            {
                Garage();
                yield return new WaitForSecondsRealtime(.5f);
                yield return Snap("HeavyBay");
            }
            // The car under a street lamp, from the front and from behind.
            var street=CityRoads.Between('D','E').Line;
            var ahead=street.Forward(244);
            var side=Vector3.Cross(Vector3.up,ahead);
            Free();
            Place(player,street.Lane(244,-5.6f),ahead);
            yield return new WaitForSecondsRealtime(.6f);
            var hub=player.Centre;
            foreach(bool front in new[]{true,false})
            {
                if(!Want(front?"HeavyCar":"HeavyCarRear")) continue;
                studyEye=hub+ahead*(front?4.4f:-4.7f)+side*(front?3.4f:2.8f)+Vector3.up*(front?.85f:1.05f);
                studyTarget=hub+Vector3.up*.18f;
                study=true;
                yield return new WaitForSecondsRealtime(.3f);
                yield return Snap(front?"HeavyCar":"HeavyCarRear");
            }
            study=false;
            // A race at full speed in the heaviest rain, with spray from every car.
            Garage();Choose(3);Grid(System.Array.FindIndex(routes,r=>r.Spec.id=="R12"),true);
            foreach(int mark in Want("HeavyRace")?new[]{8,18,30}:new int[0])
            {
                Time.timeScale=8;
                yield return new WaitUntil(()=>ended || clock>mark);
                if(ended) yield break;
                Time.timeScale=1;
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Meter("HeavyRace"+mark);
                if(mark==8) continue;
                // The same moment from behind the last car and from beside the first one.
                yield return Beside("HeavySpray"+mark,crowd.OrderBy(c=>-(c.Centre-player.Centre).sqrMagnitude).First(),new Vector3(.8f,1.5f,-7.5f));
                var near=crowd.Skip(1).OrderBy(c=>(c.Centre-player.Centre).sqrMagnitude).First();
                float clear=Vector3.Dot(near.Centre-player.Centre,player.transform.right)>0?-1:1;
                yield return Beside("HeavySide"+mark,player,new Vector3(4.6f*clear,.9f,-4.4f));
            }
            QualitySettings.vSyncCount=sync;
            ended=true;
            Debug.Log("MIDNIGHT WEATHER PASS");
            Farewell.Leave(0);
        }

        // The first moments after starting the game, when the graphics card meets each surface for the
        // first time. Lists every slow frame of the garage and of a race in heavy rain, with its time.
        IEnumerator CheckFirst()
        {
            Preferences.high=true;
            Preferences.weather=1+(int)Sky.Heavy;
            Preferences.Apply(streets,lens);
            var slow=new System.Collections.Generic.List<string>();
            float began=Time.realtimeSinceStartup,worst=0,lost=0;
            int frames=0;
            IEnumerator Watch(string place,float seconds)
            {
                float from=Time.realtimeSinceStartup;
                while(!ended && Time.realtimeSinceStartup-from<seconds)
                {
                    yield return null;
                    float ms=Time.unscaledDeltaTime*1000;
                    frames++;
                    worst=Mathf.Max(worst,ms);
                    if(ms<=25) continue;
                    lost+=ms;
                    slow.Add($"{place}+{Time.realtimeSinceStartup-from:F1}s={ms:F0}");
                }
            }
            yield return Watch("garage",2);
            Garage();Choose(3);Grid(System.Array.FindIndex(routes,r=>r.Spec.id=="R12"),true);
            yield return Watch("race",18);
            if(!Expect(human.Distance>60,"first race")) yield break;
            Debug.Log($"MIDNIGHT FIRST frames={frames} slow={slow.Count} lostMs={lost:F0} worstMs={worst:F0} from={began:F1}s {string.Join(" ",slow)}");
            ended=true;
            Debug.Log("MIDNIGHT FIRST PASS");
            Farewell.Leave(0);
        }

        IEnumerator Beside(string name,TrainingCar car,Vector3 offset)
        {
            study=true;
            for(int i=0;i<40;i++)
            {
                studyTarget=car.Centre+car.transform.forward*2+Vector3.up*.3f;
                studyEye=car.Centre+Quaternion.LookRotation(Vector3.ProjectOnPlane(car.transform.forward,Vector3.up))*offset;
                yield return null;
            }
            yield return Snap(name);
            study=false;
        }

        static Vector3 Court(string name,float ahead,float up)
        {
            foreach(var site in CityLandscape.Sites)
                if(site.Name==name) return site.Point+site.Facing*ahead+Vector3.up*(up+1.3f);
            return Vector3.zero;
        }

        IEnumerator CheckGlance()
        {
            int sync=QualitySettings.vSyncCount;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            foreach(bool high in new[]{true,false})
            {
                string tag=high?"High":"Low";
                Preferences.high=high;
                Preferences.still=Preferences.steady=false;
                Preferences.Apply(streets,GetComponent<Camera>());
                yield return new WaitForSecondsRealtime(.4f);
                Garage();Choose(3);Grid(0,true);
                yield return new WaitForSecondsRealtime(.7f);
                yield return Meter(tag+"Grid");
                Garage();
                yield return new WaitForSecondsRealtime(.4f);
                yield return Meter(tag+"Bay");
                foreach(string id in high?new[]{"DG","EF","GH","DF","GI","AB","JK","NO","ST","XW","13","25","5N","56","67","79"}:new[]{"DG","EF","GI","13","25","67","79"})
                {
                    var line=CityRoads.Between(id[0],id[1]).Line;
                    float m=id=="DF"?Mathf.Min(1250,line.Length-150):
                        line.Length*(id=="DG"?.58f:id=="GI"?.47f:id=="GH"?.28f:.33f);
                    var f=line.Forward(m)*(id=="DG"?-1:1);
                    yield return Stand(tag+id,line.Lane(m,id=="DG"?2.4f:-2.8f),f);
                }
                foreach(string id in high?new[]{"ED","FE"}:new[]{"ED"})
                {
                    var road=CityRoads.Between(id[0],id[1]);
                    var at=road.From(id[1],id=="ED"?66:112);
                    var f=(CityRoads.Node(id[1])-at).normalized;
                    yield return Stand(tag+"Into"+id[1],at-Vector3.Cross(Vector3.up,f)*2.8f,f);
                }
                // The car itself, parked under a street lamp in Night Market.
                var street=CityRoads.Between('D','E').Line;
                var ahead=street.Forward(244);
                var side=Vector3.Cross(Vector3.up,ahead);
                Free();
                Place(player,street.Lane(244,-5.6f),ahead);
                yield return new WaitForSecondsRealtime(.6f);
                var hub=player.Centre;
                studyEye=hub+ahead*4.4f+side*3.4f+Vector3.up*.85f;
                studyTarget=hub+Vector3.up*.18f;
                study=true;
                yield return new WaitForSecondsRealtime(.3f);
                yield return Meter(tag+"Car");
                // Every car from the front, side and rear, then with a kit, a finish and a livery.
                for(int model=0;high && model<GarageBook.Fleet;model++)
                    foreach(bool fitted in new[]{false,true})
                    {
                        ulong bits=0;
                        if(fitted)
                        {
                            bits=GarageBook.With(bits,GarageBook.Brakes,1+model%2);
                            bits=GarageBook.With(bits,GarageBook.Paint,new[]{3,4,5,8,6,9}[model]);
                            bits=GarageBook.With(bits,GarageBook.Wheels,1+model);
                            bits=GarageBook.With(bits,GarageBook.Glow,1+model);
                            bits=GarageBook.With(bits,GarageBook.Rims,model==5?7:model+2);
                            bits=GarageBook.With(bits,GarageBook.Finish,model%5);
                            bits=GarageBook.With(bits,GarageBook.Livery,1+model);
                            bits=GarageBook.With(bits,GarageBook.Second,new[]{0,1,2,1,3,4}[model]);
                            foreach(int kind in new[]{GarageBook.Front,GarageBook.Sides,GarageBook.Aero}) bits=GarageBook.With(bits,kind,1+model%2);
                        }
                        player.Configure(streets.Kit,model,bits);
                        yield return new WaitForSecondsRealtime(.5f);
                        hub=player.Centre;
                        foreach(string angle in new[]{"Front","Side","Rear"})
                        {
                            if(fitted && angle=="Side") continue;
                            studyEye=hub+(angle=="Front"?ahead*4.5f+side*2.9f+Vector3.up*.75f:
                                angle=="Rear"?-ahead*4.7f+side*2.8f+Vector3.up*1.05f:side*6.1f+Vector3.up*.55f);
                            studyTarget=hub+Vector3.up*.16f;
                            yield return new WaitForSecondsRealtime(.2f);
                            yield return Snap((fitted?"Fitted":"Stock")+model+angle);
                        }
                    }
                // Every finish, then every livery, on one car.
                for(int coat=1;high && coat<=10;coat++)
                {
                    ulong bits=GarageBook.With(0,GarageBook.Paint,coat<=4?new[]{4,8,3,7}[coat-1]:new[]{3,6,8,1,7,5}[coat-5]);
                    bits=coat<=4?GarageBook.With(bits,GarageBook.Finish,coat):
                        GarageBook.With(GarageBook.With(bits,GarageBook.Livery,coat-4),GarageBook.Second,new[]{0,3,1,0,4,2}[coat-5]);
                    player.Configure(streets.Kit,coat%2==0?1:2,bits);
                    yield return new WaitForSecondsRealtime(.4f);
                    hub=player.Centre;
                    studyEye=hub+ahead*3.6f+side*4.1f+Vector3.up*1.35f;
                    studyTarget=hub+Vector3.up*.16f;
                    yield return new WaitForSecondsRealtime(.2f);
                    yield return Snap("Coat"+coat);
                }
                RestoreCar();
                if(high)
                    foreach(var lot in MarketLayout.Row(CityRoads.Between('D','E'),1))
                        if(lot.Style==MarketStyle.TeaHouse)
                        {
                            studyEye=lot.Point(-14,1.85f,10.5f);
                            studyTarget=lot.Point(-2,3.49f,0);
                            yield return new WaitForSecondsRealtime(.3f);
                            yield return Meter(tag+"Tea");
                            break;
                        }
                study=false;
            }
            QualitySettings.vSyncCount=sync;
            ended=true;
            Debug.Log("MIDNIGHT GLANCE PASS");
            Farewell.Leave(0);
        }
    }
}
#endif
