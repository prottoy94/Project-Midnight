using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Letters of light. A turn above zero goes round in radians a second, below zero it only sways.
    internal readonly struct HoloSign
    {
        public readonly Vector3 At,Face,Pivot;
        public readonly float Size,Turn;
        public readonly string Text;
        public readonly int Tone;
        public readonly bool Down;
        public HoloSign(Vector3 at,Vector3 face,Vector3 pivot,float size,float turn,string text,int tone,bool down) { At=at;Face=face;Pivot=pivot;Size=size;Turn=turn;Text=text;Tone=tone;Down=down; }
    }

    internal sealed partial class QuayStreets
    {
        // Corners for NeonAir.shader. The first number of A says what a corner belongs to.
        sealed class AirMesh
        {
            readonly List<Vector3> at=new List<Vector3>(),way=new List<Vector3>();
            readonly List<Vector4> a=new List<Vector4>(),b=new List<Vector4>();
            readonly List<Color32> tone=new List<Color32>();
            readonly List<int> order=new List<int>();
            public int Count=>at.Count;
            public int Add(Vector3 p,Vector3 n,Vector4 a0,Vector4 b0,int rgb)
            {
                at.Add(p);way.Add(n);a.Add(a0);b.Add(b0);
                tone.Add(new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
                return at.Count-1;
            }
            public void Face(int i,int j,int k,int l) { order.Add(i);order.Add(j);order.Add(k);order.Add(i);order.Add(k);order.Add(l); }
            static readonly Vector2[] Corners={new Vector2(-1,-1),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,-1)};

            // A shaft of light from a point.
            public void Beam(int kind,Vector3 foot,Vector3 direction,float length,float w0,float w1,float sweep,int rgb,int parts=6)
            {
                for(int k=0;k<=parts;k++)
                {
                    int i=Count;
                    for(int s=-1;s<=1;s+=2) Add(foot,direction,new Vector4(kind,s,k/(float)parts,0),new Vector4(length,w0,w1,sweep),rgb);
                    if(k>0) Face(i-2,i,i+1,i-1);
                }
            }
            public void Card(int kind,Vector3 p,float size,Vector4 more,int rgb)
            {
                int i=Count;
                foreach(var c in Corners) Add(p,Vector3.up,new Vector4(kind,c.x,c.y,size),more,rgb);
                Face(i,i+1,i+2,i+3);
            }
            // A lamp of a flying car.
            public void Lamp(int lane,float phase,float speed,float side,Vector3 p,float size,int rgb)
            {
                int i=Count;
                foreach(var c in Corners) Add(p,Vector3.up,new Vector4(3,lane,phase,speed),new Vector4(side,c.x,c.y,size),rgb);
                Face(i,i+1,i+2,i+3);
            }
            // Rings of corners along Z, joined to a smooth skin.
            public void Skin(System.Func<float,float,Vector3> shape,int rings,int sides,Vector4 a0,Vector4 b0,int rgb,bool closed=true)
            {
                int first=Count;
                for(int k=0;k<=rings;k++)
                    for(int s=0;s<=sides;s++)
                    {
                        float u=k/(float)rings,g=s/(float)sides;
                        Vector3 p=shape(u,g),du=shape(Mathf.Min(1,u+.012f),g)-shape(Mathf.Max(0,u-.012f),g),dg=shape(u,g+.01f)-shape(u,g-.01f);
                        var n=Vector3.Cross(du,dg);
                        Add(p,n.sqrMagnitude>1e-9f?n.normalized:Up,a0,b0,rgb);
                    }
                for(int k=0;k<rings;k++)
                    for(int s=0;s<sides;s++)
                    {
                        int i=first+k*(sides+1)+s;
                        Face(i,i+sides+1,i+sides+2,i+1);
                    }
            }
            public Mesh Build(string name,Bounds bounds)
            {
                var mesh=new Mesh{name=name,indexFormat=at.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(at);mesh.SetNormals(way);mesh.SetUVs(0,a);mesh.SetUVs(1,b);mesh.SetColors(tone);
                mesh.SetTriangles(order,0,false);
                mesh.bounds=bounds;
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        Texture2D skyLanes;
        // Every way becomes one row of points at equal distances.
        void LanePoints()
        {
            const int points=512;
            var lanes=CyberLayout.Lanes;
            var data=new Vector4[points*lanes.Count];
            for(int r=0;r<lanes.Count;r++)
            {
                var way=lanes[r];
                float whole=0;
                for(int i=0;i<way.Length;i++) whole+=Vector3.Distance(way[i],way[(i+1)%way.Length]);
                int at=0;
                float gone=0,part=Vector3.Distance(way[0],way[1]);
                for(int k=0;k<points;k++)
                {
                    float want=whole*k/points;
                    while(gone+part<want && at<way.Length-1) { gone+=part;at++;part=Vector3.Distance(way[at],way[(at+1)%way.Length]); }
                    var p=Vector3.Lerp(way[at],way[(at+1)%way.Length],part>0?(want-gone)/part:0);
                    data[r*points+k]=new Vector4(p.x,p.y,p.z,whole);
                }
            }
            skyLanes=new Texture2D(points,lanes.Count,TextureFormat.RGBAFloat,false,true){name="Sky lanes",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            skyLanes.SetPixelData(data,0);
            skyLanes.Apply(false,true);
            Shader.SetGlobalTexture("_SkyLanes",skyLanes);
            Shader.SetGlobalVector("_SkyLanesSize",new Vector4(points,lanes.Count,0,0));
        }

        IEnumerable<int> NeonSky()
        {
            var shader=Resources.Load<Shader>("NeonAir");
            if(!shader) yield break;
            LanePoints();
            var root=new GameObject("Neon sky").transform;
            root.SetParent(streets,false);
            void Show(AirMesh mesh,string name,int queue,Bounds bounds)
            {
                if(mesh.Count==0) return;
                var item=new GameObject(name);
                item.transform.SetParent(root,false);
                var made=mesh.Build(name,bounds);
                world.Add(made);
                item.AddComponent<MeshFilter>().sharedMesh=made;
                var view=item.AddComponent<MeshRenderer>();
                view.sharedMaterial=new Material(shader){name="Neon air "+name,renderQueue=queue};
                view.shadowCastingMode=ShadowCastingMode.Off;
                view.receiveShadows=false;
                view.lightProbeUsage=LightProbeUsage.Off;
            }
            var all=new Bounds(CyberLayout.Centre+Up*170,new Vector3(2700,520,2700));
            Show(FlyingCars(),"Flying cars",3006,all);
            yield return 0;
            foreach(char id in CyberLayout.Nodes)
            {
                var node=CityRoads.Node(id);
                Show(Figure(id,node),"Hologram "+id,3008,new Bounds(node+Up*34,new Vector3(76,84,76)));
                yield return 0;
            }
            Show(Whale(),"Whale",3008,all);
            HoloSigns();
            Show(LightLetters(),"Letters of light",3007,all);
            Show(Beams(),"Searchlights",3009,new Bounds(CyberLayout.Centre+Up*330,new Vector3(3000,900,3000)));
            var beacon=new AirMesh();
            beacon.Beam(6,CyberLayout.Spire+Up*(CyberLayout.SpireHeight+36),Up,900,15,30,0,Cyan,14);
            beacon.Beam(6,CyberLayout.Spire,Up,CyberLayout.SpireHeight+76,30,4,1,Cyan,10);
            Show(beacon,"Beacon",3004,new Bounds(Vector3.zero,Vector3.one*40000));
            yield return 0;
        }

        // Cars, vans and buses that fly in line between the towers. Lamps are most of what one sees.
        AirMesh FlyingCars()
        {
            var mesh=new AirMesh();
            var lanes=CyberLayout.Lanes;
            for(int r=0;r<lanes.Count;r++)
            {
                if(r==CyberLayout.WhaleLane) continue;
                float whole=0;
                for(int i=0;i<lanes[r].Length;i++) whole+=Vector3.Distance(lanes[r][i],lanes[r][(i+1)%lanes[r].Length]);
                var dice=new Dice(r*19+3);
                float speed=r<3?dice.Between(21,27):dice.Between(26,36),step=r<3?44:58;
                for(float m=0;m<whole-20;m+=step*dice.Between(.45f,1.5f))
                {
                    bool bus=dice.Chance(.14f);
                    float side=dice.Between(-2.4f,2.4f),l=bus?dice.Between(12,16):dice.Between(4.8f,7.4f),w=bus?3.1f:dice.Between(2.1f,2.7f),h=bus?3:dice.Between(1.2f,1.7f);
                    int coat=new[]{0x9AA6B4,0x3A4452,0xB08A40,0x8A3A4C,0x44707C}[dice.Pick(5)];
                    var a=new Vector4(2,r,m,speed);var b=new Vector4(side,0,0,0);
                    // A wedge: low nose, cabin in the middle, blunt tail.
                    var outline=new[]{new Vector2(.5f,.16f),new Vector2(.12f,1),new Vector2(-.30f,1),new Vector2(-.5f,.62f),new Vector2(-.46f,-.25f),new Vector2(.42f,-.25f)};
                    if(bus) outline=new[]{new Vector2(.5f,.2f),new Vector2(.44f,1),new Vector2(-.49f,1),new Vector2(-.5f,.6f),new Vector2(-.48f,-.2f),new Vector2(.46f,-.2f)};
                    for(int k=0;k<6;k++)
                    {
                        Vector2 p=outline[k],q=outline[(k+1)%6];
                        var n=new Vector3(0,(p.x-q.x)*l,(q.y-p.y)*h).normalized;
                        int i=mesh.Count;
                        mesh.Add(new Vector3(-w*.5f,p.y*h,p.x*l),n,a,b,coat);mesh.Add(new Vector3(-w*.5f,q.y*h,q.x*l),n,a,b,coat);
                        mesh.Add(new Vector3(w*.5f,q.y*h,q.x*l),n,a,b,coat);mesh.Add(new Vector3(w*.5f,p.y*h,p.x*l),n,a,b,coat);
                        mesh.Face(i,i+1,i+2,i+3);
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        int i=mesh.Count;
                        foreach(var p in outline) mesh.Add(new Vector3(s*w*.5f,p.y*h,p.x*l),new Vector3(s,0,0),a,b,coat);
                        mesh.Face(i,i+1,i+2,i+3);mesh.Face(i,i+3,i+4,i+5);
                        mesh.Lamp(r,m,speed,side,new Vector3(s*w*.36f,.1f,l*.5f),1.05f,0xE6F2FF);
                        mesh.Lamp(r,m,speed,side,new Vector3(s*w*.38f,.35f,-l*.5f),.85f,dice.Chance(.2f)?Rose:0xFF2A30);
                    }
                    mesh.Lamp(r,m,speed,side,new Vector3(0,-.7f,0),bus?2.4f:1.7f,bus?Amber:dice.Chance(.6f)?Cyan:Violet);
                }
            }
            return mesh;
        }

        // One figure of light over each junction, high above the cars.
        AirMesh Figure(char node,Vector3 centre)
        {
            var mesh=new AirMesh();
            switch(node)
            {
                case 'Δ':
                {
                    // A planet with rings.
                    var at=centre+Up*39;
                    var a=new Vector4(0,0,.16f,0);var b=new Vector4(at.x,at.y,at.z,0);
                    mesh.Skin((u,g)=>Ball(11.5f,u,g),20,30,a,b,Cyan);
                    var tilt=Quaternion.Euler(22,0,9);
                    foreach(var (r0,r1,rgb) in new[]{(15.5f,19.5f,Rose),(20.5f,22.4f,Violet)})
                        mesh.Skin((u,g)=>tilt*new Vector3(Mathf.Cos(g*Mathf.PI*2),0,Mathf.Sin(g*Mathf.PI*2))*Mathf.Lerp(r0,r1,u),2,60,a,b,rgb);
                    mesh.Skin((u,g)=>tilt*Quaternion.Euler(0,140,0)*(Vector3.forward*27)+Ball(2.1f,u,g),8,12,a,b,Amber);
                    break;
                }
                case 'Λ':
                {
                    // A jellyfish.
                    var at=centre+Up*46;
                    var a=new Vector4(0,3,.07f,0);var b=new Vector4(at.x,at.y,at.z,0);
                    mesh.Skin((u,g)=>
                    {
                        float t=u*1.9f,r=Mathf.Sin(Mathf.Min(t,Mathf.PI*.5f))*13+(t>1.571f?(t-1.571f)*3:0),y=t<1.571f?Mathf.Cos(t)*11:-(t-1.571f)*9;
                        r*=1+.035f*Mathf.Cos(g*Mathf.PI*2*12)*u;
                        return new Vector3(Mathf.Cos(g*Mathf.PI*2)*r,y,Mathf.Sin(g*Mathf.PI*2)*r);
                    },18,48,a,b,Violet);
                    mesh.Skin((u,g)=>Ball(5.2f,u,g)+Up*2.6f,10,18,a,b,Rose);
                    for(int k=0;k<12;k++)
                    {
                        float g0=k*Mathf.PI/6,r0=k%2==0?11.5f:5,len=k%2==0?17:23;
                        b.w=k*1.7f;
                        mesh.Skin((u,g)=>
                        {
                            var p=new Vector3(Mathf.Cos(g0),0,Mathf.Sin(g0))*Mathf.Lerp(r0,r0*.72f,u)-Up*(2+u*len);
                            float w=Mathf.Lerp(.85f,.12f,u)*(1+.3f*Mathf.Sin(u*16));
                            return p+new Vector3(Mathf.Cos(g*Mathf.PI*2),0,Mathf.Sin(g*Mathf.PI*2))*w;
                        },16,6,a,b,k%2==0?Violet:Cyan);
                    }
                    break;
                }
                case 'Σ':
                {
                    // Two koi that follow each other in a circle.
                    var at=centre+Up*31;
                    for(int s=-1;s<=1;s+=2)
                    {
                        var a=new Vector4(0,2,s*14.5f,-.30f);var b=new Vector4(at.x,at.y+s*2.4f,at.z,0);
                        int rgb=s<0?0xFF7A2A:0xF2E4D0;
                        // The front of a fish points to where the circle goes, against the clock.
                        float Body(float u) => 2.35f*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Pow(Mathf.Clamp01(u*.965f),.76f)),.85f);
                        mesh.Skin((u,g)=>
                        {
                            float r=Body(u);
                            return new Vector3(Mathf.Cos(g*Mathf.PI*2)*r*.72f,Mathf.Sin(g*Mathf.PI*2)*r,-8+u*17);
                        },26,18,a,b,rgb);
                        void Fin(Vector3 p0,Vector3 p1,Vector3 q0,Vector3 q1,int tone)=>mesh.Skin((u,g)=>
                            Vector3.Lerp(Vector3.Lerp(p0,p1,u),Vector3.Lerp(q0,q1,u),Mathf.Repeat(g,1)>.98f?1:Mathf.Clamp01(g))+Vector3.right*(.25f*Mathf.Sin(u*3+g*5)),6,6,a,b,tone);
                        // The way of swimming is towards smaller angles, so the head is at the low end of Z.
                        Fin(new Vector3(0,.5f,7.6f),new Vector3(0,.4f,8.4f),new Vector3(0,5,12.5f),new Vector3(0,1.6f,11.4f),rgb);
                        Fin(new Vector3(0,-.5f,7.6f),new Vector3(0,-.4f,8.4f),new Vector3(0,-4.6f,12.2f),new Vector3(0,-1.6f,11.4f),rgb);
                        Fin(new Vector3(0,2,-2),new Vector3(0,1.4f,4),new Vector3(0,4.4f,.6f),new Vector3(0,2.2f,5.5f),Rose);
                        for(int j=-1;j<=1;j+=2) Fin(new Vector3(j*1.4f,-.6f,-4),new Vector3(j*1.4f,-.9f,-2),new Vector3(j*5,-2,-1.6f),new Vector3(j*3.4f,-1.8f,.4f),Amber);
                    }
                    break;
                }
                default:
                {
                    // An eye that looks at everybody who drives below.
                    mesh.Card(7,centre+Up*42,1,new Vector4(29,17,0,0),Rose);
                    var a=new Vector4(0,0,-.10f,0);var b=new Vector4(centre.x,centre.y+42,centre.z,0);
                    foreach(var (y,r) in new[]{(17f,18f),(-17f,18f)})
                        mesh.Skin((u,g)=>new Vector3(Mathf.Cos(g*Mathf.PI*2)*(r+u*1.6f),y,Mathf.Sin(g*Mathf.PI*2)*(r+u*1.6f)),1,60,a,b,Cyan);
                    break;
                }
            }
            // The projector on the ground.
            for(int k=0;k<3;k++) mesh.Beam(1,centre+Quaternion.Euler(0,k*120,0)*Vector3.forward*31+Up*.3f,(Up*2.4f-Quaternion.Euler(0,k*120,0)*Vector3.forward).normalized,27,1.2f,9,0,Mix(0,NeonTone(node),.42f));
            return mesh;
        }
        static Vector3 Ball(float r,float u,float g)
        {
            float t=u*Mathf.PI;
            return new Vector3(Mathf.Cos(g*Mathf.PI*2)*Mathf.Sin(t),Mathf.Cos(t),Mathf.Sin(g*Mathf.PI*2)*Mathf.Sin(t))*r;
        }

        // A whale of light, 48 m long. It swims along the neon street above the roofs of the first houses.
        AirMesh Whale()
        {
            var mesh=new AirMesh();
            // Three grown ones and a calf that stays with the first.
            for(int k=0;k<4;k++)
            {
                float whole=0;
                var way=CyberLayout.Lanes[CyberLayout.WhaleLane];
                for(int i=0;i<way.Length;i++) whole+=Vector3.Distance(way[i],way[(i+1)%way.Length]);
                float size=k==3?.46f:1-.12f*k;
                var a=new Vector4(0,1,CyberLayout.WhaleLane,10.5f);var b=new Vector4(k==3?218:260+whole*k/3,k==3?15:0,k==3?-9:0,0);
                int rgb=k==0?0x4ADFFF:k==1?0xA080FF:k==2?0xFF6AB8:0x8AF0FF;
                // Z from the tail at -24 to the head at 24.
                float Girth(float u)=>Mathf.Lerp(.55f,6.2f,Mathf.SmoothStep(0,1,Mathf.Clamp01(u*1.75f)))*Mathf.Sqrt(Mathf.Clamp01((1-u)*4.6f+.02f));
                mesh.Skin((u,g)=>
                {
                    float r=Girth(u),c=Mathf.Cos(g*Mathf.PI*2),s=Mathf.Sin(g*Mathf.PI*2);
                    float jaw=s<0?1+.16f*Mathf.SmoothStep(0,1,(u-.55f)*3):1;
                    return new Vector3(c*r*1.05f,s*r*.86f*jaw,-24+u*48)*size;
                },38,26,a,b,rgb);
                for(int j=-1;j<=1;j+=2)
                {
                    int side=j;
                    // Tail fluke and flipper: flat leaves with a curved edge.
                    mesh.Skin((u,g)=>
                    {
                        float x=u*8.6f,back=-24.5f-3.4f*Mathf.Sin(u*2.1f)+u*1.2f,wide=3.4f*Mathf.Sqrt(Mathf.Clamp01(1-u))+.15f;
                        return new Vector3(side*x,.35f*Mathf.Sin(g*Mathf.PI*2)*(1-u),back+Mathf.Cos(g*Mathf.PI*2)*wide*.6f)*size;
                    },12,10,a,b,rgb);
                    mesh.Skin((u,g)=>
                    {
                        float x=4.6f+u*11,wide=2.1f*Mathf.Sqrt(Mathf.Clamp01(1-u))+.12f;
                        return new Vector3(side*x,-2.8f-u*u*5.5f+.3f*Mathf.Sin(g*Mathf.PI*2)*(1-u),9.5f-u*6.5f+Mathf.Cos(g*Mathf.PI*2)*wide)*size;
                    },12,10,a,b,rgb);
                }
            }
            return mesh;
        }

        // Where steam leaves the ground, and to which side it leans.
        readonly List<(Vector3 at,Vector3 lean)> Vents=new List<(Vector3,Vector3)>();
        void HoloSigns()
        {
            var line=CityRoads.Between(CyberLayout.Street[0],CyberLayout.Street[1]).Line;
            var dice=new Dice(613);
            for(float m=205;m<line.Length-180;m+=118)
            {
                if(m>CyberLayout.GateFrom-40 && m<CyberLayout.GateTo+40) continue;
                foreach(int s in new[]{-1,1})
                {
                    if(dice.Chance(.35f)) continue;
                    string word=CitySigns.Future[dice.Pick(20)];
                    if(word.Length>4) word="電脳";
                    var at=line.Lane(m+s*22,s*dice.Between(10.5f,13))+Up*(8.4f+word.Length*3.9f);
                    holograms.Add(new HoloSign(at,line.Forward(m)*(dice.Chance(.5f)?1:-1),at,7.2f,-.34f,word,NeonInks[dice.Pick(8)],true));
                }
            }
            line=CityRoads.Between(CyberLayout.Deck[0],CyberLayout.Deck[1]).Line;
            for(float m=250;m<line.Length-220;m+=214)
            {
                int s=m%428<214?-1:1;
                var at=line.Lane(m,s*19.5f)+Up*19;
                string word=dice.Chance(.5f)?"未来":"空中都市";
                holograms.Add(new HoloSign(at,-line.Forward(m),at,7,-.3f,word,s<0?Violet:Cyan,true));
            }
            // Rings of words turn below the figures at the junctions.
            foreach(char id in CyberLayout.Nodes)
            {
                var centre=CityRoads.Node(id)+Up*(id=='Σ'?20:22);
                string word=id=='Δ'?"未来都市":id=='Λ'?"空中都市":id=='Σ'?"不夜城":"電脳";
                int repeat=id=='Ψ'?6:4;
                for(int k=0;k<repeat;k++)
                {
                    var f=Quaternion.Euler(0,k*360f/repeat,0)*Vector3.forward;
                    holograms.Add(new HoloSign(centre+f*17,f,centre,4.3f,id=='Σ'?-.0001f:.14f,word,NeonTone(id),false));
                }
            }
        }

        AirMesh LightLetters()
        {
            var mesh=new AirMesh();
            foreach(var sign in holograms)
            {
                var r=Vector3.Cross(sign.Face,Up);
                float pitch=sign.Size*(sign.Down?1.08f:.98f),along=(sign.Text.Length-1)*.5f*pitch;
                for(int k=0;k<sign.Text.Length;k++)
                {
                    int id=CitySigns.Slot(sign.Text[k]);
                    if(id==0) continue;
                    var c=sign.At+(sign.Down?Up*(along-k*pitch):r*(k*pitch-along));
                    int i=mesh.Count;
                    foreach(var (x,y) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)})
                        mesh.Add(c+(r*x+Up*y)*sign.Size*.5f,sign.Face,new Vector4(4,sign.Down?id+256:id,x,y),new Vector4(sign.Pivot.x,sign.Pivot.y,sign.Pivot.z,sign.Turn),sign.Tone);
                    mesh.Face(i,i+1,i+2,i+3);
                }
            }
            return mesh;
        }

        AirMesh Beams()
        {
            var mesh=new AirMesh();
            int n=0;
            foreach(var p in CyberLayout.Plots)
            {
                if(p.Row!=CyberRow.Giant || n++%4!=0) continue;
                mesh.Beam(1,p.At+Up*(p.Height+3),Up,460,1.6f,20,.13f+n*.077f,Mix(0,NeonInks[n%8],.40f),8);
            }
            foreach(var (at,lean) in Vents)
                for(int k=0;k<5;k++)
                {
                    int i=mesh.Count;
                    float phase=Mathf.Repeat(at.x*.037f+at.z*.053f,1)+k*.2f;
                    foreach(var (x,y) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)})
                        mesh.Add(at,lean,new Vector4(8,x,y,1),new Vector4(Mathf.Repeat(phase,1),0,.17f,0),k%2==0?0xE8B8DC:0xB4DCEC);
                    mesh.Face(i,i+1,i+2,i+3);
                }
            foreach(var p in CyberLayout.Stacks) mesh.Card(5,p+Up*117,7.5f,new Vector4(p.x*.13f,0,0,0),0xFF8A3A);
            return mesh;
        }
    }
}
