using System;
using System.IO;
using System.Globalization;

namespace Midnight
{
    public sealed class GarageProfile
    {
        public int Wallet { get; private set; }
        public int PaidFinishes { get; private set; }
        public int Paint { get; private set; }
        public int Volume { get; private set; } = 2;
        public bool Tyres { get; private set; }
        public int CircuitMs { get; private set; }
        public int SprintMs { get; private set; }
        public bool FerryOpen => CircuitMs>0;
        public const int Price=600;

        public GarageProfile Finish(int attempt,bool sprint,int place,int ms)
        {
            if(attempt!=PaidFinishes+1 || ms<1 || place<1 || place>4 || (sprint && !FerryOpen))
                return this;
            var next=(GarageProfile)MemberwiseClone();
            next.PaidFinishes=attempt;
            next.Wallet=checked(Wallet+Reward(place));
            if(sprint) next.SprintMs=SprintMs==0 ? ms : Math.Min(SprintMs,ms);
            else next.CircuitMs=CircuitMs==0 ? ms : Math.Min(CircuitMs,ms);
            return next;
        }

        public static int Reward(int place) => 600+(4-place)*100;
        public GarageProfile Buy()
        {
            if(Tyres || Wallet<Price) return this;
            var next=(GarageProfile)MemberwiseClone();
            next.Wallet-=Price;
            next.Tyres=true;
            return next;
        }

        public GarageProfile Change(bool paint)
        {
            var next=(GarageProfile)MemberwiseClone();
            if(paint) next.Paint=(Paint+1)%3;
            else next.Volume=(Volume+1)%4;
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
            var body=FormattableString.Invariant($"PM1|{Wallet}|{PaidFinishes}|{Paint}|{Volume}|{(Tyres?1:0)}|{CircuitMs}|{SprintMs}");
            return body+"|"+Digest(body);
        }

        public static GarageProfile Decode(string record)
        {
            if(string.IsNullOrEmpty(record)) return null;
            var parts=record.Split('|');
            if(parts.Length!=9 || parts[0]!="PM1" || parts[8]!=Digest(record.Substring(0,record.LastIndexOf('|')))) return null;
            int[] v=new int[8];
            for(int i=1;i<=7;i++)
                if(!int.TryParse(parts[i],NumberStyles.None,CultureInfo.InvariantCulture,out v[i])) return null;
            if(v[3]>2 || v[4]>3 || v[5]>1 || (v[6]==0 && (v[7]!=0 || v[2]!=0))) return null;
            return new GarageProfile {Wallet=v[1],PaidFinishes=v[2],Paint=v[3],Volume=v[4],
                Tyres=v[5]!=0,CircuitMs=v[6],SprintMs=v[7]};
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
