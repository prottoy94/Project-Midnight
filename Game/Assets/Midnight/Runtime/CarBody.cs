using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Local +Z points forward, distances are in metres. The cabin, axles, lamp and
    // aero sockets all follow one set of body dimensions. Bodywork carries no colliders.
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
        readonly List<Mesh> panels=new List<Mesh>();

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
                int rim=GarageBook.Level(bits,GarageBook.Wheels);
                foreach(Transform part in wheels[i])
                    if(part.name!="Rubber")
                        part.GetComponent<Renderer>().sharedMaterial=kit.Tint(part.name=="Alloy"?
                            new[]{"859FB7","D59752","343C53"}[rim]:rim==2?"95DCE8":"14202C");
            }
            body.centerOfMass=new Vector3(0,-.12f,model==1?-.04f:.04f);
            body.ResetInertiaTensor();
            tyres[0].ResetSprungMasses();
            if(shell) { shell.gameObject.SetActive(false); Destroy(shell.gameObject); }
            ClearPanels();
            shell=new GameObject(c.name).transform;
            shell.SetParent(transform,false);
            BuildBody(kit,c,color);
        }

        void ClearPanels()
        {
            foreach(var m in panels) Destroy(m);
            panels.Clear();
        }
        void OnDestroy()
        {
            if(hero) Shader.SetGlobalVector(Footprint,Vector4.zero);
            ClearPanels();
        }

        void BuildBody(TrainingGround kit,Chassis c,string paint)
        {
            bool coupe=Model==1, saloon=Model==2;
            float end=c.length*.5f,w=c.track*.5f+.09f,h=c.height;
            const string dark="0A101F", glass="173550",chrome="94B0C5";
            Transform Socket(string id,float x,float y,float z)
            {
                var t=new GameObject(id).transform;
                t.SetParent(shell,false);
                t.localPosition=new Vector3(x,y,z);
                return t;
            }
            CameraAnchor=Socket("Chase",0,1,0);
            Transform Box(string name,float x,float y,float z,float width,float height,float length,string hex,float pitch=0)
            {
                var t=kit.Part(shell,name,new Vector3(x,y,z),new Vector3(width,height,length),hex);
                t.localRotation=Quaternion.Euler(pitch,0,0);
                if(hex==paint) t.GetComponent<Renderer>().sharedMaterial=kit.Tint(hex,2);
                return t;
            }
            // Each station is (z, half width, top, bottom). Flat faces preserve crisp
            // shoulder creases and allow each body to have its own profile.
            void Loft(string id,string hex,float inset,params Vector4[] profile)
            {
                var vertices=new List<Vector3>();
                var triangles=new List<int>();
                void Face(Vector3 a,Vector3 b,Vector3 d,Vector3 e)
                {
                    int j=vertices.Count;
                    vertices.Add(a);vertices.Add(b);vertices.Add(d);vertices.Add(e);
                    triangles.AddRange(new[]{j,j+1,j+2,j,j+2,j+3});
                }
                Vector3[] prev=null;
                foreach(var p in profile)
                {
                    float x=p.y,z=p.x,top=p.z,low=p.w;
                    Vector3[] row={new Vector3(-x,low,z),new Vector3(-x+inset,top,z),
                        new Vector3(x-inset,top,z),new Vector3(x,low,z)};
                    if(prev==null) Face(row[0],row[1],row[2],row[3]);
                    else for(int i=0;i<4;i++)
                    {
                        int j=(i+1)%4;
                        Face(prev[i],row[i],row[j],prev[j]);
                    }
                    prev=row;
                }
                Face(prev[3],prev[2],prev[1],prev[0]);
                var mesh=new Mesh{name=id};
                mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
                panels.Add(mesh);
                var t=Socket(id,0,0,0);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=kit.Tint(hex,hex==paint?2:hex==glass?4:0);
            }
            float rear=coupe?-1.67f:saloon?-1.52f:-1.79f;
            float roofRear=coupe?-.79f:saloon?-.97f:-1.45f;
            float roofFront=coupe?.06f:saloon?.36f:.31f;
            float screen=coupe?.94f:1.04f;
            Loft("Lower valance",dark,.035f,new Vector4(-end,.82f,.08f,-.06f),new Vector4(-end+.23f,w,.07f,-.083f),
                new Vector4(end-.22f,w,.065f,-.083f),new Vector4(end,.83f,.08f,-.06f));
            Loft("Coachwork",paint,.035f,new Vector4(-end,.82f,.43f,.055f),
                new Vector4(-end+.22f,w,.51f,.025f),new Vector4(-c.axle*.5f,w,.535f,.02f),
                new Vector4(.25f,w-.025f,.47f,.02f),new Vector4(c.axle*.5f,w,.45f,.02f),
                new Vector4(end-.19f,w-.03f,coupe?.33f:.41f,.03f),new Vector4(end,.815f,.31f,.075f));
            Loft("Glazing",glass,.115f,new Vector4(rear,.82f,.54f,.42f),
                new Vector4(roofRear,.847f,h-.035f,.44f),new Vector4(roofFront,.84f,h-.035f,.44f),
                new Vector4(screen,.81f,.485f,.4f));
            Loft("Roof",paint,.04f,new Vector4(roofRear-.035f,.747f,h,h-.06f),
                new Vector4(roofFront+.025f,.741f,h+.018f,h-.06f));
            Box("Bumper",0,.18f,end+.012f,1.02f,.185f,.035f,dark);
            Box("Splitter",0,-.022f,end+.012f,1.72f,.054f,.14f,dark);
            Box("Rear lip",0,.406f,-end-.018f,1.615f,.023f,.066f,paint);
            Box("Rear badge",0,.30f,-end-.04f,.078f,.065f,.022f,chrome);
            for(int j=0;j<3;j++) Box("Grille slat",0,.126f+.049f*j,end+.031f,.95f,.012f,.016f,"36445C");
            Box("Emblem",0,.285f,end+.031f,.14f,.045f,.024f,chrome);
            Box("Tail bar",0,.29f,-end-.012f,1.59f,.15f,.027f,dark);
            Box("Plate",0,.119f,-end-.023f,.42f,.105f,.03f,"D5E4F1");
            Box("Centre stop",0,h-.068f,roofRear-.075f,.39f,.026f,.028f,"FF305A");
            if(coupe) Box("Light bridge",0,.3f,-end-.036f,1.48f,.038f,.018f,"FF183D");
            for(int s=-1;s<=1;s+=2)
            {
                string side=s==1?"R":"L";
                var head=Socket("Lamp "+side,s*.579f,.282f,end+.022f);
                kit.Part(head,"Running light",Vector3.zero,new Vector3(.424f,.054f,.038f),"D2F8FF");
                var tail=Socket("Stop "+side,s*.55f,.307f,-end-.032f);
                kit.Part(tail,"Red",Vector3.zero,new Vector3(.45f,.078f,.019f),"FF1647");
                Box("Light core",s*.55f,.31f,-end-.049f,.33f,.022f,.013f,"FF9E97");
                if(saloon) Box("Reverse",s*.55f,.24f,-end-.05f,.35f,.023f,.025f,"EAF7FF");
                Box("Fog surround",s*.672f,.13f,end+.015f,.183f,.116f,.048f,dark);
                Box("Corner lamp",s*.683f,.142f,end+.044f,.118f,.036f,.022f,saloon?"B2E8F4":"FFD98B");
                Box("Tail reflector",s*.721f,.129f,-end-.027f,.149f,.031f,.032f,"CE2443");
                Box("Side trim",s*(w-.014f),.151f,0,.039f,.021f,c.axle-.66f,"34425E");
                Box("Front indicator",s*(w-.045f),.284f,c.axle*.5f+.215f,.047f,.036f,.117f,"FFD48A");
                Box("Sill",s*(w-.014f),.08f,0,.06f,.07f,c.axle-.69f,dark);
                Box("Mirror",s*(w+.033f),.567f,.55f,.201f,.115f,.2f,dark);
                Box("B pillar",s*.79f,(h+.45f)*.5f,coupe?-.58f:-.23f,.033f,h-.46f,.091f,dark)
                    .localRotation=Quaternion.Euler(0,0,s*13);
                Box("Handle",s*(w-.034f),.37f,-.48f,.051f,.042f,.18f,dark);
                if(saloon) Box("Rear handle",s*(w-.025f),.38f,-1.08f,.05f,.04f,.18f,dark);
                if(s==1 || Model!=0)
                {
                    var pipe=Socket("Exhaust "+side,s*.62f,.011f,-end-.025f);
                    kit.Part(pipe,"Chrome tip",Vector3.zero,new Vector3(.12f,.075f,.12f),chrome,false,PrimitiveType.Cylinder)
                        .localRotation=Quaternion.Euler(90,0,0);
                    Box("Outlet",s*.62f,.011f,-end-.106f,.085f,.068f,.012f,dark);
                }
                if(coupe) Box("Bonnet vent",s*.34f,.405f,1.63f,.21f,.036f,.315f,dark,9);
            }
            if(GarageBook.Level(parts,GarageBook.Aero+Model)>0)
            {
                float y=saloon?.81f:coupe?.562f:h+.03f;
                float z=Model==0?roofRear-.125f:-end+.12f;
                var wing=Socket("Aero mounts",0,y,z);
                kit.Part(wing,"Blade",Vector3.zero,new Vector3(1.78f,.075f,.30f),dark).localRotation=Quaternion.Euler(14,0,0);
                if(saloon) for(int s=-1;s<=1;s+=2)
                    kit.Part(wing,"Mount",new Vector3(s*.58f,-.16f,0),new Vector3(.05f,.33f,.15f),chrome);
            }
            int glow=GarageBook.Level(parts,GarageBook.Glow);
            if(glow!=0)
            {
                var color=glow==1?"35FFF2":"B05AFF";
                foreach(int s in new[]{-1,1}) Box("Light rail",s*w,-.039f,0,.039f,.035f,c.axle-.68f,color);
            }
        }
    }
}
