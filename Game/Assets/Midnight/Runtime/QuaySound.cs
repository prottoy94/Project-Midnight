using UnityEngine;

namespace Midnight
{
    // The four source recordings are streamed. All vehicle and environment sounds
    // below are synthesised once per scene, then mixed on separate game channels.
    internal sealed class QuaySound
    {
        static readonly string[] Titles={"The Silence Is The Motor","Tachometer in the Red",
            "The Law of Acceleration","Highway Lights"};
        readonly AudioSource motor, exhaust, tyre, spray, wind, traffic, ui, ambience, echo, shower, street;
        readonly AudioSource[] radio=new AudioSource[2];
        readonly AudioClip[] songs=new AudioClip[4];
        readonly AudioClip intake,pulse,rush,ping,shift,dock,rain,horn,crash;
        int track=-1,channel,lastGear;
        float fade,duck,rev=1,limit,level,falling,film=1;
        bool played;
        public string Title=>track<0?"":Titles[track];
        public int Track=>track;
        public bool Playing=>track>=0 && radio[channel].isPlaying;
        public float MusicLevel=>radio[channel].volume;

        public QuaySound(GameObject host,int first=0)
        {
            AudioSource Source(AudioClip clip=null)
            {
                var src=host.AddComponent<AudioSource>();
                src.playOnAwake=false;
                src.volume=0;
                if(clip!=null) {src.clip=clip;src.loop=true;src.Play();}
                return src;
            }
            intake=Wave("Intake",0);pulse=Wave("Overrun",1);rush=Wave("Water",2);
            ping=Wave("Timing",3);shift=Wave("Shift",4);dock=Wave("Ferry",5);rain=Wave("Rain",6);
            horn=Wave("Horn",7);crash=Wave("Bump",8);
            motor=Source(intake);exhaust=Source(pulse);tyre=Source(rush);spray=Source(rush);
            traffic=Source(intake);wind=Source(rush);ambience=Source(dock);echo=Source(pulse);
            echo.time=.14f;
            shower=Source(rain);
            ui=Source();
            street=Source();
            radio[0]=Source();radio[1]=Source();
            for(int i=0;i<4;i++) songs[i]=Resources.Load<AudioClip>("NightRadio"+i);
            SetTrack(first);
        }

        static AudioClip Wave(string id,int kind)
        {
            const int rate=22050;
            int samples=kind==3?4410:kind==4?2756:kind==7?10500:kind==8?12000:rate*(kind==6?4:2);
            var a=new float[samples];
            var rng=new System.Random(191+kind);
            float filtered=0;
            for(int i=0;i<a.Length;i++)
            {
                float t=i/(float)rate,progress=i/(float)samples;
                float w=2*Mathf.PI*t;
                float noise=(float)rng.NextDouble()*2-1;
                filtered+=.23f*(noise-filtered);
                float S(float hz)=>Mathf.Sin(w*hz);
                switch(kind)
                {
                    case 0: a[i]=.27f*S(48)+.25f*S(96)+.17f*S(144)+.10f*S(240)+.06f*S(384)+.08f*filtered;break;
                    case 1: a[i]=(float)System.Math.Tanh(1.45f*S(36)+.64f*S(72)+.38f*S(144)+.33f*filtered)*.72f;break;
                    case 2: a[i]=.65f*filtered+.28f*noise;break;
                    case 3: a[i]=(.65f*S(620)+.23f*S(1240))*Mathf.Exp(-5*progress);break;
                    case 4: a[i]=(.44f*S(92)+.56f*filtered)*Mathf.Exp(-4*progress);break;
                    // Two reeds a third apart, as on most cars.
                    case 7:
                        float reed=0;
                        for(int k=1;k<8;k++) reed+=(S(415*k)+S(523*k))/(k*(k==2?1.2f:1.9f));
                        a[i]=(float)System.Math.Tanh(reed*.9f)*.42f*Mathf.Min(1,t*70)*Mathf.Clamp01((samples-i)/900f);break;
                    // Sheet metal: a thud, a crunch and a little rattle.
                    case 8:
                        float thud=Mathf.Sin(2*Mathf.PI*(74*t-46*t*t))*Mathf.Exp(-13*t),crunch=(.6f*noise+filtered)*Mathf.Exp(-24*t);
                        float rattle=(S(1130)+S(1710)+.6f*S(2630))*(.5f+.5f*S(31))*Mathf.Exp(-9*t);
                        a[i]=Mathf.Clamp(.85f*thud+.62f*crunch+.05f*rattle,-1,1)*Mathf.Clamp01((samples-i)/2000f);break;
                    default: a[i]=(.45f*S(110)+.3f*S(165)+.06f*S(330))*(.35f+.26f*S(.5f))+.15f*filtered;break;
                }
            }
            if(kind==6) Drizzle(a,rng);
            var clip=AudioClip.Create(id,samples,1,rate,false);
            clip.SetData(a,0);
            return clip;
        }
        // Rain is a soft hiss with thousands of small drops in it. Drops near the end run on
        // into the beginning of the loop.
        internal static void Drizzle(float[] a,System.Random rng)
        {
            float low=0,slow=0;
            for(int i=0;i<a.Length;i++)
            {
                low+=.46f*((float)rng.NextDouble()*2-1-low);
                slow+=.035f*(low-slow);
                a[i]=(low-slow)*.34f;
            }
            for(int drop=0;drop<5200;drop++)
            {
                int at=rng.Next(a.Length),length=40+rng.Next(210);
                float hard=(float)rng.NextDouble(),loud=.05f+.42f*hard*hard*hard*hard,pitch=.25f+.75f*(float)rng.NextDouble();
                for(int k=0;k<length;k++)
                    a[(at+k)%a.Length]+=loud*Mathf.Sin(k*pitch)*Mathf.Exp(-7f*k/length);
            }
        }
        // How much rain reaches the driver's ears, and how much water lies on the road.
        public void Weather(float rainfall,float wet) { falling=rainfall;film=wet/.72f; }
        public void Next()=>SetTrack((track+1)%4);
        public void SetTrack(int next)
        {
            if(next==track || songs[next]==null) return;
            channel=1-channel;
            var target=radio[channel];
            target.Stop();target.clip=songs[next];target.volume=0;target.Play();
            track=next;fade=0;played=false;
        }

        public void Mix(TrainingCar car,int master,bool menu,float load=0,int zone=-1,
            float rivalDistance=100,float side=0,bool paused=false)
        {
            var o=NightOptions.Current;
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            level=master/3f;
            float scale=level*(paused?.24f:1);
            fade=Mathf.Min(1,fade+dt*.86f);
            duck=Mathf.Max(0,duck-dt);
            calm-=dt;
            float music=scale*o.music*.048f*(duck>0?.44f:1);
            var now=radio[channel];
            now.volume=Mathf.MoveTowards(now.volume,music*fade,dt);
            var old=radio[1-channel];
            old.volume=Mathf.Min(old.volume,music*(1-fade));
            if(fade>=1 && old.isPlaying) old.Stop();
            if(Playing) played=true;
            if(played && (!Playing || now.time>now.clip.length-1.2f)) Next();
            ui.volume=level*o.ui*.039f;
            bool tunnel=zone==5;
            float engine=scale*o.engines*.1f,fx=scale*o.effects*.1f;
            street.volume=menu || paused?0:fx;
            float speed=car==null?0:car.Speed;
            float fast=Mathf.Clamp01(speed/43);
            int gear=car==null?1:Mathf.Abs(car.Gear);
            float rpm=1+Mathf.Clamp(speed/(5+gear*6.7f)*1.7f,0,2.45f);
            // An electric motor climbs in one long whine, without gears or an exhaust.
            bool silent=car!=null && car.Electric;
            if(silent) rpm=.9f+Mathf.Clamp(speed/24,0,2.3f);
            rev=Mathf.Lerp(rev,rpm+.16f*load,1-Mathf.Exp(-dt*9));
            float rate=rev*(car==null?1:car.EngineTone);
            motor.pitch=rate;
            exhaust.pitch=rate*.974f;
            echo.pitch=rate*.986f;
            void Level(AudioSource s,float target)=>s.volume=Mathf.MoveTowards(s.volume,target,dt*1.5f);
            Level(motor,menu?0:engine*(.095f+.19f*load+.06f*fast)*(silent?.55f:1));
            Level(exhaust,menu || silent?0:engine*(.09f+.15f*load));
            Level(echo,!menu && !silent && tunnel?engine*.19f:0);
            limit-=dt;
            if(!menu && !silent && lastGear!=0 && lastGear!=gear && limit<=0)
            {
                spray.PlayOneShot(shift,1.2f);
                limit=.24f;
            }
            lastGear=gear;
            wind.pitch=.31f+.49f*fast;
            Level(wind,menu?0:fx*.19f*fast*fast);
            spray.pitch=1.23f;
            Level(spray,menu?0:fx*(.05f+fast*(zone==3 || zone==1?.16f:.068f))*film);
            shower.pitch=.86f+.18f*falling;
            Level(shower,fx*.62f*Mathf.Sqrt(falling)*(1+.25f*fast));
            float slip=car==null?0:Mathf.Abs(car.SlipAngle);
            tyre.pitch=2.12f+fast*.65f;
            Level(tyre,menu?0:fx*fast*Mathf.InverseLerp(5,26,slip)*.52f);
            traffic.panStereo=Mathf.Clamp(side/10,-1,1);
            traffic.pitch=1.4f+fast;
            Level(traffic,menu?0:engine*.21f*Mathf.Clamp01(1-rivalDistance/37));
            // The Cyberpunk District hums like a room full of machines.
            bool neon=zone==NightDistrict.Cyber;
            ambience.pitch=menu?.52f:zone==3?.84f:zone==0?1.34f:neon?.41f:.67f;
            Level(ambience,fx*(menu?.10f:zone==3?.145f:neon?.13f:.045f));
        }
        float calm;
        // Someone wants to get past. Large vehicles have deeper horns.
        public void Horn(Vector3 to,float side,int kind)
        {
            float near=Mathf.Clamp01(1-to.magnitude/95);
            if(near<=0 || calm>0) return;
            calm=.5f;
            street.panStereo=Mathf.Clamp(side/14,-.8f,.8f);
            street.pitch=kind>=6?.62f:kind==5?.80f:kind==2?1.16f:.96f+.02f*(kind%3);
            street.PlayOneShot(horn,.62f*near*near);
        }
        // Force is the momentum of the bump in tonnes times metres per second.
        public void Crash(Vector3 to,float side,float force,bool own)
        {
            float near=own?1:Mathf.Clamp01(1-to.magnitude/80);
            if(near<=0) return;
            street.panStereo=Mathf.Clamp(side/9,-.7f,.7f);
            street.pitch=Mathf.Lerp(1.25f,.82f,Mathf.Clamp01(force/14));
            street.PlayOneShot(crash,Mathf.Clamp(.16f+force*.085f,0,1.25f)*near);
        }
        public void Signal(bool high=false)
        {
            duck=high?.85f:.25f;
            ui.pitch=high?1.5f:1;
            if(level>0) ui.PlayOneShot(ping);
        }
        public void Dispose()
        {
            foreach(var s in new[]{motor,exhaust,tyre,spray,traffic,wind,ambience,echo,shower,street,ui,radio[0],radio[1]})
                if(s) s.Stop();
            foreach(var clip in new[]{intake,pulse,rush,ping,shift,dock,rain,horn,crash}) Object.Destroy(clip);
        }
    }
}
