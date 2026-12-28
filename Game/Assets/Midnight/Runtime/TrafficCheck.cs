#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace Midnight
{
    // Drives through the traffic, blocks it, bumps into it and starts races out of it.
    // Player builds do not include it.
    public sealed partial class QuayRace
    {
        // A calm driver that follows the lanes as the traffic does.
        sealed class Pilot
        {
            readonly CityTraffic city;
            readonly TrainingCar car;
            TrafficWay way;
            TrafficMove move;
            bool crossing;
            float s;
            public float Metres;
            public Pilot(CityTraffic city,TrainingCar car,TrafficWay way,float m)
            { this.city=city;this.car=car;this.way=way;s=m;Pick(); }
            void Pick()
            {
                move=null;
                foreach(var x in way.Out)
                    if(x.Lane==1 && (move==null || Mathf.Abs(Mathf.DeltaAngle(x.Sweep,180))<Mathf.Abs(Mathf.DeltaAngle(move.Sweep,180)))) move=x;
                move??=way.Out[0];
            }
            Vector3 Ahead(float d,out float pace)
            {
                float x=s+d;
                if(!crossing)
                {
                    if(x<=way.Last) { pace=way.Speed(x);return way.At(x,way.Offset(1,x)); }
                    x-=way.Last;
                }
                if(x<=move.Length) { pace=move.Speed(x);return move.At(x); }
                x=Mathf.Min(move.To.First+x-move.Length,move.To.Last);
                pace=move.To.Speed(x);
                return move.To.At(x,move.To.Offset(1,x));
            }
            public DriverCommand Drive()
            {
                Vector3 p=car.Centre,f=car.transform.forward;
                var here=Ahead(0,out _);
                var tangent=(Ahead(1,out _)-here).normalized;
                float step=Mathf.Clamp(Vector3.Dot(p-here,tangent),0,3);
                s+=step;Metres+=step;
                if(!crossing && s>=way.Last) { s-=way.Last;crossing=true; }
                if(crossing && s>=move.Length) { way=move.To;s=way.First+s-move.Length;crossing=false;Pick(); }
                float v=car.ForwardSpeed;
                var to=Ahead(5+v*.42f,out _)-p;
                float turn=Vector3.SignedAngle(Vector3.ProjectOnPlane(f,Vector3.up),Vector3.ProjectOnPlane(to,Vector3.up),Vector3.up);
                float top=99;
                for(float d=0;d<60;d+=6) { Ahead(d,out float pace);top=Mathf.Min(top,Mathf.Sqrt(pace*pace+2*3*d)); }
                // Whoever is in front within the width of the car.
                foreach(var other in city.Flow.Drivers)
                {
                    if(!other.Active) continue;
                    var gap=other.Position-p;
                    float ahead=Vector3.Dot(gap,f);
                    if(ahead<0 || ahead>90) continue;
                    var spot=Ahead(ahead,out _);
                    if((new Vector2(other.Position.x-spot.x,other.Position.z-spot.z)).magnitude>2.3f+(other.Size.Front-2.3f)*.4f) continue;
                    float room=ahead-other.Size.Rear-5.5f,lead=Mathf.Max(0,Vector3.Dot(other.Velocity,f));
                    top=Mathf.Min(top,room<=0?0:Mathf.Sqrt(lead*lead+2*3.2f*room));
                }
                float wish=(top-v)*.5f;
                return new DriverCommand(Mathf.Clamp(turn/26,-1,1),Mathf.Clamp01(wish),v>.4f?Mathf.Clamp01(-wish*.8f):top<.5f?.12f:0,false,false);
            }
        }

        TrafficWay Way(string id)
        {
            foreach(var way in traffic.Roads.Ways) if(way.Start==id[0] && way.End==id[1]) return way;
            return null;
        }
        // Puts the car into the kerb lane, a part of the way along the street, with fresh traffic around it.
        TrafficWay Join(string id,float part,out float m,int lane=1)
        {
            var way=Way(id);
            if(way==null) { Fail("no road "+id);way=traffic.Roads.Ways[0]; }
            m=Mathf.Lerp(way.First,way.Last,part);
            Free();
            traffic.Close();
            Place(player,way.At(m,way.Offset(lane,m)),way.Forward(m));
            yaw=Quaternion.LookRotation(way.Forward(m)).eulerAngles.y;
            streets.Weather.Cut();
            return way;
        }
        static string Tell(TrafficDriver d)=>$"{d.Size.Name} {(d.Crossing?"crossing ":"")}{d.Way.Start}{d.Way.End} lane {d.Lane} at {(d.Crossing?d.S:d.M):0} left {d.Left:0.0} speed {d.Speed:0.0} dodge {d.Dodge:0.0} wait {d.Wait:0.0} {d.Position}";
        bool Apart(string when)
        {
            var all=traffic.Flow.Drivers;
            for(int i=0;i<all.Length;i++)
                for(int j=i+1;j<all.Length;j++)
                    if(all[i].Active && all[j].Active && !all[i].Knocked && !all[j].Knocked && TrafficFlow.Touch(all[i],all[j],0))
                    { Fail($"{when}: {Tell(all[i])} touches {Tell(all[j])}, knocks {traffic.Knocks}");return false; }
            return true;
        }

        IEnumerator CheckTraffic()
        {
            int sync=QualitySettings.vSyncCount;
            var said=System.Environment.GetCommandLineArgs();
            int listed=System.Array.IndexOf(said,"-midnightViews");
            string only=listed>=0 && listed+1<said.Length?said[listed+1]:"";
            bool Wanted(string part)=>only=="" || System.Text.RegularExpressions.Regex.IsMatch(part,only);
            Preferences.still=Preferences.steady=false;
            Random.InitState(4);
            if(Wanted("Kinds")) yield return ShowKinds();
            if(ended) yield break;
            if(Wanted("Streets")) yield return ShowStreets();
            if(ended) yield break;
            if(Wanted("Drive")) yield return DriveAlong(sync);
            if(ended) yield break;
            QualitySettings.vSyncCount=sync;
            Preferences.high=true;
            Preferences.Apply(streets,lens);
            if(Wanted("Block")) yield return BlockLane();
            if(ended) yield break;
            if(Wanted("Bump")) yield return BumpInto();
            if(ended) yield break;
            if(Wanted("Races")) yield return LeaveForRaces();
            if(ended) yield break;
            Time.timeScale=1;
            ended=true;
            Debug.Log("MIDNIGHT TRAFFIC PASS");
            Farewell.Leave(0);
        }

        // Every kind of vehicle from the front and from behind, while it drives.
        IEnumerator ShowKinds()
        {
            crowded=2;
            Preferences.high=true;
            Preferences.Apply(streets,lens);
            QualitySettings.vSyncCount=0;
            for(int kind=0;kind<8;kind++)
            {
                string place=kind<3?"EF":kind<5?"BE":kind==6?"HI":"DE";
                if(ended) yield break;
                var way=Join(place,.30f,out float m);
                yield return new WaitForSeconds(.2f);
                foreach(var d in traffic.Flow.Drivers) if((d.Position-player.Centre).magnitude<170) d.Active=false;
                var driver=traffic.Flow.Put(kind,kind*3+(kind==4?1:0),way,1,m+46);
                driver.Speed=way.Speed(m)*.7f;
                yield return new WaitForSeconds(.9f);
                var car=traffic.Cars[driver.Index];
                if(!Expect(car.Shown,"vehicle "+kind)) yield break;
                foreach(string side in new[]{"Front","Rear","Side"})
                {
                    study=true;
                    float size=driver.Size.Front+driver.Size.Rear;
                    var offset=side=="Front"?new Vector3(-2.1f-size*.16f,1.35f+size*.04f,size*.5f+3.6f):side=="Rear"?
                        new Vector3(1.9f+size*.16f,1.45f+size*.05f,-size*.5f-3.8f):new Vector3(3.2f+size*.55f,1.3f+size*.04f,.4f);
                    for(int i=0;i<26;i++)
                    {
                        studyTarget=car.Centre+Vector3.up*(driver.Size.Height*.40f-.35f);
                        studyEye=car.Centre+Quaternion.LookRotation(car.Forward)*offset;
                        yield return null;
                    }
                    yield return Snap("Kind"+kind+side);
                    study=false;
                }
            }
        }

        static readonly (string name,string way,float part,int sky)[] Busy={
            ("Neon","EF",.35f,1),("NeonBack","FE",.55f,1),("Quay","GD",.40f,1),("Market","AD",.80f,1),("Skyway","DF",.45f,1),
            ("Lantern","13",.30f,1),("Docks","HI",.40f,1),("Ridge","AB",.40f,1),("Rain","DE",.40f,3),("Mist","EB",.40f,4),("Dry","EF",.55f,0)};
        IEnumerator ShowStreets()
        {
            crowded=1;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            foreach(bool high in new[]{true,false})
            {
                Preferences.high=high;
                Preferences.Apply(streets,lens);
                foreach(var (name,road,part,sky) in Busy)
                {
                    if(!high && sky!=1) continue;
                    Preferences.weather=1+sky;
                    var way=Join(road,part,out float m);
                    var pilot=new Pilot(traffic,player,way,m);
                    for(float t=0;t<5;t+=Time.fixedDeltaTime) { input=pilot.Drive();yield return new WaitForFixedUpdate(); }
                    Time.timeScale=0;
                    yield return null;
                    string label=(high?"High":"Low")+name;
                    if(!Apart(label)) yield break;
                    yield return Meter(label);
                    int shown=0;
                    foreach(var car in traffic.Cars) if(car.Shown) shown++;
                    // The same picture without its traffic tells what the traffic costs.
                    if(name=="Neon" || name=="Rain" || name=="Quay")
                    {
                        foreach(var car in traffic.Cars) if(car.Shown) car.gameObject.SetActive(false);
                        traffic.Lights.Hide();quiet=true;
                        yield return Meter(label+"Empty");
                        quiet=false;
                        foreach(var car in traffic.Cars) if(car.Shown) car.gameObject.SetActive(true);
                    }
                    Debug.Log($"MIDNIGHT TRAFFIC {label} vehicles={shown} kmh={player.Speed*3.6f:F0}");
                    Time.timeScale=1;
                    input=default;
                }
            }
            Preferences.weather=1+(int)Sky.Wet;
        }

        // A long drive with the frame pacing of the game.
        IEnumerator DriveAlong(int sync)
        {
            foreach(bool high in new[]{true,false})
            {
                QualitySettings.vSyncCount=sync;
                crowded=1;
                Preferences.high=high;
                Preferences.Apply(streets,lens);
                string label=high?"High":"Low";
                var way=Join("EF",.1f,out float m);
                var pilot=new Pilot(traffic,player,way,m);
                int bumps=traffic.Knocks,swept=System.GC.CollectionCount(0);
                const int seconds=75;
                var frames=new System.Collections.Generic.List<float>(seconds*160);
                float end=Time.time+seconds,look=0,slow=0;
                IEnumerator Steer() { while(Time.time<end && !ended) { input=pilot.Drive();yield return new WaitForFixedUpdate(); } }
                for(int i=0;i<40;i++) yield return null;
                var hands=StartCoroutine(Steer());
                while(Time.time<end)
                {
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime*1000);
                    if(player.Speed<1) slow+=Time.deltaTime;
                    if(Time.time<look) continue;
                    look=Time.time+.25f;
                    if(!Apart(label+" drive")) yield break;
                }
                yield return hands;
                input=default;
                yield return Snap(label+"Drive");
                frames.Sort();
                int n=frames.Count;
                Debug.Log($"MIDNIGHT TRAFFIC {label} drive metres={pilot.Metres:F0} waited={slow:F1} bumps={traffic.Knocks-bumps} frames={n} p50={frames[n/2]:F2} p95={frames[n*95/100]:F2} p99={frames[n*99/100]:F2} max={frames[n-1]:F2} gc={System.GC.CollectionCount(0)-swept}");
                if(!Expect(pilot.Metres>350,"the drive got stuck after "+pilot.Metres)) yield break;
                if(!Expect(traffic.Knocks==bumps,"traffic ran into a careful driver")) yield break;
            }
        }

        // The player stands in a lane. Traffic has to find its way past.
        IEnumerator BlockLane()
        {
            crowded=1;
            foreach(var (road,lane) in new[]{("EF",1),("GD",0),("AD",1)})
            {
                var way=Join(road,.45f,out float m,lane);
                int bumps=traffic.Knocks,passed=0;
                input=default;
                var ahead=new bool[TrafficFlow.Most];
                var known=new int[TrafficFlow.Most];
                Time.timeScale=5;
                float worst=0;
                for(int t=0;t<60*60;t++)
                {
                    yield return new WaitForFixedUpdate();
                    foreach(var d in traffic.Flow.Drivers)
                    {
                        if(!d.Active || d.Way!=way || d.Crossing) { known[d.Index]=-1;continue; }
                        worst=Mathf.Max(worst,Mathf.Abs(d.M-m)<60?d.Wait:0);
                        bool front=d.M>m+4;
                        if(front && !ahead[d.Index] && known[d.Index]==d.Serial) passed++;
                        ahead[d.Index]=front;known[d.Index]=d.Serial;
                    }
                    if(t%15==0 && !Apart("blocked "+road)) yield break;
                }
                Time.timeScale=1;
                yield return Snap("Blocked"+road+lane);
                Debug.Log($"MIDNIGHT TRAFFIC blocked {road} lane={lane} passed={passed} longestWait={worst:F0} bumps={traffic.Knocks-bumps}");
                if(!Expect(traffic.Knocks==bumps,"a parked car was hit in "+road)) yield break;
                if(!Expect(passed>=2,"nobody passed the parked car in "+road)) yield break;
            }
        }

        // Keeps the car in the kerb lane. At full throttle it wanders a little without a hand on the wheel.
        float Hold(TrafficWay way)
        {
            float at=way.First;
            for(float s=way.First;s<way.Last;s+=2) if((way.At(s,0)-player.Centre).sqrMagnitude<(way.At(at,0)-player.Centre).sqrMagnitude) at=s;
            at=Mathf.Min(at+16,way.Last);
            var to=way.At(at,way.Offset(1,at))-player.Centre;
            to.y=0;
            return Mathf.Clamp(Vector3.SignedAngle(player.transform.forward,to,Vector3.up)/24,-1,1);
        }

        // Runs into a standing car, watches it slide and waits for its driver to carry on.
        IEnumerator BumpInto()
        {
            crowded=2;
            int back=0;
            foreach(var (kind,speed) in new[]{(1,16f),(6,14f),(2,24f)})
            {
                // The Night Market is straight and has room for a run-up.
                var way=Join("GD",.35f,out float m);
                yield return new WaitForSeconds(.2f);
                foreach(var d in traffic.Flow.Drivers) if((d.Position-player.Centre).magnitude<200) d.Active=false;
                var driver=traffic.Flow.Put(kind,3,way,1,m+58);
                var car=traffic.Cars[driver.Index];
                int bumps=traffic.Knocks;
                float limit=Time.time+14,hard=0;
                while(traffic.Knocks==bumps && Time.time<limit)
                {
                    // It has to wait for the bump.
                    driver.Speed=0;
                    input=new DriverCommand(Hold(way),player.ForwardSpeed<speed?1:0,0,false,false);
                    hard=player.ForwardSpeed;
                    yield return new WaitForFixedUpdate();
                }
                input=new DriverCommand(0,0,1,false,false);
                if(traffic.Knocks==bumps || !car.Free)
                {
                    string seen=$"bump into kind {kind}: knocks {traffic.Knocks-bumps}, {limit-Time.time:F1} s left, player {Vector3.Dot(player.Centre-way.At(m,way.Offset(1,m)),way.Forward(m)):F1} m along at {player.ForwardSpeed:F1} m/s, target active {driver.Active} knocked {driver.Knocked} {Tell(driver)}";
                    foreach(var d in traffic.Flow.Drivers) if(d.Active && d!=driver && (d.Position-player.Centre).magnitude<40) seen+=$" | near: {Tell(d)} knocked {d.Knocked}";
                    yield return Snap("BumpMissed"+kind);
                    Fail(seen);
                    yield break;
                }
                // The fastest moment counts. A lorry on its brakes stands still again at once.
                float thrown=0;
                for(int t=0;t<15;t++) { yield return new WaitForFixedUpdate();thrown=Mathf.Max(thrown,car.Velocity.magnitude); }
                yield return Snap("Bump"+kind);
                yield return new WaitForSeconds(1.2f);
                yield return Snap("Bumped"+kind);
                input=default;
                if(!Expect(thrown>(kind==6?.4f:2) && !float.IsNaN(car.Centre.x) && Mathf.Abs(car.Centre.y-driver.Way.At(driver.M,0).y)<2.5f,
                    $"kind {kind} did not slide, {thrown:F1} m/s at {car.Centre}")) yield break;
                int serial=driver.Serial;
                // Make room, as a player would who backs away.
                Place(player,way.At(m+15,way.Offset(1,m+15)),way.Forward(m+15));
                limit=Time.time+24;
                Time.timeScale=3;
                while(Time.time<limit && driver.Active && driver.Serial==serial && driver.Knocked) yield return new WaitForFixedUpdate();
                Time.timeScale=1;
                bool gone=!driver.Active || driver.Serial!=serial;
                if(!gone && !driver.Knocked) back++;
                Debug.Log($"MIDNIGHT TRAFFIC bump kind={kind} hit={hard*3.6f:F0} thrown={thrown*3.6f:F0} resumed={!gone && !driver.Knocked} gone={gone}");
                if(!Expect(gone || !driver.Knocked,"kind "+kind+" never carried on")) yield break;
                if(!gone)
                {
                    yield return new WaitForSeconds(4);
                    yield return Snap("Resumed"+kind);
                    if(!Expect(!driver.Active || driver.Serial!=serial || driver.Speed>.5f || driver.Wait<4,"kind "+kind+" stands still")) yield break;
                }
            }
            Expect(back>0,"nobody carried on after a bump");
        }

        // Races close the roads. Nothing may stay behind on any way in or out.
        IEnumerator LeaveForRaces()
        {
            crowded=1;
            bool Empty()
            {
                foreach(var car in traffic.Cars) if(car.gameObject.activeSelf) return false;
                foreach(var span in Shader.GetGlobalVectorArray("_PaceSpan")??new Vector4[0]) if(span!=Vector4.zero) return false;
                return !traffic.Open && traffic.Flow.Count==0;
            }
            IEnumerator Fill(string from)
            {
                yield return new WaitForSeconds(.5f);
                Expect(traffic.Open && traffic.Flow.Count>12,"traffic after "+from+" "+traffic.Flow.Count);
            }
            Join("EF",.4f,out _);
            yield return Fill("start");
            if(ended) yield break;
            for(int i=0;i<4;i++)
            {
                Grid(i==3?16:i,true);
                yield return null;yield return new WaitForFixedUpdate();yield return null;
                if(!Expect(Empty(),"traffic on the grid of race "+i)) yield break;
                yield return new WaitForSeconds(i==0?6:1);
                if(!Expect(Empty(),"traffic in race "+i)) yield break;
                // A time trial has no rivals.
                if(!Expect(System.Array.Exists(bots,b=>b.Car.gameObject.activeSelf)==(route.Spec.rivals>0),"rivals in race "+i)) yield break;
                if(i==0) yield return Snap("RaceAfterTraffic");
                Free();
                yield return Fill("race "+i);
                if(ended) yield break;
                if(i==0) yield return Snap("TrafficAfterRace");
            }
            Garage();
            yield return null;yield return new WaitForFixedUpdate();
            if(!Expect(Empty(),"traffic in the garage")) yield break;
            Choose(4);
            yield return Fill("the garage");
            if(ended) yield break;
            // The map and the pause stop every car.
            Halt(true);
            yield return null;
            var stand=traffic.Cars[0].Centre;
            var driver=System.Array.Find(traffic.Flow.Drivers,d=>d.Active && d.Speed>3);
            stand=traffic.Cars[driver.Index].Centre;
            yield return new WaitForSecondsRealtime(.6f);
            if(!Expect((traffic.Cars[driver.Index].Centre-stand).sqrMagnitude<.001f,"traffic moves while paused")) yield break;
            Halt(false);
            foreach(int level in new[]{2,0,1})
            {
                crowded=level;
                yield return new WaitForSeconds(level==2?.3f:9);
                Debug.Log($"MIDNIGHT TRAFFIC level={CityTraffic.Levels[level]} vehicles={traffic.Flow.Count} of {CityTraffic.Amount(level,true)}");
            }
            crowded=3;
            yield return new WaitForFixedUpdate();yield return null;
            if(!Expect(Empty(),"traffic that is switched off")) yield break;
            crowded=1;
            yield return Fill("off");
            if(ended) yield break;
            // Falling off the world puts the car back into a lane with space around it.
            reset=true;
            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();yield return null;
            foreach(var d in traffic.Flow.Drivers)
                if(!Expect(!d.Active || (d.Position-player.Centre).magnitude>18,"no room after a recovery")) yield break;
            Garage();
        }
    }
}
#endif
