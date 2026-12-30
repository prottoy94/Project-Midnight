using System;
using UnityEngine;

namespace Midnight
{
    [Serializable]
    public sealed class Chassis
    {
        public string id,name,body,drive,wing,note;
        public int price;
        public float mass,torque,brake,front,rear,spring,axle,track,length,height,exhaust;
        // The cabin box and the balance point belong to the physics. Roof, seat, rows and plate
        // place the interior behind the glass and the rear number.
        public float cabin,back,balance,roof,seat,plate;
        public int rows;
        public bool electric;
    }

    [Serializable]
    public sealed class PartOption
    {
        public string name,tone;
        public int price;
        public int cars; // one bit for each car it fits, 0 for all
    }

    [Serializable]
    public sealed class PartSlot
    {
        public string name,stock,tone,note;
        public PartOption[] options;
        [NonSerialized] public Color32[] Tones;
        public int Count=>options.Length+1;
        public bool Coloured=>!string.IsNullOrEmpty(tone);
        public string Label(int value)=>value==0?stock:options[value-1].name;
        public int Price(int value)=>value==0?0:options[value-1].price;
        public string Hex(int value)=>value==0?tone:options[value-1].tone;
        public bool Fits(int car,int value)=>value==0 || options[value-1].cars==0 || (options[value-1].cars&(1<<car))!=0;
    }

    [Serializable]
    public sealed class GarageBook
    {
        public Chassis[] cars;
        public PartSlot[] slots;
        public string[] crews;
        public int firstClear,crewBonus;
        // These numbers are written into saves. New kinds of part go at the end.
        public const int Tyres=0,Brakes=1,Engine=2,Springs=3,Boost=4,Paint=5,Wheels=6,Glow=7,Aero=8,
            Finish=9,Rims=10,Front=11,Sides=12,Livery=13,Second=14,Weight=15,Kinds=16,Fleet=6;
        // The shelves of the workshop.
        public static readonly string[] ShelfNames={"Power","Body","Style"};
        public static readonly int[][] Shelves={
            new[]{Tyres,Brakes,Engine,Springs,Boost,Weight},
            new[]{Front,Sides,Aero,Rims},
            new[]{Paint,Finish,Livery,Second,Wheels,Glow}};
        static readonly string[] ids={"kite","veil","sumit","inro","tarn","nacre"};

        static GarageBook instance;
        public static GarageBook Current=>instance??(instance=Load());
        public static GarageBook Load()
        {
            var book=JsonUtility.FromJson<GarageBook>(Resources.Load<TextAsset>("Garage").text);
            if(book.cars.Length!=Fleet || book.slots.Length!=Kinds || book.crews.Length!=3 ||
                book.firstClear<0 || book.crewBonus<0 || book.firstClear>100000 || book.crewBonus>100000)
                throw new ArgumentException("Invalid garage catalog");
            for(int i=0;i<Fleet;i++)
            {
                var c=book.cars[i];
                if(c.id!=ids[i] || c.price<0 || c.mass<600 || c.torque<=0 || c.brake<=0 || c.axle<=0 || c.length<c.axle+.8f ||
                    c.cabin<=0 || c.rows<1 || string.IsNullOrWhiteSpace(c.wing) || string.IsNullOrWhiteSpace(c.note) ||
                    (c.drive!="FWD" && c.drive!="RWD" && c.drive!="AWD"))
                    throw new ArgumentException("Invalid chassis "+c.id);
            }
            foreach(var p in book.slots)
            {
                if(p.options==null || p.Count<2 || p.Count>16 || string.IsNullOrWhiteSpace(p.stock))
                    throw new ArgumentException("Invalid slot "+p.name);
                p.Tones=new Color32[p.Count];
                for(int k=0;k<p.Count;k++)
                {
                    var colour=Color.white;
                    if(p.Price(k)<0 || string.IsNullOrWhiteSpace(p.Label(k)) ||
                        p.Coloured && !ColorUtility.TryParseHtmlString("#"+p.Hex(k),out colour))
                        throw new ArgumentException("Invalid option "+p.name+" "+k);
                    p.Tones[k]=colour;
                }
            }
            return book;
        }

        // A build holds four bits for each kind of part.
        public static int Level(ulong bits,int slot)=>(int)((bits>>(slot*4))&15);
        public static ulong With(ulong bits,int slot,int option)=>(bits&~(15UL<<(slot*4))) | ((ulong)option<<(slot*4));
        public static bool Fits(int car,int slot,int value)
        {
            var slots=Current.slots;
            return car>=0 && car<Fleet && slot>=0 && slot<Kinds && value>=0 && value<slots[slot].Count && slots[slot].Fits(car,value);
        }
        // The rear kit has a different name on every car.
        public static string Label(int car,int slot,int value)=>
            slot==Aero && value==1?Current.cars[car].wing:Current.slots[slot].Label(value);
        // Every car leaves the works on its own wheels.
        public static int Rim(int car,ulong bits)
        {
            int chosen=Level(bits,Rims);
            return chosen==0?car:chosen-1;
        }

        // Some parts need each other and some get in each other's way. Says why, or nothing.
        public static string Blocked(ulong bits,int slot,int value)
        {
            if(slot==Aero && value==2 && Level(bits,Front)!=2) return "Fit the splitter first. A tall wing alone makes the nose light.";
            if(slot==Front && value!=2 && Level(bits,Aero)==2) return "Take the track wing off first. It needs the splitter.";
            if(slot==Rims && value==8 && Level(bits,Brakes)==2) return "Race brakes do not fit behind deep dish wheels.";
            if(slot==Brakes && value==2 && Level(bits,Rims)==8) return "Race brakes need other wheels than the deep dish.";
            return "";
        }
    }

    // Always derive the complete tune from the chassis and the currently fitted parts.
    public readonly struct CarTune
    {
        public readonly Chassis Model;
        public readonly float Torque,Brake,Front,Rear,Spring,BoostSeconds,Mass;
        // Newtons for each (m/s) squared on the front and rear axle, and the drag that comes with it.
        public readonly float PressFront,PressRear,Drag;
        public CarTune(int car,ulong bits)
        {
            Model=GarageBook.Current.cars[car];
            int tyre=GarageBook.Level(bits,GarageBook.Tyres);
            Torque=Model.torque*(1+.085f*GarageBook.Level(bits,GarageBook.Engine));
            Brake=Model.brake*(1+.12f*GarageBook.Level(bits,GarageBook.Brakes));
            Front=Model.front+.16f*tyre;
            Rear=Model.rear+.15f*tyre;
            Spring=Model.spring*(1+.11f*GarageBook.Level(bits,GarageBook.Springs));
            BoostSeconds=2.5f*GarageBook.Level(bits,GarageBook.Boost);
            Mass=Model.mass*(1-.04f*GarageBook.Level(bits,GarageBook.Weight));
            // The slim parts are there for their looks. Only the large ones move enough air.
            PressFront=GarageBook.Level(bits,GarageBook.Front)==2?.55f:0;
            PressRear=GarageBook.Level(bits,GarageBook.Aero)==2?.62f:0;
            Drag=.07f*(PressFront+PressRear);
        }
        // The load on both axles at 160 km/h, in kilograms.
        public float Downforce=>(PressFront+PressRear)*44.44f*44.44f/9.81f;
    }
}
