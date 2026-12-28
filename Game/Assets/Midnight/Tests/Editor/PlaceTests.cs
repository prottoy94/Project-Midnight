using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public sealed class PlaceTests
    {
        static List<CityPlace> Places=>CityPlaces.All;
        static float Bearing(Vector3 v)=>Mathf.Repeat(Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,360);

        [Test]
        public void EveryRaceStartsOnTheStreetAndAtAMeet()
        {
            var events=CityBook.Load().events;
            foreach(var kind in new[]{PlaceKind.Start,PlaceKind.Meet})
            {
                var all=Places.Where(p=>p.Kind==kind).SelectMany(p=>p.Events).ToArray();
                Assert.AreEqual(events.Length,all.Length,kind.ToString());
                CollectionAssert.AreEquivalent(Enumerable.Range(0,events.Length),all);
            }
            Assert.AreEqual(Places.Count,Places.Select(p=>p.Id).Distinct().Count());
            foreach(var place in Places.Where(p=>p.Kind==PlaceKind.Start))
                foreach(int race in place.Events)
                {
                    // The posts stand exactly where the race begins, and face the same way.
                    var course=QuayRoute.Validate(events[race]);
                    Assert.Less(Vector3.Distance(course.Line.At(0),place.At),.6f,events[race].id);
                    Assert.Greater(Vector3.Dot(course.Forward(0),place.Face),.99f,events[race].id);
                    // The grid of the race lies inside the place, so the card is up when a driver lines up.
                    foreach(float lane in new[]{-2.8f,2.8f}) Assert.IsTrue(place.Holds(course.At(-5,course.RacingLane(-5,lane))),events[race].id);
                }
        }

        [Test]
        public void ShopsCoverEveryPartOnce()
        {
            var parts=Places.Where(p=>p.Kind==PlaceKind.Shop).SelectMany(p=>p.Slots).OrderBy(x=>x).ToArray();
            CollectionAssert.AreEqual(Enumerable.Range(0,GarageBook.Aero+1),parts);
            foreach(var place in Places.Where(p=>p.Kind!=PlaceKind.Start))
            {
                // The city's own signs carry capitals only.
                StringAssert.IsMatch("^[A-Z ]+$",place.Name.ToUpperInvariant());
                Assert.IsNotEmpty(place.Hint);
                Assert.AreEqual(-1,place.Record.IndexOfAny(new[]{'|',',',':'}));
            }
        }

        [Test]
        public void PlacesStandClearOfExitsAndTraffic()
        {
            var roads=TrafficRoads.Get();
            foreach(var place in Places.Where(p=>p.Kind!=PlaceKind.Start))
            {
                var centre=CityRoads.Node(place.Node);
                float half=place.Kind==PlaceKind.Meet?14.6f:8.7f,mine=Bearing(place.At-centre);
                foreach(var road in CityRoads.Links.Where(e=>e.Id.Contains(place.Node)))
                {
                    var exit=road.From(place.Node,95);
                    var side=Vector3.Cross(Vector3.up,place.Face);
                    float across=Vector3.Dot(exit-place.At,side),deep=Vector3.Dot(exit-place.At,place.Face);
                    bool behind=deep>20;
                    Assert.IsTrue(behind || Mathf.Abs(across)>half+MarketRoad.Width(road,95),$"{place.Id} beside {road.Id}: {across:F0} {deep:F0} at {mine:F0}");
                }
                // Nobody drives through a parked car or a wall.
                foreach(var way in roads.Ways.Where(w=>w.Start==place.Node || w.End==place.Node))
                    foreach(var move in way.Out)
                        for(float s=0;s<move.Length;s+=2)
                        {
                            var d=move.At(s)-place.At;d.y=0;
                            if(d.magnitude>40) continue;
                            Assert.Greater(Vector3.Dot(d,place.Face),7.5f,place.Id+" in the way of "+way.Start+way.End);
                        }
            }
            // Two places never share a junction, and the garage keeps its own.
            var nodes=Places.Where(p=>p.Kind!=PlaceKind.Start).Select(p=>p.Node).ToArray();
            Assert.AreEqual(nodes.Length,nodes.Distinct().Count());
            Assert.IsFalse(nodes.Contains('G') || nodes.Contains('D'));
        }

        [Test]
        public void RoutesReachEveryPlaceFromEverywhere()
        {
            var plan=new StreetPlan();
            foreach(var place in Places)
                foreach(var e in CityRoads.Links)
                    foreach(int sign in new[]{-1,1})
                    {
                        float m=e.Line.Length*.5f;
                        plan.Follow(e.Line.At(m),e.Line.Forward(m)*sign,place.Goal);
                        string path=plan.Path,where=place.Id+" from "+e.Id+sign;
                        Assert.IsTrue(path[0]==e.Id[sign>0?0:1] && path[1]==e.Id[sign>0?1:0],where);
                        for(int i=2;i<path.Length;i++) Assert.IsTrue(CityRoads.Legal(path[i-2],path[i-1],path[i]),where+" "+path);
                        if(place.Road==null) Assert.AreEqual(place.Node,path[path.Length-1],where);
                        else if(path.Length>2 || e!=place.Road)
                            Assert.AreSame(place.Road,CityRoads.Between(path[path.Length-2],path[path.Length-1]),where);
                        Assert.Greater(plan.Metres,0,where);
                    }
        }

        [Test]
        public void DistanceFallsUntilTheCarArrives()
        {
            var plan=new StreetPlan();
            foreach(var place in Places.Where(p=>p.Kind==PlaceKind.Start))
            {
                var line=place.Road.Line;
                foreach(int sign in new[]{-1,1})
                {
                    float last=float.MaxValue;
                    bool there=false;
                    for(float back=240;back>=0;back-=20)
                    {
                        float m=place.Along-back*sign;
                        if(m<104 || m>line.Length-104) continue;
                        plan.Follow(line.At(m),line.Forward(m)*sign,place.Goal);
                        Assert.Less(plan.Metres,last,place.Id);
                        Assert.AreEqual(back<22,plan.Arrived,place.Id+" at "+back);
                        last=plan.Metres;there=plan.Arrived;
                    }
                    Assert.IsTrue(there,place.Id);
                    // Past it, facing away: the sign asks for a turn, and the distance is honest.
                    float past=place.Along+60*sign;
                    if(past<104 || past>line.Length-104) continue;
                    plan.Follow(line.At(past),line.Forward(past)*sign,place.Goal);
                    Assert.IsFalse(plan.Arrived);
                }
            }
            foreach(var place in Places.Where(p=>p.Kind!=PlaceKind.Start))
            {
                plan.Follow(place.At+place.Face*60,-place.Face,place.Goal);
                Assert.IsTrue(plan.Beside && !plan.Arrived,place.Id);
                Assert.AreEqual(60,plan.Metres,1);
                plan.Follow(place.At+place.Face*3,-place.Face,place.Goal);
                Assert.IsTrue(plan.Arrived,place.Id);
            }
        }

        [Test]
        public void FindsStayInTheSave()
        {
            var fresh=GarageProfile.Decode(new GarageProfile().Encode());
            foreach(var place in Places)
            {
                if(place.Kind==PlaceKind.Start) continue;
                Assert.AreEqual(0,fresh.Best(place.Record));
                fresh=fresh.Record(place.Record,1);
            }
            var again=GarageProfile.Decode(fresh.Encode());
            foreach(var place in Places.Where(p=>p.Kind!=PlaceKind.Start)) Assert.AreEqual(1,again.Best(place.Record),place.Id);
            Assert.AreEqual(fresh.Wallet,again.Wallet);
            Assert.AreEqual(0,again.PaidFinishes);
        }
    }
}
