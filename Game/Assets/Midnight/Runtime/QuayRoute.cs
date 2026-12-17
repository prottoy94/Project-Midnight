using System;
using UnityEngine;

namespace Midnight
{
    // Preview appends and catch geometry problems before creating a race overlay.
    public static class QuayRoute
    {
        public static bool CanAppend(string path,char next)
        {
            if(next<'A'||next>CityRoads.Last) return false;
            if(string.IsNullOrEmpty(path)) return true;
            char from=path[path.Length-1];
            try
            {
                CityRoads.Between(from,next);
                return path.Length<2 || CityRoads.Legal(path[path.Length-2],from,next);
            }
            catch(ArgumentException) { return false; }
        }

        public static Course Validate(EventSpec spec)
        {
            if(spec==null || string.IsNullOrWhiteSpace(spec.path)) throw new ArgumentException("Choose a path");
            if(string.IsNullOrWhiteSpace(spec.id) || spec.id.Length>5 ||
                spec.id.IndexOfAny(new[]{'|',',',':'})>=0 || string.IsNullOrWhiteSpace(spec.title) ||
                spec.title.Length>21 || spec.path.Length>10)
                throw new ArgumentException("Choose a short ID, name and path (limits 5, 21 and 10 characters)");
            string path="";
            foreach(char node in spec.path)
            {
                if(!CanAppend(path,node)) throw new ArgumentException($"{spec.id} invalid turn {path} > {node}");
                path+=node;
            }
            var course=new Course(spec);
            if(course.Circuit && (course.Line.At(0)-course.Line.At(course.Length)).sqrMagnitude>.01f)
                throw new ArgumentException(spec.id+" does not close");
            for(float d=-15;d<course.Length;d+=5)
            {
                if(Mathf.Abs(course.Forward(d).y)>.18f || Vector3.Angle(course.Forward(d),course.Forward(d+5))>12)
                    throw new ArgumentException($"{spec.id} excessive grade or turn at {d:0} m");
            }
            return course;
        }

        // Deterministic steering preview. Unity player validation also drives WheelColliders.
        public static float Simulate(Course route,float lane,float pace=1)
        {
            const float dt=1f/60;
            var pose=route.At(-5,lane);
            var lap=new CityProgress(route);
            var drive=new DriveModel();
            var tangent=route.Forward(0);
            float speed=0, yaw=Mathf.Atan2(tangent.x,tangent.z);
            for(int tick=1;tick<route.Total*8+1200 && !lap.Done;tick++)
            {
                Vector3 f=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw));
                var cmd=route.Drive(pose,f,lap.Distance,speed,lane,43,pace);
                drive.Step(cmd,speed,dt);
                speed=Mathf.Max(0,speed+(5*drive.Drive-7*drive.Brake-.036f*speed)*dt);
                yaw+=dt*speed*Mathf.Tan(drive.Steering*33*Mathf.Deg2Rad)/2.61f;
                var next=pose+new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw))*speed*dt;
                next.y=route.At(lap.Distance).y;
                lap.Sample(pose,next,tick*dt,dt);
                pose=next;
                if(lap.Missed) break;
            }
            if(!lap.Done) throw new InvalidOperationException($"{route.Spec.id} missed gate near {lap.Next:0} m, lane {lane}");
            return lap.Finish;
        }
    }
}
