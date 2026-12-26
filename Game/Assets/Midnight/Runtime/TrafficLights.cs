using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Lamps, light on the road and the shadow under each vehicle, all in one draw call.
    // Nothing is allocated while the game runs.
    internal sealed class TrafficLights
    {
        const int Each=12,Quads=TrafficFlow.Most*Each;
        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 At;public Vector4 Shape,Tone,Way; }
        static readonly Vector2[] Square={new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)};
        // Height of the front and rear lamps over the road, and how far the rear ones stand apart.
        static readonly Vector3[] lamps={new Vector3(.70f,.80f,.70f),new Vector3(.65f,.82f,.72f),new Vector3(.73f,.95f,.66f),new Vector3(.78f,1.16f,.74f),
            new Vector3(.82f,1.05f,.78f),new Vector3(.86f,1.18f,.88f),new Vector3(.72f,.78f,.82f),new Vector3(.79f,1.45f,1.10f)};
        static readonly Vector3 White=new Vector3(1,.93f,.80f),Red=new Vector3(1,.03f,.015f),Amber=new Vector3(1,.38f,.03f);

        readonly Corner[] corners=new Corner[Quads*4];
        readonly Mesh mesh;
        readonly Material paint;
        readonly MeshRenderer view;
        int used,warm=4;

        public TrafficLights(Transform parent)
        {
            mesh=new Mesh{name="Traffic lights"};
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(Quads*4,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,4));
            var order=new int[Quads*6];
            for(int i=0;i<Quads;i++)
                for(int k=0;k<6;k++) order[i*6+k]=i*4+(k<3?k:k==3?0:k-2);
            mesh.SetIndexBufferParams(order.Length,IndexFormat.UInt32);
            mesh.SetIndexBufferData(order,0,0,order.Length);
            mesh.subMeshCount=1;
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*20000);
            paint=new Material(Resources.Load<Shader>("NightTraffic")){name="Traffic lights",renderQueue=3005};
            var item=new GameObject("Lights");
            item.transform.SetParent(parent,false);
            item.AddComponent<MeshFilter>().sharedMesh=mesh;
            view=item.AddComponent<MeshRenderer>();
            view.sharedMaterial=paint;
            view.shadowCastingMode=ShadowCastingMode.Off;
            view.receiveShadows=false;
            view.lightProbeUsage=LightProbeUsage.Off;
            view.enabled=false;
        }

        void Quad(Vector3 at,float size,int part,Vector3 tone,float power,Vector4 way)
        {
            for(int k=0;k<4;k++)
                corners[used++]=new Corner{At=at,Shape=new Vector4(Square[k].x,Square[k].y,size,part),Tone=tone*power,Way=way};
        }
        // A piece of road in the car's own directions: across, along, and what the shader needs to know.
        void Ground(Vector3 at,Vector3 side,Vector3 f,float half,float from,float to,int part,float size,Vector4 tone)
        {
            for(int k=0;k<4;k++)
            {
                float x=Square[k].x*half,z=Square[k].y<0?from:to;
                corners[used++]=new Corner{At=at+side*x+f*z,Shape=new Vector4(x,part==3?z:z-from,size,part),Tone=tone};
            }
        }

        public void Draw(CityTraffic traffic,Vector3 eye,Vector3 look,bool high,bool still)
        {
            used=0;
            var cars=traffic.Cars;
            for(int i=0;i<cars.Count;i++)
            {
                var car=cars[i];
                if(!car.Shown) continue;
                float gap=traffic.Distance(i);
                var t=car.transform;
                Vector3 p=t.position,f=t.forward,side=t.right,up=t.up;
                var to=eye-p;
                // Everything a car lights lies within 40 m of it.
                if(gap>60 && Vector3.Dot(to,look)>0) continue;
                var d=car.Driver;
                var size=d.Size;
                var lamp=lamps[d.Kind];
                var road=p-up*(TrafficShapes.Lift-.035f);
                float exact=high?traffic.Exact(i):0,rest=1-exact;
                bool dark=up.y<.5f;
                var way=new Vector4(f.x,f.y,f.z,(d.Colour*.6180340f+.137f)%1);
                float mid=(size.Front-size.Rear)*.5f;
                if(rest>.01f && !dark && gap<210)
                    Ground(road+f*mid,side,f,size.Half+.4f,-(size.Front+size.Rear)*.5f-.4f,(size.Front+size.Rear)*.5f+.4f,3,0,
                        new Vector4(size.Half-.13f,(size.Front+size.Rear)*.5f-.44f,0,.94f*rest));
                if(rest>.01f && !dark)
                    Ground(road+f*size.Front+up*.01f,side,f,6.5f,.1f,33,2,0,(Vector4)(White*(.15f*rest)));
                bool brake=d.Braking || car.Free;
                if(rest>.01f && !dark && gap<150)
                    Ground(road-f*size.Rear,side,-f,size.Half+1.6f,0,4.2f,4,lamp.z-.1f,(Vector4)(Red*((brake?.085f:.030f)*rest)));
                // Lamps shine at whoever stands in their beam.
                float facing=Vector3.Dot(to,f)/Mathf.Max(gap,.1f),wide=size.Half-.24f;
                float front=Mathf.Clamp01((facing-.05f)/.55f),back=Mathf.Clamp01((-facing-.05f)/.45f);
                front*=front;
                for(int s=-1;s<=1;s+=2)
                {
                    if(front>.01f)
                    {
                        var at=p+side*(s*wide)+up*(lamp.x-TrafficShapes.Lift)+f*size.Front;
                        // Glare grows with the distance, up to a point.
                        Quad(at,Mathf.Min(.70f,.20f+gap*.013f),0,White,front*(high?2.2f:1.5f),way);
                        Quad(at,lamp.x,5,White,front*.62f,way);
                    }
                    if(back>.01f)
                    {
                        var at=p+side*(s*lamp.z)+up*(lamp.y-TrafficShapes.Lift)-f*size.Rear;
                        Quad(at,Mathf.Min(.40f,.15f+gap*.007f)*(brake?1.35f:1),0,Red,back*(brake?1.6f:.62f),way);
                        Quad(at,lamp.y,5,Red,back*(brake?.44f:.17f),way);
                    }
                    int signal=car.Free?2:d.Signal;
                    if(signal==2 || signal==s)
                        Quad(p+side*(s*(size.Half-.04f))+up*((facing>0?lamp.x:lamp.y-.12f)-TrafficShapes.Lift)+f*(facing>0?size.Front-.05f:-size.Rear+.03f),
                            .34f,1,Amber,1.3f*Mathf.Max(front,back),way);
                }
            }
            // The graphics card prepares the shader in the first pictures and not when the first car comes.
            bool ready=warm==0;
            if(!ready) warm--;
            if(used==0 && !ready) Quad(eye+look*9,0,3,Vector3.zero,0,Vector4.zero);
            view.enabled=used>0;
            if(used==0) return;
            const MeshUpdateFlags quick=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
            mesh.SetVertexBufferData(corners,0,0,used,0,quick);
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,used/4*6){bounds=mesh.bounds,vertexCount=used},quick);
        }
        public void Hide()=>view.enabled=false;
        public void Dispose() { Object.Destroy(mesh);Object.Destroy(paint); }
    }
}
