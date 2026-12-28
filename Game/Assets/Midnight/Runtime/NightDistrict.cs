using UnityEngine;

namespace Midnight
{
    // Non-colliding scenery. Everything here batches by material into the existing road chunks.
    internal sealed partial class QuayStreets
    {
        const string Wall="14213B", Steel="344561", Honey="FFB046", Pink="FF427D", Blue="64BEFF";
        static readonly Vector3 Up=Vector3.up;
        readonly System.Collections.Generic.List<GameObject> fine=new System.Collections.Generic.List<GameObject>();
        public void Detail(bool high)
        {
            foreach(var item in fine) item.SetActive(high);
            Shader.SetGlobalFloat("_MidnightDetail",high?1:0);
        }
        const int Homes1=1,Offices19=19;
        void Solid(string tint,Vector3 pos,Vector3 f,float w,float h,float d,int kind=0)
        {
            if(kind==Homes1 || kind==Offices19)
            {
                // A block with windows on all four sides.
                float low=pos.y-h*.5f;
                int seed=(int)(pos.x*3.1f)+(int)(pos.z*5.7f);
                Shaft(new Plan(pos,f,low,Skin(System.Convert.ToInt32(tint,16),seed),kind==Offices19),0,0,w,d,low,low+h);
                TowerLights(pos,f,w,h,d,kind==Offices19);
                return;
            }
            Paint(tint,kind).Box(pos,f,new Vector3(w,h,d));
        }

        // Five columns per letter. Merge consecutive lit cells into strips.
        static readonly string[] Letters={
            "7E1111117E","7F49494936","3E41414122","7F4141221C","7F49494941","7F09090901",
            "3E41495172","7F0808087F","41417F4141","2040413F01","7F08142241","7F40404040",
            "7F020C027F","7F0408107F","3E4141413E","7F09090906","3E4151215E","7F09192946",
            "4649494931","01017F0101","3F4040403F","1F2040201F","7F2018207F","6314081463",
            "0304780403","6151494543"};
        void Sign(string label,Vector3 at,Vector3 n,float cell,string neon)
        {
            var r=Vector3.Cross(n,Up).normalized;
            float width=(label.Length*6+2)*cell;
            Solid("090E23",at,n,width,10*cell,.22f);
            Solid(neon,at+Up*4.72f*cell+n*.135f,n,width,.32f*cell,.05f,6);
            Solid(neon,at-Up*4.72f*cell+n*.135f,n,width,.32f*cell,.05f,6);
            float area=width*10*cell;
            Lamps.Glow(at+n*1.3f,neon,Mathf.Clamp(area*.42f,.5f,22),Mathf.Clamp(5+Mathf.Sqrt(area)*3,6,30));
            var s=Paint(neon,6);
            var start=at+n*.14f+Up*3.48f*cell-r*(label.Length*3-.5f)*cell;
            for(int i=0;i<label.Length;i++)
            {
                if(label[i]==' ') continue;
                var row=Letters[label[i]-'A'];
                for(int x=0;x<5;x++)
                {
                    int bits=System.Convert.ToInt32(row.Substring(x*2,2),16);
                    for(int y=0;y<7;y++)
                    {
                        if((bits&(1<<y))==0) continue;
                        int end=y+1;
                        while((bits&(1<<end))!=0) end++;
                        Vector3 a=start+r*(6*i+x)*cell-Up*y*cell;
                        var b=a+r*(cell*.94f);
                        Vector3 down=Up*((end-y-.06f)*cell);
                        s.Quad(a,b,b-down,a-down);
                        y=end;
                    }
                }
            }
        }

        void Beam(Vector3 from,Vector3 to,float w,string col)
        {
            var right=Vector3.Cross((to-from).normalized,Up).normalized*w;
            if(right.sqrMagnitude<.00001f) right=Vector3.right*w;
            var across=Vector3.Cross((to-from).normalized,right);
            var s=Paint(col);
            s.Quad(from-right,to-right,to+right,from+right,true);
            s.Quad(from-across,to-across,to+across,from+across,true);
        }

        void Extras(Street e,Transform parent)
        {
            if(e.Level==Deck.Bypass || NightDistrict.Zone(e.Id)==NightDistrict.Hills || NightDistrict.Zone(e.Id)==NightDistrict.Crest) return;
            var l=e.Line;
            var props=new GameObject("Street furniture");
            props.transform.SetParent(parent,false);
            fine.Add(props);
            for(float d=139;d<l.Length-124;d+=18)
            {
                if(MarketRoad.Active(e,d)) continue;
                var f=l.Forward(d);
                for(int j=-1;j<=1;j+=2)
                {
                    var p=l.Lane(d,j*13.77f);
                    Solid(Steel,p+Up*.54f,f,.28f,1.08f,.63f);
                    Solid("C4D7EB",p+Up*.89f,f,.32f,.22f,.36f,Reflector);
                    Stripe(Paint("101930"),l,d,d+1.4f,j*12.2f,.85f,.031f);
                    for(int n=0;n<6;n++)
                        Stripe(Paint(Steel),l,d+.23f*n,d+.23f*n+.07f,j*12.2f,.8f,.038f);
                }
            }
            Flush(props.transform,world);
        }

        static bool ClearForBlock(Vector3 pos,float reach)
        {
            if(CityLandscape.Reserved(pos,reach+12)) return false;
            foreach(var node in CityRoads.Nodes)
                if((new Vector2(pos.x-node.x,pos.z-node.z)).sqrMagnitude<(142+reach)*(142+reach)) return false;
            foreach(var link in CityRoads.Links)
            {
                // The passes and the hill roads keep their open country.
                int zone=NightDistrict.Zone(link.Id);
                float gap=reach+(zone==7 || zone==NightDistrict.Hills || zone==NightDistrict.Crest?210:88);
                var near=link.Line.Extent.ClosestPoint(new Vector3(pos.x,link.Line.Extent.center.y,pos.z));
                if((near.x-pos.x)*(near.x-pos.x)+(near.z-pos.z)*(near.z-pos.z)>gap*gap) continue;
                foreach(var sample in link.Line.Points)
                {
                    float dx=sample.x-pos.x,dz=sample.z-pos.z;
                    if(dx*dx+dz*dz<gap*gap) return false;
                }
            }
            return true;
        }

        // The city beyond the streets you can drive. Heights rise towards a few
        // centres and fall to low blocks between them. Some towers climb the hills.
        // X, Z, radius, height and the share of offices.
        static readonly float[,] Centres={
            {2690,700,300,250,.85f},{2010,730,250,165,.40f},{820,-60,270,225,.70f},{1010,760,260,130,.10f},{3560,190,240,190,.55f},
            {1800,1010,260,150,.15f},{2620,1530,360,135,.05f},{1960,1720,260,120,.05f},{-190,-160,280,110,.20f},{-820,820,300,150,.12f},
            {-1650,-120,320,105,.15f},{-1050,-300,240,130,.35f},{3480,900,240,125,.10f}};
        System.Collections.Generic.IEnumerable<int> FarCity(bool titleOnly)
        {
            const float west=-3000,east=3900,south=-424,north=2050,block=690,step=56;
            var placed=new System.Collections.Generic.Dictionary<(int,int),System.Collections.Generic.List<Vector3>>();
            int number=0;
            for(float bx=west;bx<east;bx+=block)
                for(float bz=south;bz<north;bz+=block)
                {
                    var middle=new Vector3(bx+block*.5f,0,bz+block*.5f)-CityRoads.Node('D');
                    if(titleOnly && middle.x*middle.x+middle.z*middle.z>2300*2300) continue;
                    // Each part of town has its own street grid.
                    float turn=Mathf.PerlinNoise(bx*.0011f+7,bz*.0013f+3)*70-35;
                    for(float x=bx;x<bx+block;x+=step)
                        for(float z=bz;z<bz+block;z+=step)
                        {
                            var dice=new Dice((int)(x*7)+(int)(z*13)*101);
                            var p=new Vector3(x+dice.Between(-22,22),0,z+dice.Between(-22,22));
                            if(p.z<south || p.x>east) continue;
                            float peak=0,share=.04f;
                            for(int i=0;i<Centres.GetLength(0);i++)
                            {
                                float dx=p.x-Centres[i,0],dz=p.z-Centres[i,1],r=Centres[i,2];
                                float near=Mathf.Exp(-(dx*dx+dz*dz)/(2*r*r));
                                if(Centres[i,3]*near<=peak) continue;
                                peak=Centres[i,3]*near;share=Centres[i,4]*Mathf.Min(1,near*1.5f);
                            }
                            if(!dice.Chance(Mathf.Lerp(.60f,.90f,peak/130))) continue;
                            bool office=dice.Chance(share);
                            float low=dice.Next(),up=dice.Next();
                            float h=11+27*low*low+peak*(.16f+.96f*Mathf.Pow(up,1.7f));
                            float w=office?dice.Between(24,38):dice.Between(14,29),d=office?dice.Between(22,34):dice.Between(13,22);
                            if(h>170) { w=Mathf.Max(w,33);d=Mathf.Max(d,30); }
                            float reach=.5f*Mathf.Sqrt(w*w+d*d);
                            // Stand on dry and fairly level ground.
                            float least=float.MaxValue,most=float.MinValue;
                            for(int i=0;i<4;i++)
                            {
                                float ground=CityGround(p+new Vector3((i%2*2-1)*reach*.8f,0,(i/2*2-1)*reach*.8f));
                                least=Mathf.Min(least,ground);most=Mathf.Max(most,ground);
                            }
                            if(least<-3.4f || most-least>19) continue;
                            // Forest covers the mountains, and only Ridge Heights climbs them.
                            if(least>40 && p.z>1250)
                            {
                                float road=NearestRoad(p,out var link,out _);
                                if(NightDistrict.Zone(link.Id)==NightDistrict.Pass || road>230) continue;
                            }
                            h=Mathf.Min(h,Roofline(p)-least);
                            if(h<7) continue;
                            int cx=Mathf.FloorToInt(p.x/100),cz=Mathf.FloorToInt(p.z/100);
                            bool free=true;
                            for(int i=cx-1;i<=cx+1 && free;i++)
                                for(int j=cz-1;j<=cz+1 && free;j++)
                                {
                                    if(!placed.TryGetValue((i,j),out var list)) continue;
                                    foreach(var q in list)
                                    {
                                        float gap=(q.y+reach)*.90f;
                                        if((q.x-p.x)*(q.x-p.x)+(q.z-p.z)*(q.z-p.z)<gap*gap) { free=false;break; }
                                    }
                                }
                            if(!free || !ClearForBlock(p,reach)) continue;
                            if(!placed.TryGetValue((cx,cz),out var here)) placed[(cx,cz)]=here=new System.Collections.Generic.List<Vector3>();
                            here.Add(new Vector3(p.x,reach,p.z));
                            p.y=most-least<1.6f?most:least;
                            var face=Quaternion.Euler(0,turn+dice.Pick(4)*90+dice.Between(-4,4),0)*Vector3.forward;
                            Tower(p,face,w,h,d,16,office,number++*7+(int)x);
                        }
                    if(groups.Count==0) continue;
                    var parent=new GameObject("Far city").transform;
                    parent.SetParent(streets,false);
                    Flush(parent,world);
                    yield return 0;
                }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"FAR CITY towers={number} vertices={vertexTotal}");
#endif
        }

        System.Collections.Generic.IEnumerable<int> Horizon(bool titleOnly)
        {
            var sky=Paint("152243",9);
            sky.Box(new Vector3(2200,0,460),Vector3.forward,12000*Vector3.one);
            var port=new GameObject("Outer harbour").transform;
            port.SetParent(streets,false);
            var north=Vector3.forward;
            // A continuous lower city below the deepest tunnel. Keep new structures
            // outside every road in plan view, even across different elevations.
            Solid("101C33",new Vector3(1590,-27,480),north,13900,2,11200);

            Flush(port,world);
            foreach(var _ in FarCity(titleOnly)) yield return 0;
        }
    }

    public static class NightDistrict
    {
        public const int Ridge=0,Pass=7,Chinatown=10,Hills=11,Crest=12,Cyber=13;
        public static int Zone(string link)
        {
            switch(link)
            {
                case "AB": case "BC": case "AD": case "BE": case "CF": return 0;
                case "DE": case "DG": return 1;
                case "EF": case "EH": case "FI": return 2;
                case "GH": case "HI": return 3;
                case "DF": return 4;
                case "GI": return 5;
                case "JK": case "KL": case "LM": case "MJ": case "MK": case "KD": case "JA": case "GL": return 6;
                case "JN": case "NO": case "OP": case "PQ": case "NA": case "BZ": case "ZO": case "ZP": case "PC": return 7;
                case "CQ": case "QR": case "RS": case "ST": case "TU": case "UQ": case "RT": case "RF": case "IS": return 8;
                case "LX": case "XW": case "WV": case "SV": case "XY": case "YV": case "YW": return 9;
                case "M1": case "12": case "13": case "14": case "23": case "34": case "4L": return Chinatown;
                case "25": case "5N": return Hills;
                case "56": case "67": case "68": case "87": case "79": case "89": case "9O": return Crest;
                case "4Δ": case "LΛ": case "ΔΣ": case "ΨΛ": case "ΛΣ": case "ΣΨ": case "ΨΔ": return Cyber;
                default: throw new System.ArgumentException("Unknown road "+link);
            }
        }
        public static readonly string[] Names={"Ridge Heights","Night Market","Glass Mile","South Docks","Skyway","Ferry Tunnel",
            "Old Quarter","Akari Pass","East Harbour","Airport","Chinatown","Lantern Hills","North Crest","Cyberpunk District"};
    }
}
