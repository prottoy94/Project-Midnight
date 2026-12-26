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
        public float ForwardSpeed => Vector3.Dot(body.linearVelocity, transform.forward);
        public float Speed => body.linearVelocity.magnitude;
        public Vector3 Velocity => body.linearVelocity;
        public float SlipAngle => Mathf.Atan2(Vector3.Dot(body.linearVelocity, transform.right),
            Mathf.Max(1, Mathf.Abs(ForwardSpeed))) * Mathf.Rad2Deg;
        public int Gear => drive.Gear;
        public float Rev => drive.Rev(ForwardSpeed);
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
        public Vector3 Centre => body.position;
        public void ResetCar() => Place(TrainingGround.Grid,Quaternion.identity);
        public void Place(Vector3 position,Quaternion rotation)
        {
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

        void LateUpdate()
        {
            UpdateFootprint();
            for(int i=0;i<4;i++)
            {
                tyres[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                // The tyre stands just inside the wing it belongs to.
                pos-=transform.right*((i%2==0?-1:1)*CarDesigns.Inset);
                wheels[i].SetPositionAndRotation(pos,rot);
            }
            UpdateLamps();
        }
    }
}
