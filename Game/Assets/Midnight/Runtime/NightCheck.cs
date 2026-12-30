#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        IEnumerator DrivePreset(bool high)
        {
            string label=high?"High":"Low";
            Preferences.high=high;
            Preferences.north=!high;
            Preferences.hud=high?1:2;
            Preferences.still=!high;
            Preferences.steady=!high;
            Preferences.Apply(streets,GetComponent<Camera>());
            // A slow screen hides the cost of a picture: at 60 Hz each one takes 16.67 ms. Keep the pace of a
            // 144 Hz screen instead. Without any limit the graphics chip heats up and slows itself down.
            double refresh=Screen.currentResolution.refreshRateRatio.value;
            if(refresh<72) { QualitySettings.vSyncCount=0;Application.targetFrameRate=high?72:144; }
            Debug.Log($"MIDNIGHT SETTING {label} {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height} {refresh:F0} Hz{(refresh<72?$", paced at {(high?72:144)} without waiting for the screen":"")}");
            Physics.SyncTransforms();
            if(!Survey()) yield break;
            // -midnightRoutes "R12|R17" drives only the matching events, to repeat a single sample.
            var said=System.Environment.GetCommandLineArgs();
            int listed=System.Array.IndexOf(said,"-midnightRoutes");
            bool watching=System.Array.IndexOf(said,"-midnightPauses")>=0;
            string only=listed>=0 && listed+1<said.Length?said[listed+1]:"";
            for(int i=0;i<routes.Length;i++)
            {
                if(only!="" && !System.Text.RegularExpressions.Regex.IsMatch(routes[i].Spec.id,only)) continue;
                Garage();
                Choose(3);
                Grid(i,true);
                Time.timeScale=32;
                IEnumerator Sample(string name,float mark,bool onRoad)
                {
                    yield return new WaitUntil(()=>ended || (onRoad?human.Distance>mark:clock>mark));
                    if(ended) yield break;
                    Time.timeScale=1;
                    for(int n=0;n<24;n++) yield return null;
                    yield return Snap(label+name);
                    var frame=new float[180];
                    // -midnightPauses also finds out what a slow picture waited for. It starts early: that takes a moment itself.
                    using var watch=watching?new PauseWatch(frame.Length):null;
                    for(int n=0;n<24;n++) yield return null;
                    int swept=System.GC.CollectionCount(0);
                    for(int n=0;n<frame.Length;n++)
                    {
                        yield return null;
                        frame[n]=Time.unscaledDeltaTime*1000;
                        watch?.Picture(n);
                    }
                    int slowest=System.Array.IndexOf(frame,Mathf.Max(frame));
                    if(watch!=null && frame[slowest]>19) watch.Report(name,slowest,frame[slowest]);
                    System.Array.Sort(frame);
                    Debug.Log($"MIDNIGHT RENDER {label} {name} ms p50={frame[89]:F2} p95={frame[170]:F2} p99={frame[178]:F2} max={frame[179]:F2} at={slowest} gc={System.GC.CollectionCount(0)-swept}");
                    Time.timeScale=32;
                }
                if(i==0 || i==5 || i==9 || i==12 || i==15 || i==17 || i==20)
                    yield return Sample(route.Spec.id,i==5?38:12,false);
                if(!ended && (i==0 || i==9))
                    yield return Sample(route.Spec.id+"-Market",route.Turns[0]-38,true);
                // Lantern Street and the tea-house village, with every rival on the road.
                if(!ended && route.Spec.id=="R24") yield return Sample("R24-Lantern",2950,true);
                if(!ended && route.Spec.id=="R26") yield return Sample("R26-Village",5050,true);
                // The hillside of Ridge Heights, then the forest and the maples of Akari Pass.
                if(!ended && route.Spec.id=="R12") yield return Sample("R12-Ridge",route.Turns[1]+480,true);
                if(!ended && route.Spec.id=="R17") yield return Sample("R17-Forest",820,true);
                if(!ended && route.Spec.id=="R17") yield return Sample("R17-Maples",route.Turns[3]-330,true);
                // The container port and the Skyway, the bay bridge and the estates, then the airport.
                if(!ended && route.Spec.id=="R04") yield return Sample("R04-Docks",route.Turns[1]+300,true);
                if(!ended && route.Spec.id=="R04") yield return Sample("R04-Skyway",route.Turns[3]+900,true);
                if(!ended && route.Spec.id=="R18") yield return Sample("R18-Bridge",route.Turns[2]+700,true);
                if(!ended && route.Spec.id=="R18") yield return Sample("R18-Estates",route.Turns[4]+600,true);
                if(!ended && route.Spec.id=="R20") yield return Sample("R20-Terminal",route.Turns[1]+900,true);
                if(!ended && route.Spec.id=="R21") yield return Sample("R21-Runway",route.Turns[2]+900,true);
                // North Crest: the waterfall from its bridge, the gallery above the lake and the road along the top.
                if(!ended && route.Spec.id=="R29") yield return Sample("R29-Falls",route.Turns[0]+770,true);
                if(!ended && route.Spec.id=="R29") yield return Sample("R29-Gallery",route.Turns[1]+560,true);
                if(!ended && route.Spec.id=="R30") yield return Sample("R30-Crest",route.Turns[0]-420,true);
                // The Cyberpunk District: the canyon, the docks and the sky deck, then the sea road, the hives and the cable bridge.
                if(!ended && route.Spec.id=="R32") yield return Sample("R32-Canyon",route.Turns[0]+700,true);
                if(!ended && route.Spec.id=="R32") yield return Sample("R32-Docks",route.Turns[1]+600,true);
                if(!ended && route.Spec.id=="R32") yield return Sample("R32-Deck",route.Turns[2]+700,true);
                if(!ended && route.Spec.id=="R33") yield return Sample("R33-Sea",route.Turns[0]+600,true);
                if(!ended && route.Spec.id=="R33") yield return Sample("R33-Hives",route.Turns[2]+500,true);
                if(!ended && route.Spec.id=="R34") yield return Sample("R34-Bridge",route.Turns[0]-300,true);
                yield return new WaitUntil(()=>ended || stage==Stage.Result);
                if(ended) yield break;
                Time.timeScale=1;
                if(!Expect(paid && Data.PaidFinishes==0 && Data.Wallet==0 && human.Recoveries==0 &&
                    human.Passed==route.Gates*route.Spec.laps,"preset "+label+" "+route.Spec.id)) yield break;
                Debug.Log($"MIDNIGHT ROUTE {label} {route.Spec.id} finish={human.Finish:F2} rank={place} recoveries={human.Recoveries}");
                if(i==0) yield return Snap(label+"Finish");
            }
            ended=true;
            Debug.Log($"MIDNIGHT {label} PASS");
            Farewell.Leave(0);
        }

        // Architectural inspections are separate from all chase camera captures.
        bool study;
        Vector3 studyEye,studyTarget;
        IEnumerator InspectStreet(string label,Vector3 eye,Vector3 target)
        {
            studyEye=eye;
            studyTarget=target;
            study=true;
            yield return new WaitForSecondsRealtime(.32f);
            yield return Snap(label);
            study=false;
        }

        IEnumerator CheckLook()
        {
            streets.Detail(true);
            yield return InspectControls();
            if(ended) yield break;
            var samples=new float[1024];
            for(int i=0;i<4;i++)
            {
                sound.SetTrack(i);
                yield return new WaitForSecondsRealtime(1.45f);
                float peak=0;
                for(int n=0;n<12;n++)
                {
                    AudioListener.GetOutputData(samples,0);
                    foreach(float x in samples) peak=Mathf.Max(peak,Mathf.Abs(x));
                    yield return null;
                }
                if(!Expect(sound.Track==i && sound.Playing && sound.MusicLevel>0,"station "+i)) yield break;
                Debug.Log($"MIDNIGHT RADIO track={i} mixPeak={peak:F4} gain={sound.MusicLevel:F3}");
            }
            sound.SetTrack(0);
            yield return new WaitForSecondsRealtime(1.3f);
            float full=sound.MusicLevel;
            sound.Signal(true);
            yield return new WaitForSecondsRealtime(.3f);
            if(!Expect(sound.MusicLevel<full,"music ducking")) yield break;
            yield return Snap("Bay");
            Choose(0);
            yield return Snap("Career");
            Filter(1);
            if(!Expect(visible.Count==1 && selected==0,"fresh open filter")) yield break;
            Filter(1);Filter(1);Filter(1);
            if(!Expect(visible.Count==3 && routes[selected].Trial,"trial filter")) yield break;
            yield return Snap("TrialFilter");
            Garage();
            Choose(3);
            Filter(-1);
            if(!Expect(quick && filter==8 && visible.Count==6,"special rules filter")) yield break;
            Filter(-1);
            // A race that is in both lists stays selected.
            if(!Expect(quick && visible[0]==12 && visible.Contains(selected) && visible.Count==routes.Length-12,"outer roads filter")) yield break;
            selected=12;
            yield return Snap("OuterRaces");
            selected=17;
            yield return Snap("CoastAtlas");
            Garage(); Choose(3); Grid(0,true);
            yield return new WaitForSecondsRealtime(.55f);
            yield return Snap("Start");
            Garage();
            foreach(string id in new[]{"DE","AB","EF","GH","DF","GI","DG","GL","JK","NO","ZO","ST","TU","XW","VY","13","25","5N","56","67","79","89"})
            {
                Free();
                var road=CityRoads.Between(id[0],id[1]);
                float m=id=="DF"?Mathf.Min(1250,road.Line.Length-150):
                    road.Line.Length*(id=="GI"?.47f:id=="GH"?.28f:.33f);
                Vector3 f=road.Line.Forward(m);
                Place(player,road.Line.Lane(m,-2.8f),f);
                yaw=Quaternion.LookRotation(f).eulerAngles.y;
                yield return new WaitForSecondsRealtime(.7f);
                if(!Expect(player.ContactCount==4 && Vector3.Distance(transform.position,player.Centre)>3,
                    "surface or camera "+id)) yield break;
                yield return Snap(id);
                Debug.Log($"MIDNIGHT VIEW {id} frameMs={Time.smoothDeltaTime*1000:F2}");
            }
            foreach(var plot in CityLandscape.Sites)
            {
                Free();
                var id=plot.Approach;
                var road=CityRoads.Between(id[0],id[1]);
                var at=road.From(id[1],124);
                var heading=(CityRoads.Node(id[1])-at).normalized;
                Place(player,at,heading);
                yaw=Quaternion.LookRotation(heading).eulerAngles.y;
                destination=id[1];
                yield return new WaitForSecondsRealtime(.45f);
                player.GetComponent<Rigidbody>().linearVelocity=heading*30;
                yield return new WaitForSecondsRealtime(1.22f);
                if(!Expect(player.ContactCount==4 && player.Speed>20 &&
                    Vector3.Distance(transform.position,player.Centre)>3,"junction "+plot.Name)) yield break;
                Debug.Log($"MIDNIGHT SITE {plot.Name} speedKmh={player.Speed*3.6f:F1} approach={id}");
                yield return Snap(plot.Name);
            }
            foreach(var f in MarketRoad.Exits())
            {
                Free();
                var target=CityRoads.Closest(MarketRoad.Centre+f*75,out _).Other(MarketRoad.Node);
                Vector3 lane=Vector3.Cross(Vector3.up,f)*2;
                Place(player,MarketRoad.Centre+f*(target=='F'?88:81)+lane,-f);
                yaw=Quaternion.LookRotation(-f).eulerAngles.y;
                destination='D';
                yield return new WaitForSecondsRealtime(.45f);
                if(target=='F' || target=='G')
                {
                    // Stand on the approach with the arrows fully in view, then coast.
                    yield return Snap("Paint"+target+"D");
                }
                player.GetComponent<Rigidbody>().linearVelocity=-f*28;
                yield return new WaitForSecondsRealtime(1.48f);
                if(!Expect(player.ContactCount==4 && player.Speed>20 &&
                    Vector3.Distance(transform.position,player.Centre)>3,"market entry "+target)) yield break;
                Debug.Log($"MIDNIGHT MARKET {target}D speedKmh={player.Speed*3.6f:F1}");
                yield return Snap("Market"+target+"D");
            }
            Free();
            var street=CityRoads.Between('D','G').Line;
            float start=street.Length*.58f;
            var toward=-street.Forward(start);
            Place(player,street.Lane(start,2.4f),toward);
            yaw=Quaternion.LookRotation(toward).eulerAngles.y;
            destination='D';
            yield return new WaitForSecondsRealtime(.5f);
            player.GetComponent<Rigidbody>().linearVelocity=toward*29;
            yield return new WaitForSecondsRealtime(.87f);
            if(!Expect(player.ContactCount==4 && player.Speed>20 &&
                Vector3.Distance(transform.position,player.Centre)>3,"shops at speed")) yield break;
            Debug.Log($"MIDNIGHT MARKET Shops speedKmh={player.Speed*3.6f:F1}");
            yield return Snap("Shops");
            foreach(var site in CityLandscape.Sites)
                if(site.Name=="MoonGate")
                    yield return InspectStreet("Hall",site.Point+site.Facing*67+Vector3.up*2.1f,
                        site.Point+Vector3.up*13);
            foreach(var lot in MarketLayout.Corners())
                if(lot.Name=="HANA")
                    yield return InspectStreet("Hana",lot.Point(10,1.8f,20),lot.Point(0,7.4f,0));
            foreach(var lot in MarketLayout.Row(CityRoads.Between('D','E'),1))
                if(lot.Style==MarketStyle.TeaHouse)
                {
                    var eye=lot.Point(-14,1.85f,10.5f);
                    var focus=lot.Point(-2,3.49f,0);
                    yield return InspectStreet("Tea",eye,focus);
                    streets.Detail(false);
                    yield return InspectStreet("TeaLow",eye,focus);
                    streets.Detail(true);
                    break;
                }
            foreach(var lane in MarketPassage.Along(CityRoads.Between('D','G'),1))
                if(lane.HasAlley && (lane.Seed/4)%2==0)
                {
                    yield return InspectStreet("Alley",lane.At(-2.14f,1.72f,7.7f),lane.At(0,2.33f,-2));
                    break;
                }
            foreach(var site in CityLandscape.Sites)
                if(site.Name=="MoonGate")
                {
                    var side=Vector3.Cross(site.Facing,Vector3.up);
                    yield return InspectStreet("Stalls",site.Point+side*8.4f+site.Facing*26.41f+Vector3.up*3.26f,
                        site.Point+side*12.7f+site.Facing*19+Vector3.up*3.4f);
                }
            foreach(var bench in MarketPassage.Seating())
            {
                yield return InspectStreet("Plaza",bench.Point(4.32f,1.7f,7.9f),bench.Point(0,1.16f,-1));
                break;
            }
            ended=true;
            Debug.Log("MIDNIGHT LOOK PASS");
            Farewell.Leave(0);
        }
    }
}
#endif
