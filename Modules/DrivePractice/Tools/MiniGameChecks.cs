using System;
using System.IO;
using SituationalPractice;
class MiniGameChecks
{
    static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Main(string[] args)
    {
        const long image=0x140000000,data=0x200000000;
        for(int mode=0;mode<20;mode++)for(int type=0;type<16;type++)
            Require(NativeRuntime.OfflinePracticeEligible(mode,3,true,type)==((mode==14||mode==17)&&type!=4),"Mini-game/ordinary practice isolation");
        Require(!NativeRuntime.OfflinePracticeEligible(14,2,true),"Online session rejected");
        Require(!NativeRuntime.OfflinePracticeEligible(14,3,false),"Non-practice rejected");
        Require(NativeRuntime.MiniGamePassSkeletonKey!=NativeRuntime.MiniGameCancelKey&&NativeRuntime.MiniGameRushingAttackKey!=NativeRuntime.MiniGameCancelKey,"Custom choices must not use native Cancel key");
        foreach(var type in typeof(NativeRuntime).Assembly.GetTypes())
            Require(!type.Name.StartsWith("Seven",StringComparison.Ordinal)&&!type.Name.StartsWith("PassSkeleton",StringComparison.Ordinal),"Retired runtime, observer and personnel types must not ship");
        var fragment=NativeRuntime.MiniGamePopupFragment(data+0x600);
        Require(fragment.Length%8==0,"Insertion retains native absolute action alignment");
        Require(fragment.Length<128,"Popup fragment fits reserved slot");
        byte[][] code={NativeRuntime.BuildMiniGameScript(image,data),NativeRuntime.BuildMiniGameSetter(image,data),NativeRuntime.BuildMiniGameRatings(image,data),NativeRuntime.BuildMiniGameCatalog(image,data)};
        for(int i=0;i<code.Length;i++)Require(code[i].Length<4096,"Mini-game hook fits slot");
        if(args.Length!=0){Directory.CreateDirectory(args[0]);for(int i=0;i<code.Length;i++)File.WriteAllBytes(Path.Combine(args[0],"mini-"+i+".bin"),code[i]);File.WriteAllBytes(Path.Combine(args[0],"mini-fragment.bin"),fragment);File.WriteAllBytes(Path.Combine(args[0],"mini-setter-native.bin"),NativeRuntime.MiniGameProofs[3]);}
        Console.WriteLine("PASS: mini-game scope, custom UI fragment and hook-size checks; sizes="+code[0].Length+","+code[1].Length+","+code[2].Length+","+code[3].Length);
    }
}
