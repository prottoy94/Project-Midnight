using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        sealed partial class MarketBuilder
        {
            // Lit words on a dark plate. Tall plates read from top to bottom.
            public void Neon4(Vector3 c,Vector3 n,float w,float h,string text,int rgb,bool both=false)=>
                Board(c,n,w,h,.3f,text,Neon,rgb,h>w*1.3f,both,rgb);
            public void Picture(Vector3 c,Vector3 n,float w,float h,int tint,int id)=>Show(c,n,w,h,tint,id);
        }

        static readonly int[] NeonInks={Cyan,Rose,Amber,Cyan,Rose,Violet,0xFF5A3C,0x4DF0C0};
        static readonly int[][] CyberSkins=
        {
            new[]{0x4A4448,0x36444A,0x544434,0x40464E,0x4C3E3C},new[]{0x1A2028,0x201A20,0x181E26},new[]{0x222C38,0x2A2A3A,0x1E3034},
            new[]{0x33485C,0x3C4660,0x2E4A56},new[]{0x5A4C38,0x44504E,0x54504A},new[]{0x2C2E3A,0x26323C},
            new[]{0x8C959E,0x767F8C,0x968C82,0x5C6876,0x86909C},new[]{0x2A3040,0x30283A,0x24363C}
        };
        // Signs of light that hang in the air. NeonAir draws them.
        readonly List<HoloSign> holograms=new List<HoloSign>();

        IEnumerable<int> Cyberpunk()
        {
            CyberGround();
            yield return 0;
            var cells=new Dictionary<(int,int),List<int>>();
            for(int i=0;i<CyberLayout.Plots.Count;i++)
            {
                var p=CyberLayout.Plots[i];
                var key=(Mathf.FloorToInt((p.At.x+2560)/236),Mathf.FloorToInt((p.At.z+2130)/236));
                if(!cells.TryGetValue(key,out var list)) cells[key]=list=new List<int>();
                list.Add(i);
            }
            var b=new CyberBuilder();var signs=new MarketBuilder(Lamps);
            var lettered=Kit.Tint("FFFFFF",24);
            void Done(Transform parent)
            {
                b.Build(parent,this);
                signs.shell.Build(parent,lettered,world,false,LargeLayer);
                signs.trim.Build(parent,lettered,world,false,SmallLayer);
                signs.Renew();
            }
            Transform Block(string name)
            {
                var parent=new GameObject(name).transform;
                parent.SetParent(streets,false);
                return parent;
            }
            foreach(var cell in cells)
            {
                int built=0;
                foreach(int i in cell.Value)
                {
                    CyberHouse(CyberLayout.Plots[i],b,signs);
                    if(++built%5==0) yield return 0;
                }
                Done(Block("Cyberpunk "+cell.Key.Item1+" "+cell.Key.Item2));
                yield return 0;
            }
            NeedleSpire(b,signs);Done(Block("Needle"));yield return 0;
            GreatHouse(b,signs);Done(Block("Great house"));yield return 0;
            TideRings(b);Done(Block("Tide rings"));yield return 0;
            DockYard(b);Walkways(b,signs);Done(Block("Walkways"));yield return 0;
            var line=CityRoads.Between(CyberLayout.Street[0],CyberLayout.Street[1]).Line;
            for(float m=122;m<line.Length-122;m+=212)
            {
                NeonStreet(line,m,Mathf.Min(m+212,line.Length-122),b,signs);
                Done(Block("Neon street "+(int)m));
                yield return 0;
            }
            foreach(var _ in NeonSky()) yield return 0;
        }

        // The made island: plates between the houses, a high seawall, and an open front on the bay.
        void CyberGround()
        {
            var b=new CyberBuilder();
            const int cuts=144;
            float[] parts={0,.16f,.32f,.48f,.62f,.75f,.87f,1};
            var gate=CityRoads.Between(CyberLayout.Causeway[0],CyberLayout.Causeway[1]).Line;
            for(int i=0;i<cuts;i++)
            {
                float g=i*360f/cuts,h=(i+1)*360f/cuts,rg=CyberLayout.Rim(g),rh=CyberLayout.Rim(h);
                for(int k=0;k+1<parts.Length;k++)
                {
                    if(k<2 && i%2==1) continue;
                    float h2=k<2?(i+2)*360f/cuts:h,r2=k<2?CyberLayout.Rim(h2):rh;
                    b.shell.Quad(CyberLayout.Around(g,rg*parts[k]+.05f),CyberLayout.Around(g,rg*parts[k+1]),CyberLayout.Around(h2,r2*parts[k+1]),CyberLayout.Around(h2,r2*parts[k]+.05f));
                    b.shell.Coat(0x2E3743,CyberBuilder.Plates);
                }
                Vector3 p=CyberLayout.Around(g,rg),q=CyberLayout.Around(h,rh),n=((p+q)*.5f-CyberLayout.Centre);
                n.y=0;n.Normalize();
                var mid=(p+q)*.5f;
                // An upright strip between two depths, seen from outside and from inside.
                void Strip(float o1,float y1,float o2,float y2,int rgb,int code,bool both=false)
                {
                    Vector3 a=p+n*o1,c=q+n*o1,d=p+n*o2,e=q+n*o2;
                    a.y=c.y=y1;d.y=e.y=y2;
                    b.shell.Quad(c,e,d,a,both);b.shell.Coat(rgb,code);
                    if(code==CyberBuilder.Pulse) { if(!both) throw new System.InvalidOperationException("A pulse needs two sides");b.shell.Run(i*42,i*42+42,0,1); }
                }
                float turn=(g+h)*.5f;
                gate.Nearest(new Vector3(mid.x,6,mid.z),out float gap);
                bool open=CyberLayout.Waterfront(turn);
                if(open || gap<38*38)
                {
                    Strip(0,-31,0,CyberLayout.Ground,0x3A4552,CyberBuilder.Sea);
                    Strip(-.02f,CyberLayout.Ground,-.02f,CyberLayout.Ground+1.1f,0x2C3642,CyberBuilder.Panel,true);
                    Strip(.03f,CyberLayout.Ground+.86f,.03f,CyberLayout.Ground+1.02f,i%2==0?Cyan:Rose,CyberBuilder.Pulse,true);
                    if(!open) continue;
                    if(i%2==0)
                    {
                        // Low lamps along the water, close enough to paint it.
                        var foot=mid-n*3;
                        CyberBuilder.Block(b.shell,0x222B36,CyberBuilder.Panel,foot+Up*2.6f,n,.3f,5.2f,.3f);
                        CyberBuilder.Block(b.shell,i%4==0?Cyan:Rose,CyberBuilder.Tube,foot+Up*3.4f+n*.2f,n,.16f,3.2f,.08f);
                        Lamps.Glow(foot+Up*4+n*4,Hex(i%4==0?Cyan:Rose),120,74);
                    }
                    continue;
                }
                const float top=16;
                Strip(4,-31,0,top,0x46525F,CyberBuilder.Sea);
                Strip(0,top,0,top+1.2f,0x2C3642,CyberBuilder.Panel,true);
                Strip(.05f,top+.9f,.05f,top+1.1f,Mathf.Repeat(turn-200,360)<70?Amber:turn>92 && turn<180?Alarm:Cyan,CyberBuilder.Pulse,true);
                // The walk on top of the wall, and the wall on the side of the city.
                Vector3 u=p-n*5,v=q-n*5;
                b.shell.Quad(u+Up*(top-u.y),p+Up*(top-p.y),q+Up*(top-q.y),v+Up*(top-v.y));b.shell.Coat(0x2E3743,CyberBuilder.Plates);
                b.shell.Quad(u,u+Up*(top-u.y),v+Up*(top-v.y),v);b.shell.Coat(0x3A4552,CyberBuilder.Sea);
                if(i%3!=0) continue;
                var side=Vector3.Cross(Up,n);
                CyberBuilder.Block(b.shell,0x3E4A56,CyberBuilder.Sea,mid+n*3-Up*(mid.y+7.5f),n,5,45,7);
                CyberBuilder.Block(b.shell,0x222B36,CyberBuilder.Panel,mid-n*2+Up*(top+2-mid.y),n,3.4f,4,3);
                CyberBuilder.Block(b.shell,Alarm,CyberBuilder.Tube,mid-n*2+Up*(top+4.3f-mid.y),n,.6f,.6f,.6f);
                CyberBuilder.Block(b.shell,0xCFE9FF,CyberBuilder.Tube,mid+n*6.6f+Up*(9-mid.y),n,.4f,9,.1f);
                Lamps.Glow(mid+n*10+Up*(8-mid.y),"A8DCFF",55,50);
            }
            var parent=new GameObject("Cyberpunk ground").transform;
            parent.SetParent(streets,false);
            b.Build(parent,this,false);
        }

        static int CyberSkin(CyberStyle style,int seed)
        {
            var list=CyberSkins[(int)style];
            return Skin(list[(seed*7+3)%list.Length],seed);
        }

        // Some houses wear armour or a honeycomb instead of the skin that is common in their street.
        static CyberStyle Dress(in CyberPlot p)
        {
            int k=(p.Seed*29+7)%100;
            switch(p.Style)
            {
                case CyberStyle.Hive:return k<14?CyberStyle.Cells:k<30?CyberStyle.Armour:CyberStyle.Hive;
                case CyberStyle.Corporate:return k<48?CyberStyle.Armour:CyberStyle.Corporate;
                case CyberStyle.Circuit:return k<30?CyberStyle.Cells:k<46?CyberStyle.Armour:CyberStyle.Circuit;
                case CyberStyle.Glass:return k<26?CyberStyle.Cells:k<46?CyberStyle.Armour:CyberStyle.Glass;
                case CyberStyle.Media:return k<20?CyberStyle.Armour:CyberStyle.Media;
                default:return k<24?CyberStyle.Armour:p.Style;
            }
        }

        void CyberHouse(CyberPlot p,CyberBuilder b,MarketBuilder signs)
        {
            var dice=new Dice(p.Seed*17+11);
            var style=Dress(p);
            b.Stand(p.At,p.Face,CyberSkin(style,p.Seed));
            float w=p.Width,d=p.Depth,h=CyberBuilder.Whole(style,p.Height);
            int ink=NeonInks[dice.Pick(8)],second=NeonInks[dice.Pick(8)];
            if(second==ink) second=ink==Cyan?Rose:Cyan;
            var form=new CyberForm(b,style,w,d,p.Row!=CyberRow.Infill,p.Seed,ink,second);
            switch(p.Row)
            {
                case CyberRow.Giant:CyberGiant(p,form,b,signs,w,h,ink,second,ref dice);return;
                case CyberRow.Street:CyberFront(p,style,form,b,signs,w,d,h,ink,second,ref dice);return;
            }
            form.Rise(0,h);
            form.Crown(h,dice.Between(7,h>60?24:12));
            if(p.Row!=CyberRow.Second || !dice.Chance(.34f)) return;
            // A large word near the roof line.
            bool tall=dice.Chance(.6f);
            int rgb=NeonInks[dice.Pick(8)];
            float x=tall?w*.22f:0,y=tall?Mathf.Max(20,h*.62f):h-9;
            if(!form.Front(x,y,out float z)) return;
            if(tall) signs.Neon4(b.P(x,y,z+.9f),p.Face,3.4f,Mathf.Min(20,h*.4f),CitySigns.Future[dice.Pick(20)],rgb);
            else signs.Neon4(b.P(0,y,z+.7f),p.Face,Mathf.Min(w*.7f,20),4.2f,CitySigns.Synth[dice.Pick(11)],rgb);
        }

        void CyberFront(CyberPlot p,CyberStyle style,CyberForm form,CyberBuilder b,MarketBuilder signs,float w,float d,float h,int ink,int second,ref Dice dice)
        {
            // How far the road lies above the ground here. Details go where a driver sees them.
            var line=CityRoads.Between(p.Road[0],p.Road[1]).Line;
            float metre=line.Nearest(new Vector3(p.At.x,line.At(line.Length*.5f).y,p.At.z),out _);
            float level=Mathf.Max(0,line.At(metre).y-CyberLayout.Ground);
            bool street=p.Road==CyberLayout.Street,deck=p.Road==CyberLayout.Deck,leg=w>CyberLayout.GateTo-CyberLayout.GateFrom-.5f && street;
            // Shops and halls keep the building line. Above them every house has a shape of its own.
            float foot=CyberBuilder.Whole(style,level+(street?dice.Between(11,25):dice.Between(4,13)));
            if(leg) form.Plain(h);
            else if(h<foot+11) form.Base(h);
            else { form.Base(foot);form.Rise(foot,h); }
            form.Crown(h,dice.Between(8,h>60?26:13));
            float roof=h;
            float eye=level+2,limit=h-3;
            if(style==CyberStyle.Hive || street && dice.Chance(.45f))
            {
                // Rooms that were added later: boxes that stand out of the wall.
                int pods=dice.Pick(5)+(style==CyberStyle.Hive?6:3);
                for(int k=0;k<pods;k++)
                {
                    float pw=dice.Between(2.4f,5),ph=dice.Between(2.6f,3.4f),x=dice.Between(-.5f,.5f)*(w-pw),y=eye+dice.Between(5,46),out1=dice.Between(.7f,1.7f);
                    if(y+ph>limit || !form.Front(x,y,out float front)) continue;
                    int[] coats={0x5A3020,0x2E4A4C,0x4A4E54,0x3A3040,0x5E5030};
                    b.Box(coats[dice.Pick(5)],CyberBuilder.Painted,x,y,front+out1*.5f-.1f,pw,ph,out1+.2f);
                    var c=b.P(x,y+.1f,front+out1+.02f);
                    var r=b.Side*(pw*.38f);var u=Up*(ph*.30f);
                    b.shell.Quad(c-r-u,c-r+u,c+r+u,c+r-u);
                    CyberBuilder.Glass(b.shell,k%4==0?Rose:k%4==1?0xFFC88A:k%4==2?0xFFB060:0x9FE8FF,p.Seed+k,pw*.76f,ph*.6f);
                    if(k%3==0) b.Box(second,CyberBuilder.Tube,x,y-ph*.5f-.06f,front+out1,pw,.10f,.10f);
                }
            }
            int pipes=style==CyberStyle.Plant?5:style==CyberStyle.Hive?2:street?1:0;
            for(int k=0;k<pipes;k++)
            {
                float x=dice.Between(-.46f,.46f)*w,r=dice.Between(.22f,style==CyberStyle.Plant?.8f:.4f),y1=Mathf.Min(limit,eye+dice.Between(12,60)),x1=x+dice.Between(-3,3);
                if(Mathf.Abs(x1)>w*.47f) x1=x;
                y1=Mathf.Min(y1,foot-1);
                if(y1<8 || !form.Front(x,y1-1,out float front) || !form.Front(x1,y1-1,out _)) continue;
                float bend=Mathf.Lerp(Mathf.Min(level,y1*.5f),y1,dice.Between(.3f,.7f));
                int coat=k%2==0?0x5E3420:0x48545C;
                b.shell.Limb(b.P(x,0,front+r),b.P(x,bend,front+r),r,r,7,coat,CyberBuilder.Painted,0);
                b.shell.Limb(b.P(x,bend,front+r),b.P(x1,bend+Mathf.Abs(x1-x)+.1f,front+r),r,r,7,coat,CyberBuilder.Painted,0);
                b.shell.Limb(b.P(x1,bend+Mathf.Abs(x1-x),front+r),b.P(x1,y1,front+r),r,r,7,coat,CyberBuilder.Painted,0);
            }
            if(style==CyberStyle.Corporate || style==CyberStyle.Armour)
                for(int k=0;k<5;k++)
                {
                    // Ribs that stand on the pavement and lean on the wall.
                    float x=(k-2)*w*.21f,top=Mathf.Min(foot,limit)-1;
                    if(!form.Front(x,top,out float front)) continue;
                    b.Bar(x,0,front+1.5f,x,top,front+.1f,.7f,0x1C2430,CyberBuilder.Panel);
                    if(k%2==1) b.Bar(x,level+1,front+1.72f,x,top,front+.52f,.16f,style==CyberStyle.Corporate?Alarm:ink,CyberBuilder.Tube);
                }
            for(int k=0;k<7;k++)
            {
                float x=dice.Between(-.45f,.45f)*w,y=eye+dice.Between(3,34);
                if(y<limit && form.Front(x,y,out float front)) b.Box(0x5C6670,CyberBuilder.Painted,x,y,front+.34f,1,.8f,.66f,true);
            }
            if(street)
            {
                // An awning with a line of light, and the glow of the shops on the pavement.
                float y=dice.Between(5.7f,6.6f),front=d*.5f;
                b.Box(0x2A3440,CyberBuilder.Panel,0,y,front+1.3f,w*.96f,.26f,2.6f);
                b.Box(ink,CyberBuilder.Tube,0,y,front+2.63f,w*.96f,.14f,.08f);
                Lamps.Glow(b.P(-w*.22f,4,front+2.4f),Hex(ink),30,21);
                Lamps.Glow(b.P(w*.25f,4,front+2.4f),Hex(second),26,20);
            }
            // Blades that stand out over the pavement, read from both directions.
            int blades=style==CyberStyle.Plant?0:street?2+dice.Pick(2):style==CyberStyle.Corporate?0:1+dice.Pick(2);
            for(int k=0;k<blades;k++)
            {
                float bw=dice.Between(1.5f,2.5f),bh=dice.Between(7,14),x=(k%2==0?-1:1)*w*(.46f-.12f*(k/2)),y=eye+(street?6.6f:4)+bh*.5f+k*dice.Between(3,8);
                if(y+bh*.5f>limit || !form.Front(x,y+bh*.3f,out float front) || !form.Front(x,y-bh*.3f,out float below)) continue;
                front=Mathf.Max(front,below);
                int rgb=NeonInks[dice.Pick(8)];
                signs.Neon4(b.P(x,y,front+bw*.5f+.5f),b.Side,bw,bh,CitySigns.Future[dice.Pick(20)],rgb,true);
                b.Box(0x2A333E,CyberBuilder.Panel,x,y+bh*.32f,front+.25f,.12f,.12f,.6f);b.Box(0x2A333E,CyberBuilder.Panel,x,y-bh*.32f,front+.25f,.12f,.12f,.6f);
                Lamps.Glow(b.P(x,y-bh*.2f,front+bw+1.5f),Hex(rgb),22,26);
            }
            bool screen=(street || deck) && w>19 && (style==CyberStyle.Media?dice.Chance(.55f):dice.Chance(.16f));
            if(screen)
            {
                float sh=dice.Between(9,15),sw=Mathf.Min(w*.74f,sh*1.7f),y=eye+dice.Between(12,20)+sh*.5f;
                float front=float.MinValue,back=float.MaxValue;
                bool whole=true;
                for(int k=0;k<6;k++)
                {
                    if(!form.Front((k%3-1)*sw*.46f,y+(k<3?-.46f:.46f)*sh,out float z)) { whole=false;break; }
                    front=Mathf.Max(front,z);back=Mathf.Min(back,z);
                }
                if(whole && y+sh*.5f<limit && front-back<2.6f)
                {
                    b.Box(0x141A22,CyberBuilder.Panel,0,y,front+1.05f,sw+1.4f,sh+1.4f,2.1f);
                    signs.Picture(b.P(0,y,front+2.14f),p.Face,sw,sh,ink,p.Seed);
                    b.Box(second,CyberBuilder.Tube,0,y-sh*.5f-.5f,front+2.14f,sw+1.2f,.18f,.08f);
                    Lamps.Glow(b.P(0,y,front+9),Hex(ink),70,46);
                }
            }
            else if(dice.Chance(deck?.4f:.24f) && roof>level+18 && form.Front(0,roof-9,out float crown))
                signs.Neon4(b.P(0,roof-9,crown+.8f),p.Face,Mathf.Min(w*.86f,17),3.2f,CitySigns.Synth[dice.Pick(11)],second);
        }

        // The towers that make the skyline. Each one has its own shape.
        int giants;
        void CyberGiant(CyberPlot p,CyberForm form,CyberBuilder b,MarketBuilder signs,float w,float h,int ink,int second,ref Dice dice)
        {
            form.Rise(0,h,giants++);
            form.Crown(h,dice.Between(24,56));
            // A wall of pictures where the front is flat, and a tall word on other shapes.
            float room=form.FlatTo-form.FlatFrom;
            if(room>26)
            {
                float sw=w*.62f,sh=Mathf.Min(room*.8f,sw*(p.Seed%2==0?1.4f:.62f)),y=form.FlatTo-3-sh*.5f;
                if(!form.Front(0,y,out float z)) return;
                for(int s=-1;s<=1;s+=2)
                {
                    b.Box(0x10151C,CyberBuilder.Panel,0,y,s*(z+.5f),sw+2,sh+2,.9f);
                    signs.Picture(b.P(0,y,s*(z+1.02f)),p.Face*s,sw,sh,ink,p.Seed+s);
                }
            }
            else if(form.Front(0,h*.30f,out float z))
                signs.Neon4(b.P(0,h*.30f,z+1.6f),p.Face,w*.20f,w*.20f*4.4f,CitySigns.Future[p.Seed%2==0?0:3],second);
        }

        // The needle: a twisted tower with a ring of light, seen from every road of the district.
        void NeedleSpire(CyberBuilder b,MarketBuilder signs)
        {
            const int sides=8,rows=42;
            float ground=CyberLayout.Ground,high=CyberBuilder.Whole(CyberStyle.Glass,CyberLayout.SpireHeight);
            var at=CyberLayout.Spire;
            b.Stand(at,Vector3.forward,Skin(0x2C3E54,404));
            float Radius(float t)=>Mathf.Lerp(33,11,Mathf.Pow(t,.8f))+7*Mathf.Pow(Mathf.Clamp01(1-t*7),2);
            Vector3 Corner(int s,float t)=>at+Quaternion.Euler(0,s*360f/sides+t*150,0)*Vector3.forward*Radius(t)+Up*(t*high);
            const int bays=9;
            int floors=Mathf.RoundToInt(high/3.9f);
            for(int k=0;k<rows;k++)
                for(int s=0;s<sides;s++)
                {
                    float t=k/(float)rows,u=(k+1f)/rows;
                    Vector3 p=Corner(s,t),q=Corner(s+1,t);
                    b.shell.Quad(q,Corner(s+1,u),Corner(s,u),p);
                    float v0=128*floors+1+t*floors,v1=128*floors+1+u*floors;
                    // Every second side is a wall of light.
                    b.shell.Grid(b.Skin,(s%2==0?5:3)*16+s,64*bays+1,65*bays+1,v0,v1,v1);
                    // A tube on every second corner winds up the tower.
                    if(s%2==0) CyberBuilder.Bar(b.shell,p+(p-at-Up*(p.y-at.y)).normalized*.3f,Corner(s,u)+(p-at-Up*(p.y-at.y)).normalized*.3f,1.3f,Mix(Rose,Cyan,u),CyberBuilder.Tube);
                }
            // Crown and mast.
            for(int s=0;s<sides;s++)
            {
                b.shell.Quad(at+Up*high,Corner(s,1),Corner(s+1,1),at+Up*(high+.02f),true);b.shell.Coat(0x1C242E,CyberBuilder.Panel);
                CyberBuilder.Bar(b.shell,Corner(s,1),at+Up*(high+34),.8f,s%2==0?Cyan:0x2C3642,s%2==0?CyberBuilder.Tube:CyberBuilder.Panel);
            }
            CyberBuilder.Bar(b.shell,at+Up*(high+20),at+Up*(high+78),1.1f,0x39434E,CyberBuilder.Panel);
            CyberBuilder.Block(b.shell,Alarm,CyberBuilder.Tube,at+Up*(high+79),Vector3.forward,2.2f,2.2f,2.2f);
            // Two rings on spokes.
            foreach(var (y,r,rgb,wide) in new[]{(300f,58f,Cyan,3.4f),(196f,50f,Rose,2.6f)})
            {
                const int cuts=56;
                Vector3 Ring(int k,float rr,float up)=>at+Quaternion.Euler(0,k*360f/cuts,0)*Vector3.forward*rr+Up*(y+up);
                for(int k=0;k<cuts;k++)
                {
                    CyberBuilder.Bar(b.shell,Ring(k,r,0),Ring(k+1,r,0),wide*1.7f,0x232D39,CyberBuilder.Panel,wide);
                    CyberBuilder.Bar(b.shell,Ring(k,r+wide*.87f,.3f),Ring(k+1,r+wide*.87f,.3f),.7f,rgb,CyberBuilder.Tube,1.1f);
                    CyberBuilder.Bar(b.shell,Ring(k,r-wide*.2f,-wide*.55f),Ring(k+1,r-wide*.2f,-wide*.55f),1.3f,rgb,CyberBuilder.Tube,.3f);
                    if(k%14==0) CyberBuilder.Bar(b.shell,Ring(k,Radius(y/high)-2,-8),Ring(k,r,0),1.8f,0x232D39,CyberBuilder.Panel,2.4f);
                }
            }
            // The foot is a round hall with steps.
            b.Stand(at,Vector3.forward,Skin(0x1C222C,405));
            foreach(var (r,low,top) in new[]{(50f,0f,11.7f),(43f,11.7f,19.5f)})
                for(int k=0;k<16;k++)
                {
                    Vector3 p=Quaternion.Euler(0,k*22.5f,0)*Vector3.forward*r,q=Quaternion.Euler(0,k*22.5f+22.5f,0)*Vector3.forward*r;
                    b.Wall(at+(p+q)*.5f,(p+q).normalized,Vector3.Distance(p,q),ground+low,ground+top,CyberStyle.Corporate,k%8,ground);
                    b.shell.Quad(at+Up*top,at+p+Up*top,at+q+Up*top,at+Up*(top+.01f));b.shell.Coat(0x242D38,CyberBuilder.Plates);
                    CyberBuilder.Bar(b.shell,at+p+Up*(top+.3f),at+q+Up*(top+.3f),.4f,low==0?Rose:Cyan,CyberBuilder.Tube);
                }
        }

        // A house of twelve floors stands across the street on two legs. The road runs below it.
        void GreatHouse(CyberBuilder b,MarketBuilder signs)
        {
            var line=CityRoads.Between(CyberLayout.Street[0],CyberLayout.Street[1]).Line;
            float mid=(CyberLayout.GateFrom+CyberLayout.GateTo)*.5f,deep=CyberLayout.GateTo-CyberLayout.GateFrom-.6f;
            var at=line.At(mid);
            float road=at.y-CyberLayout.Ground;
            b.Stand(new Vector3(at.x,CyberLayout.Ground,at.z),line.Forward(mid),CyberSkin(CyberStyle.Hive,77));
            float low=18,top=CyberBuilder.Whole(CyberStyle.Hive,88);
            b.Shaft(0,0,101,deep,low,top,CyberStyle.Hive);
            b.Box(0x1C242E,CyberBuilder.Girders,0,low-.5f,0,43.4f,1,deep);
            for(int k=0;k<6;k++)
            {
                float z=(k-2.5f)*7;
                int rgb=k%2==0?Rose:Cyan;
                b.Box(0x2A3440,CyberBuilder.Panel,0,low-1.4f,z,43,1.2f,.9f);
                b.Box(rgb,CyberBuilder.Tube,0,low-2.05f,z,40,.16f,.4f);
                for(int s=-1;s<=1;s+=2)
                {
                    b.Box(rgb,CyberBuilder.Tube,s*21.2f,low*.5f+1,z,.12f,low-5,.36f);
                    b.Box(0x2A3440,CyberBuilder.Panel,s*21.4f,low*.5f,z,.5f,low-1,1.2f);
                }
                for(int s=-1;s<=1;s+=2) Lamps.Street(b.P(s*6.5f,low-2.3f,z),at.y,k%2==0?"FF62B4":"62D8FF",58,38);
            }
            // Stacked balconies, tanks and pipes on both fronts, around a great picture.
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*deep*.5f;
                var face=b.Face*s;
                b.Box(0x10151C,CyberBuilder.Panel,0,55,z+s*1,46,28,2);
                signs.Picture(b.P(0,55,z+s*2.04f),face,43,25,s<0?Rose:Cyan,s<0?91:58);
                b.Box(s<0?Cyan:Rose,CyberBuilder.Tube,0,40.4f,z+s*2.06f,46,.4f,.12f);b.Box(s<0?Cyan:Rose,CyberBuilder.Tube,0,69.6f,z+s*2.06f,46,.4f,.12f);
                signs.Neon4(b.P(0,29,z+s*1.1f),face,26,8,"不夜城",s<0?Amber:Cyan);
                for(int j=-1;j<=1;j+=2)
                {
                    signs.Neon4(b.P(j*31,47,z+s*1.1f),face,5.4f,30,j*s<0?"電脳都市":"空中都市",j<0?Rose:Cyan);
                    b.Box(0xFFC629,CyberBuilder.Tube,j*22,low-1,z+s*.4f,.6f,2,.2f);
                    b.shell.Limb(b.P(j*24.6f,0,z+s*.9f),b.P(j*24.6f,86,z+s*.9f),.8f,.8f,8,0x5E3420,CyberBuilder.Painted,0);
                }
                b.Box(0xE8A21C,CyberBuilder.Painted,0,low+.6f,z+s*.35f,43,2.2f,.5f);
                b.Box(0xFFC629,CyberBuilder.Tube,0,low-.4f,z+s*.5f,43,.22f,.12f);
                Lamps.Glow(b.P(0,48,z+s*14),s<0?"FF6AA8":"7DEBFF",260,90);
                Lamps.Glow(b.P(0,26,z+s*8),s<0?"FFC46A":"7DEBFF",110,50);
            }
            // A bridge with a word joins the tops of both legs.
            for(int k=0;k<3;k++) b.Bar(-24,96+k*3,0,24,96+k*3,0,1.1f,0x2A3440,CyberBuilder.Panel);
            for(int k=0;k<9;k++) b.Bar((k-4.5f)*5.2f,96,0,(k-3.5f)*5.2f,102,0,.5f,0x2A3440,CyberBuilder.Panel);
        }

        // Three great rings stand in the sea beside the eastern road, and the air traffic flies through them.
        void TideRings(CyberBuilder b)
        {
            const int cuts=56;
            for(int n=0;n<CyberLayout.Rings.Count;n++)
            {
                var (at,f)=CyberLayout.Rings[n];
                float r=CyberLayout.RingRadius;
                var side=Vector3.Cross(Up,f);
                int tone=n==1?Rose:Cyan,second=n==1?Cyan:Violet;
                Vector3 On(int k,float rr) { float g=k*Mathf.PI*2/cuts;return at+(side*Mathf.Cos(g)+Up*Mathf.Sin(g))*rr; }
                for(int k=0;k<cuts;k++)
                {
                    if(On(k,r).y<-14 && On(k+1,r).y<-14) continue;
                    CyberBuilder.Bar(b.shell,On(k,r),On(k+1,r),9,0x232D39,CyberBuilder.Panel,7);
                    CyberBuilder.Bar(b.shell,On(k,r-3.7f),On(k+1,r-3.7f),2.2f,tone,CyberBuilder.Tube,.4f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        CyberBuilder.Bar(b.shell,On(k,r-1.6f)+f*(s*4.55f),On(k+1,r-1.6f)+f*(s*4.55f),.25f,tone,CyberBuilder.Tube,.9f);
                        if(k%4<2) CyberBuilder.Bar(b.shell,On(k,r+2)+f*(s*4.55f),On(k+1,r+2)+f*(s*4.55f),.25f,second,CyberBuilder.Tube,.5f);
                    }
                    if(k%7==0) CyberBuilder.Block(b.shell,0x1C242E,CyberBuilder.Panel,On(k,r+1),f,12,12,15);
                }
                CyberBuilder.Block(b.shell,Alarm,CyberBuilder.Tube,at+Up*(r+8),f,1.6f,1.6f,1.6f);
                for(int s=-1;s<=1;s+=2)
                {
                    // The feet, with a lamp at the waterline.
                    var foot=new Vector3(at.x,0,at.z)+side*(s*Mathf.Sqrt(r*r-at.y*at.y));
                    CyberBuilder.Block(b.shell,0x333E4C,CyberBuilder.Sea,foot-Up*13,f,26,38,30);
                    CyberBuilder.Block(b.shell,tone,CyberBuilder.Tube,foot+Up*4.4f,f,26.4f,.4f,30.4f);
                }
            }
        }

        // Flare stacks, round tanks and conveyors on the west side.
        void DockYard(CyberBuilder b)
        {
            foreach(var at in CyberLayout.Stacks)
            {
                b.Stand(at,(CyberLayout.Centre-at).normalized);
                b.shell.Limb(at,at+Up*52,4.4f,3.2f,12,0x5A4C40,CyberBuilder.Painted,0);
                b.shell.Limb(at+Up*52,at+Up*118,3.2f,2.2f,12,0x5A4C40,CyberBuilder.Painted,52);
                for(int k=0;k<5;k++)
                {
                    float y=24+k*22,r=Mathf.Lerp(4.4f,2.4f,y/118);
                    for(int s=0;s<12;s++)
                    {
                        Vector3 p=Quaternion.Euler(0,s*30,0)*Vector3.forward*(r+1.1f),q=Quaternion.Euler(0,s*30+30,0)*Vector3.forward*(r+1.1f);
                        CyberBuilder.Bar(b.shell,at+p+Up*y,at+q+Up*y,.3f,k%2==0?Amber:0x39434E,k%2==0?CyberBuilder.Tube:CyberBuilder.Panel);
                    }
                }
                for(int s=0;s<4;s++) b.Bar(Mathf.Cos(s*1.571f+.785f)*8.6f,0,Mathf.Sin(s*1.571f+.785f)*8.6f,Mathf.Cos(s*1.571f+.785f)*3.4f,96,Mathf.Sin(s*1.571f+.785f)*3.4f,.6f,0x3C464E,CyberBuilder.Painted);
                b.Box(Alarm,CyberBuilder.Tube,0,118.4f,2.4f,.9f,.9f,.9f);
                Lamps.Glow(at+Up*14+b.Face*10,"FFB45C",150,80);
            }
        }

        void Walkways(CyberBuilder b,MarketBuilder signs)
        {
            foreach(var bridge in CyberLayout.Bridges)
            {
                var along=bridge.To-bridge.From;
                // Both ends reach into the houses, whatever shape these have.
                float length=along.magnitude+13;
                int rgb=NeonInks[(bridge.Seed*3+1)%8];
                // Face looks along the road, and the walkway runs across it.
                b.Stand((bridge.From+bridge.To)*.5f,Vector3.Cross(along,Up));
                float t=bridge.Tall,z=bridge.Wide*.5f;
                b.Box(0x242E3A,CyberBuilder.Panel,0,.35f,0,length,.7f,bridge.Wide);
                b.Box(0x242E3A,CyberBuilder.Panel,0,t-.3f,0,length,.6f,bridge.Wide+.4f);
                for(int s=-1;s<=1;s+=2)
                {
                    var c=b.P(0,t*.5f+.05f,s*z);
                    var r=(s>0?b.Side:-b.Side);
                    int panes=Mathf.CeilToInt(length/6.2f);
                    for(int k=0;k<panes;k++)
                    {
                        Vector3 u=c+r*((k/(float)panes-.5f)*length),v=c+r*(((k+1f)/panes-.5f)*length),h=Up*(t*.5f-.6f);
                        b.shell.Quad(u-h,u+h,v+h,v-h);
                        CyberBuilder.Glass(b.shell,bridge.Seed%3==0?0xFFC080:bridge.Seed%3==1?0x9AE6FF:0xD0B4FF,k*7+bridge.Seed,Mathf.Max(5.6f,length/panes),t-1.2f);
                    }
                    for(int k=0;k<=panes;k++) b.Box(0x242E3A,CyberBuilder.Panel,(k/(float)panes-.5f)*length,t*.5f,s*(z+.06f),.3f,t,.3f);
                    b.Box(rgb,CyberBuilder.Tube,0,.1f,s*(z+.04f),length,.18f,.12f);
                    if(t>5) signs.Neon4(b.P(0,t+1.5f,s*(z-.2f)),b.Face*s,11,2.2f,CitySigns.Synth[(bridge.Seed+(s+1)/2)%11],rgb);
                }
                b.shell.Quad(b.P(-length*.5f,-.01f,-z),b.P(length*.5f,-.01f,-z),b.P(length*.5f,-.01f,z),b.P(-length*.5f,-.01f,z),true);
                b.shell.Coat(0x242E3A,CyberBuilder.Girders);
                Lamps.Glow(b.P(0,-2.5f,0),Hex(rgb),60,44);
            }
        }

        // Life on the pavement: machines, kiosks, crates, vents with steam, and cables overhead.
        void NeonStreet(RoadLine line,float from,float to,CyberBuilder b,MarketBuilder signs)
        {
            const float walk=.14f;
            for(int side=-1;side<=1;side+=2)
                for(float m=from+3;m<to-3;m+=7.4f)
                {
                    var dice=new Dice((int)(m*13)+side*7);
                    var inward=line.Side(m)*-side;
                    b.Stand(line.Lane(m,side*18.4f)+Up*walk,inward);
                    int rgb=NeonInks[dice.Pick(8)];
                    void Face(int tone,float x,float y,float z,float w,float h,int id)
                    {
                        var c=b.P(x,y,z);Vector3 r=b.Side*(w*.5f),u=Up*(h*.5f);
                        b.shell.Quad(c-r-u,c-r+u,c+r+u,c+r-u);CyberBuilder.Glass(b.shell,tone,id,w,h);
                    }
                    switch(dice.Pick(7))
                    {
                        case 0:case 1:
                        {
                            // Vending machines in a row.
                            int n=2+dice.Pick(3);
                            for(int k=0;k<n;k++)
                            {
                                float x=(k-(n-1)*.5f)*1.22f;
                                int tone=NeonInks[dice.Pick(8)];
                                b.Box(0x2A3440,CyberBuilder.Painted,x,1.05f,-1.4f,1.14f,2.1f,.9f);
                                Face(tone,x,1.22f,-.94f,.98f,1.5f,k*5+(int)m);
                                b.Box(tone,CyberBuilder.Tube,x,2.14f,-1.2f,1.1f,.07f,.5f);
                            }
                            Lamps.Glow(b.P(0,1.5f,.4f),Hex(rgb),9,12);
                            break;
                        }
                        case 2:
                            // A kiosk under a round roof.
                            b.Box(0x26303C,CyberBuilder.Panel,0,.55f,-.6f,3.2f,1.1f,2);
                            b.Box(0x26303C,CyberBuilder.Panel,0,3,-.6f,4,.24f,3);
                            for(int s=-1;s<=1;s+=2) b.Box(0x26303C,CyberBuilder.Panel,s*1.5f,2,-1.4f,.16f,2,.16f);
                            Face(0xFFC98A,0,1.95f,-1.3f,2.8f,1.5f,(int)m);
                            b.Box(rgb,CyberBuilder.Tube,0,3,.93f,4,.12f,.06f);
                            signs.Neon4(b.P(0,3.75f,.2f),inward,2.6f,1.1f,CitySigns.Future[dice.Pick(3)*3],rgb);
                            Lamps.Glow(b.P(0,2.4f,1),"FFC98A",16,15);
                            break;
                        case 3:
                            // Vent with steam.
                            b.Box(0x3A444E,CyberBuilder.Painted,0,.5f,0,1.7f,1,1.7f);
                            b.shell.Limb(b.P(0,1,0),b.P(0,2.6f,0),.5f,.5f,9,0x5E3420,CyberBuilder.Painted,0);
                            b.Box(0x1A1210,CyberBuilder.Painted,0,2.56f,0,.68f,.04f,.68f);
                            Vents.Add((b.P(0,2.5f,0),inward));
                            break;
                        case 4:
                            for(int k=0;k<4;k++)
                            {
                                float s=dice.Between(.6f,1.1f);
                                b.Box(new[]{0x5A3020,0x2E4A4C,0x5E5030,0x4A4E54}[dice.Pick(4)],CyberBuilder.Painted,dice.Between(-2,2),s*.5f+(k==3?1:0),dice.Between(-1.3f,.4f),s*1.2f,s,s,true);
                            }
                            break;
                        case 5:
                            // A box of plants under a grow lamp.
                            b.Box(0x26303C,CyberBuilder.Panel,0,.4f,0,3.4f,.8f,1.3f);
                            b.Box(0x173A2A,CyberBuilder.Painted,0,1.1f,0,3,.8f,.9f);
                            b.Box(0x26303C,CyberBuilder.Panel,-1.6f,1.6f,0,.1f,2.4f,.1f);b.Box(0x26303C,CyberBuilder.Panel,1.6f,1.6f,0,.1f,2.4f,.1f);
                            b.Box(Rose,CyberBuilder.Tube,0,2.7f,0,3.2f,.10f,.16f);
                            Lamps.Glow(b.P(0,2.3f,0),"FF5DAA",10,12);
                            break;
                        default:
                            // A tall screen on one foot.
                            b.Box(0x1C242E,CyberBuilder.Panel,0,2.3f,0,.4f,4.6f,2.3f);
                            for(int s=-1;s<=1;s+=2) signs.Picture(b.P(s*.23f,2.6f,0),b.Side*s,2,3.6f,rgb,(int)m+s);
                            b.Box(rgb,CyberBuilder.Tube,0,4.66f,0,.44f,.1f,2.36f);
                            Lamps.Glow(b.P(0,2.4f,1.6f),Hex(rgb),14,16);
                            break;
                    }
                }
            // Mist that lies on the street and takes the colour of the signs.
            for(float m=from+20;m<to;m+=46) Vapours.Add((line.Lane(m,Mathf.Sin(m*.7f)*9)+Up*2.6f,15,.32f,1));
            // Cables from house to house with lamps and small signs.
            for(float m=from+11;m<to-8;m+=23)
            {
                if(m>CyberLayout.GateFrom-14 && m<CyberLayout.GateTo+14) continue;
                var dice=new Dice((int)(m*7)+3);
                float skew=dice.Between(-9,9),y1=dice.Between(12.5f,19),y2=dice.Between(12.5f,19);
                Vector3 a=line.Lane(m-skew,-21.2f)+Up*y1,c=line.Lane(m+skew,21.2f)+Up*y2,last=a;
                bool lit=dice.Chance(.5f);
                for(int k=1;k<=12;k++)
                {
                    float t=k/12f;
                    var next=Vector3.Lerp(a,c,t)-Up*(4*t*(1-t)*2.2f);
                    CyberBuilder.Bar(b.trim,last,next,.06f,0x12161C,CyberBuilder.Panel);
                    if(lit && k<12) CyberBuilder.Block(b.trim,NeonInks[(k+(int)m)%8],CyberBuilder.Tube,next-Up*.26f,line.Forward(m),.26f,.40f,.26f);
                    last=next;
                }
            }
        }
    }
}
