using UnityEngine;
using UnityEngine.InputSystem;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        readonly StreetPlan trip=new StreetPlan();
        char destination='G',cursor;
        bool planning;
        string directions;
        float navigationAt;
        CityChart chart;
        Texture2D radar;
        readonly Color32[] crop=new Color32[192*129];
        int lastChart=-1;
        float nextMapTick;
        static readonly string[] Difficulty={"Relaxed","Sport","Expert"};

        void PrepareMaps()
        {
            if(Check) return;
            chart=new CityChart();
            radar=new Texture2D(192,129,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        }

        void ReleaseMaps()
        {
            if(radar) Destroy(radar);
            chart?.Dispose();
        }

        void Navigation(bool force=false)
        {
            if(!force && Time.unscaledTime<navigationAt) return;
            navigationAt=Time.unscaledTime+.25f;
            trip.Follow(player.Centre,player.transform.forward,planning?cursor:destination);
            directions=trip.Cue;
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
                int n=CityRoads.Nodes.Length;
                int offset=up?-1:down?1:(n+1)/2;
                Pick((char)('A'+(cursor-'A'+offset+n)%n));
            }
            return true;
        }

        void WorldMap()
        {
            Box(0,0,1280,720,new Color(.015f,.029f,.073f,.99f));
            Box(40,35,6,38,Teal);
            Text(61,28,"CITY MAP",34,Color.white);
            Text(252,43,"FREE DRIVE     /     NORTH UP",15,Muted);
            var map=new Rect(40,99,676,555);
            Box(map.x,map.y,map.width,map.height,new Color(.042f,.078f,.142f));
            var grid=new Color(.072f,.116f,.192f);
            for(int i=1;i<14;i++) Box(map.x+i*48,map.y,1,map.height,grid);
            for(int i=1;i<12;i++) Box(map.x,map.y+i*46,map.width,1,grid);
            Rect view=chart.Draw(map);
            Vector2 Plot(Vector3 p)
            {
                var q=CityChart.Pixel(p);
                return new Vector2(map.x+q.x*map.width/view.width,map.yMax-q.y*map.height/view.height);
            }
            var car=Plot(player.Centre);
            Box(car.x-16,car.y-16,32,32,Rose);
            int rows=(CityRoads.Nodes.Length+1)/2;
            for(char node='A';node<=CityRoads.Last;node++)
            {
                var p=Plot(CityRoads.Node(node));
                int i=node-'A';
                bool chosen=node==cursor;
                int x=744+i/rows*252,y=151+i%rows*34;
                bool onRoute=trip.Path.Contains(node);
                Color bg=chosen?Teal:Ink, fg=chosen?Ink:onRoute?Teal:Color.white;
                Box(p.x-12,p.y-12,24,24,bg);
                Text(p.x-7,p.y-13,node.ToString(),16,fg);
                Box(x,y,240,31,chosen?Teal:new Color(.049f,.084f,.156f));
                Text(x+12,y+3,node.ToString(),16,chosen?Ink:Teal);
                Text(x+50,y+3,CityRoads.Name(node),16,fg);
                if(GUI.Button(new Rect(p.x-14,p.y-14,28,28),GUIContent.none,GUIStyle.none) ||
                    GUI.Button(new Rect(x,y,240,31),GUIContent.none,GUIStyle.none)) Pick(node);
            }
            Box(40,673,12,12,Rose);
            Text(61,666,"Your car",15,Muted);
            Box(174,673,12,12,Teal);
            Text(195,666,"Route",15,Muted);
            Box(283,673,12,12,new Color(.77f,.55f,.98f));
            Text(305,666,"Flyover / tunnel",15,Muted);
            Text(744,34,"DESTINATION",15,Rose);
            Text(742,60,CityRoads.Name(cursor),30,Color.white);
            Text(1114,64,$"{trip.Metres/1000:F2} km",22,Teal);
            Text(745,111,gamepad?"D-PAD    Select       LB    Cancel":"Arrows or click    Select       Tab    Cancel",16,Muted);
            if(Button(744,610,492,47,gamepad?"A     SET DESTINATION":"ENTER     SET DESTINATION",true))
                ConfirmPoint();
            Text(745,666,"Recalculates as you drive. G marks Garage Quay.",15,Muted);
        }
    }
}
