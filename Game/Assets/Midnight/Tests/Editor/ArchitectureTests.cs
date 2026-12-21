using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class ArchitectureTests
    {
        static List<MarketLot> All()
        {
            var lots=new List<MarketLot>(MarketLayout.Corners());
            foreach(char target in "EG")
                foreach(int side in new[]{-1,1})
                    lots.AddRange(MarketLayout.Row(CityRoads.Between('D',target),side));
            return lots;
        }

        [Test]
        public void MarketIsRepeatableAndHasHumanScaleEntrances()
        {
            var a=All();
            var b=All();
            var types=new HashSet<MarketStyle>();
            Assert.AreEqual(a.Count,b.Count);
            Assert.AreEqual(8,new List<MarketLot>(MarketLayout.Corners()).Count);
            Assert.Greater(a.Count,56);
            foreach(var plot in a)
            {
                Assert.That(plot.Width,Is.InRange(27f,35f));
                Assert.That(plot.Floors,Is.InRange(2,16));
                Assert.That(plot.Face.sqrMagnitude,Is.EqualTo(1).Within(.001f));
                Assert.That(plot.Face.y,Is.EqualTo(0).Within(.001f));
                Assert.Greater(plot.Roof,10);
                types.Add(plot.Style);
            }
            CollectionAssert.AreEqual(a,b);
            Assert.AreEqual(5,types.Count);
            Assert.That(MarketLot.Door,Is.InRange(2f,2.4f));
            Assert.That(MarketLot.Storey,Is.InRange(2.8f,3.5f));
            Debug.Log($"MARKET PLAN lots={a.Count} styles={types.Count}");
        }

        [Test]
        public void ProjectionsClearEveryStreetAndTheFiveWayKerbs()
        {
            float gap=float.MaxValue;
            var exits=MarketRoad.Exits();
            foreach(var lot in All())
            {
                foreach(var road in CityRoads.Links)
                {
                    if(road.Line.Extent.SqrDistance(lot.Front)>60*60) continue;
                    for(float m=0;m<=road.Line.Length;m+=1)
                    {
                        var centre=road.Line.At(m);
                        float distance=lot.Clearance(centre)-MarketRoad.Width(road,m);
                        if(distance<1) Assert.Fail($"{lot.Name} {lot.Front} vs {road.Id} at {m} gap {distance:F2}");
                        gap=Mathf.Min(gap,distance);
                    }
                }
                for(int i=0;i<exits.Count;i++)
                {
                    var c=new MarketRoad.Corner(exits[i],exits[(i+1)%exits.Count]);
                    for(int k=0;k<=80;k++)
                    {
                        float distance=lot.Clearance(c.At(k/80f));
                        if(distance<1) Assert.Fail($"{lot.Name} on corner {i} gap {distance:F2}");
                        gap=Mathf.Min(gap,distance);
                    }
                }
            }
            Debug.Log($"MARKET PLAN clearance={gap:F2}");
        }

        [Test]
        public void LotsRespectTheLandmarkSitesAndEachOther()
        {
            var lots=All();
            for(int i=0;i<lots.Count;i++)
            {
                var a=lots[i];
                foreach(var plot in CityLandscape.Sites)
                    Assert.Greater(a.Clearance(plot.Point),plot.Radius+2,a.Name+" vs "+plot.Name);
                for(int j=0;j<i;j++)
                {
                    var b=lots[j];
                    bool separated=false;
                    foreach(var axis in new[]{a.Face,a.Across,b.Face,b.Across})
                    {
                        float Radius(MarketLot l)=>.5f*(Mathf.Abs(Vector3.Dot(l.Face,axis))*l.Depth+
                            Mathf.Abs(Vector3.Dot(l.Across,axis))*l.Width);
                        float gap=Mathf.Abs(Vector3.Dot(a.Point(0,0,-a.Depth/2)-b.Point(0,0,-b.Depth/2),axis));
                        if(gap>Radius(a)+Radius(b)+.4f) separated=true;
                    }
                    Assert.IsTrue(separated,$"{a.Name} at {a.Front} vs {b.Name} at {b.Front}");
                }
            }
        }
    }
}
