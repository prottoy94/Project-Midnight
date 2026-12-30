using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

namespace Midnight
{
    // All changes produce a candidate profile. LocalGarage publishes it only after the disk swap.
    public sealed class GarageProfile
    {
        public int Wallet { get; private set; }
        public int PaidFinishes { get; private set; }
        public int Volume { get; private set; }=2;
        public int Active { get; private set; }
        public int CircuitMs { get; private set; }
        public int SprintMs { get; private set; }
        int cars=1,finished,qualified,won;
        // What is on each car, and one bit for every option it ever bought, by kind of part.
        ulong[] installed=new ulong[GarageBook.Fleet];
        ushort[][] purchased=Empty();
        static ushort[][] Empty()
        {
            var all=new ushort[GarageBook.Fleet][];
            for(int i=0;i<all.Length;i++) all[i]=new ushort[GarageBook.Kinds];
            return all;
        }
        Dictionary<string,int> records=new Dictionary<string,int>();
        public int Paint=>GarageBook.Level(Build(Active),GarageBook.Paint);
        public bool Tyres=>GarageBook.Level(Build(Active),GarageBook.Tyres)>0;
        public bool FerryOpen=>Completed(0);
        public bool Champion=>Won(11);
        public ulong Build(int car)=>installed[car];
        public bool Owns(int car)=>car>=0 && car<GarageBook.Fleet && (cars&(1<<car))!=0;
        public int Owned { get { int n=0;for(int i=0;i<GarageBook.Fleet;i++) if(Owns(i)) n++;return n; } }
        public bool Has(int car,int slot,int level)=>Owns(car) && GarageBook.Fits(car,slot,level) &&
            (level==0 || (purchased[car][slot]&(1<<level))!=0);
        public int Best(string id)=>records.TryGetValue(id,out int ms)?ms:0;
        public GarageProfile Record(string id,int ms)
        {
            if(ms<=0 || string.IsNullOrWhiteSpace(id) || id.IndexOfAny(new[]{'|',',',':'})>=0 ||
                (Best(id)>0 && Best(id)<=ms)) return this;
            var next=(GarageProfile)MemberwiseClone();
            next.records=new Dictionary<string,int>(records);
            next.records[id]=ms;
            return next;
        }

        // The same for scores, where more is better.
        public GarageProfile Raise(string id,int value)
        {
            if(value<=Best(id)) return this;
            var next=(GarageProfile)MemberwiseClone();
            next.records=new Dictionary<string,int>(records);
            next.records.Remove(id);
            return next.Record(id,value);
        }

        public bool Completed(int i)=>i>=0 && i<12 && (finished&(1<<i))!=0;
        public bool Qualified(int i)=>i>=0 && i<12 && (qualified&(1<<i))!=0;
        public bool Won(int i)=>i>=0 && i<12 && (won&(1<<i))!=0;
        public int Marks(int chapter)
        {
            int count=0;
            for(int i=chapter*4;i<chapter*4+3;i++) if(Qualified(i)) count++;
            return count;
        }

        public string Lock(int i)
        {
            if(i<0 || i>=12) return "Quick race only";
            if(i>=8 && !Won(7)) return "Win Closing Time";
            if(i>=4 && !Won(3)) return "Win Lantern Run";
            if(i>0 && !Completed(0)) return "Finish Quay Lights";
            if(i%4==3 && Marks(i/4)<2) return $"Earn two podiums or medals   {Marks(i/4)}/2";
            return "";
        }

        public int Recommended()
        {
            // Direct the player to the next crew when two routes are cleared.
            for(int first=0;first<12;first+=4)
            {
                if(Won(first+3)) continue;
                if(Lock(first+3)=="") return first+3;
                for(int i=first;i<first+3;i++) if(Lock(i)=="" && !Completed(i)) return i;
                for(int i=first;i<first+3;i++) if(Lock(i)=="" && !Qualified(i)) return i;
            }
            for(int i=0;i<12;i++) if(!Qualified(i)) return i;
            return 11;
        }

        public GarageProfile Complete(CityBook book,int index,int attempt,int place,int ms)
        {
            if(Lock(index)!="" || attempt!=PaidFinishes+1 || ms<1 || PaidFinishes==int.MaxValue) return this;
            var spec=book.events[index];
            if(place<1 || place>spec.rivals+1) return this;
            bool trial=spec.format=="Trial";
            int rank=trial ? (ms<=spec.gold*1000?1:ms<=spec.gold*1100?2:ms<=spec.gold*1250?3:4) : place;
            bool clear=index%4==3?rank==1:rank<=3;
            var garage=GarageBook.Current;
            int bonus=clear && !Qualified(index)?(index%4==3?garage.crewBonus:garage.firstClear):0;
            var next=(GarageProfile)MemberwiseClone();
            next.PaidFinishes=attempt;
            next.Wallet=(int)Math.Min(int.MaxValue,(long)Wallet+book.prizes[rank-1]+bonus);
            next.finished|=1<<index;
            if(clear) next.qualified|=1<<index;
            if(rank==1) next.won|=1<<index;
            if(index==0) next.CircuitMs=CircuitMs==0?ms:Math.Min(ms,CircuitMs);
            if(index==1) next.SprintMs=SprintMs==0?ms:Math.Min(ms,SprintMs);
            return next.Record(spec.RecordKey,ms);
        }

        public GarageProfile SelectCar(int car)
        {
            if(car<0 || car>=GarageBook.Fleet || Active==car) return this;
            int cost=Owns(car)?0:GarageBook.Current.cars[car].price;
            if(Wallet<cost) return this;
            var next=(GarageProfile)MemberwiseClone();
            next.cars|=1<<car;
            next.Active=car;
            next.Wallet-=cost;
            return next;
        }

        public GarageProfile Fit(int slot,int level)
        {
            if(!GarageBook.Fits(Active,slot,level) || GarageBook.Level(installed[Active],slot)==level ||
                GarageBook.Blocked(installed[Active],slot,level)!="") return this;
            int cost=Has(Active,slot,level)?0:GarageBook.Current.slots[slot].Price(level);
            if(Wallet<cost) return this;
            var next=(GarageProfile)MemberwiseClone();
            next.Wallet-=cost;
            next.installed=(ulong[])installed.Clone();
            next.installed[Active]=GarageBook.With(installed[Active],slot,level);
            next.purchased=(ushort[][])purchased.Clone();
            next.purchased[Active]=(ushort[])purchased[Active].Clone();
            next.Keep(Active,slot,level);
            return next;
        }

        void Keep(int car,int slot,int level) { if(level>0) purchased[car][slot]|=(ushort)(1<<level); }

        public GarageProfile ChangeVolume()
        {
            var next=(GarageProfile)MemberwiseClone();
            next.Volume=(Volume+1)%4;
            return next;
        }

        static string Digest(string text)
        {
            uint hash=2166136261;
            foreach(char c in text) hash=unchecked((hash^c)*16777619);
            return hash.ToString("X8",CultureInfo.InvariantCulture);
        }

        public string Encode()
        {
            var list=new List<string>();
            foreach(var pair in records) list.Add(pair.Key+":"+pair.Value.ToString(CultureInfo.InvariantCulture));
            list.Sort(StringComparer.Ordinal);
            var fields=new List<string>{"PM4"};
            foreach(int n in new[]{Wallet,PaidFinishes,Volume,Active,cars,finished,qualified,won,CircuitMs,SprintMs})
                fields.Add(n.ToString(CultureInfo.InvariantCulture));
            for(int car=0;car<GarageBook.Fleet;car++) fields.Add(Parts(car));
            string body=string.Join("|",fields)+"|"+string.Join(",",list);
            return body+"|"+Digest(body);
        }

        // One entry for each kind of part a car ever bought: kind, fitted option, bought options.
        string Parts(int car)
        {
            var text=new List<string>();
            for(int slot=0;slot<GarageBook.Kinds;slot++)
                if(purchased[car][slot]!=0) text.Add(string.Join(".",slot.ToString(CultureInfo.InvariantCulture),
                    GarageBook.Level(installed[car],slot).ToString(CultureInfo.InvariantCulture),purchased[car][slot].ToString(CultureInfo.InvariantCulture)));
            return string.Join(",",text);
        }
        bool ReadParts(int car,string text)
        {
            if(text.Length==0) return true;
            int last=-1;
            foreach(string item in text.Split(','))
            {
                var p=item.Split('.');
                if(p.Length!=3 || !Number(p[0],out int slot) || !Number(p[1],out int fitted) || !Number(p[2],out int bought) ||
                    slot<=last || slot>=GarageBook.Kinds || fitted>15 || bought<1 || bought>ushort.MaxValue) return false;
                last=slot;
                installed[car]=GarageBook.With(installed[car],slot,fitted);
                purchased[car][slot]=(ushort)bought;
            }
            return true;
        }
        static bool Number(string text,out int value)=>int.TryParse(text,NumberStyles.None,CultureInfo.InvariantCulture,out value);

        // Up to PM3 a car had eleven kinds of part with two bits each. The last three were the rear
        // kits of the first three cars, and each came with a front blade.
        bool ReadOldParts(int car,int fitted,int bought)
        {
            if((fitted|bought)>>22!=0) return false;
            for(int slot=0;slot<11;slot++)
            {
                int on=(fitted>>(slot*2))&3,has=(bought>>(slot*2))&3;
                if(on==3 || on>0 && (has&(1<<(on-1)))==0) return false;
                if(slot>=8 && (slot!=8+car && (on|has)!=0 || has>1)) return false;
                foreach(int to in slot>=8?new[]{GarageBook.Aero,GarageBook.Front}:new[]{slot})
                {
                    if(on>0) installed[car]=GarageBook.With(installed[car],to,on);
                    for(int value=1;value<=2;value++) if((has&(1<<(value-1)))!=0) Keep(car,to,value);
                }
            }
            return true;
        }

        public static GarageProfile Decode(string record)
        {
            if(string.IsNullOrEmpty(record)) return null;
            var p=record.Split('|');
            bool now=p[0]=="PM4";
            int count=p[0]=="PM1"?9:p[0]=="PM2"?10:p[0]=="PM3" || now?19:0;
            if(count!=p.Length || p[count-1]!=Digest(record.Substring(0,record.LastIndexOf('|')))) return null;
            int[] v=new int[17];
            for(int i=1;i<=(now?10:count==19?16:7);i++) if(!Number(p[i],out v[i])) return null;
            var data=new GarageProfile {Wallet=v[1],PaidFinishes=v[2]};
            if(count==19)
            {
                data.Volume=v[3]; data.Active=v[4]; data.cars=v[5]; data.finished=v[6];
                data.qualified=v[7]; data.won=v[8]; data.CircuitMs=v[9]; data.SprintMs=v[10];
                if(now) { for(int car=0;car<GarageBook.Fleet;car++) if(!data.ReadParts(car,p[11+car])) return null; }
                else for(int car=0;car<3;car++) if(!data.ReadOldParts(car,v[11+car],v[14+car])) return null;
                if(!now && v[5]>7) return null;
            }
            else
            {
                // Legacy saves contain finish times, but never recorded placings.
                if(v[3]>2 || v[4]>3 || v[5]>1) return null;
                data.Volume=v[4];data.CircuitMs=v[6];data.SprintMs=v[7];
                data.finished=(v[6]>0?1:0)|(v[7]>0?2:0);
                data.installed[0]=GarageBook.With((ulong)v[5],GarageBook.Paint,v[3]);
                data.Keep(0,GarageBook.Tyres,v[5]);
                data.Keep(0,GarageBook.Paint,v[3]);
            }
            if(!data.Valid()) return null;
            if(count!=9 && p[count-2].Length!=0)
                foreach(string item in p[count-2].Split(','))
                {
                    var pair=item.Split(':');
                    if(pair.Length!=2 || string.IsNullOrWhiteSpace(pair[0]) || data.records.ContainsKey(pair[0]) ||
                        !int.TryParse(pair[1],NumberStyles.None,CultureInfo.InvariantCulture,out int ms) || ms<=0) return null;
                    data.records.Add(pair[0],ms);
                }
            return data;
        }

        bool Valid()
        {
            if(Volume>3 || cars>>GarageBook.Fleet!=0 || !Owns(0) || !Owns(Active) || finished>4095 ||
                (qualified&~finished)!=0 || (won&~qualified)!=0 || (qualified&0x888)!=(won&0x888) ||
                Completed(0)!=(CircuitMs>0) || Completed(1)!=(SprintMs>0) || Completed(0)!=(PaidFinishes>0)) return false;
            int results=0;
            for(int i=0;i<12;i++) if(Completed(i))
            {
                if(Lock(i)!="") return false;
                results++;
            }
            if(results>PaidFinishes) return false;
            for(int car=0;car<GarageBook.Fleet;car++)
                for(int slot=0;slot<GarageBook.Kinds;slot++)
                {
                    int fitted=GarageBook.Level(installed[car],slot);
                    if(fitted>0 && (!Has(car,slot,fitted) || GarageBook.Blocked(installed[car],slot,fitted)!="")) return false;
                    if((purchased[car][slot]&1)!=0) return false;
                    for(int value=1;value<16;value++)
                        if((purchased[car][slot]&(1<<value))!=0 && !Has(car,slot,value)) return false;
                }
            return true;
        }
    }

    public interface IProfileFiles
    {
        string Get(string path);
        void Write(string path,string value);
        void Swap(string temp,string destination,string backup);
    }

    sealed class ProfileFiles : IProfileFiles
    {
        public string Get(string path)
        {
            try { return File.ReadAllText(path); }
            catch(FileNotFoundException) { return null; }
            catch(DirectoryNotFoundException) { return null; }
        }
        public void Write(string path,string value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path,value);
        }
        public void Swap(string temp,string destination,string backup)
        {
            if(File.Exists(destination)) File.Replace(temp,destination,backup);
            else File.Move(temp,destination);
        }
    }

    public sealed class LocalGarage
    {
        readonly string path;
        bool protectedFiles, restored;
        public GarageProfile Data { get; private set; } = new GarageProfile();
        public string Notice { get; private set; } = "";
        readonly IProfileFiles files;
        public LocalGarage(string file,IProfileFiles storage=null)
        {
            files=storage ?? new ProfileFiles();
            path=file;
            try
            {
                var raw=files.Get(path);
                var primary=GarageProfile.Decode(raw);
                if(primary!=null) { Data=primary; return; }
                var copy=files.Get(path+".bak");
                var backup=GarageProfile.Decode(copy);
                if(backup!=null) { Data=backup; restored=true; Notice="Recovered backup"; return; }
                if(raw!=null || copy!=null) Protect();
            }
            catch(Exception) { Protect(); }
        }

        void Protect()
        {
            protectedFiles=true;
            Notice="Profile unreadable. Files preserved. Saving disabled.";
        }

        public bool Commit(GarageProfile next)
        {
            if(protectedFiles || next==Data || next==null) return false;
            string temp=path+".new";
            try
            {
                files.Write(temp,next.Encode());
                if(GarageProfile.Decode(files.Get(temp))?.Encode()!=next.Encode()) throw new IOException();
                files.Swap(temp,path,restored ? null : path+".bak");
                Data=next;
                Notice="Saved locally";
                restored=false;
                return true;
            }
            catch(Exception)
            {
                Notice="Save failed. Changes not applied.";
                return false;
            }
        }
    }
}
