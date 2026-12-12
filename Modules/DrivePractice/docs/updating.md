# After an EA update

The current code targets the November 19, 2026 native layout. A game update can move
functions, globals, vtables and jump tables by different amounts. A single address
offset is not enough.

1. Keep an unmodified decrypted capture of the working build under `private/`.
2. Launch the updated game without native plugins. Let it reach the menus.
3. Capture only its code/read-only sections. This command opens the game read-only:

```powershell
python Tools/native_tools.py capture --pid <game-pid> --output private/new.pe.bin
python Tools/native_tools.py verify private/new.pe.bin
python Tools/native_tools.py map private/old.pe.bin private/new.pe.bin --output private/address-map.json
```

The map is a list of suggestions. It does not change source or patch the game.
Unique instruction matches include paired RIP-relative globals and call targets.
Unresolved or cloned functions need manual review. Use the disassembler as needed:

```powershell
python Tools/native_tools.py disasm private/new.pe.bin 0x123456 --length 0x200
```

4. Review every native reference in `docs/native-layout.json`, not just hook entries.
   Check instruction boundaries, preserved registers, return addresses, constant
   values, object offsets, vtable slots, jump tables and mode/side flags.
5. Update the source files listed below and the corresponding tests. Recalculate
   only the contracts whose new code you have inspected. Keep third-party hook
   exclusions narrow. Never disable compatibility checks just to make a build load.
6. Run `python Tools/export_layout.py`, review its diff, build, run tests, and package.
7. Test a fresh launch in the actual game with other plugins disabled, then repeat
   with the supported plugin combination. Check settings/stats, re-entry and exits.
8. Bump the version, update the short release README, commit, tag, and attach the
   ZIP containing the DLL, matching runtime folder and README.txt to a GitHub release. GitHub tests do not replace gameplay testing.

Captures, native reference binaries, SDK files, saves and logs stay local. They are
ignored by Git. Python inspection tools use `requirements-dev.txt` (Capstone).

## Source map

- `Plugin/NativeCompatibility.cs`: required region lengths and SHA-256 fingerprints.
- `Plugin/NativeRuntime.cs`: hook entries, replayed instructions, native calls and globals.
- `Plugin/DynastyMiniGames.cs`: pre-launch Dynasty popup, native catalog completion,
  scenario-name lookup and selective rating overrides. Check all thirteen exported
  native contracts, the RIP-relative store replay, resolved UI constants and
  complete UI body fingerprint. Verify GameSetupAdapterClass virtual +0x118 and the leased manager at catalog completion. Preserve BTF's separate invocation slot and
  entry-prefix ownership. See `docs/dynasty-minigames-private.md` for live gates.
- The experimental standalone 7-on-7 and expanded Pass Skeleton adapters were
  retired at the user's request on December 9, 2026. They are excluded from
  production source, hooks, menus and build dependencies. Stock Dynasty Pass
  Skeleton, Rushing Attack, practice time and preseason availability remain.
- `Plugin/DefenseChoice.cs`: playbook/personnel access and CPU selection.
- `Plugin/PracticeTime.cs`: optional Dynasty pre-launch random time and traced
  launch-record clock publication. Verify the 880-byte native frame/source
  projection at0x7f170d0 and 49-byte publication at0x7f17d45, with owned site
  0x7f17d5b and original CALL/return0x7f17d71/0x7f17d76. Preserve GDA's separate
  entry and0x7f17489 boundary. Midgame Save compatibility permits only its
  five-byte CALL at0x7f172b0 in a local comparison copy after exact module file
  identity, size, entry, relay and full live wrapper checks. Unknown owners or
  any other changed byte must still refuse; never patch that foreign CALL. Check exact
  schema binding, native frame, guarded lease, reached/refused diagnostics and
  source-record preservation. The .33 weather and .34 adapter+140 hooks are
  retired: neither was the observed practice launch route. See
  `docs/practice-time-private.md` for read-only trace evidence and live gates.
- `Plugin/PreseasonPractice.cs`: private preseason Practice availability. Verify
  the complete IEXP evaluator at 8067810 (333 bytes), its 621-byte constructor
  at 8063be0 and 152-byte vector destructor at 8063ec0. The owned boundary is
  8067878..8067886: replay both LEAs before saving registers, substitute only
  the borrowed program header, and replay the native CALL on the original
  stack. Require the current offline career/database/table owner, exact
  HUBMenuItem_CanShow row 52 and all 528 instruction bytes. Only Equal at
  instruction 12 becomes LessOrEqual. Preserve week and IsSuperstar checks.
  Hub availability runs before the gameplay-active byte is set; all gameplay
  MiniCareer callers retain the default active check. Native vector count /
  capacity pairs are four bytes, followed by unspecified padding. Never compare
  that padding with zero. Keep one immutable 8 KiB program and fixed 4 KiB
  code/data blocks; worker audits replace their one local cached generation.
  Recheck vanilla, AIO and Extensions added preseason weeks, practice entry,
  return/re-entry, regular season, offseason and RTG separately.
- `Plugin/SessionStats.cs`: native stats events and menu fields.
- `Plugin/PracticeAction.cs`, `PracticeRunner.cs`, `Diagnostics.cs`: launch and reporting.
- `NativeDrivePolicy.cs` and `DriveEngine.cs`: drive/scoring rules; keep these unchanged for a relocation-only update.

Fresh practice starts with gameplay hooks inactive and only the mode selector
available. The native menu scope is separate from the drive enable flag. Test
all three modes, both user sides, timeouts, Choose New Play, re-spotting,
turnovers/returns, mode changes and Stats. Returning to default practice must
restore the native HUD flags and two-sided picker; entering a custom mode must
finish selection once, with no penalty loop. When both native play-manager
readiness bytes at +0x50c and +0x50d are 1, changes into custom modes rebuild the lineup through
native phase 5 initialization, then resume phase 1 with the existing cached plays.
The phase-5 UI notification is suppressed only while the mode transaction is
pending. Calling phase 1 while already in phase 1 skips native entry and leaves
players unloaded. Returning to Default Practice always opens its native two-sided
picker after stage 2, including when both cached plays are ready. Clear only the
manager readiness bytes at +0x50c/+0x50d before notifying Default Practice: the
service can wait for fresh choices while HasTeamCalledPlay still reads old 1/1
flags, causing a hidden picker. Leave neighboring manager fields intact. Never send
that UI notification before native initialization finishes.
Choose New Play remains available. All custom-mode changes use this same entry.
Native mode
entry is applied at the safe preplay or play-selection update on the game thread.
If no complete cached pair exists, custom-mode entry waits for initialization stage 2 before opening
the picker; stages 0 and 1 can clear choices made too early. The pending UI
request lives at offset 12448. The 64-bit refresh-helper address at 12392 must
never overlap the 32-bit opponent-possession tag at 12028. Test calls through
the full refresh address with both possession tags, including an address above 4 GB.
The mode-entry thunk captures the pre-snap situation and completion counter in
the shared block at offset 12400. It publishes the applied command only after
opening the custom picker, or returning to native preplay for Default Practice.
Keep that order: the worker must retain a first result that
finishes before it observes the acknowledgement. Attach/recovery must also use
the safe pre-snap entry, rather than waiting for an end-of-play reset.
`NativeFirstDownLine` uses the practice FieldLineProcessor visibility override
at +0x61. Resolve it through `[image+0xf8b3fd0]+0xea28`, check the practice vtable
at 0xb47b048 and first-down color enum 26 or fourth-down enum 35 at +0x20.
Invalid color 44 can appear while the slot is rebuilt. Keep processor identity
separate from the color check so cleanup still recognizes an owned processor.
Practice deliberately skips
the normal first-down display check in 0x35c24b0; +0x61 enables the native line.
The game clears the override during play transitions, so maintain it while a
custom drive is active. Restore only the currently owned processor when leaving
the mode; never write a saved pointer after the processor changes. Goal-to-go
must retain the painted goal line without an extra yellow line. Test re-entry,
mode changes, both possession directions, first downs, losses and re-spotting.
Kicking sequences are still unsupported.

Call Sheet compatibility excludes only the five-byte calls at `0x3601e2f` and
`0x7b82504` in the current layout. The surrounding code and owned hook sites remain
checked. Re-establish those exclusions from the new code after an update.

CPU selection uses the existing post-user-choice flow on both sides. The
experimental early-offense and personnel-widget logic was removed in 0.8.18
after the native widget still failed to render in practice. Do not restore its
controller-binding reads, UI notifications or extra helper block as part of a
relocation update. The confirmed Default Practice readiness fix remains.


Offline Dynasty Settings 0.2.9 redirects the native phase setter whose surrounding
region practice also verifies. DynastyControllerCompatibility.cs recognizes only
that exact version's four generated bridge bodies, commit vtable pointer and
eligibility detour. It normalizes only the 15-byte setter entry in a local copy
before the original region hash is checked; the native function tail remains
covered. Unknown entries, changed bodies or a changed tail still refuse activation.
Refresh its generated contract from Offline Dynasty Settings ControllerSelectCode.cs
when that bridge changes. CompatibilityChecks covers both install orders, ASLR,
every bridge body and an altered native tail. No game code is skipped blindly.

The helper EXE is separately shipped and verified against a SHA-256 compiled into the plugin.
No executable resource is extracted. Install by merging the runtime folder, never
replacing/deleting it: it also contains settings, logs and diagnostic history.
`Tools/Install-Package.ps1` copies only the release program files; README stays outside Plugins.

## Extensions pregame coexistence

The private compatibility path pins Extensions 0.3.0 anygame.dll SHA-256 170633be325803b94b0389c39d9ace4ce20c676993b46e533fa14d6fafe690a0 and entry RVA 0xe620 within that module (not the game image). Only the CALL at game RVA 0x360128b is normalized in a local comparison copy, after its mov-rax/jmp-rax relay, destination owner and 96 live entry bytes match. The complete surrounding 1,561-byte region still uses its original hash. Unknown wrappers fail closed. No foreign wrapper or original call chain is replaced.


## Seasonal practice clock contracts (private 0.8.37)

Preserve the separate source-date projection at 7f17d76 (159 bytes) and the
complete main-menu GameSetupAdapter method at 7aaf380 (1,192 bytes). The Dynasty
hour is published before its date fields; do not use a stale GameInfoSettings
date from setup. Main-menu practice bypasses the Dynasty launch-copy path and
publishes at 7aaf78b / CALL return 7aaf7a3. Re-establish both frames and their
owned boundaries after updates; never infer that one launch route covers both.
SeasonInfo discovery is name/type/enum based, bounded and cached by ownership
proof. Revalidate native phase meanings and CurrentSeasonYear / conference-week
semantics after schema changes. Preserve the two fixed reader-leased snapshot
slots and ordinary-practice scope for main-menu fallback. Do not introduce PC
calendar dependence, modify native calendar records or weaken unknown-hook checks.
