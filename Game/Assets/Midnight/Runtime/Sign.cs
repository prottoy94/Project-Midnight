using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // The drawing kit for every screen, laid out on a 1280 by 720 sheet. Panels are enamel
    // road signs with an inset line. The chosen item switches on like a lightbox. Marks are
    // collected during a repaint and drawn as one mesh.
    internal static class Sign
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex { public Vector3 At;public Color32 Colour;public Vector4 A,B;public Color32 Second; }

        public static readonly Color32 Enamel=new Color32(13,32,82,255),Plate=new Color32(28,56,122,255),
            Lit=new Color32(255,242,212,255),Ink=new Color32(10,22,58,255),White=new Color32(247,249,255,255),
            Mist=new Color32(172,192,236,255),Amber=new Color32(255,194,75,255),Alert=new Color32(255,96,108,255),
            Route=new Color32(74,240,210,255),Night=new Color32(4,9,26,255),None=new Color32(0,0,0,0);
        // One colour for each district, in the order of NightDistrict.Names, as on a metro map.
        public static readonly Color32[] Lines={new Color32(127,214,107,255),new Color32(255,138,60,255),
            new Color32(255,111,184,255),new Color32(92,200,255,255),new Color32(201,162,255,255),new Color32(150,164,206,255),
            new Color32(242,201,86,255),new Color32(56,190,146,255),new Color32(232,228,212,255),new Color32(186,204,82,255),
            new Color32(255,78,78,255),new Color32(222,146,98,255),
            new Color32(214,70,52,255),new Color32(255,46,136,255)};

        static readonly int ClipId=Shader.PropertyToID("_Clip"),LineId=Shader.PropertyToID("_Line"),TintId=Shader.PropertyToID("_Tint");
        static readonly Vector4 Open=new Vector4(0,0,100000,100000);
        static readonly Mesh[] pool=new Mesh[8];
        static readonly int[] room=new int[8];
        static readonly string[] numbers=new string[1000];
        static readonly VertexAttributeDescriptor[] layout={
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.UNorm8,4)};
        const MeshUpdateFlags Quick=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices|
            MeshUpdateFlags.DontNotifyMeshUsers|MeshUpdateFlags.DontResetBoneBounds;
        static Vertex[] marks=new Vertex[4096];
        static int count,slot,screen=-1,frame;
        static float ox,oy,k=1,baseX,baseY,baseK,opened;
        // Several rows can be lit together, so each keeps the frame it was last lit and the time it came on.
        static readonly System.Collections.Generic.Dictionary<int,Vector2> sparks=new System.Collections.Generic.Dictionary<int,Vector2>();
        static Matrix4x4 before;
        static Vector2 mouse;
        static bool painting,moved;
        static Material ink;
        public static float Alpha=1;
        // Picture checks and reduced flashes skip every transition.
        public static bool Instant;
        static bool Calm=>Instant || NightOptions.Current.still;
        public static bool Bold=>NightOptions.Current.contrast;
        public static int Marks { get; private set; }

        public static string Number(int n)=>n<0 || n>=numbers.Length?n.ToString():numbers[n]??(numbers[n]=n.ToString());
        public static Color32 Fade(Color32 c,float a) { c.a=(byte)Mathf.Clamp(c.a*a,0,255);return c; }
        public static Color32 Mix(Color32 a,Color32 b,float t)=>Color32.Lerp(a,b,t);

        public static void Begin()
        {
            before=GUI.matrix;
            baseK=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            baseX=(Screen.width-baseK*1280)*.5f;
            baseY=(Screen.height-baseK*720)*.5f;
            GUI.matrix=Matrix4x4.TRS(new Vector3(baseX,baseY,0),Quaternion.identity,new Vector3(baseK,baseK,1));
            painting=Event.current.type==EventType.Repaint;
            if(painting)
            {
                var now=Event.current.mousePosition;
                moved=(now-mouse).sqrMagnitude>.5f && mouse.sqrMagnitude>0;
                mouse=now;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                moved&=!Probing;
#endif
                Marks=0;
                frame++;
            }
            count=0;
            Alpha=1;
            Rest();
        }

        public static void End()
        {
            Flush();
            painting=false;
            GUI.matrix=before;
        }

        // Scale the next marks around a fixed corner, for the adjustable driving display.
        public static void Pin(float x,float y,float scale)
        {
            k=baseK*scale;
            ox=baseX+x*baseK-x*k;
            oy=baseY+y*baseK-y*k;
        }
        public static void Shift(float x,float y) { ox=baseX+x*baseK;oy=baseY+y*baseK;k=baseK; }
        public static void Rest() { k=baseK;ox=baseX;oy=baseY; }
        public static Vector2 Pixel(float x,float y)=>new Vector2(ox+x*k,oy+y*k);
        public static float Unit=>k;

        // Transitions start when the screen or the highlighted item changes.
        public static void Page(int id)
        {
            if(id==screen) return;
            screen=id;
            opened=Time.unscaledTime;
            sparks.Clear();
        }
        public static float Rise(float delay=0,float length=.3f)
        {
            if(Calm) return 1;
            float t=1-Mathf.Clamp01((Time.unscaledTime-opened-delay)/length);
            return 1-t*t*t;
        }
        public static float Age=>Instant?100:Time.unscaledTime-opened;
        public static float Spark(int id)
        {
            if(Calm || !painting) return 1;
            float since=sparks.TryGetValue(id,out var last) && last.x>=frame-1?last.y:Time.unscaledTime;
            sparks[id]=new Vector2(frame,since);
            float t=(Time.unscaledTime-since)*1000;
            return t<35?.45f:t<65?.9f:t<100?.6f:1;
        }

        public static bool Hit(float x,float y,float w,float h)=>GUI.Button(new Rect(x,y,w,h),GUIContent.none,GUIStyle.none);
        public static bool Over(float x,float y,float w,float h)=>painting && moved && new Rect(x,y,w,h).Contains(mouse);
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        // While a check presses keys, a hand on the real mouse must not move the highlight.
        public static bool Probing;
#endif

        static void Put(float cx,float cy,float hw,float hh,float margin,float angle,Color32 colour,Color32 second,float az,float aw,Vector4 b)
        {
            if(!painting) return;
            if(count+4>marks.Length) System.Array.Resize(ref marks,marks.Length*2);
            colour.a=(byte)(colour.a*Alpha);
            second.a=(byte)(second.a*Alpha);
            float w=hw+margin,h=hh+margin,c=1,s=0;
            if(angle!=0) { c=Mathf.Cos(angle);s=Mathf.Sin(angle); }
            for(int i=0;i<4;i++)
            {
                float x=i==0 || i==3?-w:w,y=i<2?-h:h;
                marks[count++]=new Vertex{At=new Vector3(cx+x*c-y*s,cy+x*s+y*c,0),Colour=colour,Second=second,A=new Vector4(x,y,az,aw),B=b};
            }
        }

        public static void Box(float x,float y,float w,float h,float r,Color32 fill)=>Box(x,y,w,h,r,fill,None,0,0);
        public static void Box(float x,float y,float w,float h,float r,Color32 fill,Color32 rim,float inset,float line)
        {
            float hw=w*.5f*k,hh=h*.5f*k;
            Put(ox+x*k+hw,oy+y*k+hh,hw,hh,1,0,fill,rim,hw,hh,new Vector4(1,Mathf.Min(r*k,Mathf.Min(hw,hh)),inset*k,line>0?Mathf.Max(1,line*k):0));
        }
        public static void Disc(float x,float y,float r,Color32 fill)=>Box(x-r,y-r,2*r,2*r,r,fill);
        public static void Disc(float x,float y,float r,Color32 fill,Color32 rim,float line)=>Box(x-r,y-r,2*r,2*r,r,fill,rim,0,line);
        public static void Glow(float x,float y,float w,float h,float r,float size,Color32 colour)
        {
            float hw=w*.5f*k,hh=h*.5f*k;
            Put(ox+x*k+hw,oy+y*k+hh,hw,hh,size*k,0,colour,None,hw,hh,new Vector4(2,Mathf.Min(r*k,Mathf.Min(hw,hh)),size*k,0));
        }
        public static void Shade(float x,float y,float w,float h,Color32 from,Color32 to,bool down=false)
        {
            float hw=w*.5f*k,hh=h*.5f*k;
            Put(ox+x*k+hw,oy+y*k+hh,hw,hh,0,0,from,to,hw,hh,new Vector4(5,down?1:0,0,0));
        }
        // Degrees run clockwise from three o'clock.
        public static void Arc(float x,float y,float r,float thick,float from,float to,Color32 colour)
        {
            if(to<=from) return;
            float reach=(r+thick*.5f)*k;
            Put(ox+x*k,oy+y*k,reach,reach,1,0,colour,None,(from+to)*.5f*Mathf.Deg2Rad,(to-from)*.5f*Mathf.Deg2Rad,
                new Vector4(3,r*k,thick*.5f*k,0));
        }
        public static void Line(float x0,float y0,float x1,float y1,float width,Color32 colour)
        {
            float dx=(x1-x0)*k,dy=(y1-y0)*k,half=Mathf.Sqrt(dx*dx+dy*dy)*.5f,r=Mathf.Max(.5f,width*.5f*k);
            Put(ox+(x0+x1)*.5f*k,oy+(y0+y1)*.5f*k,half+r,r,1,Mathf.Atan2(dy,dx),colour,None,half,0,new Vector4(4,r,0,0));
        }

        // X is the left edge, the middle or the right edge, as align is -1, 0 or 1. Y is the
        // middle of the capitals. Returns the width.
        public static float Text(float x,float y,string text,float size,Color32 colour,int align=-1,float weight=0,float halo=0)
        {
            if(string.IsNullOrEmpty(text)) return 0;
            if(weight<=0) weight=size>=26?5.4f:4.9f;
            float unit=size*.01f,width=0;
            if(!painting || align>=0) width=SignFont.Measure(text,weight)*unit;
            if(!painting) return width;
            if(align>=0) x-=align==0?width*.5f:width;
            float s=unit*k,pen=ox+x*k,line=oy+(y+35*unit)*k,start=pen;
            float gap=SignFont.Spread(weight),full=SignFont.Reach*s;
            var b=new Vector4(0,Mathf.Max(.58f,weight*s),full,halo>0?Mathf.Min(1,halo)*full:0);
            foreach(char c in text)
            {
                if(c==' ') { pen+=(26+gap)*s;continue; }
                var l=SignFont.Of(c);
                if(count+4>marks.Length) System.Array.Resize(ref marks,marks.Length*2);
                float x0=pen+(l.Left+l.MinX-SignFont.Reach)*s,x1=x0+(l.MaxX-l.MinX+2*SignFont.Reach)*s;
                float y0=line-SignFont.High*s,y1=line-SignFont.Low*s;
                var tone=colour;
                tone.a=(byte)(tone.a*Alpha);
                marks[count++]=new Vertex{At=new Vector3(x0,y0,0),Colour=tone,A=new Vector4(l.Uv.xMin,l.Uv.yMax,0,0),B=b};
                marks[count++]=new Vertex{At=new Vector3(x1,y0,0),Colour=tone,A=new Vector4(l.Uv.xMax,l.Uv.yMax,0,0),B=b};
                marks[count++]=new Vertex{At=new Vector3(x1,y1,0),Colour=tone,A=new Vector4(l.Uv.xMax,l.Uv.yMin,0,0),B=b};
                marks[count++]=new Vertex{At=new Vector3(x0,y1,0),Colour=tone,A=new Vector4(l.Uv.xMin,l.Uv.yMin,0,0),B=b};
                pen+=(l.Advance+gap)*s;
            }
            return (pen-start)/k;
        }
        // Shrink a long line until it fits.
        public static void Fit(float x,float y,string text,float size,float room,Color32 colour,int align=-1,float weight=0)
        {
            float w=SignFont.Measure(text,weight>0?weight:5)*size*.01f;
            Text(x,y,text,w>room?size*room/w:size,colour,align,weight);
        }

        // An enamel sign with an inset white line.
        public static void Panel(float x,float y,float w,float h,float r=12,float strength=.93f)
            =>Box(x,y,w,h,r,Fade(Enamel,Bold?1:strength),Fade(White,Bold?1:.82f),4,1.6f);
        // A plain sign without the line, for smaller notes.
        public static void Slab(float x,float y,float w,float h,float r=9,float strength=.88f)
            =>Box(x,y,w,h,r,Fade(Enamel,Bold?1:strength),Fade(White,Bold?1:0),0,Bold?1.5f:0);

        // One row of a list. Returns true when clicked.
        public static bool Row(float x,float y,float w,float h,bool on,int id,out Color32 text,out Color32 value)
        {
            text=on?Ink:White;
            value=on?Ink:Mist;
            float r=Mathf.Min(9,h*.24f);
            if(on)
            {
                float power=Spark(id);
                Glow(x,y,w,h,r,17,Fade(Lit,.42f*power));
                Box(x,y,w,h,r,Mix(Plate,Lit,power));
            }
            else Box(x,y,w,h,r,Fade(Plate,Bold?1:.74f));
            return Hit(x,y,w,h);
        }

        // A key cap or a round pad button, then what it does. Returns the next free x.
        public static float Key(float x,float y,string cap,string action,Color32 tone,float size=17)
        {
            float w=SignFont.Measure(cap,5)*size*.0094f,h=size*1.45f;
            bool round=cap.Length==1 && "ABXY".IndexOf(cap[0])>=0 && NightOptions.PadShown;
            float box=round?h:Mathf.Max(h,w+size*.72f);
            Box(x,y-h*.5f,box,h,round?h*.5f:5,tone.r<90?None:Fade(Night,.35f),tone,0,1.4f);
            Text(x+box*.5f,y,cap,size*.94f,tone,0,5);
            if(action=="") return x+box+7;
            return x+box+8+Text(x+box+8,y,action,size,tone)+22;
        }

        // The arrow of an overhead direction sign. -1 left, 0 ahead, 1 right.
        public static void Arrow(float x,float y,float size,int way,Color32 colour)
        {
            float w=size*.17f,s=size*.5f;
            if(way==0)
            {
                Line(x,y+s,x,y-s*.8f,w,colour);
                Line(x,y-s,x-s*.56f,y-s*.36f,w,colour);
                Line(x,y-s,x+s*.56f,y-s*.36f,w,colour);
                return;
            }
            float a=x-way*s*.5f,tip=x+way*s*.86f,top=y-s*.22f;
            Line(a,y+s,a,top+s*.34f,w,colour);
            Line(a,top+s*.34f,a+way*s*.1f,top+s*.1f,w,colour);
            Line(a+way*s*.1f,top+s*.1f,a+way*s*.36f,top,w,colour);
            Line(a+way*s*.36f,top,tip,top,w,colour);
            Line(tip,top,tip-way*s*.58f,top-s*.56f,w,colour);
            Line(tip,top,tip-way*s*.58f,top+s*.56f,w,colour);
        }

        // A value from 0 to 1 against a second value, for parts and cars.
        public static void Compare(float x,float y,float w,float now,float next)
        {
            const float h=9;
            Box(x,y-h*.5f,w,h,h*.5f,Fade(Night,.6f));
            float low=Mathf.Clamp01(Mathf.Min(now,next)),high=Mathf.Clamp01(Mathf.Max(now,next));
            if(high-low>.002f) Box(x,y-h*.5f,Mathf.Max(h,w*high),h,h*.5f,next>now?Route:Alert);
            Box(x,y-h*.5f,Mathf.Max(h,w*low),h,h*.5f,White);
        }

        static void Prepare()
        {
            if(ink) return;
            ink=new Material(Resources.Load<Shader>("NightSign")){hideFlags=HideFlags.HideAndDontSave};
            ink.mainTexture=SignFont.Atlas;
        }

        static Mesh Load()
        {
            slot=(slot+1)%pool.Length;
            if(!pool[slot])
            {
                pool[slot]=new Mesh{name="Sign marks",hideFlags=HideFlags.HideAndDontSave};
                pool[slot].MarkDynamic();
                room[slot]=0;
            }
            var mesh=pool[slot];
            if(room[slot]<count)
            {
                int size=Mathf.NextPowerOfTwo(Mathf.Max(1024,count));
                room[slot]=size;
                mesh.SetVertexBufferParams(size,layout);
                mesh.SetIndexBufferParams(size/4*6,IndexFormat.UInt32);
                var order=new int[size/4*6];
                for(int i=0,v=0;i<order.Length;i+=6,v+=4)
                { order[i]=v;order[i+1]=v+1;order[i+2]=v+2;order[i+3]=v;order[i+4]=v+2;order[i+5]=v+3; }
                mesh.SetIndexBufferData(order,0,0,order.Length,Quick);
                mesh.bounds=new Bounds(Vector3.zero,Vector3.one*100000);
            }
            mesh.SetVertexBufferData(marks,0,0,count,0,Quick);
            mesh.subMeshCount=1;
            // Quick skips the range Unity works out by itself, so the vertices are counted here.
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,count/4*6){firstVertex=0,vertexCount=count,bounds=mesh.bounds},Quick);
            return mesh;
        }

        static void Flush()
        {
            if(!painting || count==0) return;
            Prepare();
            var mesh=Load();
            Marks+=count/4;
            count=0;
            Paint(mesh,Matrix4x4.identity,Open,new Vector4(0,1,0,1),Vector4.zero);
        }

        static void Paint(Mesh mesh,Matrix4x4 at,Vector4 clip,Vector4 line,Vector4 tint)
        {
            bool encode=GL.sRGBWrite;
            GL.sRGBWrite=false;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            ink.SetVector(ClipId,clip);
            ink.SetVector(LineId,line);
            ink.SetVector(TintId,tint);
            ink.SetPass(0);
            Graphics.DrawMeshNow(mesh,at);
            GL.PopMatrix();
            GL.sRGBWrite=encode;
        }

        // A mesh of map lines in metres. The clip is a rounded rectangle on the sheet.
        public static void Map(Mesh mesh,Matrix4x4 at,float zoom,float width,Rect box,float corner,Color32 tint,float fade=1)
        {
            if(!painting || !mesh) return;
            Flush();
            Prepare();
            var c=Pixel(box.center.x,box.center.y);
            Color tone=tint;
            Paint(mesh,at,new Vector4(c.x,c.y,box.width*.5f*k,box.height*.5f*k),new Vector4(width*.5f,zoom,corner*k,fade*Alpha),
                new Vector4(tone.r,tone.g,tone.b,tint.a>0?1:0));
        }

        public static Mesh MapMesh(System.Collections.Generic.List<Vector4> lines,System.Collections.Generic.List<Color32> tones)
        {
            const float pad=70;
            var list=new Vertex[lines.Count*4];
            var order=new int[lines.Count*6];
            for(int i=0;i<lines.Count;i++)
            {
                var s=lines[i];
                var a=new Vector2(s.x,s.y);
                var d=new Vector2(s.z,s.w)-a;
                float half=d.magnitude*.5f;
                d=half>.001f?d/(2*half):Vector2.right;
                var n=new Vector2(-d.y,d.x);
                var mid=a+d*half;
                for(int j=0;j<4;j++)
                {
                    float x=j==0 || j==3?-half-pad:half+pad,y=j<2?-pad:pad;
                    list[i*4+j]=new Vertex{At=mid+d*x+n*y,Colour=tones[i],A=new Vector4(x,y,half,0),B=new Vector4(6,0,0,0)};
                }
                int v=i*4,o=i*6;
                order[o]=v;order[o+1]=v+1;order[o+2]=v+2;order[o+3]=v;order[o+4]=v+2;order[o+5]=v+3;
            }
            var mesh=new Mesh{name="Map lines"};
            mesh.SetVertexBufferParams(list.Length,layout);
            mesh.SetVertexBufferData(list,0,0,list.Length);
            mesh.SetIndexBufferParams(order.Length,IndexFormat.UInt32);
            mesh.SetIndexBufferData(order,0,0,order.Length);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,order.Length));
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*100000);
            return mesh;
        }
    }
}
