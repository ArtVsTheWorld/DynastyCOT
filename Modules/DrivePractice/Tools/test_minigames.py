"""Execute production mini-game gates only in this Python process.

No game process is opened. Private, already available UI fixtures are read to
test exact body preservation; they are never copied into the candidate package.
"""
import argparse
import ctypes as c
import json
from pathlib import Path
import struct
import sys
import statistics
import time


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--hooks',type=Path,required=True)
    parser.add_argument('--repo',type=Path,default=Path(__file__).resolve().parents[3])
    a=parser.parse_args();r=a.repo.resolve()
    sys.path[:0]=[str(r/'Build/FormationSubsAudit'),r'D:/Codex-Projects/CFB27/Working/Teambuilder Import Plugin/Tools',r'D:/Codex-Projects/CFB27/Working/Teambuilder Import Plugin/Tools/_vendor']
    from inspect_tb_ast import load
    from apt_decode import Apt
    k=c.WinDLL('kernel32',use_last_error=True)
    k.VirtualAlloc.argtypes=[c.c_void_p,c.c_size_t,c.c_uint,c.c_uint];k.VirtualAlloc.restype=c.c_void_p
    B=0x140000000;D=0x200000000;C=0x180000000;M=0x50000000
    pages=set()
    def page(at,n=1):
        for p in range(at&~0xffff,(at+n-1&~0xffff)+0x10000,0x10000):
            if p not in pages:
                if k.VirtualAlloc(p,0x10000,0x3000,0x40)!=p:raise c.WinError(c.get_last_error())
                pages.add(p)
    for at,n in [(D,0x10000),(C,0x10000),(M,0x200000)]:page(at,n)
    def put(at,b):page(at,len(b));c.memmove(at,bytes(b),len(b))
    def q(at,v):put(at,struct.pack('<Q',v))
    def i(at,v):put(at,struct.pack('<I',v&0xffffffff))
    def uq(at):return c.c_uint64.from_address(at).value
    def ui(at):return c.c_uint32.from_address(at).value
    def raw(at,n):return c.string_at(at,n)
    def check(ok,what):
        if not ok:raise AssertionError(what)
        passed.append(what)
    passed=[]
    globals_=[0xf410dd0,0xf56fe88,0xd9fd898,0xf652ee0,0xfa6c3f8,0xf405ac0,0xfa7dd40,0xfa76350]
    for off in globals_:page(B+off,8)
    cfg=M+0x1000;svc=M+0x2000;career=M+0x3000;owner=M+0x4000;uiobj=M+0x5000;db=M+0x6000
    i(B+0xf410dd0,3);i(B+0xf56fe88,12345);i(B+0xd9fd898,-1);q(B+0xf652ee0,cfg);put(cfg+0x84,b'\1');i(cfg+0x8c,0)
    q(B+0xfa6c3f8,svc);q(svc,B+0xbab6698);q(svc+0x460,owner);q(svc+0x468,career);q(svc+0x470,uiobj);put(svc+0x7b1,b'\1')
    q(career,B+0xbcf77f8);q(career+0x20,owner);q(career+0x238,db);q(uiobj,B+0xbd88208);q(db,B+0xbd1b078)
    i(D,1)
    for n in range(4):put(C+n*0x1000,(a.hooks/('mini-'+str(n)+'.bin')).read_bytes())
    fragment=(a.hooks/'mini-fragment.bin').read_bytes();put(D+0x600,b'Pass Skeleton\0');put(D+0x620,b'Rushing Attack\0');put(D+0x700,fragment)
    # A normal native frame continuation: the production gate replays the
    # definition-read boundary and returns the newly selected definition in RAX.
    put(B+0x7c36948,b'\xc3')
    # Actual replayed prologues are unwound locally, never in the running game.
    fallback=D+0xf000
    # Execute the original class's enum conversion after our replayed prefix.
    # Replace only its downstream native setter with a local recorder.
    native_setter=(a.hooks/'mini-setter-native.bin').read_bytes()
    put(B+0x7ab25e2,native_setter[18:])
    put(B+0x7ab262e,bytes.fromhex('488b5c24504883c4405fc3'))
    put(B+0x4ff60b0,bytes.fromhex('48b8')+struct.pack('<Q',D+100)+bytes.fromhex('8908c3'))
    put(B+0x2fabd1f,b'\x48\xb8'+struct.pack('<Q',fallback)+b'\xff\x00\x41\x5f\x41\x5e\x5f\xc3')
    # This wrapper supplies the already-live RSI function receiver expected at
    # the inspected interior boundary. It preserves the caller's nonvolatiles.
    wrapper=C+0x7000
    put(wrapper,bytes.fromhex('56534883ec28488bf133c033d248b8')+struct.pack('<Q',C)+bytes.fromhex('ffd04883c4285b5ec3'))
    invoke=c.CFUNCTYPE(c.c_uint64,c.c_uint64)(wrapper)
    nextmem=M+0x10000
    def alloc(n):
        nonlocal nextmem
        at=nextmem;nextmem=(nextmem+n+15)&~15
        assert nextmem<M+0x200000,'local fixture allocation bound'
        return at
    def text_value(s):
        b=s.encode();saddr=alloc(12+len(b)+1);v=alloc(24);put(saddr+4,struct.pack('<HH',len(b),len(b)));put(saddr+12,b+b'\0');q(v,B+0xbc4f450);q(v+16,saddr);return v
    def fixture(file,klass,method):
        src=load(r/file);apt=Apt.__new__(Apt);apt.__dict__.update(src.__dict__)
        for _,off in apt.root_streams():
            try:ins=apt.decode(off)
            except Exception:continue
            pool=ins[0][2] if ins and ins[0][1]==0x88 else []
            if len(pool)<6 or pool[5]!=klass:continue
            for j,x in enumerate(ins):
                if len(x)>3 and method in str(ins[j-1][2]):
                    start=int(x[2][3],16);length=x[2][4];body=apt.data[start:start+length];f=alloc(48+length);obj=alloc(0x80);arr=alloc(len(pool)*8)
                    for idx,s in enumerate(pool):q(arr+idx*8,text_value(s) if isinstance(s,str) else 0)
                    h=bytearray(48);struct.pack_into('<IHH',h,8,0,*x[2][2]);struct.pack_into('<I',h,24,length);struct.pack_into('<I',h,32,len(pool));struct.pack_into('<Q',h,40,arr)
                    put(f,bytes(h)+body);q(obj,B+0xbc50ce8);q(obj+0x58,f);return obj,f,body,pool,apt
        raise AssertionError('Required private UI fixture unavailable: '+klass+'.'+method)
    popup=fixture('Modules/DynastyEnhancer/Evidence/PlayerFog/Gaps/current-common__ui__node_fe__scriptpod.ast','UcmTeamPracticeStrategy','_PracticeTypePopupOpen')
    obj,f,body,pool,apt=popup
    put(svc+0x7b1,b'\0');check(invoke(obj)==f,'inactive career leaves popup native');put(svc+0x7b1,b'\1')
    q(career+0x20,owner+16);check(invoke(obj)==f,'ambiguous career ownership leaves popup native');q(career+0x20,owner)
    i(B+0xf56fe88,0);check(invoke(obj)==f,'main menu leaves popup native');i(B+0xf56fe88,12345)
    put(f+48,bytes([body[0]^1]));check(invoke(obj)==f,'modified method body rejected');put(f+48,body[:1])
    original_class=uq(uq(f+40)+40);q(uq(f+40)+40,text_value('UnknownPracticeStrategy'));check(invoke(obj)==f,'wrong resolved class rejected');q(uq(f+40)+40,original_class)
    actual_pool=uq(f+40);i(f+32,0x98765432);q(f+40,0x12345678);check(invoke(obj)==f,'uninitialized native pool placeholders rejected');i(f+32,len(pool));q(f+40,actual_pool)
    q(f+40,0);check(invoke(obj)==f,'temporarily missing pool remains native');q(f+40,actual_pool)
    i(B+0xf410dd0,2);check(invoke(obj)==f,'non-offline session remains native');i(B+0xf410dd0,3)
    i(D+32,1);check(invoke(obj)==f,'busy publication lock never mutates a receiver');i(D+32,0)
    selected=invoke(obj);check(selected!=f and uq(obj+0x58)==selected,'first invocation adds the Dynasty menu option')
    length=ui(selected+24);copy=raw(selected+48,length)
    check(copy[:171]==body[:171] and copy[171+len(fragment):]==body[171:],'three native buttons and callback suffix preserved byte-for-byte')
    check(copy[171:171+len(fragment)]==fragment,'only our menu fragment inserted')
    check(ui(D+8)==12345 and ui(D+16)==1,'popup records its verified Dynasty owner')
    check(invoke(obj)==selected and ui(D+52)==1,'redraw reuses the immutable definition')
    i(B+0xf56fe88,0);check(invoke(obj)==f and uq(obj+0x58)==f,'leaving Dynasty restores an existing owned popup definition')
    i(B+0xf56fe88,54321);check(invoke(obj)==selected and ui(D+8)==54321,'switching Dynasty refreshes an existing menu owner')
    i(B+0xf56fe88,12345);invoke(obj)
    # Decode the copied method with its original resolved dictionary. Normalize
    # only our literal address into this local decoder's byte buffer.
    normalized=bytearray(copy)
    for pointer,caption in [(D+0x600,b'Pass Skeleton\0'),(D+0x620,b'Rushing Attack\0')]:
        at=normalized.index(struct.pack('<Q',pointer));struct.pack_into('<Q',normalized,at,len(normalized));normalized.extend(caption)
    local=Apt.__new__(Apt);local.data=bytes(normalized);decoded=local.decode(0,len(copy),dictionary=pool)
    check(any(x[2]=='Pass Skeleton' for x in decoded),'Pass Skeleton caption decodes as a native string')
    check(any(x[2]=='Rushing Attack' for x in decoded),'Rushing Attack caption decodes as a native string')
    check(sum(1 for x in decoded if 'AddButton' in str(x[2]))==5,'popup has exactly five buttons')
    # The real popup uses GameSetupAdapterClass virtual +0x118. Test before
    # its enum mapping so custom key 6 enters native mini-game type 4.
    adapter=alloc(0x600);q(adapter,B+0xbadc8f0);q(B+0xfa76350,adapter)
    def setter_at(return_rva,owner):
        start=bytes.fromhex('4883ec2848b9')+struct.pack('<Q',owner)+bytes.fromhex('48b8')+struct.pack('<Q',C+0x1000)+bytes.fromhex('ffd0')
        caller=B+return_rva-len(start);put(caller,start+bytes.fromhex('4883c428c3'));return c.CFUNCTYPE(None,c.c_uint64,c.c_uint32)(caller)
    setter_at(0x3757b9c,adapter)(0,4)
    check(ui(D+12)==0,'old Adapter callback cannot arm class selection')
    setter_at(0x7b09c11,adapter+16)(0,4)
    check(ui(D+12)==0,'correct caller with foreign receiver cannot arm selection')
    settype=setter_at(0x7b09c11,adapter)
    # Exercise the actual native response before the production x64 setter.
    # .29 tested only the setter, missing the earlier KEY_CANCEL comparison.
    response=fixture('Modules/DynastyEnhancer/Evidence/PlayerFog/Gaps/current-common__ui__node_fe__scriptpod.ast','UcmTeamPracticeStrategy','_PracticeTypePopupResponse')
    _,_,response_body,response_pool,response_apt=response
    check(len(response_body)==75,'native popup response fixture has its verified extent')
    def respond(key):
        stack=[];regs={1:{'_OnCancel':lambda:calls.append('cancel'),'_SetPracticeType':lambda n:(calls.append(n),settype(0,n))},4:{'Dispatcher':{'GetKey':lambda:key}}};pc=0;calls=[]
        def word():
            nonlocal pc
            pc=(pc+7)&~7;value=struct.unpack_from('<i',response_body,pc)[0];pc+=4;return value
        for _ in range(64):
            if pc==len(response_body):
                assert not stack,'native response stack balanced';return calls
            assert 0<=pc<len(response_body),'native response stays in its body'
            op=response_body[pc];pc+=1
            if op==0xb9:stack.append(regs[response_body[pc]]);pc+=1
            elif op==0xa3:stack.append(response_pool[struct.unpack_from('<H',response_body,pc)[0]]);pc+=2
            elif op==0x4e:
                name,receiver=stack.pop(),stack.pop();stack.append(receiver[name])
            elif op==0x87:regs[word()]=stack[-1]
            elif op==0x17:stack.pop()
            elif op in (0x59,0x5a):stack.append(op-0x59)
            elif op==0xad:
                count=response_body[pc];pc+=1;names=[response_pool[i] for i in response_body[pc:pc+count]];pc+=count
                assert names==['madden','screen','teamselect','UcmTeamPracticeStrategy'];stack.append({'KEY_CANCEL':5})
            elif op==0x49:stack.append(stack.pop()==stack.pop())
            elif op in (0xb8,0x99):
                distance=word()
                if op==0x99 or not stack.pop():pc+=distance
            elif op in (0x52,0xb2):
                if op==0xb2:name=response_pool[response_body[pc]];pc+=1
                else:name=stack.pop()
                receiver,count=stack.pop(),stack.pop();args=[stack.pop() for _ in range(count)];value=receiver[name](*args)
                if op==0x52:stack.append(value)
            else:raise AssertionError('Unsupported native popup opcode '+hex(op))
        raise AssertionError('native response exceeded bounded instruction count')
    # Prove which class field owns Cancel, from the original class definition.
    cancel_uses_count=False
    for _,root in response_apt.root_streams():
        try:actions=response_apt.decode(root)
        except Exception:continue
        if not actions or actions[0][1]!=0x88 or actions[0][2]!=response_pool:continue
        for j,action in enumerate(actions):
            if action[1]==0xa3 and action[2][1]=='KEY_CANCEL' and any('PRACTICE_TYPE_COUNT' in str(x[2]) for x in actions[j+1:j+5]):cancel_uses_count=True
    check(cancel_uses_count,'native KEY_CANCEL resolves to GameSetup.PRACTICE_TYPE_COUNT')
    armed_before=ui(D+56)
    check(respond(5)==['cancel'] and ui(D+56)==armed_before and ui(D+12)==0,'old Rushing key 5 follows native Cancel without reaching setter')
    check(respond(fragment[3])==[4] and ui(D+36)==1 and ui(D+100)==4,'actual Pass button survives response and arms native mini-game type')
    second_key=next(x[2] for x in decoded if x[1]==0xb5 and x[2]==6)
    check(respond(second_key)==[6] and ui(D+36)==2 and ui(D+100)==4,'actual Rushing key 6 survives response and maps to native type 4')
    check(respond(0)==[0] and ui(D+12)==0,'native Normal response still clears selected drill')
    i(D+80,1)
    check(invoke(obj)==selected,'Retired capability bytes cannot add a menu option')
    respond(7);check(ui(D+12)==0 and ui(D+36)==0,'Retired key cannot arm a drill')
    # Leave the exact counters expected by the existing downstream tests.
    i(D+56,0)
    settype(0,4);check(ui(D+4)==12345 and ui(D+12)==1 and ui(D+56)==1 and ui(D+36)==1 and ui(D+100)==4,'Pass Skeleton arms its tag and native mini-game type')
    settype(0,6);check(ui(D+36)==2 and ui(D+100)==4,'Rushing Attack key maps to native mini-game type before enum conversion')
    settype(0,0);check(ui(D+4)==0 and ui(D+12)==0 and ui(D+36)==0 and ui(D+100)==0,'Normal selection cancels request and keeps native enum')
    for native_type in (1,2,3):
        settype(0,native_type);check(ui(D+12)==0 and ui(D+100)==native_type,'native practice choice '+str(native_type)+' retains its exact enum')
    settype(0,9);check(ui(D+12)==0 and ui(D+100)==15,'unknown choices keep native invalid handling and cannot arm')
    i(B+0xf56fe88,0);settype(0,6);check(ui(D+12)==0 and ui(D+100)==15,'custom choice outside Dynasty never remaps a native enum');i(B+0xf56fe88,12345)
    settype(0,4)
    i(B+0xd9fd898,14);i(cfg+0x8c,4)
    hub=fixture('Modules/DynastyEnhancer/Evidence/PlayerFog/node-ig-scriptpod.ast','MiniGamesHub','BindingFinished')
    ho,hf,hbody,_,_=hub
    check(invoke(ho)==hf and ui(D+20)==0,'pause-menu hub binding cannot launch or repair the initial drill')
    manager=alloc(0x900);array=alloc(24);names=alloc(32);q(B+0xf405ac0,manager);q(manager,B+0xb3649e0);q(manager+0x7f8,array);q(array,names);q(array+8,names+24)
    empty=alloc(16);put(empty,b'\0'*16);q(manager+0x7c8,empty);q(manager+0x7d8,empty)
    for idx,s in enumerate(['unrelated/scenario','football/minigames/shared/scenarios/passskeleton/scen_pass_skeleton_off_outmanned','football/minigames/shared/scenarios/passskeleton/scen_pass_skeleton_off','football/minigames/shared/scenarios/rushingattack/scen_rushing_attack']):
        addr=alloc(len(s)+1);put(addr,s.encode()+b'\0');q(names+idx*8,addr)
    # Mock only the native queue function, not the production hook: record its
    # real RCX/RDX arguments, then clobber all volatile XMMs to test preservation.
    native=bytearray(bytes.fromhex('48b8')+struct.pack('<Q',D+80)+bytes.fromhex('488908895008ff4010'))
    for reg in range(6):native.extend(bytes.fromhex('660fef')+bytes([0xc0+9*reg]))
    native.append(0xc3);put(B+0x2fa7340,native)
    for site,counter in [(0x2fa3a4a,D+68),(0x2fa6362,D+72)]:
        put(B+site,bytes.fromhex('48b8')+struct.pack('<Q',counter)+bytes.fromhex('ff00c3'))
    pattern=bytes(range(96));put(D+0xf100,pattern)
    catcode=bytearray(bytes.fromhex('534883ec20488bd948b8')+struct.pack('<Q',D+0xf100))
    for reg in range(6):catcode.extend(bytes.fromhex('f30f6f')+bytes([0x40+reg*8,reg*16]))
    catcode.extend(bytes.fromhex('48b8')+struct.pack('<Q',C+0x3000)+bytes.fromhex('ffd048b8')+struct.pack('<Q',D+0xf180))
    for reg in range(6):catcode.extend(bytes.fromhex('f30f7f')+bytes([0x40+reg*8,reg*16]))
    catcode.extend(bytes.fromhex('4883c4205bc3'));put(C+0x9000,catcode)
    catalog=c.CFUNCTYPE(None,c.c_uint64)(C+0x9000)
    def refused(what,edit,restore):
        before=ui(D+96);edit();catalog(manager);check(ui(D+96)==before,what);restore()
    refused('foreign catalog manager rejected',lambda:q(B+0xf405ac0,manager+16),lambda:q(B+0xf405ac0,manager))
    refused('wrong catalog manager type rejected',lambda:q(manager,0),lambda:q(manager,B+0xb3649e0))
    refused('another Dynasty cannot consume the request',lambda:i(B+0xf56fe88,54321),lambda:i(B+0xf56fe88,12345))
    refused('online catalog callback stays native',lambda:i(B+0xf410dd0,2),lambda:i(B+0xf410dd0,3))
    refused('main-menu catalog retains native selection',lambda:i(B+0xd9fd898,17),lambda:i(B+0xd9fd898,14))
    refused('ordinary practice catalog stays native',lambda:i(cfg+0x8c,0),lambda:i(cfg+0x8c,4))
    refused('active scenario is never replaced',lambda:q(manager+8,1),lambda:q(manager+8,0))
    put(empty,b'other\0')
    catalog(manager);check(ui(D+96)==0,'existing native current/queued scenario name is never replaced');put(empty,b'\0'*16)
    refused('null native name table rejected',lambda:q(array,0),lambda:q(array,names))
    refused('oversized catalog rejected',lambda:q(array+8,names+8193),lambda:q(array+8,names+24))
    refused('unaligned catalog extent rejected',lambda:q(array+8,names+23),lambda:q(array+8,names+24))
    refused('missing exact scenario preserves native flow',lambda:q(array+8,names+16),lambda:q(array+8,names+24))
    refused('busy cleanup/publication lock cannot queue',lambda:i(D+32,1),lambda:i(D+32,0))
    refused('disabled adapter cannot queue',lambda:i(D,0),lambda:i(D,1))
    catalog(manager)
    check(ui(D+12)==2 and ui(D+20)==1 and ui(D+96)==1,'catalog-ready callback queues the initial drill exactly once without any UI hub')
    check(uq(D+80)==manager and ui(D+88)==2,'full asset name resolves a non-public scenario index and passes the leased manager')
    check(raw(manager+0x7f1,1)==b'\1' and ui(D+72)==1,'native initial-selection flag and continuation match native provider path')
    check(raw(D+0xf180,96)==pattern,'all six volatile vector registers survive the added native call')
    catalog(manager);check(ui(D+96)==1 and ui(D+20)==1,'repeated catalog callback does not replay the drill')
    check(invoke(ho)==hf and ui(D+96)==1,'later pause-menu hub binding stays completely native')
    # Execute the rating gate from the native caller shape, including its fifth
    # stack argument and callee-saved leased scenario pointer.
    scene=alloc(0x180);q(scene,B+0xb34f218);assetname='football/MiniGames/Shared/Scenarios/PassSkeleton/SCEN_Pass_Skeleton_Off';sn=alloc(len(assetname)+32);put(sn,assetname.encode()+b'\0');q(scene+24,sn)
    def rating(team=2,pos=0,rating_id=58,value=85):
        start=bytes.fromhex('41564883ec3049be')+struct.pack('<Q',scene)+b'\xba'+struct.pack('<I',team)+b'\x41\xb8'+struct.pack('<I',pos)+b'\x41\xb9'+struct.pack('<I',rating_id)+bytes.fromhex('c7442420')+struct.pack('<I',value)+b'\x48\xb8'+struct.pack('<Q',C+0x2000)+bytes.fromhex('ffd0')
        site=B+0x2fb660a-len(start);put(site,start+bytes.fromhex('4883c430415ec3'));c.CFUNCTYPE(None)(site)()
    rating();rating(team=1)
    check(ui(D+24)==2 and ui(fallback)==0,'only both native all-rating 85 requests are skipped')
    rating(value=84);rating(pos=1);rating(rating_id=1);rating(team=0)
    check(ui(D+24)==2 and ui(fallback)==4,'different rating requests retain native behavior')
    put(sn,(assetname+'_Outmanned').encode()+b'\0');rating();check(ui(fallback)==5,'other Pass Skeleton variants retain their native ratings');put(sn,assetname.encode()+b'\0')
    i(B+0xf56fe88,54321);rating();check(ui(fallback)==6,'different Dynasty cannot inherit selected launch');i(B+0xf56fe88,12345)
    i(B+0xd9fd898,17);rating();check(ui(fallback)==7,'main-menu Pass Skeleton retains native overrides');i(B+0xd9fd898,14)
    i(cfg+0x8c,0);rating();check(ui(fallback)==8,'ordinary practice retains native rating handling');i(cfg+0x8c,4)
    settype(0,6);q(array+8,names+32);catalog(manager)
    check(ui(D+36)==2 and ui(D+88)==3 and ui(D+96)==2 and ui(D+20)==2,'Rushing Attack selects its own exact asset and catalog index')
    rating();check(ui(fallback)==9,'Pass Skeleton overrides stay native while Rushing Attack selected')
    rushing='football/MiniGames/Shared/Scenarios/RushingAttack/SCEN_Rushing_Attack'
    put(sn,rushing.encode()+b'\0')
    rating(team=1,pos=0,rating_id=11,value=70);rating(team=2,pos=11,rating_id=58,value=99);rating(team=1,pos=0,rating_id=58,value=95)
    check(ui(D+40)==3 and ui(D+24)==2 and ui(fallback)==9,'three verified Rushing Attack overrides are skipped without changing Pass Skeleton counts')
    rating(team=1,pos=0,rating_id=2,value=70);rating(team=2,pos=0,value=99);rating(team=1,value=94);rating()
    check(ui(D+40)==3 and ui(fallback)==13,'different Rushing Attack attributes, positions and values retain native behavior')
    put(sn,(rushing+'_Close_Quarters').encode()+b'\0');rating(team=1,value=95);check(ui(fallback)==14,'other Rushing Attack variants retain their native overrides')
    put(sn,rushing.encode()+b'\0');catalog(manager);check(ui(D+96)==2,'Rushing Attack cannot launch twice on repeated catalogs')
    i(B+0xd9fd898,17);rating(team=1,value=95);check(ui(fallback)==15,'main-menu Rushing Attack keeps its verified native rating overrides');i(B+0xd9fd898,14)
    settype(0,4);rating();check(ui(fallback)==16,'Rushing Attack overrides stay native while Pass Skeleton selected')
    put(sn,assetname.encode()+b'\0')
    put(D,b'\0'*4);rating();check(ui(fallback)==17,'disabled adapter retains native rating handling')
    check(invoke(obj)==f and uq(obj+0x58)==f,'disabled adapter restores the owned popup definition');i(D,1)
    # A fresh receiver in the same asset generation reuses its verified clone.
    fresh=alloc(0x80);q(fresh,B+0xbc50ce8);q(fresh+0x58,f);i(B+0xd9fd898,-1);i(cfg+0x8c,0)
    check(invoke(fresh)==selected and ui(D+52)==1,'new UI receiver reuses the original two-drill clone without a scan or second allocation')
    i(D+44,128);fresh2=alloc(0x80);q(fresh2,B+0xbc50ce8);q(fresh2+0x58,f)
    check(invoke(fresh2)==f and ui(D+28)==1,'restoration inventory bound fails closed')
    i(D+44,0);i(D+52,16);relocated=alloc(48+len(body));put(relocated,raw(f,48)+body);relocated_obj=alloc(0x80);q(relocated_obj,B+0xbc50ce8);q(relocated_obj+0x58,relocated)
    check(invoke(relocated_obj)==relocated and ui(D+28)==2,'immutable definition limit fails closed')
    # Measure only native callback dispatch, excluding Python's per-call loop.
    # This is an ordinary, unrelated warm method: no discovery, scan or clone.
    plain=alloc(0x80);definition=alloc(80);q(plain,B+0xbc50ce8);q(plain+0x58,definition);i(definition+24,17)
    baseline=C+0x8000
    put(baseline,bytes.fromhex('488d14d049bb')+struct.pack('<Q',B+0xfa7dd40)+bytes.fromhex('498913488b4658c3'))
    def loop(target,address):
        code=bytearray(bytes.fromhex('565341544883ec20488bf18bda49bc')+struct.pack('<Q',target))
        again=len(code);code.extend(bytes.fromhex('33c033d241ffd4ffcb75'));code.append((again-(len(code)+1))&255);code.extend(bytes.fromhex('4883c420415c5b5ec3'));put(address,code)
        return c.CFUNCTYPE(None,c.c_uint64,c.c_uint32)(address)
    before=loop(baseline,C+0xb000);after=loop(C,C+0xc000);samples={'before':[],'after':[]};cpu={'before':[],'after':[]};iterations=5000000
    for sample in range(21):
        for name,fn in ([('before',before),('after',after)] if sample%2 else [('after',after),('before',before)]):
            start=time.perf_counter_ns();start_cpu=time.process_time_ns();fn(plain,iterations);cpu[name].append((time.process_time_ns()-start_cpu)/iterations);samples[name].append((time.perf_counter_ns()-start)/iterations)
    performance={name:dict(medianNs=statistics.median(v),slowP95Ns=sorted(v)[19],cpuAggregateNs=sum(cpu[name])/len(cpu[name])) for name,v in samples.items()}
    performance.update(context='Local mock native frame dispatch only; does not measure installed menu latency',samples=21,iterationsPerSample=iterations,cpuLimit='Windows process accounting is quantized; aggregate CPU estimate only',retainedNativeAllocationBytes=65536+16384,cloneLimit=16,receiverInventoryLimit=128)
    result=dict(passed=len(passed),checks=passed,performance=performance,noGameProcessAccess=True,liveAcceptance=False)
    print(json.dumps(result,indent=2))


if __name__=='__main__':main()
