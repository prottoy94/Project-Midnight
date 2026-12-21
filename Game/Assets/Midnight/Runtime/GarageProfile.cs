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
        int[] installed=new int[3],purchased=new int[3];
        Dictionary<string,int> records=new Dictionary<string,int>();
        public int Paint=>GarageBook.Level(Build(Active),GarageBook.Paint);
        public bool Tyres=>GarageBook.Level(Build(Active),GarageBook.Tyres)>0;
        public bool FerryOpen=>Completed(0);
        public bool Champion=>Won(11);
        public int Build(int car)=>installed[car];
        public bool Owns(int car)=>car>=0 && car<3 && (cars&(1<<car))!=0;
        public bool Has(int car,int slot,int level)=>Owns(car) && GarageBook.Fits(car,slot,level) &&
            (level==0 || (purchased[car]&GarageBook.Item(slot,level))!=0);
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
            if(car<0 || car>=3 || Active==car) return this;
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
            if(!GarageBook.Fits(Active,slot,level) || GarageBook.Level(installed[Active],slot)==level) return this;
            int cost=Has(Active,slot,level)?0:GarageBook.Current.slots[slot].Price(level);
            if(Wallet<cost) return this;
            var next=(GarageProfile)MemberwiseClone();
            next.Wallet-=cost;
            next.installed=(int[])installed.Clone();
            next.purchased=(int[])purchased.Clone();
            next.installed[Active]=GarageBook.With(installed[Active],slot,level);
            if(level>0) next.purchased[Active]|=GarageBook.Item(slot,level);
            return next;
        }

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
            var fields=new[]{Wallet,PaidFinishes,Volume,Active,cars,finished,qualified,won,CircuitMs,SprintMs,
                installed[0],installed[1],installed[2],purchased[0],purchased[1],purchased[2]};
            string body="PM3|"+string.Join("|",Array.ConvertAll(fields,n=>n.ToString(CultureInfo.InvariantCulture)))+"|"+string.Join(",",list);
            return body+"|"+Digest(body);
        }

        public static GarageProfile Decode(string record)
        {
            if(string.IsNullOrEmpty(record)) return null;
            var p=record.Split('|');
            int count=p[0]=="PM1"?9:p[0]=="PM2"?10:p[0]=="PM3"?19:0;
            if(count!=p.Length || p[count-1]!=Digest(record.Substring(0,record.LastIndexOf('|')))) return null;
            int[] v=new int[17];
            for(int i=1;i<=(count==19?16:7);i++)
                if(!int.TryParse(p[i],NumberStyles.None,CultureInfo.InvariantCulture,out v[i])) return null;
            var data=new GarageProfile {Wallet=v[1],PaidFinishes=v[2]};
            if(count==19)
            {
                data.Volume=v[3]; data.Active=v[4]; data.cars=v[5]; data.finished=v[6];
                data.qualified=v[7]; data.won=v[8]; data.CircuitMs=v[9]; data.SprintMs=v[10];
                for(int car=0;car<3;car++)
                {
                    data.installed[car]=v[11+car];
                    data.purchased[car]=v[14+car];
                }
            }
            else
            {
                // Legacy saves contain finish times, but never recorded placings.
                if(v[3]>2 || v[4]>3 || v[5]>1) return null;
                data.Volume=v[4];data.CircuitMs=v[6];data.SprintMs=v[7];
                data.finished=(v[6]>0?1:0)|(v[7]>0?2:0);
                data.installed[0]=GarageBook.With(v[5],GarageBook.Paint,v[3]);
                data.purchased[0]=v[5]|(v[3]>0?GarageBook.Item(GarageBook.Paint,v[3]):0);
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
            if(Volume>3 || cars>7 || !Owns(0) || !Owns(Active) || finished>4095 ||
                (qualified&~finished)!=0 || (won&~qualified)!=0 || (qualified&0x888)!=(won&0x888) ||
                Completed(0)!=(CircuitMs>0) || Completed(1)!=(SprintMs>0) || Completed(0)!=(PaidFinishes>0)) return false;
            int results=0;
            for(int i=0;i<12;i++) if(Completed(i))
            {
                if(Lock(i)!="") return false;
                results++;
            }
            if(results>PaidFinishes) return false;
            for(int car=0;car<3;car++)
            {
                if((installed[car]|purchased[car])>>22!=0) return false;
                for(int slot=0;slot<11;slot++)
                {
                    int fitted=GarageBook.Level(installed[car],slot);
                    if(fitted>0 && !Has(car,slot,fitted)) return false;
                    for(int value=1;value<=2;value++)
                        if((purchased[car]&GarageBook.Item(slot,value))!=0 && !Has(car,slot,value)) return false;
                }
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
