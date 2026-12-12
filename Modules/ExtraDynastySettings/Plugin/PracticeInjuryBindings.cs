// Reviewed November-update native practice-only injury contracts.
#pragma warning disable 1591
namespace DynastyPlayClock { public sealed partial class DynastyPlayClockAction {
 private const long PracticeRollSite=0x82949a3,PracticeRollCaller=0x8158166,PracticeNoInjury=0x8294baf;
 private const long PracticeRiskSite=0x8293670,PracticeRiskCaller=0x8880e70;
 private static readonly byte[] PracticeRollOriginal=Hex("c5f82ff0c5f828b424000100000f86f9010000");
 private static readonly byte[] PracticeRiskOriginal=Hex("4053555657415641574881ecc8000000");
 private static readonly Region[] PracticeInjuryRegions={
  new Region("Practice injury generation",0x82946b0,0x56a,"9f7afb64bb98ed43e0da8b26b45de333962b000a898723fcb364bc5639ac4d53"),
  new Region("Practice injury risk preview",0x8293670,0x239,"fa8b0008024df2b797d8e0d5919fd3164b8073d89b67031a2723f913985cadb9"),
  new Region("Weekly practice application",0x8157b60,0x880,"69b94bbd4f1d9af6b982cb5ec394602ccb386c77846e9800c93115143790bd46"),
  new Region("Practice risk player-position capture",0x8880a99,0x2a,"ed0f8f33c95d84786fda84c5394fa4e6d72bdebe03209f4f69ff1819759bccca"),
  new Region("Practice risk call",0x8880e2d,0x71,"9688a6c2caf7741c7a5937726cdfd4c74dd2bd885a9f67971fbd7d74bec36417"),
 };
} }
