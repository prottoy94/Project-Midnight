using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Midnight.Tests
{
    public sealed class TrafficTests
    {
        static TrafficRoads Roads=>TrafficRoads.Get();
        static TrafficView From(Vector3 p,Vector3 f,bool here=false)=>
            new TrafficView{Here=here,Car=p,Facing=f,Eye=p-f*7+Vector3.up*2,Look=f};
        static Vector3 Right(Vector3 f)=>Vector3.Cross(Vector3.up,f).normalized;

        [Test]
        public void EverybodyKeepsLeft()
        {
            Assert.AreEqual(CityRoads.Links.Count()*2,Roads.Ways.Count);
            float widest=TrafficKind.All.Max(k=>k.Half);
            foreach(var way in Roads.Ways)
                for(float m=way.First;m<way.Last;m+=9)
                    for(int lane=0;lane<2;lane++)
                    {
                        float left=way.Offset(lane,m);
                        var gap=way.At(m,left)-way.At(m,0);
                        Assert.Less(Vector3.Dot(gap,Right(way.Forward(m))),-1.9f,way.Road.Id);
                        Assert.Greater(left-widest,.3f,way.Road.Id);
                        Assert.Less(left+widest,way.Half(m)-.1f,way.Road.Id);
                        // A car of the player fits between two buses side by side with the kerb.
                        if(lane==1) Assert.Greater(left-way.Offset(0,m),widest+1.05f,way.Road.Id);
                    }
        }

        [Test]
        public void WaysThroughJunctionsMeetTheLanes()
        {
            foreach(var way in Roads.Ways)
            {
                Assert.IsNotEmpty(way.Out,way.Road.Id);
                Assert.Greater(way.Last-way.First,40,way.Road.Id);
                foreach(var move in way.Out)
                {
                    string name=way.Start+">"+way.End+">"+move.To.End;
                    Assert.AreEqual(way.End,move.To.Start,name);
                    Assert.Less((move.At(0)-way.At(way.Last,way.Offset(move.Lane,way.Last))).magnitude,.05f,name);
                    Assert.Less((move.At(move.Length)-move.To.At(move.To.First,move.To.Offset(move.Exit,move.To.First))).magnitude,.05f,name);
                    Assert.Less(move.Hold,move.Length,name);
                    for(float s=0;s<move.Length;s+=2)
                    {
                        Assert.Greater(move.Speed(s),1.5f,name);
                        Assert.Greater(Vector3.Dot(move.Forward(s),move.Forward(Mathf.Min(move.Length,s+2))),.7f,name);
                    }
                }
            }
        }

        [Test]
        public void TheWorkshopStaysClear()
        {
            foreach(var way in Roads.Ways) foreach(var move in way.Out)
                for(float s=0;s<move.Length;s+=1)
                    Assert.Greater((move.At(s)-QuayStreets.Bay).magnitude,12,way.Road.Id);
        }

        [Test]
        public void EveryDistrictHasItsOwnMix()
        {
            Assert.AreEqual(NightDistrict.Names.Length,TrafficKind.Zones);
            for(int zone=0;zone<TrafficKind.Zones;zone++) Assert.AreEqual(100,TrafficKind.Total(zone),NightDistrict.Names[zone]);
            foreach(var road in CityRoads.Links)
            {
                Assert.AreEqual(0,TrafficKind.Pick(road.Id,0));
                Assert.That(TrafficKind.Pick(road.Id,.9999f),Is.InRange(0,TrafficKind.All.Length-1));
            }
        }

        [TestCase('D')][TestCase('G')][TestCase('E')][TestCase('K')][TestCase('5')][TestCase('L')]
        public void CrossingsWorkWithoutABump(char node)
        {
            var flow=new TrafficFlow(Roads,node*7+1){Goal=54};
            var view=From(CityRoads.Node(node),Vector3.forward);
            flow.Fill(view);
            // Few roads meet at Lantern Summit, so fewer vehicles find a place there.
            Assert.Greater(flow.Count,node=='5'?25:40);
            float worst=0,speed=0;
            string who="";
            int counted=0;
            for(int t=0;t<90*60;t++)
            {
                flow.Step(1/60f,view);
                if(t%20!=0) continue;
                for(int i=0;i<TrafficFlow.Most;i++)
                {
                    var a=flow.Drivers[i];
                    if(!a.Active) continue;
                    speed+=a.Speed;counted++;
                    if(a.Wait>worst) { worst=a.Wait;who=$"{a.Size.Name} from {a.Way.Start}{a.Way.End} to {a.Move?.To.End} at {a.Position}, {a.Way.Last-a.M:F0} m left, crossing {a.Crossing} {a.S:F0}, room {a.Room:F1}, line {a.Line:F1}, ticket {a.Ticket}, granted {a.Granted}, blocked {a.Blocked}, {t/60} s {(a.Wait>45?flow.Why(a):"")}"; }
                    for(int j=i+1;j<TrafficFlow.Most;j++)
                    {
                        var b=flow.Drivers[j];
                        if(b.Active && TrafficFlow.Touch(a,b,0)) Assert.Fail($"{a.Size.Name} touches {b.Size.Name} at {a.Position} after {t/60} s");
                    }
                }
            }
            Assert.Less(worst,61,"somebody waits for ever: "+who);
            // On average more than 20 km/h, with all the waiting and with the busiest traffic around one junction.
            // With traffic lights two of three seconds are red, because everybody on foot crosses at once.
            Assert.Greater(speed/counted*3.6f,CrossingLayout.Is(node)?8:20);
        }

        [Test]
        public void AParkedPlayerIsPassedAndNeverHit()
        {
            var car=TrafficKind.All[1];
            foreach(int pick in new[]{3,22,47,80})
                for(int lane=0;lane<2;lane++)
                {
                    var way=Roads.Ways[pick];
                    float m=(way.First+way.Last)*.5f;
                    var flow=new TrafficFlow(Roads,pick*3+lane){Goal=54};
                    var view=From(way.At(m,way.Offset(lane,m)),way.Forward(m),true);
                    flow.Fill(view);
                    for(int t=0;t<60*60;t++)
                    {
                        flow.Step(1/60f,view);
                        foreach(var d in flow.Drivers)
                            if(d.Active && TrafficFlow.Touch(d.Position,d.Facing,d.Size,view.Car,view.Facing,car,0))
                                Assert.Fail($"{d.Size.Name} hits the player in {way.Road.Id} lane {lane} after {t/60} s");
                        // Whoever squeezes past must not cut up the cars in the other lane either.
                        if(t%6==0) for(int i=0;i<TrafficFlow.Most;i++) for(int j=i+1;j<TrafficFlow.Most;j++)
                        {
                            TrafficDriver a=flow.Drivers[i],b=flow.Drivers[j];
                            if(a.Active && b.Active && TrafficFlow.Touch(a,b,0))
                                Assert.Fail($"{a.Size.Name} touches {b.Size.Name} at {a.Position} in {way.Road.Id} lane {lane} after {t/60} s");
                        }
                    }
                }
        }

        // Cars that queue at the end of a road leave a player alone who passes them on the other side.
        internal static string PassTheQueue(int seed)
        {
            var way=Roads.Ways.First(w=>w.Start=='F' && w.End=='D');
            var flow=new TrafficFlow(Roads,seed){Goal=54};
            float m=way.First+6;
            for(int t=0;t<56*60;t++)
            {
                bool drives=t>38*60;
                if(drives) m+=20/60f;
                var f=way.Forward(m);
                var view=From(way.At(m,way.Offset(1,m)),f,drives);
                if(drives) view.Velocity=f*20;
                if(t==0) flow.Fill(view);
                flow.Step(1/60f,view);
                if(drives && t%6==0) for(int i=0;i<TrafficFlow.Most;i++) for(int j=i+1;j<TrafficFlow.Most;j++)
                {
                    TrafficDriver a=flow.Drivers[i],b=flow.Drivers[j];
                    if(a.Active && b.Active && TrafficFlow.Touch(a,b,0)) return $"{a.Size.Name} touches {b.Size.Name} at {a.Position} after {t/60} s, seed {seed}";
                }
            }
            return null;
        }
        [Test]
        public void AQueueStaysCalmWhenThePlayerPasses()
        {
            for(int seed=1;seed<=12;seed++) Assert.IsNull(PassTheQueue(seed));
        }

        [Test]
        public void NobodyAppearsInSight()
        {
            var way=Roads.Ways.First(w=>w.Start=='E' && w.End=='F');
            var view=From(way.At(way.Length*.5f,5),way.Forward(way.Length*.5f),true);
            var flow=new TrafficFlow(Roads,5){Goal=54};
            flow.Fill(view);
            foreach(var d in flow.Drivers) if(d.Active) Assert.Greater((d.Position-view.Car).magnitude,38);
            var serial=flow.Drivers.Select(d=>d.Serial).ToArray();
            int came=0;
            for(int t=0;t<120*60;t++)
            {
                flow.Step(1/60f,view);
                foreach(var d in flow.Drivers)
                {
                    if(d.Serial==serial[d.Index]) continue;
                    serial[d.Index]=d.Serial;
                    if(!d.Active) continue;
                    came++;
                    var to=d.Position-view.Eye;
                    bool seen=Vector3.Dot(to.normalized,view.Look)>.6f;
                    Assert.Greater(to.magnitude,seen?370:120,d.Size.Name);
                }
            }
            Assert.Greater(came,5);
            flow.Clear(view.Car,500);
            foreach(var d in flow.Drivers) if(d.Active) Assert.Greater((d.Position-view.Car).magnitude,499);
            flow.Clear();
            Assert.AreEqual(0,flow.Count);
        }

        [Test]
        public void ADriverCarriesOnAfterABump()
        {
            var way=Roads.Ways.First(w=>w.Start=='E' && w.End=='F');
            var flow=new TrafficFlow(Roads,9){Goal=0};
            float m=way.First+120;
            var view=From(way.At(m-60,5),way.Forward(m));
            var d=flow.Put(1,7,way,1,m);
            flow.Knock(d);
            // Pushed two metres on and turned a little.
            d.Position+=d.Facing*2+Right(d.Facing)*.8f;
            d.Facing=Quaternion.AngleAxis(18,Vector3.up)*d.Facing;
            Assert.IsTrue(flow.Resume(d));
            Assert.Less((d.Position-way.At(m+2,d.Left)).magnitude,.5f);
            for(int t=0;t<8*60;t++) flow.Step(1/60f,view);
            Assert.Greater(d.Speed,5);
            Assert.AreEqual(way.Offset(1,d.M),d.Left,.3f);
            // A car that faces the wrong way or lies in a field stays where it is.
            flow.Knock(d);
            d.Facing=-d.Facing;
            Assert.IsFalse(flow.Resume(d));
            d.Facing=-d.Facing;
            d.Position+=Right(d.Facing)*-40;
            Assert.IsFalse(flow.Resume(d));
        }

        [Test]
        public void VehiclesHaveTheirSizeOnBothLevels()
        {
            for(int kind=0;kind<TrafficKind.All.Length;kind++)
            {
                var size=TrafficKind.All[kind];
                foreach(bool fine in new[]{true,false})
                {
                    var mesh=TrafficShapes.Pack(kind,fine,TrafficShapes.Build(kind,fine));
                    try
                    {
                        var b=mesh.bounds;
                        float lift=TrafficShapes.Lift;
                        Assert.AreEqual(size.Front,b.max.z,.12f,size.Name);
                        Assert.AreEqual(-size.Rear,b.min.z,.12f,size.Name);
                        Assert.AreEqual(-lift,b.min.y,.05f,size.Name);
                        // The lamp on the roof of a taxi stands higher.
                        Assert.AreEqual(size.Height,b.max.y+lift,kind==0?.2f:.06f,size.Name);
                        Assert.That(b.extents.x,Is.InRange(size.Half,size.Half+.28f),size.Name);
                        Assert.That(mesh.vertexCount,fine?Is.InRange(8000,26000):Is.InRange(1500,5000),size.Name);
                        Assert.IsTrue(mesh.normals.All(n=>Mathf.Abs(n.magnitude-1)<.02f),size.Name);
                    }
                    finally { Object.DestroyImmediate(mesh); }
                }
                for(int colour=0;colour<1024;colour+=7)
                {
                    var paint=TrafficPaint.Of(kind,colour);
                    Assert.That(paint.First.maxColorComponent,Is.InRange(.05f,1));
                }
                Assert.GreaterOrEqual(TrafficPaint.Count(kind),4);
            }
        }

        [Test]
        public void SettingsChooseTheAmount()
        {
            var o=new NightOptions();
            Assert.AreEqual(0,o.traffic);
            Assert.AreEqual("Normal",CityTraffic.Levels[0]);
            // An older settings file has no such line.
            string old=JsonUtility.ToJson(o).Replace(",\"traffic\":0","");
            Assert.IsFalse(old.Contains("traffic"));
            Assert.AreEqual(0,NightOptions.Parse(old).traffic);
            o.traffic=3;
            Assert.AreEqual(3,NightOptions.Parse(JsonUtility.ToJson(o)).traffic);
            o.traffic=4;
            Assert.IsNull(NightOptions.Parse(JsonUtility.ToJson(o)));
            foreach(bool high in new[]{true,false})
            {
                Assert.AreEqual(0,CityTraffic.Amount(3,high));
                Assert.Less(CityTraffic.Amount(2,high),CityTraffic.Amount(0,high));
                Assert.Less(CityTraffic.Amount(0,high),CityTraffic.Amount(1,high));
                Assert.LessOrEqual(CityTraffic.Amount(1,high),TrafficFlow.Most);
            }
        }

        [Test]
        public void TrafficShadersCompile()
        {
            var lights=Resources.Load<Shader>("NightTraffic");
            Assert.IsNotNull(lights);
            Assert.IsFalse(ShaderUtil.ShaderHasError(lights));
            var city=Shader.Find("Midnight/HarbourNight");
            Assert.IsFalse(ShaderUtil.ShaderHasError(city));
            Assert.GreaterOrEqual(city.FindPropertyIndex("_Second"),0);
            Assert.GreaterOrEqual(city.FindPropertyIndex("_State"),0);
        }
    }
}
