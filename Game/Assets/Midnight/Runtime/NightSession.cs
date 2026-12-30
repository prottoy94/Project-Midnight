using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        static NightOptions Preferences=>NightOptions.Current;
        static readonly string[] Filters={"All events","Open","Sprints","Circuits","Time trials","Crew races","Cleared","Outer roads","Special rules"};
        static readonly string[] Rules={"Race","Knockout","Countdown","Speed cameras","Duel"};
        static readonly string[] RuleHelp={"","The last car over the line leaves after every lap.","Every junction adds time. Do not run out of it.",
            "The highest total from all cameras wins.","Finish first or pull 200 m ahead."};
        static string RuleName(Course c)=>c.Spec.Rule!=RaceRule.Race?Rules[(int)c.Spec.Rule]:c.Trial?"Time trial":c.Spec.format;
        // A time, or the sum of speeds where that is what counts.
        static string Result(EventSpec spec,int value)=>spec.Points?Sign.Number(value)+" km/h":TimeLabel(value);
        int filter,zone=-1;
        float nextZone,radioUntil;
        readonly List<int> visible=new List<int>();
        int CrewIndex=>Mathf.Min(2,selected/4)*3;

        void Filter(int change)
        {
            // Always permit a return to All. Skip unavailable groups on a fresh career.
            do
            {
                filter=change==0?0:(filter+change+Filters.Length)%Filters.Length;
                visible.Clear();
                for(int i=0;i<routes.Length;i++)
                    if(Matches(routes[i],i)) visible.Add(i);
            } while(visible.Count==0);
            if(!visible.Contains(selected)) selected=visible[0];
        }
        bool Matches(Course c,int i)
        {
            if(!quick && i>=12) return false;
            switch(filter)
            {
                case 1:return !quick && Data.Lock(i)=="";
                case 2:return c.Spec.format=="Sprint";
                case 3:return c.Circuit;
                case 4:return c.Trial;
                case 5:return i<12 && i%4==3;
                case 6:return !quick && Data.Qualified(i);
                case 7:return quick && i>=12;
                case 8:return quick && c.Spec.Rule!=RaceRule.Race;
                default:return true;
            }
        }
        void StepEvent(int change)
        {
            selected=visible[(visible.IndexOf(selected)+visible.Count+change)%visible.Count];
        }
        void AudioStep()
        {
            float gap=100,pan=0;
            if(!InBay && Time.unscaledTime>=nextZone)
            {
                nextZone=Time.unscaledTime+.28f;
                var road=CityRoads.Closest(player.Centre,out _);
                zone=NightDistrict.Zone(road.Id);
            }
            bool driving=stage==Stage.Live || stage==Stage.Grid;
            for(int i=0;driving && i<Rivals;i++)
            {
                var b=bots[i];
                if(b.Progress.Done || contest.Gone(i+1)>0) continue;
                Vector3 delta=b.Car.Centre-player.Centre;
                if(delta.sqrMagnitude<gap*gap)
                {
                    gap=delta.magnitude;
                    pan=Vector3.Dot(delta,player.transform.right);
                }
            }
            if(stage==Stage.Roam) traffic?.Hear(player.Centre,player.transform.right,ref gap,ref pan);
            // The canopy of the garage takes the edge off the rain.
            sound.Weather(streets.Weather.Heard*(InBay?.6f:1),streets.Weather.Now.Wet);
            sound.Mix(player,Data.Volume,InBay || stage==Stage.Result,input.Forward,zone,gap,pan,paused);
        }

        void Assist()
        {
            if(stage!=Stage.Live || (!Preferences.steerHelp && !Preferences.brakeHelp) ||
                input.Back>.05f || input.Handbrake || player.ForwardSpeed<4 || wrongWay || human.Missed) return;
            var guide=route.Drive(player.Centre,player.transform.forward,human.Distance,player.ForwardSpeed,-2.8f,43,.93f);
            float correction=Preferences.steerHelp?Mathf.Clamp(guide.Steer,-1,1)*.38f*(1-Mathf.Abs(input.Steer)):0;
            float brake=Preferences.brakeHelp?Mathf.Clamp(guide.Back,0,.64f):0;
            input=new DriverCommand(input.Steer+correction,brake>.02f?0:input.Forward,brake,false,input.Boost);
        }

        void ShadowStep()
        {
            for(int i=0;i<3;i++)
            {
                var rival=bots[i].Car;
                // Where the car is drawn. The physics body can be half a metre ahead of it.
                Vector3 p=rival.transform.position;
                Shader.SetGlobalVector(i==0?"_PaceA":i==1?"_PaceB":"_PaceC",
                    rival.gameObject.activeSelf?new Vector4(p.x,p.y,p.z,rival.transform.eulerAngles.y*Mathf.Deg2Rad):Vector4.zero);
            }
        }
    }
}
