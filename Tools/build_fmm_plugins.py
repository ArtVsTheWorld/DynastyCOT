"""Build private FMM hosts from the supplied 0.1.726 SDK; never install/run them.

Native payloads remain byte-identical to the verified working module packages.
Expanded Practice is pinned to the source-built 0.8.45 cleanup candidate, not
the installed 0.8.44. The four manager adapters are rebuilt from current source.
"""
from pathlib import Path
import argparse,datetime,hashlib,json,os,re,shutil,subprocess,zipfile
from xml.sax.saxutils import escape

R=Path(__file__).resolve().parents[1]
W=R/'Build/FmmMigration'
MODULES={
 'BeyondTheField':('DynastyEnhancer','Beyond the Field','1.0.46','DynastyEnhancer.LaunchAction'),
 'GamedayAtmosphere':('GamedayAtmosphere','Gameday Atmosphere','2.1.41','DynamicGamedayAtmosphere.AttendanceAction'),
 'ExtraSettings':('ExtraDynastySettings','Extra Settings','0.2.22','OfflineDynastySettings.CombinedSettingsAction'),
 'ExpandedPractice':('DrivePractice','Expanded Practice','0.8.45','SituationalPractice.PracticeAction'),
}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def h(b):return hashlib.sha256(b).hexdigest()
def env():
 e=os.environ.copy();e.update(DOTNET_GENERATE_ASPNET_CERTIFICATE='false',DOTNET_CLI_TELEMETRY_OPTOUT='1',DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1',DOTNET_CLI_HOME=str(W/'Toolchain/CliHome'));return e
def port(text):
 text=text.lstrip('\ufeff').removeprefix('ï»¿')
 text=re.sub(r'^\[assembly:.*\]\s*\n','',text,flags=re.M)
 text=text.replace('using Frosty.Core.Attributes;','').replace('using Frosty.Core;','using DynastyCOT.Fmm;').replace('using FrostySdk.Interfaces;','using DynastyCOT.Fmm;').replace('using System.Web.Script.Serialization;','using DynastyCOT.Fmm;')
 first=text.find('using DynastyCOT.Fmm;')
 if first>=0:text=text[:first+len('using DynastyCOT.Fmm;')]+text[first+len('using DynastyCOT.Fmm;'):].replace('using DynastyCOT.Fmm;','')
 text=re.sub(r'\bExecutionAction\b','ModuleAction',text)
 text=text.replace('Process.GetProcessesByName("CollegeFB27")','DynastyCOT.Fmm.HostTarget.Processes()')
 # Registration must not activate inherited MMC watcher constructors. They
 # already check the MMC process name; leave that condition permanently false.
 text=text.replace('"MMCModManager"','"__COT_MMC_CONSTRUCTOR_DISABLED_FOR_FMM__"')
 for before,after in [('MMC discovered','FMM accepted'),('discovered by MMC','accepted from FMM'),('MMC PID','FMM PID'),('MMC permissions','FMM permissions'),('directly by the MMC plugin','directly by the FMM plugin'),('restart MMC','restart FMM'),('MMC readiness message','FMM readiness message')]:text=text.replace(before,after)
 text=text.replace('internal static void Migrate(string pluginFolder){Ace.DynastyCOT.UserStorage.Migrate("ExtraSettings",pluginFolder);}','internal static void Migrate(string pluginFolder){/* FMM uses shared AppData; no legacy import. */}')
 text=text.replace('Restore the matching standalone plugin DLL from its release ZIP in the actual MMC Plugins folder and prepare the runtime before launching the game.','Restore the matching FMM plugin folder including plugin.json, then restart FMM with the game closed to prepare its runtime before launching.')
 return text
def main():
 parser=argparse.ArgumentParser(description=__doc__)
 parser.add_argument('--baseline-root',type=Path,default=W/'Baseline',help='Reviewed source-built payload baseline; no installation')
 args=parser.parse_args()
 stamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f');work=W/stamp;work.mkdir(parents=True)
 dotnet=Path(json.loads((W/'Toolchain/sdk.json').read_text())['dotnet']);sdk=W/'PluginSdk-0.1.726';results=[]
 for name,(module,title,version,action) in MODULES.items():
  dst=work/name;gen=dst/'Generated';gen.mkdir(parents=True);stage=work/'Plugins'/name;stage.mkdir(parents=True);baseline=args.baseline_root.resolve()/name;source_hashes={};transforms={}
  def emit(leaf,text):p=gen/leaf;p.write_text(text,encoding='utf8');return p
  def source(path,transform=None):
   path=R/path;text=path.read_text(encoding='utf-8-sig');source_hashes[path.relative_to(R).as_posix()]=sha(path);original=text;text=port(text);text=transform(text) if transform else text;p=emit(path.name,text);transforms[path.relative_to(R).as_posix()]=dict(generatedSha256=sha(p),changed=original!=text);return p
  payload={};resources=[]
  if (baseline/'Standalone.payload.zip').exists():
   manifest=json.loads((baseline/'Standalone.payload.json').read_text())
   with zipfile.ZipFile(baseline/'Standalone.payload.zip') as z:
    assert len(z.namelist())==len(manifest)
    for key,value in manifest.items():data=z.read(key);assert h(data)==value;payload[key]=data
  if name=='BeyondTheField':
   def btf(s):
    s=s.replace('dynasty-enhancer.json','beyond-the-field.json').replace('DynastyEnhancer.payload-sha256.txt','BeyondTheField.payload-sha256.txt')
    block='var issue=ConfigurationIssue();if(issue.Length!=0){if(issue!=previousIssue)Note(issue);previousIssue=issue;Thread.Sleep(1000);continue;}previousIssue=null;'
    assert s.count(block)==1;s=s.replace(block,'// Recruiting and GPI do not depend on Social Media configuration.')
    marker='       attempts[key]=count+1;retryAt[key]=DateTime.UtcNow.AddSeconds(10);';assert s.count(marker)==1;s=s.replace(marker,'       if(nativeFile==NativeFile){var issue=ConfigurationIssue();if(issue.Length!=0){retryAt[key]=DateTime.UtcNow.AddSeconds(10);if(issue!=previousIssue)Note(issue);previousIssue=issue;continue;}previousIssue=null;}\n'+marker)
    return s
   sources=[source(Path('Modules/DynastyEnhancer/Source/MmcRecruitingPlugin.cs'),btf),source(Path('Modules/GamedayAtmosphere/Source/ManagedRuntimeLoader.cs')),source(Path('Modules/GamedayAtmosphere/Source/LaunchDiagnostics.cs'))]
   resources.append((baseline/'BeyondTheField.payload-sha256.txt','BeyondTheField.payload-sha256.txt'))
  elif name=='GamedayAtmosphere':
   src=R/'Modules/GamedayAtmosphere/Source';native=next(baseline.glob('Attendance.GamedayAtmosphereNative-*.dll'));native_name=native.name.removeprefix('Attendance.')
   for file in baseline.glob('Attendance.*'):
    leaf=file.name.removeprefix('Attendance.');resources.append((file,file.name));key='Plugins/GamedayAtmosphere/'+('Tools/' if leaf=='DgaDiagnostics.exe' else '')+leaf;data=file.read_bytes()
    if leaf=='DynamicGamedayAtmosphere.ini':data=b'\xff\xfe'+data.decode('utf-8-sig').encode('utf-16-le')
    payload[key]=data
   def plugin(s):
    a=s.index('                    if(Ace.DynastyCOT.UserStorage.Current.NeedsMigration(');z=s.index('                    Directory.CreateDirectory(RuntimeFolder);',a);return s[:a]+'                    // FMM never automatically migrates legacy data.\n'+s[z:]
   def storage(s):
    a=s.index('            for(var dir=new DirectoryInfo');z=s.index('        public static string RuntimeFolder(',a)
    s=s[:a]+'''            return Path.GetDirectoryName(Path.GetFullPath(assemblyFile));
        }
        public static string RuntimeRoot(string plugins){return Ace.DynastyCOT.UserStorage.Folder("GamedayAtmosphere");}
'''+s[z:]
    s=s.replace('Ace.DynastyCOT.UserStorage.Migrate("GamedayAtmosphere",plugins);','// Existing shared AppData only; no legacy import.')
    # Only the AppData INI is consulted by the preserving initialization path.
    a=s.index('        static string ExistingSettings(');z=s.index('        // Exact DGA helper names/',a)
    s=s[:a]+'''        static string ExistingSettings(string plugins){string current=SettingsFile(plugins);return File.Exists(current)?current:null;}
'''+s[z:];return s
   sources=[source(Path('Modules/GamedayAtmosphere/Source')/f,plugin if f=='MmcPlugin.cs' else storage if f=='PluginStorage.cs' else None) for f in ['MmcPlugin.cs','PluginStorage.cs','PluginSettings.cs','LaunchDiagnostics.cs','ManagedRuntimeLoader.cs']]
   sources.append(emit('BuildInfo.cs','namespace DynamicGamedayAtmosphere {internal static class BuildInfo {internal const string Version="'+version+'",AssemblyVersion="'+version+'.0",NativeFile="'+native_name+'",NativeSha256="'+sha(native)+'";}}'))
  elif name=='ExtraSettings':
   src=R/'Modules/ExtraDynastySettings/Plugin';build=(src/'build.ps1').read_text(encoding='utf-8-sig');block=build.split('$sources = @(',1)[1].split('\n)',1)[0]
   paths=[(src if owner=='here' else src.parent)/rel.replace('\\','/') for owner,rel in re.findall(r"\(Join-Path \$(here|workspace) '([^']+)'\)",block) if rel!='AssemblyInfo.cs']
   def diagnostic(s):return re.sub(r'internal const string Version = "[^"]+";', 'internal const string Version = "'+version+'";',s)
   sources=[source(p.relative_to(R),diagnostic if p.name=='DiagnosticLog.cs' else None) for p in paths]
  else:
   latest=json.loads((R/'Build/PassSkeletonCandidate/latest.json').read_text());assert latest['version']=='0.8.45';assert sha(Path(latest['dll']))==latest['dllSha256'];assert Path((baseline/'baseline-path.txt').read_text()).resolve()==Path(latest['dll']).resolve()
   for rel,digest in latest['sourceHashes'].items():assert sha(R/rel)==digest,rel
   sources=[source(Path('Modules/DrivePractice/Plugin')/f) for f in ['PracticeAction.cs','RuntimeFiles.cs','Diagnostics.cs']]
  if name in ['ExtraSettings','ExpandedPractice']:
   helper=next(v for key,v in payload.items() if key.endswith('.exe'));namespace='OfflineDynastySettings' if name=='ExtraSettings' else 'SituationalPractice';sources.append(emit('ExpectedRuntime.cs','namespace '+namespace+' {internal static class ExpectedRuntime {internal const string Hash="'+h(helper)+'";}}'))
  # Do not inherit MMC package discovery, process scans, or automatic migration.
  for p in sources:
   s=p.read_text(encoding='utf8');assert 'using Frosty' not in s,p;assert 'Process.GetProcessesByName("CollegeFB27")' not in s,p;assert 'UserStorage.Migrate(' not in s,p
  common=list((R/'Packaging/Fmm').glob('*.cs'))+[R/'Core/UserStorage.cs'];source_hashes.update({p.relative_to(R).as_posix():sha(p) for p in common});sources+=common
  sources.append(emit('Identity.cs','namespace DynastyCOT.Fmm {internal static class Identity {internal const string Module="'+module+'",Title="'+title+'",Version="'+version+'";}internal static class ModuleFactory {internal static ModuleAction Create(){return new '+action+'();}}}'))
  archive=dst/'payload.zip'
  with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
   for key,data in sorted(payload.items()):z.writestr(key,data)
  manifest=dst/'payload.json';manifest.write_text(json.dumps({key:h(data) for key,data in sorted(payload.items())},indent=2)+'\n');resources +=[(archive,'Standalone.payload.zip'),(manifest,'Standalone.payload.json')]
  compile=''.join('<Compile Include="'+escape(str(p))+'" />' for p in sources);embedded=''.join('<EmbeddedResource Include="'+escape(str(p))+'" LogicalName="'+escape(logical)+'" />' for p,logical in resources)
  if name=='ExpandedPractice':compile+='<FrameworkReference Include="Microsoft.WindowsDesktop.App" />'
  project=dst/(name+'.csproj');project.write_text('''<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0-windows</TargetFramework><PlatformTarget>x64</PlatformTarget><OutputType>Library</OutputType><AssemblyName>'''+name+'''</AssemblyName><Version>'''+version+'''</Version><AssemblyVersion>'''+version+'''.0</AssemblyVersion><FileVersion>'''+version+'''.0</FileVersion><Nullable>disable</Nullable><ImplicitUsings>disable</ImplicitUsings><EnableDefaultCompileItems>false</EnableDefaultCompileItems><EnableDefaultEmbeddedResourceItems>false</EnableDefaultEmbeddedResourceItems><DefineConstants>COMBINED_DYNASTY_SETTINGS;COT_BRANDED_RUNTIME;DIRECT_RUNTIME_LOADING</DefineConstants><InstallPlugin>false</InstallPlugin><PluginId>COT.'''+name+'''</PluginId><NoWarn>SYSLIB0050;SYSLIB0051;SYSLIB0003</NoWarn></PropertyGroup><Import Project="'''+escape(str(sdk/'FootballEditor.PluginSdk.targets'))+'''"/><ItemGroup><PackageReference Remove="@(PackageReference)"/>'''+compile+embedded+'''<AssemblyMetadata Include="FootballEditorVersion" Value="0.1.726"/><AssemblyMetadata Include="COT.Host" Value="FMM-private"/></ItemGroup></Project>''')
  log=dst/'build.log';result=subprocess.run([str(dotnet),'build',str(project),'-c','Release','-o',str(stage),'-v:q','-p:InstallPlugin=false'],env=env(),capture_output=True,text=True,encoding='utf8',errors='replace');log.write_text(result.stdout+result.stderr,encoding='utf8')
  if result.returncode:print((result.stdout+result.stderr)[-14000:]);raise RuntimeError('FMM build failed: '+name+'; '+str(log))
  plugin=dict(id='COT.'+name,name=title,version=version,description='Private FMM migration. Existing offline native checks and shared COT AppData retained.',author='Ace',manager=[name+'.dll']);(stage/'plugin.json').write_text(json.dumps(plugin,indent=2)+'\n')
  # Only our DLL + manifest are installed; no SDK/framework assemblies ship.
  for p in stage.iterdir():
   if p.name not in [name+'.dll','plugin.json']:p.unlink()
  flat=work/'DLLs';flat.mkdir(exist_ok=True);shutil.copyfile(stage/(name+'.dll'),flat/(name+'.dll'))
  baseline_dll=Path((baseline/'baseline-path.txt').read_text());source_hashes['Tools/build_fmm_plugins.py']=sha(Path(__file__))
  record=dict(module=name,version=version,dll=str(stage/(name+'.dll')),sha256=sha(stage/(name+'.dll')),payload={key:h(v) for key,v in sorted(payload.items())},baselineDll=str(baseline_dll),baselineDllSha256=sha(baseline_dll),sourceHashes=source_hashes,transforms=transforms,project=str(project),installed=False,published=False,liveAcceptance=False);(dst/'integrity.json').write_text(json.dumps(record,indent=2)+'\n');results.append(record);print('BUILT',name,version,flush=True)
 (work/'integrity.json').write_text(json.dumps(dict(sdkVersion='0.1.726',sdkArchiveSha256=sha(Path('C:/Apps/CFB 27/FBAE/FootballAssetEditor-PluginSdk-0.1.726.zip')),modules=results,installed=False,published=False),indent=2)+'\n')
 shutil.copyfile(R/'docs/fmm-migration-private.md',work/'PRIVATE-TEST.md')
 (work/'README.txt').write_text('PRIVATE FMM MIGRATION - SDK 0.1.726\n\nPlugins: four ready-to-copy FMM folders, each with its required plugin.json.\nDLLs: the same four DLLs together for convenience; DLLs alone do not provide FMM discovery.\nExpanded Practice is 0.8.45, not installed 0.8.44; unfinished 7-on-7 stays retired.\nManaged FMM hosts rebuilt from source; verified native/helpers preserved byte-for-byte.\nSee PRIVATE-TEST.md, integrity.json and verification.json for provenance and limitations.\nLive FMM discovery, feature activation and new title-update compatibility remain pending.\nNothing installed, injected or published. No running game, saves, history or installer changed.\n')
 (W/'latest.json').write_text(json.dumps(dict(work=str(work),plugins=str(work/'Plugins'),dlls=str(work/'DLLs')),indent=2)+'\n');print(str(work))
if __name__=='__main__':main()
