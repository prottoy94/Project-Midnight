using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // Sprays of leaves for every tree. The game draws them once when it starts,
    // so there is no picture to download or to license.
    // Red is coverage, green is light, blue and alpha are the lean of the leaf.
    public static class LeafSheet
    {
        public const int Broad=0,Fine=1,Blossom=2,Maple=3,Bamboo=4,BroadB=5,Shrub=6,BlossomB=7;
        public const int Columns=4,Rows=2,Cell=512;
        static Texture2D sheet;

        public static void Prepare()
        {
            if(sheet || SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null) return;
            const int width=Columns*Cell,height=Rows*Cell;
            sheet=new Texture2D(width,height,TextureFormat.RGBA32,true,true)
                {name="Leaf sprays",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2,hideFlags=HideFlags.HideAndDontSave};
            var cells=new Color32[Columns*Rows][];
            var share=new float[cells.Length];
            for(int i=0;i<cells.Length;i++) { cells[i]=Draw(i);share[i]=Coverage(cells[i],1); }
            for(int mip=0,size=Cell;size>=4;mip++,size/=2)
            {
                var all=new Color32[Columns*size*Rows*size];
                for(int i=0;i<cells.Length;i++)
                {
                    // Smaller copies keep the same share of leaves, so a tree does
                    // not grow thinner with distance.
                    float gain=1;
                    if(mip>0)
                    {
                        cells[i]=Halve(cells[i],size*2);
                        float low=.5f,high=6;
                        for(int step=0;step<9;step++)
                        {
                            gain=(low+high)*.5f;
                            if(Coverage(cells[i],gain)>share[i]) high=gain; else low=gain;
                        }
                    }
                    int ox=i%Columns*size,oy=i/Columns*size;
                    for(int y=0;y<size;y++)
                        for(int x=0;x<size;x++)
                        {
                            var c=cells[i][y*size+x];
                            c.r=(byte)Mathf.Min(255,c.r*gain);
                            all[(oy+y)*Columns*size+ox+x]=c;
                        }
                }
                sheet.SetPixels32(all,mip);
            }
            for(int mip=8;mip<sheet.mipmapCount;mip++)
                sheet.SetPixels32(new Color32[Mathf.Max(1,width>>mip)*Mathf.Max(1,height>>mip)],mip);
            sheet.Apply(false,true);
            Shader.SetGlobalTexture("_LeafSheet",sheet);
        }

        public static float Coverage(Color32[] cell,float gain)
        {
            int count=0;
            foreach(var c in cell) if(c.r*gain>=127.5f) count++;
            return count/(float)cell.Length;
        }

        static Color32[] Halve(Color32[] from,int size)
        {
            int half=size/2;
            var to=new Color32[half*half];
            for(int y=0;y<half;y++)
                for(int x=0;x<half;x++)
                {
                    Color32 a=from[2*y*size+2*x],b=from[2*y*size+2*x+1],c=from[(2*y+1)*size+2*x],d=from[(2*y+1)*size+2*x+1];
                    to[y*half+x]=new Color32((byte)((a.r+b.r+c.r+d.r)/4),(byte)((a.g+b.g+c.g+d.g)/4),(byte)((a.b+b.b+c.b+d.b)/4),(byte)((a.a+b.a+c.a+d.a)/4));
                }
            return to;
        }

        public static Color32[] Draw(int kind)
        {
            var p=new Color32[Cell*Cell];
            for(int i=0;i<p.Length;i++) p[i]=new Color32(0,120,128,128);
            var dice=new Dice(kind*977+13);
            const float mid=Cell*.5f;
            // The outline of the spray is uneven, never a disc.
            float wa=dice.Next()*6.28f,wb=dice.Next()*6.28f;
            float Edge(float g)=>Cell*(.40f+.040f*Mathf.Sin(3*g+wa)+.030f*Mathf.Sin(7*g+wb));
            Vector2 Spot(float power)
            {
                float g=dice.Next()*Mathf.PI*2,r=Mathf.Pow(dice.Next(),power)*Edge(g);
                return new Vector2(mid+Mathf.Cos(g)*r,mid+Mathf.Sin(g)*r);
            }
            var stem=new Vector2(mid,Cell*.07f);
            if(kind==Bamboo)
            {
                // Narrow leaves that hang from thin twigs.
                for(int i=0;i<11;i++)
                {
                    var tip=new Vector2(dice.Between(.12f,.88f)*Cell,dice.Between(.45f,.92f)*Cell);
                    Twig(p,stem,tip,2.2f,.25f);
                    for(int j=0;j<20;j++)
                    {
                        var at=Vector2.Lerp(stem,tip,dice.Between(.25f,1));
                        float g=-Mathf.PI*.5f+dice.Between(-1.15f,1.15f);
                        Leaf(p,at+new Vector2(Mathf.Cos(g),Mathf.Sin(g))*24,g,dice.Between(27,43),dice.Between(4.0f,6.4f),Light(i*20+j,220),ref dice);
                    }
                }
                return p;
            }
            bool flowers=kind==Blossom || kind==BlossomB;
            int twigs=flowers?11:kind==Shrub?6:13;
            var ends=new Vector2[twigs];
            for(int i=0;i<twigs;i++)
            {
                ends[i]=Spot(.45f);
                Twig(p,stem,Vector2.Lerp(stem,ends[i],.55f)+new Vector2(dice.Between(-26,26),dice.Between(-10,26)),4.2f,.20f);
                Twig(p,Vector2.Lerp(stem,ends[i],.5f),ends[i],2.4f,.24f);
            }
            int leaves=kind==Fine?760:kind==Shrub?560:kind==Maple?170:kind==Blossom?330:kind==BlossomB?235:kind==Broad?330:300;
            for(int i=0;i<leaves;i++)
            {
                // Leaves gather around the twigs, with gaps between the groups.
                var home=ends[dice.Pick(twigs)];
                var at=dice.Chance(.62f)?home+new Vector2(dice.Between(-1,1)+dice.Between(-1,1),dice.Between(-1,1)+dice.Between(-1,1))*(Cell*.062f):Spot(.62f);
                float reach=(at-new Vector2(mid,mid)).magnitude;
                float limit=Edge(Mathf.Atan2(at.y-mid,at.x-mid));
                if(reach>limit) at=new Vector2(mid,mid)+(at-new Vector2(mid,mid))*(limit/reach*dice.Between(.82f,1));
                float light=Light(i,leaves),way=Mathf.Atan2(at.y-stem.y,at.x-stem.x)+dice.Between(-1.25f,1.25f);
                switch(kind)
                {
                    case Fine:Leaf(p,at,way,dice.Between(8.5f,13.5f),dice.Between(4.2f,6.4f),light,ref dice);break;
                    case Shrub:
                        if(i%9==0) Flower(p,at,dice.Between(7,10),Mathf.Min(1,light+.35f),ref dice);
                        else Leaf(p,at,way,dice.Between(10,15),dice.Between(4.6f,6.6f),light,ref dice);
                        break;
                    case Maple:Star(p,at,way,dice.Between(19,30),light,ref dice);break;
                    case Blossom:case BlossomB:Flower(p,at,dice.Between(11,17),Mathf.Lerp(.45f,1,light),ref dice);break;
                    case BroadB:Leaf(p,at,way,dice.Between(17,27),dice.Between(8.5f,12),light,ref dice);break;
                    default:Leaf(p,at,way,dice.Between(15,24),dice.Between(6.2f,9),light,ref dice);break;
                }
            }
            return p;
        }

        // Later leaves lie on top and catch more light.
        static float Light(int i,int count)=>Mathf.Lerp(.34f,.90f,i/(float)count);

        static void Put(Color32[] p,int x,int y,float cover,float light,float leanX,float leanY)
        {
            if(cover<=0 || x<5 || y<5 || x>=Cell-5 || y>=Cell-5) return;
            int i=y*Cell+x;
            var c=p[i];
            cover=Mathf.Min(1,cover);
            c.r=(byte)Mathf.Max(c.r,cover*255);
            c.g=(byte)Mathf.Lerp(c.g,Mathf.Clamp01(light)*255,cover);
            c.b=(byte)Mathf.Lerp(c.b,Mathf.Clamp01(leanX*.5f+.5f)*255,cover);
            c.a=(byte)Mathf.Lerp(c.a,Mathf.Clamp01(leanY*.5f+.5f)*255,cover);
            p[i]=c;
        }

        static void Leaf(Color32[] p,Vector2 at,float way,float half,float wide,float light,ref Dice dice)
        {
            float cos=Mathf.Cos(way),sin=Mathf.Sin(way);
            light*=dice.Between(.80f,1.18f);
            float lx=dice.Between(-.8f,.8f),ly=dice.Between(-.5f,.8f);
            int r=Mathf.CeilToInt(half)+1;
            for(int y=-r;y<=r;y++)
                for(int x=-r;x<=r;x++)
                {
                    float px=Mathf.Round(at.x)+x-at.x,py=Mathf.Round(at.y)+y-at.y;
                    float u=(px*cos+py*sin)/half,v=-px*sin+py*cos;
                    if(u<=-1 || u>=1) continue;
                    // Widest near the stalk, pointed at the tip.
                    float edge=wide*Mathf.Pow(1-u*u,.75f)*(1-.32f*u);
                    float cover=edge-Mathf.Abs(v)+.5f;
                    if(cover<=0) continue;
                    float rib=1-.22f*Mathf.Exp(-v*v*.9f),fold=v>0?1.07f:.93f;
                    Put(p,Mathf.RoundToInt(at.x)+x,Mathf.RoundToInt(at.y)+y,cover,light*rib*fold,lx-(v>0?sin:-sin)*.3f,ly+(v>0?cos:-cos)*.3f);
                }
        }

        static void Star(Color32[] p,Vector2 at,float way,float size,float light,ref Dice dice)
        {
            // Five narrow lobes that share one lean.
            var same=dice;
            for(int i=0;i<5;i++)
            {
                float g=way+(i-2)*.72f,half=size*(i==2?.52f:i==1 || i==3?.47f:.34f);
                var d=same;
                Leaf(p,at+new Vector2(Mathf.Cos(g),Mathf.Sin(g))*half*.82f,g,half,size*.13f,light,ref d);
            }
            dice.Next();dice.Next();dice.Next();
        }

        static void Flower(Color32[] p,Vector2 at,float size,float light,ref Dice dice)
        {
            float turn=dice.Next()*6.28f,lx=dice.Between(-.7f,.7f),ly=dice.Between(-.5f,.8f);
            light*=dice.Between(.86f,1.10f);
            int r=Mathf.CeilToInt(size)+1;
            for(int y=-r;y<=r;y++)
                for(int x=-r;x<=r;x++)
                {
                    float d=Mathf.Sqrt(x*x+y*y),g=Mathf.Atan2(y,x)+turn;
                    float petal=Mathf.Abs(Mathf.Cos(g*2.5f));
                    float cover=size*(.52f+.48f*Mathf.Sqrt(petal))-d+.5f;
                    if(cover<=0) continue;
                    // A darker eye, and petals that brighten outwards.
                    float tone=light*Mathf.Lerp(.46f,1,Mathf.Clamp01(d/(size*.42f)))*(.86f+.14f*petal);
                    Put(p,Mathf.RoundToInt(at.x)+x,Mathf.RoundToInt(at.y)+y,cover,tone,lx,ly);
                }
        }

        static void Twig(Color32[] p,Vector2 a,Vector2 b,float wide,float light)
        {
            int steps=Mathf.CeilToInt((b-a).magnitude);
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)Mathf.Max(1,steps);
                var at=Vector2.Lerp(a,b,t);
                float half=Mathf.Lerp(wide,wide*.45f,t)*.5f;
                int r=Mathf.CeilToInt(half)+1;
                for(int y=-r;y<=r;y++)
                    for(int x=-r;x<=r;x++)
                        Put(p,Mathf.RoundToInt(at.x)+x,Mathf.RoundToInt(at.y)+y,half-Mathf.Sqrt(x*x+y*y)+.5f,light,0,0);
            }
        }
    }

    internal sealed partial class QuayStreets
    {
        sealed partial class MarketBuilder
        {
            const int Sprig=56,Bark=57;

            // The habit of one kind of tree, in metres for a tree of size one.
            readonly struct Habit
            {
                public readonly float Fork,Height,Spread,Rise,Card;
                public readonly int Limbs,Leaf,LeafB,Skin;
                public readonly int[] Greens;
                public Habit(float fork,float height,float spread,float rise,float card,int limbs,int leaf,int leafB,int skin,params int[] greens)
                {
                    Fork=fork;Height=height;Spread=spread;Rise=rise;Card=card;Limbs=limbs;Leaf=leaf;LeafB=leafB;Skin=skin;Greens=greens;
                }
            }
            // A vase of rising limbs, a round evergreen, a broad fig, a slim young
            // tree, a cherry and a maple.
            static readonly Habit Avenue=new Habit(2.5f,7.6f,2.7f,1.15f,1.55f,6,LeafSheet.Broad,LeafSheet.BroadB,0x6E6256,0x5C7F3C,0x6B8B42,0x537638,0x7A9448);
            // The same tree with its lower limbs cut, so that cars pass beside it.
            static readonly Habit Pruned=new Habit(3.9f,8.6f,1.9f,1.35f,1.35f,6,LeafSheet.Broad,LeafSheet.BroadB,0x6E6256,0x5C7F3C,0x6B8B42,0x537638,0x44693A);
            static readonly Habit Evergreen=new Habit(2.2f,6.3f,2.7f,.85f,1.45f,6,LeafSheet.Fine,LeafSheet.Broad,0x5E5348,0x44693A,0x3D6236,0x55753C);
            static readonly Habit Fig=new Habit(1.9f,7.0f,4.3f,.55f,1.95f,8,LeafSheet.Fine,LeafSheet.Fine,0x675B4E,0x40643A,0x4A6E3C,0x385A34);
            static readonly Habit Young=new Habit(2.3f,5.6f,1.45f,1.5f,1.15f,5,LeafSheet.BroadB,LeafSheet.Broad,0x7A7062,0x7C9A48,0x8AA24A,0x6D8E44);
            static readonly Habit Cherry=new Habit(1.5f,4.9f,3.0f,.72f,1.5f,7,LeafSheet.Blossom,LeafSheet.BlossomB,0x4A3B34);
            static readonly Habit Acer=new Habit(1.5f,5.0f,2.8f,.66f,1.5f,7,LeafSheet.Maple,LeafSheet.Maple,0x54483E);

            static Vector3 Flat(float g)=>new Vector3(Mathf.Cos(g),0,Mathf.Sin(g));
            static int Shade(int rgb,float k)
            {
                int Part(int shift)=>Mathf.Clamp(Mathf.RoundToInt((rgb>>shift&255)*k),0,255);
                return Part(16)<<16|Part(8)<<8|Part(0);
            }

            // Several sprays around one point. Their stems turn towards the trunk.
            void Puff(Vector3 at,float radius,float card,int count,Vector3 heart,float spread,in Habit h,int[] greens,ref Dice dice)
            {
                for(int i=0;i<count;i++)
                {
                    var off=new Vector3(dice.Between(-1,1),dice.Between(-.8f,.8f),dice.Between(-1,1))*radius;
                    var c=at+off;
                    var way=(c-heart).normalized+new Vector3(dice.Between(-.7f,.7f),dice.Between(-.35f,.55f),dice.Between(-.7f,.7f));
                    way.Normalize();
                    var other=new Vector3(dice.Between(-1,1),dice.Between(-.45f,.45f),dice.Between(-1,1));
                    var across=Vector3.Cross(way,other);
                    if(across.sqrMagnitude<.01f) across=Vector3.Cross(way,Vector3.right+Vector3.up*.3f);
                    float half=card*.5f*dice.Between(.80f,1.16f);
                    // Leaves near the trunk stand in the shade of the others.
                    float depth=Mathf.Clamp01((c-heart).magnitude/spread);
                    float tone=Mathf.Lerp(.60f,1.04f,depth)*dice.Between(.86f,1.12f);
                    shell.Spray(c,across.normalized*half,way*half,heart,Vector3.up*(spread*.22f),Shade(greens[dice.Pick(greens.Length)],Mathf.Sqrt(tone)),Sprig,dice.Chance(.35f)?h.LeafB:h.Leaf);
                }
            }

            // Grow a tree: a trunk with a slight bend, limbs in a spiral, side
            // shoots and sprays at their ends. Every number gives another tree.
            void Grow(Vector3 root,in Habit h,float size,int k,int[] greens=null,bool far=false)
            {
                if(greens==null || greens.Length==0) greens=h.Greens;
                var dice=new Dice(k*7919+17);
                float spin=dice.Next()*6.28f;
                float fork=h.Fork*size*dice.Between(.86f,1.18f),top=h.Height*size*dice.Between(.86f,1.12f);
                float spread=h.Spread*size*dice.Between(.86f,1.08f),card=h.Card*Mathf.Sqrt(size);
                float girth=.030f+.0185f*top,crown=top-fork;
                var up=Vector3.up;
                var middle=root+up*(fork*.55f)+Flat(spin+2.1f)*(fork*dice.Between(.01f,.05f));
                var head=root+up*fork+Flat(spin)*(fork*dice.Between(.02f,.10f));
                var peak=head+up*(crown*.46f)+Flat(spin+1)*(spread*dice.Between(.02f,.14f));
                int sides=far?4:7;
                if(!far) shell.Limb(root-up*.12f,root+up*.32f,girth*1.75f,girth*1.12f,sides,h.Skin,Bark,0);
                shell.Limb(root+up*(far?-.2f:.32f),middle,girth*1.12f,girth*.92f,sides,h.Skin,Bark,.44f);
                shell.Limb(middle,head,girth*.92f,girth*.78f,sides,h.Skin,Bark,fork*.6f);
                shell.Limb(head,peak,girth*.62f,girth*.20f,far?3:5,h.Skin,Bark,fork);
                var heart=head+up*(crown*.34f);
                int limbs=h.Limbs+dice.Pick(2)-(far?2:0);
                // One side of a street tree is often thinner than the other.
                float thin=dice.Next()*6.28f;
                for(int i=0;i<limbs;i++)
                {
                    float t=limbs>1?i/(limbs-1f):0;
                    float g=spin+i*2.39996f+dice.Between(-.38f,.38f);
                    float reach=spread*Mathf.Lerp(1,.40f,t)*dice.Between(.76f,1.06f)*(1-.20f*Mathf.Max(0,Mathf.Cos(g-thin)));
                    reach=Mathf.Max(reach-card*.30f,.2f);
                    float climb=Mathf.Min(crown*Mathf.Lerp(.34f,.86f,t)*dice.Between(.84f,1.08f)*Mathf.Lerp(1,h.Rise,.35f),crown-card*.34f);
                    var from=Vector3.Lerp(head-up*(fork*.06f),peak,t*.85f);
                    var knee=from+Flat(g)*(reach*.50f)+up*((head.y+climb-from.y)*Mathf.Lerp(.42f,.66f,h.Rise-.4f));
                    var end=head+Flat(g+dice.Between(-.2f,.2f))*reach+up*climb;
                    shell.Limb(from,knee,girth*.46f,girth*.27f,far?3:4,h.Skin,Bark,i*1.7f);
                    shell.Limb(knee,end,girth*.27f,girth*.09f,3,h.Skin,Bark,i*1.7f+1);
                    Puff(end,card*.34f,card,far?3:5,heart,spread,h,greens,ref dice);
                    Puff(Vector3.Lerp(knee,end,.42f)+up*(card*.16f),card*.36f,card,far?2:3,heart,spread,h,greens,ref dice);
                    if(far) continue;
                    for(int s=-1;s<=1;s+=2)
                    {
                        float turn=g+s*dice.Between(.62f,1.15f);
                        var shoot=knee+Flat(turn)*(reach*dice.Between(.36f,.54f))+up*(crown*dice.Between(.04f,.24f));
                        shell.Limb(knee,shoot,girth*.17f,girth*.06f,3,h.Skin,Bark,i*1.7f);
                        Puff(shoot,card*.32f,card,3,heart,spread,h,greens,ref dice);
                    }
                }
                Puff(peak+up*Mathf.Max(0,crown*.44f-card*.42f),card*.38f,card,far?3:5,heart,spread,h,greens,ref dice);
            }

            // Low planting: sprays that rise from one spot.
            void Bush(Vector3 c,float r,float tall,int k,int rgb)
            {
                var dice=new Dice(k*131+(int)(c.x*17)+(int)(c.z*29));
                int count=r<.7f?7:r<1.4f?13:20;
                float half=r*(r<1.4f?.56f:.42f);
                var greens=new[]{rgb,Shade(rgb,1.12f),Shade(rgb,.88f)};
                for(int i=0;i<count;i++)
                {
                    float g=i*2.39996f+dice.Between(-.4f,.4f),out0=r*Mathf.Sqrt(i/(float)count)*(r<1.4f?.46f:.64f);
                    var at=c+Flat(g)*out0+Vector3.up*(r*tall*(i%2==0?dice.Between(-.30f,-.06f):dice.Between(.02f,.40f)));
                    var way=(Flat(g)*dice.Between(.1f,.7f)+Vector3.up).normalized;
                    var across=Vector3.Cross(way,Flat(g+dice.Between(-.9f,.9f))).normalized;
                    float tone=Mathf.Lerp(.72f,1.05f,(i+.5f)/count)*dice.Between(.9f,1.1f);
                    shell.Spray(at,across*half,way*(half*Mathf.Lerp(1,tall,.6f)),c-Vector3.up*(r*tall*.5f),Vector3.up*(r*.25f),Shade(greens[i%3],Mathf.Sqrt(tone)),Sprig,k%3==0?LeafSheet.Fine:LeafSheet.Shrub);
                }
            }
        }
    }
}
