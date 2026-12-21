using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    public enum MarketStyle { Tenement, TeaHouse, Hotel, Station, Workshops }

    // Store frontage as the line of the recessed shop windows. Local +Z
    // points at the road and local +X is right as seen by a customer.
    public readonly struct MarketLot
    {
        public const float Storey=3.1f, ArcadeHeight=4.85f, Door=2.18f;
        public const float Projection=3.35f;
        public readonly Vector3 Front,Face;
        public readonly float Width,Depth;
        public readonly int Floors,Seed;
        public readonly string Name;
        public readonly MarketStyle Style;
        public Vector3 Across=>Vector3.Cross(Face,Vector3.up);
        public float Roof=>ArcadeHeight+Floors*Storey;
        public Vector3 Point(float x,float y,float z)=>Front+Across*x+Vector3.up*y+Face*z;
        public MarketLot(Vector3 front,Vector3 face,float width,float depth,int floors,
            int seed,string name,MarketStyle style)
        {
            Front=front;
            Face=face.normalized;
            Width=width;
            Depth=depth;
            Floors=floors;
            Seed=seed;
            Name=name;
            Style=style;
        }

        // Distance in plan view to the envelope, including signs and canopies.
        public float Clearance(Vector3 point)
        {
            var delta=point-Front;
            float x=Mathf.Abs(Vector3.Dot(delta,Across));
            float z=Vector3.Dot(delta,Face);
            float gapX=Mathf.Max(0,x-Width*.5f);
            float gapZ=Mathf.Max(0,Mathf.Max(z-Projection,-Depth-z));
            return Mathf.Sqrt(gapX*gapX+gapZ*gapZ);
        }
    }

    public static class MarketLayout
    {
        public const int RowStart=148, Pitch=39;
        static readonly string[] Names={
            "KOHARU","ECHO","TSUKI","ORBIT","NORI","HANA","CENTRAL","KOI",
            "NAMI","SAPPHIRE","YUME","TONE","IRIS","SORA","LOTUS","KIRI"
        };
        static readonly MarketStyle[] Styles={
            MarketStyle.Tenement,MarketStyle.Workshops,MarketStyle.Hotel,MarketStyle.TeaHouse,
            MarketStyle.Tenement,MarketStyle.TeaHouse,MarketStyle.Station,MarketStyle.Workshops
        };

        public static IEnumerable<MarketLot> Corners()
        {
            MarketLot Plot(float x,float z,float angle,float width,int floors,int seed,string label,MarketStyle style)
            {
                var face=Quaternion.Euler(0,angle,0)*Vector3.forward;
                var p=MarketRoad.Centre+new Vector3(x,0,z);
                return new MarketLot(p+face*10,face,width,19,floors,seed,label,style);
            }
            yield return Plot(-45,39,135,32,8,3,"HANA",MarketStyle.Tenement);
            yield return Plot(-85,28,180,32,4,7,"EAST ARCADE",MarketStyle.Workshops);
            yield return Plot(-36,84,90,34,11,12,"KAI",MarketStyle.Hotel);
            yield return Plot(44,-44,-45,32,10,6,"NOVA",MarketStyle.Hotel);
            yield return Plot(28,-86,-90,31,3,1,"UMI",MarketStyle.TeaHouse);
            yield return Plot(86,-29,0,32,7,10,"TORA",MarketStyle.Tenement);
            yield return Plot(78,43,-120,32,5,8,"CENTRAL",MarketStyle.Station);
            yield return Plot(28,112,-163,29,4,11,"METRO",MarketStyle.Station);
        }

        // Each strip is split into small batches at build time. Stable seeds
        // keep the same lit rooms and shops when switching races or presets.
        public static IEnumerable<MarketLot> Row(Street street,int side)
        {
            var line=street.Line;
            bool east=street.Id=="DE";
            if(!east && street.Id!="DG") yield break;
            for(int j=0;RowStart+Pitch*j<line.Length-130;j++)
            {
                int seed=(j*7+(side>0?11:4)+(east?23:0))%97;
                float d=RowStart+Pitch*j;
                var face=-side*line.Side(d);
                float setback=7.2f+(seed%3)*.65f;
                var front=line.At(d)-face*(MarketRoad.Width(street,d)+setback);
                var style=Styles[seed%Styles.Length];
                int floors=style==MarketStyle.TeaHouse?2+seed%2:style==MarketStyle.Hotel?
                    10+seed%6:style==MarketStyle.Station?4:5+seed%5;
                // The flyover runs along the north side of the last section
                // before E. Keep it clear, and shorten the rows on tight bends.
                if(east && side<0 && d>line.Length-255) yield break;
                float bend=Vector3.Angle(line.Forward(d-24),line.Forward(d+24));
                float width=bend>=9?28.25f:30+(seed%4)*.95f;
                yield return new MarketLot(front,face,width,17,floors,seed,Names[seed%Names.Length],style);
            }
        }
    }
}
