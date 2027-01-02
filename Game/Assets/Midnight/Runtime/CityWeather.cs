using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    public enum Sky { Dry, Wet, Rain, Heavy, Mist }

    // One kind of weather as plain numbers, so one kind can turn slowly into another.
    // Weather is picture and sound only. Grip, medal times and saves never read it.
    public struct Air
    {
        public float Wet;     // 0 dry road, .72 damp with puddles, 1 running water
        public float Rain;    // share of the drops that fall
        public float Haze;    // metres. A larger number means clearer air
        public float Clear;   // 1 opens the sky for the stars
        public float Cloud;   // 1 closes it with low cloud
        public float Shine;   // how brightly the air carries the light of the city
        public float Halo;    // glow around lamps
        public float Base;    // height at which towers enter the cloud
        public float Banks;   // how unevenly the mist lies
        public const float NoCloud=400;

        // Wet streets are the look the city had before it had weather.
        public static Air Of(Sky sky)
        {
            switch(sky)
            {
                case Sky.Dry: return new Air{Haze=1050,Clear=1,Shine=.86f,Base=NoCloud};
                case Sky.Rain: return new Air{Wet=.90f,Rain=.55f,Haze=430,Cloud=1,Shine=1.45f,Halo=.55f,Base=135};
                case Sky.Heavy: return new Air{Wet=1,Rain=1,Haze=330,Cloud=1,Shine=1.6f,Halo=.75f,Base=95};
                case Sky.Mist: return new Air{Wet=.64f,Haze=245,Cloud=1,Shine=1.75f,Halo=1,Base=70,Banks=1};
                default: return new Air{Wet=.72f,Haze=760,Shine=1,Base=NoCloud};
            }
        }

        // Share of the light from a sign that still arrives after so many metres.
        public float Seen(float metres)=>Mathf.Exp(-Mathf.Pow(metres/Haze,1.35f));
        // Nothing is drawn where the air hides nearly everything.
        public float Reach=>Mathf.Clamp(Haze*2.7f,780,1650);

        // The reduced setting: fewer drops, thinner mist and a clearer view.
        public Air Gentle()
        {
            var a=this;
            a.Rain*=.45f;
            a.Halo*=.5f;
            a.Banks=0;
            a.Haze=Mathf.Max(Haze,Mathf.Min(760,Haze*1.6f));
            a.Shine=Mathf.Lerp(1,Shine,.5f);
            if(Base<NoCloud) a.Base=Base+60;
            return a;
        }

        // A shower wets the road in under a minute. Drying takes a few minutes.
        public static Air Toward(in Air a,in Air b,float dt)
        {
            float Ease(float from,float to,float seconds)=>Mathf.Lerp(from,to,1-Mathf.Exp(-dt/seconds));
            return new Air
            {
                Wet=Ease(a.Wet,b.Wet,b.Wet>a.Wet?18:80),Rain=Ease(a.Rain,b.Rain,9),
                // Thickness changes evenly, distance does not.
                Haze=1/Ease(1/a.Haze,1/b.Haze,15),Clear=Ease(a.Clear,b.Clear,15),Cloud=Ease(a.Cloud,b.Cloud,12),
                Shine=Ease(a.Shine,b.Shine,14),Halo=Ease(a.Halo,b.Halo,12),Base=Ease(a.Base,b.Base,16),Banks=Ease(a.Banks,b.Banks,20)
            };
        }
    }

    // Draws the weather around the camera and tells every surface about it.
    internal sealed class CityWeather
    {
        // With the weather set to Changing, free drive passes through these. Every
        // neighbour is a small step away, so the sky never jumps.
        public static readonly Sky[] Round={Sky.Wet,Sky.Rain,Sky.Heavy,Sky.Rain,Sky.Wet,Sky.Mist,Sky.Dry,Sky.Mist};
        public const float Spell=130;
        // Open the first daylight drive in clear air. Keep the original
        // rainy start at night and never restart the weather on a scene change.
        static float hours=-1;
        static float Elapsed=>hours>=0?hours:(NightOptions.Current.timeOfDay==0?Spell:6*Spell);
        public static Sky Forecast=>Round[(int)(Elapsed/Spell)%Round.Length];

        // Settings first, then the weather of the event, then the changing sky.
        public static Sky Choose(int setting,Sky? race)=>setting>0?(Sky)(setting-1):race??Forecast;

        public struct Roof { public Vector3 A,B; public float Half; public bool Deep; }
        // The tunnel roof starts this far from the junctions at its ends.
        const float Mouth=230;

        // What keeps the rain off: the tunnel, the raised flyover and the garage canopy.
        public static List<Roof> Roofs()
        {
            var list=new List<Roof>();
            foreach(var road in CityRoads.Links)
            {
                if(road.Level==Deck.Street) continue;
                bool deep=road.Level==Deck.Tunnel;
                float from=deep?Mouth:98,to=road.Line.Length-from;
                int n=Mathf.CeilToInt((to-from)/24);
                for(int i=0;i<n;i++)
                {
                    Vector3 a=road.Line.At(Mathf.Lerp(from,to,(float)i/n)),b=road.Line.At(Mathf.Lerp(from,to,(i+1f)/n));
                    // A deck close to the ground shelters nothing.
                    if(!deep && Mathf.Min(a.y,b.y)<4.2f) continue;
                    var lift=Vector3.up*(deep?8.8f:-1.68f);
                    list.Add(new Roof{A=a+lift,B=b+lift,Half=deep?14.3f:14.7f,Deep=deep});
                }
            }
            // The gallery in the cliff at the lake.
            var gallery=CityRoads.Between('7','9').Line;
            var shed=QuayStreets.Shed;
            int parts=Mathf.CeilToInt((shed.y-shed.x)/24);
            for(int i=0;i<parts;i++)
            {
                var a=gallery.Lane(Mathf.Lerp(shed.x,shed.y,(float)i/parts),-1);var b=gallery.Lane(Mathf.Lerp(shed.x,shed.y,(i+1f)/parts),-1);
                list.Add(new Roof{A=a+Vector3.up*QuayStreets.ShedHeight,B=b+Vector3.up*QuayStreets.ShedHeight,Half=11.2f});
            }
            var canopy=QuayStreets.Bay+new Vector3(-1,5,0);
            list.Add(new Roof{A=canopy+Vector3.back*9.5f,B=canopy+Vector3.forward*9.5f,Half=5});
            foreach(var place in CityPlaces.All)
                if(place.Kind==PlaceKind.Shop)
                    list.Add(new Roof{A=place.At+Vector3.up*5.2f-place.Face*5,B=place.At+Vector3.up*5.2f+place.Face*4.7f,Half=7.7f});
            return list;
        }

        // The same test as covered() in NightWeather.hlsl.
        public static bool Under(IReadOnlyList<Roof> roofs,Vector3 p,bool deepOnly=false)
        {
            for(int i=0;i<roofs.Count;i++)
            {
                var r=roofs[i];
                if(deepOnly && !r.Deep) continue;
                var d=new Vector2(r.B.x-r.A.x,r.B.z-r.A.z);
                var at=new Vector2(p.x-r.A.x,p.z-r.A.z);
                float t=Vector2.Dot(at,d)/d.sqrMagnitude;
                if(Mathf.Abs(t-.5f)<=.54f && p.y<=Mathf.LerpUnclamped(r.A.y,r.B.y,t) && (at-d*t).magnitude<r.Half) return true;
            }
            return false;
        }

        // 0 outside the tunnel and at its mouths, 1 from 55 m inside.
        public static float Depth(IReadOnlyList<Roof> roofs,Vector3 p)
        {
            if(!Under(roofs,p,true)) return 0;
            float nearest=float.MaxValue;
            bool before=false;
            for(int i=0;i<=roofs.Count;i++)
            {
                bool deep=i<roofs.Count && roofs[i].Deep;
                if(deep!=before)
                {
                    var mouth=deep?roofs[i].A:roofs[i-1].B;
                    nearest=Mathf.Min(nearest,new Vector2(p.x-mouth.x,p.z-mouth.z).magnitude);
                }
                before=deep;
            }
            return Mathf.Clamp01(nearest/55);
        }

        static int Id(string name)=>Shader.PropertyToID(name);
        static readonly int WetId=Id("_MidnightWet"),AirId=Id("_MidnightAir"),SkyId=Id("_MidnightSky"),RainId=Id("_MidnightRain"),
            PaceId=Id("_MidnightPace"),HaloId=Id("_MidnightHalo"),TunnelId=Id("_MidnightTunnel"),VapourId=Id("_MidnightVapour"),RoofA=Id("_RoofA"),RoofB=Id("_RoofB"),RoofCount=Id("_RoofCount"),ValeId=Id("_MidnightVale");
        const float OpenSky=100000;

        // Scenes without weather keep damp streets and clear air.
        public static void Rest()
        {
            Daylight.Rest();
            Shader.SetGlobalFloat(WetId,.72f);
            Shader.SetGlobalVector(AirId,new Vector4(760,1,OpenSky,0));
            Shader.SetGlobalVector(SkyId,Vector4.zero);
            Shader.SetGlobalVector(RainId,Vector4.zero);
            Shader.SetGlobalVector(HaloId,Vector4.zero);
            Shader.SetGlobalVector(PaceId,Vector4.zero);
            Shader.SetGlobalVector(TunnelId,Vector4.zero);
            Shader.SetGlobalFloat(RoofCount,0);
            Shader.SetGlobalVector(ValeId,Vector4.zero);
            Shader.SetGlobalFloat(LeafId,0);
        }

        const int Drops=15000,Nearby=12,Each=64,Cars=4,Quads=Cars*(Each+1);
        // The share of the headlights that wet air sends back in each metre.
        const float WeakestGlow=3.2f,Sheet=.0020f;
        readonly Mesh drops,lights,cloud;
        readonly Material[] paint=new Material[4];
        readonly MeshRenderer rain,halos,spray,veils;
        readonly GameObject root;
        readonly Daylight sunlight;
        readonly List<Roof> roofs=Roofs();
        readonly Vector4[] ends=new Vector4[Nearby],others=new Vector4[Nearby];
        readonly List<Object> owned=new List<Object>();

        Air ongoing=Air.Of(Sky.Wet);
        public Air Now { get; private set; }=Air.Of(Sky.Wet);
        public Sky Current { get; private set; }=Sky.Wet;
        // Rain on the ears: quiet inside the tunnel.
        public float Heard=>Now.Rain*(1-.88f*shelter);
        public float Glow=>Now.Halo;
        bool fresh=true,fine;
        int warm=4;
        float clock,shelter,soaked;
        Vector3 last,pace;
        int shown=-1,drawn=-1;

        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 At; public Vector4 Shape,Tone; public float Ground; }
        struct Puff { public Vector3 At,Way; public float Age,Life,Size,Thick,Seed,Ground; }
        readonly Puff[] puffs=new Puff[Cars*Each];
        readonly int[] next=new int[Cars];
        readonly float[] owed=new float[Cars];
        readonly Corner[] corners=new Corner[Quads*4];
        readonly System.Random dice=new System.Random(7);
        float Roll(float from=0,float to=1)=>from+(to-from)*(float)dice.NextDouble();

        public CityWeather(Transform parent,IReadOnlyList<CityLamps.Lamp> lamps,IReadOnlyList<(Vector3 at,float size,float thick,float drift)> vapours=null)
        {
            root=new GameObject("Weather");
            root.transform.SetParent(parent,false);
            sunlight=new Daylight(root.transform);
            var shader=Resources.Load<Shader>("NightAir");
            for(int i=0;i<paint.Length;i++)
            {
                paint[i]=new Material(shader) { name="Air "+i };
                paint[i].SetFloat("_Part",i);
                owned.Add(paint[i]);
            }
            // Mist far away, then lamps, then spray in front of them, then the rain nearest to the eye.
            paint[3].renderQueue=3005;paint[1].renderQueue=3010;paint[2].renderQueue=3020;paint[0].renderQueue=3030;
            MeshRenderer Show(string name,Mesh mesh,Material material)
            {
                var item=new GameObject(name);
                item.transform.SetParent(root.transform,false);
                item.AddComponent<MeshFilter>().sharedMesh=mesh;
                var view=item.AddComponent<MeshRenderer>();
                view.sharedMaterial=material;
                view.shadowCastingMode=ShadowCastingMode.Off;
                view.receiveShadows=false;
                view.lightProbeUsage=LightProbeUsage.Off;
                view.enabled=false;
                owned.Add(mesh);
                return view;
            }
            foreach(var road in CityRoads.Links)
                if(road.Level==Deck.Tunnel) Shader.SetGlobalVector(TunnelId,new Vector4(Mouth,road.Line.Length-Mouth,0,0));
            rain=Show("Rain",drops=Scatter(),paint[0]);
            halos=Show("Lamp glow",lights=Lanterns(lamps),paint[1]);
            spray=Show("Spray",cloud=Billows(),paint[2]);
            if(vapours!=null && vapours.Count>0) veils=Show("Mist",Veils(vapours),paint[3]);
            var vapour=Vapour();
            owned.Add(vapour);
            Shader.SetGlobalTexture(VapourId,vapour);
        }

        static readonly Vector2[] Square={new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)};
        static readonly Bounds Everywhere=new Bounds(Vector3.zero,Vector3.one*40000);

        static int[] Pairs(int quads)
        {
            var order=new int[quads*6];
            for(int i=0;i<quads;i++)
            {
                order[i*6]=i*4;order[i*6+1]=i*4+1;order[i*6+2]=i*4+2;
                order[i*6+3]=i*4;order[i*6+4]=i*4+2;order[i*6+5]=i*4+3;
            }
            return order;
        }

        static Mesh Make(string name,List<Vector3> at,List<Vector4> shape,List<Vector4> tone)
        {
            var mesh=new Mesh{name=name,indexFormat=at.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(at);
            mesh.SetUVs(0,shape);
            if(tone!=null) mesh.SetUVs(1,tone);
            mesh.SetTriangles(Pairs(at.Count/4),0,false);
            mesh.bounds=Everywhere;
            return mesh;
        }

        // Every drop is four corners with the same place in the box. The shader does the rest.
        // Near and far drops are mixed, so a shorter mesh is a thinner shower of the same kind.
        Mesh Scatter()
        {
            var at=new List<Vector3>(Drops*4);
            var shape=new List<Vector4>(Drops*4);
            for(int i=0;i<Drops;i++)
            {
                var place=new Vector3(Roll(),Roll(),Roll());
                float id=Roll(.001f,1),far=i%11<6?1:0;
                foreach(var c in Square) { at.Add(place);shape.Add(new Vector4(c.x,c.y,id,far)); }
            }
            return Make("Rain",at,shape,null);
        }

        Mesh Lanterns(IReadOnlyList<CityLamps.Lamp> lamps)
        {
            var at=new List<Vector3>();
            var shape=new List<Vector4>();
            var tone=new List<Vector4>();
            int street=0,signs=0;
            foreach(var lamp in lamps)
            {
                float power=Mathf.Max(lamp.Colour.x,Mathf.Max(lamp.Colour.y,lamp.Colour.z));
                bool hood=lamp.Drop>0;
                if(!hood && power<WeakestGlow || Under(roofs,lamp.At,true)) continue;
                if(hood) street++; else signs++;
                float radius=Mathf.Clamp(Mathf.Sqrt(power)*(hood?.73f:.95f),1.6f,12);
                foreach(var c in Square)
                {
                    at.Add(lamp.At);
                    shape.Add(new Vector4(c.x,c.y,radius,hood?1:0));
                    tone.Add(new Vector4(lamp.Colour.x,lamp.Colour.y,lamp.Colour.z,lamp.Drop));
                }
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"CITY AIR street={street} signs={signs} roofs={roofs.Count} drops={Drops}");
#endif
            return Make("Lamp glow",at,shape,tone);
        }

        // Sheets of mist over the lake and at the foot of the falls. The Performance preset draws every second one.
        Mesh Veils(IReadOnlyList<(Vector3 at,float size,float thick,float drift)> vapours)
        {
            var at=new List<Vector3>();
            var shape=new List<Vector4>();
            var tone=new List<Vector4>();
            var dice=new Dice(5607);
            for(int i=0;i<Fall;i++)
            {
                var place=new Vector3(dice.Next(),dice.Next(),dice.Next());
                float id=(i+.5f)/Fall;
                foreach(var c in Square) { at.Add(place);shape.Add(new Vector4(c.x,c.y,id,0));tone.Add(new Vector4(2,0,0,0)); }
            }
            for(int half=0;half<2;half++)
                for(int i=half;i<vapours.Count;i+=2)
                    foreach(var c in Square)
                    {
                        at.Add(vapours[i].at);
                        shape.Add(new Vector4(c.x,c.y,vapours[i].size,vapours[i].thick));
                        tone.Add(new Vector4(vapours[i].drift,i*.618f%1,0,0));
                    }
            sheets=vapours.Count+Fall;
            return veil=Make("Mist",at,shape,tone);
        }
        Mesh veil;
        int sheets;

        // Leaves drift down below the maples: along the road to Maple Rise and through the gorge.
        const int Fall=260;
        static readonly int LeafId=Shader.PropertyToID("_MidnightLeaves");
        static Vector3[] maples;
        public static float Leaves(Vector3 eye)
        {
            if(eye.z<1900 || eye.x>700) return 0;
            if(maples==null)
            {
                var all=new List<Vector3>{CityRoads.Node('6')};
                foreach(var (id,from,to) in new[]{("56",.10f,1f),("67",0f,.72f)})
                {
                    var line=CityRoads.Between(id[0],id[1]).Line;
                    for(float m=line.Length*from;m<line.Length*to;m+=60) all.Add(line.At(m));
                }
                maples=all.ToArray();
            }
            float best=float.MaxValue;
            foreach(var p in maples) best=Mathf.Min(best,(p-eye).sqrMagnitude);
            return 1-Mathf.SmoothStep(0,1,(Mathf.Sqrt(best)-70)/90);
        }

        // How thick the mist over the lake is for an eye at this height. It lies like a sea
        // below the crest road and gives way to a driver on the shore.
        public static float Vale(Vector3 eye)=>eye.z<2700?0:Mathf.Lerp(.0011f,.0195f,Mathf.SmoothStep(0,1,(eye.y-CityLandscape.LakeLevel-24)/80));

        // A small tile of torn cloud (red) and threads of water (green) for the spray.
        static Texture2D Vapour()
        {
            const int n=128;
            // Smooth random hills that repeat after `wide` by `high` steps.
            float Hills(float x,float y,int wide,int high,int seed)
            {
                float At(int i,int j)
                {
                    uint h=(uint)((i%wide+wide)%wide*374761393+(j%high+high)%high*668265263+seed*1274126177);
                    h=(h^(h>>13))*1103515245u;
                    return ((h^(h>>16))&65535)/65535f;
                }
                x*=wide;y*=high;
                int a=Mathf.FloorToInt(x),b=Mathf.FloorToInt(y);
                float u=Mathf.SmoothStep(0,1,x-a),v=Mathf.SmoothStep(0,1,y-b);
                return Mathf.Lerp(Mathf.Lerp(At(a,b),At(a+1,b),u),Mathf.Lerp(At(a,b+1),At(a+1,b+1),u),v);
            }
            var pixels=new byte[n*n*2];
            for(int i=0;i<n*n;i++)
            {
                float x=(i%n+.5f)/n,y=(i/n+.5f)/n;
                // Bending the place by the cloud itself tears its edges.
                float bend=Hills(x,y,5,5,1)*.6f+Hills(x,y,11,11,2)*.4f-.5f;
                float p=x+bend*.16f,q=y+bend*.21f;
                float cloud=Hills(p,q,4,4,3)*.44f+Hills(p,q,9,9,4)*.28f+Hills(p,q,19,19,5)*.17f+Hills(p,q,41,41,6)*.11f;
                float thread=Hills(p,q,7,31,7)*.55f+Hills(p,q,17,61,8)*.45f;
                pixels[i*2]=(byte)(255*Mathf.Clamp01((cloud-.5f)*1.7f+.5f));
                pixels[i*2+1]=(byte)(255*Mathf.Clamp01((thread-.5f)*1.6f+.5f));
            }
            var tile=new Texture2D(n,n,TextureFormat.RG16,true,true){name="Vapour",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            tile.SetPixelData(pixels,0);
            tile.Apply(true,true);
            return tile;
        }

        static Mesh Billows()
        {
            var mesh=new Mesh{name="Spray"};
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(Quads*4,new VertexAttributeDescriptor(VertexAttribute.Position),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,1));
            mesh.SetIndexBufferParams(Quads*6,IndexFormat.UInt32);
            var order=Pairs(Quads);
            mesh.SetIndexBufferData(order,0,0,order.Length);
            mesh.subMeshCount=1;
            mesh.bounds=Everywhere;
            return mesh;
        }

        // The next Step shows the wanted weather at once instead of drifting to it.
        public void Cut()=>fresh=true;

        // Free drive and the garage let time pass.
        public static void Pass(float dt)=>hours=(Elapsed+dt)%(Spell*Round.Length);

        // Called once a frame, after the camera has moved. A parked car makes no spray or beams.
        public void Step(Camera view,Sky wanted,float dt,bool parked,IReadOnlyList<TrainingCar> cars,float hurry=1,Passing[] others=null,DriveConditions preview=null)
        {
            var o=NightOptions.Current;
            var goal=Air.Of(wanted);
            if(o.mild) goal=goal.Gentle();
            Current=wanted;
            var eye=view.transform.position;
            float inside=Depth(roofs,eye);
            var move=eye-last;
            last=eye;
            if(fresh || move.magnitude>12) pace=Vector3.zero;
            else if(dt>.0001f) pace=Vector3.Lerp(pace,Vector3.ClampMagnitude(move/dt,90),.5f);
            if(fresh) { ongoing=goal;shelter=inside; }
            else if(dt>0)
            {
                ongoing=Air.Toward(ongoing,goal,dt*hurry);
                shelter=Mathf.MoveTowards(shelter,inside,dt*1.7f);
            }
            clock=(clock+dt)%512;
            float hour=Daylight.Hour(o,dt);
            Now=ongoing;
            // The car stays dry in the garage and beads up within seconds outside.
            float target=parked?0:Mathf.Clamp01(Now.Rain*2.2f)*(1-shelter);
            soaked=fresh || parked?target:Mathf.MoveTowards(soaked,target,dt*(target>soaked?.4f:.05f));
            fresh=false;

            // Show a pending choice without replacing a half-finished shower
            // or advancing the paused clock. Cancel simply drops the preview.
            float beads=soaked;
            if(preview!=null)
            {
                hour=preview.Hour;
                if(preview.Weather!=o.weather)
                {
                    Current=preview.SkyChoice;
                    Now=Air.Of(Current);
                    if(o.mild) Now=Now.Gentle();
                    beads=parked?0:Mathf.Clamp01(Now.Rain*2.2f)*(1-shelter);
                }
            }
            sunlight.Step(o,hour,Now,shelter);

            // Inside the tunnel the air is the same in every weather.
            float haze=1/Mathf.Lerp(1/Now.Haze,1/760f,shelter);
            view.farClipPlane=Mathf.Min(o.high?1650:780,Mathf.Clamp(haze*2.7f,780,1650));
            // Water drips from every pipe in the Cyberpunk District, so its streets never dry out.
            float neon=CyberLayout.Inside(eye);
            Shader.SetGlobalFloat(WetId,Mathf.Max(Now.Wet,.64f*neon));
            // Hill roads stay below the cloud.
            Shader.SetGlobalVector(AirId,new Vector4(haze,Mathf.Lerp(Now.Shine,1,shelter),
                Now.Base>Air.NoCloud-1?OpenSky:Mathf.Max(Now.Base,eye.y+60),o.still?0:Now.Banks*(1-shelter)));
            Shader.SetGlobalVector(SkyId,new Vector4(Now.Clear,Now.Cloud,Mathf.Clamp01((760-Now.Haze)/330),neon));
            float fall=Now.Rain>.004f?Now.Rain:0;
            Shader.SetGlobalVector(RainId,new Vector4(fall,clock,beads,fall*(o.mild?0:o.still?.35f:1)*Mathf.Min(1,.55f+Now.Rain)));
            Shader.SetGlobalVector(PaceId,pace);
            Shader.SetGlobalVector(HaloId,new Vector4(Now.Halo*(1-.7f*shelter)*.0052f,o.still?.7f:1,1,0));
            Shelters(eye);
            Shader.SetGlobalFloat(LeafId,o.still || parked?0:Leaves(eye)*(o.high?1:.45f)*(o.mild?.5f:1));
            var hall=CityLandscape.Pavilion;
            Shader.SetGlobalVector(ValeId,new Vector4(CityLandscape.LakeLevel,Vale(eye)*(o.mild?.8f:1),hall.x,hall.z));

            // The graphics card prepares each part when it is first drawn. That happens in the first frames
            // after a start or a change of preset, and not in the middle of the first shower.
            if(fine!=o.high) { fine=o.high;warm=4; }
            bool ready=warm==0;
            if(!ready) warm--;
            rain.enabled=!ready || fall>0 && shelter<.99f;
            halos.enabled=!ready || Now.Halo>.01f;
            if(veils)
            {
                veils.enabled=!ready || eye.z>1900 || neon>0;
                int most=o.high && !o.mild?sheets:Fall+(sheets-Fall+1)/2;
                if(most!=drawn)
                {
                    drawn=most;
                    veil.SetSubMesh(0,new SubMeshDescriptor(0,most*6){bounds=Everywhere,vertexCount=sheets*4},MeshUpdateFlags.DontRecalculateBounds);
                }
            }
            int count=o.high && !o.mild?Drops:Drops/3;
            if(count!=shown)
            {
                shown=count;
                drops.SetSubMesh(0,new SubMeshDescriptor(0,count*6){bounds=Everywhere,vertexCount=Drops*4},MeshUpdateFlags.DontRecalculateBounds);
            }
            Billow(eye,dt,parked,cars,others,o,ready);
        }

        // Hands the roofs around the camera to the shaders.
        void Shelters(Vector3 eye)
        {
            int n=0;
            for(int i=0;i<roofs.Count && n<Nearby;i++)
            {
                var r=roofs[i];
                var gap=(r.A+r.B)*.5f-eye;
                gap.y=0;
                if(gap.sqrMagnitude>96*96) continue;
                ends[n]=new Vector4(r.A.x,r.A.y,r.A.z,r.Half);
                others[n]=new Vector4(r.B.x,r.B.y,r.B.z,0);
                n++;
            }
            Shader.SetGlobalVectorArray(RoofA,ends);
            Shader.SetGlobalVectorArray(RoofB,others);
            Shader.SetGlobalFloat(RoofCount,n);
        }

        // Water thrown up by the rear tyres, and the headlight beams that the wet air shows.
        void Billow(Vector3 eye,float dt,bool parked,IReadOnlyList<TrainingCar> cars,Passing[] others,NightOptions o,bool ready)
        {
            int used=0;
            void Add(Vector3 at,float size,float thick,Vector4 tone,float ground)
            {
                for(int k=0;k<4;k++) corners[used++]=new Corner{At=at,Shape=new Vector4(Square[k].x,Square[k].y,size,thick),Tone=tone,Ground=ground};
            }
            float film=Mathf.InverseLerp(.45f,1,Now.Wet);
            float air=o.Samples==0?0:Mathf.Max(.085f,Now.Halo)*(1-.7f*shelter);
            for(int i=0;i<Cars;i++)
            {
                var car=cars!=null && i<cars.Count?cars[i]:null;
                bool here=car && car.gameObject.activeSelf && !parked;
                bool own=i==0;
                var it=default(Passing);
                bool rolling=true;
                if(here)
                {
                    var shape=GarageBook.Current.cars[car.Model];
                    it=new Passing{On=true,Centre=car.Centre,Forward=car.transform.forward,Side=car.transform.right,Speed=car.Speed,
                        Ahead=car.ForwardSpeed,Track=shape.track,Axle=shape.axle,Length=shape.length,Strength=1};
                    rolling=car.ContactCount>=2;
                }
                else if(!own && !parked && others!=null) it=others[i-1];
                if(it.On)
                {
                    Vector3 f=it.Forward,side=it.Side,centre=it.Centre;
                    float speed=it.Speed;
                    float force=film*Mathf.InverseLerp(6,46,speed)*(o.mild?.45f:1)*it.Strength;
                    if(force>.01f && rolling && !Under(roofs,centre,true))
                    {
                        // The camera is close behind the player's car, so that spray is finer and gone sooner.
                        owed[i]=Mathf.Min(8,owed[i]+dt*(own?50+130*force:24+66*force));
                        while(owed[i]>=1)
                        {
                            owed[i]--;
                            int slot=i*Each+next[i];
                            next[i]=(next[i]+1)%Each;
                            float wheel=(next[i]%2==0?-1:1)*it.Track*.5f;
                            var from=centre+side*(wheel+Roll(-.15f,.15f))-f*(it.Axle*.5f+Roll(.25f,.7f))-Vector3.up*.26f;
                            puffs[slot]=new Puff
                            {
                                At=from,Ground=from.y-.16f,
                                Way=f*(it.Ahead*Roll(.34f,.5f))+side*Roll(-.8f,.8f)+
                                    Vector3.up*(speed*(own?.034f:.052f)*Roll(.5f,1.4f)),
                                Life=own?Roll(.22f,.36f):Roll(.5f,.9f),Size=Roll(.10f,.20f),
                                Thick=force*(own?.13f:.24f)*Roll(.6f,1.3f),Seed=Roll(0,.45f)
                            };
                        }
                    }
                    // One quad for the light of both headlights. The shader works out the rest.
                    if(air>.02f)
                        Add(centre+f*(it.Length*.5f)+Vector3.up*.27f,(own?6.8f:5)*it.Strength*air*Sheet,0,new Vector4(f.x,f.y,f.z,1),0);
                }
                for(int k=i*Each;k<(i+1)*Each;k++)
                {
                    var p=puffs[k];
                    if(p.Life<=0) continue;
                    p.Age+=dt;
                    if(p.Age>=p.Life) { puffs[k]=default;continue; }
                    // Air slows the spray and gravity pulls it back.
                    p.Way*=Mathf.Exp(-dt*1.6f);
                    p.Way.y-=2.2f*dt;
                    p.At+=p.Way*dt;
                    puffs[k]=p;
                    float x=p.Age/p.Life,thick=p.Thick*Mathf.Min(1,p.Age*30)*(1-x)*(1-x*.6f);
                    // Tail lamps colour the water just behind the car.
                    float red=Mathf.Max(0,1-p.Age*4.5f)*.15f;
                    // Faster spray is drawn out longer, so the puffs join into one trail.
                    var drawn=new Vector2(p.Way.x,p.Way.z)*.085f;
                    if(drawn.sqrMagnitude>2.2f) drawn=drawn.normalized*1.48f;
                    // It spreads quickly in the wake of the car and slowly after that.
                    Add(p.At,p.Size+Mathf.Sqrt(p.Age)*(own?.75f:1.12f),thick,new Vector4(drawn.x,red,drawn.y,p.Seed),p.Ground-p.Age*.1f);
                }
            }
            if(used==0 && !ready) Add(eye+Vector3.forward*9,0,0,Vector4.zero,eye.y);
            spray.enabled=used>0;
            if(used==0) return;
            const MeshUpdateFlags quick=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
            cloud.SetVertexBufferData(corners,0,0,used,0,quick);
            cloud.SetSubMesh(0,new SubMeshDescriptor(0,used/4*6){bounds=Everywhere,vertexCount=used},quick);
        }

        public void Dispose()
        {
            foreach(var item in owned) Object.Destroy(item);
            if(root) Object.Destroy(root);
        }
    }
}
