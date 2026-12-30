using System;
using System.Collections.Generic;

namespace Midnight
{
    // How a race is scored. The shape of the route is a separate matter, so that every rule can
    // use sprints and circuits as they are.
    public enum RaceRule { Race, Knockout, Countdown, Cameras, Duel }

    // The judge of one attempt: who is still in, who leads and when it is over. Racer 0 is the player.
    // It reads the progress of the cars and never touches them, so tests can run it without a game.
    public sealed class Contest
    {
        // A duel ends early when one car is this far ahead.
        public const float Lead=200;
        // Seconds that late cars have for their last cameras once the player is home.
        public const float Patience=12;

        public readonly Course Course;
        readonly CityProgress[] racers;
        readonly int[] score,next,last,gone;
        readonly float[] grants;
        int judged,granted;
        float home=-1;

        public RaceRule Rule=>Course.Spec.Rule;
        public bool Over { get; private set; }
        // The player reached the end that the rule asks for. A time or a score may be saved.
        public bool Cleared { get; private set; }
        public int Place { get; private set; }=1;
        // Seconds left in a countdown.
        public float Left { get; private set; }
        // The car that went out in the last step, or -1.
        public int Fallen { get; private set; }=-1;
        // Seconds that the last step added to the clock, and the camera the player just passed.
        public float Added { get; private set; }
        public int Flash { get; private set; }
        public int Still { get; private set; }

        public Contest(Course course,params CityProgress[] racers)
        {
            Course=course;
            this.racers=racers;
            int n=racers.Length;
            score=new int[n];next=new int[n];last=new int[n];gone=new int[n];
            Still=n;
            grants=course.Grants;
            if(Rule==RaceRule.Countdown) { Left=grants[0];granted=1; }
        }

        public int Score(int racer)=>score[racer];
        // The speed at the camera this car passed last.
        public int Caught(int racer)=>last[racer];
        public int Passed(int racer)=>next[racer];
        public int Cameras=>Course.Cameras.Length*Course.Spec.laps;
        // The lap after which a car had to leave, 0 while it is in.
        public int Gone(int racer)=>gone[racer];
        public int LapsJudged=>judged;

        public bool Ahead(int a,int b)
        {
            if(a==b) return false;
            if(gone[a]!=gone[b]) return gone[b]!=0 && (gone[a]==0 || gone[a]>gone[b]);
            if(Rule==RaceRule.Cameras && score[a]!=score[b]) return score[a]>score[b];
            return racers[a].AheadOf(racers[b]);
        }

        // Once in each physics step, after every car's progress. Speeds are in metres a second.
        public void Step(float clock,float dt,float[] speeds)
        {
            Fallen=-1;Flash=0;Added=0;
            if(Over) return;
            var me=racers[0];
            switch(Rule)
            {
                case RaceRule.Knockout:
                    while(judged<Course.Spec.laps && Judge(judged+1)) judged++;
                    if(gone[0]!=0) Over=true;
                    else if(me.Done) Over=Cleared=true;
                    break;
                case RaceRule.Countdown:
                    // Reaching the junction in the last moment counts, so time comes before the check.
                    while(granted<grants.Length && me.Sector>=granted) { Left+=grants[granted];Added+=grants[granted++]; }
                    Left-=dt;
                    if(me.Done) Over=Cleared=true;
                    else if(Left<=0) { Left=0;Over=true; }
                    break;
                case RaceRule.Cameras:
                    bool all=true;
                    for(int i=0;i<racers.Length;i++)
                    {
                        // Each camera counts once, also when a car was put back behind it.
                        while(next[i]<Cameras && racers[i].Distance>=Course.Camera(next[i]))
                        {
                            next[i]++;
                            last[i]=(int)Math.Round(Math.Abs(speeds[i])*3.6f);
                            score[i]+=last[i];
                            if(i==0) Flash=last[i];
                        }
                        all&=racers[i].Done;
                    }
                    if(me.Done && home<0) home=clock;
                    if(home>=0 && (all || clock-home>=Patience)) Over=Cleared=true;
                    break;
                case RaceRule.Duel:
                    float gap=me.Distance-racers[1].Distance;
                    if(me.Done || racers[1].Done || Math.Abs(gap)>=Lead)
                    {
                        Over=true;
                        Cleared=!Ahead(1,0);
                    }
                    break;
                default:
                    if(me.Done) Over=Cleared=true;
                    break;
            }
            Place=1;
            for(int i=1;i<racers.Length;i++) if(Ahead(i,0)) Place++;
        }

        // The last car over the line at the end of a lap is out. True once that lap is decided.
        bool Judge(int lap)
        {
            int gates=lap*Course.Gates,behind=0,late=-1;
            float worst=float.MinValue;
            for(int i=0;i<racers.Length;i++)
            {
                if(gone[i]!=0) continue;
                if(racers[i].Passed<gates) { behind++;late=i; }
                else if(behind==0 && racers[i].LapClock(lap)>worst) { worst=racers[i].LapClock(lap);late=i; }
            }
            if(behind>1 || Still<2) return false;
            gone[late]=lap;
            Fallen=late;
            Still--;
            return true;
        }
    }

    // A route for two, from the road where they met to somewhere worth driving to.
    public static class DuelRoute
    {
        public const float Least=2200,Most=4300;

        // Tries random ways on from the road until one is long enough and drivable. The same seed
        // always gives the same route. Null when the road leads nowhere, which no road of the city does.
        public static Course Draw(string title,char from,char to,int seed)
        {
            var dice=new Random(seed);
            for(int turn=0;turn<2;turn++)
            {
                for(int attempt=0;attempt<60;attempt++)
                {
                    string path=""+from+to;
                    float length=CityRoads.Between(from,to).Line.Length-Course.Start-36;
                    int wanted=(int)Least+dice.Next((int)(Most-Least)-500);
                    while(length<wanted && path.Length<10)
                    {
                        char at=path[path.Length-1],pick='\0';
                        int ways=0;
                        foreach(var road in CityRoads.Links)
                        {
                            if(road.Id.IndexOf(at)<0) continue;
                            char beyond=road.Id[0]==at?road.Id[1]:road.Id[0];
                            if(path.IndexOf(beyond)>=0 || !QuayRoute.CanAppend(path,beyond)) continue;
                            // One of all possible ways, without a list.
                            if(dice.Next(++ways)==0) pick=beyond;
                        }
                        if(pick=='\0') break;
                        path+=pick;
                        length+=CityRoads.Between(at,pick).Line.Length;
                    }
                    if(length<Least || length>Most) continue;
                    var spec=new EventSpec{id="DUEL",title=title,format="Sprint",rule="Duel",path=path,laps=1,rivals=1};
                    try
                    {
                        spec.Forecast();
                        return QuayRoute.Validate(spec);
                    }
                    // Too steep or too tight to race on. Another way will do.
                    catch(ArgumentException) { }
                }
                (from,to)=(to,from);
            }
            return null;
        }
    }
}
