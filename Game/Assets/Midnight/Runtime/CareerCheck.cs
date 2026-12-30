#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Midnight
{
    // Drives the ordinary car, checkpoints, payout and garage API using an isolated profile.
    public sealed partial class QuayRace
    {
        static bool Flag(string name) => Array.IndexOf(Environment.GetCommandLineArgs(),name) >= 0;
        static readonly bool ReloadCheck=Flag("-midnightReload");
        public static readonly bool Journey=Flag("-midnightJourney") || Flag("-midnightFleet") || Flag("-midnightLook") || Flag("-midnightOutlook") || Flag("-midnightWeather") || Flag("-midnightFirst") || Flag("-midnightSpeed") || Flag("-midnightTraffic") || Flag("-midnightPlaces") || Flag("-midnightRivals") || Flag("-midnightCosts") || Flag("-midnightFetch") || Flag("-midnightTrace") || Flag("-midnightGlance") || Flag("-midnightTour") || Flag("-midnightScreens") || Flag("-midnightLow") || Flag("-midnightHigh") || ReloadCheck;
        string Evidence => Path.GetDirectoryName(Application.consoleLogPath);
        bool picture;
        bool captureRace;
        int progressTick;

        int lettering;
        IEnumerator Snap(string name)
        {
            picture=true;
            yield return new WaitForEndOfFrame();
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            image.Apply();
            if(Flag("-midnightScreens"))
            {
                // Bright pixels beside enamel blue. The streets have neither together.
                lettering=0;
                var pixels=image.GetPixels32();
                for(int i=2;i<pixels.Length;i++)
                    if(pixels[i].r>200 && pixels[i].g>200 && pixels[i-2].b>pixels[i-2].r+28 && pixels[i-2].r<70) lettering++;
            }
            File.WriteAllBytes(Path.Combine(Evidence,name+".png"),ImageConversion.EncodeToPNG(image));
            Destroy(image);
            picture=false;
        }

        bool Expect(bool ok,string message)
        {
            if(!ok) Fail(message);
            return ok;
        }

        static ulong Everything
        {
            get
            {
                ulong bits=0;
                foreach(int slot in new[]{GarageBook.Tyres,GarageBook.Brakes,GarageBook.Engine,GarageBook.Springs,GarageBook.Boost,
                    GarageBook.Weight,GarageBook.Front,GarageBook.Sides,GarageBook.Aero}) bits=GarageBook.With(bits,slot,2);
                return bits;
            }
        }

        // Development player only. The straight runs well outside the playable road network.
        IEnumerator CheckFleet()
        {
            var origin=new Vector3(-2000,0,-2400);
            streets.Kit.Part(null,"Fleet test pad",origin+new Vector3(0,-.25f,4300),
                new Vector3(200,.5f,8800),"232E48",true);
            difficulty=0;
            Time.timeScale=24;
            var tick=new WaitForFixedUpdate();
            // Every car as it leaves the works, then the lightest, the heaviest and the fastest with all they can wear.
            for(int run=0;run<Catalog.cars.Length+3;run++)
            {
                bool full=run>=Catalog.cars.Length;
                int model=full?run-Catalog.cars.Length+3:run;
                ulong bits=full?Everything:0;
                Free();
                player.Configure(streets.Kit,model,bits);
                Place(player,origin,Vector3.forward);
                for(int i=0;i<60;i++) yield return tick;
                int ticks=0;
                input=new DriverCommand(0,1,0);
                while(player.ForwardSpeed*3.6f<100 && ticks<1500)
                { ticks++;yield return tick; }
                if(!Expect(ticks<1500,"acceleration "+model)) yield break;
                float start=player.Centre.z;
                int stop=0;
                input=new DriverCommand(0,0,1);
                while(player.Speed>.14f && stop<1200)
                { stop++;yield return tick; }
                float braking=player.Centre.z-start;
                if(!Expect(stop<1200 && braking>0 && braking<160,"brakes "+model)) yield break;
                Place(player,origin,Vector3.forward);
                input=default;
                for(int i=0;i<60;i++) yield return tick;
                float peak=0;
                input=new DriverCommand(0,1,0);
                for(int i=0;i<7200;i++)
                {
                    yield return tick;
                    peak=Mathf.Max(peak,player.ForwardSpeed*3.6f);
                }
                if(!Expect(player.ContactCount==4 && peak>130 && peak<235 &&
                    Mathf.Abs(player.Centre.x-origin.x)<90,"straight run "+model)) yield break;
                Debug.Log($"MIDNIGHT FLEET car={Catalog.cars[model].id}{(full?" full":"")} to100={ticks*Time.fixedDeltaTime:F2}s stop={braking:F2}m peak120s={peak:F1}kmh");
                // Start behind all three rivals and pass them through the ordinary AI and gates.
                Grid(1,true);
                player.Configure(streets.Kit,model,bits);
                previous=route.At(-23,-2.8f);
                Place(player,previous,route.Forward(-23));
                yield return new WaitUntil(()=>stage==Stage.Result || ended);
                if(ended) yield break;
                if(!Expect(human.Recoveries==0 && place==1 && Data.Wallet==0 && Data.PaidFinishes==0,
                    "passing test "+model+" place "+place)) yield break;
                Debug.Log($"MIDNIGHT PASSING car={Catalog.cars[model].id}{(full?" full":"")} place={place} time={human.Finish:F2}");
            }
            Time.timeScale=1;
            ended=true;
            Debug.Log("MIDNIGHT FLEET PASS");
            Farewell.Leave(0);
        }

        IEnumerator CheckCareer()
        {
            // Picture checks keep the streets wet and the rain away, so that they compare with older ones.
            // A race check with -midnightHeavy runs every route in the heaviest rain.
            bool fixedLook=Array.Exists(new[]{"Look","Screens","Glance","Tour","Outlook","Speed","Traffic","Places"},n=>Flag("-midnight"+n));
            Preferences.weather=fixedLook?1+(int)Sky.Wet:Flag("-midnightHeavy")?1+(int)Sky.Heavy:0;
            streets.Weather.Cut();
            yield return new WaitForSecondsRealtime(1);
            if(Flag("-midnightLow") || Flag("-midnightHigh"))
            { yield return DrivePreset(Flag("-midnightHigh")); yield break; }
            if(Flag("-midnightLook")) { yield return CheckLook();yield break; }
            if(Flag("-midnightScreens")) { yield return CheckScreens();yield break; }
            if(Flag("-midnightGlance")) { yield return CheckGlance();yield break; }
            if(Flag("-midnightTour")) { yield return CheckTour();yield break; }
            if(Flag("-midnightOutlook")) { yield return CheckOutlook();yield break; }
            if(Flag("-midnightWeather")) { yield return CheckWeather();yield break; }
            if(Flag("-midnightFirst")) { yield return CheckFirst();yield break; }
            if(Flag("-midnightSpeed")) { yield return CheckSpeed();yield break; }
            if(Flag("-midnightTraffic")) { yield return CheckTraffic();yield break; }
            if(Flag("-midnightPlaces")) { yield return CheckPlaces();yield break; }
            if(Flag("-midnightRivals")) { yield return CheckRivals();yield break; }
            if(Flag("-midnightCosts")) { yield return CheckCosts();yield break; }
            if(Flag("-midnightFetch")) { yield return CheckFetch();yield break; }
            if(Flag("-midnightTrace")) { yield return TraceSurfaces();yield break; }
            if(Flag("-midnightFleet")) { yield return CheckFleet();yield break; }
            if(ReloadCheck)
            {
                if(!Expect(Data.PaidFinishes==13 && Data.Champion && Data.Active==2 && Data.Owns(1) &&
                    Data.Has(1,GarageBook.Aero,1) && Data.SprintMs>0 && Data.CircuitMs>0 &&
                    Data.Paint==1 && Data.Tyres && Data.Volume==3,"relaunch lost data")) yield break;
                // Simulate a torn write in a separate directory, leaving the journey save intact.
                string probe=Path.Combine(Evidence,"RecoveryProbe","garage.pm");
                var fresh=new LocalGarage(probe);
                if(!Expect(fresh.Commit(Data) && fresh.Commit(Data.Fit(GarageBook.Paint,2)),"backup creation")) yield break;
                File.WriteAllText(probe,"partial write");
                var recovered=new LocalGarage(probe);
                if(!Expect(recovered.Notice=="Recovered backup" && recovered.Data.Encode()==Data.Encode() &&
                    recovered.Commit(Data.ChangeVolume()) && new LocalGarage(probe).Data.Encode()==Data.ChangeVolume().Encode(),
                    "backup restore or subsequent write")) yield break;
                Debug.Log("MIDNIGHT RESTORE PASS");
                Debug.Log("MIDNIGHT RELOAD PASS");
                ended=true;
                Farewell.Leave(0);
                yield break;
            }
            if(!Expect(Data.PaidFinishes==0 && !Data.FerryOpen && Data.Wallet==0,"not a fresh profile")) yield break;
            yield return Snap("Garage");
            Choose(0);
            selected=5;
            yield return Snap("Atlas");
            Garage();
            Grid(1,false);
            if(!Expect(stage==Stage.Garage,"premature unlock")) yield break;
            Choose(1); Browse(1,0); ConfirmShop();
            if(!Expect(Data.Active==0 && player.Model==1 && Price>Data.Wallet,"unaffordable preview")) yield break;
            yield return Snap("Collection");
            Garage();
            if(!Expect(player.Model==0,"preview did not revert")) yield break;
            for(int i=0;i<5;i++)
            {
                Grid(0,false);
                yield return new WaitForFixedUpdate();
                Free();
                if(!Expect(!streets.Event.activeSelf && Array.TrueForAll(bots,b=>!b.Car.gameObject.activeSelf)
                    && Data.Wallet==0,"retry cleanup")) yield break;
            }
            difficulty=0;
            for(int run=0;run<12;run++)
            {
                captureRace=false;
                Choose(0);
                if(!Expect(Data.Lock(run)=="" && Data.Active==0 && Data.Build(0)==0,"stock campaign "+run)) yield break;
                selected=run;
                if(run==3) yield return Snap("Crew");
                Grid(selected,quick);
                if(run<2)
                {
                    yield return new WaitUntil(()=>captureRace && !picture || ended);
                    if(ended) yield break;
                    // Collect at normal simulation speed, outside screenshot capture and loading.
                    for(int i=0;i<15;i++) yield return null;
                    var ms=new float[360];
                    for(int i=0;i<ms.Length;i++)
                    {
                        yield return null;
                        ms[i]=Time.unscaledDeltaTime*1000f;
                    }
                    Array.Sort(ms);
                    Debug.Log($"MIDNIGHT RACE {run+1} {Screen.width}x{Screen.height} frames=360 ms p50={ms[179]:F2} p95={ms[341]:F2} p99={ms[356]:F2}");
                }
                Time.timeScale=32;
                yield return new WaitUntil(()=>stage==Stage.Result || ended);
                if(ended) yield break;
                Time.timeScale=1;
                if(!Expect(paid && Data.PaidFinishes==run+1 && human.Recoveries==0 &&
                    human.Passed==route.Gates*route.Spec.laps,"invalid race result")) yield break;
                int wallet=Data.Wallet;
                Pay();
                if(!Expect(wallet==Data.Wallet,"repeated payout")) yield break;
                Debug.Log($"MIDNIGHT JOURNEY race={run+1} time={human.Finish:F2} rank={place} wallet={wallet} gates={human.Passed}");
                if(run==0 || run==11) yield return Snap("Result"+run);
                Garage();
            }
            if(!Expect(!picture && Data.PaidFinishes==12 && Data.Champion && player.Model==0,
                "stock career incomplete")) yield break;
            yield return Snap("Champion");
            int beforeReplay=Data.Wallet;
            Choose(0);
            Grid(0,quick);
            Time.timeScale=32;
            yield return new WaitUntil(()=>stage==Stage.Result || ended);
            if(ended) yield break;
            Time.timeScale=1;
            if(!Expect(paid && bonus==0 && Data.Champion && Data.Wallet==beforeReplay+book.prizes[place-1],
                "career replay")) yield break;
            Debug.Log($"MIDNIGHT REPLAY PASS earned={earned} wallet={Data.Wallet}");
            Garage();
            Choose(5);
            for(int model=1;model<=2;model++)
            {
                Choose(1); Browse(1,0); ConfirmShop();
                if(!Expect(Data.Owns(model) && Data.Active==model,"new car")) yield break;
                Garage(); Choose(2);
                // The tall wing waits for the splitter. The car's own kit fits at once.
                PickSlot(GarageBook.Aero); Browse(0,-1); ConfirmShop();
                if(!Expect(option==2 && Snag!="" && !Data.Has(model,GarageBook.Aero,2),"a wing without its splitter")) yield break;
                Browse(0,-1); ConfirmShop();
                if(!Expect(Data.Has(model,GarageBook.Aero,1),"aero")) yield break;
                if(model==2)
                {
                    foreach(int k in new[]{5,6,7,4,0})
                    {
                        PickSlot(k); Browse(0,1);
                        if(k==0) { yield return new WaitForSecondsRealtime(.5f); yield return Snap("Workshop"); }
                        ConfirmShop();
                    }
                }
                yield return new WaitForSecondsRealtime(.5f);
                yield return Snap("Fitted"+model);
                Garage();
                int cash=Data.Wallet;
                Choose(3); Grid(5,quick);
                Time.timeScale=32;
                yield return new WaitUntil(()=>stage==Stage.Result || ended);
                if(ended) yield break;
                Time.timeScale=1;
                if(!Expect(paid && Data.PaidFinishes==13 && cash==Data.Wallet && player.Model==model &&
                    human.Recoveries==0,"postgame quick race")) yield break;
                Debug.Log($"MIDNIGHT COLLECTION model={model} time={human.Finish:F2} wallet={cash}");
                Garage();
            }
            Choose(1); Browse(-1,0); ConfirmShop(); Browse(1,0); ConfirmShop(); Garage();
            if(!Expect(Data.Active==2 && Data.Paint==1 && Data.Tyres && player.BoostCapacity>0 &&
                Data.Has(1,GarageBook.Aero,1),"car swap")) yield break;
            Choose(4);
            input=new DriverCommand(0,1,0,false,true);
            yield return new WaitForSeconds(1.2f);
            if(!Expect(player.BoostLeft<player.BoostCapacity,"boost consumption")) yield break;
            float left=player.BoostLeft;
            input=default;
            yield return new WaitForSeconds(.3f);
            if(!Expect(player.BoostLeft>left,"recharge")) yield break;
            foreach(var id in new[]{"DF","GI"})
            {
                // Deliberately recover in free drive directly above E and below H.
                Free();
                Street link=CityRoads.Between(id[0],id[1]);
                var pos=CityRoads.Node(id=="DF"?'E':'H')+Vector3.up*(id=="DF"?16:-16);
                float at=link.Line.Nearest(pos,out _);
                Place(player,link.Line.Lane(at,3),link.Line.Forward(at));
                reset=true;
                yield return new WaitForFixedUpdate();
                yield return new WaitForSecondsRealtime(.7f);
                if(!Expect(Mathf.Abs(player.Centre.y-pos.y)<1 && player.ContactCount==4 &&
                    CityRoads.Closest(player.Centre,out _)==link,"free drive recovery "+id)) yield break;
                yield return Snap(id=="DF"?"Flyover":"Tunnel");
            }
            Debug.Log("MIDNIGHT DECK RECOVERY PASS");
            Debug.Log("MIDNIGHT JOURNEY PASS");
            ended=true;
            Farewell.Leave(0);
        }

        void AutoDrive()
        {
            if(++progressTick % 600 == 0)
                Debug.Log($"JOURNEY progress={human.Distance:F0} time={clock:F1} speed={player.ForwardSpeed:F1} position={player.Centre}");
            if(!quick && selected<2 && !captureRace && human.Distance>35)
            {
                captureRace=true;
                StartCoroutine(Snap(selected==1?"LastFerry":"QuayLights"));
            }
        }
    }
}
#else
namespace Midnight
{
    public sealed partial class QuayRace
    {
        public static readonly bool Journey=false;
        void AutoDrive() {}
    }
}
#endif
