using UnityEngine;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        // Each road gets readable destinations from both ends. Keep the centre of the
        // junction open so a driver can see the next sign before picking a branch.
        void DirectionSigns(Street e)
        {
            foreach(char start in e.Id)
            {
                if(start==MarketRoad.Node) continue;
                var centre=e.From(start,115);
                var f=(e.From(start,116)-centre).normalized;
                var side=Vector3.Cross(Up,f);
                string name=CityRoads.Name(e.Other(start)).ToUpperInvariant();
                string lit=DistrictColour(NightDistrict.Zone(e.Id));
                for(int j=-1;j<=1;j+=2)
                {
                    Solid(Steel,centre+side*j*15.2f+Up*4.8f,f,.45f,9.6f,.55f);
                    Solid(lit,centre+side*j*15.2f+Up*7.3f,f,.6f,1.25f,.65f,6);
                }
                Solid(Steel,centre+Up*9.6f,f,31,.51f,.66f);
                Sign(name,centre+Up*9.7f-f*.55f,-f,Mathf.Min(.42f,26f/(name.Length*6+2)),lit);
            }
        }

        static string DistrictColour(int zone)
        {
            switch(zone)
            {
                case 1:case 6:return "FF8566";
                case NightDistrict.Chinatown:return "FF6A4A";
                case 0:case 5:case 7:case NightDistrict.Hills:case NightDistrict.Crest:return Honey;
                case 2:case 4:case 8:return "64D5FF";
                case NightDistrict.Cyber:return "FF2E88";
                default:return Mint;
            }
        }
    }
}
