#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace Midnight
{
    // Says what the game was busy with when one picture took much longer than the others.
    internal sealed class PauseWatch : System.IDisposable
    {
        static readonly string[] words={"Shader","PSO","Pipeline","GPUProgram","GC.Collect","Loading","Upload","File","Present","WaitForGPU","WaitForLastPresentation","Semaphore","Physics.Simulate","PlayerLoop","Animation","Audio"};
        [StructLayout(LayoutKind.Sequential)] struct Counters { public uint size,faults;public System.UIntPtr peakSet,set,a,b,c,d,page,peakPage; }
        [StructLayout(LayoutKind.Sequential)] struct Machine { public uint size,load;public ulong total,free,totalPage,freePage,totalVirtual,freeVirtual,extended; }
        [DllImport("kernel32.dll",EntryPoint="K32GetProcessMemoryInfo")] static extern bool Memory(System.IntPtr process,ref Counters into,uint size);
        [DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Machine into);

        static List<(string name,ProfilerCategory group)> names;
        readonly List<(string name,ProfilerRecorder to)> open=new List<(string,ProfilerRecorder)>();
        readonly uint[] faults;
        readonly FrameTiming[] timing=new FrameTiming[1];
        double main,render,gpu,wait;
        uint before;

        public PauseWatch(int pictures)
        {
            if(names==null)
            {
                names=new List<(string,ProfilerCategory)>();
                var all=new List<ProfilerRecorderHandle>();
                ProfilerRecorderHandle.GetAvailable(all);
                foreach(var h in all)
                {
                    var about=ProfilerRecorderHandle.GetDescription(h);
                    if(about.UnitType!=ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                    foreach(string word in words)
                        if(about.Name.Contains(word)) { names.Add((about.Name,about.Category));break; }
                }
            }
            foreach(var (name,group) in names) open.Add((name,ProfilerRecorder.StartNew(group,name,pictures)));
            faults=new uint[pictures];
            before=Faults();
        }
        static uint Faults()
        {
            var c=new Counters();
            c.size=(uint)Marshal.SizeOf<Counters>();
            return Memory(GetCurrentProcess(),ref c,c.size)?c.faults:0;
        }
        public void Picture(int n)
        {
            uint now=Faults();
            faults[n]=now-before;
            before=now;
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timing)==0) return;
            main=System.Math.Max(main,timing[0].cpuMainThreadFrameTime);
            wait=System.Math.Max(wait,timing[0].cpuMainThreadPresentWaitTime);
            render=System.Math.Max(render,timing[0].cpuRenderThreadFrameTime);
            gpu=System.Math.Max(gpu,timing[0].gpuFrameTime);
        }
        public void Report(string where,int slowest,float ms)
        {
            var machine=new Machine();
            machine.size=(uint)Marshal.SizeOf<Machine>();
            GlobalMemoryStatusEx(ref machine);
            var text=new StringBuilder($"MIDNIGHT SLOW {where} ms={ms:F1} main={main:F1} wait={wait:F1} render={render:F1} gpu={gpu:F1} faults={faults[slowest]} freeMiB={machine.free>>20} busy=");
            foreach(var (name,to) in open)
            {
                double most=0;
                for(int i=0;i<to.Count;i++) most=System.Math.Max(most,to.GetSample(i).Value*1e-6);
                if(most>8) text.Append($"[{name} {most:F1}]");
            }
            Debug.Log(text.ToString());
        }
        public void Dispose() { foreach(var (_,to) in open) to.Dispose(); }
    }
}
#endif
