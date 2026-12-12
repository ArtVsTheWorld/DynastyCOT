# Private native game DLLs for FMM

Author: Ace. Four independent native AMD64/PE32+ DLLs, for **FMM's Game DLLs**
library and its Game DLL Loader 1.2.0. These replace the private manager-host
candidates for this test. They are not .NET manager assemblies and do not need
plugin.json. Nothing is installed automatically.

| DLL | Version |
| --- | --- |
| BeyondTheField.dll | 1.0.46 |
| GamedayAtmosphere.dll | 2.1.41 |
| ExtraSettings.dll | 0.2.22 |
| ExpandedPractice.dll | **0.8.45** |

Expanded Practice uses the exact approved 0.8.45 cleanup helper, SHA-256
baa91a296046757ed592ff879fc7988efd31b6121a63c2a4c9fc652972756552.
The unfinished standalone 7-on-7 and expanded Pass Skeleton work remains
retired. The working native drill choices, seasonal practice-time behavior and
preseason Practice feature are retained.

## Architecture and scope

Each source-built native DLL has an ordinary Windows DLL entry point and an
embedded, SHA-256-pinned per-module .NET Framework worker. FMM loads the native
DLL into CollegeFB27.exe. A worker thread outside DllMain then prepares a
content-addressed worker under the module's existing COT Local AppData tree
and starts it hidden with that exact game's PID, executable path and creation
time. The worker validates the identity again before starting module code.
It never discovers or selects another game process. Per-game guards suppress
duplicate copies. A DLL loaded into an ordinary non-game process performs no
cache extraction, helper launch or native activation.

The verified BTF/GDA native feature DLLs and existing external helpers are kept
byte-identical. **Game DLL packaging does not mean every C# component has been
rewritten in C++ or moved inside the game.** Existing out-of-process helpers
remain in use; the manager-host dependency is removed. No CLR is initialized
inside the game, and the game DLLs have no FootballEditor/Frosty SDK dependency.

The native loader checks embedded and on-disk worker hashes and holds a read
lease during process creation. It refuses an existing corrupt worker rather
than overwriting it. Payload preparation verifies the entire resource archive
before writes, creates missing cache files for first use, preserves existing
BTF JSON/GDA INI bytes, and refuses replacement of existing mismatched program
files while the game is active. All settings/accounts/posts/Notes/history
continue using %LOCALAPPDATA%\Ace\DynastyCOT. No legacy data import or history
clearing is added. Native scope, fingerprints, ownership and helper SHA gates
remain enabled. Native binaries stay outside the managers' plugin scans.

If an existing cache file is damaged, the log names the failed component.
Stop and repair the matching program cache with the game closed; retain
settings, accounts and history. This build does not silently repair an
in-use cache or bypass antivirus. An unusually long Local AppData executable
path is refused before starting a .NET Framework worker.

## Verification and provenance

Tools/build_game_dlls.py verifies the previously tested source/payload baseline,
pins Expanded Practice to 0.8.45 and its recorded source hashes, compiles the
managed workers from source and embeds them in four source-built native DLLs.
Build outputs, SDK files, hashes and logs are separate from the four-DLL Plugins
folder. No SDK/runtime reference assemblies or manager manifests are delivered.

Tools/test_game_dlls.py checks native PE headers (AMD64, DLL, no CLR directory),
calls the installed FMM 0.1.726 SDK's GameDllPackageLibrary.NotForTheGame test,
and loads the DLLs only inside an ordinary isolated test executable to verify
wrong-process refusal. Further isolated tests cover host SHA verification,
leases, corrupt/locked cache files, first-launch extraction, original BTF
integrity and helper lease checks, long data paths, traversal rejection,
settings/history preservation and argument refusal. No default test creates a
CollegeFB27-named process, opens the real game, calls a production native
loader or starts a module action. verification.json records the current result.

## Private acceptance checklist

1. With the game closed, disable/remove the previous COT manager-host candidates
   from the FMM launch configuration. Avoid enabling the MMC and game-DLL copy
   of a module together. Keep your AppData folders and settings intact.
2. Import the four DLLs individually through **FMM Game DLLs**, then enable the
   modules you want. Use the existing Game DLL Loader plugin; do not put these
   in its managed Plugins folder or manually copy them into the game directory.
3. Launch an offline Dynasty through FMM. Confirm its Game DLL Loader's
   Diagnostics/last-load.json reports each selected native DLL. Loaded here is
   bootstrap status, not proof of feature activation. Check module Logs/
   game-dll-bootstrap.log, Package/Logs/game-dll-host.log and existing native/
   helper status logs for the subsequent stages.
4. Check BTF Notes, ratings, currency and Social Media; GDA attendance and audio;
   Extra Settings clock, practice-injury and formation-sub options; Expanded
   Practice Normal/Drive/native drill modes, preseason access and selected versus
   actual practice lighting time. Test a rep, Restart, Exit and return to the
   same Dynasty stage. Relaunch once to confirm settings persist.
5. Repeat the native compatibility capture after the title update. These DLLs
   retain the verified prior native contracts; this packaging pass does not
   certify the new update. Actual FMM launch/feature activation, visual crowd
   acceptance, audible reactions and installed-menu responsiveness remain
   pending until explicitly observed.

No live installation, game injection/restart, save/history mutation, installer
change or publication is performed by the build/test workflow.
