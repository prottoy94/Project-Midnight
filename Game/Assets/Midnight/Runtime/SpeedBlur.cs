using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Midnight
{
    // Motion blur for the High preset. The city never moves, so the travel of the camera is enough
    // to know the path of every pixel. The cars move with it and keep sharp.
    public sealed class SpeedBlur : ScriptableRendererFeature
    {
        // How long the shutter stays open, in seconds. Always the same, whatever the frame rate.
        public const float Full=1/75f,Soft=1/150f;
        static readonly int BackId=Shader.PropertyToID("_SpeedBack"),CarsId=Shader.PropertyToID("_SpeedCars"),
            DepthId=Shader.PropertyToID("_SpeedDepth"),PathsId=Shader.PropertyToID("_SpeedPaths");
        static readonly Vector4[] travel=new Vector4[4];
        static bool shown;
        static Vector3 last,pace;
        static Quaternion facing=Quaternion.identity;
        static Vector3 swing; // axis times degrees in a second

        public static bool Shown=>shown;
        public static void Rest() { shown=false;pace=swing=Vector3.zero;last=Vector3.one*float.MaxValue; }

        // Where a fixed point of the street stood in the picture before the camera moved on.
        internal static Matrix4x4 Back(Vector3 at,Quaternion turn,Vector3 pace,Vector3 swing,float shutter)
        {
            var before=Quaternion.AngleAxis(-swing.magnitude*shutter,swing.sqrMagnitude>0?swing.normalized:Vector3.up)*turn;
            return Matrix4x4.TRS(at,turn,Vector3.one)*Matrix4x4.TRS(at-pace*shutter,before,Vector3.one).inverse;
        }

        // Call once a frame, after the camera has moved.
        internal static void Follow(Transform camera,float dt,float shutter,TrainingCar[] cars,Passing[] others=null)
        {
            Vector3 at=camera.position;
            var turn=camera.rotation;
            if(dt<=0) return;
            var delta=turn*Quaternion.Inverse(facing);
            if(delta.w<0) delta=new Quaternion(-delta.x,-delta.y,-delta.z,-delta.w);
            delta.ToAngleAxis(out float angle,out var axis);
            // A jump is a cut to a new view. It leaves no streaks.
            bool cut=(at-last).sqrMagnitude>Mathf.Max(9,14400*dt*dt) || angle>30;
            float ease=1-Mathf.Exp(-24*dt);
            pace=cut?Vector3.zero:Vector3.Lerp(pace,(at-last)/dt,ease);
            swing=cut || float.IsInfinity(axis.x)?Vector3.zero:Vector3.Lerp(swing,axis*(angle/dt),ease);
            last=at;facing=turn;
            shown=shutter>0 && (pace.sqrMagnitude>.25f || swing.sqrMagnitude>4);
            if(!shown) return;
            Shader.SetGlobalMatrix(BackId,Back(at,turn,pace,swing,shutter));
            for(int i=0;i<4;i++)
            {
                var car=i<cars.Length?cars[i]:null;
                bool on=car && car.gameObject.activeSelf;
                var v=car?car.Velocity*shutter:Vector3.zero;
                // In free drive the places of the rivals belong to the nearest traffic.
                if(!on && i>0 && others!=null && others[i-1].On) { on=true;v=others[i-1].Velocity*shutter; }
                travel[i]=new Vector4(v.x,v.y,v.z,on?1:0);
            }
            Shader.SetGlobalVectorArray(CarsId,travel);
        }

        Material ink;
        Streaks pass;

        public override void Create()=>pass=new Streaks{renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing};

        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data)
        {
            if(!shown || data.cameraData.cameraType!=CameraType.Game) return;
            if(!ink)
            {
                var shader=Resources.Load<Shader>("NightSpeed");
                if(!shader) return;
                ink=CoreUtils.CreateEngineMaterial(shader);
            }
            pass.Ink=ink;
            pass.requiresIntermediateTexture=true;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) { CoreUtils.Destroy(ink);ink=null; }

        sealed class Streaks : ScriptableRenderPass
        {
            sealed class Data { public TextureHandle Colour,Depth,Paths;public Material Ink; }
            static readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
            static readonly Vector4 whole=new Vector4(1,1,0,0);
            static readonly int ColourId=Shader.PropertyToID("_BlitTexture"),ScaleId=Shader.PropertyToID("_BlitScaleBias");
            public Material Ink;

            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
            {
                var images=frame.Get<UniversalResourceData>();
                if(images.isActiveTargetBackBuffer) return;
                var colour=images.activeColorTexture;
                var form=graph.GetTextureDesc(colour);
                form.clearBuffer=false;
                form.name="Speed colour";
                var result=graph.CreateTexture(form);
                form.name="Speed paths";
                form.format=UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16_SFloat;
                var paths=graph.CreateTexture(form);
                using(var build=graph.AddRasterRenderPass<Data>("Speed paths",out var data))
                {
                    data.Ink=Ink;
                    // The wet road is drawn late, so the finished depth is read and not its earlier copy.
                    data.Depth=images.activeDepthTexture;
                    build.UseTexture(data.Depth);
                    build.SetRenderAttachment(paths,0);
                    build.SetRenderFunc((Data d,RasterGraphContext context)=>
                    {
                        block.Clear();
                        block.SetTexture(DepthId,d.Depth);
                        block.SetVector(ScaleId,whole);
                        context.cmd.DrawProcedural(Matrix4x4.identity,d.Ink,0,MeshTopology.Triangles,3,1,block);
                    });
                }
                using(var build=graph.AddRasterRenderPass<Data>("Speed streaks",out var data))
                {
                    data.Ink=Ink;
                    data.Colour=colour;
                    data.Paths=paths;
                    build.UseTexture(colour);
                    build.UseTexture(paths);
                    build.SetRenderAttachment(result,0);
                    build.SetRenderFunc((Data d,RasterGraphContext context)=>
                    {
                        block.Clear();
                        block.SetTexture(ColourId,d.Colour);
                        block.SetTexture(PathsId,d.Paths);
                        block.SetVector(ScaleId,whole);
                        context.cmd.DrawProcedural(Matrix4x4.identity,d.Ink,1,MeshTopology.Triangles,3,1,block);
                    });
                }
                images.cameraColor=result;
            }
        }
    }
}
