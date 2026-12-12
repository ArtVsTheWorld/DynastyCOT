using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FootballEditor.Plugins;

namespace DynastyCOT.Fmm
{
    internal sealed record ProcessIdentity(int Pid,long StartTicks,string Path);
    internal interface ILaunchEnvironment
    {
        DateTime UtcNow {get;}
        Task Prepare();
        ProcessIdentity Inspect(int pid);
        void Select(ProcessIdentity target);
        void Start();
        void Clear(int? pid);
        void Note(string message);
    }
    internal sealed class LaunchController
    {
        private readonly ILaunchEnvironment environment;
        private readonly object gate=new object();
        private readonly HashSet<string> started=new HashSet<string>(StringComparer.Ordinal);
        private Task preparation;
        private string expected;
        private long earliest;
        private int generation;
        private int? currentPid;
        internal LaunchController(ILaunchEnvironment environment){this.environment=environment;}
        internal static bool Supported(string executable)
        {
            try{return !String.IsNullOrWhiteSpace(executable)&&Path.IsPathFullyQualified(executable)&&String.Equals(Path.GetFileName(executable),"CollegeFB27.exe",StringComparison.OrdinalIgnoreCase);}
            catch{return false;}
        }
        private Task Prepare(){return Task.Run(async()=>{try{await environment.Prepare().ConfigureAwait(false);}catch(Exception error){environment.Note("FMM runtime preparation failed; no module was started: "+error);throw;}});}
        internal void Discovered(){lock(gate)if(preparation==null)preparation=Prepare();}
        internal Task Event(ModManagerGameLaunchPhase phase,ModManagerGameLaunchContext context)
        {
            if(context==null||!Supported(context.ExecutablePath))return Task.CompletedTask;
            string path=Path.GetFullPath(context.ExecutablePath);
            if(phase==ModManagerGameLaunchPhase.Exited){lock(gate){
                // A delayed exit from an earlier launch must not cancel the
                // current launch, including while its payload is preparing.
                if(!context.ProcessId.HasValue||context.ProcessId!=currentPid||!String.Equals(path,expected,StringComparison.OrdinalIgnoreCase))return Task.CompletedTask;
                environment.Clear(currentPid);generation++;expected=null;currentPid=null;
            }return Task.CompletedTask;}
            if(phase==ModManagerGameLaunchPhase.BeforeLaunch){
                lock(gate){generation++;environment.Clear(null);currentPid=null;expected=path;earliest=environment.UtcNow.AddSeconds(-2).Ticks;
                    if(preparation==null||preparation.IsFaulted||preparation.IsCanceled)preparation=Prepare();}
                return Task.CompletedTask;
            }
            if(phase!=ModManagerGameLaunchPhase.Started||context.ProcessId is not int pid||pid<=0)return Task.CompletedTask;
            int request;Task ready;long lower;
            lock(gate){if(expected==null||!String.Equals(expected,path,StringComparison.OrdinalIgnoreCase)||currentPid.HasValue&&currentPid!=pid){environment.Note("Ignored Started without its matching BeforeLaunch. No module was started.");return Task.CompletedTask;}currentPid=pid;request=generation;ready=preparation;lower=earliest;}
            return Task.Run(async()=>{
                try{
                    if(ready==null)throw new InvalidOperationException("Runtime preparation was not requested.");await ready.ConfigureAwait(false);
                    var process=environment.Inspect(pid);
                    if(process==null||process.Pid!=pid||process.StartTicks<lower||process.StartTicks>environment.UtcNow.AddSeconds(2).Ticks||!String.Equals(Path.GetFullPath(process.Path),path,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("FMM game PID/path/start-time does not match this launch. No module was started.");
                    lock(gate){
                        if(request!=generation||expected==null||!String.Equals(path,expected,StringComparison.OrdinalIgnoreCase))return;
                        string key=pid+":"+process.StartTicks;if(started.Contains(key))return;
                        // Failed or uncertain activation cannot be replayed over
                        // hooks potentially installed by the first request.
                        if(started.Count>=256)throw new InvalidOperationException("Launch identity limit reached; restart FMM before another game.");
                        started.Add(key);environment.Select(process);environment.Start();environment.Note("Matching FMM launch accepted: "+key+". Module/native readiness is reported separately.");
                    }
                }catch(Exception error){environment.Note("FMM module launch was not confirmed: "+error);}
            });
        }
    }
}
