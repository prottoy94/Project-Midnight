#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Midnight
{
    // Meets rivals on the street, calls them out and races them, drives through every speed camera
    // and plays each race rule to a win and to a loss. Player builds do not include it.
    public sealed partial class QuayRace
    {
        IEnumerator CheckRivals()
        {
            var said=System.Environment.GetCommandLineArgs();
            int listed=System.Array.IndexOf(said,"-midnightViews");
            string only=listed>=0 && listed+1<said.Length?said[listed+1]:"";
            bool Wanted(string part)=>only=="" || System.Text.RegularExpressions.Regex.IsMatch(part,only);
            Preferences.still=Preferences.steady=false;
            crowded=1;
            Random.InitState(6);
            if(Wanted("Lists")) yield return RivalLists();
            if(ended) yield break;
            if(Wanted("Cameras")) yield return EveryCamera();
            if(ended) yield break;
            if(Wanted("Duels")) yield return Duels();
            if(ended) yield break;
            if(Wanted("Rules")) yield return EveryRule();
            if(ended) yield break;
            if(Wanted("Cruise")) yield return LongCruise();
            if(ended) yield break;
            Time.timeScale=1;
            ended=true;
            Debug.Log("MIDNIGHT RIVALS PASS");
            Farewell.Leave(0);
        }

        IEnumerator RivalLists()
        {
            Garage();Choose(3);
            while(filter!=8) Filter(1);
            for(int i=0;i<routes.Length;i++)
                if(routes[i].Spec.Rule!=RaceRule.Race && !visible.Contains(i)) { Fail("special rules list misses "+routes[i].Spec.id);yield break; }
            foreach(int i in new[]{34,36,38})
            {
                selected=i;
                yield return new WaitForSecondsRealtime(.5f);
                yield return Snap("Board"+routes[i].Spec.id);
            }
            Garage();Choose(4);
            yield return new WaitForSecondsRealtime(.8f);
            OpenChart();
            SetLayer(3);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Snap("MapRivalsEmpty");
            BackFromChart();
        }

        IEnumerator EveryCamera()
        {
            Garage();Choose(4);
            crowded=3;                  // Off
            int n=0;
            foreach(var camera in SpeedCamera.All)
            {
                var way=n%2==0?camera.Way:-camera.Way;
                var side=Vector3.Cross(Vector3.up,way).normalized*-3.1f;
                Free();
                Place(player,camera.At-way*46+side,way);
                behind=player.Centre;
                yaw=Quaternion.LookRotation(way).eulerAngles.y;
                streets.Weather.Cut();
                yield return new WaitForSeconds(.5f);
                yield return Snap("Camera-"+camera.Id);
                float pace=26+n*2;
                player.GetComponent<Rigidbody>().linearVelocity=way*pace;
                float limit=Time.time+4;
                input=new DriverCommand(0,1,0);
                while(Time.time<limit && !scores.ContainsKey(camera.Record)) yield return new WaitForFixedUpdate();
                input=default;
                if(!Expect(scores.TryGetValue(camera.Record,out int got) && Mathf.Abs(got-player.Speed*3.6f)<5 && got>70,$"camera {camera.Id} saw {got}")) yield break;
                Debug.Log($"MIDNIGHT RIVALS camera={camera.Id} speed={got} stars={SpeedCamera.Stars(got)}");
                if(n==2) { yield return new WaitForSeconds(.15f);yield return Snap("CameraNote"); }
                n++;
            }
            input=new DriverCommand(0,0,1);
            yield return new WaitForSeconds(5);
            if(!Expect(scores.Count==0 && SpeedCamera.All[11].Record!="" && Data.Best(SpeedCamera.All[11].Record)>70,"camera records were not saved")) yield break;
            input=default;
            crowded=1;
        }

        // Waits for this rival, drives up from behind and flashes.
        IEnumerator Meet(int who)
        {
            invited=who;
            wandering=true;
            float limit=Time.time+60;
            yield return new WaitUntil(()=>ended || Time.time>limit || cruisers[0].Who==who && cruisers[0].Car.Shown && !cruisers[0].Car.Driver.Crossing);
            if(!Expect(cruisers[0].Who==who && cruisers[0].Car,"rival "+who+" never came")) yield break;
            invited=-1;
            var car=cruisers[0].Car;
            var f=car.transform.forward;
            Place(player,car.Centre-f*13-Vector3.up*.2f,f);
            behind=player.Centre;
            yaw=Quaternion.LookRotation(f).eulerAngles.y;
            player.GetComponent<Rigidbody>().linearVelocity=car.Velocity;
            float until=Time.time+1.2f;
            while(Time.time<until && !ended)
            {
                var gap=car.Centre-player.Centre;gap.y=0;
                float turn=Vector3.SignedAngle(player.transform.forward,gap,Vector3.up),want=car.Velocity.magnitude+(gap.magnitude-12)*.5f;
                input=new DriverCommand(Mathf.Clamp(turn/24,-1,1),Mathf.Clamp01((want-player.ForwardSpeed)*.4f),Mathf.Clamp01((player.ForwardSpeed-want)*.4f));
                yield return new WaitForFixedUpdate();
            }
            Expect(Callable()==0,$"rival {who} is out of reach at {(car.Centre-player.Centre).magnitude:F0}");
        }

        IEnumerator Duels()
        {
            Garage();Choose(4);
            // In the second duel the player stays on the line.
            foreach(int who in new[]{0,5,3})
            {
                bool wait=who==5;
                var rival=StreetRival.All[who];
                Garage();Choose(4);
                yield return Meet(who);
                if(ended) yield break;
                yield return Snap("Meet-"+rival.Id);
                var stood=player.Centre;
                // Writing a picture takes long. Let the clock settle, so that the flash is in the next one.
                for(int n=0;n<4;n++) yield return null;
                if(!Expect(CallOut() && asked==0,"no answer from "+rival.Name)) yield break;
                yield return new WaitForSeconds(.1f);
                if(who==0) yield return Snap("Flash");
                yield return new WaitForSeconds(.9f);
                stood=player.Centre;
                yield return Snap("Answer-"+rival.Id);
                float limit=Time.time+5;
                yield return new WaitUntil(()=>stage==Stage.Grid || ended || Time.time>limit);
                if(!Expect(stage==Stage.Grid && duel==who && Rivals==1 && street && !traffic.Open && quick,"duel with "+rival.Name+" did not start")) yield break;
                yield return new WaitForSeconds(.9f);
                yield return Snap("DuelGrid-"+rival.Id);
                idle=wait;
                yield return new WaitUntil(()=>ended || stage==Stage.Live && clock>7);
                yield return Snap("DuelLive-"+rival.Id);
                Time.timeScale=16;
                yield return new WaitUntil(()=>ended || stage==Stage.Result);
                Time.timeScale=1;
                idle=false;
                if(ended) yield break;
                int wins=Data.Best(rival.Record);
                Debug.Log($"MIDNIGHT RIVALS duel={rival.Id} path={route.Spec.path} length={route.Length:F0} place={place} gap={human.Distance-bots[0].Progress.Distance:F0} time={clock:F1} wins={wins}");
                // Nori loses to a car that drives well and everybody beats one that stands. Rei may win or lose.
                if(!Expect((who==0?place==1:!wait || place==2) && wins==(place==1?1:0) && Data.PaidFinishes==0 && Data.Wallet==0,"duel record of "+rival.Name)) yield break;
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Snap("DuelResult-"+rival.Id);
                if(wait)
                {
                    // Once more over the same road, this time with a will to win.
                    var path=route.Spec.path;
                    Again();
                    if(!Expect(stage==Stage.Grid && duel==who && route.Spec.path==path && street,"no second try")) yield break;
                    Time.timeScale=16;
                    yield return new WaitUntil(()=>ended || stage==Stage.Result);
                    Time.timeScale=1;
                    if(ended) yield break;
                    if(!Expect(Data.Best(rival.Record)==(place==1?1:0),"record after the second try")) yield break;
                    Debug.Log($"MIDNIGHT RIVALS duel={rival.Id} again place={place} time={clock:F1}");
                }
                LeaveResult();
                yield return new WaitForSeconds(.8f);
                if(!Expect(stage==Stage.Roam && duel<0 && Vector3.Distance(player.Centre,stood)<60 && traffic.Open && !streets.Event.activeSelf,"back on the street after "+rival.Name)) yield break;
            }
            OpenChart();
            SetLayer(3);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Snap("MapRivals");
            BackFromChart();
            wandering=false;
        }

        // Every rule once driven and, where standing still is a loss, once not.
        IEnumerator EveryRule()
        {
            wandering=true;
            for(int i=34;i<routes.Length;i++)
            {
                var spec=routes[i].Spec;
                foreach(bool wait in new[]{true,false})
                {
                    if(wait && spec.Points) continue;
                    if(wait && i%2==1) continue;
                    Garage();Choose(3);Grid(i,true);
                    idle=wait;
                    yield return new WaitForSeconds(1);
                    if(!wait) yield return Snap("Grid-"+spec.id);
                    yield return new WaitUntil(()=>ended || clock>(spec.Rule==RaceRule.Countdown?9:6));
                    if(!wait) yield return Snap("Live-"+spec.id);
                    Time.timeScale=16;
                    if(!wait && spec.Points)
                    {
                        yield return new WaitUntil(()=>ended || human.Distance>route.Camera(1)-130);
                        Time.timeScale=1;
                        yield return Snap("Near-"+spec.id);
                        yield return new WaitUntil(()=>ended || contest.Passed(0)>1);
                        yield return new WaitForSeconds(.15f);
                        yield return Snap("Caught-"+spec.id);
                    }
                    if(!wait && spec.Rule==RaceRule.Knockout)
                    {
                        yield return new WaitUntil(()=>ended || contest.LapsJudged>0);
                        Time.timeScale=1;
                        yield return new WaitForSeconds(.2f);
                        yield return Snap("Out-"+spec.id);
                    }
                    if(!wait && spec.Rule==RaceRule.Countdown)
                    {
                        yield return new WaitUntil(()=>ended || human.Sector>0);
                        Time.timeScale=1;
                        yield return new WaitForSeconds(.2f);
                        yield return Snap("Added-"+spec.id);
                    }
                    Time.timeScale=16;
                    yield return new WaitUntil(()=>ended || stage==Stage.Result);
                    Time.timeScale=1;
                    idle=false;
                    if(ended) yield break;
                    int best=Data.Best(spec.RecordKey);
                    Debug.Log($"MIDNIGHT RIVALS rule={spec.Rule} id={spec.id} idle={wait} cleared={contest.Cleared} place={place} time={clock:F1} left={contest.Left:F1} score={contest.Score(0)} "+
                        $"rivals={(Rivals>0?contest.Score(1)+"/"+(Rivals>1?contest.Score(2):0)+"/"+(Rivals>2?contest.Score(3):0):"-")} best={best}");
                    if(!Expect(contest.Cleared==!wait && (best>0)==!wait && (wait || place==1) && Data.PaidFinishes==0 && Data.Wallet==0,"rule of "+spec.id)) yield break;
                    if(!wait && spec.Points && !Expect(best==contest.Score(0) && contest.Passed(0)==contest.Cameras,"score of "+spec.id)) yield break;
                    yield return new WaitForSecondsRealtime(1.6f);
                    yield return Snap((wait?"Lost-":"Won-")+spec.id);
                }
            }
            wandering=false;
            Garage();
        }

        // Two minutes on the road with rivals about: they come, drive on and leave without harm.
        IEnumerator LongCruise()
        {
            Garage();Choose(4);
            wandering=true;
            crowded=0;                  // Normal
            int seen=0,hits=traffic.Knocks;
            var last=new[]{-1,-1};
            Time.timeScale=4;
            foreach(char node in "GEDL4")
            {
                Free();
                last[0]=last[1]=-1;
                foreach(var c in cruisers) c.Next=0;
                Place(player,CityRoads.Node(node),Vector3.forward);
                input=new DriverCommand(0,0,0,true);
                float until=Time.time+24;
                while(Time.time<until && !ended)
                {
                    for(int i=0;i<cruisers.Length;i++)
                    {
                        var c=cruisers[i];
                        if(c.Who<0 || !c.Car || !c.Car.Shown) continue;
                        if(c.Who!=last[i]) { last[i]=c.Who;seen++; }
                        if(!Expect(bots[i].Car.gameObject.activeSelf || Time.timeScale==0,"a rival without a car")) yield break;
                        if(!Expect((bots[i].Car.transform.position-c.Car.transform.position).magnitude<2.5f,$"rival car {i} left its driver")) yield break;
                    }
                    yield return new WaitForEndOfFrame();
                }
            }
            Time.timeScale=1;
            input=default;
            Debug.Log($"MIDNIGHT RIVALS cruise seen={seen} knocks={traffic.Knocks-hits}");
            Expect(seen>=3,"hardly a rival about: "+seen);
            // Traffic that is turned off leaves at once, and the rivals still come.
            crowded=3;
            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            if(!Expect(traffic.Flow.Count<=2,"traffic stayed after it was turned off: "+traffic.Flow.Count)) yield break;
            Garage();Choose(4);
            foreach(var c in cruisers) c.Next=0;
            float limit=Time.time+40;
            yield return new WaitUntil(()=>ended || Time.time>limit || cruisers[0].Who>=0 && cruisers[0].Car.Shown);
            Expect(cruisers[0].Who>=0 && traffic.Flow.Count<=2,"rivals without traffic "+traffic.Flow.Count);
            Garage();
            Expect(cruisers[0].Who<0 && !System.Array.Exists(bots,b=>b.Car.gameObject.activeSelf),"rivals in the garage");
            wandering=false;
            crowded=1;
        }
    }
}
#endif
