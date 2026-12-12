using System;
using System.IO;
using System.Collections.Generic;
using SituationalPractice;

class PreseasonPracticeChecks
{
    static int checks;
    static void Check(bool value,string why){checks++;if(!value)throw new Exception(why);}
    // Execute the emitted expression, including its real short-circuit jumps.
    static bool Evaluate(byte[] code,int stage,int week,bool superstar)
    {
        var stack=new List<long>();long local=0;Func<long> pop=()=>{long v=stack[stack.Count-1];stack.RemoveAt(stack.Count-1);return v;};
        for(int pc=0;pc<22;pc++){
            long value=BitConverter.ToInt64(code,pc*24+8);int op=BitConverter.ToUInt16(code,pc*24+16),index=BitConverter.ToUInt16(code,pc*24+18);long a,b;
            switch(op){
            case 0:case 1:stack.Add(value);break;
            case 47:local=pop();break;case 21:stack.Add(local);break;
            case 9:stack.Add(index);break;
            case 17:Check(pop()==1&&index==6,"Week must come from SeasonInfo");stack.Add(week);break;
            case 15:Check(pop()==1&&index==5,"Stage must come from SeasonInfo");stack.Add(stage);break;
            case 16:Check(pop()==2&&index==91,"Preserve IsSuperstar gate");stack.Add(superstar?1:0);break;
            case 31:Check(index==806,"Verified season enum type");stack.Add(806);break;
            case 27:Check(pop()==806&&index==1,"NFLSeason enum member");stack.Add(1);break;
            case 57:stack.Add(stack[stack.Count-1]);break;
            case 75:if(pop()==0)pc+=checked((int)value)-1;break;
            case 66:stack.Add(pop()==0?1:0);break;
            case 64:b=pop();a=pop();stack.Add(a!=0&&b!=0?1:0);break;
            case 67:b=pop();a=pop();stack.Add(a==b?1:0);break;
            case 70:b=pop();a=pop();stack.Add(a<=b?1:0);break;
            case 71:b=pop();a=pop();stack.Add(a>=b?1:0);break;
            default:throw new Exception("Unexpected opcode");}
        }
        Check(stack.Count==1,"Balanced expression result");return pop()!=0;
    }
    static void Main(string[] args)
    {
        byte[] original=NativeRuntime.PreseasonProgram(false),patched=NativeRuntime.PreseasonProgram(true);Check(original.Length==528&&patched.Length==528,"Exactly 22 instructions");
        int changed=0;for(int n=0;n<original.Length;n++)if(original[n]!=patched[n]){changed++;Check(n==12*24+16&&original[n]==67&&patched[n]==70,"Only the stage comparison changes");}Check(changed==1,"One-byte rule change");
        foreach(int stage in new[]{0,1,2})foreach(int week in new[]{-1,0,1,31})foreach(bool superstar in new[]{false,true}){
            bool before=Evaluate(original,stage,week,superstar),after=Evaluate(patched,stage,week,superstar);
            Check(before==(week>=0&&stage==1&&!superstar),"Original native expression semantics");Check(after==(week>=0&&(stage==0||stage==1)&&!superstar),"Only preseason is admitted");if(stage!=0)Check(before==after,"Regular/offseason equivalence");
        }
        for(int n=0;n<original.Length;n++){byte[] altered=(byte[])original.Clone();altered[n]^=1;Check(!NativeRuntime.PreseasonCodeMatches(altered),"Every original instruction byte is checked");}
        Check(!NativeRuntime.PreseasonCodeMatches(new byte[0]),"Missing script rejected");
        if(args.Length==1){Directory.CreateDirectory(args[0]);File.WriteAllBytes(Path.Combine(args[0],"preseason-template.bin"),NativeRuntime.PreseasonTemplate(0x200010000));File.WriteAllBytes(Path.Combine(args[0],"preseason-gate.bin"),NativeRuntime.BuildPreseasonPractice(0x140000000,0x200000000));File.WriteAllBytes(Path.Combine(args[0],"preseason-original.bin"),original);File.WriteAllBytes(Path.Combine(args[0],"preseason-patched.bin"),patched);}
        Console.WriteLine("Preseason Practice checks passed: "+checks);
    }
}
