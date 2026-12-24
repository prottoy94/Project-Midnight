using UnityEngine;
using UnityEngine.InputSystem;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        readonly StreetPlan trip=new StreetPlan();
        char destination='G',cursor;
        bool planning;
        float navigationAt;
        CityChart chart;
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
            trip.Follow(player.Centre,player.transform.forward,planning?cursor:destination);
            chart.Highlight(null,trip.Path);
        }

        void OpenChart()
        {
            cursor=destination;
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

        void Pick(char node)
        {
            cursor=node;
            Navigation(true);
            sound.Signal();
        }

        void ConfirmPoint()
        {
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
            else if(select) ConfirmPoint();
            else if(up || down || left || right)
            {
                // Left and right swap between the two columns and keep the row.
                int n=CityRoads.Nodes.Length,rows=(n+1)/2,i=CityRoads.Index(cursor);
                int next=up?(i+n-1)%n:down?(i+1)%n:i<rows?Mathf.Min(i+rows,n-1):i-rows;
                Pick(CityRoads.Ids[next]);
            }
            return true;
        }

        void WorldMap()
        {
            Sign.Page(20);
            Backdrop();
            Sign.Text(44,52,"City map",42,Sign.White,-1,5.8f);
            Sign.Text(228,57,"North is up. Pick a stop and the signs lead you there.",19,Sign.Mist);
            var box=new Rect(40,88,752,498);
            Sign.Box(box.x,box.y,box.width,box.height,16,Sign.Mix(Sign.Enamel,Sign.Night,.3f));
            var view=CityChart.Whole(new Rect(box.x+8,box.y+8,box.width-16,box.height-16));
            chart.Draw(view,10,4.6f);
            Sign.Box(box.x,box.y,box.width,box.height,16,Sign.None,Sign.Fade(Sign.White,Sign.Bold?1:.82f),4,1.6f);
            int rows=(CityRoads.Nodes.Length+1)/2;
            char pick='-';
            foreach(char node in CityRoads.Ids)
            {
                var p=view.Plot(CityRoads.Node(node));
                bool chosen=node==cursor;
                if(chosen) Sign.Glow(p.x-13,p.y-13,26,26,13,14,Sign.Fade(Sign.Amber,.7f));
                bool stop=trip.Path.IndexOf(node)>=0;
                Sign.Disc(p.x,p.y,chosen?13:9.5f,chosen?Sign.Amber:stop?Sign.Route:Sign.White,Sign.Ink,1.8f);
                Sign.Text(p.x,p.y,node.ToString(),chosen?17:12.6f,Sign.Ink,0,6.4f);
                if(Sign.Hit(p.x-14,p.y-14,28,28)) pick=node;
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

            Sign.Panel(812,88,428,102,16);
            Sign.Fit(836,124,CityRoads.Name(cursor),32,250,Sign.White,-1,5.6f);
            Sign.Text(1216,125,Km(trip.Metres),22,Sign.Amber,1);
            Trip(trip.Path,846,162,360);
            for(int i=0;i<CityRoads.Ids.Length;i++)
            {
                char node=CityRoads.Ids[i];
                float x=812+i/rows*217,y=202+i%rows*25.5f;
                bool chosen=node==cursor;
                if(chosen)
                {
                    float power=Sign.Spark(600+i);
                    Sign.Glow(x,y,211,24,7,12,Sign.Fade(Sign.Lit,.4f*power));
                    Sign.Box(x,y,211,24,7,Sign.Lit);
                }
                else Sign.Box(x,y,211,24,7,Sign.Fade(Sign.Plate,trip.Path.IndexOf(node)>=0?.95f:.5f));
                Sign.Disc(x+14,y+12,8.6f,chosen?Sign.Ink:trip.Path.IndexOf(node)>=0?Sign.Route:Sign.White);
                Sign.Text(x+14,y+12,node.ToString(),11.8f,chosen?Sign.Lit:Sign.Ink,0,6.4f);
                Sign.Text(x+32,y+12.5f,CityRoads.Name(node),17,chosen?Sign.Ink:Sign.White,-1,chosen?5.8f:0);
                if(Sign.Hit(x,y,211,24)) pick=node;
            }
            bool go=Sign.Row(812,622,428,46,true,590,out var ink,out _);
            Hint(832,645,"Enter","A","Set as destination",ink,20);
            float k=Hint(816,692,"Arrows","D-pad","Choose",Sign.Mist,16);
            Hint(k,692,"Tab","LB","Close",Sign.Mist,16);
            if(pick!='-') Pick(pick);
            else if(go) ConfirmPoint();
        }
    }
}
