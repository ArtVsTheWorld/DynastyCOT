using System;
using System.Collections.Generic;
using System.IO;
using SituationalPractice;

class PracticeTimeChecks
{
    sealed class Memory
    {
        internal const long B=0x140000000,S=0x300000000,T=S+0x1000,N=S+0x2000;
        readonly Dictionary<long,byte> bytes=new Dictionary<long,byte>();
        internal void Put(long at,byte[] data){for(int i=0;i<data.Length;i++)bytes[at+i]=data[i];}
        internal void Q(long at,long value){Put(at,BitConverter.GetBytes(value));}
        internal void I(long at,int value){Put(at,BitConverter.GetBytes(value));}
        internal byte[] Read(long at,int length){var result=new byte[length];for(int i=0;i<length;i++){byte value;if(!bytes.TryGetValue(at+i,out value))throw new InvalidOperationException("Synthetic native range unavailable.");result[i]=value;}return result;}
        internal Memory(){
            Put(B+0xe3bf7e0,new byte[80]);Put(B+0xe36b798,new byte[40]);Put(B+0xe36b748,new byte[40]);Put(T,new byte[144]);Q(B+0xe2f82e8,S);Q(S,B+0xb2ac370);
            Q(B+0xb2ac370+0x80,B+0x90ae550);Q(B+0xb2ac370+0x60,B+0x2ab0400);Q(B+0xb2ac370+8,B+0x249ab50);Q(B+0xb2ac370+0x90,B+0x249ac80);
            I(B+0xe36b748,17);Q(B+0xe36b748+8,N+144);Put(N+144,System.Text.Encoding.ASCII.GetBytes("uint8_t\0"));Put(N+160,System.Text.Encoding.ASCII.GetBytes("gamePracticeType\0"));Q(T,B+0xe36b748);Q(T+8,N+160);I(T+32,unchecked((int)0x9f0d3900));Put(T+40,BitConverter.GetBytes((ushort)0x72));
            I(B+0xe3bf7e0,11);I(B+0xe36b798,19);Q(B+0xe3bf7e0+8,N);Q(B+0xe36b798+8,N+64);Q(B+0xe3bf7e0+48,T);Put(B+0xe3bf7e0+56,BitConverter.GetBytes((ushort)3));
            Put(N,System.Text.Encoding.ASCII.GetBytes("FootballDBTdf::GameInfoSettings\0"));Put(N+64,System.Text.Encoding.ASCII.GetBytes("uint16_t\0"));Put(N+96,System.Text.Encoding.ASCII.GetBytes("gameTimeOfDay\0"));
            Q(T+48,B+0xe36b798);Q(T+56,N+96);I(T+80,unchecked((int)0x9f4be400));Put(T+88,BitConverter.GetBytes((ushort)0x68));
        }
    }
    static int count;
    static void Check(bool ok,string label){count++;if(!ok)throw new Exception(label);}
    static void Reject(Action action,string label){bool refused=false;try{action();}catch(ArgumentException){refused=true;}catch(InvalidOperationException){refused=true;}Check(refused,label);}
    static void SeasonPolicy()
    {
        for(int year=1900;year<=2300;year++){
            int cutoff=PracticeTimePolicy.FirstSunday(year);Check(cutoff>=1&&cutoff<=7&&new DateTime(year,11,cutoff).DayOfWeek==DayOfWeek.Sunday,"First November Sunday uses the Dynasty year, including century/leap boundaries");
            for(int bucket=0;bucket<10;bucket++){
                int daytime=bucket<5?720:930;
                Check(PracticeTimePolicy.Seasonal(bucket,year,1,year,10,31)==daytime,"October uses equal daytime choices");
                if(cutoff>1)Check(PracticeTimePolicy.Seasonal(bucket,year,1,year,11,cutoff-1)==daytime,"Day immediately before cutoff remains daytime");
                Check(PracticeTimePolicy.Seasonal(bucket,year,1,year,11,cutoff)==1080,"Exact first Sunday starts six PM");
                Check(PracticeTimePolicy.Seasonal(bucket,year,1,year,11,cutoff+1)==1080,"Day after cutoff stays six PM");
                Check(PracticeTimePolicy.Seasonal(bucket,year,1,year,12,31)==1080,"Late regular season stays six PM");
                Check(PracticeTimePolicy.Seasonal(bucket,year,2,year,10,1)==1200,"Championship priority beats early calendar dates");
                Check(PracticeTimePolicy.Seasonal(bucket,year,2,year+1,1,15)==1200,"January postseason belongs to the preceding season");
                Check(PracticeTimePolicy.Seasonal(bucket,year,2,year+1,4,1)==1200,"Remaining offseason keeps that season's championship rule");
                foreach(int mode in new[]{0,1,2})foreach(var date in new[]{new[]{year-1,10,6},new[]{year+2,1,1},new[]{year,0,1},new[]{year,13,1},new[]{year,11,0},new[]{year,11,31},new[]{year,2,30}})
                    Check(PracticeTimePolicy.Seasonal(bucket,year,mode,date[0],date[1],date[2])==PracticeTimePolicy.Fallback(bucket),"Missing/invalid/foreign calendar uses explicit weighted fallback");
            }
            Check(PracticeTimePolicy.SeasonMode(year,1,1,14,15)==1&&PracticeTimePolicy.SeasonMode(year,1,1,15,15)==2,"Native championship week boundary is inclusive");
            Check(PracticeTimePolicy.SeasonMode(year,1,1,12,12)==2,"Customized championship boundary is read, not hardcoded");
            Check(PracticeTimePolicy.SeasonMode(year,0,0,0,15)==1,"New preseason resets the policy without sticky postseason state");
            Check(PracticeTimePolicy.SeasonMode(year,1,1,4,15)==1,"Loading an earlier week resets championship policy");
            foreach(int phase in new[]{2,3,4,5})Check(PracticeTimePolicy.SeasonMode(year,1,phase,0,15)==2,"All verified postseason phases retain night practices");
        }
        foreach(var context in new[]{new[]{0,1,1,5,15},new[]{2026,1,8,5,15},new[]{2026,0,1,5,15},new[]{2026,1,1,5,0},new[]{2026,1,1,32,15}})
            Check(PracticeTimePolicy.SeasonMode(context[0],context[1],context[2],context[3],context[4])==0,"Unavailable or ambiguous season context requests fallback");
    }
    const long SM=0x70000000,SC=SM+0x1000,SU=SM+0x2000,SO=SM+0x3000,DB=SM+0x4000,CAT=SM+0x5000,ST=SM+0x6000,SD=SM+0x7000,SF=SM+0x8000,SP=SM+0x9000;
    static Memory SeasonMemory()
    {
        var m=new Memory();m.Put(SM,new byte[0x18000]);m.Q(Memory.B+0xf410dd0,3);m.Q(Memory.B+0xf56fe88,71);m.Q(Memory.B+0xfa6c3f8,SM);m.Q(SM,Memory.B+0xbab6698);m.Put(SM+0x7b1,new byte[]{1});
        m.Q(SM+0x460,SO);m.Q(SM+0x468,SC);m.Q(SM+0x470,SU);m.Q(SC,Memory.B+0xbcf77f8);m.Q(SC+32,SO);m.Q(SU,Memory.B+0xbd88208);m.Q(SC+0x238,DB);m.Q(DB,Memory.B+0xbd1b078);m.Q(DB+0x1c0,CAT);m.Q(DB+0x1c8,CAT+8);m.Q(CAT,ST);
        m.Q(ST,Memory.B+0xbd1bc38);m.Q(ST+8,SD);m.Q(ST+0x38,SP);m.Q(SD+24,SM+0xa000);m.Put(SM+0xa000,System.Text.Encoding.ASCII.GetBytes("SeasonInfo\0"));m.Q(SD+64,SF);m.Q(SD+72,SF+5*88);
        m.I(SP+12,5);m.I(SP+16,1);m.I(SP+24,16);m.I(SP+28,-1);
        int[] offsets={13,64,46,93,77},widths={12,5,5,2,4},values={2026,5,15,1,1};string[] names={"CurrentSeasonYear","CurrentWeek","RegularSeasonWeekConferenceChampionship","CurrentStage","CurrentWeekType"};
        for(int n=0;n<5;n++){
            long field=SF+n*88;byte[] name=System.Text.Encoding.ASCII.GetBytes(names[n]);
            if(name.Length>15){m.Q(field,SM+0xa100+n*128);m.Put(field+15,new byte[]{128});m.Put(SM+0xa100+n*128,System.Text.Encoding.ASCII.GetBytes(names[n]+"\0"));}
            else{m.Put(field,name);m.Put(field+15,new[]{(byte)(15-name.Length)});}
            m.Put(field+48,BitConverter.GetBytes((ushort)widths[n]));m.I(field+56,0);m.I(field+64,n>=3?3:2);m.I(SP+32+n*4,offsets[n]);
            long at=SP+64+offsets[n]/32*4;uint old=BitConverter.ToUInt32(m.Read(at,4),0);m.I(at,unchecked((int)(old|((uint)values[n]<<(offsets[n]%32)))));
            if(n>=3){long descriptor=SM+0xc000+n*512,entries=SM+0xe000+(n-3)*1024;m.Q(field+80,descriptor);m.Q(descriptor+64,entries);
                string[] labels=n==3?new[]{"PreSeason","NFLSeason","OffSeason"}:new[]{"PreSeason","RegularSeason","FirstPlayoff_","BowlSeason2","BowlSeason3","NationalChampionship","OffSeason"};m.Q(descriptor+72,entries+labels.Length*88);
                for(int j=0;j<labels.Length;j++){long e=entries+j*88;byte[] text=System.Text.Encoding.ASCII.GetBytes(labels[j]);if(text.Length>15){long p=SM+0x12000+n*1024+j*64;m.Q(e,p);m.Put(e+15,new byte[]{128});m.Put(p,System.Text.Encoding.ASCII.GetBytes(labels[j]+"\0"));}else{m.Put(e,text);m.Put(e+15,new[]{(byte)(15-text.Length)});}m.I(e+72,j);}
            }
        }return m;
    }
    static void SeasonCapture()
    {
        var m=SeasonMemory();var binding=PracticeSeasonBinding.Capture(m.Read,Memory.B);
        Check(binding.Year==2026&&binding.Week==5&&binding.Phase==1&&binding.Championship==15&&binding.Mode==1,"Real reader decodes native packed year/week/phase/championship fields");
        Check(binding.Current(m.Read)&&binding.Proof.Count<=PracticeSeasonBinding.Limit&&binding.Serialize().Length==PracticeSeasonBinding.SlotBytes-8,"Bounded immutable proof can be cached without rescanning schemas");
        foreach(var item in binding.Proof){byte[] old=m.Read(item[0],8),changed=(byte[])old.Clone();changed[0]^=1;m.Put(item[0],changed);Check(!binding.Current(m.Read),"Every root/metadata/enum/row proof change invalidates cache");m.Put(item[0],old);}
        foreach(var edit in new Action<Memory>[] {
            x=>x.I(Memory.B+0xf410dd0,2),x=>x.I(Memory.B+0xf56fe88,0),x=>x.Q(SM+0x468,0),x=>x.Q(SC+32,SO+8),x=>x.Q(SU,0),x=>x.Q(DB,0),x=>x.Q(DB+0x1c8,CAT+65544),
            x=>{x.Q(DB+0x1c8,CAT+16);x.Q(CAT+8,ST);},x=>x.I(SP+16,2),x=>x.I(SP+28,0),x=>x.I(SP+12,129),x=>x.I(SP+24,0),x=>x.I(SF+64,5),x=>x.Put(SF+48,BitConverter.GetBytes((ushort)33)),
            x=>x.I(SP+32,31),x=>x.Q(SD+72,SF+4*88),x=>x.Put(SM+0xa100,new byte[]{0}),x=>x.I(SM+0xe000+72,9),x=>x.I(SP+32+2*4,200),x=>x.I(SP+64+4,0)}){
                var bad=SeasonMemory();edit(bad);Reject(()=>PracticeSeasonBinding.Capture(bad.Read,Memory.B),"Missing/malformed/ambiguous/foreign season data falls back instead of inventing a calendar");
            }
        var shared=SeasonMemory();long service=SM+0x15000,link=SM+0x15100,child=SM+0x15200;
        shared.Q(DB,Memory.B+0xbd1afd8);shared.Q(SC+0x230,service);shared.Q(SC+0x240,link);shared.Q(service,Memory.B+0xb4e95f8);shared.Q(link,service);shared.Q(link+8,child);shared.Q(child,Memory.B+0xbd1b078);shared.Q(child+0x1a8,DB);shared.Q(child+0x1c0,CAT);shared.Q(child+0x1c8,CAT+8);
        Check(PracticeSeasonBinding.Capture(shared.Read,Memory.B).Year==2026,"Reloaded Dynasty resolves only its explicitly owned child database");
        shared.Q(child+0x1a8,DB+8);Reject(()=>PracticeSeasonBinding.Capture(shared.Read,Memory.B),"Another Dynasty's child database cannot supply season context");
    }
    static byte[] ReadRegion(Dictionary<long,byte[]> memory,long address,int length){foreach(var row in memory)if(address>=row.Key&&address+length<=row.Key+row.Value.Length){var b=new byte[length];Array.Copy(row.Value,address-row.Key,b,0,length);return b;}throw new InvalidOperationException("Range unavailable.");}
    static void Compatibility(Dictionary<long,byte[]> memory,long image,string folder)
    {
        const long relay=0xf1ca0040,module=0x7ffcff480000;long destination=module+PracticeTimeLaunchCompatibility.EntryRva;
        string fileHash=PracticeTimeLaunchCompatibility.FileHash;
        Check(PracticeTimeLaunchCompatibility.Identity(fileHash,module,3440640,destination),"Verified Midgame Save identity accepted independent of filename");
        Check(!PracticeTimeLaunchCompatibility.Identity("unknown",module,3440640,destination),"Different DLL hash rejected");
        Check(!PracticeTimeLaunchCompatibility.Identity(fileHash,module,3440641,destination),"Different module extent rejected");
        Check(!PracticeTimeLaunchCompatibility.Identity(fileHash,module,3440640,destination+1),"Different entry rejected");
        Check(!PracticeTimeLaunchCompatibility.Identity(fileHash,0,3440640,PracticeTimeLaunchCompatibility.EntryRva),"Invalid owner address rejected");
        long source=image+0x7f1c930;byte[] native=memory[source];
        byte[] modified=File.ReadAllBytes(Path.Combine(folder,"current-7f170d0.bin"));byte[] wrapper=File.ReadAllBytes(Path.Combine(folder,"midgamesave-wrapper.bin"));
        byte[] bridge=new byte[12];bridge[0]=0x48;bridge[1]=0xb8;Array.Copy(BitConverter.GetBytes(destination),0,bridge,2,8);bridge[10]=0xff;bridge[11]=0xe0;
        Check(image+PracticeTimeLaunchCompatibility.CallRva+5+BitConverter.ToInt32(modified,0x1e1)==relay,"Actual failed session CALL resolves to captured relay");
        memory[source]=modified;memory[relay]=bridge;memory[destination]=wrapper;
        Func<long,int,byte[]> read=(at,n)=>ReadRegion(memory,at,n);Func<long,bool> owner=at=>PracticeTimeLaunchCompatibility.Identity(fileHash,module,3440640,at);
        Reject(()=>NativeRuntime.VerifyPracticeTime(read,image),"Previously failing real session remains refused without verified ownership");
        NativeRuntime.VerifyPracticeTime(read,image,owner);Check(true,"Actual failing 0.8.35 source snapshot passes with verified owner/full wrapper");
        byte[] normalized=PracticeTimeLaunchCompatibility.Normalize(read,image,modified,owner);
        Check(!Object.ReferenceEquals(normalized,modified)&&Convert.ToBase64String(normalized)==Convert.ToBase64String(native),"Only a local comparison copy is canonicalized");
        Check(Convert.ToBase64String(memory[source])==Convert.ToBase64String(modified),"Remote-reader bytes and foreign CALL remain untouched");
        Reject(()=>NativeRuntime.VerifyPracticeTime(read,image,at=>false),"Unverified owner cannot authorize comparison normalization");
        for(int i=0;i<wrapper.Length;i++){
            byte[] altered=(byte[])wrapper.Clone();altered[i]^=1;memory[destination]=altered;
            Reject(()=>NativeRuntime.VerifyPracticeTime(read,image,owner),"Every changed live wrapper byte refuses compatibility");
        }
        memory[destination]=wrapper;
        for(int i=0;i<modified.Length;i++)if(i<0x1e0||i>=0x1e5){
            byte[] altered=(byte[])modified.Clone();altered[i]^=1;memory[source]=altered;
            Reject(()=>NativeRuntime.VerifyPracticeTime(read,image,owner),"Every non-exempt source byte remains fingerprinted");
        }
        memory[source]=modified;
        foreach(int i in new[]{0,1,10,11}){byte[] altered=(byte[])bridge.Clone();altered[i]^=1;memory[relay]=altered;Reject(()=>NativeRuntime.VerifyPracticeTime(read,image,owner),"Changed relay shape rejected");}
        memory[relay]=bridge;
        // Separate ASLR locations preserve the same narrowly owned boundary.
        foreach(long shift in new[]{0x10000000L,-0x10000000L}){
            long rebased=image+shift,newRelay=relay+shift,newModule=module+shift,newEntry=destination+shift;
            byte[] callRegion=(byte[])modified.Clone(),newBridge=(byte[])bridge.Clone();Array.Copy(BitConverter.GetBytes(newEntry),0,newBridge,2,8);
            Func<long,int,byte[]> rebasedRead=(at,n)=>at==newRelay?(byte[])newBridge.Clone():at==newEntry?(byte[])wrapper.Clone():ReadRegion(memory,at-shift,n);
            byte[] result=PracticeTimeLaunchCompatibility.Normalize(rebasedRead,rebased,callRegion,at=>PracticeTimeLaunchCompatibility.Identity(fileHash,newModule,3440640,at));
            Check(Convert.ToBase64String(result)==Convert.ToBase64String(native),"ASLR preserves exact call/relay/owner checks");
        }
        memory[source]=native;memory.Remove(relay);memory.Remove(destination);
        NativeRuntime.VerifyPracticeTime(read,image);Check(true,"Without Midgame Save the original native contract still passes");
    }
    static void Main(string[] args)
    {
        const long image=0x140000000,data=0x200000000;
        SeasonPolicy();
        SeasonCapture();
        Check(PracticeTimePolicy.Minutes.Length==4,"Exactly the native supported time choices");
        int[] bins=new int[4];uint state=0x12345678;
        for(int i=0;i<20000;i++){
            int chosen=PracticeTimePolicy.Choose(state),index=Array.IndexOf(PracticeTimePolicy.Minutes,chosen);
            Check(index>=0,"Only native times can be selected");bins[index]++;unchecked{state+=0x9e3779b9;}
        }
        for(int n=0;n<4;n++)Check(bins[n]>(n==3?1600:5400)&&bins[n]<(n==3?2400:6600),"Fallback distribution follows 30/30/30/10 weights");
        byte[] finalBody=NativeRuntime.BuildPracticeTimeFinal(image,data);Check(finalBody.Length<4096,"Bounded final weather handoff");
        byte[] mainBody=NativeRuntime.BuildPracticeTimeMainMenu(image,data);Check(mainBody.Length<4096,"Bounded separately scoped main-menu weather handoff");
        Reject(()=>NativeRuntime.BuildPracticeTimeMainMenu(0,data),"Missing main-menu image refuses code generation");
        Reject(()=>NativeRuntime.BuildPracticeTimeFinal(0,data),"Missing final image refuses code generation");
        byte[] body=NativeRuntime.BuildPracticeTime(image,data);Check(body.Length<4096,"Bounded allocation-free callback");
        Reject(()=>NativeRuntime.BuildPracticeTime(0,data),"Missing image refuses code generation");
        Reject(()=>NativeRuntime.VerifyPracticeTime((a,n)=>null,image),"Unavailable code retains native time");
        Reject(()=>NativeRuntime.VerifyPracticeTime((a,n)=>new byte[n],image),"Unknown code retains native time");
        foreach(var original in new[]{NativeRuntime.PracticeTimeOriginal,NativeRuntime.PracticeTimeFinalOriginal,NativeRuntime.PracticeTimeMainOriginal}){
            var replacement=new byte[original.Length];for(int i=0;i<replacement.Length;i++)replacement[i]=(byte)(0x90+(i%16));
            for(int split=0;split<=original.Length;split++){
                var actual=(byte[])original.Clone();Array.Copy(replacement,actual,split);
                Check(NativeRuntime.PartialWriteOwned(actual,original,replacement),"Every known partial write can roll back at both lighting hook sites");
            }
            var foreign=(byte[])replacement.Clone();foreign[foreign.Length-1]=0xcc;
            Check(!NativeRuntime.PartialWriteOwned(foreign,original,replacement),"Foreign hook bytes never authorize restoration");
        }
        for(int stage=0;stage<=11;stage++)Check(NativeRuntime.PracticeTimeRefusal(stage)!="unknown guard","Each handoff refusal is actionable");
        Check(NativeRuntime.PracticeTimeRefusal(99)=="unknown guard","Unknown diagnostic stage is explicit");
        var valid=new Memory();var binding=PracticeTimeOptionBinding.Capture(valid.Read,image);
        Check(binding.PracticeOffset==0x72&&binding.PracticeIndex==0,"Practice discriminator binds independently by exact identity");
        Check(binding.Offset==0x68&&binding.Field==Memory.T+48&&binding.Index==1,"Launch hour binds by verified identity with a relocated offset");
        foreach(var edit in new Action<Memory>[] {
            m=>m.Put(Memory.T+88,BitConverter.GetBytes((ushort)0)),m=>m.Put(Memory.T+40,BitConverter.GetBytes((ushort)0)),m=>m.Put(Memory.T+40,BitConverter.GetBytes((ushort)0x69)),m=>m.I(Memory.T+32,0),m=>m.I(Memory.B+0xe36b748,21),m=>m.Put(Memory.N+160,System.Text.Encoding.ASCII.GetBytes("gamePracticeElse\0")),m=>m.I(Memory.T+32,unchecked((int)0x9f0d3901)),m=>m.Put(Memory.T+40,BitConverter.GetBytes((ushort)0x800)),
            m=>m.Q(Memory.B+0xe2f82e8,0),m=>m.Q(Memory.S,Memory.B+0x1234),m=>m.Q(Memory.B+0xb2ac370+0x80,Memory.B+0x1234),
            m=>m.I(Memory.B+0xe36b798,21),m=>m.Put(Memory.N+96,System.Text.Encoding.ASCII.GetBytes("gameTimeWrong\0")),
            m=>m.Q(Memory.T+48,Memory.B+0xe2f5a38),m=>m.I(Memory.T+80,unchecked((int)0x9f4be401)),m=>m.Put(Memory.T+88,BitConverter.GetBytes((ushort)0x7ff)),
            m=>m.Put(Memory.B+0xe3bf7e0+56,BitConverter.GetBytes((ushort)0)),m=>m.Put(Memory.B+0xe3bf7e0+56,BitConverter.GetBytes((ushort)513)),
            m=>m.I(Memory.T+80,unchecked((int)0x9f4a6d00)),m=>m.Put(Memory.T+96,m.Read(Memory.T+48,48))}){
            var invalid=new Memory();edit(invalid);Reject(()=>PracticeTimeOptionBinding.Capture(invalid.Read,image),"Missing, malformed, ambiguous or foreign launch metadata cannot authorize a native write");
        }
        if(args.Length!=0){
            if(args.Length!=1)throw new ArgumentException("Optional private fixture folder only.");
            string folder=args[0];Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,"practice-time.bin"),body);File.WriteAllBytes(Path.Combine(folder,"practice-time-final.bin"),finalBody);File.WriteAllBytes(Path.Combine(folder,"practice-time-main.bin"),mainBody);
            var memory=new Dictionary<long,byte[]>();
            foreach(var region in NativeRuntime.PracticeTimeContracts)memory.Add(image+region.Rva,File.ReadAllBytes(Path.Combine(folder,"practice-time-"+region.Rva.ToString("x")+".bin")));
            NativeRuntime.VerifyPracticeTime((a,n)=>ReadRegion(memory,a,n),image);Check(true,"Verified native time boundary and conversion accepted");
            foreach(long address in new List<long>(memory.Keys)){
                byte[] original=memory[address];memory[address]=(byte[])original.Clone();memory[address][original.Length-1]^=1;
                Reject(()=>NativeRuntime.VerifyPracticeTime((a,n)=>(byte[])memory[a].Clone(),image),"Changed native tail cannot disable verification");memory[address]=original;
            }
            Compatibility(memory,image,folder);
        }
        Console.WriteLine("PASS: "+count+" practice time choice/distribution/bounds/contract checks. No game access.");
    }
}
