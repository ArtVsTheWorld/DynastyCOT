using File = Ace.DynastyCOT.StorageFile;
using System;
using System.Security.Cryptography;
using System.Diagnostics;
using System.IO;

namespace SituationalPractice
{
    // Verify the decrypted code we actually use, independent of the EXE's
    // container/signature/other sections. Hook entry ownership is checked separately.
    internal static class NativeCompatibility
    {
        internal sealed class Region
        {
            internal readonly long Rva;
            internal readonly int Length;
            internal readonly string Hash;
            internal Region(long rva,int length,string hash){Rva=rva;Length=length;Hash=hash;}
        }
        // November 19 layout, from the inspected unmodified native memory capture.
        // Contiguous unwind fragments are joined; leaf routines have exact bounds.
        // Call Sheet / Dynasty Hooks redirect two complete five-byte CALLs at
        // 0x7b87dc4 (CommitPlay) and 0x36053df (auto-playcall query). Exclude
        // only those instructions; retain every surrounding byte and all of
        // our hook entry checks. Gameplay hooks are unchanged.
        internal static readonly Region[] Regions={
            new Region(0x7b88f70, 40, "83d0b35ff29d488d4dba4324f735f2abbdf5f25d711aeaadd062d122fff833ed"),
            new Region(0x35c5a70, 514, "dd27b888be0bdde1997c3a71f2ff86c0ea56fbc09959261faf20745f7b84d8bc"),
            new Region(0x5fe59b0, 232, "c9ce855856000d4122885baa79e9c359aa90f98e399bd9d767055534a717c983"),
            new Region(0x2add1f0, 5, "22bdee30f3c1dd6de8568705cde8f9633bc6c8172fa06df18a8a27833dccb072"),
            new Region(0x348aba0, 86, "40fcfa2d50110b60c6d554ec26abbf9d25820ed360b81c54f492ae7c0928adfd"),
            new Region(0x35e68f0, 445, "4815a96dad7142ee736dd1fcf82b00e54df49c82425faa813e74884d20be1946"),
            new Region(0x35e7e10, 368, "a4e4983129c78539342662c9dca867954f4e87e4d4ec314c001a129f41499f00"),
            new Region(0x3602ef0, 3356, "60be5d512c57732ceb728343be8d7b2f1657fcc11b618c4479aef6177ffd1269"),
            new Region(0x36047f0, 1561, "132b902c2d123566ed313387d3171ec4c116709bd58480d489de294b363d5ccb"),
            new Region(0x3604e10, 1487, "a361b9627ef8f75340d3391570f35f09dd9cfd9c2d7b2fb6062ebc72401ea7ec"),
            new Region(0x36053e4, 486, "4807c3deabdca16774741a5f51cb3fa0a98356aab66a31e8f6c2dbd4a6caa817"),
            new Region(0x36a4b90, 1211, "4d123cbb9fcb3f94c3f5fded3b46bad1719acff934374605754cfec9a71b8f8d"),
            new Region(0x3781ab0, 136, "25fc75803d5f9e51b5df717ae4f845f6fa3fb1b3e4aeea07f35fad6d0f9f9f75"),
            new Region(0x3f0d8f0, 8, "bb5ef8114f533363ec5193a8a3fba5163b1b5686407262bd7a7ade6cb52bc653"),
            new Region(0x4ffa210, 1063, "e17dab46941b51456eb6e91bde68fbb590cbb333781560bd0f7ed1d737d6267f"),
            new Region(0x4ffa650, 262, "1d6f9f402a26261f34d5216cd6a9263d417300a2539383302a01ff368a5d48c2"),
            new Region(0x4ffa930, 783, "2c4b8a39934a2a9ede539a6b8311ffcfc480c81b87e7bc8799519c12d253b9c5"),
            new Region(0x4ffbe60, 89, "55d150d26319c0deda9894072b1cbd50b01ea15eb6d86b056a135b2bd7c50b9e"),
            new Region(0x5d15840, 271, "7efb3257b2eda468f9929121c17499e42042e3577c64bdd2b5fe7349cc12faa6"),
            new Region(0x5d50d20, 516, "abbb6456e74269ee9a781cf6cf753463f5014080d2d9321630f31d768ff45d16"),
            new Region(0x5d60420, 62, "38dbee39579ddb38a489b3c3a8ed52627758a9de474d1268cac602054f10eb37"),
            new Region(0x5d60460, 79, "619fc0d87fcfebd902ec5c12414614f06677ab389fe2e3f305b2bbc0ebfd48fc"),
            new Region(0x5d604b0, 1156, "4aa6cd4d3f918b57b5f10ed993e7f0a84ee9a66b1e0f7fe76c5edf54ff9d1041"),
            new Region(0x5d61990, 1053, "e5d04d7e51ac49382e66f7da6b0df130501b50fcfade16b57bc235895c344fb5"),
            new Region(0x5d73970, 2019, "25c81714bebe49b4831ee981bbe2876ca341966d3979f549b2108d79b0e49fb8"),
            new Region(0x5d77740, 7044, "f229f463483453b6b439cf88518fc47f6241f05123e08c975d680c175f329784"),
            new Region(0x5f10d10, 690, "467b597e3ef67480dbcae9e53d958953197c250835aee9f9cc37a45a5da4e145"),
            new Region(0x7b87c40, 388, "b0b610e4280e309b0938a4f6ccf4fef481cc6e804bf5cb2884ae706f9068e7a8"),
            new Region(0x7b87dc9, 44, "f1818eb56c5e204489895f167f71f3d9004e9268adb1f30091424c4d8e043935"),
            new Region(0x7ba31f0, 561, "a2603d1e645dc943426ad412c08cff8522159d3f9a6660b7cdc0c67328b30f76"),
            new Region(0x7bb4f90, 168, "88e868478515bc8e3dbfccbda086a7bcd02f3339e2c21d80da9c78f1e245a4f5"),
            new Region(0x7bb5200, 103, "7c7c919131c6733955a7eb6acf8d6d3d8d18201a1384819e96937b365d9ab0f0"),
            new Region(0xae47590, 16, "231f5cecc61699ca90f5e9acdbc4c47552f66daeb7ef55327cb7574cda9f29e5"),
            new Region(0xbac4d20, 16, "0f023d55ec1805f2c2fbbc1debe1075cfc153ebb81b7814f6f5b9bf7d613146b"),
            new Region(0xbac4d30, 16, "50ec86dca0a9e4d7818f30e38545007351cfd8c06883650b09d93f2789a41c3c"),
            new Region(0xbac4d40, 16, "27d6d18d488331575c4684105e46a16e69d9aa9c7b503590130d7081ec229bae"),
            new Region(0xbac4d50, 16, "c8a6e2851fe308ff9d0e7ce942774e14ca5d4f0655acf8167eae615207bae265"),
            new Region(0x5d60e10, 63, "a91527cf91e2b300d41985fdefdb1f9fbbdb08506975f1a9b78d4553427ace1d"),
            new Region(0x7bd41b0, 72, "4049eed60a49d9fd6299c46c8c40962ec22f66ad202aad26a70034e0d63897e3"),
            new Region(0x7c21180, 8, "9ea24e4ba6efc582790a43293061d77ce198f89b34fc23f4d75ceea8c417c740"),
            new Region(0x25a7b30, 168, "bf790e617bc7b9b635fd9fb571c63b44d0e959f726940d1cac3850a4e5611769"),
            new Region(0x5d51550, 596, "80bdd068811f4efa4b9bd9adad6bc8605fd4fd635d66de50355fbd31ab34fe9b"),
        };
        internal static void Verify(Func<long,int,byte[]> read,long image,Func<long,bool> extensionOwner=null)
        {
            using(var sha=SHA256.Create())foreach(var region in Regions) {
                byte[] bytes=read(image+region.Rva,region.Length);
                if(bytes==null || bytes.Length!=region.Length)
                    throw new InvalidOperationException("Cannot read required native code at RVA "+region.Rva.ToString("x")+". No hooks installed.");
                if(region.Rva==0x36047f0)bytes=ExtensionsPregame.Normalize(read,image,bytes,extensionOwner);
                if(region.Rva==0x5d15840)bytes=DynastyControllerCompatibility.Normalize(read,image,bytes);
                string actual=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
                if(actual!=region.Hash)
                    throw new InvalidOperationException("Required native code differs at RVA "+region.Rva.ToString("x")+" (expected "+region.Hash+", actual "+actual+"). Waiting for compatible decrypted code; no hooks installed.");
            }
        }
    }
}



namespace SituationalPractice {
 internal static class ExtensionsPregame {
  internal const string SupportedSha256="170633be325803b94b0389c39d9ace4ce20c676993b46e533fa14d6fafe690a0";
  static byte[] Original(){return new byte[]{0xe8,0x10,0xbb,0x00,0x00};}
  static bool Equal(byte[] a,byte[] b){if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;++i)if(a[i]!=b[i])return false;return true;}
  internal static bool Owner(Process game,long destination){
   foreach(ProcessModule module in game.Modules){if(destination!=module.BaseAddress.ToInt64()+0xe620||module.ModuleMemorySize!=344064)continue;
    using(var file=File.OpenRead(module.FileName))using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","").ToLowerInvariant()==SupportedSha256)return true;
   }return false;
  }
  internal static byte[] Normalize(Func<long,int,byte[]> read,long image,byte[] region,Func<long,bool> owner){
   const int offset=0x4b;if(region==null||region.Length!=1561)return region;
   var actual=new byte[5];Array.Copy(region,offset,actual,0,5);if(Equal(actual,Original()))return region;
   if(actual[0]!=0xe8||owner==null)throw new InvalidOperationException("Unknown pregame wrapper at RVA 360128b; no hooks installed.");
   long relay=image+0x360483b+5+BitConverter.ToInt32(actual,1);var code=read(relay,12);
   if(code==null||code.Length!=12||code[0]!=0x48||code[1]!=0xb8||code[10]!=0xff||code[11]!=0xe0)throw new InvalidOperationException("Unsupported Extensions pregame trampoline; no hooks installed.");
   long destination=BitConverter.ToInt64(code,2);var expected=Hex("4157415641554154555756534881ecc80000004889ce488d0d97470200e8fe67ffff8b0518da010083f8ff0f85570100008b05e5b2030085c00f8549010000448b1d22ea03008b1dbcb603004585db741f8b057dda010083f8ff74148b158ada");
   if(!owner(destination)||!Equal(read(destination,expected.Length),expected))throw new InvalidOperationException("Unverified Extensions pregame destination; no hooks installed.");
   var copy=(byte[])region.Clone();Array.Copy(Original(),0,copy,offset,5);return copy;
  }
  static byte[] Hex(string text){var bytes=new byte[text.Length/2];for(int i=0;i<bytes.Length;++i)bytes[i]=Convert.ToByte(text.Substring(i*2,2),16);return bytes;}
 }
}
