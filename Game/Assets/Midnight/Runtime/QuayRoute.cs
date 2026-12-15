using System;

namespace Midnight
{
    // Horizontal world coordinates, in metres. The render mesh, AI and timing
    // gates all sample the same continuous centreline.
    public readonly struct RoadPoint
    {
        public readonly float X, Z, FX, FZ;
        public RoadPoint(float x,float z,float fx,float fz)
        {
            X=x; Z=z; FX=fx; FZ=fz;
        }
        public RoadPoint Lane(float offset) => new RoadPoint(X+FZ*offset,Z-FX*offset,FX,FZ);
        public float Along(float x,float z) => (x-X)*FX + (z-Z)*FZ;
        public float Across(float x,float z) => (x-X)*FZ - (z-Z)*FX;
    }

    public static class QuayRoute
    {
        public const int Length = 3200, Step = 25, Count = Length/Step;
        public const float Radius = 92, HalfRoad = 10;
        const float Straight = 800 - Radius * (float)Math.PI / 2;
        const float Offset = 212;
        static float Phase(float d) => (d + Offset + Length) % Length;

        public static string District(float d)
        {
            float s = (d+Length)%Length;
            return s < 800 ? "GARAGE QUAY" : s < 1500 ? "NIGHT MARKET" :
                s < 2300 ? "NEON CROSS" : "FERRY PIER";
        }

        public static float UntilTurn(float d) => Math.Max(0,Straight - Phase(d)%800);

        public static RoadPoint At(float metres)
        {
            float d = Phase(metres);
            int quadrant = (int)(d/800);
            float local = d%800;
            float a = Math.Max(0,local-Straight)/Radius;
            float sx = (float)Math.Sin(a), cz = (float)Math.Cos(a);
            float x = -Straight/2 - Radius*cz;
            float z = Math.Min(local,Straight)-Straight/2 + Radius*sx;
            for(int i=0;i<quadrant;i++)
            {
                float old = x; x=z; z=-old;
                old=sx; sx=cz; cz=-old;
            }
            // Keep well away from the measurement track in the setup scene.
            return new RoadPoint(x+1800,z,sx,cz);
        }

        public const int SprintLength=3600;
        const float Arc=Radius*(float)Math.PI/2;

        // G-H-E uses the existing asphalt in reverse. Turn east towards Glass
        // Mile, then take the second right into Container Yard.
        public static RoadPoint Point(float metres,bool sprint)
        {
            if(!sprint) return At(metres);
            if(metres<=1700)
            {
                var p=At(Length-metres);
                return new RoadPoint(p.X,p.Z,-p.FX,-p.FZ);
            }
            var e=At(1500);
            float t=metres-1700;
            if(t<Arc)
            {
                double a=t/Radius;
                float c=(float)Math.Cos(a),s=(float)Math.Sin(a);
                return new RoadPoint(e.X+Radius*(1-c),e.Z+Radius*s,s,c);
            }
            float fx=e.X+Radius+900-Arc;
            if(t<=900) return new RoadPoint(fx+t-900,e.Z+Radius,1,0);
            float b=Math.Min(Arc,t-900)/Radius;
            float x=(float)Math.Sin(b),z=(float)Math.Cos(b);
            return new RoadPoint(fx+Radius*x,e.Z+Radius*z-Math.Max(0,t-900-Arc),z,-x);
        }

        public static float Bend(float d,bool sprint)
        {
            if(!sprint) return UntilTurn(d);
            if(d>=2600+Arc) return 9999;
            if(d>=1700+Arc) return Math.Max(0,2600-d);
            if(d>=1012+Arc) return Math.Max(0,1700-d);
            if(d>=212+Arc) return Math.Max(0,1012-d);
            return Math.Max(0,212-d);
        }

        public static DriverCommand Pursuit(RoadPoint car,float metres,float speed,float lane,bool sprint=false,float top=44)
        {
            float look = Math.Clamp(9 + speed*.47f,9,33);
            RoadPoint aim = Point(metres+look,sprint).Lane(lane);
            float lateral = car.Across(aim.X,aim.Z);
            float longitudinal = car.Along(aim.X,aim.Z);
            float curvature = 2*lateral / Math.Max(4, lateral*lateral+longitudinal*longitudinal);
            float steer = (float)Math.Atan(2.61f * curvature)*57.29578f/33f * (1+.0018f*speed*speed);
            // Brake before a bend using v^2 = u^2 + 2as.
            float target = Math.Min(top,(float)Math.Sqrt(18*18+9*Math.Max(0,Bend(metres,sprint)-20)));
            if (Math.Abs(lateral)>look*.55f || longitudinal<0) target = 9;
            return new DriverCommand(steer, (target-speed)*.25f, (speed-target-1)*.24f);
        }
    }

    public sealed class LapProgress
    {
        public readonly bool Sprint;
        public LapProgress(bool sprint=false) { Sprint=sprint; }
        public int Total => Sprint ? QuayRoute.SprintLength : 2*QuayRoute.Length;
        public int Passed { get; private set; }
        public float Finish { get; private set; } = -1;
        public bool Done => Finish>=0;
        public int Lap => Sprint ? 1 : Math.Min(2,1+Passed/QuayRoute.Count);
        public int Recoveries { get; private set; }
        public float Distance { get; private set; }
        public int Next => (Passed+1)*QuayRoute.Step;
        public RoadPoint Target => QuayRoute.Point(Next,Sprint);
        public bool Missed { get; private set; }

        public void Sample(RoadPoint previous,RoadPoint current,float seconds,float dt)
        {
            if (Done) return;
            var gate = Target;
            float a=gate.Along(previous.X,previous.Z), b=gate.Along(current.X,current.Z);
            float dx=current.X-previous.X, dz=current.Z-previous.Z;
            if (dx*dx+dz*dz > 100) { Missed=true; return; }
            if (a < 0 && b >= 0)
            {
                float t=-a/(b-a);
                float offset=gate.Across(previous.X+t*dx, previous.Z+t*dz);
                if(Math.Abs(offset)>QuayRoute.HalfRoad) { Missed=true; return; }
                Passed++;
                Missed=false;
                if(Passed*QuayRoute.Step == Total)
                {
                    Finish=seconds-dt*(1-t);
                    Distance=Total;
                    return;
                }
            }
            var last=QuayRoute.Point(Passed*QuayRoute.Step,Sprint);
            float fraction = last.Along(current.X,current.Z);
            if(fraction>QuayRoute.Step+4) Missed=true;
            Distance=Passed*QuayRoute.Step+Math.Clamp(fraction,Passed==0 ? -20f : 0f,QuayRoute.Step-.01f);
        }

        public RoadPoint Recover(float lane)
        {
            if (Done) return QuayRoute.Point(Distance,Sprint).Lane(lane);
            Recoveries++;
            Missed=false;
            Distance=Passed*QuayRoute.Step;
            return QuayRoute.Point(Distance,Sprint).Lane(lane);
        }

        public bool AheadOf(LapProgress other) =>
            Done ? !other.Done || Finish<other.Finish : !other.Done && Distance>other.Distance;
    }
}
