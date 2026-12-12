using System;
using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using Region = SituationalPractice.NativeCompatibility.Region;

namespace SituationalPractice
{
    internal static class PracticeTimePolicy
    {
        // Verified native SetTimeOfDay conversion: keys 0..3 -> minutes.
        internal static readonly int[] Minutes={720,930,1080,1200};
        internal static uint Mix(uint value)
        {unchecked{value^=value>>16;value*=0x7feb352d;value^=value>>15;value*=0x846ca68b;return value^(value>>16);}}
        internal static int Bucket(uint mixed){return (int)(mixed%10);}
        internal static int Choose(uint state){return Fallback(Bucket(Mix(state)));}
        internal static int Fallback(int bucket){return bucket<3?720:bucket<6?930:bucket<9?1080:1200;}
        internal static int FirstSunday(int year){return 1+(7-(int)new DateTime(year,11,1).DayOfWeek)%7;}
        internal static int SeasonMode(int year,int stage,int phase,int week,int championship)
        {
            if(year<1900||year>4095||week<0||week>31||championship<1||championship>31)return 0;
            if(stage==0&&phase==0)return 1;
            if(stage==1&&phase==1)return week>=championship?2:1;
            if((stage==1&&phase>=2&&phase<=5)||(stage==2&&phase==6))return 2;
            return 0;
        }
        internal static int Seasonal(int bucket,int season,int mode,int year,int month,int day)
        {
            if(mode<1||mode>2||season<1900||season>4095||year<season||year>season+1||month<1||month>12||day<1||day>DateTime.DaysInMonth(year,month)||(mode==1&&year!=season))return Fallback(bucket);
            if(mode==2)return 1200;
            return month>11||(month==11&&day>=FirstSunday(year))?1080:(bucket<5?720:930);
        }
    }
    // Read-only, bounded SeasonInfo discovery on the helper worker. The native
    // selection path checks the captured ownership/metadata/packed words again;
    // no database scans, DateTime calls or allocations run in a UI callback.
    internal sealed class PracticeSeasonBinding
    {
        internal const int Limit=184,SlotBytes=3072;
        internal int Year,Mode,Week,Championship,Phase;
        internal readonly List<long[]> Proof=new List<long[]>();
        private readonly Func<long,int,byte[]> read;
        private int bytes;
        private PracticeSeasonBinding(Func<long,int,byte[]> source){read=source;}
        private byte[] Read(long at,int length,bool proof=true)
        {
            if(at<0x10000||at>=0x800000000000L||length<1||length>65536||(bytes+=length)>1024*1024)throw new InvalidOperationException("Season context read exceeds bounds.");
            byte[] value=read(at,length);if(value==null||value.Length!=length)throw new InvalidOperationException("Season context unavailable.");
            if(proof){for(int offset=0;offset<length;offset+=8){long p=at+offset;bool found=false;foreach(var item in Proof)if(item[0]==p){found=true;break;}if(found)continue;
                byte[] word=offset+8<=length?value:Read(p,8,false);long v=BitConverter.ToInt64(word,offset+8<=length?offset:0);Proof.Add(new[]{p,v});if(Proof.Count>Limit)throw new InvalidOperationException("Season context proof exceeds bounds.");}}
            return value;
        }
        private long Q(long at,bool proof=true){return BitConverter.ToInt64(Read(at,8,proof),0);}
        private int I(long at,bool proof=true){return BitConverter.ToInt32(Read(at,4,proof),0);}
        private string Text(long at,bool proof=true)
        {
            if(at==0)return String.Empty;var text=new List<byte>();for(int i=0;i<128;i+=8){byte[] part=Read(at+i,8,proof);foreach(byte ch in part){if(ch==0)return Encoding.ASCII.GetString(text.ToArray());if(ch<32||ch>126)throw new InvalidOperationException("Invalid season metadata string.");text.Add(ch);}}
            throw new InvalidOperationException("Season metadata string exceeds bounds.");
        }
        private string Sso(long at,bool proof=true)
        {
            byte[] word=Read(at,16,proof);if((word[15]&128)!=0)return Text(BitConverter.ToInt64(word,0),proof);
            if(word[15]>15)throw new InvalidOperationException("Invalid season metadata short string.");return Encoding.ASCII.GetString(word,0,15-word[15]);
        }
        private void Eq(long at,long value){if(Q(at)!=value)throw new InvalidOperationException("Season context ownership differs.");}
        private int Field(long schema,long data,int first,int words,string name,int kind,Dictionary<int,string> labels=null)
        {
            long begin=Q(schema+64),end=Q(schema+72);if(end<begin||(end-begin)%88!=0||end-begin>0x40000)throw new InvalidOperationException("Invalid SeasonInfo schema.");
            long found=0;int index=0;
            for(long p=begin;p<end;p+=88)if(Sso(p,false)==name){if(found!=0)throw new InvalidOperationException("Ambiguous SeasonInfo field.");found=p;index=(int)((p-begin)/88);}
            if(found==0)throw new InvalidOperationException("Missing SeasonInfo "+name);
            Sso(found);byte[] meta=Read(found+48,40);int width=BitConverter.ToUInt16(meta,0),minimum=BitConverter.ToInt32(meta,8),actualKind=BitConverter.ToInt32(meta,16);
            if(actualKind!=kind||width<1||width>32||(kind==3&&minimum!=0))throw new InvalidOperationException("Unsupported SeasonInfo field encoding.");
            int bit=I(data+32+index*4);if(bit<0||bit%32+width>32||(long)bit+width>(long)words*32)throw new InvalidOperationException("Invalid SeasonInfo packed offset.");
            uint raw=BitConverter.ToUInt32(Read(data+((long)first+bit/32)*4,4),0)>>(bit%32);raw&=width==32?uint.MaxValue:(1u<<width)-1;
            if(labels!=null){long descriptor=BitConverter.ToInt64(meta,32),a=Q(descriptor+64),z=Q(descriptor+72);if(z<a||(z-a)%88!=0||z-a>0x20000)throw new InvalidOperationException("Invalid season enum.");
                foreach(var expected in labels){bool match=false;for(long p=a;p<z;p+=88)if(I(p+72,false)==expected.Key&&Sso(p,false)==expected.Value){if(match)throw new InvalidOperationException("Ambiguous season enum.");Sso(p);I(p+72);match=true;}if(!match)throw new InvalidOperationException("Unsupported season enum meaning.");}}
            return checked((int)((long)raw+(kind==2?minimum:0)));
        }
        internal static PracticeSeasonBinding Capture(Func<long,int,byte[]> source,long image)
        {
            var b=new PracticeSeasonBinding(source);if(b.I(image+0xf410dd0)!=3)throw new InvalidOperationException("Not an offline Dynasty.");long league=b.Q(image+0xf56fe88);if((uint)league==0||(uint)league==uint.MaxValue)throw new InvalidOperationException("Missing Dynasty.");
            long manager=b.Q(image+0xfa6c3f8);b.Eq(manager,image+0xbab6698);if((b.Q(manager+0x7b1)&255)!=1)throw new InvalidOperationException("Career unavailable.");
            long career=b.Q(manager+0x468),owner=b.Q(manager+0x460),ui=b.Q(manager+0x470);b.Eq(career,image+0xbcf77f8);b.Eq(ui,image+0xbd88208);b.Eq(career+0x20,owner);
            long db=b.Q(career+0x238),context=db;long vt=b.Q(db);
            if(vt==image+0xbd1afd8){long service=b.Q(career+0x230),binding=b.Q(career+0x240);b.Eq(service,image+0xb4e95f8);b.Eq(binding,service);context=b.Q(binding+8);b.Eq(context,image+0xbd1b078);b.Eq(context+0x1a8,db);}
            else if(vt!=image+0xbd1b078)throw new InvalidOperationException("Unsupported Dynasty database.");
            long begin=b.Q(context+0x1c0),end=b.Q(context+0x1c8);if(end<begin||(end-begin)%8!=0||end-begin>65536)throw new InvalidOperationException("Season catalog exceeds bounds.");
            long selected=0,slot=0;byte[] catalog=b.Read(begin,(int)(end-begin),false);
            for(int n=0;n<catalog.Length;n+=8){long table=BitConverter.ToInt64(catalog,n);if(table==0||b.Q(table,false)!=image+0xbd1bc38)continue;long schema=b.Q(table+8,false);if(b.Text(b.Q(schema+24,false),false)!="SeasonInfo")continue;if(selected!=0)throw new InvalidOperationException("Ambiguous active SeasonInfo.");selected=table;slot=begin+n;}
            if(selected==0)throw new InvalidOperationException("SeasonInfo unavailable.");b.Eq(slot,selected);b.Eq(selected,image+0xbd1bc38);long desc=b.Q(selected+8),packed=b.Q(selected+0x38);b.Text(b.Q(desc+24));
            int words=b.I(packed+12),rows=b.I(packed+16),first=b.I(packed+24),free=b.I(packed+28);
            if(rows!=1||words<1||words>128||first<8||first>65536||free==0)throw new InvalidOperationException("SeasonInfo row is unavailable or invalid.");
            b.Year=b.Field(desc,packed,first,words,"CurrentSeasonYear",2);b.Week=b.Field(desc,packed,first,words,"CurrentWeek",2);b.Championship=b.Field(desc,packed,first,words,"RegularSeasonWeekConferenceChampionship",2);
            int stage=b.Field(desc,packed,first,words,"CurrentStage",3,new Dictionary<int,string>{{0,"PreSeason"},{1,"NFLSeason"},{2,"OffSeason"}});
            b.Phase=b.Field(desc,packed,first,words,"CurrentWeekType",3,new Dictionary<int,string>{{0,"PreSeason"},{1,"RegularSeason"},{2,"FirstPlayoff_"},{3,"BowlSeason2"},{4,"BowlSeason3"},{5,"NationalChampionship"},{6,"OffSeason"}});
            b.Mode=PracticeTimePolicy.SeasonMode(b.Year,stage,b.Phase,b.Week,b.Championship);if(b.Mode==0)throw new InvalidOperationException("Unsupported season phase or championship boundary.");
            foreach(var proof in b.Proof)if(BitConverter.ToInt64(source(proof[0],8),0)!=proof[1])throw new InvalidOperationException("Season changed during capture.");return b;
        }
        internal byte[] Serialize()
        {
            var result=new byte[SlotBytes-8];Action<int,int> put=(at,value)=>Array.Copy(BitConverter.GetBytes(value),0,result,at-8,4);
            put(8,Proof.Count);put(12,Mode);put(16,Year);put(20,PracticeTimePolicy.FirstSunday(Year));
            for(int n=0;n<Proof.Count;n++){Array.Copy(BitConverter.GetBytes(Proof[n][0]),0,result,64-8+n*16,8);Array.Copy(BitConverter.GetBytes(Proof[n][1]),0,result,72-8+n*16,8);}return result;
        }
        internal bool Current(Func<long,int,byte[]> source)
        {foreach(var proof in Proof){byte[] value=source(proof[0],8);if(value==null||value.Length!=8||BitConverter.ToInt64(value,0)!=proof[1])return false;}return true;}
    }
    // GameInfoSettings is the transient launch TDF used by weather/lighting.
    // It is NOT a saved profile or SeasonGame row. Bind by exact field name,
    // key and uint16 type rather than assuming the observed +0x3c offset.
    internal sealed class PracticeTimeOptionBinding
    {
        internal readonly long Table,Field,Name;
        internal long PracticeField,PracticeName;
        internal int PracticeOffset,PracticeIndex;
        internal readonly int Count,Index,Offset;
        private PracticeTimeOptionBinding(long table,long field,long name,int count,int index,int offset)
        {Table=table;Field=field;Name=name;Count=count;Index=index;Offset=offset;}
        internal static PracticeTimeOptionBinding Capture(Func<long,int,byte[]> read,long image)
        {
            Func<long,long> q=a=>BitConverter.ToInt64(read(a,8),0);
            Action<long,string> text=(a,s)=>{byte[] expected=Encoding.ASCII.GetBytes(s+"\0"),actual=read(a,expected.Length);if(actual==null||actual.Length!=expected.Length)throw new InvalidOperationException("Practice launch option metadata unavailable.");for(int i=0;i<expected.Length;i++)if(actual[i]!=expected[i])throw new InvalidOperationException("Practice launch option metadata differs.");};
            long service=q(image+0xe2f82e8);
            if(service==0||q(service)!=image+0xb2ac370)throw new InvalidOperationException("Native GameInfoSettings launch service unavailable.");
            if(q(image+0xb2ac370+0x80)!=image+0x90ae550||q(image+0xb2ac370+0x60)!=image+0x2ab0400||q(image+0xb2ac370+8)!=image+0x249ab50||q(image+0xb2ac370+0x90)!=image+0x249ac80)throw new InvalidOperationException("Native launch property API owner differs.");
            text(q(image+0xe3bf7e0+8),"FootballDBTdf::GameInfoSettings");text(q(image+0xe36b798+8),"uint16_t");
            if(BitConverter.ToInt32(read(image+0xe3bf7e0,4),0)!=11||BitConverter.ToInt32(read(image+0xe36b798,4),0)!=19)throw new InvalidOperationException("Native launch property type differs.");
            long table=q(image+0xe3bf7e0+48);int count=BitConverter.ToUInt16(read(image+0xe3bf7e0+56,2),0);
            if(table<0x10000||table>=0x800000000000L||(table&7)!=0||count<1||count>512)throw new InvalidOperationException("Native launch option table is unavailable or oversized.");
            PracticeTimeOptionBinding result=null;
            for(int i=0;i<count;i++){
                long field=table+i*48;byte[] row=read(field,48);if(row==null||row.Length!=48)throw new InvalidOperationException("Native launch option row unavailable.");
                uint flags=BitConverter.ToUInt32(row,32);if((flags&0xffffff00u)!=0x9f4be400u)continue;
                if(result!=null)throw new InvalidOperationException("Ambiguous native gameTimeOfDay field.");
                long name=BitConverter.ToInt64(row,8);int offset=BitConverter.ToUInt16(row,40);text(name,"gameTimeOfDay");
                if(flags!=0x9f4be400u||BitConverter.ToInt64(row,0)!=image+0xe36b798||offset<8||offset>0x7fe)throw new InvalidOperationException("Native gameTimeOfDay is not the supported scalar uint16 field.");
                result=new PracticeTimeOptionBinding(table,field,name,count,i,offset);
            }
            if(result==null)throw new InvalidOperationException("Native gameTimeOfDay field missing.");
            text(q(image+0xe36b748+8),"uint8_t");if(BitConverter.ToInt32(read(image+0xe36b748,4),0)!=17)throw new InvalidOperationException("Native practice discriminator type differs.");
            bool found=false;
            for(int i=0;i<count;i++){
                long field=table+i*48;byte[] row=read(field,48);uint flags=BitConverter.ToUInt32(row,32);if((flags&0xffffff00u)!=0x9f0d3900u)continue;
                if(found)throw new InvalidOperationException("Ambiguous native gamePracticeType field.");
                long name=BitConverter.ToInt64(row,8);int offset=BitConverter.ToUInt16(row,40);text(name,"gamePracticeType");
                if(flags!=0x9f0d3900u||BitConverter.ToInt64(row,0)!=image+0xe36b748||offset<8||offset>0x7ff||offset==result.Offset||offset==result.Offset+1)throw new InvalidOperationException("Native practice discriminator is not scalar uint8.");
                found=true;result.PracticeField=field;result.PracticeName=name;result.PracticeOffset=offset;result.PracticeIndex=i;
            }
            if(!found)throw new InvalidOperationException("Native gamePracticeType field missing.");return result;
        }
    }
    // Midgame Save redirects one call inside the otherwise unchanged source
    // projection. Trust only the observed DLL identity AND full live wrapper;
    // normalize those five bytes in a comparison copy, never in the game.
    internal static class PracticeTimeLaunchCompatibility
    {
        internal const long CallRva=0x7f1cb10,NativeTarget=0x2a6e3f0,EntryRva=0x27920;
        internal const int ModuleSize=3440640,WrapperLength=659;
        internal const string FileHash="2e159f51e841587cea91cf065482518488093f9e09bdbe85f4b77540974af10c";
        internal const string WrapperHash="eedafcb2ea75ff4d09357c3c5e0772d9da7f16a8bb156db8479eb8dc4649b4d8";
        internal static byte[] OriginalCall(){return new byte[]{0xe8,0xdb,0x18,0xb5,0xfa};}
        internal static bool Identity(string hash,long moduleBase,int size,long destination)
        {return hash==FileHash&&size==ModuleSize&&moduleBase>=0x10000&&destination==moduleBase+EntryRva;}
        private static bool Equal(byte[] a,byte[] b){if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
        private static string Hash(byte[] b){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
        private static long Destination(Func<long,int,byte[]> read,long image,byte[] call)
        {
            if(call==null||call.Length!=5||call[0]!=0xe8)throw new InvalidOperationException("Unknown launch source call; native practice time retained.");
            long relay=image+CallRva+5+BitConverter.ToInt32(call,1);if(relay<0x10000||relay>=0x800000000000L)throw new InvalidOperationException("Invalid launch source relay.");
            byte[] code=read(relay,12);
            if(code==null||code.Length!=12||code[0]!=0x48||code[1]!=0xb8||code[10]!=0xff||code[11]!=0xe0)throw new InvalidOperationException("Unsupported launch source relay; native practice time retained.");
            long destination=BitConverter.ToInt64(code,2);if(destination<0x10000||destination>=0x800000000000L)throw new InvalidOperationException("Invalid launch source wrapper.");return destination;
        }
        internal static Func<long,bool> CaptureOwner(Process game,Func<long,int,byte[]> read,long image)
        {
            byte[] call=read(image+CallRva,5);if(Equal(call,OriginalCall()))return null;
            long destination=Destination(read,image,call);
            foreach(ProcessModule module in game.Modules){
                long start=module.BaseAddress.ToInt64();if(destination!=start+EntryRva||module.ModuleMemorySize!=ModuleSize)continue;
                string hash;using(var file=Ace.DynastyCOT.StorageFile.OpenRead(module.FileName))using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant();
                if(Identity(hash,start,module.ModuleMemorySize,destination))return candidate=>candidate==destination;
            }
            throw new InvalidOperationException("Unverified launch source wrapper owner; native practice time retained.");
        }
        internal static byte[] Normalize(Func<long,int,byte[]> read,long image,byte[] region,Func<long,bool> owner)
        {
            const int offset=0x1e0;if(region==null||region.Length!=880)return region;
            byte[] call=new byte[5];Array.Copy(region,offset,call,0,5);if(Equal(call,OriginalCall()))return region;
            long destination=Destination(read,image,call);
            if(owner==null||!owner(destination))throw new InvalidOperationException("Unverified Midgame Save launch wrapper; native practice time retained.");
            byte[] code=read(destination,WrapperLength);if(code==null||code.Length!=WrapperLength||Hash(code)!=WrapperHash)throw new InvalidOperationException("Midgame Save launch wrapper code differs; native practice time retained.");
            byte[] copy=(byte[])region.Clone();Array.Copy(OriginalCall(),0,copy,offset,5);return copy;
        }
    }
    public sealed partial class NativeRuntime
    {
        internal sealed class PracticeTimeRetainedException : InvalidOperationException
        {internal PracticeTimeRetainedException(Exception cause):base("Practice time code was exposed before initialization failed. Restart the game before retrying. "+cause.Message,cause){}}
        internal const long PracticeTimeRva=0x7ab2637;
        internal static readonly byte[] PracticeTimeOriginal=Hex("c7879c050000cf03000083eb03740c");
        internal const long PracticeTimeFinalRva=0x7f1d5bb;
        internal static readonly byte[] PracticeTimeFinalOriginal=Hex("8b459c4c8d4578ba00e44b9f66898598000000498bcf");
        internal const long PracticeTimeMainRva=0x7ab4e0b;
        internal static readonly byte[] PracticeTimeMainOriginal=Hex("4c8d442458664489742478ba00e44b9f498bcf");
        internal static readonly Region[] PracticeTimeContracts={
            // Native launch-copy frame/source projection and clock publication.
            // GDA owns the separate entry and 7f17489 boundary; neither lies
            // in these regions. Only the separately pinned Midgame Save call may
            // be normalized in a comparison copy; no foreign hook is replaced.
            new Region(0x7f1c930,880,"ea9973684db38e418216cd4a4468375fb47e76ff5bb40e0883c00e315dae3cb5"),
            new Region(0x7f1d5a5,49,"87f8bd266e57cc3264c40b195aad1fba721c9a1964f93975f0ffca2130c296ff"),
            // Exact native date projections following the clock publication:
            // RSI+90 year, +92 month, +93 day. The shared settings date has not
            // been written yet at our handoff; never read its previous value.
            new Region(0x7f1d5d6,159,"0e3afbdade4a2ebe054749e376add9cd9889fbf679603d4417d112876eb3cf91"),
            new Region(0x7ab4a00,1192,"e78e606e6db4bf0fc0cd46e0c48bfbf1a6bd0a89153304831852371d12cd52bd"),
            // Excludes the separately owned mini-game setter ENTRY, but checks
            // its complete remaining body and the exact assignment boundary.
            new Region(0x7ab25e2,260,"14ed6fc146c641eafa403b1770563dab9ba5a8dfa018572ff66e376436951e29"),
            new Region(0x7f3a860,49,"b5e412229a9ee61a55f4cfef2e07760ac4b510ecb25089fac2a9bbf75403abae"),
            new Region(0x7ab2637,15,"936b77cf14b7e2280d752fb494663dc9aa2a48d1a2637d3365393a41d18b6bfe"),
            // Native property setter, full typed dispatch including its jump
            // table, and field-iterator validation. The shared key-based API
            // 90a1910 is owned by GDA; we do not replace or normalize its hook.
            new Region(0x90ae550,109,"f1a4e13256211ba45ab1a60dcb816e9b9134340ea8f6ec1f23c1ffe2ba31aa6c"),
            new Region(0x90ae290,704,"a602f5903da9cd9d14f0b3a601f4966747aad659d3f4b075e8c5afe97855da2d"),
            new Region(0x90aed20,259,"7da00f5a92c9384f0b26530e9e15133ae5bce5c1d4451e30989d67dfee078088"),
            new Region(0x2ab0400,5,"5ed4f46524a54bfcfbb342d18dee7ac6f6aafe1bb7ea16b1d753427b39ed72cc"),
            new Region(0x2aadc90,192,"3dee0cd44952bbc0710a9cf0af35bff72ea86f01731534db2eee9cea9c177342"),
        };
        internal static void VerifyPracticeTime(Func<long,int,byte[]> read,long image,Func<long,bool> launchOwner=null)
        {
            foreach(var region in PracticeTimeContracts){
                byte[] bytes=read(image+region.Rva,region.Length);string digest;
                if(region.Rva==0x7f1c930)bytes=PracticeTimeLaunchCompatibility.Normalize(read,image,bytes,launchOwner);
                if(bytes==null||bytes.Length!=region.Length)throw new InvalidOperationException("Practice time code is unavailable.");
                using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                if(digest!=region.Hash)throw new InvalidOperationException("Practice time contract differs at "+region.Rva.ToString("x")+". Native time retained.");
            }
            byte[] prefix=read(image+PracticeTimeRva,PracticeTimeOriginal.Length);
            if(prefix==null||!Equal(prefix,PracticeTimeOriginal))throw new InvalidOperationException("Practice time assignment has another owner.");
            prefix=read(image+PracticeTimeFinalRva,PracticeTimeFinalOriginal.Length);
            if(prefix==null||!Equal(prefix,PracticeTimeFinalOriginal))throw new InvalidOperationException("Practice launch-copy clock handoff has another owner.");
            prefix=read(image+PracticeTimeMainRva,PracticeTimeMainOriginal.Length);
            if(prefix==null||!Equal(prefix,PracticeTimeMainOriginal))throw new InvalidOperationException("Main-menu practice clock handoff has another owner.");
        }
        private static void TimeSimd(Emitter b,bool save)
        {
            // This is an INTERIOR native frame, already aligned to16 bytes.
            // 32-byte home + six volatile XMMs + iterator/ref/value locals.
            if(save)b.H("4881ecb000000031c048890424488944240848894424104889442418");
            for(int i=0;i<6;i++){b.H(save?"f30f7f":"f30f6f");b.B((byte)(0x84+i*8));b.H("24");b.I(32+i*16);}
            if(!save)b.H("4881c4b0000000");
        }
        private static void TimeOptionScope(Emitter b,long image,long data,string fail)
        {
            MiniAddress(b,"49bb",data);b.H("41837b2001");b.J("0f85",fail);
            MiniAddress(b,"48b8",image+0xe3bf7e0+48);b.H("488b0049394330");b.J("0f85",fail);
            b.H("4885c0");b.J("0f84",fail);b.H("418b4b3c413b4b38");b.J("0f83",fail);
            MiniAddress(b,"49ba",image+0xe3bf7e0+56);b.H("450fb71245395338");b.J("0f85",fail);
            b.H("486bc9304801c849394328");b.J("0f85",fail);
            MiniAddress(b,"49ba",image+0xe36b798);b.H("4c3910");b.J("0f85",fail);
            b.H("81782000e44b9f");b.J("0f85",fail);b.H("0fb74828413b4b24");b.J("0f85",fail);
            b.H("81f9fe070000");b.J("0f87",fail);b.H("4c8b50084d395358");b.J("0f85",fail);
            MiniAddress(b,"48b8",image+0xe2f82e8);b.H("488b004885c0");b.J("0f84",fail);
            MiniAddress(b,"49ba",image+0xb2ac370);b.H("4c3910");b.J("0f85",fail);
            MiniAddress(b,"49ba",image+0x90ae550);MiniAddress(b,"48b9",image+0xb2ac370+0x80);b.H("4c3911");b.J("0f85",fail);
            foreach(var target in new[]{new long[]{8,0x249ab50},new long[]{0x60,0x2ab0400},new long[]{0x90,0x249ac80}}){MiniAddress(b,"49ba",image+target[1]);MiniAddress(b,"48b9",image+0xb2ac370+target[0]);b.H("4c3911");b.J("0f85",fail);}
        }
        private static void TimeScope(Emitter b,long image,long data,string fail)
        {
            MiniAddress(b,"49bb",data);b.H("41833b01");b.J("0f85",fail);
            MiniAddress(b,"48b8",image+0xf410dd0);b.H("833803");b.J("0f85",fail);
            MiniAddress(b,"48b8",image+0xf56fe88);b.H("448b384183ffff");b.J("0f84",fail);
        }
        private static void TimeCareer(Emitter b,long image,string fail)
        {
            b.H("4585ff");b.J("0f84","time_main_menu");MiniCareer(b,image,fail);b.J("e9","time_career_valid");
            // Main-menu practice has LeagueID 0, inactive CareerManager and no
            // Career. It still needs the exact practice setter/script receiver,
            // offline session and native practice type; scheduled games cannot
            // acquire a time selection through this branch.
            b.Label("time_main_menu");MiniAddress(b,"48b8",image+0xfa6c3f8);b.H("488b004885c0");b.J("0f84",fail);
            MiniAddress(b,"49ba",image+0xbab6698);b.H("4c3910");b.J("0f85",fail);b.H("80b8b107000000");b.J("0f85",fail);b.H("4883b86804000000");b.J("0f85",fail);b.Label("time_career_valid");
        }
        internal static byte[] BuildPracticeTime(long image,long data)
        {
            if(image<=0||data<=0)throw new ArgumentException("Missing practice time runtime addresses.");
            var b=new Emitter();b.H(MiniSave);TimeScope(b,image,data,"time_native");
            // Only this real class setter's native script binding, in the
            // pre-launch Dynasty setup. No current match/config or practice
            // state may exist, so rep resets and mid-drill changes cannot roll.
            MiniAddress(b,"48b8",image+0x7b09c11);b.H("48398424c8000000");b.J("0f85","time_native");
            MiniAddress(b,"48b8",image+0xfa76350);b.H("483938");b.J("0f85","time_native");
            b.H("4885ff");b.J("0f84","time_native");MiniAddress(b,"48b8",image+0xbadc8f0);b.H("483907");b.J("0f85","time_native");
            b.H("80bfc405000001");b.J("0f85","time_native");b.H("83fb04");b.J("0f87","time_native");b.H("4585ff");b.J("0f85","time_supported_type");b.H("83fb04");b.J("0f84","time_native");b.Label("time_supported_type");
            MiniAddress(b,"48b8",image+0xd9fd898);b.H("8338ff");b.J("0f85","time_native");
            foreach(long global in new long[]{0xf652ee0,0xf879850}){MiniAddress(b,"48b8",image+global);b.H("48833800");b.J("0f85","time_native");}
            TimeCareer(b,image,"time_native");
            // A failed new selection must not reuse the preceding launch lease.
            MiniAddress(b,"49bb",data);b.H("41c7436400000000");
            TimeOptionScope(b,image,data,"option_unavailable");
            // Private independent PRNG; never consumes the game's RNG or
            // changes a profile/calendar/SeasonGame field. All RNG state lives in
            // our fixed data page, seeded once by the helper's OS RNG.
            b.H("b8b979379ef0410fc1431089c2c1ea1031d069c02d35eb7f89c2c1ea0f31d069c08ba66c8489c2c1ea1031d031d2b90a000000f7f1418993e800000089d083f803");b.J("0f82","time_noon");
            b.H("83f806");b.J("0f82","time_afternoon");b.H("83f809");b.J("0f82","time_evening");b.H("b8b0040000");b.J("e9","time_choice");
            b.Label("time_noon");b.H("b8d0020000");b.J("e9","time_choice");b.Label("time_afternoon");b.H("b8a2030000");b.J("e9","time_choice");b.Label("time_evening");b.H("b838040000");b.Label("time_choice");
            b.H("4189c6");TimeSimd(b,true);
            // FieldIterator{GameInfoSettings type, verified descriptor};
            // ValueReference{uint16_t type, pointer to chosen minute}.
            MiniAddress(b,"49bb",data);MiniAddress(b,"48b8",image+0xe3bf7e0);b.H("4889842480000000498b43284889842488000000");
            MiniAddress(b,"48b8",image+0xe36b798);b.H("4889842490000000488d8424a000000048898424980000004489b424a0000000");
            MiniAddress(b,"48b8",image+0xe2f82e8);b.H("488b0848898c24a8000000488d9424800000004c8d842490000000488b01ff9080000000");
            b.H("84c0");b.J("0f84","option_failed_frame");
            MiniAddress(b,"49bb",data);MiniAddress(b,"48b8",image+0xe2f82e8);b.H("488b00483b8424a8000000");b.J("0f85","option_failed_frame");
            b.H("418b4b24440fb714084539f2");b.J("0f85","option_failed_frame");
            // Do not write a cached adapter value after a context change.
            MiniAddress(b,"48b8",image+0xf56fe88);b.H("443938");b.J("0f85","option_failed_frame");
            MiniAddress(b,"48b8",image+0xfa76350);b.H("483938");b.J("0f85","option_failed_frame");
            MiniAddress(b,"48b8",image+0xd9fd898);b.H("8338ff");b.J("0f85","option_failed_frame");
            foreach(long global in new long[]{0xf652ee0,0xf879850}){MiniAddress(b,"48b8",image+global);b.H("48833800");b.J("0f85","option_failed_frame");}
            b.H("4489b79c0500004589730845897b0c458973484989bbc000000041895b6041c7436401000000f041ff4304f041ff431441c7431c00000000");
            TimeSimd(b,false);b.H(MiniRestore);b.J("e9","time_condition");
            b.Label("option_failed_frame");MiniAddress(b,"49bb",data);b.H("f041ff431841c7431c02000000");TimeSimd(b,false);b.J("e9","time_native");
            b.Label("option_unavailable");MiniAddress(b,"49bb",data);b.H("f041ff431841c7431c01000000");
            b.Label("time_native");b.H(MiniRestore);b.Raw(Sub(PracticeTimeOriginal,0,10));
            b.Label("time_condition");b.H("83eb03");b.J("0f84","time_special");b.Raw(Jump(image+PracticeTimeRva+PracticeTimeOriginal.Length));
            b.Label("time_special");b.Raw(Jump(image+0x7ab2652));
            byte[] result=b.Finish();if(result.Length>4096)throw new InvalidOperationException("Practice time callback exceeds its fixed slot.");return result;
        }
        // Observed Dynasty practice uses the launch-record copy, not adapter
        // virtual +140. Its native source minute can differ from the UI cache.
        // Substitute only the outgoing stack-local ValueReference, preserving
        // canonical launch records, GDA entry/boundary hooks and native CALL.
        private static void TimeStage(Emitter b,long data,int stage)
        {MiniAddress(b,"49bb",data);b.H("41c783d4000000");b.I(stage);}
        private static void TimeSeasonChoice(Emitter b,long data)
        {
            // R12 points at a published immutable slot. The helper writes only
            // an inactive slot with no readers, then atomically publishes it.
            // A reader that races retirement increments before rechecking the
            // pointer, so it never consumes an in-progress replacement.
            MiniAddress(b,"49bb",data);b.H("418b4308418983ec00000041c783fc000000000000004585ff");b.J("0f84","season_done");b.H("4d8ba3e00000004d85e4");b.J("0f84","season_done");
            MiniAddress(b,"49ba",data+512);b.H("4d39d4");b.J("0f84","season_slot");MiniAddress(b,"49ba",data+4096);b.H("4d39d4");b.J("0f85","season_done");
            b.Label("season_slot");
            b.H("f041ff04244d3ba3e0000000");b.J("0f85","season_release");
            b.H("418b54240c83ea0183fa01");b.J("0f87","season_release");
            b.H("418b4c240885c9");b.J("0f84","season_release");b.H("81f9b8000000");b.J("0f87","season_release");
            b.H("498d542440");b.Label("season_proof");b.H("488b02488b00483b4208");b.J("0f85","season_release");b.H("4883c210ffc9");b.J("0f85","season_proof");
            // Read ONLY the source record whose full native date-to-option
            // projection is fingerprinted; month/day are one-based here.
            b.H("0fb78690000000418983f00000000fb68e9200000041898bf40000000fb69693000000418993f8000000");
            b.H("413b442410");b.J("0f82","season_release");b.H("458b44241041ffc04439c0");b.J("0f87","season_release");
            b.H("83f901");b.J("0f82","season_release");b.H("83f90c");b.J("0f87","season_release");b.H("83fa01");b.J("0f82","season_release");
            // Real calendar bounds, including Gregorian leap years. EDI is
            // scratch inside MiniSave; source RSI/native frame stay intact.
            b.H("bf1f00000083f902");b.J("0f84","season_february");
            foreach(int month in new[]{4,6,9,11}){b.H("83f9");b.B((byte)month);b.J("0f84","season_thirty");}b.J("e9","season_day");
            b.Label("season_thirty");b.H("bf1e000000");b.J("e9","season_day");
            b.Label("season_february");b.H("bf1c000000a803");b.J("0f85","season_day");
            // divisible by 4, except centuries unless divisible by 400.
            b.H("4189d14189c231d2bb64000000f7f385d2");b.J("0f85","season_leap");
            b.H("4489d031d2bb90010000f7f385d2");b.J("0f85","season_feb_done");
            b.Label("season_leap");b.H("ffc7");b.Label("season_feb_done");b.H("4489ca4489d0");
            b.Label("season_day");b.H("39fa");b.J("0f87","season_release");
            b.H("41837c240c02");b.J("0f84","season_night");b.H("413b442410");b.J("0f85","season_release");
            b.H("83f90b");b.J("0f87","season_evening");b.J("0f82","season_daytime");b.H("413b542414");b.J("0f83","season_evening");
            b.Label("season_daytime");b.H("b8d00200004183bbe800000005");b.J("0f82","season_apply");b.H("b8a2030000");b.J("e9","season_apply");
            b.Label("season_evening");b.H("b838040000");b.J("e9","season_apply");b.Label("season_night");b.H("b8b0040000");
            b.Label("season_apply");b.H("41894308418983ec000000418b4c240c41898bfc000000");
            b.Label("season_release");b.H("f041ff0c24");b.Label("season_done");b.H("418b4308");
        }
        internal static string PracticeTimeRefusal(int stage)
        {
            string[] names={"none","offline Dynasty context","pending selection owner","setup mode","loaded practice states","active Career ownership","launch option metadata","native service owner","native practice type","selected adapter instance/flag","practice configuration","supported selected minute"};
            return stage>=0&&stage<names.Length?names[stage]:"unknown guard";
        }
        internal static byte[] BuildPracticeTimeFinal(long image,long data)
        {
            if(image<=0||data<=0)throw new ArgumentException("Missing practice time runtime addresses.");
            var b=new Emitter();b.H(MiniSave);MiniAddress(b,"49bb",data);
            b.H("f041ff83d00000008b459c418983b8000000");
            TimeStage(b,data,1);MiniScope(b,image,data,false,"final_refused");
            TimeStage(b,data,2);b.H("41837b0400");b.J("0f84","final_refused");b.H("41837b6401");b.J("0f85","final_refused");b.H("45397b0c");b.J("0f85","final_refused");
            TimeStage(b,data,3);MiniAddress(b,"48b8",image+0xd9fd898);b.H("8338ff");b.J("0f84","final_mode");b.H("83380e");b.J("0f85","final_refused");
            b.Label("final_mode");TimeStage(b,data,4);MiniAddress(b,"48b8",image+0xf879850);b.H("48833800");b.J("0f85","final_refused");
            TimeStage(b,data,5);MiniCareer(b,image,"final_refused");
            TimeStage(b,data,6);TimeOptionScope(b,image,data,"final_refused");
            // MiniSave's first slot is original R15: the native option service.
            TimeStage(b,data,7);b.H("483b0424");b.J("0f85","final_refused");
            TimeStage(b,data,8);
            b.H("418b8ba4000000413b4b38");b.J("0f83","final_refused");
            b.H("486bc93049034b30493b8ba8000000");b.J("0f85","final_refused");
            MiniAddress(b,"49ba",image+0xe36b748);b.H("4c3911");b.J("0f85","final_refused");
            b.H("81792000390d9f");b.J("0f85","final_refused");b.H("4c8b51084d3b93b0000000");b.J("0f85","final_refused");
            b.H("0fb74928413b8ba0000000");b.J("0f85","final_refused");b.H("81f9ff070000");b.J("0f87","final_refused");b.H("0fb60408413b4360");b.J("0f85","final_refused");
            TimeStage(b,data,9);MiniAddress(b,"48b8",image+0xfa76350);b.H("488b004885c0");b.J("0f84","final_refused");b.H("493b83c0000000");b.J("0f85","final_refused");
            MiniAddress(b,"49ba",image+0xbadc8f0);b.H("4c3910");b.J("0f85","final_refused");b.H("80b8c405000001");b.J("0f85","final_refused");
            TimeStage(b,data,10);MiniAddress(b,"48b8",image+0xf652ee0);b.H("488b004885c0");b.J("0f84","final_config");
            MiniAddress(b,"49ba",image+0xb6ab758);b.H("4c3910");b.J("0f85","final_refused");b.H("80b88400000001");b.J("0f85","final_refused");
            b.Label("final_config");TimeStage(b,data,11);b.H("418b43083dd0020000");b.J("0f84","final_apply");b.H("3da2030000");b.J("0f84","final_apply");b.H("3d38040000");b.J("0f84","final_apply");b.H("3db0040000");b.J("0f85","final_refused");
            b.Label("final_apply");
            TimeSeasonChoice(b,data);
            // Only this native stack value changes. RBP-64 and the source
            // record (RSI+32), settings, cache and other options remain native.
            b.H("668985980000004189436c418b4b0441898bc8000000f041ff436841c783d400000000000000");b.H(MiniRestore);
            b.H("8b459c4c8d4578ba00e44b9f498bcf");b.Raw(Jump(image+PracticeTimeFinalRva+PracticeTimeFinalOriginal.Length));
            b.Label("final_refused");MiniAddress(b,"49bb",data);b.H("41837b6401");b.J("0f85","final_native");b.H("f041ff4370");
            b.Label("final_native");b.H(MiniRestore);b.Raw(PracticeTimeFinalOriginal);b.Raw(Jump(image+PracticeTimeFinalRva+PracticeTimeFinalOriginal.Length));
            byte[] result=b.Finish();if(result.Length>4096)throw new InvalidOperationException("Practice launch-copy callback exceeds its fixed slot.");return result;
        }
        internal static byte[] BuildPracticeTimeMainMenu(long image,long data)
        {
            if(image<=0||data<=0)throw new ArgumentException("Missing main-menu practice time addresses.");
            var b=new Emitter();b.H(MiniSave);TimeScope(b,image,data,"main_time_native");b.H("4585ff");b.J("0f85","main_time_native");
            b.H("f041ff833001000041837b0400");b.J("0f84","main_time_native");b.H("41837b6401");b.J("0f85","main_time_native");b.H("41837b0c00");b.J("0f85","main_time_native");
            MiniAddress(b,"48b8",image+0xd9fd898);b.H("8338ff");b.J("0f84","main_time_mode");b.H("833811");b.J("0f85","main_time_native");b.Label("main_time_mode");
            MiniAddress(b,"48b8",image+0xf879850);b.H("48833800");b.J("0f85","main_time_native");TimeCareer(b,image,"main_time_native");TimeOptionScope(b,image,data,"main_time_native");
            b.H("483b0424");b.J("0f85","main_time_native");
            b.H("493bbbc0000000");b.J("0f85","main_time_native");MiniAddress(b,"48b8",image+0xfa76350);b.H("483938");b.J("0f85","main_time_native");
            MiniAddress(b,"48b8",image+0xbadc8f0);b.H("483907");b.J("0f85","main_time_native");b.H("80bfc405000001");b.J("0f85","main_time_native");
            b.H("418b8ba4000000413b4b38");b.J("0f83","main_time_native");b.H("486bc93049034b30493b8ba8000000");b.J("0f85","main_time_native");
            MiniAddress(b,"49ba",image+0xe36b748);b.H("4c3911");b.J("0f85","main_time_native");b.H("81792000390d9f");b.J("0f85","main_time_native");
            b.H("4c8b51084d3b93b0000000");b.J("0f85","main_time_native");b.H("0fb74928413b8ba0000000");b.J("0f85","main_time_native");b.H("81f9ff070000");b.J("0f87","main_time_native");
            MiniAddress(b,"48b8",image+0xe2f82e8);b.H("488b000fb60408413b4360");b.J("0f85","main_time_native");b.H("83f804");b.J("0f83","main_time_native");
            MiniAddress(b,"48b8",image+0xf652ee0);b.H("488b004885c0");b.J("0f84","main_time_config");MiniAddress(b,"49ba",image+0xb6ab758);b.H("4c3910");b.J("0f85","main_time_native");b.H("80b88400000001");b.J("0f85","main_time_native");b.Label("main_time_config");
            b.H("418b43083dd0020000");b.J("0f84","main_time_apply");b.H("3da2030000");b.J("0f84","main_time_apply");b.H("3d38040000");b.J("0f84","main_time_apply");b.H("3db0040000");b.J("0f85","main_time_native");
            b.Label("main_time_apply");b.H("41c783fc0000000000000066898424f80000004189436c418b4b0441898bc8000000f041ff4368f041ff8334010000");
            b.H(MiniRestore);b.H("4c8d442458ba00e44b9f498bcf");b.Raw(Jump(image+PracticeTimeMainRva+PracticeTimeMainOriginal.Length));
            b.Label("main_time_native");b.H(MiniRestore);b.Raw(PracticeTimeMainOriginal);b.Raw(Jump(image+PracticeTimeMainRva+PracticeTimeMainOriginal.Length));
            byte[] result=b.Finish();if(result.Length>4096)throw new InvalidOperationException("Main-menu lighting callback exceeds its fixed slot.");return result;
        }
        internal sealed class PracticeTimeRuntime : IDisposable
        {
            private readonly NativeRuntime io;
            private readonly byte[][] replacements;
            private static readonly long[] sites={PracticeTimeRva,PracticeTimeFinalRva,PracticeTimeMainRva};
            private static readonly byte[][] originals={PracticeTimeOriginal,PracticeTimeFinalOriginal,PracticeTimeMainOriginal};
            private int finalSeen,finalRefused,entrySeen,mainEntrySeen;
            private int seen;
            private int failed;
            private long observedConfiguration;
            private long nextSeasonCapture;
            private readonly Stopwatch seasonTimer=Stopwatch.StartNew();
            private string seasonStatus;
            private long activeSeasonSlot;
            private PracticeSeasonBinding currentSeason;
            private void RefreshSeason()
            {
                long now=seasonTimer.ElapsedMilliseconds;if(now<nextSeasonCapture)return;nextSeasonCapture=now+1000;
                if(io.Int(io.image+0xd9fd898)!=-1)return;
                try{
                    if(currentSeason!=null&&currentSeason.Current(io.Read))return;
                    var binding=PracticeSeasonBinding.Capture(io.Read,io.image);long slot=io.data+(activeSeasonSlot==io.data+512?4096:512);
                    if(io.Int(slot)!=0)return;io.Write(slot+8,binding.Serialize());io.Write(io.data+224,BitConverter.GetBytes(slot));activeSeasonSlot=slot;
                    currentSeason=binding;
                    string status="year="+binding.Year+"; phase="+binding.Phase+"; week="+binding.Week+"; conference championship week="+binding.Championship+"; mode="+binding.Mode+"; proof words="+binding.Proof.Count;
                    if(status!=seasonStatus){seasonStatus=status;io.log("Practice season policy bound: "+status+". Launch source date will be validated at the lighting handoff.");}
                }catch(Exception error){io.Write(io.data+224,new byte[8]);activeSeasonSlot=0;currentSeason=null;string status=error.Message;if(status!=seasonStatus){seasonStatus=status;io.log("Practice seasonal context unavailable: "+status+" Fallback: noon 30%, 15:30 30%, 18:00 30%, 20:00 10%.");}}
            }
            internal PracticeTimeRuntime(int pid,Action<string> log)
            {
                io=new NativeRuntime(pid,log,false);bool exposed=false;
                try{
                    var launchOwner=PracticeTimeLaunchCompatibility.CaptureOwner(io.game,io.Read,io.image);
                    VerifyPracticeTime(io.Read,io.image,launchOwner);
                    var binding=PracticeTimeOptionBinding.Capture(io.Read,io.image);
                    io.data=VirtualAllocEx(io.handle,IntPtr.Zero,new UIntPtr(8192),0x3000,4).ToInt64();
                    io.code=VirtualAllocEx(io.handle,IntPtr.Zero,new UIntPtr(12288),0x3000,4).ToInt64();
                    if(io.data==0||io.code==0)throw new InvalidOperationException("Cannot allocate practice time adapter.");
                    byte[] seed=new byte[4];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(seed);io.Write(io.data+16,seed);
                    for(int key=0;key<4;key++)io.Write(io.data+128+key*4,BitConverter.GetBytes(PracticeTimePolicy.Minutes[key]));
                    io.Write(io.data+36,BitConverter.GetBytes(binding.Offset));io.Write(io.data+40,BitConverter.GetBytes(binding.Field));io.Write(io.data+48,BitConverter.GetBytes(binding.Table));
                    io.Write(io.data+56,BitConverter.GetBytes(binding.Count));io.Write(io.data+60,BitConverter.GetBytes(binding.Index));io.Write(io.data+88,BitConverter.GetBytes(binding.Name));io.Write(io.data+32,BitConverter.GetBytes(1));
                    io.Write(io.data+160,BitConverter.GetBytes(binding.PracticeOffset));io.Write(io.data+164,BitConverter.GetBytes(binding.PracticeIndex));io.Write(io.data+168,BitConverter.GetBytes(binding.PracticeField));io.Write(io.data+176,BitConverter.GetBytes(binding.PracticeName));
                    io.Write(io.code,BuildPracticeTime(io.image,io.data));io.Write(io.code+4096,BuildPracticeTimeFinal(io.image,io.data));io.Write(io.code+8192,BuildPracticeTimeMainMenu(io.image,io.data));
                    uint old;if(!VirtualProtectEx(io.handle,new IntPtr(io.code),new UIntPtr(12288),0x20,out old))throw new InvalidOperationException("Cannot protect practice time code.");
                    FlushInstructionCache(io.handle,new IntPtr(io.code),new UIntPtr(12288));replacements=new[]{Pad(Jump(io.code),PracticeTimeOriginal.Length),Pad(Jump(io.code+4096),PracticeTimeFinalOriginal.Length),Pad(Jump(io.code+8192),PracticeTimeMainOriginal.Length)};
                    using(var freeze=new FrozenThreads(io.game,io.image,sites,originals)){
                        VerifyPracticeTime(io.Read,io.image,launchOwner);
                        try{exposed=true;for(int n=0;n<sites.Length;n++)io.PatchBytes(io.image+sites[n],replacements[n]);}
                        catch{for(int n=sites.Length-1;n>=0;n--)if(PartialWriteOwned(io.Read(io.image+sites[n],originals[n].Length),originals[n],replacements[n]))io.PatchBytes(io.image+sites[n],originals[n]);throw;}
                    }
                    io.Write(io.data,BitConverter.GetBytes(1));
                    RefreshSeason();
                    if(launchOwner!=null)log("Practice lighting compatibility: verified Midgame Save launch wrapper retained; only its five-byte CALL was normalized for comparison.");
                    log("Seasonal Dynasty practice time ready: before November's first Sunday noon / 15:30 equally; afterward 18:00; conference championship through season end 20:00. Missing context uses 30/30/30/10 fallback. Verified launch-copy lighting handoff retained.");
                }catch(Exception error){
                    if(!exposed){if(io.code!=0)VirtualFreeEx(io.handle,new IntPtr(io.code),UIntPtr.Zero,0x8000);if(io.data!=0)VirtualFreeEx(io.handle,new IntPtr(io.data),UIntPtr.Zero,0x8000);}
                    CloseHandle(io.handle);io.handle=IntPtr.Zero;io.game.Dispose();
                    if(exposed)throw new PracticeTimeRetainedException(error);throw;
                }
            }
            internal void Poll()
            {
                RefreshSeason();
                int finalCount=io.Int(io.data+104),refusals=io.Int(io.data+112),entries=io.Int(io.data+208),mainEntries=io.Int(io.data+304);
                if(finalCount!=finalSeen||refusals!=finalRefused||entries!=entrySeen||mainEntries!=mainEntrySeen){finalSeen=finalCount;finalRefused=refusals;entrySeen=entries;mainEntrySeen=mainEntries;int stage=io.Int(io.data+212);io.log("Practice lighting handoff: Dynasty entries="+entries+"; main-menu entries="+mainEntries+"; main-menu applied="+io.Int(io.data+308)+"; applied="+finalCount+"; incoming minute="+io.Int(io.data+184)+"; selected minute="+io.Int(io.data+108)+"; refused="+refusals+"; last guard="+stage+" ("+PracticeTimeRefusal(stage)+"); source date="+io.Int(io.data+240)+"-"+io.Int(io.data+244)+"-"+io.Int(io.data+248)+"; seasonal rule="+io.Int(io.data+252)+" (0 weighted fallback, 1 calendar, 2 championship/postseason). Native source and shared CALL retained.");}
                int failures=io.Int(io.data+24);if(failures!=failed){failed=failures;io.log("Practice time publication refused: failures="+failed+"; status="+io.Int(io.data+28)+". No cache-only selection reported as applied.");}
                int count=io.Int(io.data+4);
                if(count!=seen){seen=count;observedConfiguration=0;int minutes=io.Int(io.data+8);io.log("Dynasty practice time: selections="+count+"; LeagueID="+io.Int(io.data+12)+"; provisional time="+(minutes/60).ToString("00")+":"+(minutes%60).ToString("00")+"; initial native launch value read back="+io.Int(io.data+72)+". Seasonal choice is finalized from the new launch source date at the lighting handoff; visual lighting remains a separate check.");}
                int mode=io.Int(io.image+0xd9fd898);if(count==0||(mode!=14&&mode!=17)||io.Int(io.image+0xf410dd0)!=3||io.Int(io.image+0xf56fe88)!=io.Int(io.data+12))return;
                long config=io.Long(io.image+0xf652ee0);if(config==0||config==observedConfiguration||io.Long(config)!=io.image+0xb6ab758||io.Read(config+0x84,1)[0]!=1)return;
                // Ordinary practice states establish a loaded launch. Mini-games
                // use a separate manager, so require this selection's actual
                // launch-copy handoff before observing their configuration.
                if(io.Long(io.image+0xf879850)==0&&(io.Int(io.data+96)!=4||io.Int(io.data+200)!=count))return;
                var binding=PracticeTimeOptionBinding.Capture(io.Read,io.image);long service=io.Long(io.image+0xe2f82e8);int actual=BitConverter.ToUInt16(io.Read(service+binding.Offset,2),0);
                observedConfiguration=config;io.Write(io.data+100,new byte[4]);io.log("Practice time launch verification: selected="+io.Int(io.data+8)+"; actual gameTimeOfDay="+actual+"; matches="+(actual==io.Int(io.data+8))+"; prepared selection="+io.Int(io.data+200)+". Selection lease retired; observation only, no loaded-game correction.");
            }
            public void Dispose()
            {
                if(io.handle==IntPtr.Zero)return;
                if(!io.game.HasExited){
                    io.Write(io.data,new byte[4]);
                    using(var freeze=new FrozenThreads(io.game,io.image,sites,originals)){
                        for(int n=0;n<sites.Length;n++)if(!Equal(io.Read(io.image+sites[n],replacements[n].Length),replacements[n]))throw new InvalidOperationException("Practice time owner changed; no foreign hook restored.");
                        for(int n=sites.Length-1;n>=0;n--)io.PatchBytes(io.image+sites[n],originals[n]);
                    }
                }
                // Callers already in the thunk can safely finish with the
                // immutable table. Never free exposed code/data before exit.
                CloseHandle(io.handle);io.handle=IntPtr.Zero;io.game.Dispose();
            }
        }
    }
}
