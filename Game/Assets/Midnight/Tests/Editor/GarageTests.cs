using NUnit.Framework;

namespace Midnight.Tests
{
    public class GarageTests
    {
        CityBook book;
        [SetUp] public void Load()=>book=CityBook.Load();
        [Test]
        public void FirstFinishPaysOnceAndUnlocksSprint()
        {
            var p=new GarageProfile();
            Assert.IsFalse(p.FerryOpen);
            Assert.AreSame(p,p.Complete(book,1,1,1,96000));
            p=p.Complete(book,0,1,4,200000);
            Assert.AreEqual(600,p.Wallet);
            Assert.IsTrue(p.FerryOpen);
            Assert.AreSame(p,p.Complete(book,0,1,1,180000));
            Assert.AreSame(p,p.Complete(book,1,3,1,90000));
            Assert.AreEqual(200000,p.CircuitMs);
        }

        [Test]
        public void TyresAreAffordableAndCannotBePurchasedTwice()
        {
            var p=new GarageProfile();
            Assert.AreSame(p,p.Fit(GarageBook.Tyres,1));
            p=p.Complete(book,0,1,4,200000);
            var fitted=p.Fit(GarageBook.Tyres,1);
            Assert.AreEqual(0,fitted.Wallet);
            Assert.IsTrue(fitted.Tyres);
            Assert.AreSame(fitted,fitted.Fit(GarageBook.Tyres,1));
            Assert.IsFalse(p.Tyres);
            Assert.AreEqual(600,p.Wallet);
        }

        [Test]
        public void BothRecordsAndCustomisationSurviveRoundTrip()
        {
            var p=new GarageProfile().Complete(book,0,1,2,200000).Fit(GarageBook.Tyres,1).Fit(GarageBook.Paint,1).ChangeVolume();
            p=p.Complete(book,1,2,1,101000).Complete(book,1,3,4,110000).Complete(book,0,4,1,180000);
            var back=GarageProfile.Decode(p.Encode());
            Assert.AreEqual(180000,back.CircuitMs);
            Assert.AreEqual(101000,back.SprintMs);
            Assert.AreEqual(3200,back.Wallet);
            Assert.AreEqual(1,back.Paint);
            Assert.AreEqual(3,back.Volume);
            Assert.IsTrue(back.Tyres);
            Assert.AreSame(back,back.Complete(book,0,4,1,180000));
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
            Assert.IsTrue(garage.Commit(garage.Data.Complete(book,0,1,4,180000)));
            files.Fail=true;
            Assert.IsFalse(garage.Commit(garage.Data.Fit(GarageBook.Tyres,1)));
            Assert.AreEqual(600,garage.Data.Wallet);
            Assert.IsFalse(new LocalGarage("test",files).Data.Tyres);
            files.Fail=false;
            Assert.IsTrue(garage.Commit(garage.Data.Fit(GarageBook.Tyres,1)));
            Assert.IsTrue(new LocalGarage("test",files).Data.Tyres);
            files.Write("test","broken");
            garage=new LocalGarage("test",files);
            Assert.AreEqual(600,garage.Data.Wallet);
            Assert.IsTrue(garage.Commit(garage.Data.Fit(GarageBook.Paint,1)));
            Assert.AreEqual(1,new LocalGarage("test",files).Data.Paint);
            Assert.AreEqual(600,GarageProfile.Decode(files.Get("test.bak")).Wallet);
            files.Write("test","broken");
            files.Write("test.bak","broken");
            var locked=new LocalGarage("test",files);
            Assert.IsFalse(locked.Commit(locked.Data.Fit(GarageBook.Paint,1)));
            Assert.AreEqual("broken",files.Get("test"));
        }

        [Test]
        public void RejectsDamagedAndUnknownRecords()
        {
            var p=new GarageProfile().Complete(book,0,1,4,200000);
            Assert.IsNull(GarageProfile.Decode(p.Encode().Replace("600","900")));
            Assert.IsNull(GarageProfile.Decode("PM1|600"));
            Assert.IsNull(GarageProfile.Decode(p.Encode().Replace("PM3","PM4")));
        }
    }
}
