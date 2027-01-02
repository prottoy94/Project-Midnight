using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Midnight
{
    // The title and the pause menu edit a draft. The weather renderer can
    // read it, but driving settings only change when the driver applies it.
    internal sealed class DriveConditions
    {
        const int Mode=0,Hours=1,Minutes=2,Forecast=3;
        const float DialX=164,DialY=238,Radius=96;
        readonly NightOptions options;
        readonly Sky? eventSky;
        readonly Action<bool> close;
        int focus,minute,fixedMode;
        bool cycling,dragging;
        float repeatAt;
        int held;
        public int Weather { get; private set; }
        public Sky SkyChoice=>CityWeather.Choose(Weather,eventSky);
        public int TimeMode=>cycling?NightOptions.Cycle:fixedMode;
        public float Hour=>cycling?options.cycleHour:fixedMode==NightOptions.Manual?minute/60f:Daylight.Hour(options,0);
        public int DisplayMinute=>ToMinute(Hour);
        static int ToMinute(float hour)=>Mathf.RoundToInt(hour*60)%1440;
        public static string Clock(float hour)
        {
            int m=ToMinute(hour);
            return $"{m/60:00}:{m%60:00}";
        }

        public DriveConditions(NightOptions source,Sky? race,bool chooseWeather,Action<bool> finish)
        {
            options=source;
            eventSky=race;
            close=finish;
            Weather=source.weather;
            cycling=source.timeOfDay==NightOptions.Cycle;
            fixedMode=cycling?NightOptions.Manual:source.timeOfDay;
            minute=ToMinute(Daylight.Hour(source,0));
            focus=chooseWeather?Forecast:Hours;
        }

        public void SetMinute(int value)
        {
            minute=(value%1440+1440)%1440;
            fixedMode=NightOptions.Manual;
            cycling=false;
        }

        public void Commit()
        {
            if(TimeMode==NightOptions.Manual) options.manualMinute=minute;
            options.timeOfDay=TimeMode;
            options.weather=Weather;
        }

        public void Apply(CityWeather sky)
        {
            if(options.weather!=Weather) sky.Cut();
            Commit();
            NightOptions.Save();
        }

        void Change(int delta)
        {
            if(focus==Mode) cycling=!cycling;
            else if(focus==Forecast)
            {
                int n=NightOptions.Weathers.Length;
                Weather=(Weather+n+delta)%n;
            }
            else SetMinute(DisplayMinute+delta*(focus==Hours?60:1));
        }

        // Use unscaled time so holding an arrow also works in Pause.
        public void Read(Keyboard k,Gamepad g)
        {
            if(k?.enterKey.wasPressedThisFrame==true || g?.buttonSouth.wasPressedThisFrame==true)
            { close(true);return; }
            bool up=k?.upArrowKey.wasPressedThisFrame==true || g?.dpad.up.wasPressedThisFrame==true;
            bool down=k?.downArrowKey.wasPressedThisFrame==true || g?.dpad.down.wasPressedThisFrame==true;
            if(up || down) {focus=(focus+(up?3:1))%4;held=0;return;}
            bool left=k?.leftArrowKey.isPressed==true || g?.dpad.left.isPressed==true;
            bool right=k?.rightArrowKey.isPressed==true || g?.dpad.right.isPressed==true;
            int d=left==right?0:left?-1:1;
            bool tap=k?.leftArrowKey.wasPressedThisFrame==true || g?.dpad.left.wasPressedThisFrame==true ||
                     k?.rightArrowKey.wasPressedThisFrame==true || g?.dpad.right.wasPressedThisFrame==true;
            if(d!=0 && (tap || held!=d || focus!=Mode && Time.unscaledTime>=repeatAt))
            {
                Change(d);
                repeatAt=Time.unscaledTime+(tap || held!=d?.40f:focus==Minutes?.067f:.15f);
            }
            held=d;
        }

        static Vector2 Radial(float minutes)
        {
            float a=minutes*Mathf.PI/720;
            return new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
        }

        internal static int DialMinute(Vector2 delta)=>
            Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(delta.x,-delta.y)*720/Mathf.PI,1440))%1440;

        void Dial()
        {
            var e=Event.current;
            Vector2 origin=new Vector2(DialX,DialY);
            Vector2 delta=e.mousePosition-origin;
            if(e.type==EventType.MouseDown && e.button==0 && delta.magnitude<=Radius+15 && delta.magnitude>=Radius-36)
                dragging=true;
            if(dragging && (e.type==EventType.MouseDown || e.type==EventType.MouseDrag || e.type==EventType.MouseUp))
            {
                if(delta.magnitude>12) SetMinute(DialMinute(delta));
                focus=Minutes;
                if(e.type==EventType.MouseUp) dragging=false;
                e.Use();
            }
            int m=DisplayMinute;
            Sign.Disc(DialX,DialY,Radius+11,Sign.Ink);
            // The warm semicircle runs from sunrise to sunset on a 24-hour dial.
            Sign.Arc(DialX,DialY,Radius,7,180,360,Sign.Lines[4]);
            Sign.Arc(DialX,DialY,Radius,7,0,180,Sign.Amber);
            for(int i=0;i<48;i++)
            {
                var d=Radial(i*30);
                var a=origin+d*86;
                var b=origin+d*(i%6==0?77:i%2==0?81:84);
                Sign.Line(a.x,a.y,b.x,b.y,i%6==0?2.6f:1.4f,i%6==0?Sign.White:Sign.Mist);
            }
            for(int i=0;i<4;i++)
            {
                var p=origin+Radial(i*360)*64;
                Sign.Text(p.x,p.y,i==0?"00":i==1?"06":i==2?"12":"18",14,Sign.Mist,0);
            }
            var marker=origin+Radial(m)*Radius;
            Sign.Disc(marker.x,marker.y,11,Sign.White,Sign.Night,2);
            Sign.Disc(marker.x,marker.y,5,Sign.Ink);
            Sign.Text(DialX,DialY-9,Clock(Hour),32,Sign.White,0,5.7f);
            Sign.Text(DialX,DialY+23,cycling?"Cycle":fixedMode==NightOptions.Manual?"Fixed":NightOptions.Times[fixedMode],
                15,Sign.Route,0);
        }

        static void Chevron(float x,float y,float side,Color32 colour)
        {
            Sign.Line(x-3*side,y-6,x+3*side,y,2.2f,colour);
            Sign.Line(x-3*side,y+6,x+3*side,y,2.2f,colour);
        }

        void Field(int i,float y,string label,string value)
        {
            const float x=290,w=202,h=58;
            bool on=focus==i;
            Sign.Box(x,y,w,h,10,on?Sign.Lit:Sign.Plate,Sign.Bold?Sign.White:Sign.None,0,1);
            var tone=on?Sign.Ink:Sign.White;
            Chevron(x+20,y+29,-1,tone);
            Chevron(x+w-20,y+29,1,tone);
            Sign.Text(x+w/2,y+16,label,14,on?Sign.Ink:Sign.Mist,0);
            Sign.Text(x+w/2,y+39,value,22,tone,0,5.4f);
            bool prev=Sign.Hit(x,y,44,h);
            bool next=Sign.Hit(x+w-44,y,44,h);
            bool centre=Sign.Hit(x+44,y,w-88,h);
            if(prev || next || centre)
            {
                focus=i;
                if(!centre || i==Mode) Change(prev?-1:1);
            }
        }

        static void Symbol(float x,float y,int i,Color32 c)
        {
            if(i==0)
            {
                Sign.Arc(x,y,12,2.4f,-55,225,c);
                Sign.Line(x-9,y-9,x-10,y-1,2.4f,c);
                Sign.Line(x-9,y-9,x-2,y-8,2.4f,c);
            }
            else if(i==1)
            {
                Sign.Disc(x,y,7,c);
                for(int j=0;j<8;j++)
                {
                    var d=Radial(j*180);
                    Sign.Line(x+d.x*11,y+d.y*11,x+d.x*15,y+d.y*15,2,c);
                }
            }
            else if(i==2)
            {
                Sign.Line(x-14,y+11,x-6,y-11,2,c);
                Sign.Line(x+14,y+11,x+6,y-11,2,c);
                Sign.Line(x,y-9,x,y-4,2,c);
                Sign.Line(x,y+3,x,y+9,2,c);
            }
            else if(i==5)
            {
                for(int j=-1;j<=1;j++)
                    Sign.Line(x-12-j*3,y+j*7,x+12-j*3,y+j*7,2.6f,c);
            }
            else
            {
                Sign.Disc(x-8,y-3,6,c);
                Sign.Disc(x,y-6,9,c);
                Sign.Disc(x+9,y-3,6,c);
                Sign.Box(x-8,y-4,17,7,1,c);
                for(int j=-1;j<=1;j++)
                    Sign.Line(x+j*8+1,y+7,x+j*8-2,y+(i==4?15:11),i==4?2.6f:1.9f,c);
            }
        }

        public void Draw(bool pad)
        {
            Sign.Page(109);
            Sign.Shade(-600,-400,1280,1520,Sign.Night,Sign.Fade(Sign.Night,0));
            Sign.Panel(36,34,484,652,20,.97f);
            Sign.Text(64,79,"Time and weather",33,Sign.White,-1,5.8f);
            Sign.Line(64,112,492,112,1,Sign.Fade(Sign.Mist,.35f));
            Dial();
            int m=DisplayMinute;
            Field(Mode,138,"Clock",cycling?"Auto cycle":"Fixed");
            Field(Hours,209,"Hour",(m/60).ToString("00"));
            Field(Minutes,280,"Minute",(m%60).ToString("00"));
            Sign.Text(64,382,"Weather",23,Sign.White);
            string state=Weather>0?"Fixed":(eventSky.HasValue?"Race":"Auto")+" / "+NightOptions.Name(SkyChoice);
            Sign.Text(492,382,state,17,Sign.Route,1);
            for(int i=0;i<NightOptions.Weathers.Length;i++)
            {
                float x=64+i*72;
                bool pick=Weather==i,on=focus==Forecast && pick;
                var tone=on?Sign.Ink:pick?Sign.Route:Sign.White;
                var bg=on?Sign.Lit:pick?Sign.Ink:Sign.Plate;
                Sign.Box(x,410,68,94,10,bg,pick?Sign.Route:Sign.Bold?Sign.White:Sign.None,0,pick?2:1);
                Symbol(x+34,438,i,tone);
                if(i==2 || i==4)
                {
                    Sign.Text(x+34,470,i==2?"Wet":"Heavy",15,tone,0);
                    Sign.Text(x+34,488,i==2?"streets":"rain",15,tone,0);
                }
                else Sign.Text(x+34,478,i==0?"Auto":NightOptions.Weathers[i],15,tone,0);
                if(Sign.Hit(x,410,68,94)) { focus=Forecast;Weather=i; }
            }
            string tip=focus==Forecast?(Weather==0?"Auto follows the city and each race.":"This weather stays in free drive and races."):
                cycling?"One full day takes 24 minutes of driving.":"Drag the dial or adjust the hour and minute.";
            Sign.Fit(64,537,tip,17,428,Sign.Mist);
            float key=Sign.Key(64,575,pad?"D-pad":"Up Down","Choose",Sign.White,16);
            Sign.Key(key+8,575,"Left Right","Adjust",Sign.White,16);
            Sign.Box(64,608,192,50,10,Sign.Plate);
            Sign.Key(83,633,pad?"B":"Esc","Cancel",Sign.White,18);
            Sign.Box(268,608,224,50,10,Sign.Route);
            Sign.Key(289,633,pad?"A":"Enter","Apply",Sign.Ink,18);
            if(Sign.Hit(64,608,192,50)) close(false);
            else if(Sign.Hit(268,608,224,50)) close(true);
        }
    }
}
