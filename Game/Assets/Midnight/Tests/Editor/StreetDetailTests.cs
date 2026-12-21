using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public sealed class StreetDetailTests
    {
        static float RoadClearance(Vector3 p)
        {
            float gap=float.PositiveInfinity;
            foreach(var road in CityRoads.Links)
            {
                if(road.Line.Extent.SqrDistance(p)>65*65) continue;
                float m=road.Line.Nearest(p,out _);
                var delta=road.Line.At(m)-p;
                delta.y=0;
                gap=Mathf.Min(gap,delta.magnitude-MarketRoad.Width(road,m));
            }
            return gap;
        }

        [Test]
        public void LanesFitBetweenShopsEvenOnTheBends()
        {
            int count=0;
            float gap=float.PositiveInfinity;
            foreach(char target in "EG")
            foreach(int side in new[]{-1,1})
            {
                var street=CityRoads.Between('D',target);
                var plots=new List<MarketLot>(MarketLayout.Row(street,side));
                var spaces=new List<MarketPassage>(MarketPassage.Along(street,side));
                Assert.AreEqual(plots.Count-1,spaces.Count);
                CollectionAssert.AreEqual(spaces,MarketPassage.Along(street,side));
                int alleys=0;
                foreach(var lane in spaces)
                {
                    if(!lane.HasAlley) continue;
                    alleys++;
                    for(int j=-1;j<=1;j+=2)
                    for(int k=-12;k<=2;k++)
                    {
                        var p=lane.At(j*lane.Width*.5f,0,k);
                        foreach(var plot in plots)
                            Assert.Greater(plot.Clearance(p),.05f,$"{street.Id} {plot.Name} at {p}");
                        foreach(var site in CityLandscape.Sites)
                            Assert.IsFalse(site.Contains(p,2),site.Name);
                        gap=Mathf.Min(gap,RoadClearance(p));
                    }
                }
                Assert.GreaterOrEqual(alleys,4,street.Id);
                count+=alleys;
            }
            Assert.Greater(gap,2);
            Debug.Log($"MARKET LANES count={count} roadGap={gap:F2}");
        }

        [Test]
        public void SeatingStaysBackFromDrivingSpaceAndShopEntrances()
        {
            int count=0;
            float gap=float.PositiveInfinity;
            var exits=MarketRoad.Exits();
            var places=new List<MarketLot>(MarketPassage.Seating());
            foreach(var seat in places)
            {
                count++;
                for(int i=-7;i<=7;i++)
                for(int j=-5;j<=1;j++)
                {
                    var p=seat.Point(i*.5f,0,j*.5f);
                    foreach(var lot in MarketLayout.Corners()) Assert.Greater(lot.Clearance(p),.72f,$"Bench {seat.Seed} near {lot.Name}");
                    foreach(var site in CityLandscape.Sites) Assert.IsFalse(site.Contains(p,2),site.Name);
                    foreach(var other in places)
                        if(other.Seed!=seat.Seed)
                            Assert.Greater(Vector3.Distance(other.Front,p),4.4f,$"Benches {seat.Seed} and {other.Seed}");
                    gap=Mathf.Min(gap,RoadClearance(p));
                    for(int n=0;n<exits.Count;n++)
                    {
                        var corner=new MarketRoad.Corner(exits[n],exits[(n+1)%exits.Count]);
                        for(int t=0;t<=32;t++)
                            gap=Mathf.Min(gap,Vector3.Distance(p,corner.At(t/32f)));
                    }
                }
            }
            Assert.GreaterOrEqual(count,6);
            Assert.Greater(gap,1.9f);
            Debug.Log($"MARKET SEATING count={count} minOffset={gap:F2}");
        }

        [Test]
        public void SupportsAndSaggingCablesRemainOnThePavement()
        {
            int posts=0,spans=0;
            float gap=float.PositiveInfinity;
            foreach(char target in "EG")
            foreach(int side in new[]{-1,1})
            {
                var street=CityRoads.Between('D',target);
                var spaces=new List<MarketPassage>(MarketPassage.Along(street,side));
                for(int i=0;i<spaces.Count;i++)
                {
                    var lane=spaces[i];
                    posts++;
                    float clearance=RoadClearance(lane.Post);
                    Assert.Greater(clearance,2.5f);
                    Assert.Less(clearance,4);
                    Assert.Greater(Vector3.Distance(lane.Post,MarketRoad.Centre),135);
                    foreach(var plot in MarketLayout.Row(street,side)) Assert.Greater(plot.Clearance(lane.Post),1);
                    if(i==0) continue;
                    var a=spaces[i-1];
                    spans++;
                    Assert.Less(a.Cable(lane,.5f).y,a.Cable(lane,0).y);
                    for(int j=0;j<=40;j++)
                    {
                        var point=a.Cable(lane,j/40f);
                        Assert.Greater(point.y,7);
                        gap=Mathf.Min(gap,RoadClearance(point));
                    }
                }
            }
            Assert.AreEqual(51,posts);
            Assert.AreEqual(posts-4,spans);
            Assert.Greater(gap,1.2f);
            Debug.Log($"MARKET LINES posts={posts} spans={spans} minOffset={gap:F2}");
        }
    }
}
