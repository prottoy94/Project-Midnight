using NUnit.Framework;
using UnityEngine;

namespace Midnight.Tests
{
    public class NightTests
    {
        [Test]
        public void PreferencesRoundTripAndRejectBrokenValues()
        {
            var options=new NightOptions {high=false, music=0, brakeHelp=true, hud=2};
            var json=JsonUtility.ToJson(options);
            Assert.AreEqual(json,JsonUtility.ToJson(NightOptions.Parse(json)));
            options.music=-1;
            Assert.IsNull(NightOptions.Parse(JsonUtility.ToJson(options)));
            Assert.IsNull(NightOptions.Parse("{"));
        }

        [Test]
        public void DistrictLookupCoversAllLevels()
        {
            var seen=new bool[NightDistrict.Names.Length];
            foreach(var link in CityRoads.Links) seen[NightDistrict.Zone(link.Id)]=true;
            CollectionAssert.DoesNotContain(seen,false);
            Assert.AreEqual(4,NightDistrict.Zone("DF"));
            Assert.AreEqual(5,NightDistrict.Zone("GI"));
        }

        [Test]
        public void ElevationRangeIncludesDecksAndRamps()
        {
            var events=CityBook.Load().events;
            Assert.AreEqual(0,new Course(events[0]).Altitude,.01f);
            Assert.Greater(new Course(events[5]).Altitude,30);
        }

        [TestCase(0,154)]
        [TestCase(1,148)]
        [TestCase(2,177)]
        [TestCase(3,178)]
        public void EachRadioTrackStreamsInItsOwnSlot(int slot,int seconds)
        {
            var clip=Resources.Load<AudioClip>("NightRadio"+slot);
            Assert.IsNotNull(clip);
            Assert.AreEqual(seconds,clip.length,2);
            Assert.AreEqual(AudioClipLoadType.Streaming,clip.loadType);
            Assert.Greater(clip.channels,0);
            Debug.Log($"NIGHT AUDIO {slot} seconds={clip.length:F1} channels={clip.channels} hz={clip.frequency}");
        }
    }
}
