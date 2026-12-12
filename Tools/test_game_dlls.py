"""Isolated native game-DLL packaging/cache tests. Never target a game process."""
from pathlib import Path
import datetime,json,os,re,shutil,struct,subprocess
from xml.sax.saxutils import escape
from build_fmm_plugins import env,sha
from build_game_dlls import R,W,run,native_tools

def pe(path):
 data=path.read_bytes();assert data[:2]==b'MZ';start=struct.unpack_from('<I',data,60)[0];assert data[start:start+4]==b'PE\0\0';machine,sections,_,_,_,optional_size,flags=struct.unpack_from('<HHIIIHH',data,start+4);assert machine==0x8664 and flags&0x2000;optional=start+24;assert struct.unpack_from('<H',data,optional)[0]==0x20b
 com=struct.unpack_from('<II',data,optional+112+14*8);assert com==(0,0),str(path)+' must not have a CLR entry';return dict(machine='AMD64',format='PE32+',dll=True,clrDirectory=False,sha256=sha(path))

def main():
 work=Path(json.loads((W/'latest.json').read_text())['work']);records=json.loads((work/'integrity.json').read_text())['modules'];test=work/'Tests';test.mkdir(exist_ok=True);stamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f');fixtures=test/('Fixtures-'+stamp);fixtures.mkdir();nt=native_tools()
 report=work/'verification.json';report.write_text(json.dumps(dict(status='running',installed=False,published=False))+'\n')
 try:
  dlls=[Path(r['dll']) for r in records];pes={p.name:pe(p) for p in dlls};assert len(list((work/'Plugins').iterdir()))==4
  common=[nt['cl'],'/nologo','/std:c++17','/O2','/MT','/W4','/WX','/EHsc','/utf-8',*('/I'+str(p) for p in nt['includes']),'/I'+str(work/records[0]['module']/'Generated')]
  native=test/'GameDllNativeChecks.exe';run([*common,R/'Tests/GameDllNativeChecks.cpp','/Fe:'+str(native),'/Fo:'+str(test/'native.obj'),'/link',*('/LIBPATH:'+str(p) for p in nt['libs']),'bcrypt.lib','shell32.lib','ole32.lib'],test/'native-build.log',test)
  run([native,str(fixtures/'Native'),*dlls],test/'native-run.log');print((test/'native-run.log').read_text())
  framework=Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319';managed=test/'GameDllManagedChecks.exe';run([framework/'csc.exe','/nologo','/platform:x64','/reference:System.Web.Extensions.dll','/out:'+str(managed),R/'Tests/GameDllManagedChecks.cs',R/'Core/UserStorage.cs'],test/'managed-build.log')
  run([managed,work,str(fixtures/'Managed')],test/'managed-run.log');print((test/'managed-run.log').read_text())
  dotnet=Path(json.loads((R/'Build/FmmMigration/Toolchain/sdk.json').read_text())['dotnet']);sdk=R/'Build/FmmMigration/PluginSdk-0.1.726';project=test/'GameDllSdkChecks.csproj';output=test/'SdkChecks'
  project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0-windows</TargetFramework><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup><ItemGroup><Compile Include="'+escape(str(R/'Tests/GameDllSdkChecks.cs'))+'"/><Reference Include="FootballEditor.Services"><HintPath>'+escape(str(sdk/'ref/FootballEditor.Services.dll'))+'</HintPath><Private>true</Private></Reference></ItemGroup></Project>')
  run([dotnet,'build',project,'-c','Release','-o',output,'-v:q'],test/'sdk-build.log')
  for p in (R/'Build/FmmMigration/HostRuntime').glob('*.dll'):shutil.copyfile(p,output/p.name)
  run([dotnet,output/'GameDllSdkChecks.dll',*dlls],test/'sdk-run.log');print((test/'sdk-run.log').read_text())
  for r in records:
   assert sha(Path(r['dll']))==r['sha256'] and sha(Path(r['host']))==r['hostSha256']
   for rel,digest in r['sourceHashes'].items():assert sha(R/rel)==digest,rel
   for p,digest in r['generatedSourceHashes'].items():assert sha(Path(p))==digest,p
   for item in r['resources'].values():assert sha(Path(item['path']))==item['sha256']
  managed_result=json.loads((work/'managed-checks.json').read_text());native_count=int(re.search(r'checks passed: (\d+)',(test/'native-run.log').read_text())[1]);sdk_count=(test/'sdk-run.log').read_text().count('FMM SDK accepts native game DLL:')
  report.write_text(json.dumps(dict(status='passed',totalChecks=managed_result['passed']+native_count+sdk_count,managedChecks=managed_result,nativeChecks=native_count,sdkChecks=sdk_count,nativeLog=str(test/'native-run.log'),sdkLog=str(test/'sdk-run.log'),nativePe=pes,sourceAndPayloadHashesVerified=True,testSources={str(p.relative_to(R)):sha(p) for p in [R/'Tests/GameDllNativeChecks.cpp',R/'Tests/GameDllManagedChecks.cs',R/'Tests/GameDllSdkChecks.cs',R/'Core/UserStorage.cs',Path(__file__)]},liveGameAccess=False,installed=False,published=False,liveAcceptance='pending',newTitleUpdateCompatibility='pending',visualCrowdAcceptance='pending',audibleReactions='pending',installedMenuResponsiveness='pending'),indent=2)+'\n')
  shutil.copyfile(R/'docs/game-dll-migration-private.md',work/'PRIVATE-TEST.md')
  (work/'README.txt').write_text('PRIVATE NATIVE GAME DLLs - FMM Game DLL Loader\n\nImport the four files from Plugins through FMM Game DLLs. No plugin.json needed.\nClose MMC Mod Manager and disable the earlier COT manager-host candidates before this test.\nExpanded Practice 0.8.46 retains the approved 0.8.45 feature payload; unfinished 7-on-7 remains retired.\nNative startup DLLs embed verified external workers. Immutable program caches are isolated by the full payload SHA-256 generation; settings/history remain shared and preserved.\nSee PRIVATE-TEST.md, integrity.json and verification.json.\nLive FMM activation remains pending.\nNothing installed, injected or published. No running game, saves, history or installer changed.\n')
  print('All native game-DLL isolated checks passed:',work)
 except Exception as error:
  report.write_text(json.dumps(dict(status='failed',error=str(error),installed=False,published=False),indent=2)+'\n');raise

if __name__=='__main__':main()
