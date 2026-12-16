using System;
using UnityEngine;

namespace Midnight
{
    [Serializable]
    public sealed class Chassis
    {
        public string id,name,body,drive;
        public int price;
        public float mass,torque,brake,front,rear,spring,axle,track,length,height,exhaust;
    }

    [Serializable]
    public sealed class PartSlot
    {
        public string name,a,b,note;
        public int one,two,mask;
        public int Count=>string.IsNullOrEmpty(b)?2:3;
        public bool Fits(int car)=>car>=0 && car<3 && (mask&(1<<car))!=0;
        public string Label(int value)=>value==0?(name=="Paint"?"Amber":"Stock"):value==1?a:b;
        public int Price(int value)=>value==0?0:value==1?one:two;
    }

    [Serializable]
    public sealed class GarageBook
    {
        public Chassis[] cars;
        public PartSlot[] slots;
        public string[] crews;
        public int firstClear,crewBonus;
        public const int Tyres=0,Brakes=1,Engine=2,Springs=3,Boost=4,Paint=5,Wheels=6,Glow=7,Aero=8;
        static GarageBook instance;
        public static GarageBook Current=>instance??(instance=Load());
        public static GarageBook Load()
        {
            var book=JsonUtility.FromJson<GarageBook>(Resources.Load<TextAsset>("Garage").text);
            if(book.cars.Length!=3 || book.slots.Length!=11 || book.crews.Length!=3 ||
                book.cars[0].id!="kite" || book.cars[1].id!="veil" || book.cars[2].id!="sumit" ||
                book.firstClear<0 || book.crewBonus<0 || book.firstClear>100000 || book.crewBonus>100000)
                throw new ArgumentException("Invalid garage catalog");
            foreach(var c in book.cars)
                if(c.price<0 || c.mass<600 || c.torque<=0 || c.brake<=0 || c.axle<=0 || c.length<c.axle+.8f ||
                    (c.drive!="FWD" && c.drive!="RWD" && c.drive!="AWD"))
                    throw new ArgumentException("Invalid chassis "+c.id);
            foreach(var p in book.slots)
                if(p.one<0 || p.two<0 || p.mask<1 || p.mask>7 || string.IsNullOrWhiteSpace(p.a))
                    throw new ArgumentException("Invalid slot "+p.name);
            return book;
        }

        public static int Level(int bits,int slot)=>(bits>>(slot*2))&3;
        public static int With(int bits,int slot,int option)=>(bits&~(3<<(slot*2))) | (option<<(slot*2));
        public static int Item(int slot,int option)=>1<<(slot*2+option-1);
        public static bool Fits(int car,int slot,int value)
        {
            var slots=Current.slots;
            return slot>=0 && slot<slots.Length && slots[slot].Fits(car) && value>=0 && value<slots[slot].Count;
        }
    }

    // Always derive the complete tune from the chassis and the currently fitted parts.
    public readonly struct CarTune
    {
        public readonly Chassis Model;
        public readonly float Torque,Brake,Front,Rear,Spring,BoostSeconds;
        public CarTune(int car,int bits)
        {
            Model=GarageBook.Current.cars[car];
            int tyre=GarageBook.Level(bits,GarageBook.Tyres);
            Torque=Model.torque*(1+.085f*GarageBook.Level(bits,GarageBook.Engine));
            Brake=Model.brake*(1+.12f*GarageBook.Level(bits,GarageBook.Brakes));
            Front=Model.front+.16f*tyre;
            Rear=Model.rear+.15f*tyre;
            Spring=Model.spring*(1+.11f*GarageBook.Level(bits,GarageBook.Springs));
            BoostSeconds=2.5f*GarageBook.Level(bits,GarageBook.Boost);
        }
    }
}
