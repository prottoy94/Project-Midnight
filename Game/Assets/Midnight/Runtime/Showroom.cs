using UnityEngine;

namespace Midnight
{
    public sealed partial class QuayRace
    {
        static GarageBook Catalog=>GarageBook.Current;
        static readonly string[] VolumeNames={"Off","Low","Medium","High"};
        bool showCars;
        int slot,option,previewCar,shelf;
        ulong previewBits;
        string shopNotice="";
        // A shop in the city fits its own kinds of part. The garage fits all of them, on three shelves.
        int[] Shelf=>shop!=null?shop.Slots:GarageBook.Shelves[shelf];
        int ShopRow=>showCars?previewCar:System.Array.IndexOf(Shelf,slot);
        ulong OnCar=>Data.Build(Data.Active);
        // Why the chosen part cannot go on now, or nothing.
        string Snag=>showCars?"":GarageBook.Blocked(OnCar,slot,option);
        bool Fitted=>showCars?Data.Active==previewCar:GarageBook.Level(OnCar,slot)==option;
        int Price=>PriceOf(showCars?previewCar:option);
        int PriceOf(int item)=>showCars?(Data.Owns(item)?0:Catalog.cars[item].price):
            Data.Has(Data.Active,slot,item)?0:Catalog.slots[slot].Price(item);

        void EnterShop(bool cars)
        {
            stage=Stage.Workshop;
            showCars=cars;
            previewCar=Data.Active;
            shelf=0;
            PickSlot(Shelf[0]);
        }

        void PickSlot(int kind)
        {
            if(shop==null)
                for(int i=0;i<GarageBook.Shelves.Length;i++) if(System.Array.IndexOf(GarageBook.Shelves[i],kind)>=0) shelf=i;
            slot=kind;
            option=GarageBook.Level(OnCar,slot);
            Preview();
        }

        void TurnShelf(int step)
        {
            if(showCars || shop!=null) return;
            shelf=(shelf+step+GarageBook.Shelves.Length)%GarageBook.Shelves.Length;
            PickSlot(Shelf[0]);
        }

        void Browse(int row,int step)
        {
            if(showCars) previewCar=(previewCar+row+step+GarageBook.Fleet)%GarageBook.Fleet;
            else if(row!=0)
            {
                // Past the end of a shelf the next one follows.
                int to=ShopRow+row,n=Shelf.Length;
                if(shop==null && (to<0 || to>=n))
                {
                    shelf=(shelf+(to<0?-1:1)+GarageBook.Shelves.Length)%GarageBook.Shelves.Length;
                    to=to<0?Shelf.Length-1:0;
                    n=Shelf.Length;
                }
                PickSlot(Shelf[(to+n)%n]);
                return;
            }
            else
            {
                int n=Catalog.slots[slot].Count;
                // Skip what was never made for this car.
                do option=(option+step+n)%n; while(!GarageBook.Fits(Data.Active,slot,option));
            }
            Preview();
        }

        void Preview()
        {
            shopNotice="";
            previewBits=Data.Build(previewCar);
            if(!showCars) previewBits=GarageBook.With(previewBits,slot,option);
            player.Configure(streets.Kit,previewCar,previewBits);
        }

        void ConfirmShop()
        {
            if(Fitted || Snag!="" || Price>Data.Wallet) return;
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
            string[] names={"Career","My cars","Customise","Quick race","Free drive","Volume"};
            string[] values={Data.Champion?"Replay":"Chapter "+(chapter+1),Data.Owned+" of "+GarageBook.Fleet,car.name,routes.Length+" routes","City map",VolumeNames[Data.Volume]};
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

        // The measures of a car against the strongest build of any car.
        static readonly string[] Measures={"Drive","Braking","Weight","Front grip","Rear grip","Springs","Downforce","Boost"};
        static float Measure(in CarTune t,int i,out string text)
        {
            switch(i)
            {
                case 0: text=$"{t.Torque:0} Nm";return t.Torque/2220;
                case 1: text=$"{t.Brake:0} Nm";return t.Brake/3750;
                // A lighter car is the better one, so its bar is longer.
                case 2: text=$"{t.Mass:0} kg";return 1-(t.Mass-850)/1350;
                case 3: text=$"{t.Front:0.00}";return (t.Front-.6f)/1.1f;
                case 4: text=$"{t.Rear:0.00}";return (t.Rear-.6f)/1.14f;
                case 5: text=$"{t.Spring/1000:0} kN/m";return t.Spring/71000;
                case 6: text=t.Downforce<1?"None":$"{t.Downforce:0} kg";return Mathf.Max(.02f,t.Downforce/240);
                default: text=t.BoostSeconds<=0?"None":$"{t.BoostSeconds:0.0} s";return Mathf.Max(.02f,t.BoostSeconds/5);
            }
        }

        void Compared(in CarTune now,in CarTune next)
        {
            const float x=988,w=236;
            Sign.Panel(964,32,284,326,16);
            for(int i=0;i<Measures.Length;i++)
            {
                float a=Measure(now,i,out string before),b=Measure(next,i,out string after),at=62+i*36;
                bool same=before==after;
                Sign.Text(x,at,Measures[i],16,Sign.White);
                Sign.Text(x+w,at,after,16,same?Sign.Mist:b>a?Sign.Route:Sign.Alert,1,same?0:5.8f);
                if(!same) Sign.Text(x+w-Mathf.Max(60,SignFont.Measure(after,5.8f)*.16f+13),at,before,14,Sign.Mist,1);
                Sign.Compare(x,at+15,w,a,b);
            }
        }
        // Parts that change how the car drives open the comparison.
        static bool Tuned(int kind)=>kind<GarageBook.Paint || kind==GarageBook.Weight || kind==GarageBook.Front || kind==GarageBook.Aero;

        void Swatch(float x,float y,float r,Color32 tone,bool on)
        {
            if(on) Sign.Glow(x-r,y-r,2*r,2*r,r,12,Sign.Fade(Sign.Lit,.5f));
            Sign.Disc(x,y,r,tone,on?Sign.Lit:Sign.Fade(Sign.White,Sign.Bold?1:.6f),on?3:1.4f);
        }

        string StateOf(int i,int fitted)
        {
            int cost=PriceOf(i);
            return i==fitted?"Fitted":cost>0?$"{cost:N0} credits":i==0?"Original":Catalog.slots[slot].Price(i)==0?"Free":"Owned";
        }

        // Every option of the part. Returns the one that was clicked, or -1.
        int Options(PartSlot part,int fitted)
        {
            int clicked=-1;
            const float left=478,wide=748;
            if(part.Coloured)
            {
                float gap=Mathf.Min(62,wide/part.Count);
                for(int i=0;i<part.Count;i++)
                {
                    float x=left+gap*(i+.5f),y=549;
                    bool on=i==option;
                    if(Sign.Hit(x-gap*.5f,y-27,gap,54)) clicked=i;
                    Swatch(x,y,on?21:17,part.Tones[i],on);
                    if(i==fitted) Sign.Disc(x,y+32,3.4f,Sign.Lit);
                }
                float at=482+Sign.Text(482,598,part.Label(option),23,Sign.White,-1,5.6f)+14;
                Sign.Text(at,599,StateOf(option,fitted),17,PriceOf(option)>0 && option!=fitted?Sign.Amber:Sign.Mist);
                return clicked;
            }
            int n=0;
            for(int i=0;i<part.Count;i++) if(part.Fits(Data.Active,i)) n++;
            bool two=n>5;
            int columns=two?(n+1)/2:Mathf.Max(3,n),k=0;
            float space=two?8:12,w=(wide-space*(columns-1))/columns,h=two?38:66;
            for(int i=0;i<part.Count;i++)
            {
                if(!part.Fits(Data.Active,i)) continue;
                float x=left+k%columns*(w+space),y=(two?520:528)+k/columns*(h+7);
                bool on=i==option;
                if(Sign.Row(x,y,w,h,on,240+i,out var text,out _)) clicked=i;
                string name=GarageBook.Label(Data.Active,slot,i),state=StateOf(i,fitted);
                var tone=on?Sign.Ink:PriceOf(i)>0 && i!=fitted?Sign.Amber:Sign.Mist;
                if(two)
                {
                    if(PriceOf(i)>0 && i!=fitted) state=$"{PriceOf(i):N0}";
                    float room=SignFont.Measure(state)*.14f+20;
                    Sign.Fit(x+12,y+h*.5f,name,18,w-room-16,text,-1,5.4f);
                    Sign.Text(x+w-12,y+h*.5f+.5f,state,14,tone,1);
                }
                else
                {
                    Sign.Fit(x+18,y+23,name,23,w-30,text,-1,5.4f);
                    Sign.Text(x+18,y+49,state,16,tone);
                }
                k++;
            }
            return clicked;
        }

        void WorkshopHud()
        {
            Sign.Page(showCars?3:2);
            var car=Catalog.cars[previewCar];
            var part=Catalog.slots[slot];
            int fitted=GarageBook.Level(OnCar,slot);
            var current=new CarTune(Data.Active,OnCar);
            var proposed=new CarTune(previewCar,previewBits);
            Sign.Shade(-600,-400,1500,1520,Sign.Fade(Sign.Night,.5f),Sign.Fade(Sign.Night,0));
            float open=Sign.Rise();
            Sign.Alpha=open;
            Sign.Shift((open-1)*40,0);
            Sign.Panel(32,32,392,656,16);
            Sign.Fit(60,74,shop!=null?shop.Name:showCars?"My cars":"Customise",38,336,Sign.White,-1,5.8f);
            Sign.Text(60,112,current.Model.name,18,Sign.Mist);
            Wallet(396,111,24);
            bool tabs=!showCars && shop==null;
            if(tabs)
                for(int i=0;i<GarageBook.Shelves.Length;i++)
                {
                    float x=54+i*118;
                    bool hit=Sign.Hit(x,134,112,36);
                    Sign.Text(x+56,152,GarageBook.ShelfNames[i],20,i==shelf?Sign.Lit:Sign.Mist,0,i==shelf?6:5);
                    Sign.Box(x,169,112,i==shelf?4:2,1,i==shelf?Sign.Lit:Sign.Fade(Sign.White,.25f));
                    if(hit && i!=shelf) { Sign.Rest();Sign.Alpha=1;TurnShelf(i-shelf);return; }
                }
            int rows=showCars?GarageBook.Fleet:Shelf.Length;
            float top=tabs?188:140,high=showCars?58:46,gap=showCars?66:54;
            for(int i=0;i<rows;i++)
            {
                int key=showCars?i:Shelf[i];
                float y=top+i*gap,mid=y+high*.5f;
                bool hit=Sign.Row(54,y,348,high,i==ShopRow,(showCars?200:220)+i,out var text,out var value);
                Sign.Text(74,mid,showCars?Catalog.cars[i].name:Catalog.slots[key].name,showCars?25:21,text,-1,5.2f);
                if(showCars) Sign.Text(382,mid,i==Data.Active?"Driving":Data.Owns(i)?"Owned":$"{Catalog.cars[i].price:N0}",19,
                    i==Data.Active || Data.Owns(i)?value:i==ShopRow?Sign.Ink:Sign.Amber,1);
                else
                {
                    int level=GarageBook.Level(OnCar,key);
                    var kind=Catalog.slots[key];
                    if(kind.Coloured) Sign.Disc(372,mid,9,kind.Tones[level],value,1.6f);
                    else if(key<GarageBook.Paint || key==GarageBook.Weight) Pips(384,mid,level,kind.Count-1,value);
                    else Sign.Fit(384,mid,GarageBook.Label(Data.Active,key,level),17,150,value,1);
                }
                if(hit) { Sign.Rest();Sign.Alpha=1;Browse(i-ShopRow,0);return; }
            }
            float k=Hint(60,612,"Up Down","D-pad",showCars?"Choose":"Part",Sign.Mist,16);
            if(!showCars) Hint(k,612,"Left Right","Left Right","Option",Sign.Mist,16);
            k=Hint(60,650,shop!=null?"Esc":"G",shop!=null?"B":"Y",shop!=null?"Back to the street":"Garage",Sign.Mist,16);
            if(tabs) Hint(k,650,"Tab","RB","Next shelf",Sign.Mist,16);
            if(shop!=null)
            {
                float y=160+rows*gap;
                Sign.Box(60,y,336,2,1,Sign.Fade(Sign.White,.25f));
                Sign.Text(60,y+30,"Same prices as in your garage.",17,Sign.White);
                Sign.Text(60,y+56,"Parts stay with the car.",17,Sign.Mist);
            }
            Sign.Rest();

            if(showCars || Tuned(slot)) Compared(current,proposed);
            Sign.Shift(0,(1-open)*30);
            Sign.Panel(456,508,792,180,16);
            bool chosen=false;
            string hold=Snag;
            if(showCars)
            {
                Sign.Text(482,550,car.name,40,Sign.White,-1,5.8f);
                Sign.Text(1222,553,$"{car.body}, {Drivetrain(car.drive).ToLowerInvariant()}",19,Sign.Mist,1);
                Sign.Text(482,596,car.note,19,Sign.White);
                Sign.Text(1222,625,$"{car.mass:0} kg, {car.axle:0.00} m wheelbase",17,Sign.Mist,1);
            }
            else
            {
                int hit=Options(part,fitted);
                if(hit==option) chosen=true;
                else if(hit>=0) { Sign.Rest();Sign.Alpha=1;option=hit;Preview();return; }
                // Only the boost note names a key, so it follows the driver's own keys.
                Sign.Text(482,625,slot==GarageBook.Boost?$"Hold {(gamepad?(Preferences.swapPad?"A":"RB"):NightOptions.KeyName(5))} on straights. Lift to recharge.":
                    slot==GarageBook.Second && GarageBook.Level(OnCar,GarageBook.Livery)==0?"Fit a livery first to see this colour.":part.note,18,Sign.White);
            }
            int price=Price;
            string action=hold!=""?"Does not fit yet":Fitted?(showCars?"Driving":"Fitted"):
                price>Data.Wallet?$"{price-Data.Wallet:N0} short":price>0?$"Buy for {price:N0}":showCars?"Drive this car":option==0?"Put back":"Fit";
            bool ready=!Fitted && hold=="" && price<=Data.Wallet;
            bool trouble=hold!="" || price>Data.Wallet || shopNotice!="" && shopNotice==save.Notice;
            Sign.Fit(482,656,shopNotice!=""?shopNotice:hold!=""?hold:
                price>Data.Wallet?"Career races pay credits.":Fitted?(showCars?"This is your car.":"On the car now."):
                price>0?(showCars?"Yours to keep.":"The price includes fitting. The part stays with this car."):"Free to change at any time.",
                17,505,trouble?Sign.Alert:Sign.Mist);
            if(Sign.Row(1000,636,226,40,ready,290,out var ink,out _)) chosen=true;
            if(ready) Hint(1014,656,"Enter","A",action,ink,18);
            else Sign.Text(1113,656,action,19,Sign.Mist,0);
            Sign.Rest();
            Sign.Alpha=1;
            if(chosen) ConfirmShop();
        }
    }
}
