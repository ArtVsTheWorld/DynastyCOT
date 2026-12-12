"""Run production time transport and captured native property code locally only.

Schema/TLS lookups and mutable-reference access use controlled doubles. The
native setter, field resolution, typed assignment, night predicate and native launch-copy
source/publication windows are real
private verified bodies. No game handles, installation or process modification.
"""
import argparse
import ctypes as c
import json
from pathlib import Path
import struct


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--fixtures',type=Path,required=True)
    folder=parser.parse_args().fixtures
    k=c.WinDLL('kernel32',use_last_error=True);k.VirtualAlloc.argtypes=[c.c_void_p,c.c_size_t,c.c_uint,c.c_uint];k.VirtualAlloc.restype=c.c_void_p
    k.VirtualFree.argtypes=[c.c_void_p,c.c_size_t,c.c_uint]
    B=0x140000000;D=0x200000000;C=0x180000000;M=0x50000000;pages=set();checks=0
    def put(at,blob):
        blob=bytes(blob)
        for page in range(at&~0xffff,((at+len(blob)-1)&~0xffff)+0x10000,0x10000):
            if page not in pages:
                if k.VirtualAlloc(page,0x10000,0x3000,0x40)!=page:raise c.WinError(c.get_last_error())
                pages.add(page)
        c.memmove(at,blob,len(blob))
    def q(at,value):put(at,struct.pack('<Q',value))
    def i(at,value):put(at,struct.pack('<I',value&0xffffffff))
    def ui(at):return c.c_uint.from_address(at).value
    def check(ok,label):
        nonlocal checks
        if not ok:raise AssertionError(label)
        checks+=1
    def mix(value):
        value^=value>>16;value=value*0x7feb352d&0xffffffff;value^=value>>15;value=value*0x846ca68b&0xffffffff
        return value^(value>>16)
    def fallback(bucket):return 720 if bucket<3 else 930 if bucket<6 else 1080 if bucket<9 else 1200
    try:
        put(D,b'\0'*4096);put(C,(folder/'practice-time.bin').read_bytes());put(C+0x6000,(folder/'practice-time-final.bin').read_bytes());put(M,b'\0'*0x10000)
        adapter=M;manager=M+0x1000;career=M+0x2000;owner=M+0x3000;uiobj=M+0x4000;db=M+0x5000
        i(D,1);i(D+16,0x12345678);times=[720,930,1080,1200]
        for n,value in enumerate(times):i(D+128+n*4,value)
        i(B+0xd9fd898,-1);i(B+0xf410dd0,3);i(B+0xf56fe88,71);q(B+0xfa76350,adapter);q(adapter,B+0xbadc8f0);put(adapter+0x5c4,b'\1')
        q(B+0xf652ee0,0);q(B+0xf879850,0);q(B+0xfa6c3f8,manager);q(manager,B+0xbab6698);put(manager+0x7b1,b'\1')
        q(manager+0x460,owner);q(manager+0x468,career);q(manager+0x470,uiobj);q(career,B+0xbcf77f8);q(career+0x20,owner);q(career+0x238,db);q(uiobj,B+0xbd88208);q(db,B+0xbd1b078)
        service=M+0x6000;table=M+0x8000;name=M+0x9000;field=table+48;offset=0x68
        put(service,b'\0'*0x800);put(table,b'\0'*144);put(name,b'gameTimeOfDay\0')
        q(B+0xe2f82e8,service);q(service,B+0xb2ac370)
        for slot,target in [(8,0x249ab50),(0x60,0x2ab0400),(0x80,0x90ae550),(0x90,0x249ac80)]:q(B+0xb2ac370+slot,B+target)
        put(B+0xe3bf7e0,b'\0'*80);i(B+0xe3bf7e0,11);q(B+0xe3bf7e0+48,table);put(B+0xe3bf7e0+56,struct.pack('<H',3))
        put(B+0xe36b798,b'\0'*40);i(B+0xe36b798,19);i(B+0xe36b798+4,19)
        q(field,B+0xe36b798);q(field+8,name);i(field+32,0x9f4be400);put(field+40,struct.pack('<H',offset));put(service+offset,struct.pack('<H',975))
        q(table,B+0xe36b748);q(table+8,name+64);put(name+64,b'gamePracticeType\0');i(table+32,0x9f0d3900);put(table+40,struct.pack('<H',0x72));i(B+0xe36b748,17);put(service+0x72,b'\0');i(D+160,0x72);i(D+164,0);q(D+168,table);q(D+176,name+64)
        i(D+32,1);i(D+36,offset);q(D+40,field);q(D+48,table);i(D+56,3);i(D+60,1);q(D+88,name)
        for target in [0x90ae550,0x90ae290,0x90aed20,0x2ab0400,0x3d791a0]:put(B+target,(folder/('native-'+format(target,'x')+'.bin')).read_bytes())
        # Schema getter is normally initialized through TLS. The native field
        # and type layout are reproduced explicitly in this local arena.
        put(B+0x2aadc90,bytes.fromhex('48b8')+struct.pack('<Q',B+0xe3bf7e0)+b'\xc3')
        put(B+0x249ab50,bytes.fromhex('488b0148ff6060'));put(B+0x249ac80,bytes.fromhex('b001c3'))
        q(B+0xfcaeec8,B+0xe36b798)
        # Return the resolved writable field, clobbering all volatile XMMs to
        # verify that our interior callback preserves the native caller state.
        mutable=b''.join(bytes.fromhex('660fef')+bytes([0xc0+9*n]) for n in range(6))+bytes.fromhex('488b4110c3')
        put(B+0x2a6ba70,mutable)
        # Deliberately unusable shared key-wrapper: GDA owns it in game. Our
        # direct verified virtual API must never call or rewrite this entry.
        shared=b'\xcc'*15;put(B+0x90ae790,shared)
        getter=C+0x5000;q(B+0xb2ac370+0x68,getter)
        put(getter,bytes.fromhex('48b8')+struct.pack('<Q',D+36)+bytes.fromhex('8b0048ba')+struct.pack('<Q',service)+bytes.fromhex('4801d049894010b801000000c3'))
        night=c.CFUNCTYPE(c.c_uint,c.c_uint64,c.c_uint64)(B+0x3d791a0)
        def actual_time():return c.c_ushort.from_address(service+offset).value
        def is_night():night(0,D+0x700);return c.c_ubyte.from_address(D+0x700).value!=0
        # Emulate ONLY the reviewed native frame at the interior boundary.
        # The actual script caller must return to 0x7b09c11. RDI=receiver and
        # EBX=native practice type remain live throughout the original body.
        frame=C+0x2000
        load_simd=b''
        store_simd=b''
        for n in range(6):
            put(D+0x400+n*16,bytes([n+1])*16)
            load_simd+=bytes.fromhex('48b8')+struct.pack('<Q',D+0x400+n*16)+bytes.fromhex('f30f6f')+bytes([n*8])
            store_simd+=bytes.fromhex('48b8')+struct.pack('<Q',D+0x500+n*16)+bytes.fromhex('f30f7f')+bytes([n*8])
        put(frame,bytes.fromhex('574883ec40')+load_simd+bytes.fromhex('48b8')+struct.pack('<Q',C)+bytes.fromhex('ffe0'))
        # Retain the NEXT native cmp/je too: type 3 takes our relocated JE;
        # type 4 reaches the original second condition at the continuation.
        ordinary=C+0x3000
        put(ordinary,store_simd+bytes.fromhex('31c04883c4405fc3'))
        put(B+0x7ab2646,bytes.fromhex('83fb017407e9')+struct.pack('<i',ordinary-(B+0x7ab2646+10)))
        special=C+0x4000;put(special,store_simd+bytes.fromhex('b8010000004883c4405fc3'))
        put(B+0x7ab2652,bytes.fromhex('e9')+struct.pack('<i',special-(B+0x7ab2652+5)))
        def caller(return_rva):
            prefix=bytes.fromhex('53574883ec28488bf98bda48b8')+struct.pack('<Q',frame)+bytes.fromhex('ffd0')
            at=B+return_rva-len(prefix);put(at,prefix+bytes.fromhex('4883c4285f5bc3'))
            return c.CFUNCTYPE(c.c_uint,c.c_uint64,c.c_uint)(at)
        call=caller(0x7b09c11);foreign=caller(0x7b04691)
        for kind in range(5):
            seed=ui(D+16);before=c.string_at(adapter,0x700);options_before=c.string_at(service,0x800);branch=call(adapter,kind)
            expected=fallback(mix(seed)%10)
            check(ui(adapter+0x59c)==expected and ui(D+8)==expected,'All five native practice types use only the verified native time choices')
            check(branch==int(kind in (3,4)),'Original sub/conditional branch is relocated exactly')
            after=bytearray(c.string_at(adapter,0x700));after[0x59c:0x5a0]=before[0x59c:0x5a0]
            check(bytes(after)==before,'Only the transient native minute field changes; no other adapter settings change')
            check(ui(D+16)==(seed+0x9e3779b9)&0xffffffff and ui(D+12)==71,'Private seed advances once and records the owning Dynasty')
            check(actual_time()==expected and ui(D+72)==expected,'Real native setter/typed dispatch updates the actual launch field, not just UI cache')
            check(is_night()==(expected>=1200),'Actual native night predicate consumes the newly published time')
            options_after=bytearray(c.string_at(service,0x800));options_after[offset:offset+2]=options_before[offset:offset+2]
            check(bytes(options_after)==options_before,'Date/weather/other GameInfoSettings data remains byte-for-byte intact')
            check(c.string_at(D+0x400,96)==c.string_at(D+0x500,96),'Native interior frame preserves all six volatile XMM values across the new native call')
        bins={t:0 for t in times}
        for _ in range(20000):
            seed=ui(D+16);call(adapter,0);minute=ui(adapter+0x59c)
            check(minute==fallback(mix(seed)%10) and actual_time()==minute,'Production callback and real native launch transport agree with private PRNG policy')
            bins[minute]+=1
        check(all((1600 if t==1200 else 5400)<n<(2400 if t==1200 else 6600) for t,n in bins.items()),'Fallback native times follow 30/30/30/10 weights')
        def refusal(at,value,length,label,fn=call):
            original=c.string_at(at,length);put(at,int(value).to_bytes(length,'little',signed=False));before=ui(D+4);seed=ui(D+16)
            i(adapter+0x59c,123);fn(adapter,0)
            check(ui(adapter+0x59c)==975 and ui(D+4)==before and ui(D+16)==seed,label+' retains native 4:15 PM without consuming private RNG')
            put(at,original)
        for at,value,length,label in [(D,0,4,'Disabled helper'),(B+0xf410dd0,2,4,'Online session'),(B+0xf56fe88,0,4,'Missing Dynasty'),(B+0xf56fe88,0xffffffff,4,'Invalid Dynasty'),(B+0xd9fd898,14,4,'Active Dynasty gameplay'),(B+0xd9fd898,17,4,'Main-menu practice'),(B+0xf652ee0,M+0x6000,8,'Loaded match config'),(B+0xf879850,M+0x7000,8,'Loaded practice states'),(B+0xfa76350,adapter+16,8,'Foreign singleton'),(adapter,B+0x123456,8,'Unknown adapter class'),(adapter+0x5c4,0,1,'Non-practice setup'),(manager+0x7b1,0,1,'Inactive Career'),(career+0x20,owner+16,8,'Ambiguous Career owner')]:refusal(at,value,length,label)
        refusal(D,1,4,'Foreign caller',foreign)
        before=ui(D+4);call(adapter,15);check(ui(adapter+0x59c)==975 and ui(D+4)==before,'Unsupported practice type never rolls time')
        # Invalid metadata and setter ownership cannot cause a native call.
        for at,value,length,label in [(D+32,0,4,'Unavailable binding'),(field,0,8,'Different field type'),(field+32,0x9f4a6d00,4,'Duration is not time-of-day'),(field+40,0x7ff,2,'Out-of-bounds offset'),(B+0xb2ac370+0x80,0,8,'Unknown setter owner'),(B+0xe3bf7e0+48,table+48,8,'Replaced field table')]:refusal(at,value,length,label)
        original_setter=(folder/'native-90a16d0.bin').read_bytes()
        for double,label in [(bytes.fromhex('31c0c3'),'Native setter failure'),(bytes.fromhex('b801000000c3'),'False success without value publication')]:
            put(B+0x90ae550,double);put(service+offset,struct.pack('<H',975));before=ui(D+4);failures=ui(D+24)
            call(adapter,0);check(ui(D+4)==before and ui(D+24)==failures+1 and ui(adapter+0x59c)==975,'No cache-only success after '+label)
            put(B+0x90ae550,original_setter)
        check(c.string_at(B+0x90ae790,15)==shared,'GDA shared setter entry is neither called nor changed')
        # Replay the OBSERVED launch-record route, deliberately never invoking
        # adapter virtual +140. Copy the exact native source projection and
        # publication bytes, retaining the real key CALL and its return.
        source=(folder/'native-7f170d0.bin').read_bytes()
        projection=source[0x7f1cb6e-0x7f1c930:0x7f1cb93-0x7f1c930]
        publication=(folder/'native-7f17d45.bin').read_bytes()
        check(len(projection)==37 and len(publication)==49,'Captured native launch-record source/time publication windows are exact')
        fixture=M+0x10000;put(fixture,b'\0'*0x3000);put(fixture+0x32,struct.pack('<H',975));put(fixture+0x2c,struct.pack('<H',650))
        put(fixture+0x2771,b'\1');i(fixture+0x1a20,7)
        zero=C+0x8000;put(zero,bytes.fromhex('31c0c3'));q(B+0xb1e1dd8+0x10,zero)
        put(B+0x27b5610,bytes.fromhex('48b8')+struct.pack('<Q',B+0xe36b798)+b'\xc3')
        put(B+0x7f1cb6e,projection+bytes.fromhex('e9')+struct.pack('<i',0x7f1d5a5-(0x7f1cb93+5)))
        put(B+0x7f1d5a5,publication)
        # Controlled shared-wrapper assignment. Native setter/resolver/typed
        # dispatch are real in the early-publication cases above.
        wrapper=(bytes.fromhex('81fa00e44b9f7406b801000000c3')+
                 bytes.fromhex('48b8')+struct.pack('<Q',D+0x300)+bytes.fromhex('ff00488b0c2448894808')+
                 bytes.fromhex('66418b4020')+bytes.fromhex('48ba')+struct.pack('<Q',service+offset)+bytes.fromhex('668902b801000000c3'))
        put(B+0x90ae790,wrapper)
        # The original launch-copy frame has RBP=RSP+120, 3a0 bytes of local
        # storage, seven saved registers and RBX in the caller home area.
        launch_frame=C+0x7000
        prologue=(bytes.fromhex('48895c24185556574154415541564157488dac2480fdffff4881eca0030000488bf1')+
                  bytes.fromhex('49bf')+struct.pack('<Q',service)+bytes.fromhex('48b8')+struct.pack('<Q',B+0xb1e1dd8)+bytes.fromhex('48894570')+
                  bytes.fromhex('48b8')+struct.pack('<Q',B+0x7f1cb6e)+bytes.fromhex('ffe0'))
        put(launch_frame,prologue)
        # Observe the native local after publication; return through the exact
        # frame footprint without running unrelated engine/session creation.
        tail=(bytes.fromhex('8b459c48ba')+struct.pack('<Q',D+0x310)+bytes.fromhex('8902488b9c24f00300004881c4a0030000415f415e415d415c5f5e5dc3'))
        put(B+0x7f1d5d6,tail)
        launch_copy=c.CFUNCTYPE(None,c.c_uint64)(launch_frame)
        def arm(kind=0):
            put(adapter+0x5c4,b'\1');put(service+0x72,bytes([kind]));call(adapter,kind)
            check(ui(D+100)==1 and ui(D+96)==kind,'Selection lease records actual native practice type')
        # Reproduce both observed launches: correct cache, actual clock replaced
        # by 975, old preparation counter never involved.
        arm();chosen=ui(D+8);launch_copy(fixture)
        check(actual_time()==975 and ui(adapter+0x59c)==chosen,'Unmodified actual launch-copy route reproduces the observed cache/lighting split')
        check(ui(D+104)==0 and chosen!=975,'No virtual+140 preparation is needed for the original overwrite')
        check(c.c_uint64.from_address(D+0x308).value==B+0x7f1d5d6,'Actual publication retains the native key CALL return address')
        entry_sentinel=b'\xcc'*16;boundary_sentinel=b'\xcc'*14
        put(B+0x7f1c920,entry_sentinel);put(B+0x7f1cce9,boundary_sentinel)
        patch=bytes.fromhex('ff2500000000')+struct.pack('<Q',C+0x6000)+b'\x90'*8
        put(B+0x7f1d5bb,patch)
        for kind in range(5):
            arm(kind);chosen=ui(D+8);seed=ui(D+16);before_source=c.string_at(fixture,0x3000);before_adapter=c.string_at(adapter,0x700);before=ui(D+104)
            launch_copy(fixture)
            check(actual_time()==chosen and ui(D+108)==chosen and ui(D+104)==before+1,'Observed launch-copy publication uses the selected time for all five native practice types')
            check(ui(D+184)==975 and ui(D+212)==0 and ui(D+200)==ui(D+4),'Applied handoff reports native incoming minute, success and current selection generation')
            check(ui(D+0x310)==975 and c.string_at(fixture,0x3000)==before_source,'Canonical source record and native source local are not modified')
            check(c.string_at(adapter,0x700)==before_adapter,'No adapter fields are changed by the final publication')
            check(is_night()==(chosen==1200) and ui(D+16)==seed,'Native night predicate agrees without consuming additional RNG')
            launch_copy(fixture);check(actual_time()==chosen and ui(D+104)==before+2,'Repeated prelaunch copies retain the same selected hour')
            i(D+100,0);launch_copy(fixture);check(actual_time()==975 and ui(D+212)==2,'Retired selection follows native clock with an explicit pending-owner reason')
        source_cases=[]
        for target in times:
            seed=next(n for n in range(1000) if fallback(mix(n)%10)==target)
            for incoming in [975,780,870,1260,2047]:
                i(D+16,seed);arm();put(fixture+0x32,struct.pack('<H',incoming));before=ui(D+16);launch_copy(fixture)
                check(actual_time()==target and ui(D+184)==incoming and ui(D+0x310)==incoming,'Every selected time survives each native source value without changing that source')
                check(is_night()==(target==1200) and ui(D+16)==before,'Native lighting predicate and private RNG remain coherent after actual publication')
                source_cases.append(dict(selected=target,incoming=incoming,actual=actual_time()))
        put(fixture+0x32,struct.pack('<H',975))
        # Seasonal selection runs at the real outgoing clock publication. Its
        # date is still in the native source record; the option service can
        # contain an old date, and must not decide the new launch's lighting.
        import datetime
        slot=D+4096;proof=M+0x18000;put(slot,b'\0'*3072);put(proof,b'\0'*2048)
        for n in range(184):q(proof+n*8,0x100+n);q(slot+64+n*16,proof+n*8);q(slot+72+n*16,0x100+n)
        i(slot+8,184);q(D+224,slot)
        def season_case(season,mode,year,month,day,bucket,label,expected=None):
            i(slot+12,mode);i(slot+16,season)
            cutoff=1+(6-datetime.date(season,11,1).weekday())%7;i(slot+20,cutoff)
            arm();i(D+232,bucket);i(D+8,fallback(bucket));q(D+224,slot)
            put(fixture+0x90,struct.pack('<HBB',year,month,day))
            source_before=c.string_at(fixture,0x3000);launch_copy(fixture)
            if expected is None:
                valid=mode in (1,2) and year in (season,season+1) and (mode==2 or year==season)
                try:date=datetime.date(year,month,day)
                except ValueError:valid=False
                expected=(1200 if mode==2 else 1080 if date>=datetime.date(season,11,cutoff) else (720 if bucket<5 else 930)) if valid else fallback(bucket)
            check(actual_time()==expected and ui(D+8)==expected and ui(D+108)==expected,label+' matches seasonal policy')
            check(c.string_at(fixture,0x3000)==source_before and ui(slot)==0,label+' leaves date/source/read lease intact')
            launch_copy(fixture);check(actual_time()==expected,label+' remains stable on repeated copies without another RNG draw')
        seasonal_cases=0
        for year in [1900,2000,2026,2027,2028,2032,2100,2400]:
            cutoff=1+(6-datetime.date(year,11,1).weekday())%7
            dates=[(year,10,31),(year,11,cutoff),(year,11,cutoff+1),(year,12,31),(year+1,1,15),(year+1,4,1),(year,2,29),(year,11,31),(year-1,10,6),(year+2,1,1)]
            if cutoff>1:dates.append((year,11,cutoff-1))
            for mode in [1,2]:
                for date in dates:
                    for bucket in range(10):season_case(year,mode,*date,bucket,'Calendar boundary');seasonal_cases+=1
        for n in range(184):
            q(proof+n*8,0x100+n+1);season_case(2026,1,2026,10,6,9,'Changed ownership/metadata/season proof word',1200);q(proof+n*8,0x100+n)
        q(D+224,0)
        arm();i(B+0xd9fd898,14);launch_copy(fixture);check(actual_time()==ui(D+8),'Native Dynasty mode during creation supported');i(B+0xd9fd898,-1)
        config=M+0xa000;put(config,b'\0'*0x100);q(config,B+0xb6ab758);put(config+0x84,b'\1')
        arm();i(B+0xd9fd898,14);q(B+0xf652ee0,config);launch_copy(fixture);check(actual_time()==ui(D+8),'Verified emerging practice configuration supported');q(B+0xf652ee0,0);i(B+0xd9fd898,-1)
        for at,value,length,reason,label in [(D,0,4,1,'disabled'),(D+100,0,4,2,'retired lease'),(D+12,72,4,2,'other Dynasty'),(B+0xf410dd0,2,4,1,'online'),(B+0xd9fd898,17,4,3,'main menu'),(B+0xf879850,M+0x14000,8,4,'loaded practice states'),(manager+0x7b1,0,1,5,'inactive Career'),(D+32,0,4,6,'unavailable metadata'),(service+0x72,15,1,8,'ordinary game'),(service+0x72,3,1,8,'changed practice type'),(D+192,adapter+16,8,9,'different adapter instance'),(adapter+0x5c4,0,1,9,'practice flag cleared'),(table+32,0x9f0d3901,4,8,'pointer discriminator'),(B+0xe2f82e8,service+8,8,6,'foreign service'),(B+0xf652ee0,config+8,8,10,'foreign configuration'),(D+8,999,4,11,'unsupported selected minute')]:
            arm();original=c.string_at(at,length);put(at,int(value).to_bytes(length,'little'));before=ui(D+104);entries=ui(D+208);native_before=ui(D+0x300);launch_copy(fixture)
            check(actual_time()==975 and ui(D+104)==before and ui(D+0x300)==native_before+1,label+' retains original native time and CALL')
            check(ui(D+208)==entries+1 and ui(D+212)==reason,label+' distinguishes a reached but blocked handoff with its exact guard')
            put(at,original)
        arm();put(config+0x84,b'\0');q(B+0xf652ee0,config);before=ui(D+104);launch_copy(fixture);check(actual_time()==975 and ui(D+104)==before and ui(D+212)==10,'Scheduled-match configuration stays native');q(B+0xf652ee0,0)
        arm();i(D+32,0);call(adapter,0);check(ui(D+100)==0,'Failed reselection invalidates the previous pending choice');i(D+32,1)
        # Main-menu launch admission requires the verified offline session,
        # LeagueID zero AND an inactive manager with no Career. Missing or
        # ambiguous Dynasty data does not impersonate that context.
        main_native=(folder/'practice-time-7aaf380.bin').read_bytes();put(B+0x7ab4a00,main_native)
        main_frame=C+0xb000;put(C+0xa000,(folder/'practice-time-main.bin').read_bytes())
        main_prologue=main_native[:0x24]+bytes.fromhex('488bf949bf')+struct.pack('<Q',service)+bytes.fromhex('41becf03000048b8')+struct.pack('<Q',B+0xe36b798)+bytes.fromhex('488944245848b8')+struct.pack('<Q',B+0x7ab4e0b)+bytes.fromhex('ffe0')
        put(main_frame,main_prologue);put(B+0x7ab4e23,bytes.fromhex('e9')+struct.pack('<i',0x7ab4e87-(0x7ab4e23+5)))
        main_launch=c.CFUNCTYPE(None,c.c_uint64)(main_frame)
        i(B+0xf56fe88,0);put(manager+0x7b1,b'\0');q(manager+0x468,0);q(D+224,slot)
        main_launch(adapter);check(actual_time()==975,'Unmodified real main-menu publication writes the restored cache minute')
        put(B+0x7ab4e0b,bytes.fromhex('ff2500000000')+struct.pack('<Q',C+0xa000)+b'\x90'*5)
        for kind in range(4):
            for bucket in range(10):
                i(B+0xd9fd898,-1);arm(kind);i(D+232,bucket);i(D+8,fallback(bucket));chosen=fallback(bucket);i(B+0xd9fd898,17);main_launch(adapter)
                check(actual_time()==chosen and ui(D+252)==0,'Main-menu ordinary practice uses fallback, even with a stale Dynasty snapshot')
                check(c.c_uint64.from_address(D+0x308).value==B+0x7ab4e23 and ui(slot)==0,'Main-menu launch retains exact native CALL and ignores stale Dynasty proof')
                main_launch(adapter);check(actual_time()==chosen,'Main-menu rep/prelaunch copies retain the chosen time')
        i(B+0xd9fd898,-1)
        for at,value,length,label in [(D,0,4,'Disabled'),(D+100,0,4,'Retired lease'),(D+12,71,4,'Stale Dynasty lease'),(B+0xd9fd898,0,4,'Ordinary scheduled game'),(B+0xf410dd0,2,4,'Online'),(manager+0x7b1,1,1,'Active Career'),(manager+0x468,career,8,'Lingering Career'),(adapter+0x5c4,0,1,'Non-practice flag'),(D+192,adapter+16,8,'Different adapter'),(service+0x72,15,1,'Non-practice type'),(B+0xf879850,M+0x14000,8,'Loaded practice'),(B+0xf652ee0,config+8,8,'Foreign config'),(D+8,999,4,'Unsupported selected minute')]:
            arm();original=c.string_at(at,length);put(at,int(value).to_bytes(length,'little'));before=ui(D+308);main_launch(adapter)
            check(actual_time()==975 and ui(D+308)==before,label+' retains original main-menu publication');put(at,original)
        i(B+0xd9fd898,-1);before=ui(D+4);call(adapter,4);check(ui(D+4)==before,'Unverified main-menu mini-game launch remains native')
        for at,value,length,label in [(manager+0x7b1,1,1,'Active Career manager with LeagueID zero'),(manager+0x468,career,8,'Lingering Career with LeagueID zero'),(B+0xf410dd0,2,4,'Online main menu')]:
            original=c.string_at(at,length);put(at,int(value).to_bytes(length,'little'));before=ui(D+4);call(adapter,0);check(ui(D+4)==before,label+' cannot acquire a main-menu selection');put(at,original)
        q(manager+0x468,career);put(manager+0x7b1,b'\1');i(B+0xf56fe88,71);q(D+224,0);i(B+0xd9fd898,-1)
        check(c.string_at(B+0x7f1c920,16)==entry_sentinel and c.string_at(B+0x7f1cce9,14)==boundary_sentinel,'GDA-owned entry and launch boundary are never changed')
        check(c.string_at(B+0x90ae790,len(wrapper))==wrapper,'Shared native key wrapper remains unchanged')
        benchmark=None
        baseline=folder/'baseline-0.8.36-final.bin'
        if baseline.exists():
            import time,statistics
            arm();i(D+8,720);i(D+232,0);put(fixture+0x90,struct.pack('<HBB',2026,10,6));i(slot+12,1);i(slot+16,2026);i(slot+20,1);q(D+224,slot)
            variants=[('0.8.36',baseline.read_bytes()),('0.8.37',(folder/'practice-time-final.bin').read_bytes())];timing={}
            for name,code in variants:
                put(C+0x6000,code);samples=[];cpu=[]
                for _ in range(7):
                    start=time.perf_counter();cpu_start=time.process_time()
                    for _ in range(20000):launch_copy(fixture)
                    samples.append((time.perf_counter()-start)*1e6/20000);cpu.append((time.process_time()-cpu_start)*1e6/20000)
                check(actual_time()==720,name+' benchmark retains equivalent selected output')
                timing[name]=dict(medianMicrosecondsPerCall=statistics.median(samples),slowBatchMicrosecondsPerCall=max(samples),medianCpuMicrosecondsPerCall=statistics.median(cpu))
            benchmark=dict(scope='Isolated Python/native replay including call overhead; not installed menu or GPU timing',proofWords=184,launchesPerBatch=20000,batches=7,timing=timing)
        result=dict(checks=checks,distribution=bins,seasonalLaunchCases=seasonal_cases,seasonProofMutations=184,mainMenuLaunchCases=40,benchmark=benchmark,nativeLaunchCopyCases=source_cases,noGameAccess=True,realNativePropertyBodies=True,nativeLaunchCopyProjectionAndPublication=True,reproducedOriginalOverwrite=True,controlledDoubles=['TLS schema lookup','writable-reference access','night predicate option lookup','temporary-reference type helper for native launch-copy publication','shared native key wrapper scalar publication'],liveLightingAcceptance=False)
        (folder/'practice-time-machine-verification.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf8')
        print('PASS:',checks,'isolated practice time frame, scope, distribution and native-fallback checks; no game access.')
    finally:
        for page in pages:k.VirtualFree(page,0,0x8000)


if __name__=='__main__':main()
