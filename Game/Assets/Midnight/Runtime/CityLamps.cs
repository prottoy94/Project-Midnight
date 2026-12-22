using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Records the light sources while the streets are built. Bake sorts them into
    // 20 m squares and hands two small lookup textures to NightLight.hlsl. Lamps
    // never move, so nothing here runs while driving.
    public sealed class CityLamps
    {
        public const string Sodium="FFC68C", Warm="FFD3A0", Neutral="FFEBD2", Cool="DDE9FF";
        public const int Slots=12;
        public const float Square=20;
        const int PerRow=1024;
        public struct Lamp
        {
            public Vector3 At;
            public float Reach,Drop;
            public Vector3 Colour;
        }
        readonly List<Lamp> lamps=new List<Lamp>();
        public IReadOnlyList<Lamp> All=>lamps;
        Texture2D cells,list;
        static readonly int Map=Shader.PropertyToID("_LampMap"),Size=Shader.PropertyToID("_LampSize"),
            Cells=Shader.PropertyToID("_LampCells"),List=Shader.PropertyToID("_LampList");

        // A hooded street lantern. Ground is the surface below it, so a lamp on
        // the flyover cannot light the road underneath.
        public void Street(Vector3 at,float ground,string hex,float power,float reach=36)
            =>Add(at,hex,power,reach,Mathf.Max(.5f,at.y-ground));

        // A shop front, illuminated sign or open bulb.
        public void Glow(Vector3 at,string hex,float power,float reach)=>Add(at,hex,power,reach,0);

        public void Glow(Vector3 at,int rgb,float power,float reach)=>Glow(at,rgb.ToString("X6"),power,reach);

        void Add(Vector3 at,string hex,float power,float reach,float drop)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out var c);
            c=c.linear;
            lamps.Add(new Lamp{At=at,Reach=reach,Drop=drop,Colour=new Vector3(c.r,c.g,c.b)*power});
        }

        // Lamp numbers for every square, strongest first, or -1.
        public static int[] Sort(IReadOnlyList<Lamp> source,Vector2 origin,int columns,int rows)
        {
            var slot=new int[columns*rows*Slots];
            var score=new float[slot.Length];
            for(int i=0;i<slot.Length;i++) slot[i]=-1;
            for(int id=0;id<source.Count;id++)
            {
                var lamp=source[id];
                float x=lamp.At.x-origin.x,z=lamp.At.z-origin.y,reach=lamp.Reach;
                int x0=Mathf.Max(0,Mathf.FloorToInt((x-reach)/Square)),x1=Mathf.Min(columns-1,Mathf.FloorToInt((x+reach)/Square));
                int z0=Mathf.Max(0,Mathf.FloorToInt((z-reach)/Square)),z1=Mathf.Min(rows-1,Mathf.FloorToInt((z+reach)/Square));
                float bright=lamp.Colour.x*.21f+lamp.Colour.y*.72f+lamp.Colour.z*.07f;
                for(int j=z0;j<=z1;j++)
                    for(int i=x0;i<=x1;i++)
                    {
                        float dx=Mathf.Max(0,Mathf.Abs(x-(i+.5f)*Square)-Square*.5f);
                        float dz=Mathf.Max(0,Mathf.Abs(z-(j+.5f)*Square)-Square*.5f);
                        float sq=dx*dx+dz*dz;
                        if(sq>=reach*reach) continue;
                        float edge=1-sq*sq/(reach*reach*reach*reach);
                        float value=bright*edge*edge/(sq+16);
                        int first=(j*columns+i)*Slots,k=first+Slots-1;
                        if(slot[k]>=0 && score[k]>=value) continue;
                        while(k>first && (slot[k-1]<0 || score[k-1]<value))
                        { slot[k]=slot[k-1];score[k]=score[k-1];k--; }
                        slot[k]=id;score[k]=value;
                    }
            }
            return slot;
        }

        public void Bake()
        {
            Shader.SetGlobalVector(Map,Vector4.zero);
            if(lamps.Count==0) return;
            var min=new Vector2(float.MaxValue,float.MaxValue);
            var max=-min;
            foreach(var lamp in lamps)
            {
                var p=new Vector2(lamp.At.x,lamp.At.z);
                min=Vector2.Min(min,p-Vector2.one*lamp.Reach);
                max=Vector2.Max(max,p+Vector2.one*lamp.Reach);
            }
            int columns=Mathf.CeilToInt((max.x-min.x)/Square),rows=Mathf.CeilToInt((max.y-min.y)/Square);
            var slot=Sort(lamps,min,columns,rows);
            int wide=Slots/4;
            var index=new Vector4[columns*wide*rows];
            for(int i=0;i<index.Length;i++)
                index[i]=new Vector4(slot[i*4],slot[i*4+1],slot[i*4+2],slot[i*4+3]);
            int lines=(lamps.Count+PerRow-1)/PerRow;
            var data=new Vector4[PerRow*2*lines];
            for(int i=0;i<lamps.Count;i++)
            {
                var lamp=lamps[i];
                data[2*i]=new Vector4(lamp.At.x,lamp.At.y,lamp.At.z,lamp.Reach);
                data[2*i+1]=new Vector4(lamp.Colour.x,lamp.Colour.y,lamp.Colour.z,lamp.Drop);
            }
            cells=Table("City lamp squares",columns*wide,rows,index);
            list=Table("City lamps",PerRow*2,lines,data);
            Shader.SetGlobalTexture(Cells,cells);
            Shader.SetGlobalTexture(List,list);
            Shader.SetGlobalVector(Size,new Vector4(columns,rows,0,0));
            Shader.SetGlobalVector(Map,new Vector4(min.x,min.y,1/Square,1));
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            int full=0,used=0;
            for(int i=0;i<slot.Length;i+=Slots)
            {
                if(slot[i]>=0) used++;
                if(slot[i+Slots-1]>=0) full++;
            }
            Debug.Log($"CITY LAMPS count={lamps.Count} squares={columns}x{rows} lit={used} full={full}");
#endif
        }

        static Texture2D Table(string name,int width,int height,Vector4[] data)
        {
            var t=new Texture2D(width,height,TextureFormat.RGBAFloat,false,true){name=name,filterMode=FilterMode.Point};
            t.SetPixelData(data,0);
            t.Apply(false,true);
            return t;
        }

        public void Dispose()
        {
            if(!cells) return;
            // Another city may already have replaced these during a scene change.
            if(Shader.GetGlobalTexture(Cells)==cells) Shader.SetGlobalVector(Map,Vector4.zero);
            Object.Destroy(cells);
            Object.Destroy(list);
        }
    }
}
