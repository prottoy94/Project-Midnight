using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

namespace Midnight.Tests
{
    public sealed class WeatherTests
    {
        static readonly Sky[] All=(Sky[])Enum.GetValues(typeof(Sky));

        [Test]
        public void GardensKeepTheirBasesBehindTheRailAndClearOfGates()
        {
            int trees=0,beds=0;
            foreach(var road in CityRoads.Links)
            {
                var line=road.Line;
                var boards=DistrictLayout.Signs(road);
                var gardens=StreetGarden.Row(road,boards).ToArray();
                var gates=DistrictLayout.Gates(road);
                var bridges=DistrictLayout.Bridges(road);
                foreach(var g in gardens)
                {
                    float width=MarketRoad.Width(road,g.Along);
                    float setback=Vector3.Dot(line.At(g.Along)-g.Root,g.Face);
                    Assert.GreaterOrEqual(setback,width+(g.Zone==4?.35f:.42f),road.Id);
                    Assert.GreaterOrEqual(Mathf.Min(g.Along,line.Length-g.Along),146,road.Id);
                    Assert.IsFalse(gates.Any(a=>Mathf.Abs(g.Along-a.Distance)<12),road.Id);
                    Assert.IsFalse(bridges.Any(a=>Mathf.Abs(g.Along-a.Distance)<8),road.Id);
                    if(g.Tree)
                    {
                        Assert.IsFalse(road.Level==Deck.Bypass || g.Zone==NightDistrict.Chinatown,road.Id);
                        trees++;
                    }
                    beds++;
                }
            }
            Assert.Greater(trees,25);
            Assert.Greater(beds,trees);
        }

        [Test]
        public void TimeAndLightSettingsRoundTripAndKeepOldNights()
        {
            string old=JsonUtility.ToJson(new NightOptions{weather=3})
                .Replace(",\"timeOfDay\":0","").Replace(",\"volumetrics\":0","");
            StringAssert.DoesNotContain("timeOfDay",old);
            var o=NightOptions.Parse(old);
            Assert.AreEqual("Night",NightOptions.Times[o.timeOfDay]);
            Assert.AreEqual(3,o.weather);
            Assert.AreEqual(20,o.Samples);
            o.high=false;
            Assert.AreEqual(8,o.Samples);
            for(int i=0;i<NightOptions.Times.Length;i++)
                for(int j=0;j<NightOptions.Volumes.Length;j++)
                {
                    o.timeOfDay=i;
                    o.volumetrics=j;
                    var read=NightOptions.Parse(JsonUtility.ToJson(o));
                    Assert.AreEqual(i,read.timeOfDay);
                    Assert.AreEqual(j,read.volumetrics);
                    Assert.AreEqual(j==3?0:j==1?20:8,read.Samples);
                }
            Assert.IsNull(NightOptions.Parse(JsonUtility.ToJson(new NightOptions{timeOfDay=NightOptions.Times.Length})));
            Assert.IsNull(NightOptions.Parse(JsonUtility.ToJson(new NightOptions{volumetrics=-1})));
        }

        [Test]
        public void FixedSunAndContinuousDailyOrbit()
        {
            var o=new NightOptions();
            for(int i=0;i<NightOptions.Cycle;i++)
            {
                o.timeOfDay=i;
                float hour=Daylight.Hour(o,0);
                Assert.AreEqual(hour,Daylight.Hour(o,300));
                var direction=Daylight.Direction(hour);
                Assert.AreEqual(1,direction.magnitude,.00001f);
                Assert.AreEqual(i>=1 && i<=5,direction.y>0);
            }
            o.timeOfDay=7;
            float start=Daylight.Hour(o,0);
            Assert.AreEqual(start+1,Daylight.Hour(o,60),.001f);
            Assert.AreEqual(start,Daylight.Hour(o,1380),.001f);
            Assert.Less(Vector3.Distance(Daylight.Direction(24),Daylight.Direction(0)),.0001f);
            Assert.Greater(Daylight.Direction(7).x,0);
            Assert.Less(Daylight.Direction(17).x,0);
        }

        [Test]
        public void EveryMinuteCanBeSetAndHeldAcrossMidnight()
        {
            var o=new NightOptions{timeOfDay=NightOptions.Cycle,weather=4,cycleHour=9.5f};
            var dial=new DriveConditions(o,Sky.Wet,false,null);
            Assert.AreEqual(570,dial.DisplayMinute);
            dial.SetMinute(-1);
            Assert.AreEqual("23:59",DriveConditions.Clock(dial.Hour));
            Assert.AreEqual(NightOptions.Cycle,o.timeOfDay);
            Assert.AreEqual(Sky.Heavy,dial.SkyChoice);
            dial.SetMinute(1440);
            Assert.AreEqual("00:00",DriveConditions.Clock(dial.Hour));
            for(int m=0;m<1440;m++)
            {
                float a=m*Mathf.PI/720;
                Assert.AreEqual(m,DriveConditions.DialMinute(new Vector2(Mathf.Sin(a),-Mathf.Cos(a))));
                dial.SetMinute(m);
                dial.Commit();
                Assert.AreEqual(m,Mathf.RoundToInt(Daylight.Hour(o,7200)*60));
            }
            Assert.AreEqual(9.5f,o.cycleHour);
            var copy=NightOptions.Parse(JsonUtility.ToJson(o));
            Assert.AreEqual(1439,copy.manualMinute);
            Assert.AreEqual(NightOptions.Manual,copy.timeOfDay);
            Assert.AreEqual(4,copy.weather);
            foreach(int bad in new[]{-1,1440})
            {
                copy.manualMinute=bad;
                Assert.IsNull(NightOptions.Parse(JsonUtility.ToJson(copy)));
            }
        }

        [Test]
        public void OldCycleAndPresetsKeepTheirOriginalIdsAndHours()
        {
            for(int i=0;i<=7;i++)
            {
                string json=JsonUtility.ToJson(new NightOptions{timeOfDay=i,manualMinute=321})
                    .Replace(",\"manualMinute\":321","");
                StringAssert.DoesNotContain("manualMinute",json);
                var before=NightOptions.Parse(json);
                var panel=new DriveConditions(before,Sky.Mist,true,null);
                Assert.AreEqual(Sky.Mist,panel.SkyChoice);
                panel.Commit();
                Assert.AreEqual(i,before.timeOfDay);
                Assert.AreEqual(0,before.weather);
            }
        }

        // Every picture taken before this phase shows these numbers.
        [Test]
        public void WetStreetsKeepTheEarlierLook()
        {
            var a=Air.Of(Sky.Wet);
            Assert.AreEqual(.72f,a.Wet);
            Assert.AreEqual(760,a.Haze);
            Assert.AreEqual(1,a.Shine);
            Assert.AreEqual(Air.NoCloud,a.Base);
            Assert.AreEqual(1650,a.Reach);
            foreach(float extra in new[]{a.Rain,a.Clear,a.Cloud,a.Halo,a.Banks}) Assert.AreEqual(0,extra);
        }

        [Test]
        public void TurnsCanBeReadInEveryWeather()
        {
            foreach(var sky in All)
            {
                var a=Air.Of(sky);
                // The signs before a junction stand within 150 m of the driver who needs them.
                Assert.Greater(a.Seen(150),.58f,sky.ToString());
                Assert.GreaterOrEqual(a.Gentle().Seen(150),a.Seen(150),sky.ToString());
                Assert.LessOrEqual(a.Gentle().Rain,a.Rain);
                // Nothing may vanish at the far edge while it can still be seen.
                if(a.Haze<550) Assert.Less(a.Seen(a.Reach),.06f,sky.ToString());
            }
            Assert.Greater(Air.Of(Sky.Mist).Gentle().Seen(150),.74f);
        }

        [Test]
        public void EveryEventHasItsOwnSky()
        {
            var events=CityBook.Load().events;
            foreach(var sky in All) Assert.GreaterOrEqual(events.Count(e=>e.Weather==sky),3,sky.ToString());
            // The first race shows the wet streets that the game is known for.
            Assert.AreEqual(Sky.Wet,events[0].Weather);
            Assert.AreEqual(Sky.Wet,JsonUtility.FromJson<EventSpec>("{\"id\":\"R99\"}").Weather);
            foreach(string name in new[]{"Snow","rain","1","","Dry, Rain"})
                Assert.Throws<ArgumentException>(()=>new EventSpec{id="R99",sky=name}.Forecast(),name);
        }

        [Test]
        public void SettingsChooseTheSky()
        {
            Assert.AreEqual(All.Length+1,NightOptions.Weathers.Length);
            Assert.AreEqual(0,new NightOptions().weather);
            foreach(var sky in All)
            {
                Assert.AreEqual(sky,CityWeather.Choose(0,sky));
                Assert.AreEqual(sky,CityWeather.Choose(1+(int)sky,Sky.Rain));
                Assert.AreEqual(sky,CityWeather.Choose(1+(int)sky,null));
            }
            Assert.AreEqual("Heavy rain",NightOptions.Name(Sky.Heavy));
            Assert.AreEqual("Wet streets",NightOptions.Name(Sky.Wet));

            var options=new NightOptions{weather=5,mild=true};
            var back=NightOptions.Parse(JsonUtility.ToJson(options));
            Assert.AreEqual(5,back.weather);
            Assert.IsTrue(back.mild);
            foreach(int bad in new[]{-1,6})
            {
                options.weather=bad;
                Assert.IsNull(NightOptions.Parse(JsonUtility.ToJson(options)));
            }
            // Files from before this phase have neither line.
            string old=JsonUtility.ToJson(new NightOptions{hud=2}).Replace(",\"weather\":0","").Replace(",\"mild\":false","");
            StringAssert.DoesNotContain("weather",old);
            StringAssert.DoesNotContain("mild",old);
            Assert.AreEqual(0,NightOptions.Parse(old).weather);
            Assert.AreEqual(2,NightOptions.Parse(old).hud);
        }

        [Test]
        public void SkyTurnsSlowlyAndSettles()
        {
            CollectionAssert.AreEquivalent(All,CityWeather.Round.Distinct());
            for(int i=0;i<CityWeather.Round.Length;i++)
            {
                var from=Air.Of(CityWeather.Round[i]);
                var to=Air.Of(CityWeather.Round[(i+1)%CityWeather.Round.Length]);
                Assert.AreNotEqual(from.Haze,to.Haze,"two spells of the same weather");
                var now=from;
                for(int n=0;n<CityWeather.Spell*60;n++)
                {
                    var next=Air.Toward(now,to,1f/60);
                    Assert.Less(Mathf.Abs(next.Wet-now.Wet),.0012f);
                    Assert.Less(Mathf.Abs(next.Rain-now.Rain),.002f);
                    Assert.Less(Mathf.Abs(next.Seen(200)-now.Seen(200)),.0012f);
                    Assert.IsTrue(next.Haze>=Mathf.Min(from.Haze,to.Haze)-.01f && next.Haze<=Mathf.Max(from.Haze,to.Haze)+.01f);
                    now=next;
                }
                Assert.AreEqual(to.Rain,now.Rain,.01f);
                Assert.AreEqual(to.Seen(200),now.Seen(200),.02f);
                Assert.AreEqual(to.Wet,now.Wet,to.Wet>from.Wet?.01f:.16f);
            }
            // One long frame lands in the same place as many short ones.
            Air a=Air.Of(Sky.Dry),b=Air.Of(Sky.Heavy),once=Air.Toward(a,b,10),often=a;
            for(int n=0;n<600;n++) often=Air.Toward(often,b,1f/60);
            Assert.AreEqual(once.Haze,often.Haze,2);
            Assert.AreEqual(once.Wet,often.Wet,.01f);
        }

        [Test]
        public void RainSoundIsEvenAndLoops()
        {
            var a=new float[22050*4];
            QuaySound.Drizzle(a,new System.Random(197));
            float Level(int from,int count)=>Mathf.Sqrt(a.Skip(from).Take(count).Average(x=>x*x));
            Assert.That(Level(0,a.Length),Is.InRange(.08f,.22f));
            Assert.Less(a.Max(x=>Mathf.Abs(x)),1);
            // A louder stretch would come round every four seconds and be heard as a pulse.
            var parts=Enumerable.Range(0,16).Select(i=>Level(i*a.Length/16,a.Length/16)).ToArray();
            Assert.Less(parts.Max()/parts.Min(),1.35f);
            // The step from the end back to the start is like any other step.
            var steps=Enumerable.Range(1,a.Length-1).Select(i=>Mathf.Abs(a[i]-a[i-1])).OrderBy(x=>x).ToArray();
            Assert.Less(Mathf.Abs(a[0]-a[a.Length-1]),steps[(int)(steps.Length*.998f)]);
        }

        [Test]
        public void RoofsKeepTheRainOff()
        {
            var roofs=CityWeather.Roofs();
            Assert.IsFalse(CityWeather.Under(roofs,CityRoads.Between('G','D').Line.At(400)+Vector3.up));
            var garage=QuayStreets.Bay+Vector3.up;
            Assert.IsTrue(CityWeather.Under(roofs,garage));
            Assert.IsFalse(CityWeather.Under(roofs,garage,true));
            Assert.IsFalse(CityWeather.Under(roofs,garage+Vector3.up*8));
            foreach(var road in CityRoads.Links)
            {
                float half=road.Line.Length*.5f;
                Vector3 on=road.Line.At(half)+Vector3.up;
                if(road.Level==Deck.Tunnel)
                {
                    Assert.IsTrue(CityWeather.Under(roofs,on,true));
                    Assert.AreEqual(1,CityWeather.Depth(roofs,on));
                    Assert.AreEqual(0,CityWeather.Depth(roofs,road.Line.At(120)+Vector3.up));
                    float mouth=CityWeather.Depth(roofs,road.Line.At(242)+Vector3.up),other=CityWeather.Depth(roofs,road.Line.At(road.Line.Length-242)+Vector3.up);
                    Assert.AreEqual(mouth,other,.05f);
                    Assert.That(mouth,Is.InRange(.1f,.35f));
                    for(float m=236;m<road.Line.Length-236;m+=3)
                        foreach(float lane in new[]{-13f,0,13f})
                            Assert.IsTrue(CityWeather.Under(roofs,road.Line.Lane(m,lane)+Vector3.up*3),$"{road.Id} at {m}");
                    Assert.IsFalse(CityWeather.Under(roofs,on+Vector3.up*12));
                }
                else if(road.Level==Deck.Bypass)
                {
                    Assert.IsFalse(CityWeather.Under(roofs,on));
                    Assert.IsTrue(CityWeather.Under(roofs,on+Vector3.down*4));
                    Assert.AreEqual(0,CityWeather.Depth(roofs,on+Vector3.down*4));
                }
            }
        }

        [Test]
        public void EveryPartIsReadyBeforeTheFirstShower()
        {
            var home=new GameObject("Weather test");
            try
            {
                var eye=new GameObject("Eye").AddComponent<Camera>();
                eye.transform.SetParent(home.transform,false);
                eye.transform.position=CityRoads.Between('G','D').Line.At(400)+Vector3.up*2;
                var lamp=new CityLamps.Lamp{At=eye.transform.position+Vector3.forward*20,Reach=30,Drop=6,Colour=Vector3.one*40};
                var weather=new CityWeather(home.transform,new[]{lamp});
                var parts=home.GetComponentsInChildren<MeshRenderer>(true);
                Assert.AreEqual(3,parts.Length);
                for(int n=0;n<4;n++)
                {
                    weather.Step(eye,Sky.Dry,.01f,true,Array.Empty<TrainingCar>());
                    Assert.IsTrue(parts.All(p=>p.enabled),"frame "+n);
                }
                weather.Step(eye,Sky.Dry,.01f,true,Array.Empty<TrainingCar>());
                Assert.IsFalse(parts.Any(p=>p.enabled),"dry air has nothing to show");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(home);
                CityWeather.Rest();
            }
        }

        [Test]
        public void WeatherShadersCompile()
        {
            foreach(string name in new[]{"Midnight/NightAir","Midnight/HarbourNight"})
            {
                var shader=Shader.Find(name);
                Assert.IsNotNull(shader,name);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader),name);
                // Every build compiles the large city shader and stops on an error, so only the small one is compiled here.
                if(name!="Midnight/NightAir") continue;
                var pass=ShaderUtil.GetShaderData(shader).GetSubshader(0).GetPass(0);
                foreach(var stage in new[]{ShaderType.Vertex,ShaderType.Fragment})
                {
                    var made=pass.CompileVariant(stage,new string[0],ShaderCompilerPlatform.D3D,BuildTarget.StandaloneWindows64);
                    Assert.IsTrue(made.Success,name+" "+stage+" "+string.Join("\n",made.Messages.Select(m=>m.message+" "+m.file+":"+m.line)));
                }
            }
            Assert.IsNotNull(Resources.Load<Shader>("NightAir"),"the game loads it by name");
        }
    }
}
