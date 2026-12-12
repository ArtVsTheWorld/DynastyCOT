using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using File=Ace.DynastyCOT.StorageFile;
using Directory=Ace.DynastyCOT.StorageDirectory;
using Path=Ace.DynastyCOT.StoragePath;

static class GameDllManagedChecks
{
 static int count;
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);count++;}
 static string Hash(string path){using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();}
 static object Call(MethodInfo method,params object[] args){try{return method.Invoke(null,args);}catch(TargetInvocationException error){throw error.InnerException;}}
 static MethodInfo Method(Type type,string name,params Type[] types){return type.GetMethod(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,null,types,null);}
 static void Main(string[] args)
 {
  foreach(string name in new[]{"BeyondTheField","GamedayAtmosphere","ExtraSettings","ExpandedPractice"}){
   var asm=Assembly.LoadFile(Path.Combine(args[0],name,"GameDllHost.exe"));
   Check(!asm.GetReferencedAssemblies().Any(x=>x.Name.StartsWith("FootballEditor")||x.Name.StartsWith("Frosty")),name+" no manager SDK dependencies");
   if(name=="ExpandedPractice")Check(asm.GetName().Version.ToString(3)=="0.8.46","New packaging version retains approved 0.8.45 practice payload");
   string root=Path.Combine(args[1],name,new string('l',85),new string('m',85));Directory.CreateDirectory(root);
   Type storage=asm.GetType("Ace.DynastyCOT.UserStorage",true),store=asm.GetType("Ace.DynastyCOT.UserStore",true);object instance=Activator.CreateInstance(store,new object[]{root});storage.GetField("current",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,instance);
   Type payload=asm.GetType("DynastyCOT.GameDll.PayloadRuntime",true);var resolve=Method(payload,"Resolve",typeof(string));var prepare=Method(payload,"Prepare",typeof(Func<bool>));
   Dictionary<string,string> entries;using(var stream=asm.GetManifestResourceStream("Standalone.payload.json"))using(var reader=new StreamReader(stream))entries=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(reader.ReadToEnd());
   string generation=(string)payload.GetField("Generation",BindingFlags.Static|BindingFlags.NonPublic).GetRawConstantValue();
   Check(generation.Length==64&&generation.All(Uri.IsHexDigit),name+" full payload-generation identity");
   // Reproduce an upgrade over a different private build with the SAME public
   // version. Old program files must survive and cannot block first use.
   var legacy=new Dictionary<string,string>();
   foreach(string key in entries.Keys.Where(x=>!x.EndsWith("beyond-the-field.json")&&!x.EndsWith("DynamicGamedayAtmosphere.ini"))){
    string current=(string)Call(resolve,key);Check(current.Contains("-"+generation+"\\"),name+" immutable payload uses generation path");
    string prior=current.Replace("-"+generation+"\\","\\");
    if(name=="GamedayAtmosphere"&&key.Contains("/Tools/"))prior=Path.Combine(root,name,"Tools",Path.GetFileName(current));
    Directory.CreateDirectory(Path.GetDirectoryName(prior));File.WriteAllText(prior,"previous private runtime; same version; preserve me");legacy[prior]=Hash(prior);
   }
   var preserved=new Dictionary<string,string>();
   foreach(var key in entries.Keys.Where(x=>x.EndsWith("beyond-the-field.json")||x.EndsWith("DynamicGamedayAtmosphere.ini"))){string path=(string)Call(resolve,key);Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,"Preserve existing settings byte-for-byte.");preserved.Add(path,Hash(path));}
   string data=Path.Combine(root,"user-data");Directory.CreateDirectory(data);foreach(string file in new[]{"accounts.json","published-posts.json","Notes.json","crowd-history.json","unrelated.txt"}){string path=Path.Combine(data,file);File.WriteAllText(path,file);preserved.Add(path,Hash(path));}
   Call(prepare,(Func<bool>)(()=>true));Check(preserved.All(x=>Hash(x.Key)==x.Value),name+" first-launch cache setup preserves all user bytes");
   Check(legacy.All(x=>Hash(x.Key)==x.Value),name+" same-version old runtime preserved while new generation starts");
   if(name=="BeyondTheField")Check((string)asm.GetType("DynastyEnhancer.LaunchAction",true).GetProperty("RuntimeFolder").GetValue(null,null)==Path.GetDirectoryName((string)Call(resolve,"COT-Runtime/DynastyEnhancer/BeyondTheFieldRecruitFog-v1.dll")),"BTF loader uses generation directory");
   if(name=="GamedayAtmosphere")Check((string)asm.GetType("DynamicGamedayAtmosphere.AttendanceAction",true).GetProperty("RuntimeFolder").GetValue(null,null)==Path.GetDirectoryName((string)Call(resolve,entries.Keys.Single(x=>x.EndsWith(".dll")))),"GDA loader uses generation directory");
   foreach(var item in entries){string path=(string)Call(resolve,item.Key);Check(File.Exists(path),name+" payload present");if(!preserved.ContainsKey(path))Check(Hash(path)==item.Value,name+" verified unchanged payload");}
   if(name=="BeyondTheField"){Call(Method(asm.GetType("DynastyEnhancer.LaunchAction",true),"Prepare"));Check(true,"Original BTF manifest accepts native-bootstrap cache");}
   if(name=="ExtraSettings"||name=="ExpandedPractice"){
    string ns=name=="ExtraSettings"?"OfflineDynastySettings":"SituationalPractice";string helper=(string)Call(Method(asm.GetType(ns+".RuntimeFiles",true),"Resolve",typeof(string)),root);Check(entries.Values.Contains(Hash(helper)),name+" original helper hash/lease accepted");
   }
   var immutable=entries.First(x=>x.Key.EndsWith(".exe")||x.Key.EndsWith(".dll"));string program=(string)Call(resolve,immutable.Key);File.WriteAllText(program,"corrupt cache fixture");string corrupt=Hash(program);
   try{Call(prepare,(Func<bool>)(()=>true));throw new Exception("Active-game replacement accepted");}catch(IOException){Check(Hash(program)==corrupt,name+" refuses corrupt program replacement while active");}
   Call(prepare,(Func<bool>)(()=>false));Check(Hash(program)==immutable.Value&&preserved.All(x=>Hash(x.Key)==x.Value)&&legacy.All(x=>Hash(x.Key)==x.Value),name+" isolated closed-game repair preserves data and old generations");
   using(var locked=Ace.DynastyCOT.StorageIO.OpenFile(program,FileMode.Open,FileAccess.Read,FileShare.None)){try{Call(prepare,(Func<bool>)(()=>true));throw new Exception("locked file accepted");}catch(IOException){count++;}}
   foreach(string bad in new[]{"../outside.dll","/root.dll","C:/escape.dll","a//b.dll"}){try{Call(resolve,bad);throw new Exception("Unsafe path accepted");}catch(IOException){count++;}}
   Type host=asm.GetType("DynastyCOT.GameDll.Host",true);var arguments=host.GetMethod("ValidArguments",BindingFlags.Static|BindingFlags.NonPublic);
   foreach(string[] bad in new[]{new string[0],new[]{"--game","-1","123",@"C:\Game\CollegeFB27.exe"},new[]{"--game","1","0",@"C:\Game\CollegeFB27.exe"},new[]{"--game","1","123","CollegeFB27.exe"},new[]{"--game","1","123",@"C:\Game\Another.exe"}}){object[] parameters={bad,null};Check(!(bool)Call(arguments,parameters),name+" invalid game context refused before process access");}
   object[] valid={new[]{"--game","123","987654321",@"C:\Game\CollegeFB27.exe"},null};Check((bool)Call(arguments,valid),name+" explicit PID/start/path contract parses without activating");
   Check((int)Call(host.GetMethod("Main",BindingFlags.Static|BindingFlags.NonPublic),new object[]{new string[0]})==2,name+" entry point rejects missing context without process access");
  }
  File.WriteAllText(Path.Combine(args[0],"managed-checks.json"),new JavaScriptSerializer().Serialize(new{passed=count,failed=0,liveGameAccess=false,nativeActivation=false}));Console.WriteLine("Managed game-DLL checks passed: "+count+"; live game access/activation: none");
 }
}
