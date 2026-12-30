using System;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class MarketTests
    {
        [Test]
        public void MarketSeamsAndTapersWorkInBothDirections()
        {
            int count=0;
            foreach(var road in CityRoads.Links)
            {
                if(!road.Id.Contains('D')) continue;
                count++;
                float last=MarketRoad.HalfWidth;
                for(float d=0;d<road.Line.Length;d++)
                {
                    float width=MarketRoad.Width(road,road.Id[0]=='D'?d:road.Line.Length-d);
                    if(d<=MarketRoad.Seam) Assert.AreEqual(MarketRoad.HalfWidth,width,.001f);
                    Assert.That(width-last,Is.InRange(-.0001f,.064f),road.Id);
                    last=width;
                }
                Assert.AreEqual(CityRoads.HalfWidth,last);
            }
            Assert.AreEqual(5,count);
            var exits=MarketRoad.Exits();
            for(int i=0;i<exits.Count;i++)
            {
                var corner=new MarketRoad.Corner(exits[i],exits[(i+1)%exits.Count]);
                Assert.Greater(corner.Radius,6);
                Assert.Less(Vector3.Distance(corner.End,corner.At(1)),.002);
                Assert.Less(corner.Tangent+22,MarketRoad.Seam);
            }
        }

        [Test]
        public void EveryLegalMarketTurnClearsTheInsideKerbAndGrid()
        {
            var exits=MarketRoad.Exits();
            int runs=0;
            float gap=float.MaxValue;
            foreach(char a in "AEFGK")
                foreach(char b in "AEFGK")
                {
                    if(!CityRoads.Legal(a,'D',b)) continue;
                    var spec=new EventSpec{id="M",title="Turn",path=a+"D"+b,format="Sprint",laps=1,rivals=3};
                    var course=QuayRoute.Validate(spec);
                    runs++;
                    float split=course.Splits[0];
                    for(float m=split-120;m<=split+64;m+=.5f)
                    {
                        var p=course.At(m);
                        if((p-MarketRoad.Centre).sqrMagnitude>89*89) continue;
                        Assert.AreEqual(MarketRoad.HalfWidth,course.Line.HalfWidth(m),.001f);
                        foreach(float lane in new[]{-7.3f,7.3f})
                        {
                            var car=course.At(m,course.RacingLane(m,lane));
                            for(int i=0;i<exits.Count;i++)
                            {
                                var c=new MarketRoad.Corner(exits[i],exits[(i+1)%exits.Count]);
                                for(int k=0;k<=32;k++)
                                    gap=Mathf.Min(gap,Vector3.Distance(c.At(k/32f),car));
                            }
                        }
                    }
                    Assert.Greater(gap,2.6f,spec.path);
                }
            // Five approaches with no U-turns. Only the acute hill/bypass
            // connection is excluded in both directions (5 * 4 - 2).
            Assert.AreEqual(18,runs);
            Assert.IsTrue(CityRoads.Legal('E','D','F') && CityRoads.Legal('F','D','E'));
            Assert.IsFalse(CityRoads.Legal('A','D','F') || CityRoads.Legal('F','D','A'));
            Debug.Log($"MARKET paths={runs} clearance={gap:F2}");
        }

        [Test]
        public void NewTurnTimesDoNotDisplaceOldPersonalBests()
        {
            var events=CityBook.Load().events;
            var old=new GarageProfile().Record("R01",88000);
            var next=old.Record(events[0].RecordKey,90000);
            var saved=GarageProfile.Decode(next.Encode());
            Assert.AreEqual(88000,saved.Best("R01"));
            Assert.AreEqual(90000,saved.Best(events[0].RecordKey));
            foreach(var e in events)
            {
                bool change=Array.IndexOf(new[]{"R01","R04","R07","R08","R10","R12","R14","R39"},e.id)>=0;
                Assert.AreEqual(change,e.RecordKey!=e.id,e.id);
            }
        }

        [Test]
        public void WaypointStaysActiveUntilTheActualCrossing()
        {
            var plan=new StreetPlan();
            foreach(var exit in MarketRoad.Exits())
            {
                plan.Follow(MarketRoad.Centre+exit*85,-exit,'D');
                Assert.IsFalse(plan.Arrived);
                plan.Follow(MarketRoad.Centre+exit*18,-exit,'D');
                Assert.IsTrue(plan.Arrived);
            }
        }
    }
}
