using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // A garden occupies the strip behind a rail. Its centre and orientation
    // come from the same cross-section as the road, including the D taper.
    internal readonly struct StreetGarden
    {
        public readonly Vector3 Root,Face;
        public readonly int Seed,Zone;
        public readonly bool Tree;
        public readonly float Along;

        StreetGarden(Street road,int zone,float metres,int side,int seed,bool tree)
        {
            Along=metres;
            Seed=seed;
            Zone=zone;
            Tree=tree;
            var line=road.Line;
            Face=-side*line.Side(metres);
            bool market=MarketRoad.Active(road,metres);
            float setback=zone==4?.42f:market?.65f:.88f;
            Root=line.At(metres)-Face*(MarketRoad.Width(road,metres)+setback)
                +Vector3.up*(market?.17f:-.08f);
        }

        public static IEnumerable<StreetGarden> Row(Street road,List<RoadSign> boards)
        {
            int zone=NightDistrict.Zone(road.Id);
            if(zone!=1 && zone!=2 && zone!=4 && zone!=6 && zone!=NightDistrict.Chinatown) yield break;
            var line=road.Line;
            var gates=DistrictLayout.Gates(road);
            var bridges=DistrictLayout.Bridges(road);
            int count=Mathf.CeilToInt((line.Length-196)/3);
            // The market poles repeat every ten sections and other lamps
            // every twelve. Place groups in the gaps, offset on each side.
            for(int i=0;i<count;i++)
            {
                float m=Mathf.Lerp(98,line.Length-98,(i+.5f)/count);
                if(m<146 || m>line.Length-146) continue;
                bool market=MarketRoad.Active(road,m);
                if(market && zone!=1) continue;
                if(gates.Exists(g=>Mathf.Abs(g.Distance-m)<12) || bridges.Exists(b=>Mathf.Abs(b.Distance-m)<8)) continue;
                for(int side=-1;side<=1;side+=2)
                {
                    if(market ? i%10!=(side<0?7:2) : i%12!=(side<0?4:8)) continue;
                    if(road.Id=="DE" && side<0 && m>line.Length-255) continue;
                    int seed=road.Id[0]*277+road.Id[1]*109+i*11+side+i/10;
                    var outward=line.Side(m)*side;
                    bool tree=zone!=4 && zone!=NightDistrict.Chinatown && seed%5!=0;
                    foreach(var board in boards)
                    {
                        if(Vector3.Dot(board.Out,outward)>.5f && (board.Road-line.At(m)).sqrMagnitude<25) tree=false;
                    }
                    yield return new StreetGarden(road,zone,m,side,seed,tree);
                }
            }
        }
    }

    internal sealed partial class QuayStreets
    {
        sealed partial class MarketBuilder
        {
            public void Garden(in StreetGarden garden)
            {
                int k=garden.Seed;
                bool bridge=garden.Zone==4, red=garden.Zone==NightDistrict.Chinatown;
                lot=new MarketLot(garden.Root,garden.Face,0,0,0,k,"Garden",0);
                float width=bridge?5.4f:3.6f,depth=bridge?.62f:.76f;
                float rim=bridge?1.28f:garden.Zone==1?.80f:1.18f;
                int baseTone=red?0x794337:bridge?0x63737A:garden.Zone==2?0xCAC7BE:0x887568;
                Box(baseTone,Cement,0,rim*.5f-.05f,0,width,rim+.10f,depth);
                Box(red?0xB5412A:0xD7CBB4,Tile,0,rim,0,width+.09f,.095f,depth+.09f);
                Box(0x453328,Ground,0,rim+.045f,0,width-.10f,.025f,depth-.12f);
                if(garden.Tree)
                {
                    var habit=garden.Zone==1?Young:Pruned;
                    Grow(At(0,rim,0),habit,.88f+.05f*(k%4),k,null,true);
                }
                // Alternate pots of azaleas, trailing leaves and a lower strip
                // of clipped greens. Blossom cards use the existing leaf atlas.
                int bloom=red?0xFFB72F:garden.Zone==2?0xF5EBD1:k%2==0?0xEE6A64:0xE488AB;
                int n=bridge?9:6;
                var rng=new Dice(k);
                for(int j=0;j<n;j++)
                {
                    float x=width*((j+.5f)/n-.5f);
                    var centre=At(x,rim+.31f,rng.Between(-.09f,.09f));
                    Bush(centre,rng.Between(.49f,.66f),1,k+j,j%2==0?0x638940:0x49733F);
                    if((k+j)%4==0) continue;
                    for(int s=-1;s<=1;s+=2)
                    {
                        Vector3 at=centre+lot.Across*(s*.14f)+lot.Face*.19f+Up*rng.Between(.16f,.33f);
                        shell.Spray(at,lot.Across*.235f,Up*.19f-lot.Face*.12f,centre,Up*.14f,bloom,Sprig,LeafSheet.BlossomB);
                    }
                }
            }

            // Drooping branch tips break up the straight lower edges of
            // the solid cedar tiers. Only the near mesh needs individual sprays.
            void CedarTips(Vector3 centre,float radius,float turn,int rgb,int k,Vector3 toRoad=default,float setback=0)
            {
                var rng=new Dice(k);
                for(int i=0;i<9;i++)
                {
                    var outwards=Flat(turn+i*2.39996f);
                    var side=Vector3.Cross(outwards,Up);
                    var offset=outwards*(radius*rng.Between(.74f,1.05f));
                    var tip=(outwards*.82f-Up*.62f+side*rng.Between(-.22f,.22f))*radius*.57f;
                    var across=side*(radius*.47f);
                    // The outermost corner of a low spray must stay on the
                    // verge. Leave half a metre for curvature on tight bends.
                    if(setback>0)
                    {
                        float reach=Vector3.Dot(offset,toRoad)+Mathf.Abs(Vector3.Dot(across,toRoad))
                            +Mathf.Abs(Vector3.Dot(tip,toRoad));
                        float limit=Mathf.Max(0,setback-.5f);
                        if(reach>limit)
                        {
                            float scale=limit/reach;
                            offset*=scale;
                            across*=scale;
                            tip*=scale;
                        }
                    }
                    trim.Spray(centre+offset,across,tip,centre,Up*(radius*.34f),
                        Shade(rgb,rng.Between(1.08f,1.46f)),Sprig,LeafSheet.Fine);
                }
            }

            // A low cluster on a bank. Stagger the flower heads in depth
            // and tilt the sprays away from the centre.
            public void Wildflowers(Vector3 root,int k,bool gold)
            {
                var rng=new Dice(k*7+21);
                var leaves=root+Up*.22f;
                for(int i=0;i<9;i++)
                {
                    var dir=Flat(i*2.39996f+k);
                    var side=Vector3.Cross(dir,Up);
                    var at=root+dir*rng.Between(.12f,.62f)+Up*rng.Between(.25f,.55f);
                    trim.Spray(at,side*.38f,Up*.48f+dir*.24f,leaves,Up*.30f,
                        i%2==0?0x678639:0x527239,Sprig,LeafSheet.Shrub);
                    if(i%3==0) continue;
                    trim.Spray(at+Up*.26f,side*.22f,Up*.18f+dir*.14f,leaves,Up*.14f,
                        gold?0xFFCA52:k%3==0?0xF4E8C5:0xAE95DF,Sprig,LeafSheet.Blossom);
                }
            }
        }
    }
}
