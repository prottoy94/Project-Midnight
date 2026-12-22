using UnityEngine;

namespace Midnight
{
    // Local +Z points forward, distances are in metres. CarDesigns holds the visible
    // shapes. The colliders and wheels below set the handling and stay independent.
    public sealed partial class TrainingCar
    {
        public int Model { get; private set; }=-1;
        public float BoostLeft { get; private set; }
        public float BoostCapacity { get; private set; }
        public bool Boosting { get; private set; }
        public float EngineTone { get; private set; }=1;
        public Transform CameraAnchor { get; private set; }
        int parts;
        bool hero;
        static readonly int Footprint=Shader.PropertyToID("_MidnightFootprint");
        static readonly int Direction=Shader.PropertyToID("_MidnightDirection");
        static readonly int SillLight=Shader.PropertyToID("_MidnightLight");

        // Project a contact shadow and the equipped light kit onto roads in car space.
        // Height rejection prevents lighting the lower road at stacked crossings.
        void UpdateFootprint()
        {
            if(!hero || Model<0) return;
            Vector3 centre=transform.position, f=transform.forward;
            var c=GarageBook.Current.cars[Model];
            Shader.SetGlobalVector(Footprint,new Vector4(centre.x,centre.y,centre.z,c.length*.5f));
            Shader.SetGlobalVector(Direction,new Vector4(f.x,f.y,f.z,c.track*.5f));
            int glow=GarageBook.Level(parts,GarageBook.Glow);
            Shader.SetGlobalVector(SillLight,glow==1?new Vector4(.025f,.62f,.85f,0):
                glow==2?new Vector4(.42f,.035f,.96f,0):Vector4.zero);
        }
        string currentColour;
        float frontShare=1;
        Transform shell;
        BoxCollider lower,upper;
        const float Sit=.062f;
        MeshRenderer fittings;
        Material dimmed,lit,empty,emptyLit;
        readonly Transform[] calipers=new Transform[4];

        // A driver sits in the car whenever it leaves the garage.
        public bool Crewed { get; set; }=true;
        bool held;

        internal void Style(TrainingGround kit,string tint,bool tyres)=>Configure(kit,0,tyres?1:0,tint);

        internal void Configure(TrainingGround kit,int model,int bits,string tint=null)
        {
            string color=tint??new[]{"FF9836","F03676","46DFC9"}[GarageBook.Level(bits,GarageBook.Paint)];
            if(Model==model && parts==bits && color==currentColour) return;
            var tune=new CarTune(model,bits);
            var c=tune.Model;
            Model=model; parts=bits; currentColour=color;
            mass=body.mass=c.mass;
            frontShare=c.drive=="AWD"?.47f:c.drive=="RWD"?0:1;
            torquePerWheel=tune.Torque; brakePerWheel=tune.Brake;
            frontGrip=tune.Front; rearGrip=tune.Rear;
            springRate=tune.Spring;
            damping=4800*Mathf.Sqrt((springRate/37500)*(mass/1220));
            BoostLeft=BoostCapacity=tune.BoostSeconds;
            EngineTone=c.exhaust;
            lower.size=new Vector3(c.track+.16f,.60f,c.length-.03f);
            upper.size=new Vector3(1.53f,c.height-.50f,model==2?2.2f:1.95f);
            upper.center=new Vector3(0,.225f+c.height*.5f,model==1?-.38f:-.19f);
            for(int i=0;i<4;i++)
            {
                var t=tyres[i];
                t.transform.localPosition=new Vector3((i%2==0?-1:1)*c.track*.5f,.01f,
                    (i<2?1:-1)*c.axle*.5f+.005f);
                t.suspensionSpring=new JointSpring{spring=springRate,damper=damping,targetPosition=.5f};
                var curve=t.forwardFriction;
                curve.stiffness=1+.045f*GarageBook.Level(bits,GarageBook.Brakes);
                t.forwardFriction=curve;
                Dress(wheels[i],CarMeshes.Wheel(model,i%2==0),kit.Tint(
                    new[]{"C3C8CE","B97F42","4A5058"}[GarageBook.Level(bits,GarageBook.Wheels)],CarMeshes.Kind));
                Dress(calipers[i],CarMeshes.Brake(i%2==0),kit.Tint(
                    new[]{"3C4046","B3140E","D8A514"}[GarageBook.Level(bits,GarageBook.Brakes)],CarMeshes.Kind));
            }
            body.centerOfMass=new Vector3(0,-.12f,model==1?-.04f:.04f);
            body.ResetInertiaTensor();
            tyres[0].ResetSprungMasses();
            if(shell) { shell.gameObject.SetActive(false); Destroy(shell.gameObject); }
            shell=new GameObject(c.name).transform;
            shell.SetParent(transform,false);
            // Springs settle about 7 cm. Sit the visible body down over the tyres.
            shell.localPosition=Vector3.down*Sit;
            BuildBody(kit,c,color);
        }

        void OnDestroy()
        {
            if(hero) Shader.SetGlobalVector(Footprint,Vector4.zero);
        }

        static MeshRenderer Dress(Transform at,Mesh mesh,Material material)
        {
            if(!at.TryGetComponent(out MeshFilter filter)) filter=at.gameObject.AddComponent<MeshFilter>();
            if(!at.TryGetComponent(out MeshRenderer view)) view=at.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh=mesh;
            view.sharedMaterial=material;
            return view;
        }

        void BuildBody(TrainingGround kit,Chassis c,string paint)
        {
            Transform Socket(string id,float x,float y,float z)
            {
                var t=new GameObject(id).transform;
                t.SetParent(shell,false);
                t.localPosition=new Vector3(x,y,z);
                return t;
            }
            CameraAnchor=Socket("Chase",0,1+Sit,0);
            // Red switches the stop lamps and green seats the driver.
            dimmed=kit.Tint("00FF00",CarMeshes.Kind);
            lit=kit.Tint("FFFF00",CarMeshes.Kind);
            empty=kit.Tint("000000",CarMeshes.Kind);
            emptyLit=kit.Tint("FF0000",CarMeshes.Kind);
            Dress(Socket("Coachwork",0,0,0),CarMeshes.Body(Model,true),kit.Tint(paint,2));
            fittings=Dress(Socket("Fittings",0,0,0),CarMeshes.Body(Model,false),dimmed);
            if(GarageBook.Level(parts,GarageBook.Aero+Model)>0)
            {
                var mounts=Socket("Aero mounts",0,0,0);
                Dress(mounts,CarMeshes.Aero(Model,false),empty);
                var painted=CarMeshes.Aero(Model,true);
                if(painted) Dress(Socket("Aero paint",0,0,0),painted,kit.Tint(paint,2));
            }
            int glow=GarageBook.Level(parts,GarageBook.Glow);
            if(glow!=0)
                foreach(int s in new[]{-1,1})
                    kit.Part(shell,"Light rail",new Vector3(s*(c.track*.5f+.015f),-.178f,0),new Vector3(.03f,.014f,c.axle-.84f),"FFFFFF")
                        .GetComponent<Renderer>().sharedMaterial=kit.Tint(glow==1?"35FFF2":"B05AFF",6);
        }

        void UpdateLamps()
        {
            if(!fittings) return;
            bool stopping=drive.Brake>.05f || held && Crewed;
            fittings.sharedMaterial=stopping?(Crewed?lit:emptyLit):Crewed?dimmed:empty;
            for(int i=0;i<4;i++)
                calipers[i].SetPositionAndRotation(wheels[i].position,transform.rotation*Quaternion.Euler(0,tyres[i].steerAngle,0));
        }
    }
}
