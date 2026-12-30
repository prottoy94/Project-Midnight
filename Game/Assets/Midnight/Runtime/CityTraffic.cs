using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Something that rolls through the wet near the player. Spray, motion blur and sound use it.
    internal struct Passing
    {
        public bool On;
        public Vector3 Centre,Forward,Side,Velocity;
        public float Speed,Ahead,Track,Axle,Length,Strength;
    }

    // Everyday traffic for free drive. Races close the roads: nothing of it stays on the
    // streets then, and it comes back when free drive begins again.
    internal sealed class CityTraffic
    {
        public static readonly string[] Levels={"Normal","Busy","Light","Off"};
        // Vehicles within about half a kilometre, for High and for Low.
        static readonly int[] full={34,54,16,0},lean={22,36,11,0};
        public static int Amount(int level,bool high)=>(high?full:lean)[level];

        static readonly int[] paceIds={Shader.PropertyToID("_PaceA"),Shader.PropertyToID("_PaceB"),Shader.PropertyToID("_PaceC")};
        static readonly int spanId=Shader.PropertyToID("_PaceSpan");
        static readonly Vector4[] spans=new Vector4[3];

        readonly TrafficRoads roads;
        readonly TrafficFlow flow;
        readonly List<TrafficCar> cars=new List<TrafficCar>();
        readonly Transform root;
        readonly TrafficLights lights;
        readonly QuaySound sound;
        readonly int[] slot={-1,-1,-1};
        readonly float[] shine=new float[3],rank=new float[TrafficFlow.Most],reach=new float[TrafficFlow.Most];
        TrafficView view;
        public readonly Passing[] Nearest=new Passing[3];
        public bool Open { get; private set; }
        public TrafficFlow Flow=>flow;
        public TrafficRoads Roads=>roads;
        public IReadOnlyList<TrafficCar> Cars=>cars;
        public int Knocks { get; private set; }
        internal TrafficLights Lights=>lights;

        public CityTraffic(QuaySound sound,int seed)
        {
            var original=Resources.Load<Material>("HarbourNight");
            this.sound=sound;
            roads=TrafficRoads.Get();
            flow=new TrafficFlow(roads,seed);
            root=new GameObject("City traffic").transform;
            foreach(var driver in flow.Drivers) cars.Add(TrafficCar.Create(this,driver,original,root));
            lights=new TrafficLights(root);
            // While it drives, traffic keeps to its lanes without touching the city or itself.
            Physics.IgnoreLayerCollision(TrafficCar.Driving,0,true);
            Physics.IgnoreLayerCollision(TrafficCar.Driving,TrafficCar.Driving,true);
        }

        // One physics step of free drive.
        public void Step(float dt,int level,bool high,in TrafficView now)
        {
            int goal=Amount(level,high);
            if(goal==0 && !Guests) { Close();return; }
            // Traffic that is turned off leaves at once. Only the rivals stay.
            if(goal==0 && flow.Goal>0 && Open)
                foreach(var car in cars)
                    if(car.Driver.Active && car.Driver.Guest<0) { car.Driver.Active=false;car.Hide(); }
            flow.Goal=goal;
            view=now;
            if(!Open)
            {
                Open=true;
                flow.Fill(now);
            }
            flow.Step(dt,now);
            foreach(var car in cars)
            {
                car.Step(dt);
                if(!car.Driver.Honk) continue;
                car.Driver.Honk=false;
                if(car.Shown) sound?.Horn(car.Centre-now.Car,Side(car.Centre),car.Driver.Kind);
            }
        }

        // Clears the streets at once.
        public void Close()
        {
            if(!Open) return;
            Open=false;
            flow.Clear();
            foreach(var car in cars) car.Hide();
            lights.Hide();
            for(int i=0;i<3;i++) { slot[i]=-1;shine[i]=0;Nearest[i]=default;spans[i]=Vector4.zero; }
            Shader.SetGlobalVectorArray(spanId,spans);
        }

        // Rivals drive among the traffic, also when there is no other. Slot names the car that is drawn.
        public bool Guests;
        public TrafficCar Invite(int slot)
        {
            var driver=flow.Invite(slot);
            return driver==null?null:cars[driver.Index];
        }
        public void Dismiss()
        {
            foreach(var car in cars)
                if(car.Driver.Active && car.Driver.Guest>=0) { car.Driver.Active=false;car.Hide(); }
        }

        // Room for a car that is put back on the road.
        public void Clear(Vector3 around)
        {
            flow.Clear(around,26);
            foreach(var car in cars) if(!car.Driver.Active) car.Hide();
        }
        // The middle of the lane for a car that faces along f.
        public bool Lane(Street road,float m,Vector3 f,out Vector3 at,out Vector3 ahead)
        {
            foreach(var way in roads.Ways)
            {
                if(way.Road!=road) continue;
                float s=way.Metre(m);
                ahead=way.Forward(s);
                if(Vector3.Dot(ahead,f)<=0) continue;
                at=way.At(s,way.Offset(1,s));
                return true;
            }
            at=ahead=default;
            return false;
        }

        float Side(Vector3 p)=>Vector3.Dot(p-view.Car,Vector3.Cross(Vector3.up,view.Facing));
        internal void Knock(TrafficCar car) { Knocks++;flow.Knock(car.Driver); }
        internal bool Resume(TrafficDriver driver)=>flow.Resume(driver);
        internal void Bump(TrafficCar car,float force,bool player)
        {
            sound?.Crash(car.Centre-view.Car,Side(car.Centre),force,player);
        }

        // Once a picture, after the camera has moved.
        public void Draw(Camera eye,float dt,bool high,bool still)
        {
            if(!Open) return;
            Vector3 at=eye.transform.position,look=eye.transform.forward;
            float near=high?64:36;
            for(int i=0;i<cars.Count;i++)
            {
                var car=cars[i];
                rank[i]=float.MaxValue;
                if(!car.Shown) continue;
                var to=car.Centre-at;
                reach[i]=to.magnitude;
                // Cars in the picture count for more than those behind it.
                rank[i]=reach[i]+(Vector3.Dot(to,look)<0?16:0);
                car.Draw(dt,reach[i],near);
            }
            Choose(dt);
            lights.Draw(this,at,look,high,still);
        }

        // Three vehicles get exact shadows and headlights, like the rivals in a race. They fade in
        // and out, so that nothing pops when another one takes over.
        void Choose(float dt)
        {
            for(int j=0;j<3;j++) if(slot[j]>=0) rank[slot[j]]-=5;
            float limit=Cut(3);
            for(int j=0;j<3;j++)
            {
                int now=slot[j];
                bool stay=now>=0 && cars[now].Shown && rank[now]<=limit && rank[now]<62;
                shine[j]=Mathf.MoveTowards(shine[j],stay?1:0,dt*(stay?3.2f:5));
                if(now>=0 && !cars[now].Shown) shine[j]=0;
                if(shine[j]<=0 && !stay)
                {
                    slot[j]=-1;
                    float best=62;
                    for(int i=0;i<cars.Count;i++)
                        if(rank[i]<=limit && rank[i]<best && System.Array.IndexOf(slot,i)<0) { best=rank[i];slot[j]=i; }
                }
                now=slot[j];
                if(now<0) { Nearest[j]=default;spans[j]=Vector4.zero;Shader.SetGlobalVector(paceIds[j],Vector4.zero);continue; }
                var car=cars[now];
                var t=car.transform;
                var size=car.Driver.Size;
                var w=TrafficShapes.Wheels[car.Driver.Kind];
                Vector3 p=t.position,f=t.forward;
                Shader.SetGlobalVector(paceIds[j],new Vector4(p.x,p.y,p.z,Mathf.Atan2(f.x,f.z)));
                spans[j]=new Vector4(size.Half-.02f,(size.Height-.4f)*.5f,(size.Front+size.Rear)*.5f-.04f,shine[j]);
                Nearest[j]=new Passing{On=true,Centre=p,Forward=f,Side=t.right,Velocity=car.Velocity,Speed=car.Velocity.magnitude,
                    Ahead=Vector3.Dot(car.Velocity,f),                    Track=w.y*2,Axle=w.z*2,Length=size.Front+size.Rear,Strength=shine[j]};
            }
            Shader.SetGlobalVectorArray(spanId,spans);
        }
        // The rank that the best few have to reach.
        float Cut(int count)
        {
            float a=float.MaxValue,b=a,c=a;
            foreach(float x in rank)
            {
                if(x<a) { c=b;b=a;a=x; }
                else if(x<b) { c=b;b=x; }
                else if(x<c) c=x;
            }
            return count==3?c:count==2?b:a;
        }
        // How much of a car's light the road shader already draws.
        internal float Exact(int car)
        {
            for(int j=0;j<3;j++) if(slot[j]==car) return shine[j];
            return 0;
        }
        internal float Distance(int car)=>reach[car];

        // The nearest engine for the ears. A waiting car hums, a passing one roars.
        public void Hear(Vector3 ear,Vector3 right,ref float gap,ref float side)
        {
            if(!Open) return;
            foreach(var car in Nearest)
            {
                if(!car.On) continue;
                var to=car.Centre-ear;
                float far=Mathf.Max(0,to.magnitude-car.Length*.4f)+Mathf.Max(0,9-car.Speed)*2.2f;
                if(far<gap) { gap=far;side=Vector3.Dot(to,right); }
            }
        }

        public void Dispose()
        {
            Close();
            lights.Dispose();
            if(root) Object.Destroy(root.gameObject);
        }
    }
}
