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
        static readonly Task<CarShape>[] bodies=new Task<CarShape>[GarageBook.Fleet];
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
            mesh=Pack(id,shape(),paint,model);
            // A kit without painted pieces is asked for only once.
            if(!mesh) missing.Add(id);
            return ready[id]=mesh;
        }
        public static Mesh Body(int model,bool paint)=>Get((paint?"Coachwork ":"Fittings ")+model,()=>Start(model).Result,paint,model);
        // The front, side and rear kits.
        public static Mesh Bolted(int slot,int model,int option,bool paint)
        {
            string id=$"Kit {slot} {model} {option}{(paint?" paint":"")}";
            return missing.Contains(id)?null:Get(id,()=>slot==GarageBook.Front?CarDesigns.Front(model,option):
                slot==GarageBook.Sides?CarDesigns.Sides(model,option):CarDesigns.Aero(model,option),paint,model);
        }
        static readonly HashSet<string> missing=new HashSet<string>();
        public static Mesh Wheel(int design,bool left)=>Get((left?"Left wheel ":"Right wheel ")+design,
            ()=>left?CarWheel.Build(design).Flip():CarWheel.Build(design),false,0);
        public static Mesh Brake(bool left)=>Get(left?"Left brake":"Right brake",
            ()=>left?CarWheel.Brakes().Flip():CarWheel.Brakes(),false,0);

        // Builds everything a car is made of, for cars that appear while somebody drives.
        public static void Ready(int model,ulong bits)
        {
            foreach(bool paint in new[]{true,false})
            {
                Body(model,paint);
                foreach(int slot in new[]{GarageBook.Front,GarageBook.Sides,GarageBook.Aero})
                    if(GarageBook.Level(bits,slot)>0) Bolted(slot,model,GarageBook.Level(bits,slot),paint);
            }
            foreach(bool left in new[]{true,false}) { Wheel(GarageBook.Rim(model,bits),left);Brake(left); }
        }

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
            var c=GarageBook.Current.cars[model];
            var inside=new Color32((byte)Mathf.RoundToInt(c.roof*200),(byte)Mathf.RoundToInt((c.seat+1)*127),(byte)(c.rows>1?255:0),0);
            var plate=new Color32((byte)Mathf.RoundToInt(c.plate*500),(byte)model,0,0);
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
                        var told=k==(int)Coat.Plate?plate:inside;
                        told.a=(byte)k;
                        finish.Add(told);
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
