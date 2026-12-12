#pragma once
#include <cstdint>
// Native offsets for the inspected CFB27 layout. Signature checks are required;
// compatibility is not tied to an executable hash. Keep future binding changes
// here, separately from the configurable atmosphere rules.
namespace attendance::bindings {
// Read-only live carrier/animation tag layout; guarded type getter and asset identities.
inline constexpr uintptr_t ShowboatPlayerType=0x2ec8de0,ShowboatPlayerVtable=0xb338348,ShowboatAudioTagVtable=0xadb8140,ShowboatEnumValueVtable=0xae59958;
inline constexpr uintptr_t StartingAttendanceFormula=0x856fdb0,StartingAttendanceLaunch=0x90ae790,StartingAttendanceBoundary=0x7f1db88;
// Native authored replay lifecycle: complete prologues are checked before hooking.
inline constexpr uintptr_t ReplayEventNodeUpdate=0x7dd0980,ReplayEventNodeVtable=0xbc98638;
inline constexpr uintptr_t ReplayNodeUpdate=0x7dc80b0,ReplayNodeVtable=0xbc97b68;
inline constexpr uintptr_t PresentationClient=0x7d70070,PresentationEvent=0x7d700a0;
// Final native LegacySoundEntity event receiver and read-only Int32 variant accessor.
inline constexpr uintptr_t LegacySoundVtable=0xaf0fc98,LegacySoundReceive=0x1101fc0,VariantValue=0x5b305e0,Int32Type=0xf6543a0;
inline constexpr uintptr_t AudioUpdate=0x284cf70,CrowdQueue=0x3d45a40;
inline constexpr uintptr_t AttendanceUpdate=0x36388d0;
inline constexpr uintptr_t CrowdVisibility=0x64b8510,PeriodChange=0x5d093b0,CrowdPartResolve=0x650cf20;
// Read-only placement lookup verified against the native agent*16 position path.
inline constexpr uintptr_t SceneCrowdVtable=0xb7ef6c8,CrowdRendererVtable=0xb7ef4a8,CrowdPositionKey=0xb235958;
// GameStates post-update dispatches every active phase, including PreGame.
inline constexpr uintptr_t PresentationUpdate=0x5d14420;
inline constexpr uintptr_t MixerCreate=0x10ef850,MixerRelease=0x10f16d0,MixerManager=0xdc611f0;
inline constexpr uintptr_t MatchWrapper=0xf879960,ClockManager=0xf879568,GameStates=0xf879850;
inline constexpr uintptr_t CurrentDownGetter=0x6202d00,CurrentOffenseGetter=0x6204280;
inline constexpr uintptr_t TimeoutGetter=0x5d82430,FirstDownGetter=0x6203b90;
inline constexpr uintptr_t FirstDownLine=0x5d55c90,TurnoverGetter=0x2e94ef0;
inline constexpr uintptr_t FumblePredicate=0x6204d60;
inline constexpr uintptr_t SackPredicate=0x6205420,ForcedFumblePredicate=0x6205b50;
inline constexpr uintptr_t SackPlaySelectorVtable=0xb48b4d0,SackPlayIndexGetter=0x35b8e90;
inline constexpr uintptr_t FieldGoalBlockedPredicate=0x6204080; // Broadcast key 32: match flags bit 8.
inline constexpr uintptr_t LiveFootballEvent=0xe36a448,LiveFootballEventVtable=0xc2aa540,LiveFootballEventType=0x27606b0;
inline constexpr uintptr_t PlayStats=0xf3ed1a0,SelectedPlayer=0xd9e8430,PlayerContexts=0xe35b4a0;
inline constexpr uintptr_t SkillCounters=0xfaef6c8,SkillCountersVtable=0xbce2ff8,HurdleCountGetter=0x7d6ef90;
// Native catch-drop observer: +0x175 is copied from the knockout payload,
// also used for the native "Pass Dropped - KNOCKOUT!" event label.
inline constexpr uintptr_t CatchSummary=0xe36aaa0,CatchSummaryVtable=0xb1ecf88,CatchKnockoutStore=0x2795498,CatchSummaryReset=0x279c3e2;
// WasPassTipped queries event 39 in the native per-play event cache. The
// captured third-and-20 swat credited this event to the home defender.
inline constexpr uintptr_t PassTippedQuery=0x7d820fe,PlayEventLookup=0x7e009e0,PlayEventReceive=0x7e00850;
// Same stadium DB capacity reader and attendance option used by
// FootballMatchConditionsConstData. Reads only; no attendance/HFA mutation.
inline constexpr uintptr_t StadiumCapacity=0x38c5dd0,OptionQuery=0x90a6320;
inline constexpr unsigned AttendanceOption=0x9e1d2500;
inline constexpr uintptr_t MatchVtable=0xb48c408,RulesVtable=0xb48b910;
// Native IsNeutralStadium, also used by HFA suppression at 0x2e22c84.
inline constexpr uintptr_t NeutralGetter=0x6203590;
// Crowd slider in MixerBridge's cached user-volume array.
inline constexpr uintptr_t MasterSlider=0x1e8,CrowdSlider=0x1f4;
// Scoped crowd-event query and owned temporary event lifecycle.
inline constexpr uintptr_t SwellQuery=0x207b5d0,SwellQueryGet=0x20813d0,SwellQueryDestroy=0x207c200,SwellWeakRelease=0x14a06f0;
inline constexpr uintptr_t SwellAllocator=0xdc67570,SwellQueryType=0xf5d5898,SwellManagerGetter=0x3d43410;
inline constexpr uintptr_t SwellLookup=0x3d5ad30,SwellConstruct=0x3d530a0,SwellDestroy=0x3d54090,SwellSetInt=0x3d56be0,SwellSend=0x3d61240;
inline constexpr uintptr_t SwellArenaInit=0x113e980,SwellArenaDestroy=0x113ed40,SwellArenaVtable=0xada32b8;
// Output-only native excitement; never writes the native envelope or HFA.
inline constexpr uintptr_t IntensityUpdate=0x2845f90,IntensityVtable=0xb234f70;
inline constexpr uintptr_t IntensityLock=0x1151ef0,IntensityUnlock=0x1152d40,IntensityPublish=0x5b33c90;
// Presentation camera interfaces and read-only accessibility settings.
inline constexpr uintptr_t CameraViewCopy=0x80a59b0,CameraViewSlot=0xbd1ec60;
inline constexpr uintptr_t PlayCallService=0xe2e6818,PlayCallServiceVtable=0xb33fbd0,PlayCallTeamVtable=0xb2f5d60,PlayCallSelectedVtable=0xb2f59b0,PlayCallVtable=0xb1f0830;
inline constexpr uintptr_t OffensivePlayType=0x6204320,PlayCallTeamGet=0x2f27680,PlayCallSelectedGet=0x2b14470,PlayCallGet=0x2b14310,PlayCallType=0x27b9a50,PlayCallFallbackType=0x27b98e0;
inline constexpr uintptr_t BallControl=0xf8798a8,BallStateGetter=0x5d26d40,CatchPosition=0x6211380;
inline constexpr uintptr_t CameraOwner=0xfcf8e10,CameraGet=0xa18e200,CameraFind=0x80a39b0,CameraSet=0x80aff30,CameraVtable=0xbd1eb50;
inline constexpr uintptr_t CameraEffectsGetter=0x6206740,CameraSettingGetter=0x5cfd070;
inline constexpr uintptr_t CameraSettings=0xe2e22f0,CameraSettingsVtable=0xb7e7400;
// Read-only controller/team ownership used to select offense vs defense camera.
inline constexpr uintptr_t TeamInputManager=0xf879380,TeamInputManagerVtable=0xb337ab8;
inline constexpr uintptr_t MatchVisualManager=0xe390ca0,MatchVisualGetter=0x29f54f0,MatchVisualVtable=0xb279168;
inline constexpr uintptr_t HfaSelection=0xf3e2af8,HfaMeter=0xf3e2fd8,HfaMeterVtable=0xb30e1a8,HfaDisabledGetter=0x257a990;
inline constexpr uintptr_t HfaSelectionVtable=0xb30d9f0;
inline constexpr uintptr_t ReactionUpdate=0x28461f0,ReactionReceive=0x2845840,ReactionVtable=0xb235120;
// IsPaused UI accessor reads this same flag; only read it after verification.
inline constexpr uintptr_t PauseCheck=0x7bb01b0,PauseFlag=0xf562ef0;
// Named pause-tile text output; separate from the shared UI string writer.
inline constexpr uintptr_t PauseMenuText=0x7a2106b,MenuStringWriter=0x25a7b30,MenuTileVtable=0xb65a780;
// Replay manager: verified leaf getters expose playback and recording times.
// These fields are read only; live game clocks do not rewind with highlights.
inline constexpr uintptr_t ReplayManager=0xe388b08,ReplayVtable=0xc76cbf8;
inline constexpr uintptr_t ReplayTimeGetter=0xa157330,RecordingTimeGetter=0xa157340;
inline constexpr uintptr_t ReplayActiveGetter=0xa157420,ReplayStartGetter=0xa157460;
inline constexpr uintptr_t ReplayUpdate=0x28907a0,ReplayEntityVtable=0xb2438d0;
// CFB post-play expression evaluation. Match complete authored selectors;
// expression objects are discovered by evaluation, never by scanning the heap.
inline constexpr uintptr_t MuseLogicEvaluate=0x91473a0,MuseComparisonValue=0x9144f10;
inline constexpr uintptr_t MuseLogicVtable=0xbf335a8,MuseComparisonVtable=0xbf33520;
inline constexpr uintptr_t MuseConstantVtable=0xb65a4b0,MuseFunctionVtable=0xbc905a0,MuseActorFunctionVtable=0xbc906d0;
inline constexpr uintptr_t GameStatesVtable=0xb48d2a0;
// Read only. UI IsInSuperSimGameplayMode checks this controller's mode +8.
inline constexpr uintptr_t SuperSimController=0xf8f0ff8,SuperSimVtable=0xb7ecc00,SuperSimModeGetter=0x375ab90;
// Native APT IsInRealtimeSim / IsPlayCallOpen, independent of game phase.
inline constexpr uintptr_t ReplaySimApi=0xfa7a560,ReplaySimApiVtable=0xbaf4b60,ReplayRealtimeQuery=0x92210d0;
inline constexpr uintptr_t ReplayFlowApi=0xfa7b260,ReplayFlowApiVtable=0xbaf42f0,ReplayPlaycallQuery=0x7bb01e0;
}
