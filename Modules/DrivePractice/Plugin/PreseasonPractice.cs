using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Region=SituationalPractice.NativeCompatibility.Region;

namespace SituationalPractice
{
    // Bind the actual Practice menu reference, not a replacement hub asset.
    // All discovery runs on the helper worker; the callback only checks its
    // leased row and a bounded immutable ownership/metadata proof.
    internal sealed class PreseasonPracticeBinding
    {
        internal const int Limit=384,SlotBytes=8192;
        internal long Row,Context,Parent;
        internal readonly List<long[]> Proof=new List<long[]>();
        internal byte[] Header;
        private readonly Func<long,int,byte[]> read;
        private int budget;
        private PreseasonPracticeBinding(Func<long,int,byte[]> source){read=source;}
        private byte[] Read(long p,int n,bool proof=false)
        {
            if(p<0x10000||p>=0x800000000000L||n<1||n>65536||(budget+=n)>4*1024*1024)throw new InvalidOperationException("Practice availability discovery exceeds bounds.");
            byte[] b=read(p,n);if(b==null||b.Length!=n)throw new InvalidOperationException("Practice availability native read unavailable.");
            if(proof)for(int k=0;k<n;k+=8){long at=p+k;bool exists=false;foreach(var item in Proof)if(item[0]==at){exists=true;break;}if(exists)continue;
                byte[] word=k+8<=n?b:Read(at,8);Proof.Add(new[]{at,BitConverter.ToInt64(word,k+8<=n?k:0)});if(Proof.Count>Limit)throw new InvalidOperationException("Practice availability proof exceeds bounds.");}
            return b;
        }
        private long Q(long p,bool proof=true){return BitConverter.ToInt64(Read(p,8,proof),0);}
        private int I(long p,bool proof=true){return BitConverter.ToInt32(Read(p,4,proof),0);}
        private void Eq(long p,long expected){if(Q(p)!=expected)throw new InvalidOperationException("Practice availability owner differs.");}
        private string Text(long p,bool proof=false)
        {
            if(p==0)return String.Empty;
            var bytes=new List<byte>();for(int n=0;n<128;n+=8)foreach(byte ch in Read(p+n,8,proof)){if(ch==0)return Encoding.ASCII.GetString(bytes.ToArray());if(ch<32||ch>126)throw new InvalidOperationException("Invalid Practice schema name.");bytes.Add(ch);}throw new InvalidOperationException("Practice schema name exceeds bounds.");
        }
        private string Sso(long p,bool proof=false)
        {byte[] b=Read(p,16,proof);if((b[15]&128)!=0)return Text(BitConverter.ToInt64(b,0),proof);if(b[15]>15)throw new InvalidOperationException("Invalid Practice field name.");return Encoding.ASCII.GetString(b,0,15-b[15]);}
        private long Find(long owner,long beginAt,long endAt,long vt,string name,long image)
        {
            long a=Q(owner+beginAt),z=Q(owner+endAt);if(z<a||(z-a)%8!=0||z-a>65536)throw new InvalidOperationException("Practice table catalog exceeds bounds.");
            byte[] entries=Read(a,(int)(z-a));long found=0,slot=0;
            for(int n=0;n<entries.Length;n+=8){long table=BitConverter.ToInt64(entries,n);if(table==0||Q(table,false)!=image+vt)continue;long schema=Q(table+8,false);if(Text(Q(schema+24,false))!=name)continue;if(found!=0)throw new InvalidOperationException("Ambiguous Practice table "+name);found=table;slot=a+n;}
            if(found==0)throw new InvalidOperationException("Practice table is not loaded: "+name);Eq(slot,found);Eq(found,image+vt);long desc=Q(found+8);Text(Q(desc+24),true);return found;
        }
        private long Field(long schema,int index,string name,int kind)
        {
            long a=Q(schema+64),z=Q(schema+72);if(z<a||(z-a)%88!=0||z-a>0x40000||index<0||index>=(z-a)/88)throw new InvalidOperationException("Practice field schema exceeds bounds.");
            long f=a+index*88;if(Sso(f,true)!=name||I(f+64)!=kind)throw new InvalidOperationException("Unsupported Practice field: "+name);Read(f+48,40,true);return f;
        }
        private void Enum(long field,Dictionary<int,string> meanings)
        {
            long schema=Q(field+80),a=Q(schema+64),z=Q(schema+72);if(z<a||(z-a)%88!=0||z-a>65536)throw new InvalidOperationException("Practice enum exceeds bounds.");
            foreach(var meaning in meanings){long found=0;for(long p=a;p<z;p+=88)if(I(p+72,false)==meaning.Key&&Sso(p)==meaning.Value){if(found!=0)throw new InvalidOperationException("Ambiguous Practice enum.");found=p;}if(found==0)throw new InvalidOperationException("Unsupported Practice enum.");Sso(found,true);I(found+72);}
        }
        internal static PreseasonPracticeBinding Capture(Func<long,int,byte[]> source,long image)
        {
            var b=new PreseasonPracticeBinding(source);if(b.I(image+0xf410dd0,false)!=3)throw new InvalidOperationException("Waiting for offline Dynasty.");uint league=(uint)b.I(image+0xf56fe88,false);if(league==0||league==uint.MaxValue)throw new InvalidOperationException("Waiting for Dynasty identity.");
            long manager=b.Q(image+0xfa6c3f8);b.Eq(manager,image+0xbab6698);if((b.Q(manager+0x7b1)&255)>1)throw new InvalidOperationException("Career activation state is invalid.");
            long career=b.Q(manager+0x468),owner=b.Q(manager+0x460),ui=b.Q(manager+0x470);b.Eq(career,image+0xbcf77f8);b.Eq(career+0x20,owner);b.Eq(ui,image+0xbd88208);
            long db=b.Q(career+0x238);b.Context=db;long vt=b.Q(db);
            if(vt==image+0xbd1afd8){long service=b.Q(career+0x230),binding=b.Q(career+0x240);b.Eq(service,image+0xb4e95f8);b.Eq(binding,service);b.Context=b.Q(binding+8);b.Eq(b.Context,image+0xbd1b078);b.Eq(b.Context+0x1a8,db);}
            else if(vt!=image+0xbd1b078)throw new InvalidOperationException("Unknown Dynasty database.");
            b.Parent=b.Q(b.Context+0x1a8);b.Eq(b.Parent,image+0xbd1afd8);
            long hub=b.Find(b.Parent,0x200,0x208,0xbd1bc38,"HUBMenuItem",image),hubSchema=b.Q(hub+8),packed=b.Q(hub+0x38);
            long canShow=b.Field(hubSchema,3,"CanShow",9),menu=b.Field(hubSchema,9,"MenuItem",3);b.Enum(menu,new Dictionary<int,string>{{19,"Practice"}});
            int words=b.I(packed+12),rows=b.I(packed+16),first=b.I(packed+24);if(words<1||words>128||rows<1||rows>1024||first<8||first>65536)throw new InvalidOperationException("Practice menu rows exceed bounds.");
            int refBit=b.I(packed+32+3*4),itemBit=b.I(packed+32+9*4),width=BitConverter.ToUInt16(b.Read(menu+48,2),0);
            if(refBit<0||refBit%32!=0||refBit+32>words*32||itemBit<0||width<1||width>16||itemBit%32+width>32||itemBit+width>words*32)throw new InvalidOperationException("Unsupported packed Practice menu.");
            uint reference=0;int found=0;var refs=new List<uint>();
            for(int n=0;n<rows;n++){long row=packed+((long)first+n*words)*4;uint r=(uint)b.I(row+refBit/8);refs.Add(r);uint item=((uint)b.I(row+itemBit/32*4)>>(itemBit%32))&((1u<<width)-1);if(item==19){reference=r;found++;}}
            if(found!=1||reference!=0x10e0034)throw new InvalidOperationException("Practice availability reference differs.");int uses=0;foreach(uint r in refs)if(r==reference)uses++;if(uses!=1)throw new InvalidOperationException("Practice rule is shared by another menu item.");
            long table=b.Find(b.Parent,0x200,0x208,0xbd1ac30,"HUBMenuItem_CanShow",image);b.Eq(table+0x10,b.Parent);b.Eq(table+8,b.Q(canShow+80));
            long start=b.Q(table+0x50),end=b.Q(table+0x58);int record=(int)(reference&0x1ffff);if(end<start||(end-start)%8!=0||end-start>65536||record>=(end-start)/8)throw new InvalidOperationException("Practice script rows exceed bounds.");
            b.Row=b.Q(start+record*8);b.Eq(b.Row,image+0xbd1b320);b.Eq(b.Row+0x10,table);if(b.I(b.Row+0x18)!=record)throw new InvalidOperationException("Practice script identity differs.");b.Eq(b.Row+0x68,image+0xbd1b380);
            // These native vector headers have unspecified padding after
            // their ushort count/capacity pair. It is not a semantic field.
            b.Header=b.Read(b.Row+0x30,40,true);if(BitConverter.ToUInt32(b.Header,16)!=0x160016||BitConverter.ToUInt32(b.Header,32)!=0x10001)throw new InvalidOperationException("Practice script vector differs.");
            long code=BitConverter.ToInt64(b.Header,8),locals=BitConverter.ToInt64(b.Header,24);byte[] actual=b.Read(code,528,true);if(!NativeRuntime.PreseasonCodeMatches(actual)||b.Q(locals)!=1)throw new InvalidOperationException("Practice availability instructions or locals differ.");
            long season=b.Find(b.Context,0x1c0,0x1c8,0xbd1bc38,"SeasonInfo",image),settings=b.Find(b.Context,0x1c0,0x1c8,0xbd1bc38,"LeagueSetting",image);
            long stage=b.Field(b.Q(season+8),5,"CurrentStage",3);b.Enum(stage,new Dictionary<int,string>{{0,"PreSeason"},{1,"NFLSeason"},{2,"OffSeason"}});b.Field(b.Q(season+8),6,"CurrentWeek",2);b.Field(b.Q(settings+8),91,"IsSuperstar",1);
            if(!b.Current(source))throw new InvalidOperationException("Practice database changed during discovery.");return b;
        }
        internal bool Current(Func<long,int,byte[]> source){foreach(var p in Proof)if(BitConverter.ToInt64(source(p[0],8),0)!=p[1])return false;return true;}
        internal byte[] Serialize(long address)
        {
            var bytes=new byte[SlotBytes];Action<int,long> q=(at,value)=>Array.Copy(BitConverter.GetBytes(value),0,bytes,at,8);
            q(0,Row+0x68);q(8,Context);q(16,Parent);q(24,Proof.Count);q(32,address+0x1a00);
            for(int n=0;n<Proof.Count;n++){q(64+n*16,Proof[n][0]);q(72+n*16,Proof[n][1]);}
            Array.Copy(Header,0,bytes,0x1a00,40);q(0x1a08,address+0x1b00);Array.Copy(NativeRuntime.PreseasonProgram(true),0,bytes,0x1b00,528);return bytes;
        }
    }

    public sealed partial class NativeRuntime
    {
        internal const long PreseasonSite=0x806d0d8;
        internal static readonly byte[] PreseasonOriginal=Hex("488d53c8488d4c2428e85ac3ffff");
        internal static readonly Region[] PreseasonContracts={
            new Region(0x806d070,333,"0782b2a64f4a2713a976dc0f316814c0d73689dc2fdd5532a2a75acee4921870"),
            new Region(0x8069440,621,"a030d84b33bbf84c66ffc15eb9ddaba0ecdb0eef471571026c1ab8a970c56ae0"),
            new Region(0x8069720,152,"4d921190ee1e2779fa185430c5584e134fc75df61e05886abe60b95d4fdd2e4f")};
        internal static byte[] PreseasonProgram(bool preseason)
        {
            int[] ops={0,47,9,17,1,71,57,75,9,15,31,27,67,64,57,75,9,16,66,64,47,21};
            int[] index={0,0,1,6,0,0,0,0,1,5,806,1,0,0,0,0,2,91,0,0,0,0};
            var bytes=new byte[528];for(int n=0;n<22;n++){int kind=n==0?1:n==4||n==7||n==15?2:-1;long value=n==0?1:n==7?7:n==15?5:0;
                Array.Copy(BitConverter.GetBytes(kind),0,bytes,n*24,4);Array.Copy(BitConverter.GetBytes(value),0,bytes,n*24+8,8);Array.Copy(BitConverter.GetBytes((ushort)(n==12&&preseason?70:ops[n])),0,bytes,n*24+16,2);Array.Copy(BitConverter.GetBytes((ushort)index[n]),0,bytes,n*24+18,2);}return bytes;
        }
        internal static bool PreseasonCodeMatches(byte[] bytes){return Equal(bytes,PreseasonProgram(false));}
        internal static byte[] PreseasonTemplate(long address)
        {
            var bytes=new byte[PreseasonPracticeBinding.SlotBytes];Action<int,long> q=(at,value)=>Array.Copy(BitConverter.GetBytes(value),0,bytes,at,8);
            q(8,address+64);q(16,0x160016);q(24,address+600);q(32,0x10001);q(600,1);
            Array.Copy(PreseasonProgram(true),0,bytes,64,528);Array.Copy(PreseasonProgram(false),0,bytes,640,528);return bytes;
        }
        internal static void VerifyPreseason(Func<long,int,byte[]> read,long image)
        {using(var sha=SHA256.Create())foreach(var r in PreseasonContracts)if(BitConverter.ToString(sha.ComputeHash(read(image+r.Rva,r.Length))).Replace("-","").ToLowerInvariant()!=r.Hash)throw new InvalidOperationException("Practice availability native fingerprint differs at "+r.Rva.ToString("x"));}
        internal static byte[] BuildPreseasonPractice(long image,long data)
        {
            var b=new Emitter();b.H("488d53c8488d4c2428");b.H(MiniSave);MiniAddress(b,"49bb",data);
            b.H("f041ff431849895b2041833b01");b.J("0f85","native");
            // The first hub is built before the worker can publish a new
            // database generation. Match its currently leased native row at
            // invocation time instead; no table scans or allocations here.
            b.H("837bb034");b.J("0f85","native");
            MiniAddress(b,"48b8",image+0xbd1b380);b.H("483903");b.J("0f85","native");
            MiniAddress(b,"48b8",image+0xbd1b320);b.H("48394398");b.J("0f85","native");
            b.H("f041ff432841c7432c01000000");
            MiniAddress(b,"48b8",image+0xf410dd0);b.H("8b0041894340");MiniAddress(b,"48b8",image+0xf56fe88);b.H("8b0041894344");
            MiniAddress(b,"48b8",image+0xfa6c3f8);b.H("488b004885c0");b.J("0f84","refuse");b.H("0fb680b107000041894348");
            MiniScope(b,image,data,false,"refuse");b.H("41c7432c02000000");
            // Availability is constructed before CareerManager's gameplay
            // active byte is set. Prove the loaded offline career/database/UI
            // owners here; gameplay launch adapters retain their active gate.
            MiniCareer(b,image,"refuse",false);b.H("41c7432c03000000");
            MiniAddress(b,"49ba",image+0xbd1b078);b.H("4c3910");b.J("0f85","parent");b.H("488b80a8010000");
            b.Label("parent");MiniAddress(b,"49ba",image+0xbd1afd8);b.H("4885c0");b.J("0f84","refuse");b.H("4c3910");b.J("0f85","refuse");
            b.H("41c7432c030000004c8b63a84d85e4");b.J("0f84","refuse");b.H("4939442410");b.J("0f85","refuse");
            MiniAddress(b,"49ba",image+0xbd1ac30);b.H("4d391424");b.J("0f85","refuse");
            b.H("41c7432c04000000498b4424084885c0");b.J("0f84","refuse");MiniAddress(b,"49ba",image+0xbd1ae90);b.H("4c3910");b.J("0f85","refuse");
            b.H("488b40184885c0");b.J("0f84","refuse");MiniImmediateText(b,"HUBMenuItem_CanShow","refuse");
            b.H("41c7432c05000000817bd816001600");b.J("0f85","refuse");b.H("817be801000100");b.J("0f85","refuse");
            b.H("488b43e04885c0");b.J("0f84","refuse");b.H("48833801");b.J("0f85","refuse");
            b.H("41c7432c060000004c8b73d04d85f6");b.J("0f84","refuse");b.H("4d8b6b38b942000000");
            b.Label("proof");b.H("498b06493b4500");b.J("0f85","refuse");b.H("4983c6084983c508ffc9");b.J("0f85","proof");
            b.H("41c7432c07000000498b43304889442460f041ff4310");b.J("e9","native");
            b.Label("refuse");MiniAddress(b,"49bb",data);b.H("f041ff4314");
            b.Label("native");b.H(MiniRestore);
            // Replay the original CALL with the original stack and arguments.
            b.H("ff1502000000eb08");b.Q(image+0x8069440);b.Raw(Jump(image+0x806d0e6));return b.Finish();
        }
        internal sealed class PreseasonPracticeRuntime:IDisposable
        {
            private readonly NativeRuntime io;private readonly byte[] replacement;private bool exposed;private long program;private int slots,applied,refused,evaluations;private PreseasonPracticeBinding binding;private string error;
            internal PreseasonPracticeRuntime(int pid,Action<string> log)
            {
                io=new NativeRuntime(pid,log,false);
                try{VerifyPreseason(io.Read,io.image);io.data=VirtualAllocEx(io.handle,IntPtr.Zero,new UIntPtr(4096),0x3000,4).ToInt64();io.code=VirtualAllocEx(io.handle,IntPtr.Zero,new UIntPtr(4096),0x3000,4).ToInt64();program=VirtualAllocEx(io.handle,IntPtr.Zero,new UIntPtr(PreseasonPracticeBinding.SlotBytes),0x3000,4).ToInt64();if(io.data==0||io.code==0||program==0)throw new InvalidOperationException("Cannot allocate Practice availability adapter.");
                    // Constructor and interpreter borrow this program header;
                    // its allocator is never used, and its one bool local is
                    // copied into the native invocation's own local vector.
                    var template=PreseasonTemplate(program);
                    io.Write(program,template);io.Write(io.data+48,BitConverter.GetBytes(program));io.Write(io.data+56,BitConverter.GetBytes(program+640));uint templateOld;
                    if(!VirtualProtectEx(io.handle,new IntPtr(program),new UIntPtr(PreseasonPracticeBinding.SlotBytes),2,out templateOld))throw new InvalidOperationException("Cannot protect Practice expression input.");
                    byte[] code=BuildPreseasonPractice(io.image,io.data);if(code.Length>4096)throw new InvalidOperationException("Practice availability code exceeds bounds.");io.Write(io.code,code);uint old;if(!VirtualProtectEx(io.handle,new IntPtr(io.code),new UIntPtr(4096),0x20,out old))throw new InvalidOperationException("Cannot protect Practice availability adapter.");FlushInstructionCache(io.handle,new IntPtr(io.code),new UIntPtr(4096));replacement=Jump(io.code);
                    using(var freeze=new FrozenThreads(io.game,io.image,new[]{PreseasonSite},new[]{PreseasonOriginal})){VerifyPreseason(io.Read,io.image);exposed=true;try{io.PatchBytes(io.image+PreseasonSite,replacement);}catch{if(PartialWriteOwned(io.Read(io.image+PreseasonSite,14),PreseasonOriginal,replacement))io.PatchBytes(io.image+PreseasonSite,PreseasonOriginal);throw;}}
                    io.Write(io.data,BitConverter.GetBytes(1));io.log("Preseason Practice availability adapter attached independently; native offline scope and exact original rule required. No shared assets or saved records changed.");Poll();
                }catch{if(!exposed){if(program!=0)VirtualFreeEx(io.handle,new IntPtr(program),UIntPtr.Zero,0x8000);if(io.code!=0)VirtualFreeEx(io.handle,new IntPtr(io.code),UIntPtr.Zero,0x8000);if(io.data!=0)VirtualFreeEx(io.handle,new IntPtr(io.data),UIntPtr.Zero,0x8000);}CloseHandle(io.handle);io.handle=IntPtr.Zero;io.game.Dispose();throw;}
            }
            internal void Poll()
            {
                if(!Equal(io.Read(io.image+PreseasonSite,14),replacement))throw new InvalidOperationException("Practice availability hook ownership changed.");
                try{
                    if(io.Int(io.image+0xf410dd0)!=3||io.Int(io.image+0xf56fe88)==0||io.Int(io.image+0xf56fe88)==-1){binding=null;return;}
                    if(binding==null||!binding.Current(io.Read)){
                        binding=null;var fresh=PreseasonPracticeBinding.Capture(io.Read,io.image);binding=fresh;slots++;error=null;io.log("Preseason Practice worker audit verified: Practice only; "+fresh.Proof.Count+" owner/schema/instruction checks; database generation "+slots+". One current audit retained; native adapter allocation fixed at 16 KiB.");
                    }
                }catch(Exception e){binding=null;if(error!=e.Message){error=e.Message;io.log("Preseason Practice worker audit pending: "+error+" Native calls still require the exact named rule and offline owner checks.");}}
                int a=io.Int(io.data+16),r=io.Int(io.data+20),total=io.Int(io.data+24);if(a!=applied||r!=refused||total!=evaluations){applied=a;refused=r;evaluations=total;io.log("Preseason Practice native evaluations="+a+", guarded refusals="+r+", all expressions="+total+", last interface=0x"+io.Long(io.data+32).ToString("x")+", target calls="+io.Int(io.data+40)+", stage="+io.Int(io.data+44)+", at-call session/league/gameplay-active="+io.Int(io.data+64)+"/"+io.Int(io.data+68)+"/"+io.Int(io.data+72)+". Menu/launch acceptance is separate.");}
            }
            public void Dispose()
            {
                if(io.handle==IntPtr.Zero)return;
                if(!io.game.HasExited){io.Write(io.data,new byte[4]);using(var freeze=new FrozenThreads(io.game,io.image,new[]{PreseasonSite},new[]{PreseasonOriginal})){if(!Equal(io.Read(io.image+PreseasonSite,14),replacement))throw new InvalidOperationException("Practice availability ownership changed; foreign hook retained.");io.PatchBytes(io.image+PreseasonSite,PreseasonOriginal);}}
                // In-flight contexts borrow immutable inputs. Retain exposed
                // pages through process exit, including after hook restoration.
                CloseHandle(io.handle);io.handle=IntPtr.Zero;io.game.Dispose();
            }
        }
    }
}
