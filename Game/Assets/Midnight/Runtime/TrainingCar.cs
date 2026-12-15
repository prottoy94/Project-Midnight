using UnityEngine;

namespace Midnight
{
    public sealed class TrainingCar : MonoBehaviour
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
        public float SlipAngle => Mathf.Atan2(Vector3.Dot(body.linearVelocity, transform.right),
            Mathf.Max(1, Mathf.Abs(ForwardSpeed))) * Mathf.Rad2Deg;
        public int Gear => drive.Gear;
        public int ContactCount { get; private set; }

        Rigidbody body;
        DriveModel drive = new DriveModel();
        readonly WheelCollider[] tyres = new WheelCollider[4];
        readonly Transform[] wheels = new Transform[4];
        const float Radius = .34f;

        internal void Create(TrainingGround ground, bool rival = false)
        {
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearDamping = .036f;
            body.angularDamping = .7f;
            gameObject.layer = 2; // exclude the chassis from camera probes
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0,.22f,0);
            box.size = new Vector3(1.8f,.6f,4.15f);
            var cabin = gameObject.AddComponent<BoxCollider>();
            cabin.center = new Vector3(0,.72f,-.19f);
            cabin.size = new Vector3(1.53f,.49f,1.95f);

            void Body(string name, float y, float z, float width, float height, float length, string color, float pitch = 0)
            {
                if (rival && (name == "Shell" || name == "Beltline" || name == "Bonnet" || name == "Roof"))
                    color = name == "Roof" ? "86FCFF" : "1AB8E1";
                ground.Part(transform,name,new Vector3(0,y,z),new Vector3(width,height,length),color)
                    .localRotation = Quaternion.Euler(pitch,0,0);
            }
            Body("Splitters",-.03f,0,1.86f,.12f,4.27f,"0C101B");
            Body("Shell",.205f,0,1.84f,.42f,4.18f,"E37D22");
            Body("Beltline",.43f,-.6f,1.8f,.16f,2.92f,"FFA331");
            Body("Bonnet",.42f,1.3f,1.78f,.1f,1.55f,"FFB139",4);
            Body("Glass",.69f,-.28f,1.61f,.45f,1.7f,"19324A");
            Body("Windshield",.69f,.75f,1.58f,.09f,.84f,"28516B",33);
            Body("Hatch",.7f,-1.32f,1.58f,.09f,.75f,"19324A",-37);
            Body("Roof",.94f,-.32f,1.62f,.08f,1.68f,"FFAD39");
            Body("Tail trim",.28f,-2.1f,1.76f,.17f,.035f,"181023");
            Body("Registration",.11f,-2.106f,.44f,.14f,.04f,"E8E6DA");
            Body("Grille",.15f,2.105f,.82f,.16f,.05f,"090F1C");
            Body("Grille badge",.22f,2.14f,.15f,.046f,.022f,"9DBDD5");
            Body("Lower intake",.016f,2.115f,1.31f,.08f,.05f,"151F31");
            Body("Sun strip",.827f,.715f,1.55f,.045f,.19f,"111C31",33);
            Body("Spoiler",.67f,-1.93f,1.78f,.06f,.29f,"232131");
            for (int side = -1; side <= 1; side += 2)
            {
                ground.Part(transform,"Spoiler support",new Vector3(.55f*side,.57f,-1.93f),new Vector3(.06f,.16f,.1f),"232131");
                ground.Part(transform,"Tail light",new Vector3(.59f*side,.3f,-2.13f),new Vector3(.5f,.09f,.04f),"FF224A");
                ground.Part(transform,"Headlamp",new Vector3(.59f*side,.3f,2.1f),new Vector3(.48f,.1f,.04f),"EEFCFF");
                ground.Part(transform,"Mirror",new Vector3(.938f*side,.59f,.54f),new Vector3(.22f,.12f,.19f),"12192A");
                ground.Part(transform,"Handle",new Vector3(.924f*side,.34f,-.67f),new Vector3(.023f,.05f,.22f),"141B2C");
                ground.Part(transform,"Sill",new Vector3(.925f*side,.05f,0),new Vector3(.03f,.07f,1.9f),"1A2436");
                ground.Part(transform,"Tail inset",new Vector3(.59f*side,.3f,-2.154f),new Vector3(.32f,.031f,.013f),"940922");
                ground.Part(transform,"Pillar",new Vector3(.805f*side,.68f,-.3f),new Vector3(.04f,.48f,.085f),"0E1222");
            }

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
                ground.Part(pivot,"Rubber",Vector3.zero,new Vector3(.68f,.135f,.68f),
                    "080B12",false,PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0,0,90);
                ground.Part(pivot,"Alloy",new Vector3(side*.136f,0,0),new Vector3(.45f,.01f,.45f),
                    "7F96A5",false,PrimitiveType.Cylinder).localRotation = Quaternion.Euler(0,0,90);
                for (int j = 0; j < 3; j++)
                    ground.Part(pivot,"Spoke",new Vector3(side*.15f,0,0),new Vector3(.018f,.052f,.4f),"283042")
                        .localRotation = Quaternion.Euler(j*60,0,0);
            }
            body.centerOfMass = new Vector3(0,-.12f,.04f);
            tyres[0].ConfigureVehicleSubsteps(5f, 8, 4);
            ResetCar();
        }

        internal void Style(TrainingGround kit,string color,bool tyres)
        {
            frontGrip=tyres ? 1.34f : 1.18f;
            rearGrip=tyres ? 1.4f : 1.25f;
            foreach(string part in new[]{"Shell","Beltline","Bonnet","Roof"})
                transform.Find(part).GetComponent<MeshRenderer>().sharedMaterial=kit.Tint(color,2);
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
            foreach (var wheel in tyres)
            {
                wheel.motorTorque = wheel.steerAngle = 0;
                wheel.brakeTorque = brakePerWheel;
            }
            body.WakeUp();
        }

        public void Apply(DriverCommand cmd, bool stop)
        {
            drive.Step(cmd,ForwardSpeed,Time.fixedDeltaTime);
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
                wheel.motorTorque = front && !stop ? drive.Drive * torquePerWheel : 0;
                wheel.brakeTorque = (locked || stop ? 1 : drive.Brake) * brakePerWheel * (front ? 1 : .72f);
                if (wheel.isGrounded) ContactCount++;
            }
        }

        void LateUpdate()
        {
            for(int i=0;i<4;i++)
            {
                tyres[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                wheels[i].SetPositionAndRotation(pos,rot);
            }
        }
    }
}
