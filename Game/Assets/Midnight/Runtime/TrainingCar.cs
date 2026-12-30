using UnityEngine;

namespace Midnight
{
    public sealed partial class TrainingCar : MonoBehaviour
    {
        [Header("Chassis and drive")]
        [Min(600)] public float mass = 1220;
        [Min(10)] public float torquePerWheel = 1060;
        [Min(10)] public float brakePerWheel = 2020;
        [Range(10,45)] public float steerDegrees = 33;
        [Range(.3f,2)] public float frontGrip = 1.18f, rearGrip = 1.25f, slideGrip = .84f;
        [Range(.1f,.8f)] public float suspensionTravel = .22f;
        public float springRate = 37500, damping = 4800;
        public bool Slide { get; private set; }
        public float ForwardSpeed => Vector3.Dot(Velocity, transform.forward);
        public float Speed => Velocity.magnitude;
        public Vector3 Velocity => carried?drift:body.linearVelocity;
        public float SlipAngle => Mathf.Atan2(Vector3.Dot(Velocity, transform.right),
            Mathf.Max(1, Mathf.Abs(ForwardSpeed))) * Mathf.Rad2Deg;
        public int Gear => drive.Gear;
        // An electric car has one gear, so its gauge follows the road speed.
        public float Rev => Electric?Mathf.Clamp01(Mathf.Abs(ForwardSpeed)/62):drive.Rev(ForwardSpeed);
        public int ContactCount { get; private set; }

        Rigidbody body;
        DriveModel drive = new DriveModel();
        readonly WheelCollider[] tyres = new WheelCollider[4];
        readonly Transform[] wheels = new Transform[4];
        const float Radius = .34f;

        internal void Create(TrainingGround ground, bool rival = false)
        {
            hero = !rival;
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearDamping = .036f;
            body.angularDamping = .7f;
            gameObject.layer = 2; // exclude the chassis from camera probes
            var box = lower = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0,.22f,0);
            box.size = new Vector3(1.8f,.6f,4.15f);
            var cabin = upper = gameObject.AddComponent<BoxCollider>();
            cabin.center = new Vector3(0,.72f,-.19f);
            cabin.size = new Vector3(1.53f,.49f,1.95f);

            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                var point = new GameObject(i < 2 ? "Front" : "Rear").transform;
                point.SetParent(transform,false);
                point.localPosition = new Vector3(side*.82f, .01f, i < 2 ? 1.31f : -1.3f);
                point.gameObject.layer = 2;
                var wheel = tyres[i] = point.gameObject.AddComponent<WheelCollider>();
                wheel.radius = Radius;
                wheel.mass = 22;
                wheel.suspensionDistance = suspensionTravel;
                wheel.suspensionSpring = new JointSpring { spring=springRate, damper=damping, targetPosition=.5f };
                wheel.forceAppPointDistance = .15f;
                var pivot = wheels[i] = new GameObject("Rolling wheel").transform;
                pivot.SetParent(transform,false);
                calipers[i] = new GameObject("Brake").transform;
                calipers[i].SetParent(transform,false);
            }
            body.centerOfMass = new Vector3(0,-.12f,.04f);
            tyres[0].ConfigureVehicleSubsteps(5f, 8, 4);
            Configure(ground,0,0,rival?"1AB8E1":null);
            ResetCar();
        }

        public void TogglePreset() => Slide = !Slide;
        public Vector3 Centre => carried?transform.position:body.position;
        public void ResetCar() => Place(TrainingGround.Grid,Quaternion.identity);
        // A driver of the city's traffic carries the car: no springs, no engine and nothing to bump into.
        // The wheels turn with the road and hang as low as those of a car that stands on its springs.
        bool carried,slowing;
        Vector3 drift;
        float spin,lock_;
        static float hang=-.07f;
        public bool Carried=>carried;
        internal void Carry(bool on)
        {
            if(carried==on) return;
            carried=on;
            if(on) { body.linearVelocity=body.angularVelocity=drift=Vector3.zero; }
            body.isKinematic=on;
            body.interpolation=on?RigidbodyInterpolation.None:RigidbodyInterpolation.Interpolate;
            lower.enabled=upper.enabled=!on;
            foreach(var tyre in tyres) tyre.enabled=!on;
        }
        internal void Ride(Vector3 road,Quaternion turn,Vector3 velocity,float steer,bool braking,float dt)
        {
            drift=velocity;
            slowing=braking;
            lock_=steer*Mathf.Rad2Deg;
            spin=Mathf.Repeat(spin+Vector3.Dot(velocity,turn*Vector3.forward)*dt/Radius*Mathf.Rad2Deg,360);
            transform.SetPositionAndRotation(road+turn*Vector3.up*(Radius-hang),turn);
            HangWheels();
            UpdateLamps();
        }
        void HangWheels()
        {
            for(int i=0;i<4;i++)
            {
                var at=tyres[i].transform.localPosition;
                at.x-=(i%2==0?-1:1)*CarDesigns.Inset;at.y=hang;
                wheels[i].SetPositionAndRotation(transform.TransformPoint(at),
                    transform.rotation*Quaternion.Euler(0,i<2?lock_:0,0)*Quaternion.Euler(spin,0,0));
            }
        }

        public void Place(Vector3 position,Quaternion rotation)
        {
            Carry(false);
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            drive = new DriveModel();
            BoostLeft=BoostCapacity;
            Boosting=false;
            foreach (var wheel in tyres)
            {
                wheel.motorTorque = wheel.steerAngle = 0;
                wheel.brakeTorque = brakePerWheel;
            }
            body.WakeUp();
        }

        // The garage turntable carries the car. Its tyres let go so that the body turns freely
        // while the springs still settle.
        internal void Present(Vector3 at,float heading,float dt)
        {
            Apply(default,true);
            Loose(true);
            Vector3 v=body.linearVelocity,turn=body.angularVelocity,gap=at-body.position;
            body.linearVelocity=new Vector3(gap.x*8,v.y,gap.z*8);
            turn.y=Mathf.DeltaAngle(body.rotation.eulerAngles.y,heading)*Mathf.Deg2Rad/dt;
            body.angularVelocity=turn;
        }
        bool loose;
        void Loose(bool on)
        {
            foreach(var wheel in tyres)
            {
                var pull=wheel.forwardFriction;
                pull.stiffness=on?0:1+.045f*GarageBook.Level(parts,GarageBook.Brakes);
                wheel.forwardFriction=pull;
                if(!on) continue;
                var grip=wheel.sidewaysFriction;
                grip.stiffness=0;
                wheel.sidewaysFriction=grip;
            }
            loose=on;
        }

        public void Apply(DriverCommand cmd, bool stop)
        {
            if(loose) Loose(false);
            Press();
            drive.Step(cmd,ForwardSpeed,Time.fixedDeltaTime);
            held=stop;
            Boosting=!stop && cmd.Boost && !cmd.Handbrake && drive.Drive>.05f &&
                BoostLeft>0 && ContactCount>=2 && ForwardSpeed>3;
            if(Boosting)
            {
                BoostLeft=Mathf.Max(0,BoostLeft-Time.fixedDeltaTime);
                body.AddForce(transform.forward*3.2f,ForceMode.Acceleration);
            }
            else if(!cmd.Boost && !stop) BoostLeft=Mathf.Min(BoostCapacity,BoostLeft+.16f*Time.fixedDeltaTime);
            ContactCount = 0;
            for (int i=0;i<4;i++)
            {
                bool front = i < 2;
                var wheel = tyres[i];
                bool locked = !front && cmd.Handbrake;
                var curve = wheel.sidewaysFriction;
                curve.stiffness = front ? frontGrip : locked ? .38f : Slide ? slideGrip : rearGrip;
                wheel.sidewaysFriction = curve;
                wheel.steerAngle = front ? drive.Steering * steerDegrees : 0;
                float share=front?frontShare:1-frontShare;
                wheel.motorTorque = stop?0:share*drive.Drive*torquePerWheel;
                wheel.brakeTorque = (locked || stop ? 1 : drive.Brake) * brakePerWheel * (front ? 1 : .72f);
                if (wheel.isGrounded) ContactCount++;
            }
        }

        // Large blades press the car down as it gains speed and hold it back a little.
        // Cars without them feel no extra force at all.
        void Press()
        {
            if(tune.Drag<=0 || ContactCount<2) return;
            Vector3 v=body.linearVelocity,down=-transform.up;
            float speed=ForwardSpeed,push=speed>0?speed*speed:0,half=tune.Model.axle*.5f;
            if(tune.PressFront>0) body.AddForceAtPosition(down*(tune.PressFront*push),transform.TransformPoint(0,-.1f,half));
            if(tune.PressRear>0) body.AddForceAtPosition(down*(tune.PressRear*push),transform.TransformPoint(0,-.1f,-half));
            body.AddForce(v*(-tune.Drag*v.magnitude));
        }

        void LateUpdate()
        {
            UpdateFootprint();
            if(carried) HangWheels();
            else for(int i=0;i<4;i++)
            {
                tyres[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                // The tyre stands just inside the wing it belongs to.
                pos-=transform.right*((i%2==0?-1:1)*CarDesigns.Inset);
                wheels[i].SetPositionAndRotation(pos,rot);
            }
            if(hero && ContactCount==4 && Speed<.2f) hang=transform.InverseTransformPoint(wheels[0].position).y;
            UpdateLamps();
        }
    }
}
