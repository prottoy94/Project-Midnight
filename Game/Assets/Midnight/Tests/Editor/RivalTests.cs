using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    // Race rules, duels, the nine rivals and the speed cameras.
    public class RivalTests
    {
        const float Dt=.02f;

        static EventSpec Spec(string path,string format,string rule,int laps,int rivals,float gold=0)
        {
            var spec=new EventSpec{id="T1",title="Test",path=path,format=format,rule=rule,laps=laps,rivals=rivals,gold=gold};
            spec.Forecast();
            return spec;
        }

        // Moves points along the middle of the route at steady speeds and lets the judge watch.
        sealed class Heat
        {
            public readonly Course Course;
            public readonly CityProgress[] Cars;
            public readonly Contest Contest;
            public readonly float[] Speeds;
            readonly float[] at;
            public float Clock;
            public readonly List<int> Out=new List<int>();
            public float Granted;

            public Heat(EventSpec spec,params float[] speeds)
            {
                Course=QuayRoute.Validate(spec);
                Speeds=speeds;
                Cars=speeds.Select(_=>new CityProgress(Course)).ToArray();
                at=speeds.Select((_,i)=>-5f-i*.5f).ToArray();
                Contest=new Contest(Course,Cars);
            }
            public bool Step()
            {
                Clock+=Dt;
                for(int i=0;i<Cars.Length;i++)
                {
                    if(Cars[i].Done || Contest.Gone(i)>0) continue;
                    var from=Course.At(at[i]);
                    at[i]+=Speeds[i]*Dt;
                    Cars[i].Sample(from,Course.At(at[i]),Clock,Dt);
                    Assert.IsFalse(Cars[i].Missed,"car "+i+" at "+at[i]);
                }
                Contest.Step(Clock,Dt,Speeds);
                Granted+=Contest.Added;
                if(Contest.Fallen>=0) Out.Add(Contest.Fallen);
                return !Contest.Over;
            }
            public Heat Run() { for(int n=0;n<60000 && Step();n++) { } Assert.IsTrue(Contest.Over,"no end");return this; }
        }

        [Test]
        public void KnockoutSendsTheLastCarHomeAfterEveryLap()
        {
            var heat=new Heat(Spec("1231","Circuit","Knockout",3,3),40,38,34,36).Run();
            CollectionAssert.AreEqual(new[]{2,3},heat.Out.Take(2));
            Assert.AreEqual(1,heat.Contest.Gone(2));
            Assert.AreEqual(2,heat.Contest.Gone(3));
            Assert.IsTrue(heat.Contest.Cleared);
            Assert.AreEqual(1,heat.Contest.Place);
            Assert.IsTrue(heat.Contest.Ahead(3,2),"who stayed longer ranks higher");
        }

        [Test]
        public void KnockoutEndsForAPlayerWhoIsLast()
        {
            var heat=new Heat(Spec("1231","Circuit","Knockout",3,3),30,38,34,36).Run();
            Assert.IsFalse(heat.Contest.Cleared);
            Assert.AreEqual(4,heat.Contest.Place);
            Assert.AreEqual(1,heat.Contest.Gone(0));
            Assert.IsFalse(heat.Cars[0].Done);
            // Second to last leaves one lap later, one place higher.
            heat=new Heat(Spec("1231","Circuit","Knockout",3,3),35,38,34,36).Run();
            Assert.AreEqual(3,heat.Contest.Place);
            Assert.AreEqual(2,heat.Contest.Gone(0));
        }

        [Test]
        public void KnockoutLastLapIsADuel()
        {
            var heat=new Heat(Spec("1231","Circuit","Knockout",3,3),37,38,30,31).Run();
            Assert.AreEqual(2,heat.Contest.Place);
            Assert.IsFalse(heat.Contest.Cleared);
            Assert.AreEqual(3,heat.Contest.Gone(0));
        }

        [Test]
        public void CountdownAddsUpAndRunsOut()
        {
            foreach(var spec in CityBook.Load().events.Where(e=>e.Rule==RaceRule.Countdown))
            {
                var course=QuayRoute.Validate(spec);
                Assert.AreEqual(spec.gold*Course.Slack,course.Grants.Sum(),.05f,spec.id);
                Assert.IsTrue(course.Grants.All(g=>g>5),spec.id);
                float even=course.Total/spec.gold;
                // Whoever keeps the gold pace is never out of time. A slow car is, before the end.
                var fast=new Heat(spec,even*1.02f).Run();
                Assert.IsTrue(fast.Contest.Cleared,spec.id);
                Assert.Greater(fast.Contest.Left,0);
                Assert.AreEqual(course.Grants.Sum()-course.Grants[0],fast.Granted,.05f);
                var slow=new Heat(spec,even*.6f).Run();
                Assert.IsFalse(slow.Contest.Cleared,spec.id);
                Assert.AreEqual(0,slow.Contest.Left);
                Assert.IsFalse(slow.Cars[0].Done);
            }
        }

        [Test]
        public void CamerasCountOnceAndTheTotalWins()
        {
            var spec=Spec("DFRSI","Sprint","Cameras",1,2);
            var heat=new Heat(spec,40,30,41);
            while(heat.Step())
                // The first home is slow at the cameras, and still first home.
                heat.Speeds[2]=heat.Contest.Passed(2)<heat.Contest.Cameras && heat.Course.Camera(heat.Contest.Passed(2))-heat.Cars[2].Distance<30?20:60;
            Assert.AreEqual(5,heat.Contest.Cameras);
            Assert.AreEqual(5*144,heat.Contest.Score(0));
            Assert.AreEqual(5*72,heat.Contest.Score(2));
            Assert.IsTrue(heat.Cars[2].Finish<heat.Cars[0].Finish);
            Assert.AreEqual(1,heat.Contest.Place);
            Assert.IsTrue(heat.Contest.Cleared);
            // The late car had its time, no more.
            Assert.LessOrEqual(heat.Clock-heat.Cars[0].Finish,Contest.Patience+.1f);
        }

        [Test]
        public void CamerasStandApartFromBends()
        {
            foreach(var spec in CityBook.Load().events.Where(e=>e.Points))
            {
                var course=QuayRoute.Validate(spec);
                Assert.AreEqual(5,course.Cameras.Length);
                for(int i=0;i<5;i++)
                {
                    Assert.Greater(course.Cameras[i],80);
                    Assert.Less(course.Cameras[i],course.Length-80);
                    if(i>0) Assert.Greater(course.Cameras[i]-course.Cameras[i-1],200,spec.id);
                    foreach(float turn in course.Turns) Assert.Greater(Mathf.Abs(turn-course.Cameras[i]),40,spec.id+" camera "+i);
                }
            }
        }

        [Test]
        public void DuelEndsAtTheLineOrFarAhead()
        {
            var spec=Spec("ISV","Sprint","Duel",1,1);
            var heat=new Heat(spec,40,39).Run();
            Assert.IsTrue(heat.Cars[0].Done && heat.Contest.Cleared && heat.Contest.Place==1);
            heat=new Heat(spec,40,20).Run();
            Assert.IsFalse(heat.Cars[0].Done);
            Assert.IsTrue(heat.Contest.Cleared);
            Assert.GreaterOrEqual(heat.Cars[0].Distance-heat.Cars[1].Distance,Contest.Lead);
            heat=new Heat(spec,20,40).Run();
            Assert.IsFalse(heat.Contest.Cleared);
            Assert.AreEqual(2,heat.Contest.Place);
            heat=new Heat(spec,39,40).Run();
            Assert.IsFalse(heat.Contest.Cleared);
        }

        [Test]
        public void EveryRoadLeadsToADuel()
        {
            var rides=new HashSet<string>();
            foreach(var road in CityRoads.Links)
                for(int way=0;way<2;way++)
                {
                    var course=DuelRoute.Draw("Nori",road.Id[way],road.Id[1-way],road.Id[0]*31+way);
                    Assert.IsNotNull(course,road.Id);
                    Assert.AreEqual(RaceRule.Duel,course.Spec.Rule);
                    Assert.That(course.Length,Is.InRange(DuelRoute.Least-100,DuelRoute.Most+100),course.Spec.path);
                    Assert.AreEqual(course.Spec.path.Length,course.Spec.path.Distinct().Count(),course.Spec.path);
                    Assert.IsTrue(course.Spec.path.StartsWith(road.Id) || course.Spec.path.StartsWith(""+road.Id[1]+road.Id[0]));
                    rides.Add(course.Spec.path);
                }
            Assert.Greater(rides.Count,100);
            Assert.AreEqual(DuelRoute.Draw("a",'G','H',12).Spec.path,DuelRoute.Draw("b",'G','H',12).Spec.path);
        }

        [Test]
        public void RulesOnlyFitTheirKindOfRoute()
        {
            Assert.Throws<ArgumentException>(()=>new Course(Spec("1231","Circuit","Knockout",2,3)));
            Assert.Throws<ArgumentException>(()=>new Course(Spec("DFRSI","Sprint","Knockout",1,1)));
            Assert.Throws<ArgumentException>(()=>new Course(Spec("DFRSI","Sprint","Countdown",1,3)));
            Assert.Throws<ArgumentException>(()=>new Course(Spec("DFRSI","Trial","Cameras",1,0,100)));
            Assert.Throws<ArgumentException>(()=>new Course(Spec("DFRSI","Sprint","Duel",1,2)));
            Assert.Catch(()=>Spec("DFRSI","Sprint","Backwards",1,3));
            var events=CityBook.Load().events;
            Assert.IsTrue(events.Take(12).All(e=>e.Rule==RaceRule.Race),"the career keeps its rules");
            foreach(var rule in new[]{RaceRule.Knockout,RaceRule.Countdown,RaceRule.Cameras}) Assert.AreEqual(2,events.Count(e=>e.Rule==rule));
            Assert.AreEqual(0,events.Count(e=>e.Rule==RaceRule.Duel));
        }

        [Test]
        public void RivalsDriveBuildsThatThePlayerCouldOwn()
        {
            var all=StreetRival.All;
            var book=GarageBook.Current;
            Assert.AreEqual(9,all.Length);
            Assert.AreEqual(9,all.Select(r=>r.Record).Distinct().Count());
            CollectionAssert.AreEquivalent(Enumerable.Range(0,book.cars.Length),all.Select(r=>r.Car).Distinct(),"every car is about");
            for(int i=0;i<9;i++)
            {
                Assert.AreEqual(book.crews[i/3],all[i].Crew);
                Assert.That(all[i].Level,Is.InRange(1,3));
                Assert.IsTrue(ColorUtility.TryParseHtmlString("#"+all[i].Tone,out _));
                for(int slot=0;slot<book.slots.Length;slot++)
                    Assert.Less(GarageBook.Level(all[i].Build,slot),book.slots[slot].Count,all[i].Name+" slot "+slot);
            }
            for(int level=1;level<3;level++)
                Assert.Less(all.Where(r=>r.Level==level).Average(r=>r.Top),all.Where(r=>r.Level==level+1).Average(r=>r.Top));
        }

        [Test]
        public void SpeedCamerasSeeCarsOnTheirRoadOnly()
        {
            var all=SpeedCamera.All;
            Assert.AreEqual(12,all.Length);
            Assert.AreEqual(12,all.Select(c=>c.Record).Distinct().Count());
            foreach(var camera in all)
            {
                Assert.That(camera.Along,Is.InRange(120,camera.Road.Line.Length-120),camera.Name);
                Assert.IsFalse(CityPlaces.All.Any(p=>(p.At-camera.At).magnitude<60),camera.Name+" stands in a place");
                Assert.IsTrue(camera.Between(camera.At-camera.Way,camera.At+camera.Way));
                Assert.IsTrue(camera.Between(camera.At+camera.Way,camera.At-camera.Way));
                Assert.IsFalse(camera.Between(camera.At+camera.Way,camera.At+camera.Way*2));
                var side=Vector3.Cross(Vector3.up,camera.Way).normalized*(camera.Half+4);
                Assert.IsFalse(camera.Between(camera.At+side-camera.Way,camera.At+side+camera.Way));
                Assert.IsFalse(camera.Between(camera.At+Vector3.up*16-camera.Way,camera.At+Vector3.up*16+camera.Way));
            }
            Assert.AreEqual(0,SpeedCamera.Stars(109));
            Assert.AreEqual(1,SpeedCamera.Stars(110));
            Assert.AreEqual(3,SpeedCamera.Stars(170));
        }

        [Test]
        public void ScoresOnlyRiseAndLeaveTheCareerAlone()
        {
            var fresh=new GarageProfile();
            var data=fresh.Raise("cam-sky",150);
            Assert.AreEqual(150,data.Best("cam-sky"));
            Assert.AreEqual(150,data.Raise("cam-sky",120).Best("cam-sky"));
            Assert.AreEqual(161,data.Raise("cam-sky",161).Best("cam-sky"));
            Assert.AreEqual(fresh.Wallet,data.Wallet);
            Assert.AreEqual(fresh.PaidFinishes,data.PaidFinishes);
            var spec=CityBook.Load().events.First(e=>e.Points);
            Assert.AreEqual(700,data.Raise(spec.RecordKey,700).Best(spec.RecordKey));
        }
    }
}
