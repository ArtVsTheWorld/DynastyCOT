"""Bounded offline locator proof, never a production address override.

This deliberately recognizes ONE complete Win64 leaf instruction sequence:
MOV RAX,[RIP+disp32]; RET. Only disp32 is wildcarded. Exactly one candidate, the
declared code/data sections, read-only ABI/zero patch span and an independently
supplied target-descriptor fingerprint are all required. Object-pointer globals
cannot use this descriptor rule; they need a reviewed vtable/layout contract.
The existing BTF UI discovery remains the production relocation demonstration.
"""
import hashlib,struct

def locate_leaf(code,code_rva,expected_rva,sections,target_read,target_sha256,abi='win64:noargs->pointer',patch_span=0):
 if len(code)>8*1024*1024:raise ValueError('Bounded locator scan exceeded')
 if abi!='win64:noargs->pointer' or patch_span!=0:return dict(status='contract_changed',reason='Unsupported ABI or patch span')
 matches=[]
 for i in range(max(0,len(code)-7)):
  if code[i:i+3]==b'\x48\x8b\x05' and code[i+7]==0xc3:matches.append(code_rva+i)
 if not matches:return dict(status='missing',reason='No complete instruction candidate in supplied code region')
 if len(matches)!=1:return dict(status='ambiguous',matches=matches)
 rva=matches[0];off=rva-code_rva;target=rva+7+struct.unpack_from('<i',code,off+3)[0]
 def section(at,n):return next((s for s in sections if s['rva']<=at and at+n<=s['rva']+s['size']),None)
 cs=section(rva,8);ds=section(target,16)
 if not cs or cs['kind']!='code' or not ds or ds['kind']!='descriptor':return dict(status='contract_changed',candidate=rva,reason='Instruction/target section contract changed')
 data=target_read(target,16)
 if data is None:return dict(status='evidence_unavailable',candidate=rva,target=target)
 if hashlib.sha256(data).hexdigest()!=target_sha256:return dict(status='contract_changed',candidate=rva,target=target,reason='Target descriptor contract changed')
 return dict(status='verified_expected_site' if rva==expected_rva else 'uniquely_relocated_fully_validated',candidate=rva,target=target,scope='Only this offline synthetic leaf/descriptor contract. Not a COT runtime override or whole-feature approval.')
