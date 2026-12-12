using File = Ace.DynastyCOT.StorageFile;
using Path = Ace.DynastyCOT.StoragePath;
using System;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Text;

namespace OfflineDynastySettings
{
    internal sealed class PersistenceController : IDisposable
    {
        private readonly PersistenceContext context;
        private readonly Action<string> log;
        private readonly EventWaitHandle ready;
        private DetachedProcess helper;
        private string descriptor;
        internal int HelperPid { get { return helper == null ? 0 : helper.Id; } }
        internal PersistenceController(PersistenceContext context, Action<string> log)
        {
            this.context = context; this.log = log;
            context.ReadyEvent = "Local\\OfflineDynastySettingsReady_" + context.Pid + "_" + context.Started + "_" + Guid.NewGuid().ToString("N");
            ready = new EventWaitHandle(false,EventResetMode.ManualReset,context.ReadyEvent);
        }
        internal static string ResolveHelper()
        {
            return RuntimeFiles.Resolve(Path.GetDirectoryName(typeof(PersistenceController).Assembly.Location));
        }
        internal void EnsureReady()
        {
            if(helper!=null && helper.HasExited) {
                int exit=helper.ExitCode; helper.Dispose(); helper=null; ready.Reset();
                if(exit==5)throw new HookOwnershipException("The settings helper detected changed plugin code.");
                log("Settings helper exited (code " + exit + "); restarting it while this game is running.");
            }
            if(helper==null) {
                string exe=RuntimeFiles.PathIn(Path.GetDirectoryName(typeof(PersistenceController).Assembly.Location));
                descriptor=Path.Combine(Path.GetDirectoryName(exe),"game-"+context.Pid+"-"+context.Started+"-"+Guid.NewGuid().ToString("N")+".json");
                try {
                    using(RuntimeFiles.OpenVerified(exe)){
                        File.WriteAllText(descriptor,new JavaScriptSerializer().Serialize(context));
                        helper=DetachedProcess.Start(exe,descriptor,log);
                    }
                }
                catch { try { File.Delete(descriptor); } catch { } throw; }
                log("Starting verified external read-only settings helper for PID " + context.Pid + ".");
            }
            if(!ready.WaitOne(0))throw new InvalidOperationException("Waiting for the settings helper to confirm it can save; will retry.");
        }
        public void Dispose()
        {
            // MMC owns only this local process/event handle. Do not kill the
            // helper: its saving loop must survive MMC and end with the game.
            if(helper!=null) { helper.Dispose(); helper=null; }
            ready.Dispose();
        }

        // Process.Start inherits all inheritable handles even when its standard
        // streams are redirected. Use the Windows API with inheritance disabled
        // so the helper cannot keep MMC's pipes, files, or other handles alive.
        private sealed class DetachedProcess : IDisposable
        {
            // Windows process flags are not native game addresses. Keep their
            // independent meanings explicit so title-update relocation cannot
            // turn a flag mask into a moved executable RVA.
            private const uint CreateNoWindow = 0x08000000;
            private const uint IdlePriorityClass = 0x00000040;
            private const uint CreateBreakawayFromJob = 0x01000000;
            private const uint BaseCreationFlags = CreateNoWindow | IdlePriorityClass;
            private IntPtr handle;
            internal int Id;
            private DetachedProcess(IntPtr handle,int id) { this.handle=handle;Id=id; }
            internal int ExitCode { get { uint code;if(!GetExitCodeProcess(handle,out code))throw new Win32Exception(Marshal.GetLastWin32Error());return unchecked((int)code); } }
            internal bool HasExited { get { return ExitCode!=259; } }
            internal static DetachedProcess Start(string exe,string descriptor,Action<string> log)
            {
                Ace.DynastyCOT.StorageIO.RequireExecutablePath(exe);
                StartupInfo startup=new StartupInfo { Size=(uint)Marshal.SizeOf(typeof(StartupInfo)),Flags=1,ShowWindow=0 };
                ProcessInfo info;uint flags=BaseCreationFlags;bool inJob;
                if(IsProcessInJob(new IntPtr(-1),IntPtr.Zero,out inJob) && inJob)flags|=CreateBreakawayFromJob;
                StringBuilder command=new StringBuilder("\""+exe+"\" \""+descriptor+"\"");
                if(!CreateProcessW(exe,command,IntPtr.Zero,IntPtr.Zero,false,flags,IntPtr.Zero,Path.GetDirectoryName(exe),ref startup,out info)) {
                    int error=Marshal.GetLastWin32Error();
                    if((flags&CreateBreakawayFromJob)==0 || error!=5)throw new Win32Exception(error);
                    command=new StringBuilder("\""+exe+"\" \""+descriptor+"\"");
                    if(!CreateProcessW(exe,command,IntPtr.Zero,IntPtr.Zero,false,BaseCreationFlags,IntPtr.Zero,Path.GetDirectoryName(exe),ref startup,out info))throw new Win32Exception(Marshal.GetLastWin32Error());
                    log("Windows restricted job breakaway; helper started with handle inheritance disabled.");
                }
                CloseHandle(info.Thread);return new DetachedProcess(info.Process,info.Pid);
            }
            public void Dispose() { if(handle!=IntPtr.Zero){CloseHandle(handle);handle=IntPtr.Zero;} }
        }
        [StructLayout(LayoutKind.Sequential)] private struct StartupInfo
        {
            internal uint Size;internal IntPtr Reserved,Desktop,Title;
            internal uint X,Y,XSize,YSize,XChars,YChars,Fill,Flags;
            internal ushort ShowWindow,ReservedBytes;internal IntPtr ReservedPointer,Input,Output,Error;
        }
        [StructLayout(LayoutKind.Sequential)] private struct ProcessInfo { internal IntPtr Process,Thread;internal int Pid,Tid; }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] private static extern bool CreateProcessW(string exe,StringBuilder command,IntPtr processAttributes,IntPtr threadAttributes,[MarshalAs(UnmanagedType.Bool)]bool inherit,uint flags,IntPtr environment,string directory,ref StartupInfo startup,out ProcessInfo info);
        [DllImport("kernel32.dll",SetLastError=true)] private static extern bool GetExitCodeProcess(IntPtr process,out uint code);
        [DllImport("kernel32.dll",SetLastError=true)] private static extern bool IsProcessInJob(IntPtr process,IntPtr job,[MarshalAs(UnmanagedType.Bool)]out bool inJob);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    }
}
