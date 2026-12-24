using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Midnight
{
    // Closing the game. Unity 6000.3.30f1 rewrites its Direct3D 12 pipeline cache while it shuts the graphics
    // down, after the shaders in that cache have been freed. Some sessions ended with a crash report because of it.
    // So the process ends here instead, when Unity has finished with every script and everything is on disk.
    public static class Farewell
    {
        static uint result;

        public static void Leave(int code=0)
        {
            result=(uint)code;
            Application.Quit(code);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr process,uint code);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Ready()=>AppDomain.CurrentDomain.ProcessExit+=(_,_)=>TerminateProcess(GetCurrentProcess(),result);
#endif
    }
}
