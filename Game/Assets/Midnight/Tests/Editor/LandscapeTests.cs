using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class LandscapeTests
    {
        [Test]
        public void TerrainStaysBelowBothLanesAndTheJunctionDiscs()
        {
            var land=new CityLandscape();
            int probes=0;
            float gap=float.MaxValue;
            void Probe(Vector3 p)
            {
                probes++;
                gap=Mathf.Min(gap,p.y-land.Elevation(p));
            }
            foreach(var link in CityRoads.Links)
                for(float m=0;m<link.Line.Length;m+=4)
                    for(int side=-14;side<=14;side+=7) Probe(link.Line.Lane(m,side));
            foreach(var p in CityRoads.Nodes)
                for(int deg=0;deg<360;deg+=4)
                    for(int r=0;r<=100;r+=10)
                        Probe(p+Quaternion.Euler(0,deg,0)*Vector3.forward*r);
            Debug.Log($"LANDSCAPE terrain probes={probes} minimumGap={gap:F2}");
            Assert.Greater(gap,.35f);
        }

        [Test]
        public void EveryDistrictHasAClearLandmark()
        {
            var seen=new HashSet<int>();
            foreach(var site in CityLandscape.Sites)
            {
                string path=site.Approach;
                var approach=CityRoads.Between(path[0],path[1]);
                Assert.IsTrue(seen.Add(NightDistrict.Zone(approach.Id)));
                for(char node='A';node<=CityRoads.Last;node++)
                {
                    if(node!=MarketRoad.Node)
                        Assert.IsFalse(site.Contains(CityRoads.Node(node),CityRoads.Junction),site.Name);
                    else
                    {
                        var exits=MarketRoad.Exits();
                        for(int i=0;i<exits.Count;i++)
                        {
                            var corner=new MarketRoad.Corner(exits[i],exits[(i+1)%exits.Count]);
                            for(int k=0;k<=40;k++)
                                Assert.IsFalse(site.Contains(corner.At(k/40f),5),site.Name);
                        }
                    }
                }
                foreach(var link in CityRoads.Links)
                    for(float m=0;m<link.Line.Length;m+=8)
                        if(site.Contains(link.Line.At(m),CityRoads.HalfWidth+5))
                            Assert.Fail(site.Name+" overlaps "+link.Id);
            }
            Assert.AreEqual(8,seen.Count);
            Assert.IsFalse(seen.Contains(4) || seen.Contains(5));
        }
    }
}
