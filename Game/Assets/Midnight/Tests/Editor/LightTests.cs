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

        // The same fading as cityLight in NightLight.hlsl.
        static float Share(int edges,Vector2 p,int column,int row)
        {
            float Ease(float metres) { float t=Mathf.Clamp01(metres/6);return t*t*(3-2*t); }
            float w=Ease(p.x-column*Square),e=Ease((column+1)*Square-p.x),s=Ease(p.y-row*Square),n=Ease((row+1)*Square-p.y);
            var part=new[]{w,e,s,n,Mathf.Max(w,s),Mathf.Max(e,s),Mathf.Max(w,n),Mathf.Max(e,n)};
            float share=1;
            for(int i=0;i<8;i++) if((edges&(1<<i))!=0) share=Mathf.Min(share,part[i]);
            return share;
        }

        // Low reads 8 lamps a square and High reads them all.
        [TestCase(8)]
        [TestCase(CityLamps.Slots)]
        public void LampShineNeverStopsAtALine(int used)
        {
            var lamps=Scatter(420,9);
            const int side=20;
            var slots=CityLamps.Sort(lamps,Vector2.zero,side,side);
            var edges=CityLamps.Edges(lamps,slots,Vector2.zero,side,side,used);
            float Light(Vector2 p,int column,int row,bool fade)
            {
                float sum=0;
                int first=(row*side+column)*CityLamps.Slots;
                for(int k=first;k<first+used && slots[k]>=0;k++)
                {
                    var lamp=lamps[slots[k]];
                    float d2=new Vector3(lamp.At.x-p.x,lamp.At.y,lamp.At.z-p.y).sqrMagnitude;
                    float reach=Mathf.Clamp01(1-d2*d2/Mathf.Pow(lamp.Reach,4));
                    sum+=lamp.Colour.x*reach*reach/(d2+.6f)*(fade?Share(edges[k],p,column,row):1);
                }
                return sum;
            }
            var random=new System.Random(4);
            float step=0,before=0;
            for(int i=0;i<4000;i++)
            {
                // A point on the line between two squares, seen from both of them.
                int column=random.Next(1,side),row=random.Next(1,side);
                float along=(float)random.NextDouble()*Square;
                bool north=i%2==0;
                var p=north?new Vector2(column*Square,row*Square+along):new Vector2(column*Square+along,row*Square);
                int c=north?column-1:column,r=north?row:row-1;
                step=Mathf.Max(step,Mathf.Abs(Light(p,column,row,true)-Light(p,c,r,true)));
                before=Mathf.Max(before,Mathf.Abs(Light(p,column,row,false)-Light(p,c,r,false)));
            }
            Assert.Less(step,.001f);
            Assert.Greater(before,.02f,"The sample must include lamps that a square had no room for");
        }

        // What a square lists and what it leaves out must add up to the same light on both sides of a line.
        [TestCase(8)]
        [TestCase(CityLamps.Slots)]
        public void NoLightIsLostBetweenSquares(int used)
        {
            var lamps=Scatter(700,5);
            const int side=20,points=CityLamps.Points;
            var slots=CityLamps.Sort(lamps,Vector2.zero,side,side);
            var ground=CityLamps.Ground(lamps,Vector2.zero,side,side);
            var tile=new int[side*side];
            var rest=CityLamps.Rest(lamps,slots,ground,Vector2.zero,side,side,used,tile);
            Assert.AreEqual((tile.Max()+1)*points*points,rest.Length);
            for(int i=0;i<tile.Length;i++) Assert.AreEqual(slots[i*CityLamps.Slots+used-1]>=0,tile[i]>=0,"Only a full square leaves lamps out");
            float Height(int column,int row,float v)=>Mathf.Lerp(ground[row*(side+1)+column],ground[(row+1)*(side+1)+column],v);
            float Listed(Vector2 p,float height,int column,int row)
            {
                float sum=0;
                int first=(row*side+column)*CityLamps.Slots;
                for(int k=first;k<first+used && slots[k]>=0;k++) sum+=lamps[slots[k]].Colour.y*CityLamps.Reaching(lamps[slots[k]],p.x,p.y,height);
                return sum;
            }
            // The same blending as the graphics card does inside a tile.
            float Left(Vector2 p,int column,int row)
            {
                int at=tile[row*side+column]*points*points;
                if(at<0) return 0;
                float u=(p.x/Square-column)*(points-1),v=(p.y/Square-row)*(points-1);
                int x=Mathf.Clamp((int)u,0,points-2),y=Mathf.Clamp((int)v,0,points-2);
                float Across(int line)=>Mathf.Lerp(rest[at+line*points+x].y,rest[at+line*points+x+1].y,u-x);
                return Mathf.Lerp(Across(y),Across(y+1),v-y);
            }
            // Exact at every stored point on a line.
            for(int row=0;row<side;row++)
                for(int column=1;column<side;column++)
                    for(int k=0;k<points;k++)
                    {
                        float v=k/(points-1f),height=Height(column,row,v);
                        var p=new Vector2(column*Square,(row+v)*Square);
                        float all=lamps.Sum(x=>x.Colour.y*CityLamps.Reaching(x,p.x,p.y,height));
                        for(int c=column-1;c<=column;c++)
                            Assert.AreEqual(all,Listed(p,height,c,row)+Left(p,c,row),all*.002f+.0002f);
                    }
            // Close between them.
            var random=new System.Random(4);
            float with=0,without=0;
            for(int i=0;i<4000;i++)
            {
                int column=random.Next(1,side),row=random.Next(0,side);
                float v=(float)random.NextDouble(),height=Height(column,row,v);
                var p=new Vector2(column*Square,(row+v)*Square);
                float a=Listed(p,height,column,row),b=Listed(p,height,column-1,row);
                without+=Mathf.Abs(a-b);
                with+=Mathf.Abs(a+Left(p,column,row)-b-Left(p,column-1,row));
            }
            Assert.Greater(without,1,"The sample must include lamps that a square had no room for");
            Assert.Less(with,without*.12f);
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
        public void CityShaderProvidesColourDepthAndSunShadows()
        {
            var shader=Shader.Find("Midnight/HarbourNight");
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var tag=new ShaderTagId("LightMode");
            var passes=Enumerable.Range(0,shader.passCount).Select(i=>shader.FindPassTagValue(i,tag).name).ToArray();
            CollectionAssert.AreEquivalent(new[]{"UNIVERSALFORWARD","DEPTHONLY","SHADOWCASTER"},passes.Select(p=>p.ToUpperInvariant()));
            var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Midnight/Content/MidnightURP.asset");
            Assert.IsTrue(urp.supportsMainLightShadows);
            Assert.AreEqual(1,urp.shadowCascadeCount,"The shafts sample one orthographic map");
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
            // Both draw the depth first, so no hidden wall is ever lit.
            foreach(var renderer in renderers) Assert.AreEqual(DepthPrimingMode.Forced,((UniversalRendererData)renderer).depthPrimingMode,renderer.name);
            Assert.AreEqual(ColorGradingMode.HighDynamicRange,urp.colorGradingMode);
            // Copies are requested by the High camera only.
            Assert.IsFalse(urp.supportsCameraDepthTexture);
            Assert.IsFalse(urp.supportsCameraOpaqueTexture);
        }
    }
}
