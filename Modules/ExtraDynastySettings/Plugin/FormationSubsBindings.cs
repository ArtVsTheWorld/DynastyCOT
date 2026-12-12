// Reviewed old-build native contracts. No whole-EXE allowlist.
namespace DynastyPlayClock { public sealed partial class DynastyPlayClockAction {
 private static readonly Region[] FormationSubsRegions = {
  new Region("Formation list and fixed frame",0x3764040,0x4a8,"4d56df3466382f6de99786a8e627020b5c5d54a1f65a96576c8080f19232ca31"),
  new Region("Set list and fixed frame",0x3763db0,0x290,"ea34e5ada11a5af2a1a7467098bb612b5bd500c0dd8db028a038da103bd33589"),
  new Region("Formation Subs owning refresh",0x7fe2a30,0x128,"948b12c29f25e7434334fe4b94eeb7377f1e7010426f86c9527e277976fd05b4"),
  new Region("Formation Subs initial list getter",0x7fcf560,0x5a,"9ac79201918866dc173b86128592695596c9533769eeecd9a730793f2a3a4101"),
  new Region("Formation Subs lazy list owner",0x7fe8920,0xe5,"a06f4d5e9a5384ea1de39d2f27de20cfdb1bfcdab9fd74bb7689fb447ec7ba43"),
  new Region("Formation Subs owning set refresh",0x7fcf5c0,0x61,"f6f6a609d5d180cc73905712df57c18487a9d52dcd1d764b9db1d13cb3923a10"),
  new Region("Native formation count",0x348c560,0x45,"385933cf506533851161cce1dd151cf910117defced6196ba53c44d34f443f5d"),
  new Region("Native formation item",0x348bd80,0xd7,"3c45e629c8f0a7ad135dc25c219ddddec7426d5480c444ee7966914c5c072553"),
  new Region("Native type getter",0x2f27630,0x12,"9face4739169090ef60c4f7c082ca79bf4ec00271fc081ff8fbd39d0314e7ad9"),
  new Region("Native ordinal to formation ID",0x347cd20,0x94,"e721f25fcc9cb19fe05e38aaadf0b294c39300d6a0ef27bd37f02c0bea7d749f"),
  new Region("Native formation lookup",0x347cc80,0xa0,"a507b9199506fc4bb54cf724a6f8b4b4c0d32fc076680a960b2a8dcf9ec718b9"),
  new Region("Native set count",0x347abe0,0x80,"fa9fcf0e169c5a49612f25d8ba243a5bc0a0c45a22ae458edf13e84088022f2b"),
  new Region("Native set lookup",0x347d0b0,0xc2,"e663d1e017fdc2a5a1fec361dcc9ba0b7ce47f7edd894691f555c7a642bafe36"),
  new Region("Native play count",0x347a390,0xbb,"1403ce9f421f890cdd12ab925d2ff8c8a6bf704a90a48e1c730d4c0df35654ad"),
  new Region("Native metadata vector copy",0x34816d0,0x34c,"691d36c279adff4f04c4ee7a21433195e49aef536734c6f8d849c58729872ba7"),
  new Region("Native formation copy",0x3482710,0x90,"fb9be9684f70135d5fc6b048392c10894e96f38c7a4f1b8dd2c1f83bf34ea812"),
  new Region("Native empty set result",0x3481b50,0x8,"f609537e75bd5426ba69d54a51c6c9585dc687ab11fa0ddefb7432b4d8c3cd83"),
  new Region("Native metadata constructor",0x35eebf0,0x165,"047d107641b695733c5a1c773b487d24d67489c09fbb7b6842e86120ce1790e2"),
  new Region("Formation Subs native commands",0x7fd55b0,0x698,"d5c622023667c9d4a412680afa25cdd0fb10b5ee539d776856accd3117fddebe"),
  new Region("Native formation-count core",0x347a1f0,0x1a0,"de0cbd44ed457a6f5a4eb339aa03f270af933aa697b0acb50a7f00ff3fcf31dc"),
  new Region("Native count-filter selection",0x2f27fe0,0x2c,"884cef0f530cf4eceace3c30d82aaf3e81dbac8074e26d39f0d47670fc8793fc"),
 };
 private static readonly Region[] FormationPreviewRegions = {
  new Region("Native set display name",0x2b14230,0x1e,"8e8b6b35cdfc93760102d4f4c4cdf7df364a7bf937f110cfc719ccad8ee1b922"),
  new Region("Formation preview producer",0x7b64ed0,0x215,"40117c5e7a292c97d30e5f4c9cff20bdc7105663b249176fac7f875f8bce2e0e"),
  new Region("Formation preview binding",0x7b489f0,0xac,"1bc4b554eb28ec56cb348572ac751418cf8050d44795ecd0539f7595774701de"),
  new Region("Formation preview registration",0x7b47a30,0x34,"1068d0c99c6ea5b706be1b089e79e817d4225355ea5d95a4dc44d3f4f52af59a"),
 };
 private static readonly byte[] FormationLookupCall=Hex("e8278ed1ff");
} }
