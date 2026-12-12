using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Ace.DynastyCOT;
using File=Ace.DynastyCOT.StorageFile;
using Directory=Ace.DynastyCOT.StorageDirectory;
using Path=Ace.DynastyCOT.StoragePath;

namespace DynastyCOT.Fmm
{
    internal static class PayloadRuntime
    {
        private static readonly object gate=new object();
        internal static string Hash(Stream stream){using(var sha=SHA256.Create())return Convert.ToHexString(sha.ComputeHash(stream)).ToLowerInvariant();}
        internal static bool Mutable(string key)
        {return key=="COT-Runtime/DynastyEnhancer/beyond-the-field.json"||key=="Plugins/GamedayAtmosphere/DynamicGamedayAtmosphere.ini";}
        internal static string Resolve(string key)
        {
            if(String.IsNullOrWhiteSpace(key)||System.IO.Path.IsPathRooted(key)||key.Contains(':')||key.Split('/','\\').Any(x=>x==".."||x.Length==0))throw new IOException("Unsafe payload path.");
            if(String.Equals(Identity.Module,"GamedayAtmosphere",StringComparison.Ordinal)){
                const string prefix="Plugins/GamedayAtmosphere/";if(!key.StartsWith(prefix,StringComparison.Ordinal))throw new IOException("Unknown Gameday payload destination.");string leaf=key.Substring(prefix.Length);
                string relative=leaf=="DynamicGamedayAtmosphere.ini"||leaf.StartsWith("Tools/",StringComparison.Ordinal)?leaf:"Runtime-"+Identity.Version+"/"+leaf;
                return UserStorage.Current.Resolve("GamedayAtmosphere/"+relative);
            }
            return UserStorage.Current.Payload(Identity.Module,key,Identity.Version);
        }
        private static Dictionary<string,string> Manifest()
        {
            using(var input=typeof(PayloadRuntime).Assembly.GetManifestResourceStream("Standalone.payload.json")){
                if(input==null||input.Length>1024*1024)throw new IOException("Missing or oversized payload manifest.");
                var result=JsonSerializer.Deserialize<Dictionary<string,string>>(input);if(result==null||result.Count==0||result.Count>2048)throw new IOException("Invalid payload manifest.");
                foreach(var item in result){Resolve(item.Key);if(item.Value==null||item.Value.Length!=64||!item.Value.All(Uri.IsHexDigit))throw new IOException("Invalid payload fingerprint.");}return result;
            }
        }
        internal static void Prepare(){Prepare(()=>{
            // This enumeration only prevents replacing program files in use.
            // Module activation always uses the FMM-reported PID exclusively.
            var games=System.Diagnostics.Process.GetProcessesByName("CollegeFB27");bool running=games.Length!=0;foreach(var p in games)p.Dispose();return running;
        });}
        internal static void Prepare(Func<bool> anyGameRunning)
        {
            lock(gate)UserStorage.Current.WithModule(Identity.Module,()=>{
                var manifest=Manifest();using(var input=typeof(PayloadRuntime).Assembly.GetManifestResourceStream("Standalone.payload.zip"))using(var archive=new ZipArchive(input,ZipArchiveMode.Read)){
                    if(archive.Entries.Count!=manifest.Count||archive.Entries.Select(x=>x.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=manifest.Count)throw new IOException("Duplicate or unexpected payload entries.");
                    var changes=new List<ZipArchiveEntry>();
                    // Verify the whole package before changing any cache file.
                    foreach(var entry in archive.Entries){if(!manifest.TryGetValue(entry.FullName,out var expected)||entry.Length>256*1024*1024)throw new IOException("Unmanifested/oversized payload entry.");using(var source=entry.Open())if(Hash(source)!=expected)throw new IOException("Embedded runtime integrity failure: "+entry.FullName);
                        string path=Resolve(entry.FullName);if(Mutable(entry.FullName)&&File.Exists(path))continue;
                        if(File.Exists(path)){using(var current=File.OpenRead(path))if(Hash(current)==expected)continue;}changes.Add(entry);
                    }
                    if(changes.Count!=0&&anyGameRunning())throw new IOException("Close the game once so FMM can prepare this plugin's matching runtime files. Settings and history stay in place; no legacy data is imported.");
                    foreach(var entry in changes){string path=Resolve(entry.FullName);if(Mutable(entry.FullName)&&File.Exists(path))continue;Directory.CreateDirectory(Path.GetDirectoryName(path));string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                        try{using(var source=entry.Open())using(var file=File.Create(temp))source.CopyTo(file);using(var saved=File.OpenRead(temp))if(Hash(saved)!=manifest[entry.FullName])throw new IOException("Extracted runtime fingerprint differs.");
                            if(Mutable(entry.FullName)&&File.Exists(path))continue;
                            if(File.Exists(path)){string folder=UserStorage.Current.Resolve(UserStore.Module(Identity.Module)+"/Package/RuntimeBackups");Directory.CreateDirectory(folder);File.Replace(temp,path,Path.Combine(folder,Guid.NewGuid().ToString("N")+"-"+Path.GetFileName(path)+".bak"),true);}else File.Move(temp,path);
                        }finally{if(File.Exists(temp))File.Delete(temp);}
                    }
                }
            });
            Note("Matching FMM runtime cache verified. User data migration is disabled. Native activation waits for this plugin's FMM Started event.");
        }
        internal static void Note(string message)
        {
            try{string folder=UserStorage.Current.Resolve(UserStore.Module(Identity.Module)+"/Package/Logs");Directory.CreateDirectory(folder);string path=Path.Combine(folder,"fmm-package.log");if(message.Length>32768)message=message.Substring(0,32768);File.AppendAllText(path,DateTimeOffset.Now.ToString("O")+" | "+message+Environment.NewLine);}catch{}
            System.Diagnostics.Trace.WriteLine("["+Identity.Title+"] "+message);
        }
    }
}
