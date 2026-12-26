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
            var hill=Kinds("AB","BC");
            foreach(var style in new[]{CityStyle.Highrise,CityStyle.StoneWall,CityStyle.HillStairs,CityStyle.HarbourTerrace})
                Assert.Contains(style,hill);
            var docks=Kinds("GH","HI");
            foreach(var style in new[]{CityStyle.Godown,CityStyle.Depot,CityStyle.LorryPark,CityStyle.BoxYard})
                Assert.Contains(style,docks);
        }

        [Test] public void MountainLookoutsSeeTheCity()
        {
            var land=new CityLandscape();
            foreach(var (node,from,to) in new[]{('O',186,232),('P',142,178)})
            {
                var eye=CityRoads.Node(node);
                for(int turn=from;turn<=to;turn+=4)
                    for(float far=150;far<1700;far+=25)
                    {
                        var p=eye+Quaternion.Euler(0,turn,0)*Vector3.forward*far;
                        // Room for the trees in front of the rail, then for the skyline.
                        Assert.Less(land.Elevation(p),eye.y-2-.012f*far,$"{node} looks at a hill, {turn} degrees at {far} m");
                    }
            }
            // The land rises beside a pass on one side and falls on the other.
            Assert.Greater(land.Elevation(CityRoads.Between('N','O').Line.Lane(900,-60)),CityRoads.Between('N','O').Line.At(900).y);
            Assert.Less(land.Elevation(CityRoads.Between('N','O').Line.Lane(900,60)),CityRoads.Between('N','O').Line.At(900).y);
        }

        [Test] public void RidgeHeightsLooksOverTheHarbour()
        {
            foreach(string id in new[]{"AB","BC"})
            {
                var road=CityRoads.Between(id[0],id[1]);
                // The harbour side is mostly open, and nothing there is a tower.
                var row=DistrictLayout.Row(road,1);
                float open=row.Where(p=>p.Style==CityStyle.HarbourTerrace).Sum(p=>p.Lot.Width);
                Assert.Greater(open/(road.Line.Length-250),.45f,id);
                CollectionAssert.DoesNotContain(row.Select(p=>p.Style).ToArray(),CityStyle.Highrise);
                // Each footbridge meets a terrace on one side and stairs on the other.
                foreach(var bridge in DistrictLayout.Bridges(road))
                {
                    CityStyle At(int side)=>DistrictLayout.Row(road,side).OrderBy(p=>Mathf.Abs(road.Line.Nearest(p.Lot.Front,out _)-bridge.Distance)).First().Style;
                    Assert.AreEqual(CityStyle.HillStairs,At(-1),id);
                    Assert.AreEqual(CityStyle.HarbourTerrace,At(1),id);
                }
                Assert.AreEqual(1,DistrictLayout.Bridges(road).Count,id);
            }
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
                            // The ferry tunnel passes far below the docks.
                            if(DistrictLayout.Buried(road,p)) continue;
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
            lots.AddRange(DistrictLayout.Backdrop(CityRoads.Between('D','F')).Select(t=>t.Lot));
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
            Assert.GreaterOrEqual(count,5);
        }

        [Test] public void SkywayRunsBetweenTowers()
        {
            var road=CityRoads.Between('D','F');
            var towers=DistrictLayout.Backdrop(road);
            Assert.Greater(towers.Count,60);
            Assert.Greater(towers.Count(t=>DistrictLayout.Close(road,t.Lot)),30);
            foreach(var tower in towers)
            {
                var lot=tower.Lot;
                for(int i=-2;i<=2;i++)
                    foreach(float z in new[]{0,-lot.Depth*.5f,-lot.Depth})
                    {
                        var p=lot.Point(i*.25f*lot.Width,0,z);
                        // The deck is 14 m wide on each side and carries noise walls.
                        Assert.Greater(DistrictLayout.PlanDistance(road.Line,p),17.5f,lot.Name);
                        foreach(var other in CityRoads.Links)
                            if(other!=road) Assert.Greater(DistrictLayout.PlanDistance(other.Line,p),CityRoads.HalfWidth+4,other.Id);
                    }
            }
        }

        [Test] public void AirportIslandCarriesItsRoadsAndRunway()
        {
            foreach(string id in new[]{"XW","WV","XY","YV","YW"})
            {
                var line=CityRoads.Between(id[0],id[1]).Line;
                for(float m=0;m<=line.Length;m+=20)
                    for(int side=-1;side<=1;side+=2)
                        Assert.IsTrue(QuayStreets.InsideIsland(line.Lane(m,side*70)),$"{id} at {m}");
            }
            // The other districts stay on their own side of the water.
            foreach(char node in "GHIS") Assert.IsFalse(QuayStreets.InsideIsland(CityRoads.Node(node)));
            var right=Vector3.Cross(Vector3.up,QuayStreets.RunwayWay);
            for(float m=0;m<=QuayStreets.RunwayLength;m+=20)
                foreach(float x in new[]{-86f,0,31})
                {
                    var p=QuayStreets.RunwayStart+QuayStreets.RunwayWay*m+right*x;
                    Assert.IsTrue(QuayStreets.InsideIsland(p),$"runway at {m}");
                    foreach(var road in CityRoads.Links) Assert.Greater(DistrictLayout.PlanDistance(road.Line,p),CityRoads.HalfWidth+4,road.Id);
                }
        }

        [Test] public void EveryCharacterHasOneCellOnTheSignSheet()
        {
            Assert.Less(CitySigns.Count,CitySigns.Cells*CitySigns.Cells);
            var cells=new HashSet<int>();
            var letters=new HashSet<char>();
            foreach(var list in new[]{CitySigns.Harbour,CitySigns.Lane,CitySigns.Latin,CitySigns.Towers,CitySigns.Boards,CitySigns.China,CitySigns.Guardians,CitySigns.Bends,CitySigns.Heights,CitySigns.Pass,CitySigns.Port,CitySigns.Expressway})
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
