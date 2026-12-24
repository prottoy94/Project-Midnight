using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Midnight
{
    [RequireComponent(typeof(Camera))]
    public sealed class HandlingLab : MonoBehaviour
    {
        TrainingGround ground;
        TrainingCar car;
        DriverCommand input;
        float savedStep, yaw;
        int cap, ticks, brakeTick, lapGate, laps, rendered;
        bool reset, toggle, finished;
        Vector3 brakePoint, previous;
        float best, lapTime;

        public static int TrialCap()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args,"-midnightTrial");
            if (i >= 0 && i+1 < args.Length && int.TryParse(args[i+1],out int hz)
                && (hz == 30 || hz == 60 || hz == 120)) return hz;
            return 0;
        }

        void Start()
        {
            savedStep = Time.fixedDeltaTime;
            Time.fixedDeltaTime = 1f / 60;
            cap = TrialCap();
            if (cap > 0)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = cap;
            }
            var original = GameObject.Find("Test straight").GetComponent<MeshRenderer>().sharedMaterial;
            ground = new TrainingGround(original);
            car = new GameObject("Midnight compact").AddComponent<TrainingCar>();
            car.Create(ground);
            if (cap > 0)
            {
                // Isolate the braking test from the first bend of the lap course.
                var pad = new GameObject("Measurement lane").transform;
                pad.position = new Vector3(900,0,0);
                ground.Part(pad,"Straight",new Vector3(0,-.1f,0),new Vector3(32,.2f,540),"252D40",true);
                car.Place(new Vector3(900,.67f,-240),Quaternion.identity);
            }
            previous = TrainingGround.Grid - TrainingGround.Centre;
            GetComponent<Camera>().nearClipPlane = .08f;
            GetComponent<Camera>().farClipPlane = 440;
        }

        void OnDestroy()
        {
            if (savedStep > 0) Time.fixedDeltaTime = savedStep;
            ground?.Dispose();
        }

        void Update()
        {
            if (cap != 0) { rendered++; return; }
            var k = Keyboard.current;
            var g = Gamepad.current;
            input = ReadPedals(k,g);
            reset |= NightOptions.Press(k,NightOptions.Recover) || g?.buttonNorth.wasPressedThisFrame == true;
            toggle |= k?.tabKey.wasPressedThisFrame == true || g?.buttonWest.wasPressedThisFrame == true;
        }

        internal static DriverCommand ReadPedals(Keyboard k,Gamepad g)
        {
            float steer = g?.leftStick.ReadValue().x ?? 0;
            if (k != null && (k.leftArrowKey.isPressed || NightOptions.Held(k,NightOptions.Left))) steer = -1;
            if (k != null && (k.rightArrowKey.isPressed || NightOptions.Held(k,NightOptions.Right))) steer = 1;
            float gas = g?.rightTrigger.ReadValue() ?? 0;
            float back = g?.leftTrigger.ReadValue() ?? 0;
            if (k != null && (NightOptions.Held(k,NightOptions.Gas) || k.upArrowKey.isPressed)) gas = 1;
            if (k != null && (NightOptions.Held(k,NightOptions.Brake) || k.downArrowKey.isPressed)) back = 1;
            bool swap=NightOptions.Current.swapPad;
            bool face=g?.buttonSouth.isPressed==true, shoulder=g?.rightShoulder.isPressed==true;
            return new DriverCommand(steer,gas,back,NightOptions.Held(k,NightOptions.Hand) || (swap?shoulder:face),
                NightOptions.Held(k,NightOptions.Boost) || (swap?face:shoulder));
        }

        void FixedUpdate()
        {
            if (finished || !car) return;
            if (cap != 0) { TrialStep(); return; }
            if (toggle)
            {
                car.TogglePreset();
                toggle = false;
                reset = true;
                best = 0;
            }
            Vector3 p = car.transform.position - TrainingGround.Centre;
            if (reset || p.y < -3 || p.x < -141 || p.x > 191 || Mathf.Abs(p.z) > 234)
            {
                reset = false;
                car.ResetCar();
                previous = TrainingGround.Grid - TrainingGround.Centre;
                yaw = lapTime = laps = lapGate = 0;
                car.Apply(default,true);
                return;
            }
            car.Apply(input,false);
            // Four timing sectors, clockwise. Only used to compare handling.
            if (lapGate != 0) lapTime += Time.fixedDeltaTime;
            bool start = previous.z < -90 && p.z >= -90 && Mathf.Abs(p.x+44)<7;
            if (start)
            {
                if (lapGate == 4)
                {
                    laps++;
                    if (best == 0 || lapTime < best) best = lapTime;
                    Debug.Log($"Midnight handling lap {laps} seconds={lapTime:F2} slide={car.Slide}");
                }
                lapGate = 1;
                lapTime = 0;
            }
            else if (lapGate == 1 && previous.x < 0 && p.x >= 0 && Mathf.Abs(p.z-164)<7) lapGate++;
            else if (lapGate == 2 && previous.z > 0 && p.z <= 0 && Mathf.Abs(p.x-44)<7) lapGate++;
            else if (lapGate == 3 && previous.x > 0 && p.x <= 0 && Mathf.Abs(p.z+164)<7) lapGate++;
            previous = p;
        }

        void TrialStep()
        {
            ticks++;
            if (ticks <= 60) { car.Apply(default,true); return; }
            if (ticks % 120 == 0)
                Debug.Log($"TRIAL tick={ticks} xyz={car.Centre} kmh={car.ForwardSpeed*3.6f:F1} wheels={car.ContactCount} braking={brakeTick}");
            if (ticks > 1500 || Mathf.Abs(car.Centre.x - 900)>6 ||
                car.Centre.z > 250 || car.Centre.y < -.2f)
            {
                Debug.LogError($"MIDNIGHT TRIAL FAILED tick={ticks} xyz={car.Centre} kmh={car.ForwardSpeed*3.6f:F1} braking={brakeTick}");
                finished = true;
                Farewell.Leave(3);
                return;
            }
            if (brakeTick == 0 && car.ForwardSpeed * 3.6f >= 100)
            {
                brakeTick = ticks;
                brakePoint = car.Centre;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                StartCoroutine(Photograph());
#endif
            }
            car.Apply(new DriverCommand(0,1,0),brakeTick != 0);
            if (brakeTick == 0 || car.Speed > .14f) return;
            float time = (brakeTick-61)*Time.fixedDeltaTime;
            float metres = car.Centre.z - brakePoint.z;
            float actual = rendered / Mathf.Max(.01f,Time.timeSinceLevelLoad);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "MIDNIGHT TRIAL cap={0} seconds={1:F4} metres={2:F4} fps={3:F1}",cap,time,metres,actual));
            finished = true;
            Farewell.Leave(0);
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        System.Collections.IEnumerator Photograph()
        {
            yield return new WaitForEndOfFrame();
            var image = new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            image.Apply();
            var folder = System.IO.Path.GetDirectoryName(Application.consoleLogPath);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,$"Lab{cap}.png"),image.EncodeToPNG());
            Destroy(image);
        }
#endif

        void LateUpdate()
        {
            if (!car) return;
            var target = car.transform;
            yaw = Mathf.LerpAngle(yaw,target.eulerAngles.y,1-Mathf.Exp(-7*Time.deltaTime));
            var ahead = Quaternion.Euler(0,yaw,0)*Vector3.forward;
            var anchor = target.position + Vector3.up * .92f;
            var delta = -ahead * (5.8f+Mathf.Min(1.6f,car.Speed*.04f)) + Vector3.up * 1.65f;
            if (Physics.SphereCast(anchor,.27f,delta.normalized,out var hit,delta.magnitude,
                                   Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                delta = delta.normalized * Mathf.Max(.15f,hit.distance-.12f);
            transform.position = anchor + delta;
            transform.LookAt(anchor + ahead * (3.5f+car.Speed*.075f));
        }

        void OnGUI()
        {
            // Trials hide the display in a release. Development builds photograph it.
            if (!car || (cap != 0 && !Debug.isDebugBuild)) return;
            Sign.Begin();
            Sign.Panel(26,26,330,176,14,.9f);
            Sign.Text(48,58,Sign.Number(Mathf.RoundToInt(car.Speed*3.6f)),46,Sign.White,-1,5.8f);
            Sign.Text(142,66,"km/h",18,Sign.Mist);
            Sign.Text(332,60,"Gear "+(car.Gear < 0 ? "R" : Sign.Number(car.Gear)),22,Sign.Amber,1);
            Sign.Text(48,102,car.Slide ? "Slide setup" : "Grip setup",19,Sign.White);
            Sign.Text(332,102,$"Slip {car.SlipAngle:F0} deg",18,Sign.Mist,1);
            Sign.Text(48,136,$"Lap {laps + 1}",19,Sign.White);
            Sign.Text(332,136,best > 0 ? $"{lapTime:F2}   Best {best:F2}" : $"{lapTime:F2}",18,Sign.White,1);
            Sign.Text(48,170,$"{car.ContactCount} wheels down",18,Sign.Mist);
            Sign.Text(332,170,$"Sector {lapGate}",18,Sign.Mist,1);
            Sign.Slab(26,652,690,40,10);
            float x = Sign.Key(42,672,"Arrows","Drive",Sign.White,16);
            x = Sign.Key(x,672,NightOptions.KeyName(4),"Handbrake",Sign.White,16);
            x = Sign.Key(x,672,"Tab","Setup",Sign.White,16);
            x = Sign.Key(x,672,NightOptions.KeyName(6),"Reset",Sign.White,16);
            Sign.Key(x,672,"Esc","Title",Sign.White,16);
            Sign.End();
        }
    }
}
