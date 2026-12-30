using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Shops, meeting points, start lines and the arrows that lead to them.
    internal sealed partial class QuayStreets
    {
        // Seen in free drive only.
        readonly GameObject roam=new GameObject("Street life");
        readonly List<Mesh> lively=new List<Mesh>();
        readonly List<(CityPlace place,GameObject cars)> meets=new List<(CityPlace,GameObject)>();
        Transform way;
        readonly List<Vector3> trail=new List<Vector3>();
        const float Stride=13;   // metres from one arrow on the road to the next
        const float Gap=3.7f;   // metres from one parked car to the next

        IEnumerator<float> Places(bool titleOnly)
        {
            foreach(var place in CityPlaces.All)
            {
                if(place.Kind==PlaceKind.Start || titleOnly && "ABCDEFGHI".IndexOf(place.Node)<0) continue;
                var parent=new GameObject(place.Name).transform;
                parent.SetParent(streets,false);
                Flush(streets,world);
                if(place.Kind==PlaceKind.Shop) Shop(place,parent); else MeetingPoint(place,parent);
                Flush(parent,world);
                yield return 0;
            }
            if(titleOnly) yield break;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            // Start posts stand at the edge of the road on purpose, like the gates of a race.
            var guard=Surface.Inspect;
            Surface.Inspect=null;
#endif
            foreach(var place in CityPlaces.All) if(place.Kind==PlaceKind.Start) StartLine(place);
            foreach(var camera in SpeedCamera.All) CameraGate(camera.At,camera.Way,camera.Half,"4AF0D2");
            Flush(roam.transform,lively);
            way=new GameObject("Way").transform;
            way.SetParent(roam.transform,false);
            Chevron(Paint("4AF0D2",Lit),new Vector3(0,0,.4f),Vector3.forward,1.35f,.62f);
            Flush(way,lively);
            // One mesh, many arrows. They are long, because a driver sees the road from low down.
            var mark=way.GetChild(0);
            mark.localScale=new Vector3(1,1,2.3f);
            for(int i=1;i<36;i++) Object.Instantiate(mark.gameObject,way);
            way.gameObject.SetActive(false);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
#endif
            int n=0;
            foreach(var place in CityPlaces.All)
                if(place.Kind==PlaceKind.Meet) { meets.Add((place,Visitors(place,n++)));yield return 0; }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Surface.Inspect=guard;
#endif
        }

        // A flat ring that faces F. An inner radius of zero closes it.
        void Dish(Vector3 centre,Vector3 f,float inner,float outer,string tint,int count=18)
        {
            var s=Paint(tint);
            var r=Vector3.Cross(Up,f).normalized;
            Vector3 At(int i,float radius) { float a=i*Mathf.PI*2/count;return centre+(r*Mathf.Cos(a)+Up*Mathf.Sin(a))*radius; }
            for(int i=0;i<count;i++) s.Quad(At(i,inner+.002f),At(i,outer),At(i+1,outer),At(i+1,inner+.002f),true);
        }

        static void Chevron(Surface s,Vector3 at,Vector3 f,float half,float thick)
        {
            var r=Vector3.Cross(Vector3.up,f);
            foreach(int j in new[]{-1,1})
            {
                Vector3 tip=at+f*half*.8f,tail=at+r*(j*half),back=f*thick*1.5f;
                if(j>0) s.Quad(tip-back,tip,tail,tail-back); else s.Quad(tail-back,tail,tip,tip-back);
            }
        }

        // Two lit posts, a chequered band and a box for the car. The road is the one the race uses.
        void StartLine(CityPlace place)
        {
            var line=place.Road.Line;
            float half=MarketRoad.Width(place.Road,place.Along),sense=Vector3.Dot(line.Forward(place.Along),place.Face)>0?1:-1;
            var f=place.Face;
            Vector3 On(float across,float ahead,float up)=>line.Lane(place.Along+ahead*sense,across*sense)+Vector3.up*up;
            foreach(int j in new[]{-1,1})
            {
                float x=j*(half-.55f);
                Paint("1B2436").Box(On(x,0,.35f),f,new Vector3(.62f,.7f,.62f));
                Paint(place.Tone,Lit).Box(On(x,0,2.1f),f,new Vector3(.2f,2.9f,.2f));
                Paint(Ice,Lit).Box(On(x,0,3.7f),f,new Vector3(.34f,.24f,.34f));
            }
            int tiles=Mathf.FloorToInt((half-1)*2/.9f);
            for(int i=0;i<tiles;i++)
                for(int k=0;k<2;k++)
                    Paint((i+k)%2==0?Ice:"101724").Box(On((i-(tiles-1)*.5f)*.9f,k*.6f,.066f),f,new Vector3(.9f,.02f,.6f));
            // The box sits in the lane that cars use on this side of the road.
            float lane=-Mathf.Min(3.2f,half*.4f);
            var box=Paint(place.Tone,Lit);
            foreach(int j in new[]{-1,1}) box.Box(On(lane+j*1.45f,-CityPlaces.Grid-.2f,.07f),f,new Vector3(.12f,.02f,5.4f));
            box.Box(On(lane,-1.5f,.07f),f,new Vector3(2.9f,.02f,.12f));
        }

        // A gantry with a camera over each lane, a lit frame around a picture sign and a band on the
        // road where the speed counts. It has to be read at 200 km/h, so the light parts are broad.
        void CameraGate(Vector3 at,Vector3 f,float half,string tone)
        {
            var r=Vector3.Cross(Up,f).normalized;
            const float high=5.7f;
            foreach(int j in new[]{-1,1})
            {
                var foot=at+r*(j*(half-.45f));
                Paint("1B2436").Box(foot+Up*high*.5f,f,new Vector3(.42f,high,.5f));
                foreach(int way in new[]{-1,1}) Paint(tone,Lit).Box(foot+Up*(high*.5f+.35f)+f*(way*.27f),f,new Vector3(.20f,high-1.1f,.05f));
            }
            Paint("1B2436").Box(at+Up*high,f,new Vector3(half*2-.5f,.46f,.5f));
            foreach(int way in new[]{-1,1}) Paint(tone,Lit).Box(at+Up*high+f*(way*.27f),f,new Vector3(half*2-1.4f,.17f,.05f));
            int lanes=half>11?4:2;
            for(int i=0;i<lanes;i++)
            {
                var hang=at+r*((i-(lanes-1)*.5f)*half*1.5f/lanes)+Up*(high-.52f);
                Paint("C9D2E4").Box(hang,f,new Vector3(.62f,.46f,.8f));
                foreach(int way in new[]{-1,1})
                {
                    Paint("0C1220").Box(hang+f*(way*.41f),f,new Vector3(.46f,.34f,.04f));
                    Paint(tone,Lit).Box(hang+f*(way*.435f),f,new Vector3(.18f,.18f,.02f));
                }
            }
            // The sign above the middle shows a camera, the same from both sides.
            var sign=at+Up*(high+1.05f);
            Paint("0F1A38").Box(sign,f,new Vector3(2.5f,1.5f,.16f));
            foreach(int way in new[]{-1,1})
            {
                var face=sign+f*(way*.10f);
                foreach(int j in new[]{-1,1})
                {
                    Paint(tone,Lit).Box(face+Up*(j*.71f),f,new Vector3(2.5f,.08f,.04f));
                    Paint(tone,Lit).Box(face+r*(j*1.21f),f,new Vector3(.08f,1.5f,.04f));
                }
                Paint(Ice,Lit).Box(face-Up*.06f,f,new Vector3(1.25f,.72f,.04f));
                Paint(Ice,Lit).Box(face+Up*.36f-r*.3f,f,new Vector3(.36f,.16f,.04f));
                Paint("0F1A38").Box(face-Up*.06f+f*(way*.02f),f,new Vector3(.46f,.46f,.04f));
                Paint(tone,Lit).Box(face-Up*.06f+f*(way*.04f),f,new Vector3(.24f,.24f,.04f));
            }
            Paint(tone,Lit).Box(at+Up*.066f,f,new Vector3(half*2-1.6f,.02f,.34f));
            foreach(int way in new[]{-1,1}) Paint("E8EDF7").Box(at+Up*.062f+f*(way*.62f),f,new Vector3(half*2-1.6f,.015f,.14f));
        }

        // Lays out a place: X runs across it, Z towards the middle of the junction.
        void MeetingPoint(CityPlace place,Transform parent)
        {
            Vector3 at=place.At,f=place.Face,r=Vector3.Cross(Up,f),centre=at+f*CityPlaces.Ring;
            Vector3 P(float x,float y,float z)=>at+r*x+Up*y+f*z;
            var solid=new Surface();
            void Post(Vector3 foot,float high)
            {
                Paint("1B2436").Box(foot+Up*high*.5f,f,new Vector3(.14f,high,.14f));
                Paint("2A3550").Box(foot+Up*.2f,f,new Vector3(.44f,.4f,.44f));
                solid.Box(foot+Up*1.5f,f,new Vector3(.44f,3,.44f));
            }
            // The name of the crew on two posts behind the cars.
            string name=place.Name.Replace(" meet","").ToUpperInvariant();
            const float cell=.115f;
            float width=(name.Length*6+2)*cell;
            foreach(int j in new[]{-1,1}) Post(P(j*(width*.5f-.5f),0,-8.1f),4.4f);
            Sign(name,P(0,4.6f,-7.9f),f,cell,place.Tone);
            // Strings of bulbs over the parked cars.
            Vector3[] tops={P(-14.4f,5.2f,-6.4f),P(14.4f,5.2f,-6.4f),P(11.4f,5.2f,5.4f),P(-11.4f,5.2f,5.4f)};
            foreach(var top in tops) Post(new Vector3(top.x,at.y,top.z),5.3f);
            foreach(var (a,b) in new[]{(0,1),(1,2),(2,3),(3,0),(0,2),(1,3)})
            {
                Vector3 from=tops[a],to=tops[b],last=from;
                float span=Vector3.Distance(from,to);
                int bulbs=Mathf.RoundToInt(span/1.5f);
                for(int i=1;i<=bulbs;i++)
                {
                    float t=i/(float)bulbs;
                    var p=Vector3.Lerp(from,to,t)-Up*(4*t*(1-t)*span*.034f);
                    Beam(last,p,.012f,"0C1220");
                    if(i<bulbs) Paint(i%5==2?place.Tone:"FFD9A0",Lit).Box(p-Up*.07f,f,new Vector3(.065f,.1f,.065f));
                    last=p;
                }
            }
            for(int i=-1;i<=1;i++) Lamps.Glow(P(i*7.4f,4.2f,-.6f),"FFC98A",38,18);
            Lamps.Glow(P(0,1.2f,4),place.Tone,5,12);
            // One lit line between two cars. The free bay is framed.
            Vector3 Spoke(float k,float radius)
            {
                float a=k*Gap/CityPlaces.Ring;
                return centre+(-f*Mathf.Cos(a)+r*Mathf.Sin(a))*radius;
            }
            float reach=CityPlaces.Spaces*.5f;
            for(float k=-reach;k<=reach+.1f;k++)
            {
                Vector3 a=Spoke(k,88),b=Spoke(k,93.2f);
                bool free=Mathf.Abs(k)<1;
                Paint(free?Ice:place.Tone,Lit).Box((a+b)*.5f+Up*.03f,b-a,new Vector3(free?.16f:.1f,.02f,5.2f));
            }
            Vector3 u=Spoke(-.5f,87.9f),v=Spoke(.5f,87.9f);
            Paint(Ice,Lit).Box((u+v)*.5f+Up*.03f,f,new Vector3((v-u).magnitude,.02f,.16f));
            Chevron(Paint(Ice,Lit),centre-f*84.8f+Up*.035f,-f,1.05f,.42f);
            // Speakers, a table and crates between the cars and the wall.
            foreach(int j in new[]{-1,1})
            {
                float x=j*(width*.5f+1.3f);
                for(int k=0;k<2;k++)
                {
                    Solid("10151F",P(x,.55f+k*1.02f,-7.6f),f,.9f,1,.7f);
                    Dish(P(x,.5f+k*1.02f,-7.235f),f,.05f,.3f,"303A4C");
                    Paint(place.Tone,Lit).Box(P(x,.98f+k*1.02f,-7.23f),f,new Vector3(.6f,.03f,.03f));
                }
                solid.Box(P(x,1,-7.6f),f,new Vector3(.9f,2.1f,.7f));
            }
            Solid("2C3650",P(-1.6f,.74f,-7.5f),f,2.2f,.06f,.8f);
            foreach(int j in new[]{-1,1}) Solid(Steel,P(-1.6f+j,.37f,-7.5f),f,.06f,.72f,.7f);
            Solid(place.Tone,P(-2.1f,.9f,-7.5f),f,.5f,.26f,.34f);
            Solid("CDD7E6",P(-1.2f,.86f,-7.45f),f,.4f,.18f,.3f);
            for(int k=0;k<3;k++) Solid(k==1?"3E4A63":"2C3650",P(1.6f+k*.72f-(k==2?1.05f:0),k==2?1.0f:.33f,-7.5f),f,.68f,.62f,.6f);
            solid.Box(P(.6f,.6f,-7.5f),f,new Vector3(6.6f,1.2f,.8f));
            solid.Barrier(parent,world);
        }

        // Original cars only. They park, so one merged set of wheels is enough for each model.
        GameObject Visitors(CityPlace place,int crew)
        {
            var root=new GameObject(place.Name+" cars");
            root.transform.SetParent(roam.transform,false);
            Vector3 f=place.Face,r=Vector3.Cross(Up,f),centre=place.At+f*CityPlaces.Ring;
            for(int k=0;k<CityPlaces.Spaces;k++)
            {
                int bay=k-CityPlaces.Spaces/2;
                if(bay==0) continue;
                int seat=k<3?k:k-1,model=(seat+crew*2)%GarageBook.Fleet;
                float a=bay*Gap/CityPlaces.Ring;
                var way=-f*Mathf.Cos(a)+r*Mathf.Sin(a);
                var car=new GameObject("Parked").transform;
                car.SetParent(root.transform,false);
                // Nobody parks perfectly.
                float slip=((k*7+crew*5)%9-4)*.06f,twist=((k*5+crew*3)%7-3)*.9f;
                car.SetPositionAndRotation(centre+way*(CityPlaces.Ring+slip)+Up*.352f,Quaternion.LookRotation(k%4==3?way:-way)*Quaternion.Euler(0,twist,0));
                var c=GarageBook.Current.cars[model];
                void Dress(string id,Mesh mesh,Material skin,float y)
                {
                    var t=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer)).transform;
                    t.SetParent(car,false);
                    t.localPosition=new Vector3(0,y,0);
                    t.GetComponent<MeshFilter>().sharedMesh=mesh;
                    t.GetComponent<MeshRenderer>().sharedMaterial=skin;
                }
                string[] coats=Coats[crew%Coats.Length];
                Dress("Coachwork",CarMeshes.Body(model,true),Kit.Coachwork(coats[seat%coats.Length],(k+crew)%4==0?1+(k+crew)/4%3:0,
                    (k*3+crew)%5==1?1+(k+crew*2)%6:0,coats[(seat+2)%coats.Length],c),-.062f);
                Dress("Fittings",CarMeshes.Body(model,false),Kit.Tint(k%3==1?"FF0000":"000000",CarMeshes.Kind),-.062f);
                Dress("Wheels",CarMeshes.Parked(model),Kit.Tint(new[]{"C3C8CE","B97F42","4A5058"}[(k*2+crew)%3],CarMeshes.Kind),0);
                // Where a car stands, the ground gets no light.
                var shade=new Surface();
                shade.Box(Vector3.up*-.338f,Vector3.forward,new Vector3(c.track+.02f,.006f,c.length-.42f));
                shade.Build(car,Kit.Tint("05070C"),lively);
                var hull=car.gameObject.AddComponent<BoxCollider>();
                hull.size=new Vector3(c.track+.16f,c.height,c.length);
                hull.center=new Vector3(0,c.height*.5f-.12f,0);
            }
            root.SetActive(false);
            return root;
        }
        static readonly string[][] Coats={
            new[]{"3AABEB","B78AF4","E4DA74","DDE5EE","1B2A4A","38C7B4"},   // Pier Nine
            new[]{"F34363","FF9639","EFD8AF","A3142B","2A2430","F2F2F2"},   // Scarlet Ridge
            new[]{"923FEC","43DDCA","B0D5FF","F0B93A","20252F","D8DEE8"},   // Crown Transit
            new[]{"D9722E","E9E2CF","314E3C","8C2F22","C9B07A","22303B"},   // Akari Pass
            new[]{"DCE6F2","3D8BE0","F2C12E","23304A","9AA7B8","E2532F"},   // Terminal One
            new[]{"C4161C","E9B23C","F4EFE4","15181F","2F7D5B","D94A24"},   // Dragon Gate
            new[]{"B9A2FF","E8ECF6","5160A8","27243E","D8C8A8","7FA6D9"}};  // Moon Terrace

        // Only the cars near the driver exist.
        public void Attend(Vector3 here)
        {
            foreach(var (place,cars) in meets)
            {
                float far=(place.At-here).sqrMagnitude;
                bool on=far<(cars.activeSelf?460*460:420*420);
                if(on!=cars.activeSelf) cars.SetActive(on);
            }
        }
        public int Parked { get { int n=0;foreach(var (_,cars) in meets) if(cars.activeInHierarchy) n+=cars.transform.childCount;return n; } }

        public void LeadOff() { if(way && way.gameObject.activeSelf) way.gameObject.SetActive(false); }

        // Arrows along the line that traffic takes: up to a junction, round it and out again,
        // or to a place on its rim. Without a road behind the car they only mark the exit.
        public void Lead(char from,char node,char to,CityPlace place)
        {
            if(!way) return;
            trail.Clear();
            TrafficWay near=null;
            if(from!='-')
            {
                foreach(var w in TrafficRoads.Get().Ways) if(w.Start==from && w.End==node) near=w;
                for(float back=44;back>2;back-=8) trail.Add(near.At(near.Last-back,near.Offset(0,near.Last-back)));
            }
            if(place!=null && CrossingLayout.Behind(place))
            {
                // Two islands hide a shop and a meeting point. The way there leads along the road beside them.
                var centre=CityRoads.Node(node);
                var stop=place.At+place.Face*15;
                TrafficMove move=null;
                CrossingLayout.Corner corner=null;
                foreach(var c in CrossingLayout.Corners(node)) if(c.Island) corner=c;
                if(near!=null && near.Road!=corner.A.Road && near.Road!=corner.B.Road)
                    foreach(var m in near.Out)
                        if((m.To.Road==corner.A.Road || m.To.Road==corner.B.Road) && (move==null || m.To.Road==corner.B.Road && move.To.Road!=corner.B.Road)) move=m;
                if(move!=null) for(float s=0;s<=move.Length && (s<40 || (move.At(s)-centre).magnitude<69);s+=4) trail.Add(move.At(s));
                else if(near!=null) for(float back=0;back<16;back+=5) trail.Add(near.At(near.Last,near.Offset(0,near.Last))+near.Forward(near.Last)*back);
                else trail.Add(stop+place.Face*3+Vector3.Cross(Up,place.Face)*24);
                trail.Add(stop+place.Face*3+(trail[trail.Count-1]-stop).normalized*7);
                trail.Add(stop);
            }
            else if(place!=null)
            {
                var centre=CityRoads.Node(node);
                if(near!=null)
                {
                    float Bearing(Vector3 p)=>Mathf.Atan2(p.x-centre.x,p.z-centre.z);
                    var gate=near.At(near.Last,near.Offset(0,near.Last));
                    trail.Add(gate);
                    float a=Bearing(gate),sweep=Mathf.Repeat(Bearing(place.At)-a,Mathf.PI*2);
                    // Round the middle like everyone else, a little closer to the edge.
                    for(float t=.42f;t<sweep-.3f;t+=.12f) trail.Add(centre+new Vector3(Mathf.Sin(a+t),0,Mathf.Cos(a+t))*63);
                }
                else trail.Add(place.At+place.Face*42);
                trail.Add(place.At+place.Face*14);
            }
            else
            {
                TrafficMove move=null;
                if(near!=null) foreach(var m in near.Out) if(m.To.End==to && (move==null || m.Lane<move.Lane)) move=m;
                if(move!=null) for(float s=0;s<=move.Length;s+=4) trail.Add(move.At(s));
                TrafficWay far=null;
                foreach(var w in TrafficRoads.Get().Ways) if(w.Start==node && w.End==to) far=w;
                for(float m=move!=null?6:-18;m<34;m+=8) trail.Add(far.At(far.First+m,far.Offset(0,far.First+m)));
            }
            float run=0,next=0;
            int used=0;
            for(int i=1;i<trail.Count;i++)
            {
                Vector3 a=trail[i-1],b=trail[i];
                float length=Vector3.Distance(a,b);
                if(length<.05f) continue;
                for(;next<=run+length && used<way.childCount;next+=Stride)
                {
                    var arrow=way.GetChild(used++);
                    arrow.SetPositionAndRotation(Vector3.Lerp(a,b,(next-run)/length)+Up*.075f,Quaternion.LookRotation(trail[Mathf.Min(i+1,trail.Count-1)]-trail[Mathf.Max(0,i-2)]));
                    if(!arrow.gameObject.activeSelf) arrow.gameObject.SetActive(true);
                }
                run+=length;
            }
            for(;used<way.childCount;used++) if(way.GetChild(used).gameObject.activeSelf) way.GetChild(used).gameObject.SetActive(false);
            way.gameObject.SetActive(true);
        }
        public bool Leading=>way && way.gameObject.activeInHierarchy;

        // An open bay under a roof. The car drives in from the junction and parks on the plate.
        void Shop(CityPlace place,Transform parent)
        {
            Vector3 at=place.At,f=place.Face,r=Vector3.Cross(Up,f);
            string tone=place.Tone;
            const string Warm="FFE9C4";
            Vector3 P(float x,float y,float z)=>at+r*x+Up*y+f*z;
            void B(float x,float y,float z,float w,float h,float d,string hex,int kind=0)=>Paint(hex,kind).Box(P(x,y,z),f,new Vector3(w,h,d));
            var solid=new Surface();
            void Block(float x,float y,float z,float w,float h,float d) => solid.Box(P(x,y,z),f,new Vector3(w,h,d));
            // The house, its roof edge and the canopy.
            B(0,3.6f,-6.9f,17,7.2f,3.6f,"213459");Block(0,3.6f,-6.9f,17,7.2f,3.6f);
            B(0,7.32f,-6.9f,17.4f,.24f,4,"0E172A");
            B(0,5.2f,-.2f,15.4f,.3f,9.8f,"0E172A");
            B(0,5.2f,4.76f,15.4f,.5f,.12f,"1F304B");
            B(0,4.98f,4.84f,15.4f,.06f,.06f,tone,Lit);
            foreach(int j in new[]{-1,1})
            {
                B(j*7.3f,2.55f,4.1f,.36f,5.1f,.36f,"1F304B");Block(j*7.3f,2.55f,4.1f,.36f,5.1f,.36f);
                B(j*7.3f,.5f,4.1f,.62f,1,.62f,Coral);
                B(j*7.08f,2.6f,4.1f,.05f,3.4f,.12f,tone,Lit);
                B(j*7.62f,5.2f,-.2f,.1f,.06f,9.6f,tone,Lit);
                B(j*4.4f,5.0f,.2f,.18f,.12f,7.4f,CityLamps.Neutral,LampHead);
                // Low walls at the sides carry the stock.
                B(j*7.3f,.55f,-1.7f,.3f,1.1f,6.6f,"2A3550");Block(j*7.3f,.75f,-1.7f,.3f,1.5f,6.6f);
                for(int k=0;k<2;k++) Lamps.Glow(P(j*3.9f,4.5f,-2.2f+k*4.2f),CityLamps.Neutral,14,17);
            }
            // Back wall: a shutter in the middle, shelves left and right.
            B(0,2.3f,-5.02f,5.4f,4.4f,.1f,"1A2438");
            for(int k=0;k<17;k++) B(0,.24f+k*.255f,-4.95f,5.2f,.05f,.06f,"2F4060");
            B(0,4.62f,-4.94f,14.4f,.07f,.07f,Warm,Lit);
            foreach(int j in new[]{-1,1})
                for(int k=0;k<3;k++) B(j*5,.75f+k*1.15f,-4.78f,3.8f,.07f,.5f,"44536E");
            // The floor plate with a lit rim and the ring of light above it.
            const int Cuts=48;
            Vector3 Ring(float a,float radius,float y)=>at+new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius);
            for(int i=0;i<Cuts;i++)
            {
                float a=i*2*Mathf.PI/Cuts,b=(i+1)*2*Mathf.PI/Cuts,mid=(a+b)*.5f;
                var tangent=Ring(b,1,0)-Ring(a,1,0);
                float arc=2*Mathf.PI/Cuts;
                Paint(i%2==0?"232D42":"2A3550").Quad(Ring(a,.05f,.03f),Ring(b,.05f,.03f),Ring(b,2.72f,.03f),Ring(a,2.72f,.03f),true);
                Paint(tone,Lit).Box(Ring(mid,2.80f,.03f),tangent,new Vector3(.075f,.05f,arc*2.84f));
                if(i%4!=3) Paint(Warm,LampHead).Box(Ring(mid,2.35f,4.86f),tangent,new Vector3(.17f,.09f,arc*2.4f));
            }
            for(int k=0;k<3;k++) Chevron(Paint(tone,Lit),P(0,.035f,7.4f+k*1.9f),-f,1.2f,.4f);
            Lamps.Glow(P(0,4.4f,0),Warm,17,15);
            // What they sell in capitals on the roof, the full name inside.
            Sign(place.Tag,P(0,7.1f,4.7f),f,.27f,tone);
            foreach(int j in new[]{-1,1}) Beam(P(j*2.6f,5.35f,4.4f),P(j*2.6f,8.2f,4.4f),.06f,"1F304B");
            string name=place.Name.ToUpperInvariant();
            Sign(name,P(0,3.95f,-4.86f),f,Mathf.Min(.062f,5.6f/(name.Length*6+2)),Ice);
            Stock(place,P,B);
            solid.Barrier(parent,world);
        }

        void Stock(CityPlace place,System.Func<float,float,float,Vector3> P,System.Action<float,float,float,float,float,float,string,int> B)
        {
            var f=place.Face;
            string tone=place.Tone;
            void Round(float x,float y,float z,float radius,float high,string tint)
            { Tier(P(x,y,z),f,radius,radius*.99f,high,18,tint); }
            switch(place.Id)
            {
                case "tyres":
                    foreach(int j in new[]{-1,1})
                    {
                        for(int c=0;c<3;c++)
                            for(int k=0;k<3+(c+j+3)%3;k++) Round(j*6.55f,.02f+k*.25f,-4.1f+c*.86f,.35f,.22f,k%2==0?"15181E":"1D2129");
                        for(int k=0;k<3;k++)
                            for(int c=0;c<4;c++)
                            {
                                var at=P(j*(3.6f+c*.92f),1.14f+k*1.15f,-4.62f);
                                Dish(at,f,.17f,.22f,c%2==0?"C3C8CE":"B97F42",20);
                                var across=Vector3.Cross(Up,f);
                                Dish(at+f*.004f,f,0,.05f,"9AA4B2",10);
                                for(int b=0;b<5;b++)
                                {
                                    float a=Mathf.PI*(.5f+b*.4f);
                                    var spoke=across*Mathf.Cos(a)+Up*Mathf.Sin(a);
                                    Beam(at+spoke*.04f,at+spoke*.18f,.032f,c%2==0?"C3C8CE":"B97F42");
                                }
                                B(j*(3.6f+c*.92f),1.14f+k*1.15f,-4.7f,.66f,.66f,.1f,"171B22",0);
                            }
                    }
                    break;
                case "paint":
                    string[] tints={"FF9836","F03676","46DFC9","3AABEB","923FEC","E4DA74","F34363","EFD8AF"};
                    foreach(int j in new[]{-1,1})
                        for(int k=0;k<3;k++)
                            for(int c=0;c<6;c++)
                            {
                                Round(j*(3.45f+c*.6f),.80f+k*1.15f,-4.72f,.19f,.4f,"C9D2DE");
                                B(j*(3.45f+c*.6f),1.0f+k*1.15f,-4.53f,.3f,.2f,.02f,tints[(c*3+k*2+(j>0?1:0))%8],0);
                            }
                    // Test doors in fresh colours along the side walls.
                    foreach(int j in new[]{-1,1})
                        for(int c=0;c<4;c++)
                            B(j*7.08f,1.75f,-4.1f+c*1.55f,.07f,1.05f,1.2f,tints[c+(j>0?4:0)],2);
                    break;
                case "motors":
                    foreach(int j in new[]{-1,1})
                    {
                        // An engine on its stand, a hoist behind it, and crated turbos.
                        float x=j*5.7f,z=-1.4f;
                        B(x,.45f,z,.9f,.1f,1.1f,"C23A2A",0);
                        B(x,.95f,z,.62f,.62f,.86f,"8D97A6",0);
                        B(x,1.32f,z,.4f,.16f,.8f,j<0?"C23A2A":"2F6FD0",0);
                        for(int c=0;c<4;c++) B(x-j*.42f,1.12f,z-.3f+c*.2f,.24f,.09f,.09f,"B9C2CF",0);
                        Round(x+j*.42f,.8f,z+.2f,.17f,.3f,"5A6474");
                        foreach(int s in new[]{-1,1}) B(x+s*.4f,.2f,z,.06f,.42f,1,"2A3550",0);
                        Beam(P(x,0,-4),P(x,3.3f,-4),.07f,"E0A92E");
                        Beam(P(x,3.3f,-4),P(x,3.3f,-1.6f),.07f,"E0A92E");
                        Beam(P(x,3.3f,-1.7f),P(x,2.1f,-1.6f),.02f,"C9D2DE");
                        for(int k=0;k<3;k++)
                            for(int c=0;c<3;c++) B(j*(3.8f+c*1.15f),1.05f+k*1.15f,-4.72f,.8f,.5f,.42f,(c+k)%2==0?"6B5236":"39465E",0);
                    }
                    break;
                case "brakes":
                    foreach(int j in new[]{-1,1})
                        for(int k=0;k<3;k++)
                            for(int c=0;c<4;c++)
                            {
                                float x=j*(3.6f+c*.92f),y=1.14f+k*1.15f;
                                if(k<2)
                                {
                                    Dish(P(x,y,-4.6f),f,.14f,.31f,"8E99A8",24);
                                    B(x+.2f,y+.18f,-4.56f,.16f,.3f,.1f,c%2==0?"B3140E":"D8A514",0);
                                }
                                else for(int t=0;t<5;t++) Round(x,.0f+y-.34f+t*.11f,-4.7f,.16f,.05f,c%2==0?"B3140E":"2F6FD0");
                            }
                    break;
                case "aero":
                    foreach(int j in new[]{-1,1})
                    {
                        for(int k=0;k<3;k++)
                        {
                            float y=1.2f+k*1.15f;
                            B(j*5,y,-4.55f,3.2f,.06f,.42f,k%2==0?"1A1F28":tone,k%2==0?0:2);
                            foreach(int s in new[]{-1,1}) { B(j*5+s*1.6f,y,-4.55f,.05f,.3f,.5f,"1A1F28",0);B(j*5+s*.8f,y-.2f,-4.6f,.05f,.4f,.2f,"5A6474",0); }
                        }
                        // The fan of a small wind tunnel.
                        float x=j*6.3f;
                        Hoop(P(x,1.5f,-3.6f),Vector3.Cross(Up,f),.86f,.07f,tone,36);
                        for(int b=0;b<6;b++)
                        {
                            float a=b*Mathf.PI/3;
                            var side=Vector3.Cross(Up,f);
                            Beam(P(x,1.5f,-3.62f),P(x,1.5f,-3.62f)+(side*Mathf.Cos(a)+Up*Mathf.Sin(a))*.82f,.05f,"8D97A6");
                        }
                        B(x,.35f,-3.7f,.5f,.7f,.3f,"2A3550",0);
                    }
                    break;
            }
        }
    }
}
