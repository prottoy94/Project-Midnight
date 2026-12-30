using NUnit.Framework;

namespace Midnight.Tests
{
    public class CareerTests
    {
        CityBook book;
        GarageProfile p;
        [SetUp] public void Setup() { book=CityBook.Load();p=new GarageProfile(); }
        void Run(int n,int place=1,int ms=100000)
        {
            var next=p.Complete(book,n-1,p.PaidFinishes+1,place,ms);
            Assert.AreNotSame(p,next,"Unexpected lock R"+n);
            p=GarageProfile.Decode(next.Encode());
            Assert.NotNull(p);
        }

        [Test]
        public void StarterWinsWithoutTrialsOrUpgradesAndCanReplay()
        {
            foreach(int n in new[]{1,2,4,5,7,8,10,11,12}) Run(n);
            Assert.IsTrue(p.Champion);
            Assert.AreEqual(0,p.Active);
            Assert.AreEqual(0UL,p.Build(0));
            int balance=p.Wallet;
            Run(12);
            Assert.AreEqual(balance+book.prizes[0],p.Wallet);
            Assert.IsTrue(p.Champion);
        }

        [Test]
        public void TrialThresholdsAndAlternatePaths()
        {
            Run(1,4);
            Run(2,3);
            Run(3,1,137501);
            Assert.IsFalse(p.Qualified(2));
            Assert.IsNotEmpty(p.Lock(3));
            Run(3,1,137500);
            Assert.IsTrue(p.Qualified(2));
            Run(4,2);
            Assert.IsNotEmpty(p.Lock(4));
            Run(4);
            Run(5,2);Run(6,1,151000);Run(8);
            Run(9,1,170000);Run(11,3);Run(12);
            Assert.IsTrue(p.Champion);
            Assert.IsFalse(p.Completed(6));
        }

        [Test]
        public void RepeatedLossesAndCosmeticsNeverLockProgress()
        {
            for(int i=0;i<4;i++) Run(1,4);
            Assert.AreEqual(2400,p.Wallet);
            Assert.IsNotEmpty(p.Lock(3));
            p=p.Fit(GarageBook.Wheels,2).Fit(GarageBook.Glow,2).Fit(GarageBook.Aero,1);
            Assert.AreEqual(1200,p.Wallet);
            Assert.AreSame(p,p.SelectCar(2));
            Assert.AreSame(p,p.Fit(GarageBook.Engine,2));
            Run(1,2);Run(2,2);Run(4);
            Assert.IsEmpty(p.Lock(4));
        }

        [Test]
        public void OneClearPerEventAndNoDuplicatePayments()
        {
            Run(1);
            int wallet=p.Wallet;
            Assert.AreSame(p,p.Complete(book,0,1,1,90000));
            Assert.AreSame(p,p.Complete(book,3,2,1,90000));
            Run(1);
            Assert.AreEqual(wallet+900,p.Wallet);
            Assert.AreEqual(1,p.Marks(0));
            var quick=p.Record("R12",123456);
            Assert.AreEqual(p.Wallet,quick.Wallet);
            Assert.IsFalse(quick.Champion);
            Assert.AreEqual(2,quick.PaidFinishes);
        }

        [Test]
        public void PartsArePerCarAndCanBeRemovedAndRefittedFree()
        {
            Run(1);Run(2);Run(4);Run(5);
            p=p.Fit(GarageBook.Engine,1);
            ulong original=p.Build(0);
            float torque=new CarTune(0,original).Torque;
            int wallet=p.Wallet;
            for(int k=0;k<10;k++) p=p.Fit(GarageBook.Engine,0).Fit(GarageBook.Engine,1);
            Assert.AreEqual(wallet,p.Wallet);
            Assert.AreEqual(torque,new CarTune(0,p.Build(0)).Torque);
            p=p.SelectCar(1);
            Assert.AreEqual(1,p.Active);
            Assert.AreEqual(0UL,p.Build(1));
            p=p.Fit(GarageBook.Aero,1);
            Assert.IsTrue(p.Has(1,GarageBook.Aero,1));
            Assert.IsFalse(p.Has(0,GarageBook.Aero,1));
            int cash=p.Wallet;
            p=GarageProfile.Decode(p.Encode()).SelectCar(0);
            Assert.AreEqual(original,p.Build(0));
            Assert.AreEqual(cash,p.SelectCar(1).Wallet);
        }

        [Test]
        public void RecommendationAdvancesPastOptionalRoutesAndBackToMissedMarks()
        {
            Assert.AreEqual(0,p.Recommended());
            foreach(int n in new[]{1,2,4,5,7,8,10,11,12}) Run(n);
            Assert.AreEqual(2,p.Recommended());
            Run(3); Run(6); Run(9);
            Assert.AreEqual(11,p.Recommended());
        }

        [Test]
        public void EverySupportedPartRestoresItsOriginalTune()
        {
            var catalog=GarageBook.Current;
            for(int model=0;model<catalog.cars.Length;model++)
            {
                while(p.Wallet<catalog.cars[model].price) Run(1);
                p=p.SelectCar(model);
                var stock=new CarTune(model,0);
                for(int slot=0;slot<catalog.slots.Length;slot++)
                {
                    var part=catalog.slots[slot];
                    for(int option=1;option<part.Count;option++)
                    {
                        if(!part.Fits(model,option))
                        {
                            Assert.AreSame(p,p.Fit(slot,option));
                            continue;
                        }
                        // The tall wing goes on after the splitter and comes off before it.
                        bool wing=slot==GarageBook.Aero && option==2;
                        while(p.Wallet<part.Price(option)+(wing?catalog.slots[GarageBook.Front].Price(2):0)) Run(1);
                        if(wing) p=p.Fit(GarageBook.Front,2);
                        int cash=p.Wallet-(p.Has(model,slot,option)?0:part.Price(option));
                        p=GarageProfile.Decode(p.Fit(slot,option).Encode());
                        Assert.AreEqual(cash,p.Wallet);
                        Assert.IsTrue(p.Has(model,slot,option));
                        var fitted=new CarTune(model,p.Build(model));
                        if(slot==GarageBook.Engine) Assert.Greater(fitted.Torque,stock.Torque);
                        if(slot==GarageBook.Brakes) Assert.Greater(fitted.Brake,stock.Brake);
                        if(slot==GarageBook.Tyres) Assert.Greater(fitted.Front,stock.Front);
                        if(slot==GarageBook.Springs) Assert.Greater(fitted.Spring,stock.Spring);
                        if(slot==GarageBook.Boost) Assert.Greater(fitted.BoostSeconds,0);
                        if(slot==GarageBook.Weight) Assert.Less(fitted.Mass,stock.Mass);
                        else if(slot==GarageBook.Front && option==2) Assert.Greater(fitted.PressFront,0);
                        else if(wing) Assert.Greater(fitted.PressRear,0);
                        else if(slot>=GarageBook.Paint) Assert.AreEqual(stock,fitted);
                        p=p.Fit(slot,0).Fit(slot,option).Fit(slot,0);
                        if(wing) p=p.Fit(GarageBook.Front,0);
                        Assert.AreEqual(cash,p.Wallet);
                        Assert.AreEqual(0UL,p.Build(model));
                        Assert.AreEqual(stock,new CarTune(model,p.Build(model)));
                    }
                }
            }
        }

        [Test]
        public void CityProfileKeepsBothUnlocksWithoutInferringPodiums()
        {
            var back=GarageProfile.Decode("PM2|550|2|2|3|1|249100|125700|R01:249100,R06:146000|BF4A66AD");
            Assert.IsTrue(back.FerryOpen && back.Completed(1) && back.Tyres);
            Assert.IsFalse(back.Qualified(0));
            Assert.IsNotEmpty(back.Lock(3));
            Assert.IsFalse(back.Completed(5));
            Assert.AreEqual(146000,back.Best("R06"));
            Assert.AreEqual(2,back.Paint);
            Assert.AreEqual(550,GarageProfile.Decode(back.Encode()).Wallet);
        }
    }
}
