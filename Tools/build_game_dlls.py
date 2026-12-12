"""Source-build four private native game-DLL entry points; never install/load them.

The managed per-module worker is embedded and SHA-256 pinned. Working native
payloads/helpers are retained, including the exact approved EP 0.8.45 helper.
"""
from pathlib import Path
import datetime,hashlib,json,os,re,subprocess,xml.etree.ElementTree as ET
from build_fmm_plugins import env,sha,MODULES

R=Path(__file__).resolve().parents[1]
W=R/'Build/GameDllMigration'
GAME_DLL_VERSIONS={'BeyondTheField':'1.0.48','GamedayAtmosphere':'2.1.43','ExtraSettings':'0.2.25','ExpandedPractice':'0.8.46'}

def cache_source(leaf,text):
 # Only the generated game-DLL worker uses generation-specific program paths.
 # Settings/history and the original MMC/FMM source contracts stay unchanged.
 token='global::DynastyCOT.GameDll.PayloadRuntime.Generation'
 replacements={
  'UserStorage.cs': [('"/Runtime-"+version)', '"/Runtime-"+version+"-"+'+token+')')],
  'MmcRecruitingPlugin.cs': [('"Runtime-"+typeof(LaunchAction).Assembly.GetName().Version.ToString(3)', '"Runtime-"+typeof(LaunchAction).Assembly.GetName().Version.ToString(3)+"-"+'+token)],
  'RuntimeFiles.cs': [('"Runtime-"+BuildIdentity.Version,','"Runtime-"+global::DynastyCOT.GameDll.Identity.Version+"-"+'+token+','), ('"Runtime-"+DiagnosticLog.Version,','"Runtime-"+global::DynastyCOT.GameDll.Identity.Version+"-"+'+token+',')],
  'PluginStorage.cs': [('"Runtime-"+version)', '"Runtime-"+global::DynastyCOT.GameDll.Identity.Version+"-"+'+token+')')],
  'MmcPlugin.cs': [('Path.Combine(DataFolder,"Tools")','Path.Combine(RuntimeFolder,"Tools")')],
 }
 pairs=[(a,b) for a,b in replacements.get(leaf,[]) if a in text]
 if leaf in replacements:
  assert len(pairs)==1,(leaf,'missing or ambiguous game-DLL cache contract')
  a,b=pairs[0];assert text.count(a)==1,(leaf,'duplicate cache contract');text=text.replace(a,b)
 return text

def run(args,log,cwd=None):
 result=subprocess.run([str(x) for x in args],cwd=cwd,env=env(),capture_output=True,text=True,encoding='utf8',errors='replace');log.write_text(result.stdout+result.stderr,encoding='utf8')
 if result.returncode:raise RuntimeError(str(log)+'\n'+(result.stdout+result.stderr)[-12000:])

def native_tools():
 vs=Path(subprocess.check_output([r'C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe','-latest','-products','*','-requires','Microsoft.VisualStudio.Component.VC.Tools.x86.x64','-property','installationPath'],text=True).strip())
 tool=sorted((vs/'VC/Tools/MSVC').iterdir())[-1];kits=Path(r'C:\Program Files (x86)\Windows Kits\10');sdk=sorted(p for p in (kits/'Include').iterdir() if (p/'ucrt').is_dir() and (kits/'Lib'/p.name/'um/x64').is_dir())[-1]
 return dict(cl=tool/'bin/Hostx64/x64/cl.exe',rc=kits/'bin'/sdk.name/'x64/rc.exe',includes=[tool/'include',*(sdk/x for x in ['ucrt','shared','um','winrt'])],libs=[tool/'lib/x64',kits/'Lib'/sdk.name/'ucrt/x64',kits/'Lib'/sdk.name/'um/x64'])

def main():
 fmm=Path(json.loads((R/'Build/FmmMigration/latest.json').read_text())['work']);approved=json.loads((fmm/'integrity.json').read_text());assert json.loads((fmm/'verification.json').read_text())['failed']==0
 stamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f');work=W/stamp;plugins=work/'Plugins';plugins.mkdir(parents=True);records=[];nt=native_tools()
 dotnet=Path(json.loads((R/'Build/FmmMigration/Toolchain/sdk.json').read_text())['dotnet']);csc=dotnet.parent/'sdk/10.0.405/Roslyn/bincore/csc.dll';framework=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319'
 references=[framework/f for f in ['mscorlib.dll','System.dll','System.Core.dll','System.Web.Extensions.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Xml.dll','System.Runtime.Serialization.dll']]
 for old in approved['modules']:
  name=old['module'];module,title,baselineVersion,action=MODULES[name];assert old['version']==baselineVersion;version=GAME_DLL_VERSIONS[name]
  assert sha(Path(old['dll']))==old['sha256']
  for rel,digest in old['sourceHashes'].items():assert sha(R/rel)==digest,rel
  if name=='ExpandedPractice':
   pin=json.loads((R/'Build/PassSkeletonCandidate/latest.json').read_text());assert pin['version']=='0.8.45' and sha(Path(pin['dll']))==pin['dllSha256'];assert old['payload']['Plugins/SituationalPractice/ExpandedPractice.Runtime.exe']==pin['helperSha256']
   for rel,digest in pin['sourceHashes'].items():assert sha(R/rel)==digest,rel
  dst=work/name;generated=dst/'Generated';generated.mkdir(parents=True);sources=[];hashes={};tree=ET.parse(old['project']);resources=[]
  for item in tree.iter('Compile'):
   src=Path(item.attrib['Include'])
   if src.parent==R/'Packaging/Fmm' and src.name!='LaunchContract.cs':continue
   text=src.read_text(encoding='utf-8-sig').replace('DynastyCOT.Fmm','DynastyCOT.GameDll').replace('using DynastyCOT.GameDll;','using DynastyCOT.GameDll;\nusing System.Web.Script.Serialization;')
   text=text.replace('FMM','Game DLL').replace('fmm-package.log','game-dll-host.log')
   if src.name=='Identity.cs':
    before='Version="'+baselineVersion+'"';assert text.count(before)==1;text=text.replace(before,'Version="'+version+'"')
   text=cache_source(src.name,text)
   text=text.replace('Restore the matching Game DLL plugin folder including plugin.json, then restart Game DLL with the game closed to prepare its runtime before launching.','Restore the matching native game DLL and repair its program cache with the game closed. Settings and history are preserved.')
   path=generated/src.name;path.write_text(text,encoding='utf8');sources.append(path);hashes[src.relative_to(R).as_posix()]=sha(src)
  for leaf in ['Host.cs','PayloadRuntime.cs']:
   path=R/'Packaging/GameDll'/leaf;sources.append(path);hashes[path.relative_to(R).as_posix()]=sha(path)
  # A module/version can be privately rebuilt against a new game layout.
  # Key immutable program files by the entire exact payload, never overwrite
  # an earlier generation in a game process or ask users to clear user data.
  generation=hashlib.sha256(json.dumps(old['payload'],sort_keys=True,separators=(',',':')).encode()).hexdigest()
  identity=generated/'CacheIdentity.cs';identity.write_text('namespace DynastyCOT.GameDll {internal static partial class PayloadRuntime {internal const string Generation="'+generation+'";}}');sources.append(identity)
  attrs=generated/'AssemblyInfo.cs';attrs.write_text('using System.Reflection;[assembly:AssemblyTitle("'+title+' native game-DLL worker")][assembly:AssemblyProduct("Dynasty COT")][assembly:AssemblyCompany("Ace")][assembly:AssemblyVersion("'+version+'.0")][assembly:AssemblyFileVersion("'+version+'.0")][assembly:AssemblyMetadata("COT.Host","FMM-native-game-DLL-private")]');sources.append(attrs)
  for item in tree.iter('EmbeddedResource'):
   resources.append((Path(item.attrib['Include']),item.attrib['LogicalName']))
  host=dst/'GameDllHost.exe'
  run([dotnet,csc,'/nologo','/noconfig','/nostdlib+','/target:winexe','/platform:x64','/optimize+','/deterministic+','/langversion:latest','/define:COMBINED_DYNASTY_SETTINGS;COT_BRANDED_RUNTIME;DIRECT_RUNTIME_LOADING','/out:'+str(host),*('/reference:'+str(p) for p in references),*('/resource:'+str(p)+','+logical for p,logical in resources),*sources],dst/'managed-build.log')
  digest=sha(host);storage={'DynastyEnhancer':'BeyondTheField','ExtraDynastySettings':'ExtraSettings','DrivePractice':'ExpandedPractice'}.get(module,module)
  header=generated/'GameDllIdentity.h';header.write_text('#pragma once\n#define COT_STORAGE_MODULE L"'+storage+'"\n#define COT_VERSION L"'+version+'"\n#define COT_HOST_SHA256 "'+digest+'"\n#define COT_HOST_HASH16 L"'+digest[:16]+'"\n')
  rc=generated/'payload.rc';rc.write_text('#include <windows.h>\n101 RCDATA "'+str(host).replace('\\','\\\\')+'"\n1 VERSIONINFO\n FILEVERSION '+version.replace('.',',')+',0\n PRODUCTVERSION '+version.replace('.',',')+',0\n FILEFLAGSMASK 0x3fL\n FILEFLAGS 0\n FILEOS VOS_NT_WINDOWS32\n FILETYPE VFT_DLL\nBEGIN\nBLOCK "StringFileInfo" BEGIN BLOCK "040904b0" BEGIN\nVALUE "CompanyName", "Ace\\0"\nVALUE "FileDescription", "'+title+' - private native game DLL\\0"\nVALUE "FileVersion", "'+version+'\\0"\nVALUE "ProductName", "Dynasty COT\\0"\nVALUE "ProductVersion", "'+version+'\\0"\nEND END\nBLOCK "VarFileInfo" BEGIN VALUE "Translation", 0x409, 1200 END\nEND\n')
  res=dst/'payload.res';run([nt['rc'],'/nologo',*('/I'+str(p) for p in nt['includes']),'/fo'+str(res),rc],dst/'resource-build.log')
  native=R/'Packaging/GameDll/NativeBootstrap.cpp';dll=plugins/(name+'.dll')
  common=[nt['cl'],'/nologo','/std:c++17','/O2','/MT','/W4','/WX','/EHsc','/utf-8','/guard:cf','/DUNICODE','/D_UNICODE',*('/I'+str(p) for p in nt['includes']),'/I'+str(generated)]
  run([*common,'/LD',native,res,'/Fe:'+str(dll),'/Fo:'+str(dst/'bootstrap.obj'),'/link',*('/LIBPATH:'+str(p) for p in nt['libs']),'bcrypt.lib','shell32.lib','ole32.lib','/INCREMENTAL:NO','/DYNAMICBASE','/NXCOMPAT','/GUARD:CF'],dst/'native-build.log',dst)
  for p in plugins.iterdir():
   if p.suffix.lower()!='.dll':p.unlink()
  hashes[native.relative_to(R).as_posix()]=sha(native);hashes['Tools/build_game_dlls.py']=sha(Path(__file__))
  record=dict(module=name,version=version,dll=str(dll),sha256=sha(dll),host=str(host),hostSha256=digest,storageModule=storage,payload=old['payload'],sourceHashes=hashes,generatedSourceHashes={str(p):sha(p) for p in sources},resources={logical:{'path':str(p),'sha256':sha(p)} for p,logical in resources},nativeTools={k:str(v) for k,v in nt.items()},nativeCommon=[str(x) for x in common],fmmBaseline=str(fmm),installed=False,published=False,liveAcceptance=False)
  (dst/'integrity.json').write_text(json.dumps(record,indent=2)+'\n');records.append(record);print('BUILT NATIVE GAME DLL',name,version,flush=True)
 (work/'integrity.json').write_text(json.dumps(dict(modules=records,managerDlls=False,installed=False,published=False),indent=2)+'\n');(W/'latest.json').write_text(json.dumps(dict(work=str(work),plugins=str(plugins)),indent=2)+'\n');print(work)

if __name__=='__main__':main()
