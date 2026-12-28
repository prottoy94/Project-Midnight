using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Midnight
{
    // The lettering of the whole interface, drawn for this game. Rounded single-weight
    // strokes, like the hand-drawn letters on older Japanese road signs. Capitals are 70
    // units high. M moves the pen, L draws a line, h and v draw a quarter turn that leaves
    // horizontally or vertically, and q bends through a control point.
    internal static class SignFont
    {
        internal const string Letters=@"
A|M0,0 L20,70 L40,0 M7,22 L33,22
B|M0,37 L22,37 h39,18.5 v22,0 L0,0 L0,70 L21,70 h36,53.5 v21,37
C|M38,52 v19,70 h0,50 L0,20 v19,0 h38,18
D|M0,0 L0,70 L18,70 h40,48 L40,22 v18,0 L0,0
E|M34,70 L0,70 L0,0 L34,0 M0,36 L29,36
F|M34,70 L0,70 L0,0 M0,35 L28,35
G|M38,54 v19,70 h0,50 L0,20 v19,0 h38,18 L38,33 L22,33
H|M0,0 L0,70 M40,0 L40,70 M0,36 L40,36
I|M0,0 L0,70
J|M27,70 L27,18 v13,0 h0,13
K|M0,0 L0,70 M36,70 L0,27 M13,42 L38,0
L|M0,70 L0,0 L31,0
M|M0,0 L0,70 L24,20 L48,70 L48,0
N|M0,0 L0,70 L40,0 L40,70
O|M0,50 v20,70 h40,50 L40,20 v20,0 h0,20 L0,50
P|M0,0 L0,70 L21,70 h38,51 v21,32 L0,32
Q|M0,50 v20,70 h40,50 L40,20 v20,0 h0,20 L0,50 M25,17 L42,-4
R|M0,0 L0,70 L21,70 h38,51 v21,32 L0,32 M21,32 L39,0
S|M36,55 v18.5,70 h1,53 v18,37 h37.5,18 v19,0 h0,16
T|M0,70 L38,70 M19,70 L19,0
U|M0,70 L0,20 v20,0 h40,20 L40,70
V|M0,70 L20,0 L40,70
W|M0,70 L14,0 L28,56 L42,0 L56,70
X|M0,0 L38,70 M0,70 L38,0
Y|M0,70 L20,33 L40,70 M20,33 L20,0
Z|M1,70 L37,70 L0,0 L38,0
0|M0,52 v18,70 h36,52 L36,18 v18,0 h0,18 L0,52
1|M6,57 L21,70 L21,0
2|M1,53 v18,70 h35,52 q35,42 27,32 L0,0 L36,0
3|M2,56 v18,70 h34,53.5 v18,37 L12,37 M18,37 h36,18 v18,0 h0,14
4|M27,0 L27,70 L0,19 L37,19
5|M33,70 L4,70 L2,37 q8,44 18,44 h36,22 v18,0 h0,13
6|M27,70 q2,40 0,21 v18,0 h36,21 v18,42 h1,26
7|M0,70 L36,70 L12,0
8|M18,37 h3,53.5 v18,70 h33,53.5 v18,37 h0,18.5 v18,0 h36,18.5 v18,37
9|M9,0 q34,30 36,49 v18,70 h0,49 v18,28 h35,44
a|M3,41 v17,50 h32,35 L32,0 M32,29 L15,29 h0,14.5 v14,0 h32,14
b|M0,72 L0,0 M0,31 v17,50 h34,31 L34,19 v17,0 h0,19
c|M31,38 v16,50 h0,31 L0,19 v16,0 h31,12
d|M34,72 L34,0 M34,31 v17,50 h0,31 L0,19 v17,0 h34,19
e|M0,27 L33,27 L33,32 v17,50 h0,31 L0,19 v17,0 h32,11
f|M23,71 q9,74 9,58 L9,0 M0,49 L21,49
g|M34,50 L34,-2 v17,-19 h1,-8 M34,31 v17,50 h0,31 L0,20 v17,1 h34,20
h|M0,72 L0,0 M0,31 v17,50 h33,32 L33,0
i|M0,50 L0,0 M0,68 L0,69
j|M9,50 L9,-6 v-3,-18 M9,68 L9,69
k|M0,72 L0,0 M28,50 L0,19 M11,31 L30,0
l|M0,72 L0,11 v10,0
m|M0,50 L0,0 M0,33 v14,50 h26,34 L26,0 M26,33 v40,50 h52,34 L52,0
n|M0,50 L0,0 M0,31 v17,50 h33,32 L33,0
o|M0,31 v17,50 h34,31 L34,19 v17,0 h0,19 L0,31
p|M0,50 L0,-19 M0,31 v17,50 h34,31 L34,19 v17,0 h0,19
q|M34,50 L34,-19 M34,31 v17,50 h0,31 L0,19 v17,0 h34,19
r|M0,50 L0,0 M0,28 v18,50
s|M27,40 v14,50 h1,38 v14,26 h28.5,13 v14,0 h0,11
t|M9,66 L9,13 v21,0 M0,49 L20,49
u|M0,50 L0,18 v16,0 h33,19 M33,50 L33,0
v|M0,50 L17,0 L34,50
w|M0,50 L12,0 L24,42 L36,0 L48,50
x|M0,0 L31,50 M0,50 L31,0
y|M0,50 L17,2 M34,50 L14,-11 q11,-19 3,-19
z|M1,50 L30,50 L0,0 L31,0
.|M0,0 L0,1
,|M3,1 L0,-11
:|M0,4 L0,5 M0,43 L0,44
;|M3,5 L0,-8 M3,43 L3,44
!|M0,70 L0,22 M0,0 L0,1
?|M0,54 v16,70 h32,53 q32,43 24,37 q16,31 16,20 M16,0 L16,1
'|M0,71 L0,55
""|M0,71 L0,55 M12,71 L12,55
-|M0,29 L20,29
+|M0,31 L30,31 M15,16 L15,46
/|M0,-8 L26,76
||M20,-14 L20,86
(|M12,78 q0,60 0,34 q0,8 12,-10
)|M0,78 q12,60 12,34 q12,8 0,-10
%|M0,58 v9,70 h18,58 v9,46 h0,58 M32,12 v41,24 h50,12 v41,0 h32,12 M42,70 L8,0
&|M42,32 q34,0 16,0 h0,17 q0,29 16,39 q29,47 29,57 v17,70 h5,57 q5,48 16,36 L42,0
<|M18,48 L0,29 L18,10
>|M0,48 L18,29 L0,10
=|M0,38 L30,38 M0,20 L30,20
#|M9,0 L15,70 M27,0 L33,70 M0,22 L38,22 M4,48 L42,48
_|M0,-8 L36,-8
[|M12,78 L0,78 L0,-10 L12,-10
]|M0,78 L12,78 L12,-10 L0,-10
\|M0,76 L26,-8
*|M12,70 L12,42 M0,63 L24,49 M24,63 L0,49
~|M0,24 q8,38 17,31 q26,24 34,38
Δ|M0,0 L22,70 L44,0 L0,0
Λ|M0,0 L20,70 L40,0
Σ|M38,70 L1,70 L23,36 L1,0 L39,0
Ψ|M0,70 L0,46 v21,24 h42,46 L42,70 M21,70 L21,0
@|M38,24 q28,14 24,26 L28,46 M27,40 q12,52 11,30 q14,12 26,28 M38,24 q50,28 48,44 q44,70 24,70 h-4,34 q-4,-6 26,-4 q34,-3 40,2
";
        const string Tight="AVWYTvwxyXkKzZ7/\\rftLJΔΛ";
        // Four junctions carry Greek capitals. They follow the ordinary characters in the table.
        const string Greek="ΔΛΣΨ";
        static int Place(char c)=>c<128?c:Greek.IndexOf(c)<0?-1:128+Greek.IndexOf(c);
        internal const float Reach=22,Low=-42,High=100,Texel=.62f;
        const int Columns=12;
        internal struct Letter
        {
            public Vector4[] Strokes;
            public float Left,Advance,MinX,MaxX;
            public Rect Uv;
        }
        static readonly Letter[] table=new Letter[128+Greek.Length];
        static Texture2D atlas;
        internal static bool Has(char c)=>c==' ' || Place(c)>=0 && table[Place(c)].Strokes!=null;
        internal static Letter Of(char c)=>Has(c) && c!=' '?table[Place(c)]:table['?'];

        static SignFont()
        {
            int cell=0;
            foreach(string raw in Letters.Split('\n'))
            {
                string row=raw.TrimEnd('\r');
                if(row.Length<3) continue;
                char c=row[0];
                var strokes=Trace(row.Substring(2));
                float min=1000,max=-1000;
                foreach(var s in strokes)
                {
                    min=Mathf.Min(min,Mathf.Min(s.x,s.z));
                    max=Mathf.Max(max,Mathf.Max(s.x,s.z));
                }
                bool digit=c>='0' && c<='9';
                float side=Tight.IndexOf(c)>=0?5.5f:9;
                table[Place(c)]=new Letter{Strokes=strokes,MinX=min,MaxX=max,Left=digit?9:side-min,
                    Advance=digit?54:max-min+2*side,Uv=new Rect(cell%Columns,cell/Columns,0,0)};
                cell++;
            }
        }

        static Vector4[] Trace(string path)
        {
            var list=new List<Vector4>();
            var pen=Vector2.zero;
            char mode='M';
            Vector2 Point(string s)
            {
                int comma=s.IndexOf(',');
                return new Vector2(float.Parse(s.Substring(0,comma),CultureInfo.InvariantCulture),
                    float.Parse(s.Substring(comma+1),CultureInfo.InvariantCulture));
            }
            void To(Vector2 p) { list.Add(new Vector4(pen.x,pen.y,p.x,p.y));pen=p; }
            var parts=path.Split(' ');
            for(int i=0;i<parts.Length;i++)
            {
                string part=parts[i];
                if(char.IsLetter(part[0])) { mode=part[0];part=part.Substring(1); }
                var end=Point(part);
                var from=pen;
                if(mode=='M') pen=end;
                else if(mode=='L') To(end);
                else if(mode=='q')
                {
                    var bend=end;
                    end=Point(parts[++i]);
                    for(int k=1;k<=10;k++)
                    {
                        float t=k*.1f;
                        To((1-t)*(1-t)*from+2*t*(1-t)*bend+t*t*end);
                    }
                }
                else
                    for(int k=1;k<=9;k++)
                    {
                        float a=k/9f*Mathf.PI*.5f,s=Mathf.Sin(a),c=Mathf.Cos(a);
                        To(mode=='h'?new Vector2(from.x+(end.x-from.x)*s,end.y+(from.y-end.y)*c):
                            new Vector2(end.x+(from.x-end.x)*c,from.y+(end.y-from.y)*s));
                    }
            }
            return list.ToArray();
        }

        // Extra room between letters as the pen gets heavier.
        internal static float Spread(float weight)=>(weight-4.6f)*1.7f;
        internal static float Measure(string text,float weight=4.8f)
        {
            float x=0;
            foreach(char c in text) x+=(c==' '?26:Of(c).Advance)+Spread(weight);
            return x;
        }

        internal static Texture2D Atlas
        {
            get
            {
                if(atlas) return atlas;
                int count=0;
                float widest=0;
                foreach(var l in table)
                    if(l.Strokes!=null) { count++;widest=Mathf.Max(widest,l.MaxX-l.MinX); }
                int cw=Mathf.CeilToInt((widest+2*Reach)*Texel),ch=Mathf.CeilToInt((High-Low)*Texel);
                int width=cw*Columns,height=ch*((count+Columns-1)/Columns);
                var pixels=new byte[width*height];
                for(int i=0;i<pixels.Length;i++) pixels[i]=255;
                for(int c=0;c<table.Length;c++)
                {
                    var l=table[c];
                    if(l.Strokes==null) continue;
                    int ox=(int)l.Uv.x*cw,oy=(int)l.Uv.y*ch;
                    foreach(var s in l.Strokes)
                    {
                        float ax=(s.x-l.MinX+Reach)*Texel-.5f,ay=(s.y-Low)*Texel-.5f;
                        float dx=(s.z-s.x)*Texel,dy=(s.w-s.y)*Texel,size=dx*dx+dy*dy,far=Reach*Texel;
                        int x0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ax,ax+dx)-far)),x1=Mathf.Min(cw-1,Mathf.CeilToInt(Mathf.Max(ax,ax+dx)+far));
                        int y0=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(ay,ay+dy)-far)),y1=Mathf.Min(ch-1,Mathf.CeilToInt(Mathf.Max(ay,ay+dy)+far));
                        for(int y=y0;y<=y1;y++)
                            for(int x=x0;x<=x1;x++)
                            {
                                float px=x-ax,py=y-ay;
                                float t=size>0?Mathf.Clamp01((px*dx+py*dy)/size):0;
                                px-=t*dx;py-=t*dy;
                                float d=Mathf.Sqrt(px*px+py*py)/far*255;
                                int at=(oy+y)*width+ox+x;
                                if(d<pixels[at]) pixels[at]=(byte)d;
                            }
                    }
                    table[c].Uv=new Rect((float)ox/width,(float)oy/height,(l.MaxX-l.MinX+2*Reach)*Texel/width,(High-Low)*Texel/height);
                }
                atlas=new Texture2D(width,height,TextureFormat.R8,false,true)
                    {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear,hideFlags=HideFlags.HideAndDontSave,name="Sign lettering"};
                atlas.SetPixelData(pixels,0);
                atlas.Apply(false,true);
                return atlas;
            }
        }
    }
}
