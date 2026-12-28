using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    // North Crest: the mountain roads between Lantern Summit and Akari Pass.
    public sealed class NorthTests
    {
        static readonly string[] Roads={"56","67","68","87","79","89","9O"};
        static readonly CityLandscape land=new CityLandscape();
        static RoadLine Line(string id)=>CityRoads.Between(id[0],id[1]).Line;

        [Test] public void TheRoadsFollowTheHillRoadRules()
        {
            float km=0;
            foreach(string id in Roads)
            {
                var line=Line(id);
                Assert.AreEqual(NightDistrict.Crest,NightDistrict.Zone(id),id);
                Assert.That(line.HalfWidth(line.Length*.5f),Is.InRange(9.9f,12.1f),id);
                Assert.AreEqual(CityRoads.HalfWidth,line.HalfWidth(90),.01f,"the junction keeps its width");
                float tightest=float.MaxValue,climb=0;
                for(float m=60;m<line.Length-60;m+=4)
                {
                    var a=line.Forward(m-8);var b=line.Forward(m+8);
                    climb=Mathf.Max(climb,Mathf.Abs(line.Forward(m).y));
                    a.y=b.y=0;
                    float turn=Vector3.Angle(a,b)*Mathf.Deg2Rad;
                    if(turn>.001f) tightest=Mathf.Min(tightest,16/turn);
                }
                Debug.Log($"NORTH CREST {id} metres={line.Length:F0} radius={tightest:F0} grade={climb:F3}");
                Assert.Greater(tightest,44,id);
                Assert.Less(climb,.10f,id);
                km+=line.Length/1000;
            }
            Assert.That(km,Is.InRange(8f,10.5f));
        }

        [Test] public void TheBridgeStandsHighAboveTheStream()
        {
            var line=Line("67");
            var span=CityLandscape.Span;
            Assert.That(span.y-span.x,Is.InRange(80f,180f));
            var middle=line.At((span.x+span.y)*.5f);
            Assert.Greater(middle.y-land.Elevation(middle),35);
            for(float m=span.x;m<=span.y;m+=3)
                for(int side=-12;side<=12;side+=6) Assert.Less(land.Elevation(line.Lane(m,side)),line.At(m).y-1.4f,$"{m} m");
            // The water falls from the ridge to the floor of the gorge, in sight of the bridge.
            var foot=CityLandscape.StreamAt(0);
            Assert.Greater(CityLandscape.Lip.y-foot.y,60);
            Assert.That(Vector3.Distance(foot,middle),Is.InRange(120f,220f));
        }

        [Test] public void DriversSeeTheFallsFromBothSides()
        {
            // The upper half of the falls stands free over the bowl: from the west from close by,
            // and from the lake straight ahead over more than two hundred metres.
            var line=Line("67");
            foreach(var (from,to) in new[]{(755f,980f),(980f,1320f)})
                for(float m=from;m<=to;m+=15)
                {
                    var eye=line.At(m)+Vector3.up*2.6f;
                    var water=new Vector3(-612,223,3536);
                    for(float s=.02f;s<.9f;s+=.02f)
                    {
                        var p=Vector3.Lerp(eye,water,s);
                        Assert.Less(land.Elevation(p),p.y,$"{m} m, {s:P0} of the way");
                    }
                }
            // Between the road and the falls a tall tree would stand in the way. A low bush would not.
            for(float s=.3f;s<.8f;s+=.2f)
            {
                var p=Vector3.Lerp(line.At(1000),new Vector3(-612,170,3546),s);p.y=land.Elevation(p);
                Assert.IsTrue(CityLandscape.HidesFalls(p,20),$"{s:P0}");
                Assert.IsFalse(CityLandscape.HidesFalls(p,2),$"{s:P0}");
            }
        }

        [Test] public void LeavesFallOnlyBelowTheMaples()
        {
            Assert.Greater(CityWeather.Leaves(Line("56").At(Line("56").Length*.5f)),.95f);
            Assert.Greater(CityWeather.Leaves(CityRoads.Node('6')),.95f);
            foreach(char node in "EDNO789") Assert.AreEqual(0,CityWeather.Leaves(CityRoads.Node(node)),node.ToString());
        }

        [Test] public void TheLakeLiesBelowEveryRoad()
        {
            foreach(string id in Roads)
                for(float m=0;m<Line(id).Length;m+=8)
                {
                    var p=Line(id).At(m);
                    Assert.Greater(p.y,CityLandscape.LakeLevel+3,id);
                    Assert.Greater(CityLandscape.Shore(p.x,p.z),16,$"{id} stands in the lake at {m} m");
                }
            // The pavilion stands in the water, and its platform touches no ground.
            var hall=CityLandscape.Pavilion;
            for(int turn=0;turn<360;turn+=15)
                Assert.Less(land.Elevation(hall+Quaternion.Euler(0,turn,0)*Vector3.forward*18),CityLandscape.LakeLevel-.5f);
            // Water runs downhill all the way.
            float last=float.MaxValue;
            for(float t=0;t<=1;t+=.02f)
            {
                var p=CityLandscape.StreamAt(t);
                Assert.LessOrEqual(p.y,last+.15f,$"{t}");
                last=p.y;
            }
        }

        [Test] public void TheTerracesSeeTheCityAndTheLake()
        {
            var eye=CityRoads.Node('8');
            for(int turn=126;turn<=214;turn+=4)
                for(float far=150;far<1700;far+=25)
                {
                    var p=eye+Quaternion.Euler(0,turn,0)*Vector3.forward*far;
                    Assert.Less(land.Elevation(p),eye.y-2-.012f*far,$"{turn} degrees at {far} m");
                }
            // From a car near the rail, over the edge of the road and the rail of the terrace.
            foreach(var (node,from,to) in new[]{('8',0,36),('7',-16,66),('9',-54,-26)})
            {
                var middle=CityRoads.Node(node);
                int water=0;
                for(int turn=from;turn<=to;turn+=4)
                {
                    var f=Quaternion.Euler(0,turn,0)*Vector3.forward;
                    var o=middle+f*92+Vector3.up*2.4f;
                    for(float far=130;far<1300;far+=30)
                    {
                        var p=middle+f*far;
                        if(CityLandscape.Shore(p.x,p.z)>0) continue;
                        p.y=CityLandscape.LakeLevel;
                        bool free=Mathf.Lerp(o.y,p.y,17/(far-92))>middle.y-1.05f;
                        for(float d=100;d<far-4 && free;d+=6) free=land.Elevation(middle+f*d)<Mathf.Lerp(o.y,p.y,(d-92)/(far-92));
                        if(free) water++;
                    }
                }
                Assert.Greater(water,70,"water in sight from "+node);
            }
        }

        [Test] public void TheGalleryKeepsTheRainOffAndLetsTrafficThrough()
        {
            var shed=QuayStreets.Shed;
            var line=Line("79");
            Assert.That(shed.y-shed.x,Is.InRange(140f,240f));
            Assert.Greater(QuayStreets.ShedHeight,5.5f);
            var roofs=CityWeather.Roofs();
            for(float m=shed.x+3;m<shed.y-3;m+=6)
                foreach(int side in new[]{-9,0,9})
                {
                    Assert.IsTrue(CityWeather.Under(roofs,line.Lane(m,side)+Vector3.up),$"{m} m, {side}");
                    Assert.IsFalse(CityWeather.Under(roofs,line.Lane(m,side)+Vector3.up*9));
                }
            Assert.IsFalse(CityWeather.Under(roofs,line.At(shed.x-20)+Vector3.up));
            // The lake side is open: the shoulder stays below the road, and then the land drops away.
            for(float m=shed.x;m<shed.y;m+=6)
            {
                Assert.Less(land.Elevation(line.Lane(m,-20)),line.At(m).y-.3f,$"{m} m");
                Assert.Less(land.Elevation(line.Lane(m,-30)),line.At(m).y-4,$"{m} m");
            }
        }

        [Test] public void MistThickensWithHeightAndStaysInTheNorth()
        {
            float last=0;
            for(float y=150;y<330;y+=10)
            {
                float now=CityWeather.Vale(new Vector3(300,y,3800));
                Assert.GreaterOrEqual(now,last);
                last=now;
            }
            Assert.Less(CityWeather.Vale(CityLandscape.Pavilion+Vector3.up*3),.0015f);
            Assert.Greater(last,.015f);
            Assert.AreEqual(0,CityWeather.Vale(CityRoads.Node('E')));
        }

        [Test] public void NewRacesUseEveryNewRoad()
        {
            var events=CityBook.Load().events;
            var added=events.Where(e=>e.path.IndexOfAny(new[]{'6','7','8','9'})>=0).ToArray();
            Assert.AreEqual(4,added.Length);
            foreach(var item in added)
            {
                Assert.Greater(System.Array.IndexOf(events,item),26,item.id);
                for(int i=2;i<=item.path.Length;i++) Assert.IsTrue(QuayRoute.CanAppend(item.path.Substring(0,i-1),item.path[i-1]),item.path+" at "+i);
            }
            foreach(string id in Roads) Assert.IsTrue(added.Any(e=>e.path.Contains(id) || e.path.Contains(""+id[1]+id[0])),id);
        }
    }
}
