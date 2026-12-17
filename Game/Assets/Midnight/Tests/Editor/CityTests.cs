using System;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class CityTests
    {
        [Test]
        public void GraphConnectsBothDirectionsAndRespectsLevels()
        {
            Assert.AreEqual(47,CityRoads.Links.Count);
            Assert.AreEqual(CityRoads.Names.Length,CityRoads.Nodes.Length);
            foreach(var e in CityRoads.Links)
            {
                Assert.Less(Vector3.Distance(e.From(e.Id[0],0),CityRoads.Node(e.Id[0])),.01);
                Assert.Less(Vector3.Distance(e.From(e.Id[1],0),CityRoads.Node(e.Id[1])),.01);
                for(float d=1;d<e.Line.Length;d+=2)
                    Assert.Less(Mathf.Abs(e.Line.Forward(d).y),.18,e.Id+" grade at "+d);
            }
            for(char a='A';a<=CityRoads.Last;a++)
                for(char b='A';b<=CityRoads.Last;b++)
                {
                    string path=CityRoads.Directions(a,b);
                    Assert.AreEqual(a,path[0]);
                    Assert.AreEqual(b,path[path.Length-1]);
                }
            Assert.AreEqual("GI",CityRoads.Closest(CityRoads.Node('H')-Vector3.up*16,out _).Id);
            Assert.AreEqual("DF",CityRoads.Closest(CityRoads.Node('E')+Vector3.up*16,out _).Id);
            Assert.IsFalse(CityRoads.Legal('A','D','F'));
            Assert.AreEqual("IHG",CityRoads.Directions('I','G'));
            Assert.IsFalse(CityRoads.Directions('I','G','G').StartsWith("IG"));
            Assert.IsTrue(CityRoads.Legal('F','D','E'));
        }

        [Test]
        public void AllDistrictsAreDrivableAndMapped()
        {
            var routes=CityBook.Load().events;
            float km=0;
            foreach(var e in CityRoads.Links)
            {
                km+=e.Line.Length/1000;
                var reverse=""+e.Id[1]+e.Id[0];
                Assert.IsTrue(Array.Exists(routes,r=>r.path.Contains(e.Id) || r.path.Contains(reverse)),e.Id);
                Assert.IsTrue(QuayRoute.CanAppend(e.Id.Substring(0,1),e.Id[1]));
                foreach(var p in e.Line.Points)
                    Assert.IsTrue(CityRoads.MapBounds.Contains(new Vector2(p.x,p.z)));
                // Exclude junction fans and ensure no new accidental crossing, even on the outer curves.
                for(float m=110;m<e.Line.Length-110;m+=10)
                {
                    var p=e.Line.At(m);
                    Assert.AreSame(e,CityRoads.Closest(p,out _),e.Id);
                    if(NightDistrict.Zone(e.Id)<6) continue;
                    foreach(var other in CityRoads.Links)
                    {
                        if(other==e || other.Line.Extent.SqrDistance(p)>32*32) continue;
                        other.Line.Nearest(p,out float d);
                        Assert.Greater(d,32*32,e.Id+" vs "+other.Id+" at "+m);
                    }
                }
            }
            Assert.Greater(km,60);
            Debug.Log($"OUTER CITY links={CityRoads.Links.Count} km={km:F3}");
        }

        [Test]
        public void NewRoutesKeepCareerAndPersonalBestsSeparate()
        {
            var p=new GarageProfile();
            var events=CityBook.Load().events;
            for(int i=12;i<events.Length;i++)
            {
                Assert.AreEqual("Quick race only",p.Lock(i));
                p=p.Record(events[i].id,110000+i);
            }
            var resume=GarageProfile.Decode(p.Encode());
            Assert.AreEqual(0,resume.PaidFinishes);
            Assert.AreEqual(0,resume.Wallet);
            Assert.AreEqual(110012,resume.Best("R13"));
            Assert.IsFalse(resume.FerryOpen);
        }

        [Test]
        public void DirectionsUseTheCorrectDeckAndEveryApproachHasAnExit()
        {
            var plan=new StreetPlan();
            foreach(var e in CityRoads.Links)
            {
                var middle=e.Line.Length*.5f;
                foreach(int sign in new[]{-1,1})
                {
                    char from=e.Id[sign>0?0:1],to=e.Other(from);
                    plan.Follow(e.Line.At(middle),e.Line.Forward(middle)*sign,'G');
                    Assert.IsTrue(plan.Path.StartsWith(""+from+to) && plan.Path.EndsWith("G"));
                    Assert.Greater(plan.Metres,0);
                    for(char goal='A';goal<=CityRoads.Last;goal++)
                    {
                        var path=CityRoads.Directions(to,goal,from);
                        Assert.AreEqual(goal,path[path.Length-1]);
                    }
                    plan.Follow(CityRoads.Node(to),Vector3.forward,to);
                    Assert.IsTrue(plan.Arrived);
                }
            }
            foreach(var pair in new[]{"DFE","GIH"})
            {
                var p=CityRoads.Node(pair[2])+Vector3.up*(pair[2]=='E'?16:-16);
                plan.Follow(p,Vector3.right,pair[2]);
                Assert.IsFalse(plan.Arrived);
                Assert.IsTrue(plan.Path.StartsWith(pair.Substring(0,2)));
            }
        }

        [Test]
        public void UpgradeLegacyProfileAndKeepQuickRacesSeparate()
        {
            var old=GarageProfile.Decode("PM1|200|1|1|2|1|199000|0|3AE59CA9");
            var p=GarageProfile.Decode(old.Encode()).Record("R06",151000);
            var decoded=GarageProfile.Decode(p.Encode());
            Assert.AreEqual(old.Wallet,decoded.Wallet);
            Assert.AreEqual(1,decoded.PaidFinishes);
            Assert.IsTrue(decoded.Tyres && decoded.FerryOpen);
            Assert.AreEqual(1,decoded.Paint);
            Assert.AreEqual(0,decoded.Best("R01"));
            Assert.AreEqual(151000,decoded.Best("R06"));
            Assert.AreSame(decoded,decoded.Record("R06",172000));
            Assert.IsNull(GarageProfile.Decode(p.Encode().Replace("R06","R02")));
        }

        [Test]
        public void RejectMalformedEvents()
        {
            var s=CityBook.Load().events[0];
            s.path="GDG"; Assert.Throws<ArgumentException>(()=>new Course(s));
            s.path="GAG"; Assert.Throws<ArgumentException>(()=>new Course(s));
            s.path="GDE"; Assert.Throws<ArgumentException>(()=>new Course(s));
            s.path="GDEHG"; s.rivals=5; Assert.Throws<ArgumentException>(()=>new Course(s));
        }

        [Test]
        public void AllEventsAcceptOnlyOrderedPassages()
        {
            var book=CityBook.Load();
            Assert.GreaterOrEqual(book.events.Length,12);
            foreach(var s in book.events)
            {
                var route=new Course(s);
                var p=new CityProgress(route);
                for(float m=1;m<route.Total+2 && !p.Done;m++)
                    p.Sample(route.At(m-1,6),route.At(m,6),m/20,.05f);
                Assert.IsTrue(p.Done,s.id+" at "+p.Distance);
                Assert.AreEqual(route.Gates*s.laps,p.Passed);
                float time=p.Finish;
                p.Sample(Vector3.zero,Vector3.one,900,1);
                Assert.AreEqual(time,p.Finish);
                Debug.Log($"CITY ROUTE {s.id} metres={route.Length:F1} gates={route.Gates}");
            }
        }

        [Test]
        public void WrongDeckReverseAndSkippedGatesCannotAdvance()
        {
            var r=new Course(CityBook.Load().events[5]);
            var p=new CityProgress(r);
            p.Sample(r.At(p.Next+1),r.At(p.Next-1),1,.1f);
            Assert.AreEqual(0,p.Passed);
            p.Sample(r.At(p.Next-1)+Vector3.up*16,r.At(p.Next+1)+Vector3.up*16,2,.1f);
            Assert.IsTrue(p.Missed);
            Assert.AreEqual(0,p.Passed);
            var at=p.Recover(0);
            p.Sample(at,r.At(60),3,.1f);
            Assert.IsTrue(p.Missed);
            Assert.AreEqual(0,p.Passed);
            Assert.AreEqual(1,p.Recoveries);
        }
    }
}
