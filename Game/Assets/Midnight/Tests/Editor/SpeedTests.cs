using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Midnight.Tests
{
    public sealed class SpeedTests
    {
        const float Shutter=SpeedBlur.Full;
        static readonly Vector3 Eye=new Vector3(2100,12,480);

        // Where the camera sees a point: metres to the right, up and ahead.
        static Vector3 Seen(Quaternion turn,Vector3 point)=>Quaternion.Inverse(turn)*(point-Eye);

        [Test]
        public void AStillCameraLeavesNoStreaks()
        {
            var turn=Quaternion.Euler(6,130,0);
            var point=Eye+turn*new Vector3(4,-1,30);
            var was=SpeedBlur.Back(Eye,turn,Vector3.zero,Vector3.zero,Shutter).MultiplyPoint3x4(point);
            Assert.Less((was-point).magnitude,.003f);
        }

        [Test]
        public void DrivingForwardStreaksAwayFromTheMiddle()
        {
            var turn=Quaternion.Euler(0,40,0);
            var back=SpeedBlur.Back(Eye,turn,turn*Vector3.forward*50,Vector3.zero,Shutter);
            // A lamp ahead was further away by the distance driven while the shutter was open.
            var ahead=Seen(turn,back.MultiplyPoint3x4(Eye+turn*new Vector3(0,0,60)));
            Assert.AreEqual(60+50*Shutter,ahead.z,.01f);
            Assert.AreEqual(0,ahead.x,.005f);
            // So one beside the road moves outwards, and the nearer one moves more.
            float Outwards(float far)
            {
                var side=Seen(turn,back.MultiplyPoint3x4(Eye+turn*new Vector3(8,0,far)));
                return 8/far-side.x/side.z;
            }
            Assert.Greater(Outwards(10),Outwards(40));
            Assert.Greater(Outwards(40),0);
        }

        [Test]
        public void TurningRightStreaksTheStreetToTheLeft()
        {
            var turn=Quaternion.Euler(0,-25,0);
            var back=SpeedBlur.Back(Eye,turn,Vector3.zero,Vector3.up*60,Shutter);
            var was=Seen(turn,back.MultiplyPoint3x4(Eye+turn*new Vector3(0,0,50)));
            Assert.AreEqual(50*Mathf.Sin(60*Shutter*Mathf.Deg2Rad),was.x,.01f);
        }

        [Test]
        public void OlderSettingsGetMotionBlurAndBadOnesAreRefused()
        {
            string old=JsonUtility.ToJson(new NightOptions()).Replace(",\"sharp\":0","");
            StringAssert.DoesNotContain("sharp",old);
            Assert.AreEqual(SpeedBlur.Full,NightOptions.Parse(old).Shutter);
            Assert.AreEqual(SpeedBlur.Soft,NightOptions.Parse(JsonUtility.ToJson(new NightOptions{sharp=1})).Shutter);
            Assert.AreEqual(0,NightOptions.Parse(JsonUtility.ToJson(new NightOptions{sharp=2})).Shutter);
            Assert.AreEqual(0,new NightOptions{high=false}.Shutter,"Low has no depth image to follow");
            Assert.IsNull(NightOptions.Parse(JsonUtility.ToJson(new NightOptions{sharp=3})));
        }

        [TestCase(60,1)][TestCase(59.94,1)][TestCase(75,1)][TestCase(119.88,2)][TestCase(144,2)][TestCase(165,2)][TestCase(240,4)][TestCase(360,4)]
        public void PicturesArriveEvenlyOnFastScreens(double refresh,int wait)
        {
            Assert.AreEqual(wait,NightOptions.Beat(refresh,true,false));
            Assert.AreEqual(1,NightOptions.Beat(refresh,true,true));
            Assert.AreEqual(1,NightOptions.Beat(refresh,false,false));
            Assert.IsFalse(NightOptions.Parse(JsonUtility.ToJson(new NightOptions()).Replace(",\"loose\":false","")).loose);
        }

        [Test]
        public void OnlyHighHasMotionBlur()
        {
            const string folder="Assets/Midnight/Content/";
            UniversalRendererData Of(string name)=>AssetDatabase.LoadAssetAtPath<UniversalRendererData>(folder+name+".asset");
            Assert.AreEqual(1,Of("ForwardHigh").rendererFeatures.OfType<SpeedBlur>().Count(x=>x.isActive));
            Assert.IsEmpty(Of("Forward").rendererFeatures);
            var shader=Resources.Load<Shader>("NightSpeed");
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            Assert.AreEqual(2,shader.passCount);
        }

        [TestCase("NightHigh")]
        [TestCase("NightLow")]
        public void TheGraphicsCardCanPrepareBeforeTheFirstPicture(string name)
        {
            var list=Resources.Load<UnityEngine.Experimental.Rendering.GraphicsStateCollection>(name);
            Assert.IsNotNull(list,"Record it again with -midnightTrace");
            Assert.Greater(list.totalGraphicsStateCount,10);
            var shaders=new System.Collections.Generic.List<UnityEngine.Experimental.Rendering.GraphicsStateCollection.ShaderVariant>();
            list.GetVariants(shaders);
            Assert.IsTrue(shaders.Any(x=>x.shader && x.shader.name=="Midnight/HarbourNight"));
            Assert.AreEqual(name=="NightHigh",shaders.Any(x=>x.shader && x.shader.name=="Midnight/NightSpeed"));
        }
    }
}
