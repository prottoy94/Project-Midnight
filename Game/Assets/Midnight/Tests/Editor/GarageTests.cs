using NUnit.Framework;

namespace Midnight.Tests
{
    public class GarageTests
    {
        [Test]
        public void FirstFinishPaysOnceAndUnlocksSprint()
        {
            var p=new GarageProfile();
            Assert.IsFalse(p.FerryOpen);
            Assert.AreSame(p,p.Finish(1,true,1,96000));
            p=p.Finish(1,false,4,200000);
            Assert.AreEqual(600,p.Wallet);
            Assert.IsTrue(p.FerryOpen);
            Assert.AreSame(p,p.Finish(1,false,1,180000));
            Assert.AreSame(p,p.Finish(3,true,1,90000));
            Assert.AreEqual(200000,p.CircuitMs);
        }

        [Test]
        public void TyresAreAffordableAndCannotBePurchasedTwice()
        {
            var p=new GarageProfile();
            Assert.AreSame(p,p.Buy());
            p=p.Finish(1,false,4,200000);
            var fitted=p.Buy();
            Assert.AreEqual(0,fitted.Wallet);
            Assert.IsTrue(fitted.Tyres);
            Assert.AreSame(fitted,fitted.Buy());
            Assert.IsFalse(p.Tyres);
            Assert.AreEqual(600,p.Wallet);
        }

        [Test]
        public void BothRecordsAndCustomisationSurviveRoundTrip()
        {
            var p=new GarageProfile().Finish(1,false,2,200000).Buy().Change(true).Change(false);
            p=p.Finish(2,true,1,101000).Finish(3,true,4,110000).Finish(4,false,1,180000);
            var back=GarageProfile.Decode(p.Encode());
            Assert.AreEqual(180000,back.CircuitMs);
            Assert.AreEqual(101000,back.SprintMs);
            Assert.AreEqual(2600,back.Wallet);
            Assert.AreEqual(1,back.Paint);
            Assert.AreEqual(3,back.Volume);
            Assert.IsTrue(back.Tyres);
            Assert.AreSame(back,back.Finish(4,false,1,180000));
        }

        sealed class MemoryFiles : IProfileFiles
        {
            public bool Fail;
            readonly System.Collections.Generic.Dictionary<string,string> entries=new System.Collections.Generic.Dictionary<string,string>();
            public string Get(string p)=>entries.TryGetValue(p,out var value)?value:null;
            public void Write(string p,string v)=>entries[p]=v;
            public void Swap(string temp,string dest,string backup)
            {
                if(Fail) throw new System.IO.IOException();
                if(backup!=null && Get(dest)!=null) Write(backup,Get(dest));
                Write(dest,Get(temp));
                entries.Remove(temp);
            }
        }

        [Test]
        public void InterruptedPurchaseKeepsWalletAndCorruptPrimaryUsesBackup()
        {
            var files=new MemoryFiles();
            var garage=new LocalGarage("test",files);
            Assert.IsTrue(garage.Commit(garage.Data.Finish(1,false,4,180000)));
            files.Fail=true;
            Assert.IsFalse(garage.Commit(garage.Data.Buy()));
            Assert.AreEqual(600,garage.Data.Wallet);
            Assert.IsFalse(new LocalGarage("test",files).Data.Tyres);
            files.Fail=false;
            Assert.IsTrue(garage.Commit(garage.Data.Buy()));
            Assert.IsTrue(new LocalGarage("test",files).Data.Tyres);
            files.Write("test","broken");
            garage=new LocalGarage("test",files);
            Assert.AreEqual(600,garage.Data.Wallet);
            Assert.IsTrue(garage.Commit(garage.Data.Change(true)));
            Assert.AreEqual(1,new LocalGarage("test",files).Data.Paint);
            Assert.AreEqual(600,GarageProfile.Decode(files.Get("test.bak")).Wallet);
            files.Write("test","broken");
            files.Write("test.bak","broken");
            var locked=new LocalGarage("test",files);
            Assert.IsFalse(locked.Commit(locked.Data.Change(true)));
            Assert.AreEqual("broken",files.Get("test"));
        }

        [Test]
        public void RejectsDamagedAndUnknownRecords()
        {
            var p=new GarageProfile().Finish(1,false,4,200000);
            Assert.IsNull(GarageProfile.Decode(p.Encode().Replace("600","900")));
            Assert.IsNull(GarageProfile.Decode("PM1|600"));
            Assert.IsNull(GarageProfile.Decode(p.Encode().Replace("PM1","PM2")));
        }
    }
}
