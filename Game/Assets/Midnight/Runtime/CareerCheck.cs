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
        public static readonly bool Journey=Flag("-midnightJourney") || ReloadCheck;
        string Evidence => Path.GetDirectoryName(Application.consoleLogPath);
        bool picture;
        bool captureRace;
        int progressTick;

        IEnumerator Snap(string name)
        {
            picture=true;
            yield return new WaitForEndOfFrame();
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Evidence,name+".png"),ImageConversion.EncodeToPNG(image));
            Destroy(image);
            picture=false;
        }

        bool Expect(bool ok,string message)
        {
            if(!ok) Fail(message);
            return ok;
        }

        IEnumerator CheckCareer()
        {
            yield return new WaitForSecondsRealtime(1);
            if(ReloadCheck)
            {
                if(!Expect(Data.PaidFinishes==2 && Data.SprintMs>0 && Data.CircuitMs>0 &&
                    Data.Paint==1 && Data.Tyres && Data.Volume==3,"relaunch lost data")) yield break;
                // Simulate a torn write in a separate directory, leaving the journey save intact.
                string probe=Path.Combine(Evidence,"RecoveryProbe","garage.pm");
                var fresh=new LocalGarage(probe);
                if(!Expect(fresh.Commit(Data) && fresh.Commit(Data.Change(true)),"backup creation")) yield break;
                File.WriteAllText(probe,"partial write");
                var recovered=new LocalGarage(probe);
                if(!Expect(recovered.Notice=="Recovered backup" && recovered.Data.Encode()==Data.Encode() &&
                    recovered.Commit(Data.Change(false)) && new LocalGarage(probe).Data.Encode()==Data.Change(false).Encode(),
                    "backup restore or subsequent write")) yield break;
                Debug.Log("MIDNIGHT RESTORE PASS");
                Debug.Log("MIDNIGHT RELOAD PASS");
                ended=true;
                Application.Quit(0);
                yield break;
            }
            if(!Expect(Data.PaidFinishes==0 && !Data.FerryOpen && Data.Wallet==0,"not a fresh profile")) yield break;
            yield return Snap("Garage");
            Choose(1);
            if(!Expect(stage==Stage.Garage,"premature unlock")) yield break;
            for(int i=0;i<5;i++)
            {
                Grid(false);
                yield return new WaitForFixedUpdate();
                Free();
                if(!Expect(!streets.Event.activeSelf && Array.TrueForAll(bots,b=>!b.Car.gameObject.activeSelf)
                    && Data.Wallet==0,"retry cleanup")) yield break;
            }
            for(int run=0;run<2;run++)
            {
                captureRace=false;
                Choose(run);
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
                Time.timeScale=10;
                yield return new WaitUntil(()=>stage==Stage.Result || ended);
                if(ended) yield break;
                Time.timeScale=1;
                if(!Expect(paid && Data.PaidFinishes==run+1 && human.Recoveries==0 &&
                    human.Passed*QuayRoute.Step==human.Total,"invalid race result")) yield break;
                int wallet=Data.Wallet;
                Pay();
                if(!Expect(wallet==Data.Wallet,"repeated payout")) yield break;
                Debug.Log($"MIDNIGHT JOURNEY race={run+1} time={human.Finish:F2} rank={place} wallet={wallet} gates={human.Passed}");
                yield return Snap("Result"+run);
                Garage();
                if(run==0)
                {
                    Choose(2); Choose(3); Choose(4);
                    if(!Expect(Data.Tyres && Data.Paint==1 && Data.FerryOpen &&
                        Data.Wallet==wallet-GarageProfile.Price,"garage actions")) yield break;
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return Snap("Upgraded");
                }
            }
            Time.timeScale=1;
            if(!Expect(!picture && Data.PaidFinishes==2,"career incomplete")) yield break;
            Debug.Log("MIDNIGHT JOURNEY PASS");
            ended=true;
            Application.Quit(0);
        }

        void AutoDrive()
        {
            if(++progressTick % 600 == 0)
                Debug.Log($"JOURNEY progress={human.Distance:F0} time={clock:F1} speed={player.ForwardSpeed:F1} position={player.Centre}");
            if(human.Missed || clock>300 || player.Centre.y < -2)
            {
                Fail($"driver missed gate {human.Next} at {human.Distance} time={clock:F1}");
                return;
            }
            input=QuayRoute.Pursuit(Pose(player),human.Distance,player.ForwardSpeed,-2f,sprint,43);
            if(!captureRace && human.Distance>35)
            {
                captureRace=true;
                StartCoroutine(Snap(sprint?"LastFerry":"QuayLights"));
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
