"""Offline only: synthetic locator/evidence mutations and production probe checks."""
from pathlib import Path
import copy,hashlib,importlib.util,json,struct,subprocess,sys,tempfile,unittest,zlib
R=Path(__file__).resolve().parents[1];sys.path.insert(0,str(R/'Tools'))
import check_compatibility as c
from compatibility_locator import locate_leaf

class PreUpdateTests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):
  cls.reg=c.registry();cls.contract=next(x for x in cls.reg['contracts'] if x['id']=='btf.social.0')
 def evidence(self,folder,blocks,base=0x140000000):
  doc=dict(format=1,imageId='a'*64,mappedBase=base,label='synthetic',disk=dict(preferredBase=base),ranges=[])
  for i,(at,data) in enumerate(blocks):
   path=folder/(str(i)+'.zlib');path.write_bytes(zlib.compress(data));doc['ranges'].append(dict(rva=at,address=base+at,length=len(data),sha256=c.sha(data),blob=path.name,imageId=doc['imageId']))
  c.put(folder/'evidence.json',doc);return folder/'evidence.json'
 def test_source_registry_uses_all_four_probes(self):
  self.assertEqual(len({r['id'] for r in self.reg['contracts']}),len(self.reg['contracts']))
  self.assertEqual({r['module'] for r in self.reg['contracts']},set(c.MODULES.values()))
  self.assertEqual(sum(r['module']=='ExpandedPractice' for r in self.reg['contracts']),42)
  self.assertTrue(all(r['resolution']=='fixed-address' for r in self.reg['contracts']))
  self.assertTrue(self.reg['nonNativeRequirements']);self.assertTrue(self.reg['unclassifiedReferences'])
 def test_expected_changed_missing_fixed_contract(self):
  r=self.contract;native=bytes.fromhex(r['expectedHex']);base=0x140000000
  for n in range(len(native)):
   data=bytearray(native);data[n]^=1
   payload=dict(imageBase=base,ids=[r['id']],ranges=[dict(address=base+r['rva'],hex=data.hex())])
   result,_=c.child_probe('NativeProbe.exe',payload);self.assertEqual(result[0]['state'],'changed')
  for base in [0x140000000,0x180000000,0x7ff600000000]:
   payload=dict(imageBase=base,ids=[r['id']],ranges=[dict(address=base+r['rva'],hex=native.hex())]);self.assertEqual(c.child_probe('NativeProbe.exe',payload)[0][0]['state'],'verified')
   payload['ranges'][0]['hex']=native[:-1].hex();self.assertEqual(c.child_probe('NativeProbe.exe',payload)[0][0]['state'],'unavailable')
 def test_same_line_contracts_have_independent_delivery_results(self):
  groups={}
  for r in self.reg['contracts']:
   if r['id'].startswith('gda.inline.'):groups.setdefault(r['source'],[]).append(r)
  pair=next(rows[:2] for rows in groups.values() if len(rows)>1 and rows[0]['rva']!=rows[1]['rva'])
  first,second=pair;base=0x140000000;bad=bytearray.fromhex(second['expectedHex']);bad[0]^=1
  payload=dict(imageBase=base,ids=[r['id'] for r in pair],ranges=[dict(address=base+first['rva'],hex=first['expectedHex']),dict(address=base+second['rva'],hex=bad.hex())])
  rows,_=c.child_probe('NativeProbe.exe',payload);states={r['id']:r['state'] for r in rows}
  self.assertEqual(len(states),2);self.assertEqual(states[first['id']],'verified');self.assertEqual(states[second['id']],'changed')
 def test_unknown_hook_never_stock(self):
  r=self.contract;b=bytes.fromhex(r['expectedHex']);hook=b'\xff\x25\0\0\0\0'+struct.pack('<Q',0x70002000)+b[14:]
  result,_=c.child_probe('NativeProbe.exe',dict(imageBase=0x140000000,ids=[r['id']],ranges=[dict(address=0x140000000+r['rva'],hex=hook.hex())]))
  self.assertEqual(result[0]['state'],'changed');self.assertFalse(result[0]['knownOwnershipNormalized'])
  self.assertEqual(c.changed_state(hook,b),'conflicting_unknown_ownership')
 def test_managed_real_production_regions(self):
  old=c.Evidence(R/'Build/PreUpdate/DynastyHub-20261117/evidence.json')
  for module in ['ExtraSettings','ExpandedPractice']:
   rows=[r for r in self.reg['contracts'] if r['module']==module]
   result,_=c.child_probe('ManagedProbe.exe',old.payload([r['id'] for r in rows]));byid={r['id']:r['state'] for r in result}
   self.assertEqual(len(result),len(rows));self.assertIn('verified',byid.values())
  self.assertFalse(hasattr(old,'write'))
 def test_malformed_evidence_never_silently_filled(self):
  root=R/'Build/PreUpdate/TestData';root.mkdir(exist_ok=True)
  for mutation in ['mixed-identity','bad-base','truncated','bad-hash','outside-path','overlap','range-budget']:
   with self.subTest(mutation=mutation),tempfile.TemporaryDirectory(dir=root) as folder:
    f=Path(folder);p=self.evidence(f,[(0x1000,b'abc'),(0x1002,b'cde')]);doc=c.load(p)
    if mutation=='mixed-identity':doc['ranges'][0]['imageId']='b'*64
    elif mutation=='bad-base':doc['mappedBase']+=0x100000
    elif mutation=='truncated':(f/'0.zlib').write_bytes((f/'0.zlib').read_bytes()[:-2])
    elif mutation=='bad-hash':doc['ranges'][0]['sha256']='0'*64
    elif mutation=='outside-path':doc['ranges'][0]['blob']='../secret.zlib'
    elif mutation=='overlap':(f/'1.zlib').write_bytes(zlib.compress(b'Xde'));doc['ranges'][1]['sha256']=c.sha(b'Xde')
    else:doc['ranges']*=3000
    c.put(p,doc)
    with self.assertRaises(ValueError):c.Evidence(p)
 def test_supported_overlap_is_not_new_occupancy_or_new_data(self):
  root=R/'Build/PreUpdate/TestData';root.mkdir(exist_ok=True)
  with tempfile.TemporaryDirectory(dir=root) as folder:
   p=self.evidence(Path(folder),[(100,b'abcdef'),(102,b'cde')]);e=c.Evidence(p);self.assertEqual(e.read(101,4),b'bcde');self.assertIsNone(e.read(99,4));self.assertIsNone(e.read(104,4))
 def test_no_address_cache_accepts_source_or_tool_drift(self):
  original=c.filehash
  try:
   c.filehash=lambda p:'0'*64
   with self.assertRaises(ValueError):c.tool_proof()
  finally:c.filehash=original
  c.tool_proof()
 def test_locator_instruction_and_target_contract(self):
  descriptor=b'verified-target!';self.assertEqual(len(descriptor),16)
  def run(code,rva=0x1000,target=0x3000,expected=0x1000,**kwargs):
   sections=[dict(rva=rva,size=len(code),kind='code'),dict(rva=0x3000,size=0x1000,kind='descriptor')]
   return locate_leaf(code,rva,expected,sections,lambda at,n:descriptor if at==target and n==16 else None,c.sha(descriptor),**kwargs)
  def code(site,target):return b'\x48\x8b\x05'+struct.pack('<i',target-site-7)+b'\xc3'
  self.assertEqual(run(code(0x1000,0x3000))['status'],'verified_expected_site')
  self.assertEqual(run(code(0x1200,0x3100),rva=0x1200,target=0x3100)['status'],'uniquely_relocated_fully_validated')
  self.assertEqual(run(b'\x90'*8)['status'],'missing')
  self.assertEqual(run(code(0x1000,0x3000)*2)['status'],'ambiguous')
  for offset in [0,1,2,7]:
   b=bytearray(code(0x1000,0x3000));b[offset]^=1;self.assertEqual(run(b)['status'],'missing')
  self.assertEqual(run(code(0x1000,0x3000)[:-1])['status'],'missing')
  self.assertEqual(run(code(0x1000,0x5000))['status'],'contract_changed')
  self.assertEqual(run(code(0x1000,0x3000),patch_span=14)['status'],'contract_changed')
  self.assertEqual(run(code(0x1000,0x3000),abi='different')['status'],'contract_changed')
  result=locate_leaf(code(0x1000,0x3000),0x1000,0x1000,[dict(rva=0x1000,size=8,kind='code'),dict(rva=0x3000,size=16,kind='descriptor')],lambda at,n:b'altered-layout!!',c.sha(descriptor))
  self.assertEqual(result['status'],'contract_changed')
 def test_offline_check_does_not_use_capture_or_process(self):
  import inspect
  source=inspect.getsource(c.check)
  for forbidden in ['ReadOnlyProcess(','OpenProcess(','capture(','system_metadata(']:self.assertNotIn(forbidden,source)
  self.assertNotIn('DllImport',(c.diagnostics.OUT/'ManagedProbe.cs').read_text())
  self.assertNotIn('WriteProcessMemory',(c.diagnostics.OUT/'NativeProbe.cpp').read_text())
 def test_partial_result_is_not_success_exit_or_approval(self):
  p=subprocess.run([sys.executable,str(R/'Tools/check_compatibility.py'),'check','--evidence',str(R/'Build/PreUpdate/OldDisk-20261117/evidence.json'),'--output',str(R/'Build/PreUpdate/TestPartial')],capture_output=True,text=True)
  self.assertEqual(p.returncode,2)
  report=c.load(R/'Build/PreUpdate/TestPartial/report.json');self.assertEqual(report['overall'],'partial_not_certified');self.assertFalse(report['postUpdateSupportCertified'])
  self.assertTrue(all(r['status']=='evidence_unavailable' for r in report['results']))
 def test_historical_native_reference_all_inventoried_checks(self):
  old=c.Evidence(R/'Build/PreUpdate/HistoricalOct29/evidence.json')
  for tool in ['NativeProbe.exe','ManagedProbe.exe']:
   rows=[r for r in self.reg['contracts'] if r['provider']==tool]
   result,_=c.child_probe(tool,old.payload([r['id'] for r in rows]))
   self.assertEqual(len(result),len(rows));self.assertTrue(all(r['state']=='verified' for r in result))
  self.assertFalse(old.doc['cleanNativeEvidence'])

if __name__=='__main__':
 result=unittest.TextTestRunner(verbosity=2).run(unittest.defaultTestLoader.loadTestsFromTestCase(PreUpdateTests))
 c.put(R/'Build/PreUpdate/focused-test-results.json',dict(tests=result.testsRun,failures=len(result.failures),errors=len(result.errors),success=result.wasSuccessful(),scope='Offline production-kernel checks plus synthetic mutation/locator/evidence tests; no game changes'))
 sys.exit(not result.wasSuccessful())
