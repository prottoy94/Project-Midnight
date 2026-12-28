using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Midnight
{
    // The water of North Crest and what stands beside it: the falls, the stream, the lake
    // with its pavilion, the terraces at the four junctions and the forest on the slopes.
    internal sealed partial class QuayStreets
    {
        // Where mist rises: place, size in metres, how thick it is and how much it drifts.
        public readonly List<(Vector3 at,float size,float thick,float drift)> Vapours=new List<(Vector3,float,float,float)>();

        // Triangles with a depth, a distance along the flow and the share of white water.
        sealed class Sheet
        {
            readonly List<Vector3> points=new List<Vector3>();
            readonly List<Vector2> flow=new List<Vector2>();
            readonly List<Color32> tone=new List<Color32>();
            readonly List<int> tris=new List<int>(),backs=new List<int>();
            public int Add(Vector3 p,float across,float along,float depth,float white,bool runs)
            {
                points.Add(p);flow.Add(new Vector2(across,along));
                tone.Add(new Color32((byte)(Mathf.Clamp01(depth/4)*255),(byte)(Mathf.Clamp01(white)*255),0,(byte)(runs?255:0)));
                return points.Count-1;
            }
            public void Quad(int a,int b,int c,int d,bool both=false)
            {
                foreach(int i in new[]{a,b,c,a,c,d}) tris.Add(i);
                if(both) foreach(int i in new[]{a,c,b,a,d,c}) backs.Add(i);
            }
            public void Build(string name,Transform parent,Material finish,List<Mesh> owned)
            {
                if(tris.Count==0) return;
                vertexTotal+=points.Count;
                var mesh=new Mesh {name=name,indexFormat=IndexFormat.UInt32};
                mesh.SetVertices(points);mesh.SetUVs(0,flow);mesh.SetColors(tone);mesh.SetTriangles(tris,0);
                mesh.RecalculateNormals();
                // The back faces share these corners. They come later, or both sides would cancel out.
                if(backs.Count>0) { tris.AddRange(backs);mesh.SetTriangles(tris,0); }
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                var child=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                child.transform.SetParent(parent,false);
                child.GetComponent<MeshFilter>().sharedMesh=mesh;
                child.GetComponent<MeshRenderer>().sharedMaterial=finish;
            }
        }

        IEnumerable<int> NorthScenery()
        {
            var finish=Kit.Tint("FFFFFF",24);
            var place=new GameObject("North Crest").transform;
            place.SetParent(streets,false);
            var b=new MarketBuilder(Lamps);
            void Finish()
            {
                b.shell.Build(place,finish,world,false,LargeLayer);
                b.trim.Build(place,finish,world,false,SmallLayer);
                b.Renew();
            }
            Lake(place);yield return 0;
            Falls(place,b);Finish();Flush(place,world);yield return 0;
            Bowl(b,Finish);yield return 0;
            LakeSide(place,b,Finish);Finish();Flush(place,world);yield return 0;
            // Mist lies on the lake and in the valley behind the crest.
            var dice=new Dice(4711);
            for(int i=0;i<44;i++)
            {
                var p=new Vector3(dice.Between(150,1230),0,dice.Between(4330,4760));
                if(CityLandscape.Shore(p.x,p.z)>-6) continue;
                p.y=CityLandscape.LakeLevel+dice.Between(2.2f,5.5f);
                Vapours.Add((p,dice.Between(26,52),dice.Between(.16f,.34f),1));
            }
            for(int i=0;i<16;i++)
            {
                var p=CityLandscape.StreamAt(.10f+i*.05f)+new Vector3(dice.Between(-14,14),0,dice.Between(-8,8));
                p.y+=dice.Between(4,11);
                Vapours.Add((p,dice.Between(20,38),dice.Between(.18f,.34f),1));
            }
            foreach(string id in new[]{"68","89"})
            {
                var road=CityRoads.Between(id[0],id[1]).Line;
                for(float m=260;m<road.Length-160;m+=92)
                {
                    var p=road.Lane(m,-dice.Between(52,120));
                    p.y=land.Elevation(p)+dice.Between(5,11);
                    Vapours.Add((p,dice.Between(34,62),dice.Between(.16f,.30f),1));
                }
            }
            yield return 0;
        }

        // ----- Water -----

        void Lake(Transform place)
        {
            var sheet=new Sheet();
            const float cell=11,west=-420,south=4090;
            const int columns=176,rows=74;
            var index=new int[columns+1,rows+1];
            var deep=new float[columns+1,rows+1];
            float level=CityLandscape.LakeLevel;
            for(int i=0;i<=columns;i++)
                for(int j=0;j<=rows;j++)
                {
                    index[i,j]=-1;
                    deep[i,j]=level-land.Elevation(new Vector3(west+i*cell,0,south+j*cell));
                }
            int Corner(int i,int j)
            {
                if(index[i,j]<0) index[i,j]=sheet.Add(new Vector3(west+i*cell,level,south+j*cell),0,0,deep[i,j],0,false);
                return index[i,j];
            }
            for(int i=0;i<columns;i++)
                for(int j=0;j<rows;j++)
                {
                    float most=Mathf.Max(Mathf.Max(deep[i,j],deep[i+1,j]),Mathf.Max(deep[i,j+1],deep[i+1,j+1]));
                    if(most<-.5f) continue;
                    sheet.Quad(Corner(i,j),Corner(i,j+1),Corner(i+1,j+1),Corner(i+1,j));
                }
            // The stream: it is white below the falls and grows calm on its way to the lake.
            const int across=8;
            int[] last=null;
            float along=0;
            var before=CityLandscape.StreamAt(0);
            for(int i=0;i<=170;i++)
            {
                float t=i/170f;
                var c=CityLandscape.StreamAt(t);
                var way=CityLandscape.StreamAt(Mathf.Min(1,t+.004f))-CityLandscape.StreamAt(Mathf.Max(0,t-.004f));
                way.y=0;way.Normalize();
                along+=Vector3.Distance(c,before);before=c;
                CityLandscape.Stream(c.x,c.z,out _,out float floor,out float half,out _,out _);
                float y=floor+.34f+(t<.03f?.16f:0);
                if(y<level+.05f && t>.4f) break;
                var side=Vector3.Cross(Up,way);
                var row=new int[across+1];
                for(int k=0;k<=across;k++)
                {
                    float x=(k/(float)across*2-1)*half*.92f;
                    var p=c+side*x;p.y=y;
                    float depth=y-land.Elevation(p);
                    float white=Mathf.Clamp01(1-along/52)+.55f*Mathf.Clamp01(1-along/240);
                    row[k]=sheet.Add(p,x,along,depth,white,true);
                }
                if(last!=null) for(int k=0;k<across;k++) sheet.Quad(last[k],row[k],row[k+1],last[k+1]);
                last=row;
            }
            // The brook on the ridge that feeds the falls.
            last=null;along=0;before=CityLandscape.BrookAt(0);
            for(int i=0;i<=24;i++)
            {
                var c=CityLandscape.BrookAt(i/24f);
                var way=CityLandscape.BrookAt(Mathf.Min(1,(i+1)/24f))-CityLandscape.BrookAt(Mathf.Max(0,(i-1)/24f));
                way.y=0;way.Normalize();
                along+=Vector3.Distance(c,before);before=c;
                var side=Vector3.Cross(Up,way);
                float y=land.Elevation(c)+.30f;
                var row=new int[3];
                for(int k=0;k<3;k++) { var p=c+side*((k-1)*Mathf.Lerp(3,8,i/24f));p.y=y;row[k]=sheet.Add(p,(k-1)*4,along,.4f,.35f,true); }
                if(last!=null) for(int k=0;k<2;k++) sheet.Quad(last[k],row[k],row[k+1],last[k+1]);
                last=row;
            }
            sheet.Build("Water",place,Kit.Tint("0E2A33",Water),world);
        }

        // The place where the ground breaks away towards the falls.
        float Lip(float x)
        {
            float z=3486,top=land.Elevation(new Vector3(x,0,z));
            while(z<3640 && land.Elevation(new Vector3(x,0,z+3))>top-7) z+=1;
            return z;
        }

        // Five strands follow the cliff down from the ridge into a pool.
        void Falls(Transform place,MarketBuilder b)
        {
            var sheet=new Sheet();
            var foot=CityLandscape.StreamAt(0);
            const int columns=10,rows=30;
            foreach(var (middle,width,ahead,force) in new[]{(-612f,20f,1.9f,1f),(-627.6f,5f,1.4f,.74f),(-596.4f,6f,1.5f,.78f),(-633.6f,2f,1.1f,.62f),(-590.2f,2.4f,1.1f,.62f)})
            {
                var index=new int[columns+1,rows+1];
                for(int i=0;i<=columns;i++)
                {
                    float u=i/(float)columns*2-1,x=middle+u*width*.5f;
                    // Find the edge of the cliff at this place, then walk down along it.
                    float z=Lip(x);
                    var path=new List<Vector3>();
                    float y=land.Elevation(new Vector3(x,0,z-1))+.4f;
                    path.Add(new Vector3(x,y,z-2));
                    for(float d=z;d<z+70;d+=.7f)
                    {
                        float ground=land.Elevation(new Vector3(x,0,d))+.5f;
                        y=Mathf.Min(y,ground);
                        path.Add(new Vector3(x,Mathf.Max(y,foot.y+.2f),d+ahead));
                        if(y<=foot.y+.5f) break;
                        // The water ends where the cliff does. It never runs over the grass.
                        if(d>z+8 && y<foot.y+12 && ground-land.Elevation(new Vector3(x,0,d+5))<1.6f) break;
                    }
                    float length=0;
                    for(int k=1;k<path.Count;k++) length+=Vector3.Distance(path[k-1],path[k]);
                    int at=0;float run=0;
                    for(int j=0;j<=rows;j++)
                    {
                        float want=length*j/rows;
                        while(at+2<path.Count && run+Vector3.Distance(path[at],path[at+1])<want) { run+=Vector3.Distance(path[at],path[at+1]);at++; }
                        float part=Vector3.Distance(path[at],path[at+1]);
                        var p=Vector3.Lerp(path[at],path[at+1],part>0?Mathf.Clamp01((want-run)/part):0);
                        // Free water arches away from the rock and spreads a little.
                        float fall=j/(float)rows;
                        p.z+=1.6f*Mathf.Sin(fall*Mathf.PI)*(1-.5f*u*u);
                        p.x+=u*width*.16f*fall;
                        index[i,j]=sheet.Add(p,(u+1)*.5f*width+middle*.37f,want,2,force*(1-.55f*Mathf.Pow(Mathf.Abs(u),3)),true);
                    }
                }
                for(int i=0;i<columns;i++) for(int j=0;j<rows;j++) sheet.Quad(index[i,j],index[i,j+1],index[i+1,j+1],index[i+1,j],true);
            }
            sheet.Build("Falls",place,Kit.Tint("DCE8EE",Falling),world);

            // Rocks beside the falls, on the cliff and in the stream.
            var dice=new Dice(612);
            // On the edge they part the water, and at the foot they break it.
            foreach(var (x,size) in new[]{(-623.7f,3.4f),(-600.8f,3.0f),(-631.4f,2.2f),(-592.3f,2.3f),(-637,3.6f),(-586,3.4f),(-616.5f,1.3f),(-608,1.1f)})
            {
                float z=Lip(x)-size*.35f;
                b.Crag(new Vector3(x,land.Elevation(new Vector3(x,0,z))-size*.30f,z),size,(int)(x*-7));
            }
            for(int i=0;i<18;i++)
            {
                float x=-636+i*2.8f+dice.Between(-1,1),z=Lip(x);
                while(z<3600 && land.Elevation(new Vector3(x,0,z))>foot.y+3.5f) z+=.5f;
                b.Crag(new Vector3(x,land.Elevation(new Vector3(x,0,z))-.9f,z+.6f),dice.Between(1.8f,3.9f),i+20);
            }
            for(int i=0;i<16;i++)
            {
                float g=i/16f*Mathf.PI*2;
                var p=foot+new Vector3(Mathf.Cos(g)*dice.Between(15,21),0,Mathf.Sin(g)*dice.Between(11,17)+6);
                p.y=land.Elevation(p)-.3f;
                b.Crag(p,dice.Between(1.1f,3.2f),i+50);
            }
            for(int i=0;i<64;i++)
            {
                float t=.03f+.62f*i/64f;
                CityLandscape.Stream(CityLandscape.StreamAt(t).x,CityLandscape.StreamAt(t).z,out _,out _,out float half,out _,out _);
                var way=(CityLandscape.StreamAt(t+.01f)-CityLandscape.StreamAt(t)).normalized;
                float off=(dice.Chance(.55f)?dice.Between(.45f,.85f):dice.Between(0,.45f))*half*(dice.Chance(.5f)?-1:1);
                var p=CityLandscape.StreamAt(t)+Vector3.Cross(Up,way)*off;
                p.y=land.Elevation(p)-.2f;
                b.Crag(p,dice.Between(.6f,2.3f),i+90);
            }
            // Maples and pines on the rim, lit from below.
            for(int i=0;i<26;i++)
            {
                float g=(i/25f-.5f)*2;
                var p=new Vector3(-612+g*62+Mathf.Sign(g)*13,0,3506+66*g*g*g*g+dice.Between(-7,3));
                p.y=land.Elevation(p)-.2f;
                // They stand beside the water, and nothing hangs in front of it.
                if(Mathf.Abs(p.x+612)<19 && p.z>3500) p.z=3494;
                if(i%4==3) b.Pine(p,dice.Between(8,12),new Vector3(0,0,1),i); else b.Grove(p,dice.Between(1.5f,2.1f),i,Reds[i%6]);
                if(i%4==0) Lamps.Glow(p+new Vector3(0,1.2f,3.6f),"FFB070",24,24);
            }
            // Floodlights: cool light on the water, warm light on the rock beside it.
            foreach(var (x,z,h,power,cool) in new[]{(-631f,3582f,13f,300f,true),(-593,3583,13,300,true),(-612,3596,13,320,true),(-652,3574,12,110,false),(-572,3576,12,130,false),(-668,3580,9,150,false),(-556,3584,9,150,false)})
            {
                var p=new Vector3(x,0,z);p.y=land.Elevation(p)+h;
                Lamps.Glow(p,cool?"D4E6FF":"FFB878",power,cool?92:60);
            }
            for(int i=0;i<9;i++) Twinkle(new Vector3(-612+dice.Between(-8,8),foot.y+4+i*7,3548-i*2.6f),200,false);
            for(int i=0;i<9;i++) Vapours.Add((foot+new Vector3(dice.Between(-15,15),3.5f+i*1.7f,dice.Between(-6,16)-i*.6f),dice.Between(15,25),Mathf.Lerp(.55f,.13f,i/8f),.4f));
        }

        // Maples, stones and small lights on the floor of the bowl below the road.
        void Bowl(MarketBuilder b,System.Action finish)
        {
            var dice=new Dice(676);
            int lit=0;
            for(int i=0;i<420;i++)
            {
                float turn=dice.Between(-64,52)*Mathf.Deg2Rad,far=dice.Between(48,250);
                var p=new Vector3(-612+Mathf.Sin(turn)*far,0,3546+Mathf.Cos(turn)*far);
                CityLandscape.Stream(p.x,p.z,out _,out _,out float half,out _,out _);
                float wet=CityLandscape.Stream(p.x,p.z,out _,out _,out _,out _,out _);
                if(wet<half*.95f || NearestRoad(p,out _,out _)<24 || Cliff(p)) continue;
                p.y=land.Elevation(p)-.15f;
                int k=i%7;
                if(k<3 && !CityLandscape.HidesFalls(p,9.5f))
                {
                    b.Grove(p,dice.Between(1.3f,1.9f),i,Reds[i%6],i%3!=0);
                    if(i%3==0) { Lamps.Glow(p+new Vector3(0,.8f,1.8f),"FFB870",20,24);lit++; }
                }
                else if(k==3) { if(!Cliff(p,.45f)) b.Crag(p,dice.Between(.8f,2.6f),i); }
                else if(k==4 && i%3==0) { b.StoneLantern(p,Vector3.forward,1.4f);Lamps.Glow(p+new Vector3(0,2.6f,.5f),"FFB866",26,26);Twinkle(p+Up*2.4f,150); }
                else b.Shrub(p,dice.Between(.4f,1.1f),i,i%5==0?0x9A4A22:i%5==1?0xB5641F:0x44603A);
                if(i%60==59) finish();
            }
            finish();
        }

        // ----- The lake side -----

        // The pavilion stands on the bearing of the moon, seen from the terrace at Mirror Lake.
        public static readonly Vector3 MoonWay=new Vector3(.34f,0,1).normalized;
        void LakeSide(Transform place,MarketBuilder b,System.Action finish)
        {
            float level=CityLandscape.LakeLevel;
            var centre=CityRoads.Node('7');
            var hall=CityLandscape.Pavilion;
            b.LakeHall(hall,-MoonWay);
            finish();
            // From the terrace a stair leads down to a jetty and a crooked bridge to the pavilion.
            var across=Vector3.Cross(Up,MoonWay);
            float ToShore() { for(float d=108;d<190;d+=1) { var p=centre+MoonWay*d+across*-9;if(land.Elevation(p)<level-.6f) return d; } return 140; }
            float shore=ToShore();
            Vector3 top=centre+MoonWay*112.5f-across*9-Up*.03f,low=centre+MoonWay*(shore+2)-across*9;low.y=level+.75f;
            b.Stairs(top,low,3.4f);
            var bends=new List<Vector3>{low};
            float end=Vector3.Dot(hall-centre,MoonWay)-CityLandscape.PavilionRadius*.60f,start=shore+2;
            for(int i=1;i<=7;i++)
            {
                float d=Mathf.Lerp(start,end,i/7f),x=i==7?0:(i%2==0?-11.5f:-4.5f)*Mathf.Lerp(1,.45f,i/7f);
                var p=centre+MoonWay*d+across*x;p.y=level+.75f;
                bends.Add(p);
            }
            b.Boardwalk(bends,2.6f);
            finish();
            // Small boats with a lantern each, some at the jetty and some on the open water.
            var dice=new Dice(77);
            for(int i=0;i<26;i++)
            {
                Vector3 p=i<5?bends[1+i%3]+across*(-5-i*3.4f)+MoonWay*(i*1.7f):new Vector3(dice.Between(230,1120),0,dice.Between(4350,4600));
                if(CityLandscape.Shore(p.x,p.z)>-13 || (p-hall).sqrMagnitude<34*34 || i>=5 && Mathf.Abs(Vector3.Dot(p-centre,across))<17 && p.z<hall.z) continue;
                p.y=level;
                b.Boat(p,Quaternion.Euler(0,dice.Between(0,360),0)*Vector3.forward,i);
                Twinkle(p+Up*1.6f,170);
                if(i%4==3) finish();
            }
            finish();
            // An island with one old pine and a lantern.
            foreach(var (x,z,r) in new[]{(742f,4452f,9f),(905f,4436f,6f)})
            {
                var p=new Vector3(x,level-1.4f,z);
                for(int k=0;k<11;k++)
                {
                    float g=k*Mathf.PI*2/11;
                    b.Crag(p+new Vector3(Mathf.Cos(g)*r*.72f,0,Mathf.Sin(g)*r*.62f),dice.Between(1.8f,3.4f)*r/9,k);
                }
                b.Mound(p,r,3.1f,(int)x);
                b.Pine(p+Up*2.5f,r*1.35f,new Vector3(.8f,0,-.5f),(int)x);
                b.StoneLantern(p+new Vector3(-r*.42f,2.2f,-r*.35f),Vector3.back,1.5f);
                Lamps.Glow(p+new Vector3(-r*.42f,5.0f,-r*.35f-1),"FFB866",60,30);
                for(int k=0;k<7;k++) b.Shrub(p+new Vector3(dice.Between(-.6f,.6f)*r,2.2f,dice.Between(-.5f,.5f)*r),dice.Between(.5f,1),k,k%3==0?0x9A4A22:0x47603A);
                Twinkle(p+Up*4.6f,190);
            }
            // Reeds and rocks along the shore below the road.
            var line=CityRoads.Between('7','9').Line;
            for(float m=110;m<720;m+=3.4f)
                for(int k=0;k<2;k++)
                {
                    float off=11;
                    var p=line.Lane(m,-off);
                    while(off<150 && land.Elevation(p)>level-.25f) { off+=2;p=line.Lane(m,-off); }
                    if(off>=150) break;
                    p=line.Lane(m+dice.Between(-1.7f,1.7f),-off+dice.Between(-1.5f,4));
                    p.y=Mathf.Max(land.Elevation(p),level-.35f);
                    if(dice.Chance(.16f)) b.Crag(p-Up*.2f,dice.Between(.5f,1.8f),(int)m); else b.Reeds(p,(int)(m*3)+k);
                }
        }

        // ----- Junctions -----

        // Verges, trees and terraces around the four junctions of the crest.
        void CrestRim(char node,Vector3 centre,List<Vector3> exits)
        {
            CrestArt(node,centre,exits);
            var b=new MarketBuilder(Lamps);
            var gravel=Paint("4A443C",18);
            var bank=Paint("223049",17);
            var finish=Kit.Tint("FFFFFF",24);
            void Finish() { b.shell.Build(streets,finish,world,false,LargeLayer);b.trim.Build(streets,finish,world,false,SmallLayer);b.Renew(); }
            for(int i=0;i<72;i++)
            {
                Vector3 a=Quaternion.Euler(0,i*5,0)*Vector3.forward,c=Quaternion.Euler(0,i*5+5,0)*Vector3.forward,f=(a+c).normalized;
                float turn=i*5+2.5f;
                if(exits.Exists(v=>Vector3.Dot(v,f)>.965f)) continue;
                if(Overlook(node,turn)) { Terrace(centre,a,c,i,b);continue; }
                Vector3 p=centre+a*99.9f-Up*.05f,q=centre+c*99.9f-Up*.05f,s=centre+a*108-Up*.3f,t=centre+c*108-Up*.3f;
                gravel.Quad(p,s,t,q,true);
                Vector3 u=centre+a*127,w=centre+c*127;
                u.y=land.Elevation(u)-.1f;w.y=land.Elevation(w)-.1f;
                bank.Quad(s,u,w,t,true);
                float Ground(float r) { var at=centre+f*r;return Mathf.Max(land.Elevation(at),Mathf.Lerp(centre.y-.3f,Mathf.Min(centre.y+30,(u.y+w.y)*.5f),(r-108)/19)); }
                var pivot=centre+f*106;
                if(i%4==1)
                {
                    HillLamp(pivot-f*3+Up*.05f,-f,Vector3.Cross(Up,f),centre.y);
                    Lamps.Street(pivot+Up*5.2f-f*4,centre.y,CityLamps.Warm,320,104);
                    Twinkle(pivot+Up*5,190);
                }
                else if(i%4==3)
                {
                    var at=centre+f*102.6f-Up*.1f;
                    b.StoneLantern(at,-f,1.35f);
                    Lamps.Glow(at+Up*2.4f-f*.4f,"FFB866",15,18);
                }
                for(int k=0;k<4;k++)
                {
                    var dice=new Dice(node*97+i*13+k*5);
                    float r=k==0?dice.Between(104.5f,109):dice.Between(110,126);
                    var way=Quaternion.Euler(0,turn+dice.Between(-2.4f,2.4f),0)*Vector3.forward;
                    var at=centre+way*r;
                    at.y=r<108?centre.y-.25f:Ground(r);
                    if(CityLandscape.Reserved(at,4)) continue;
                    if(k==0) b.Shrub(centre+way*103+Up*-.1f,dice.Between(.4f,.8f),i,i%4==0?0x9A4A22:0x3E5A34);
                    if(k<2 && node!='6') { b.Pampas(centre+way*(102.4f+k*1.4f)+Up*-.1f,.85f,i*7+k); }
                    switch(node)
                    {
                        case '6':
                            if(k==0 && i%2==0) { b.Arbour(at,dice.Between(1,1.25f),i,Reds[(i/2)%6]);if(i%4==0) Lamps.Glow(at+Up*.7f-f*2.2f,"FFBE80",30,26); }
                            else if(k>1) b.Grove(at,dice.Between(1.7f,2.2f),i+k,Reds[(i+k)%6],true);
                            break;
                        case '7':
                            if(k==0 && i%2==0) { b.Grove(at,dice.Between(1.5f,2),i,Reds[(i/2+1)%6]);if(i%4==0) Lamps.Glow(at+Up*.7f-f*2f,"FFBE80",24,24); }
                            else if(k>1) b.Sugi(at,dice.Between(18,27),dice.Between(2.4f,3.2f),i*4+k,1);
                            break;
                        case '8':
                            if(k==1) b.Pampas(at,1.1f,i*5);
                            if(k==2 && i%3==0) b.Pine(at,dice.Between(6,9),-f,i*4+k);
                            break;
                        default:
                            if(k<2 && i%2==k) b.Pine(at,dice.Between(7,12),-f,i*4+k); else if(k==3) b.Sugi(at,dice.Between(15,22),dice.Between(2.3f,3),i,1);
                            break;
                    }
                }
                if(i%12==11) Finish();
            }
            switch(node)
            {
                case '6':
                    // A rest house in the maples beside the terrace.
                    b.Pavilion(centre+Quaternion.Euler(0,150,0)*Vector3.forward*108.6f-Up*.05f,-(Quaternion.Euler(0,150,0)*Vector3.forward),3.5f);
                    break;
                case '8':
                    b.MoonGate(centre+MoonWay*109.4f-Up*.03f,-MoonWay);
                    for(int s=-1;s<=1;s+=2) Lamps.Glow(centre+MoonWay*106.6f+Vector3.Cross(Up,MoonWay)*(s*5.4f)+Up*.8f,"FFC48A",44,24);
                    b.Pavilion(centre+Quaternion.Euler(0,206,0)*Vector3.forward*108.4f-Up*.02f,-(Quaternion.Euler(0,206,0)*Vector3.forward),3.3f);
                    break;
                case '9':
                    var spot=Quaternion.Euler(0,341,0)*Vector3.forward;
                    b.Cranes(centre+spot*107.4f-Up*.03f,-spot);
                    for(int s=-1;s<=1;s+=2) Lamps.Glow(centre+spot*104.2f+Vector3.Cross(Up,spot)*(s*4)+Up*.9f,"FFD8A8",56,22);
                    break;
            }
            Finish();
        }

        // A wooden terrace on stone, with a low rail, benches and lights in the floor.
        void Terrace(Vector3 centre,Vector3 a,Vector3 c,int i,MarketBuilder b)
        {
            // It lies a few steps lower than the road, so drivers look over its rail to the water.
            const float edge=109;
            b.shell.Quad(centre+a*99.9f,centre+c*99.9f,centre+c*99.9f-Up*2.4f,centre+a*99.9f-Up*2.4f,true);b.shell.Coat(0x7C7A6A,Rubble);
            centre-=Up*2.2f;
            Vector3 p=centre+a*99.9f-Up*.03f,q=centre+c*99.9f-Up*.03f,r=centre+c*edge-Up*.03f,s=centre+a*edge-Up*.03f;
            b.shell.Quad(p,s,r,q,true);b.shell.Coat(i%2==0?0x86643F:0x7E5D3A,MarketBuilder.Timber);
            float fall=Mathf.Max(3,centre.y-Mathf.Min(land.Elevation(s),land.Elevation(r))+2);
            b.shell.Quad(s-Up*.02f,r-Up*.02f,r-Up*fall,s-Up*fall,true);b.shell.Coat(0x7C7A6A,Rubble);
            foreach(var end in new[]{a,c})
            {
                b.shell.Quad(centre+end*99.9f-Up*.04f,centre+end*edge-Up*.04f,centre+end*edge-Up*fall,centre+end*99.9f-Up*fall,true);b.shell.Coat(0x7C7A6A,Rubble);
            }
            b.shell.Quad(s+Up*.02f-a*.35f,r+Up*.02f-c*.35f,r+Up*.02f+c*.15f,s+Up*.02f+a*.15f,true);b.shell.Coat(0x9A958A,MarketBuilder.Cement);
            Paint("657384",Railing).Panel(s,r,1.1f);
            var f=(a+c).normalized;var side=Vector3.Cross(Up,f);
            var spot=centre+f*(edge-1.1f);
            if(i%2==0)
            {
                EdgeLight(spot,-f,side);
                Twinkle(spot+Up*1.2f,120);
            }
            else if(i%4==1)
            {
                var seat=centre+f*(edge-4.6f);
                b.shell.Box(seat+Up*.46f,f,new Vector3(3.2f,.11f,.62f));b.shell.Coat(0x9A6E44,MarketBuilder.Timber);
                b.shell.Box(seat+Up*.2f,f,new Vector3(2.4f,.42f,.36f));b.shell.Coat(0x8E8A7E,MarketBuilder.Cement);
            }
        }

        // ----- The forest on the slopes -----

        // Nothing grows on the cliffs of North Crest, or in front of the falls.
        bool Bare(Vector3 p)=>p.z>2600 && (p.z>3518 && p.z<3612 && Mathf.Abs(p.x+612)<36 || Cliff(p));

        // Steeper than one in one: bare rock.
        bool Cliff(Vector3 p,float slope=1)
        {
            const float reach=2.5f;
            Vector3 low=land.Vertex(1,1),high=land.Vertex(CityLandscape.Columns-1,CityLandscape.Rows-1);
            if(p.x<low.x || p.z<low.z || p.x>high.x || p.z>high.z) return false;
            float east=land.Elevation(p+Vector3.right*reach)-land.Elevation(p-Vector3.right*reach),north=land.Elevation(p+Vector3.forward*reach)-land.Elevation(p-Vector3.forward*reach);
            return east*east+north*north>4*slope*slope*reach*reach;
        }

        // Maples and cedars in drifts. Nothing rises into the view from the crest road.
        void NorthWoods(int x,int z,int span)
        {
            var origin=land.Vertex(x,z);
            float size=span*CityLandscape.Step;
            if(origin.x>2300 || origin.x+size<-2050 || origin.z+size<2380) return;
            const int block=8;
            const float range=760;
            var finish=Kit.Tint("FFFFFF",24);
            var b=new MarketBuilder(Lamps);
            for(int bx=x;bx<x+span;bx+=block)
                for(int bz=z;bz<z+span;bz+=block)
                {
                    var corner=land.Vertex(bx,bz)+new Vector3(block,0,block)*(CityLandscape.Step*.5f);
                    if(NearestRoad(corner,out _,out _)>range+170) continue;
                    for(int i=bx;i<bx+block;i++)
                        for(int j=bz;j<bz+block;j++)
                            for(int k=0;k<9;k++)
                            {
                                var dice=new Dice(i*1637+j*53+k*11);
                                var p=land.Vertex(i,j)+new Vector3((k%3+dice.Next())*9.33f,0,(k/3+dice.Next())*9.33f);
                                p.y=land.Elevation(p);
                                float gap=NearestRoad(p,out var road,out float m);
                                if(NightDistrict.Zone(road.Id)!=NightDistrict.Crest || gap<30.5f || gap>range || Bare(p)) continue;
                                // The passes have already planted the slopes that they share.
                                if(gap>150 && wooded!=null && wooded.Contains((i,j))) continue;
                                if(CityLandscape.Reserved(p,6) || CityLandscape.Shore(p.x,p.z)<3 && p.y<CityLandscape.LakeLevel+1) continue;
                                float stream=CityLandscape.Stream(p.x,p.z,out float t,out _,out float half,out _,out _);
                                if(p.z>3540 && t<.95f && stream<half*.95f) continue;
                                bool clear=true;
                                foreach(char id in road.Id) clear&=(CityRoads.Node(id)-p).sqrMagnitude>129*129;
                                if(!clear) continue;
                                var kind=Along(road,m);
                                float over=road.Line.At(m).y;
                                bool lake=kind==Scenery.Shore && Vector3.Dot(p-road.Line.At(m),road.Line.Side(m))<0;
                                // Drifts of red and gold among the dark cedars.
                                float drift=Mathf.PerlinNoise(p.x*.011f+7,p.z*.011f+19);
                                bool maple=drift>.47f || gap<90 && dice.Chance(.4f);
                                bool open=kind==Scenery.Pampas || kind==Scenery.Bends || kind==Scenery.Pines && gap<70;
                                if(!dice.Chance(lake?.12f:open?.42f:gap<66?.80f:gap<150?.60f:gap<330?.44f:.34f)) continue;
                                float tall=dice.Between(15,27);
                                if(open && kind!=Scenery.Pines && gap<330) { if(p.y+tall*(maple?.55f:1)>over-1.5f) continue; }
                                if(kind==Scenery.Bends && gap<60 && dice.Chance(.6f)) continue;
                                if(Hides(p,tall)) continue;
                                if(CityLandscape.HidesFalls(p,tall)) continue;
                                if(lake) { b.Pine(p,dice.Between(7,11),Vector3.back,k+i);continue; }
                                if(maple && gap<230) b.Grove(p,dice.Between(1.7f,2.5f),k+i,Reds[(i/3+j/4+k%2)%6],true);
                                else if(maple) b.Crown(p,dice.Between(4.5f,7.5f),dice.Between(8,13),k+i*3+j,Reds[(i/3+j/4+k%2)%6]);
                                else b.Sugi(p-Up*.4f,tall,dice.Between(2.9f,4.1f)*(gap<120?1:gap<330?1.4f:1.8f),k+i+j,gap<74?0:gap<330?-1:-2);
                            }
                    b.shell.Build(streets,finish,world,false,LargeLayer);
                    b.trim.Build(streets,finish,world,false,SmallLayer);
                    b.Renew();
                }
        }

        sealed partial class MarketBuilder
        {
            // A tall maple whose limbs reach over the road.
            static readonly Habit Arch=new Habit(3.9f,10.1f,6.1f,.82f,2.15f,11,LeafSheet.Maple,LeafSheet.Maple,0x54483E);
            public void Arbour(Vector3 root,float size,int k,int rgb)=>
                Grow(root-Up*.2f,Arch,size,k,new[]{rgb,Shade(rgb,1.14f),Shade(rgb,.86f),0xD98A2C});

            // A round crown far up a slope.
            public void Crown(Vector3 root,float r,float tall,int k,int rgb)
            {
                const int sides=5;
                float turn=k*1.7f;
                Vector3 P(int i,float reach,float y)=>root+Flat(turn+i*Mathf.PI*2/sides)*reach+Up*y;
                for(int i=0;i<sides;i++)
                {
                    Vector3 a=P(i,r*.72f,tall*.18f),b=P(i+1,r*.72f,tall*.18f),c=P(i+1,r*.9f,tall*.55f),d=P(i,r*.9f,tall*.55f),top=root+Up*tall;
                    float g=turn+i*Mathf.PI*2/sides,h=g+Mathf.PI*2/sides;
                    shell.Quad(a,d,c,b);shell.Crown(rgb,Tinted46,new Vector2(g,-.4f),new Vector2(h,.25f));
                    shell.Quad(d,top,top,c);shell.Crown(Shade(rgb,1.1f),Tinted46,new Vector2(g,.25f),new Vector2(h,1.2f));
                }
            }

            // A rough, layered rock.
            public void Crag(Vector3 at,float r,int k)
            {
                var dice=new Dice(k*53+11);
                const int sides=7;
                int rgb=k%3==0?0x6E6A62:k%3==1?0x5C5A54:0x77736A;
                float turn=dice.Between(0,6.28f);
                var rim=new Vector3[4,sides];
                for(int ring=0;ring<4;ring++)
                    for(int i=0;i<sides;i++)
                    {
                        float g=turn+i*Mathf.PI*2/sides+ring*.17f,reach=r*new[]{1.05f,1.0f,.72f,.30f}[ring]*dice.Between(.82f,1.14f);
                        rim[ring,i]=at+new Vector3(Mathf.Cos(g)*reach,r*new[]{-.5f,.28f,.72f,.98f}[ring]*dice.Between(.92f,1.10f),Mathf.Sin(g)*reach*.86f);
                    }
                for(int ring=0;ring<3;ring++)
                    for(int i=0;i<sides;i++)
                    {
                        int n=(i+1)%sides;
                        shell.Quad(rim[ring,i],rim[ring+1,i],rim[ring+1,n],rim[ring,n]);
                        shell.Coat(Shade(rgb,ring==2?1.12f:ring==1?1:.82f),Cement);
                    }
                for(int i=1;i+1<sides;i+=2) { shell.Quad(rim[3,0],rim[3,(i+2)%sides],rim[3,i+1],rim[3,i]);shell.Coat(Shade(rgb,1.16f),Cement); }
            }

            // Grass on a small island.
            public void Mound(Vector3 at,float r,float tall,int k)
            {
                const int sides=10;
                for(int i=0;i<sides;i++)
                {
                    Vector3 a=Flat(i*Mathf.PI*2/sides),b=Flat((i+1)*Mathf.PI*2/sides);
                    shell.Quad(at+a*r,at+a*(r*.62f)+Up*(tall*.8f),at+b*(r*.62f)+Up*(tall*.8f),at+b*r);
                    shell.Quad(at+a*(r*.62f)+Up*(tall*.8f),at+Up*tall,at+Up*tall,at+b*(r*.62f)+Up*(tall*.8f));
                    shell.Coat(0x3C4E2C,Cement);
                }
            }

            public void Fern(Vector3 p,float r,int k)
            {
                var dice=new Dice(k*17+3);
                for(int i=0;i<9;i++)
                {
                    float g=i*.698f+dice.Between(-.2f,.2f);
                    Vector3 way=Flat(g),side=new Vector3(-way.z,0,way.x),mid=p+way*(r*.5f)+Up*(r*dice.Between(.42f,.62f)),tip=p+way*r*dice.Between(.9f,1.15f)+Up*(r*dice.Between(.12f,.36f));
                    trim.Quad(p-side*.02f,mid-side*(r*.13f),mid+side*(r*.13f),p+side*.02f,true);
                    trim.Quad(mid-side*(r*.13f),tip,tip,mid+side*(r*.13f),true);
                    trim.Coat(i%3==0?0x5E7E3E:0x4A6A34,Tinted46);
                }
            }

            // Pampas grass: a fountain of thin leaves and silver plumes that nod in the wind.
            const int Plume=63;
            public void Pampas(Vector3 p,float size,int k)
            {
                var dice=new Dice(k*5+1);
                for(int i=0;i<9;i++)
                {
                    float g=dice.Between(0,6.28f),h=dice.Between(.75f,1.25f)*size;
                    Vector3 way=Flat(g),side=new Vector3(-way.z,0,way.x),foot=p+way*(dice.Between(.02f,.22f)*size);
                    Vector3 bend=foot+way*(h*.20f)+Up*(h*.74f),tip=foot+way*(h*.74f)+Up*(h*dice.Between(.62f,.86f));
                    trim.Quad(foot-side*.018f,bend-side*.015f,bend+side*.015f,foot+side*.018f,true);
                    trim.Quad(bend-side*.015f,tip,tip,bend+side*.015f,true);
                    trim.Coat(i%3==0?0x9C9A60:0x6E7C42,Tinted46);
                }
                // The wind comes over the ridge from one side.
                var wind=new Vector3(.80f,0,-.60f);
                for(int i=0;i<4;i++)
                {
                    var way=Flat(dice.Between(0,6.28f));
                    float h=dice.Between(1.45f,2.15f)*size,length=dice.Between(.42f,.62f)*size;
                    Vector3 foot=p+way*.08f,neck=foot+way*(h*.16f)+wind*(h*.07f)+Up*h,side=Vector3.Cross(Up,(way+wind*1.4f).normalized);
                    trim.Quad(foot-side*.008f,neck-side*.007f,neck+side*.007f,foot+side*.008f,true);
                    trim.Coat(0xA89A6A,Tinted46);
                    var lean=(way*.5f+wind).normalized;
                    for(int j=0;j<2;j++)
                    {
                        // A plume is a feather that rises and then nods. The shader cuts its hem into threads.
                        float full=length*(j==0?1.25f:.9f),wide=full*(j==0?.17f:.14f);
                        Vector3 root=neck-Up*(.03f+.10f*j),fan=(side*(j==0?.86f:.5f)+Up*(j==0?.30f:-.62f)).normalized;
                        Vector3 Spine(float t)=>root+Up*(full*(.98f*t-.56f*t*t))+lean*(full*(.10f*t+.62f*t*t))+side*(full*.10f*(j*2-1)*t);
                        float Half(float t)=>wide*Mathf.Pow(Mathf.Sin(Mathf.PI*Mathf.Lerp(.10f,.97f,t)),.75f);
                        for(int s=0;s<3;s++)
                        {
                            float t0=s/3f,t1=(s+1)/3f;
                            Vector3 a=Spine(t0),c=Spine(t1),x0=fan*Half(t0),x1=fan*Half(t1);
                            for(int e=-1;e<=1;e+=2)
                            {
                                trim.Quad(a+x0*e,a,c,c+x1*e,true);
                                trim.Crown(j==0?0xF0E8D6:0xDCD0B8,Plume,new Vector2(i*3+j+t0*1.6f,-.1f),new Vector2(i*3+j+t1*1.6f,.75f));
                            }
                        }
                    }
                }
            }

            public void Reeds(Vector3 p,int k)
            {
                var dice=new Dice(k*29+1);
                for(int i=0;i<10;i++)
                {
                    var way=Flat(dice.Between(0,6.28f));var side=new Vector3(-way.z,0,way.x);
                    var foot=p+new Vector3(dice.Between(-.8f,.8f),-.1f,dice.Between(-.8f,.8f));
                    float h=dice.Between(1.3f,2.4f);
                    Vector3 bend=foot+way*(h*.10f)+Up*(h*.68f),tip=foot+way*(h*.42f)+Up*h;
                    trim.Quad(foot-side*.02f,bend-side*.02f,bend+side*.02f,foot+side*.02f,true);
                    trim.Quad(bend-side*.02f,tip,tip,bend+side*.02f,true);
                    trim.Coat(i%3==0?0xA79A62:0x74803F,Tinted46);
                }
            }

            // Leaves that hang over the edge of a roof.
            public void Trail(Vector3 top,Vector3 outward,float length,int k)
            {
                var dice=new Dice(k*41+9);
                int count=3+(int)(length*2.2f);
                for(int i=0;i<count;i++)
                {
                    float t=i/(float)count;
                    var at=top+Vector3.Cross(Up,outward)*dice.Between(-1.3f,1.3f)+outward*dice.Between(.04f,.22f)-Up*(length*t);
                    var way=(-Up+outward*dice.Between(-.1f,.5f)).normalized;
                    var across=Vector3.Cross(way,outward).normalized;
                    float half=dice.Between(.30f,.48f);
                    shell.Spray(at,across*half,way*half,at-outward,Up*.5f,k%4==0?0xA84A22:Shade(0x4E6E38,dice.Between(.8f,1.15f)),Sprig,LeafSheet.Shrub);
                }
            }

            // A square paper lantern on a slim post.
            public void LanternPost(Vector3 p,Vector3 face,int k)
            {
                lot=new MarketLot(p-Up*.1f,face,0,0,0,k,"",0);
                Box(0x33291F,Timber,0,.62f,0,.12f,1.3f,.12f);
                Box(0xFFBE6E,Paper,0,1.52f,0,.34f,.52f,.34f);
                for(int i=0;i<4;i++) Box(0x33291F,Timber,(i%2*2-1)*.17f,1.52f,(i/2*2-1)*.17f,.04f,.56f,.04f,true);
                Cap(0,1.80f,0,.36f,.04f,.17f,4,0,0x2A3034,Cement,1,1);
            }

            // A low wooden boat with one lantern.
            public void Boat(Vector3 p,Vector3 face,int k)
            {
                lot=new MarketLot(p,face,0,0,0,k,"",0);
                const float half=2.7f;
                Vector3 Hull(float t,int s,bool top)
                {
                    float wide=.62f*(1-Mathf.Pow(Mathf.Abs(t),2.6f));
                    return At(s*wide*(top?1:.66f),(top?.46f+.34f*t*t:-.25f+.26f*t*t),t*half);
                }
                for(int i=0;i<8;i++)
                {
                    float a=i/4f-1,b=(i+1)/4f-1;
                    for(int s=-1;s<=1;s+=2) { shell.Quad(Hull(a,s,false),Hull(b,s,false),Hull(b,s,true),Hull(a,s,true),true);shell.Coat(0x5E4330,Timber); }
                    shell.Quad(Hull(a,-1,false)+Up*.14f,Hull(b,-1,false)+Up*.14f,Hull(b,1,false)+Up*.14f,Hull(a,1,false)+Up*.14f,true);shell.Coat(0x7A5A3E,Timber);
                }
                Box(0x7A5A3E,Timber,0,.34f,-.9f,1.05f,.06f,.3f);
                Box(0x33291F,Timber,0,.9f,1.2f,.07f,1.3f,.07f);
                Box(k%3==0?0xFF9A58:0xFFC27A,Paper,0,1.62f,1.2f,.42f,.54f,.42f);
                Box(0x2A3034,Timber,0,1.93f,1.2f,.56f,.07f,.56f);
                lamps.Glow(At(0,1.6f,1.2f),k%3==0?0xFF9A58:0xFFBE74,24,22);
            }

            public void Stairs(Vector3 top,Vector3 low,float wide)
            {
                var run=low-top;run.y=0;
                var way=run.normalized;var side=Vector3.Cross(Up,way);
                int steps=Mathf.CeilToInt((top.y-low.y)/.34f);
                for(int i=0;i<steps;i++)
                {
                    var p=Vector3.Lerp(top,low,(i+.5f)/steps);
                    shell.Box(p-Up*.35f,way,new Vector3(wide,.7f,run.magnitude/steps+.05f));
                    shell.Coat(0x9A958A,Rubble47);
                    if(i%6!=2) continue;
                    for(int s=-1;s<=1;s+=2)
                    {
                        LanternPost(p+side*(s*(wide*.5f+.3f)),-way,i);
                        if(s>0) lamps.Glow(p+Up*1.7f,0xFFBE74,20,18);
                    }
                }
                // A low wall on both sides follows the slope and hides the ends of the steps.
                int parts=Mathf.CeilToInt((low-top).magnitude/2.6f);
                for(int i=0;i<parts;i++)
                    for(int s=-1;s<=1;s+=2)
                    {
                        Vector3 In(int k)=>Vector3.Lerp(top,low,k/(float)parts)+side*(s*(wide*.5f-.04f))+Up*.34f;
                        Vector3 a=In(i),b=In(i+1),o=side*(s*.52f),down=Up*-1.5f;
                        shell.Quad(a,b,b+o,a+o,true);shell.Coat(0xA6A196,Rubble47);
                        shell.Quad(a+o,a+o+down,b+o+down,b+o,true);shell.Coat(0x8C877C,Rubble47);
                        shell.Quad(a,a+down*.4f,b+down*.4f,b,true);shell.Coat(0x8C877C,Rubble47);
                    }
            }

            // A crooked bridge of planks just above the water.
            public void Boardwalk(List<Vector3> line,float wide)
            {
                for(int i=0;i+1<line.Count;i++)
                {
                    Vector3 a=line[i],b=line[i+1],f=(b-a).normalized,side=Vector3.Cross(Up,f);
                    a-=f*(wide*.45f);b+=f*(wide*.45f);
                    float length=Vector3.Distance(a,b);
                    shell.Box((a+b)*.5f-Up*.09f,f,new Vector3(wide,.18f,length));shell.Coat(i%2==0?0x8A6640:0x80603C,Timber);
                    int posts=Mathf.Max(2,Mathf.RoundToInt(length/3.2f));
                    for(int k=0;k<=posts;k++)
                        for(int s=-1;s<=1;s+=2)
                        {
                            var p=Vector3.Lerp(a,b,k/(float)posts)+side*(s*(wide*.5f-.08f));
                            shell.Box(p-Up*.55f,f,new Vector3(.16f,2.6f,.16f));shell.Coat(0x5E4330,Timber);
                        }
                    for(int s=-1;s<=1;s+=2) Rod(shell,a+side*(s*(wide*.5f-.08f))+Up*.62f,b+side*(s*(wide*.5f-.08f))+Up*.62f,.09f,0x9C2E1C,Timber);
                    var mark=line[i+1]+side*(wide*.5f+.12f);
                    if(i+2<line.Count) { LanternPost(mark,-side,i);lamps.Glow(mark+Up*1.5f-side*.5f,0xFFBE74,30,24); }
                }
            }

            // Two storeys on posts in the lake: lit paper screens, open verandas and deep roofs.
            public void LakeHall(Vector3 centre,Vector3 face)
            {
                var yard=new MarketLot(centre,face,0,0,0,907,"",0);
                lot=yard;seed=907;dice=new Dice(907);
                const int wood=0x4A3222,red=0x9C2E1C,tile=0x3C484E;
                const float deck=.95f,wide=12.5f,room=7.4f,upper=5.0f;
                // The platform and its posts.
                Box(0x86643F,Timber,0,deck-.12f,0,wide*2,.24f,wide*2);
                Box(red,Timber,0,deck-.36f,0,wide*2+.1f,.26f,wide*2+.1f);
                for(int i=-3;i<=3;i++) for(int j=-3;j<=3;j++) if(Mathf.Abs(i)==3 || Mathf.Abs(j)==3 || (i+j)%2==0) Box(wood,Timber,i*wide/3.1f,-.9f,j*wide/3.1f,.38f,3.4f,.38f);
                for(int side=0;side<4;side++)
                {
                    var out0=Quaternion.Euler(0,side*90,0)*face;
                    lot=new MarketLot(centre,out0,0,0,0,907+side,"",0);
                    // The rail at the edge, open in the middle of the side with the bridge.
                    for(int k=-6;k<=6;k++)
                    {
                        if(side==0 && Mathf.Abs(k)<2) continue;
                        Box(red,Timber,k*wide/6.1f,deck+.5f,wide-.2f,.13f,1.05f,.13f);
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        float from=side==0?wide*.24f:0;
                        foreach(float y in new[]{.55f,.92f}) Box(red,Timber,s*(from+wide)*.5f,deck+y,wide-.2f,wide-from,.08f,.09f);
                    }
                    // Ground floor: four bays of paper screens behind a veranda with posts.
                    Box(wood,Timber,0,deck+3.30f,room+.02f,room*2,.24f,.18f);
                    Box(wood,Timber,0,deck+.12f,room+.02f,room*2,.24f,.18f);
                    for(int k=0;k<4;k++)
                    {
                        float x=(k-1.5f)*room*.5f;
                        Pane(x,deck+1.72f,room,room*.5f-.16f,2.95f,k==1 || k==2?0xFFCE8A:0xFFD9A0,Paper,20+k+side*4);
                        for(int j=1;j<6;j++) Box(wood,Timber,x,deck+.25f+j*.5f,room+.03f,room*.5f-.16f,.045f,.04f);
                        for(int j=-1;j<=1;j++) Box(wood,Timber,x+j*room*.125f,deck+1.72f,room+.03f,.045f,2.95f,.04f);
                    }
                    for(int k=0;k<=4;k++) Box(wood,Timber,(k-2)*room*.5f,deck+1.72f,room+.05f,.26f,3.4f,.26f);
                    for(int k=0;k<=4;k++) Box(red,Timber,(k-2)*room*.62f,deck+1.75f,room+2.6f,.24f,3.5f,.24f);
                    Box(red,Timber,0,deck+3.40f,room+2.6f,room*2.6f,.26f,.24f);
                    for(int k=-1;k<=1;k+=2) Globe(At(k*room*.62f,deck+2.75f,room+2.6f),.34f,0xFF7A3C);
                    // Upper floor behind a narrow balcony.
                    const float y1=deck+5.55f;
                    Box(red,Timber,0,y1+.62f,upper+1.25f,upper*2+2.6f,.08f,.09f);Box(red,Timber,0,y1+.28f,upper+1.25f,upper*2+2.6f,.08f,.09f);
                    for(int k=-3;k<=3;k++) Box(red,Timber,k*(upper+1.2f)/3,y1+.35f,upper+1.25f,.11f,.75f,.11f);
                    for(int k=0;k<3;k++)
                    {
                        float x=(k-1)*upper*.667f;
                        Pane(x,y1+1.45f,upper,upper*.667f-.16f,2.5f,k==1?0xFFC880:0xFFD9A0,Paper,60+k+side*3);
                        for(int j=1;j<5;j++) Box(wood,Timber,x,y1+.2f+j*.5f,upper+.03f,upper*.667f-.16f,.04f,.04f);
                        for(int j=-1;j<=1;j++) Box(wood,Timber,x+j*upper*.165f,y1+1.45f,upper+.03f,.04f,2.5f,.04f);
                    }
                    for(int k=0;k<=3;k++) Box(wood,Timber,(k-1.5f)*upper*.667f,y1+1.45f,upper+.05f,.22f,2.9f,.22f);
                    Box(wood,Timber,0,y1+2.82f,upper+.04f,upper*2,.24f,.2f);
                    lamps.Glow(At(0,deck+2.2f,room+4.4f),0xFFBE74,130,46);
                    lamps.Glow(At(room*.9f,y1+1.4f,upper+3),0xFFBE74,54,34);
                }
                lot=yard;
                Box(0xC9B48C,Timber,0,deck+3.6f,0,room*2+5,.18f,room*2+5);
                // The lower roof runs round the upper floor, and the top roof comes to a point.
                Cap(0,deck+3.75f,0,(room+4.7f)*1.4142f,(upper+1.0f)*1.4142f,1.75f,4,0,tile,Glazed,8,3);
                Box(0x86643F,Timber,0,deck+5.48f,0,upper*2+2.7f,.16f,upper*2+2.7f);
                Cap(0,deck+8.55f,0,(upper+3.1f)*1.4142f,.24f,4.1f,4,0,tile,Glazed,7,5);
                Drum(0,deck+12.5f,0,.42f,.42f,8,Gold,Alloy);
                Ball(At(0,deck+13.35f,0),new Vector3(.40f,.62f,.40f),Gold,Alloy,8,6);
                // Water lanterns at the corners of the platform.
                for(int i=0;i<4;i++)
                {
                    var p=yard.Point((i%2*2-1)*(wide-1),deck,(i/2*2-1)*(wide-1));
                    StoneLantern(p,face,1.15f);
                    lamps.Glow(p+Up*2.2f,0xFFB866,26,24);
                }
            }

            // A ring of pale stone. From the terrace the moon stands inside it.
            public void MoonGate(Vector3 foot,Vector3 face)
            {
                lot=new MarketLot(foot,face,0,0,0,5,"",0);
                const float radius=4.7f,thick=.52f,deep=.95f;
                const int cuts=40;
                float middle=radius+.55f;
                for(int i=0;i<cuts;i++)
                {
                    float a=i*Mathf.PI*2/cuts,b=(i+1)*Mathf.PI*2/cuts;
                    Vector3 P(float g,float r,float z)=>At(Mathf.Sin(g)*r,middle-Mathf.Cos(g)*r,z);
                    float n=radius,o=radius+thick;
                    shell.Quad(P(a,n,deep*.5f),P(a,o,deep*.5f),P(b,o,deep*.5f),P(b,n,deep*.5f),true);
                    shell.Quad(P(a,n,-deep*.5f),P(a,o,-deep*.5f),P(b,o,-deep*.5f),P(b,n,-deep*.5f),true);
                    shell.Quad(P(a,o,-deep*.5f),P(a,o,deep*.5f),P(b,o,deep*.5f),P(b,o,-deep*.5f),true);
                    shell.Quad(P(a,n,-deep*.5f),P(a,n,deep*.5f),P(b,n,deep*.5f),P(b,n,-deep*.5f),true);
                    shell.Coat(i%5==0?0xBDB7A8:0xC9C3B4,Cement);
                    // A thin line of light on the inside.
                    shell.Quad(P(a,n-.02f,-.06f),P(a,n-.02f,.06f),P(b,n-.02f,.06f),P(b,n-.02f,-.06f),true);
                    shell.Coat(0xFFD9A0,Light);
                }
                Box(0x9A958A,Rubble47,0,.12f,0,6.4f,.55f,2.6f);
                Box(0xA8A294,Cement,0,.46f,0,4.6f,.22f,1.7f);
                for(int s=-1;s<=1;s+=2)
                {
                    Crag(At(s*4.6f,-.2f,.2f),1.05f,s+3);
                    for(int k=0;k<5;k++) Pampas(At(s*(5.5f+k*.5f),.05f,.5f-(k%3)*.5f),.8f,k*3+s);
                }
            }

            // Two cranes in pale metal, one with raised wings.
            public void Cranes(Vector3 foot,Vector3 face)
            {
                var yard=new MarketLot(foot,face,0,0,0,9,"",0);
                lot=yard;
                const int pale=0xE4E2D8,ink=0x23262A;
                Drum(0,0,0,2.9f,.42f,16,0x8E8A7E,Rubble47);
                Cap(0,.42f,0,2.9f,.1f,.04f,16,0,0xA39D90,Cement,1,1);
                void Bird(float x,float size,float lean,bool wings)
                {
                    Vector3 B(float u,float y,float z)=>At(x+u*size*lean,.44f+y*size,z*size);
                    // Legs, body, neck, head and bill.
                    for(int s=-1;s<=1;s+=2) { shell.Limb(B(.06f*s,0,.10f*s),B(.02f*s,.95f,.05f*s),.030f*size,.026f*size,5,ink,Alloy,0);shell.Limb(B(.02f*s,.95f,.05f*s),B(-.10f,1.75f,.05f*s),.026f*size,.045f*size,5,ink,Alloy,1); }
                    Vector3[] spine={B(-.95f,1.62f,0),B(-.50f,1.80f,0),B(0,1.95f,0),B(.36f,2.12f,0),B(.54f,2.42f,0),B(.50f,2.80f,0),B(.60f,3.16f,0),B(.80f,3.36f,0),B(.98f,3.36f,0),B(1.42f,3.28f,0)};
                    float[] girth={.03f,.20f,.32f,.22f,.11f,.075f,.065f,.085f,.055f,.010f};
                    for(int i=0;i+1<spine.Length;i++) shell.Limb(spine[i],spine[i+1],girth[i]*size,girth[i+1]*size,7,i>=4 && i<=5 || i==8?ink:pale,Alloy,i);
                    shell.Box(B(.84f,3.45f,0),lot.Across,new Vector3(.10f,.05f,.16f)*size);shell.Coat(0xC2321C,Alloy);
                    for(int s=-1;s<=1;s+=2)
                    {
                        if(!wings)
                        {
                            // Folded: a smooth shield along the body with dark tips over the tail.
                            for(int k=0;k<4;k++)
                            {
                                float y=2.06f-.11f*k,z=s*(.20f+.075f*k-.012f*k*k);
                                shell.Quad(B(.30f-.06f*k,y,z),B(-.55f,y-.12f,z+.02f*s),B(-.55f,y-.26f,z+.03f*s),B(.24f-.06f*k,y-.14f,z+.03f*s),true);shell.Coat(Shade(pale,1-.04f*k),Alloy);
                                shell.Quad(B(-.55f,y-.12f,z+.02f*s),B(-1.10f-.05f*k,y-.40f,z*.45f),B(-1.10f-.05f*k,y-.40f,z*.45f),B(-.55f,y-.26f,z+.03f*s),true);shell.Coat(k>1?ink:pale,Alloy);
                            }
                            continue;
                        }
                        // Raised: an arm from the shoulder, short feathers on it and long ones beyond the wrist.
                        Vector3 shoulder=B(.18f,2.08f,s*.20f),wrist=B(.34f,3.05f,s*1.05f),hand=B(.16f,3.62f,s*1.62f);
                        shell.Limb(shoulder,wrist,.075f*size,.055f*size,6,pale,Alloy,0);
                        shell.Limb(wrist,hand,.055f*size,.020f*size,6,pale,Alloy,1);
                        const int feathers=13;
                        for(int k=0;k<feathers;k++)
                        {
                            float t=k/(feathers-1f),n=(k+1.35f)/(feathers-1f);
                            Vector3 Arm(float u)=>u<.55f?Vector3.Lerp(shoulder,wrist,u/.55f):Vector3.Lerp(wrist,hand,Mathf.Min(1,(u-.55f)/.45f));
                            float reach=Mathf.Lerp(.72f,1.22f,Mathf.SmoothStep(0,1,t*1.25f)),swing=Mathf.Lerp(1.42f,.18f,t*t);
                            // From back and down at the body to up and out at the tip.
                            var way=(B(-Mathf.Sin(swing),Mathf.Cos(swing)*.92f-.30f*(1-t),s*.55f*t)-B(0,0,0)).normalized;
                            Vector3 a=Arm(t),c=Arm(Mathf.Min(1,n)),tipA=a+way*(reach*size),mid=(a+c)*.5f+way*(reach*size*.70f);
                            var wide=(c-a)*.62f;
                            shell.Quad(a,mid-wide,mid+wide,c,true);shell.Coat(t>.62f?ink:Shade(pale,.93f+.05f*(k%2)),Alloy);
                            shell.Quad(mid-wide,tipA,tipA,mid+wide,true);shell.Coat(t>.36f?ink:Shade(pale,.93f+.05f*(k%2)),Alloy);
                        }
                    }
                }
                Bird(-.75f,1.35f,1,true);
                Bird(1.15f,1.12f,-1,false);
            }
        }
    }
}
