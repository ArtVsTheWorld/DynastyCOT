// Offline production-normalizer checks. No process handle or installation code.
using System;using System.Collections.Generic;using SituationalPractice;
class PreUpdateControllerChecks {
 static int checks;static void Check(bool value){checks++;if(!value)throw new Exception("Controller ownership regression");}
 static int Main(){foreach(long image in new[]{0x140000000L,0x180000000L,0x7ff600000000L}){
  long remote=0x300000000L;var memory=new Dictionary<long,byte[]>();var source=new byte[271];byte[] prefix={0x48,0x89,0x5c,0x24,0x10,0x48,0x89,0x6c,0x24,0x18,0x48,0x89,0x74,0x24,0x20};Array.Copy(prefix,source,prefix.Length);
  byte[] hook=(byte[])source.Clone();Array.Copy(DynastyControllerCompatibility.Entry(remote+0x400,15),hook,15);
  memory[image+0xbaced38]=BitConverter.GetBytes(remote);memory[image+0x7fae660]=DynastyControllerCompatibility.Entry(remote+0xc00,17);byte[][] blocks=DynastyControllerCompatibility.Blocks(image,remote);for(int i=0;i<blocks.Length;i++)memory[remote+i*1024]=blocks[i];
  Func<long,int,byte[]> read=(at,n)=>{foreach(var p in memory)if(at>=p.Key&&at-p.Key<=p.Value.Length&&n<=p.Value.Length-(at-p.Key)){var b=new byte[n];Array.Copy(p.Value,at-p.Key,b,0,n);return b;}return null;};
  byte[] restored=DynastyControllerCompatibility.Normalize(read,image,hook);Check(restored.Length==source.Length);for(int i=0;i<source.Length;i++)Check(restored[i]==source[i]);Check(hook[0]==0xff);
  for(int i=0;i<blocks.Length;i++)for(int j=0;j<blocks[i].Length;j++){
   blocks[i][j]^=1;bool rejected=false;try{DynastyControllerCompatibility.Normalize(read,image,hook);}catch(InvalidOperationException){rejected=true;}Check(rejected);blocks[i][j]^=1;
  }
  memory.Remove(remote);bool missing=false;try{DynastyControllerCompatibility.Normalize(read,image,hook);}catch(InvalidOperationException){missing=true;}Check(missing);
 }Console.WriteLine("PASS "+checks+" production controller ownership checks; ASLR, full body mutations, missing evidence, local-only normalization.");return 0;}
}
