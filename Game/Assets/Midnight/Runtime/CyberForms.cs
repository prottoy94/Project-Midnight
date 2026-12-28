using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // The body of one tower in the Cyberpunk District. No tower there is a plain box: a body is made of
        // rings of corners, one above the other, with walls between them. It never leaves its plot.
        // It also knows where its front wall stands, so that signs and pipes can be fixed to any shape.
        sealed class CyberForm
        {
            sealed class Loft { public Vector3[][] Rings;public float Low,Top; }
            static readonly float[] Bays={2.6f,2.6f,3.0f,2.4f,3.4f,2.8f,3.0f,3.4f};
            const int Steel=0x232D39,Dark=0x1C242E;

            readonly CyberBuilder b;
            readonly CyberStyle style;
            readonly float w,d,hw,hd,least;
            readonly bool rich;             // near a road or very tall: finer walls and more light
            readonly int ink,second;
            readonly List<Loft> lofts=new List<Loft>();
            Dice dice;
            public Vector3[] Roof { get; private set; }
            // A flat front that can carry a picture lies between these heights.
            public float FlatFrom { get; private set; }
            public float FlatTo { get; private set; }

            public CyberForm(CyberBuilder b,CyberStyle style,float w,float d,bool rich,int seed,int ink,int second)
            {
                this.b=b;this.style=style;this.w=w;this.d=d;this.rich=rich;this.ink=ink;this.second=second;
                hw=w*.5f;hd=d*.5f;least=Mathf.Min(hw,hd);
                dice=new Dice(seed*23+5);
            }

            // ---- Corners. The first wall of every outline looks at the road.
            static Vector3 Square(int s,float x,float z,float y)=>new Vector3(s==1 || s==2?x:-x,y,s<2?z:-z);
            static Vector3 Cut(int s,float x,float z,float c,float y)
            {
                switch(s&7)
                {
                    case 0:return new Vector3(-x+c,y,z);
                    case 1:return new Vector3(x-c,y,z);
                    case 2:return new Vector3(x,y,z-c);
                    case 3:return new Vector3(x,y,-z+c);
                    case 4:return new Vector3(x-c,y,-z);
                    case 5:return new Vector3(-x+c,y,-z);
                    case 6:return new Vector3(-x,y,-z+c);
                    default:return new Vector3(-x,y,z-c);
                }
            }
            static Vector3 Disc(int s,int sides,float x,float z,float y)
            {
                float g=(s-.5f)/sides*Mathf.PI*2;
                return new Vector3(Mathf.Sin(g)*x,y,Mathf.Cos(g)*z);
            }
            static Vector3 Spin(Vector3 p,float degrees)
            {
                float g=degrees*Mathf.Deg2Rad,c=Mathf.Cos(g),s=Mathf.Sin(g);
                return new Vector3(p.x*c+p.z*s,p.y,p.z*c-p.x*s);
            }
            Vector3 P(Vector3 p)=>b.P(p.x,p.y,p.z);
            float Floor(float y)=>CyberBuilder.Whole(style,y);
            int Cuts(float high,float step,int min,int max)=>Mathf.Clamp(Mathf.CeilToInt(high/(rich?step:step*2.2f)),rich?min:Mathf.Max(2,min/2),max);

            // ---- Walls between rings. A round body has one endless wall, the others have a wall for each side.
            Vector3[][] Body(int sides,int cuts,CyberStyle look,int id,System.Func<int,float,Vector3> corner,bool round=false,bool roof=true,bool floor=false,int lit=-1)
            {
                var rings=new Vector3[cuts+1][];
                float high=0;
                for(int k=0;k<=cuts;k++)
                {
                    var ring=rings[k]=new Vector3[sides];
                    float x=.01f,z=.01f;
                    for(int s=0;s<sides;s++)
                    {
                        ring[s]=corner(s,k/(float)cuts);
                        x=Mathf.Max(x,Mathf.Abs(ring[s].x));z=Mathf.Max(z,Mathf.Abs(ring[s].z));
                        high=Mathf.Max(high,ring[s].y);
                    }
                    float fit=Mathf.Min(1,hw/x,hd/z);
                    if(fit<1) for(int s=0;s<sides;s++) ring[s]=new Vector3(ring[s].x*fit,ring[s].y,ring[s].z*fit);
                }
                float total=0;
                var wide=new float[sides];
                for(int s=0;s<sides;s++)
                {
                    foreach(var ring in rings)
                    {
                        var way=ring[(s+1)%sides]-ring[s];way.y=0;
                        wide[s]=Mathf.Max(wide[s],way.magnitude);
                    }
                    total+=wide[s];
                }
                for(int s=0;s<sides;s++)
                {
                    int next=(s+1)%sides,kind=(int)(s==lit?CyberStyle.Media:look);
                    float size=CyberBuilder.Storey((CyberStyle)kind);
                    int floors=Mathf.Clamp(Mathf.RoundToInt(high/size),1,126);
                    int bays=Mathf.Clamp(Mathf.RoundToInt((round?total:wide[s])/Bays[kind]),1,60);
                    float u0=64*bays+1+(round?bays*s/(float)sides:0),u1=64*bays+1+(round?bays*(s+1)/(float)sides:bays);
                    float V(float y)=>128*floors+1+y/size;
                    for(int k=0;k<cuts;k++)
                    {
                        Vector3 p=rings[k][s],o=rings[k+1][s],r=rings[k+1][next],q=rings[k][next];
                        b.shell.Quad(P(p),P(o),P(r),P(q));
                        b.shell.Grid(b.Skin,kind*16+(round?id&15:(id+s)&15),new Vector2(u0,V(p.y)),new Vector2(u0,V(o.y)),new Vector2(u1,V(r.y)),new Vector2(u1,V(q.y)));
                    }
                }
                if(roof) Cap(rings[cuts],true,look);
                if(floor) Cap(rings[0],false,look);
                float bottom=float.MaxValue,top=0;
                foreach(var p in rings[0]) bottom=Mathf.Min(bottom,p.y);
                foreach(var p in rings[cuts]) top=Mathf.Max(top,p.y);
                lofts.Add(new Loft{Rings=rings,Low=bottom,Top=top});
                if(roof && (Roof==null || top>=Roof[0].y-.01f)) Roof=rings[cuts];
                return rings;
            }
            void Cap(Vector3[] ring,bool up,CyberStyle look)
            {
                int n=ring.Length;
                var a=P(ring[n-1]);
                for(int s=0;s+1<n-1;s+=2)
                {
                    Vector3 p=P(ring[s]),q=P(ring[s+1]),r=P(ring[Mathf.Min(s+2,n-1)]);
                    if(Vector3.Cross(p-a,q-a).y>0==up) b.shell.Quad(a,p,q,r); else b.shell.Quad(a,r,q,p);
                    if(up) b.shell.Grid(b.Skin,(int)look*16,65,66,129,130,130); else b.shell.Coat(Dark,CyberBuilder.Girders);
                }
            }
            // Light along a ring, and light or steel along one edge from the bottom to the top.
            void Line(Vector3[] ring,int rgb,float wide,float tall=0,int code=CyberBuilder.Tube)
            {
                for(int s=0;s<ring.Length;s++) CyberBuilder.Bar(b.shell,P(ring[s]),P(ring[(s+1)%ring.Length]),wide,rgb,code,tall);
            }
            void Edge(Vector3[][] rings,int s,int low,int top,float wide,int code=CyberBuilder.Tube)
            {
                for(int k=0;k+1<rings.Length;k++)
                    CyberBuilder.Bar(b.shell,P(rings[k][s]),P(rings[k+1][s]),wide,code==CyberBuilder.Tube?Mix(low,top,(k+.5f)/(rings.Length-1)):low,code);
            }
            // A round line of light with a dark carrier.
            void Halo(Vector3 at,float x,float z,float tilt,int rgb,float wide,int cuts)
            {
                Vector3 On(int k) { float g=k*Mathf.PI*2/cuts;float s=Mathf.Sin(g);return at+new Vector3(Mathf.Cos(g)*x,s*tilt,s*z); }
                for(int k=0;k<cuts;k++)
                {
                    CyberBuilder.Bar(b.shell,P(On(k)),P(On(k+1)),wide*2.1f,Steel,CyberBuilder.Panel,wide*1.1f);
                    CyberBuilder.Bar(b.shell,P(On(k)-Up*wide*.62f),P(On(k+1)-Up*wide*.62f),wide*1.5f,rgb,CyberBuilder.Tube,wide*.3f);
                    CyberBuilder.Bar(b.shell,P(On(k)+Up*wide*.62f),P(On(k+1)+Up*wide*.62f),wide*1.1f,rgb,CyberBuilder.Tube,wide*.3f);
                }
            }
            // Says that a flat wall stands here although several pieces make it.
            void Claim(float low,float top,float x,float z)=>
                lofts.Add(new Loft{Rings=new[]{new[]{Square(0,x,z,low),Square(1,x,z,low),Square(2,x,z,low),Square(3,x,z,low)},
                    new[]{Square(0,x,z,top),Square(1,x,z,top),Square(2,x,z,top),Square(3,x,z,top)}},Low=low,Top=top});

            // Where the wall on the road side stands at this place.
            public bool Front(float x,float y,out float z)
            {
                z=float.MinValue;
                foreach(var loft in lofts)
                {
                    if(y<loft.Low || y>loft.Top) continue;
                    var rings=loft.Rings;
                    for(int k=0;k+1<rings.Length;k++)
                    {
                        Vector3[] a=rings[k],c=rings[k+1];
                        for(int s=0;s<a.Length;s++)
                        {
                            int n=(s+1)%a.Length;
                            if(y<Mathf.Min(a[s].y,a[n].y) || y>Mathf.Max(c[s].y,c[n].y)) continue;
                            var p=Vector3.Lerp(a[s],c[s],Mathf.InverseLerp(a[s].y,c[s].y,y));
                            var q=Vector3.Lerp(a[n],c[n],Mathf.InverseLerp(a[n].y,c[n].y,y));
                            if(x<Mathf.Min(p.x,q.x) || x>Mathf.Max(p.x,q.x)) continue;
                            z=Mathf.Max(z,Mathf.Abs(q.x-p.x)<.01f?Mathf.Max(p.z,q.z):Mathf.Lerp(p.z,q.z,(x-p.x)/(q.x-p.x)));
                        }
                    }
                }
                return z>float.MinValue;
            }

            // ---- The lower part beside a road. Its front is the building line.
            public void Base(float top)
            {
                switch(style)
                {
                    case CyberStyle.Hive:Modules(0,top);return;
                    case CyberStyle.Glass:case CyberStyle.Cells:
                    {
                        // Pleats like a folded sheet of paper.
                        int folds=Mathf.Clamp(Mathf.RoundToInt(w/5.4f),3,6),sides=folds*2+4;
                        Body(sides,1,style,0,(s,t)=>
                        {
                            float y=t*top;
                            if(s<=folds*2) return new Vector3(-hw+w*s/(folds*2f),y,hd-(s%2==0?1.9f:0));
                            return s==folds*2+1?new Vector3(hw,y,0):s==folds*2+2?new Vector3(hw,y,-hd):new Vector3(-hw,y,-hd);
                        });
                        break;
                    }
                    case CyberStyle.Media:
                        // A curved wall of light that runs round both corners.
                        Body(12,1,style,0,(s,t)=>
                        {
                            if(s>=10) return new Vector3(s==10?hw:-hw,t*top,-hd);
                            float u=s/9f*2-1;
                            return new Vector3(Mathf.Sign(u)*(1-Mathf.Pow(1-Mathf.Abs(u),1.35f))*hw,t*top,hd-Mathf.Pow(Mathf.Abs(u),3.2f)*Mathf.Min(6,d*.3f));
                        },true);
                        break;
                    case CyberStyle.Corporate:case CyberStyle.Armour:
                    {
                        // The foot steps back and the wall leans out over the pavement.
                        float knee=Mathf.Min(top*.5f,16),c=Mathf.Min(3.4f,w*.14f);
                        var rings=Body(8,2,style,0,(s,t)=>
                        {
                            float back=t<.25f?2.6f:0;
                            return Cut(s,hw-back*.4f,hd-back*.5f,c,t<.25f?0:t<.75f?knee:top)-new Vector3(0,0,back*.5f);
                        });
                        Line(rings[1],ink,.22f,.16f);
                        break;
                    }
                    case CyberStyle.Circuit:
                    {
                        // Cooling plates, close together, with a lit gap now and then.
                        Body(4,1,style,0,(s,t)=>Square(s,hw,hd,t*top)-new Vector3(0,0,s<2?1.5f:0));
                        Claim(5,top,hw*.98f,hd);
                        for(float y=6.6f;y<top-1;y+=2.4f)
                        {
                            b.Box(Steel,CyberBuilder.Panel,0,y,hd-.8f,w*.98f,.26f,1.6f);
                            if(dice.Chance(.30f)) b.Box(dice.Chance(.7f)?ink:second,CyberBuilder.Tube,0,y-.2f,hd-.06f,w*.96f,.10f,.08f);
                        }
                        break;
                    }
                    default:
                        Body(4,1,style,0,(s,t)=>Square(s,hw,hd,t*top));
                        break;
                }
            }
            // Legs and halls that carry something else.
            public void Plain(float top)
            {
                Body(4,1,style,0,(s,t)=>Square(s,hw,hd,t*top));
                FlatFrom=0;FlatTo=top;
            }
            // A dark, narrow floor between two parts, with light in the joint.
            float Joint(float y)
            {
                Body(8,1,CyberStyle.Armour,3,(s,t)=>Cut(s,hw*.84f,hd*.84f,least*.2f,y+t*1.5f),false,false);
                Line(new[]{Square(0,hw*.86f,hd*.86f,y+.3f),Square(1,hw*.86f,hd*.86f,y+.3f),Square(2,hw*.86f,hd*.86f,y+.3f),Square(3,hw*.86f,hd*.86f,y+.3f)},second,.3f,.2f);
                return y+1.5f;
            }

            // ---- The forms. Each one fills the plot between two heights.
            void Twist(float y0,float h)
            {
                float r=least*1.14f,turn=dice.Between(75,135)*(dice.Chance(.5f)?1:-1),slim=dice.Between(.60f,.82f);
                var rings=Body(8,Cuts(h-y0,6.5f,7,24),style,0,(s,t)=>
                {
                    float k=r*Mathf.Lerp(1,slim,t);
                    return Spin(Cut(s,k,k,k*.36f,Mathf.Lerp(y0,h,t)),turn*t);
                });
                for(int s=0;s<8;s+=rich?2:4) Edge(rings,s,ink,second,rich?.55f:.8f);
                Line(rings[rings.Length-1],second,.5f);
            }
            void Flare(float y0,float h)
            {
                // Slim below, wide above: the upper floors lean out over the street.
                float a=Mathf.Lerp(y0,h,dice.Between(.36f,.54f)),c=a+Mathf.Min(16,(h-a)*.42f),k=dice.Between(.60f,.74f),cut=least*.24f;
                var rings=Body(8,3,style,0,(s,t)=>
                {
                    int i=Mathf.RoundToInt(t*3);
                    float q=i<2?k:1;
                    return Cut(s,hw*q,hd*q,cut*q,i==0?y0:i==1?a:i==2?c:h);
                });
                Line(rings[1],ink,.45f);Line(rings[2],ink,.6f,.4f);Line(rings[3],second,.4f);
                FlatFrom=c+1;FlatTo=h-2;
            }
            void Blade(float y0,float h)
            {
                // A tall wedge with a roof cut at an angle, like the edge of a chisel.
                float cut=Mathf.Min((h-y0)*.42f,w*dice.Between(.8f,1.5f)),slim=dice.Between(.56f,.86f);
                int way=dice.Chance(.5f)?1:-1;
                var rings=Body(8,Cuts(h-y0,30,2,6),style,0,(s,t)=>
                {
                    float x=hw*Mathf.Lerp(1,slim,t);
                    var p=Cut(s,x,hd,least*.30f,0);
                    return new Vector3(p.x,Mathf.Lerp(y0,h-cut*(.5f-.5f*way*p.x/x),t),p.z);
                });
                var top=rings[rings.Length-1];
                Line(top,ink,.7f,.5f);
                Edge(rings,way>0?1:0,ink,ink,.5f);
                if(rich) Edge(rings,way>0?4:5,ink,ink,.5f);
                FlatFrom=y0+2;FlatTo=h-cut-2;
            }
            void Waist(float y0,float h)
            {
                int sides=rich?18:12;
                float pinch=dice.Between(.30f,.46f),at=dice.Between(.54f,.70f);
                float R(float t)=>1-pinch*Mathf.Exp(-Mathf.Pow((t-at)/.30f,2));
                var rings=Body(sides,Cuts(h-y0,9,8,16),style,dice.Pick(16),(s,t)=>Disc(s,sides,hw*R(t),hd*R(t),Mathf.Lerp(y0,h,t)),true);
                int neck=Mathf.RoundToInt(at*(rings.Length-1));
                if(rich) for(int s=0;s<sides;s+=3) Edge(rings,s,Steel,Steel,.9f,CyberBuilder.Panel);
                Line(rings[neck],ink,.9f,.6f);Line(rings[rings.Length-1],second,.6f);
                if(rich) Halo(new Vector3(0,Mathf.Lerp(y0,h,at),0),hw*.94f,hd*.94f,3,ink,1.1f,28);
            }
            void Split(float y0,float h)
            {
                // Two halves bend away from a line of light.
                float low=Mathf.Lerp(y0,h,dice.Between(.80f,.92f)),open=dice.Between(.16f,.26f);
                int way=dice.Chance(.5f)?1:-1,cuts=Cuts(h-y0,10,6,14);
                float Gap(float t)=>w*(.035f+open*Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t*.92f+.04f)*Mathf.PI),1.4f)*.62f);
                for(int half=-1;half<=1;half+=2)
                {
                    float top=half==way?h:low;
                    var rings=Body(4,cuts,style,half<0?0:4,(s,t)=>
                    {
                        float inner=Gap(t),y=Mathf.Lerp(y0,top,t),drop=w*.42f*t*t*t;
                        float a=half<0?-hw:inner,c=half<0?-inner:hw;
                        bool right=s==1 || s==2;
                        bool inside=right==(half<0);
                        return new Vector3(right?c:a,y-(inside?drop:0),s<2?hd:-hd);
                    },false,true,false,half<0?1:3);
                    int edge=half<0?1:0;
                    Edge(rings,edge,ink,second,.45f);
                    if(rich) Edge(rings,half<0?2:3,ink,second,.45f);
                    Line(rings[cuts],second,.4f);
                }
                float core=low-(y0+3);
                b.Box(ink,CyberBuilder.Tube,0,y0+3+core*.45f,0,.8f,core*.9f,hd*1.1f);
                for(float y=y0+13;y<low-16;y+=rich?13:26)
                {
                    b.Box(Steel,CyberBuilder.Panel,0,y,0,Gap((y-y0)/(low-y0))*2+1.2f,1.1f,hd*1.3f);
                    b.Box(second,CyberBuilder.Tube,0,y-.6f,hd*.65f,Gap((y-y0)/(low-y0))*2,.14f,.12f);
                }
            }
            void Afloat(float y0,float h)
            {
                // The upper part hangs in the air above the lower one. A shaft of light holds it.
                float gap=Mathf.Clamp((h-y0)*.11f,6,17),a=Floor(Mathf.Lerp(y0,h,dice.Between(.30f,.46f))),c=a+gap,keel=c+Mathf.Clamp((h-c)*.24f,5,20),cut=least*.30f;
                var foot=Body(8,2,style,0,(s,t)=>Cut(s,hw*(t<.9f?.94f:.62f),hd*(t<.9f?.94f:.62f),cut*(t<.9f?1:.6f),t<.25f?y0:t<.75f?a-(a-y0)*.22f:a));
                Line(foot[2],ink,.6f,.4f);
                var rings=Body(8,3,style,8,(s,t)=>
                {
                    int i=Mathf.RoundToInt(t*3);
                    float k=i==0?.26f:i==3?.88f:1;
                    return Cut(s,hw*k,hd*k,cut*k,i==0?c:i==1?keel:i==2?keel+(h-keel)*.55f:h);
                },false,true,true);
                Line(rings[0],ink,.8f,.5f);Line(rings[1],ink,.7f,.45f);Line(rings[3],second,.4f);
                if(rich) for(int s=0;s<8;s+=2) CyberBuilder.Bar(b.shell,P(rings[0][s]),P(rings[1][s]),.4f,ink,CyberBuilder.Tube);
                b.shell.Limb(b.P(0,a,0),b.P(0,c+.4f,0),least*.13f,least*.13f,10,ink,CyberBuilder.Tube,0);
                int count=rich?3:1;
                for(int k=0;k<count;k++)
                {
                    float t=(k+.7f)/(count+.4f);
                    Halo(new Vector3(0,Mathf.Lerp(a,c,t),0),least*(.42f+.16f*Mathf.Abs(t-.5f)),least*(.42f+.16f*Mathf.Abs(t-.5f)),0,k%2==0?ink:second,rich?.55f:.8f,rich?20:12);
                }
                FlatFrom=keel+1;FlatTo=keel+(h-keel)*.55f;
            }
            Vector3 Around(float u,float x,float z,float y)
            {
                // Walks round the plot, from the left front corner to the right.
                u=Mathf.Repeat(u,1)*4;
                int side=(int)u;float f=u-side;
                return Vector3.Lerp(Square(side,x,z,y),Square((side+1)%4,x,z,y),f);
            }
            void Exo(float y0,float h)
            {
                // The skeleton stands outside and carries a slim body inside.
                var rings=Body(8,Cuts(h-y0,40,2,5),style,0,(s,t)=>Cut(s,hw*Mathf.Lerp(.86f,.62f,t),hd*Mathf.Lerp(.86f,.62f,t),least*.26f,Mathf.Lerp(y0,h,t)));
                Line(rings[rings.Length-1],second,.5f);
                const int points=8;
                int rows=Mathf.Clamp(Mathf.RoundToInt((h-y0)/(least*1.05f)),3,rich?14:7);
                float beam=Mathf.Clamp(least*.085f,.7f,2);
                Vector3 Node(int row,int i)
                {
                    float t=row/(float)rows,k=Mathf.Lerp(1,.76f,t)-.03f;
                    return Around((i+(row%2==0?0:.5f))/points,hw*k,hd*k,Mathf.Lerp(y0,h-2,t));
                }
                for(int row=0;row<rows;row++)
                    for(int i=0;i<points;i++)
                    {
                        int turn=row%2==0?-1:1;
                        CyberBuilder.Bar(b.shell,P(Node(row,i)),P(Node(row+1,i)),beam,0x33404E,CyberBuilder.Panel);
                        CyberBuilder.Bar(b.shell,P(Node(row,i)),P(Node(row+1,i+turn)),beam,0x33404E,CyberBuilder.Panel);
                        if(rich && (i+row)%2==0) CyberBuilder.Block(b.shell,row%3==0?second:ink,CyberBuilder.Tube,P(Node(row,i)),b.Face,beam*1.25f,beam*.42f,beam*1.25f);
                        if((i+row*3)%8==0)
                        {
                            Vector3 p=Node(row,i),q=Node(row+1,i),away=new Vector3(p.x,0,p.z).normalized*beam*.56f;
                            CyberBuilder.Bar(b.shell,P(p+away),P(q+away),beam*.26f,ink,CyberBuilder.Tube);
                        }
                    }
            }
            void Modules(float y0,float h)
            {
                // Homes are crates that somebody pushed into a rack, some further than others.
                const float inset=2.1f,cell=5.2f;
                float storey=CyberBuilder.Storey(style),low=Mathf.Ceil((y0+.01f)/storey)*storey;
                Body(4,1,style,0,(s,t)=>Square(s,hw-inset,hd-inset,Mathf.Lerp(y0,h,t)));
                int skin=b.Skin;
                float high=storey*(rich?2:3);
                int rows=Mathf.Max(1,Mathf.FloorToInt((h-low)/high));
                float keep=rich?.80f:Mathf.Clamp(26f/(rows*6),.16f,.6f);
                if(rows>9) keep*=9f/rows+.12f;
                for(int side=0;side<4;side++)
                {
                    bool across=side%2==0;
                    float span=across?w:d,sign=side<2?1:-1;
                    int columns=Mathf.Max(1,Mathf.FloorToInt((span-.4f)/(cell+.12f)));
                    float pitch=span/columns;
                    for(int row=0;row<rows;row++)
                        for(int c=0;c<columns;c++)
                        {
                            // The rack is empty here and there, and it thins out towards the roof.
                            float t=row/(float)rows;
                            if(!dice.Chance((side==2?.4f:1)*keep*Mathf.Lerp(1.08f,.62f,t))) { dice.Next();dice.Next();dice.Next();continue; }
                            float push=dice.Between(.15f,1)*inset,at=(c+.5f)*pitch-span*.5f,y=low+row*high+(dice.Chance(.3f)?storey*.5f:0);
                            float x0=pitch-dice.Between(.12f,.7f),deep=.6f+push,limit=(across?hd:hw)-inset;
                            float mid=sign*(limit+(push-.6f)*.5f);
                            if(y+high>h) y=h-high;
                            b.Skin=Skin(dice.Chance(.7f)?skin:Crates[dice.Pick(Crates.Length)],0);
                            Crate(across?at:mid,across?mid:at,across?x0:deep,across?deep:x0,y+.14f,y+high-.14f,side);
                        }
                }
                b.Skin=skin;
                Claim(y0,h,hw*.98f,hd-.5f);
            }
            static readonly int[] Crates={0x5E3626,0x2C4C50,0x56504A,0x43364C,0x5C4C2C,0x30405A};
            void Crate(float x,float z,float wide,float deep,float low,float top,int id)
            {
                b.Shaft(x,z,wide,deep,low,top,style,id);
                var ring=new Vector3[4];
                for(int s=0;s<4;s++) ring[s]=Square(s,wide*.5f,deep*.5f,low)+new Vector3(x,0,z);
                Cap(ring,false,style);
            }
            void Stack(float y0,float h)
            {
                // Slabs that somebody turned, one after the other.
                int count=Mathf.Clamp(Mathf.RoundToInt((h-y0)/dice.Between(14,26)),2,rich?8:5);
                float y=y0,turn=dice.Between(-10,10),cut=least*dice.Between(.12f,.34f);
                for(int k=0;k<count;k++)
                {
                    float top=k==count-1?h:Mathf.Lerp(y0,h,(k+1f)/count)-1.4f,size=dice.Between(.86f,1.1f)*Mathf.Lerp(1,.74f,k/(float)count),g=turn,bottom=y;
                    var rings=Body(8,1,style,(k%2)*8,(s,t)=>Spin(Cut(s,hw*size,hd*size,cut,Mathf.Lerp(bottom,top,t)),g),false,true,k>0);
                    if(k>0) Line(rings[0],k%2==0?ink:second,.4f,.3f);
                    if(k<count-1)
                    {
                        Body(6,1,CyberStyle.Armour,2,(s,t)=>Disc(s,6,least*.55f,least*.55f,top+t*1.4f),false,false);
                        y=top+1.4f;
                    }
                    turn+=dice.Between(9,30)*(dice.Chance(.8f)?1:-1);
                }
            }
            void Eye(float y0,float h)
            {
                // A tall slab with an oval opening. The sky shows through it.
                float half=Mathf.Min((h-y0)*.24f,w*.82f),mid=Mathf.Lerp(y0,h,.60f),open=hw*.62f;
                float a=mid-half,c=mid+half;
                Body(4,1,style,0,(s,t)=>Square(s,hw,hd,Mathf.Lerp(y0,a,t)),false,false);
                for(int side=-1;side<=1;side+=2)
                    Body(4,rich?16:8,style,side<0?4:8,(s,t)=>
                    {
                        float u=-Mathf.Cos(t*Mathf.PI),inner=open*Mathf.Sin(t*Mathf.PI);
                        bool right=s==1 || s==2;
                        return new Vector3(side<0?right?-inner:-hw:right?hw:inner,mid+u*half,s<2?hd:-hd);
                    },false,false,false,side<0?1:3);
                var rings=Body(4,1,style,12,(s,t)=>new Vector3((s==1 || s==2?1:-1)*hw*Mathf.Lerp(1,.86f,t),Mathf.Lerp(c,h,t),(s<2?1:-1)*hd*Mathf.Lerp(1,.86f,t)));
                Line(rings[1],second,.5f);
                int cuts=rich?36:18;
                for(int face=-1;face<=1;face+=2)
                    for(int k=0;k<cuts;k++)
                    {
                        Vector3 On(int i) { float g=i*Mathf.PI*2/cuts;return new Vector3(Mathf.Sin(g)*open,mid-Mathf.Cos(g)*half,face*(hd-.1f)); }
                        CyberBuilder.Bar(b.shell,P(On(k)),P(On(k+1)),rich?1.1f:1.5f,ink,CyberBuilder.Tube);
                    }
                // A slim needle of light crosses the opening.
                b.Box(second,CyberBuilder.Tube,0,mid,0,.6f,half*1.7f,.6f);
                Halo(new Vector3(0,mid,0),open*.62f,Mathf.Min(open*.62f,hd*.9f),0,second,rich?.8f:1.2f,rich?24:12);
                FlatFrom=y0+2;FlatTo=a-2;
            }
            void Pyramid(float y0,float h)
            {
                float slim=dice.Between(.24f,.40f),bend=dice.Between(.62f,.86f);
                var rings=Body(8,Cuts(h-y0,16,5,10),style,0,(s,t)=>
                {
                    float k=Mathf.Lerp(1,slim,Mathf.Pow(t,bend));
                    return Cut(s,hw*k,hd*k,least*.22f*k,Mathf.Lerp(y0,h,t));
                });
                for(int s=0;s<8;s+=rich?1:4) Edge(rings,s,s%2==0?ink:Steel,s%2==0?second:Steel,s%2==0?.6f:1.1f,s%2==0?CyberBuilder.Tube:CyberBuilder.Panel);
                if(rich) for(int k=2;k<rings.Length-1;k+=2) Line(rings[k],ink,.5f,.3f);
                Line(rings[rings.Length-1],second,.6f);
            }
            void Sail(float y0,float h)
            {
                // One edge stands straight, the other one sweeps in like the edge of a sail.
                int way=dice.Chance(.5f)?1:-1;
                float bend=dice.Between(1.8f,2.9f),end=dice.Between(.80f,.94f);
                var rings=Body(6,Cuts(h-y0,8,8,20),style,0,(s,t)=>
                {
                    float sweep=w*end*Mathf.Pow(t,bend),a=way>0?-hw+sweep:-hw,c=way>0?hw:hw-sweep,y=Mathf.Lerp(y0,h,t),z=hd*Mathf.Lerp(1,.72f,t);
                    // The front is curved: three walls make it round.
                    switch(s)
                    {
                        case 0:return new Vector3(a,y,z*.45f);
                        case 1:return new Vector3(Mathf.Lerp(a,c,.32f),y,z);
                        case 2:return new Vector3(Mathf.Lerp(a,c,.68f),y,z);
                        case 3:return new Vector3(c,y,z*.45f);
                        case 4:return new Vector3(c,y,-z);
                        default:return new Vector3(a,y,-z);
                    }
                });
                Edge(rings,way>0?0:3,ink,second,rich?.8f:1.1f);
                Edge(rings,way>0?5:4,ink,second,rich?.5f:.8f);
                CyberBuilder.Bar(b.shell,b.P(way*(hw-1.2f),h-1,0),b.P(way*(hw-1.2f),h+Mathf.Min(26,(h-y0)*.18f),0),.7f,second,CyberBuilder.Tube);
            }
            void Bullet(float y0,float h)
            {
                int sides=rich?18:12;
                float at=dice.Between(.42f,.58f);
                float R(float t)=>t<at?Mathf.Lerp(.86f,1,Mathf.Sin(t/at*Mathf.PI*.5f)):Mathf.Sqrt(Mathf.Max(.012f,1-Mathf.Pow((t-at)/(1-at),2.2f)));
                float T(float t)=>1-Mathf.Pow(1-t,1.35f);
                var rings=Body(sides,Cuts(h-y0,8,9,18),style,dice.Pick(16),(s,t)=>Disc(s,sides,hw*R(T(t)),hd*R(T(t)),Mathf.Lerp(y0,h,T(t))),true);
                // A line of light winds up to the tip.
                int cuts=rings.Length-1,way=dice.Chance(.5f)?1:-1;
                for(int line=0;line<(rich?3:1);line++)
                    for(int k=0;k<cuts;k++)
                    {
                        int s=((line*sides/3+way*k)%sides+sides)%sides,n=((line*sides/3+way*(k+1))%sides+sides)%sides;
                        CyberBuilder.Bar(b.shell,P(rings[k][s]),P(rings[k+1][n]),rich?.55f:.8f,Mix(ink,second,k/(float)cuts),CyberBuilder.Tube);
                    }
                CyberBuilder.Bar(b.shell,b.P(0,h-1,0),b.P(0,h+least*.8f,0),.6f,Steel,CyberBuilder.Panel);
            }
            void Pipes(float y0,float h)
            {
                // A bundle of six-sided shafts, like crystals or the pipes of an organ.
                float r=least*.40f;
                var spots=new List<Vector2>();
                spots.Add(new Vector2(dice.Between(-.1f,.1f)*w,dice.Between(-.1f,.1f)*d));
                for(int k=0;k<6;k++)
                {
                    float g=(k+dice.Between(-.2f,.2f))*Mathf.PI/3;
                    spots.Add(new Vector2(Mathf.Sin(g)*(hw-r),Mathf.Cos(g)*(hd-r)));
                }
                int tallest=dice.Pick(spots.Count);
                for(int k=0;k<spots.Count;k++)
                {
                    if(!rich && k%2==1 && k!=tallest) continue;
                    var at=spots[k];
                    float top=k==tallest?h:Mathf.Lerp(y0,h,dice.Between(.44f,.92f)),slope=r*dice.Between(.2f,1.1f),size=r*dice.Between(.92f,1.16f),turn=dice.Between(0,60);
                    var rings=Body(6,1,style,k*2,(s,t)=>
                    {
                        var p=Spin(Disc(s,6,size,size,0),turn);
                        return new Vector3(p.x+at.x,t<.5f?y0:top-slope*(.5f-.5f*p.x/size),p.z+at.y);
                    });
                    Line(rings[1],k%2==0?ink:second,.36f,.26f);
                    if(k==tallest && rich) for(int s=0;s<6;s+=3) Edge(rings,s,ink,ink,.4f);
                }
            }

            enum Shape { Twist,Flare,Blade,Waist,Split,Afloat,Exo,Modules,Stack,Eye,Pyramid,Sail,Bullet,Pipes }
            static readonly Shape[][] Choice={
                new[]{Shape.Modules,Shape.Modules,Shape.Modules,Shape.Stack,Shape.Flare,Shape.Pipes},
                new[]{Shape.Blade,Shape.Pyramid,Shape.Split,Shape.Eye,Shape.Flare,Shape.Exo,Shape.Afloat},
                new[]{Shape.Split,Shape.Stack,Shape.Afloat,Shape.Exo,Shape.Blade,Shape.Pipes,Shape.Twist},
                new[]{Shape.Twist,Shape.Sail,Shape.Bullet,Shape.Waist,Shape.Blade,Shape.Sail,Shape.Twist},
                new[]{Shape.Pipes,Shape.Waist,Shape.Modules,Shape.Stack},
                new[]{Shape.Flare,Shape.Stack,Shape.Afloat,Shape.Sail,Shape.Waist,Shape.Twist},
                new[]{Shape.Afloat,Shape.Flare,Shape.Eye,Shape.Split,Shape.Waist,Shape.Blade,Shape.Bullet,Shape.Stack},
                new[]{Shape.Bullet,Shape.Twist,Shape.Waist,Shape.Exo,Shape.Pipes,Shape.Bullet}
            };
            static readonly Shape[] Short={Shape.Stack,Shape.Flare,Shape.Pipes,Shape.Blade,Shape.Waist,Shape.Pyramid};
            static readonly Shape[] Great={Shape.Eye,Shape.Afloat,Shape.Split,Shape.Twist,Shape.Sail,Shape.Exo,Shape.Pyramid,Shape.Waist,Shape.Flare,Shape.Bullet,Shape.Stack};

            // Builds from one height to another. Giants go through all shapes, so no two neighbours are alike.
            public void Rise(float y0,float h,int giant=-1)
            {
                if(y0>0) y0=Joint(y0);
                h=Mathf.Max(h,y0+4);
                var list=Choice[(int)style];
                var shape=giant>=0?Great[giant%Great.Length]:h-y0<26?style==CyberStyle.Hive && dice.Chance(.6f)?Shape.Modules:Short[dice.Pick(Short.Length)]:list[dice.Pick(list.Length)];
                // Openings and gaps need some height.
                if(h-y0<52 && (shape==Shape.Eye || shape==Shape.Afloat)) shape=Shape.Flare;
                if(!rich && shape==Shape.Exo) shape=Shape.Pyramid;
                switch(shape)
                {
                    case Shape.Twist:Twist(y0,h);break;
                    case Shape.Flare:Flare(y0,h);break;
                    case Shape.Blade:Blade(y0,h);break;
                    case Shape.Waist:Waist(y0,h);break;
                    case Shape.Split:Split(y0,h);break;
                    case Shape.Afloat:Afloat(y0,h);break;
                    case Shape.Exo:Exo(y0,h);break;
                    case Shape.Modules:Modules(y0,h);break;
                    case Shape.Stack:Stack(y0,h);break;
                    case Shape.Eye:Eye(y0,h);break;
                    case Shape.Pyramid:Pyramid(y0,h);break;
                    case Shape.Sail:Sail(y0,h);break;
                    case Shape.Bullet:Bullet(y0,h);break;
                    default:Pipes(y0,h);break;
                }
            }

            // ---- What stands on the roof, if the roof is level.
            public void Crown(float h,float mast)
            {
                if(Roof==null) return;
                float low=float.MaxValue,high=0,x0=float.MaxValue,x1=float.MinValue,z0=float.MaxValue,z1=float.MinValue;
                foreach(var p in Roof)
                {
                    low=Mathf.Min(low,p.y);high=Mathf.Max(high,p.y);
                    x0=Mathf.Min(x0,p.x);x1=Mathf.Max(x1,p.x);z0=Mathf.Min(z0,p.z);z1=Mathf.Max(z1,p.z);
                }
                float r=Mathf.Min(x1-x0,z1-z0)*.5f;
                var at=new Vector3((x0+x1)*.5f,high,(z0+z1)*.5f);
                if(high-low>.6f || r<3.2f) return;
                switch(dice.Pick(rich?6:3))
                {
                    case 0:
                        // Blades of different height around the middle.
                        for(int k=0;k<(rich?5:3);k++)
                        {
                            float g=k*2.4f,tall=mast*dice.Between(.35f,.8f);
                            var foot=at+new Vector3(Mathf.Sin(g),0,Mathf.Cos(g))*r*.45f;
                            b.shell.Limb(P(foot),P(foot+Up*tall),r*.11f,.12f,4,0x323E4B,CyberBuilder.Panel,0);
                            if(k%2==0) CyberBuilder.Bar(b.shell,P(foot+Up*tall*.4f),P(foot+Up*tall),.3f,k==0?ink:second,CyberBuilder.Tube);
                        }
                        break;
                    case 1:
                    {
                        // A landing pad on a stem.
                        var pad=at+Up*4;
                        int cuts=rich?12:8;
                        b.shell.Limb(P(at),P(pad),r*.24f,r*.5f,cuts,0x2A3440,CyberBuilder.Panel,0);
                        var ring=new Vector3[cuts];
                        for(int s=0;s<cuts;s++) ring[s]=pad+Disc(s,cuts,r*.74f,r*.74f,0);
                        Cap(ring,true,style);Cap(ring,false,style);
                        Line(ring,ink,.4f,.5f);
                        break;
                    }
                    case 2:
                        // A machine house with ribs.
                        b.shell.Limb(P(at),P(at+Up*r*.42f),r*.66f,r*.40f,8,0x2A3440,CyberBuilder.Panel,0);
                        b.shell.Limb(P(at+Up*r*.42f),P(at+Up*(r*.42f+.5f)),r*.42f,r*.42f,8,second,CyberBuilder.Tube,0);
                        break;
                    case 3:
                        // A ring that floats above the roof.
                        Halo(at+Up*(5+r*.25f),r*.92f,r*.92f,r*dice.Between(-.3f,.3f),ink,.9f,26);
                        for(int k=0;k<4;k++)
                        {
                            float g=(k+.5f)*Mathf.PI*.5f;
                            var way=new Vector3(Mathf.Sin(g),0,Mathf.Cos(g));
                            CyberBuilder.Bar(b.shell,P(at+way*r*.3f),P(at+way*r*.5f+Up*(4+r*.2f)),.4f,Steel,CyberBuilder.Panel);
                        }
                        break;
                    case 4:
                        // Fins rise from the corners and meet above the middle.
                        for(int k=0;k<4;k++)
                        {
                            float g=(k+.5f)*Mathf.PI*.5f,tall=Mathf.Min(mast,r*2.2f);
                            var way=new Vector3(Mathf.Sin(g),0,Mathf.Cos(g));
                            Vector3 On(float t)=>at+way*r*.86f*Mathf.Cos(t*Mathf.PI*.5f)+Up*tall*Mathf.Sin(t*Mathf.PI*.5f);
                            for(int j=0;j<5;j++)
                            {
                                CyberBuilder.Bar(b.shell,P(On(j/5f)),P(On((j+1)/5f)),.8f,0x323E4B,CyberBuilder.Panel);
                                CyberBuilder.Bar(b.shell,P(On(j/5f)+way*.5f),P(On((j+1)/5f)+way*.5f),.26f,ink,CyberBuilder.Tube);
                            }
                        }
                        b.shell.Limb(P(at),P(at+Up*2.4f),r*.3f,r*.2f,8,second,CyberBuilder.Tube,0);
                        break;
                    default:
                        // A lantern: posts, a bright core and a thin plate on top.
                        b.shell.Limb(P(at),P(at+Up*6),r*.34f,r*.34f,8,ink,CyberBuilder.Tube,0);
                        for(int k=0;k<8;k++)
                        {
                            float g=k*Mathf.PI*.25f;
                            var post=at+new Vector3(Mathf.Sin(g),0,Mathf.Cos(g))*r*.6f;
                            CyberBuilder.Bar(b.shell,P(post),P(post+Up*6),.5f,Steel,CyberBuilder.Panel);
                        }
                        b.Box(0x2A3440,CyberBuilder.Panel,at.x,at.y+6.4f,at.z,r*1.4f,.8f,r*1.4f);
                        break;
                }
                if(h>70)
                {
                    CyberBuilder.Bar(b.shell,P(at),P(at+Up*mast),rich?.6f:.5f,0x2A333E,CyberBuilder.Panel);
                    CyberBuilder.Block(b.shell,Alarm,CyberBuilder.Tube,P(at+Up*(mast+.5f)),b.Face,1.1f,1.1f,1.1f);
                }
            }
        }
    }
}
