using System;
using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal enum Coat { Paint,Glass,Gloss,Matte,Metal,White,Lens,Red,Brake,Amber,Reflector,Plate,Rubber,Alloy,Disc,Caliper,
        // Only on the city's own traffic.
        Second,Blinker,Saloon,Sign,Panel }

    // Natural cubic spline through (position, value) pairs in ascending order.
    internal sealed class Curve
    {
        readonly float[] at,value,bend;
        public Curve(params float[] keys)
        {
            int n=keys.Length/2;
            at=new float[n];value=new float[n];bend=new float[n];
            var u=new float[n];
            for(int i=0;i<n;i++) { at[i]=keys[2*i];value[i]=keys[2*i+1]; }
            for(int i=1;i<n-1;i++)
            {
                float s=(at[i]-at[i-1])/(at[i+1]-at[i-1]),p=s*bend[i-1]+2;
                bend[i]=(s-1)/p;
                u[i]=(value[i+1]-value[i])/(at[i+1]-at[i])-(value[i]-value[i-1])/(at[i]-at[i-1]);
                u[i]=(6*u[i]/(at[i+1]-at[i-1])-s*u[i-1])/p;
            }
            bend[n-1]=0;
            for(int i=n-2;i>=0;i--) bend[i]=bend[i]*bend[i+1]+u[i];
            bend[0]=0;
        }
        public float this[float t]
        {
            get
            {
                int n=at.Length;
                if(t<=at[0]) return value[0]+(t-at[0])*Slope(0,0);
                if(t>=at[n-1]) return value[n-1]+(t-at[n-1])*Slope(n-2,1);
                int k=1;
                while(at[k]<t) k++;
                float h=at[k]-at[k-1],a=(at[k]-t)/h,b=1-a;
                return a*value[k-1]+b*value[k]+((a*a*a-a)*bend[k-1]+(b*b*b-b)*bend[k])*h*h/6;
            }
        }
        float Slope(int k,float b)
        {
            float h=at[k+1]-at[k],a=1-b;
            return (value[k+1]-value[k])/h-(3*a*a-1)/6*h*bend[k]+(3*b*b-1)/6*h*bend[k+1];
        }
    }

    // One set of curves describes a complete body. Local +Z points forward, metres.
    internal sealed class CarLines
    {
        public float End,Axle,Track,Spine=.18f;
        public Curve Plan,Line,Sill,Deck,Nose,Tail,Cabin,Roof;
        public float Above=.35f,Below=.10f,Flare=.035f,FlareReach=.2f,Scallop=.02f,ScallopAt=.07f,Crease=.02f;
        public float Crown=.05f,Fender=.03f,BowFront=.24f,BowRear=.16f,Tumble=.32f,RoofCrown=.05f,ScreenBow=.16f;
        public float Shoulder=.07f,FrontEdge=.11f,RearEdge=.09f,Join=.05f,RoofEdge=.10f,RoofMid=-.4f;
        public const float WheelY=-.012f,Arch=.383f;
        // Taller and longer vehicles move these. Race cars keep the defaults.
        public float HubY=WheelY,Opening=Arch,Wide=1.3f,High=1.3f,Core=.72f;

        // Rounds the edge where two surfaces meet. Both curves and slopes stay continuous.
        static float Outer(float a,float b,float k)
        {
            float h=Mathf.Max(k-Mathf.Abs(a-b),0)/k;
            return Mathf.Max(a,b)+h*h*h*k/6;
        }
        static float Inner(float a,float b,float k)=>-Outer(-a,-b,k);
        static float Soft(float t,float r)=>.5f*(t+Mathf.Sqrt(t*t+r*r));
        static float Bell(float t)=>Mathf.Exp(-t*t);
        static float Fade(float a,float b,float t)
        {
            t=Mathf.Clamp01((t-a)/(b-a));
            return t*t*(3-2*t);
        }

        // Negative inside the car, positive outside. The skin is where it reaches zero.
        public float Field(Vector3 p)
        {
            float x=Mathf.Abs(p.x),y=p.y,z=p.z;
            float plan=Plan[z],line=Line[z];
            float ahead=Mathf.Sqrt((z-Axle)*(z-Axle)+(y-HubY)*(y-HubY));
            float behind=Mathf.Sqrt((z+Axle)*(z+Axle)+(y-HubY)*(y-HubY));
            float arch=1-Fade(Opening-.02f,Opening+FlareReach,Mathf.Min(ahead,behind));
            float door=1-Fade(Axle-.62f,Axle-.28f,Mathf.Abs(z));
            float side=x-plan+Above*Soft(y-line,Crease)+Below*Soft(line-y,Crease*1.5f)
                -Flare*arch+Scallop*door*Bell((y-ScallopAt)/.12f);
            float u=x/plan;
            float hood=Fade(.75f,1.1f,Mathf.Abs(z));
            float top=y-Deck[z]+Crown*u*u*u*u-Fender*hood*Bell((u-.80f)/.19f);
            float edge=Mathf.Pow(Mathf.Max(x,.0001f)/.88f,2.7f);
            float f=Outer(side,top,Shoulder);
            f=Outer(f,z-Nose[y]+BowFront*edge,FrontEdge);
            f=Outer(f,-z-Tail[y]+BowRear*edge,RearEdge);
            f=Outer(f,Sill[z]-y,.05f);
            float wrap=ScreenBow*x*x*(float)Math.Tanh((z-RoofMid)/.35f);
            float glass=Outer(x-Cabin[z]+Tumble*(y-.45f),y-Roof[z+wrap]+RoofCrown*x*x/.42f,RoofEdge);
            // The cabin stops inside the body so it never shows past the bumpers.
            glass=Outer(Outer(glass,.28f-y,.05f),Mathf.Abs(z)-End+.13f,.05f);
            return Inner(f,glass,Join);
        }
    }

    // Builds the right half of a car as smooth triangles and mirrors it once finished.
    // Lamps, windows and shut lines are projected onto the skin, so every detail
    // follows the same curves.
    internal sealed class CarShape
    {
        internal sealed class Part
        {
            public readonly List<Vector3> At=new List<Vector3>(),Normal=new List<Vector3>();
            public readonly List<int> Index=new List<int>();
            public Dictionary<int,Color32> Tone; // what a sign shows at a point
            public int Add(Vector3 p,Vector3 n) { At.Add(p);Normal.Add(n);return At.Count-1; }
            public void Face(int a,int b,int c)
            {
                // The rendered side always agrees with the surface direction.
                var n=Vector3.Cross(At[b]-At[a],At[c]-At[a]);
                if(n.sqrMagnitude<1e-14f) return;
                if(Vector3.Dot(n,Normal[a]+Normal[b]+Normal[c])<0) (b,c)=(c,b);
                Index.Add(a);Index.Add(b);Index.Add(c);
            }
        }
        internal enum Side { Right,Front,Rear,Top }
        public readonly Part[] Parts=new Part[Enum.GetValues(typeof(Coat)).Length];
        public readonly CarLines L;
        public CarShape(CarLines lines)
        {
            L=lines;
            for(int i=0;i<Parts.Length;i++) Parts[i]=new Part();
        }
        public Part this[Coat c]=>Parts[(int)c];
        // Coarse bodies need their details a little farther from the skin.
        public float Rise=1;

        public Vector3 Normal(Vector3 p)
        {
            const float e=.004f;
            var n=new Vector3(L.Field(p+new Vector3(e,0,0))-L.Field(p-new Vector3(e,0,0)),
                L.Field(p+new Vector3(0,e,0))-L.Field(p-new Vector3(0,e,0)),
                L.Field(p+new Vector3(0,0,e))-L.Field(p-new Vector3(0,0,e)));
            return n.normalized;
        }
        Vector3 Solve(Vector3 inside,Vector3 outside)
        {
            for(int i=0;i<15;i++)
            {
                var mid=(inside+outside)*.5f;
                if(L.Field(mid)<0) inside=mid; else outside=mid;
            }
            return (inside+outside)*.5f;
        }
        static Vector3 Axis(Side s)=>s==Side.Right?Vector3.right:s==Side.Front?Vector3.forward:
            s==Side.Rear?Vector3.back:Vector3.up;
        // Side views use (z,y), front and rear use (x,y) and the top uses (x,z).
        static Vector3 Lay(Side s,Vector2 q,float depth)=>s==Side.Right?new Vector3(depth,q.y,q.x):
            s==Side.Top?new Vector3(q.x,depth,q.y):new Vector3(q.x,q.y,s==Side.Front?depth:-depth);
        static Vector2 Flat(Side s,Vector3 p)=>s==Side.Right?new Vector2(p.z,p.y):
            s==Side.Top?new Vector2(p.x,p.z):new Vector2(p.x,p.y);
        public Vector3 Hit(Side s,Vector2 q)
        {
            float far=s==Side.Front || s==Side.Rear?L.End+.15f:s==Side.Top?L.High:L.Wide;
            var outer=Lay(s,q,far);
            for(float d=far-.03f;d>-.2f;d-=.03f)
            {
                var p=Lay(s,q,d);
                if(L.Field(p)<0) return Solve(p,outer);
                outer=p;
            }
            return Lay(s,q,0);
        }

        // A skin for the city's own traffic, with fewer faces. A first pass measures the body.
        // The faces then share its length and its bends equally, so their edges run along the
        // corners and reflections stay smooth.
        public void Wrap(int around,int rows,bool fine)
        {
            float cap=L.End-L.Core;
            int J=fine?112:56,C=fine?60:30,M=Mathf.CeilToInt(cap*2/(fine?.09f:.2f)),I=2*C+M;
            Vector2 Row(float i)=>i<C?new Vector2(-cap,(i-C)*Mathf.PI/(2*C)):i>C+M?new Vector2(cap,(i-C-M)*Mathf.PI/(2*C)):
                new Vector2(-cap+2*cap*(i-C)/M,0);
            Vector3 Reach(float i,float a,bool rim,int halves,ref float guess)
            {
                var r=Row(i);
                var dir=new Vector3(rim?0:Mathf.Cos(a)*Mathf.Cos(r.y),Mathf.Sin(a)*Mathf.Cos(r.y),Mathf.Sin(r.y));
                var from=new Vector3(0,L.Spine,r.x);
                float t=Mathf.Max(.12f,guess-.14f);
                if(L.Field(from+dir*t)>=0) t=.12f;
                while(t<L.High+L.Core && L.Field(from+dir*t)<0) t+=.06f;
                float lo=t-.06f,hi=t;
                for(int h=0;h<halves;h++) { float mid=(lo+hi)*.5f;if(L.Field(from+dir*mid)<0) lo=mid; else hi=mid; }
                guess=(lo+hi)*.5f;
                return from+dir*guess;
            }
            const float bend=.55f;
            // Where each column runs on every measured row.
            var column=new float[I+1,around+1];
            var at=new Vector3[I+1,around+1];var turn=new Vector3[I+1,around+1];
            var p=new Vector3[J+1];var n=new Vector3[J+1];var sum=new float[J+1];
            for(int i=0;i<=I;i++)
            {
                float guess=.12f;
                for(int j=0;j<=J;j++)
                {
                    p[j]=Reach(i,(j/(float)J-.5f)*Mathf.PI,j==0 || j==J,9,ref guess);
                    n[j]=Normal(p[j]);
                    // Small even shares keep the columns apart where the ends close to a point.
                    if(j>0) sum[j]=sum[j-1]+.004f+(p[j]-p[j-1]).magnitude+bend*(n[j]-n[j-1]).magnitude;
                }
                for(int k=0,j=0;k<=around;k++)
                {
                    float want=sum[J]*k/around;
                    while(j<J-1 && sum[j+1]<want) j++;
                    float s=k==around?1:Mathf.Clamp01((want-sum[j])/(sum[j+1]-sum[j]));
                    column[i,k]=j+s;
                    at[i,k]=Vector3.Lerp(p[j],p[j+1],s);
                    turn[i,k]=Vector3.Lerp(n[j],n[j+1],s);
                }
            }
            var part=this[Coat.Paint];
            var down=new float[I+1];
            var skin=new int[rows+1,around+1];
            for(int k=0;k<=around;k++)
            {
                for(int i=1;i<=I;i++) down[i]=down[i-1]+.004f+(at[i,k]-at[i-1,k]).magnitude+bend*(turn[i,k]-turn[i-1,k]).magnitude;
                float guess=.12f;
                for(int m=0,i=0;m<=rows;m++)
                {
                    float want=down[I]*m/rows;
                    while(i<I-1 && down[i+1]<want) i++;
                    float s=m==rows?1:Mathf.Clamp01((want-down[i])/(down[i+1]-down[i]));
                    bool rim=k==0 || k==around;
                    var q=Reach(i+s,(Mathf.Lerp(column[i,k],column[i+1,k],s)/J-.5f)*Mathf.PI,rim,14,ref guess);
                    var o=Normal(q);
                    if(rim) { q.x=0;o.x=0;o.Normalize(); }
                    skin[m,k]=part.Add(q,o);
                }
            }
            for(int m=0;m<rows;m++)
                for(int k=0;k<around;k++)
                {
                    int a=skin[m,k],b=skin[m+1,k],c=skin[m+1,k+1],d=skin[m,k+1];
                    // The shorter diagonal follows the curve better.
                    if((part.At[a]-part.At[c]).sqrMagnitude<=(part.At[b]-part.At[d]).sqrMagnitude) { part.Face(a,b,c);part.Face(a,c,d); }
                    else { part.Face(a,b,d);part.Face(b,c,d); }
                }
        }

        public void Skin(int Around=80,int Cap=42,float gap=.042f)
        {
            float cap=L.End-L.Core;
            var row=new List<Vector2>();
            for(int i=Cap;i>0;i--) row.Add(new Vector2(-cap,-i*Mathf.PI/(2*Cap)));
            int steps=Mathf.CeilToInt(cap*2/gap);
            for(int i=0;i<=steps;i++) row.Add(new Vector2(-cap+2*cap*i/steps,0));
            for(int i=1;i<=Cap;i++) row.Add(new Vector2(cap,i*Mathf.PI/(2*Cap)));
            var part=this[Coat.Paint];
            foreach(var r in row)
                for(int j=0;j<=Around;j++)
                {
                    float a=(j/(float)Around-.5f)*Mathf.PI;
                    var dir=new Vector3(Mathf.Cos(a)*Mathf.Cos(r.y),Mathf.Sin(a)*Mathf.Cos(r.y),Mathf.Sin(r.y));
                    if(j==0 || j==Around) dir.x=0;
                    var from=new Vector3(0,L.Spine,r.x);
                    float t=.12f;
                    while(t<L.High+L.Core && L.Field(from+dir*t)<0) t+=.06f;
                    var p=Solve(from+dir*(t-.06f),from+dir*t);
                    var n=Normal(p);
                    if(dir.x==0) { p.x=0;n.x=0;n.Normalize(); }
                    part.Add(p,n);
                }
            int w=Around+1;
            for(int i=0;i<row.Count-1;i++)
                for(int j=0;j<Around;j++)
                {
                    int k=i*w+j;
                    part.Face(k,k+w,k+w+1);
                    part.Face(k,k+w+1,k+1);
                }
        }

        // Removes the skin wherever the test is negative and leaves a clean edge.
        public void Trim(Func<Vector3,float> test)=>Cut((p,n)=>test(p));
        void Cut(Func<Vector3,Vector3,float> test,Coat coat=Coat.Paint)
        {
            var part=this[coat];
            var old=part.Index.ToArray();
            var value=new float[part.At.Count];
            for(int i=0;i<value.Length;i++) value[i]=test(part.At[i],part.Normal[i]);
            var edges=new Dictionary<long,int>();
            int Edge(int a,int b)
            {
                long key=a<b?((long)a<<32)|(uint)b:((long)b<<32)|(uint)a;
                if(edges.TryGetValue(key,out int id)) return id;
                Vector3 p=part.At[a],q=part.At[b],np=part.Normal[a],nq=part.Normal[b];
                float lo=0,hi=1;
                bool first=value[a]<0;
                for(int i=0;i<9;i++)
                {
                    float m=(lo+hi)*.5f;
                    if(test(Vector3.Lerp(p,q,m),Vector3.Lerp(np,nq,m))<0==first) lo=m; else hi=m;
                }
                float t=(lo+hi)*.5f;
                return edges[key]=part.Add(Vector3.Lerp(p,q,t),Vector3.Lerp(np,nq,t).normalized);
            }
            part.Index.Clear();
            var poly=new List<int>();
            for(int i=0;i<old.Length;i+=3)
            {
                poly.Clear();
                for(int j=0;j<3;j++)
                {
                    int a=old[i+j],b=old[i+(j+1)%3];
                    if(value[a]>=0) poly.Add(a);
                    if(value[a]>=0!=value[b]>=0) poly.Add(Edge(a,b));
                }
                for(int j=2;j<poly.Count;j++) part.Face(poly[0],poly[j-1],poly[j]);
            }
        }

        // A panel between two edges, laid onto the skin.
        public void Sheet(Coat coat,Side side,Func<float,Vector2> low,Func<float,Vector2> high,
            int across,int up,float lift=.0025f,float sink=0)
        {
            var part=this[coat];
            int start=part.At.Count;
            for(int i=0;i<=across;i++)
            {
                float u=i/(float)across;
                Vector2 a=low(u),b=high(u);
                for(int j=0;j<=up;j++)
                {
                    var p=Hit(side,Vector2.Lerp(a,b,j/(float)up));
                    var n=Normal(p);
                    part.Add(p+n*(lift*Rise)-Axis(side)*sink,n);
                }
            }
            for(int i=0;i<across;i++)
                for(int j=0;j<up;j++)
                {
                    int k=start+i*(up+1)+j;
                    part.Face(k,k+up+1,k+up+2);
                    part.Face(k,k+up+2,k+1);
                }
        }

        // A narrow band that follows a path, used for shut lines and light signatures.
        public void Band(Coat coat,Side side,float width,float lift,params Vector2[] path)
        {
            var points=new List<Vector2>();
            for(int i=0;i<path.Length-1;i++)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt((path[i+1]-path[i]).magnitude/.045f));
                for(int j=0;j<n;j++) points.Add(Vector2.Lerp(path[i],path[i+1],j/(float)n));
            }
            points.Add(path[path.Length-1]);
            var part=this[coat];
            int start=part.At.Count;
            for(int i=0;i<points.Count;i++)
            {
                Vector2 a=points[Mathf.Max(0,i-1)],b=points[Mathf.Min(points.Count-1,i+1)];
                var t=(b-a).normalized;
                Vector2 back=i>0?(points[i]-points[i-1]).normalized:t;
                float mitre=1/Mathf.Max(.45f,Mathf.Abs(Vector2.Dot(t,back)));
                var r=new Vector2(-t.y,t.x)*(width*.5f*mitre);
                foreach(int s in new[]{-1,1})
                {
                    var p=Hit(side,points[i]+r*s);
                    var n=Normal(p);
                    part.Add(p+n*(lift*Rise),n);
                }
            }
            for(int i=0;i<points.Count-1;i++)
            {
                int k=start+2*i;
                part.Face(k,k+2,k+3);
                part.Face(k,k+3,k+1);
            }
        }

        static float Distance(Vector2[] ring,Vector2 p)
        {
            float best=1e9f;
            bool inside=false;
            for(int i=0,j=ring.Length-1;i<ring.Length;j=i++)
            {
                Vector2 a=ring[i],b=ring[j],e=b-a,w=p-a;
                float t=Mathf.Clamp01(Vector2.Dot(w,e)/Mathf.Max(1e-9f,e.sqrMagnitude));
                best=Mathf.Min(best,(w-e*t).sqrMagnitude);
                if(a.y>p.y!=b.y>p.y && p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x) inside=!inside;
            }
            return Mathf.Sqrt(best)*(inside?-1:1);
        }

        // A real recess for a lamp, grille or duct: an opening, its walls and its floor.
        public void Pocket(Side side,float depth,Coat floor,Func<float,Vector2> low,Func<float,Vector2> high,int across=20,int up=4)
        {
            var ring=new List<Vector2>();
            for(int i=0;i<=across;i++) ring.Add(low(i/(float)across));
            for(int i=across;i>=0;i--)
            {
                var q=high(i/(float)across);
                if((q-ring[ring.Count-1]).sqrMagnitude>1e-6f && (q-ring[0]).sqrMagnitude>1e-6f) ring.Add(q);
            }
            var outline=ring.ToArray();
            // The opening crosses the centre line, so the two halves meet without a sliver.
            var hole=new Vector2[outline.Length];
            for(int i=0;i<hole.Length;i++)
                hole[i]=side!=Side.Right && outline[i].x<.002f?new Vector2(-.06f,outline[i].y):outline[i];
            var axis=Axis(side);
            Cut((p,n)=>Vector3.Dot(n,axis)<.12f || side==Side.Top && p.y<L.Spine?1:Distance(hole,Flat(side,p)));
            Sheet(floor,side,low,high,across,up,0,depth);
            var wall=this[Coat.Matte];
            for(int i=0;i<outline.Length;i++)
            {
                Vector2 a=outline[i],b=outline[(i+1)%outline.Length];
                if(side!=Side.Right && a.x<.002f && b.x<.002f) continue;
                Vector3 p=Hit(side,a),q=Hit(side,b);
                var mid=Vector2.zero;
                foreach(var o in outline) mid+=o/outline.Length;
                var t=b-a;
                var inward=new Vector2(-t.y,t.x).normalized;
                if(Vector2.Dot(inward,mid-a)<0) inward=-inward;
                var n=Lay(side,inward,0).normalized;
                int k=wall.Add(p+axis*.001f,n);
                wall.Add(q+axis*.001f,n);wall.Add(q-axis*depth,n);wall.Add(p-axis*depth,n);
                wall.Face(k,k+1,k+2);
                wall.Face(k,k+2,k+3);
            }
        }

        // Opens the wings over both wheels and lines them.
        public void Arches(Coat lip,float lipWidth,int n0=40)
        {
            float r=L.Opening,y0=L.HubY;
            foreach(int s in new[]{1,-1})
            {
                float z0=L.Axle*s;
                float Open(Vector3 p,Vector3 n)=>p.x<.42f?1:new Vector2(p.z-z0,p.y-y0).magnitude-r;
                Cut(Open);
                if(this[Coat.Second].Index.Count>0) Cut(Open,Coat.Second);
                float low=Mathf.Asin(Mathf.Clamp((L.Sill[z0]+.012f-y0)/r,-1,0));
                var liner=this[Coat.Matte];
                var edge=this[lip];
                int a=liner.At.Count,b=edge.At.Count;
                for(int i=0;i<=n0;i++)
                {
                    float t=Mathf.Lerp(low,Mathf.PI-low,i/(float)n0);
                    var d=new Vector2(Mathf.Cos(t),Mathf.Sin(t));
                    var c=new Vector2(z0,y0);
                    float x=Hit(Side.Right,c+d*(r+.002f)).x;
                    var inward=new Vector3(0,-d.y,-d.x);
                    liner.Add(new Vector3(x-.026f,y0+d.y*r,z0+d.x*r),inward);
                    liner.Add(new Vector3(.5f,y0+d.y*r,z0+d.x*r),inward);
                    liner.Add(new Vector3(.5f,y0+d.y*r,z0+d.x*r),Vector3.right);
                    liner.Add(new Vector3(.5f,y0,z0+d.x*r*.98f),Vector3.right);
                    // The rolled edge is what catches the street lamps.
                    var outer=Hit(Side.Right,c+d*(r+lipWidth));
                    var on=Normal(outer);
                    edge.Add(outer+on*.0032f,on);
                    var rim=new Vector3(x+.006f,y0+d.y*(r+.003f),z0+d.x*(r+.003f));
                    edge.Add(rim,(on+inward*.25f).normalized);
                    edge.Add(rim,inward);
                    edge.Add(new Vector3(x-.03f,y0+d.y*(r-.002f),z0+d.x*(r-.002f)),inward);
                }
                for(int i=0;i<n0;i++)
                    foreach(int k in new[]{0,2})
                    {
                        liner.Face(a+4*i+k,a+4*i+k+4,a+4*i+k+5);liner.Face(a+4*i+k,a+4*i+k+5,a+4*i+k+1);
                        edge.Face(b+4*i+k,b+4*i+k+4,b+4*i+k+5);edge.Face(b+4*i+k,b+4*i+k+5,b+4*i+k+1);
                    }
            }
        }

        // Same order as Quaternion.Euler: roll, pitch, then yaw. Degrees.
        public static Quaternion Turn(float x,float y,float z)
        {
            const float h=Mathf.Deg2Rad*.5f;
            return new Quaternion(0,Mathf.Sin(y*h),0,Mathf.Cos(y*h))
                *new Quaternion(Mathf.Sin(x*h),0,0,Mathf.Cos(x*h))
                *new Quaternion(0,0,Mathf.Sin(z*h),Mathf.Cos(z*h));
        }

        // Rounded block. Power 2 is an ellipsoid and higher values approach a box.
        public void Block(Coat coat,Vector3 at,Vector3 half,float power=5,Quaternion? turn=null,int detail=14)
        {
            var part=this[coat];
            var rot=turn??Quaternion.identity;
            int start=part.At.Count;
            float Sign(float v,float e)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),e);
            for(int i=0;i<=detail;i++)
                for(int j=0;j<=detail*2;j++)
                {
                    float a=(i/(float)detail-.5f)*Mathf.PI,b=j*Mathf.PI/detail;
                    float e=2/power,g=2-e;
                    var p=new Vector3(Sign(Mathf.Cos(a),e)*Sign(Mathf.Cos(b),e),Sign(Mathf.Sin(a),e),Sign(Mathf.Cos(a),e)*Sign(Mathf.Sin(b),e));
                    var n=new Vector3(Sign(Mathf.Cos(a),g)*Sign(Mathf.Cos(b),g)/half.x,Sign(Mathf.Sin(a),g)/half.y,
                        Sign(Mathf.Cos(a),g)*Sign(Mathf.Sin(b),g)/half.z);
                    if(n.sqrMagnitude<1e-10f) n=p;
                    part.Add(at+rot*Vector3.Scale(p,half),(rot*n).normalized);
                }
            int w=detail*2+1;
            for(int i=0;i<detail;i++)
                for(int j=0;j<detail*2;j++)
                {
                    int k=start+i*w+j;
                    part.Face(k,k+w,k+w+1);
                    part.Face(k,k+w+1,k+1);
                }
        }

        // Open pipe along +Z with a dark throat.
        public void Pipe(Coat coat,Vector3 at,float w,float h,float length,int sides=20)
        {
            Part part=this[coat],dark=this[Coat.Matte];
            int a=part.At.Count,b=dark.At.Count;
            for(int i=0;i<=sides;i++)
            {
                float t=i*2*Mathf.PI/sides;
                var d=new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);
                Vector3 outer=new Vector3(d.x*w,d.y*h,0),inner=outer*.82f;
                part.Add(at+outer,d);part.Add(at+outer+Vector3.forward*length,d);
                part.Add(at+outer,Vector3.back);part.Add(at+inner,Vector3.back);
                dark.Add(at+inner,-d);dark.Add(at+inner+Vector3.forward*length*.8f,-d);
            }
            int c=dark.Add(at+Vector3.forward*length*.5f,Vector3.back);
            for(int i=0;i<sides;i++)
            {
                foreach(int k in new[]{0,2})
                { part.Face(a+4*i+k,a+4*i+k+4,a+4*i+k+5);part.Face(a+4*i+k,a+4*i+k+5,a+4*i+k+1); }
                dark.Face(b+2*i,b+2*i+2,b+2*i+3);dark.Face(b+2*i,b+2*i+3,b+2*i+1);
                dark.Index.Add(c);dark.Index.Add(b+2*i+1);dark.Index.Add(b+2*i+3);
            }
        }

        // Turns a (radius, x) outline around the axle. The surface faces the side to
        // the right of the outline as drawn from first point to last.
        public void Lathe(Coat coat,int sides,params Vector2[] line)
        {
            var part=this[coat];
            for(int k=0;k<line.Length-1;k++)
            {
                Vector2 Across(int i)
                {
                    var d=(line[i+1]-line[i]).normalized;
                    return new Vector2(d.y,-d.x);
                }
                Vector2 n=Across(k),a=n,b=n;
                if(k>0 && Vector2.Dot(n,Across(k-1))>.6f) a=(n+Across(k-1)).normalized;
                if(k<line.Length-2 && Vector2.Dot(n,Across(k+1))>.6f) b=(n+Across(k+1)).normalized;
                int start=part.At.Count;
                for(int i=0;i<=sides;i++)
                {
                    float t=i*2*Mathf.PI/sides;
                    float c=Mathf.Cos(t),v=Mathf.Sin(t);
                    part.Add(new Vector3(line[k].y,line[k].x*v,line[k].x*c),new Vector3(a.y,a.x*v,a.x*c));
                    part.Add(new Vector3(line[k+1].y,line[k+1].x*v,line[k+1].x*c),new Vector3(b.y,b.x*v,b.x*c));
                }
                for(int i=0;i<sides;i++)
                {
                    int j=start+2*i;
                    part.Face(j,j+2,j+3);
                    part.Face(j,j+3,j+1);
                }
            }
        }

        // One wheel spoke. Each station is (radius, angle, half width, face, depth).
        public void Spoke(Coat face,Coat side,float turn,params float[] station)
        {
            int n=station.Length/5;
            var row=new Vector3[n,4];
            for(int i=0;i<n;i++)
            {
                float r=station[5*i],a=station[5*i+1]*Mathf.Deg2Rad+turn,w=station[5*i+2],x=station[5*i+3],d=station[5*i+4];
                var o=new Vector3(0,Mathf.Sin(a),Mathf.Cos(a));
                var t=new Vector3(0,Mathf.Cos(a),-Mathf.Sin(a));
                row[i,0]=o*r-t*w+Vector3.right*(x-d);
                row[i,1]=o*r-t*(w*.86f)+Vector3.right*x;
                row[i,2]=o*r+t*(w*.86f)+Vector3.right*x;
                row[i,3]=o*r+t*w+Vector3.right*(x-d);
            }
            for(int i=0;i<n-1;i++)
                for(int j=0;j<3;j++)
                {
                    var part=this[j==1?face:side];
                    Vector3 a=row[i,j],b=row[i+1,j],c=row[i+1,j+1],d=row[i,j+1];
                    var normal=Vector3.Cross(b-a,d-a).normalized;
                    if(j==1?normal.x<0:Vector3.Dot(normal,(j==0?a-d:d-a))<0) normal=-normal;
                    int k=part.Add(a,normal);
                    part.Add(b,normal);part.Add(c,normal);part.Add(d,normal);
                    part.Face(k,k+1,k+2);
                    part.Face(k,k+2,k+3);
                }
        }

        // Swaps left and right. Used for the wheels on the other side.
        public void Add(CarShape other,Vector3 at)
        {
            for(int k=0;k<Parts.Length;k++)
            {
                var part=Parts[k];
                int first=part.At.Count;
                foreach(var p in other.Parts[k].At) part.At.Add(p+at);
                part.Normal.AddRange(other.Parts[k].Normal);
                foreach(int i in other.Parts[k].Index) part.Index.Add(first+i);
            }
        }

        public CarShape Flip()
        {
            foreach(var part in Parts)
            {
                for(int i=0;i<part.At.Count;i++)
                {
                    Vector3 p=part.At[i],n=part.Normal[i];
                    p.x=-p.x;n.x=-n.x;
                    part.At[i]=p;part.Normal[i]=n;
                }
                for(int i=0;i<part.Index.Count;i+=3)
                    (part.Index[i+1],part.Index[i+2])=(part.Index[i+2],part.Index[i+1]);
            }
            return this;
        }

        // A thin blade that follows the nose at one height.
        public void Lip(Coat coat,float y,float width,float reach,float thick)
        {
            var part=this[coat];
            int start=part.At.Count;
            const int n=22;
            for(int i=0;i<=n;i++)
            {
                var at=Hit(Side.Front,new Vector2(width*i/n,y));
                var on=Normal(at);
                on.y=0;on.Normalize();
                float end=Mathf.Clamp01((n-i)/3f);
                Vector3 a=at-on*.03f,b=at+on*(reach*(.25f+.75f*end)),h=Vector3.up*thick*.5f;
                part.Add(a+h,Vector3.up);part.Add(b+h,Vector3.up);
                part.Add(b+h,on);part.Add(b-h,on);
                part.Add(b-h,Vector3.down);part.Add(a-h,Vector3.down);
            }
            for(int i=0;i<n;i++)
                foreach(int k in new[]{0,2,4})
                { int j=start+6*i+k;part.Face(j,j+6,j+7);part.Face(j,j+7,j+1); }
        }

        public void Mirror()
        {
            foreach(var part in Parts)
            {
                int n=part.At.Count,m=part.Index.Count;
                for(int i=0;i<n;i++)
                {
                    Vector3 p=part.At[i],q=part.Normal[i];
                    p.x=-p.x;q.x=-q.x;
                    part.Add(p,q);
                }
                if(part.Tone!=null) for(int i=0;i<n;i++) if(part.Tone.TryGetValue(i,out var tone)) part.Tone[n+i]=tone;
                for(int i=0;i<m;i+=3)
                {
                    part.Index.Add(n+part.Index[i]);
                    part.Index.Add(n+part.Index[i+2]);
                    part.Index.Add(n+part.Index[i+1]);
                }
            }
        }
    }
}
