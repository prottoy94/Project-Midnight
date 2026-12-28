using UnityEngine;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        static GarageBook Catalog=>GarageBook.Current;
        static readonly string[] VolumeNames={"Off","Low","Medium","High"};
        static readonly Color32[] PaintTones={new Color32(255,152,54,255),new Color32(240,54,118,255),new Color32(70,223,201,255)};
        bool showCars;
        int slot,option,previewCar,previewBits;
        string shopNotice="";
        int LastSlot=>GarageBook.Aero+Data.Active;
        // A shop in the city fits its own kinds of part. The garage fits all of them.
        static readonly int[] Everything={0,1,2,3,4,5,6,7,8};
        int[] Shelf=>shop!=null?shop.Slots:Everything;
        int ShopRow=>showCars?previewCar:System.Array.IndexOf(Shelf,Mathf.Min(slot,GarageBook.Aero));
        int SlotAt(int row)=>Shelf[row]==GarageBook.Aero?LastSlot:Shelf[row];
        bool Incompatible=>!showCars && !GarageBook.Fits(Data.Active,slot,option);
        bool Fitted=>showCars?Data.Active==previewCar:GarageBook.Level(Data.Build(Data.Active),slot)==option;
        int Price=>PriceOf(showCars?previewCar:option);
        int PriceOf(int item)=>showCars?(Data.Owns(item)?0:Catalog.cars[item].price):
            Data.Has(Data.Active,slot,item)?0:Catalog.slots[slot].Price(item);

        void EnterShop(bool cars)
        {
            stage=Stage.Workshop;
            showCars=cars;
            previewCar=Data.Active;
            slot=cars?0:SlotAt(0);
            option=GarageBook.Level(Data.Build(Data.Active),slot);
            Preview();
        }

        void Browse(int row,int step)
        {
            if(showCars) previewCar=(previewCar+row+step+3)%3;
            else if(row!=0)
            {
                int n=Shelf.Length;
                slot=SlotAt((ShopRow+row+n)%n);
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
                shopNotice=(showCars?"You are driving the "+Catalog.cars[previewCar].name:"Fitted")+(cost==0?".":$" for {cost:N0} credits.");
                sound.Signal();
            }
            else shopNotice=save.Notice;
        }

        static void Pips(float right,float y,int filled,int total,Color32 on)
        {
            for(int i=0;i<total;i++)
            {
                float x=right-(total-1-i)*17-6;
                if(i<filled) Sign.Disc(x,y,6,on);
                else Sign.Disc(x,y,6,Sign.None,Sign.Fade(on,.55f),1.6f);
            }
        }

        void Wallet(float right,float y,float size=26)
        {
            float w=Sign.Text(right,y+2,"credits",17,Sign.Mist,1);
            Sign.Text(right-w-8,y,$"{Data.Wallet:N0}",size,Sign.Amber,1,5.6f);
        }

        void GarageHud()
        {
            Sign.Page(1);
            int next=Data.Recommended();
            int chapter=Data.Champion?2:next/4;
            Sign.Shade(-600,-400,1500,1520,Sign.Fade(Sign.Night,.5f),Sign.Fade(Sign.Night,0));
            float open=Sign.Rise();
            Sign.Shift((open-1)*40,0);
            Sign.Alpha=open;
            Sign.Panel(32,32,392,656,16);
            Sign.Text(60,78,"Garage Quay",42,Sign.White,-1,5.8f);
            float at=60+Sign.Text(60,121,$"{Data.Wallet:N0}",27,Sign.Amber,-1,5.6f);
            at+=8+Sign.Text(at+8,123,"credits",17,Sign.Mist);
            Sign.Text(396,123,Data.PaidFinishes==1?"1 finish":$"{Data.PaidFinishes} finishes",17,Sign.Mist,1);
            var car=Catalog.cars[Data.Active];
            int owned=1+(Data.Owns(1)?1:0)+(Data.Owns(2)?1:0);
            string[] names={"Career","My cars","Customise","Quick race","Free drive","Volume"};
            string[] values={Data.Champion?"Replay":"Chapter "+(chapter+1),owned+" of 3",car.name,routes.Length+" routes","City map",VolumeNames[Data.Volume]};
            for(int i=0;i<names.Length;i++)
            {
                float y=156+i*62;
                if(Sign.Over(54,y,348,54)) focus=i;
                bool hit=Sign.Row(54,y,348,54,focus==i,100+i,out var text,out var value);
                Sign.Text(76,y+27,names[i],25,text,-1,5.2f);
                if(i==5) Pips(382,y+27,Data.Volume,3,value);
                else Sign.Text(382,y+28,values[i],18,value,1);
                if(hit) { focus=i;Sign.Rest();Sign.Alpha=1;Choose(i);return; }
            }
            Sign.Text(60,560,save.Notice,17,save.Notice=="Saved locally"?Sign.Mist:Sign.Alert);
            float k=Hint(60,610,"Enter","A","Select",Sign.Mist);
            Hint(k,610,"M","X","Quick race",Sign.Mist);
            k=Hint(60,650,"Esc","B","Title",Sign.Mist);
            Hint(k,650,"N","Left",sound.Title==""?"Radio":"Next track",Sign.Mist);
            Sign.Rest();

            NowPlaying(1248,32,false);
            // The next event, drawn as a line with its stops.
            Sign.Shift(0,(1-open)*30);
            Sign.Panel(456,534,792,154,16);
            var spec=routes[next].Spec;
            var line=LineOf(spec.path);
            Sign.Box(480,556,52,30,7,line);
            Sign.Text(506,571,spec.id,18,Sign.Ink,0,6);
            Sign.Text(548,571,Data.Champion?"Harbour Crown is yours":spec.title,30,Sign.White,-1,5.6f);
            string crew=Data.Champion?"City champion":Catalog.crews[chapter];
            Sign.Text(1220,571,crew,20,Sign.Mist,1);
            string story=Data.Champion?"The last ferry is gone. The harbour is yours until sunrise.":
                !Data.FerryOpen?"Pier Nine left you a key. Finish two laps at Quay Lights.":
                chapter==0?"Take two podiums or medals. Pier Nine will meet you under the lanterns.":
                chapter==1?"Scarlet Ridge owns the switchbacks. Take the lead before Closing Time.":
                "One last call from Crown Transit. Win Harbour Crown before the ferry sails.";
            Sign.Text(480,612,story,19,Sign.White);
            Diagram(routes[next],496,654,430,-1,11);
            Sign.Text(956,654,$"{Km(routes[next].Total)}",18,Sign.Mist);
            if(!Data.Champion)
            {
                Pips(1220,654,Data.Marks(chapter),3,Sign.Amber);
                Sign.Text(1162,654,"Marks",18,Sign.Mist,1);
            }
            Sign.Rest();
            Sign.Alpha=1;
        }

        // The six measures of a car against the strongest build of any car.
        static readonly string[] Measures={"Drive","Braking","Front grip","Rear grip","Springs","Boost"};
        static float Measure(CarTune t,int i,out string text)
        {
            switch(i)
            {
                case 0: text=$"{t.Torque:0} Nm";return t.Torque/1700;
                case 1: text=$"{t.Brake:0} Nm";return t.Brake/2900;
                case 2: text=$"{t.Front:0.00}";return (t.Front-.6f)/1.05f;
                case 3: text=$"{t.Rear:0.00}";return (t.Rear-.6f)/1.12f;
                case 4: text=$"{t.Spring/1000:0} kN/m";return t.Spring/59000;
                default: text=$"{t.BoostSeconds:0.0} s";return Mathf.Max(.02f,t.BoostSeconds/5);
            }
        }

        void Compared(float x,float y,float w,CarTune now,CarTune next,float step=42)
        {
            for(int i=0;i<Measures.Length;i++)
            {
                float a=Measure(now,i,out string before),b=Measure(next,i,out string after),at=y+i*step;
                bool same=before==after;
                Sign.Text(x,at,Measures[i],17,Sign.White);
                Sign.Text(x+w,at,after,17,same?Sign.Mist:b>a?Sign.Route:Sign.Alert,1,same?0:5.8f);
                if(!same) Sign.Text(x+w-Mathf.Max(62,SignFont.Measure(after,5.8f)*.17f+14),at,before,15,Sign.Mist,1);
                Sign.Compare(x,at+17,w,a,b);
            }
        }

        void WorkshopHud()
        {
            Sign.Page(showCars?3:2);
            var car=Catalog.cars[previewCar];
            var part=Catalog.slots[slot];
            int fitted=GarageBook.Level(Data.Build(Data.Active),slot);
            var current=new CarTune(Data.Active,Data.Build(Data.Active));
            var proposed=new CarTune(previewCar,previewBits);
            Sign.Shade(-600,-400,1500,1520,Sign.Fade(Sign.Night,.5f),Sign.Fade(Sign.Night,0));
            float open=Sign.Rise();
            Sign.Alpha=open;
            Sign.Shift((open-1)*40,0);
            Sign.Panel(32,32,392,656,16);
            Sign.Fit(60,74,shop!=null?shop.Name:showCars?"My cars":"Customise",38,336,Sign.White,-1,5.8f);
            Sign.Text(60,112,current.Model.name,18,Sign.Mist);
            Wallet(396,111,24);
            int rows=showCars?3:Shelf.Length;
            float high=showCars?58:44,gap=showCars?66:50;
            for(int i=0;i<rows;i++)
            {
                int key=showCars?i:SlotAt(i);
                float y=140+i*gap;
                bool hit=Sign.Row(54,y,348,high,i==ShopRow,(showCars?200:220)+i,out var text,out var value);
                Sign.Text(74,y+high*.5f,showCars?Catalog.cars[i].name:Catalog.slots[key].name,showCars?25:21,text,-1,5.2f);
                if(showCars) Sign.Text(382,y+high*.5f,i==Data.Active?"Driving":Data.Owns(i)?"Owned":$"{Catalog.cars[i].price:N0}",19,
                    i==Data.Active || Data.Owns(i)?value:i==ShopRow?Sign.Ink:Sign.Amber,1);
                else
                {
                    int level=GarageBook.Level(Data.Build(Data.Active),key);
                    if(key==GarageBook.Paint) Sign.Disc(372,y+22,9,PaintTones[level],value,1.6f);
                    else Pips(384,y+22,level,Catalog.slots[key].Count-1,value);
                }
                if(hit) { Sign.Rest();Sign.Alpha=1;Browse(i-ShopRow,0);return; }
            }
            if(showCars) Compared(60,368,336,current,proposed,40);
            float k=Hint(60,showCars?624:612,showCars?"Up Down":"Up Down","D-pad",showCars?"Choose":"Part",Sign.Mist,16);
            if(!showCars) Hint(k,612,"Left Right","Left Right","Option",Sign.Mist,16);
            Hint(60,showCars?656:650,shop!=null?"Esc":"G",shop!=null?"B":"Y",shop!=null?"Back to the street":"Garage",Sign.Mist,16);
            if(shop!=null)
            {
                float y=160+rows*gap;
                Sign.Box(60,y,336,2,1,Sign.Fade(Sign.White,.25f));
                Sign.Text(60,y+30,"Same prices as in your garage.",17,Sign.White);
                Sign.Text(60,y+56,"Parts stay with the car.",17,Sign.Mist);
            }
            Sign.Rest();

            if(!showCars && slot<GarageBook.Paint)
            {
                Sign.Panel(964,32,284,306,16);
                Compared(988,66,236,current,proposed,45);
            }
            Sign.Shift(0,(1-open)*30);
            Sign.Panel(456,508,792,180,16);
            bool chosen=false;
            if(showCars)
            {
                Sign.Text(482,550,car.name,40,Sign.White,-1,5.8f);
                Sign.Text(1222,553,$"{car.body}, {Drivetrain(car.drive).ToLowerInvariant()}",19,Sign.Mist,1);
                Sign.Text(482,596,new[]{"Light and predictable. Front wheels pull through the turn.",
                    "Rear drive rewards a gentle throttle on exits.","Heavier body. All four wheels share the launch."}[previewCar],19,Sign.White);
                Sign.Text(1222,596,$"{car.mass:0} kg, {car.axle:0.00} m wheelbase",17,Sign.Mist,1);
            }
            else
            {
                int n=part.Count;
                const float gapX=12,left=478;
                float w=(748-gapX*2)/3;
                for(int i=0;i<n;i++)
                {
                    float x=left+i*(w+gapX);
                    bool on=i==option;
                    bool hit=Sign.Row(x,528,w,66,on,240+slot*4+i,out var text,out var value);
                    float inset=20;
                    if(slot==GarageBook.Paint) { Sign.Disc(x+32,561,13,PaintTones[i],on?Sign.Ink:Sign.White,1.6f);inset=56; }
                    Sign.Text(x+inset,551,part.Label(i),23,text,-1,5.4f);
                    int cost=PriceOf(i);
                    string state=i==fitted?"Fitted":cost==0?(i==0?"Original":"Owned"):$"{cost:N0} credits";
                    Sign.Text(x+inset,577,state,16,on?Sign.Ink:cost>0 && i!=fitted?Sign.Amber:Sign.Mist);
                    if(hit) { if(on) chosen=true;else { Sign.Rest();Sign.Alpha=1;Browse(0,i-option);return; } }
                }
                // Only the boost note names a key, so it follows the driver's own keys.
                Sign.Text(482,620,slot==GarageBook.Boost?$"Hold {(gamepad?(Preferences.swapPad?"A":"RB"):NightOptions.KeyName(5))} on straights. Lift to recharge.":part.note,18,Sign.White);
            }
            string action=Incompatible?"Does not fit":Fitted?(showCars?"Driving":"Fitted"):
                Price>Data.Wallet?$"{Price-Data.Wallet:N0} short":Price>0?$"Buy for {Price:N0}":showCars?"Drive this car":option==0?"Put back":"Fit";
            bool ready=!Fitted && !Incompatible && Price<=Data.Wallet;
            bool trouble=Price>Data.Wallet || Incompatible || shopNotice!="" && shopNotice==save.Notice;
            Sign.Text(482,656,shopNotice!=""?shopNotice:Incompatible?"This part does not fit the car.":
                Price>Data.Wallet?"Career races pay credits.":Fitted?(showCars?"This is your car.":"On the car now."):
                Price>0?(showCars?"Yours to keep.":"The price includes fitting. The part stays with this car."):"Free to change at any time.",
                17,trouble?Sign.Alert:Sign.Mist);
            if(Sign.Row(1000,632,226,44,ready,290,out var ink,out _)) chosen=true;
            if(ready) Hint(1014,654,"Enter","A",action,ink,18);
            else Sign.Text(1113,654,action,19,Sign.Mist,0);
            Sign.Rest();
            Sign.Alpha=1;
            if(chosen) ConfirmShop();
        }
    }
}
