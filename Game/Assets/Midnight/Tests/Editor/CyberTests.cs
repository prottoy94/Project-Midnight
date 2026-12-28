using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class CyberTests
    {
        static Street[] Roads=>CityRoads.Links.Where(e=>NightDistrict.Zone(e.Id)==NightDistrict.Cyber).ToArray();

        [Test]
        public void SevenRoadsJoinTheDistrictToTheCity()
        {
            Assert.AreEqual(7,Roads.Length);
            foreach(char node in CyberLayout.Nodes)
            {
                Assert.AreEqual(3,Roads.Count(e=>e.Id.IndexOf(node)>=0),node.ToString());
                Assert.IsTrue(SignFont.Has(node));
                Assert.Greater(CityRoads.Directions('G',node).Length,2);
            }
            // The sky deck crosses the street with room for the great cars of the air below nobody's roof.
            var deck=CityRoads.Between(CyberLayout.Deck[0],CyberLayout.Deck[1]).Line;
            var street=CityRoads.Between(CyberLayout.Street[0],CyberLayout.Street[1]).Line;
            float least=float.MaxValue,rise=0;
            for(float m=0;m<deck.Length;m+=2)
            {
                var p=deck.At(m);
                float at=street.Nearest(new Vector3(p.x,street.At(street.Length*.5f).y,p.z),out _);
                var q=street.At(at);
                float gap=new Vector2(p.x-q.x,p.z-q.z).magnitude;
                if(gap<least) { least=gap;rise=p.y-q.y; }
            }
            Assert.Less(least,3);
            Assert.Greater(rise,20);
        }

        [Test]
        public void HousesStandOnLandAndClearOfEveryRoad()
        {
            var plots=CyberLayout.Plots;
            Assert.Greater(plots.Count,1000);
            for(int i=0;i<plots.Count;i++)
            {
                var p=plots[i];
                foreach(int x in new[]{-1,1}) foreach(int z in new[]{-1,1})
                {
                    var c=p.Point(x*p.Width*.5f,0,z*p.Depth*.5f);
                    Assert.IsTrue(CyberLayout.OnLand(c.x,c.z,0),$"plot {i} stands in the water at {c}");
                }
                for(int k=i+1;k<plots.Count;k++) Assert.IsFalse(p.Meets(plots[k],-.05f),$"plots {i} and {k} overlap");
                foreach(char node in CyberLayout.Nodes)
                {
                    var n=CityRoads.Node(node);
                    Assert.Greater(p.Clearance(n.x,n.z),112,$"plot {i} at {node}");
                }
            }
            foreach(var road in CityRoads.Links)
                for(float m=0;m<road.Line.Length;m+=9)
                {
                    var at=road.Line.At(m);
                    if((at-CyberLayout.Centre).sqrMagnitude>1900*1900) continue;
                    for(int i=0;i<plots.Count;i++)
                        if(plots[i].Clearance(at.x,at.z)<18.9f) Assert.Fail($"plot {i} stands on {road.Id} at {m:F0}");
                }
        }

        [Test]
        public void NothingFliesIntoARoad()
        {
            foreach(var way in CyberLayout.Lanes)
            {
                Assert.Greater(way.Length,20);
                foreach(var p in way)
                    foreach(var road in Roads)
                    {
                        road.Line.Nearest(p,out float d);
                        Assert.Greater(d,18*18,road.Id+" at "+p);
                    }
            }
            foreach(var b in CyberLayout.Bridges)
                foreach(var road in Roads)
                    for(int i=0;i<=20;i++)
                    {
                        var p=Vector3.Lerp(b.From,b.To,i/20f);
                        road.Line.Nearest(p,out float d);
                        Assert.Greater(d,7*7,road.Id+" below a walkway");
                    }
        }

        [Test]
        public void TheAirChangesOnTheWayIn()
        {
            Assert.AreEqual(1,CyberLayout.Inside(CyberLayout.Centre+Vector3.up*40),.001f);
            foreach(char node in CityRoads.Ids)
                if(CyberLayout.Nodes.IndexOf(node)<0) Assert.AreEqual(0,CyberLayout.Inside(CityRoads.Node(node)),.001f,node.ToString());
                else Assert.Greater(CyberLayout.Inside(CityRoads.Node(node)),.9f,node.ToString());
        }
    }
}
