using System;
using FootballEditor.Services.Mods.Packages;
static class GameDllSdkChecks
{
 static void Main(string[] args){foreach(string dll in args){string reason=GameDllPackageLibrary.NotForTheGame(dll);if(reason!=null)throw new Exception(dll+": "+reason);Console.WriteLine("FMM SDK accepts native game DLL: "+System.IO.Path.GetFileName(dll));}}
}
