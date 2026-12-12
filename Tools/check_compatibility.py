"""File-only COT pre/post-update checking. Capture is a separate explicit action.

check opens only supplied files and source-built probes; it never opens a process.
capture reuses the established query/read-only process reader, is budgeted and
never launches a game/helper, normalizes a detour or rewrites source expectations.
"""
from pathlib import Path
import argparse,collections,ctypes,datetime,hashlib,importlib.util,json,mmap,os,re,struct,subprocess,sys,time,zlib
R=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(R/'Tools'))
import export_compatibility as inventory
import compatibility_diagnostics as diagnostics
MODULES={'DynastyEnhancer':'BeyondTheField','GamedayAtmosphere':'GamedayAtmosphere','ExtraDynastySettings':'ExtraSettings','DrivePractice':'ExpandedPractice'}
def sha(data):return hashlib.sha256(data).hexdigest()
def filehash(p):
 h=hashlib.sha256()
 with Path(p).open('rb') as f:
  for b in iter(lambda:f.read(4*1024*1024),b''):h.update(b)
 return h.hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def put(p,v):
 p=Path(p);p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2)+'\n',encoding='utf8')
def child_probe(tool,payload):
 start=time.perf_counter();p=subprocess.Popen([str(diagnostics.OUT/tool),'check'],stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True)
 stdout,stderr=p.communicate(json.dumps(payload));cpu=None;peak=None
 if os.name=='nt':
  kernel=ctypes.WinDLL('kernel32',use_last_error=True);psapi=ctypes.WinDLL('psapi',use_last_error=True)
  kernel.GetProcessTimes.argtypes=[ctypes.c_void_p,*([ctypes.c_void_p]*4)]
  times=[ctypes.c_uint64() for _ in range(4)]
  if kernel.GetProcessTimes(int(p._handle),*[ctypes.byref(x) for x in times]):cpu=(times[2].value+times[3].value)/1e7
  class Counters(ctypes.Structure):_fields_=[('cb',ctypes.c_uint32),('faults',ctypes.c_uint32),('values',ctypes.c_size_t*8)]
  counters=Counters();counters.cb=ctypes.sizeof(counters)
  psapi.GetProcessMemoryInfo.argtypes=[ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint32]
  if psapi.GetProcessMemoryInfo(int(p._handle),ctypes.byref(counters),counters.cb):peak=counters.values[0]
 if p.returncode:raise RuntimeError('Diagnostic probe failed: '+stderr)
 return json.loads(stdout),dict(tool=tool,wallSeconds=time.perf_counter()-start,cpuSeconds=cpu,peakWorkingSetBytes=peak,memoryNote='Peak working set unavailable after child exit' if peak is None else 'Windows process peak working set')
def self_peak_memory():
 if os.name!='nt':return None
 kernel=ctypes.WinDLL('kernel32');kernel.GetCurrentProcess.restype=ctypes.c_void_p
 class Counters(ctypes.Structure):_fields_=[('cb',ctypes.c_uint32),('faults',ctypes.c_uint32),('values',ctypes.c_size_t*8)]
 p=ctypes.WinDLL('psapi');p.GetProcessMemoryInfo.argtypes=[ctypes.c_void_p,ctypes.c_void_p,ctypes.c_uint32];m=Counters();m.cb=ctypes.sizeof(m)
 return m.values[0] if p.GetProcessMemoryInfo(kernel.GetCurrentProcess(),ctypes.byref(m),m.cb) else None
def pe_metadata(p):
 with Path(p).open('rb') as f,mmap.mmap(f.fileno(),0,access=mmap.ACCESS_READ) as data:
  if data[:2]!=b'MZ':raise ValueError('Not PE')
  offset=struct.unpack_from('<I',data,0x3c)[0]
  if offset>len(data)-256 or data[offset:offset+4]!=b'PE\0\0':raise ValueError('Invalid PE header')
  machine,n,timestamp=struct.unpack_from('<HHI',data,offset+4);opt=offset+24;optlen=struct.unpack_from('<H',data,offset+20)[0]
  if struct.unpack_from('<H',data,opt)[0]!=0x20b:raise ValueError('Expected PE32+')
  base=struct.unpack_from('<Q',data,opt+24)[0];size=struct.unpack_from('<I',data,opt+56)[0];sections=[]
  if n>96 or opt+optlen+n*40>len(data):raise ValueError('Invalid section count')
  for i in range(n):
   at=opt+optlen+40*i;name=data[at:at+8].rstrip(b'\0').decode('ascii','replace');vs,rva,rawsize,raw=struct.unpack_from('<IIII',data,at+8);flags=struct.unpack_from('<I',data,at+36)[0]
   if raw+rawsize>len(data):raise ValueError('Truncated disk section')
   sections.append(dict(name=name,rva=rva,virtualSize=vs,rawOffset=raw,rawBytes=rawsize,characteristics=flags,onDiskSha256=sha(memoryview(data)[raw:raw+rawsize])))
  return dict(path=str(Path(p).resolve()),sha256=filehash(p),bytes=len(data),machine=machine,peTimestamp=timestamp,preferredBase=base,sizeOfImage=size,sections=sections,identityPolicy='Disk identity/provenance only. Timestamp and whole-EXE hash do not authorize hooks. Disk bytes may be encrypted; they are not mapped native code.')

def tool_proof():
 proof=load(diagnostics.OUT/'integrity.json')
 for p,h in proof['sourceHashes'].items():
  if filehash(R/p)!=h:raise ValueError('Diagnostic source drift; rebuild tools: '+p)
 for p,h in proof['tools'].items():
  if filehash(diagnostics.OUT/p)!=h:raise ValueError('Diagnostic executable integrity mismatch: '+p)
 return proof

def registry():
 tool_proof();doc=inventory.export();rows=[]
 binding_names=collections.defaultdict(list)
 for name,address in re.findall(r'\b(\w+)=(0x[\da-fA-F]+)',(R/'Modules/GamedayAtmosphere/Source/GameBindings.h').read_text()):binding_names[int(address,16)].append(name)
 for tool in ['NativeProbe.exe','ManagedProbe.exe']:
  found=json.loads(subprocess.check_output([str(diagnostics.OUT/tool)],text=True))
  for row in found:
   row['provider']=tool;row['kind']='native-code-fingerprint';row['resolution']='fixed-address'
   row['owner']=row['module'];row['requiredWithinFeature']=True
   row['feature']='Social Media' if row['id'].startswith('btf.social') else 'Recruiting/Fog' if row['id'].startswith('btf.recruiting') else 'GPI' if row['id'].startswith('btf.analytics') else 'Clock settings' if row['module']=='ExtraSettings' else 'Expanded Practice' if row['module']=='ExpandedPractice' else 'GDA binding '+row['id'].split('.')[-1]
   row['validationScope']='Exact production region/prefix. Does not independently establish downstream ABI, object fields, global contents or runtime eligibility.'
   row['requirementPolicy']='Required for this production validator/check; optional-versus-required module feature activation must be reviewed at the cited caller. A matching subset never enables a feature.'
   row['referencedGlobalsAndLayouts']=dict(status='not independently validated by this byte/slot check',source=row['source'])
   row['fixtureCoverage']=dict(productionKernel=True,callingConventionAndObjectLayout=False,liveAcceptance=False)
   if row['module']=='GamedayAtmosphere':
    names=binding_names.get(row['rva'],[])
    if names:row['symbolicReferences']=names;row['feature']='GDA native '+', '.join(names)
   if 'targetRva' in row:row['kind']='vtable-slot-target';row['validationScope']='Exact production vtable target, adjusted for recorded mapped image base. Does not prove function body or object layout.'
   if 'expectedHex' in row:row['length']=len(bytes.fromhex(row['expectedHex']));row['sha256']=sha(bytes.fromhex(row['expectedHex']))
   rows.append(row)
 gaps=[]
 if len({r['id'] for r in rows})!=len(rows):raise ValueError('Duplicate production contract identity')
 for name,module in doc['modules'].items():
  actual=MODULES[name]
  for value,locations in module['references'].items():
   coverage=[r['id'] for r in rows if r['module']==actual and r['rva']==int(value,16)]
   gaps.append(dict(module=actual,kind='source-address-reference',value=value,sources=locations,byteContractIds=coverage,status='byte contract inventoried; callers/ABI/layout still require review' if coverage else 'requires classification/coverage; a numeric reference alone is not a locator or verified layout'))
 # Keep current source-line inventory and named contracts, without pretending
 # its regex extracts every field offset, calling convention or indirect call.
 return dict(format=1,sourceRevision=subprocess.check_output(['git','rev-parse','HEAD'],cwd=R,text=True).strip(),sourceHashes=doc['sourceHashes'],contracts=rows,unclassifiedReferences=gaps,sharedOwnershipContracts=doc['sharedContracts'],contractSourceLines={MODULES[n]:x['contractSourceLines'] for n,x in doc['modules'].items()},nonNativeRequirements=[dict(module=n,kind=k,state='evidence_unavailable',required=True) for n,k in [('BeyondTheField','Native database schema and runtime record layouts'),('BeyondTheField','Dynamic UI assets and callback ownership'),('GamedayAtmosphere','Runtime crowd/audio/entity object layouts'),('ExtraSettings','Native SDK response layouts and current Dynasty scope'),('ExpandedPractice','Runtime play-manager/personnel object layouts')]],statusDefinitions=dict(verified_expected_site='Exact captured bytes/target pass the production check at its fixed site. Downstream requirements remain separate.',uniquely_relocated_fully_validated='Diagnostic synthetic leaf PoC only; requires instruction/ABI/section/target contract. Never a production address override.',missing='No candidate in a completely supplied locator scan region; not equivalent to absent evidence.',ambiguous='More than one candidate; no selection.',contract_changed='Captured bytes fail their production contract. Hooked snapshots cannot attribute the change to EA.',conflicting_unknown_ownership='A slot/entry differs and full exact ownership evidence is not established. Module containment is annotation only.',evidence_unavailable='Needed range/layout/asset was not captured or cannot be validated.'),limitations=['All native entries in this first registry remain explicitly fixed-address. No relocation is silently accepted.','Exported prefixes/regions are useful checks, not full feature certification. Shared ownership normalization requires the complete existing production wrapper evidence.','Unclassified references, optional/required feature grouping and runtime layouts remain gaps; every module therefore has a partial, never green overall result.','Current BTF universal UI discovery is reused as the production dynamic locator proof of concept; no new runtime scan or common runtime DLL.'])

def system_metadata(mmc,pid):
 env=dict(os.environ,COT_CAPTURE_MMC=str(mmc),COT_CAPTURE_PID=str(pid or 0))
 script=r'''$ErrorActionPreference='Stop';$root=$env:COT_CAPTURE_MMC;$files=@('BeyondTheField.dll','GamedayAtmosphere.dll','ExtraSettings.dll','ExpandedPractice.dll') | ForEach-Object {$p=Join-Path (Join-Path $root 'Plugins') $_;if(Test-Path -LiteralPath $p){$item=Get-Item -LiteralPath $p;[pscustomobject]@{name=$item.Name;path=$p;assemblyVersion=[Reflection.AssemblyName]::GetAssemblyName($p).Version.ToString();sha256=(Get-FileHash -LiteralPath $p).Hash.ToLower()}}};$sdk=@('MMCModManager.exe','FrostySdk.dll','FrostyCore.dll') | ForEach-Object {$p=Join-Path $root $_;if(Test-Path -LiteralPath $p){$item=Get-Item -LiteralPath $p;[pscustomobject]@{name=$item.Name;path=$p;version=$item.VersionInfo.FileVersion;sha256=(Get-FileHash -LiteralPath $p).Hash.ToLower()}}};$process=$null;if([int]$env:COT_CAPTURE_PID -gt 0){$p=Get-Process -Id ([int]$env:COT_CAPTURE_PID);$process=[pscustomobject]@{pid=$p.Id;startUtc=$p.StartTime.ToUniversalTime().ToString('o');exePath=$p.MainModule.FileName;base=$p.MainModule.BaseAddress.ToInt64();size=$p.MainModule.ModuleMemorySize;modules=@($p.Modules | ForEach-Object {[pscustomobject]@{name=$_.ModuleName;path=$_.FileName;base=$_.BaseAddress.ToInt64();size=$_.ModuleMemorySize}})}};[pscustomobject]@{plugins=@($files);sdk=@($sdk);process=$process} | ConvertTo-Json -Depth 7 -Compress'''
 script=script.replace(';sha256=(Get-FileHash -LiteralPath $p).Hash.ToLower()','')
 result=json.loads(subprocess.check_output(['powershell','-NoProfile','-Command',script],env=env,text=True,encoding='utf-8-sig'))
 for item in result['plugins']+result['sdk']:item['sha256']=filehash(item['path'])
 return result

def inventory_evidence():
 # Bounded, known private locations only. No histories, saves or whole-drive scan.
 roots=[R/'Build/UiDiscovery/Fixtures',R/'Build/UiDiscovery/UniversalAdapters/Fixtures',R/'Build/Compatibility',R/'Modules/DrivePractice/Evidence',R/'Modules/ExtraDynastySettings/Evidence',R/'Modules/DynastyEnhancer/Evidence']
 result=[];examined=0;limited=False
 for root in roots:
  if not root.exists():continue
  for parent,dirs,files in os.walk(root):
   if len(Path(parent).relative_to(root).parts)>=3:dirs[:]=[]
   for leaf in files:
    examined+=1
    if examined>4000:limited=True;break
    p=Path(parent)/leaf
    if p.suffix.lower() in ['.bin','.raw','.ast','.json']:
     result.append(dict(path=str(p),bytes=p.stat().st_size,label='Existing private fixture/capture; clean provenance not inferred from name'))
   if limited:break
  if limited:break
 return dict(roots=list(map(str,roots)),examined=examined,limit=4000,limited=limited,files=result)

def capture(args):
 output=Path(args.output).resolve()
 if not output.is_relative_to(R/'Build/PreUpdate'):raise ValueError('Evidence must remain under canonical Build/PreUpdate')
 if (output/'evidence.json').exists():raise ValueError('Do not overwrite evidence; select a new labelled directory')
 reg=registry();system=system_metadata(Path(args.mmc).resolve(),args.pid);disk=pe_metadata(args.game_exe)
 process=system['process']
 if process and Path(process['exePath']).resolve()!=Path(args.game_exe).resolve():raise ValueError('On-disk executable differs from selected mapped process')
 for m in (process or {}).get('modules',[]):
  if m['name'].lower().endswith('.dll') and any(x in m['name'].lower() for x in ['beyond','gameday','dri','dynasty']):
   try:m['onDiskSha256']=filehash(m['path'])
   except OSError:m['onDiskSha256']=None
 identity=sha(json.dumps(dict(disk=disk['sha256'],processStart=(process or {}).get('startUtc'),label=args.label),sort_keys=True).encode())
 hooked=process and any(any(n in m['name'].lower() for n in ['beyondthefield','gameday','driplus','dynastyextension']) for m in process['modules'])
 evidence=dict(format=1,imageId=identity,label=args.label,createdUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),disk=disk,system=system,sourceRevision=reg['sourceRevision'],captureKind='hooked-existing-session' if hooked else 'unreviewed-existing-session' if process else 'on-disk-only',scene=args.scene,cleanNativeEvidence=False,mappedBase=(process or {}).get('base'),mappedSize=(process or {}).get('size'),sections=disk['sections'],ranges=[],unavailable=[],normalization='None during capture. Only diagnostic probes may normalize a local buffer using existing exact wrapper contracts.',dynamicUi='Not captured by this action. Existing stock/overhaul fixtures remain separately labelled old fixture evidence.')
 output.mkdir(parents=True,exist_ok=True);blobs=output/'blobs';blobs.mkdir()
 budget=8*1024*1024
 if args.pid:
  sys.path.insert(0,str(R/'Modules/DynastyEnhancer/Tools'));from recruit_notes_memory import ReadOnlyProcess
  reader=ReadOnlyProcess(args.pid,budget)
  requests=sorted({(r['rva'],r['length']) for r in reg['contracts']})
  # Include header identity only; never a whole-image dump or private heap scan.
  requests=[(0,4096)]+requests
  try:
   for rva,length in requests:
    if rva<0 or length<1 or length>32768 or rva+length>process['size']:
     evidence['unavailable'].append(dict(rva=rva,length=length,reason='outside mapped image/bounded request'));continue
    try:data=reader.read(process['base']+rva,length)
    except (OSError,RuntimeError) as e:evidence['unavailable'].append(dict(rva=rva,length=length,reason=str(e)));continue
    h=sha(data);p=blobs/(h+'.zlib')
    if not p.exists():p.write_bytes(zlib.compress(data,9))
    evidence['ranges'].append(dict(rva=rva,address=process['base']+rva,length=length,sha256=h,blob='blobs/'+p.name,imageId=identity,kind='mapped-native-region'))
   evidence['bytesRead']=reader.bytes_read
  finally:reader.close()
 # Fingerprint only the selected mapped ranges in each section. This is not
 # a hash of the entire mapped section or a substitute for its disk identity.
 evidence['mappedSelectedSectionFingerprints']=[]
 for section in disk['sections']:
  selected=[r for r in evidence['ranges'] if section['rva']<=r['rva']<section['rva']+section['virtualSize']]
  if selected:evidence['mappedSelectedSectionFingerprints'].append(dict(name=section['name'],rva=section['rva'],selectedRanges=len(selected),selectedBytes=sum(r['length'] for r in selected),descriptorSha256=sha(json.dumps([(r['rva'],r['length'],r['sha256']) for r in selected],separators=(',',':')).encode()),scope='Selected-range identity only; not whole-section/native-clean identity'))
 # Explicitly identify available schemas without opening any save/history.
 schemas=[]
 for root in [Path(args.mmc)/'Plugins/RealisticSimStats/schemas',Path(args.mmc)/'Schemas']:
  if root.exists():schemas.extend(dict(path=str(p),name=p.name,sha256=filehash(p),bytes=p.stat().st_size) for p in root.glob('*.gz'))
 evidence['availableSchemas']=schemas;evidence['schemaVersionPolicy']='Filename/hash inventory only; no save schema compatibility inferred.'
 evidence['existingEvidence']=inventory_evidence()
 put(output/'evidence.json',evidence);put(output/'registry.json',reg)
 # Preserve bounded tails of existing diagnostics only. Original logs untouched.
 logs=[Path(os.environ['LOCALAPPDATA'])/'Ace/DynastyCOT'/p for p in ['BeyondTheField/recruiting-fog-status.log','BeyondTheField/social-media-status.log','GamedayAtmosphere/Logs/technical-status.txt']]
 tails=[]
 for p in logs:
  if p.is_file():
   with p.open('rb') as f:f.seek(max(0,p.stat().st_size-16384));data=f.read(16384)
   name='diagnostics-'+p.name;(output/name).write_bytes(data);tails.append(dict(original=str(p),copy=name,bytes=len(data),sha256=sha(data),scope='bounded historical tail, not independent proof of current feature success'))
 evidence['diagnostics']=tails;put(output/'evidence.json',evidence)
 print(json.dumps(dict(evidence=str(output/'evidence.json'),ranges=len(evidence['ranges']),bytesRead=evidence.get('bytesRead',0),cleanNativeEvidence=False,plugins=system['plugins']),indent=2))

class Evidence:
 def __init__(self,path):
  self.path=Path(path).resolve()
  if self.path.stat().st_size>4*1024*1024:raise ValueError('Evidence manifest exceeds bound')
  self.doc=load(path);self.base=self.doc.get('mappedBase') or self.doc['disk']['preferredBase'];self.ranges=[]
  if self.doc.get('format')!=1 or not re.fullmatch('[a-f0-9]{64}',self.doc.get('imageId','')):raise ValueError('Unsupported evidence identity')
  if len(self.doc.get('ranges',[]))>4096 or sum(r['length'] for r in self.doc.get('ranges',[]))>8*1024*1024:raise ValueError('Evidence range budget exceeded')
  for row in self.doc.get('ranges',[]):
   p=(self.path.parent/row['blob']).resolve()
   if not p.is_relative_to(self.path.parent) or row.get('imageId')!=self.doc['imageId']:raise ValueError('Mixed identity/path in evidence')
   if not (0<row['length']<=32768):raise ValueError('Unbounded capture range')
   if p.stat().st_size>65536:raise ValueError('Compressed range exceeds bound')
   dec=zlib.decompressobj();data=dec.decompress(p.read_bytes(),row['length']+1)
   if len(data)!=row['length'] or not dec.eof or dec.unused_data or sha(data)!=row['sha256']:raise ValueError('Corrupt/truncated range blob')
   if row['address']!=self.base+row['rva']:raise ValueError('Relocated evidence address/base mismatch')
   for old_at,old_data in self.ranges:
    begin=max(row['rva'],old_at);end=min(row['rva']+len(data),old_at+len(old_data))
    if begin<end and data[begin-row['rva']:end-row['rva']]!=old_data[begin-old_at:end-old_at]:raise ValueError('Conflicting overlapping capture ranges')
   self.ranges.append((row['rva'],data))
  header=self.read(0,4096)
  if header is not None:
   if header[:2]!=b'MZ':raise ValueError('Mapped header is not PE')
   nt=struct.unpack_from('<I',header,0x3c)[0]
   if nt>len(header)-256 or header[nt:nt+4]!=b'PE\0\0':raise ValueError('Mapped header unavailable/truncated')
   if struct.unpack_from('<H',header,nt+4)[0]!=self.doc['disk']['machine'] or struct.unpack_from('<I',header,nt+8)[0]!=self.doc['disk']['peTimestamp'] or struct.unpack_from('<I',header,nt+24+56)[0]!=self.doc['disk']['sizeOfImage']:raise ValueError('Mapped/disk PE metadata differ; obtain correctly labelled evidence')
 def read(self,rva,n):
  for start,data in self.ranges:
   if start<=rva and rva+n<=start+len(data):return data[rva-start:rva-start+n]
  return None
 def payload(self,ids):return dict(imageBase=self.base,ranges=[dict(address=self.base+rva,hex=data.hex()) for rva,data in self.ranges],ids=ids)

def import_image(args):
 """Select explicit RVA-to-raw PE ranges; no copying/dumping a whole image."""
 output=Path(args.output).resolve()
 if not output.is_relative_to(R/'Build/PreUpdate') or (output/'evidence.json').exists():raise ValueError('Use a new private Build/PreUpdate evidence directory')
 metadata=pe_metadata(args.image);reg=registry();base=int(args.mapped_base,0)
 identity=sha((metadata['sha256']+'|'+str(base)+'|'+args.label).encode())
 doc=dict(format=1,imageId=identity,label=args.label,createdUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),disk=metadata,system=dict(plugins=[],sdk=[],process=None),sourceRevision=reg['sourceRevision'],captureKind='historical-pe-reference-unreviewed',scene='Historical file; scene and active helpers not independently established',cleanNativeEvidence=False,mappedBase=base,mappedSize=metadata['sizeOfImage'],sections=metadata['sections'],ranges=[],unavailable=[],availableSchemas=[],normalization='No normalization during import. Never inferred clean from a filename/hash/timestamp.',sourceImage=dict(path=metadata['path'],sha256=metadata['sha256'],layout='PE raw section offsets, explicitly selected',mappedBasePolicy='Explicit caller-supplied historical base; not inferred to be the current process base'))
 output.mkdir(parents=True);blob=output/'blobs';blob.mkdir()
 with Path(args.image).open('rb') as f:
  for rva,n in sorted({(0,4096)}|{(r['rva'],r['length']) for r in reg['contracts']}):
   s=next((s for s in metadata['sections'] if s['rva']<=rva and rva+n<=s['rva']+s['rawBytes']),None)
   if rva==0:offset=0
   elif s:offset=s['rawOffset']+rva-s['rva']
   else:doc['unavailable'].append(dict(rva=rva,length=n,reason='not supplied by raw PE section'));continue
   f.seek(offset);data=f.read(n)
   if len(data)!=n:doc['unavailable'].append(dict(rva=rva,length=n,reason='truncated file span'));continue
   h=sha(data);p=blob/(h+'.zlib')
   if not p.exists():p.write_bytes(zlib.compress(data,9))
   doc['ranges'].append(dict(rva=rva,address=base+rva,length=n,sha256=h,blob='blobs/'+p.name,imageId=identity,kind='selected-historical-PE-range'))
 put(output/'evidence.json',doc);print(json.dumps(dict(evidence=str(output/'evidence.json'),ranges=len(doc['ranges']),cleanNativeEvidence=False)))

def changed_state(data,expected):
 if data and data!=expected and (data.startswith(b'\xff\x25') or data.startswith(b'\xe9')):return 'conflicting_unknown_ownership'
 return 'contract_changed'

def check(args):
 wall=time.perf_counter();cpu=time.process_time();reg=registry();e=Evidence(args.evidence);results=[];probe_times=[]
 for tool in ['NativeProbe.exe','ManagedProbe.exe']:
  contracts=[r for r in reg['contracts'] if r['provider']==tool]
  payload=e.payload([r['id'] for r in contracts])
  # Managed probe receives the same reviewed IDs and bounded snapshot ranges.
  if tool=='ManagedProbe.exe':payload['ids']=[r['id'] for r in contracts]
  raw,timing=child_probe(tool,payload);probe_times.append(timing)
  byid={r['id']:r for r in raw}
  if len(byid)!=len(raw) or len(raw)!=len(contracts) or set(byid)!={r['id'] for r in contracts}:raise ValueError('Duplicate/incomplete probe result')
  for r in contracts:
   got=byid[r['id']];data=e.read(r['rva'],r['length']);state='verified_expected_site' if got['state']=='verified' else 'evidence_unavailable' if got['state']=='unavailable' else 'conflicting_unknown_ownership' if 'targetRva' in r else changed_state(data,bytes.fromhex(r.get('expectedHex','')))
   owner=None
   if state=='conflicting_unknown_ownership' and data:
    target=struct.unpack('<Q',data)[0] if 'targetRva' in r and len(data)==8 else struct.unpack_from('<Q',data,6)[0] if data.startswith(b'\xff\x25\0\0\0\0') and len(data)>=14 else e.base+r['rva']+5+struct.unpack_from('<i',data,1)[0] if data.startswith(b'\xe9') and len(data)>=5 else 0
    owner=next((dict(name=m['name'],onDiskSha256=m.get('onDiskSha256'),target=target,scope='Module containment only; not a complete hook ownership verification') for m in (e.doc['system'].get('process') or {}).get('modules',[]) if m['base']<=target<m['base']+m['size']),None)
   results.append(dict(**r,status=state,actualSha256=sha(data) if data is not None else None,productionResult=got,observedTargetModule=owner))
 dependencies=[]
 for module in MODULES.values():
  rs=[x for x in results if x['module']==module];counts=dict(collections.Counter(x['status'] for x in rs))
  dependencies.append(dict(module=module,status='partial_not_certified',nativeContracts=len(rs),counts=counts,requiredGaps=[g['kind'] for g in reg['nonNativeRequirements'] if g['module']==module],unclassifiedReferenceCount=sum(g['module']==module and not g['byteContractIds'] for g in reg['unclassifiedReferences'])))
 comparisons={}
 if args.baseline:
  old=load(args.baseline)
  comparisons=dict(sameOnDiskIdentity=old['disk']['sha256']==e.doc['disk']['sha256'],sameMappedEvidenceIdentity=old['imageId']==e.doc['imageId'],sdkChanged=old['system']['sdk']!=e.doc['system']['sdk'],availableSchemasChanged=old.get('availableSchemas')!=e.doc.get('availableSchemas'),policy='Different disk identity is an unknown build requiring contract checks, not automatic rejection/approval. PE timestamp is not an allowlist.')
 report=dict(format=1,overall='partial_not_certified',postUpdateSupportCertified=False,hookInstallationPossible=False,evidenceLabel=e.doc['label'],imageId=e.doc['imageId'],cleanNativeEvidence=e.doc['cleanNativeEvidence'],sourceRevision=reg['sourceRevision'],features=dependencies,results=results,gaps=reg['nonNativeRequirements'],unclassifiedReferences=reg['unclassifiedReferences'],sharedOwnership=reg['sharedOwnershipContracts'],comparison=comparisons,limitations=reg['limitations'],performance=dict(wallSeconds=time.perf_counter()-wall,pythonCpuSeconds=time.process_time()-cpu,scope='Offline capture loading, source inventory, contract exports and child probes. Includes process startup; excludes live capture and any game/menu timing.'))
 report['performance']['probeStages']=probe_times
 report['performance']['pythonPeakWorkingSetBytes']=self_peak_memory()
 if getattr(args,'ui_fixtures',None):
  proof=tool_proof()
  if 'UiProbe.exe' not in proof['tools']:raise ValueError('Build diagnostics with --with-ui before supplying UI fixtures')
  fixture=Path(args.ui_fixtures).resolve();start=time.perf_counter()
  p=subprocess.run([str(diagnostics.OUT/'UiProbe.exe'),str(fixture)],capture_output=True,text=True)
  report['uiFixtureReplay']=dict(status='fixture_replay_passed' if p.returncode==0 else 'fixture_replay_failed',seconds=time.perf_counter()-start,output=p.stdout[-4000:],error=p.stderr[-2000:],evidencePolicy='Production UI discovery on supplied reconstructed fixture assets. Does not certify current/new-build native APT layouts or the currently loaded overhaul. Runtime dynamic-UI gap remains required.')
 output=Path(args.output).resolve()
 if not output.is_relative_to(R/'Build/PreUpdate'):raise ValueError('Keep private compatibility reports under Build/PreUpdate')
 put(output/'report.json',report)
 lines=['COT compatibility report - '+e.doc['label'],'OVERALL: PARTIAL / NOT CERTIFIED','No hooks or game-process handles are opened by check.','']
 for f in dependencies:lines += [f['module']+': '+json.dumps(f['counts']), '  Required gaps: '+', '.join(f['requiredGaps']), '  Unclassified source references: '+str(f['unclassifiedReferenceCount'])]
 lines+=['','Failed or unavailable native contracts:']
 for r in results:
  if r['status']!='verified_expected_site':lines.append(f"{r['module']} {r['id']} RVA {r['rva']:#x} {r['status']} ({r['source']})")
 ownership_note='This is a hooked snapshot. A mismatch may be an existing COT/third-party hook, not an EA code change.' if e.doc.get('captureKind')=='hooked-existing-session' else 'This input is not certified clean native evidence. Review image layout, capture provenance and ownership separately.'
 lines+=['','A passed code prefix does not verify an object layout, SDK/schema, vtable owner, dynamic asset, callback lifecycle or live behavior.',ownership_note+' Module containment is labelled separately and never substitutes for exact ownership.','Known wrapper normalization succeeds only through the existing exact production contract with all supporting ranges present. Missing wrapper evidence remains a failure, not stock code.','Relocation suggestions are never substituted into fixed-address validation. Run current BTF UI production fixture tests separately, and capture new-build dynamic assets before claiming UI compatibility.','',json.dumps(report['performance'])]
 (output/'report.txt').write_text('\n'.join(lines)+'\n',encoding='utf8')
 print(json.dumps(dict(overall=report['overall'],features=dependencies,report=str(output/'report.txt'),performance=report['performance']),indent=2))
 return report

def main():
 p=argparse.ArgumentParser(description=__doc__);sub=p.add_subparsers(dest='action',required=True)
 q=sub.add_parser('build-tools');q.add_argument('--with-ui',action='store_true')
 q=sub.add_parser('registry');q.add_argument('--output',required=True)
 q=sub.add_parser('capture');q.add_argument('--game-exe',required=True);q.add_argument('--mmc',required=True);q.add_argument('--pid',type=int);q.add_argument('--label',required=True);q.add_argument('--scene',default='Not observed; identify scene manually');q.add_argument('--output',required=True)
 q=sub.add_parser('import-image');q.add_argument('--image',required=True);q.add_argument('--mapped-base',required=True);q.add_argument('--label',required=True);q.add_argument('--output',required=True)
 q=sub.add_parser('check');q.add_argument('--evidence',required=True);q.add_argument('--baseline');q.add_argument('--output',required=True);q.add_argument('--ui-fixtures')
 args=p.parse_args()
 if args.action=='build-tools':diagnostics.build(args.with_ui)
 elif args.action=='registry':put(args.output,registry())
 elif args.action=='capture':capture(args)
 elif args.action=='import-image':import_image(args)
 else:
  report=check(args)
  return 2 if report['overall']!='verified' else 0
if __name__=='__main__':sys.exit(main() or 0)
