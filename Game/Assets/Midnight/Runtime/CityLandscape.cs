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
            new CitySite("Terminal","WV",191,-25,77)
        };

        public static bool Reserved(Vector3 p,float margin)
        {
            foreach(var plot in Sites) if(plot.Contains(p,margin)) return true;
            return false;
        }

        public const int Step=28, Columns=360, Rows=336;
        const float West=-2688,South=-4312;
        readonly float[,] height=new float[Columns+1,Rows+1];

        public Vector3 Vertex(int x,int z)=>new Vector3(West+x*Step,height[x,z],South+z*Step);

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

            // Every triangle overlapping a lane must have all three corners
            // below the lane. The verge allows for the 40 m cell diagonal,
            // 14 m shoulder and the gap between adjacent centreline samples.
            foreach(var road in CityRoads.Links)
                for(float m=0;m<road.Line.Length;m+=12)
                    Cut(road.Line.At(m),64,3.5f);
            foreach(var p in CityRoads.Nodes) Cut(p,145,1.4f);
            foreach(var site in Sites) Cut(site.Point,site.Radius+42,.4f);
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

        // Match the diagonal used by Surface.Quad so tests sample the rendered triangles.
        public float Elevation(Vector3 p)
        {
            float u=(p.x-West)/Step,v=(p.z-South)/Step;
            int i=Mathf.FloorToInt(u),j=Mathf.FloorToInt(v);
            float a=u-i,b=v-j;
            return (1-Mathf.Max(a,b))*height[i,j]+Mathf.Min(a,b)*height[i+1,j+1]+
                Mathf.Abs(a-b)*(a>b?height[i+1,j]:height[i,j+1]);
        }
    }
}
