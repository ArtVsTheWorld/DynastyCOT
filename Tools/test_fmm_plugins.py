"""Isolated FMM lifecycle/package tests. No game launch, native loading or install."""
from pathlib import Path
import datetime,importlib.util,json,shutil,subprocess
from xml.sax.saxutils import escape

R=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('fmm_build',R/'Tools/build_fmm_plugins.py');builder=importlib.util.module_from_spec(spec);spec.loader.exec_module(builder)
W=builder.W

def main():
 work=Path(json.loads((W/'latest.json').read_text())['work']);test=work/'Tests';test.mkdir(exist_ok=True);out=test/'bin'
 sdk=W/'PluginSdk-0.1.726';dotnet=Path(json.loads((W/'Toolchain/sdk.json').read_text())['dotnet'])
 files=[R/'Tests/FmmChecks.cs',R/'Packaging/Fmm/LaunchController.cs',R/'Packaging/Fmm/JsonCompatibility.cs']
 project=test/'FmmChecks.csproj'
 project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0-windows</TargetFramework><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems><ImplicitUsings>disable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup><ItemGroup><FrameworkReference Include="Microsoft.WindowsDesktop.App"/><Reference Include="FootballEditor.Plugins"><HintPath>'+escape(str(sdk/'ref/FootballEditor.Plugins.dll'))+'</HintPath><Private>false</Private></Reference>'+''.join('<Compile Include="'+escape(str(p))+'"/>' for p in files)+'</ItemGroup></Project>')
 result=subprocess.run([str(dotnet),'build',str(project),'-c','Release','-o',str(out),'-v:q'],env=builder.env(),capture_output=True,text=True,encoding='utf8',errors='replace');(test/'build.log').write_text(result.stdout+result.stderr)
 if result.returncode:raise RuntimeError(result.stdout+result.stderr)
 # Reference assemblies cannot execute. Runtime host binaries are isolated to
 # this test output; they are never included in any delivered plugin folder.
 shutil.copyfile(W/'HostRuntime/FootballEditor.Plugins.dll',out/'FootballEditor.Plugins.dll')
 fixtures=test/('Fixtures-'+datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f'))
 (work/'verification.json').write_text(json.dumps({'status':'running','installed':False,'published':False})+'\n')
 result=subprocess.run([str(dotnet),str(out/'FmmChecks.dll'),str(work),str(fixtures),str(W/'HostRuntime')],env=builder.env(),capture_output=True,text=True,encoding='utf8',errors='replace');(test/'run.log').write_text(result.stdout+result.stderr)
 print(result.stdout+result.stderr)
 if result.returncode:
  (work/'verification.json').write_text(json.dumps({'status':'failed','log':str(test/'run.log'),'installed':False,'published':False})+'\n')
  raise RuntimeError('FMM isolated checks failed')
 report=json.loads((work/'verification.json').read_text())
 report['testSourceHashes']={p.relative_to(R).as_posix():builder.sha(p) for p in files+[Path(__file__)]}
 report['acceptance']={'FmmUiDiscovery':'pending','nativeFeatureActivation':'pending','newTitleUpdateCompatibility':'pending','visualCrowd':'pending','audibleReactions':'pending','installedMenuResponsiveness':'pending'}
 records=json.loads((work/'integrity.json').read_text())['modules']
 for record in records:
  dll=Path(record['dll']);assert builder.sha(dll)==record['sha256'];assert builder.sha(work/'DLLs'/dll.name)==record['sha256']
  assert builder.sha(Path(record['baselineDll']))==record['baselineDllSha256']
  for rel,digest in record['sourceHashes'].items():assert builder.sha(R/rel)==digest,rel
 report['finalArtifactHashesVerified']=True;report['referenceBaselineFilesUnchanged']=True
 report['builds']={r['module']:{'version':r['version'],'sha256':r['sha256']} for r in records}
 (work/'verification.json').write_text(json.dumps(report,indent=2)+'\n')

if __name__=='__main__':main()
