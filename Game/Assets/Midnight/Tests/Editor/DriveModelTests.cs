using NUnit.Framework;

namespace Midnight.Tests
{
    public class DriveModelTests
    {
        const float Dt = 1f/60;

        [Test]
        public void NeverAccelerateWhileBraking()
        {
            var m = new DriveModel();
            m.Step(new DriverCommand(0,1,1), 20, Dt);
            Assert.AreEqual(0, m.Drive);
            Assert.AreEqual(1, m.Brake);
        }

        [Test]
        public void MustStopBeforeReverse()
        {
            var m = new DriveModel();
            var back = new DriverCommand(0,0,1);
            for (int i=0;i<120;i++) m.Step(back,9,Dt);
            Assert.Greater(m.Gear,0);
            for (int i=0;i<15;i++) m.Step(back,0,Dt);
            Assert.Greater(m.Gear,0);
            for (int i=0;i<10;i++) m.Step(back,0,Dt);
            Assert.Less(m.Drive,0);
            m.Step(new DriverCommand(0,1,0),-5,Dt);
            Assert.AreEqual(1,m.Brake);
            m.Step(new DriverCommand(0,1,0),0,Dt);
            Assert.Greater(m.Drive,0);
        }

        [Test]
        public void SpeedReducesLockAndShiftsUp()
        {
            var m = new DriveModel();
            var cmd = new DriverCommand(1,1,0);
            for (int i=0;i<60;i++) m.Step(cmd,0,Dt);
            Assert.AreEqual(1f,m.Steering,.001f);
            for (int i=0;i<60;i++) m.Step(cmd,45,Dt);
            Assert.Less(m.Steering,.3f);
            Assert.AreEqual(5,m.Gear);
        }
    }
}
