"""Build file-only diagnostic kernels from current production validation code.

No module entry points, hook installers, game handle or injector are linked.
The generated C# test seam selects one Region for the unchanged Practice Verify
body. Clock layout tables/Hash and GDA bytes() are extracted verbatim, not learned
from a process. BTF uses its compiled production tables and exact shared ownership
normalizer. Generated files and executable tools stay private under Build.
"""
from pathlib import Path
import hashlib,json,re,subprocess,sys
R=Path(__file__).resolve().parents[1]
OUT=R/'Build/PreUpdate/Tools'
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def block(text,marker):
 start=text.index(marker);begin=text.index('{',start);depth=0;quoted=None;escape=False;line=False;comment=False;i=begin
 while i<len(text):
  c=text[i];n=text[i:i+2]
  if line:
   if c=='\n':line=False
  elif comment:
   if n=='*/':comment=False;i+=1
  elif quoted:
   if escape:escape=False
   elif c=='\\':escape=True
   elif c==quoted:quoted=None
  elif n=='//':line=True;i+=1
  elif n=='/*':comment=True;i+=1
  elif c in ['"',"'"]:quoted=c
  elif c=='{':depth+=1
  elif c=='}':
   depth-=1
   if depth==0:return text[start:i+1]
  i+=1
 raise ValueError('Unbalanced source block '+marker)

def build(with_ui=False):
 OUT.mkdir(parents=True,exist_ok=True)
 gda=R/'Modules/GamedayAtmosphere/Source/NativeRuntime.cpp';source=gda.read_text()
 # Only named image-relative constants/literal offsets are admitted by this
 # exporter. Local variables, dynamic object fields and unsupported expressions
 # stay in the inventory as gaps rather than guessed addresses.
 rows=[]
 for m in re.finditer(r'\b(requiredBytes|bytes)\(([^,\n]+),\{([^}]+)\}\)',source):
  expression=m[2].strip()
  if not re.fullmatch(r'(?:0x[\da-fA-F]+|attendance::bindings::\w+)(?:\+0x[\da-fA-F]+)?',expression):continue
  line=source.count('\n',0,m.start())+1
  rows.append(f'add("gda.inline.{line}.{m.start()}","GamedayAtmosphere",{expression},std::vector<unsigned char>{{{m[3]}}},"{gda.relative_to(R).as_posix()}:{line}");')
 # Preserve reviewed cleanEntry implementations; turnout headers contain many
 # unrelated live APIs, so only their constexpr declarations are extracted.
 turnout=R/'Modules/GamedayAtmosphere/Source/NativeStartingAttendance.h';ts=turnout.read_text()
 declarations=ts[ts.index('inline constexpr A Formula='):ts.index('struct Api')]
 clean=block(source,'std::vector<unsigned char> cleanEntry(')
 cleanrows=[]
 for m in re.finditer(r'if\(rva==([^\)]+)\)return',clean):
  e=m[1];cleanrows.append(f'add("gda.entry.{len(cleanrows)}","GamedayAtmosphere",{e},cleanEntry({e}),"{gda.relative_to(R).as_posix()}:cleanEntry");')
 pointerrows=[]
 expression=r'(?:0x[\da-fA-F]+|attendance::bindings::\w+)(?:\+0x[\da-fA-F]+)?'
 for m in re.finditer(r'at<A>\(image\+('+expression+r')\)==image\+('+expression+r')',source):
  line=source.count('\n',0,m.start())+1
  pointerrows.append(f'pointer("gda.vtable.{line}.{len(pointerrows)}","GamedayAtmosphere",{m[1]},{m[2]},"{gda.relative_to(R).as_posix()}:{line}");')
 for filename in ['NativeSocialMedia.cpp','AnalyticsNative.h']:
  p=R/'Modules/DynastyEnhancer/Source'/filename;s=p.read_text()
  for m in re.finditer(r'\{(0x[\da-f]+),(0x[\da-f]+),(0x[\da-f]+),reinterpret_cast<void\*>',s):
   pointerrows.append(f'pointer("btf.vtable.{len(pointerrows)}","BeyondTheField",{m[1]}+{m[2]},{m[3]},"{p.relative_to(R).as_posix()}");')
 # Recruiting preflight checks these provider bodies in addition to the
 # exported UI-value setters. Keep the complete pointer/body pair in the
 # same read-only inventory so relocation checks cover actual startup.
 fog=R/'Modules/DynastyEnhancer/Source/RecruitingFog.cpp'
 fog_text=fog.read_text()
 fog_source=fog.relative_to(R).as_posix()
 bindings={name:int(value,16) for name,value in re.findall(r'\b(\w+)=(0x[\da-f]+)',fog_text)}
 providers=[]
 provider_row=r'\{(0x[\da-f]+),(0x[\da-f]+),(0x[\da-f]+),"([\da-f]{64})",playerfog::Surface::(\w+)\}'
 for table,slot,rva,prefix,surface in re.findall(provider_row,fog_text):
  providers.append((int(table,16)+int(slot,16),int(rva,16),prefix,surface))
 map_table=re.search(r'base\+(0x[\da-f]+)\+binding.slot,&current,8',fog_text)
 for slot,rva,prefix,_ in re.findall(r'\{(0x[\da-f]+),(0x[\da-f]+),"([\da-f]{64})","(overall|Overall)"\}',fog_text):
  providers.append((int(map_table[1],16)+int(slot,16),int(rva,16),prefix,'Card map'))
 roster_row=r'\{(\w+),(0x[\da-f]+),(\w+),"([\da-f]{64})",reinterpret_cast<void\*>'
 for table,slot,rva,prefix in re.findall(roster_row,fog_text):
  providers.append((bindings[table]+int(slot,16),bindings[rva],prefix,'Roster'))
 if not providers or len({s for s,_,_,_ in providers})!=len(providers):
  raise ValueError("Recruiting provider inventory incomplete or ambiguous")
 for index,(slot,rva,prefix,_) in enumerate(providers):
  data=','.join('0x'+prefix[i:i+2] for i in range(0,len(prefix),2))
  rows.append(f'add("btf.recruiting.provider.{index}","BeyondTheField",{rva:#x},std::vector<unsigned char>{{{data}}},"{fog_source}");')
  pointerrows.append(f'pointer("btf.vtable.provider.{index}","BeyondTheField",{slot:#x},{rva:#x},"{fog_source}");')
 cpp='''#include <cstdint>
#include <cstring>
#include <vector>
#include <map>
#include <iostream>
#include <fstream>
#include "json.hpp"
#include "CurrentBindings.h"
#include "RecruitingUiGates.h"
#include "PlayingTimeGates.h"
#include "AnalyticsGates.h"
#include "GameBindings.h"
#include "ReplayUpdateHook.h"
#include "PracticeTextSetter.generated.h"
using A=uintptr_t;using Json=nlohmann::json;
namespace attendance::turnout::native {using A=uintptr_t;
'''+declarations+'\n}\n'+clean+'''
static A image=0;static std::map<A,std::vector<unsigned char>> ranges;
bool read(A at,void* out,size_t n){auto p=ranges.upper_bound(at);if(p==ranges.begin())return false;--p;
 if(at<p->first||at-p->first>p->second.size()||n>p->second.size()-(at-p->first))return false;
 memcpy(out,p->second.data()+at-p->first,n);return true;}
'''+block(source,'bool bytes(A rva,const std::vector<unsigned char>& expected){')+'''
std::vector<unsigned char> unhex(const std::string& s){if(s.size()%2)throw std::runtime_error("Odd hex");std::vector<unsigned char> b;for(size_t i=0;i<s.size();i+=2)b.push_back(static_cast<unsigned char>(std::stoul(s.substr(i,2),nullptr,16)));return b;}
std::string hex(const std::vector<unsigned char>& b){static const char* h="0123456789abcdef";std::string s;for(auto c:b){s+=h[c>>4];s+=h[c&15];}return s;}
int main(int argc,char**){try{Json contracts=Json::array();auto add=[&](const std::string& id,const std::string& module,A rva,const auto& data,const std::string& source){contracts.push_back({{"id",id},{"module",module},{"rva",rva},{"expectedHex",hex(std::vector<unsigned char>(data.begin(),data.end()))},{"source",source}});};
unsigned i=0;for(const auto& g:socialGates)add("btf.social."+std::to_string(i++),"BeyondTheField",g.rva,g.bytes,"Modules/DynastyEnhancer/Source/CurrentBindings.h");
add("gda.replay-update","GamedayAtmosphere",attendance::bindings::ReplayUpdate,attendance::replayhook::Prefix,"Modules/GamedayAtmosphere/Source/ReplayUpdateHook.h");
i=0;for(const auto& g:recruitingUiGates)add("btf.recruiting."+std::to_string(i++),"BeyondTheField",g.rva,g.bytes,"Modules/DynastyEnhancer/Source/RecruitingUiGates.h");
i=0;for(const auto& g:analyticsGates)add("btf.analytics."+std::to_string(i++),"BeyondTheField",g.rva,g.bytes,"Modules/DynastyEnhancer/Source/AnalyticsGates.h");
auto pointer=[&](const std::string& id,const std::string& module,A rva,A target,const std::string& source){contracts.push_back({{"id",id},{"module",module},{"rva",rva},{"targetRva",target},{"length",8},{"source",source}});};
for(const auto& g:playingTimeGates){add("btf.playing-time.body."+std::string(g.name),"BeyondTheField",g.rva,g.bytes,"Modules/DynastyEnhancer/Source/PlayingTimeGates.h");pointer("btf.playing-time.slot."+std::string(g.name),"BeyondTheField",g.vtable+g.slot,g.rva,"Modules/DynastyEnhancer/Source/PlayingTimeGates.h");}
'''+ '\n'.join(rows+cleanrows+pointerrows)+'''
if(argc==1){std::cout<<contracts.dump();return 0;}
Json input;std::cin>>input;image=input.at("imageBase").get<A>();for(const auto& r:input.at("ranges"))ranges[r.at("address").get<A>()]=unhex(r.at("hex").get<std::string>());
Json results=Json::array();for(const auto& requested:input.at("ids")){const auto id=requested.get<std::string>();const auto p=std::find_if(contracts.begin(),contracts.end(),[&](const auto& c){return c.at("id")==id;});if(p==contracts.end())throw std::runtime_error("Unknown production contract");
 const auto rva=p->at("rva").get<A>();auto expected=p->contains("targetRva")?std::vector<unsigned char>(8):unhex(p->at("expectedHex").get<std::string>());if(p->contains("targetRva")){const A target=image+p->at("targetRva").get<A>();memcpy(expected.data(),&target,8);}std::vector<unsigned char> got(expected.size());
 if(!read(image+rva,got.data(),got.size())){results.push_back({{"id",id},{"state","unavailable"}});continue;}
 bool normalized=false;if(id.rfind("btf.",0)==0&&got!=expected)normalized=cotcompat::practice::normalize(image,rva,got.data(),expected.data(),got.size(),read);
 bool okay=id.rfind("gda.",0)==0?bytes(rva,expected):got==expected;
 results.push_back({{"id",id},{"state",okay?"verified":"changed"},{"knownOwnershipNormalized",normalized}});
}std::cout<<results.dump();return 0;}catch(const std::exception& e){std::cerr<<e.what();return 1;}}
'''
 # std::array and built-in arrays both retain the production byte lengths.
 cpp=cpp.replace('g.bytes,"Modules','std::vector<unsigned char>(std::begin(g.bytes),std::end(g.bytes)),"Modules')
 cpp=cpp.replace('>> ranges;','>> probeRanges;').replace('p=ranges.','p=probeRanges.').replace('p==ranges.','p==probeRanges.').replace('))ranges[','))probeRanges[')
 (OUT/'NativeProbe.cpp').write_text(cpp,encoding='utf8')
 settings=R/'Modules/ExtraDynastySettings/Shared/Clock/DynastyPlayClockAction.cs'
 clock=settings.read_text();layout=R/'Modules/ExtraDynastySettings/Shared/Clock/GameLayouts.cs'
 practice=R/'Modules/DrivePractice/Plugin/NativeCompatibility.cs';controller=R/'Modules/DrivePractice/Plugin/DynastyControllerCompatibility.cs'
 ps=practice.read_text().replace('using File = Ace.DynastyCOT.StorageFile;','using File = System.IO.File;')
 seam='internal static Region[] Selected;\n'
 ps=ps.replace('internal static void Verify(',seam+'internal static void Verify(',1).replace('foreach(var region in Regions)','foreach(var region in Selected)')
 assert ps.count('foreach(var region in Selected)')==1
 (OUT/'PracticeKernel.cs').write_text(ps,encoding='utf8')
 csharp='''using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;using System.Web.Script.Serialization;
namespace DynastyPlayClock {public sealed partial class DynastyPlayClockAction {
 private static Region[] Regions=new Region[0];private static byte[] RuntimeOriginal=new byte[0];
 private sealed class Region {public string Name,Hash;public long Rva;public int Length;public Region(string n,long r,int l,string h){Name=n;Rva=r;Length=l;Hash=h;}}
 private static byte[] Hex(string s){var b=new byte[s.Length/2];for(int i=0;i<b.Length;i++)b[i]=Convert.ToByte(s.Substring(i*2,2),16);return b;}
'''+block(clock,'private static string Hash(')+'''
 public static object[] Export(){var rows=new List<object>();foreach(var r in GetLayouts()[1].Regions)rows.Add(new {id="settings."+r.Rva.ToString("x"),module="ExtraSettings",rva=r.Rva,length=r.Length,sha256=r.Hash,source="Modules/ExtraDynastySettings/Shared/Clock/GameLayouts.cs",name=r.Name});return rows.ToArray();}
 private static byte[] ClockData;private static byte[] Read(IntPtr h,long at,int n){return ClockData.Length==n?(byte[])ClockData.Clone():null;}
 public static bool Check(long rva,byte[] data){var layout=GetLayouts()[1];var selected=new List<Region>();foreach(var r in layout.Regions)if(r.Rva==rva)selected.Add(r);if(selected.Count!=1)throw new Exception("Unknown clock region");ClockData=data;return CheckSelected(layout,selected)==null;}
 private static string CheckSelected(Layout layout,List<Region> selected){IntPtr h=IntPtr.Zero;long b=0;
 CLOCK_VERIFY_BODY
 return null;}
}}
class ManagedProbe {
 static byte[] Unhex(string s){var b=new byte[s.Length/2];for(int i=0;i<b.Length;i++)b[i]=Convert.ToByte(s.Substring(i*2,2),16);return b;}
 static int Main(string[] args){try{var json=new JavaScriptSerializer(){MaxJsonLength=16*1024*1024};
 if(args.Length==0){var rows=new List<object>(DynastyPlayClock.DynastyPlayClockAction.Export());foreach(var r in SituationalPractice.NativeCompatibility.Regions)rows.Add(new {id="practice."+r.Rva.ToString("x"),module="ExpandedPractice",rva=r.Rva,length=r.Length,sha256=r.Hash,source="Modules/DrivePractice/Plugin/NativeCompatibility.cs",name="Practice native region"});Console.Write(json.Serialize(rows));return 0;}
 var input=json.Deserialize<Dictionary<string,object>>(Console.In.ReadToEnd());long image=Convert.ToInt64(input["imageBase"]);var ranges=new SortedDictionary<long,byte[]>();foreach(Dictionary<string,object> item in (object[])input["ranges"])ranges[Convert.ToInt64(item["address"])]=Unhex((string)item["hex"]);
 Func<long,int,byte[]> read=(address,size)=>{foreach(var p in ranges)if(address>=p.Key&&address-p.Key<=p.Value.Length&&size<=p.Value.Length-(address-p.Key)){var b=new byte[size];Array.Copy(p.Value,address-p.Key,b,0,size);return b;}return null;};
 var results=new List<object>();foreach(string id in (object[])input["ids"]){long rva=Convert.ToInt64(id.Substring(id.IndexOf('.')+1),16);string state="changed",reason="";
 if(id.StartsWith("settings.")){foreach(var row in DynastyPlayClock.DynastyPlayClockAction.Export()){var d=json.Deserialize<Dictionary<string,object>>(json.Serialize(row));if(Convert.ToInt64(d["rva"])!=rva)continue;var b=read(image+rva,Convert.ToInt32(d["length"]));state=b==null?"unavailable":DynastyPlayClock.DynastyPlayClockAction.Check(rva,b)?"verified":"changed";}}
 else {bool found=false;foreach(var r in SituationalPractice.NativeCompatibility.Regions)if(r.Rva==rva){found=true;SituationalPractice.NativeCompatibility.Selected=new[]{r};try{SituationalPractice.NativeCompatibility.Verify(read,image);state="verified";}catch(Exception e){state=read(image+r.Rva,r.Length)==null?"unavailable":"changed";reason=e.Message;}break;}if(!found)throw new Exception("Unknown practice region");}
 results.Add(new {id=id,state=state,reason=reason});}Console.Write(json.Serialize(results));return 0;}catch(Exception e){Console.Error.Write(e);return 1;}}
}
'''
 csharp=csharp.replace('CLOCK_VERIFY_BODY',block(clock,'foreach (Region r in layout.Regions)').replace('foreach (Region r in layout.Regions)','foreach (Region r in selected)',1))
 csharp=csharp.replace('(object[])input["ranges"]','(System.Collections.IEnumerable)input["ranges"]').replace('(object[])input["ids"]','(System.Collections.IEnumerable)input["ids"]')
 (OUT/'ManagedProbe.cs').write_text(csharp,encoding='utf8')
 tc=json.loads((R/'Build/LongPathAudit/native-toolchain.json').read_text())
 cmd=[tc['cl'],'/nologo','/O2','/MT','/W4','/WX','/EHsc','/std:c++17','/utf-8',str(OUT/'NativeProbe.cpp')]
 for p in [R/'Modules/DynastyEnhancer/Source',R/'Modules/DynastyEnhancer/Vendor',R/'Modules/GamedayAtmosphere/Source',R/'Compatibility',*map(Path,tc['includes'])]:cmd+=['/I'+str(p)]
 cmd+=['/Fo'+str(OUT/'NativeProbe.obj'),'/Fe'+str(OUT/'NativeProbe.exe'),'/link',*['/LIBPATH:'+p for p in tc['libs']]]
 subprocess.run(cmd,cwd=OUT,check=True)
 subprocess.run([r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe','/nologo','/platform:x64','/warnaserror+','/optimize+','/reference:System.Web.Extensions.dll','/out:'+str(OUT/'ManagedProbe.exe'),str(OUT/'ManagedProbe.cs'),str(OUT/'PracticeKernel.cs'),str(controller),str(layout)],check=True)
 inputs=[gda,turnout,practice,controller,settings,layout,fog,R/'Compatibility/PracticeTextSetter.generated.h',R/'Modules/GamedayAtmosphere/Source/GameBindings.h',R/'Modules/GamedayAtmosphere/Source/ReplayUpdateHook.h',*[R/'Modules/DynastyEnhancer/Source'/n for n in ['CurrentBindings.h','RecruitingUiGates.h','PlayingTimeGates.h','AnalyticsGates.h','NativeSocialMedia.cpp','AnalyticsNative.h']],Path(__file__)]
 names=['NativeProbe.exe','ManagedProbe.exe']
 if with_ui:
  ui=R/'Modules/DynastyEnhancer/Tests/UiMethodDiscoveryTests.cpp';uicmd=cmd[:]
  uicmd=[str(ui) if x==str(OUT/'NativeProbe.cpp') else '/Fo'+str(OUT/'UiProbe.obj') if x.startswith('/Fo') else '/Fe'+str(OUT/'UiProbe.exe') if x.startswith('/Fe') else x for x in uicmd]
  subprocess.run(uicmd,cwd=OUT,check=True);names.append('UiProbe.exe');inputs.append(ui)
  inputs.extend(p for p in (R/'Modules/DynastyEnhancer/Source').glob('*.h'))
 proof=dict(sourceHashes={p.relative_to(R).as_posix():digest(p) for p in inputs},tools={n:digest(OUT/n) for n in names},generatedSources={n:digest(OUT/n) for n in ['NativeProbe.cpp','ManagedProbe.cs','PracticeKernel.cs']},clockKernel='Verbatim production region-verification loop, GetLayouts and Hash; only selected-region seam and file reader. No installation code.',practiceKernel='Production Verify with only the iterated Region array replaced by a test selection; original ownership normalizers.',nativeKernel='Compiled production BTF gate tables and Practice normalizer; verbatim GDA bytes and cleanEntry. No activation routines.')
 (OUT/'integrity.json').write_text(json.dumps(proof,indent=2)+'\n')
 return proof
if __name__=='__main__':build('--with-ui' in sys.argv)
