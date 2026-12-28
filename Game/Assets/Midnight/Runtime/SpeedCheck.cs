#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Midnight
{
    // Pictures and times of the car at speed. Player builds do not include it.
    public sealed partial class QuayRace
    {
        // Stops the race at one moment and takes it with and without motion blur, so that both
        // pictures and both times show exactly the same view.
        IEnumerator Freeze(string name)
        {
            float kmh=player.Speed*3.6f,seen=lens.fieldOfView,lean=Mathf.DeltaAngle(0,lens.transform.eulerAngles.z);
            Time.timeScale=0;
            yield return null;
            Debug.Log($"MIDNIGHT SPEED {name} kmh={kmh:F0} view={seen:F1} lean={lean:F2} blur={SpeedBlur.Shown}");
            if(!Expect(SpeedBlur.Shown,"motion blur at speed "+name)) yield break;
            yield return Meter(name);
            SpeedBlur.Rest();
            yield return Meter(name+"Sharp");
            Time.timeScale=1;
        }

        IEnumerator CheckSpeed()
        {
            int sync=QualitySettings.vSyncCount;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Preferences.high=true;
            Preferences.still=Preferences.steady=false;
            Preferences.Apply(streets,lens);
            // The start of a free drive, then the ring of lamps from the kerb and from above.
            var quay=CityRoads.Node('G');
            yield return Stand("Quay",quay,Vector3.forward);
            yield return Stand("QuayBack",quay+Vector3.forward*52,Vector3.back);
            yield return InspectStreet("QuayRing",quay+new Vector3(58,2.4f,-46),quay+Vector3.up*8);
            yield return InspectStreet("QuayAbove",quay+new Vector3(120,96,-150),quay);
            foreach(var (id,mark) in new[]{("R01",420f),("R01",900f),("R18",1500f),("R24",2950f),("R26",4700f),("R12",1300f)})
            {
                Preferences.weather=1+(int)(id=="R12"?Sky.Heavy:Sky.Wet);
                Garage();Choose(3);
                Grid(System.Array.FindIndex(routes,x=>x.Spec.id==id),true);
                Time.timeScale=8;
                yield return new WaitUntil(()=>ended || human.Distance>mark-70);
                if(ended) yield break;
                Time.timeScale=1;
                yield return new WaitUntil(()=>ended || human.Distance>mark);
                if(ended) yield break;
                yield return Freeze(id+"At"+mark);
                if(ended) yield break;
            }
            // Low draws no blur, and Off means off.
            Preferences.sharp=2;
            yield return null;yield return null;
            if(!Expect(!SpeedBlur.Shown,"motion blur off")) yield break;
            Preferences.sharp=0;
            Preferences.high=false;
            Preferences.Apply(streets,lens);
            yield return null;yield return null;
            if(!Expect(!SpeedBlur.Shown,"no motion blur on Low")) yield break;
            // Steady camera keeps one width of view and stays level.
            Preferences.high=Preferences.steady=true;
            Preferences.Apply(streets,lens);
            for(int i=0;i<30;i++)
            {
                yield return null;
                if(!Expect(Mathf.Abs(lens.fieldOfView-baseView)<.01f && Mathf.Abs(Mathf.DeltaAngle(0,transform.eulerAngles.z))<.02f,"steady camera")) yield break;
            }
            QualitySettings.vSyncCount=sync;
            ended=true;
            Debug.Log("MIDNIGHT SPEED PASS");
            Farewell.Leave(0);
        }

        // -midnightCosts stops race R01 where it takes the longest to draw, then leaves out one part
        // of the picture at a time. The difference to the full picture is what that part costs.
        bool bare;
        IEnumerator CheckCosts()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Preferences.high=true;
            Preferences.still=Preferences.steady=false;
            Preferences.Apply(streets,lens);
            var urp=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            var data=lens.GetUniversalAdditionalCameraData();
            var contact=urp.rendererDataList[1].rendererFeatures.Find(x=>x is ScreenSpaceAmbientOcclusion);
            var lamps=Shader.GetGlobalVector("_LampMap");
            var timing=new FrameTiming[1];
            var whole=new float[90];var card=new float[90];var main=new float[90];var draw=new float[90];
            IEnumerator Cost(string name)
            {
                for(int n=0;n<14;n++) yield return null;
                for(int n=0;n<whole.Length;n++)
                {
                    yield return null;
                    FrameTimingManager.CaptureFrameTimings();
                    FrameTimingManager.GetLatestTimings(1,timing);
                    whole[n]=Time.unscaledDeltaTime*1000;
                    card[n]=(float)timing[0].gpuFrameTime;
                    main[n]=(float)timing[0].cpuMainThreadFrameTime;
                    draw[n]=(float)timing[0].cpuRenderThreadFrameTime;
                }
                System.Array.Sort(whole);System.Array.Sort(card);System.Array.Sort(main);System.Array.Sort(draw);
                Debug.Log($"MIDNIGHT COST {name} frame={whole[45]:F2} p99={whole[88]:F2} graphics={card[45]:F2} main={main[45]:F2} render={draw[45]:F2}");
            }
            foreach(string place in new[]{"Village","Start","Market"})
            {
                Garage();Choose(3);Grid(place=="Village"?25:0,true);
                Time.timeScale=16;
                yield return new WaitUntil(()=>ended || (place=="Village"?human.Distance>5050:place=="Start"?clock>12:human.Distance>route.Turns[0]-38));
                if(ended) yield break;
                Time.timeScale=0;
                yield return null;
                yield return Snap("Cost"+place);
                yield return Cost(place+"Full");
                float shutter=Preferences.sharp;
                Preferences.sharp=2;SpeedBlur.Rest();
                yield return Cost(place+"NoBlur");
                contact.SetActive(false);yield return Cost(place+"NoContact");contact.SetActive(true);
                data.renderPostProcessing=false;yield return Cost(place+"NoFilm");data.renderPostProcessing=true;
                data.antialiasing=AntialiasingMode.None;yield return Cost(place+"NoSmoothing");data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
                bare=true;yield return Cost(place+"NoDisplay");bare=false;
                Shader.SetGlobalVector("_LampMap",new Vector4(lamps.x,lamps.y,lamps.z,0));yield return Cost(place+"NoLamps");Shader.SetGlobalVector("_LampMap",lamps);
                Shader.SetGlobalFloat("_MidnightDetail",0);yield return Cost(place+"LowSurfaces");Shader.SetGlobalFloat("_MidnightDetail",1);
                urp.renderScale=.7071f;yield return Cost(place+"HalfPixels");urp.renderScale=1;
                int seen=lens.cullingMask;
                lens.cullingMask=0;yield return Cost(place+"Nothing");lens.cullingMask=seen;
                lens.farClipPlane=700;yield return Cost(place+"Near700");lens.farClipPlane=1650;
                yield return Cost(place+"NoBlurAgain");
                Preferences.sharp=(int)shutter;
                Time.timeScale=1;
            }
            ended=true;
            Debug.Log("MIDNIGHT COST PASS");
            Farewell.Leave(0);
        }

        // -midnightFetch draws the scenery in the order it was built, out of sight, and shows how fast
        // the graphics card reads it. When the card is full, one stretch lands in the memory of the
        // computer and takes about six times as long. Free the card before comparing any speed.
        IEnumerator CheckFetch()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            Preferences.high=true;
            Preferences.Apply(streets,lens);
            var timing=new FrameTiming[1];
            var card=new float[14];
            Garage();Choose(3);Grid(0,true);
            yield return new WaitForSecondsRealtime(2);
            Time.timeScale=0;
            int slow=0;
            var set=new System.Collections.Generic.List<(Mesh mesh,Material mat)>();
            foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var m=r.GetComponent<MeshFilter>()?.sharedMesh;
                if(m && m.vertexCount>0 && r.sharedMaterial && m.name.EndsWith("surface")) set.Add((m,r.sharedMaterial));
            }
            set.Sort((a,b)=>b.mesh.GetInstanceID().CompareTo(a.mesh.GetInstanceID()));
            int kept=lens.cullingMask;
            lens.cullingMask=1<<30;
            var away=Matrix4x4.TRS(lens.transform.position-lens.transform.forward*90000,Quaternion.identity,Vector3.one);
            for(int from=0,part=0;from<set.Count;part++)
            {
                int to=from;long corners=0,ends=0;
                while(to<set.Count && corners<300000) { corners+=set[to].mesh.vertexCount;ends+=set[to].mesh.GetIndexCount(0);to++; }
                for(int n=0;n<22;n++)
                {
                    for(int k=0;k<8;k++) for(int i=from;i<to;i++)
                    {
                        var rp=new RenderParams(set[i].mat){layer=30,worldBounds=new Bounds(lens.transform.position,Vector3.one*500)};
                        Graphics.RenderMesh(rp,set[i].mesh,0,away);
                    }
                    yield return null;
                    FrameTimingManager.CaptureFrameTimings();
                    FrameTimingManager.GetLatestTimings(1,timing);
                    if(n>=8) card[n-8]=(float)timing[0].gpuFrameTime;
                }
                System.Array.Sort(card);
                Debug.Log($"MIDNIGHT FETCH {part} meshes={to-from} corners={corners} ends={ends} graphics={card[7]:F2} each={(card[7]-.7f)*1e6f/(8*ends):F2} first={set[from].mesh.name}");
                if((card[7]-.7f)*1e6f/(8*ends)>.7f) slow++;
                from=to;
            }
            lens.cullingMask=kept;
            ended=true;
            Debug.Log($"MIDNIGHT FETCH PASS slow={slow}");
            Farewell.Leave(0);
        }

        IEnumerator TraceSurfaces()
        {
            Preferences.high=!Curtain.TracingLow;
            Preferences.Apply(streets,lens);
            crowded=1;
            for(int i=0;i<5;i++) { Garage();Choose(i);yield return new WaitForSecondsRealtime(.25f); }
            foreach(Sky sky in System.Enum.GetValues(typeof(Sky)))
            {
                Preferences.weather=1+(int)sky;
                var places=new System.Collections.Generic.List<Vector3>();
                foreach(char node in "GEDK35IOV678") places.Add(CityRoads.Node(node));
                // In front of the falls, and under the roof of the gallery.
                places.Add(CityRoads.Between('6','7').Line.At((CityLandscape.Span.x+CityLandscape.Span.y)*.5f));
                places.Add(CityRoads.Between('7','9').Line.At((QuayStreets.Shed.x+QuayStreets.Shed.y)*.5f));
                foreach(var place in places)
                {
                    Free();
                    // New traffic for every place, so that all kinds are drawn near and far.
                    traffic.Close();
                    Place(player,place,Vector3.forward);
                    streets.Weather.Cut();
                    for(int turn=0;turn<4;turn++)
                    {
                        yaw=turn*90;
                        for(int i=0;i<3;i++) { yield return null;yaw=turn*90; }
                    }
                }
                Garage();Choose(3);Grid(System.Array.FindIndex(routes,x=>x.Spec.id=="R12"),true);
                streets.Show(true);
                yield return new WaitForSecondsRealtime(7);
            }
            Halt(true);
            yield return new WaitForSecondsRealtime(.3f);
            Halt(false);
            if(!Expect(Curtain.Keep(Evidence),"surface recording")) yield break;
            ended=true;
            Debug.Log("MIDNIGHT TRACE PASS");
            Farewell.Leave(0);
        }
    }
}
#endif
