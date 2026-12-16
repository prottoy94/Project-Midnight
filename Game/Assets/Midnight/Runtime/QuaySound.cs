using UnityEngine;

namespace Midnight
{
    // Original procedural placeholder audio. No external audio clips or services.
    internal sealed class QuaySound
    {
        readonly AudioSource motor, chime;
        readonly AudioClip loop, tone;
        int volume;
        public QuaySound(GameObject host)
        {
            motor=host.AddComponent<AudioSource>();
            chime=host.AddComponent<AudioSource>();
            loop=Make("Intake",55,1,false);
            tone=Make("Gate",620,.2f,true);
            motor.clip=loop;
            motor.loop=true;
            motor.Play();
        }

        static AudioClip Make(string id,float hz,float duration,bool fade)
        {
            int length=(int)(22050*duration);
            var a=new float[length];
            for(int i=0;i<a.Length;i++)
            {
                float t=i/(float)length;
                float phase=2*Mathf.PI*hz*i/22050;
                a[i]=fade ? Mathf.Sin(phase)*(1-t)*(1-t) :
                    .45f*Mathf.Sin(phase)+.28f*Mathf.Sin(phase*2)+.16f*Mathf.Sin(phase*3)+.07f*Mathf.Sin(phase*7);
            }
            var clip=AudioClip.Create(id,length,1,22050,false);
            clip.SetData(a,0);
            return clip;
        }

        public void Mix(TrainingCar car,int level,bool menu)
        {
            volume=level;
            motor.volume=menu ? 0 : .055f*level;
            motor.pitch=Mathf.Lerp(motor.pitch,car.EngineTone*(1+Mathf.Clamp(car.Speed/(4+Mathf.Abs(car.Gear)*6),0,1.3f)),.1f);
            chime.volume=.09f*level;
        }

        public void Signal(bool high=false)
        {
            chime.pitch=high ? 1.5f : 1;
            if(volume>0) chime.PlayOneShot(tone);
        }

        public void Dispose()
        {
            motor.Stop(); chime.Stop();
            Object.Destroy(loop); Object.Destroy(tone);
        }
    }
}
