#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;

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
                foreach(string id in new[]{"13","12","14","23","34","JK","LM","MK","EF","KD","GL","FI"})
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
            Application.Quit(0);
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
                foreach(string id in high?new[]{"DG","EF","GH","DF","GI","AB","JK","NO","ST","XW","13","25","5N"}:new[]{"DG","EF","GI","13","25"})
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
                // All three cars from the front, side and rear, then with every part fitted.
                foreach(int model in high?new[]{0,1,2}:new int[0])
                    foreach(bool fitted in new[]{false,true})
                    {
                        int bits=0;
                        if(fitted)
                        {
                            bits=GarageBook.With(bits,GarageBook.Brakes,1+model%2);
                            bits=GarageBook.With(bits,GarageBook.Paint,1+model%2);
                            bits=GarageBook.With(bits,GarageBook.Wheels,1+model%2);
                            bits=GarageBook.With(bits,GarageBook.Glow,1+model%2);
                            bits=GarageBook.With(bits,GarageBook.Aero+model,1);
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
            Application.Quit(0);
        }
    }
}
#endif
