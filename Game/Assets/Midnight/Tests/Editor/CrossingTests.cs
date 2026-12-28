using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public sealed class CrossingTests
    {
        static float Second=>1/60f;

        [Test]
        public void EveryRacingLineStaysClearOfTheKerbs()
        {
            float least=float.MaxValue;
            int points=0;
            foreach(var spec in CityBook.Load().events)
            {
                var course=QuayRoute.Validate(spec);
                foreach(char node in CrossingLayout.Nodes)
                {
                    if(!spec.path.Contains(node)) continue;
                    var centre=CityRoads.Node(node);
                    for(float m=0;m<course.Length;m+=1)
                    {
                        var p=course.At(m);
                        // The Skyway passes sixteen metres above Neon Cross.
                        if(p.y>centre.y+5 || (p-centre).sqrMagnitude>98*98) continue;
                        var side=Vector3.Cross(Vector3.up,course.Forward(m)).normalized;
                        float half=course.Line.HalfWidth(m);
                        for(float x=-half;x<=half+.01f;x+=half/4)
                        {
                            points++;
                            foreach(var corner in CrossingLayout.Corners(node)) least=Mathf.Min(least,-corner.Depth(p+side*x));
                        }
                    }
                }
            }
            Assert.Greater(points,10000);
            Assert.Greater(least,-.35f,"a kerb stands on a racing line");
        }

        [Test]
        public void TrafficKeepsOffThePavement()
        {
            float widest=TrafficKind.All.Max(k=>k.Half);
            foreach(var way in TrafficRoads.Get().Ways.Where(w=>CrossingLayout.Is(w.End)))
                foreach(var move in way.Out)
                    for(float s=0;s<move.Length;s+=1)
                        foreach(var corner in CrossingLayout.Corners(way.End))
                            Assert.Less(corner.Depth(move.At(s)),-widest-.2f,$"{way.Start}{way.End}{move.To.End} at {s}");
        }

        [Test]
        public void LightsNeverLetCarsAndPeopleGoTogether()
        {
            foreach(char node in CrossingLayout.Nodes)
            {
                int walks=0;
                for(float t=0;t<CrossingLayout.Cycle*2;t+=.1f)
                {
                    int a=CrossingLayout.Light(node,0,t),b=CrossingLayout.Light(node,1,t);
                    bool walk=CrossingLayout.Walking(node,t)>=0;
                    Assert.IsFalse(a>0 && b>0,node+" two roads at once");
                    Assert.IsFalse(walk && (a>0 || b>0),node+" cars into people");
                    if(walk) walks++;
                }
                Assert.Greater(walks,900);
                // Roads that meet at an angle never share their green light.
                var exits=CrossingLayout.Exits(node);
                foreach(var x in exits) foreach(var y in exits)
                    if(x!=y && x.Group==y.Group) Assert.Greater(Mathf.Abs(Vector3.Dot(x.Way,y.Way)),.8f,x.Road.Id+y.Road.Id);
            }
        }

        [Test]
        public void BuildingsStandOnThePavement()
        {
            foreach(char node in CrossingLayout.Nodes)
            {
                Assert.AreEqual(2,CrossingLayout.Links(node).Count(l=>l.Over));
                var centre=CityRoads.Node(node);
                foreach(var b in CrossingLayout.Buildings(node))
                    foreach(int s in new[]{-1,1}) foreach(float z in new[]{2.4f,-b.Lot.Depth})
                    {
                        var p=b.Lot.Front+b.Lot.Across*(s*b.Lot.Width*.5f)+b.Lot.Face*z;
                        Assert.Greater(CrossingLayout.Corners(node).Max(c=>Mathf.Min(1,c.Depth(p)+((p-centre).magnitude>99?99:0))),.9f,$"{b.Lot.Name} {b.Kind} at {p-centre}");
                        Assert.Less((p-centre).magnitude,101,b.Lot.Name+" "+b.Kind);
                    }
            }
        }

        [Test]
        public void EverybodyCrossesOnTimeAndOnTheStripes()
        {
            foreach(char node in CrossingLayout.Nodes)
            {
                var walk=new CrowdWalk(node);
                int walkers=walk.People.Count(p=>p.Walks);
                Assert.That(walk.People.Length,Is.InRange(300,900));
                Assert.Greater(walkers,200);
                Debug.Log($"CROWD {node} people={walk.People.Length} walkers={walkers}");
                float worst=0;
                int apart=0,close=0;
                for(float t=1;t<CrossingLayout.Cycle*2+1;t+=Second)
                {
                    walk.Step(t,Second,9999,false);
                    bool go=CrossingLayout.Walking(node,t)>=0;
                    if(Mathf.RoundToInt(t*60)%15!=0) continue;
                    foreach(var p in walk.People)
                    {
                        Assert.IsFalse(float.IsNaN(p.At.x+p.Yaw+p.Phase));
                        if(!go) Assert.IsTrue(CrossingLayout.Paved(node,p.At),$"{node}: somebody stands on the road at {p.At-walk.Centre}, {CrossingLayout.Second(node,t):F1} s");
                        else if(p.OnRoad) worst=Mathf.Max(worst,CrossingLayout.Links(node).Min(l=>Mathf.Abs(Vector3.Dot(p.At-l.Start,l.Side))));
                        foreach(var b in CrossingLayout.Buildings(node)) Assert.IsFalse(b.Covers(p.At,.2f),$"{node}: inside {b.Kind} at {p.At-walk.Centre}");
                    }
                    if(go) for(int i=0;i<walk.People.Length;i++) for(int j=i+1;j<walk.People.Length;j++)
                    {
                        if(!walk.People[i].OnRoad || !walk.People[j].OnRoad) continue;
                        float d=(walk.People[i].At-walk.People[j].At).sqrMagnitude;
                        if(d<1) apart++;
                        if(d<.28f*.28f) close++;
                    }
                }
                Assert.Less(worst,8);
                Assert.Less(close,apart*.06f,"people walk through each other");
            }
        }

        [TestCase(8f)][TestCase(24f)][TestCase(60f)]
        public void NoCarEverTouchesAnybody(float speed)
        {
            foreach(char node in CrossingLayout.Nodes)
            {
                var walk=new CrowdWalk(node);
                var exits=CrossingLayout.Exits(node);
                float start=0;
                while(CrossingLayout.Walking(node,start)<0) start+=1;
                int met=0;
                for(int run=0;run<exits.Count;run++)
                {
                    walk.Rest();
                    var f=-exits[run].Way;
                    float at=-90,t=start;
                    // Straight through the middle, right after the people have got their light.
                    for(;t<start+40;t+=Second)
                    {
                        if(t>start+9) at=Mathf.Min(70,at+speed*Second);
                        bool moves=t>start+9 && at<70;
                        walk.CarCount=1;
                        walk.Cars[0]=new CrowdWalk.Car{At=walk.Centre+f*at-Vector3.Cross(Vector3.up,f)*3,Facing=f,Velocity=moves?f*speed:Vector3.zero,Half=1,Front=2.35f,Rear=2.35f};
                        walk.Step(t,Second,9999,false);
                        foreach(var p in walk.People)
                        {
                            if(!p.OnRoad) continue;
                            var d=p.At-walk.Cars[0].At;
                            float ahead=Mathf.Abs(Vector3.Dot(d,f)),beside=Mathf.Abs(Vector3.Dot(d,Vector3.Cross(Vector3.up,f)));
                            Assert.IsFalse(ahead<2.6f && beside<1.25f,$"{node} {exits[run].Road.Id} hit at {speed} m/s");
                            if(ahead<6 && beside<5) met++;
                        }
                    }
                }
                Assert.Greater(met,10);
            }
        }

        [Test]
        public void CarsWaitForTheirLight()
        {
            foreach(char node in CrossingLayout.Nodes)
            {
                var flow=new TrafficFlow(TrafficRoads.Get(),node*3){Goal=54};
                var centre=CityRoads.Node(node);
                var view=new TrafficView{Here=false,Car=centre,Facing=Vector3.forward,Eye=centre+Vector3.up*2,Look=Vector3.forward};
                float t=200;
                view.Lights=t;
                flow.Fill(view);
                int crossed=0,late=0;
                var before=new bool[TrafficFlow.Most];
                for(int i=0;i<60*300;i++)
                {
                    t+=Second;view.Lights=t;
                    flow.Step(Second,view);
                    for(int k=0;k<TrafficFlow.Most;k++)
                    {
                        var d=flow.Drivers[k];
                        // Over the line: the nose has passed the point where a move holds.
                        bool now=d.Active && d.Crossing && d.Move.From.End==node && d.S+d.Size.Front>d.Move.Hold+.8f;
                        if(now && !before[k] && d.Age>3)
                        {
                            crossed++;
                            if(CrossingLayout.Light(node,d.Move.From.Group,t)==0) late++;
                        }
                        before[k]=now;
                        // The last ones are gone before anybody walks.
                        if(i>600 && now && CrossingLayout.Walking(node,t)>6 && !d.Blocked)
                            Assert.IsTrue((d.Position-centre).magnitude>40 || d.Speed<.1f || d.Age<4,$"{node}: a {d.Size.Name} between the people at {d.Position-centre}, {CrossingLayout.Walking(node,t):F1} s, {d.Speed:F1} m/s, {d.Age:F0} s old, room {d.Room:F0}");
                    }
                }
                Debug.Log($"LIGHTS {node} crossed={crossed} late={late}");
                Assert.Greater(crossed,24);
                Assert.LessOrEqual(late,crossed/25);
            }
        }
    }
}
