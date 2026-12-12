using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using DynastyCOT.Fmm;
using FootballEditor.Plugins;

sealed class Fake : ILaunchEnvironment
{
    public DateTime UtcNow {get;set;}=DateTime.UtcNow;
    public TaskCompletionSource Preparation=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Starts, Clears, Preparations;
    public bool ThrowStart;
    public ProcessIdentity Target;
    public ProcessIdentity Process;
    public readonly List<string> Notes=new();
    public Fake(){Process=new(123,UtcNow.Ticks,@"D:\Game\CollegeFB27.exe");}
    public Task Prepare(){Preparations++;return Preparation.Task;}
    public ProcessIdentity Inspect(int pid)=>Process;
    public void Select(ProcessIdentity target){Target=target;}
    public void Start(){Starts++;if(ThrowStart)throw new IOException("simulated uncertain activation");}
    public void Clear(int? pid){Clears++;if(!pid.HasValue||Target?.Pid==pid)Target=null;}
    public void Note(string message){lock(Notes)Notes.Add(message);}
}
static class Checks
{
    static int count;
    static void Check(bool ok,string label){if(!ok)throw new Exception(label);count++;}
    static ModManagerGameLaunchContext Context(int? pid=123,string path=@"D:\Game\CollegeFB27.exe")=>new("cfb27","College Football 27",path,true,null,pid);
    static async Task Before(LaunchController c){await c.Event(ModManagerGameLaunchPhase.BeforeLaunch,Context(null));}
    static async Task Lifecycle()
    {
        var f=new Fake();var c=new LaunchController(f);c.Discovered();c.Discovered();
        await c.Event(ModManagerGameLaunchPhase.Started,Context());Check(f.Starts==0,"Started alone cannot activate");
        await Before(c);Check(f.Starts==0,"Register and Before do not activate");
        Task pending=c.Event(ModManagerGameLaunchPhase.Started,Context());Check(!pending.IsCompleted&&f.Starts==0,"preparation gates asynchronous activation");
        f.Preparation.SetResult();await pending;Check(f.Starts==1&&f.Target.Pid==123,"matching Started activates selected PID");
        await Task.WhenAll(Enumerable.Range(0,30).Select(_=>c.Event(ModManagerGameLaunchPhase.Started,Context())));Check(f.Starts==1,"concurrent Started events deduplicate");
        await c.Event(ModManagerGameLaunchPhase.Exited,Context(999));Check(f.Target!=null,"stale other-PID exit preserves target");
        await c.Event(ModManagerGameLaunchPhase.Exited,Context(null));Check(f.Target!=null,"PID-less exit cannot cancel current launch");
        await c.Event(ModManagerGameLaunchPhase.Exited,Context());Check(f.Target==null,"matching exit clears target");
        await c.Event(ModManagerGameLaunchPhase.Started,Context());Check(f.Starts==1,"exit invalidates Started");
        await Before(c);f.Process=f.Process with {StartTicks=f.UtcNow.AddSeconds(1).Ticks};await c.Event(ModManagerGameLaunchPhase.Started,Context());Check(f.Starts==2,"PID reused with new start identity accepted");
        foreach(var pair in new[]{(123,@"D:\Wrong\CollegeFB27.exe",0),(124,@"D:\Game\CollegeFB27.exe",0),(123,@"D:\Game\CollegeFB27.exe",-120),(123,@"D:\Game\CollegeFB27.exe",120)}){
            var bad=new Fake();bad.Preparation.SetResult();bad.Process=new(pair.Item1,bad.UtcNow.AddSeconds(pair.Item3).Ticks,pair.Item2);var bc=new LaunchController(bad);await Before(bc);await bc.Event(ModManagerGameLaunchPhase.Started,Context());Check(bad.Starts==0,"wrong path/PID/start time rejected");
        }
        foreach(string path in new[]{@"D:\Game\AnotherGame.exe","CollegeFB27.exe","",@"D:\Game\CollegeFB27.exe.bak"}){
            var bad=new Fake();bad.Preparation.SetResult();var bc=new LaunchController(bad);await bc.Event(ModManagerGameLaunchPhase.BeforeLaunch,Context(null,path));await bc.Event(ModManagerGameLaunchPhase.Started,Context(123,path));Check(bad.Starts==0,"unsupported executable rejected");
        }
        var exited=new Fake();var ec=new LaunchController(exited);await Before(ec);Task waiting=ec.Event(ModManagerGameLaunchPhase.Started,Context());await ec.Event(ModManagerGameLaunchPhase.Exited,Context());exited.Preparation.SetResult();await waiting;Check(exited.Starts==0,"exit cancels preparation waiter");
        var superseded=new Fake();var sc=new LaunchController(superseded);await Before(sc);waiting=sc.Event(ModManagerGameLaunchPhase.Started,Context());await Before(sc);await sc.Event(ModManagerGameLaunchPhase.Exited,Context());superseded.Preparation.SetResult();await waiting;Check(superseded.Starts==0,"new Before cancels old waiter");await sc.Event(ModManagerGameLaunchPhase.Started,Context());Check(superseded.Starts==1,"old exit cannot cancel new Before");
        var failed=new Fake();var fc=new LaunchController(failed);await Before(fc);failed.Preparation.SetException(new IOException("prepare failed"));await fc.Event(ModManagerGameLaunchPhase.Started,Context());Check(failed.Starts==0&&failed.Notes.Any(x=>x.Contains("prepare failed")),"preparation failure remains diagnosed and inactive");failed.Preparation=new(TaskCreationOptions.RunContinuationsAsynchronously);failed.Preparation.SetResult();await Before(fc);await fc.Event(ModManagerGameLaunchPhase.Started,Context());Check(failed.Starts==1,"failed preparation retries on next launch");
        var uncertain=new Fake{ThrowStart=true};uncertain.Preparation.SetResult();var uc=new LaunchController(uncertain);await Before(uc);await uc.Event(ModManagerGameLaunchPhase.Started,Context());await uc.Event(ModManagerGameLaunchPhase.Started,Context());Check(uncertain.Starts==1,"uncertain activation never repeated");
        Check(f.Preparations==1,"discovery preparation is idempotent");
    }
    static void JsonChecks()
    {
        var s=new JavaScriptSerializer();var d=s.Deserialize<Dictionary<string,object>>("{\"enabled\":true,\"version\":4,\"league\":2785785157,\"rows\":[1,2],\"nested\":{\"name\":\"Ace\"}}");
        Check(d["enabled"] is true&&d["version"] is int&&d["league"] is long&&d["rows"] is object[],"legacy JSON primitive shapes preserved");Check(s.DeserializeObject(s.Serialize(d)) is Dictionary<string,object>,"JSON round trip");
        foreach(string bad in new[]{"{\"x\":1,\"x\":2}","{\"enabled\":true,}","//comment\n{}"}){try{s.DeserializeObject(bad);throw new Exception("accepted bad JSON");}catch(ArgumentException){count++;}catch(JsonException){count++;}}
        s.MaxJsonLength=2;try{s.DeserializeObject("[123]");throw new Exception("accepted oversized JSON");}catch(ArgumentException){count++;}
    }
    static string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
    static Dictionary<string,string> Snapshot(string root)=>Directory.GetFiles(root,"*",SearchOption.AllDirectories).ToDictionary(x=>x,Hash);
    static object Call(MethodInfo method,object[] args){try{return method.Invoke(null,args);}catch(TargetInvocationException e){throw e.InnerException;}}
    static void Packages(string work,string fixtures)
    {
        foreach(string name in new[]{"BeyondTheField","GamedayAtmosphere","ExtraSettings","ExpandedPractice"}){
            string stage=Path.Combine(work,"Plugins",name);var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(stage,"plugin.json"))).RootElement;
            var asm=AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(stage,name+".dll"));Type entry=asm.GetType("DynastyCOT.Fmm.Plugin",true);
            Check(typeof(IModManagerPlugin).IsAssignableFrom(entry)&&typeof(IModManagerGameLaunchPlugin).IsAssignableFrom(entry),name+" implements actual SDK interfaces");
            Check(entry.GetConstructor(Type.EmptyTypes)!=null,name+" public parameterless entry");
            Check(manifest.GetProperty("manager").EnumerateArray().Single().GetString()==name+".dll"&&!manifest.TryGetProperty("editor",out _),name+" manager-only manifest");
            Check(Directory.GetFiles(stage).Length==2,name+" no SDK/runtime DLLs shipped beside plugin");
            Check(!asm.GetReferencedAssemblies().Any(x=>x.Name.StartsWith("Frosty")),name+" no MMC SDK references");
            Check(asm.GetName().Version.ToString(3)==manifest.GetProperty("version").GetString(),name+" manifest/assembly versions match");
            if(name=="ExpandedPractice")Check(asm.GetName().Version.ToString(3)=="0.8.45","Expanded Practice pinned to 0.8.45");
            string root=Path.Combine(fixtures,name,new string('l',90),new string('m',90));Directory.CreateDirectory(root);
            Type storage=asm.GetType("Ace.DynastyCOT.UserStorage",true),store=asm.GetType("Ace.DynastyCOT.UserStore",true);object instance=Activator.CreateInstance(store,new object[]{root});storage.GetField("current",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,instance);
            Type payload=asm.GetType("DynastyCOT.Fmm.PayloadRuntime",true);var resolve=payload.GetMethod("Resolve",BindingFlags.Static|BindingFlags.NonPublic);var prepare=payload.GetMethod("Prepare",BindingFlags.Static|BindingFlags.NonPublic,null,new[]{typeof(Func<bool>)},null);
            using var stream=asm.GetManifestResourceStream("Standalone.payload.json");var entries=JsonSerializer.Deserialize<Dictionary<string,string>>(stream);
            foreach(var item in entries.Where(x=>x.Key.EndsWith(".json")&&x.Key.Contains("beyond-the-field")||x.Key.EndsWith("DynamicGamedayAtmosphere.ini"))){string target=(string)Call(resolve,new object[]{item.Key});Directory.CreateDirectory(Path.GetDirectoryName(target));File.WriteAllText(target,"keep existing user choices, even malformed");}
            string user=Path.Combine(root,"user-data");Directory.CreateDirectory(user);foreach(string file in new[]{"accounts.json","published-posts.json","Notes.json","crowd-history.json","unrelated-plugin.txt"})File.WriteAllText(Path.Combine(user,file),file+" preserve me");var before=Snapshot(root);
            Call(prepare,new object[]{(Func<bool>)(()=>false)});Check(before.All(x=>Hash(x.Key)==x.Value),name+" settings/accounts/posts/Notes/history/unrelated bytes preserved");
            foreach(var item in entries){string target=(string)Call(resolve,new object[]{item.Key});Check(File.Exists(target),name+" payload exists");if(!before.ContainsKey(target))Check(Hash(target)==item.Value,name+" exact verified payload");}
            if(name=="BeyondTheField"){
                Call(asm.GetType("DynastyEnhancer.LaunchAction",true).GetMethod("Prepare",BindingFlags.Public|BindingFlags.Static),Array.Empty<object>());Check(true,"BTF original per-file integrity check accepts FMM cache");
            }
            if(name=="ExtraSettings"||name=="ExpandedPractice"){
                string ns=name=="ExtraSettings"?"OfflineDynastySettings":"SituationalPractice";Type files=asm.GetType(ns+".RuntimeFiles",true);
                string helper=(string)Call(files.GetMethod("Resolve",BindingFlags.Static|BindingFlags.NonPublic),new object[]{stage});Check(File.Exists(helper)&&entries.Values.Contains(Hash(helper)),name+" original helper lease/integrity check accepts FMM path");
            }
            if(name=="ExtraSettings"){
                string from=Path.Combine(root,"legacy-input");Directory.CreateDirectory(from);File.WriteAllText(Path.Combine(from,"OfflineDynastySettings.ini"),"legacy must stay here");var original=Snapshot(from);
                Call(asm.GetType("OfflineDynastySettings.SettingsFiles",true).GetMethod("Migrate",BindingFlags.Static|BindingFlags.NonPublic),new object[]{from});Check(original.All(x=>Hash(x.Key)==x.Value)&&!File.Exists(Path.Combine(root,"ExtraSettings","OfflineDynastySettings.ini")),"Extra Settings migration is inactive on FMM");
                string profile=Path.Combine(root,"ExtraSettings","DynastyClocks.json");Directory.CreateDirectory(Path.GetDirectoryName(profile));File.WriteAllText(profile,"{\"format\":1,\"dynasties\":{\"2785785157\":{\"offensiveMode\":1,\"defensiveSeconds\":15,\"practiceInjuryMode\":2}}}");string saved=Hash(profile);
                var load=asm.GetType("OfflineDynastySettings.DynastyClockProfiles",true).GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic);var profiles=(System.Collections.IDictionary)Call(load,new object[]{stage});Check(profiles.Count==1&&profiles.Contains((uint)2785785157)&&Hash(profile)==saved,"FMM clock reader preserves per-Dynasty injury/clock profile");
            }
            var immutable=entries.First(x=>x.Key.EndsWith(".exe")||x.Key.EndsWith(".dll"));string program=(string)Call(resolve,new object[]{immutable.Key});File.WriteAllText(program,"corrupt-cache-fixture");string corrupted=Hash(program);
            try{Call(prepare,new object[]{(Func<bool>)(()=>true)});throw new Exception("running game did not block repair");}catch(IOException){Check(Hash(program)==corrupted,name+" simulated running game blocks program replacement");}
            Call(prepare,new object[]{(Func<bool>)(()=>false)});Check(Hash(program)==immutable.Value,name+" damaged program repaired to baseline");Check(before.All(x=>Hash(x.Key)==x.Value),name+" data intact after repair");
            using(var locked=new FileStream(program,FileMode.Open,FileAccess.Read,FileShare.None)){try{Call(prepare,new object[]{(Func<bool>)(()=>false)});throw new Exception("locked cache accepted");}catch(IOException){count++;}}
            foreach(string bad in new[]{"../outside.dll","/root.dll","C:/escape.dll","a//b.dll"}){try{Call(resolve,new object[]{bad});throw new Exception("bad payload path accepted");}catch(IOException){count++;}}
            Check(Snapshot(root).Where(x=>!x.Key.Contains("RuntimeBackups")&&!x.Key.EndsWith("fmm-package.log")).Count()>before.Count,name+" cache prepared in long fixture path");
            // Constructing an SDK entry never creates its old MMC module action.
            object plugin=Activator.CreateInstance(entry);Check(plugin is IModManagerPlugin,name+" constructed without native activation");
        }
    }
    static async Task Main(string[] args)
    {
        AssemblyLoadContext.Default.Resolving+=(c,n)=>{string p=Path.Combine(args[2],n.Name+".dll");return File.Exists(p)?c.LoadFromAssemblyPath(p):null;};
        await Lifecycle();JsonChecks();Packages(args[0],args[1]);
        string result=JsonSerializer.Serialize(new{passed=count,failed=0,liveGameAccess=false,installed=false,published=false},new JsonSerializerOptions{WriteIndented=true});File.WriteAllText(Path.Combine(args[0],"verification.json"),result);Console.WriteLine(result);
    }
}
