using UnityEngine;

namespace Midnight
{
    // One vehicle of the city's traffic. While it drives, TrafficFlow says where it goes and
    // the body only follows, yet it has its real weight. After a bump it slides and
    // spins like any loose body until its driver carries on.
    internal sealed class TrafficCar : MonoBehaviour
    {
        public const int Driving=9,Loose=2;
        static readonly int Second=Shader.PropertyToID("_Second"),State=Shader.PropertyToID("_State");
        static PhysicsMaterial rubber,steel;

        CityTraffic home;
        Rigidbody body;
        BoxCollider hull,cabin;
        readonly SphereCollider[] feet=new SphereCollider[4];
        Transform shell;
        MeshFilter filter;
        MeshRenderer view;
        Material coat;
        int kind=-1,serial=-1;
        bool fine;
        float roll,steer,nod,sway,pace,rest,touched;

        public TrafficDriver Driver { get; private set; }
        public bool Shown { get; private set; }
        public bool Free { get; private set; }     // knocked loose
        public Vector3 Velocity=>body.linearVelocity;
        public Rigidbody Body=>body;
        // Where the vehicle is drawn, which can be half a step behind the physics.
        public Vector3 Centre=>transform.position;
        public Vector3 Forward=>transform.forward;
        // For a rival whose own car is drawn here instead.
        public float Steer=>steer;
        public Quaternion Lean=>shell.localRotation;

        public static TrafficCar Create(CityTraffic home,TrafficDriver driver,Material original,Transform parent)
        {
            var car=new GameObject("Traffic "+driver.Index).AddComponent<TrafficCar>();
            car.transform.SetParent(parent,false);
            car.home=home;
            car.Driver=driver;
            if(!rubber)
            {
                // Locked tyres on asphalt, and bodywork that slides along a wall.
                rubber=new PhysicsMaterial("Locked tyre"){dynamicFriction=.62f,staticFriction=.72f,frictionCombine=PhysicsMaterialCombine.Minimum,bounciness=0};
                steel=new PhysicsMaterial("Bodywork"){dynamicFriction=.28f,staticFriction=.3f,frictionCombine=PhysicsMaterialCombine.Minimum,bounciness=.05f};
            }
            var g=car.gameObject;
            var body=car.body=g.AddComponent<Rigidbody>();
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.useGravity=false;
            body.linearDamping=0;
            body.angularDamping=.4f;
            body.maxAngularVelocity=9;
            car.hull=g.AddComponent<BoxCollider>();
            car.cabin=g.AddComponent<BoxCollider>();
            car.hull.sharedMaterial=car.cabin.sharedMaterial=steel;
            for(int i=0;i<4;i++)
            {
                car.feet[i]=g.AddComponent<SphereCollider>();
                car.feet[i].sharedMaterial=rubber;
                car.feet[i].enabled=false;
            }
            g.layer=Driving;
            car.shell=new GameObject("Vehicle").transform;
            car.shell.SetParent(g.transform,false);
            car.filter=car.shell.gameObject.AddComponent<MeshFilter>();
            var view=car.view=car.shell.gameObject.AddComponent<MeshRenderer>();
            view.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            view.receiveShadows=false;
            view.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
            view.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
            view.sharedMaterial=car.coat=new Material(original){name="Traffic"};
            car.coat.SetFloat("_Kind",TrafficShapes.Kind);
            g.SetActive(false);
            return car;
        }

        // Turns this body into the vehicle that its driver has just become.
        void Dress()
        {
            var d=Driver;
            serial=d.Serial;
            view.enabled=d.Guest<0;
            var size=d.Size;
            if(kind!=d.Kind)
            {
                kind=d.Kind;
                var w=TrafficShapes.Wheels[kind];
                float lift=TrafficShapes.Lift,length=size.Front+size.Rear,mid=(size.Front-size.Rear)*.5f;
                body.mass=size.Mass;
                // The lower box ends at the waist. Tall vehicles are one box.
                float waist=kind<2?.98f:size.Height-.12f,foot=.24f;
                hull.center=new Vector3(0,(waist+foot)*.5f-lift,mid);
                hull.size=new Vector3(size.Half*2-.04f,waist-foot,length-.08f);
                cabin.enabled=kind<2;
                cabin.center=new Vector3(0,1.14f-lift,-.32f);
                cabin.size=new Vector3(1.36f,.50f,2.0f);
                for(int i=0;i<4;i++)
                {
                    feet[i].center=new Vector3((i%2==0?-1:1)*w.y,w.x-lift,(i<2?1:-1)*w.z);
                    feet[i].radius=w.x;
                }
                float high=size.Height,wide=size.Half*2,m=size.Mass/12;
                body.centerOfMass=new Vector3(0,(kind<5?.52f:kind==5?.80f:1.0f)-lift,0);
                body.inertiaTensorRotation=Quaternion.identity;
                body.inertiaTensor=new Vector3(m*(high*high+length*length),m*(wide*wide+length*length),m*(high*high+wide*wide));
                filter.sharedMesh=null;
            }
            var look=TrafficPaint.Of(d.Kind,d.Colour);
            coat.SetColor("_BaseColor",look.First);
            var other=look.Second.linear;
            coat.SetVector(Second,new Vector4(other.r,other.g,other.b,(d.Colour*.6180340f+.137f)%1));
            roll=d.Colour*.1f%6;
            steer=nod=sway=rest=0;
            pace=d.Speed;
            Settle(false);
            Pose(out var at,out var turn);
            transform.SetPositionAndRotation(at,turn);
            body.position=at;body.rotation=turn;
            gameObject.SetActive(true);
            Shown=true;
            Follow(1/60f);
        }

        public void Hide()
        {
            // The scene may be closing already.
            if(Shown && this) gameObject.SetActive(false);
            Shown=false;
            serial=-1;
        }

        // Loose bodies have weight, stand on their tyres and hit the walls of the city.
        void Settle(bool free)
        {
            Free=free;
            body.useGravity=free;
            gameObject.layer=free?Loose:Driving;
            foreach(var foot in feet) foot.enabled=free;
        }

        void Pose(out Vector3 at,out Quaternion turn)
        {
            turn=Quaternion.LookRotation(Driver.Facing,Vector3.up);
            at=Driver.Position+turn*Vector3.up*TrafficShapes.Lift;
        }

        // Called once in each physics step, after the drivers have moved on.
        public void Step(float dt)
        {
            var d=Driver;
            if(!d.Active) { Hide();return; }
            if(!Shown || serial!=d.Serial) { if(!TrafficShapes.Ready(d.Kind)) return;Dress();return; }
            touched-=dt;
            if(!Free) { Follow(dt);return; }
            // The driver sees where the car slides to.
            d.Position=body.position-body.rotation*Vector3.up*TrafficShapes.Lift;
            d.Facing=body.rotation*Vector3.forward;
            d.Speed=Mathf.Max(0,Vector3.Dot(body.linearVelocity,d.Facing));
            if(d.Position.y<-30) { d.Active=false;Hide();return; }
            bool calm=body.linearVelocity.sqrMagnitude<.12f && body.angularVelocity.sqrMagnitude<.1f;
            rest=calm?rest+dt:0;
            // Look around, breathe out and start the engine again.
            if(rest>1.4f+d.Index%5*.35f && (body.rotation*Vector3.up).y>.93f)
            {
                rest=0;
                if(home.Resume(d)) { Settle(false);pace=0; }
            }
        }

        void Follow(float dt)
        {
            Pose(out var at,out var turn);
            var step=at-body.position;
            var own=Driver.Velocity;
            if(step.sqrMagnitude>36) { body.position=at;body.rotation=turn;body.linearVelocity=own;return; }
            // After a bump the body eases back into its lane instead of jumping there.
            var extra=step/dt-own;
            body.linearVelocity=own+Vector3.ClampMagnitude(extra,Mathf.Max(3,Driver.Speed*.5f));
            var delta=turn*Quaternion.Inverse(body.rotation);
            if(delta.w<0) delta=new Quaternion(-delta.x,-delta.y,-delta.z,-delta.w);
            delta.ToAngleAxis(out float angle,out var axis);
            float rate=angle*Mathf.Deg2Rad/dt;
            body.angularVelocity=rate<.0001f || float.IsInfinity(axis.x)?Vector3.zero:axis*Mathf.Min(rate,2.4f);
        }

        void OnCollisionEnter(Collision hit)
        {
            if(!Shown) return;
            bool player=hit.rigidbody && hit.rigidbody.TryGetComponent<TrainingCar>(out _);
            if(touched<=0)
            {
                float force=hit.impulse.magnitude/1000;
                if(force>.25f) { touched=.25f;home.Bump(this,force,player); }
            }
            if(Free) return;
            Settle(true);
            rest=0;
            home.Knock(this);
        }

        // Called once a picture. Distance is from the camera.
        public void Draw(float dt,float distance,float reach)
        {
            var d=Driver;
            bool near=distance<(fine?reach*1.1f:reach);
            if(near!=fine || !filter.sharedMesh) { fine=near;filter.sharedMesh=TrafficShapes.Body(kind,fine); }
            float along=Vector3.Dot(body.linearVelocity,transform.forward),speed=Free?0:along;
            var w=TrafficShapes.Wheels[kind];
            roll=(roll+speed*dt/w.x)%(2*Mathf.PI);
            if(dt>0)
            {
                // The front wheels follow the bend. The body leans on its springs.
                float bend=body.angularVelocity.y,ease=1-Mathf.Exp(-9*dt);
                if(speed>.4f) steer=Mathf.Lerp(steer,Mathf.Clamp(Mathf.Atan(bend*w.z*2/Mathf.Max(speed,1.2f)),-.62f,.62f),ease);
                float push=Free?0:Mathf.Clamp((along-pace)/dt,-9,6);
                pace=along;
                nod=Mathf.Lerp(nod,-push*(kind<5?.24f:.16f),1-Mathf.Exp(-5*dt));
                sway=Mathf.Lerp(sway,Free?0:Mathf.Clamp(bend*speed*.34f,-3,3),1-Mathf.Exp(-4*dt));
                shell.localRotation=Quaternion.Euler(nod,0,sway);
            }
            coat.SetVector(State,new Vector4(roll,steer,d.Braking || Free?1:0,Free?2:d.Signal));
        }

        void OnDestroy() { if(coat) Destroy(coat); }
    }

    // The colours that vehicles wear. All operators are invented.
    internal readonly struct TrafficPaint
    {
        public readonly Color First,Second;
        TrafficPaint(int first,int second)
        {
            Color Of(int c)=>new Color((c>>16)/255f,(c>>8&255)/255f,(c&255)/255f,1);
            First=Of(first);Second=Of(second);
        }
        // Pairs of body and second colour. Common ones stand in the list more than once.
        static readonly int[][] all={
            new[]{0xC8281E,0xD5D8D6, 0xC8281E,0xD5D8D6, 0xC8281E,0xD5D8D6, 0x1E7A4C,0xDFE3E0, 0xE0A81C,0xE0A81C, 0x1C2333,0x1C2333, 0xC8281E,0xD5D8D6},
            new[]{0xE6E8E8,0, 0xAEB4B8,0, 0x5B6268,0, 0x17191C,0, 0x17191C,0, 0x22355A,0, 0x6E1A1E,0, 0xB9AC92,0, 0xD9DCDD,0, 0x2E4A44,0},
            new[]{0xE9E4D4,0, 0x7FB6C4,0, 0xD98A78,0, 0xDDE0E0,0, 0x9AA887,0, 0x2B2E33,0, 0xE0C25A,0, 0x8E6A9A,0, 0xB4BABD,0},
            new[]{0xECEBE6,0, 0x16181B,0, 0x16181B,0, 0xA9AFB3,0, 0x4A3A44,0, 0xECEBE6,0, 0x39424C,0},
            new[]{0xE8E9E6,0xE8E9E6, 0xE8E9E6,0x2C6FA8, 0xE8E9E6,0xC8452E, 0xB3B9BC,0xB3B9BC, 0xD8D2BE,0x2E7A56, 0x2A4F80,0xE0E2DC, 0xE8E9E6,0xE8E9E6, 0xDDB23A,0x2A2C30},
            new[]{0xE8E2CF,0x1E8A5A, 0xE8E2CF,0x1E8A5A, 0xE8E2CF,0xC23A28, 0xDDE2E4,0x2C62A0},
            new[]{0xE4E6E2,0x2C62A0, 0x2F5C8C,0xE0E2DC, 0xE4E6E2,0xC8452E, 0xC9A93C,0x2A2C30, 0x3C6E55,0xDDE0D8, 0xE4E6E2,0x4A5058, 0x9C2F26,0xE6E2D6},
            new[]{0xA8241C,0xE8DCC0, 0xE6E4DA,0xD0661E, 0xA8241C,0xE8DCC0, 0xD9B02C,0xB02A22, 0x1F5C50,0xE4DFCC}};
        public static TrafficPaint Of(int kind,int colour)
        {
            var list=all[kind];
            int i=colour%(list.Length/2)*2;
            return new TrafficPaint(list[i],list[i+1]);
        }
        public static int Count(int kind)=>all[kind].Length/2;
    }
}
