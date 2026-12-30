#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Midnight
{
    // Test-player devices only. No OS input injection or user profile writes.
    internal sealed class MenuProbe : IDisposable
    {
        readonly Keyboard keyboard;
        readonly Gamepad pad;
        readonly Action<Keyboard,Gamepad> read;
        readonly InputSettings.BackgroundBehavior habit=InputSystem.settings.backgroundBehavior;
        public MenuProbe(Action<Keyboard,Gamepad> action)
        {
            read=action;
            Sign.Probing=true;
            // The test keys keep working when another window is in front. Set this first,
            // because a device added without focus starts switched off.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>();
            pad=InputSystem.AddDevice<Gamepad>();
        }
        public IEnumerator KeyTap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return null;
            read(keyboard,pad);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
        }
        public IEnumerator Tap(GamepadButton key)
        {
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(key));
            yield return null;
            read(keyboard,pad);
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
        }
        public void Dispose()
        {
            Sign.Probing=false;
            InputSystem.settings.backgroundBehavior=habit;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(pad);
        }
    }

    public sealed partial class QuayRace
    {
        IEnumerator InspectControls()
        {
            Garage();
            using(var probe=new MenuProbe(ReadControls))
            {
                yield return probe.Tap(GamepadButton.South);
                if(!Expect(stage==Stage.Atlas && !quick,"pad career")) yield break;
                yield return probe.Tap(GamepadButton.RightShoulder);
                if(!Expect(filter==1 && visible.Count==1,"pad filter")) yield break;
                yield return probe.Tap(GamepadButton.North);
                yield return probe.Tap(GamepadButton.DpadDown);
                yield return probe.Tap(GamepadButton.South);
                yield return probe.Tap(GamepadButton.DpadRight);
                if(!Expect(stage==Stage.Workshop && previewCar==1 && Data.Active==0,"pad preview")) yield break;
                yield return probe.Tap(GamepadButton.North);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Enter);
                yield return probe.KeyTap(Key.RightArrow);
                if(!Expect(stage==Stage.Workshop && slot==0 && option==1 && !Data.Tyres,"keyboard preview")) yield break;
                yield return probe.KeyTap(Key.Tab);
                if(!Expect(slot==GarageBook.Front && option==0,"keyboard shelf")) yield break;
                yield return probe.KeyTap(Key.G);
                yield return probe.KeyTap(Key.M);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Enter);
                if(!Expect(stage==Stage.Grid && quick && selected==1,"keyboard grid")) yield break;
                yield return probe.Tap(GamepadButton.Start);
                if(!Expect(paused,"pad pause")) yield break;
                yield return probe.KeyTap(Key.P);
                if(!Expect(!paused,"keyboard resume")) yield break;
                // Escape and B share one step back. On the road it opens the pause menu.
                if(!Expect(Back() && paused && Time.timeScale==0,"back pauses")) yield break;
                yield return probe.Tap(GamepadButton.DpadUp);
                if(!Expect(paused && stage==Stage.Grid && PauseMenu[pauseRow]=="Main menu","pause wraps")) yield break;
                if(!Expect(Back() && !paused && Time.timeScale==1,"back resumes")) yield break;
                yield return probe.Tap(GamepadButton.Start);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Enter);
                if(!Expect(!paused && stage==Stage.Grid && quick && selected==1,"pause restart")) yield break;
                yield return probe.Tap(GamepadButton.Start);
                yield return probe.Tap(GamepadButton.DpadDown);
                yield return probe.Tap(GamepadButton.DpadDown);
                yield return probe.Tap(GamepadButton.South);
                if(!Expect(!paused && stage==Stage.Roam,"pause free drive")) yield break;
                yield return probe.KeyTap(Key.P);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Enter);
                if(!Expect(planning && paused,"pause map")) yield break;
                if(!Expect(Back() && !planning && !paused && Time.timeScale==1,"back closes map")) yield break;
                Garage();
                Choose(2);
                if(!Expect(stage==Stage.Workshop && Back() && stage==Stage.Garage,"back from workshop")) yield break;
                Choose(3);
                if(!Expect(stage==Stage.Atlas && Back() && stage==Stage.Garage,"back from events")) yield break;
                if(!Expect(!Back(),"back to title")) yield break;
                Choose(3);
                Grid(1,true);
                Debug.Log("MIDNIGHT PAUSE PASS");
                Preferences.Rebind(NightOptions.Home,Key.K);
                yield return probe.KeyTap(Key.K);
                Preferences.Rebind(NightOptions.Home,Key.G);
                if(!Expect(stage==Stage.Garage && Data.PaidFinishes==0,"remapped garage")) yield break;
                Choose(4);
                yield return probe.KeyTap(Key.Tab);
                if(!Expect(planning && paused && Time.timeScale==0,"open full map")) yield break;
                // One step to the right keeps the row, whatever the number of stops is.
                char beside=CityRoads.Ids[CityRoads.Index('G')+(CityRoads.Nodes.Length+1)/2];
                yield return probe.Tap(GamepadButton.DpadRight);
                if(!Expect(cursor==beside && destination=='G' && trip.Metres>1000,"select "+beside)) yield break;
                yield return Snap("CityMap");
                yield return probe.Tap(GamepadButton.South);
                if(!Expect(!paused && !planning && destination==beside && Time.timeScale==1,"navigate")) yield break;
                yield return probe.Tap(GamepadButton.LeftShoulder);
                yield return probe.KeyTap(Key.DownArrow);
                yield return probe.KeyTap(Key.Tab);
                if(!Expect(!planning && destination==beside && trip.Path.EndsWith(beside.ToString()),"cancel change")) yield break;
                yield return probe.KeyTap(Key.Tab);
                yield return probe.KeyTap(Key.LeftArrow);
                yield return probe.KeyTap(Key.Enter);
                if(!Expect(!planning && destination=='G' && trip.Arrived,"home")) yield break;
                Garage();
                Debug.Log("MIDNIGHT WORLD MAP PASS");
            }
            Debug.Log("MIDNIGHT CONTROLS PASS");
        }
    }
}
#endif
