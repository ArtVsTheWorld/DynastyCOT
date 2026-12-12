"""Build only a private source-derived Expanded Practice DLL. Never installs."""
import ast
import datetime
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import zipfile

R=Path(__file__).resolve().parents[1]
VERSION='0.8.45'


def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()


def main():
    stamp=datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%dT%H%M%S%f')
    work=R/'Build/PassSkeletonCandidate'/stamp;generated=work/'Generated';stage=work/'Plugins'
    generated.mkdir(parents=True);stage.mkdir()
    sdk=R.parent/'MMC_ModManager_v1.1.0.6';csc=Path(r'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe')
    src=R/'Modules/DrivePractice/Plugin'
    helpers=[src/n for n in ['DriveEngine.cs','NativeRuntime.cs','DynastyMiniGames.cs','PreseasonPractice.cs','PracticeTime.cs','NativeCompatibility.cs','DynastyControllerCompatibility.cs','NativeDrivePolicy.cs','PracticeRunner.cs','SessionStats.cs','DefenseChoice.cs','Diagnostics.cs']]+[R/'Core/UserStorage.cs']
    for p in [csc,sdk/'FrostyCore.dll',sdk/'FrostySdk.dll',*helpers]:
        if not p.is_file():raise FileNotFoundError(p)
    def emit(name,text):
        p=generated/name;p.write_text(text,encoding='utf8');return p
    helper=work/'ExpandedPractice.Runtime.exe'
    subprocess.run([str(csc),'/nologo','/target:winexe','/platform:x64','/optimize+','/warnaserror+','/define:COT_BRANDED_RUNTIME','/reference:System.IO.Compression.dll','/out:'+str(helper),*map(str,helpers)],check=True)
    expected=emit('ExpectedRuntime.cs','namespace SituationalPractice { internal static class ExpectedRuntime {internal const string Hash="'+sha(helper)+'";} }')
    payload={'Plugins/SituationalPractice/ExpandedPractice.Runtime.exe':helper.read_bytes()}
    payload_zip=work/'payload.zip'
    with zipfile.ZipFile(payload_zip,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
        for name,data in payload.items():z.writestr(name,data)
    manifest=emit('payload.json',json.dumps({n:hashlib.sha256(b).hexdigest() for n,b in payload.items()},indent=2))
    template=next(n.value for n in ast.walk(ast.parse((R/'Tools/build_standalones.py').read_text())) if isinstance(n,ast.Constant) and isinstance(n.value,str) and '[assembly: AssemblyTitle(TITLE)]' in n.value and 'public sealed class Entry:' in n.value)
    identity=emit('Identity.cs','namespace DynastyCOTStandalone {internal static class Identity {internal const string Version="'+VERSION+'";internal const string Module="DrivePractice";internal const string Title="Expanded Practice";internal static readonly string[] LegacyDlls=new[]{"SituationalPractice.dll"};}}')
    entry=emit('Entry.cs',template.replace('VERSION4',json.dumps(VERSION+'.0')).replace('VERSION',json.dumps(VERSION)).replace('TITLE','"Expanded Practice"').replace('ACTION','SituationalPractice.PracticeAction'))
    sources=[src/n for n in ['PracticeAction.cs','RuntimeFiles.cs','Diagnostics.cs']]+[R/'Core/UserStorage.cs',R/'Packaging/Standalone/StandaloneRuntime.cs',expected,identity,entry]
    dll=stage/'ExpandedPractice.dll'
    subprocess.run([str(csc),'/nologo','/target:library','/platform:x64','/optimize+','/warnaserror+','/define:COT_BRANDED_RUNTIME','/reference:System.Web.Extensions.dll','/reference:System.IO.Compression.dll','/reference:System.IO.Compression.FileSystem.dll','/reference:'+str(sdk/'FrostyCore.dll'),'/reference:'+str(sdk/'FrostySdk.dll'),'/resource:'+str(payload_zip)+',Standalone.payload.zip','/resource:'+str(manifest)+',Standalone.payload.json','/out:'+str(dll),*map(str,sources)],check=True)
    tracked=sorted(set(helpers+sources+[Path(__file__),R/'Tools/build_standalones.py']),key=str)
    record=dict(name='ExpandedPractice',version=VERSION,privateCandidate='working-practice-retire-7on7',dll=str(dll),dllSha256=sha(dll),helperSha256=sha(helper),work=str(work),payload=json.loads(manifest.read_text()),sourceHashes={p.relative_to(R).as_posix():sha(p) for p in tracked if not p.is_relative_to(work)},sdkHashes={p.name:sha(p) for p in [sdk/'FrostyCore.dll',sdk/'FrostySdk.dll']},installed=False,liveInjected=False,published=False,liveAcceptance=False)
    (work/'integrity.json').write_text(json.dumps(record,indent=2)+'\n')
    for name in ['LICENSES.txt']:
        source=R/'Packaging/Standalone/ExpandedPractice'/name
        if source.exists():shutil.copyfile(source,work/name)
    (R/'Build/PassSkeletonCandidate/latest.json').write_text(json.dumps(record,indent=2)+'\n')
    print(json.dumps({k:record[k] for k in ['dll','dllSha256','work','installed','liveAcceptance']},indent=2))


if __name__=='__main__':main()
