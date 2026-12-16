using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class QuayTests
    {
        static Course Event(int i=0)=>QuayRoute.Validate(CityBook.Load().events[i]);
        static void Travel(CityProgress p,int from,int end)
        {
            for(int m=from;m<end;m++) p.Sample(p.Route.At(m),p.Route.At(m+1),(m+1)*.05f,.05f);
        }

        [Test]
        public void CircuitClosesWithNoGaps()
        {
            foreach(var spec in CityBook.Load().events)
            {
                var r=QuayRoute.Validate(spec);
                if(!r.Circuit) continue;
                Assert.Less(Vector3.Distance(r.Line.At(0),r.Line.At(r.Length)),.02);
                Assert.Less(Vector3.Angle(r.Line.Forward(0),r.Line.Forward(r.Length)),.5);
            }
        }

        [Test]
        public void RequiresTwoLegalLapsAndFinishesOnce()
        {
            var r=Event();
            var a=new CityProgress(r);
            int halfway=Mathf.CeilToInt(r.Length);
            Travel(a,0,halfway+1);
            Assert.AreEqual(2,a.Lap);
            Assert.IsFalse(a.Done);
            Travel(a,halfway+1,halfway*2+3);
            Assert.IsTrue(a.Done);
            Assert.AreEqual(2*r.Gates,a.Passed);
            Assert.AreEqual(r.Total/20,a.Finish,.01);
        }

        [Test]
        public void WrongDirectionSkippedAndOutsideGatesDoNotCount()
        {
            var r=Event();
            var a=new CityProgress(r);
            a.Sample(r.At(26),r.At(24),1,.05f);
            a.Sample(r.At(24,15),r.At(26,15),2,.05f);
            a.Sample(r.At(49),r.At(51),3,.05f);
            Assert.AreEqual(0,a.Passed);
            Assert.IsTrue(a.Missed);
            a.Recover(0);
            a.Sample(r.At(24),r.At(26),4,.05f);
            a.Sample(r.At(24),r.At(26),5,.05f);
            Assert.AreEqual(1,a.Passed);
        }

        [Test]
        public void RecoveryAtFinishCannotWin()
        {
            var r=Event();
            var a=new CityProgress(r);
            Travel(a,0,Mathf.FloorToInt(r.Total)-2);
            var spawn=a.Recover(-3);
            Assert.AreEqual(2*r.Gates-1,a.Passed);
            Assert.Less(Vector3.Distance(spawn,r.At(r.Total-r.Step,-3)),.01);
            Assert.IsFalse(a.Done);
        }

        [Test]
        public void StandingsUseLegalDistanceThenFinishTime()
        {
            var r=Event();
            var a=new CityProgress(r);var b=new CityProgress(r);
            Travel(a,0,53);Travel(b,0,46);
            Assert.IsTrue(a.AheadOf(b));
            Travel(b,46,Mathf.CeilToInt(r.Total)+1);
            Assert.IsTrue(b.AheadOf(a));
            Assert.IsFalse(a.AheadOf(b));
        }

        [Test]
        public void SprintUsesSharedPierInReverse()
        {
            var a=Event(0);var b=Event(1);
            var link=CityRoads.Between('G','H');
            var p=link.Line.At(440);
            a.Line.Nearest(p,out float x);b.Line.Nearest(p,out float y);
            Assert.Less(x+y,.01f);
            Assert.IsFalse(b.Circuit);
        }

        [Test]
        public void SimulateEveryRivalLine()
        {
            foreach(var spec in CityBook.Load().events)
            {
                var route=QuayRoute.Validate(spec);
                if(!route.Trial) foreach(float lane in new[]{2.8f,-7.3f,7.3f})
                    Assert.Greater(QuayRoute.Simulate(route,lane,.95f),0);
            }
        }

        [Test]
        public void SimulateEveryDriverLine()
        {
            foreach(var spec in CityBook.Load().events)
                Assert.Greater(QuayRoute.Simulate(QuayRoute.Validate(spec),-2.8f),0);
        }
    }
}
