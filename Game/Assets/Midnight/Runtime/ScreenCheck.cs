#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Midnight
{
    // Photographs every interface screen in one short run, with the car at rest and at speed.
    public sealed partial class QuayRace
    {
        IEnumerator CheckScreens()
        {
            void Set(int hud,bool contrast,bool shapes=true)
            {
                Preferences.hud=hud;
                Preferences.contrast=contrast;
                Preferences.shapes=shapes;
            }
            IEnumerator Show(string name)
            {
                yield return new WaitForSecondsRealtime(.34f);
                yield return Snap(name);
                Debug.Log($"MIDNIGHT SCREEN {name} marks={Sign.Marks} lettering={lettering}");
                // A count of marks says they were asked for. Only the picture shows that they arrived.
                if(lettering<Screen.width/8) Fail("No interface on "+name);
            }
            streets.Detail(true);
            yield return Show("Garage");
            focus=3;
            yield return Show("GarageRow");
            Garage();
            Choose(2);
            for(int i=0;i<GarageBook.Kinds;i++)
            {
                if(i!=0 && i!=2) Browse(0,1);
                if(slot==GarageBook.Aero || slot==GarageBook.Rims) Browse(0,1);
                yield return Show("Part"+i);
                if(i==4) { gamepad=true;yield return Show("PartPad");gamepad=false; }
                Browse(1,0);
            }
            Garage();
            Choose(1);
            Browse(1,0);
            yield return Show("Cars");
            Garage();
            Choose(0);
            yield return Show("Career");
            gamepad=true;
            yield return Show("CareerPad");
            gamepad=false;
            selected=5;
            yield return Show("CareerLocked");
            Garage();
            Choose(3);
            selected=26;
            yield return Show("QuickRace");
            Filter(-1);
            yield return Show("SpecialRules");
            Filter(-1);
            yield return Show("OuterRoads");
            Garage();
            Choose(4);
            yield return new WaitForSecondsRealtime(.8f);
            destination='E';
            Navigation(true);
            yield return Show("FreeDrive");
            player.Configure(streets.Kit,Data.Active,GarageBook.With(Data.Build(Data.Active),GarageBook.Boost,2));
            gamepad=true;
            yield return Show("BoostPad");
            gamepad=false;
            RestoreCar();
            OpenChart();
            Pick('Z');
            yield return Show("CityMap");
            ConfirmPoint();
            OpenChart();
            SetLayer(1);
            yield return Show("CityRaces");
            SetLayer(2);
            yield return Show("CityPlaces");
            SetLayer(3);
            yield return Show("CityRivals");
            BackFromChart();
            foreach(var id in new[]{"start-GD","pass","tyres"})
            {
                var place=CityPlaces.All.Find(p=>p.Id==id);
                Free();
                Place(player,id=="start-GD"?place.At-place.Face*CityPlaces.Grid:place.At,id=="pass"?-place.Face:place.Face);
                yaw=player.transform.eulerAngles.y;
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Show("Street"+place.Kind);
                if(shop!=null) LeaveShop();
            }
            destination=CityPlaces.All.Find(p=>p.Id=="pass").Goal;
            Navigation(true);
            yield return Show("GuideToMeet");
            destination='E';
            Halt(true);
            yield return Show("PauseFree");
            using(var probe=new MenuProbe(ReadControls))
            {
                float savedHour=Preferences.cycleHour;
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Enter);
                if(!Expect(conditions!=null && paused,"free drive clock")) yield break;
                conditions.SetMinute(17*60+16);
                yield return probe.Tap(GamepadButton.DpadDown);
                yield return probe.Tap(GamepadButton.DpadRight);
                yield return probe.Tap(GamepadButton.DpadDown);
                yield return probe.Tap(GamepadButton.DpadLeft);
                yield return Show("DriveClockPad");
                if(!Expect(conditions.DisplayMinute==1037 && streets.Weather.Current==Sky.Dry &&
                    Preferences.timeOfDay==0 && Preferences.weather==2,"pending manual time and weather")) yield break;
                yield return probe.Tap(GamepadButton.South);
                if(!Expect(conditions==null && paused && Preferences.manualMinute==1037 &&
                    Preferences.timeOfDay==NightOptions.Manual && Preferences.weather==1,"apply from free drive")) yield break;
                yield return probe.KeyTap(Key.Enter);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.RightArrow);
                yield return probe.KeyTap(Key.RightArrow);
                yield return Show("DriveRain");
                if(!Expect(streets.Weather.Current==Sky.Rain && Back() && paused && conditions==null &&
                    streets.Weather.Current==Sky.Dry && Preferences.weather==1,"restore after cancel")) yield break;
                if(!Expect(Time.timeScale==0 && Preferences.cycleHour==savedHour,"clock stopped during preview")) yield break;
            }
            Halt(false);
            foreach(int race in new[]{0,2,17})
            {
                Garage();
                Choose(3);
                Grid(race,true);
                yield return new WaitForSecondsRealtime(1.3f);
                if(race==0) yield return Show("Lights");
                Time.timeScale=8;
                float turn=route.Turns.Count>0?route.Turns[0]:300;
                yield return new WaitUntil(()=>ended || human.Distance>turn-150);
                Time.timeScale=1;
                yield return Show("Race"+route.Spec.id);
                yield return new WaitUntil(()=>ended || human.Distance>turn-48);
                yield return Snap("RaceTurn"+route.Spec.id);
                if(ended) yield break;
                if(race==0)
                {
                    Set(0,true);
                    yield return Show("HudSmall");
                    Set(2,false,false);
                    yield return Show("HudLarge");
                    Set(1,false);
                    Halt(true);
                    yield return Show("Pause");
                    using(var probe=new MenuProbe(ReadControls))
                    {
                        if(!Expect(Preferences.timeOfDay==NightOptions.Manual && streets.Weather.Current==Sky.Dry,
                            "manual choice carries into race")) yield break;
                        for(int i=0;i<3;i++) yield return probe.KeyTap(Key.DownArrow);
                        yield return probe.KeyTap(Key.Enter);
                        yield return probe.KeyTap(Key.UpArrow);
                        yield return probe.KeyTap(Key.RightArrow);
                        yield return probe.KeyTap(Key.UpArrow);
                        yield return probe.KeyTap(Key.LeftArrow);
                        yield return Show("RaceAuto");
                        float previous=Preferences.cycleHour;
                        yield return probe.KeyTap(Key.Enter);
                        if(!Expect(paused && conditions==null && Preferences.timeOfDay==NightOptions.Cycle &&
                            Preferences.weather==0 && streets.Weather.Current==route.Spec.Weather &&
                            Preferences.cycleHour==previous,"resume both automatic modes")) yield break;
                        Halt(false);
                        yield return new WaitForSecondsRealtime(.15f);
                        if(!Expect(Preferences.cycleHour>previous,"cycle moving again")) yield break;
                    }
                }
                Time.timeScale=32;
                yield return new WaitUntil(()=>stage==Stage.Result || ended);
                Time.timeScale=1;
                if(ended) yield break;
                yield return Show("Result"+route.Spec.id);
            }
            ended=true;
            Debug.Log("MIDNIGHT SCREENS PASS");
            Farewell.Leave(0);
        }
    }
}
#endif
