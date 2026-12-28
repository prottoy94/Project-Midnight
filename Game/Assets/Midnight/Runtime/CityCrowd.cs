using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Draws the people of the crossing that lies nearest to the camera: two draw calls for up to
    // several hundred of them, and one more for the soft shadows at their feet.
    internal sealed class CityCrowd
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Shape { public Vector3 At;public float Yaw,Phase,Swing,Tall;public uint Flags,Skin,Hair,Top,Legs; }
        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 At;public Vector4 Shape,Tone,Way; }

        readonly CrowdWalk[] walks;
        readonly Shape[] near,far;
        readonly GraphicsBuffer nearData,farData;
        readonly MaterialPropertyBlock nearBlock=new MaterialPropertyBlock(),farBlock=new MaterialPropertyBlock();
        readonly Material paint,shade;
        readonly Mesh body,simple,ground;
        readonly Corner[] corners;
        readonly MeshRenderer floor;
        readonly GameObject root;
        readonly Plane[] frame=new Plane[6];
        CrowdWalk last;
        int warm=4;

        public CityCrowd()
        {
            walks=new[]{new CrowdWalk('E'),new CrowdWalk('F')};
            int most=Mathf.Max(walks[0].People.Length,walks[1].People.Length);
            near=new Shape[most];far=new Shape[most];
            nearData=new GraphicsBuffer(GraphicsBuffer.Target.Structured,most,48);
            farData=new GraphicsBuffer(GraphicsBuffer.Target.Structured,most,48);
            nearBlock.SetBuffer("_People",nearData);
            farBlock.SetBuffer("_People",farData);
            paint=new Material(Resources.Load<Shader>("Crowd")){name="People"};
            body=CrowdShapes.Body(true);simple=CrowdShapes.Body(false);
            corners=new Corner[most*4];
            ground=new Mesh{name="Shadows of people"};
            ground.MarkDynamic();
            ground.SetVertexBufferParams(most*4,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,4));
            var order=new int[most*6];
            for(int i=0;i<most;i++)
                for(int k=0;k<6;k++) order[i*6+k]=i*4+(k<3?k:k==3?0:k-2);
            ground.SetIndexBufferParams(order.Length,IndexFormat.UInt32);
            ground.SetIndexBufferData(order,0,0,order.Length);
            ground.subMeshCount=1;
            ground.bounds=new Bounds(Vector3.zero,Vector3.one*20000);
            shade=new Material(Resources.Load<Shader>("NightTraffic")){name="Shadows of people",renderQueue=3002};
            root=new GameObject("People");
            root.AddComponent<MeshFilter>().sharedMesh=ground;
            floor=root.AddComponent<MeshRenderer>();
            floor.sharedMaterial=shade;
            floor.shadowCastingMode=ShadowCastingMode.Off;
            floor.receiveShadows=false;
            floor.lightProbeUsage=LightProbeUsage.Off;
            floor.enabled=false;
        }

        public CrowdWalk Walk(char node)=>walks[CrossingLayout.Nodes.IndexOf(node)];
        public int Drawn { get; private set; }

        public void Hide() { if(floor) floor.enabled=false;last=null;Drawn=0; }

        // Once a picture, after the camera has moved. In free drive people make way for all cars.
        public void Draw(Camera eye,float time,float dt,bool high,bool racing,float rain,TrainingCar player,CityTraffic traffic)
        {
            Vector3 at=eye.transform.position;
            float seen=high?270:170;
            CrowdWalk walk=null;
            float best=(seen+70)*(seen+70);
            foreach(var w in walks)
            {
                float d=(w.Centre-at).sqrMagnitude;
                if(d<best) { best=d;walk=w; }
            }
            if(walk==null && warm==0) { Hide();return; }
            if(walk==null) walk=walks[0];
            if(walk!=last) { walk.Rest();last=walk; }
            walk.CarCount=0;
            if(!racing)
            {
                Add(walk,player.Centre,player.transform.forward,player.Velocity,1,2.35f,2.35f);
                if(traffic!=null && traffic.Open)
                    foreach(var car in traffic.Cars)
                        if(car.Shown && (car.Centre-walk.Centre).sqrMagnitude<110*110)
                        {
                            var size=car.Driver.Size;
                            Add(walk,car.Centre,car.transform.forward,car.Velocity,size.Half,size.Front,size.Rear);
                        }
            }
            int count=high?walk.People.Length:walk.People.Length*45/100;
            walk.Step(time,dt,count,racing);

            GeometryUtility.CalculateFrustumPlanes(eye,frame);
            float close=high?34:15;
            int a=0,b=0,quads=0;
            for(int i=0;i<count;i++)
            {
                var p=walk.People[i];
                float d=(p.At-at).sqrMagnitude;
                if(d>seen*seen || !Inside(p.At)) continue;
                int flags=p.Flags;
                if(rain>p.Shy) flags=flags&~CrowdWalk.Phone|CrowdWalk.Umbrella;
                var shape=new Shape{At=p.At,Yaw=p.Yaw*Mathf.Deg2Rad,Phase=p.Phase*Mathf.PI*2,Swing=CrowdWalk.Swing(p.Speed),Tall=p.Tall,
                    Flags=(uint)(flags|p.Seed<<16),Skin=p.Skin,Hair=p.Hair,Top=p.Top,Legs=p.Legs};
                if(d<close*close) near[a++]=shape; else far[b++]=shape;
                if(d>(high?120*120:70*70)) continue;
                for(int k=0;k<4;k++)
                {
                    float x=k<2?-.62f:.62f,z=k==0 || k==3?-.62f:.62f;
                    corners[quads*4+k]=new Corner{At=p.At+new Vector3(x,.022f,z),Shape=new Vector4(x,z,0,3),Tone=new Vector4(.02f,.02f,0,.62f)};
                }
                quads++;
            }
            // The first pictures prepare the graphics card, wherever the camera stands.
            if(warm>0)
            {
                warm--;
                var below=new Shape{At=at-Vector3.up*400,Tall=1};
                if(a==0) near[a++]=below;
                if(b==0) far[b++]=below;
            }
            Drawn=a+b;
            var bounds=new Bounds(walk.Centre,new Vector3(260,30,260));
            if(Drawn>0 && (at-walk.Centre).sqrMagnitude>400*400) bounds=new Bounds(at,Vector3.one*900);
            Send(eye,body,near,a,nearData,nearBlock,bounds);
            Send(eye,simple,far,b,farData,farBlock,bounds);
            floor.enabled=quads>0;
            if(quads==0) return;
            const MeshUpdateFlags quick=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
            ground.SetVertexBufferData(corners,0,0,quads*4,0,quick);
            ground.SetSubMesh(0,new SubMeshDescriptor(0,quads*6){bounds=ground.bounds,vertexCount=quads*4},quick);
        }
        static void Add(CrowdWalk walk,Vector3 at,Vector3 f,Vector3 velocity,float half,float front,float rear)
        {
            if(walk.CarCount<walk.Cars.Length) walk.Cars[walk.CarCount++]=new CrowdWalk.Car{At=at,Facing=f,Velocity=velocity,Half=half,Front=front,Rear=rear};
        }
        bool Inside(Vector3 p)
        {
            p.y+=1;
            for(int i=0;i<4;i++) if(frame[i].GetDistanceToPoint(p)<-1.6f) return false;
            return true;
        }
        void Send(Camera eye,Mesh mesh,Shape[] shapes,int count,GraphicsBuffer data,MaterialPropertyBlock block,Bounds bounds)
        {
            if(count==0) return;
            data.SetData(shapes,0,0,count);
            var how=new RenderParams(paint){camera=eye,worldBounds=bounds,matProps=block,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false,lightProbeUsage=LightProbeUsage.Off};
            Graphics.RenderMeshPrimitives(how,mesh,0,count);
        }

        public void Dispose()
        {
            nearData.Dispose();farData.Dispose();
            foreach(var x in new Object[]{body,simple,ground,paint,shade,root}) Object.Destroy(x);
        }
    }
}
