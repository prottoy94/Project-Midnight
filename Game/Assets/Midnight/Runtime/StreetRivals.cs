using System;
using UnityEngine;

namespace Midnight
{
    // The nine drivers of the three crews. In races they wear their own cars over an equal engine.
    // On the street they drive them as they are.
    public sealed class StreetRival
    {
        public readonly string Id,Name,Crew,Hello;
        public readonly int Car,Level;      // Level 1 to 3, drawn as stars
        public readonly ulong Build;
        public readonly string Tone;
        // Top speed they hold in a duel, in metres a second, and how late they brake.
        public readonly float Top,Pace;
        public string Record=>"duel-"+Id;

        StreetRival(string name,int crew,int car,int level,string tone,float top,float pace,string hello,params (int slot,int option)[] parts)
        {
            Name=name;Id=name.ToLowerInvariant();Crew=GarageBook.Current.crews[crew];Car=car;Level=level;Tone=tone;Top=top;Pace=pace;Hello=hello;
            foreach(var (slot,option) in parts) Build=GarageBook.With(Build,slot,option);
        }

        static StreetRival[] all;
        // In the order of QuayRace.Drivers. Saves name them by Id.
        public static StreetRival[] All=>all??=new[]
        {
            new StreetRival("Nori",0,0,1,"3AABEB",39,.90f,"The Kite goes where I look.",
                (GarageBook.Livery,2),(GarageBook.Front,1),(GarageBook.Aero,1)),
            new StreetRival("Kai",0,3,1,"B78AF4",38,.92f,"Quiet car. Loud driver.",
                (GarageBook.Finish,2),(GarageBook.Rims,3),(GarageBook.Glow,2)),
            new StreetRival("Lin",0,1,2,"E4DA74",42,.95f,"Follow my tail lamps, if you can.",
                (GarageBook.Livery,6),(GarageBook.Sides,1),(GarageBook.Aero,1),(GarageBook.Tyres,1)),
            new StreetRival("Rei",1,2,2,"F34363",43,.96f,"Four driven wheels and no patience.",
                (GarageBook.Finish,1),(GarageBook.Livery,1),(GarageBook.Rims,5)),
            new StreetRival("Jade",1,1,2,"FF9639",43,.97f,"I know every bend of the ridge.",
                (GarageBook.Finish,3),(GarageBook.Front,2),(GarageBook.Aero,2),(GarageBook.Tyres,1),(GarageBook.Engine,1)),
            new StreetRival("Mako",1,4,2,"EFD8AF",44,.95f,"You will not hear me coming.",
                (GarageBook.Livery,3),(GarageBook.Second,1),(GarageBook.Rims,6)),
            new StreetRival("Sol",2,2,3,"923FEC",46,1,"The crown is not for sale.",
                (GarageBook.Finish,2),(GarageBook.Front,2),(GarageBook.Aero,2),(GarageBook.Tyres,2),(GarageBook.Engine,1),(GarageBook.Brakes,1)),
            new StreetRival("Kei",2,4,3,"43DDCA",46,1.02f,"One gear is all I need.",
                (GarageBook.Livery,4),(GarageBook.Second,1),(GarageBook.Sides,2),(GarageBook.Tyres,2),(GarageBook.Brakes,1)),
            new StreetRival("Rin",2,5,3,"B0D5FF",47,1.04f,"Try to keep me in sight.",
                (GarageBook.Finish,4),(GarageBook.Front,2),(GarageBook.Aero,2),(GarageBook.Glow,1),(GarageBook.Tyres,1))
        };
    }

    // A speed camera over a road of the city. Anyone may drive through it at any time in free drive.
    public sealed class SpeedCamera
    {
        // Kilometres an hour for one, two and three stars.
        public static readonly int[] Marks={110,140,170};
        public readonly string Id,Name;
        public readonly Street Road;
        public readonly float Along,Half;
        public readonly Vector3 At,Way;
        public string Record=>"cam-"+Id;
        public static int Stars(int speed) { int n=0;foreach(int mark in Marks) if(speed>=mark) n++;return n; }

        SpeedCamera(string id,string name,string road,float along)
        {
            Id=id;Name=name;
            Road=CityRoads.Between(road[0],road[1]);
            Along=road[0]==Road.Id[0]?along:Road.Line.Length-along;
            At=Road.Line.At(Along);Way=Road.Line.Forward(Along);
            Half=MarketRoad.Width(Road,Along);
        }

        // True when the way between two points leads through the gate. Either direction counts.
        public bool Between(Vector3 from,Vector3 to)
        {
            float a=Vector3.Dot(from-At,Way),b=Vector3.Dot(to-At,Way);
            if(a<0==b<0 || Mathf.Abs(a)>12 || Mathf.Abs(b)>12) return false;
            var p=Vector3.Lerp(from,to,a/(a-b))-At;
            return Mathf.Abs(p.y)<4 && Mathf.Abs(Vector3.Dot(p,Vector3.Cross(Vector3.up,Way).normalized))<Half+1;
        }

        static SpeedCamera[] all;
        public static SpeedCamera[] All=>all??=new[]
        {
            new SpeedCamera("glass","Glass Mile","EF",480),
            new SpeedCamera("docks","South Docks","HI",500),
            new SpeedCamera("sky","Skyway","DF",1345),
            new SpeedCamera("tunnel","Ferry Tunnel","GI",1365),
            new SpeedCamera("canal","Canal Road","GL",1360),
            new SpeedCamera("marina","Marina Front","RT",870),
            new SpeedCamera("cargo","Cargo Road","WV",1070),
            new SpeedCamera("cedar","Cedar Climb","NA",965),
            new SpeedCamera("phoenix","Phoenix Road","4L",1000),
            new SpeedCamera("lantern","Lantern Hills","25",1985),
            new SpeedCamera("moon","Moon Terrace","68",555),
            new SpeedCamera("reactor","Reactor Quay","ΔΨ",785)
        };
    }

    // Rivals who cruise the city, the flash of the lights that calls them out, and the duel.
    public sealed partial class QuayRace
    {
        // How close the player has to be to call somebody out, and how far they may drift apart meanwhile.
        const float Reach=45,Lost=130;
        sealed class Cruiser
        {
            public int Who=-1;
            public float Next;
            public TrafficCar Car;
        }
        readonly Cruiser[] cruisers={new Cruiser(),new Cruiser()};
        // Checks drive without rivals about, except the one that looks at them.
        bool wandering;
        int duel=-1;                // the rival of this duel, or -1
        int asked=-1;               // the cruiser who was called
        int called=-1;              // the last one who raced, so that somebody else comes next
        float answer;
        int draw;
        Vector3 behind;             // where the car was in the last picture
        string noteHead="",noteBody="";
        float noteUntil;

        bool Cruising=>traffic!=null && stage==Stage.Roam && (!Journey || wandering);
        StreetRival Rival(int i)=>StreetRival.All[duel>=0?duel:CrewIndex+i];
        string Name(int racer)=>racer==0?"You":Rival(racer-1).Name;
        float PaceNow=>duel>=0?StreetRival.All[duel].Pace:book.pace[difficulty];

        void Note(string head,string body,float seconds=3.2f)
        {
            noteHead=head;noteBody=body;
            noteUntil=Time.unscaledTime+seconds;
        }

        // The cruiser the player could call now, or -1.
        int Callable()
        {
            if(!Cruising || paused || asked>=0) return -1;
            int best=-1;
            float least=Reach*Reach;
            for(int i=0;i<cruisers.Length;i++)
            {
                var c=cruisers[i];
                if(c.Who<0 || !c.Car || !c.Car.Shown || c.Car.Free) continue;
                var gap=c.Car.Centre-player.Centre;
                if(Mathf.Abs(gap.y)<6 && gap.sqrMagnitude<least) { least=gap.sqrMagnitude;best=i; }
            }
            return best;
        }

        bool CallOut()
        {
            int i=Callable();
            if(i<0) return false;
            asked=i;
            answer=Time.time+1.7f;
            flashed=Time.time;
            sound.Signal(true);
            return true;
        }

        // Two short pulses of high beam on the road ahead. Softer and only one when flashes are turned off.
        float flashed=-9;
        static readonly int FlashId=Shader.PropertyToID("_MidnightFlash");
        bool beaming;
        void FlashStep()
        {
            float t=Time.time-flashed;
            float power=t<0 || t>.62f?0:Preferences.still?Mathf.Sin(t/.62f*Mathf.PI)*5:t<.2f || t>.4f && t<.6f?15:0;
            if(power==0 && !beaming) return;
            beaming=power>0;
            Shader.SetGlobalFloat(FlashId,power);
        }

        void CruiseStep()
        {
            if(!Cruising) return;
            for(int i=0;i<cruisers.Length;i++)
            {
                var c=cruisers[i];
                if(c.Who>=0)
                {
                    if(!c.Car || !c.Car.Driver.Active || c.Car.Driver.Guest!=i) Part(i,8);
                    continue;
                }
                if(Time.time<c.Next || !traffic.Open) continue;
                c.Next=Time.time+.7f;
                int who=Newcomer();
                c.Car=traffic.Invite(i);
                if(!c.Car) continue;
                c.Who=who;
                var rival=StreetRival.All[who];
                bots[i].Car.gameObject.SetActive(false);
                bots[i].Car.Configure(streets.Kit,rival.Car,rival.Build,rival.Tone);
            }
            if(asked<0) return;
            var one=cruisers[asked];
            if(one.Who<0 || one.Car.Free || (one.Car.Centre-player.Centre).sqrMagnitude>Lost*Lost)
            {
                Note(one.Who<0?"The rival":StreetRival.All[one.Who].Name,"is gone");
                asked=-1;
                return;
            }
            // Both indicators are the answer.
            one.Car.Driver.Signal=2;
            if(Time.time>=answer) Accept(one);
        }

        int invited=-1;             // a check asks for this one
        int Newcomer()
        {
            int who;
            if(invited>=0) return invited;
            do who=UnityEngine.Random.Range(0,StreetRival.All.Length);
            while(who==called || Array.Exists(cruisers,c=>c.Who==who));
            return who;
        }

        void Part(int i,float wait)
        {
            cruisers[i].Who=-1;
            cruisers[i].Car=null;
            cruisers[i].Next=Time.time+wait;
            if(asked==i) asked=-1;
            if(stage==Stage.Roam) bots[i].Car.gameObject.SetActive(false);
        }

        // Nobody cruises while a race is on or the car is indoors.
        void PartAll(float wait)
        {
            for(int i=0;i<cruisers.Length;i++) Part(i,wait+i*9);
            traffic?.Dismiss();
            foreach(var b in bots) b?.Car.Carry(false);
        }

        void Accept(Cruiser one)
        {
            var d=one.Car.Driver;
            var way=d.Crossing?d.Move.To:d.Way;
            StartDuel(one.Who,way.Start,way.End,draw++*7919+one.Who);
        }

        void StartDuel(int who,char from,char to,int seed)
        {
            asked=-1;
            var course=DuelRoute.Draw(StreetRival.All[who].Name,from,to,seed);
            if(course==null) { Note(StreetRival.All[who].Name,"says not here");return; }
            called=duel=who;
            Begin(course,true);
        }

        // The same race once more, from the same line.
        void Again()
        {
            if(duel>=0) Begin(route,true); else Grid(selected,quick);
        }

        // Once a picture, after the traffic: the rival's own car takes the place of the traffic car.
        void CarryCruisers(float dt)
        {
            if(!Cruising) return;
            for(int i=0;i<cruisers.Length;i++)
            {
                var c=cruisers[i];
                var car=bots[i].Car;
                bool here=c.Who>=0 && c.Car && c.Car.Shown;
                if(car.gameObject.activeSelf!=here) car.gameObject.SetActive(here);
                if(!here) continue;
                car.Carry(true);
                var t=c.Car.transform;
                car.Ride(t.position-t.up*TrafficShapes.Lift,t.rotation*c.Car.Lean,c.Car.Velocity,c.Car.Steer,c.Car.Driver.Braking || c.Car.Free,dt);
            }
        }

        // ---- Speed cameras of the city ---------------------------------------------

        void CameraStep()
        {
            var here=player.Centre;
            var from=behind;
            behind=here;
            if((here-from).sqrMagnitude>100) return;
            foreach(var camera in SpeedCamera.All)
            {
                if(!camera.Between(from,here)) continue;
                int speed=Mathf.RoundToInt(player.Speed*3.6f),best=Data.Best(camera.Record);
                scores.TryGetValue(camera.Record,out int waiting);
                best=Mathf.Max(best,waiting);
                if(speed>best) scores[camera.Record]=speed;
                Note(Sign.Number(speed)+" km/h",speed>best?best==0?"First picture at "+camera.Name:"New best at "+camera.Name:
                    "Best "+best+" at "+camera.Name,4);
                caught=speed;
                caughtUntil=noteUntil;
                sound.Signal(speed>best);
            }
        }
        int caught;
        float caughtUntil;
        // Pictures that wait to be written, like the places that were found.
        readonly System.Collections.Generic.Dictionary<string,int> scores=new System.Collections.Generic.Dictionary<string,int>();
    }
}
