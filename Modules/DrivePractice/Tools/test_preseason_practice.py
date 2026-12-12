"""Execute the production availability gate in this process only.

Requires private read-only binding evidence and PreseasonPracticeChecks exports.
Never opens or modifies the game. Native expression construction is a recording
double; the production gate, saved stack, proof and original call/return path run
as x64 code. Expression semantics are checked separately by the managed suite.
"""
import argparse
import ctypes as c
import json
import hashlib
from pathlib import Path
import struct


def main():
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--fixtures',type=Path,required=True)
    folder=ap.parse_args().fixtures
    k=c.WinDLL('kernel32',use_last_error=True)
    k.VirtualAlloc.argtypes=[c.c_void_p,c.c_size_t,c.c_uint,c.c_uint];k.VirtualAlloc.restype=c.c_void_p
    k.VirtualFree.argtypes=[c.c_void_p,c.c_size_t,c.c_uint]
    B=0x140000000;D=0x200000000;C=0x180000000;S=D+4096;M=0x50000000
    pages=set();checks=0
    def put(at,blob):
        blob=bytes(blob)
        for page in range(at&~0xffff,((at+len(blob)-1)&~0xffff)+0x10000,0x10000):
            if page not in pages:
                if k.VirtualAlloc(page,0x10000,0x3000,0x40)!=page:raise c.WinError(c.get_last_error())
                pages.add(page)
        c.memmove(at,blob,len(blob))
    def q(at,v):put(at,struct.pack('<Q',v&0xffffffffffffffff))
    def i(at,v):put(at,struct.pack('<I',v&0xffffffff))
    def uq(at):return c.c_uint64.from_address(at).value
    def check(ok,label):
        nonlocal checks
        if not ok:raise AssertionError(label+'; gate stage='+str(c.c_uint32.from_address(D+44).value)+' matches='+str(c.c_uint32.from_address(D+40).value))
        checks+=1
    try:
        binding=(folder/'live-binding.bin').read_bytes();interface,context,parent,count,shadow=struct.unpack_from('<5Q',binding)
        assert 0<count<=384 and shadow==S+0x1a00
        shadow=D+0x10000
        proof=[struct.unpack_from('<QQ',binding,64+n*16) for n in range(count)]
        for at,value in proof:q(at,value)
        put(D,bytes(4096));put(S,binding);i(D,1);q(D+8,S);q(D+48,shadow);q(D+56,shadow+640);put(shadow,(folder/'preseason-template.bin').read_bytes());i(B+0xf410dd0,3);i(B+0xf56fe88,71)
        put(C,(folder/'preseason-gate.bin').read_bytes())
        # Original CALL records exactly the inputs it receives, then returns
        # its native context pointer. Neither the row nor the shadow is owned.
        record=bytes.fromhex('48b8')+struct.pack('<Q',M)
        for op,offset in [('488910',0),('488948',8),('4c8940',16),('4c8948',24),('488958',32),('4c8958',40)]:
            record+=bytes.fromhex(op)+(bytes([offset]) if offset else b'')
        record+=bytes.fromhex('488960309c8f4038488bc1c3')
        put(B+0x8069440,record);put(B+0x806d0e6,b'\xc3')
        # Call into an interior boundary with the same native stack alignment.
        wrapper=bytes.fromhex('5355565741544155415641574881ec20040000')
        for op,value in [('48bb',interface),('49b8',0x12345678),('49b9',0x87654321),('49bb',0x12121212),('48b8',C)]:wrapper+=bytes.fromhex(op)+struct.pack('<Q',value)
        wrapper+=bytes.fromhex('ffd04881c420040000415f415e415d415c5f5e5d5bc3')
        put(M+4096,wrapper);put(M,bytes(64));run=c.CFUNCTYPE(c.c_uint64)(M+4096)
        def invoke(expected):
            result=run();check(uq(M)==expected,'Only the native vector argument changes when authorized')
            check(result==uq(M+8),'Native constructor return path preserved')
            check(uq(M+16)==0x12345678 and uq(M+24)==0x87654321,'Original R8/R9 preserved')
            check(uq(M+32)==interface and uq(M+40)==0x12121212,'Original RBX/R11 preserved')
            check(uq(M+8)==uq(M+48)+0x30,'LEA uses original native stack before save/CALL')
            check(uq(M+48)%16==8,'Native constructor call stack alignment')
        original=interface-0x38
        row=interface-0x68;table=uq(row+16);desc=uq(table+8);name=uq(desc+24);code=uq(row+56);locals_=uq(row+72)
        q(desc,B+0xbd1ae90)
        invoke(shadow)
        protected=[row,row+24,row+104,table,table+16,table+8,desc,desc+24,name,row+64,row+80,locals_]+[code+n for n in range(0,528,8)]
        for at in protected:
            value=uq(at);q(at,value^1);invoke(original);q(at,value)
        for mode in [0,1,2,4,14,0xffffffff]:i(B+0xf410dd0,mode);invoke(original)
        i(B+0xf410dd0,3)
        for league in [0,0xffffffff]:i(B+0xf56fe88,league);invoke(original)
        i(B+0xf56fe88,71)
        i(D,0);invoke(original);i(D,1)
        q(D+8,0);invoke(shadow);q(D+8,S)
        # A newly leased row works before the worker publishes a generation.
        q(S,interface+8);invoke(shadow);q(S,interface)
        invoke(shadow)
        for offset in [row+68,row+84]:
            previous=c.c_uint32.from_address(offset).value
            for padding in [0,1,0xdeadbeef,0xffffffff]:i(offset,padding);invoke(shadow)
            i(offset,previous)
        # Availability may run while the loaded career is still entering its
        # hub. All owner/database/scope guards remain required in that phase.
        manager=uq(B+0xfa6c3f8);put(manager+0x7b1,b'\0');invoke(shadow);put(manager+0x7b1,b'\1')
        for at,value in proof:check(uq(at)==value,'Shared owner/schema/script words remain unchanged')
        check(c.string_at(uq(shadow+8),528)==(folder/'preseason-patched.bin').read_bytes(),'Private code remains immutable')
        # Execute the complete verified native constructor as well: one bool
        # local fits its inline vector, so this path needs no allocator stubs.
        native=(folder/'native-8063be0.bin').read_bytes()[:621]
        assert hashlib.sha256(native).hexdigest()=='cd15216060bc91caf71197968d0c41f31b81d216da659e5229221287afabd33b'
        put(B+0x8069440,native)
        put(B+0x806d0e6,bytes.fromhex('48ba')+struct.pack('<Q',M)+bytes.fromhex('488902488b0848894a08488b481048894a10c3'))
        run()
        check(uq(M+8)==shadow,'Real native constructor borrows the exact private header')
        check(c.c_uint32.from_address(uq(M+16)).value==1,'Native bool local is materialized in invocation-owned storage')
        check(uq(M+16)!=uq(shadow+24),'Native local storage does not alias the private initial value')
        check(c.string_at(shadow,8192)==(folder/'preseason-template.bin').read_bytes(),'Real constructor leaves the private input intact')
        result=dict(checks=checks,proofWords=count,kind='isolated native execution with recording constructor; no game access',passed=True)
        (folder/'native-verification.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result))
    finally:
        for page in pages:k.VirtualFree(page,0,0x8000)


if __name__=='__main__':main()
