# Private Football Mod Manager migration

Author: Ace. SDK: FootballAssetEditor-PluginSdk 0.1.726, matching the installed
Football Mod Manager 0.1.726. The installer is outside this change.

| Module | Private FMM host version | Preserved payload |
| --- | --- | --- |
| Beyond the Field | 1.0.46 | Working 1.0.46 native and generator files |
| Gameday Atmosphere | 2.1.41 | Working 2.1.41 native DLL and diagnostic tool |
| Extra Settings | 0.2.22 | Matching persistence helper |
| Expanded Practice | **0.8.45** | Exact source-built Dec 9 cleanup helper |

Expanded Practice is based on the private 0.8.45 cleanup, **not** the installed
0.8.44. Its unfinished standalone 7-on-7 and expanded Pass Skeleton experiments
remain retired. Existing native Pass Skeleton, Rushing Attack, practice-time
policy and preseason Practice support are retained in the unchanged helper.

## What changed

The four managed host DLLs are compiled from source for .NET 10 against the
supplied SDK. Each has its own manager-only plugin.json, public SDK entry point
and independent launch state. No Frosty SDK replacement assemblies are shipped.
The retained native DLLs and external helpers are verified payload inputs, not
newly rebuilt native binaries or a retargeting for the next title update.

Registration prepares and verifies program cache files asynchronously. It does
not start a watcher or attach to an already running game. A matching FMM
BeforeLaunch/Started sequence selects the reported game PID, exact executable
path and process start identity. Existing module readiness, offline eligibility,
fingerprint, ownership and helper integrity checks then apply. A Started event
is not proof that a native feature activated. Duplicate callbacks and stale
Exited notifications cannot activate twice or cancel a different launch.

The host settings reader preserves the primitive dictionary/list shapes used
by the former System.Web JSON reader. Existing AppData paths stay unchanged:
%LOCALAPPDATA%\Ace\DynastyCOT. Existing BTF JSON and GDA INI bytes are preserved,
including malformed settings that should be diagnosed rather than reset.
The FMM path does not automatically import legacy plugin-folder data. Native
runtime files remain outside the manager's Plugins scan. Cache replacement uses
verified temporary files and backup copies, with replacement refused while a
CollegeFB27 process is present. No user-history pruning is introduced.

## Build and verification

Tools/build_fmm_plugins.py emits four manager folders, integrity.json, per-module
source/transformation hashes and build logs under Build/FmmMigration. It pins
the Expanded Practice 0.8.45 DLL and every recorded source hash before accepting
that helper. SDK installation is explicitly disabled in every generated project.
The portable .NET SDK and SDK/runtime reference files stay in ignored Build
directories. They are not delivered with the plugins.

Tools/test_fmm_plugins.py runs isolated launch-controller and package checks.
The test loads the actual local SDK interface assembly, exercises each built
plugin's metadata and cache functions with a workspace-only UserStore, and never
invokes a production native loader, game helper or valid real-game callback.
Checks cover event ordering/concurrency, bad PID/path/start times, exit during
preparation, stale exits, failed preparation, uncertain activation, JSON shapes,
all payload hashes, original BTF integrity and external helper lease checks,
long cache paths, locks, damaged cache repair, settings preservation and disabled
legacy import. Reports state automated results separately from live acceptance.

## Private test checklist

1. Keep the game closed. In FMM's plugin location, use the four prepared module
   folders and their plugin.json files. DLLs alone are insufficient for FMM
   discovery. Select modules independently by including their folders. Keep the
   MMC copies out of the launch path; do not enable the same plugin in both
   managers for one game. No live installation is performed by the builder.
2. Restart FMM and confirm each chosen module appears without a load error.
   Allow initial cache preparation before launching. If the log asks to close
   the game for preparation, close it and restart FMM once. Its informational
   BeforeLaunch callback cannot block the manager from starting the game.
3. Launch an offline Dynasty through FMM. Check the FMM package log under each
   module's Package/Logs folder, then its existing launcher/native status logs.
   Verify BTF Notes, rating styles, currency and Social Media; GDA attendance and
   audio; Extra Settings clock, injury and formation-sub options; Expanded
   Practice modes, preseason access and selected-versus-loaded practice time.
4. Exercise practice rep, Restart, Exit and return to the same Dynasty stage.
   Relaunch the game once to check lifecycle cleanup and that settings/history
   persist. Test modules separately before testing all four together.
5. Treat a new title update as a separate compatibility pass. FMM migration
   does not certify new native game addresses. Visual crowd acceptance, audible
   reactions and installed-menu responsiveness remain pending live confirmation.

No live plugin installation, injection, game restart, save/history change,
installer modification or publication is performed by this migration work.
