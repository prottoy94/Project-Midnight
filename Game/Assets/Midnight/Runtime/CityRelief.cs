using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Midnight
{
    internal sealed partial class QuayStreets
    {
        VolumeProfile profile;
        Bloom glow;

        public void Lighting(Camera camera,bool high,bool still)
        {
            var data=camera.GetUniversalAdditionalCameraData();
            camera.allowHDR=true;
            // High has contact shading and copies the street for road reflections.
            data.SetRenderer(high?1:0);
            data.requiresColorOption=data.requiresDepthOption=high?CameraOverrideOption.On:CameraOverrideOption.Off;
            data.renderPostProcessing=true;
            // Small fittings are smaller than a pixel beyond this distance.
            var reach=new float[32];
            reach[SmallLayer]=high?230:1;
            camera.layerCullDistances=reach;
            camera.layerCullSpherical=true;
            data.antialiasing=high?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.None;
            if(!profile)
            {
                var volume=streets.gameObject.AddComponent<Volume>();
                volume.isGlobal=true;
                profile=ScriptableObject.CreateInstance<VolumeProfile>();
                volume.sharedProfile=profile;
                glow=profile.Add<Bloom>(true);
                glow.threshold.value=1.1f;
                glow.scatter.value=.64f;
                glow.clamp.value=14;
                // A film response lets lamps burn out while the street stays dark.
                profile.Add<Tonemapping>(true).mode.value=TonemappingMode.ACES;
                var grade=profile.Add<ColorAdjustments>(true);
                grade.postExposure.value=.9f;
                grade.contrast.value=-4;
                grade.saturation.value=-6;
                var lens=profile.Add<Vignette>(true);
                lens.intensity.value=.2f;
                lens.smoothness.value=.42f;
            }
            glow.active=high;
            Bleed(still);
        }

        // Light spreads a little further in wet air.
        public void Bleed(bool still)
        {
            if(glow) glow.intensity.value=(still?.11f:.24f)*(1+.42f*Weather.Glow);
        }

        System.Collections.Generic.IEnumerable<int> Surroundings(bool titleOnly)
        {
            const int span=24;
            for(int x=0;x<CityLandscape.Columns;x+=span)
                for(int z=0;z<CityLandscape.Rows;z+=span)
                {
                    var centre=land.Vertex(x+span/2,z+span/2);
                    if(titleOnly && (centre-CityRoads.Node('D')).sqrMagnitude>2400*2400) continue;
                    var relief=new Surface();
                    for(int i=x;i<x+span;i++)
                        for(int j=z;j<z+span;j++)
                            if(!land.Split(i,j)) relief.Quad(land.Vertex(i,j),land.Vertex(i,j+1),land.Vertex(i+1,j+1),land.Vertex(i+1,j));
                    relief.Build(streets,Kit.Tint("223049",17),world);
                    if(!titleOnly) { Hillsides(x,z,span);Woods(x,z,span);NorthWoods(x,z,span); }
                    yield return 0;
                }
            RidgeSlopes();
            yield return 0;
            if(!titleOnly)
            {
                PassYards();yield return 0;
                foreach(var _ in NorthScenery()) yield return 0;
            }
            foreach(var site in CityLandscape.Sites)
            {
                if(titleOnly && (site.Point-CityRoads.Node('D')).sqrMagnitude>2100*2100) continue;
                var plot=new GameObject(site.Name).transform;
                plot.SetParent(streets,false);
                BuildLandmark(site);
                Flush(plot,world);
            }
        }

        static Vector3 Foot(Vector3 p)=>new Vector3(p.x,-31,p.z);

        void Foundations(Street road)
        {
            var line=road.Line;
            int zone=NightDistrict.Zone(road.Id);
            bool overTunnel=road.Id=="GH" || road.Id=="HI";
            bool bridge=road.Level==Deck.Bypass || zone==8 || road.Id=="LX" || road.Id=="SV";
            float edge=bridge?14.7f:20;
            var side=Paint("18253F",16);
            var walk=Paint("2A364A",18);
            var deck=Paint("5C6066");
            int count=Mathf.CeilToInt((line.Length-196)/7);
            for(int i=0;i<count;i++)
            {
                float a=Mathf.Lerp(98,line.Length-98,(float)i/count);
                float b=Mathf.Lerp(98,line.Length-98,(float)(i+1)/count);
                for(int j=-1;j<=1;j+=2)
                {
                    var p=line.Lane(a,j*edge)-Up*.08f;
                    var q=line.Lane(b,j*edge)-Up*.08f;
                    var l=line.Lane(a,j*13.95f)-Up*.08f;
                    var r=line.Lane(b,j*13.95f)-Up*.08f;
                    walk.Quad(l,p,q,r,true);
                    bool shallow=bridge || overTunnel;
                    side.Quad(p,shallow?p-Up*1.6f:Foot(p),shallow?q-Up*1.6f:Foot(q),q,true);
                }
                if(!bridge) continue;
                var drop=Up*1.68f;
                deck.Quad(line.Lane(a,-edge)-drop,line.Lane(a,edge)-drop,
                    line.Lane(b,edge)-drop,line.Lane(b,-edge)-drop,true);
                if(road.Level!=Deck.Bypass || i%9!=4) continue;
                Vector3 pier=line.At(a);
                // The pier must also clear the lower deck in plan view.
                if(!FreePier(road,pier)) continue;
                var f=Vector3.Cross(line.Side(a),Up);
                float depth=pier.y+29;
                Solid(Steel,pier-Up*(depth/2+2.6f),f,4.8f,depth,3.6f,16);
                Solid("6A6E73",pier-Up*2.3f,f,26,1.6f,4);
                for(int j=-1;j<=1;j+=2)
                    Beam(pier-Up*8,pier+line.Side(a)*j*9-Up*2.6f,1.1f,Steel);
            }
        }

        static bool FreePier(Street bridge,Vector3 p)
        {
            p.y=0;
            foreach(var n in CityRoads.Nodes)
                if(new Vector2(n.x-p.x,n.z-p.z).sqrMagnitude<122*122) return false;
            foreach(var road in CityRoads.Links)
            {
                var bounds=road.Line.Extent;
                if(road==bridge || p.x<bounds.min.x-42 || p.x>bounds.max.x+42 ||
                    p.z<bounds.min.z-42 || p.z>bounds.max.z+42) continue;
                for(float d=0;d<road.Line.Length;d+=8)
                {
                    var point=road.Line.At(d);
                    point.y=0;
                    if((p-point).sqrMagnitude<42*42) return false;
                }
            }
            return true;
        }

        void Plaza(Vector3 centre,char node)
        {
            var edge=Paint("28334B",16);
            for(int i=0;i<72;i++)
            {
                var a=centre+Quaternion.Euler(0,5*i,0)*Vector3.forward*99.8f-Up*.1f;
                var b=centre+Quaternion.Euler(0,5*i+5,0)*Vector3.forward*99.8f-Up*.1f;
                bool shallow=node=='H' || node=='G' || node=='I';
                edge.Quad(a,b,shallow?b-Up*2:Foot(b),shallow?a-Up*2:Foot(a),true);
            }
        }
    }
}
