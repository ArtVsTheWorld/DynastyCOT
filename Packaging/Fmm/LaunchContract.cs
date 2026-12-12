using System;
using System.Diagnostics;
using System.Threading;

namespace DynastyCOT.Fmm
{
    // Host-independent surface for the existing module launch actions. These
    // are COT types, not replacement Frosty SDK assemblies or FMM API shims.
    public interface ILogger { void Log(string text,params object[] values); }
    public enum PluginManagerType { ModManager }
    public abstract class ModuleAction
    {
        public virtual Action<ILogger,PluginManagerType,CancellationToken> PreLaunchAction { get { return null; } }
        public virtual Action<ILogger,PluginManagerType,CancellationToken> PostLaunchAction { get { return null; } }
    }
    internal sealed class HostLog:ILogger
    {
        public void Log(string text,params object[] values){PayloadRuntime.Note(values.Length==0?text:String.Format(text,values));}
    }
    internal static class HostTarget
    {
        private static readonly object gate=new object();
        private static ProcessIdentity selected;
        internal static void Set(ProcessIdentity target){lock(gate)selected=target;}
        internal static void Clear(int? pid){lock(gate)if(selected!=null&&(!pid.HasValue||selected.Pid==pid.Value))selected=null;}
        internal static Process[] Processes()
        {
            ProcessIdentity target;lock(gate)target=selected;if(target==null)return new Process[0];
            Process process=null;
            try{process=Process.GetProcessById(target.Pid);if(process.HasExited||process.StartTime.ToUniversalTime().Ticks!=target.StartTicks||!String.Equals(System.IO.Path.GetFullPath(process.MainModule.FileName),target.Path,StringComparison.OrdinalIgnoreCase)){process.Dispose();return new Process[0];}return new[]{process};}
            catch{if(process!=null)process.Dispose();return new Process[0];}
        }
    }
}
