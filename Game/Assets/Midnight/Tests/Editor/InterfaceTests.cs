using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class InterfaceTests
    {
        [Test]
        public void EveryWordOnScreenCanBeDrawn()
        {
            // Words come from the interface sources and the two data files, so new text is covered as it is added.
            string root=Path.Combine(Application.dataPath,"Midnight");
            string[] screens={"NightMenu","DriveConditions","QuayHud","Showroom","EventBoard","FreeDriveMap","HandlingLab","NightOptions",
                "NightDistrict","CityRoads","QuaySound","CityEvents","GarageProfile"};
            var text=new StringBuilder();
            foreach(string file in screens)
                foreach(string line in File.ReadAllLines(Path.Combine(root,"Runtime",file+".cs")))
                {
                    int note=line.IndexOf("//");
                    foreach(Match m in Regex.Matches(note<0?line:line.Substring(0,note),"\"([^\"\\\\]*)\"")) text.Append(m.Groups[1].Value);
                }
            foreach(string file in new[]{"CityEvents","Garage"})
                text.Append(Resources.Load<TextAsset>(file).text);
            var missing=new HashSet<char>();
            foreach(char c in text.ToString())
                if(!char.IsControl(c) && "{}[]\"$".IndexOf(c)<0 && !SignFont.Has(c)) missing.Add(c);
            Assert.IsEmpty(missing,"No letter for "+string.Join(" ",missing));
            Assert.Greater(text.Length,4000);
        }

        [Test]
        public void LettersFitTheirCells()
        {
            for(char c='!';c<='~';c++)
            {
                if(!SignFont.Has(c)) continue;
                var letter=SignFont.Of(c);
                Assert.Greater(letter.Advance,10,c.ToString());
                foreach(var s in letter.Strokes)
                {
                    // The heaviest pen stays inside the drawn cell, so no letter is cropped.
                    Assert.Greater(Mathf.Min(s.y,s.w),SignFont.Low+9,c.ToString());
                    Assert.Less(Mathf.Max(s.y,s.w),SignFont.High-9,c.ToString());
                }
            }
            // Figures share one width, so a running clock does not shake.
            for(char c='0';c<='9';c++) Assert.AreEqual(SignFont.Of('0').Advance,SignFont.Of(c).Advance);
            Assert.Greater(SignFont.Measure("Midnight",7),SignFont.Measure("Midnight",4));
        }

        [Test]
        public void OlderPreferencesStillOpen()
        {
            string old=JsonUtility.ToJson(new NightOptions{hud=2,still=true}).Replace(",\"contrast\":false","");
            StringAssert.DoesNotContain("contrast",old);
            var options=NightOptions.Parse(old);
            Assert.IsNotNull(options);
            Assert.IsFalse(options.contrast);
            Assert.AreEqual(2,options.hud);
            options.contrast=true;
            Assert.IsTrue(NightOptions.Parse(JsonUtility.ToJson(options)).contrast);
        }

        [Test]
        public void MapLinesFollowTheRoads()
        {
            foreach(var road in CityRoads.Links)
            {
                var line=CityChart.Outline(road.Line);
                Assert.Less(line.Count,road.Line.Length/8+3,road.Id);
                for(float m=0;m<=road.Line.Length;m+=10)
                {
                    var p=road.Line.At(m);
                    var q=new Vector2(p.x,p.z);
                    float best=float.MaxValue;
                    for(int i=1;i<line.Count;i++)
                    {
                        var d=line[i]-line[i-1];
                        float t=Mathf.Clamp01(Vector2.Dot(q-line[i-1],d)/Mathf.Max(.001f,d.sqrMagnitude));
                        best=Mathf.Min(best,Vector2.Distance(q,line[i-1]+d*t));
                    }
                    Assert.Less(best,4,$"{road.Id} at {m}");
                }
            }
            Assert.AreEqual(NightDistrict.Names.Length,Sign.Lines.Length);
        }

        [Test]
        public void SignsAgreeWithTheWrittenCue()
        {
            foreach(var spec in CityBook.Load().events)
            {
                var course=new Course(spec);
                int turns=0;
                for(float m=0;m<course.Total;m+=25)
                {
                    int way=course.Turn(m,out float gap);
                    string cue=course.Cue(m);
                    Assert.AreEqual(way<0,cue.StartsWith("LEFT"));
                    Assert.AreEqual(way>0,cue.StartsWith("RIGHT"));
                    if(way!=0) { turns++;Assert.LessOrEqual(gap,200); }
                }
                if(course.Turns.Count>0) Assert.Greater(turns,0,spec.id);
            }
        }

        [Test]
        public void RevArcFillsThroughEachGear()
        {
            var car=new DriveModel();
            float last=0;
            int gear=1;
            for(float speed=0;speed<61;speed+=.25f)
            {
                car.Step(new DriverCommand(0,1,0),speed,1/60f);
                float rev=car.Rev(speed);
                Assert.That(rev,Is.InRange(0,1));
                if(car.Gear==gear) Assert.GreaterOrEqual(rev,last);
                else { Assert.Less(rev,last);gear=car.Gear; }
                last=rev;
            }
            Assert.AreEqual(6,gear);
        }
    }
}
