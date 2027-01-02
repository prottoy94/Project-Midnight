using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;

namespace Midnight
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class QuayRace : MonoBehaviour
    {
        enum Stage { Garage, Workshop, Atlas, Grid, Live, Result, Roam }
        sealed class Bot
        {
            public TrainingCar Car;
            public CityProgress Progress;
            public Vector3 Previous;
            public float LastAdvance, Furthest, Lane, Top, TargetLane;
        }

        readonly Bot[] bots=new Bot[3];
        Stage stage;
        QuayStreets streets;
        QuaySound sound;
        CityTraffic traffic;
        CityCrowd people;
        // One clock for the traffic lights, the cars that obey them and the people who cross.
        float shift;
        float Beat=>Time.time+shift;
        // The checks drive on empty streets, except the one that looks at the traffic.
        int crowded=3;
        bool quiet;
        int Crowd=>Check?3:Journey?crowded:Preferences.traffic;
        LocalGarage save;
        TrainingCar player;
        CityProgress human;
        Vector3 previous;
        DriverCommand input;
        bool quick,paused,debug,wrongWay,reset,ended,gamepad,paid;
        float oldStep,yaw,clock,countdown,hold;
        int attempts,place,attemptId,oldCap,oldSync,focus;
        public static readonly bool Check=Debug.isDebugBuild && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-quayCheck")>=0;
        GarageProfile Data => save.Data;
        CityBook book;
        Course[] routes;
        Course route;
        int selected, difficulty=1, earned, bonus;
        bool finale;
        bool InBay=>stage==Stage.Garage || stage==Stage.Atlas || stage==Stage.Workshop;
        void RestoreCar()=>player.Configure(streets.Kit,Data.Active,Data.Build(Data.Active));
        int Rivals=>route.Spec.rivals;
        TrainingCar[] crowd,alone;
        bool idle;                  // a check that does not drive
        Contest contest;
        readonly float[] speeds=new float[4];
        Camera lens;
        string Title=>duel>=0?"Duel with "+route.Spec.title:route.Spec.id+"  "+route.Spec.title;
        int[] order;
        float peakSpeed,firstLap;

        // The city goes up behind the loading picture. Until then there is no car, and nothing else runs.
        System.Collections.IEnumerator Start()
        {
            oldStep=Time.fixedDeltaTime;
            Time.fixedDeltaTime=1f/60;
            useGUILayout=false;
            Sign.Instant=Journey || Check;
            var original=GameObject.Find("Test straight").GetComponent<MeshRenderer>().sharedMaterial;
            book=CityBook.Load();
            routes=System.Array.ConvertAll(book.events,QuayRoute.Validate);
            route=routes[0];
            lens=GetComponent<Camera>();
            SpeedBlur.Rest();
            baseView=lens.fieldOfView;
            streets=new QuayStreets(original);
            if(!Check) { TrafficRoads.Prepare();TrafficShapes.Prepare(); }
            int seen=lens.cullingMask;
            if(!Check)
            {
                if(!Journey) lens.cullingMask=0;
                Curtain.Prepare(Preferences.high);
            }
            while(!streets.Step(Check || Journey?100000:26)) { Curtain.Progress=streets.Progress;if(!Check) TrafficShapes.Upload();yield return null; }
            Curtain.Progress=1;
            while(!Check && !TrafficShapes.Upload()) yield return null;
            while(!Curtain.Prepared) yield return null;
            lens.cullingMask=seen;
            PrepareMaps();
            sound=new QuaySound(gameObject);
            if(!Check) traffic=new CityTraffic(sound,Journey?10:System.Environment.TickCount);
            if(!Check) people=new CityCrowd();
            player=NewCar(false);
            for(int i=0;i<3;i++)
            {
                bots[i]=new Bot{Car=NewCar(true),Lane=i==0?2.8f:i==1?-7.3f:7.3f,Top=43-i*2};
                bots[i].Car.Style(streets.Kit,new[]{"3AABEB","B78AF4","E4DA74"}[i],false);
            }
            crowd=new[]{player,bots[0].Car,bots[1].Car,bots[2].Car};
            alone=new[]{player};
            var cameraView=lens;
            cameraView.nearClipPlane=.09f;
            if(Journey || Check) NightOptions.StartSession(true);
            Preferences.Apply(streets,cameraView);
            var folder=Path.GetDirectoryName(Application.dataPath);
            if(Application.isEditor) folder=Path.GetFullPath(Path.Combine(folder,"../LocalOnly/QA"));
            else if(Directory.GetParent(folder)?.Name=="Builds")
                folder=Path.GetFullPath(Path.Combine(folder,"../../QA"));
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(Journey || Check) folder=Path.Combine(Evidence,Check?"SoakProfile":Flag("-midnightLow")?"LowProfile":Flag("-midnightHigh")?"HighProfile":"JourneyProfile");
#endif
            save=new LocalGarage(Path.Combine(folder,"PlayerData","garage.pm"));
            if(Check)
            {
                oldCap=Application.targetFrameRate;
                oldSync=QualitySettings.vSyncCount;
                Application.targetFrameRate=-1;
                QualitySettings.vSyncCount=0;
                Physics.SyncTransforms();
                if(!Survey()) yield break;
                var sequence=new System.Collections.Generic.List<int>{5,9};
                for(int i=0;i<routes.Length;i++) if(i!=5 && i!=9) sequence.Add(i);
                order=sequence.ToArray();
                Grid(order[0],true);
            }
            else { Garage(); if(PhaseOne.OpenAtlas && !Journey) Choose(3); }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(Journey) StartCoroutine(CheckCareer());
            if(Check) Time.timeScale=32;
#endif
            // The first pictures of the garage are drawn while the curtain still hangs.
            for(int i=0;i<3 && Curtain.Up;i++) yield return null;
            // Rivals join in the middle of a drive, so their cars are ready before the curtain opens.
            if(!Check)
                foreach(var rival in StreetRival.All) { CarMeshes.Ready(rival.Car,rival.Build);if(Curtain.Up) yield return null; }
            Curtain.Lower();
        }

        TrainingCar NewCar(bool ai)
        {
            var c=new GameObject(ai?"Rival":"Player").AddComponent<TrainingCar>();
            c.Create(streets.Kit,ai);
            return c;
        }
        static void Place(TrainingCar car,Vector3 point,Vector3 f)
        {
            car.Place(point+Vector3.up*.68f,Quaternion.LookRotation(f));
        }

        void Garage()
        {
            // Coming back from the workshop or the board, the camera glides instead of cutting.
            bool inside=stage==Stage.Garage || stage==Stage.Workshop || stage==Stage.Atlas;
            shop=null;
            street=false;
            Free();
            stage=Stage.Garage;
            traffic?.Close();
            if(sound.Track!=0) sound.SetTrack(0);
            RestoreCar();
            if(Sign.Instant || Preferences.still || Preferences.steady) table=Welcome;
            framed&=inside;
            if(!inside) streets.Weather.Cut();
            Place(player,QuayStreets.Bay,Quaternion.Euler(0,table,0)*Vector3.forward);
            focus=0;
        }

        void Grid(int index,bool practice)
        {
            if(!practice && Data.Lock(index)!="") return;
            duel=-1;
            selected=index;
            Begin(routes[index],practice);
        }

        // Lines the cars up for an event of the city or for a duel.
        void Begin(Course course,bool practice)
        {
            // A race that begins on the street ends at the same spot.
            if(stage==Stage.Roam) Remember();
            PartAll(0);
            RestoreCar();
            traffic?.Close();
            route=course;
            // A duel keeps the weather that the two of them met in.
            if(duel<0) streets.Weather.Cut();
            quick=practice;
            stage=Stage.Grid;
            nextZone=0;
            if(!Check) sound.SetTrack(1+(duel>=0?duel:selected)%3);
            noteUntil=0;
            resultRow=0;
            radioUntil=Time.unscaledTime+4;
            streets.Select(route,debug);
            human=new CityProgress(route);
            previous=route.At(-5,route.RacingLane(-5,-2.8f));
            Place(player,previous,route.Forward(-5));
            for(int i=0;i<bots.Length;i++)
            {
                var b=bots[i];
                b.Car.gameObject.SetActive(i<Rivals);
                if(i>=Rivals) continue;
                var rival=Rival(i);
                // Rivals of an event share one engine. In a duel everyone brings what they drive.
                b.Car.Configure(streets.Kit,rival.Car,rival.Build,rival.Tone,duel<0);
                b.Progress=new CityProgress(route);
                float d=i==0?-5:-15;
                b.Previous=route.At(d,route.RacingLane(d,b.Lane));
                Place(b.Car,b.Previous,route.Forward(d));
                b.LastAdvance=b.Furthest=0;
                b.TargetLane=b.Lane;
            }
            contest=Rivals==3?new Contest(route,human,bots[0].Progress,bots[1].Progress,bots[2].Progress):
                Rivals==2?new Contest(route,human,bots[0].Progress,bots[1].Progress):
                Rivals==1?new Contest(route,human,bots[0].Progress):new Contest(route,human);
            place=1;
            countdown=3;
            yaw=Quaternion.LookRotation(route.Forward(-5)).eulerAngles.y;
            clock=hold=0;
            earned=bonus=0;
            finale=false;
            peakSpeed=firstLap=0;
            paid=wrongWay=reset=false;
            attemptId=Data.PaidFinishes+1;
            input=default;
            streets.Mark(human.Target,route.Forward(human.Next),route.Line.HalfWidth(route.Local(human.Next)));
            if(Check) Debug.Log("CITY START "+route.Spec.id);
        }

        void Free()
        {
            stage=Stage.Roam;
            duel=-1;
            PartAll(4);
            foreach(var b in bots) b.Car.gameObject.SetActive(false);
            behind=player.Centre;
            streets.Show(false);
            wrongWay=reset=false;
            input=default;
            hold=0;
            navigationAt=0;
            near=null;
        }

        void Choose(int index)
        {
            switch(index)
            {
                case 0: case 3:
                    quick=index==3;
                    selected=quick?0:Data.Recommended();
                    stage=Stage.Atlas;
                    Filter(0);
                    break;
                case 1: case 2: EnterShop(index==1); break;
                case 4:
                    RestoreCar();
                    Free();
                    Place(player,CityRoads.Node('G'),Vector3.forward);
                    yaw=0;
                    break;
                case 5: save.Commit(Data.ChangeVolume()); break;
            }
            sound.Signal();
        }

        void Update()
        {
            if(Check || ended || !player || Curtain.Up) return;
            AudioStep();
            StreetStep();
            if(Journey) return;
            ReadControls(Keyboard.current,Gamepad.current);
        }

        void ReadControls(Keyboard k,Gamepad g)
        {
            if(k?.anyKey.wasPressedThisFrame==true) gamepad=false;
            if(g!=null && (g.leftStick.ReadValue().sqrMagnitude>.1f || g.rightTrigger.isPressed ||
                g.buttonSouth.wasPressedThisFrame || g.dpad.ReadValue().sqrMagnitude>0)) gamepad=true;
            NightOptions.PadShown=gamepad;
            if(conditions!=null)
            {
                if(NightOptions.Press(k,NightOptions.Pause) || g?.startButton.wasPressedThisFrame==true)
                    CloseConditions(false);
                else conditions.Read(k,g);
                return;
            }
            bool select=k?.enterKey.wasPressedThisFrame==true || g?.buttonSouth.wasPressedThisFrame==true;
            bool down=k?.downArrowKey.wasPressedThisFrame==true || g?.dpad.down.wasPressedThisFrame==true;
            bool up=k?.upArrowKey.wasPressedThisFrame==true || g?.dpad.up.wasPressedThisFrame==true;
            bool right=k?.rightArrowKey.wasPressedThisFrame==true || g?.dpad.right.wasPressedThisFrame==true;
            bool left=k?.leftArrowKey.wasPressedThisFrame==true || g?.dpad.left.wasPressedThisFrame==true;
            if(stage==Stage.Roam && ChartControls(k,g,up,down,left,right,select)) return;
            if(stage==Stage.Roam && !paused && OfferControls(left,right,g?.dpad.down.wasPressedThisFrame==true || PaceKey && k?.cKey.wasPressedThisFrame==true,select)) return;
            if(stage==Stage.Roam && !paused && !planning && (k?.enterKey.wasPressedThisFrame==true || g?.dpad.down.wasPressedThisFrame==true) && CallOut()) return;
            if((InBay?k?.nKey.wasPressedThisFrame==true:NightOptions.Press(k,NightOptions.Skip)) ||
                ((!InBay || stage==Stage.Garage) && g?.dpad.left.wasPressedThisFrame==true))
            {sound.Next();radioUntil=Time.unscaledTime+4;}

            if(InBay && (k?.gKey.wasPressedThisFrame==true || g?.buttonNorth.wasPressedThisFrame==true))
            { if(shop!=null) LeaveShop(); else Garage();return; }
            if(stage==Stage.Workshop)
            {
                if(up || down) Browse(up?-1:1,0);
                if(left || right) Browse(0,left?-1:1);
                if(k?.tabKey.wasPressedThisFrame==true || g?.rightShoulder.wasPressedThisFrame==true) TurnShelf(1);
                if(g?.leftShoulder.wasPressedThisFrame==true) TurnShelf(-1);
                if(select) ConfirmShop();
                return;
            }
            if(stage==Stage.Atlas)
            {
                if(down) StepEvent(1);
                if(up) StepEvent(-1);
                if(k?.tabKey.wasPressedThisFrame==true || g?.rightShoulder.wasPressedThisFrame==true) Filter(1);
                if(g?.leftShoulder.wasPressedThisFrame==true) Filter(-1);
                if(right) difficulty=(difficulty+1)%3;
                if(left) difficulty=(difficulty+2)%3;
                if(select) Grid(selected,quick);
                return;
            }
            if(stage==Stage.Garage)
            {
                if(k?.mKey.wasPressedThisFrame==true || g?.buttonWest.wasPressedThisFrame==true) { Choose(3); return; }
                if(down) focus=(focus+1)%6;
                if(up) focus=(focus+5)%6;
                if(select) Choose(focus);
                return;
            }
            if(NightOptions.Press(k,NightOptions.Pause) || g?.startButton.wasPressedThisFrame==true)
            {
                if(stage!=Stage.Result) Halt(!paused);
                return;
            }
            if(paused) { PauseInput(up,down,select);return; }
            if(stage==Stage.Result && (left || right)) { resultRow=1-resultRow;sound.Signal();return; }
            if(stage==Stage.Result && select) { if(resultRow==1) Again(); else LeaveResult();return; }
            if(NightOptions.Press(k,NightOptions.Home) || g?.dpad.up.wasPressedThisFrame==true) { Garage();return; }
            if((NightOptions.Press(k,NightOptions.Restart) || g?.buttonWest.wasPressedThisFrame==true)) { Again();return; }
            if((NightOptions.Press(k,NightOptions.Free) || g?.selectButton.wasPressedThisFrame==true) && stage!=Stage.Roam)
            { Free();return; }
            if(stage==Stage.Roam && Vector3.Distance(player.Centre,QuayStreets.Bay)<9 && player.Speed<2)
            { Garage();return; }
            input=HandlingLab.ReadPedals(k,g);
            Assist();
            reset|=NightOptions.Press(k,NightOptions.Recover) || g?.buttonNorth.wasPressedThisFrame==true;
            if(NightOptions.Press(k,NightOptions.Guide) || g?.dpad.right.wasPressedThisFrame==true)
            {
                debug=!debug;
                if(stage!=Stage.Roam) streets.Show(true,debug);
            }
        }

        void Halt(bool on)
        {
            paused=on;
            if(on) Keep();
            pauseRow=0;
            Time.timeScale=on?0:1;
            input=default;
        }

        // Escape or B steps back one screen. False leaves for the title.
        internal bool Back()
        {
            if(conditions!=null) { CloseConditions(false);return true; }
            if(!player || Curtain.Up || BackFromChart()) return true;
            if(stage==Stage.Garage) return false;
            if(shop!=null) LeaveShop();
            else if(stage==Stage.Workshop || stage==Stage.Atlas) Garage();
            else if(stage==Stage.Result) LeaveResult();
            else Halt(!paused);
            sound.Signal();
            return true;
        }

        void LeaveResult()
        {
            if(!paid) { Pay(); if(!paid) return; }
            if(street) { ReturnToStreet();return; }
            Garage();
            if(quick) stage=Stage.Atlas;
        }

        void Pay()
        {
            if(paid || !contest.Over) return;
            int ms=Mathf.Max(1,Mathf.RoundToInt(human.Finish*1000));
            var before=Data;
            // Duels and events that were not completed leave no time.
            var next=duel>=0?place==1?before.Raise(StreetRival.All[duel].Record,before.Best(StreetRival.All[duel].Record)+1):before:
                quick?!contest.Cleared?before:route.Spec.Points?before.Raise(route.Spec.RecordKey,contest.Score(0)):
                    before.Record(route.Spec.RecordKey,ms):before.Complete(book,selected,attemptId,place,ms);
            paid=(quick && next==before) || save.Commit(next);
            if(!paid || quick) return;
            earned=Data.Wallet-before.Wallet;
            if(!before.Qualified(selected) && Data.Qualified(selected))
                bonus=selected%4==3?GarageBook.Current.crewBonus:GarageBook.Current.firstClear;
            finale=!before.Champion && Data.Champion;
        }

        Vector3 Recover(CityProgress progress,TrainingCar car)
        {
            float m=progress.Passed*route.Step;
            float best=-1,lane=0;
            for(int x=-8;x<=8;x+=2)
            {
                float offset=route.RacingLane(m,x);
                Vector3 p=route.At(m,offset);
                float gap=car==player?10000:(player.Centre-p).sqrMagnitude;
                for(int i=0;i<Rivals;i++)
                {
                    var b=bots[i];
                    if(b.Car!=car && !b.Progress.Done) gap=Mathf.Min(gap,(b.Car.Centre-p).sqrMagnitude);
                }
                if(gap>best) {best=gap;lane=offset;}
            }
            var spot=progress.Recover(lane);
            Place(car,spot,route.Forward(m));
            return spot;
        }

        void FixedUpdate()
        {
            if(!player || ended || paused) return;
            player.Crewed=!InBay;
            float dt=Time.fixedDeltaTime;
            if(InBay) { StageStep(dt);return; }
            if(stage==Stage.Result)
            {
                player.Apply(default,true);
                return;
            }
            if(stage==Stage.Roam)
            {
                if(reset || player.Centre.y < -25)
                {
                    var e=CityRoads.Closest(player.Centre,out float m);
                    var f=e.Line.Forward(m);
                    if(Vector3.Dot(f,player.transform.forward)<0) f=-f;
                    var spot=e.Line.At(m);
                    // With other cars about, the middle of the road is no place to stand.
                    if(traffic!=null && traffic.Open)
                    {
                        if(traffic.Lane(e,m,f,out var lane,out var ahead)) { spot=lane;f=ahead; }
                        traffic.Clear(spot);
                    }
                    Place(player,spot,f);
                    reset=false;yaw=Quaternion.LookRotation(f).eulerAngles.y;
                }
                if(traffic!=null) traffic.Guests=Cruising;
                traffic?.Step(dt,Crowd,Preferences.high,new TrafficView{Here=true,Car=player.Centre,Facing=player.transform.forward,
                    Velocity=player.Velocity,Eye=transform.position,Look=transform.forward,Lights=Beat});
                CruiseStep();
                if(stage!=Stage.Roam) return;
                CameraStep();
                player.Apply(input,false);
                return;
            }
            if(stage==Stage.Grid)
            {
                player.Apply(default,true);
                for(int i=0;i<Rivals;i++) bots[i].Car.Apply(default,true);
                int count=Mathf.CeilToInt(countdown);
                countdown-=dt;
                if(countdown<=0) stage=Stage.Live;
                if(!Check && count!=Mathf.CeilToInt(countdown)) sound.Signal(countdown<=0);
                reset=false;
                return;
            }
            clock+=dt;
            if((Check || Journey) && clock>route.Total/10+40) { Fail("timeout "+route.Spec.id+" at "+human.Distance);return; }
            if(Check || Journey)
            {
                if(human.Missed || player.Centre.y < -25)
                { Fail($"driver {route.Spec.id} missed {human.Next} at {human.Distance} pos={player.Centre}");return; }
                input=route.Drive(player.Centre,player.transform.forward,human.Distance,player.ForwardSpeed,-2.8f,43,1);
                if(Journey) AutoDrive();
                if(idle) input=default;
            }
            if(reset || player.Centre.y < -25)
            {
                previous=Recover(human,player);
                yaw=Quaternion.LookRotation(route.Forward(human.Distance)).eulerAngles.y;
                hold=.3f; reset=false;
            }
            var now=player.Centre;
            if(!human.Done)
            {
                int before=human.Passed;
                human.Sample(previous,now,clock,dt);
                if(Check)
                {
                    peakSpeed=Mathf.Max(peakSpeed,player.Speed*3.6f);
                    if(firstLap==0 && human.Lap==2) firstLap=clock;
                }
                if(!Check && before!=human.Passed && human.Passed%8==0) sound.Signal(human.Done);
                streets.Mark(human.Target,route.Forward(human.Next),route.Line.HalfWidth(route.Local(human.Next)));
                wrongWay=Vector3.Dot(route.Forward(human.Distance),now-previous)<-3*dt;
            }
            previous=now;
            hold-=dt;
            player.Apply(input,hold>0 || human.Done);
            int done=0;
            speeds[0]=player.Speed;
            for(int i=0;i<Rivals;i++)
            {
                var b=bots[i];
                bool still=!b.Progress.Done && contest.Gone(i+1)==0;
                if(still) RivalStep(b,dt); else done++;
                speeds[i+1]=b.Car.Speed;
            }
            if(ended) return;
            contest.Step(clock,dt,speeds);
            place=contest.Place;
            // Who is out leaves the road.
            if(contest.Fallen>0) bots[contest.Fallen-1].Car.gameObject.SetActive(false);
            Announce();
            if(!contest.Over) return;
            if(Check)
            {
                if(done!=Rivals) return;
                Pay();
                if(!paid || Data.PaidFinishes!=0 || Data.Wallet!=0 || Data.Best(route.Spec.RecordKey)<=0)
                { Fail("practice profile"); return; }
                attempts++;
                Debug.Log($"QUAY FINISH run={attempts} seconds={clock:F2} recoveries=0 id={route.Spec.id} driver={human.Finish:F2} rivals={done} lapMetres={route.Length:F1} splits={human.Sector} lapOne={firstLap:F2} peakKmh={peakSpeed:F1}");
                Free();
                if(streets.Event.activeSelf || System.Array.Exists(bots,b=>b.Car.gameObject.activeSelf)) { Fail("cleanup");return; }
                if(attempts>=order.Length) { ended=true; Debug.Log("QUAY CHECK PASS");Farewell.Leave(0); }
                else Grid(order[attempts],true);
            }
            else
            {
                stage=Stage.Result;
                foreach(var b in bots) b.Car.gameObject.SetActive(false);
                Pay();
            }
        }

        void RivalStep(Bot b,float dt)
        {
            var p=b.Car.Centre;
            var lap=b.Progress;
            lap.Sample(b.Previous,p,clock,dt);
            b.Previous=p;
            if(lap.Done) { b.Car.gameObject.SetActive(false);return; }
            if(lap.Distance>b.Furthest+2) { b.Furthest=lap.Distance; b.LastAdvance=clock; }
            if(lap.Missed || clock-b.LastAdvance>8 || p.y < -25)
            {
                if(Check) { Fail($"AI {route.Spec.id} lane={b.Lane} at {lap.Distance} pos={p} missed={lap.Missed}");return; }
                b.Previous=Recover(lap,b.Car);
                b.LastAdvance=clock;
                b.Furthest=lap.Distance;
                return;
            }
            float pace=PaceNow, target=b.Lane;
            float top=duel>=0?StreetRival.All[duel].Top:b.Top*pace;
            Vector3 tangent=route.Forward(lap.Distance),side=Vector3.Cross(Vector3.up,tangent).normalized;
            float gap=Vector3.Dot(player.Centre-p,tangent);
            if(gap>0 && gap<28 && Mathf.Abs(Vector3.Dot(player.Centre-p,side))<2.6f &&
                Mathf.Abs(human.Distance-lap.Distance)<36)
            {
                target=b.Lane>0?b.Lane-3.6f:b.Lane+3.6f;
                bool clear=true;
                for(int i=0;i<Rivals;i++)
                    if(bots[i]!=b && !bots[i].Progress.Done && (bots[i].Car.Centre-p).sqrMagnitude<20*20 &&
                        Mathf.Abs(bots[i].TargetLane-target)<3.3f) clear=false;
                if(!clear || gap<8) top=Mathf.Max(4,player.ForwardSpeed-2);
                if(!clear) target=b.Lane;
            }
            b.TargetLane=Mathf.MoveTowards(b.TargetLane,target,4*dt);
            b.Car.Apply(route.Drive(p,b.Car.transform.forward,lap.Distance,b.Car.ForwardSpeed,b.TargetLane,top,pace),false);
        }

        bool Survey()
        {
            int probes=0;
            float km=0;
            bool SurfaceAt(Vector3 p)
            {
                probes++;
                if(Physics.Raycast(p+Vector3.up*2,Vector3.down,out var hit,4,Physics.DefaultRaycastLayers) &&
                    Mathf.Abs(hit.point.y-p.y)<.23f && hit.normal.y>.96f) return true;
                Fail($"seam at {p} hit={hit.point} normal={hit.normal}");
                return false;
            }
            foreach(var road in CityRoads.Links)
            {
                km+=road.Line.Length/1000;
                for(int lane=-10;lane<=10;lane+=10)
                    for(float m=0;m<road.Line.Length;m+=2)
                    {
                        float edge=Mathf.Min(10,MarketRoad.Width(road,m)-.55f);
                        if(!SurfaceAt(road.Line.Lane(m,lane*.1f*edge))) return false;
                    }
            }
            foreach(var r in routes)
                for(int lane=-8;lane<=8;lane+=8)
                    for(float m=-15;m<r.Length;m+=5)
                        if(!SurfaceAt(r.At(m,lane))) return false;
            int start=probes,turns=0;
            foreach(char a in "AEFGK")
                foreach(char b in "AEFGK")
                {
                    if(!CityRoads.Legal(a,'D',b)) continue;
                    var spec=new EventSpec {id="M",title="Market",format="Sprint",path=a+"D"+b,laps=1,rivals=3};
                    var turn=new Course(spec);
                    turns++;
                    float split=turn.Splits[0];
                    for(float m=split-190;m<=split+110;m+=.5f)
                        for(int lane=-8;lane<=8;lane+=4)
                            if(!SurfaceAt(turn.At(m,lane))) return false;
                }
            foreach(var f in MarketRoad.Exits())
            {
                var side=Vector3.Cross(Vector3.up,f);
                for(int j=-1;j<=1;j+=2)
                    foreach(float m in new[]{80f,97.9f,98.1f,106f})
                    {
                        var pos=MarketRoad.Centre+f*m+Vector3.up*.64f;
                        if(!Physics.Raycast(pos,side*j,out var hit,12) || Mathf.Abs(hit.distance-MarketRoad.HalfWidth)>.04f)
                        { Fail($"market edge at {pos} side={j} width={hit.distance}");return false; }
                    }
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(QuayStreets.Obstacle!=null) { Fail("scenery on "+QuayStreets.Obstacle);return false; }
            Debug.Log($"SCENERY SURVEY PASS samples={QuayStreets.Guarded}");
#endif
            Debug.Log($"MARKET SURVEY PASS turns={turns} probes={probes-start} rails=40");
            Debug.Log($"CITY SURVEY PASS probes={probes} uniqueKm={km:F3}");
            return true;
        }

        void Fail(string reason)
        {
            ended=true;
            Debug.LogError("QUAY CHECK FAILED "+reason);
            Farewell.Leave(4);
        }

        void LateUpdate()
        {
            if(conditions!=null) { WeatherStep(0);return; }
            if(!player || paused) return;
            ShadowStep();
            Follow();
            if(!quiet) traffic?.Draw(lens,Time.deltaTime,Preferences.high,Preferences.still);
            CarryCruisers(Time.deltaTime);
            FlashStep();
            streets.Signal(Beat,Racing,Preferences.still);
            if(InBay) people?.Hide();
            else people?.Draw(lens,Beat,Time.deltaTime,Preferences.high,Racing,streets.Weather.Now.Rain,player,traffic);
            BlurStep();
            WeatherStep(Time.deltaTime);
        }

        // The garage, the pictures of the checks and still cameras keep every edge sharp.
        void BlurStep()
        {
            bool stop=InBay;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            stop|=study;
#endif
            if(stop) SpeedBlur.Rest();
            else SpeedBlur.Follow(transform,Time.deltaTime,Preferences.Shutter,stage==Stage.Roam?alone:crowd,traffic?.Nearest);
        }

        // The camera has weight. It falls back when the car pulls away, closes in under braking,
        // leans into a bend and sees a little wider at speed. Steady camera turns all of it off.
        float baseView=55,wide;
        Vector3 trail,stood;
        void Weigh(float dt,out Vector3 drag,out float lean)
        {
            var pace=player.Velocity;
            var now=player.Centre;
            // A car that was put somewhere else starts with a camera at rest.
            if((now-stood).sqrMagnitude>64) { trail=pace;wide=0; }
            stood=now;
            trail=Vector3.Lerp(trail,pace,1-Mathf.Exp(-3.2f*dt));
            bool calm=Preferences.steady;
            float speed=calm?0:Mathf.SmoothStep(0,1,(player.Speed-16)/40)*7.5f+(player.Boosting?2:0);
            wide=calm?0:Mathf.Lerp(wide,speed,1-Mathf.Exp(-2.6f*dt));
            drag=calm?Vector3.zero:pace-trail;
            lean=0;
            if(calm) return;
            var side=Quaternion.Euler(0,yaw,0)*Vector3.right;
            lean=-Mathf.Clamp(Vector3.Dot(drag,side)*.34f,-1.3f,1.3f);
        }

        // Races have their own weather. Everywhere else the sky takes its time.
        bool Racing=>stage==Stage.Grid || stage==Stage.Live || stage==Stage.Result;
        Sky? EventWeather=>Racing && duel<0?route.Spec.Weather:(Sky?)null;
        void WeatherStep(float dt)
        {
            var raceSky=EventWeather;
            if(!raceSky.HasValue && dt>0) CityWeather.Pass(dt);
            var sky=CityWeather.Choose(Preferences.weather,raceSky);
            streets.Weather.Step(lens,sky,dt,InBay,stage==Stage.Roam?alone:crowd,1,traffic?.Nearest,conditions);
            streets.Bleed(Preferences.still);
        }

        void Follow()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(study)
            {
                transform.position=studyEye;
                transform.LookAt(studyTarget);
                lens.fieldOfView=baseView;
                return;
            }
#endif
            var t=player.transform;
            if(InBay)
            {
                lens.fieldOfView=baseView;
                StageCamera();
                return;
            }
            yaw=Mathf.LerpAngle(yaw,t.eulerAngles.y,1-Mathf.Exp((Preferences.steady?-5:-8)*Time.deltaTime));
            var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            var focus=player.CameraAnchor.position;
            var arm=Vector3.up*1.85f-forward*(5.16f+GarageBook.Current.cars[player.Model].length*.5f+(Preferences.steady?.66f:Mathf.Min(1.4f,player.Speed*.04f)));
            Weigh(Time.deltaTime,out var drag,out float lean);
            arm-=forward*Mathf.Clamp(Vector3.Dot(drag,forward)*.17f,-.55f,.42f)+Vector3.up*Mathf.Clamp(drag.y*.10f,-.16f,.16f);
            if(Physics.SphereCast(focus,.22f,arm.normalized,out var hit,arm.magnitude,
                Physics.DefaultRaycastLayers & ~(1<<TrafficCar.Driving),QueryTriggerInteraction.Ignore))
                arm=arm.normalized*Mathf.Max(.2f,hit.distance-.15f);
            transform.position=focus+arm;
            transform.LookAt(focus+forward*4.2f+Vector3.up*(stage==Stage.Roam?.19f:-.45f));
            transform.Rotate(0,0,lean,Space.Self);
            lens.fieldOfView=baseView+wide;
        }

        void OnDestroy()
        {
            Keep();
            if(paused || Journey || Check) Time.timeScale=1;
            if(oldStep>0) Time.fixedDeltaTime=oldStep;
            if(Check) { Application.targetFrameRate=oldCap; QualitySettings.vSyncCount=oldSync; }
            Shader.SetGlobalFloat(FlashId,0);
            Shader.SetGlobalVector("_PaceA",Vector4.zero);
            Shader.SetGlobalVector("_PaceB",Vector4.zero);
            Shader.SetGlobalVector("_PaceC",Vector4.zero);
            SpeedBlur.Rest();
            traffic?.Dispose();
            people?.Dispose();
            sound?.Dispose();
            streets?.Dispose();
            ReleaseMaps();
        }
    }
}
