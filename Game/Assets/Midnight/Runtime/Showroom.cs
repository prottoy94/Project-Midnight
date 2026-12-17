using UnityEngine;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        static GarageBook Catalog=>GarageBook.Current;
        static readonly Color Row=new Color(.07f,.105f,.18f);
        static readonly string[] VolumeNames={"Off","Low","Medium","High"};
        bool showCars;
        int slot,option,previewCar,previewBits;
        string shopNotice="";
        int LastSlot=>GarageBook.Aero+Data.Active;
        int ShopRow=>showCars?previewCar:Mathf.Min(slot,GarageBook.Aero);
        bool Incompatible=>!showCars && !GarageBook.Fits(Data.Active,slot,option);
        bool Fitted=>showCars?Data.Active==previewCar:GarageBook.Level(Data.Build(Data.Active),slot)==option;
        int Price=>showCars?(Data.Owns(previewCar)?0:Catalog.cars[previewCar].price):
            Data.Has(Data.Active,slot,option)?0:Catalog.slots[slot].Price(option);

        void EnterShop(bool cars)
        {
            stage=Stage.Workshop;
            showCars=cars;
            previewCar=Data.Active;
            slot=0;
            option=GarageBook.Level(Data.Build(Data.Active),slot);
            Preview();
        }

        void Browse(int row,int step)
        {
            if(showCars) previewCar=(previewCar+row+step+3)%3;
            else if(row!=0)
            {
                int index=(ShopRow+row+9)%9;
                slot=index==GarageBook.Aero?LastSlot:index;
                option=GarageBook.Level(Data.Build(Data.Active),slot);
            }
            else
            {
                int n=Catalog.slots[slot].Count;
                option=(option+step+n)%n;
            }
            Preview();
        }

        void Preview()
        {
            shopNotice="";
            previewBits=Data.Build(previewCar);
            if(!showCars && !Incompatible) previewBits=GarageBook.With(previewBits,slot,option);
            player.Configure(streets.Kit,previewCar,previewBits);
        }

        void ConfirmShop()
        {
            if(Fitted || Incompatible || Price>Data.Wallet) return;
            int cost=Price;
            if(save.Commit(showCars?Data.SelectCar(previewCar):Data.Fit(slot,option)))
            {
                RestoreCar();
                shopNotice=(showCars?"Selected":"Fitted")+(cost==0?"   /   No charge":$"   /   -{cost:N0} CR");
                sound.Signal();
            }
            else shopNotice=save.Notice;
        }

        bool Button(float x,float y,float width,float height,string title,bool active,int size=18)
        {
            var rect=new Rect(x,y,width,height);
            Box(x,y,width,height,active?Teal:Row);
            Text(x+14,y+(height-size*1.42f)*.5f,title,size,active?Ink:Color.white,(int)width-18);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        void GarageHud()
        {
            int next=Data.Recommended();
            int chapter=Data.Champion?2:next/4;
            Box(32,32,448,656,Ink);
            Box(32,32,448,4,Teal);
            Text(58,52,"GARAGE QUAY",34,Color.white);
            Text(59,105,$"{Data.Wallet:N0} CR       /       {Data.PaidFinishes} FINISHES",17,Teal);
            string[] names={Data.Champion?"Career   /   Replay":"Career   /   Chapter 0"+(chapter+1),
                $"My cars     {1+(Data.Owns(1)?1:0)+(Data.Owns(2)?1:0)} / 3","Customise","Quick race    /    All routes",
                "Free drive    /    City map","Volume    /    "+VolumeNames[Data.Volume]};
            for(int i=0;i<names.Length;i++)
            {
                int y=154+i*59;
                if(Button(57,y,397,51,names[i],focus==i,20))
                { focus=i; Choose(i); return; }
            }
            Text(58,538,save.Notice,15,save.Notice=="Saved locally"?Teal:Rose);
            Text(58,602,gamepad?"D-PAD   Select     A   Confirm":"Arrows   Select      Enter   Confirm",16,Muted);
            Text(58,642,gamepad?"X   Quick race     B   Main menu":"M   Quick race      Esc   Main menu",16,Muted);
            var car=Catalog.cars[Data.Active];
            Box(511,32,352,82,Ink);
            Text(529,41,gamepad?"RADIO    /    NOW PLAYING":"N    /    NEXT TRACK",14,Rose);
            Text(528,66,sound.Title,20,Color.white);
            Box(880,32,368,99,Ink);
            Text(904,41,car.name,28,Color.white);
            Text(905,86,car.body+"    /    "+car.drive,17,Teal);
            Box(512,543,736,145,Ink);
            Box(512,543,5,145,Rose);
            Text(540,559,Data.Champion?"HARBOUR CROWN    /    CITY CHAMPION":
                $"0{chapter+1}   /   "+Catalog.crews[chapter].ToUpperInvariant(),23,Teal);
            string line=Data.Champion?"The last ferry is gone. The harbour is yours until sunrise.":
                !Data.FerryOpen?"Pier Nine left you a key. Finish two laps at Quay Lights.":
                chapter==0?"Take two podiums or medals. Pier Nine will meet you under the lanterns.":
                chapter==1?"Scarlet Ridge owns the switchbacks. Take the lead before Closing Time.":
                "One last call from Crown Transit. Win Harbour Crown before the ferry sails.";
            Text(540,604,line,17,Color.white);
            Text(540,644,Data.Champion?"Replay any route or take the long way home in Free drive.":
                "UP NEXT    /    "+routes[next].Spec.title+"       "+Data.Marks(chapter)+" of 3 marked",16,Muted);
        }

        static string Compare(CarTune a,CarTune b,int index)
        {
            string Pair(float from,float to,string format="0")=>from.ToString(format)+
                (Mathf.Approximately(from,to)?"":"  >  "+to.ToString(format));
            switch(index)
            {
                case 0: return "Front grip     "+Pair(a.Front,b.Front,"0.00");
                case 1: return "Brake Nm     "+Pair(a.Brake,b.Brake);
                case 2: return "Drive Nm     "+Pair(a.Torque,b.Torque);
                case 3: return "Spring N/m     "+Pair(a.Spring,b.Spring);
                case 4: return "Boost sec     "+Pair(a.BoostSeconds,b.BoostSeconds,"0.0");
                default: return "Rear grip     "+Pair(a.Rear,b.Rear,"0.00");
            }
        }

        void WorkshopHud()
        {
            var car=Catalog.cars[previewCar];
            var part=Catalog.slots[slot];
            var current=new CarTune(Data.Active,Data.Build(Data.Active));
            var proposed=new CarTune(previewCar,previewBits);
            Box(32,32,426,656,Ink);
            Box(32,32,426,4,Teal);
            Text(54,51,showCars?"MY CARS":"CUSTOMISE",32,Color.white);
            Text(55,102,$"{Data.Wallet:N0} CR     /     "+current.Model.name,18,Teal);
            int rows=showCars?3:9;
            for(int i=0;i<rows;i++)
            {
                int key=i==GarageBook.Aero?LastSlot:i;
                string item=showCars?Catalog.cars[i].name:Catalog.slots[key].name;
                int y=145+i*47;
                bool click=Button(52,y,385,42,item,i==ShopRow);
                string state=showCars?(i==Data.Active?"Driving":Data.Owns(i)?"Owned":$"{Catalog.cars[i].price:N0} CR"):
                    Catalog.slots[key].Label(GarageBook.Level(Data.Build(Data.Active),key));
                Text(272,y+9,state,16,i==ShopRow?Ink:Muted);
                if(click) { Browse(i-ShopRow,0);return; }
            }
            if(showCars)
            {
                Text(57,326,"CURRENT    /    PREVIEW",16,Teal);
                for(int i=0;i<6;i++) Text(57,365+i*31,Compare(current,proposed,i),17,Color.white);
            }
            Text(54,582,gamepad?"D-PAD   Browse     A   Confirm":"Up / Down   List     Left / Right   Preview",16,Muted);
            if(Button(52,623,385,42,gamepad?"Y    Garage":"G    Garage",false,16)) { Garage();return; }

            Box(490,32,758,106,Ink);
            Text(514,44,car.name+"     /     "+(showCars?car.body:part.name),26,Color.white);
            Text(514,88,showCars?$"{car.drive}     /     {car.mass:0} kg     /     {car.axle:0.00} m wheelbase":
                slot<=4?Compare(current,proposed,slot):"STYLING     /     "+part.Label(GarageBook.Level(Data.Build(Data.Active),slot)),18,Teal);
            Box(490,525,758,163,Ink);
            if(Button(510,540,43,42,"<",false)) { Browse(0,-1);return; }
            if(Button(849,540,43,42,">",false)) { Browse(0,1);return; }
            Text(580,544,showCars?car.name:part.Label(option),23,Color.white);
            string action=Incompatible?"Does not fit":Fitted?(showCars?"Driving":"Fitted"):
                Price>Data.Wallet?$"Short by {Price-Data.Wallet:N0} CR":
                (gamepad?"A   ":"Enter   ")+(Price>0?$"Buy   {Price:N0} CR":showCars?"Drive":option==0?"Restore":"Equip");
            if(Button(915,540,312,42,action,!Fitted && !Incompatible && Price<=Data.Wallet))
            { ConfirmShop();return; }
            Text(513,596,showCars?new[]{"Light and predictable. Front wheels pull through the turn.",
                "Rear drive rewards a gentle throttle on exits.","Heavier body. All four wheels share the launch."}[previewCar]:part.note,17,Muted);
            Text(513,639,shopNotice!=""?shopNotice:Incompatible?"Incompatible with this car.":
                Price>Data.Wallet?"Earn more credits in Career.":Fitted?"Current selection":
                Price>0?"Purchase includes fitting. Owned parts stay with this car.":"Free to switch. Owned parts stay in your collection.",
                16,Price>Data.Wallet || Incompatible || shopNotice==save.Notice && shopNotice!=""?Rose:Teal);
        }
    }
}
