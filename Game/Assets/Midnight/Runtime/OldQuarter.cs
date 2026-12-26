using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Hong Kong tenements and Tokyo back lanes. A building is a few large
        // surfaces, and the shader draws its windows. Real geometry goes where the
        // driver sees a silhouette: arcades, balconies, signs, scaffolding, roofs.
        sealed partial class MarketBuilder
        {
            // These match the codes in CityMaterials.hlsl.
            const int Homes=32,Block=33,Flats=34,Curtain=35,Side=36,Tinted=37,Leaves=38,Paperwall=39,
                Lightbox40=40,Enamel41=41,Neon=42,Painted=43,Dots=44,Screen=48,Net=50,Awning=51,Lobby=45;
            const float Rise=CityPlot.Storey,Shop=CityPlot.Ground;
            static readonly int[] Plaster={0xCDBF9F,0xA3B5A4,0xC79E90,0x9CB0BF,0xD2C08A,0xA48C7C,0xBDB9B0,0xB7A7B8,0x8FA9A0};
            static readonly int[] Tubes={0xFF3A2C,0xFFB23A,0x3DF08C,0x43D9FF,0xFF5DAA,0xFFEBCB,0x5C86FF,0xFF7A2E};
            static readonly int[] Faces={0xE0261C,0x0F9558,0x1E5FC4,0xFFC72E,0xE8432A,0x8C2FB0,0xFFC72E,0x0C8FA0};
            static readonly int[] Inks={0xD8241B,0x155FB5,0x0E7F4B,0x2A2A30,0xB02A6E};
            Dice dice;
            public static readonly Dictionary<CityStyle,Vector3> Misfits=new Dictionary<CityStyle,Vector3>();

            void Elevation(Vector3 centre,Vector3 facing,float w,float h,int rgb,int finish,int bays,int floors,int id)
            {
                var side=Vector3.Cross(facing,Up)*(.5f*w);
                var up=Up*(.5f*h);
                shell.Quad(centre-side-up,centre-side+up,centre+side+up,centre+side-up);
                shell.Coat(rgb,finish,(id&31)+32*Mathf.Clamp(bays,1,31),Mathf.Clamp(floors,1,63));
            }

            // An upright volume with windows. Its front stands at z.
            void Volume(float x,float y,float z,float w,float h,float d,int rgb,int front,int bays,int floors,int id,
                int flank=Side,int roof=0x6B6A66)
            {
                float mid=z-d*.5f;
                Elevation(At(x,y+h*.5f,z),lot.Face,w,h,rgb,front,bays,floors,id);
                Elevation(At(x,y+h*.5f,z-d),-lot.Face,w,h,rgb,flank,bays,floors,id+5);
                int deep=Mathf.Max(1,Mathf.RoundToInt(d/3.4f));
                Elevation(At(x+w*.5f,y+h*.5f,mid),lot.Across,d,h,rgb,flank,deep,floors,id+9);
                Elevation(At(x-w*.5f,y+h*.5f,mid),-lot.Across,d,h,rgb,flank,deep,floors,id+17);
                Level(x,y+h,mid,w,d,roof,Cement,true);
            }

            void Level(float x,float y,float z,float w,float d,int rgb,int finish,bool up)
            {
                Vector3 a=At(x-w*.5f,y,z-d*.5f),b=At(x+w*.5f,y,z-d*.5f),c=At(x+w*.5f,y,z+d*.5f),e=At(x-w*.5f,y,z+d*.5f);
                bool turned=Vector3.Dot(Vector3.Cross(e-a,b-a),Up)>0;
                if(turned==up) shell.Quad(a,e,c,b); else shell.Quad(a,b,c,e);
                shell.Coat(rgb,finish);
            }

            // Characters on a plate. Both the plate and the letters use one finish.
            void Lettering(Vector3 c,Vector3 n,float w,float h,string text,int finish,int rgb,bool down)
            {
                var r=Vector3.Cross(n,Up);
                float total=CitySigns.Length(text);
                float size=down?Mathf.Min(w*.95f,h*.955f/text.Length):Mathf.Min(h*.88f,w*.93f/total);
                float along=down?(text.Length-1)*size*.5f:-total*size*.5f;
                const float em=100f/CitySigns.Cell;
                foreach(char ch in text)
                {
                    float step=down?1:CitySigns.Advance(ch);
                    int id=CitySigns.Slot(ch);
                    if(id>0)
                    {
                        float half=down?.54f:step*.5f;
                        var at=c+(down?Up*along:r*(along+step*size*.5f));
                        var a=r*(half*size);var b=Up*(.54f*size);
                        shell.Quad(at-a-b,at-a+b,at+a+b,at+a-b);
                        shell.Stamp(rgb,finish,id,half*em,.54f*em);
                    }
                    along+=down?-size:step*size;
                }
            }

            void Board(Vector3 c,Vector3 n,float w,float h,float t,string text,int finish,int rgb,bool down,bool both,int rim=0)
            {
                shell.Box(c,n,new Vector3(w,h,t));
                shell.Coat(rgb,finish);
                if(rim!=0)
                {
                    shell.Box(c,n,new Vector3(w+.13f,h+.13f,t*.45f));
                    shell.Coat(rim,Light);
                }
                for(int s=0;s<(both?2:1);s++)
                {
                    var f=s==0?n:-n;
                    Lettering(c+f*(t*.5f+.016f),f,w,h,text,finish,rgb,down);
                }
            }

            static int Ink4(int finish,int k)=>finish==Neon || finish==Dots?Tubes[k%Tubes.Length]:
                finish==Lightbox40?Inks[k%Inks.Length]:finish==Painted?Enamel[k%Enamel.Length]:Faces[k%Faces.Length];

            string Trade(int mood,int k)
            {
                var list=mood==3?CitySigns.China:mood==0?CitySigns.Harbour:mood==1?CitySigns.Lane:k%3==0?CitySigns.Latin:CitySigns.Lane;
                return list[k%list.Length];
            }

            // Pavement, and a plinth deep enough for the slope below.
            void Ground0()
            {
                bool corner=lot.Name[0]=='@';
                float kerb=corner?7:6,deep=lot.Front.y+30;
                // The ferry tunnel lies below the docks, so nothing there may go deep.
                if(DistrictLayout.Docks(lot.Name)) deep=.7f;
                Box(0x565C63,Ground,0,-.53f,(kerb-lot.Depth)*.5f,lot.Width,1.3f,lot.Depth+kerb);
                Box(0x4A4C50,Cement,0,-.6f-deep*.5f,-lot.Depth*.5f,lot.Width-.06f,deep,lot.Depth-.06f);
            }

            void Shops(float width,float height,int mood,float front=0)
            {
                int n=Mathf.Max(1,Mathf.RoundToInt(width/4.5f));
                float pitch=width/n;
                for(int j=0;j<n;j++)
                {
                    float x=(j-(n-1)*.5f)*pitch,w=pitch-.32f;
                    int k=seed*7+j*5;
                    bool shut=k%8==5,food=k%3!=1;
                    int fill=mood==2?(k%3==0?0xD8F2FF:Glass[k%5]):Glass[k%5];
                    float glass=height-1.5f;
                    if(shut) Pane(x,.1f+glass*.5f,front+.03f,w,glass,k%2==0?0x8F8C84:0x5D7F86,Shutter);
                    else
                    {
                        Pane(x,.1f+glass*.5f,front,w,glass,fill,food?Dining:Display,k%97);
                        Box(Enamel[k%5],Tile,x,.3f,front+.08f,w,.46f,.2f);
                        if(k%2==0) Pane(x-w*.28f,1.18f,front+.05f,1.05f,2.2f,0xFFD9A0,Room,k%61);
                    }
                    Box(j%2==0?0x8A8178:0x6E7478,Tile,x-pitch*.5f,height*.5f,front+.12f,.32f,height,.46f);
                    int finish=k%5==0?Neon:k%5==1?Painted:k%5==2?Lightbox40:Enamel41;
                    int rgb=Ink4(finish,k/3);
                    Board(At(x,height-.82f,front+.42f),lot.Face,w+.12f,1.02f,.3f,Trade(mood,k),finish,rgb,false,false);
                    if(!shut)
                    {
                        Box(0xFFF0D2,Light,x,height-1.46f,front+.36f,w*.82f,.05f,.07f);
                        if(j%2==0 || n<3) lamps.Glow(At(x,2.5f,front+1.8f),fill,mood==2?11:9,15);
                    }
                }
            }

            void Column(float x,float z,float y,float h,float t,int rgb,int finish=Tile)=>Box(rgb,finish,x,y+h*.5f,z,t,h,t);

            void Lamp6(float x,float y,float z,float r,int rgb)
            {
                var p=At(x,y,z);
                var up=Up*(r*1.15f);
                for(int i=0;i<6;i++)
                {
                    var a=Quaternion.AngleAxis(i*60,Up)*lot.Face*r;
                    var b=Quaternion.AngleAxis(i*60+60,Up)*lot.Face*r;
                    shell.Quad(p+a-up,p+a+up,p+b+up,p+b-up,true);
                }
                shell.Coat(rgb,Paper);
                Box(Ink,Alloy,x,y+r*1.2f,z,r,.07f,r,true);
                Box(Ink,Alloy,x,y-r*1.2f,z,r,.07f,r,true);
            }

            // A blade on brackets, read from both directions along the street.
            void Blade(float x,float z,float y,float w,float h,int mood,int k)
            {
                int finish=k%4==0?Lightbox40:k%4==1?Enamel41:Neon;
                int rgb=Ink4(finish,k/4);
                string word=Trade(mood,k/2+seed);
                bool down=h>w*1.4f;
                Board(At(x,y,z),lot.Across,w,h,.24f,word,finish,rgb,down,true,finish==Neon?rgb:0);
                for(int s=-1;s<=1;s+=2)
                    Box(Iron,Alloy,x,y+s*h*.36f,z-w*.5f-.15f,.07f,.07f,.5f);
                if(k%2==0) lamps.Glow(At(x,y,z+.4f),rgb,finish==Neon?5:7,15);
            }

            void RoofClutter(float y,float w,float d,bool huts)
            {
                float zc=-d*.45f;
                Box(0x9A968C,Cement,0,y+.45f,-.12f,w,.9f,.18f);
                Box(0x7D7A72,Cement,0,y+.93f,-.12f,w+.08f,.1f,.3f);
                if(huts)
                {
                    float hut=dice.Between(3,4.6f);
                    Volume(dice.Between(-.2f,.2f)*w,y,zc,hut,2.5f,3.8f,Plaster[(seed+3)%9],Block,2,1,seed+2,Side,0x55605F);
                }
                Box(0x7C8B94,Alloy,w*.27f,y+1.3f,zc-1.4f,1.7f,1.7f,1.7f);
                Box(Iron,Alloy,w*.27f,y+.35f,zc-1.4f,1.9f,.6f,1.9f);
                Rod(trim,At(-w*.3f,y,zc),At(-w*.3f,y+4.4f,zc),.07f,Iron);
                for(int i=0;i<3;i++) Rod(trim,At(-w*.3f-.8f+i*.1f,y+3.3f+i*.45f,zc),At(-w*.3f+.8f-i*.1f,y+3.3f+i*.45f,zc),.04f,Iron);
            }

            public void Raise(CityPlot plot)
            {
                lot=plot.Lot;seed=lot.Seed;
                dice=new Dice(seed*31+7);
                Ground0();
                int first=shell.Count,small=trim.Count;
                switch(plot.Style)
                {
                    case CityStyle.Tenement:TenementHouse(plot.Scaffold);break;
                    case CityStyle.Composite:CompositeBlock(plot.Scaffold);break;
                    case CityStyle.Pencil:PencilTower();break;
                    case CityStyle.Shophouse:ShopHouse();break;
                    case CityStyle.Townhouse:TownHouse();break;
                    case CityStyle.Flats:FlatBlock();break;
                    case CityStyle.Mart:NightMart();break;
                    case CityStyle.Parking:ParkingYard();break;
                    case CityStyle.TramStop:TramSiding();break;
                    case CityStyle.Garden:PocketGarden();break;
                    case CityStyle.Lane:SideLane();break;
                    case CityStyle.Tenants:TenantTower();break;
                    case CityStyle.Viaduct:ViaductShops();break;
                    case CityStyle.Screens:ScreenHall();break;
                    case CityStyle.TeaRooms:TeaRooms();break;
                    case CityStyle.Guild:GuildHall();break;
                    case CityStyle.Shoprow:Shoprow();break;
                    case CityStyle.Stalls:MarketStalls();break;
                    case CityStyle.MoonGarden:MoonGarden();break;
                    case CityStyle.Highrise:HighPodium();break;
                    case CityStyle.StoneWall:StoneWall();break;
                    case CityStyle.HillStairs:HillStairs();break;
                    case CityStyle.HarbourTerrace:HarbourTerrace();break;
                    case CityStyle.Godown:Godown();break;
                    case CityStyle.Depot:BoxDepot();break;
                    case CityStyle.LorryPark:LorryPark();break;
                    case CityStyle.Fuel:FuelStation();break;
                    case CityStyle.BoxYard:BoxYard();break;
                    default:OfficeTower();break;
                }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                var over=Vector3.Max(shell.Overhang(first,lot,CityPlot.Reach),trim.Overhang(small,lot,CityPlot.Reach));
                // Tree crowns may lean over the boundary. Nothing else does.
                bool leafy=plot.Style==CityStyle.Garden || plot.Style==CityStyle.MoonGarden || plot.Style==CityStyle.TramStop || plot.Style==CityStyle.Office ||
                    plot.Style>=CityStyle.Highrise;
                if(Mathf.Max(over.x,over.y,over.z)>(leafy?2.5f:.14f))
                {
                    var last=Misfits.TryGetValue(plot.Style,out var old)?old:Vector3.one*-100;
                    Misfits[plot.Style]=Vector3.Max(last,over);
                }
#endif
                if(plot.Style!=CityStyle.Lane && plot.Style!=CityStyle.TramStop && plot.Style!=CityStyle.Parking && plot.Style!=CityStyle.Stalls && plot.Style!=CityStyle.HillStairs &&
                    plot.Style<CityStyle.Godown) Kerbside(plot.Style);
            }

            // Upper floors stand over the pavement on a row of columns.
            void TenementHouse(bool works)
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,type=seed%4,wall=Plaster[seed%9];
                float h=n*Rise,front=type==1?1.35f:3.55f,top=Shop+h;
                Volume(0,0,-.02f,w,Shop,d-.04f,0x77726B,Side,3,1,seed);
                int mood=China(lot.Name)?3:0;
                Shops(w-.2f,Shop,mood);
                int posts=Mathf.Max(2,Mathf.RoundToInt(w/4.7f));
                int stone=seed%3==0?0xB8AC97:seed%3==1?0x8E9C97:0xA88A7C;
                for(int i=0;i<=posts;i++)
                {
                    float x=(i/(float)posts-.5f)*(w-.5f);
                    Column(x,3.3f,0,Shop-.3f,.48f,stone);
                    Box(0x4C5257,Cement,x,.4f,3.3f,.58f,.72f,.58f);
                }
                Box(stone,Cement,0,Shop-.22f,3.38f,w,.46f,.36f);
                Level(0,Shop+.01f,1.7f,w,3.8f,0xA9A294,Cement,false);
                // The arcade sign faces the road above the columns.
                if(seed%5!=2)
                {
                    int style=seed%3==0?Neon:seed%3==1?Enamel41:Lightbox40;
                    int ink=Ink4(style,seed/3);
                    Board(At(0,Shop-.05f,3.78f),lot.Face,Mathf.Min(w*.86f,8.6f),1.18f,.3f,Trade(mood,seed/2),style,ink,false,false,style==Neon?ink:0);
                    lamps.Glow(At(0,Shop-.4f,4.5f),style==Lightbox40?0xFFEBCB:ink,6.5f,14);
                }
                int bays=Mathf.Max(3,Mathf.RoundToInt(w/2.7f));
                Volume(0,Shop,front,w,h,d+front-.1f,wall,type==2?Block:Homes,bays,n,seed);
                if(type==1)
                {
                    for(int f=0;f<n;f++)
                    {
                        float y=Shop+f*Rise;
                        Box(0xB5AD9D,Cement,0,y+.05f,2.45f,w,.24f,2.24f);
                        if((f+seed/4)%3==2) Pane(0,y+.74f,3.52f,w-.1f,1.05f,Iron,Rail);
                        else Box(wall,Tile,0,y+.63f,3.48f,w,.94f,.13f);
                        Box(0x8D877B,Cement,0,y+1.14f,3.48f,w,.09f,.22f);
                    }
                    for(int i=0;i<=posts;i+=Mathf.Max(1,posts/2))
                        Column((i/(float)posts-.5f)*(w-.34f),3.42f,Shop,h,.3f,0xA89F8F,Cement);
                    Box(0xB5AD9D,Cement,0,top+.05f,2.45f,w,.24f,2.24f);
                }
                else if(type==3)
                {
                    for(int f=0;f<n;f++)
                        for(int i=0;i<bays;i++)
                        {
                            if((i+f*2+seed)%3!=0) continue;
                            float x=(i-(bays-1)*.5f)*w/bays,y=Shop+f*Rise,b=w/bays-.16f;
                            Box(0xAFA797,Cement,x,y+.44f,4,b,.14f,.92f);
                            Pane(x,y+.98f,4.44f,b,.94f,Iron,Rail);
                            Box(Iron,Alloy,x,y+1.46f,4.44f,b,.06f,.06f);
                        }
                }
                else
                {
                    // A shallow ledge on each floor throws a shadow line.
                    for(int f=1;f<=n;f+=type==0?1:2)
                        Box(0xA89F8F,Cement,0,Shop+f*Rise,3.6f,w,.16f,.34f);
                }
                if(seed%6==1)
                {
                    // A stepped gable with the year the block was finished.
                    Box(wall,Tile,0,top+1,front-.3f,w*.52f,1.9f,.34f);
                    Box(wall,Tile,0,top+2.2f,front-.3f,w*.28f,.9f,.34f);
                    Box(0xC9C0AE,Cement,0,top+2.68f,front-.26f,w*.33f,.14f,.5f);
                }
                RoofClutter(top,w,d,seed%3!=0);
                if(works) { Bamboo(front,Shop+.4f,h);return; }
                float edge=w*.5f-.5f;
                int spots=2+seed%2;
                for(int i=0;i<spots;i++)
                {
                    float room=h/spots,tall=Mathf.Min(room*.84f,dice.Between(2.2f,5.4f));
                    float x=(i+seed)%2==0?-edge:edge;
                    float reach=dice.Between(.72f,.98f);
                    Blade(x,3.62f+reach*.5f,Shop+.7f+room*(i+.5f)-.3f,reach,tall,mood,seed+i*3);
                }
            }

            void Bamboo(float z,float low,float h)
            {
                float w=lot.Width,near=z+.42f,far=z+.9f;
                Vector3 Q(float x,float y,float zz)=>At(x,y,zz);
                int count=Mathf.CeilToInt(w/1.9f);
                for(int i=0;i<=count;i++)
                {
                    float x=(i/(float)count-.5f)*(w-.4f);
                    Rod(shell,Q(x,.1f,far),Q(x+.05f,low+h+1.6f,far),.11f,0xB99354,Timber);
                    if(i%2==0) Rod(shell,Q(x,.1f,near),Q(x,low+h+1.2f,near),.10f,0xA17C42,Timber);
                }
                int rows=Mathf.CeilToInt((h+low-3)/2);
                for(int i=0;i<=rows;i++)
                    Rod(shell,Q(-w*.5f+.03f,3+i*2,far-.07f),Q(w*.5f-.03f,3+i*2+.06f,far-.07f),.10f,0xC29C5A,Timber);
                for(int i=0;i<3;i++)
                {
                    float y=low+i*h/3;
                    Rod(shell,Q(-w*.45f,y,far+.05f),Q(w*.45f,y+h/3,far+.05f),.10f,0xC8A566,Timber);
                }
                int cloth=seed%2==0?0x4C8F6A:0x4E7DA8;
                for(int i=0;i<4;i++)
                {
                    if(i==(seed/3)%4) continue;
                    float a=w*(i*.25f-.5f)+.05f;
                    Pane(a+w*.125f-.05f,low+h*.5f+.3f,near+.12f,w*.25f-.1f,h-.3f,cloth,Net);
                }
                for(int i=0;i<3;i++)
                {
                    Box(0xFFE6BE,Light,(i-1)*w*.32f,low+1.6f,far,.16f,.24f,.16f);
                }
                lamps.Glow(At(0,low+1.4f,far+.6f),0xFFE0B0,8,15);
            }

            // Ten or more floors behind one broad front, with home-made additions.
            void CompositeBlock(bool works)
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,wall=Plaster[(seed+2)%9];
                float h=n*Rise,top=Shop+h;
                Volume(0,0,-.02f,w,Shop,d-.04f,0x77726B,Side,4,1,seed);
                int mood=China(lot.Name)?3:0;
                Shops(w-.2f,Shop,mood);
                int posts=Mathf.RoundToInt(w/5);
                for(int i=0;i<=posts;i++) Column((i/(float)posts-.5f)*(w-.6f),2.7f,0,Shop,.56f,0x8D9493);
                Level(0,Shop+.01f,1.6f,w,3.2f,0xA9A294,Cement,false);
                Box(0x8E8A82,Cement,0,Shop+.1f,3.1f,w,.5f,.5f);
                Volume(0,Shop,2.9f,w,h,d+2.7f,wall,Block,Mathf.RoundToInt(w/2.6f),n,seed);
                // Alternate stacks project like bay windows.
                int stacks=w>17?3:2;
                float unit=w/(stacks*2+1);
                for(int i=0;i<stacks;i++)
                {
                    float x=(i*2+1.5f)*unit-w*.5f;
                    Volume(x,Shop+Rise,4,unit*1.04f,h-Rise*1.4f,1.2f,wall,Block,2,n-1,seed+i*7+1,Side);
                }
                RoofClutter(top,w,d,true);
                Volume(-w*.26f,top,-2,w*.3f,Rise,5,Plaster[(seed+5)%9],Block,2,1,seed+3);
                if(works) Bamboo(4.05f-.35f,Shop+.4f,h*.62f);
                else if(seed%3==0)
                {
                    // Roof sign on a steel frame, lit to be read across the harbour.
                    int rgb=Tubes[seed%8];
                    float y=top+3.7f;
                    Board(At(0,y,1.8f),lot.Face,w*.82f,3.1f,.4f,Trade(mood,seed/3),Neon,rgb,false,true,rgb);
                    for(int s=-2;s<=2;s++) Rod(shell,At(s*w*.18f,top,1.4f),At(s*w*.18f,y+1.4f,1.5f),.14f,Iron);
                    lamps.Glow(At(0,y,4),rgb,16,26);
                }
                for(int i=0;i<4 && !works;i++)
                {
                    float x=(i%2==0?-1:1)*(w*.5f-.42f-(i/2)*unit*.02f);
                    Blade(x,3.4f+.42f,Shop+1.4f+i*h*.17f+1.4f,.86f,dice.Between(2.4f,4.4f),mood,seed+i*5);
                }
            }

            // One flat per floor, twenty floors up.
            void PencilTower()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,wall=Plaster[(seed+4)%9];
                float h=n*Rise,tw=w*.84f,td=d*.8f;
                Volume(0,0,-.02f,w,Shop,d-.04f,0x77726B,Side,3,1,seed);
                Shops(w-.2f,Shop,seed%2);
                Volume(0,Shop,2.6f,w,Rise*3,d+2.5f,Plaster[seed%9],Homes,Mathf.RoundToInt(w/2.8f),3,seed+1);
                Level(0,Shop+.01f,1.3f,w,2.6f,0xA9A294,Cement,false);
                for(int i=-1;i<=1;i+=2) Column(i*(w*.5f-.35f),2.3f,0,Shop,.6f,0x9A9A94);
                float y=Shop+Rise*3;
                Box(0x6E6A60,Cement,0,y+.5f,2.5f,w,1,.2f);
                for(int i=-2;i<=2;i++) Blob(At(i*w*.19f,y+1.1f,1.9f),.95f,.8f,0);
                Volume(0,y,0,tw,h,td,wall,Homes,4,n,seed);
                // Two shafts of bay windows and the blank wall between them.
                for(int s=-1;s<=1;s+=2)
                    Volume(s*tw*.3f,y+Rise,.75f,tw*.27f,h-Rise*2,.8f,wall,Homes,2,n-2,seed+s+6,Side);
                Box(0x8A857A,Cement,0,y+h*.5f,.12f,tw*.16f,h,.3f);
                Volume(0,y+h,-1.6f,tw*.62f,4.6f,td*.55f,wall,Side,2,1,seed+2);
                Box(0xFFE2B4,Light,0,y+h+4.75f,-1.4f,tw*.64f,.12f,.1f);
                Box(0xFF2B24,Light,tw*.2f,y+h+5.6f,-3,.4f,.4f,.4f);
                Blade(w*.5f-.42f,2.7f+.45f,Shop+4,.9f,5.6f,seed%2,seed+1);
                Blade(-w*.5f+.42f,2.7f+.45f,Shop+3,.9f,3.2f,seed%2,seed+6);
            }

            void Slope(float x,float y,float z,float half,float run,float rise,int rgb,int finish,int id=0)
            {
                Vector3 a=At(x-half,y,z+run),b=At(x-half,y+rise,z),c=At(x+half,y+rise,z),e=At(x+half,y,z+run);
                shell.Quad(a,b,c,e,true);
                shell.Coat(rgb,finish,id);
            }

            void Canopy(float x,float w,float y,float z,float run,int rgb,int stripes)
            {
                Slope(x,y-.36f,z,w*.5f,run,.36f,rgb,Awning,stripes);
                Pane(x,y-.48f,z+run,w,.26f,rgb,Awning,stripes);
            }

            void ShopHouse()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,wall=Plaster[(seed+1)%9];
                bool lanes="LMG".IndexOf(lot.Name[0])>=0 || lot.Name=="@M";
                int mood=China(lot.Name)?3:lanes?1:0;
                float h=n*Rise,front=1.1f,top=Shop-.4f+h;
                Volume(0,0,-.02f,w,Shop-.4f,d-.04f,0x77726B,Side,2,1,seed);
                Shops(w-.2f,Shop-.4f,mood);
                Volume(0,Shop-.4f,front,w,h,d+front-.1f,wall,Homes,Mathf.Max(2,Mathf.RoundToInt(w/2.4f)),n,seed);
                Level(0,Shop-.39f,.55f,w,1.1f,0xA9A294,Cement,false);
                Canopy(0,w-.3f,Shop-.35f,front,2.1f,seed%3==0?0x2E7A5E:seed%3==1?0xB8402E:0x35588C,Mathf.RoundToInt(w*1.1f));
                for(int f=1;f<=n;f++)
                {
                    float y=Shop-.4f+(f-1)*Rise;
                    if(f==1) { Board(At(0,y+.62f,front+.2f),lot.Face,w*.9f,1.02f,.22f,Trade(mood,seed+2),Painted,Enamel[seed%5],false,false);continue; }
                    Box(0x8A6B4C,Timber,0,y+.14f,front+.45f,w-.2f,.12f,.86f);
                    Pane(0,y+.68f,front+.86f,w-.24f,.98f,0x5A3A28,Rail);
                }
                float roof=d*.5f+.9f;
                Slope(0,top-.2f,front+.55f-roof,w*.5f,roof,2.3f,0x4C5B60,RoofTile);
                Slope(0,top-.2f,front+.55f-roof,w*.5f,-roof+.6f,2.3f,0x4C5B60,RoofTile);
                Box(0x55565A,Cement,0,top+2.16f,front+.55f-roof,w,.26f,.5f);
                for(int s=-1;s<=1;s+=2)
                {
                    var p=At(s*(w*.5f-.03f),top-.2f,front+.5f);
                    var q=At(s*(w*.5f-.03f),top+2.1f,front+.55f-roof);
                    var r=At(s*(w*.5f-.03f),top-.2f,front+1.1f-2*roof);
                    shell.Quad(p,q,q,r,true);
                    shell.Coat(wall,Cement);
                }
                Blade((seed%2==0?-1:1)*(w*.5f-.3f),front+.62f,Shop+1.7f,.9f,2.6f,mood,seed+1);
                for(int i=0;i<3;i++) Lamp6((i-1)*w*.3f,Shop-2.05f,front+2.25f,.24f,i==1?0xFF5A2C:0xFFB057);
            }

            // Timber fronts, paper windows and tiled eaves.
            void TownHouse()
            {
                float w=lot.Width,d=lot.Depth;
                const float low=3.15f,up=2.75f;
                int dark=seed%3==0?0x5B3B2A:seed%3==1?0x46352C:0x6B4A33;
                bool eats=seed%3!=1;
                Volume(0,0,.2f,w,low+up,d-.3f,0x8F8574,Side,2,2,seed,Side,0x44484A);
                Box(dark,Timber,0,(low+up)*.5f,.22f,w,low+up,.1f);
                Pane(-w*.18f,1.45f,.3f,w*.5f,2.35f,0xFFC27A,eats?Dining:Paperwall,eats?seed%97:32*6+seed%32);
                Pane(w*.29f,1.3f,.3f,w*.26f,2.15f,0xFFCE8E,Room,seed%61);
                for(int i=0;i<7;i++) Box(dark,Timber,-w*.43f+i*w*.083f,1.45f,.36f,.06f,2.4f,.08f,true);
                Elevation(At(0,low+1.36f,.31f),lot.Face,w*.8f,1.5f,0xFFCB8A,Paperwall,Mathf.RoundToInt(w*1.1f),3,seed);
                Box(dark,Timber,0,low+.42f,.62f,w*.88f,.1f,.74f);
                Pane(0,low+.86f,.98f,w*.88f,.84f,0x54382A,Rail);
                Slope(0,low-.32f,.28f,w*.5f,1.55f,.62f,0x4A5659,RoofTile);
                Box(0x33393B,Alloy,0,low-.36f,1.82f,w,.1f,.12f);
                float roof=d*.48f+1.2f,top=low+up-.1f;
                Slope(0,top-.25f,1.35f-roof,w*.5f,roof,2.1f,0x4A5659,RoofTile);
                Slope(0,top-.25f,1.35f-roof,w*.5f,-roof+1.2f,2.1f,0x4A5659,RoofTile);
                Box(0x3B4346,RoofTile,0,top+1.92f,1.35f-roof,w,.3f,.42f);
                for(int s=-1;s<=1;s+=2)
                {
                    var p=At(s*(w*.5f-.02f),top-.25f,.2f);
                    var q=At(s*(w*.5f-.02f),top+1.86f,1.35f-roof);
                    var r=At(s*(w*.5f-.02f),top-.25f,2.5f-2*roof);
                    shell.Quad(p,q,q,r,true);
                    shell.Coat(0xB7AC98,Cement);
                }
                if(eats)
                {
                    // Split curtain and red lanterns by the door.
                    int cloth=seed%2==0?0x26406E:0x9C2B22;
                    for(int i=0;i<4;i++) Box(cloth,Timber,w*.29f+(i-1.5f)*w*.066f,2.2f,.62f,w*.062f,.66f,.03f);
                    Lettering(At(w*.29f,2.24f,.65f),lot.Face,w*.26f,.62f,Trade(1,seed).Substring(0,1),Painted,cloth,false);
                    Lamp6(w*.29f-w*.17f,1.95f,.95f,.27f,0xFF4A26);
                    Lamp6(w*.29f+w*.17f,1.95f,.95f,.27f,0xFF4A26);
                    Board(At(-w*.18f,low+.02f,1.72f),lot.Face,w*.5f,.62f,.1f,Trade(1,seed),Lightbox40,Inks[seed%5],false,false);
                }
                else Blade(w*.5f-.3f,1.1f,low+.9f,.62f,1.5f,1,seed);
                lamps.Glow(At(0,2.1f,1.9f),eats?0xFFA860:0xFFC890,7,13);
                if(seed%2==0) Vending(-w*.5f+.8f,2.1f,seed);
                else for(int i=0;i<3;i++) Blob(At(-w*.42f+i*.62f,.55f,1.15f),.34f,.42f,0);
            }

            // Concrete flats with a balcony along every floor and an open stair.
            void FlatBlock()
            {
                float w=lot.Width,d=lot.Depth;
                int n=lot.Floors,wall=Plaster[(seed+6)%9],bays=Mathf.RoundToInt(w/3.4f);
                const float low=3.5f;
                bool shops=seed%5<3;
                float h=n*Rise,stair=2.3f,main=w-stair,x0=-stair*.5f;
                float edge=(seed%2==0?1:-1)*(w*.5f-stair*.5f);
                if(edge<0) x0=-x0;
                Volume(0,0,0,w,low,d-.1f,0x8B8780,Side,3,1,seed);
                if(shops) Shops(w-.2f,low,1,.04f);
                else
                {
                    Pane(x0-main*.2f,1.3f,.05f,main*.42f,2.3f,0x8D8F8C,Shutter);
                    Pane(x0+main*.28f,1.25f,.05f,main*.3f,2.2f,0xFFDCA8,Room,seed%61);
                    Box(0xB9B4A8,Cement,x0,low-.3f,.8f,main,.18f,1.6f);
                    lamps.Glow(At(x0,2.7f,1.8f),0xFFE2B4,6,12);
                    Vending(x0-main*.45f,1.1f,seed+1);
                    Vending(x0-main*.45f+1.3f,1.1f,seed+2);
                }
                Volume(0,low,0,w,h,d-.1f,wall,Flats,Mathf.RoundToInt(w/3.2f),n,seed);
                for(int f=0;f<n;f++)
                {
                    float y=low+f*Rise;
                    Box(0xB1ACA1,Cement,x0,y+.02f,.72f,main,.2f,1.44f);
                    if(seed%3==0) Pane(x0,y+.66f,1.42f,main,1.06f,0x59636A,Rail);
                    else Box(seed%3==1?wall:0xC9C4B8,Tile,x0,y+.62f,1.4f,main,1.02f,.1f);
                    Box(0x5B6266,Alloy,x0,y+1.17f,1.4f,main,.06f,.13f);
                    // Landing lamps in the stair tower stay on all night.
                    Box(0xFFF3DC,Light,edge,y+2.55f,1.06f,.72f,.10f,.10f);
                    Box(0xA9A59A,Cement,edge,y+.45f,1.02f,stair,1.1f,.12f);
                }
                for(int b=1;b<bays;b++)
                    Box(0xB9B4A8,Cement,x0+(b/(float)bays-.5f)*main,low+h*.5f,.7f,.1f,h,1.36f);
                for(int s=-1;s<=1;s+=2) Box(wall,Tile,edge+s*(stair*.5f-.08f),low+h*.5f,.55f,.16f,h,1.1f);
                lamps.Glow(At(edge,low+h*.4f,2),0xFFEBD0,5,14);
                float top=low+h;
                Box(0x9A968C,Cement,0,top+.3f,-.05f,w,.6f,.16f);
                Volume(edge,top,-1,stair,2.5f,3.4f,wall,Side,1,1,seed+4);
                Box(0x88949A,Alloy,-edge*.4f,top+1.1f,-4,2,1.6f,2);
                if(shops) Blade(edge>0?-w*.5f+.3f:w*.5f-.3f,1.95f,low+1.9f,.86f,3,1,seed+2);
            }

            // A bright all-night shop. The name and stripes are invented for this city.
            void NightMart()
            {
                float w=lot.Width,d=lot.Depth;
                Volume(0,0,-2,w,4.3f,d-2.1f,0xD6D8D4,Side,3,1,seed,Side,0x8A8D8C);
                for(int i=0;i<5;i++) Pane((i-2)*w*.188f,1.62f,-1.96f,w*.183f,2.95f,0xF2F7FF,Display,seed%50+i);
                Box(0xF6FBFF,Light,0,3.18f,-1.7f,w*.95f,.08f,.12f);
                Box(0xF4F6F2,Lightbox40,0,3.86f,-1.62f,w,1.05f,.5f);
                int[] stripe={0x0FA08C,0xFF8A2C,0x0FA08C};
                for(int i=0;i<3;i++) Pane(0,3.5f+i*.14f,-1.35f,w,.10f,stripe[i],Light);
                Lettering(At(-w*.22f,4.06f,-1.34f),lot.Face,w*.4f,.72f,"YORUMI",Lightbox40,0x0B7F70,false);
                Lettering(At(w*.31f,4.06f,-1.34f),lot.Face,w*.2f,.72f,"24H",Lightbox40,0xE0601A,false);
                Box(0x8D9493,Alloy,0,4.47f,-.9f,w,.14f,1.6f);
                for(int i=-1;i<=1;i++) lamps.Glow(At(i*w*.3f,3,1),0xEAF3FF,17,22);
                // Totem by the kerb.
                float x=w*.5f-1.1f;
                Box(0x737C80,Alloy,x,2.6f,3.6f,.22f,5.2f,.22f);
                Board(At(x,6,3.6f),lot.Across,1.5f,1.5f,.3f,"24H",Enamel41,0x0FA08C,false,true,0xFF8A2C);
                Vehicle(-w*.24f,.9f,0,0xBFC6CA,false);
                if(seed%2==0) Vehicle(w*.12f,.9f,0,0x2F4F86,false);
                Vending(-w*.5f+1.1f,-1.1f,seed);
                Vending(-w*.5f+2.4f,-1.1f,seed+1);
                Bicycle(w*.33f,-.4f,.12f,0x2F8FB0);
            }

            void ParkingYard()
            {
                float w=lot.Width,d=lot.Depth;
                Level(0,.14f,-d*.5f+1.8f,w,d+3.4f,0x3E4246,Cement,true);
                Box(0x8C857A,Cement,0,1.4f,-d+.2f,w,2.8f,.26f);
                Pane(0,1.7f,-d+.36f,w*.8f,1.9f,Lightbox[seed%5],Poster,seed);
                for(int s=-1;s<=1;s+=2) Box(0x9AA0A2,Cement,s*(w*.5f-.1f),.65f,-d*.5f,.2f,1.1f,d-.5f);
                int bays=Mathf.FloorToInt((w-2.6f)/2.7f);
                int[] paints={0xD9DCD8,0x26303C,0x8E1F1D,0x5D7F8F,0xB6A98D};
                for(int i=0;i<=bays;i++)
                {
                    float x=-w*.5f+1.1f+i*2.7f;
                    Box(0xD9D7CC,Tile,x,.16f,-d*.5f+.6f,.1f,.02f,5);
                    if(i==bays) continue;
                    Box(0xC9C4B6,Cement,x+1.35f,.22f,-d*.5f-1.6f,1.7f,.18f,.2f);
                    if((seed+i*3)%4!=1) Vehicle(x+1.35f,-d*.5f+.5f,(seed+i)%5==0?1:0,paints[(seed+i)%5],false);
                }
                float px=w*.5f-1;
                Box(0xE9E4D0,Alloy,px,.95f,1.6f,.62f,1.6f,.5f);
                Pane(px,1.3f,1.87f,.46f,.5f,0x8FF0FF,Menu,seed);
                Box(0x737C80,Alloy,px,2.6f,2.6f,.2f,5,.2f);
                Board(At(px,5.6f,2.6f),lot.Across,1.7f,1.7f,.3f,"P",Enamel41,0xFFC72E,false,true);
                Board(At(px,3.9f,2.6f),lot.Across,1.7f,1.1f,.26f,"24H",Lightbox40,0xD8241B,false,true);
                Box(0x4A545B,Alloy,-w*.3f,2.8f,-d+1,.16f,5.4f,.16f);
                Box(0xF2F6FF,Light,-w*.3f,5.4f,-d+1.5f,1.1f,.09f,.4f);
                lamps.Glow(At(-w*.3f,5.1f,-d+2.6f),0xE6F0FF,24,24);
                lamps.Glow(At(px,4.6f,3.4f),0xFFC040,7,14);
                Vending(-w*.5f+.9f,1.4f,seed);
                Vending(-w*.5f+2.2f,1.4f,seed+2);
            }

            // A double-deck tram waits on a siding behind the rail.
            void TramSiding()
            {
                float w=lot.Width,d=lot.Depth;
                Level(0,.14f,-d*.5f+2,w,d+4,0x50555A,Ground,true);
                for(int s=-1;s<=1;s+=2)
                {
                    Box(0x9DA3A6,Alloy,0,.17f,-1.9f+s*.6f,w-.4f,.05f,.09f);
                    Box(0x2A2D30,Alloy,0,.15f,-1.9f+s*.52f,w-.4f,.03f,.07f);
                }
                var home=lot;
                lot=new MarketLot(home.Point(-3.2f,.1f,-1.9f),home.Across,0,0,0,seed,"",0);
                TramCar(0x1D7A62);
                lot=home;
                // Shelter with a lit timetable.
                Box(0x35565A,Alloy,2,3.5f,1.9f,13,.18f,2.5f);
                Box(0xFFF1D6,Light,2,3.37f,1.9f,11.6f,.05f,.14f);
                for(int i=0;i<4;i++) Box(0x35565A,Alloy,-3.6f+i*3.7f,1.8f,1,.14f,3.4f,.14f);
                Pane(3,1.5f,.98f,6.6f,1.8f,0x9FC7C4,Tinted);
                Pane(-1.4f,1.5f,1.02f,1.5f,2,0xFFE3AE,Menu,seed);
                Box(0x8A5A36,Timber,3,.62f,1.6f,5.4f,.1f,.5f);
                Board(At(2,4,3.05f),lot.Face,6.6f,.86f,.2f,"電車",Enamel41,0x0F9558,false,false);
                Board(At(9.4f,4.6f,3),lot.Across,1.4f,1.4f,.24f,"TRAM",Lightbox40,0x0E7F4B,false,true);
                Box(0x4A545B,Alloy,9.4f,2.2f,3,.14f,4.4f,.14f);
                lamps.Glow(At(-1,3.1f,2.6f),0xFFEFD6,14,18);
                lamps.Glow(At(6,3.1f,2.6f),0xFFEFD6,14,18);
                Box(0x8C857A,Cement,0,2.4f,-d+.2f,w,4.8f,.3f);
                for(int i=0;i<4;i++) Pane((i-1.5f)*w*.23f,2.5f,-d+.38f,w*.2f,2.9f,Lightbox[(seed+i)%5],Poster,seed+i*3);
                for(int i=0;i<3;i++) Blob(At((i-1)*w*.36f,6.2f,-d+1.2f),2.1f,1.5f,0);
            }

            // Local z runs along the tram.
            void TramCar(int paint)
            {
                Box(0x23282B,Alloy,0,.42f,0,1.9f,.5f,7.4f);
                Box(paint,Alloy,0,1.12f,0,2.06f,.98f,9.4f);
                Box(0xE7DDC0,Alloy,0,2.62f,0,2.08f,.26f,9.4f);
                Box(paint,Alloy,0,3.08f,0,2.08f,.72f,9.4f);
                Box(0xE7DDC0,Alloy,0,4.52f,0,2.06f,.24f,9.4f);
                Box(0x3A4144,Alloy,0,4.72f,0,1.7f,.18f,8.6f);
                for(int s=-1;s<=1;s+=2)
                {
                    var side=lot.Across*s;
                    Panel(shell,At(s*.98f,2.05f,0),side,9.2f,.9f,0xFFDDA6,Display,3);
                    Panel(shell,At(s*.98f,3.92f,0),side,9.2f,.96f,0xFFDDA6,Room,3);
                    Panel(shell,At(0,2.05f,s*4.62f),lot.Face*s,1.8f,.9f,0xFFDDA6,Room,5);
                    Panel(shell,At(0,3.92f,s*4.62f),lot.Face*s,1.8f,.96f,0xFFDDA6,Room,7);
                    Box(0xFFF0CC,Light,.62f*s,1.05f,4.72f,.26f,.2f,.06f);
                    Lettering(At(s*1.05f,3.08f,0)+side*.012f,side,6,.62f,"TIN STREET",Painted,paint,false);
                    for(int i=0;i<8;i++) Box(0xE7DDC0,Alloy,s*1,3.92f,(i-3.5f)*1.32f,.1f,1,.1f);
                    for(int i=0;i<8;i++) Box(0xE7DDC0,Alloy,s*1,2.05f,(i-3.5f)*1.32f,.1f,.94f,.1f);
                }
                Board(At(0,3.08f,4.73f),lot.Face,1.5f,.42f,.08f,"夜市",Dots,0xFFB23A,false,false);
                Rod(shell,At(0,4.8f,-.6f),At(0,5.9f,.7f),.06f,Iron);
            }

            void Blob(Vector3 c,float r,float tall,int turn)=>Bush(c,r,tall,turn+seed,0x4E7D3E);

            // A street tree. Neighbours differ in kind, height and shape.
            public void Tree(Vector3 root,float size,int k)
            {
                var dice=new Dice(k*53+9);
                float roll=dice.Next();
                size*=dice.Between(.82f,1.14f);
                if(roll<.50f) Grow(root,Avenue,size,k);
                else if(roll<.80f) Grow(root,Evergreen,size,k);
                else Grow(root,Young,size*1.06f,k);
            }

            void PocketGarden()
            {
                float w=lot.Width,d=lot.Depth;
                Box(0x837A6A,Cement,0,.36f,-d*.55f,w-.5f,.72f,d*.8f);
                Level(0,.74f,-d*.55f,w-1,d*.8f-.5f,0x4E7D3E,Leaves,true);
                float tx=(seed%2==0?-1:1)*w*.2f;
                // A banyan with roots over its stone wall.
                Grow(At(tx,.6f,-d*.5f),Fig,dice.Between(.86f,1.02f),seed);
                for(int i=0;i<5;i++) Rod(trim,At(tx-1.6f+i*.8f,4.9f,-d*.5f+1.2f),At(tx-1.5f+i*.8f,2.2f,-d*.5f+1.2f),.05f,0x5B4A3A,Timber);
                float sx=-tx*1.2f;
                if(seed%3==0)
                {
                    // A small red gate and two stone lanterns.
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(0xC23A28,Timber,sx+s*1.3f,1.9f,-2.4f,.24f,3.6f,.24f);
                        Box(0x9A958A,Cement,sx+s*2.1f,.9f,-1.2f,.34f,1.5f,.34f);
                        Box(0xFFB967,Paper,sx+s*2.1f,1.75f,-1.2f,.4f,.36f,.4f);
                        Box(0x8A857A,Cement,sx+s*2.1f,2.02f,-1.2f,.7f,.18f,.7f);
                    }
                    Box(0xC23A28,Timber,sx,3.2f,-2.4f,3,.2f,.2f);
                    Box(0x8E2A1E,Timber,sx,3.72f,-2.4f,3.7f,.26f,.34f);
                }
                else
                {
                    Box(0x8A5A36,Timber,sx,.62f,-.6f,2.6f,.12f,.6f);
                    Box(0x8A5A36,Timber,sx,1.05f,-.85f,2.6f,.4f,.08f);
                    Box(0x39424A,Alloy,sx+2,1.9f,-.8f,.12f,3.6f,.12f);
                    Box(0xFFE8C2,Light,sx+2,3.8f,-.8f,.42f,.42f,.42f);
                }
                lamps.Glow(At(sx,2.8f,-.2f),0xFFCE94,13,18);
                Vending(sx,2,seed+1);
                for(int i=0;i<4;i++) Blob(At((i-1.5f)*w*.22f,1,-.9f-d*.12f),.75f,.6f,0);
            }

            // A gap between two blocks, full of small signs and lanterns.
            void SideLane()
            {
                float w=lot.Width,d=lot.Depth;
                bool lanes="LM".IndexOf(lot.Name[0])>=0;
                int mood=China(lot.Name)?3:lanes || lot.Name[0]=='E' || lot.Name[0]=='F'?1:0;
                Box(0x80776C,Cement,0,4,-d+.3f,w,8,.6f);
                Pane(0,1.7f,-d+.62f,w*.7f,2.9f,0xFFC27A,Dining,seed%97);
                Board(At(0,3.7f,-d+.75f),lot.Face,w*.86f,.9f,.2f,Trade(mood,seed),Neon,Tubes[seed%8],false,false,Tubes[seed%8]);
                for(int i=0;i<4;i++)
                {
                    float z=-1.4f-i*2.9f,s=i%2==0?-1:1;
                    int k=seed+i*3,finish=k%3==0?Neon:k%3==1?Lightbox40:Enamel41;
                    int rgb=Ink4(finish,k/2);
                    // Boards hang from alternate walls and face the street.
                    Board(At(s*(w*.5f-.62f),3.3f+(k%3)*.8f,z),lot.Face,1.05f,1.9f+(k%2)*.7f,.2f,Trade(mood,k),finish,rgb,true,true,finish==Neon?rgb:0);
                    Box(0xB2AEA2,Alloy,-s*(w*.5f-.32f),4.4f+(k%2)*1.4f,z-.8f,.6f,.62f,.9f);
                    Panel(shell,At(s*(w*.5f-.03f),1.5f,z-.7f),-lot.Across*s,1.9f,2.5f,0xFFC98A,k%2==0?Dining:Shutter,k%97);
                    lamps.Glow(At(s*.3f,3.2f,z+.4f),finish==Lightbox40?0xFFE0B8:rgb,6,11);
                }
                for(int i=0;i<4;i++) Lamp6((i%2==0?-.6f:.6f),4.6f+.2f*(i%2),-.8f-i*2.2f,.26f,i%3==0?0xFFB057:0xFF5128);
                Rod(shell,At(-w*.45f,5.2f,-.6f),At(w*.45f,5.1f,-8),.03f,Ink);
                for(int i=0;i<3;i++) Box(0x9A6E42,Timber,w*.5f-.5f,.38f+i*.44f,.5f-i*.1f,.62f,.42f,.5f,true);
                Box(0x3E6B57,Alloy,-w*.5f+.5f,.75f,.3f,.7f,1.2f,.8f);
            }

            // Low shops and bars below an elevated road.
            void ViaductShops()
            {
                float w=lot.Width,d=lot.Depth;
                const float h=4.7f;
                int brick=seed%2==0?0x7D4A38:0x6B5A50;
                Volume(0,0,-.02f,w,h,d-.04f,brick,Side,3,1,seed);
                Shops(w-.2f,h-.3f,1);
                for(int s=-1;s<=1;s+=2) Column(s*(w*.5f-.32f),.35f,0,h,.62f,brick);
                Box(brick,Tile,0,h+.18f,.2f,w,.42f,1);
                Canopy(0,w-1.4f,h-1.63f,.5f,1.9f,seed%3==0?0xB8402E:seed%3==1?0x2F5C8C:0x3C7A5E,Mathf.RoundToInt(w));
                for(int i=0;i<4;i++) Lamp6((i-1.5f)*w*.22f,2.18f,2.3f,.23f,i%2==0?0xFF5A2C:0xFFB057);
                int k=seed%8;
                Board(At(0,h+1.15f,.3f),lot.Face,w*.58f,1.35f,.26f,Trade(1,seed*3+1),Neon,Tubes[k],false,false,Tubes[k]);
                lamps.Glow(At(0,2.6f,2.6f),0xFFB070,11,17);
                if(seed%3==0) Vending(w*.5f-1.1f,1.5f,seed);
                if(seed%3==1) Bicycle(-w*.28f,3,.12f,Enamel[seed%5]);
            }

            // Vehicles face along the street, or out of a parking bay.
            // The lower body of a parked car, drawn as slices from nose to tail.
            static readonly float[,] Slices={{2.20f,.66f,.40f,.56f,.62f},{2.04f,.80f,.26f,.64f,.74f},{1.24f,.87f,.23f,.75f,.89f},{-.10f,.89f,.23f,.78f,.92f},
                {-1.44f,.88f,.24f,.79f,.93f},{-2.02f,.81f,.29f,.76f,.91f},{-2.20f,.70f,.44f,.68f,.84f}};
            void CarBody(int paint)
            {
                // Width, height and distance of point k on the right half of slice i.
                Vector3 P(int i,int k,int side)
                {
                    float w=Slices[i,1],y=k==0?Slices[i,2]:k==1?Mathf.Lerp(Slices[i,2],Slices[i,3],.55f):k==2?Slices[i,3]:Slices[i,4];
                    return At(side*w*(k==0?.93f:k==1?1:k==2?.97f:.82f),y,Slices[i,0]);
                }
                var middle=At(0,.55f,0);
                void Skin(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
                {
                    // The outside of the car faces away from its middle.
                    var out0=(a+b+c+d)*.25f-middle;
                    if(Vector3.Dot(Vector3.Cross(b-a,c-a),out0)<0) shell.Quad(a,d,c,b); else shell.Quad(a,b,c,d);
                    shell.Coat(paint,Alloy);
                }
                int last=Slices.GetLength(0)-1;
                for(int i=0;i<last;i++)
                {
                    for(int side=-1;side<=1;side+=2)
                        for(int k=0;k<3;k++) Skin(P(i,k,side),P(i,k+1,side),P(i+1,k+1,side),P(i+1,k,side));
                    Skin(P(i,3,-1),P(i,3,1),P(i+1,3,1),P(i+1,3,-1));
                }
                foreach(int i in new[]{0,last})
                    for(int k=0;k<3;k++) Skin(P(i,k,-1),P(i,k+1,-1),P(i,k+1,1),P(i,k,1));
            }

            void Vehicle(float x,float z,int type,int paint,bool street,float ground=.14f)
            {
                var home=lot;
                int spin=(seed+(int)(x*3))%2==0?1:-1;
                lot=new MarketLot(home.Point(x,ground,z),street?home.Across*spin:home.Face,0,0,0,seed,"",0);
                void Wheels(float half,float axle)
                {
                    for(int s=-1;s<=1;s+=2)
                        for(int t=-1;t<=1;t+=2)
                        {
                            // A round tyre in a dark arch, with a lighter wheel in it.
                            const int cuts=8;
                            Vector3 Rim(int i,float r,float x0)=>At(s*x0,.32f+r*Mathf.Sin((i+.5f)*2*Mathf.PI/cuts),t*axle+r*Mathf.Cos((i+.5f)*2*Mathf.PI/cuts));
                            var hub=At(0,.32f,t*axle);
                            void Side(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 out0,int rgb,int finish)
                            {
                                if(Vector3.Dot(Vector3.Cross(b-a,c-a),out0)<0) shell.Quad(a,d,c,b); else shell.Quad(a,b,c,d);
                                shell.Coat(rgb,finish);
                            }
                            float face=half+.11f;
                            // The body hides the top of the tread.
                            for(int i=3;i<8;i++) Side(Rim(i,.33f,face),Rim(i+1,.33f,face),Rim(i+1,.33f,half-.12f),Rim(i,.33f,half-.12f),Rim(i,.33f,half)-At(s*half,.32f,t*axle),0x15171A,Timber);
                            void Disc(float r,float x0,int rgb,int finish)
                            {
                                for(int i=0;i<6;i+=2) Side(Rim(0,r,x0),Rim(i+1,r,x0),Rim(i+2,r,x0),Rim(i+3,r,x0),Rim(0,r,x0)+Rim(4,r,x0)-hub*2,rgb,finish);
                            }
                            Disc(.33f,face,0x15171A,Timber);
                            Disc(.21f,face+.012f,0x8D9498,Alloy);
                        }
                }
                void Ends(float half,float y,float length)
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(0xE9EEF2,Tile,s*half,y,length,.34f,.14f,.05f);
                        Box(0x8E120E,Tile,s*half,y+.04f,-length,.32f,.14f,.05f);
                    }
                }
                if(type==1)
                {
                    // Sixteen-seat minibus.
                    Wheels(.86f,2);
                    Box(0xE8E2CF,Alloy,0,1.16f,0,1.98f,1.5f,6.1f);
                    Box(paint,Alloy,0,2.42f,0,1.94f,.34f,5.9f);
                    Box(paint,Alloy,0,.72f,0,2,.2f,6.14f);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Panel(shell,At(s*1,1.86f,-.2f),lot.Across*s,5,.72f,0x39464E,Tinted);
                        Panel(shell,At(0,1.86f,s*3.07f),lot.Face*s,1.74f,.74f,0x39464E,Tinted);
                    }
                    Ends(.72f,.86f,3.08f);
                    Lettering(At(0,2.42f,2.97f),lot.Face,1.2f,.3f,"夜市",Enamel41,0xE0261C,false);
                }
                else if(type==2)
                {
                    // Small delivery lorry.
                    Wheels(.84f,1.7f);
                    Box(paint,Alloy,0,1.34f,1.95f,1.9f,1.7f,1.5f);
                    Box(0xD9D8D0,Alloy,0,1.72f,-.75f,2,2.3f,3.8f);
                    Box(0x2A2F33,Alloy,0,.62f,0,1.7f,.24f,5.2f);
                    Panel(shell,At(0,1.76f,2.71f),lot.Face,1.6f,.72f,0x39464E,Tinted);
                    for(int s=-1;s<=1;s+=2) Panel(shell,At(s*.96f,1.76f,2),lot.Across*s,1,.62f,0x39464E,Tinted);
                    Ends(.7f,.86f,2.71f);
                }
                else
                {
                    bool taxi=type==3;
                    Wheels(.80f,1.36f);
                    CarBody(paint);
                    // Cabin glass leans in towards the roof, between painted pillars.
                    float a=.76f,b=.58f,y0=.90f,y1=1.40f;
                    Vector3 P(float px,float y,float pz)=>At(px,y,pz);
                    Vector3 fl=P(-a,y0,1.16f),fr=P(a,y0,1.16f),rl=P(-a,y0,-1.66f),rr=P(a,y0,-1.66f);
                    Vector3 Fl=P(-b,y1,.36f),Fr=P(b,y1,.36f),Rl=P(-b,y1,-.98f),Rr=P(b,y1,-.98f);
                    shell.Quad(fl,Fl,Fr,fr,true);shell.Quad(rl,Rl,Rr,rr,true);
                    shell.Quad(fl,Fl,Rl,rl,true);shell.Quad(fr,Fr,Rr,rr,true);
                    shell.Coat(0x39464E,Tinted);
                    foreach(var (foot,top) in new[]{(fl,Fl),(fr,Fr),(rl,Rl),(rr,Rr)}) shell.Limb(foot,top,.05f,.045f,4,paint,Alloy,0);
                    for(int s=-1;s<=1;s+=2) shell.Limb(P(s*(a+.01f),y0,-.32f),P(s*(b+.01f),y1,-.32f),.035f,.03f,4,0x1B1F22,Alloy,0);
                    int roof=taxi?0xD5D8D6:paint;
                    Box(roof,Alloy,0,y1+.015f,-.31f,1.20f,.05f,1.40f);
                    if(taxi)
                    {
                        Box(0xFFE9B8,Light,0,y1+.13f,-.1f,.62f,.17f,.2f);
                        lamps.Glow(At(0,1.9f,0),0xFFDDA0,1.4f,6);
                    }
                    Ends(.60f,.64f,2.16f);
                    Box(0x1B1F22,Alloy,0,.45f,2.17f,1.05f,.13f,.05f);
                    Box(0xE9E6DA,Tile,0,.45f,2.20f,.42f,.10f,.02f);
                    Box(0xE6C34C,Tile,0,.52f,-2.17f,.42f,.10f,.04f);
                }
                lot=home;
            }

            // Loose things between the shops and the rail.
            void Kerbside(CityStyle style)
            {
                float w=lot.Width;
                bool arcade=style==CityStyle.Tenement || style==CityStyle.Composite;
                float lane=arcade?4.95f:3.7f;
                int k=seed%11;
                bool office=style==CityStyle.Office || style==CityStyle.Screens;
                if(k<3 && w>8.6f) Vehicle(0,lane,k==0?3:k==1?1:2,k==0?0xC8281E:k==1?0x1E8A5A:0x3D6FA8,true);
                else if(k==3 && !arcade) Vending(w*.2f,1.3f,seed);
                else if(k==4) Bicycle(w*.12f,lane,.12f,Enamel[seed%5]);
                else if(k==5 || k==6)
                {
                    // Bus-stop style post with a lit panel.
                    Box(0x3A454C,Alloy,w*.3f,1.4f,lane,.1f,2.6f,.1f);
                    Board(At(w*.3f,2.7f,lane),lot.Across,.62f,.9f,.12f,CitySigns.Lane[seed%20],Lightbox40,Inks[k%5],true,true);
                }
                else if(k==7 && !arcade) for(int i=0;i<3;i++) Blob(At((i-1)*1.3f,.8f,lane),.5f,.8f,0);
                else if(k==8 && !office)
                {
                    for(int i=0;i<4;i++) Box(i%2==0?0xA7743F:0x3E7F9C,Timber,w*.1f+(i%2)*.7f,.34f+i/2*.42f,lane,.62f,.4f,.5f);
                }
                else if(k==9)
                {
                    // Street stall under a red canopy.
                    Slope(0,2.35f,lane-.9f,1.5f,1.7f,.35f,0xC23A28,Awning,7);
                    Box(0x8A5A36,Timber,0,.68f,lane,2.6f,.95f,.9f);
                    Lamp6(1.1f,2.05f,lane+.3f,.2f,0xFFC46A);
                    lamps.Glow(At(0,2.1f,lane+.5f),0xFFB260,6,11);
                }
            }
        }
    }
}
