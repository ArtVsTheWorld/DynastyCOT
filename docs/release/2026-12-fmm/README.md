# December 2026 FB MM game DLLs

These releases move the four independently selectable COT plugins to Football Mod Manager's **Game DLLs** library and restore their native bindings for the game executable verified December 11, 2026. The installer is unchanged. Existing MMC releases remain available in their respective repositories.

| Module | Version | Public release tag |
| --- | --- | --- |
| Beyond the Field | 1.0.48 | `fbmm-v1.0.48` |
| Gameday Atmosphere | 2.1.43 | `fbmm-v2.1.43` |
| Extra Settings | 0.2.25 | `fbmm-v0.2.25` |
| Expanded Practice | 0.8.46 | `fbmm-v0.8.46` |

Release notes and installation instructions are maintained in each module's `Packaging/Standalone` directory. Each release offers its native DLL directly and a flat FBMM ZIP containing that same DLL, README, feature list and any required redistribution notices. The previous illustrated guides are not repackaged with outdated MMC installation steps.

The FB MM tags and `-FBMM.zip` filenames deliberately differ from the legacy installer's `v<version>` / `<module>-<version>.zip` protocol. They do not update or supply a new COT installer.

## Source and build provenance

The maintained source remains in DynastyCOT. Native workers are built by `Tools/build_game_dlls.py`, using the reviewed module payloads and the supplied FB MM 0.1.726 SDK. SDKs, native game captures, saves, generated runtime content, logs and binary build outputs are not committed. Native game DLLs contain a verified external worker; they do not initialize a CLR inside the game.

Immutable program caches are separated by module version and the complete payload SHA-256. Settings, accounts, published posts, Notes and crowd history stay in the existing shared user-data folders. Previous program generations are preserved. An altered file in the selected generation still fails integrity validation while the game is running.

The exact accepted DLLs are promoted without recompiling them for publication. Each public verification file records its DLL, embedded worker and payload hashes, the source commit and isolated checks separately from in-game acceptance. For the three earlier accepted builds, the only changed worker-build input is the map of other modules' release versions; the original build script is reconstructed and hash-checked using `Compatibility/FmmReleaseSourceVariants.json`. The current entry for the affected module is unchanged. Extra Settings 0.2.25 uses the current source directly.

Expanded Practice retains the approved 0.8.45 feature/helper baseline under its 0.8.46 native game-DLL wrapper. Cancelled standalone 7-on-7 and expanded Pass Skeleton experiments remain excluded. The native mini-game choices, seasonal lighting and preseason Practice remain included.

## Verification scope

Checks cover exact native code and vtable contracts, DLL/worker integrity, FB MM SDK acceptance, isolated hook execution and unchanged user-data fixtures. Follow-up checks explicitly cover the playing-time getters, clock layout selection and replay callback that were omitted from the first update run. The settings-save launcher is exercised with a harmless child process, including hidden/idle launch and disabled handle inheritance; the old implementation reproduces Windows error 87 in that fixture.

Automated checks do not establish every camera effect, audible reaction or UI-mod combination. Per-release verification states the observed in-game acceptance and remaining limits. Normal crowd thresholds and supported offline contexts are preserved.
