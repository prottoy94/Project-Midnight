using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Midnight.Tests
{
    public sealed class LightTests
    {
        const float Square=CityLamps.Square;

        static List<CityLamps.Lamp> Scatter(int count,int seed)
        {
            var random=new System.Random(seed);
            float Next(float from,float to)=>from+(to-from)*(float)random.NextDouble();
            var lamps=new List<CityLamps.Lamp>();
            for(int i=0;i<count;i++)
                lamps.Add(new CityLamps.Lamp{At=new Vector3(Next(40,360),Next(2,12),Next(40,360)),
                    Reach=Next(8,38),Drop=i%2*6,Colour=Vector3.one*Next(2,90)});
            return lamps;
        }

        // Written separately from Sort, so a mistake in one shows against the other.
        static float Strength(CityLamps.Lamp lamp,int column,int row)
        {
            var near=new Vector2(Mathf.Clamp(lamp.At.x,column*Square,(column+1)*Square),
                Mathf.Clamp(lamp.At.z,row*Square,(row+1)*Square));
            float d=Vector2.Distance(near,new Vector2(lamp.At.x,lamp.At.z));
            if(d>=lamp.Reach) return 0;
            float edge=1-Mathf.Pow(d/lamp.Reach,4);
            return lamp.Colour.x*edge*edge/(d*d+16);
        }

        [Test]
        public void EverySquareKeepsItsStrongestLamps()
        {
            var lamps=Scatter(420,9);
            const int side=20;
            var slots=CityLamps.Sort(lamps,Vector2.zero,side,side);
            Assert.AreEqual(side*side*CityLamps.Slots,slots.Length);
            int crowded=0;
            for(int row=0;row<side;row++)
            for(int column=0;column<side;column++)
            {
                var kept=slots.Skip((row*side+column)*CityLamps.Slots).Take(CityLamps.Slots).ToArray();
                var all=lamps.Select(x=>Strength(x,column,row)).Where(x=>x>0).OrderByDescending(x=>x).ToArray();
                int expected=Mathf.Min(CityLamps.Slots,all.Length);
                if(all.Length>CityLamps.Slots) crowded++;
                Assert.AreEqual(expected,kept.Count(x=>x>=0));
                CollectionAssert.AllItemsAreUnique(kept.Take(expected));
                for(int i=0;i<CityLamps.Slots;i++)
                    if(i<expected) Assert.AreEqual(all[i],Strength(lamps[kept[i]],column,row),all[i]*.002f+.0001f);
                    else Assert.AreEqual(-1,kept[i],"The shader stops at the first empty slot");
            }
            Assert.Greater(crowded,20,"The sample must also cover crowded squares");
        }

        [Test]
        public void LampsOutsideTheMapAreIgnored()
        {
            var lamps=new List<CityLamps.Lamp>
            {
                new CityLamps.Lamp{At=new Vector3(-90,6,30),Reach=30,Colour=Vector3.one*50},
                new CityLamps.Lamp{At=new Vector3(-10,6,30),Reach=30,Colour=Vector3.one*50}
            };
            var slots=CityLamps.Sort(lamps,Vector2.zero,3,3);
            CollectionAssert.DoesNotContain(slots,0);
            Assert.AreEqual(1,slots[3*CityLamps.Slots]);
        }

        [Test]
        public void NightShaderCompilesWithBothPasses()
        {
            var shader=Shader.Find("Midnight/HarbourNight");
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var tag=new ShaderTagId("LightMode");
            var passes=Enumerable.Range(0,shader.passCount).Select(i=>shader.FindPassTagValue(i,tag).name).ToArray();
            CollectionAssert.AreEquivalent(new[]{"UniversalForward","DepthOnly"},passes);
        }

        [Test]
        public void OnlyHighUsesContactShading()
        {
            const string folder="Assets/Midnight/Content/";
            var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(folder+"MidnightURP.asset");
            var renderers=urp.rendererDataList.ToArray();
            Assert.AreEqual(2,renderers.Length);
            Assert.AreEqual("Forward",renderers[0].name);
            Assert.AreEqual("ForwardHigh",renderers[1].name);
            Assert.IsEmpty(renderers[0].rendererFeatures);
            Assert.AreEqual(1,renderers[1].rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().Count(x=>x.isActive));
            Assert.AreEqual(ColorGradingMode.HighDynamicRange,urp.colorGradingMode);
            // Copies are requested by the High camera only.
            Assert.IsFalse(urp.supportsCameraDepthTexture);
            Assert.IsFalse(urp.supportsCameraOpaqueTexture);
        }
    }
}
