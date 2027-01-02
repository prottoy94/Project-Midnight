using UnityEngine;

namespace Midnight
{
    // The clock mode and the last fixed minute persist. The moving clock
    // still starts just after dawn on a new session.
    internal sealed class Daylight
    {
        static readonly float[] Hours={0,6.76f,7.65f,12.7f,16.82f,17.30f,18.42f};
        internal static float Hour(NightOptions options,float seconds)
        {
            if(options.timeOfDay<Hours.Length) return Hours[options.timeOfDay];
            if(options.timeOfDay==NightOptions.Manual) return options.manualMinute/60f;
            return options.cycleHour=Mathf.Repeat(options.cycleHour+seconds/60,24);
        }

        // Tilt the arc north over the harbour. The sky stays lit a little
        // before the sun comes up and after it goes down.
        internal static Vector3 Direction(float hour)
        {
            float angle=(hour-6)*Mathf.PI/12;
            float y=Mathf.Sin(angle);
            return new Vector3(Mathf.Cos(angle),.83f*y,.12f+.62f*y).normalized;
        }
        static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        static readonly int SunId=Shader.PropertyToID("_HarbourSun"), LightId=Shader.PropertyToID("_HarbourLight"),
            AirId=Shader.PropertyToID("_HarbourScatter");
        readonly Light source;
        public Daylight(Transform parent)
        {
            source=new GameObject("Harbour sun").AddComponent<Light>();
            source.enabled=false;
            source.transform.SetParent(parent,false);
            source.type=LightType.Directional;
            source.shadows=LightShadows.Hard;
            source.shadowBias=.45f;
            source.shadowNormalBias=.65f;
        }

        public static void Rest()
        {
            Shader.SetGlobalVector(SunId,Vector4.zero);
            Shader.SetGlobalVector(LightId,Vector4.zero);
            Shader.SetGlobalVector(AirId,Vector4.zero);
        }

        public void Step(NightOptions o,float hour,Air weather,float tunnel)
        {
            var sun=Direction(hour);
            float day=Ease(-.25f,.08f,sun.y);
            float gold=1-Ease(.05f,.54f,sun.y);
            float direct=Ease(.005f,.16f,sun.y)*(1-.96f*weather.Cloud);
            float open=1-tunnel;
            var tint=Vector3.Lerp(new Vector3(1.50f,1.36f,1.13f),new Vector3(1.82f,.79f,.28f),gold);
            source.enabled=direct>0;
            if(source.enabled) source.transform.rotation=Quaternion.LookRotation(-sun);
            Shader.SetGlobalVector(SunId,new Vector4(sun.x,sun.y,sun.z,day));
            var light=tint*direct*open;
            Shader.SetGlobalVector(LightId,new Vector4(light.x,light.y,light.z,gold));
            float density=(.00115f+.00205f*gold+.0011f*weather.Halo)*(o.mild?.52f:1);
            Shader.SetGlobalVector(AirId,new Vector4(o.Samples,density,open,o.high?150:100));
        }
    }
}
