using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public sealed class DistrictTests
    {
        static IEnumerable<Street> Streets()=>CityRoads.Links.Where(DistrictLayout.Rebuilt);
        static IEnumerable<(CityPlot plot,Street road)> Plots()
        {
            foreach(var road in Streets())
                for(int side=-1;side<=1;side+=2)
                    foreach(var plot in DistrictLayout.Row(road,side)) yield return (plot,road);
            foreach(char node in DistrictLayout.Rims)
                foreach(var plot in DistrictLayout.Rim(node)) yield return (plot,null);
            foreach(var plot in DistrictLayout.Village()) yield return (plot,CityRoads.Between('2','5'));
        }
        static float Plan(Vector3 a,Vector3 b) { a.y=b.y=0;return Vector3.Distance(a,b); }

        [Test] public void EveryRoadIsFilledOnBothSides()
        {
            foreach(var road in Streets())
            {
                float length=road.Line.Length-250,covered=0;
                for(int side=-1;side<=1;side+=2)
                    covered+=DistrictLayout.Row(road,side).Sum(p=>p.Lot.Width);
                // The flyover beside Glass Mile and the landmark plots stay open.
                Assert.Greater(covered/(2*length),road.Id=="EF"?.60f:.80f,road.Id);
            }
        }

        [Test] public void DistrictsMixManyKindsOfBuilding()
        {
            CityStyle[] Kinds(params string[] roads)=>Streets().Where(r=>roads.Contains(r.Id))
                .SelectMany(r=>DistrictLayout.Row(r,-1).Concat(DistrictLayout.Row(r,1))).Select(p=>p.Style).Distinct().ToArray();
            Assert.GreaterOrEqual(Kinds("JK","KL").Length,5,"Tin Street");
            Assert.GreaterOrEqual(Kinds("LM","MK","MJ").Length,6,"Back lanes");
            Assert.GreaterOrEqual(Kinds("EF","EH","FI").Length,4,"Glass Mile");
            Assert.Contains(CityStyle.TramStop,Kinds("JK"));
            Assert.Contains(CityStyle.Mart,Kinds("LM","MK","MJ","GL"));
            CollectionAssert.DoesNotContain(Kinds("LM"),CityStyle.Office);
            var town=Kinds("13","12","14","M1","23","34");
            foreach(var style in new[]{CityStyle.TeaRooms,CityStyle.Guild,CityStyle.Shoprow,CityStyle.Stalls,CityStyle.MoonGarden})
                Assert.Contains(style,town);
            CollectionAssert.DoesNotContain(town,CityStyle.Office);
            Assert.Greater(DistrictLayout.Village().Count,10);
        }

        [Test] public void NoBuildingReachesAnyRoadOrJunction()
        {
            foreach(var (plot,own) in Plots())
            {
                var lot=plot.Lot;
                for(int i=-1;i<=1;i++)
                    foreach(float z in new[]{CityPlot.Reach,-lot.Depth*.5f,-lot.Depth})
                    {
                        var p=lot.Point(i*.5f*lot.Width,0,z);
                        foreach(var road in CityRoads.Links)
                        {
                            // Roads farther away than any required gap need no search.
                            var level=road.Line.Extent;
                            if(level.SqrDistance(new Vector3(p.x,level.center.y,p.z))>60*60) continue;
                            // Low shops may stand below a flyover deck.
                            if(plot.Style==CityStyle.Viaduct && DistrictLayout.Above(road,p)) continue;
                            float gap=DistrictLayout.PlanDistance(road.Line,p);
                            float m=road==own?road.Line.Nearest(p,out _):0;
                            float need=road==own?MarketRoad.Width(road,m)+1.05f:CityRoads.HalfWidth+4;
                            Assert.Greater(gap,need,$"{lot.Name} {plot.Style} beside {road.Id} at {p}");
                        }
                        foreach(var node in CityRoads.Nodes) Assert.Greater(Plan(node,p),CityRoads.Junction+12,lot.Name);
                        foreach(var site in CityLandscape.Sites) Assert.IsFalse(site.Contains(p,0),site.Name+" / "+lot.Name);
                    }
            }
        }

        [Test] public void BuildingsAndTowersNeverOverlap()
        {
            var lots=Plots().Select(p=>p.plot.Lot).ToList();
            int homes=lots.Count;
            foreach(var road in Streets()) lots.AddRange(DistrictLayout.Backdrop(road).Select(t=>t.Lot));
            foreach(char node in DistrictLayout.Rims) lots.AddRange(DistrictLayout.Backdrop(node).Select(t=>t.Lot));
            Assert.Greater(homes,900);
            for(int i=0;i<lots.Count;i++)
                for(int j=i+1;j<lots.Count;j++)
                {
                    if((lots[i].Front-lots[j].Front).sqrMagnitude>90*90) continue;
                    // Neighbours on the inside of a bend may share a thin wedge at the back.
                    Assert.IsFalse(DistrictLayout.Overlap(lots[i],lots[j],-1.7f),$"{lots[i].Name} {i} / {lots[j].Name} {j}");
                }
        }

        [Test] public void SignsClearEveryVehicleAndDirectionBoard()
        {
            int count=0;
            foreach(var road in CityRoads.Links)
                foreach(var sign in DistrictLayout.Signs(road))
                {
                    count++;
                    float m=road.Line.Nearest(sign.Road,out _);
                    float half=MarketRoad.Width(road,m);
                    Assert.GreaterOrEqual(sign.Low,7.4f,road.Id);
                    Assert.GreaterOrEqual(sign.In,half-8.7f,road.Id);
                    Assert.Greater(sign.Wall,half,road.Id);
                    Assert.Greater(m,170,road.Id);
                    Assert.Less(m,road.Line.Length-170,road.Id);
                }
            Assert.Greater(count,90);
        }

        [Test] public void FourGatesStandClearOfTheRoadAndTheBuildings()
        {
            var words=new HashSet<string>();
            foreach(var road in CityRoads.Links)
                foreach(var gate in DistrictLayout.Gates(road))
                {
                    Assert.IsTrue(words.Add(gate.Word));
                    Assert.GreaterOrEqual(CityGate.Clearance,7.4f);
                    var side=Vector3.Cross(Vector3.up,gate.Along);
                    float inner=gate.Half+1.42f;
                    // The inner column is 1.7 m wide at its foot.
                    Assert.Greater(inner-.85f,gate.Half+.5f);
                    for(int s=-1;s<=1;s+=2)
                        foreach(float x in new[]{inner,inner+CityGate.Wing})
                        {
                            var foot=gate.Road+side*(s*x);
                            foreach(var other in CityRoads.Links)
                                if(other!=road) Assert.Greater(DistrictLayout.PlanDistance(other.Line,foot),CityRoads.HalfWidth+4,road.Id+" / "+other.Id);
                            foreach(var (plot,_) in Plots())
                                for(int i=-2;i<=2;i++)
                                    Assert.Greater(Plan(plot.Lot.Point(i*.25f*plot.Lot.Width,0,0),foot),1.2f,road.Id+" "+plot.Style);
                        }
                }
            Assert.AreEqual(4,words.Count);
        }

        [Test] public void LanternsHangAboveEveryCarAndClearOfTheSigns()
        {
            int count=0;
            foreach(var road in CityRoads.Links)
                foreach(float m in DistrictLayout.LanternStrings(road))
                {
                    count++;
                    foreach(var sign in DistrictLayout.Signs(road))
                        Assert.Greater(Mathf.Abs(road.Line.Nearest(sign.Road,out _)-m),1.2f,road.Id);
                }
            Assert.Greater(count,100);
        }

        [Test] public void HillRoadsAreNarrowAndSmooth()
        {
            foreach(var road in CityRoads.Links.Where(r=>NightDistrict.Zone(r.Id)==NightDistrict.Hills))
            {
                Assert.AreEqual(CityRoads.HillHalf,road.Line.HalfWidth(road.Line.Length*.5f),.01f);
                Assert.AreEqual(CityRoads.HalfWidth,road.Line.HalfWidth(90),.01f,"the junction keeps its width");
                float tightest=float.MaxValue,climb=0;
                for(float m=60;m<road.Line.Length-60;m+=4)
                {
                    var a=road.Line.Forward(m-8);var b=road.Line.Forward(m+8);
                    climb=Mathf.Max(climb,Mathf.Abs(road.Line.Forward(m).y));
                    a.y=b.y=0;
                    float turn=Vector3.Angle(a,b)*Mathf.Deg2Rad;
                    if(turn>.001f) tightest=Mathf.Min(tightest,16/turn);
                }
                Assert.Greater(tightest,38,road.Id);
                Assert.Less(climb,.11f,road.Id);
                Debug.Log($"HILL ROAD {road.Id} metres={road.Line.Length:F0} radius={tightest:F0} grade={climb:F3}");
            }
        }

        [Test] public void FootbridgesClearOtherRoadsAndRacingCars()
        {
            int count=0;
            foreach(var road in Streets())
                foreach(var bridge in DistrictLayout.Bridges(road))
                {
                    count++;
                    Assert.GreaterOrEqual(CityBridge.Clearance,7);
                    var side=Vector3.Cross(Vector3.up,bridge.Along);
                    for(int j=-4;j<=4;j++)
                        foreach(var other in CityRoads.Links)
                            if(other!=road) Assert.Greater(DistrictLayout.PlanDistance(other.Line,bridge.Road+side*(j*CityBridge.Half/4)),CityRoads.HalfWidth+4,road.Id+" / "+other.Id);
                }
            Assert.GreaterOrEqual(count,3);
        }

        [Test] public void EveryCharacterHasOneCellOnTheSignSheet()
        {
            Assert.Less(CitySigns.Count,CitySigns.Cells*CitySigns.Cells);
            var cells=new HashSet<int>();
            var letters=new HashSet<char>();
            foreach(var list in new[]{CitySigns.Harbour,CitySigns.Lane,CitySigns.Latin,CitySigns.Towers,CitySigns.Boards,CitySigns.China,CitySigns.Guardians,CitySigns.Bends})
                foreach(string word in list)
                {
                    Assert.Greater(CitySigns.Length(word),.3f,word);
                    foreach(char c in word)
                    {
                        if(c==' ' || !letters.Add(c)) continue;
                        Assert.Greater(CitySigns.Slot(c),0,c.ToString());
                        Assert.IsTrue(cells.Add(CitySigns.Slot(c)),c.ToString());
                    }
                }
        }

        [Test] public void DiceRepeatForTheSameStreet()
        {
            var a=new Dice(71);var b=new Dice(71);var c=new Dice(72);
            int same=0;
            for(int i=0;i<200;i++)
            {
                float x=a.Next();
                Assert.AreEqual(x,b.Next());
                Assert.IsTrue(x>=0 && x<1);
                if(Mathf.Approximately(x,c.Next())) same++;
            }
            Assert.Less(same,5);
        }
    }
}
