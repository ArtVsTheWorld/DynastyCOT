using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace SituationalPractice
{
    public sealed partial class NativeRuntime
    {
        internal const string PassSkeletonAsset="football/minigames/shared/scenarios/passskeleton/scen_pass_skeleton_off";
        internal const string RushingAttackAsset="football/minigames/shared/scenarios/rushingattack/scen_rushing_attack";
        internal const int MiniGameCloneLimit=16,MiniGameObjectLimit=128;
        // Native popup Cancel is PRACTICE_TYPE_COUNT (5); custom choices must
        // survive its response handler before the native enum setter sees them.
        internal const byte MiniGamePassSkeletonKey=4,MiniGameCancelKey=5,MiniGameRushingAttackKey=6;
        // Use the frame's definition-read boundary, leaving BTF's invocation
        // vtable and its verified 24-byte native entry completely untouched.
        internal static readonly long[] MiniGameSites={0x7c3c169,0x7ab25d0,0x2fae5f0,0x2fa631c};
        internal static readonly byte[][] MiniGamePrefixes={
            Hex("488d14d0488915cc1be407488b4658"),
            Hex("48895c2408574883ec40488bf9bb0f000000"),
            Hex("48895c241848896c24205741564157"),
            Hex("488b8be0060000c683f107000000")};
        // The script boundary's RIP-relative store is relocated explicitly.
        // The rating caller separately proves its complete argument map.
        internal static readonly long[] MiniGameProofSites={0x2fb8ec1,0x4ff94f0,0x7c3c110,0x7ab25d0,0x7b09bee,0x2fa62ff,0x2fb9cf0,0x2fa7340,0x2fa6362};
        internal static readonly byte[][] MiniGameProofs={
            Hex("498b8650010000488bcb488b14074883e2fb8b4218448b4a24448b42208b521c89442420e80657ffff"),
            Hex("4883ec58488b05e599650a4885c0741480b88400000000740b8b808c0000004883c458c3"),
            Hex("48895c241048896c2418488974242057415641574883ec20"),
            Hex("48895c2408574883ec40488bf9bb0f00000085d2743683ea01742483ea01741883ea01740c83fa01752bbb04000000eb1dbb03000000eb16bb02000000eb0fbb010000008899c4050000eb0933dbc681c40500000133d28bcbe8426c54fd"),
            Hex("488b055bc7f607488b08488b991801000033c9e8fa3c40fc488b0d43c7f6078bd0ffd3"),
            Hex("488b4218488981f8070000488b89500700004885c97406488b01ff5008"),
            Hex("8bd1488b0dc7bd440c4885c90f853ed6feffc3"),
            Hex("40534883ec20488b81f8070000488bd94885c0746085d2785c488b08488b4008482bc148c1f8033bd07d4a8bc249c7c0ffffffff488b14c10f1f84000000000049ffc042803c020075f6488d4c2430e80cfb19fe488b442430803800740d488d542430488bcbe865fdffff488d4c2430e8cb0d1afe4883c4205bc3"),
            Hex("80bbf1070000000f8515010000488b8b500700004885c90f8405010000488b41088038000f84f8000000488b01488b5c24504883c4305f48ff6010")};

        // No game AST is distributed. Only our extra instructions are stored;
        // exact native bodies and resolved class constants are checked and copied
        // on the game thread, while the engine owns the live function receiver.
        internal static byte[] MiniGamePopupFragment(long literal)
        {
            var bytes=new List<byte>(MiniGameButtonFragment(literal,MiniGamePassSkeletonKey));
            bytes.AddRange(MiniGameButtonFragment(literal+0x20,MiniGameRushingAttackKey));
            return bytes.ToArray();
        }
        private static byte[] MiniGameButtonFragment(long literal,byte key)
        {
            var bytes=new List<byte>(Hex("a244b5045a437676a1"));
            bytes[3]=key;
            while((171+bytes.Count)%8!=0)bytes.Add(0);
            bytes.AddRange(BitConverter.GetBytes(literal));
            bytes.AddRange(Hex("b504b902a308015d"));
            int padding=(-bytes.Count)&7;if(padding==1)padding=9;
            if((padding&1)!=0){bytes.AddRange(Hex("595017"));padding-=3;}
            for(int i=0;i<padding;i+=2)bytes.AddRange(Hex("7617"));
            return bytes.ToArray();
        }
        private const string MiniSave="9c5051525355565741504151415241534154415541564157";
        private const string MiniRestore="415f415e415d415c415b415a415941585f5e5d5b5a59589d";
        private static void MiniAddress(Emitter b,string op,long value){b.H(op);b.Q(value);}
        private static void MiniImmediateText(Emitter b,string text,string fail,bool bytewise=false)
        {
            byte[] s=Encoding.ASCII.GetBytes(text);int at=0;
            while(!bytewise&&at+8<=s.Length){MiniAddress(b,"49ba",BitConverter.ToInt64(s,at));b.H("4c3950");b.B((byte)at);b.J("0f85",fail);at+=8;}
            for(;at<s.Length;at++){b.H("8078");b.B((byte)at);b.B(s[at]);b.J("0f85",fail);}
            b.H("8078");b.B((byte)s.Length);b.B(0);b.J("0f85",fail);
        }
        private static void MiniPoolText(Emitter b,long image,int index,string value,string fail)
        {
            b.H("498b4424284885c0");b.J("0f84",fail);
            b.H("488b80");b.I(index*8);b.H("4885c0");b.J("0f84",fail);
            MiniAddress(b,"49ba",image+0xbc4f450);b.H("4c3910");b.J("0f85",fail);
            b.H("488b40104885c0");b.J("0f84",fail);
            b.H("66837804");b.B((byte)value.Length);b.J("0f85",fail);
            b.H("4883c00c");MiniImmediateText(b,value,fail);
        }
        private static void MiniCareer(Emitter b,long image,string fail,bool requireActive=true)
        {
            // Same active CareerManager ownership contract as LiveTables.h.
            // LeagueID alone must not admit a different mode's shared UI class.
            MiniAddress(b,"48b8",image+0xfa6c3f8);b.H("488b004885c0");b.J("0f84",fail);
            MiniAddress(b,"49ba",image+0xbab6698);b.H("4c3910");b.J("0f85",fail);
            if(requireActive){b.H("80b8b107000000");b.J("0f84",fail);}
            b.H("488b90600400004885d2");b.J("0f84",fail);
            b.H("488b88680400004885c9");b.J("0f84",fail);
            MiniAddress(b,"49ba",image+0xbcf77f8);b.H("4c3911");b.J("0f85",fail);
            b.H("48395120");b.J("0f85",fail);
            b.H("488b80700400004885c0");b.J("0f84",fail);
            MiniAddress(b,"49ba",image+0xbd88208);b.H("4c3910");b.J("0f85",fail);
            b.H("488b81380200004885c0");b.J("0f84",fail);
            MiniAddress(b,"49ba",image+0xbd1b078);b.H("4c3910");b.J("0f84","career_database");
            MiniAddress(b,"49ba",image+0xbd1afd8);b.H("4c3910");b.J("0f85",fail);
            b.Label("career_database");
        }
        // r11=data, r15d=current LeagueID. Never substitutes a school identity.
        private static void MiniScope(Emitter b,long image,long data,bool selected,string fail)
        {
            MiniAddress(b,"49bb",data);b.H("41833b01");b.J("0f85",fail);
            MiniAddress(b,"48b8",image+0xf410dd0);b.H("833803");b.J("0f85",fail);
            MiniAddress(b,"48b8",image+0xf56fe88);b.H("448b384585ff");b.J("0f84",fail);
            b.H("4183ffff");b.J("0f84",fail);
            if(selected){
                b.H("45397b04");b.J("0f85",fail);b.H("41837b0c01");b.J("0f82",fail);
                MiniAddress(b,"48b8",image+0xd9fd898);b.H("83380e");b.J("0f85",fail);
                MiniAddress(b,"48b8",image+0xf652ee0);b.H("488b004885c0");b.J("0f84",fail);
                b.H("80b88400000001");b.J("0f85",fail);b.H("83b88c00000004");b.J("0f85",fail);
            }
        }
        private static void MiniNativeTail(Emitter b,long image,long entry,byte[] prefix)
        {
            b.Label("native");b.H(MiniRestore);
            if(entry==MiniGameSites[0]){
                b.H("488d14d04153");
                long target=image+entry+11+BitConverter.ToInt32(prefix,7);
                MiniAddress(b,"49bb",target);b.H("498913415b488b4658");
            }else b.Raw(prefix);
            b.Raw(Jump(image+entry+prefix.Length));
        }

        internal static byte[] BuildMiniGameSetter(long image,long data)
        {
            var b=new Emitter();b.H(MiniSave);MiniScope(b,image,data,false,"native");
            // Intercept the actual class setter before its enum conversion.
            // Key 6 is our ephemeral Rushing Attack choice; both drills enter
            // native practice type 4. No invalid enum reaches native setup.
            b.H("45397b08");b.J("0f85","native");MiniAddress(b,"48b8",image+0x7b09c11);
            b.H("4839842480000000");b.J("0f85","native");
            MiniAddress(b,"48b8",image+0xfa76350);b.H("483908");b.J("0f85","native");
            b.H("4885c9");b.J("0f84","native");MiniAddress(b,"48b8",image+0xbadc8f0);b.H("483901");b.J("0f85","native");
            b.H("83fa");b.B(MiniGamePassSkeletonKey);b.J("0f84","pass");b.H("83fa");b.B(MiniGameRushingAttackKey);b.J("0f84","rush");
            b.J("e9","clear");
            b.Label("rush");b.H("41c7432402000000");b.J("e9","arm");
            b.Label("pass");b.H("41c7432401000000");
            b.Label("arm");b.H("48c744246004000000");
            b.Label("arm_state");b.H("45897b0441c7430c01000000f041ff4338");b.J("e9","native");
            b.Label("clear");b.H("41c743040000000041c7430c0000000041c7432400000000");MiniNativeTail(b,image,MiniGameSites[1],MiniGamePrefixes[1]);return b.Finish();
        }

        internal static byte[] BuildMiniGameCatalog(long image,long data)
        {
            var b=new Emitter();b.H(MiniSave);MiniScope(b,image,data,true,"native");
            b.H("41837b0c01");b.J("0f85","native");
            // This is the native catalog-completion event, immediately after
            // it publishes +0x7f8. RBX is its currently leased manager. Do not
            // invoke from a worker or depend on a later pause-menu binding.
            MiniAddress(b,"48b8",image+0xf405ac0);b.H("483918");b.J("0f85","native");
            MiniAddress(b,"48b8",image+0xb3649e0);b.H("483903");b.J("0f85","native");
            b.H("48837b0800");b.J("0f85","native");
            foreach(int offset in new[]{0x7c8,0x7d8}){
                b.H("488b83");b.I(offset);b.H("4885c0");b.J("0f84","native");b.H("803800");b.J("0f85","native");
            }
            b.H("488b83f80700004885c0");b.J("0f84","missing");
            b.H("4c8b004d85c0");b.J("0f84","missing");b.H("488b48084c29c14881f900200000");b.J("0f87","missing");
            b.H("f6c107");b.J("0f85","missing");b.H("48c1e90385c9");b.J("0f84","missing");b.H("4531ed");
            b.Label("scenario_loop");b.H("4b8b04e84885c0");b.J("0f84","next");
            b.H("41837b2401");b.J("0f84","pass_asset");b.H("41837b2402");b.J("0f85","missing");
            MiniImmediateText(b,RushingAttackAsset,"next",true);b.J("e9","launch");
            b.Label("pass_asset");MiniImmediateText(b,PassSkeletonAsset,"next",true);b.J("e9","launch");
            b.Label("next");b.H("41ffc54139cd");b.J("0f82","scenario_loop");
            b.Label("missing");b.H("f041ff433c");b.J("e9","native");
            b.Label("launch");
            // Share cleanup's publication lock and recheck enabled under it.
            b.H("31c0ba01000000f0410fb15320");b.J("0f85","native");
            MiniScope(b,image,data,true,"unlock");b.H("41837b0c01");b.J("0f85","unlock");
            // Exactly one native initial selection; no retries or hub relaunch.
            b.H("41c7430c02000000f041ff4314c683f107000001");
            // At this inspected event boundary RSP is 16-byte aligned. Preserve
            // volatile vector registers as well as all GPRs around our call.
            b.H("4881ec80000000");
            for(int i=0;i<6;i++){b.H("f30f7f");b.B((byte)(0x44+i*8));b.B(0x24);b.B((byte)(0x20+i*16));}
            b.H("488bcb418bd5");MiniAddress(b,"48b8",image+0x2fa7340);b.H("ffd0");
            for(int i=0;i<6;i++){b.H("f30f6f");b.B((byte)(0x44+i*8));b.B(0x24);b.B((byte)(0x20+i*16));}
            b.H("4881c480000000");MiniAddress(b,"49bb",data);b.H("41c7432000000000");b.H(MiniRestore);b.Raw(Jump(image+0x2fa6362));
            b.Label("unlock");b.H("41c7432000000000");MiniNativeTail(b,image,MiniGameSites[3],MiniGamePrefixes[3]);return b.Finish();
        }
        internal static byte[] BuildMiniGameRatings(long image,long data)
        {
            var b=new Emitter();b.H(MiniSave);MiniScope(b,image,data,true,"native");
            MiniAddress(b,"48b8",image+0x2fb660a);b.H("4839842480000000");b.J("0f85","native");
            // R14 is the caller's leased scenario asset, not a worker pointer.
            b.H("4d85f6");b.J("0f84","native");MiniAddress(b,"48b8",image+0xb34f218);
            b.H("493906");b.J("0f85","native");
            b.H("41837b2401");b.J("0f84","pass");b.H("41837b2402");b.J("0f85","native");
            // Verified Rushing Attack records: CPU AnyPosition Tackle=70;
            // AnyUser RunningBack AllRatings=99; CPU AnyPosition AllRatings=95.
            b.H("83fa01");b.J("0f84","rush_cpu");b.H("83fa02");b.J("0f85","native");
            b.H("4183f80b");b.J("0f85","native");b.H("4183f93a");b.J("0f85","native");
            b.H("83bc24a800000063");b.J("0f85","native");b.J("e9","rush_asset");
            b.Label("rush_cpu");b.H("4585c0");b.J("0f85","native");b.H("4183f90b");b.J("0f84","rush_tackle");
            b.H("4183f93a");b.J("0f85","native");b.H("83bc24a80000005f");b.J("0f85","native");b.J("e9","rush_asset");
            b.Label("rush_tackle");b.H("83bc24a800000046");b.J("0f85","native");
            b.Label("rush_asset");b.H("498b46184885c0");b.J("0f84","native");
            MiniImmediateText(b,"football/MiniGames/Shared/Scenarios/RushingAttack/SCEN_Rushing_Attack","native",true);
            MiniAddress(b,"49bb",data);b.H("f041ff4328");b.J("e9","skip");
            b.Label("pass");b.H("4183f93a");b.J("0f85","native");b.H("4585c0");b.J("0f85","native");
            b.H("8d42ff83f801");b.J("0f87","native");b.H("83bc24a800000055");b.J("0f85","native");
            b.H("498b46184885c0");b.J("0f84","native");
            MiniImmediateText(b,"football/MiniGames/Shared/Scenarios/PassSkeleton/SCEN_Pass_Skeleton_Off","native",true);
            MiniAddress(b,"49bb",data);b.H("f041ff4318");
            b.Label("skip");b.H(MiniRestore);b.H("c3");
            MiniNativeTail(b,image,MiniGameSites[2],MiniGamePrefixes[2]);return b.Finish();
        }

        internal static byte[] BuildMiniGameScript(long image,long data)
        {
            var b=new Emitter();b.H(MiniSave);MiniAddress(b,"49bb",data);
            b.H("488bde");MiniAddress(b,"48b8",image+0xbc50ce8);b.H("483903");b.J("0f85","native");
            b.H("4c8b63584d85e4");b.J("0f84","native");
            // Definitions can outlive a menu or Dynasty. Restore only our exact
            // immutable clone first, then resolve the current scope afresh.
            MiniAddress(b,"48b8",data+0x1000);b.H("4939c4");b.J("0f82","source_definition");
            MiniAddress(b,"48b8",data+0x3000);b.H("4939c4");b.J("0f83","source_definition");
            b.H("458b433431c94183f810");b.J("0f87","native");
            b.Label("owned_loop");b.H("4439c1");b.J("0f83","native");b.H("488bc148c1e005498d9403800000004c396210");b.J("0f84","restore_definition");b.H("ffc1");b.J("e9","owned_loop");
            b.Label("restore_definition");b.H("4c8b32498b462848394208");b.J("0f85","native");
            b.H("4c89e0f04c0fb17358");b.J("0f85","native");b.H("4d89f4");
            b.Label("source_definition");MiniScope(b,image,data,false,"native");
            b.H("41837c240800");b.J("0f85","native");
            b.H("41817c2418e2000000");b.J("0f85","native");
            b.Label("popup");b.H("41817c240c03002900");b.J("0f85","native");b.H("41817c24202b010000");b.J("0f85","native");
            MiniAddress(b,"48b8",image+0xd9fd898);b.H("8338ff");b.J("0f84","popup_scope");b.H("83380e");b.J("0f85","native");
            b.Label("popup_scope");MiniCareer(b,image,"native");MiniPoolText(b,image,1,"madden","native");MiniPoolText(b,image,5,"UcmTeamPracticeStrategy","native");
            MiniPoolText(b,image,68,"key","native");MiniPoolText(b,image,264,"AddButton","native");
            b.H("31ed");MiniAddress(b,"49be",0x0732613a27af52dfL);b.H("b9e2000000");
            b.Label("hash");b.H("498d742430");MiniAddress(b,"48b8",unchecked((long)14695981039346656037UL));MiniAddress(b,"48ba",1099511628211L);
            b.Label("hash_loop");b.H("440fb6064c31c0480fafc248ffc6ffc9");b.J("0f85","hash_loop");b.H("4c39f0");b.J("0f85","native");
            b.H("4531ed");
            b.Label("lock");MiniAddress(b,"49bb",data);b.H("31c0ba01000000f0410fb15320");b.J("0f85","native");
            // Cleanup can disable the adapter while this call is being
            // classified. Recheck under the mutation lock before publishing.
            b.H("41833b01");b.J("0f85","unlock");
            b.H("458b43344183f810");b.J("0f87","unlock");b.H("31c9");
            b.Label("cache_loop");b.H("4439c1");b.J("0f83","new_clone");b.H("488bc148c1e005498d940380000000");
            b.H("4c3922");b.J("0f85","cache_next");b.H("498b44242848394208");b.J("0f85","cache_next");
            b.H("396a18");b.J("0f85","cache_next");b.H("44396a1c");b.J("0f85","cache_next");b.H("4c8b7210");b.J("e9","redirect");
            b.Label("cache_next");b.H("ffc1");b.J("e9","cache_loop");
            b.Label("new_clone");b.H("4183f810");b.J("0f83","exhausted");b.H("498bc048c1e0094d8db40300100000");
            b.H("4c89e64c89f7b930000000f3a4");
            b.H("498d742430b9ab000000f3a4");
            MiniAddress(b,"48be",data+0x700);b.H("b9");b.I(MiniGamePopupFragment(0).Length);
            b.Label("copy_fragment");b.H("f3a4498db424db000000b937000000f3a441c74618");b.I(226+MiniGamePopupFragment(0).Length);
            b.Label("publish_clone");b.H("498bc048c1e005498d940380000000498b442428488942084c897210896a1844896a1c4c892241ff4334");
            b.Label("redirect");
            // Keep a bounded, ownership-checked restoration inventory.
            b.H("418b4b2c31d2");b.Label("object_loop");b.H("39ca");b.J("0f83","new_object");b.H("486bc218498d8c0300400000483919");b.J("0f84","object_ready");b.H("418b4b2cffc2");b.J("e9","object_loop");
            b.Label("new_object");b.H("81fa80000000");b.J("0f83","exhausted");b.H("486bc218498d8c03004000004889194c8961084c89711041ff432c");
            b.Label("object_ready");b.H("4c8961084c8971104c89e0f04c0fb17358");b.J("0f85","unlock");b.H("45897b08f041ff4310");b.J("e9","unlock");
            b.Label("exhausted");b.H("f041ff431c");b.Label("unlock");b.H("41c7432000000000");MiniNativeTail(b,image,MiniGameSites[0],MiniGamePrefixes[0]);return b.Finish();
        }

        internal sealed class DynastyMiniGames : IDisposable
        {
            private readonly NativeRuntime io;
            private readonly List<Patch> patches=new List<Patch>();
            private int lastMenus,lastLaunches,lastOverrides,lastBound,lastArmed,lastMissing,lastRushing;
            private readonly Stopwatch launchWatch=new Stopwatch();
            private bool observedScenario,reportedWait;
            private bool exposed;
            private readonly Stopwatch adapterTimer=Stopwatch.StartNew();
            private PracticeTimeRuntime practiceTime;
            private long nextTimeAttempt;
            private string timeError;
            internal DynastyMiniGames(int pid,Action<string> log)
            {
                io=new NativeRuntime(pid,log,false);
                try{
                    for(int i=0;i<MiniGameSites.Length;i++)if(!Equal(io.Read(io.image+MiniGameSites[i],MiniGamePrefixes[i].Length),MiniGamePrefixes[i]))throw new InvalidOperationException("Mini-game native entry differs at "+MiniGameSites[i].ToString("x")+"; no mini-game hooks installed.");
                    for(int i=0;i<MiniGameProofSites.Length;i++)if(!Equal(io.Read(io.image+MiniGameProofSites[i],MiniGameProofs[i].Length),MiniGameProofs[i]))throw new InvalidOperationException("Mini-game argument/layout proof differs; no mini-game hooks installed.");
                    io.data=VirtualAllocEx(io.handle,IntPtr.Zero,new UIntPtr(65536),0x3000,4).ToInt64();io.code=VirtualAllocEx(io.handle,IntPtr.Zero,new UIntPtr(16384),0x3000,4).ToInt64();
                    if(io.data==0||io.code==0)throw new InvalidOperationException("Cannot allocate mini-game adapter.");
                    io.Write(io.data+0x600,Encoding.ASCII.GetBytes("Pass Skeleton\0"));io.Write(io.data+0x620,Encoding.ASCII.GetBytes("Rushing Attack\0"));io.Write(io.data+0x700,MiniGamePopupFragment(io.data+0x600));
                    byte[][] code={BuildMiniGameScript(io.image,io.data),BuildMiniGameSetter(io.image,io.data),BuildMiniGameRatings(io.image,io.data),BuildMiniGameCatalog(io.image,io.data)};
                    for(int i=0;i<code.Length;i++){if(code[i].Length>4096)throw new InvalidOperationException("Mini-game hook exceeds its slot.");io.Write(io.code+i*4096,code[i]);patches.Add(new Patch{Address=io.image+MiniGameSites[i],Original=MiniGamePrefixes[i],Replacement=Pad(Jump(io.code+i*4096),MiniGamePrefixes[i].Length)});}
                    uint old;if(!VirtualProtectEx(io.handle,new IntPtr(io.code),new UIntPtr(16384),0x20,out old))throw new InvalidOperationException("Cannot protect mini-game adapter code.");FlushInstructionCache(io.handle,new IntPtr(io.code),new UIntPtr(16384));
                    using(var freeze=new FrozenThreads(io.game,io.image,MiniGameSites,MiniGamePrefixes)){
                        foreach(var patch in patches)if(!Equal(io.Read(patch.Address,patch.Original.Length),patch.Original))throw new InvalidOperationException("Mini-game hook ownership changed.");
                        try{exposed=true;foreach(var patch in patches)io.PatchBytes(patch.Address,patch.Replacement);}
                        catch{foreach(var patch in patches)io.PatchBytes(patch.Address,patch.Original);throw;}
                    }
                    io.Write(io.data,BitConverter.GetBytes(1));log("Dynasty Pass Skeleton / Rushing Attack adapter ready. Native roster launch retained; exact UI contracts required. Live launch/return and actual-rating acceptance remain pending.");
                }catch{if(!exposed){if(io.code!=0)VirtualFreeEx(io.handle,new IntPtr(io.code),UIntPtr.Zero,0x8000);if(io.data!=0)VirtualFreeEx(io.handle,new IntPtr(io.data),UIntPtr.Zero,0x8000);}CloseHandle(io.handle);io.handle=IntPtr.Zero;io.game.Dispose();throw;}
            }
            internal void Poll()
            {
                if(practiceTime==null&&adapterTimer.ElapsedMilliseconds>=nextTimeAttempt){
                    nextTimeAttempt=adapterTimer.ElapsedMilliseconds+10000;
                    try{practiceTime=new PracticeTimeRuntime(io.game.Id,io.log);timeError=null;}
                    catch(Exception error){if(error is PracticeTimeRetainedException)nextTimeAttempt=long.MaxValue;if(timeError!=error.Message){timeError=error.Message;io.log("Random practice time unavailable; native time retained: "+error.Message);}}
                }
                if(practiceTime!=null){try{practiceTime.Poll();}catch(Exception error){if(timeError!=error.Message){timeError=error.Message;io.log("Practice time diagnostics unavailable: "+error.Message);}}}
                var b=io.Read(io.data,64);int menus=BitConverter.ToInt32(b,16),launches=BitConverter.ToInt32(b,20),ratings=BitConverter.ToInt32(b,24),bound=BitConverter.ToInt32(b,28),armed=BitConverter.ToInt32(b,56),missing=BitConverter.ToInt32(b,60),rushing=BitConverter.ToInt32(b,40);
                if(armed!=lastArmed){launchWatch.Restart();observedScenario=false;reportedWait=false;}
                if(menus!=lastMenus||launches!=lastLaunches||ratings!=lastOverrides||bound!=lastBound||armed!=lastArmed||missing!=lastMissing||rushing!=lastRushing){io.log("Dynasty practice types: menu attachments="+menus+"; armed selections="+armed+"; selected drill="+(BitConverter.ToInt32(b,36)==1?"Pass Skeleton":BitConverter.ToInt32(b,36)==2?"Rushing Attack":"none")+"; native catalog launch requests="+launches+"; missing/invalid catalog refusals="+missing+"; Pass Skeleton 85-rating overrides skipped="+ratings+"; Rushing Attack rating overrides skipped="+rushing+"; bounded-cache refusals="+bound+". Counters do not establish roster, gameplay or clean-return acceptance.");lastMenus=menus;lastLaunches=launches;lastOverrides=ratings;lastBound=bound;lastArmed=armed;lastMissing=missing;lastRushing=rushing;}
                int state=BitConverter.ToInt32(b,12),league=BitConverter.ToInt32(b,4),drill=BitConverter.ToInt32(b,36);
                if(drill==3||state<1||league==0||io.Int(io.image+0xf56fe88)!=league||io.Int(io.image+0xd9fd898)!=14){launchWatch.Stop();return;}
                if(!observedScenario&&state==2){
                    long manager=io.Long(io.image+0xf405ac0);
                    if(manager!=0&&io.Long(manager)==io.image+0xb3649e0){
                        long scene=io.Long(manager+8);
                        if(scene!=0&&io.Long(scene)==io.image+0xb34f218){
                            long name=io.Long(scene+24);byte[] expected=Encoding.ASCII.GetBytes((drill==1?"football/MiniGames/Shared/Scenarios/PassSkeleton/SCEN_Pass_Skeleton_Off":drill==2?"football/MiniGames/Shared/Scenarios/RushingAttack/SCEN_Rushing_Attack":"unsupported")+"\0");
                            if(name!=0&&Equal(io.Read(name,expected.Length),expected)){observedScenario=true;io.log("Dynasty mini-games: matching native scenario object observed. Instructions, on-field roster/ratings, gameplay and return still require live acceptance.");}
                        }
                    }
                }
                if(!observedScenario&&!reportedWait&&launchWatch.ElapsedMilliseconds>=30000){reportedWait=true;io.log("Dynasty mini-games: launch remains unconfirmed after 30 seconds; "+(state==1?"selection armed, no native catalog launch request observed":"native launch requested, no matching active scenario observed")+". No automatic replay or retry was attempted.");}
            }
            public void Dispose()
            {
                if(io.handle==IntPtr.Zero)return;
                Exception timeCleanup=null;
                if(practiceTime!=null){try{practiceTime.Dispose();practiceTime=null;}catch(Exception error){timeCleanup=error;}}
                if(!io.game.HasExited){
                    io.Write(io.data,new byte[4]);
                    bool restored=false;
                    for(int attempt=0;attempt<200&&!restored;attempt++){
                    using(var freeze=new FrozenThreads(io.game,io.image,MiniGameSites,MiniGamePrefixes)){
                        // Never freeze a publisher and then race its resumed
                        // compare/exchange. Disabled callers recheck this lock.
                        if(io.Int(io.data+32)==0){
                        foreach(var p in patches)if(!Equal(io.Read(p.Address,p.Replacement.Length),p.Replacement))throw new InvalidOperationException("Mini-game hook owner changed; cleanup will not overwrite another hook.");
                        int count=io.Int(io.data+44);if(count<0||count>MiniGameObjectLimit)throw new InvalidOperationException("Invalid mini-game restoration inventory.");
                        for(int i=0;i<count;i++){
                            byte[] item=io.Read(io.data+0x4000+i*24,24);long obj=BitConverter.ToInt64(item,0),source=BitConverter.ToInt64(item,8),owned=BitConverter.ToInt64(item,16);
                            try{if(io.Long(obj)==io.image+0xbc50ce8&&io.Long(obj+0x58)==owned&&Equal(io.Read(source,24),io.Read(owned,24))&&io.Long(source+40)==io.Long(owned+40))io.Write(obj+0x58,BitConverter.GetBytes(source));}catch(InvalidOperationException){}
                        }
                        foreach(var p in patches)io.PatchBytes(p.Address,p.Original);
                        restored=true;
                        }
                    }
                    if(!restored)System.Threading.Thread.Sleep(1);
                    }
                    if(!restored)throw new InvalidOperationException("Mini-game UI publication did not quiesce. Adapter disabled; restart the game before replacing its helper.");
                    io.log("Mini-game entries restored. Exposed code and immutable UI definitions remain allocated until process exit.");
                }
                CloseHandle(io.handle);io.handle=IntPtr.Zero;io.game.Dispose();
                if(timeCleanup!=null)throw new InvalidOperationException("Other practice adapters cleaned up, but practice time restoration needs a restart: "+timeCleanup.Message,timeCleanup);
            }
        }
    }
}
