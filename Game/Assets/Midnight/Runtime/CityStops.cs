using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // What the driver can do without leaving the street: find places, accept a race
    // where the car stands, visit a shop and come back to the same spot.
    public sealed partial class QuayRace
    {
        CityPlace shop;             // the shop the car stands in
        CityPlace near;             // the place the car is at
        bool street;                // the race began on the street
        Vector3 originAt,originWay;
        int offer;
        float lookAt,stopped,saveAt,foundUntil;
        string foundName="",foundKind="";
        readonly List<string> unsaved=new List<string>();

        bool Known(CityPlace place)=>place.Kind==PlaceKind.Start || unsaved.Contains(place.Record) || Data.Best(place.Record)>0;
        bool Offering=>stage==Stage.Roam && !planning && near!=null && near.Events!=null && stopped>.45f;
        // Career races pay from the street too, once they are open.
        bool Paying(int race)=>race<12 && Data.Lock(race)=="";

        void StreetStep()
        {
            if(stage!=Stage.Roam || paused) { stopped=0;return; }
            float dt=Time.deltaTime;
            stopped=player.Speed<2?stopped+dt:0;
            if(Time.unscaledTime>=lookAt)
            {
                lookAt=Time.unscaledTime+.1f;
                Look();
                streets.Attend(player.Centre);
                Arrows();
            }
            // Writing the file takes a moment, so it waits until the car stands still.
            if(unsaved.Count+scores.Count>0 && stopped>1 && Time.unscaledTime>=saveAt) Keep();
            if(near?.Kind==PlaceKind.Shop && stopped>.3f) VisitShop(near);
        }

        void Look()
        {
            var here=player.Centre;
            CityPlace found=null;
            foreach(var place in CityPlaces.All)
            {
                var gap=place.At-here;
                if(Mathf.Abs(gap.y)>14 || gap.sqrMagnitude>CityPlaces.Sight*CityPlaces.Sight) continue;
                if(!Known(place))
                {
                    unsaved.Add(place.Record);
                    foundName=place.Name;
                    foundKind=place.Kind==PlaceKind.Meet?"New meet":"New shop";
                    foundUntil=Time.unscaledTime+6;
                    sound.Signal(true);
                }
                if(place.Holds(here)) found=place;
            }
            if(found!=near) { near=found;offer=0; }
        }

        // Lit arrows on the road show the way through the next junction, or to the place beside it.
        char ledFrom='-',ledNode='-',ledTo='-';
        Goal ledGoal;
        void Arrows()
        {
            string path=trip.Path;
            bool rim=destination.Place!=null && destination.Road==null;
            char from='-',node='-',to='-';
            if(!string.IsNullOrEmpty(path) && !trip.Arrived && !trip.Behind)
            {
                int i=trip.AtJunction?0:1;
                if(path.Length>i) node=path[i];
                if(path.Length>i+1) to=path[i+1];
                if(i==1) from=path[0];
            }
            if(node=='-' || to=='-' && !(rim && node==destination.Node))
            {
                if(ledNode!='-') { streets.LeadOff();ledNode='-'; }
                return;
            }
            // Inside the junction the arrows stay as they are, unless the way out changes.
            if(node==ledNode && to==ledTo && ledGoal==destination && (from==ledFrom || from=='-')) return;
            ledFrom=from;ledNode=node;ledTo=to;ledGoal=destination;
            streets.Lead(from,node,to,to=='-'?destination.Place:null);
        }

        // Puts new finds into the save.
        void Keep()
        {
            if(unsaved.Count+scores.Count==0 || save==null || Data==null) return;
            var next=Data;
            foreach(var record in unsaved) next=next.Record(record,1);
            foreach(var pair in scores) next=next.Raise(pair.Key,pair.Value);
            if(next==Data || save.Commit(next)) { unsaved.Clear();scores.Clear(); }
            // A disk that refuses is asked again later, not at every stop.
            else saveAt=Time.unscaledTime+20;
        }

        bool OfferControls(bool left,bool right,bool pace,bool select)
        {
            if(!Offering) return false;
            int n=near.Events.Length;
            if(select) { AcceptOffer(offer);return true; }
            if(pace) { difficulty=(difficulty+1)%3;sound.Signal();return true; }
            if(n<2 || !(left || right)) return false;
            offer=(offer+n+(left?-1:1))%n;
            sound.Signal();
            return true;
        }

        void AcceptOffer(int row)
        {
            int race=near.Events[row];
            sound.Signal();
            Grid(race,!Paying(race));
        }

        void Remember()
        {
            street=true;
            originWay=Vector3.ProjectOnPlane(player.transform.forward,Vector3.up);
            if(originWay.sqrMagnitude<.01f) originWay=Vector3.forward;
            originWay.Normalize();
            var here=player.Centre;
            // A car that fell off the road or lies on its side comes back on the nearest street.
            if(player.transform.up.y>.6f && Physics.Raycast(here,Vector3.down,out var floor,3) && floor.normal.y>.9f) { originAt=floor.point;return; }
            var road=CityRoads.Closest(here,out float m);
            var way=road.Line.Forward(m);
            originWay=Vector3.Dot(way,originWay)<0?-way:way;
            originAt=road.Line.At(m);
        }

        void ReturnToStreet()
        {
            street=false;
            StreetAgain(originAt,originWay);
        }

        void StreetAgain(Vector3 at,Vector3 way)
        {
            RestoreCar();
            Free();
            Place(player,at,way);
            yaw=Quaternion.LookRotation(way).eulerAngles.y;
            streets.Weather.Cut();
            framed=false;
            stopped=0;
        }

        void VisitShop(CityPlace place)
        {
            Keep();
            traffic?.Close();
            input=default;
            near=null;
            shop=place;
            framed=false;
            table=Views[0].Turn;
            RestoreCar();
            EnterShop(false);
            table=Wanted.Turn;
            sound.Signal();
        }

        // The car waits outside, facing the junction.
        void LeaveShop()
        {
            var place=shop;
            shop=null;
            // Behind an island the way out leads along it.
            StreetAgain(place.At+place.Face*17,CrossingLayout.Behind(place)?Vector3.Cross(Vector3.up,place.Face):place.Face);
            sound.Signal();
        }

        static string Pace(Course c,int difficulty)=>c.Trial?"Solo run":Difficulty[difficulty]+" rivals";

        void OfferCard()
        {
            int n=near.Events.Length;
            float h=122+n*34;
            Sign.Panel(26,142,372,h,14,.94f);
            var line=near.Colour;
            Sign.Box(44,160,6,26,3,line);
            Sign.Fit(62,174,near.Kind==PlaceKind.Start?n>1?"Races from here":"Race from here":near.Name,25,316,Sign.White,-1,5.6f);
            for(int i=0;i<n;i++)
            {
                int race=near.Events[i];
                var spec=routes[race].Spec;
                float y=196+i*34;
                bool on=i==offer;
                if(Sign.Over(38,y,348,31)) offer=i;
                bool hit=Sign.Row(38,y,348,31,on,700+i,out var text,out var value);
                Sign.Box(46,y+5,40,21,5,LineOf(spec.path));
                Sign.Text(66,y+15.5f,spec.id,14,Sign.Ink,0,6);
                Sign.Fit(96,y+15.5f,spec.title,18,176,text);
                if(race<12 && !Paying(race)) Padlock(372,y+15,value);
                else if(race<12 && Data.Qualified(race)) Tick(371,y+15,13,value);
                Sign.Text(race<12?356:376,y+16,spec.Rule==RaceRule.Race?spec.format:Rules[(int)spec.Rule],15,value,1);
                if(hit) { offer=i;AcceptOffer(i);return; }
            }
            var c=routes[near.Events[offer]];
            float at=214+n*34;
            int best=Data.Best(c.Spec.RecordKey);
            Sign.Text(46,at,Km(c.Total),17,Sign.White);
            Sign.Text(212,at,Pace(c,difficulty),17,Sign.White,0);
            Sign.Text(378,at,best>0?Result(c.Spec,best):c.Spec.Points?"No score yet":"No time yet",17,best>0?Sign.Amber:Sign.Mist,1);
            string locked=near.Events[offer]<12?Data.Lock(near.Events[offer]):"";
            at+=30;
            if(locked!="") { Sign.Fit(46,at,"Quick race for now. Career: "+locked,15,332,Sign.Mist);return; }
            float x=Hint(42,at,"Enter","A","Start",Sign.White,15);
            if(n>1) x=Hint(x,at,"Left Right","Left Right","Choose",Sign.Mist,15);
            if(!c.Trial && PaceKey) Hint(x,at,"C","Down","Rivals",Sign.Mist,15);
        }
        // C belongs to the card unless the driver gave it another job.
        static bool PaceKey=>System.Array.IndexOf(Preferences.keys,UnityEngine.InputSystem.Key.C)<0;

        // A short line below the direction sign.
        void StreetNote()
        {
            string head="",body="";
            int close=Callable();
            if(Time.unscaledTime<foundUntil) { head=foundKind;body=foundName; }
            else if(Time.unscaledTime<noteUntil) { head=noteHead;body=noteBody; }
            else if(asked>=0) { head=StreetRival.All[cruisers[asked].Who].Name;body=StreetRival.All[cruisers[asked].Who].Hello; }
            else if(close>=0 && !Offering)
            {
                var rival=StreetRival.All[cruisers[close].Who];
                head=rival.Name+", "+GarageBook.Current.cars[rival.Car].name;
                body=(gamepad?"Down":"Enter")+" to flash your lights";
            }
            else if(near!=null && near.Events!=null && !Offering)
            {
                var first=routes[near.Events[0]].Spec;
                head=near.Kind==PlaceKind.Meet?near.Name:first.title+(near.Events.Length>1?$" and {near.Events.Length-1} more":"");
                body="Stop here to race";
            }
            else if(near?.Kind==PlaceKind.Shop) { head=near.Name;body="Stop to go in"; }
            NoteBar(head,body);
        }
        static void NoteBar(string head,string body)
        {
            if(head=="") return;
            float a=SignFont.Measure(head)*.2f,b=SignFont.Measure(body)*.18f,w=a+b+60,x=640-w*.5f;
            Sign.Slab(x,104,w,38,9);
            Sign.Text(x+20,123,head,20,Sign.Amber);
            Sign.Text(x+w-20,123,body,18,Sign.White,1);
        }

        // Small drawings for the maps, so a shop never looks like a stop.
        static void PlaceMark(CityPlace place,float x,float y,float s,Color32 back,Color32 ink)
        {
            if(place.Kind==PlaceKind.Shop)
            {
                Sign.Box(x-s,y-s,s*2,s*2,s*.4f,back,Sign.Ink,0,1.4f);
                // A spanner.
                Sign.Line(x-s*.5f,y+s*.5f,x+s*.12f,y-s*.12f,s*.34f,ink);
                Sign.Arc(x+s*.3f,y-s*.3f,s*.42f,s*.26f,0,270,ink);
                return;
            }
            Sign.Disc(x,y,s,back,Sign.Ink,1.4f);
            if(place.Kind==PlaceKind.Start)
            {
                // A small flag.
                Sign.Line(x-s*.3f,y+s*.56f,x-s*.3f,y-s*.56f,s*.18f,ink);
                Sign.Box(x-s*.3f,y-s*.58f,s*.86f,s*.62f,s*.08f,ink);
                return;
            }
            // A car from the side.
            Sign.Box(x-s*.66f,y-s*.08f,s*1.32f,s*.4f,s*.16f,ink);
            Sign.Box(x-s*.36f,y-s*.36f,s*.72f,s*.4f,s*.16f,ink);
            Sign.Disc(x-s*.36f,y+s*.34f,s*.17f,ink);Sign.Disc(x+s*.36f,y+s*.34f,s*.17f,ink);
        }
    }
}
