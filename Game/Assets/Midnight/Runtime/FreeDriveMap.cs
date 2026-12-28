using UnityEngine;
using UnityEngine.InputSystem;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        readonly StreetPlan trip=new StreetPlan();
        Goal destination='G',cursor='G';
        bool planning;
        float navigationAt;
        CityChart chart;
        // The map lists junctions, races, or meets and shops.
        static readonly string[] Layers={"Stops","Races","Meets and shops"};
        static readonly System.Collections.Generic.List<Goal>[] lists=new System.Collections.Generic.List<Goal>[3];
        int layer;
        static System.Collections.Generic.List<Goal> Listed(int layer)
        {
            var list=lists[layer];
            if(list!=null) return list;
            lists[layer]=list=new System.Collections.Generic.List<Goal>();
            if(layer==0) foreach(char id in CityRoads.Ids) list.Add(id);
            else foreach(var place in CityPlaces.All)
                if(place.Kind==PlaceKind.Start==(layer==1)) list.Add(place.Goal);
            return list;
        }
        bool Open(Goal goal)=>goal.Place==null || Known(goal.Place);
        static readonly string[] Difficulty={"Relaxed","Sport","Expert"};

        void PrepareMaps()
        {
            if(Check) return;
            chart=new CityChart();
        }

        void ReleaseMaps()
        {
            chart?.Dispose();
        }

        void Navigation(bool force=false)
        {
            if(!force && Time.unscaledTime<navigationAt) return;
            navigationAt=Time.unscaledTime+.25f;
            // A place that was not found yet keeps its secret, also on the map.
            var goal=planning && Open(cursor)?cursor:destination;
            trip.Follow(player.Centre,player.transform.forward,goal);
            chart.Highlight(null,trip.Path,goal);
        }

        void OpenChart()
        {
            cursor=destination;
            layer=cursor.Place==null?0:cursor.Place.Kind==PlaceKind.Start?1:2;
            planning=true;
            paused=true;
            Time.timeScale=0;
            input=default;
            Navigation(true);
        }

        internal bool BackFromChart()
        {
            if(!planning) return false;
            planning=false;
            paused=false;
            Time.timeScale=1;
            Navigation(true);
            sound.Signal();
            return true;
        }

        void Pick(char node)=>Pick((Goal)node);
        void Pick(Goal goal)
        {
            cursor=goal;
            Navigation(true);
            sound.Signal();
        }

        // Shows another list and starts at its nearest entry.
        void SetLayer(int next)
        {
            layer=next;
            var list=Listed(layer);
            if(list.Contains(cursor)) { sound.Signal();return; }
            Goal best=null;
            float least=float.PositiveInfinity;
            foreach(var goal in list)
            {
                float far=(goal.Spot-player.Centre).sqrMagnitude+(Open(goal)?0:1e9f);
                if(far<least) { least=far;best=goal; }
            }
            Pick(best);
        }

        void ConfirmPoint()
        {
            if(!Open(cursor)) { sound.Signal();return; }
            destination=cursor;
            BackFromChart();
        }

        bool ChartControls(Keyboard k,Gamepad g,bool up,bool down,bool left,bool right,bool select)
        {
            bool toggle=k?.tabKey.wasPressedThisFrame==true || g?.leftShoulder.wasPressedThisFrame==true;
            if(!planning)
            {
                if(paused || !toggle) return false;
                OpenChart();
                return true;
            }
            if(toggle || g?.startButton.wasPressedThisFrame==true) BackFromChart();
            else if(k?.eKey.wasPressedThisFrame==true || g?.rightShoulder.wasPressedThisFrame==true) SetLayer((layer+1)%3);
            else if(k?.qKey.wasPressedThisFrame==true) SetLayer((layer+2)%3);
            else if(select) ConfirmPoint();
            else if(up || down || left || right)
            {
                // Left and right swap between the two columns and keep the row.
                var list=Listed(layer);
                int n=list.Count,rows=(n+1)/2,i=list.IndexOf(cursor);
                bool sides=layer<2;
                int next=up || left && !sides?(i+n-1)%n:down || !sides?(i+1)%n:i<rows?Mathf.Min(i+rows,n-1):i-rows;
                Pick(list[next]);
            }
            return true;
        }

        void WorldMap()
        {
            Sign.Page(20);
            Backdrop();
            Sign.Text(44,52,"City map",42,Sign.White,-1,5.8f);
            Sign.Text(228,57,layer==0?"North is up. Pick a stop and the signs lead you there.":
                layer==1?"Drive to a start and stop between the lit posts.":"Found "+Found()+" of "+Listed(2).Count+". Drive past a place to put it on the map.",19,Sign.Mist);
            var box=new Rect(40,88,752,498);
            Sign.Box(box.x,box.y,box.width,box.height,16,Sign.Mix(Sign.Enamel,Sign.Night,.3f));
            var view=CityChart.Whole(new Rect(box.x+8,box.y+8,box.width-16,box.height-16));
            chart.Draw(view,10,4.6f);
            Sign.Box(box.x,box.y,box.width,box.height,16,Sign.None,Sign.Fade(Sign.White,Sign.Bold?1:.82f),4,1.6f);
            var list=Listed(layer);
            Goal pick=null;
            foreach(char node in CityRoads.Ids)
            {
                var p=view.Plot(CityRoads.Node(node));
                bool stop=trip.Path.IndexOf(node)>=0;
                if(layer>0) { Sign.Disc(p.x,p.y,4.6f,stop?Sign.Route:Sign.Mix(Sign.Enamel,Sign.White,.7f),Sign.Ink,1.4f);continue; }
                bool chosen=cursor.Place==null && node==cursor.Node;
                if(chosen) Sign.Glow(p.x-13,p.y-13,26,26,13,14,Sign.Fade(Sign.Amber,.7f));
                Sign.Disc(p.x,p.y,chosen?13:9.5f,chosen?Sign.Amber:stop?Sign.Route:Sign.White,Sign.Ink,1.8f);
                Sign.Text(p.x,p.y,node.ToString(),chosen?17:12.6f,Sign.Ink,0,6.4f);
                if(Sign.Hit(p.x-14,p.y-14,28,28)) pick=node;
            }
            // The chosen place is drawn last, on top of its neighbours.
            for(int pass=0;layer>0 && pass<2;pass++)
                foreach(var goal in list)
                {
                    bool chosen=goal==cursor;
                    if(chosen!=(pass==1) || !Open(goal)) continue;
                    var p=view.Plot(goal.Spot);
                    float size=chosen?14:layer==1?8.5f:11;
                    if(chosen) Sign.Glow(p.x-size,p.y-size,size*2,size*2,size,14,Sign.Fade(Sign.Amber,.7f));
                    PlaceMark(goal.Place,p.x,p.y,size,chosen?Sign.Amber:goal.Place.Colour,Sign.Ink);
                    if(Sign.Hit(p.x-size,p.y-size,size*2,size*2)) pick=goal;
                }
            // The car, pointing the way it faces.
            var at=view.Plot(player.Centre);
            var f=player.transform.forward;
            var ahead=new Vector2(f.x,-f.z).normalized;
            var side=new Vector2(-ahead.y,ahead.x);
            for(int pass=0;pass<2;pass++)
            {
                float w=pass==0?8:4;
                var tone=pass==0?Sign.Night:Sign.Alert;
                var nose=at+ahead*10;
                foreach(int j in new[]{-1,1})
                {
                    var tail=at-ahead*7+side*(7*j);
                    Sign.Line(nose.x,nose.y,tail.x,tail.y,w,tone);
                    Sign.Line(tail.x,tail.y,at.x-ahead.x*3,at.y-ahead.y*3,w,tone);
                }
            }
            // The key to the lines, one colour for each district.
            for(int i=0;i<NightDistrict.Names.Length;i++)
            {
                float x=52+i%4*188,y=608+i/4*26;
                Sign.Line(x,y,x+22,y,6,Sign.Lines[i]);
                Sign.Text(x+34,y,NightDistrict.Names[i],16,Sign.White);
            }

            // Three lists. The panel tells more about the chosen entry.
            float tab=812;
            for(int i=0;i<Layers.Length;i++)
            {
                float w=i==0?104:i==1?104:204;
                bool on=i==layer,over=Sign.Over(tab,36,w,36);
                Sign.Box(tab,36,w,36,9,on?Sign.White:Sign.Fade(Sign.Plate,over?1:.7f));
                Sign.Text(tab+w*.5f,54.5f,Layers[i],18,on?Sign.Ink:Sign.White,0,on?5.8f:0);
                if(Sign.Hit(tab,36,w,36) && !on) { SetLayer(i);return; }
                tab+=w+8;
            }
            bool open=Open(cursor);
            Sign.Panel(812,88,428,102,16);
            Sign.Fit(836,124,open?cursor.Name:"Not found yet",32,250,Sign.White,-1,5.6f);
            if(open)
            {
                Sign.Text(1216,125,Km(trip.Metres),22,Sign.Amber,1);
                Trip(trip.Path,846,162,360);
            }
            else Sign.Fit(836,162,cursor.Place.Hint,19,380,Sign.Mist);
            int rows=layer==2?list.Count:(list.Count+1)/2;
            float pitch=Mathf.Min(layer==2?34.5f:layer==1?29.5f:25.5f,414f/rows),tall=pitch-(layer==2?3:1.5f),half=tall*.5f;
            for(int i=0;i<list.Count;i++)
            {
                var goal=list[i];
                float x=812+i/rows*217,y=202+i%rows*pitch,wide=layer==2?428:211;
                bool chosen=goal==cursor;
                if(chosen)
                {
                    float power=Sign.Spark(600+i);
                    Sign.Glow(x,y,wide,tall,7,12,Sign.Fade(Sign.Lit,.4f*power));
                    Sign.Box(x,y,wide,tall,7,Sign.Lit);
                }
                else Sign.Box(x,y,wide,tall,7,Sign.Fade(Sign.Plate,goal.Place==null && trip.Path.IndexOf(goal.Node)>=0?.95f:.5f));
                var tone=chosen?Sign.Ink:Sign.White;
                if(layer==0)
                {
                    Sign.Disc(x+14,y+half,Mathf.Min(8.6f,half-.5f),chosen?Sign.Ink:trip.Path.IndexOf(goal.Node)>=0?Sign.Route:Sign.White);
                    Sign.Text(x+14,y+half,goal.Node.ToString(),11.8f,chosen?Sign.Lit:Sign.Ink,0,6.4f);
                    Sign.Text(x+32,y+half+.5f,goal.Name,Mathf.Min(17,tall-2.8f),tone,-1,chosen?5.8f:0);
                }
                else if(layer==1)
                {
                    var races=goal.Place.Events;
                    var spec=routes[races[0]].Spec;
                    Sign.Box(x+6,y+half-10,36,20,5,LineOf(spec.path));
                    Sign.Text(x+24,y+half+.5f,spec.id,13.4f,Sign.Ink,0,6);
                    Sign.Fit(x+49,y+half+.5f,goal.Name,17,races.Length>1?122:154,tone,-1,chosen?5.8f:0);
                    if(races.Length>1) Sign.Text(x+203,y+half+.5f,"+"+Sign.Number(races.Length-1),15,chosen?Sign.Ink:Sign.Amber,1);
                }
                else if(Open(goal))
                {
                    PlaceMark(goal.Place,x+18,y+half,10.5f,chosen?Sign.Ink:goal.Place.Colour,chosen?Sign.Lit:Sign.Ink);
                    Sign.Text(x+40,y+half+.5f,goal.Name,18,tone,-1,chosen?5.8f:0);
                    Sign.Text(x+416,y+half+.5f,CityRoads.Name(goal.Node),15.5f,chosen?Sign.Ink:Sign.Mist,1);
                }
                else
                {
                    Sign.Disc(x+18,y+half,10.5f,Sign.None,chosen?Sign.Ink:Sign.Mist,1.6f);
                    Sign.Text(x+18,y+half+.5f,"?",14,chosen?Sign.Ink:Sign.Mist,0,6);
                    Sign.Text(x+40,y+half+.5f,goal.Place.Kind==PlaceKind.Meet?"A meet":"A shop",18,chosen?Sign.Ink:Sign.Mist);
                    Sign.Text(x+416,y+half+.5f,"Not found yet",15.5f,chosen?Sign.Ink:Sign.Mist,1);
                }
                if(Sign.Hit(x,y,wide,tall)) pick=goal;
            }
            bool go=Sign.Row(812,622,428,46,true,590,out var ink,out _);
            Hint(832,645,"Enter","A",open?"Set as destination":"Find it on the road",ink,20);
            float k=Hint(816,692,"Arrows","D-pad","Choose",Sign.Mist,16);
            k=Hint(k,692,"Q E","RB","Lists",Sign.Mist,16);
            Hint(k,692,"Tab","LB","Close",Sign.Mist,16);
            if(pick!=null) Pick(pick);
            else if(go) ConfirmPoint();
        }

        int Found()
        {
            int n=0;
            foreach(var goal in Listed(2)) if(Open(goal)) n++;
            return n;
        }
    }
}
