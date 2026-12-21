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
            public void CheckFit(int start,MarketLot plot,float projection=MarketLot.Projection)
            {
                var across=plot.Across;
                for(int i=start;i<vertices.Count;i++)
                {
                    var d=vertices[i]-plot.Front;
                    var z=Vector3.Dot(d,plot.Face);
                    if(Mathf.Abs(Vector3.Dot(d,across))>plot.Width*.5f+.002f ||
                        z>projection+.002f || z < -plot.Depth-.002f)
                        throw new System.InvalidOperationException($"Decoration outside {plot.Name} at {vertices[i]}");
                }
            }
            // Window UVs carry a constant room index in the integer portion
            // of U. A material code in alpha keeps each block in one batch.
            public void Coat(int rgb,int finish,int room=0)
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
                    roadUV.Add(new Vector2(2*room+(k>=2?1:0),k==1||k==2?1:0));
                }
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
            public void Triangle(Vector3 a,Vector3 b,Vector3 c)
            {
                int i=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);
                indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            }
            public void JunctionUV(Vector3 centre)
            {
                roadUV=new List<Vector2>(vertices.Count);
                foreach(var p in vertices) roadUV.Add(new Vector2(p.x-centre.x,p.z-centre.z));
            }
            public void LaneUV(float a,float b,float half=CityRoads.HalfWidth)
            {
                if(roadUV==null) roadUV=new List<Vector2>();
                roadUV.Add(new Vector2(-half,a));roadUV.Add(new Vector2(-half,b));
                roadUV.Add(new Vector2(half,b));roadUV.Add(new Vector2(half,a));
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
                if(mat.GetFloat("_Kind")==9) indices.Reverse();
                mesh.SetVertices(vertices);
                if(roadUV!=null) mesh.SetUVs(0,roadUV);
                if(finishes!=null) mesh.SetColors(finishes);
                mesh.SetTriangles(indices,0); mesh.RecalculateNormals();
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

        public QuayStreets(Material original,bool titleOnly=false)
        {
            var night=Resources.Load<Material>("HarbourNight");
            Kit=new TrainingGround(night?night:original,false);
            foreach(var road in CityRoads.Links)
                if(!titleOnly || NightDistrict.Zone(road.Id)<6) BuildLink(road);
            for(char id='A';id<=(titleOnly?'I':CityRoads.Last);id++) Intersection(id);
            MarketBuildings();
            Surroundings(titleOnly);
            Horizon();
            Garage();
            Flush(streets,world);
            beacon=Kit.Part(streets,"Next gate",Vector3.zero,new Vector3(25,.025f,.19f),Gold);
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
            var market=new Surface(); var rail=new Surface();
            bool tunnel=e.Level==Deck.Tunnel;
            bool bypass=e.Level==Deck.Bypass;
            bool quay=e.Id=="DG";
            string left=tunnel?Gold:bypass?"6BDFFF":DistrictColour(NightDistrict.Zone(e.Id));
            string right=tunnel?"FF7750":bypass?"BD90FF":Coral;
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
                    var light=Paint(j<0?left:right,6);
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
                            var pole=p+Up*6;
                            Solid(Steel,p+Up*3,f,.19f,6,.19f);
                            Solid(Steel,pole-l.Side(a)*j*1.5f,f,3.25f,.2f,.31f);
                            light.Box(pole-l.Side(a)*j*2.35f-Up*.15f,f,new Vector3(1.6f,.19f,.55f));
                        }
                    }
                }
                if(inside)
                {
                    Vector3 up=Vector3.up*8.8f;
                    walls.Quad(l.Lane(a,-14)+up,l.Lane(a,14)+up,l.Lane(b,14)+up,l.Lane(b,-14)+up,true);
                }

            }
            road.Build(parent,Kit.Tint(quay?"232E48":RoadColour(e),10+RoadFinish(e)),world,true);
            walls.Build(parent,Kit.Tint(tunnel?"343656":"384668",16),world,true);
            market.Build(parent,Kit.Tint("263045",20),world,true);
            rail.Build(parent,Kit.Tint("657384",Railing),world,true);
            Foundations(e);
            DirectionSigns(e);
            int zone=NightDistrict.Zone(e.Id);
            if(zone>=6) OuterDistrict(e,zone);
            else if(!bypass && !tunnel && zone!=1) Skyline(e);
            Flush(parent,world);
            Extras(e,parent);
        }
        static int RoadFinish(Street e)
        {
            int zone=NightDistrict.Zone(e.Id);
            return zone==6?1:zone==7?0:zone==8?3:zone==9?4:zone;
        }
        static string RoadColour(Street e)=>e.Level==Deck.Tunnel?"22283B":e.Level==Deck.Bypass?"2C3854":"283349";

        void Intersection(char id)
        {
            var centre=CityRoads.Node(id);
            if(id==MarketRoad.Node) { MarketSquare();return; }
            Plaza(centre,id);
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
            foreach(var f in open)
            {
                var r=Vector3.Cross(Up,f);
                for(int i=-6;i<=6;i++)
                    Solid("657687",centre+f*89+r*(i*1.92f)+Up*.024f,f,.84f,.01f,3);
                for(int j=-1;j<=1;j+=2)
                {
                    Solid(Steel,centre+f*84+r*j*26+Up*5,f,.43f,10,.45f);
                    Solid(Ice,centre+f*84+r*j*26+Up*10,f,1.7f,.44f,1.3f,6);
                }
            }
            Streetside(id,centre,open);
            disc.JunctionUV(centre);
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
            Trim(-1,5.15f,0,10,.28f,19,"0E172A");
            for(int j=0;j<19;j++) Trim(-5.17f,.16f+j*.26f,0,.12f,.052f,14,"283855");
            for(int j=-1;j<=1;j+=2)
            {
                Trim(j*2.4f,.04f,0,.046f,.035f,10,Mint);
                Trim(-5,2.6f,j*6.3f,.6f,5,.67f,"1F304B");
                Trim(-4.6f,2.6f,j*6.3f,.15f,5,.27f,Coral);
                for(int k=0;k<8;k++) Trim(-1.6f+k*.74f,.045f,j*3.5f,.41f,.016f,.11f,Ice);
                for(int k=0;k<3;k++) Trim(-3.95f,1+j*.1f,j*(4.4f+.43f*k),1.13f,2.12f,.4f,k==1?Coral:Steel);
                Trim(-2,4.4f,j*3.9f,6,.12f,.18f,Ice);
            }
            Sign("MIDNIGHT",at+new Vector3(-4.88f,2.56f,-2.18f),Vector3.right,.098f,Ice);
            Trim(-5,1.57f,0,.1f,.09f,11,Mint);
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
                    var p=line.Lane(d,side*(line.HalfWidth(d)-.6f));
                    Paint(d==0?Coral:Mint).Box(p+Vector3.up*2.5f,f,new Vector3(.28f,5,.32f));
                }
                if(d==0) Paint(Coral).Box(line.At(0)+Vector3.up*5,f,new Vector3(2*line.HalfWidth(d)-1,.34f,.4f));
            }
            int tiles=(int)(line.HalfWidth(line.Length)-1)*2;
            for(int i=0;i<tiles;i++)
                Paint(i%2==0?Ice:"101724").Box(line.Lane(line.Length,i-(tiles-1)*.5f)+Vector3.up*.065f,
                    line.Forward(line.Length),new Vector3(1,.025f,1));
            // Close only unused exits. The deck over E and tunnel under H never join those nodes.
            var closures=new Surface();
            string path=course.Spec.path;
            for(char node='A';node<=CityRoads.Last;node++)
            {
                if(!path.Contains(node)) continue;
                foreach(var e in CityRoads.Links)
                {
                    if(!e.Id.Contains(node) || path.Contains(e.Id) || path.Contains(""+e.Id[1]+e.Id[0])) continue;
                    var p=e.From(node,110);
                    var f=(e.From(node,111)-p).normalized;
                    float span=2*MarketRoad.Width(e,e.Id[0]==node?110:e.Line.Length-110);
                    closures.Box(p+Vector3.up*.55f,f,new Vector3(span,1.1f,.65f));
                    Paint(Ice).Box(p+Vector3.up*1.18f,f,new Vector3(span,.12f,.64f));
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
            if(glow) Object.Destroy(glow);
            if(profile) Object.Destroy(profile);
            Kit.Dispose();
        }
    }
}
