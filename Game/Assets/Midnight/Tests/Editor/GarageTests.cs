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
            Assert.IsNull(GarageProfile.Decode(p.Encode().Replace("PM4","PM5")));
        }

        // Real files from the builds before the new parts. Everything a driver owned must still be there.
        const string Third="PM3|6840|13|3|2|7|4095|4095|4095|250944|128149|0|262144|1070337|0|262144|1070337|R01-M1:250944,R02:128149,R03:106004,R04-M1:383978,R05:155473,R06:141880,R07-M1:315286,R08-M1:130571,R09:149293,R10-M1:426153,R11:378353,R12-M1:553570|A0E1680F";
        [Test]
        public void ThirdProfileKeepsCarsPartsAndRecords()
        {
            var p=GarageProfile.Decode(Third);
            Assert.NotNull(p);
            Assert.AreEqual(6840,p.Wallet);
            Assert.AreEqual(2,p.Active);
            Assert.AreEqual(3,p.Owned);
            Assert.IsTrue(p.Champion);
            Assert.AreEqual(553570,p.Best("R12-M1"));
            Assert.AreEqual(0UL,p.Build(0));
            // The old rear kit came with a front blade, so the car keeps both and looks the same.
            for(int car=1;car<3;car++)
                foreach(int slot in new[]{GarageBook.Aero,GarageBook.Front})
                {
                    Assert.AreEqual(1,GarageBook.Level(p.Build(car),slot));
                    Assert.IsTrue(p.Has(car,slot,1));
                    Assert.IsFalse(p.Has(car,slot,2));
                }
            ulong sumit=p.Build(2);
            foreach(int slot in new[]{GarageBook.Tyres,GarageBook.Boost,GarageBook.Paint,GarageBook.Wheels,GarageBook.Glow})
                Assert.AreEqual(1,GarageBook.Level(sumit,slot),"slot "+slot);
            foreach(int slot in new[]{GarageBook.Brakes,GarageBook.Engine,GarageBook.Springs,GarageBook.Weight,GarageBook.Finish,GarageBook.Rims})
                Assert.AreEqual(0,GarageBook.Level(sumit,slot),"slot "+slot);
            // The new file reads back the same, and the old one is not written again.
            string text=p.Encode();
            StringAssert.StartsWith("PM4|",text);
            Assert.AreEqual(text,GarageProfile.Decode(text).Encode());
            Assert.AreEqual(p.Wallet-1500,p.SelectCar(3).Wallet);
        }

        [Test]
        public void FreshThirdProfileStillOpens()
        {
            var p=GarageProfile.Decode("PM3|0|0|2|0|1|0|0|0|0|0|0|0|0|0|0|0|R01-M1:250945,R03:106004,R18:290585|08457F4D");
            Assert.NotNull(p);
            Assert.AreEqual(1,p.Owned);
            Assert.AreEqual(290585,p.Best("R18"));
        }

        static string Sealed(string body)
        {
            uint hash=2166136261;
            foreach(char c in body) hash=unchecked((hash^c)*16777619);
            return body+"|"+hash.ToString("X8");
        }
        [TestCase("",true)]
        [TestCase("0.1.2",true)]
        [TestCase("0.2.2",false,Description="fitted without being bought")]
        [TestCase("0.1.3",false,Description="stock is never bought")]
        [TestCase("0.0.8",false,Description="no such option")]
        [TestCase("5.1.2,0.1.2",false,Description="out of order")]
        [TestCase("16.1.2",false,Description="no such part")]
        [TestCase("8.2.4",false,Description="track wing without the splitter")]
        [TestCase("8.2.4,11.2.4",true)]
        [TestCase("10.1.2",false,Description="its own wheels")]
        [TestCase("1.2.4,10.8.256",false,Description="race brakes behind deep dish wheels")]
        public void PartsInAFileFollowTheRules(string parts,bool good)=>
            Assert.AreEqual(good,GarageProfile.Decode(Sealed("PM4|0|0|2|0|1|0|0|0|0|0|"+parts+"||||||"))!=null);

        [Test]
        public void PartsThatNeedEachOtherSayWhy()
        {
            var p=GarageProfile.Decode(Third);
            Assert.AreSame(p,p.Fit(GarageBook.Aero,2));
            Assert.IsNotEmpty(GarageBook.Blocked(p.Build(2),GarageBook.Aero,2));
            p=p.Fit(GarageBook.Front,2).Fit(GarageBook.Aero,2);
            Assert.AreEqual(2,GarageBook.Level(p.Build(2),GarageBook.Aero));
            Assert.AreSame(p,p.Fit(GarageBook.Front,1));
            Assert.AreSame(p,p.Fit(GarageBook.Front,0));
            p=p.Fit(GarageBook.Aero,0).Fit(GarageBook.Front,0);
            Assert.AreEqual(0,GarageBook.Level(p.Build(2),GarageBook.Front));
            // The wrong wheels leave no room for the big brakes, in either order.
            var brakes=p.Fit(GarageBook.Brakes,2);
            Assert.AreSame(brakes,brakes.Fit(GarageBook.Rims,8));
            var dish=p.Fit(GarageBook.Rims,8);
            Assert.AreNotSame(p,dish);
            Assert.AreSame(dish,dish.Fit(GarageBook.Brakes,2));
            foreach(int car in new[]{0,1,2,3,4,5})
            {
                Assert.IsFalse(GarageBook.Fits(car,GarageBook.Rims,car+1),"its own wheels are the original ones");
                Assert.AreEqual(car,GarageBook.Rim(car,0));
            }
        }

        [Test]
        public void OnlyTheLargeBladesPressTheCarDown()
        {
            for(int car=0;car<GarageBook.Fleet;car++)
            {
                var stock=new CarTune(car,0);
                Assert.AreEqual(0,stock.PressFront+stock.PressRear+stock.Drag);
                Assert.AreEqual(GarageBook.Current.cars[car].mass,stock.Mass);
                ulong slim=GarageBook.With(GarageBook.With(0,GarageBook.Front,1),GarageBook.Aero,1);
                Assert.AreEqual(stock,new CarTune(car,slim));
                var track=new CarTune(car,GarageBook.With(GarageBook.With(0,GarageBook.Front,2),GarageBook.Aero,2));
                Assert.That(track.Downforce,Is.InRange(150,300));
                // Both ends gain about the same, so the balance stays.
                Assert.That(track.PressRear/track.PressFront,Is.InRange(.9f,1.3f));
            }
        }
    }
}
