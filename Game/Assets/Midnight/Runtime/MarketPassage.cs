using System.Collections.Generic;
using UnityEngine;

namespace Midnight
{
    // One space between successive frontages. Local X runs along the block,
    // local Z points out of the gap, towards the carriageway.
    public readonly struct MarketPassage
    {
        public readonly Vector3 Mouth,Face,Post;
        public readonly int Seed;
        public readonly float Width;
        public const float Depth=12, CableHeight=8.35f, Sag=1.1f;
        public Vector3 Across=>Vector3.Cross(Face,Vector3.up);
        public Vector3 At(float x,float y,float z)=>Mouth+x*Across+y*Vector3.up+z*Face;
        public bool HasAlley=>Width>=4.6f;

        MarketPassage(MarketLot a,MarketLot b,Street road,float distance,int side)
        {
            Face=(a.Face+b.Face).normalized;
            var axis=Vector3.Cross(Face,Vector3.up);
            if(Vector3.Dot(b.Front-a.Front,axis)<0) (a,b)=(b,a);
            var left=a.Point(a.Width*.5f,0,0);
            var right=b.Point(-b.Width*.5f,0,0);
            // Project both ends of the side walls onto the shared axis.
            // A straight service lane must fit even on the inside of a bend.
            float slopeA=Vector3.Dot(a.Face,axis);
            float slopeB=Vector3.Dot(b.Face,axis);
            float low=Mathf.Max(slopeA*MarketLot.Projection,-slopeA*a.Depth);
            float high=Vector3.Dot(right-left,axis)+Mathf.Min(slopeB*MarketLot.Projection,-slopeB*b.Depth);
            Width=high-low-.5f;
            Mouth=(left+right)*.5f+axis*((low+high-Vector3.Dot(right-left,axis))*.5f);
            Seed=a.Seed+3*b.Seed;
            Post=road.Line.Lane(distance,side*(MarketRoad.Width(road,distance)+3.2f));
        }

        // Orient seating along the arc. This leaves a path at the kerb and
        // gives the amber marker at the apex room in front of the bench.
        public static IEnumerable<MarketLot> Seating()
        {
            var exits=MarketRoad.Exits();
            for(int i=0;i<exits.Count;i++)
            {
                var c=new MarketRoad.Corner(exits[i],exits[(i+1)%exits.Count]);
                if(c.Radius<9) continue;
                // The short splitter can only accommodate a single unit.
                float span=2*(c.Radius-3.4f)*Mathf.Sin(Mathf.Abs(c.Sweep)*Mathf.Deg2Rad*.247f);
                int seats=span<9.4f?1:2;
                for(int j=0;j<seats;j++)
                {
                    var edge=c.At(seats==1?.5f:j==0?.253f:.747f);
                    var face=(edge-c.Pivot).normalized;
                    yield return new MarketLot(edge-face*3.4f,face,7.1f,2.45f,0,i*2+j,"Plaza",0);
                }
            }
        }

        public static IEnumerable<MarketPassage> Along(Street road,int side)
        {
            MarketLot last=default;
            int index=0;
            foreach(var next in MarketLayout.Row(road,side))
            {
                if(index>0)
                    yield return new MarketPassage(last,next,road,
                        MarketLayout.RowStart+MarketLayout.Pitch*(index-.5f),side);
                last=next;
                index++;
            }
        }

        public Vector3 Cable(MarketPassage next,float t)
        {
            return Vector3.Lerp(Post,next.Post,t)+Vector3.up*(CableHeight-4*Sag*t*(1-t));
        }
    }
}
