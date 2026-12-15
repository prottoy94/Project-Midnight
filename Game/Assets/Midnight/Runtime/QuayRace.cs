using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;

namespace Midnight
{
    [RequireComponent(typeof(Camera))]
    public sealed partial class QuayRace : MonoBehaviour
    {
        enum Stage { Garage, Grid, Live, Result, Roam }
        sealed class Bot
        {
            public TrainingCar Car;
            public LapProgress Progress;
            public RoadPoint Previous;
            public float LastAdvance, Furthest, Lane, Top;
        }

        readonly Bot[] bots=new Bot[3];
        readonly string[] colors={"FF9836","F03676","46DFC9"};
        Stage stage;
        QuayStreets streets;
        QuaySound sound;
        LocalGarage save;
        TrainingCar player;
        LapProgress human;
        RoadPoint previous;
        DriverCommand input;
        bool sprint,paused,debug,wrongWay,reset,ended,gamepad,paid;
        float oldStep,yaw,clock,countdown,hold;
        int attempts,place,attemptId,oldCap,oldSync,focus;
        public static readonly bool Check=Debug.isDebugBuild && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-quayCheck")>=0;
        GarageProfile Data => save.Data;
        string Title => sprint ? "02    LAST FERRY" : "01    QUAY LIGHTS";

        void Start()
        {
            oldStep=Time.fixedDeltaTime;
            Time.fixedDeltaTime=1f/60;
            var original=GameObject.Find("Test straight").GetComponent<MeshRenderer>().sharedMaterial;
            streets=new QuayStreets(original);
            sound=new QuaySound(gameObject);
            player=NewCar(false);
            for(int i=0;i<3;i++)
            {
                bots[i]=new Bot{Car=NewCar(true),Lane=i==0?3:i==1?-6:6,Top=43-i*2};
                bots[i].Car.Style(streets.Kit,new[]{"3AABEB","B78AF4","E4DA74"}[i],false);
            }
            var cameraView=GetComponent<Camera>();
            cameraView.nearClipPlane=.09f;
            cameraView.farClipPlane=730;
            var folder=Path.GetDirectoryName(Application.dataPath);
            if(Application.isEditor) folder=Path.GetFullPath(Path.Combine(folder,"../LocalOnly/QA"));
            else if(Directory.GetParent(folder)?.Name=="Builds")
                folder=Path.GetFullPath(Path.Combine(folder,"../../QA"));
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(Journey || Check) folder=Path.Combine(Evidence,Check?"SoakProfile":"JourneyProfile");
#endif
            save=new LocalGarage(Path.Combine(folder,"PlayerData","garage.pm"));
            if(Check)
            {
                oldCap=Application.targetFrameRate;
                oldSync=QualitySettings.vSyncCount;
                Application.targetFrameRate=-1;
                QualitySettings.vSyncCount=0;
                Grid(false);
            }
            else Garage();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(Journey) StartCoroutine(CheckCareer());
            if(Check) Time.timeScale=24;
#endif
        }

        TrainingCar NewCar(bool ai)
        {
            var c=new GameObject(ai?"Rival":"Player").AddComponent<TrainingCar>();
            c.Create(streets.Kit,ai);
            return c;
        }
        static RoadPoint Pose(TrainingCar c)
        {
            var p=c.Centre; var f=c.transform.forward;
            return new RoadPoint(p.x,p.z,f.x,f.z);
        }
        static void Place(TrainingCar car,RoadPoint p) =>
            car.Place(QuayStreets.Pos(p,.68f),QuayStreets.Facing(p));
        RoadPoint Point(float m)=>QuayRoute.Point(m,sprint);

        void Garage()
        {
            Free();
            stage=Stage.Garage;
            player.Style(streets.Kit,colors[Data.Paint],Data.Tyres);
            Place(player,QuayStreets.Bay);
            focus=0;
        }

        void Grid(bool lastFerry)
        {
            if(lastFerry && !Data.FerryOpen && !Check) return;
            sprint=lastFerry;
            stage=Stage.Grid;
            streets.Event.SetActive(true);
            streets.Select(sprint,debug);
            human=new LapProgress(sprint);
            previous=Point(-5).Lane(-3);
            Place(player,previous);
            for(int i=0;i<bots.Length;i++)
            {
                var b=bots[i];
                b.Car.gameObject.SetActive(true);
                b.Progress=new LapProgress(sprint);
                b.Previous=Point(i==0?-5:-14).Lane(b.Lane);
                Place(b.Car,b.Previous);
                b.LastAdvance=b.Furthest=0;
            }
            place=1;
            countdown=3;
            yaw=QuayStreets.Facing(previous).eulerAngles.y;
            clock=hold=0;
            paid=wrongWay=reset=false;
            attemptId=Data.PaidFinishes+1;
            input=default;
            streets.Mark(human.Target);
        }

        void Free()
        {
            stage=Stage.Roam;
            foreach(var b in bots) b.Car.gameObject.SetActive(false);
            streets.Event.SetActive(false);
            wrongWay=reset=false;
            input=default;
            hold=0;
        }

        void Choose(int index)
        {
            switch(index)
            {
                case 0: Grid(false);break;
                case 1: Grid(true);break;
                case 2: save.Commit(Data.Buy());break;
                case 3: save.Commit(Data.Change(true));break;
                case 4: save.Commit(Data.Change(false));break;
                case 5: Free();Place(player,QuayRoute.At(-5));yaw=0;break;
            }
            player.Style(streets.Kit,colors[Data.Paint],Data.Tyres);
            sound.Signal();
        }

        void Update()
        {
            if(Check || ended || !player) return;
            if(Journey) { sound.Mix(player,Data.Volume,stage==Stage.Garage); return; }
            var k=Keyboard.current; var g=Gamepad.current;
            if(k?.anyKey.wasPressedThisFrame==true) gamepad=false;
            if(g!=null && (g.leftStick.ReadValue().sqrMagnitude>.1f || g.rightTrigger.isPressed ||
                g.buttonSouth.wasPressedThisFrame || g.dpad.ReadValue().sqrMagnitude>0)) gamepad=true;
            sound.Mix(player,Data.Volume,paused || stage==Stage.Garage || stage==Stage.Result);
            bool select=k?.enterKey.wasPressedThisFrame==true || g?.buttonSouth.wasPressedThisFrame==true;
            if(stage==Stage.Garage)
            {
                if(k?.downArrowKey.wasPressedThisFrame==true || g?.dpad.down.wasPressedThisFrame==true) focus=(focus+1)%6;
                if(k?.upArrowKey.wasPressedThisFrame==true || g?.dpad.up.wasPressedThisFrame==true) focus=(focus+5)%6;
                if(select) Choose(focus);
                return;
            }
            if(k?.pKey.wasPressedThisFrame==true || g?.startButton.wasPressedThisFrame==true)
            {
                paused=!paused;
                Time.timeScale=paused?0:1;
                input=default;
                return;
            }
            if(paused) return;
            if(stage==Stage.Result && select)
            {
                if(!paid) { Pay(); if(!paid) return; }
                Garage();return;
            }
            if(k?.gKey.wasPressedThisFrame==true || g?.dpad.up.wasPressedThisFrame==true) { Garage();return; }
            if(k?.tKey.wasPressedThisFrame==true || g?.buttonWest.wasPressedThisFrame==true) { Grid(sprint);return; }
            if((k?.fKey.wasPressedThisFrame==true || g?.selectButton.wasPressedThisFrame==true) && stage!=Stage.Roam)
            { Free();return; }
            if(stage==Stage.Roam && Vector3.Distance(player.Centre,QuayStreets.Pos(QuayStreets.Bay))<9 && player.Speed<2)
            { Garage();return; }
            input=HandlingLab.ReadPedals(k,g);
            reset|=k?.rKey.wasPressedThisFrame==true || g?.buttonNorth.wasPressedThisFrame==true;
            if(k?.f3Key.wasPressedThisFrame==true)
            {
                debug=!debug;
                streets.Select(sprint,debug);
            }
        }

        void Pay()
        {
            if(paid || !human.Done) return;
            paid=save.Commit(Data.Finish(attemptId,sprint,place,Mathf.Max(1,Mathf.RoundToInt(human.Finish*1000))));
        }

        RoadPoint Recover(LapProgress progress,TrainingCar car)
        {
            var at=Point(progress.Passed*25);
            float best=-1,lane=0;
            for(int x=-7;x<=7;x+=2)
            {
                Vector3 p=QuayStreets.Pos(at.Lane(x));
                float gap=car==player?10000:(player.Centre-p).sqrMagnitude;
                foreach(var b in bots)
                    if(b.Car!=car && !b.Progress.Done) gap=Mathf.Min(gap,(b.Car.Centre-p).sqrMagnitude);
                if(gap>best) {best=gap;lane=x;}
            }
            var spot=progress.Recover(lane);
            Place(car,spot);
            return spot;
        }

        void FixedUpdate()
        {
            if(!player || ended || paused) return;
            float dt=Time.fixedDeltaTime;
            if(stage==Stage.Garage || stage==Stage.Result)
            {
                player.Apply(default,true);
                return;
            }
            if(stage==Stage.Roam)
            {
                if(reset || player.Centre.y < -2) {Place(player,QuayRoute.At(-5));reset=false;yaw=0;}
                player.Apply(input,false);
                return;
            }
            if(stage==Stage.Grid)
            {
                player.Apply(default,true);
                foreach(var b in bots) b.Car.Apply(default,true);
                int count=Mathf.CeilToInt(countdown);
                countdown-=dt;
                if(countdown<=0) stage=Stage.Live;
                if(count!=Mathf.CeilToInt(countdown)) sound.Signal(countdown<=0);
                reset=false;
                return;
            }
            clock+=dt;
            if(Check && clock>300) { Fail("timeout");return; }
            if(Journey) AutoDrive();
            if(reset || player.Centre.y < -2)
            {
                previous=Recover(human,player);
                yaw=QuayStreets.Facing(previous).eulerAngles.y;
                hold=.3f; reset=false;
            }
            var now=Pose(player);
            if(!Check)
            {
                int before=human.Passed;
                human.Sample(previous,now,clock,dt);
                if(before!=human.Passed && human.Passed%8==0) sound.Signal(human.Done);
                streets.Mark(human.Target);
                var tangent=Point(human.Distance);
                wrongWay=tangent.FX*(now.X-previous.X)+tangent.FZ*(now.Z-previous.Z)<-3*dt;
            }
            previous=now;
            hold-=dt;
            player.Apply(input,Check || hold>0 || human.Done);
            place=1;
            int done=0;
            foreach(var b in bots)
            {
                if(!b.Progress.Done) RivalStep(b,dt);
                if(b.Progress.AheadOf(human)) place++;
                if(b.Progress.Done) done++;
            }
            if(Check && done==3)
            {
                attempts++;
                Debug.Log($"QUAY FINISH run={attempts} seconds={clock:F2} recoveries=0");
                Free();
                if(streets.Event.activeSelf || System.Array.Exists(bots,b=>b.Car.gameObject.activeSelf)) { Fail("cleanup");return; }
                if(attempts>=12) { ended=true; Debug.Log("QUAY CHECK PASS");Application.Quit(0); }
                else Grid(attempts>=10);
            }
            else if(human.Done)
            {
                stage=Stage.Result;
                foreach(var b in bots) b.Car.gameObject.SetActive(false);
                Pay();
            }
        }

        void RivalStep(Bot b,float dt)
        {
            var p=Pose(b.Car);
            var lap=b.Progress;
            lap.Sample(b.Previous,p,clock,dt);
            b.Previous=p;
            if(lap.Done) { b.Car.gameObject.SetActive(false);return; }
            if(lap.Distance>b.Furthest+2) { b.Furthest=lap.Distance; b.LastAdvance=clock; }
            if(lap.Missed || clock-b.LastAdvance>8 || b.Car.Centre.y < -2)
            {
                if(Check) { Fail("AI at "+lap.Distance);return; }
                b.Previous=Recover(lap,b.Car);
                b.LastAdvance=clock;
                b.Furthest=lap.Distance;
                return;
            }
            float lane=b.Lane;
            float gap=p.Along(player.Centre.x,player.Centre.z);
            if(!Check && gap>0 && gap<25 && Mathf.Abs(p.Across(player.Centre.x,player.Centre.z))<2.5f)
                lane=lane<0?-2:0;
            b.Car.Apply(QuayRoute.Pursuit(p,lap.Distance,b.Car.ForwardSpeed,lane,sprint,b.Top),false);
        }

        void Fail(string reason)
        {
            ended=true;
            Debug.LogError("QUAY CHECK FAILED "+reason);
            Application.Quit(4);
        }

        void LateUpdate()
        {
            if(!player || paused) return;
            var t=player.transform;
            if(stage==Stage.Garage)
            {
                transform.position=t.position+new Vector3(6,2.2f,4.6f);
                transform.LookAt(t.position+new Vector3(0,.36f,-1.8f));
                return;
            }
            yaw=Mathf.LerpAngle(yaw,t.eulerAngles.y,1-Mathf.Exp(-8*Time.deltaTime));
            var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            var focus=t.position+Vector3.up;
            var arm=Vector3.up*1.85f-forward*(7.25f+Mathf.Min(1.4f,player.Speed*.04f));
            if(Physics.SphereCast(focus,.22f,arm.normalized,out var hit,arm.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                arm=arm.normalized*Mathf.Max(.2f,hit.distance-.15f);
            transform.position=focus+arm;
            transform.LookAt(focus+forward*4.2f-Vector3.up*.45f);
        }

        void OnDestroy()
        {
            if(paused || Journey || Check) Time.timeScale=1;
            if(oldStep>0) Time.fixedDeltaTime=oldStep;
            if(Check) { Application.targetFrameRate=oldCap; QualitySettings.vSyncCount=oldSync; }
            sound?.Dispose();
            streets?.Dispose();
        }
    }
}
