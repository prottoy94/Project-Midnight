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
            Debug.Log($"MIDNIGHT SETTING {label} {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
            Physics.SyncTransforms();
            if(!Survey()) yield break;
            for(int i=0;i<routes.Length;i++)
            {
                Garage();
                Choose(3);
                Grid(i,true);
                Time.timeScale=32;
                if(i==0 || i==5 || i==9 || i==12 || i==15 || i==17 || i==20)
                {
                    yield return new WaitUntil(()=>ended || clock>(i==5?38:12));
                    if(ended) yield break;
                    Time.timeScale=1;
                    for(int n=0;n<24;n++) yield return null;
                    yield return Snap(label+route.Spec.id);
                    var frame=new float[180];
                    for(int n=0;n<24;n++) yield return null;
                    for(int n=0;n<frame.Length;n++)
                    {
                        yield return null;
                        frame[n]=Time.unscaledDeltaTime*1000;
                    }
                    System.Array.Sort(frame);
                    Debug.Log($"MIDNIGHT RENDER {label} {route.Spec.id} ms p50={frame[89]:F2} p95={frame[170]:F2} p99={frame[178]:F2} max={frame[179]:F2}");
                    Time.timeScale=32;
                }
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
            Application.Quit(0);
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
            if(!Expect(quick && selected==12 && visible.Count==routes.Length-12,"outer roads filter")) yield break;
            yield return Snap("OuterRaces");
            selected=17;
            yield return Snap("CoastAtlas");
            Garage(); Choose(3); Grid(0,true);
            yield return new WaitForSecondsRealtime(.55f);
            yield return Snap("Start");
            Garage();
            foreach(string id in new[]{"DE","AB","EF","GH","DF","GI","DG","GL","JK","NO","ZO","ST","TU","XW","VY"})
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
            ended=true;
            Debug.Log("MIDNIGHT LOOK PASS");
            Application.Quit(0);
        }
    }
}
#endif
