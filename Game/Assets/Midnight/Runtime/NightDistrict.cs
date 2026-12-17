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
        void Solid(string tint,Vector3 pos,Vector3 f,float w,float h,float d,int kind=0)
            =>Paint(tint,kind).Box(pos,f,new Vector3(w,h,d));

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

        void Skyline(Street e)
        {
            var l=e.Line;
            int zone=NightDistrict.Zone(e.Id);
            bool hill=zone==0,market=zone==1,glass=zone==2,port=zone==3;
            string[] signs=hill?new[]{"RIDGE","INN","SUMMIT"}:market?new[]{"SORA","RAMEN","ARCADE","MARKET"}:
                glass?new[]{"LUMEN","METRO","APEX"}:new[]{"FERRY","PIER","DOCK"};
            for(int k=0;148+39*k<l.Length-130;k++)
            {
                float d=148+39*k;
                Vector3 f=l.Forward(d);f.y=0;f.Normalize();
                for(int side=-1;side<=1;side+=2)
                {
                    var outwards=l.Side(d)*side;
                    var p=l.Lane(d,side*(35+(k%3)*2));
                    if(port && side==1 && (e.Id=="GH" || e.Id=="HI")) continue;
                    bool clear=true;
                    foreach(var other in CityRoads.Links)
                    {
                        if(e==other || other.Level==Deck.Tunnel || other.Line.Extent.SqrDistance(p)>38*38) continue;
                        other.Line.Nearest(p,out float sq);
                        if(sq<38*38) { clear=false;break; }
                    }
                    if(!clear) continue;
                    int index=k+(side>0?1:0);
                    float h=hill?9+index%4*2:glass?65+(k*53+43*side+71)%123:market?21+(index*17)%39:16+index%3*8;
                    string accent=hill?Honey:market?(index%2==0?Honey:Pink):glass?(index%2==0?Blue:Mint):index%2==0?Honey:Blue;
                    if(hill && index%3!=0)
                    {
                        Solid("16263A",p-Up*((p.y+21)*.5f),f,27,p.y+31,40);
                        for(int j=-1;j<=1;j++)
                        {
                            var foot=p+f*j*10-outwards*8;
                            float size=4+(k+j+3)%4;
                            for(int tier=0;tier<4;tier++)
                                Solid(tier%2==0?"143742":"122939",foot+Up*(5+tier*2),f,size-tier*1.1f,4,size-tier*1.1f);
                            Solid(Honey,foot-outwards*5+Up*3,f,.7f,1.5f,.7f,6);
                        }
                        continue;
                    }
                    float foundation=hill?p.y+26:16;
                    Solid(index%2==0?"152441":"212845",p+Up*((h-foundation)*.5f),f,26,h+foundation,34,1);
                    Solid(accent,p+Up*h,f,26.25f,.4f,34.3f,6);
                    Solid(Wall,p+Up*(h+2),f,15,4,20);
                    var front=p-outwards*13.2f;
                    if(glass)
                    {
                        for(int j=-1;j<=1;j++)
                            Solid(j==0?accent:Steel,front+Up*h*.5f+f*j*14,f,.5f,h,.55f,j==0?6:0);
                        Solid(Blue,p+Up*(h+9),f,.6f,17,.6f,6);
                    }
                    if(hill)
                    {
                        for(int j=0;j<3;j++)
                        {
                            Solid("492C45",p+Up*(h+j*3),f,29-6*j,1,37-7*j);
                            Solid(j==1?Honey:Coral,p+Up*(h+j*3+.62f),f,29-6*j,.22f,37-7*j,6);
                        }
                    }
                    Solid(Wall,front+Up*2,f,2,5.4f,34);
                    for(int j=-2;j<=2;j++)
                    {
                        var door=front+f*j*6.2f-outwards*1.13f;
                        Solid(market?"B8553B":"315678",door+Up*2.2f,f,.2f,3.9f,5.4f,7);
                        Solid(accent,door+Up*4.38f,f,3.8f,.36f,5.95f);
                        if(market) Solid(Honey,door+Up*3.55f-outwards*1.62f,f,.68f,1.18f,.68f,6);
                    }
                    Sign(signs[index%signs.Length],front+Up*6.7f-outwards*.74f,-outwards,.32f,accent);
                    if(index%2==0 || market)
                    {
                        var blade=front+Up*(market?10:12)-outwards*2.8f;
                        Solid(Wall,blade,f,5.9f,10,.48f);
                        Solid(accent,blade-outwards*2.91f,f,.24f,10,.6f,6);
                        for(int a=-1;a<=1;a+=2)
                            for(int j=-1;j<=1;j++)
                                Sign((hill?"INN":market?"JOY":glass?"LUX":"BAY")[1-j].ToString(),blade+Up*j*3+f*a*.33f,f*a,.27f,accent);
                    }
                }
                if(market && k%3==1)
                {
                    var mid=l.At(d)+Up*9;
                    Beam(mid-l.Side(d)*20+Up*3,mid,.08f,Wall);
                    Beam(mid,mid+l.Side(d)*20+Up*3,.08f,Wall);
                    for(int j=-6;j<=6;j++)
                    {
                        var lantern=mid+l.Side(d)*j*3+Up*(Mathf.Abs(j)*.45f-.48f);
                        Solid(j%2==0?Honey:Coral,lantern,f,.77f,1.03f,.78f,6);
                        Solid(Wall,lantern+Up*.56f,f,.68f,.14f,.68f);
                    }
                }
                if(hill && k%6==2)
                {
                    for(int j=-1;j<=1;j+=2)
                        Solid("A93139",l.Lane(d,15*j)+Up*6,f,1,15,1);
                    Solid("DE4237",l.At(d)+Up*11,f,36,1,.75f);
                    Solid(Wall,l.At(d)+Up*12,f,38,.66f,2);
                    Solid("DE4237",l.At(d)+Up*9,f,32,.4f,.6f);
                    Sign("RIDGE",l.At(d)+Up*10+f,f,.28f,Honey);
                    Sign("RIDGE",l.At(d)+Up*10-f,-f,.28f,Honey);
                }
            }
        }

        void Extras(Street e,Transform parent)
        {
            if(e.Level==Deck.Bypass) return;
            var l=e.Line;
            var props=new GameObject("Street furniture");
            props.transform.SetParent(parent,false);
            fine.Add(props);
            for(float d=139;d<l.Length-124;d+=18)
            {
                var f=l.Forward(d);
                for(int j=-1;j<=1;j+=2)
                {
                    var p=l.Lane(d,j*13.77f);
                    Solid(Steel,p+Up*.54f,f,.28f,1.08f,.63f);
                    Solid("C4D7EB",p+Up*.89f,f,.32f,.22f,.36f,6);
                    Stripe(Paint("101930"),l,d,d+1.4f,j*12.2f,.85f,.031f);
                    for(int n=0;n<6;n++)
                        Stripe(Paint(Steel),l,d+.23f*n,d+.23f*n+.07f,j*12.2f,.8f,.038f);
                }
            }
            Flush(props.transform,world);
        }

        static bool ClearForBlock(Vector3 pos)
        {
            foreach(var node in CityRoads.Nodes)
                if((new Vector2(pos.x-node.x,pos.z-node.z)).sqrMagnitude<165*165) return false;
            foreach(var link in CityRoads.Links)
                foreach(var sample in link.Line.Points)
                {
                    float dx=sample.x-pos.x,dz=sample.z-pos.z;
                    if(dx*dx+dz*dz<108*108) return false;
                }
            return true;
        }

        void Horizon()
        {
            var sky=Paint("152243",9);
            sky.Box(new Vector3(2200,0,460),Vector3.forward,12000*Vector3.one);
            var port=new GameObject("Outer harbour").transform;
            port.SetParent(streets,false);
            var east=Vector3.right;
            var north=Vector3.forward;
            // A continuous lower city below the deepest tunnel. Keep new structures
            // outside every road in plan view, even across different elevations.
            Solid("101C33",new Vector3(2260,-27,480),north,12500,2,11200);
            for(int block=0;block<4;block++)
            {
                var centre=new Vector3(block%2==0?1770:2700,0,block<2?870:0);
                for(int x=-2;x<=2;x++)
                    for(int z=-2;z<=2;z++)
                    {
                        var p=centre+new Vector3(81*x,0,75*z);
                        if(!ClearForBlock(p)) continue;
                        float h=10+(x*47+z*31+block*7+190)%48;
                        Solid("18223B",p+Up*(h*.5f-14),north,43,h+28,46,1);
                        Solid(Wall,p+Up*(h+3),north,32,6,35);
                        if((x+z)%3==0) Solid(Blue,p+Up*h,north,43.4f,.5f,46.4f,6);
                    }
            }
            Solid("142946",new Vector3(2300,-7,-1980),north,8400,1,2850,8);
            Solid("142946",new Vector3(5530,-7,1110),north,3800,1,3330,8);
            // A lit cable-stayed span across the bay.
            Solid(Steel,new Vector3(2160,27,-780),north,2600,5,27);
            Solid(Honey,new Vector3(2160,30,-780),north,2600,.75f,27.2f,6);
            for(int i=0;i<4;i++)
            {
                Vector3 p=new Vector3(1230+610*i,0,-780);
                Solid(Steel,p+Up*61,north,12,157,21);
                Solid(Blue,p+Up*124,north,13,3,22,6);
                for(int j=1;j<=9;j++)
                    foreach(int s in new[]{-1,1})
                        Beam(p+Up*(92+5*j),p+east*(s*j*30)+Up*30,.54f,Blue);
            }
            for(int i=0;i<7;i++)
            {
                Vector3 p=new Vector3(1550+235*i,0,-584);
                Solid("BA6236",p+Up*19,north,5,57,6);
                Solid(Honey,p+Up*41,north,83,3,4);
                Beam(p-east*40+Up*41,p+Up*56,1,Honey);
                Beam(p+east*40+Up*41,p+Up*56,1,Honey);
                Beam(p+Up*35-east*25,p+Up*16-east*25,.34f,Steel);
                Solid("883845",p+Up*13-east*25,north,13,5,5);
            }
            for(int i=0;i<108;i++)
            {
                float a=i*2.39996f;
                var offset=new Vector3(Mathf.Cos(a)*1420,0,Mathf.Sin(a)*1400);
                var p=new Vector3(2240,0,460)+offset;
                if(!ClearForBlock(p)) continue;
                float h=92+((i*59)%217);
                Solid(i%2==0?"192842":"222747",p+Up*(h*.5f-20),north,48,h+40,51,1);
                if(i%3==0) Solid(i%2==0?Pink:Blue,p+Up*h,north,48.5f,1.8f,51.5f,6);
            }
            Flush(port,world);
        }
    }

    public static class NightDistrict
    {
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
                default: throw new System.ArgumentException("Unknown road "+link);
            }
        }
        public static readonly string[] Names={"RIDGE HEIGHTS","NIGHT MARKET","GLASS MILE","SOUTH DOCKS","SKYWAY","FERRY TUNNEL",
            "OLD QUARTER","AKARI PASS","EAST HARBOUR","AIRPORT"};
    }
}
