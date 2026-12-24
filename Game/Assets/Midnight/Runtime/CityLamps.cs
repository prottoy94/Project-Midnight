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
        Texture2D cells,list,rest;
        static readonly int Map=Shader.PropertyToID("_LampMap"),Size=Shader.PropertyToID("_LampSize"),
            Cells=Shader.PropertyToID("_LampCells"),List=Shader.PropertyToID("_LampList"),Remainder=Shader.PropertyToID("_LampRest");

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

        // Distance from a lamp to the nearest point of a square, squared.
        static float Gap(Lamp lamp,Vector2 origin,int i,int j)
        {
            float dx=Mathf.Max(0,Mathf.Abs(lamp.At.x-origin.x-(i+.5f)*Square)-Square*.5f);
            float dz=Mathf.Max(0,Mathf.Abs(lamp.At.z-origin.y-(j+.5f)*Square)-Square*.5f);
            return dx*dx+dz*dz;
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
                        float sq=Gap(lamp,origin,i,j);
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

        // Neighbours in the order of the bits: west, east, south, north, then the corners.
        static readonly int[] East={-1,1,0,0,-1,1,-1,1},North={0,0,-1,1,-1,-1,1,1};

        // Which neighbours had no room for a lamp. The shader fades its shine on wet ground before it
        // reaches them, so that never stops at a line. Low reads fewer slots than High, so each has its own.
        public static int[] Edges(IReadOnlyList<Lamp> source,int[] slot,Vector2 origin,int columns,int rows,int used)
        {
            var edges=new int[slot.Length];
            for(int j=0;j<rows;j++)
                for(int i=0;i<columns;i++)
                {
                    int first=(j*columns+i)*Slots;
                    if(slot[first]<0) continue;
                    for(int n=0;n<8;n++)
                    {
                        int x=i+East[n],z=j+North[n];
                        if(x<0 || z<0 || x>=columns || z>=rows) continue;
                        int other=(z*columns+x)*Slots;
                        // A square with an empty slot holds every lamp that reaches it.
                        if(slot[other+used-1]<0) continue;
                        for(int k=0;k<used && slot[first+k]>=0;k++)
                        {
                            int id=slot[first+k],m=0;
                            while(m<used && slot[other+m]!=id) m++;
                            if(m==used && Gap(source[id],origin,x,z)<source[id].Reach*source[id].Reach) edges[first+k]|=1<<n;
                        }
                    }
                }
            return edges;
        }

        // Light from one lamp on level ground at one point. The same sums as cityLight in NightLight.hlsl.
        public static float Reaching(Lamp lamp,float x,float z,float ground)
        {
            float dx=lamp.At.x-x,dy=lamp.At.y-ground,dz=lamp.At.z-z,sq=dx*dx+dy*dy+dz*dz,limit=lamp.Reach*lamp.Reach;
            if(sq>=limit) return 0;
            float fade=1-sq*sq/(limit*limit),up=dy/Mathf.Sqrt(Mathf.Max(sq,.0001f));
            fade*=fade;
            if(lamp.Drop<=0) return fade/(sq+.6f)*Mathf.Clamp01(up*.8f+.2f);
            float Ease(float from,float to,float v) { v=Mathf.Clamp01((v-from)/(to-from));return v*v*(3-2*v); }
            float level=Ease(-5.2f,-3.2f,lamp.Drop-dy);
            return fade*level*(.018f/(sq*.25f+14)+
                Ease(.02f,.24f,up)*Mathf.Lerp(1,2.6f,Mathf.Clamp01((.96f-up)*1.7f))*Mathf.Clamp01(up)/(sq+.6f));
        }

        // Height of the ground at the corners of the squares, read from the lamps that stand around them.
        public static float[] Ground(IReadOnlyList<Lamp> source,Vector2 origin,int columns,int rows)
        {
            int wide=columns+1;
            var height=new float[wide*(rows+1)];
            var weight=new float[height.Length];
            foreach(var lamp in source)
            {
                // Far enough to reach every corner of the squares that this lamp lights.
                float x=lamp.At.x-origin.x,z=lamp.At.z-origin.y,far=lamp.Reach+Square*1.45f;
                int x0=Mathf.Max(0,Mathf.CeilToInt((x-far)/Square)),x1=Mathf.Min(columns,Mathf.FloorToInt((x+far)/Square));
                int z0=Mathf.Max(0,Mathf.CeilToInt((z-far)/Square)),z1=Mathf.Min(rows,Mathf.FloorToInt((z+far)/Square));
                for(int j=z0;j<=z1;j++)
                    for(int i=x0;i<=x1;i++)
                    {
                        // A street lamp knows its ground. A sign only gives a hint.
                        float dx=x-i*Square,dz=z-j*Square,w=(lamp.Drop>0?1:.02f)/(dx*dx+dz*dz+16);
                        weight[j*wide+i]+=w;
                        height[j*wide+i]+=w*(lamp.At.y-(lamp.Drop>0?lamp.Drop:4));
                    }
            }
            for(int k=0;k<height.Length;k++) if(weight[k]>0) height[k]/=weight[k];
            return height;
        }

        // The light a square leaves out is stored at so many points along each side, 5 m apart.
        public const int Points=5;

        // A full square had no room for some lamps. Their light is added up here at 5 by 5 points, with the height of
        // the ground in W. Neighbours then agree along the line between them and no light is lost. Each full square
        // gets one tile of points, and TILE receives its number or -1.
        public static Vector4[] Rest(IReadOnlyList<Lamp> source,int[] slot,float[] ground,Vector2 origin,int columns,int rows,int used,int[] tile)
        {
            const int each=Points*Points,band=16;
            int count=0;
            for(int i=0;i<tile.Length;i++) tile[i]=slot[i*Slots+used-1]<0?-1:count++;
            var rest=new Vector4[count*each];
            System.Threading.Tasks.Parallel.For(0,(rows+band-1)/band,part=>
            {
                int from=part*band,to=Mathf.Min(rows,from+band)-1;
                for(int j=from;j<=to;j++)
                    for(int i=0;i<columns;i++)
                    {
                        int first=tile[j*columns+i]*each,a=j*(columns+1)+i,b=a+columns+1;
                        for(int k=0;first>=0 && k<each;k++)
                        {
                            float u=k%Points/(Points-1f),v=k/Points/(Points-1f);
                            rest[first+k].w=Mathf.Lerp(Mathf.Lerp(ground[a],ground[a+1],u),Mathf.Lerp(ground[b],ground[b+1],u),v);
                        }
                    }
                for(int id=0;id<source.Count;id++)
                {
                    var lamp=source[id];
                    float x=lamp.At.x-origin.x,z=lamp.At.z-origin.y,reach=lamp.Reach;
                    int z0=Mathf.Max(from,Mathf.FloorToInt((z-reach)/Square)),z1=Mathf.Min(to,Mathf.FloorToInt((z+reach)/Square));
                    if(z0>z1) continue;
                    int x0=Mathf.Max(0,Mathf.FloorToInt((x-reach)/Square)),x1=Mathf.Min(columns-1,Mathf.FloorToInt((x+reach)/Square));
                    for(int j=z0;j<=z1;j++)
                        for(int i=x0;i<=x1;i++)
                        {
                            int square=j*columns+i,m=0;
                            if(tile[square]<0 || Gap(lamp,origin,i,j)>=reach*reach) continue;
                            while(m<used && slot[square*Slots+m]!=id) m++;
                            if(m<used) continue;
                            for(int k=0;k<each;k++)
                            {
                                int at=tile[square]*each+k;
                                float light=Reaching(lamp,origin.x+(i+k%Points/(Points-1f))*Square,origin.y+(j+k/Points/(Points-1f))*Square,rest[at].w);
                                rest[at].x+=lamp.Colour.x*light;
                                rest[at].y+=lamp.Colour.y*light;
                                rest[at].z+=lamp.Colour.z*light;
                            }
                        }
                }
            });
            return rest;
        }

        public void Bake()
        {
            Shader.SetGlobalVector(Map,Vector4.zero);
            if(lamps.Count==0) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var watch=System.Diagnostics.Stopwatch.StartNew();
#endif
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
            // Three texels a square for High, then two for Low. A slot holds the lamp and its edges.
            var fine=Edges(lamps,slot,min,columns,rows,Slots);
            var plain=Edges(lamps,slot,min,columns,rows,8);
            // The sixth texel holds the tiles with the light that was left over, for High and for Low.
            var ground=Ground(lamps,min,columns,rows);
            int[] tile=new int[columns*rows],spare=new int[columns*rows];
            var left=new[]{Rest(lamps,slot,ground,min,columns,rows,Slots,tile),Rest(lamps,slot,ground,min,columns,rows,8,spare)};
            const int wide=6,each=Points*Points,across=128;
            int tiles=left[0].Length/each;
            var index=new Vector4[columns*wide*rows];
            for(int i=0;i<index.Length;i++)
            {
                if(i%wide==wide-1) { index[i]=new Vector4(tile[i/wide],spare[i/wide]<0?-1:tiles+spare[i/wide],0,0);continue; }
                int part=i%wide,from=i/wide*Slots+(part<3?part:part-3)*4;
                var edges=part<3?fine:plain;
                for(int k=0;k<4;k++) index[i][k]=slot[from+k]<0?-1:slot[from+k]+(edges[from+k]<<15);
            }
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
            // Five by five texels a tile, so the hardware blends inside it and never reaches the next one.
            int deep=Mathf.Max(1,(tiles+left[1].Length/each+across-1)/across)*Points;
            var half=new ushort[across*Points*deep*4];
            for(int i=0;i<left[0].Length+left[1].Length;i++)
            {
                var v=i<left[0].Length?left[0][i]:left[1][i-left[0].Length];
                int n=i/each,k=i%each,to=((n/across*Points+k/Points)*across*Points+n%across*Points+k%Points)*4;
                for(int c=0;c<4;c++) half[to+c]=Mathf.FloatToHalf(v[c]);
            }
            rest=new Texture2D(across*Points,deep,TextureFormat.RGBAHalf,false,true){name="City light left over",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            rest.SetPixelData(half,0);
            rest.Apply(false,true);
            Shader.SetGlobalTexture(Remainder,rest);
            Shader.SetGlobalTexture(Cells,cells);
            Shader.SetGlobalTexture(List,list);
            Shader.SetGlobalVector(Size,new Vector4(columns,rows,1f/rest.width,1f/rest.height));
            Shader.SetGlobalVector(Map,new Vector4(min.x,min.y,1/Square,1));
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            int full=0,used=0;
            for(int i=0;i<slot.Length;i+=Slots)
            {
                if(slot[i]>=0) used++;
                if(slot[i+Slots-1]>=0) full++;
            }
            Debug.Log($"CITY LAMPS count={lamps.Count} squares={columns}x{rows} lit={used} full={full} tiles={tiles}+{left[1].Length/each} in {watch.ElapsedMilliseconds} ms");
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
            Object.Destroy(rest);
        }
    }
}
