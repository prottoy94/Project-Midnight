using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // The land of North Crest. A ridge stands between the city and a mountain lake, and a
    // stream has cut a gorge into its north side. One function gives every height, so the
    // large and the small squares of the ground agree with the lake, the falls and the bridge.
    public sealed partial class CityLandscape
    {
        public const float LakeLevel=156;
        // The pavilion stands in the lake where the moon rises for a driver at Mirror Lake.
        public const float PavilionRadius=20;
        public static Vector3 Pavilion
        {
            get { var p=CityRoads.Node('7')+new Vector3(.34f,0,1).normalized*200;p.y=LakeLevel;return p; }
        }
        // On the lake, or so close to it that no tree stands there.
        public static bool Lakeside(Vector3 p)=>p.z>3900 && p.y<LakeLevel+1 && Shore(p.x,p.z)<3;
        // Round basins that melt into one lake: x, radius, z.
        static readonly Vector3[] Basins={new Vector3(420,185,4545),new Vector3(690,205,4530),new Vector3(950,200,4505),
            new Vector3(840,185,4665),new Vector3(1150,118,4440),new Vector3(520,150,4640)};
        // The middle of the stream from the foot of the falls to the lake, with the height of the
        // ground there, then half the width of the valley floor and how steeply its sides rise.
        static readonly Vector3[] Bed={new Vector3(-612,167.5f,3558),new Vector3(-608,163,3640),new Vector3(-622,161.4f,3722),new Vector3(-578,160,3838),
            new Vector3(-470,158.8f,3990),new Vector3(-290,157.4f,4150),new Vector3(-60,156,4280),new Vector3(170,154.6f,4425),new Vector3(330,153,4500)};
        static readonly Vector2[] Valley={new Vector2(24,2.3f),new Vector2(23,2.1f),new Vector2(27,1.7f),new Vector2(26,1.35f),
            new Vector2(26,.85f),new Vector2(28,.55f),new Vector2(32,.40f),new Vector2(44,.30f),new Vector2(60,.25f)};
        // The brook above the falls. It leaves the ridge and reaches the edge here.
        public static readonly Vector3 Lip=new Vector3(-612,240,3520);
        static readonly Vector3[] Brook={new Vector3(-655,252,3352),new Vector3(-630,246.5f,3420),new Vector3(-608,242.4f,3476),Lip};

        // Metres to the edge of the lake, negative on the water.
        public static float Shore(float x,float z)
        {
            if(x<-700 || x>1900 || z<3700 || z>5300) return 900;
            float d=float.MaxValue;
            foreach(var b in Basins)
            {
                float dx=x-b.x,dz=z-b.z,e=Mathf.Sqrt(dx*dx+dz*dz)-b.y;
                if(d==float.MaxValue) { d=e;continue; }
                float h=Mathf.Clamp01(.5f+.5f*(e-d)/70);
                d=Mathf.Lerp(e,d,h)-70*h*(1-h);
            }
            return d+13*(Mathf.PerlinNoise(40+x*.013f,40+z*.013f)-.5f)+5*(Mathf.PerlinNoise(80+x*.047f,80+z*.047f)-.5f);
        }

        // The nearest point of the stream: how far away it is, its place from 0 to 1 and its ground.
        public static float Stream(float x,float z,out float along,out float floor,out float half,out float steep,out float behind)
        {
            float best=float.MaxValue;
            along=floor=half=steep=behind=0;
            for(int i=0;i+1<Bed.Length;i++)
            {
                Vector3 a=Bed[i],b=Bed[i+1];
                float dx=b.x-a.x,dz=b.z-a.z,raw=((x-a.x)*dx+(z-a.z)*dz)/(dx*dx+dz*dz),t=Mathf.Clamp01(raw);
                float ex=x-a.x-dx*t,ez=z-a.z-dz*t,d=ex*ex+ez*ez;
                if(d>=best) continue;
                best=d;
                along=(i+t)/(Bed.Length-1);
                floor=Mathf.Lerp(a.y,b.y,t);
                half=Mathf.Lerp(Valley[i].x,Valley[i+1].x,t);steep=Mathf.Lerp(Valley[i].y,Valley[i+1].y,t);
                behind=i==0 && raw<0?-raw*Mathf.Sqrt(dx*dx+dz*dz):0;
            }
            return Mathf.Sqrt(best);
        }
        public static Vector3 StreamAt(float t)
        {
            t=Mathf.Clamp01(t)*(Bed.Length-1);
            int i=Mathf.Min((int)t,Bed.Length-2);
            // A smooth curve through the points of the bed.
            Vector3 P(int k)=>Bed[Mathf.Clamp(k,0,Bed.Length-1)];
            Vector3 a=P(i-1),b=P(i),c=P(i+1),d=P(i+2);
            float u=t-i;
            var p=.5f*(2*b+(c-a)*u+(2*a-5*b+4*c-d)*u*u+(3*b-a-3*c+d)*u*u*u);
            p.y=Mathf.Lerp(b.y,c.y,u);
            return p;
        }
        public static Vector3 BrookAt(float t)
        {
            t=Mathf.Clamp01(t)*(Brook.Length-1);
            int i=Mathf.Min((int)t,Brook.Length-2);
            return Vector3.Lerp(Brook[i],Brook[i+1],t-i);
        }

        // Height of the sides of the gorge. Far from the stream it is above every hill.
        static float Gorge(float x,float z)
        {
            if(x<-900 || x>560 || z<3380 || z>4700) return 9999;
            float d=Stream(x,z,out _,out float floor,out float half,out float steep,out float behind);
            float e=d-half;
            // Below the falls the rock stands almost upright.
            if(behind>0) steep=Mathf.Lerp(steep,7.5f,Mathf.Clamp01(behind/Mathf.Max(8,d)*1.35f));
            float ragged=1+.45f*(Mathf.PerlinNoise(12+x*.045f,12+z*.045f)-.5f);
            if(e<=0) return floor+1.4f*Mathf.Pow(d/half,4);
            return floor+1.4f+Mathf.Min(e*steep*ragged,34*steep*ragged+.75f*(e-34));
        }

        // Where the low road leaves the ground to cross the gorge, in metres from Maple Rise.
        static Vector2 span;
        public static Vector2 Span
        {
            get
            {
                if(span.y>0) return span;
                var line=CityRoads.Between('6','7').Line;
                float from=0,to=0;
                for(float m=300;m<1700;m+=2)
                {
                    var p=line.At(m);
                    if(Gorge(p.x,p.z)>p.y-3.4f) continue;
                    if(from==0) from=m;
                    to=m;
                }
                return span=new Vector2(from-5,to+5);
            }
        }
        public static bool OnBridge(string road,float m,float margin=0)=>road=="67" && m>Span.x-margin && m<Span.y+margin;

        // What each terrace looks at: from and to in degrees, how fast the ground falls and how far.
        static readonly (char,float,float,float,float)[] Outlooks={('8',-22,68,.21f,520),('8',-20,38,.165f,860),('8',120,218,.05f,300),
            ('7',-24,66,.02f,190),('6',112,168,.10f,720),('9',302,360,.105f,640)};
        static float InView(char node,float from,float to,float x,float z,out float far)
        {
            var eye=CityRoads.Node(node);
            float dx=x-eye.x,dz=z-eye.z;
            far=Mathf.Sqrt(dx*dx+dz*dz);
            if(far>860) return 0;
            float off=Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(dx,dz)*Mathf.Rad2Deg,(from+to)*.5f))-(to-from)*.5f;
            return 1-Ease(-2,9,off);
        }
        // True where a tall tree would stand between a terrace and the lake or the city.
        public static bool Sightline(float x,float z,float reach=300)
        {
            foreach(var (id,from,to,_,_) in Outlooks)
                if(InView(id,from,to,x,z,out float far)>.3f && far<reach) return true;
            return false;
        }

        // How the land lies beside each road: the slope on its left and on its right.
        static Vector2 Lie(string id)
        {
            switch(id)
            {
                case "56":return new Vector2(.17f,.21f);
                case "68":return new Vector2(-.46f,-.34f);
                case "89":return new Vector2(-.50f,-.34f);
                case "67":return new Vector2(-.40f,.42f);
                case "79":return new Vector2(-.22f,.66f);
                case "9O":return new Vector2(.30f,-.26f);
                default:return Vector2.zero;
            }
        }

        // Drivers see the falls across a wide bowl. The road below them runs round its rim.
        static readonly Vector3 Curtain=new Vector3(-612,0,3546);
        const float BowlFrom=640,BowlTo=1190,BowlWest=-62,BowlEast=43;
        // For every two degrees around the falls: how far away the road is, and its height.
        static Vector2[] rim;
        static Vector2 Rim(float turn)
        {
            if(rim==null)
            {
                var line=CityRoads.Between('6','7').Line;
                var made=new Vector2[(int)(BowlEast-BowlWest)/2+2];
                for(float m=BowlFrom-60;m<BowlTo+20;m+=2)
                {
                    var p=line.At(m);
                    float dx=p.x-Curtain.x,dz=p.z-Curtain.z,far=Mathf.Sqrt(dx*dx+dz*dz);
                    int i=Mathf.RoundToInt((Mathf.Atan2(dx,dz)*Mathf.Rad2Deg-BowlWest)*.5f);
                    if(i>=0 && i<made.Length && (made[i].x==0 || far<made[i].x)) made[i]=new Vector2(far,p.y);
                }
                for(int i=1;i<made.Length;i++) if(made[i].x==0) made[i]=made[i-1];
                for(int i=made.Length-2;i>=0;i--) if(made[i].x==0) made[i]=made[i+1];
                rim=made;
            }
            float at=Mathf.Clamp((turn-BowlWest)*.5f,0,rim.Length-1.001f);
            return Vector2.Lerp(rim[(int)at],rim[(int)at+1],at-(int)at);
        }
        // How much of the bowl lies here, and how high its ground may be.
        static float Bowl(float x,float z,out float top)
        {
            top=0;
            float dx=x-Curtain.x,dz=z-Curtain.z;
            if(dz<4 || dx*dx+dz*dz>360*360) return 0;
            float turn=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg,far=Mathf.Sqrt(dx*dx+dz*dz);
            float inside=Ease(BowlWest-13,BowlWest,turn)*(1-Ease(BowlEast,BowlEast+12,turn));
            if(inside<=0) return 0;
            var edge=Rim(turn);
            top=Mathf.Lerp(169,edge.y-4.5f,Mathf.Clamp01(far/edge.x))+5*(Mathf.PerlinNoise(9+x*.021f,77+z*.021f)-.5f);
            return inside*Ease(26,52,far)*(1-Ease(edge.x-8,edge.x+24,far));
        }
        // Places on the road from which a driver looks at the falls.
        static Vector3[] eyes;
        // True where a tree of this height would stand in front of the falls.
        public static bool HidesFalls(Vector3 p,float tall)
        {
            if(p.x<-900 || p.x>-230 || p.z<3550 || p.z>3980) return false;
            if(eyes==null)
            {
                var line=CityRoads.Between('6','7').Line;
                var made=new List<Vector3>();
                for(float m=680;m<=1310;m+=15) made.Add(line.At(m)+Vector3.up*2.4f);
                eyes=made.ToArray();
            }
            foreach(var eye in eyes)
            {
                float dx=Curtain.x-eye.x,dz=Curtain.z-eye.z,whole=Mathf.Sqrt(dx*dx+dz*dz);
                float px=p.x-eye.x,pz=p.z-eye.z,along=(px*dx+pz*dz)/whole;
                if(along<3 || along>whole-22) continue;
                float share=along/whole,off=Mathf.Abs(px*dz-pz*dx)/whole;
                if(off<18*share+4.5f && p.y+tall>Mathf.Lerp(eye.y,182,share)) return true;
            }
            return false;
        }

        readonly struct Post
        {
            public readonly Vector3 At,Side;
            public readonly Vector2 Lie;
            public readonly float North;
            public Post(Vector3 at,Vector3 side,Vector2 lie,float north=0) { At=at;Side=side;Lie=lie;North=north; }
        }
        const float Around0=400,Soft0=34;
        Dictionary<(int,int),List<Post>> posts;
        List<Vector3> older;
        float[,] wild;

        static bool Crest(Street road)=>NightDistrict.Zone(road.Id)==NightDistrict.Crest;
        static bool InNorth(float x,float z)=>x>-1980 && x<2240 && z>1920;

        static float Blend(float a,float b,float k)
        {
            float h=Mathf.Clamp01(.5f+.5f*(b-a)/k);
            return Mathf.Lerp(b,a,h)-k*h*(1-h);
        }

        void PlacePosts()
        {
            var all=new List<Post>();
            older=new List<Vector3>();
            foreach(var road in CityRoads.Links)
            {
                if(Crest(road))
                {
                    for(float m=0;m<=road.Line.Length;m+=20)
                        if(!OnBridge(road.Id,m)) all.Add(new Post(road.Line.At(m),road.Line.Side(m),road.Id=="67" && m>BowlFrom && m<BowlTo?new Vector2(-.40f,-.20f):Lie(road.Id),road.Id=="87"?-.29f:0));
                }
                else if(road.Id.IndexOfAny(new[]{'N','O','5'})>=0)
                    for(float m=0;m<=road.Line.Length;m+=24) older.Add(road.Line.At(m));
            }
            // The shelf above the falls, the rim of the gorge and the shoulders of the ridge.
            foreach(var p in new[]{new Vector3(-612,242.5f,3500),new Vector3(-668,245,3512),new Vector3(-556,245,3512),new Vector3(-700,240,3585),new Vector3(-528,238,3590),
                new Vector3(-618,246,3440),new Vector3(-700,250,3440),new Vector3(-530,248,3440)})
                all.Add(new Post(p,Vector3.right,Vector2.zero));
            posts=new Dictionary<(int,int),List<Post>>();
            foreach(var post in all)
            {
                int i=Mathf.FloorToInt(post.At.x/Around0),j=Mathf.FloorToInt(post.At.z/Around0);
                for(int a=i-1;a<=i+1;a++)
                    for(int b=j-1;b<=j+1;b++)
                    {
                        if(!posts.TryGetValue((a,b),out var list)) posts[(a,b)]=list=new List<Post>();
                        list.Add(post);
                    }
            }
        }

        // The land at one point, from the height that it had before.
        float North(float x,float z,float land)
        {
            float shore=Shore(x,z);
            // High ground all round, so the water has a basin to lie in.
            float high=Ease(-1500,-950,x)*(1-Ease(1750,2150,x))*Ease(3230,3560,z);
            if(high>0) land=Mathf.Lerp(land,-Blend(-land,-(176+62*(Mathf.PerlinNoise(7+x*.0043f,9+z*.0043f)-.35f)),30),high);
            float inside=1-Ease(300,620,shore);
            if(inside>0)
            {
                // A wall of mountains closes the lake in the north, and the ground forms a bowl.
                float back=Ease(4640,5010,z)*(1-Ease(1500,1900,x))*Ease(-700,-250,x);
                float peaks=322+52*Mathf.Sin(x*.0061f+1.2f)+34*Mathf.Sin(x*.0173f+z*.004f)+110*(Mathf.PerlinNoise(3+x*.0062f,5+z*.0062f)-.4f);
                float rise=Mathf.Lerp(land,Mathf.Max(land,peaks),back);
                float bowl=shore<0?LakeLevel-1.6f-.07f*Mathf.Min(-shore,90):LakeLevel+.7f+.17f*shore+.00115f*shore*shore;
                land=Mathf.Lerp(land,Blend(rise,bowl+16*(Mathf.PerlinNoise(21+x*.011f,33+z*.011f)-.5f)*Ease(30,160,shore),36),inside);
            }
            float gap=float.MaxValue;
            if(posts.TryGetValue((Mathf.FloorToInt(x/Around0),Mathf.FloorToInt(z/Around0)),out var near))
            {
                float sum=0,weight=0;
                foreach(var post in near)
                {
                    float dx=x-post.At.x,dz=z-post.At.z,d=dx*dx+dz*dz;
                    if(d>Around0*Around0) continue;
                    if(d<gap) gap=d;
                    float w=1/(d+Soft0*Soft0);
                    w*=w;
                    float lane=dx*post.Side.x+dz*post.Side.z,wide=Mathf.Abs(lane);
                    sum+=w*(post.At.y+(lane<0?post.Lie.x:post.Lie.y)*wide/(1+wide/420)+post.North*dz);
                    weight+=w;
                }
                if(weight>0)
                {
                    gap=Mathf.Sqrt(gap);
                    float share=1-Ease(120,Around0-20,gap);
                    float last=float.MaxValue;
                    foreach(var p in older)
                    {
                        float dx=x-p.x,dz=z-p.z,d=dx*dx+dz*dz;
                        if(d<last) last=d;
                    }
                    share*=Ease(45,150,Mathf.Sqrt(last));
                    float shape=sum/weight+((Mathf.PerlinNoise(61+x*.0105f,29+z*.0105f)-.5f)*22+(Mathf.PerlinNoise(11+x*.031f,71+z*.031f)-.5f)*7)*Ease(36,130,gap);
                    land=Mathf.Lerp(land,shape,share);
                }
            }
            float open0=Bowl(x,z,out float cap)*Ease(17,40,gap);
            if(open0>0) land=Mathf.Lerp(land,Mathf.Min(land,cap),open0);
            // No hollow lies deeper than the lake.
            if(high>0) land=Mathf.Lerp(land,-Blend(-land,-(161+9*Mathf.PerlinNoise(17+x*.012f,57+z*.012f)),16),high);
            // The banks run down to the water, and the stream has its own valley.
            if(shore<170) land=shore<0?LakeLevel-1.6f-.07f*Mathf.Min(-shore,90):Mathf.Min(land,LakeLevel-.5f+.30f*shore+.0042f*shore*shore);
            land=Mathf.Min(land,Gorge(x,z));
            if(shore>=0 && shore<60) land=Mathf.Max(land,LakeLevel-.5f+.055f*shore);
            foreach(char id in "6789")
            {
                var c=CityRoads.Node(id);
                float dx=x-c.x,dz=z-c.z,d=dx*dx+dz*dz;
                if(d<230*230) land=Mathf.Min(land,c.y-1.2f+.9f*Mathf.Max(0,Mathf.Sqrt(d)-128));
            }
            // The ground falls away in front of each terrace, so that nothing hides the water below.
            foreach(var (id,from,to,fall,reach) in Outlooks)
            {
                float open=InView(id,from,to,x,z,out float far)*(1-Ease(reach-160,reach,far))*Ease(24,62,gap);
                if(open>0 && far>91) land=Mathf.Lerp(land,Mathf.Min(land,CityRoads.Node(id).y-4-fall*Mathf.Max(0,far-110)),open);
            }
            return land;
        }

        void NorthLand()
        {
            PlacePosts();
            wild=(float[,])height.Clone();
            for(int x=0;x<=Columns;x++)
                for(int z=0;z<=Rows;z++)
                {
                    float px=West+x*Step,pz=South+z*Step;
                    if(InNorth(px,pz)) height[x,z]=North(px,pz,height[x,z]);
                }
        }

        // Places that need the small squares: the shore, the valley and the cliff of the falls.
        IEnumerable<(Vector3 at,float radius)> NorthDetail()
        {
            for(float t=0;t<=1;t+=.012f) yield return (StreamAt(t),t<.55f?98:78);
            for(float t=0;t<=1;t+=.2f) yield return (BrookAt(t),60);
            for(float x=100;x<1400;x+=22)
                for(float z=4200;z<5000;z+=22)
                    if(Mathf.Abs(Shore(x,z))<24) yield return (new Vector3(x,LakeLevel,z),46);
        }

        float Wild(float x,float z)
        {
            float u=(x-West)/Step,v=(z-South)/Step;
            int i=Mathf.Clamp(Mathf.FloorToInt(u),0,Columns-1),j=Mathf.Clamp(Mathf.FloorToInt(v),0,Rows-1);
            float a=u-i,b=v-j;
            return Mathf.Lerp(Mathf.Lerp(wild[i,j],wild[i+1,j],a),Mathf.Lerp(wild[i,j+1],wild[i+1,j+1],a),b);
        }
    }
}
