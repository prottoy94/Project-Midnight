using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // The physical streets stay loaded during retries and free driving.
    internal sealed class QuayStreets
    {
        public readonly TrainingGround Kit;
        readonly Transform streets = new GameObject("Harbour / G-D-E-H").transform;
        public readonly GameObject Event = new GameObject("R01 / temporary closures");
        public readonly GameObject Line = new GameObject("R01 / racing line");
        readonly List<Mesh> batches = new List<Mesh>();
        readonly Transform beacon;
        readonly Material night=Resources.Load<Material>("HarbourNight");
        readonly GameObject circuit=new GameObject("Quay Lights");
        readonly GameObject ferry=new GameObject("Last Ferry");
        const string Mint="3CF2E6", Coral="FF576F", Ice="BDE6FF";

        public static Vector3 Pos(RoadPoint p, float y=0) => new Vector3(p.X,y,p.Z);
        public static Quaternion Facing(RoadPoint p) => Quaternion.LookRotation(new Vector3(p.FX,0,p.FZ));

        Transform Piece(Transform parent,string name,float distance,float lane,float h,Vector3 dimensions,
                        string color,bool solid=false,bool sprint=false)
        {
            var p=QuayRoute.Point(distance,sprint).Lane(lane);
            var t=Kit.Part(parent,name,Pos(p,h),dimensions,color,solid);
            t.rotation=Facing(p);
            if(night && name=="Road" && (distance<180 || distance>3020))
                t.GetComponent<MeshRenderer>().sharedMaterial=Kit.Tint("232E48",3);
            if(night && (name=="Tower" || name=="Freight"))
                t.GetComponent<MeshRenderer>().sharedMaterial=Kit.Tint(color,1);
            return t;
        }

        public QuayStreets(Material original)
        {
            Kit = new TrainingGround(night ? night : original,false);
            Kit.Part(streets,"Street foundation",new Vector3(2300,-.2f,-70),new Vector3(2350,.4f,1380),"12172A",true);
            circuit.transform.SetParent(Event.transform,false);
            ferry.transform.SetParent(Event.transform,false);
            Line.transform.SetParent(circuit.transform,false);
            for (int m=0; m<QuayRoute.Length; m+=10)
            {
                Piece(streets,"Road",m,0,.002f,new Vector3(21,.004f,11.6f),"283449");
                Piece(streets,"Divider",m,0,.014f,new Vector3(.14f,.01f,3.3f),"96ABB9");
                Piece(Line.transform,"Apex",m,2.8f,.049f,new Vector3(.25f,.025f,4),Mint);
                for(int side=-1;side<=1;side+=2)
                {
                    bool junction=Junction(m);
                    string neon = side<0 ? Mint : Coral;
                    if(!junction)
                    {
                        Piece(streets,"Margin",m,side*9.65f,.023f,new Vector3(.2f,.02f,11.5f),neon);
                        if(m%40==0)
                        {
                            Piece(streets,"Post",m,side*11,2,new Vector3(.25f,4,.25f),"3E5273");
                            Piece(streets,"Lantern",m,side*11,4,new Vector3(.6f,.45f,.6f),Ice);
                        }
                    }
                    if((side<0 && m>=1340 && m<=1550) || m%40!=0 || junction || Junction(m+10) || Junction(m-10)) continue;
                    float height=16+(m/10*17+side*3+71)%51;
                    if (side>0 || m<2300)
                    {
                        float offset=side*(32+(m/10%4)*3);
                        Piece(streets,"Tower",m,offset,height*.5f,new Vector3(24,height,24),
                            m%80==0 ? "16203B" : "1D2950");
                        Piece(streets,"Sign",m,offset-side*12.1f,7,new Vector3(.25f,4,2),neon);
                        Piece(streets,"Roof trim",m,offset,height,new Vector3(24.2f,.25f,24.2f),
                            m%80==0 ? "457BA2":"9D5269");
                    }
                    else
                    {
                        Piece(streets,"Pier light",m,-16,2,new Vector3(.55f,4,.55f),Mint);
                    }
                }
            }
            Kit.Part(streets,"Harbour",new Vector3(1800,.008f,-506),new Vector3(870,.01f,148),"0C3458");
            for(int i=0;i<35;i++)
                Kit.Part(streets,"Reflection",new Vector3(1430+i*21,.02f,-464-i%5*13),
                    new Vector3(.55f,.01f,10+i%7*3),i%2==0?"266682":"493F67");

            foreach(int d in new[]{0,800,1500,2300})
            {
                foreach(int side in new[]{-1,1})
                {
                    Piece(streets,"Junction exit",d,side*39,.006f,new Vector3(58,.008f,18),"29354A");
                    Piece(streets,"Crossing",d,side*14,.024f,new Vector3(.45f,.02f,17),Ice);
                    Piece(circuit.transform,"Race barrier",d,side*11,.65f,new Vector3(.6f,1.3f,19),Coral,true);
                }
            }
            for(int d=0;d<3200;d+=100)
            {
                string tint=d==0 ? Coral : Mint;
                foreach(int side in new[]{-1,1})
                    Piece(circuit.transform,"Timing post",d,side*9.9f,3,new Vector3(.34f,6,.34f),tint);
                Piece(circuit.transform,"Timing beam",d,0,6,new Vector3(20,.32f,.45f),tint);
            }
            for(int i=0;i<20;i++)
                Piece(circuit.transform,"Finish",0,i-9.5f,.035f,new Vector3(1,.03f,1),i%2==0 ? Ice : "171928");
            // Keep the physics foundation and event barriers separate from visual batches.
            Extension();
            Garage();
            Batch(streets);
            Batch(Line.transform);
            Batch(circuit.transform);
            Batch(ferry.transform);
            beacon=Kit.Part(Event.transform,"Next gate",Vector3.zero,new Vector3(19,.06f,.4f),"FFCF53");
            Line.SetActive(false);
        }

        public void Select(bool sprint,bool debug)
        {
            circuit.SetActive(!sprint);
            ferry.SetActive(sprint);
            Line.SetActive(debug && !sprint);
            sprintLine.SetActive(debug && sprint);
        }

        readonly GameObject sprintLine=new GameObject("Sprint line");

        void Extension()
        {
            sprintLine.transform.SetParent(ferry.transform,false);
            for(int d=0;d<=3680;d+=10)
            {
                if(d>=1700)
                {
                    Piece(streets,"Glass Mile",d,0,.007f,new Vector3(21,.004f,11.6f),"27354A",false,true);
                    Piece(streets,"Divider",d,0,.019f,new Vector3(.14f,.01f,3),"8499A7",false,true);
                    for(int side=-1;side<=1;side+=2)
                    {
                        if(d>1770 || side==1)
                            Piece(streets,"Margin",d,side*9.65f,.023f,new Vector3(.22f,.02f,11.5f),side<0?Mint:Coral,false,true);
                        if(d>1820 && d%40==0)
                        {
                            float h=d<2700?32+d%53:6+d%13;
                            Piece(streets,"Freight",d,side*32,h*.5f,new Vector3(25,h,24),side<0?"253650":"1B233D",false,true);
                            Piece(streets,"Lightbox",d,side*19,5,new Vector3(1,3,14),d<2700?"54AEE4":"E98544",false,true);
                        }
                    }
                }
                if(d<=3600 && d%100==0)
                {
                    foreach(int side in new[]{-1,1})
                        Piece(ferry.transform,"Post",d,side*9.9f,3,new Vector3(.35f,6,.35f),Mint,false,true);
                    Piece(ferry.transform,"Beam",d,0,6,new Vector3(20,.35f,.45f),d==3600?Coral:Mint,false,true);
                }
                if(d<=3600) Piece(sprintLine.transform,"Line",d,1,.054f,new Vector3(.3f,.03f,4),Mint,false,true);
            }
            Piece(ferry.transform,"Race barrier",1380,0,1,new Vector3(19,2,.5f),Coral,true);
            Piece(circuit.transform,"Race barrier",1820,0,1,new Vector3(19,2,.5f),Coral,true,true);
            for(int i=0;i<20;i++)
                Piece(ferry.transform,"Finish",3600,i-9.5f,.036f,new Vector3(1,.03f,1),i%2==0 ? Ice : "171928",false,true);
            Batch(sprintLine.transform);
        }

        public static RoadPoint Bay => QuayRoute.At(0).Lane(-20);

        void Garage()
        {
            Piece(streets,"Workshop",0,-35,5,new Vector3(19,10,38),"213459",true);
            Piece(streets,"Roller door",0,-25.4f,2.5f,new Vector3(.3f,5,12),"132138");
            Piece(streets,"Canopy",0,-22,5,new Vector3(8,.3f,16),Mint);
            for(int j=0;j<12;j++)
                Piece(streets,"Door slat",0,-25.17f,.25f+j*.39f,new Vector3(.12f,.075f,12),"294168");
            foreach(int sign in new[]{-1,1})
            {
                Piece(streets,"Bay marking",0,-20+sign*2.4f,.04f,new Vector3(.09f,.04f,14),Mint);
                for(int j=0;j<8;j++)
                    Piece(streets,"Hatching",sign*5,-23.5f+j,.04f,new Vector3(.46f,.04f,.8f),"96ACC8")
                        .Rotate(0,30,0);
            }
            for(int i=-1;i<=1;i+=2)
                Piece(streets,"Bay lamp",i*7,-25,2.6f,new Vector3(.6f,5,.8f),Coral);
            // Broken reflections beneath the alternating neon shopfronts.
            for(int d=-175;d<=165;d+=20)
            {
                if(Mathf.Abs(d)<15) continue;
                var hue=(d+175)%40==0;
                Piece(streets,"Arcade",d,-20,4,new Vector3(7,8,17),"1B2341");
                Piece(streets,"Fascia",d,-16.4f,5,new Vector3(.18f,1.8f,15),hue?Mint:Coral);
                for(int j=0;j<8;j++)
                {
                    Piece(streets,"Window",d-7+2*j,-16.3f,2,new Vector3(.13f,2.7f,1.55f),hue?"306181":"7B425D");
                    Piece(streets,"Awning",d-7+2*j,-16,3.8f,new Vector3(1.4f,.24f,1.8f),j%2==0?"273653":"354465");
                }
            }
            foreach(int side in new[]{-1,1})
            {
                var light= new GameObject("Workshop glow").AddComponent<Light>();
                light.transform.position=Pos(Bay,4)+Vector3.forward*side*5;
                light.type=LightType.Point;
                light.range=17;
                light.intensity=6;
                light.color=side<0 ? Color.cyan : new Color(1,.18f,.35f);
                light.shadows=LightShadows.None;
            }
        }

        static bool Junction(int m)
        {
            int d=(m+3200)%3200;
            return d<15 || d>3185 || Mathf.Abs(d-800)<15 || Mathf.Abs(d-1500)<15 || Mathf.Abs(d-2300)<15;
        }

        public void Mark(RoadPoint p)
        {
            beacon.position=Pos(p,.065f);
            beacon.rotation=Facing(p);
        }

        void Batch(Transform parent)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(Transform child in parent)
            {
                var filter=child.GetComponent<MeshFilter>();
                if(!filter || child.name=="Workshop" || child.name=="Street foundation" || child.name=="Race barrier") continue;
                var mat=child.GetComponent<MeshRenderer>().sharedMaterial;
                if(!groups.TryGetValue(mat,out var list)) groups.Add(mat,list=new List<CombineInstance>());
                list.Add(new CombineInstance { mesh=filter.sharedMesh, transform=child.localToWorldMatrix });
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }
            foreach(var pair in groups)
            {
                var mesh=new Mesh { name="Quay street batch", indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray());
                batches.Add(mesh);
                var obj=new GameObject("Street batch",typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(parent,false);
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }

        public void Dispose()
        {
            foreach(var mesh in batches) Object.Destroy(mesh);
            Kit.Dispose();
        }
    }
}
