using System;
using NUnit.Framework;

namespace Midnight.Tests
{
    public class QuayTests
    {
        static void Travel(LapProgress racer,int from,int until)
        {
            for(int d=from;d<until;d++)
                racer.Sample(QuayRoute.At(d),QuayRoute.At(d+1),(d+1)*.05f,.05f);
        }

        [Test]
        public void CircuitClosesWithNoGaps()
        {
            for (int m=0;m<3200;m++)
            {
                var a=QuayRoute.At(m);
                var b=QuayRoute.At(m+1);
                Assert.AreEqual(1f,a.Along(b.X,b.Z),.002f);
                Assert.Less(Math.Abs(a.Across(b.X,b.Z)),.009f);
            }
            Assert.AreEqual(QuayRoute.At(0).X,QuayRoute.At(3200).X);
            Assert.AreEqual(QuayRoute.At(0).Z,QuayRoute.At(3200).Z);
        }

        [Test]
        public void RequiresTwoLegalLapsAndFinishesOnce()
        {
            var a=new LapProgress();
            Travel(a,0,3201);
            Assert.AreEqual(2,a.Lap);
            Assert.IsFalse(a.Done);
            Travel(a,3201,6402);
            Assert.IsTrue(a.Done);
            Assert.AreEqual(320,a.Finish,.001);
            Travel(a,6402,6440);
            Assert.AreEqual(256,a.Passed);
            Assert.AreEqual(320,a.Finish,.001);
        }

        [Test]
        public void WrongDirectionSkippedAndOutsideGatesDoNotCount()
        {
            var a=new LapProgress();
            a.Sample(QuayRoute.At(26),QuayRoute.At(24),1,.05f);
            a.Sample(QuayRoute.At(24).Lane(14),QuayRoute.At(26).Lane(14),2,.05f);
            a.Sample(QuayRoute.At(49),QuayRoute.At(51),3,.05f);
            Assert.AreEqual(0,a.Passed);
            Assert.IsTrue(a.Missed);
            a.Recover(0);
            a.Sample(QuayRoute.At(24),QuayRoute.At(26),4,.05f);
            a.Sample(QuayRoute.At(24),QuayRoute.At(26),5,.05f);
            Assert.AreEqual(1,a.Passed);
        }

        [Test]
        public void RecoveryAtFinishCannotWin()
        {
            var a=new LapProgress();
            Travel(a,0,6398);
            var spawn=a.Recover(-3);
            Assert.AreEqual(255,a.Passed);
            Assert.AreEqual(6375,a.Distance);
            a.Sample(spawn,QuayRoute.At(6401),321,.05f);
            Assert.IsFalse(a.Done);
            Assert.AreEqual(1,a.Recoveries);
        }

        [Test]
        public void StandingsUseLegalDistanceThenFinishTime()
        {
            var a=new LapProgress(); var b=new LapProgress();
            Travel(a,0,103); Travel(b,0,109);
            Assert.IsTrue(b.AheadOf(a));
            Travel(a,103,6401);
            Assert.IsTrue(a.AheadOf(b));
            Travel(b,109,6399);
            b.Sample(QuayRoute.At(6399),QuayRoute.At(6401),322,.1f);
            Assert.IsTrue(a.AheadOf(b));
        }

        [Test]
        public void SprintReusesTwoLinksAndTerminatesAtThePier()
        {
            var racer=new LapProgress(true);
            for(int m=0;m<3600;m++)
            {
                var a=QuayRoute.Point(m,true);
                var b=QuayRoute.Point(m+1,true);
                Assert.AreEqual(1f,a.Along(b.X,b.Z),.002f);
                if(m<=1700)
                {
                    var shared=QuayRoute.At(3200-m);
                    Assert.AreEqual(shared.X,a.X);
                    Assert.AreEqual(shared.Z,a.Z);
                    Assert.AreEqual(-shared.FX,a.FX);
                    Assert.AreEqual(-shared.FZ,a.FZ);
                }
                Assert.IsFalse(racer.Done);
                racer.Sample(a,b,(m+1)*.05f,.05f);
            }
            Assert.IsTrue(racer.Done);
            Assert.AreEqual(144,racer.Passed);
            Assert.AreEqual(1,racer.Lap);
        }

        [Test]
        public void AllThreeLinesWorkBothWays()
        {
            foreach(bool sprint in new[]{false,true})
                foreach(float lane in new[]{3,-6,6})
                    Simulate(lane,sprint,41);
        }

        [Test]
        public void TenSteeringSimulationsCompleteWithoutReset()
        {
            // A planar bicycle model exercises the steering math only.
            // Full WheelCollider validation is a separate standalone run.
            for(int run=0;run<10;run++)
                Simulate(2.3f+.1f*run,false,44);
        }

        static void Simulate(float lane,bool sprint,float top)
        {
                const float dt=1f/60;
                var pose=QuayRoute.Point(-5,sprint).Lane(lane);
                var a=new LapProgress(sprint);
                var drive=new DriveModel();
                float speed=0, yaw=sprint?(float)Math.PI:0;
                for(int tick=1;tick<=18000 && !a.Done;tick++)
                {
                    var cmd=QuayRoute.Pursuit(pose,a.Distance,speed,lane,sprint,top);
                    drive.Step(cmd,speed,dt);
                    speed=Math.Max(0,speed+(6*drive.Drive-9*drive.Brake-.036f*speed)*dt);
                    yaw+=dt*speed*(float)Math.Tan(drive.Steering*33*Math.PI/180)/2.61f;
                    float fx=(float)Math.Sin(yaw),fz=(float)Math.Cos(yaw);
                    var next=new RoadPoint(pose.X+fx*speed*dt,pose.Z+fz*speed*dt,fx,fz);
                    a.Sample(pose,next,tick*dt,dt);
                    pose=next;
                }
                Assert.IsTrue(a.Done,"Simulation sprint="+sprint+" lane="+lane+" at "+a.Distance);
                Assert.AreEqual(0,a.Recoveries);
        }
    }
}
