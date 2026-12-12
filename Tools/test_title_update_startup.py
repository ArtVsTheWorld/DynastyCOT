"""Compare actual startup contracts with a supplied private PE, without game access."""
from pathlib import Path
import argparse,hashlib,json,re,struct

R=Path(__file__).resolve().parents[1]
class PE:
 def __init__(self,path):
  self.d=Path(path).read_bytes();header=struct.unpack_from('<I',self.d,60)[0];assert self.d[header:header+4]==b'PE\0\0'
  count=struct.unpack_from('<H',self.d,header+6)[0];opt=struct.unpack_from('<H',self.d,header+20)[0];self.sections=[]
  for i in range(count):
   at=header+24+opt+i*40;size,rva,raw,offset=struct.unpack_from('<IIII',self.d,at+8);self.sections.append((rva,raw,offset))
 def off(self,rva):
  for start,size,offset in self.sections:
   if start<=rva<start+size:return offset+rva-start
  raise ValueError('RVA is outside file sections: '+hex(rva))

def audit(image):
 pe=PE(image);checks=[]
 def check(name,rva,expected):
  actual=pe.d[pe.off(rva):pe.off(rva)+len(expected)]
  checks.append(dict(name=name,rva=hex(rva),passed=actual==expected,expected=expected.hex(),actual=actual.hex()))
 source=(R/'Modules/DynastyEnhancer/Source/PlayingTimeGates.h').read_text()
 rows=re.findall(r'\{"([^"]+)",(0x[\da-f]+),(0x[\da-f]+),(0x[\da-f]+),\{([^}]+)\}',source)
 assert len(rows)==8,'Playing-time startup inventory incomplete'
 for name,vt,slot,rva,body in rows:
  data=bytes(int(x,16) for x in re.findall(r'0x([\da-f]+)',body));assert len(data)==32
  check('BTF '+name+' body',int(rva,16),data)
  check('BTF '+name+' slot',int(vt,16)+int(slot,16),struct.pack('<Q',0x140000000+int(rva,16)))
 folder=R/'Modules/ExtraDynastySettings/Shared/Clock'
 source=(folder/'GameLayouts.cs').read_text();start=source.index('new Layout("December 11, 2026 private update"');end=source.index('new Layout("November',start);current=source[start:end]
 mapping={int(a,16):int(b,16) for a,b in re.findall(r'\{\s*(0x[\da-f]+),\s*(0x[\da-f]+)\s*\}',current)}
 clock=(folder/'DynastyPlayClockAction.cs').read_text()
 for field,key in [('ListOriginal',0x79a7a9c),('WriterOriginal',0x79b5d53)]:
  expected=bytes.fromhex(re.search(field+r' = Hex\("([\da-f]+)"\)',clock)[1]);check('Extra startup '+field,mapping[key],expected)
 runtime=bytes.fromhex(re.search(r'\}, Hex\("([\da-f]+)"\), new Dictionary',current)[1]);check('Extra startup RuntimeOriginal',mapping[0x35e7592],runtime)
 # Complete regions are separate from the short entry/replay bytes above:
 # a region hash passing does not prove the layout selector can accept it.
 for name,rva,size,digest in re.findall(r'new Region\("([^"]+)",\s*(0x[\da-f]+),\s*(0x[\da-f]+),\s*"([\da-f]+)"\)',current):
  rva=int(rva,16);size=int(size,16);actual=pe.d[pe.off(rva):pe.off(rva)+size]
  checks.append(dict(name='Extra complete '+name,rva=hex(rva),passed=hashlib.sha256(actual).hexdigest()==digest))
 for field,key in [('EnumOriginal',0x5d01d50),('DurationOriginal',0x5d0e2e0)]:
  data=bytes.fromhex(re.search(field+r' = Hex\("([\da-f]+)"\)',clock)[1]);check('Extra restore '+field,mapping[key],data)
 data=bytes.fromhex(re.search(r'CpuOriginal = Hex\("([\da-f]+)"\)',(folder/'ExtendedClock.cs').read_text())[1]);check('Extra restore CPU',mapping[0x360d0b0],data)
 check('Extra profile metadata',mapping[0xb67e30c],bytes.fromhex('00236cbe0100000020000000'))
 gda=R/'Modules/GamedayAtmosphere/Source';bindings={a:int(b,16) for a,b in re.findall(r'\b(\w+)=(0x[\da-f]+)',(gda/'GameBindings.h').read_text())}
 body=re.search(r'Prefix=\{([^}]+)\}',(gda/'ReplayUpdateHook.h').read_text())[1];prefix=bytes(int(v,16) for v in re.findall(r'0x([\da-f]+)',body));assert len(prefix)==17
 check('GDA replay update entry',bindings['ReplayUpdate'],prefix)
 checks.append(dict(name='GDA replay entry loads the validated manager global',passed=bindings['ReplayUpdate']+17+struct.unpack_from('<i',prefix,13)[0]==bindings['ReplayManager']))
 return dict(passed=sum(x['passed'] for x in checks),failed=sum(not x['passed'] for x in checks),checks=checks,gameAccess=False,scope='production startup entries, vtable pairs, full clock regions and restoration bytes; no hook installation')

if __name__=='__main__':
 p=argparse.ArgumentParser(description=__doc__);p.add_argument('image',type=Path);p.add_argument('output',type=Path);a=p.parse_args();result=audit(a.image);a.output.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items() if k!='checks'}));assert result['failed']==0,[x for x in result['checks'] if not x['passed']]
