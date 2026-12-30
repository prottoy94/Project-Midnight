using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Construct strips directly, with one mesh per material and link. Only road surfaces,
    // guard rails, closures and the garage participate in the vehicle simulation.
    internal sealed partial class QuayStreets
    {
        public readonly TrainingGround Kit;
        internal readonly CityLamps Lamps=new CityLamps();
        internal CityWeather Weather { get; private set; }
        readonly CityLandscape land=new CityLandscape();
        readonly Transform streets=new GameObject("Midnight city").transform;
        public readonly GameObject Event=new GameObject("Race overlay");
        readonly GameObject guide=new GameObject("Racing line");
        readonly List<Mesh> world=new List<Mesh>(), overlay=new List<Mesh>();
        Transform beacon;
        public static Vector3 Bay=>CityRoads.Node('G')+Vector3.left*44;
        const string Mint="38ECD9", Coral="FF5169", Gold="FFBF49", Ice="DBECFF";

        static int vertexTotal;
        sealed class Surface
        {
            readonly List<Vector3> vertices=new List<Vector3>();
            List<Vector2> roadUV;
            readonly List<int> indices=new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool both=false)
            {
                int i=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
                indices.Add(i);indices.Add(i+2);indices.Add(i+3);
                if(both) Quad(d,c,b,a);
            }
            List<Color32> finishes;
            public int Count=>vertices.Count;

            [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"),System.Diagnostics.Conditional("UNITY_EDITOR")]
            public void CheckFit(int start,MarketLot plot,float projection=MarketLot.Projection,float slack=.002f)
            {
                var across=plot.Across;
                for(int i=start;i<vertices.Count;i++)
                {
                    var d=vertices[i]-plot.Front;
                    var z=Vector3.Dot(d,plot.Face);
                    if(Mathf.Abs(Vector3.Dot(d,across))>plot.Width*.5f+slack ||
                        z>projection+slack || z < -plot.Depth-slack)
                        throw new System.InvalidOperationException($"Decoration outside {plot.Name} at {vertices[i]}");
                }
            }
            // How far a building reaches past its sides, its front limit and its back.
            public Vector3 Overhang(int start,MarketLot plot,float reach)
            {
                var worst=Vector3.one*-100;
                for(int i=start;i<vertices.Count;i++)
                {
                    var d=vertices[i]-plot.Front;
                    float z=Vector3.Dot(d,plot.Face);
                    worst=Vector3.Max(worst,new Vector3(Mathf.Abs(Vector3.Dot(d,plot.Across))-plot.Width*.5f,z-reach,-z-plot.Depth));
                }
                return worst;
            }
            // Window UVs carry a constant room index in the integer portion
            // of U. A material code in alpha keeps each block in one batch.
            public void Coat(int rgb,int finish,int room=0,int floors=0)
            {
                if(finishes==null)
                {
                    finishes=new List<Color32>();
                    roadUV=new List<Vector2>();
                }
                var colour=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)finish);
                while(finishes.Count<vertices.Count)
                {
                    int k=finishes.Count%4;
                    finishes.Add(colour);
                    roadUV.Add(new Vector2(2*room+(k>=2?1:0),2*floors+(k==1||k==2?1:0)));
                }
            }
            // One character of the sign sheet on the last quad. Spans are
            // measured from the middle of its cell.
            public void Stamp(int rgb,int finish,int slot,float halfWidth,float halfHeight)
            {
                Coat(rgb,finish);
                for(int k=0;k<4;k++)
                    roadUV[roadUV.Count-4+k]=new Vector2(2*slot+.5f+(k>=2?halfWidth:-halfWidth),
                        .5f+(k==1||k==2?halfHeight:-halfHeight));
            }
            public void Panel(Vector3 p,Vector3 q,float height)
            {
                if(roadUV==null) roadUV=new List<Vector2>();
                float span=Vector3.Distance(p,q);
                var h=Vector3.up*height;
                Quad(p,q,q+h,p+h,true);
                var a=new Vector2(0,0);var b=new Vector2(span,0);
                var c=new Vector2(span,height);var d=new Vector2(0,height);
                roadUV.Add(a);roadUV.Add(b);roadUV.Add(c);roadUV.Add(d);
                roadUV.Add(d);roadUV.Add(c);roadUV.Add(b);roadUV.Add(a);
            }
            // Metres along a wall and up it, for the last double-sided quad.
            public void Run(float from,float to,float low,float high)
            {
                int k=vertices.Count-8;
                Vector2 a=new Vector2(from,low),b=new Vector2(to,low),c=new Vector2(to,high),d=new Vector2(from,high);
                roadUV[k]=roadUV[k+7]=a;roadUV[k+1]=roadUV[k+6]=b;roadUV[k+2]=roadUV[k+5]=c;roadUV[k+3]=roadUV[k+4]=d;
            }
            public void Triangle(Vector3 a,Vector3 b,Vector3 c)
            {
                int i=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            }
            // The road shader paints its dashed circles by these metres. A crossing with lights has none.
            public void JunctionUV(Vector3 centre,bool plain=false)
            {
                roadUV=new List<Vector2>(vertices.Count);
                foreach(var p in vertices) roadUV.Add(plain?Vector2.zero:new Vector2(p.x-centre.x,p.z-centre.z));
            }
            // Metres along the road and height for the last double-sided wall,
            // so its stones run on from one piece to the next.
            public void Course(Vector3 a,Vector3 b,float from,float to)
            {
                for(int k=vertices.Count-8;k<vertices.Count;k++)
                {
                    var v=vertices[k];
                    bool first=(v-a).x*(v-a).x+(v-a).z*(v-a).z<(v-b).x*(v-b).x+(v-b).z*(v-b).z;
                    roadUV[k]=new Vector2(16+(first?from:to),v.y);
                }
            }
            // Corners of the last quad in bays and floors. The roof line may slope.
            public void Grid(int rgb,int code,float left,float right,float low,float highLeft,float highRight)
            {
                Coat(rgb,code);
                int k=roadUV.Count-4;
                roadUV[k]=new Vector2(left,low);roadUV[k+1]=new Vector2(left,highLeft);
                roadUV[k+2]=new Vector2(right,highRight);roadUV[k+3]=new Vector2(right,low);
            }
            // The same for walls that lean or turn: every corner has its own place on the grid.
            public void Grid(int rgb,int code,Vector2 a,Vector2 b,Vector2 c,Vector2 d)
            {
                Coat(rgb,code);
                int k=roadUV.Count-4;
                roadUV[k]=a;roadUV[k+1]=b;roadUV[k+2]=c;roadUV[k+3]=d;
            }
            // A card of leaves, seen from both sides. All corners take their light
            // from the shape of the crown and not from the card.
            public void Spray(Vector3 centre,Vector3 across,Vector3 up,Vector3 middle,Vector3 lift,int rgb,int finish,int tile)
            {
                int i=vertices.Count;
                vertices.Add(centre-across-up);vertices.Add(centre-across+up);vertices.Add(centre+across+up);vertices.Add(centre+across-up);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i);indices.Add(i+2);indices.Add(i+3);
                indices.Add(i);indices.Add(i+2);indices.Add(i+1);indices.Add(i);indices.Add(i+3);indices.Add(i+2);
                Coat(rgb,finish,tile);
                for(int k=0;k<4;k++) Bend(i+k,vertices[i+k]-middle+lift);
            }
            List<(int at,Vector3 way)> bent;
            void Bend(int at,Vector3 way)
            {
                if(bent==null) bent=new List<(int,Vector3)>();
                bent.Add((at,way.normalized));
            }
            // One length of a round branch. V runs along it in metres.
            public void Limb(Vector3 a,Vector3 b,float ra,float rb,int sides,int rgb,int finish,float from)
            {
                var way=(b-a).normalized;
                var side=Vector3.Cross(way,Mathf.Abs(way.y)>.9f?Vector3.forward:Vector3.up).normalized;
                var other=Vector3.Cross(way,side);
                float to=from+Vector3.Distance(a,b);
                for(int s=0;s<sides;s++)
                {
                    float g=s*Mathf.PI*2/sides,h=(s+1)*Mathf.PI*2/sides;
                    Vector3 u=side*Mathf.Cos(g)+other*Mathf.Sin(g),v=side*Mathf.Cos(h)+other*Mathf.Sin(h);
                    int i=vertices.Count;
                    Quad(a+u*ra,a+v*ra,b+v*rb,b+u*rb);
                    Coat(rgb,finish);
                    roadUV[i]=new Vector2(s/(float)sides,from);roadUV[i+1]=new Vector2((s+1)/(float)sides,from);
                    roadUV[i+2]=new Vector2((s+1)/(float)sides,to);roadUV[i+3]=new Vector2(s/(float)sides,to);
                    Bend(i,u);Bend(i+1,v);Bend(i+2,v);Bend(i+3,u);
                }
            }
            // Tree crowns store a direction for each corner of the last quad.
            public void Crown(int rgb,int finish,Vector2 low,Vector2 high)
            {
                Coat(rgb,finish);
                for(int k=0;k<4;k++)
                    roadUV[roadUV.Count-4+k]=new Vector2(8+(k>=2?high.x:low.x),k==1||k==2?high.y:low.y);
            }
            public void LaneUV(float a,float b,float half=CityRoads.HalfWidth)=>LaneUV(a,b,-half,half);
            public void LaneUV(float a,float b,float left,float right)
            {
                if(roadUV==null) roadUV=new List<Vector2>();
                roadUV.Add(new Vector2(left,a));roadUV.Add(new Vector2(left,b));
                roadUV.Add(new Vector2(right,b));roadUV.Add(new Vector2(right,a));
            }
            public void Box(Vector3 centre,Vector3 f,Vector3 size)
            {
                var side=Vector3.Cross(Vector3.up,f).normalized*(size.x*.5f);
                var front=f.normalized*(size.z*.5f);
                var y=Vector3.up*size.y;
                var a=centre-side-front-y*.5f;
                var b=a+front*2; var c=b+side*2; var d=a+side*2;
                Quad(a+y,b+y,c+y,d+y); Quad(a,d,c,b);
                Quad(a,b,b+y,a+y); Quad(c,d,d+y,c+y);
                Quad(b,c,c+y,b+y); Quad(d,a,a+y,d+y);
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // The road check looks at everything that is drawn without a collider.
            public static System.Action<Surface,string> Inspect;
            // Corners, middles of edges and the middle of every quad.
            public IEnumerable<Vector3> Samples()
            {
                for(int i=0;i+3<vertices.Count;i+=4)
                {
                    Vector3 sum=Vector3.zero;
                    for(int k=0;k<4;k++)
                    {
                        Vector3 a=vertices[i+k],b=vertices[i+(k+1)%4];
                        sum+=a;
                        yield return a;
                        yield return (a+b)*.5f;
                    }
                    yield return sum*.25f;
                }
            }
#endif
            public void Build(Transform parent,Material mat,List<Mesh> owned,bool solid=false,int layer=0)
            {
                if(vertices.Count==0) return;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if(!solid) Inspect?.Invoke(this,parent.name);
#endif
                vertexTotal+=vertices.Count;
                // Short indices take half the space on the graphics card.
                var mesh=new Mesh {name=parent.name+" surface",indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                if(mat.GetFloat("_Kind")==9) indices.Reverse();
                mesh.SetVertices(vertices);
                if(roadUV!=null) mesh.SetUVs(0,roadUV);
                if(finishes!=null) mesh.SetColors(finishes);
                mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
                if(bent!=null)
                {
                    var normals=mesh.normals;
                    foreach(var (at,way) in bent) normals[at]=way;
                    mesh.normals=normals;
                }
                // Scenery is never read back, so keep a single copy on the graphics card.
                if(!solid) { Pack(mesh);mesh.UploadMeshData(true); }
                owned.Add(mesh);
                var child=new GameObject(solid?"Drive surface":"Detail",typeof(MeshFilter),typeof(MeshRenderer));
                child.transform.SetParent(parent,false);
                child.layer=layer;
                child.GetComponent<MeshFilter>().sharedMesh=mesh;
                child.GetComponent<MeshRenderer>().sharedMaterial=mat;
                if(solid) child.AddComponent<MeshCollider>().sharedMesh=mesh;
            }
            // The city has more than thirty million corners, so their size decides whether it fits on a
            // small graphics card. Directions need 4 bytes instead of 12. Roads keep 8, because a wet
            // road mirrors the lamps and would show the smallest step between two pieces.
            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)] struct Plain { public Vector3 At;public long Way; }
            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)] struct Lane { public Vector3 At;public long Way;public Vector2 UV; }
            [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential,Pack=4)] struct Coated { public Vector3 At;public int Way;public Color32 Finish;public Vector2 UV; }
            static readonly List<Vector3> ways=new List<Vector3>();
            static long Fine(Vector3 n)=>(ushort)(short)Mathf.RoundToInt(n.x*32767)|(long)(ushort)(short)Mathf.RoundToInt(n.y*32767)<<16|(long)(ushort)(short)Mathf.RoundToInt(n.z*32767)<<32;
            static int Short(Vector3 n)=>(byte)(sbyte)Mathf.RoundToInt(n.x*127)|(byte)(sbyte)Mathf.RoundToInt(n.y*127)<<8|(byte)(sbyte)Mathf.RoundToInt(n.z*127)<<16;
            void Pack(Mesh mesh)
            {
                mesh.GetNormals(ways);
                int count=vertices.Count;
                var bounds=mesh.bounds;
                var width=mesh.indexFormat;
                // Unity cannot convert the old layout, so the mesh starts empty.
                mesh.Clear(false);
                Corners(mesh,count);
                mesh.indexFormat=width;
                mesh.SetTriangles(indices,0,false);
                mesh.bounds=bounds;
            }
            void Corners(Mesh mesh,int count)
            {
                var at=new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3);
                var uv=new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,2);
                const MeshUpdateFlags quick=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers;
                if(finishes!=null)
                {
                    var data=new Unity.Collections.NativeArray<Coated>(count,Unity.Collections.Allocator.Temp,Unity.Collections.NativeArrayOptions.UninitializedMemory);
                    for(int i=0;i<count;i++) data[i]=new Coated{At=vertices[i],Way=Short(ways[i]),Finish=finishes[i],UV=roadUV[i]};
                    mesh.SetVertexBufferParams(count,at,new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
                        new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),uv);
                    mesh.SetVertexBufferData(data,0,0,count,0,quick);
                    data.Dispose();
                    return;
                }
                var fine=new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm16,4);
                if(roadUV!=null)
                {
                    var data=new Unity.Collections.NativeArray<Lane>(count,Unity.Collections.Allocator.Temp,Unity.Collections.NativeArrayOptions.UninitializedMemory);
                    for(int i=0;i<count;i++) data[i]=new Lane{At=vertices[i],Way=Fine(ways[i]),UV=roadUV[i]};
                    mesh.SetVertexBufferParams(count,at,fine,uv);
                    mesh.SetVertexBufferData(data,0,0,count,0,quick);
                    data.Dispose();
                    return;
                }
                var bare=new Unity.Collections.NativeArray<Plain>(count,Unity.Collections.Allocator.Temp,Unity.Collections.NativeArrayOptions.UninitializedMemory);
                for(int i=0;i<count;i++) bare[i]=new Plain{At=vertices[i],Way=Fine(ways[i])};
                mesh.SetVertexBufferParams(count,at,fine);
                mesh.SetVertexBufferData(bare,0,0,count,0,quick);
                bare.Dispose();
            }
            // Stops a car but is not drawn. Something visible must stand at the same place.
            public void Barrier(Transform parent,List<Mesh> owned)
            {
                if(vertices.Count==0) return;
                var mesh=new Mesh {name=parent.name+" barrier",indexFormat=IndexFormat.UInt32};
                mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);
                owned.Add(mesh);
                var child=new GameObject("Barrier",typeof(MeshCollider));
                child.transform.SetParent(parent,false);
                child.GetComponent<MeshCollider>().sharedMesh=mesh;
            }
        }

        readonly Dictionary<Material,Surface> groups=new Dictionary<Material,Surface>();
        Surface Paint(string hex,int kind=0)
        {
            var mat=Kit.Tint(hex,kind);
            if(!groups.TryGetValue(mat,out var s)) groups[mat]=s=new Surface();
            return s;
        }
        void Flush(Transform parent,List<Mesh> meshes)
        {
            foreach(var pair in groups) pair.Value.Build(parent,pair.Key,meshes);
            groups.Clear();
        }

        // The city goes up in small steps, so that the loading picture can move meanwhile.
        // Call Step until it returns true. Nothing else may use the streets before that.
        readonly IEnumerator<float> work;
        public float Progress { get; private set; }
        public bool Step(float milliseconds)
        {
            var clock=System.Diagnostics.Stopwatch.StartNew();
            while(Progress<1 && clock.ElapsedMilliseconds<milliseconds)
                Progress=work.MoveNext()?Mathf.Min(work.Current,.999f):1;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if(Progress>=1) Survey();
#endif
            return Progress>=1;
        }

        public QuayStreets(Material original,bool titleOnly=false)
        {
            var night=Resources.Load<Material>("HarbourNight");
            Kit=new TrainingGround(night?night:original,false);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Surface.Inspect=Guarding?Guard:null;
#endif
            work=Raise(titleOnly);
        }

        IEnumerator<float> Raise(bool titleOnly)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            var clock=System.Diagnostics.Stopwatch.StartNew();
            var spent=new System.Text.StringBuilder("CITY STEPS");
            void Mark(string name) { spent.Append($" {name}={clock.ElapsedMilliseconds}");clock.Restart(); }
#endif
            CitySigns.Prepare();
            LeafSheet.Prepare();
            vertexTotal=0;
            int n=0,all=0;
            foreach(var road in CityRoads.Links) if(!titleOnly || NightDistrict.Zone(road.Id)<6) all++;
            foreach(var road in CityRoads.Links)
            {
                if(titleOnly && NightDistrict.Zone(road.Id)>=6) continue;
                BuildLink(road);
                yield return .44f*++n/all;
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("roads");
#endif
            foreach(char id in titleOnly?"ABCDEFGHI":CityRoads.Ids)
            {
                Intersection(id);
                yield return .455f;
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("junctions");
#endif
            MarketBuildings();
            yield return .48f;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("market");
#endif
            n=0;all=crowns.Count/64+DistrictLayout.Rims.Length;
            foreach(var road in CityRoads.Links)
                if(DistrictLayout.Rebuilt(road) && (!titleOnly || NightDistrict.Zone(road.Id)<6)) all++;
            foreach(var _ in DistrictStreets(titleOnly)) yield return .48f+.35f*Mathf.Min(1,++n/(float)all);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("districts");
#endif
            foreach(var _ in Surroundings(titleOnly)) yield return Mathf.Min(.90f,Progress+.0008f);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("hills");
#endif
            foreach(var _ in Horizon(titleOnly)) yield return Mathf.Min(.93f,Progress+.0008f);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("horizon");
#endif
            foreach(var _ in Shores(titleOnly)) yield return Mathf.Min(.935f,Progress+.0004f);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("shores");
#endif
            if(!titleOnly)
            {
                foreach(var _ in Cyberpunk()) yield return Mathf.Min(.938f,Progress+.0004f);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                Mark("cyberpunk");
#endif
            }
            Garage();
            Flush(streets,world);
            for(var places=Places(titleOnly);places.MoveNext();) yield return Mathf.Min(.939f,Progress+.0002f);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("places");
#endif
            Panorama();
            yield return .94f;
            Lamps.Bake();
            yield return .97f;
            Weather=new CityWeather(streets,Lamps.All,Vapours);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Mark("lamps");
            Debug.Log(spent.ToString());
#endif
            beacon=Kit.Part(streets,"Next gate",Vector3.zero,new Vector3(25,.025f,.19f),Gold);
            beacon.GetComponent<Renderer>().sharedMaterial=Kit.Tint(Gold,Lit);
            Show(false);
            // Clear what building the city left behind now, before anything moves.
            if(Application.isPlaying) System.GC.Collect();
        }

        static void Stripe(Surface s,RoadLine l,float from,float to,float lane,float width,float h)
        {
            Vector3 up=Vector3.up*h;
            s.Quad(l.Lane(from,lane-width*.5f)+up,l.Lane(to,lane-width*.5f)+up,
                l.Lane(to,lane+width*.5f)+up,l.Lane(from,lane+width*.5f)+up);
        }

        // Shader finishes for lamps, signs and reflectors.
        const int Reflector=3, Lit=6, LampHead=8;
        static string LampColour(Street e)
        {
            if(e.Level==Deck.Tunnel) return CityLamps.Sodium;
            if(e.Level==Deck.Bypass) return CityLamps.Cool;
            switch(NightDistrict.Zone(e.Id))
            {
                case 0:case 3:case 6:return CityLamps.Sodium;
                case 1:return CityLamps.Neutral;
                case 7:case NightDistrict.Chinatown:case NightDistrict.Hills:case NightDistrict.Crest:return CityLamps.Warm;
                case NightDistrict.Cyber:return "CFE8FF";
                default:return CityLamps.Cool;
            }
        }

        void BuildLink(Street e)
        {
            var parent=new GameObject(e.Id+" / "+e.Level).transform;
            parent.SetParent(streets,false);
            int zone=NightDistrict.Zone(e.Id);
            if(zone==NightDistrict.Hills) { HillRoad(e,parent);return; }
            if(zone==NightDistrict.Pass) { PassRoad(e,parent);return; }
            if(zone==NightDistrict.Crest) { CrestRoad(e,parent);return; }
            if(zone==NightDistrict.Cyber) { NeonRoad(e,parent);return; }
            var l=e.Line;
            var road=new Surface(); var walls=new Surface();
            var market=new Surface(); var rail=new Surface(); var town=new Surface(); var view=new Surface();
            // Ridge Heights has stone barriers uphill and an open rail towards the harbour.
            bool stone=zone==NightDistrict.Ridge,harbourSide=e.Id=="AB" || e.Id=="BC";
            bool tunnel=e.Level==Deck.Tunnel;
            bool bypass=e.Level==Deck.Bypass;
            bool quay=e.Id=="DG";
            string left=tunnel?Gold:bypass?"6BDFFF":DistrictColour(NightDistrict.Zone(e.Id));
            string right=tunnel?"FF7750":bypass?"BD90FF":Coral;
            string lamp=LampColour(e);
            int count=Mathf.CeilToInt((l.Length-196)/3);
            for(int i=0;i<count;i++)
            {
                float a=Mathf.Lerp(98,l.Length-98,(float)i/count);
                float b=Mathf.Lerp(98,l.Length-98,(float)(i+1)/count);
                if(MarketRoad.Active(e,a) || MarketRoad.Active(e,b))
                {
                    MarketBlock(e,a,b,i,market,rail);
                    // The remote end still connects to a round junction.
                    if((i==0 || i==count-1) && e.Id[i==0?0:1]!=MarketRoad.Node)
                        throw new System.InvalidOperationException("Market taper overlaps "+e.Id);
                    continue;
                }
                Stripe(road,l,a,b,0,28,0);
                road.LaneUV(a,b);
                if(i%3==0) Stripe(Paint(RoadWhite,Lining),l,a,b,0,.17f,.042f);
                bool inside=tunnel && a>230 && b<l.Length-230;
                float height=inside?8.8f:1.12f;
                for(int j=-1;j<=1;j+=2)
                {
                    var p=l.Lane(a,14*j); var q=l.Lane(b,14*j);
                    var top=Vector3.up*height;
                    if(harbourSide && j>0) view.Panel(p,q,height); else walls.Quad(p,q,q+top,p+top,true);
                    if(stone && !(harbourSide && j>0))
                    {
                        walls.Coat(0x8E887C,Rubble);
                        walls.Course(p,q,a,b);
                        var out1=l.Side(a)*(j*.34f);var out2=l.Side(b)*(j*.34f);
                        town.Quad(p+top-l.Side(a)*(j*.03f),q+top-l.Side(b)*(j*.03f),q+out2+top,p+out1+top,true);
                        town.Coat(0xA39D90,MarketBuilder.Cement);
                    }
                    if(zone==NightDistrict.Chinatown)
                    {
                        // A painted band and a red cap along the top of the barrier.
                        var near=l.Side(a)*(-j*.014f);
                        Vector3 u=(j>0?q:p)+near,v=(j>0?p:q)+near;
                        town.Quad(u+Up*.68f,u+Up*1.04f,v+Up*1.04f,v+Up*.68f);
                        town.Coat(0xFFFFFF,MarketBuilder.Beam49,2);
                        town.Quad(u+Up*.60f,u+Up*.68f,v+Up*.68f,v+Up*.60f);
                        town.Quad(u+Up*1.04f,u+Up*1.16f,v+Up*1.16f,v+Up*1.04f);
                        var back=l.Side(a)*(j*.20f);
                        town.Quad(u+Up*1.16f,u+back+Up*1.16f,v+back+Up*1.16f,v+Up*1.16f,true);
                        town.Coat(0xA92A1C,MarketBuilder.Timber);
                    }
                    if(i==0 || i==count-1)
                    {
                        // Seal the narrow shoulder where the round junction joins a straight guardrail.
                        var edge=i==0?p:q;
                        var end=edge+l.Side(i==0?a:b)*(j*6);
                        walls.Quad(edge,end,end+top,edge+top,true);
                        if(stone) walls.Coat(0x8E887C,Rubble);
                    }
                    Stripe(Paint(RoadWhite,Lining),l,a,b,12.95f*j,.15f,.034f);
                    var f=l.Forward(a);
                    var inward=l.Side(a)*-j;
                    if(i%2==0) // Reflectors on the barrier show the line of the road ahead.
                        Solid(j<0?left:right,p+inward*.08f+Up*.84f,f,.13f,.13f,.05f,Reflector);
                    if(inside)
                    {
                        if(i%6!=0) continue;
                        var tube=p+inward*6.5f+Up*8.6f;
                        Solid(Steel,tube+Up*.1f,f,1.1f,.2f,2.9f);
                        Solid(lamp,tube-Up*.03f,f,.62f,.1f,2.6f,LampHead);
                        Lamps.Street(tube-Up*.2f,p.y,lamp,70,38);
                    }
                    else if(i%12==0 && zone==NightDistrict.Chinatown) DragonLamp(p-inward*.40f,inward,f);
                    else if(i%12==0)
                    {
                        var pole=p+Up*6.6f;
                        Solid(Steel,p+Up*3.3f,f,.17f,6.6f,.17f);
                        Solid(Steel,pole+inward*1.3f,f,2.8f,.12f,.14f);
                        Solid("21293D",pole+inward*2.6f+Up*.02f,f,1.3f,.17f,.5f);
                        Solid(lamp,pole+inward*2.6f-Up*.09f,f,1.02f,.06f,.36f,LampHead);
                        Lamps.Street(pole+inward*2.6f-Up*.2f,p.y,lamp,105,44);
                    }
                }
                if(inside)
                {
                    Vector3 up=Vector3.up*8.8f;
                    walls.Quad(l.Lane(a,-14)+up,l.Lane(a,14)+up,l.Lane(b,14)+up,l.Lane(b,-14)+up,true);
                }

            }
            road.Build(parent,Kit.Tint(quay?"232E48":RoadColour(e),10+RoadFinish(e)),world,true);
            walls.Build(parent,stone?Kit.Tint("FFFFFF",24):Kit.Tint(tunnel?"343656":"384668",16),world,true);
            view.Build(parent,Kit.Tint("657384",Railing),world,true);
            market.Build(parent,Kit.Tint("263045",20),world,true);
            rail.Build(parent,Kit.Tint("657384",Railing),world,true);
            town.Build(parent,Kit.Tint("FFFFFF",24),world);
            Foundations(e);
            DirectionSigns(e);
            // DistrictStreets builds the Old Quarter, Glass Mile and Chinatown after all the roads.
            Flush(parent,world);
            Extras(e,parent);
        }
        static int RoadFinish(Street e)
        {
            int zone=NightDistrict.Zone(e.Id);
            // Finish 1 carries the tram rails of Tin Street.
            return DistrictLayout.Tram(e)?1:zone==1?2:zone==6 || zone==7 || zone>=NightDistrict.Chinatown?0:zone==8?3:zone==9?4:zone;
        }
        static string RoadColour(Street e)=>e.Level==Deck.Tunnel?"22283B":e.Level==Deck.Bypass?"2C3854":"283349";

        void Intersection(char id)
        {
            var centre=CityRoads.Node(id);
            if(id==MarketRoad.Node) { MarketSquare();return; }
            bool neon=CyberLayout.Nodes.IndexOf(id)>=0;
            if(!neon) Plaza(centre,id);
            var disc=new Surface();var ring=new Surface();var view=new Surface();
            var open=new List<Vector3>();
            // Stone walls ring the junctions on the hill and in the mountains.
            bool stone="ABC".IndexOf(id)>=0 || PassNodes.IndexOf(id)>=0 || CrestNodes.IndexOf(id)>=0;
            foreach(var e in CityRoads.Links)
                if(e.Id.Contains(id)) open.Add((e.From(id,100)-centre).normalized);
            for(int i=0;i<180;i++)
            {
                var a=Quaternion.Euler(0,2*i,0)*Vector3.forward;
                var b=Quaternion.Euler(0,2*i+2,0)*Vector3.forward;
                var p=centre+a*100;var q=centre+b*100;
                disc.Quad(centre+a*.02f,p,q,centre+b*.02f);
                if(open.Exists(v=>Vector3.Dot((a+b).normalized,v)>.987f)) continue;
                if(SeeThrough(id,2*i+1)) { view.Panel(p,q,1.1f);continue; }
                ring.Quad(p,q,q+Vector3.up*1.35f,p+Vector3.up*1.35f,true);
                if(neon) { ring.Coat(NeonTone(id),CyberBuilder.Rail);ring.Run(i*3.5f,i*3.5f+3.5f,0,1.12f);continue; }
                if(stone)
                {
                    ring.Coat(PassNodes.IndexOf(id)>=0?0x767A64:CrestNodes.IndexOf(id)>=0?0x7C7A6A:0x8E887C,Rubble);
                    ring.Quad(p+Up*1.35f,q+Up*1.35f,q+b*.4f+Up*1.35f,p+a*.4f+Up*1.35f,true);
                    ring.Coat(0xA39D90,MarketBuilder.Cement);
                }
                Paint("DA9651",Lining).Quad(p-a*1.2f+Vector3.up*.04f,p-a*.7f+Vector3.up*.04f,
                    q-b*.7f+Vector3.up*.04f,q-b*1.2f+Vector3.up*.04f);
            }
            disc.Quad(centre+new Vector3(-.05f,0,-.05f),centre+new Vector3(-.05f,0,.05f),
                centre+new Vector3(.05f,0,.05f),centre+new Vector3(.05f,0,-.05f));
            bool scramble=CrossingLayout.Is(id);
            if(scramble) ScrambleGround(id);
            foreach(var f in open)
            {
                if(scramble) break;
                var r=Vector3.Cross(Up,f);
                for(int i=-6;i<=6;i++)
                    Solid(RoadWhite,centre+f*89+r*(i*1.92f)+Up*.024f,f,.84f,.01f,3,Lining);
                for(int j=-1;j<=1;j+=2)
                {
                    Solid(Steel,centre+f*84+r*j*26+Up*5,f,.43f,10,.45f);
                    Solid(NodeLamp(id),centre+f*84+r*j*26+Up*10,f,1.3f,.2f,.9f,LampHead);
                    Lamps.Street(centre+f*83+r*j*25.4f+Up*9.7f,centre.y,NodeLamp(id),260,72);
                }
            }
            Streetside(id,centre,open);
            if(id=='G') LightRing(centre);
            disc.JunctionUV(centre,scramble);
            disc.Build(streets,Kit.Tint("222E47",5),world,true);
            ring.Build(streets,neon?Kit.Tint("FFFFFF",32):stone?Kit.Tint("FFFFFF",24):Kit.Tint("3D4E65"),world,true);
            view.Build(streets,Kit.Tint("657384",Railing),world,true);
            Flush(streets,world);
        }

        static string NodeLamp(char id)=>id=='Σ'?"FFC98C":id=='Ψ'?"FFD2E6":id=='Λ'?"CFDCFF":id=='Δ'?"C4F2FF":"ABCJNOPZ5".IndexOf(id)>=0?CityLamps.Sodium:CrestNodes.IndexOf(id)>=0?CityLamps.Warm:
            "GHILQRSTUVXYW".IndexOf(id)>=0?CityLamps.Cool:CityLamps.Warm;

        void Garage()
        {
            Vector3 at=Bay;
            const string Warm="FFE9C4";
            Kit.Part(streets,"Workshop",at+new Vector3(-15,5,0),new Vector3(19,10,38),"213459",true);
            void Trim(float x,float y,float z,float w,float h,float depth,string color,int kind=0)
                =>Paint(color,kind).Box(at+new Vector3(x,y,z),Vector3.forward,new Vector3(w,h,depth));
            Trim(-5.4f,2.5f,0,.3f,5,12,"132138");
            Trim(-1,5.15f,0,10,.28f,19,"0E172A");
            for(int j=0;j<19;j++) Trim(-5.17f,.16f+j*.26f,0,.12f,.052f,14,"283855");
            for(int j=-1;j<=1;j+=2)
            {
                Trim(-5,2.6f,j*6.3f,.6f,5,.67f,"1F304B");
                Trim(-4.6f,2.6f,j*6.3f,.15f,5,.27f,Coral,Lit);
                for(int k=0;k<3;k++) Trim(-3.95f,1+j*.1f,j*(4.4f+.43f*k),1.13f,2.12f,.4f,k==1?Coral:Steel);
                Trim(-2,4.4f,j*3.9f,6,.12f,.18f,CityLamps.Neutral,LampHead);
                for(int k=0;k<2;k++) Lamps.Glow(at+new Vector3(-3.4f+k*3.2f,4.15f,j*3.9f),CityLamps.Neutral,14,18);
            }
            Sign("MIDNIGHT",at+new Vector3(-4.88f,2.56f,-2.18f),Vector3.right,.098f,Ice);
            Trim(-5,1.57f,0,.1f,.09f,11,Warm,Lit);
            // The turntable: a flat plate, a lit edge and a hanging ring of light above it.
            const int Cuts=48;
            Vector3 Ring(float a,float r,float y)=>at+new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
            for(int i=0;i<Cuts;i++)
            {
                float a=i*2*Mathf.PI/Cuts,b=(i+1)*2*Mathf.PI/Cuts,mid=(a+b)*.5f;
                var tangent=Ring(b,1,0)-Ring(a,1,0);
                float arc=2*Mathf.PI/Cuts;
                Paint(i%2==0?"232D42":"2A3550").Quad(Ring(a,.05f,.03f),Ring(b,.05f,.03f),Ring(b,2.72f,.03f),Ring(a,2.72f,.03f),true);
                Paint(Warm,Lit).Box(Ring(mid,2.80f,.03f),tangent,new Vector3(.075f,.05f,arc*2.84f));
                if(i%4!=3) Paint(Warm,LampHead).Box(Ring(mid,2.35f,4.72f),tangent,new Vector3(.17f,.09f,arc*2.4f));
            }
            foreach(float side in new[]{-1.7f,1.7f})
                Lamps.Glow(at+new Vector3(1.9f,4.3f,side),Warm,17,15);
        }

        public void Show(bool racing,bool debug=false)
        {
            Event.SetActive(racing);
            roam.SetActive(!racing);
            beacon.gameObject.SetActive(racing);
            guide.SetActive(racing && debug);
        }

        Course last;
        public void Select(Course course,bool debug)
        {
            Show(true,debug);
            if(course==last) return;
            last=course;
            foreach(var parent in new[]{Event.transform,guide.transform})
                foreach(Transform t in parent) { t.gameObject.SetActive(false); Object.Destroy(t.gameObject); }
            foreach(var m in overlay) Object.Destroy(m);
            overlay.Clear();
            var line=course.Line;
            for(float d=0;d<line.Length-2;d+=9)
                Stripe(Paint(Mint,Lit),line,d,Mathf.Min(line.Length,d+5),-1,.38f,.105f);
            Flush(guide.transform,overlay);
            for(float d=0;d<line.Length-30;d+=75)
            {
                var f=line.Forward(d);
                foreach(int side in new[]{-1,1})
                {
                    var p=line.Lane(d,side*(line.HalfWidth(d)-.6f));
                    Paint(d==0?Coral:Mint,Lit).Box(p+Vector3.up*2.5f,f,new Vector3(.28f,5,.32f));
                }
                if(d==0) Paint(Coral,Lit).Box(line.At(0)+Vector3.up*5,f,new Vector3(2*line.HalfWidth(d)-1,.34f,.4f));
            }
            foreach(float m in course.Cameras) CameraGate(line.At(m),line.Forward(m),line.HalfWidth(m),"FFBF49");
            int tiles=(int)(line.HalfWidth(line.Length)-1)*2;
            for(int i=0;i<tiles;i++)
                Paint(i%2==0?Ice:"101724").Box(line.Lane(line.Length,i-(tiles-1)*.5f)+Vector3.up*.065f,
                    line.Forward(line.Length),new Vector3(1,.025f,1));
            // Close only unused exits. The deck over E and tunnel under H never join those nodes.
            var closures=new Surface();
            string path=course.Spec.path;
            foreach(char node in CityRoads.Ids)
            {
                if(!path.Contains(node)) continue;
                foreach(var e in CityRoads.Links)
                {
                    if(!e.Id.Contains(node) || path.Contains(e.Id) || path.Contains(""+e.Id[1]+e.Id[0])) continue;
                    var p=e.From(node,110);
                    var f=(e.From(node,111)-p).normalized;
                    float span=2*MarketRoad.Width(e,e.Id[0]==node?110:e.Line.Length-110);
                    closures.Box(p+Vector3.up*.55f,f,new Vector3(span,1.1f,.65f));
                    Paint(Ice,Lit).Box(p+Vector3.up*1.18f,f,new Vector3(span,.12f,.64f));
                }
            }
            closures.Build(Event.transform,Kit.Tint(Coral),overlay,true);
            Flush(Event.transform,overlay);
        }

        public void Mark(Vector3 p,Vector3 f,float halfWidth)
        {
            beacon.localScale=new Vector3(halfWidth*2-3,.025f,.19f);
            beacon.SetPositionAndRotation(p+Vector3.up*.098f,Quaternion.LookRotation(f));
        }

        public void Dispose()
        {
            foreach(var m in world) Object.Destroy(m);
            foreach(var m in overlay) Object.Destroy(m);
            foreach(var m in lively) Object.Destroy(m);
            Weather?.Dispose();
            Lamps.Dispose();
            if(profile)
            {
                foreach(var effect in profile.components) Object.Destroy(effect);
                Object.Destroy(profile);
            }
            Kit?.Dispose();
        }
    }
}
