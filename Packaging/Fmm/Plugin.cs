using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using FootballEditor.Plugins;

namespace DynastyCOT.Fmm
{
    public sealed class Plugin:IModManagerPlugin,IModManagerGameLaunchPlugin
    {
        private readonly LaunchController controller=new LaunchController(new LaunchEnvironment());
        private int registered;
        public void Register(IModManagerPluginRegistry registry)
        {
            if(Interlocked.Exchange(ref registered,1)!=0)return;
            // Cache preparation is program files only; discovery never starts
            // a module watcher or attaches to an existing game.
            controller.Discovered();
        }
        public void OnGameLaunchEvent(ModManagerGameLaunchPhase phase,ModManagerGameLaunchContext context)
        {
            try{_ = controller.Event(phase,context);}catch(Exception error){PayloadRuntime.Note("FMM event rejected: "+error);}
        }
    }
    internal sealed class LaunchEnvironment:ILaunchEnvironment
    {
        private static ModuleAction action;
        public DateTime UtcNow {get{return DateTime.UtcNow;}}
        public Task Prepare(){PayloadRuntime.Prepare();return Task.CompletedTask;}
        public ProcessIdentity Inspect(int pid)
        {using(var process=Process.GetProcessById(pid)){if(process.HasExited)return null;return new ProcessIdentity(pid,process.StartTime.ToUniversalTime().Ticks,System.IO.Path.GetFullPath(process.MainModule.FileName));}}
        public void Select(ProcessIdentity target){HostTarget.Set(target);}
        public void Clear(int? pid){HostTarget.Clear(pid);}
        public void Note(string text){PayloadRuntime.Note(text);}
        public void Start()
        {
            if(action==null)action=ModuleFactory.Create();
            var callback=action.PreLaunchAction;if(callback==null)throw new InvalidOperationException("Module has no launch action.");
            callback(new HostLog(),PluginManagerType.ModManager,CancellationToken.None);
        }
    }
}
