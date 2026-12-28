#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Midnight
{
    // Drives to race starts, meets and shops, leaves the street for a race and checks that
    // the same car comes back to the same spot. Player builds do not include it.
    public sealed partial class QuayRace
    {
        IEnumerator CheckPlaces()
        {
            var said=System.Environment.GetCommandLineArgs();
            int listed=System.Array.IndexOf(said,"-midnightViews");
            string only=listed>=0 && listed+1<said.Length?said[listed+1]:"";
            bool Wanted(string part)=>only=="" || System.Text.RegularExpressions.Regex.IsMatch(part,only);
            Preferences.still=Preferences.steady=false;
            crowded=1;
            Random.InitState(6);
            if(Wanted("Return")) yield return RaceAndReturn();
            if(ended) yield break;
            if(Wanted("Starts")) yield return EveryStart();
            if(ended) yield break;
            if(Wanted("Stops")) yield return EveryStop();
            if(ended) yield break;
            if(Wanted("Way")) yield return FollowTheSigns();
            if(ended) yield break;
            if(Wanted("Pace")) yield return MeetPace();
            if(ended) yield break;
            if(Wanted("Cross")) { yield return ThroughTheCrowd();if(ended) yield break;yield return Crossings(false); }
            if(ended) yield break;
            if(Wanted("Cross"))
            {
                Preferences.weather=1+(int)Sky.Rain;
                yield return Crossings(true);
                Preferences.weather=0;
            }
            if(ended) yield break;
            Time.timeScale=1;
            ended=true;
            Debug.Log("MIDNIGHT PLACES PASS");
            Farewell.Leave(0);
        }

        // Rolls the car straight to a point and stops there.
        IEnumerator RollTo(Vector3 from,Vector3 to,float pace=9)
        {
            var way=to-from;way.y=0;way.Normalize();
            Place(player,from,way);
            yaw=Quaternion.LookRotation(way).eulerAngles.y;
            streets.Weather.Cut();
            input=default;
            for(int i=0;i<20;i++) yield return new WaitForFixedUpdate();
            float limit=Time.time+40;
            while(Time.time<limit && !ended && stage==Stage.Roam)
            {
                var gap=to-player.Centre;gap.y=0;
                float left=Vector3.Dot(gap,way),v=player.ForwardSpeed;
                float want=left<.4f?0:Mathf.Min(pace,Mathf.Sqrt(2*2.6f*Mathf.Max(0,left-.3f)));
                float turn=Vector3.SignedAngle(player.transform.forward,(gap+way*7).normalized,Vector3.up);
                input=new DriverCommand(Mathf.Clamp(turn/24,-1,1),Mathf.Clamp01((want-v)*.4f),want<.1f?1:Mathf.Clamp01((v-want)*.5f));
                if(want==0 && player.Speed<.3f) break;
                yield return new WaitForFixedUpdate();
            }
            input=new DriverCommand(0,0,0,true);
        }

        IEnumerator RaceAndReturn()
        {
            Garage();Choose(4);
            var start=CityPlaces.All.Find(p=>p.Id=="start-GD");
            int bumps=traffic.Knocks;
            var spot=start.At-start.Face*(CityPlaces.Grid+1)+Vector3.Cross(Vector3.up,start.Face)*-3.1f;
            yield return RollTo(spot-start.Face*42,spot,14);
            yield return new WaitForSeconds(.8f);
            if(!Expect(near==start && Offering && start.Events.Length==2,"no offer at the first start line")) yield break;
            yield return Snap("StartCard");
            // The other race of this start is still locked in the career.
            OfferControls(false,true,false,false);
            if(!Expect(offer==1 && !Paying(start.Events[1]) && Data.Lock(start.Events[1])!="","second race of the first start")) yield break;
            yield return new WaitForSecondsRealtime(.1f);
            yield return Snap("StartLocked");
            OfferControls(false,true,false,false);
            foreach(int run in new[]{0,1})
            {
                var stood=player.Centre;var facing=player.transform.forward;
                int purse=Data.Wallet,finishes=Data.PaidFinishes;
                OfferControls(false,run==1,false,false);
                bool pays=Paying(near.Events[offer]);
                if(!Expect(pays==(run==0),"career run from the street "+run)) yield break;
                OfferControls(false,false,false,true);
                if(!Expect(stage==Stage.Grid && street && quick==!pays,"race "+run+" did not start")) yield break;
                yield return null;yield return new WaitForFixedUpdate();yield return null;
                if(!Expect(!traffic.Open && streets.Parked==0 && !streets.Leading,"street life on the grid")) yield break;
                if(run==0) yield return Snap("StreetGrid");
                Time.timeScale=16;
                yield return new WaitUntil(()=>stage==Stage.Result || ended);
                Time.timeScale=1;
                if(ended) yield break;
                yield return new WaitForSecondsRealtime(1.6f);
                if(run==0) yield return Snap("StreetResult");
                if(!Expect(Data.PaidFinishes==finishes+(pays?1:0) && Data.Wallet>=purse && (pays?Data.Wallet>purse:Data.Wallet==purse),"pay from the street")) yield break;
                LeaveResult();
                yield return new WaitForSeconds(.9f);
                float off=Vector3.Distance(player.Centre,stood),turn=Vector3.Angle(player.transform.forward,facing);
                Debug.Log($"MIDNIGHT PLACES return={run} off={off:F2} turn={turn:F1} traffic={traffic.Flow.Count} wallet={Data.Wallet}");
                if(!Expect(stage==Stage.Roam && !street && off<1 && turn<4 && traffic.Open && !streets.Event.activeSelf,"back on the street "+run)) yield break;
                if(!Expect(near==start && Offering,"offer after the return "+run)) yield break;
                if(run==0) yield return Snap("BackOnTheStreet");
            }
            if(!Expect(traffic.Knocks==bumps,"traffic hit the waiting car")) yield break;
            // A restart keeps the way back. The garage drops it.
            OfferControls(false,false,false,true);
            Grid(selected,quick);
            if(!Expect(street,"restart forgot the street")) yield break;
            Garage();
            if(!Expect(!street && stage==Stage.Garage,"garage after a street race")) yield break;
            Choose(3);Grid(0,true);
            Expect(!street,"race from the board returns to the street");
        }

        // The card must come up at every start, whichever way the car faces.
        IEnumerator EveryStart()
        {
            Garage();Choose(4);
            crowded=3;
            int races=0,count=0;
            foreach(var place in CityPlaces.All)
            {
                if(place.Kind!=PlaceKind.Start) continue;
                count++;races+=place.Events.Length;
                var side=Vector3.Cross(Vector3.up,place.Face);
                float half=MarketRoad.Width(place.Road,place.Along);
                for(int k=0;k<2;k++)
                {
                    var spot=place.At-place.Face*(CityPlaces.Grid+(k==0?0:5))+side*(k==0?-3.1f:half*.6f);
                    Free();
                    Place(player,spot,k==0?place.Face:-place.Face);
                    yield return new WaitForSeconds(1.1f);
                    if(!Expect(near==place && Offering && player.ContactCount==4 && Mathf.Abs(player.Centre.y-spot.y)<1.2f,
                        $"start {place.Id} side {k} near={near?.Id} stopped={stopped:F1} wheels={player.ContactCount}")) yield break;
                }
                if(place.Id=="start-GD" || place.Id=="start-25" || place.Id=="start-68" || place.Id=="start-DA" || place.Id=="start-HE")
                {
                    Place(player,place.At-place.Face*34-side*3.1f,place.Face);
                    yaw=Quaternion.LookRotation(place.Face).eulerAngles.y;
                    streets.Weather.Cut();
                    yield return new WaitForSeconds(1.2f);
                    yield return Snap("Line"+place.Id.Substring(6));
                }
            }
            crowded=1;
            Debug.Log($"MIDNIGHT PLACES starts={count} races={races}");
            Expect(races==routes.Length,"races without a start line");
        }

        IEnumerator EveryStop()
        {
            Garage();Choose(4);
            foreach(var place in CityPlaces.All)
            {
                if(place.Kind==PlaceKind.Start) continue;
                Free();
                bool meet=place.Kind==PlaceKind.Meet;
                // Look at it from the street first, then drive in.
                float run=CrossingLayout.Behind(place)?22:46;
                Place(player,place.At+place.Face*run,-place.Face);
                yaw=Quaternion.LookRotation(-place.Face).eulerAngles.y;
                streets.Weather.Cut();
                yield return new WaitForSeconds(1.1f);
                if(!Expect(Known(place),"did not find "+place.Id)) yield break;
                yield return Snap("Seen"+place.Id);
                yield return RollTo(place.At+place.Face*run,place.At+(meet?place.Face*1.5f:Vector3.zero),8);
                yield return new WaitForSeconds(.9f);
                float off=Vector3.Distance(Vector3.ProjectOnPlane(player.Centre,Vector3.up),Vector3.ProjectOnPlane(place.At,Vector3.up));
                if(meet)
                {
                    if(!Expect(near==place && Offering && streets.Parked==CityPlaces.Spaces-1,$"no offer at {place.Id} off={off:F1} parked={streets.Parked}")) yield break;
                    yield return Snap("Meet"+place.Id);
                    study=true;
                    studyEye=place.At+place.Face*13+Vector3.Cross(Vector3.up,place.Face)*9+Vector3.up*2.1f;
                    studyTarget=place.At+Vector3.up*1.3f-place.Face*1.5f;
                    yield return null;yield return null;
                    yield return Snap("Crew"+place.Id);
                    study=false;
                    // The find is written once the car has stood for a moment.
                    for(float end=Time.time+3;Time.time<end && Data.Best(place.Record)==0;) yield return null;
                    if(!Expect(Data.Best(place.Record)>0,"find was not saved at "+place.Id)) yield break;
                    continue;
                }
                if(!Expect(shop==place && stage==Stage.Workshop && !traffic.Open,$"did not enter {place.Id} off={off:F1} stage={stage}")) yield break;
                yield return new WaitForSeconds(1);
                for(int i=0;i<place.Slots.Length;i++)
                {
                    if(!Expect(Mathf.Min(slot,GarageBook.Aero)==place.Slots[i],"shelf of "+place.Id)) yield break;
                    Browse(0,1);
                    yield return new WaitForSeconds(1);
                    yield return Snap("Shop"+place.Id+i);
                    if(place.Id=="paint" && i==0)
                    {
                        ConfirmShop();
                        if(!Expect(GarageBook.Level(Data.Build(Data.Active),GarageBook.Paint)==1,"paint was not fitted")) yield break;
                    }
                    Browse(1,0);
                }
                if(!Expect(Back() && shop==null && stage==Stage.Roam,"way out of "+place.Id)) yield break;
                yield return new WaitForSeconds(1.2f);
                float away=Vector3.Distance(player.Centre,place.At);
                if(!Expect(stage==Stage.Roam && away>12 && away<22 && traffic.Open && player.ContactCount==4,"outside "+place.Id+" "+away)) yield break;
                if(place.Id=="paint") yield return Snap("Outside"+place.Id);
                // Straight back in, then out with the garage key.
            }
            Debug.Log($"MIDNIGHT PLACES found={Found()} of {Listed(2).Count}");
            if(!Expect(Found()==Listed(2).Count && GarageBook.Level(Data.Build(Data.Active),GarageBook.Paint)==1,"finds or paint are missing")) yield break;
            Keep();
            var again=new LocalGarage(System.IO.Path.Combine(Evidence,"JourneyProfile","PlayerData","garage.pm")).Data;
            foreach(var place in CityPlaces.All)
                if(place.Kind!=PlaceKind.Start && !Expect(again.Best(place.Record)==1,"the save lost "+place.Id)) yield break;
        }

        // The lists of the map, a route to each kind of place and the arrows on the road.
        IEnumerator FollowTheSigns()
        {
            Garage();Choose(4);
            yield return new WaitForSeconds(.4f);
            OpenChart();
            SetLayer(1);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Snap("MapRaces");
            SetLayer(2);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Snap("MapPlaces");
            BackFromChart();
            foreach(var (id,road,part) in new[]{("tyres","HI",.7f),("ridge","PC",.8f),("start-CB","BC",.45f),("start-CB","PC",.85f),("motors","LX",.8f),("moon","68",.8f)})
            {
                var place=CityPlaces.All.Find(p=>p.Id==id);
                destination=place.Goal;
                Join(road,part,out _);
                Navigation(true);
                yield return new WaitForSeconds(.6f);
                Debug.Log($"MIDNIGHT PLACES way={id} from={road} path={trip.Path} metres={trip.Metres:F0} cue={trip.Cue} arrows={streets.Leading}");
                if(!Expect(!trip.Arrived && trip.Metres>20 && trip.Path[trip.Path.Length-1]==(place.Road==null?place.Node:trip.Path[trip.Path.Length-1]),"route to "+id)) yield break;
                char ahead=trip.Path.Length>1?trip.Path[1]:trip.Path[0];
                // Drive to the edge of the junction and look at the arrows.
                var line=CityRoads.Between(trip.Path[0],ahead);
                Vector3 a=line.From(ahead,122),b=line.From(ahead,114),f=(b-a).normalized;
                Free();
                Place(player,a-Vector3.Cross(Vector3.up,f)*3.2f,f);
                yaw=Quaternion.LookRotation(f).eulerAngles.y;
                streets.Weather.Cut();
                yield return new WaitForSeconds(1);
                yield return Snap("Way"+id+road);
                // The same arrows from above.
                study=true;
                studyTarget=CityRoads.Node(ahead);
                studyEye=studyTarget-f*70+Vector3.up*150;
                yield return null;yield return null;
                yield return Snap("Above"+id+road);
                study=false;
                var goal=place.At-(place.Road!=null?place.Face*CityPlaces.Grid:Vector3.zero)+(place.Kind==PlaceKind.Shop?place.Face*9:Vector3.zero);
                Place(player,goal,place.Kind==PlaceKind.Start?place.Face:-place.Face);
                Navigation(true);
                yield return new WaitForSeconds(.5f);
                if(!Expect(trip.Arrived,$"not arrived at {id}: {trip.Metres:F0} {trip.Path}")) yield break;
            }
            destination='G';
        }

        // The cost of six parked cars, with traffic, on both presets.
        IEnumerator MeetPace()
        {
            int sync=QualitySettings.vSyncCount;
            foreach(bool high in new[]{true,false})
            {
                Preferences.high=high;
                Preferences.Apply(streets,lens);
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=-1;
                foreach(string id in new[]{"pier","ridge","crown","pass","flight","gate","moon","tyres","paint","motors","brakes","aero"})
                {
                    var place=CityPlaces.All.Find(p=>p.Id==id);
                    Garage();Choose(4);
                    Place(player,place.At+place.Face*(CrossingLayout.Behind(place)?21:34),-place.Face);
                    yaw=Quaternion.LookRotation(-place.Face).eulerAngles.y;
                    streets.Weather.Cut();
                    yield return new WaitForSeconds(1.5f);
                    yield return Meter((high?"High":"Low")+" place "+id);
                }
            }
            QualitySettings.vSyncCount=sync;
            Preferences.high=true;
            Preferences.Apply(streets,lens);
        }
    }
}
#endif
