using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;

[assembly: InternalsVisibleTo("Midnight.Tests")]

namespace Midnight
{
    // Every car of one model shares the same meshes. The shapes are worked out on
    // background threads while the city loads, then uploaded when first needed.
    internal static class CarMeshes
    {
        public const int Kind=25;
        static readonly Task<CarShape>[] bodies=new Task<CarShape>[3];
        static readonly Dictionary<string,Mesh> ready=new Dictionary<string,Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Prepare()
        {
            for(int i=0;i<bodies.Length;i++) Start(i);
        }
        static Task<CarShape> Start(int model)=>
            bodies[model]??=Task.Run(()=>CarDesigns.Build(model));

        static Mesh Get(string id,Func<CarShape> shape,bool paint,int model)
        {
            if(ready.TryGetValue(id,out var mesh) && mesh) return mesh;
            return ready[id]=Pack(id,shape(),paint,model);
        }
        public static Mesh Body(int model,bool paint)=>Get((paint?"Coachwork ":"Fittings ")+model,()=>Start(model).Result,paint,model);
        public static Mesh Aero(int model,bool paint)=>Get((paint?"Aero paint ":"Aero ")+model,()=>CarDesigns.Aero(model),paint,model);
        public static Mesh Wheel(int model,bool left)=>Get((left?"Left wheel ":"Right wheel ")+model,
            ()=>left?CarWheel.Build(model).Flip():CarWheel.Build(model),false,model);
        public static Mesh Brake(bool left)=>Get(left?"Left brake":"Right brake",
            ()=>left?CarWheel.Brakes().Flip():CarWheel.Brakes(),false,0);

        // All four wheels and brakes of a car that never moves.
        public static Mesh Parked(int model)=>Get("Parked wheels "+model,()=>
        {
            var all=new CarShape(null);
            var c=GarageBook.Current.cars[model];
            for(int i=0;i<4;i++)
            {
                bool left=i%2==0;
                var at=new Vector3((left?-1:1)*(c.track*.5f-CarDesigns.Inset),-.012f,(i<2?1:-1)*c.axle*.5f+.005f);
                foreach(var shape in new[]{CarWheel.Build(model),CarWheel.Brakes()}) all.Add(left?shape.Flip():shape,at);
            }
            return all;
        },false,model);

        // The alpha channel names the material.
        public static Mesh Pack(string id,CarShape shape,bool paint,int model)
        {
            var at=new List<Vector3>();
            var normal=new List<Vector3>();
            var finish=new List<Color32>();
            var index=new List<int>();
            float roof=model==0?.98f:model==1?.815f:1.05f,seat=model==0?-.20f:model==1?-.42f:-.14f;
            for(int k=0;k<shape.Parts.Length;k++)
            {
                if((k==(int)Coat.Paint)!=paint) continue;
                var part=shape.Parts[k];
                int first=at.Count;
                // Drop points that no face uses, such as those inside the arches.
                var map=new int[part.At.Count];
                foreach(int i in part.Index)
                {
                    if(map[i]==0)
                    {
                        at.Add(part.At[i]);
                        normal.Add(part.Normal[i]);
                        // Glass carries the cabin layout. Plates carry their height and number.
                        finish.Add(k==(int)Coat.Plate?new Color32((byte)(model==0?170:model==1?150:190),(byte)model,0,(byte)k):
                            new Color32((byte)Mathf.RoundToInt(roof*200),(byte)Mathf.RoundToInt((seat+1)*127),
                            (byte)(model==1?0:255),(byte)k));
                        map[i]=at.Count;
                    }
                    index.Add(map[i]-1);
                }
            }
            if(at.Count==0) return null;
            var mesh=new Mesh{name=id};
            if(at.Count>65000) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(at);
            mesh.SetNormals(normal);
            if(!paint) mesh.SetColors(finish);
            mesh.SetTriangles(index,0);
            mesh.Optimize();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
