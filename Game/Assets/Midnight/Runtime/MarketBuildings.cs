using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // One opaque batch per four plots and one optional high-detail batch.
        // All are decoration. Reuse the city's mesh and material lifetime.
        void MarketBuildings()
        {
            var parent=new GameObject("Moon Market / buildings").transform;
            parent.SetParent(streets,false);
            var detail=new GameObject("Market / small fittings");
            detail.transform.SetParent(parent,false);
            fine.Add(detail);
            var facade=Kit.Tint("FFFFFF",24);
            int lots=0,vertices=0,batches=0,lanes=0,posts=0;
            void FlushBlock(MarketBuilder b)
            {
                if(b.shell.Count==0) return;
                vertices+=b.shell.Count+b.trim.Count;
                b.shell.Build(parent,facade,world);
                b.trim.Build(detail.transform,facade,world);
                batches+=b.trim.Count>0?2:1;
            }
            void Services(Street road,int side)
            {
                MarketPassage? last=null;
                var b=new MarketBuilder(Lamps);
                int count=0;
                foreach(var p in MarketPassage.Along(road,side))
                {
                    b.Passage(p,last);
                    last=p;
                    posts++;
                    if(p.HasAlley) lanes++;
                    if(++count<5) continue;
                    FlushBlock(b);
                    b=new MarketBuilder(Lamps);
                    count=0;
                }
                FlushBlock(b);
            }
            void Build(IEnumerable<MarketLot> plots)
            {
                var b=new MarketBuilder(Lamps);
                int count=0;
                foreach(var plot in plots)
                {
                    b.Build(plot);
                    lots++;
                    if(++count<4) continue;
                    FlushBlock(b);
                    b=new MarketBuilder(Lamps);
                    count=0;
                }
                FlushBlock(b);
            }
            Build(MarketLayout.Corners());
            var seating=new MarketBuilder(Lamps);
            foreach(var seat in MarketPassage.Seating()) seating.Seating(seat);
            FlushBlock(seating);
            foreach(char end in "EG")
            {
                var road=CityRoads.Between('D',end);
                Build(MarketLayout.Row(road,-1));
                Build(MarketLayout.Row(road,1));
                Services(road,-1);
                Services(road,1);
                var lamps=new MarketBuilder(Lamps);
                lamps.Strings(road);
                lamps.shell.Build(parent,facade,world);
                vertices+=lamps.shell.Count;
                batches++;
            }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            Debug.Log($"MARKET FABRIC lots={lots} alleys={lanes} posts={posts} vertices={vertices} batches={batches}");
#endif
        }

        sealed partial class MarketBuilder
        {
            public Surface shell=new Surface(),trim=new Surface();
            // Start the next batch. Helpers that hold this builder keep working.
            public void Renew() { shell=new Surface();trim=new Surface(); }
            readonly CityLamps lamps;
            public MarketBuilder(CityLamps lamps)=>this.lamps=lamps;
            MarketLot lot;
            const float Floor=MarketLot.Storey, DeckHeight=MarketLot.ArcadeHeight;
            // The channel values below correspond to the material codes in MarketMaterials.hlsl.
            public const int Cement=1,Brick=2,Tile=3,Alloy=4,Timber=5,Shutter=6,
                Room=7,Display=8,Light=9,Fan=10,Paper=11,Rail=12,RoofTile=13,Ground=14,Dining=15,Poster=16,Bottles=17,Icon=18,Menu=19;
            const int Ink=0x203042,Bronze=0xAD764B,Oak=0x935335,Iron=0x4C5964,
                Amber=0xFFAA4D,Cream=0xFFE1AF,Rose=0xFF5053,Jade=0x46E2CE;
            static readonly int[] Masonry={0xBEB8AB,0x879A9C,0xC2A890,0x9D8171,0x8D9BAF};
            static readonly int[] Enamel={0x913635,0x205059,0x222F47,0x5C344B,0x926234};
            static readonly int[] Lightbox={0xFFBE61,0x61E8D9,0xFFA69D,0xFF7462,0xA5CEFF};
            static readonly int[] Glass={0xF8C284,0xB2CEDB,0xFFAC6B,0xE6CBAA,0xD1DECF};
            int seed;
            Vector3 At(float x,float y,float z)=>lot.Point(x,y,z);

            void Box(int rgb,int finish,float x,float y,float z,float w,float h,float d,bool fine=false)
            {
                var dest=fine?trim:shell;
                dest.Box(At(x,y,z),lot.Face,new Vector3(w,h,d));
                dest.Coat(rgb,finish);
            }

            static void Panel(Surface dest,Vector3 centre,Vector3 facing,float w,float h,int rgb,int kind,int id=0)
            {
                var side=Vector3.Cross(facing,Up)*(.5f*w);
                var up=Up*(.5f*h);
                dest.Quad(centre-side-up,centre-side+up,centre+side+up,centre+side-up);
                dest.Coat(rgb,kind,id);
            }

            void Pane(float x,float y,float z,float w,float h,int rgb,int kind,int id=0)=>
                Panel(shell,At(x,y,z),lot.Face,w,h,rgb,kind,id);

            public void Build(MarketLot plot)
            {
                lot=plot;seed=lot.Seed;
                var style=lot.Style;
                bool wood=style==MarketStyle.TeaHouse;
                bool glass=style==MarketStyle.Hotel || style==MarketStyle.Station;
                bool work=style==MarketStyle.Workshops;
                int wall=wood?0x925C42:work?0xAB674F:glass?0x62748A:Masonry[seed%5];
                int kind=wood?Timber:work?Brick:glass?Alloy:Tile;
                float w=lot.Width,h=lot.Roof,depth=lot.Depth;
                // A service podium and the apartment slab have different setbacks.
                Box(0x646977,Ground,0,-.38f,-depth*.5f+1.65f,w,1.15f,depth+3.3f);
                Box(0x433E3B,Cement,0,DeckHeight*.5f,-depth*.5f,w-.38f,DeckHeight,depth-.12f);
                Box(wall,kind,0,(DeckHeight+h)*.5f,-depth*.5f-.45f,w-1.2f,h-DeckHeight,depth-1.14f);
                Box(Iron,Alloy,0,DeckHeight,-depth*.5f+.63f,w,.39f,depth+1.25f);
                Box(0xCCC3B5,Cement,0,h+.07f,-depth*.5f-.14f,w-.72f,.41f,depth-.39f);
                Box(Iron,Alloy,0,h+.46f,-depth*.5f-.14f,w-.69f,.36f,depth-.38f);
                Box(wall,kind,w*.17f,h+1.78f,-depth*.65f,w*.42f,2.9f,depth*.49f);
                Box(Ink,Alloy,w*.17f,h+3.28f,-depth*.65f,w*.44f,.24f,depth*.51f);
                if(!wood)
                {
                    Box(Iron,Alloy,-w*.28f,h+1.99f,-4,3.6f,3.42f,3.4f);
                    Box(0xB3B1A6,Alloy,-w*.28f,h+3.76f,-4,3.93f,.21f,3.74f);
                    Box(Iron,Alloy,-w*.26f,h+5.2f,-4,.12f,4.2f,.12f);
                }
                ShopRow();
                // Alternating floors, recessed window reveals and long shadows
                // under cantilevers give each street a different silhouette.
                int bays=glass?7:6;
                float pitch=(w-1.7f)/bays;
                for(int floor=0;floor<lot.Floors;floor++)
                {
                    float y=DeckHeight+Floor*floor;
                    bool terrace=!glass && !work && (wood || floor%4!=3);
                    if(glass || work || wood)
                        Box(wood?Oak:Iron,wood?Timber:Alloy,0,y+.13f,-.39f,w-.9f,.24f,wood?1.89f:1.57f);
                    for(int bay=0;bay<bays;bay++)
                    {
                        float x=(bay-(bays-1)*.5f)*pitch;
                        int key=23*seed+7*floor+bay;
                        float height=glass?2.63f:wood?1.93f:work?1.85f:2.18f;
                        float span=pitch*(glass?.969f:wood?.876f:work?.76f:.82f);
                        float mid=y+(glass?1.59f:1.64f);
                        Pane(x,mid,-1.003f,span,height,Glass[(key/2)%5],Room,key);
                        if(terrace && (wood || (bay+seed/3)%3!=0))
                        {
                            int col=wood?Oak:0x999083;
                            Box(col,wood?Timber:Cement,x,y+.19f,-.18f,pitch-.04f,.24f,1.96f);
                            Pane(x,y+.84f,.79f,pitch-.07f,1.03f,wood?0x512F25:Iron,Rail);
                            Box(col,wood?Timber:Alloy,x,y+1.39f,.81f,pitch-.02f,.09f,.105f);
                            if(!wood && (bay+seed/3)%3==1)
                                Box(0xB7B4A8,Tile,x-pitch*.5f,y+.94f,-.11f,.144f,1.66f,1.94f);
                        }
                        else if(!glass)
                        {
                            Box(0xB4AB9E,Cement,x,mid-height*.5f,-.86f,span+.26f,.12f,.46f);
                            if((bay+floor+seed)%2==0)
                            {
                                var unit=At(x+span*.23f,y+.43f,-.77f);
                                Box(0xC6BCAA,Alloy,x+span*.23f,y+.43f,-.77f,1.04f,.61f,.53f,true);
                                Panel(trim,unit+lot.Face*.274f,lot.Face,.96f,.55f,0x999E9C,Fan);
                            }
                        }
                    }
                    for(int s=-1;s<=1;s+=2)
                    {
                        var side=lot.Across*s;
                        float step=depth*.203f;
                        for(int j=0;j<4;j++)
                            Panel(shell,At(s*(w*.5f-.585f),y+1.6f,-depth*.5f+(j-1.5f)*step),
                                side,step*(glass?.96f:.79f),glass?2.42f:1.76f,
                                Glass[(floor+seed+j)%5],Room,seed*41+floor*4+j);
                        if(!wood) Box(Iron,Alloy,s*(w*.5f-.48f),y+.092f,-depth*.5f,
                            .45f,.17f,depth-.72f);
                        if(floor==0)
                        {
                            // Return the shop glazing around exposed corners.
                            for(int j=0;j<3;j++)
                            {
                                float z=-2.76f-j*4.12f;
                                Panel(shell,At(s*(w*.5f-.17f),1.79f,z),side,3.76f,2.7f,
                                    Glass[(j+seed)%5],j==2?Shutter:j==0?Dining:Display,seed*23+j);
                                Box(Iron,Alloy,s*(w*.5f-.21f),1.99f,z+1.98f,.32f,3.84f,.24f);
                            }
                            Box(Ink,Alloy,s*(w*.5f-.23f),3.76f,-6.6f,.43f,1.07f,12.56f);
                            Box(Lightbox[seed%5],Light,s*(w*.5f-.009f),3.38f,-6.6f,.016f,.066f,12.42f);
                            LettersOn(At(s*(w*.5f-.003f),3.86f,-4.81f),side,lot.Name,.104f,Cream);
                        }
                    }
                }
                for(int i=0;i<=bays;i++)
                {
                    float x=(i-bays*.5f)*pitch;
                    float top=(h+DeckHeight)*.5f;
                    if(glass)
                    {
                        bool big=style==MarketStyle.Station || i%3==0;
                        Box(big?0xA08B76:Iron,Alloy,x,top,-.55f,big?.39f:.17f,h-DeckHeight,big?2.03f:1.27f);
                        if(big) Box(style==MarketStyle.Station?Jade:Cream,Light,x,top,.49f,.063f,h-DeckHeight,.06f);
                    }
                    else if(wood || work)
                        Box(wood?0x6D3021:0xBB8263,wood?Timber:Brick,x,top,-.69f,.29f,h-DeckHeight,.84f);
                    else if(i==0 || i==4 || i==bays)
                    {
                        Box(0x4A5454,Alloy,x,top,-.53f,.155f,h-DeckHeight,1.13f,true);
                        for(float y=DeckHeight+1;y<h;y+=Floor)
                            Box(0xB9B4A8,Alloy,x,y,.05f,.24f,.1f,.24f,true);
                    }
                }
                if(wood) Eaves(0,h+.48f,-2,w*.5f,2.6f,.68f);
                if(!wood && !glass) Box(wall,kind,-w*.42f,h*.5f+2,-.05f,1.68f,h-4,1.92f);
                if(style==MarketStyle.Station)
                    Box(0x537083,Alloy,0,8.66f,.15f,w-.23f,.43f,2.72f);
                NameBoard();
                int first=shell.Count,small=trim.Count;
                Badge();
                shell.CheckFit(first,lot);
                trim.CheckFit(small,lot);
            }
        }
    }
}
