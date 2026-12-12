using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace DynastyCOT.GameDll
{
    internal sealed class ProcessIdentity
    {
        internal readonly int Pid;
        internal readonly long StartTicks;
        internal readonly string Path;
        internal ProcessIdentity(int pid,long ticks,string path){Pid=pid;StartTicks=ticks;Path=path;}
    }
    // This worker is started only by the native DLL loaded in the game. It
    // never searches for a target or installs anything in a manager/game folder.
    internal static class Host
    {
        internal static bool ValidArguments(string[] args,out ProcessIdentity identity)
        {
            identity=null;int pid;long ticks;
            if(args==null||args.Length!=4||args[0]!="--game"||!Int32.TryParse(args[1],NumberStyles.None,CultureInfo.InvariantCulture,out pid)||pid<=0||!Int64.TryParse(args[2],NumberStyles.None,CultureInfo.InvariantCulture,out ticks)||ticks<=0)return false;
            try{string path=System.IO.Path.GetFullPath(args[3]);if(!System.IO.Path.IsPathRooted(args[3])||!String.Equals(System.IO.Path.GetFileName(path),"CollegeFB27.exe",StringComparison.OrdinalIgnoreCase))return false;identity=new ProcessIdentity(pid,ticks,path);return true;}catch{return false;}
        }
        private static int Main(string[] args)
        {
            try{
                ProcessIdentity target;if(!ValidArguments(args,out target))return 2;
                using(var game=Process.GetProcessById(target.Pid)){
                    if(game.HasExited||game.StartTime.ToUniversalTime().Ticks!=target.StartTicks||!String.Equals(System.IO.Path.GetFullPath(game.MainModule.FileName),target.Path,StringComparison.OrdinalIgnoreCase))return 3;
                    bool first;using(var guard=new Mutex(false,"Local\\DynastyCOT.GameHost."+Identity.Module+"."+target.Pid+"."+target.StartTicks,out first)){
                        if(!first)return 4;
                        HostTarget.Set(target);
                        // Loading a game DLL happens after process launch. Only
                        // missing immutable cache files may be created then;
                        // corrupt existing program files require a closed game.
                        PayloadRuntime.Prepare(()=>true);
                        using(var lease=Process.GetProcessById(target.Pid)){
                            if(lease.HasExited||lease.StartTime.ToUniversalTime().Ticks!=target.StartTicks)return 5;
                            var action=ModuleFactory.Create();var callback=action.PreLaunchAction;
                            if(callback==null)throw new InvalidOperationException("Missing module startup action.");
                            callback(new HostLog(),PluginManagerType.ModManager,CancellationToken.None);
                            PayloadRuntime.Note("Native game-DLL host accepted exact process "+target.Pid+":"+target.StartTicks+". Feature readiness is reported separately.");
                            game.WaitForExit();
                        }
                    }
                }
                return 0;
            }catch(Exception error){PayloadRuntime.Note("Native game-DLL host stopped without confirmed feature readiness: "+error);return 1;}
            finally{HostTarget.Clear(null);}
        }
    }
}
