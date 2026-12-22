using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // Fixed plots outside the driving surface. The two-letter approach is also
    // used for repeatable in-car reviews. Distances and elevations are metres.
    public readonly struct CitySite
    {
        public readonly string Name, Approach;
        public readonly Vector3 Point;
        public readonly float Radius;
        public CitySite(string name,string approach,float x,float z,float radius)
        {
            Name=name;
            Approach=approach;
            Point=CityRoads.Node(approach[1])+new Vector3(x,0,z);
            Radius=radius;
        }
        public Vector3 Facing => (CityRoads.Node(Approach[1])-Point).normalized;
        public bool Contains(Vector3 p,float margin)
        {
            float x=p.x-Point.x,z=p.z-Point.z,r=Radius+margin;
            return x*x+z*z<r*r;
        }
    }

    public sealed class CityLandscape
    {
        public static readonly CitySite[] Sites={
            new CitySite("Shrine","AB",110,109,39),
            new CitySite("MoonGate","ED",-67,-67,43),
            new CitySite("Prism","EF",125,114,51),
            new CitySite("TideClock","GH",113,-104,38),
            new CitySite("Cinema","MK",121,110,44),
            new CitySite("Relay","ZO",12,163,38),
            new CitySite("Wheel","RS",113,-262,68),
            new CitySite("Terminal","WV",191,-25,77),
            // The temple closes the view at the west end of Lantern Street.
            new CitySite("Temple","13",-163,-9,46),
            new CitySite("LanternHall","25",-28,163,45)
        };

        public static bool Reserved(Vector3 p,float margin)
        {
            foreach(var plot in Sites) if(plot.Contains(p,margin)) return true;
            return false;
        }

        // A coarse grid covers the whole map. Around the hill roads each of its
        // squares is divided into sixteen, so the banks follow every bend.
        public const int Step=28, Columns=408, Rows=336, Parts=4;
        const float West=-4032,South=-4312,Small=Step/(float)Parts;
        // Level ground beside a hill road, then the start of its banks.
        public const float Bench=17,Bank=36,Drop=.7f;
        readonly float[,] height=new float[Columns+1,Rows+1];
        readonly bool[,] split=new bool[Columns,Rows];
        // Part of the fine grid that surrounds the hill roads.
        int left,low,wide,tall;
        float[,] fine;

        public Vector3 Vertex(int x,int z)=>new Vector3(West+x*Step,height[x,z],South+z*Step);
        public bool Split(int x,int z)=>split[x,z];
        public Vector3 Corner(int x,int z)=>new Vector3(West+x*Small,fine[x-left,z-low],South+z*Small);

        // One point on a road that shapes the hills around it.
        readonly struct Pin
        {
            public readonly Vector3 At,Side;
            public readonly bool Hill;
            public readonly float Climb,Fall;
            public Pin(Vector3 at,Vector3 side,bool hill,float climb,float fall) { At=at;Side=side;Hill=hill;Climb=climb;Fall=fall; }
        }

        public CityLandscape()
        {
            for(int x=0;x<=Columns;x++)
                for(int z=0;z<=Rows;z++)
                {
                    Vector3 p=Vertex(x,z);
                    float noise=Mathf.PerlinNoise(100+p.x*.0023f,100+p.z*.0028f);
                    float coast=Mathf.Max(Mathf.Clamp01((-p.z-425)/185),Mathf.Clamp01((p.x-3670)/850));
                    float hills=Mathf.SmoothStep(0,1,Mathf.Clamp01((p.z-480)/1920));
                    float ridge=hills*(82+noise*245+37*Mathf.Sin(p.x*.008f+p.z*.003f));
                    height[x,z]=Mathf.Lerp(-1.8f,-6.6f,coast)+ridge;
                }
            Mountain();

            // Every triangle overlapping a lane must have all three corners
            // below the lane. The verge allows for the 40 m cell diagonal,
            // 14 m shoulder and the gap between adjacent centreline samples.
            foreach(var road in CityRoads.Links)
                if(NightDistrict.Zone(road.Id)!=NightDistrict.Hills)
                    for(float m=0;m<road.Line.Length;m+=12)
                        Cut(road.Line.At(m),64,3.5f);
            foreach(var p in CityRoads.Nodes) Cut(p,145,1.4f);
            foreach(var site in Sites) Cut(site.Point,site.Radius+42,.4f);
            Refine();
        }

        void Cut(Vector3 p,float width,float drop)
        {
            int i=Mathf.RoundToInt((p.x-West)/Step), j=Mathf.RoundToInt((p.z-South)/Step);
            int reach=Mathf.CeilToInt((width+160)/Step);
            for(int x=Mathf.Max(0,i-reach);x<=Mathf.Min(Columns,i+reach);x++)
                for(int z=Mathf.Max(0,j-reach);z<=Mathf.Min(Rows,j+reach);z++)
                {
                    float v=height[x,z];
                    if(v<=p.y-drop) continue;
                    float dx=West+x*Step-p.x,dz=South+z*Step-p.z;
                    float gap=Mathf.Max(0,Mathf.Sqrt(dx*dx+dz*dz)-width);
                    height[x,z]=Mathf.Min(v,p.y-drop+1.22f*gap);
                }
        }

        static float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));

        // A smooth surface through the road heights. Near a road it matches the
        // road, and between two bends it slopes evenly from one to the other.
        static float Slope(List<Pin> pins,float x,float z,float soft,out float gap)
        {
            float sum=0,weight=0;
            gap=float.MaxValue;
            foreach(var pin in pins)
            {
                float dx=pin.At.x-x,dz=pin.At.z-z,d=dx*dx+dz*dz;
                if(d<gap) gap=d;
                float w=1/(d+soft*soft);
                w*=w;
                sum+=w*pin.At.y;weight+=w;
            }
            gap=Mathf.Sqrt(gap);
            return sum/weight;
        }

        static List<Pin> Pins(float step,bool hillsOnly)
        {
            var pins=new List<Pin>();
            foreach(var road in CityRoads.Links)
            {
                int zone=NightDistrict.Zone(road.Id);
                bool hill=zone==NightDistrict.Hills;
                if(!hill && (hillsOnly || zone!=NightDistrict.Chinatown)) continue;
                // Harbour Road leaves the hills after a few hundred metres and follows the water.
                float end=road.Id=="4L"?420:road.Line.Length;
                for(float m=0;m<end;m+=step)
                    pins.Add(new Pin(road.Line.At(m),road.Line.Side(m),hill,0,road.Id=="5N"?1:0));
            }
            return pins;
        }

        void Mountain()
        {
            var pins=Pins(24,false);
            var top=CityRoads.Node('5');
            for(int x=0;x<=Columns;x++)
                for(int z=0;z<=Rows;z++)
                {
                    float px=West+x*Step,pz=South+z*Step;
                    if(px>620 || pz<-1300 || pz>3500) continue;
                    float land=height[x,z];
                    // Lower the land in front of the summit, so the whole city
                    // is in view from the last bend and from the ridge.
                    float dx=px-top.x,dz=pz-top.z,far=Mathf.Sqrt(dx*dx+dz*dz);
                    float bearing=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg;
                    float open=Ease(82,104,bearing)*(1-Ease(204,226,bearing<0?bearing+360:bearing))*(1-Ease(1500,1950,far));
                    float ceiling=226-.125f*far+14*(Mathf.PerlinNoise(7+px*.006f,px*.001f+pz*.006f)-.5f);
                    if(bearing<0) open=0;
                    land=Mathf.Lerp(land,Mathf.Min(land,ceiling),open);
                    float hill=Slope(pins,px,pz,40,out float gap);
                    float near=1-Ease(170,430,gap);
                    if(near>0)
                    {
                        // The ridge falls away towards the city on its open side.
                        Pin best=default;float least=float.MaxValue;
                        foreach(var pin in pins)
                        {
                            float d=(pin.At.x-px)*(pin.At.x-px)+(pin.At.z-pz)*(pin.At.z-pz);
                            if(d<least) { least=d;best=pin; }
                        }
                        float side=(px-best.At.x)*.42f-(pz-best.At.z)*.9f;
                        hill-=best.Fall*(side>0?42:-20)*Ease(16,190,gap);
                        hill+=(Mathf.PerlinNoise(31+px*.011f,17+pz*.011f)-.5f)*15*Ease(30,90,gap);
                        land=Mathf.Lerp(land,hill,near);
                    }
                    height[x,z]=land;
                }
        }

        void Refine()
        {
            var pins=Pins(6,true);
            int x0=Columns,z0=Rows,x1=0,z1=0;
            for(int k=0;k<pins.Count;k+=2)
            {
                var p=pins[k].At;
                int i=Mathf.FloorToInt((p.x-West)/Step),j=Mathf.FloorToInt((p.z-South)/Step);
                for(int x=i-5;x<=i+5;x++)
                    for(int z=j-5;z<=j+5;z++)
                    {
                        float dx=West+(x+.5f)*Step-p.x,dz=South+(z+.5f)*Step-p.z;
                        if(dx*dx+dz*dz>132*132) continue;
                        split[x,z]=true;
                        x0=Mathf.Min(x0,x);x1=Mathf.Max(x1,x);z0=Mathf.Min(z0,z);z1=Mathf.Max(z1,z);
                    }
            }
            left=x0*Parts;low=z0*Parts;wide=(x1-x0+1)*Parts;tall=(z1-z0+1)*Parts;
            fine=new float[wide+1,tall+1];
            var gap=new float[wide+1,tall+1];
            var road=new float[wide+1,tall+1];
            var bank=new float[wide+1,tall+1];
            for(int x=0;x<=wide;x++)
                for(int z=0;z<=tall;z++) gap[x,z]=float.MaxValue;

            void Around(Vector3 p,float radius,System.Action<int,int,float> each)
            {
                int i=Mathf.RoundToInt((p.x-West)/Small)-left,j=Mathf.RoundToInt((p.z-South)/Small)-low;
                int reach=Mathf.CeilToInt(radius/Small);
                for(int x=Mathf.Max(0,i-reach);x<=Mathf.Min(wide,i+reach);x++)
                    for(int z=Mathf.Max(0,j-reach);z<=Mathf.Min(tall,j+reach);z++)
                    {
                        float dx=West+(left+x)*Small-p.x,dz=South+(low+z)*Small-p.z,d=Mathf.Sqrt(dx*dx+dz*dz);
                        if(d<radius) each(x,z,d);
                    }
            }

            var wideView=Pins(24,true);
            foreach(var pin in pins)
            {
                // Cut into the slope above the road and build out below it.
                var a=pin.At+pin.Side*62;var b=pin.At-pin.Side*62;
                float grade=pin.Fall>0?-.09f:(Slope(wideView,a.x,a.z,46,out _)-Slope(wideView,b.x,b.z,46,out _))/124;
                float climb=Mathf.Clamp(grade*9,-1,1);
                Around(pin.At,64,(x,z,d)=>
                {
                    if(d>=gap[x,z]) return;
                    gap[x,z]=d;
                    road[x,z]=pin.At.y;
                    float dx=West+(left+x)*Small-pin.At.x,dz=South+(low+z)*Small-pin.At.z;
                    float side=(dx*pin.Side.x+dz*pin.Side.z)/Mathf.Max(1,d);
                    bank[x,z]=climb*side;
                });
            }
            for(int x=0;x<=wide;x++)
                for(int z=0;z<=tall;z++)
                {
                    float px=West+(left+x)*Small,pz=South+(low+z)*Small;
                    float land=Coarse(px,pz);
                    land+=(Mathf.PerlinNoise(px*.043f+9,pz*.043f+3)-.5f)*2.6f+(Mathf.PerlinNoise(px*.12f,pz*.12f)-.5f)*.9f;
                    float d=gap[x,z];
                    if(d<64)
                    {
                        land+=9.5f*bank[x,z]*Ease(Bench,Bank-2,d)*(1-Ease(38,57,d));
                        land=Mathf.Lerp(road[x,z]-Drop,land,Ease(Bench,Bank,d));
                    }
                    fine[x,z]=land;
                }
            foreach(var link in CityRoads.Links)
            {
                bool hill=NightDistrict.Zone(link.Id)==NightDistrict.Hills;
                for(float m=0;m<(hill?200:link.Line.Length);m+=6)
                {
                    foreach(var p in hill?new[]{link.Line.At(m),link.Line.At(link.Line.Length-m)}:new[]{link.Line.At(m)})
                        Around(p,hill?25:30,(x,z,d)=>fine[x,z]=Mathf.Min(fine[x,z],p.y-Drop));
                }
            }
            foreach(var p in CityRoads.Nodes)
                Around(p,122,(x,z,d)=>fine[x,z]=Mathf.Min(fine[x,z],p.y-1.2f));
            foreach(var site in Sites)
                Around(site.Point,site.Radius+12,(x,z,d)=>fine[x,z]=Mathf.Min(fine[x,z],site.Point.y-.5f));

            // Meet the large squares along their straight edges.
            for(int x=0;x<=wide;x++)
                for(int z=0;z<=tall;z++)
                {
                    int cx=(left+x)/Parts,cz=(low+z)/Parts,u=(left+x)%Parts,v=(low+z)%Parts;
                    if(u!=0 && v!=0) continue;
                    bool Inside(int i,int j)=>i>=0 && j>=0 && i<Columns && j<Rows && split[i,j];
                    bool whole=u==0 && v==0?Inside(cx,cz) && Inside(cx-1,cz) && Inside(cx,cz-1) && Inside(cx-1,cz-1):
                        u==0?Inside(cx,cz) && Inside(cx-1,cz):Inside(cx,cz) && Inside(cx,cz-1);
                    if(whole) continue;
                    fine[x,z]=u==0 && v==0?height[cx,cz]:u==0?Mathf.Lerp(height[cx,cz],height[cx,cz+1],v/(float)Parts):
                        Mathf.Lerp(height[cx,cz],height[cx+1,cz],u/(float)Parts);
                }
        }

        public Vector3 Normal(int x,int z)
        {
            int i=x-left,j=z-low;
            float a=fine[Mathf.Max(0,i-1),j],b=fine[Mathf.Min(wide,i+1),j];
            float c=fine[i,Mathf.Max(0,j-1)],d=fine[i,Mathf.Min(tall,j+1)];
            return new Vector3(a-b,2*Small,c-d).normalized;
        }

        float Coarse(float x,float z)
        {
            float u=(x-West)/Step,v=(z-South)/Step;
            int i=Mathf.Clamp(Mathf.FloorToInt(u),0,Columns-1),j=Mathf.Clamp(Mathf.FloorToInt(v),0,Rows-1);
            float a=u-i,b=v-j;
            return Mathf.Lerp(Mathf.Lerp(height[i,j],height[i+1,j],a),Mathf.Lerp(height[i,j+1],height[i+1,j+1],a),b);
        }

        // Match the diagonal used by Surface.Quad so tests sample the rendered triangles.
        public float Elevation(Vector3 p)
        {
            float u=(p.x-West)/Step,v=(p.z-South)/Step;
            int i=Mathf.FloorToInt(u),j=Mathf.FloorToInt(v);
            var grid=height;
            if(split[i,j])
            {
                u=u*Parts-left;v=v*Parts-low;
                i=Mathf.Clamp(Mathf.FloorToInt(u),0,wide-1);j=Mathf.Clamp(Mathf.FloorToInt(v),0,tall-1);
                grid=fine;
            }
            float a=u-i,b=v-j;
            return (1-Mathf.Max(a,b))*grid[i,j]+Mathf.Min(a,b)*grid[i+1,j+1]+
                Mathf.Abs(a-b)*(a>b?grid[i+1,j]:grid[i,j+1]);
        }
    }
}
