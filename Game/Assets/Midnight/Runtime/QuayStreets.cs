using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Construct strips directly, with one mesh per material and link. Only road surfaces,
    // guard rails, closures and the garage participate in the vehicle simulation.
    internal sealed class QuayStreets
    {
        public readonly TrainingGround Kit;
        readonly Transform streets=new GameObject("Midnight city").transform;
        public readonly GameObject Event=new GameObject("Race overlay");
        readonly GameObject guide=new GameObject("Racing line");
        readonly List<Mesh> world=new List<Mesh>(), overlay=new List<Mesh>();
        readonly Transform beacon;
        public static Vector3 Bay=>CityRoads.Node('G')+Vector3.left*44;
        const string Mint="38ECD9", Coral="FF5169", Gold="FFBF49", Ice="DBECFF";

        sealed class Surface
        {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<int> indices=new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool both=false)
            {
                int i=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                indices.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
                if(both) indices.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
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
            public void Build(Transform parent,Material mat,List<Mesh> owned,bool solid=false)
            {
                if(vertices.Count==0) return;
                var mesh=new Mesh {name=parent.name+" surface",indexFormat=IndexFormat.UInt32};
                mesh.SetVertices(vertices); mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
                owned.Add(mesh);
                var child=new GameObject(solid?"Drive surface":"Detail",typeof(MeshFilter),typeof(MeshRenderer));
                child.transform.SetParent(parent,false);
                child.GetComponent<MeshFilter>().sharedMesh=mesh;
                child.GetComponent<MeshRenderer>().sharedMaterial=mat;
                if(solid) child.AddComponent<MeshCollider>().sharedMesh=mesh;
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

        public QuayStreets(Material original)
        {
            var night=Resources.Load<Material>("HarbourNight");
            Kit=new TrainingGround(night?night:original,false);
            foreach(var road in CityRoads.Links) BuildLink(road);
            for(char id='A';id<='I';id++) Intersection(id);
            Garage();
            Flush(streets,world);
            beacon=Kit.Part(streets,"Next gate",Vector3.zero,new Vector3(26,.05f,.48f),Gold);
            Show(false);
        }

        static void Stripe(Surface s,RoadLine l,float from,float to,float lane,float width,float h)
        {
            Vector3 up=Vector3.up*h;
            s.Quad(l.Lane(from,lane-width*.5f)+up,l.Lane(to,lane-width*.5f)+up,
                l.Lane(to,lane+width*.5f)+up,l.Lane(from,lane+width*.5f)+up);
        }

        void BuildLink(Street e)
        {
            var parent=new GameObject(e.Id+" / "+e.Level).transform;
            parent.SetParent(streets,false);
            var l=e.Line;
            var road=new Surface(); var walls=new Surface();
            bool tunnel=e.Level==Deck.Tunnel;
            bool bypass=e.Level==Deck.Bypass;
            bool quay=e.Id=="DG";
            string left=tunnel?Gold:bypass?"6BDFFF":Mint;
            string right=tunnel?"FF7750":bypass?"BD90FF":Coral;
            int count=Mathf.CeilToInt((l.Length-196)/3);
            for(int i=0;i<count;i++)
            {
                float a=Mathf.Lerp(98,l.Length-98,(float)i/count);
                float b=Mathf.Lerp(98,l.Length-98,(float)(i+1)/count);
                Stripe(road,l,a,b,0,28,0);
                if(i%3==0) Stripe(Paint("91A2B9"),l,a,b,0,.17f,.042f);
                bool inside=tunnel && a>230 && b<l.Length-230;
                float height=inside?8.8f:1.12f;
                for(int j=-1;j<=1;j+=2)
                {
                    var p=l.Lane(a,14*j); var q=l.Lane(b,14*j);
                    var top=Vector3.up*height;
                    walls.Quad(p,q,q+top,p+top,true);
                    if(i==0 || i==count-1)
                    {
                        // Seal the narrow shoulder where the round junction joins a straight guardrail.
                        var edge=i==0?p:q;
                        var end=edge+l.Side(i==0?a:b)*(j*6);
                        walls.Quad(edge,end,end+top,edge+top,true);
                    }
                    var light=Paint(j<0?left:right);
                    Stripe(light,l,a,b,12.95f*j,.26f,.05f);
                    var offset=Vector3.up*(inside?3.2f:.78f)-l.Side(a)*(.12f*j);
                    light.Quad(p+offset,q+offset,q+offset+Vector3.up*.15f,p+offset+Vector3.up*.15f,true);
                    if(i%12==0)
                    {
                        var f=l.Forward(a);
                        if(inside)
                            light.Box(p-l.Side(a)*j*6.5f+Vector3.up*8.45f,f,new Vector3(9,.16f,.55f));
                        else
                        {
                            Paint("354765").Box(p+Vector3.up*3,f,new Vector3(.3f,6,.3f));
                            light.Box(p+Vector3.up*6,f,new Vector3(.6f,.34f,2));
                        }
                    }
                }
                if(inside)
                {
                    Vector3 up=Vector3.up*8.8f;
                    walls.Quad(l.Lane(a,-14)+up,l.Lane(a,14)+up,l.Lane(b,14)+up,l.Lane(b,-14)+up,true);
                }
                if(bypass && a>260 && b<l.Length-260)
                    Paint("263354").Quad(l.Lane(a,-14)-Vector3.up*.4f,l.Lane(a,14)-Vector3.up*.4f,
                        l.Lane(b,14)-Vector3.up*.4f,l.Lane(b,-14)-Vector3.up*.4f);
            }
            road.Build(parent,Kit.Tint(quay?"232E48":RoadColour(e),quay?3:5),world,true);
            walls.Build(parent,Kit.Tint(tunnel?"222C49":"384668"),world,true);
            if(!bypass && !tunnel) Skyline(e);
            Flush(parent,world);
        }
        static string RoadColour(Street e)=>e.Level==Deck.Tunnel?"21263F":e.Level==Deck.Bypass?"2C3854":"283349";

        void Skyline(Street e)
        {
            var line=e.Line;
            bool market=e.Id=="DE",harbour=e.Id=="GH" || e.Id=="HI";
            for(int k=0;158+42*k<line.Length-125;k++)
            {
                float d=158+42*k;
                var f=line.Forward(d);f.y=0;f.Normalize();
                for(int side=-1;side<=1;side+=2)
                {
                    if(harbour && side==1) continue;
                    var p=line.Lane(d,side*(37+(k%3)*4));
                    bool clear=true;
                    foreach(var other in CityRoads.Links)
                    {
                        if(e==other || other.Level==Deck.Tunnel) continue;
                        other.Line.Nearest(p,out float sq);
                        if(sq<38*38) { clear=false; break; }
                    }
                    if(!clear) continue;
                    float h=(p.y>20?9:market?18:28)+(k*29+11*side+41)%(p.y>20?18:62);
                    string accent=market?(k%2==0?"FF923C":Coral):(k%3==0?Mint:"7079F0");
                    Paint(k%2==0?"192543":"223054",1).Box(p+Vector3.up*(h*.5f-10),f,new Vector3(26,h+20,31));
                    Paint(accent).Box(p+Vector3.up*h,f,new Vector3(26.2f,.5f,31.2f));
                    Paint(accent).Box(p-line.Side(d)*side*13.2f+Vector3.up*6,f,new Vector3(.5f,market?7:2,market?3:15));
                }
            }
        }

        void Intersection(char id)
        {
            var centre=CityRoads.Node(id);
            var disc=new Surface();var ring=new Surface();
            var open=new List<Vector3>();
            foreach(var e in CityRoads.Links)
                if(e.Id.Contains(id)) open.Add((e.From(id,100)-centre).normalized);
            for(int i=0;i<180;i++)
            {
                var a=Quaternion.Euler(0,2*i,0)*Vector3.forward;
                var b=Quaternion.Euler(0,2*i+2,0)*Vector3.forward;
                var p=centre+a*100;var q=centre+b*100;
                disc.Quad(centre+a*.02f,p,q,centre+b*.02f);
                if(open.Exists(v=>Vector3.Dot((a+b).normalized,v)>.987f)) continue;
                ring.Quad(p,q,q+Vector3.up*1.35f,p+Vector3.up*1.35f,true);
                Paint("DA9651").Quad(p-a*1.2f+Vector3.up*.04f,p-a*.7f+Vector3.up*.04f,
                    q-b*.7f+Vector3.up*.04f,q-b*1.2f+Vector3.up*.04f);
            }
            disc.Quad(centre+new Vector3(-.05f,0,-.05f),centre+new Vector3(-.05f,0,.05f),
                centre+new Vector3(.05f,0,.05f),centre+new Vector3(.05f,0,-.05f));
            disc.Build(streets,Kit.Tint("222E47",5),world,true);
            ring.Build(streets,Kit.Tint("3D4E65"),world,true);
            Flush(streets,world);
        }

        void Garage()
        {
            Vector3 at=Bay;
            Kit.Part(streets,"Workshop",at+new Vector3(-15,5,0),new Vector3(19,10,38),"213459",true);
            void Trim(float x,float y,float z,float w,float h,float depth,string color)
                =>Paint(color).Box(at+new Vector3(x,y,z),Vector3.forward,new Vector3(w,h,depth));
            Trim(-5.4f,2.5f,0,.3f,5,12,"132138");
            Trim(-2,5,0,8,.3f,16,Mint);
            for(int j=0;j<12;j++) Trim(-5.17f,.25f+j*.39f,0,.12f,.075f,12,"294168");
            for(int j=-1;j<=1;j+=2)
            {
                Trim(j*2.4f,.04f,0,.09f,.04f,14,Mint);
                Trim(-5,2.6f,j*7,.6f,5,.8f,Coral);
            }
            for(int d=-175;d<=165;d+=20)
            {
                bool hue=(d+175)%40==0;
                Vector3 p=new Vector3(1360,0,d-115.74f);
                Paint("1B2341").Box(p+Vector3.up*4,Vector3.forward,new Vector3(7,8,17));
                Paint(hue?Mint:Coral).Box(p+new Vector3(3.6f,5,0),Vector3.forward,new Vector3(.18f,1.8f,15));
                for(int j=0;j<8;j++)
                    Paint(hue?"306181":"7B425D").Box(p+new Vector3(3.7f,2,-7+2*j),Vector3.forward,new Vector3(.13f,2.7f,1.55f));
            }
        }

        public void Show(bool racing,bool debug=false)
        {
            Event.SetActive(racing);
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
                Stripe(Paint(Mint),line,d,Mathf.Min(line.Length,d+5),-1,.38f,.105f);
            Flush(guide.transform,overlay);
            for(float d=0;d<line.Length-30;d+=75)
            {
                var f=line.Forward(d);
                foreach(int side in new[]{-1,1})
                {
                    var p=line.Lane(d,side*13.4f);
                    Paint(d==0?Coral:Mint).Box(p+Vector3.up*2.5f,f,new Vector3(.28f,5,.32f));
                }
                if(d==0) Paint(Coral).Box(line.At(0)+Vector3.up*5,f,new Vector3(27,.34f,.4f));
            }
            for(int i=0;i<26;i++)
                Paint(i%2==0?Ice:"101724").Box(line.Lane(line.Length,i-12.5f)+Vector3.up*.065f,
                    line.Forward(line.Length),new Vector3(1,.025f,1));
            // Close only unused exits. The deck over E and tunnel under H never join those nodes.
            var closures=new Surface();
            string path=course.Spec.path;
            foreach(char node in "ABCDEFGHI")
            {
                if(!path.Contains(node)) continue;
                foreach(var e in CityRoads.Links)
                {
                    if(!e.Id.Contains(node) || path.Contains(e.Id) || path.Contains(""+e.Id[1]+e.Id[0])) continue;
                    var p=e.From(node,110);
                    var f=(e.From(node,111)-p).normalized;
                    closures.Box(p+Vector3.up*.55f,f,new Vector3(28,1.1f,.65f));
                    Paint(Ice).Box(p+Vector3.up*1.18f,f,new Vector3(28,.12f,.64f));
                }
            }
            closures.Build(Event.transform,Kit.Tint(Coral),overlay,true);
            Flush(Event.transform,overlay);
        }

        public void Mark(Vector3 p,Vector3 f) =>
            beacon.SetPositionAndRotation(p+Vector3.up*.098f,Quaternion.LookRotation(f));

        public void Dispose()
        {
            foreach(var m in world) Object.Destroy(m);
            foreach(var m in overlay) Object.Destroy(m);
            Kit.Dispose();
        }
    }
}
