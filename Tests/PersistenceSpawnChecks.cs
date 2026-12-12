// Exercises the production detached launcher with a harmless child in a private
// fixture. Neither parent nor child opens a game, settings store or save.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

class PersistenceSpawnChecks
{
 [DllImport("kernel32.dll")]static extern uint GetPriorityClass(IntPtr process);
 [DllImport("kernel32.dll")]static extern IntPtr GetConsoleWindow();
 [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr CreateEventW(ref SecurityAttributes attributes,bool manual,bool initial,IntPtr name);
 [DllImport("kernel32.dll")]static extern bool SetEvent(IntPtr value);
 [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr value,uint milliseconds);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr value);
 [StructLayout(LayoutKind.Sequential)]struct SecurityAttributes{internal uint Length;internal IntPtr Descriptor;[MarshalAs(UnmanagedType.Bool)]internal bool Inherit;}
 public class Fixture{public string Marker;public long ParentEvent;}
 static void Main(string[] args)
 {
  var json=new JavaScriptSerializer();
  if(args.Length==1){
   var fixture=json.Deserialize<Fixture>(File.ReadAllText(args[0]));
   bool eventAccess=SetEvent(new IntPtr(fixture.ParentEvent));
   File.WriteAllText(fixture.Marker,json.Serialize(new {priority=GetPriorityClass(Process.GetCurrentProcess().Handle),console=GetConsoleWindow().ToInt64(),eventAccess=eventAccess}));return;
  }
  if(args.Length<2)throw new ArgumentException("worker assembly, fixture folder, optional expect-87");
  Directory.CreateDirectory(args[1]);string child=Path.Combine(Path.GetFullPath(args[1]),"harmless-child.exe");File.Copy(Assembly.GetExecutingAssembly().Location,child,true);
  var asm=Assembly.LoadFile(Path.GetFullPath(args[0]));var type=asm.GetType("OfflineDynastySettings.PersistenceController+DetachedProcess",true);
  var start=type.GetMethod("Start",BindingFlags.Static|BindingFlags.NonPublic);var flags=type.GetField("BaseCreationFlags",BindingFlags.Static|BindingFlags.NonPublic);
  if(flags!=null&&Convert.ToUInt32(flags.GetRawConstantValue())!=0x08000040u)throw new Exception("Invalid production process flags");
  var attributes=new SecurityAttributes{Length=(uint)Marshal.SizeOf(typeof(SecurityAttributes)),Inherit=true};IntPtr parentEvent=CreateEventW(ref attributes,true,false,IntPtr.Zero);if(parentEvent==IntPtr.Zero)throw new Win32Exception();
  try{
   for(int iteration=0;iteration<3;iteration++){
    string descriptor=Path.Combine(Path.GetFullPath(args[1]),"spawn-"+iteration+".json"),marker=descriptor+".ready";
    File.WriteAllText(descriptor,json.Serialize(new Fixture{Marker=marker,ParentEvent=parentEvent.ToInt64()}));object process;
    try{process=start.Invoke(null,new object[]{child,descriptor,(Action<string>)(message=>Console.WriteLine(message))});}
    catch(TargetInvocationException error){var native=error.InnerException as Win32Exception;if(args.Length==3&&args[2]=="expect-87"&&native!=null&&native.NativeErrorCode==87){Console.WriteLine("PASS: previous production launcher reproduces Windows error 87 using harmless child; no game access");return;}throw error.InnerException;}
    using((IDisposable)process){
     int pid=(int)type.GetField("Id",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(process);
     if(pid<=0)throw new Exception("Invalid fixture PID");
     var exited=type.GetProperty("HasExited",BindingFlags.Instance|BindingFlags.NonPublic);var code=type.GetProperty("ExitCode",BindingFlags.Instance|BindingFlags.NonPublic);var watch=Stopwatch.StartNew();
     while(!(bool)exited.GetValue(process,null)&&watch.ElapsedMilliseconds<10000)System.Threading.Thread.Sleep(10);
     if(!(bool)exited.GetValue(process,null))throw new Exception("Fixture child timed out");if((int)code.GetValue(process,null)!=0)throw new Exception("Fixture child failed");
    }
    if(args.Length==3)throw new Exception("Old refusal was not reproduced");
    var result=json.Deserialize<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(marker));
    if(Convert.ToUInt32(result["priority"])!=0x40||Convert.ToInt64(result["console"])!=0||WaitForSingleObject(parentEvent,0)!=258)throw new Exception("Child priority/window/handle isolation failed");
   }
  }finally{CloseHandle(parentEvent);}
  Console.WriteLine("PASS: three production detached launches; hidden idle child, no inherited parent event; no game/settings/save access");
 }
}
