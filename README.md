# Battle Hardened Updater

[Download for Windows](https://github.com/AFisoW/Battle-Hardened-Updater/releases/latest) · GobbyLab · Easy Red 2

This standalone tool updates **only Battle Hardened**. It checks [the official upstream repository](https://github.com/sudravirodhin/easy-red-2-ai/releases/latest) for the latest stable vX.Y.Z release, selects only EasyRed2HumanAI-vX.Y.Z-Plugin-Only.zip and extracts only BepInEx/plugins/EasyRed2HumanAI.dll. The BepInEx bundle is never used.

Local data lives under `%LOCALAPPDATA%\GobbyLab\Battle Hardened Updater`. Backups are stored under `Backups\<target ID>\previous.bak`.

## Release 1.0.0

This release preserves the existing field-tested executable, SHA-256 `7b78d2153557da06f616620e8bcfa7ae4658bbc6be8b0c03b9a6daf628f85e80`. The original source tree was unavailable. The reconstructed source builds and passed the same 33 core checks as the distributed executable, including the 1.3.15 to 1.3.16 upgrade. Recompilation does **not** reproduce identical bytes. The tests do not establish full equivalence. See the tagged source to build your own copy.

## Trust and verification

**Unsigned Windows executable.** SHA-256 detects changes relative to the expected hash. It cannot prove who built the executable. Anyone able to replace both the file and its published checksum can make a modified file pass. This applies to plugin downloads and GitHub metadata too. A second checksum hosted by the same account is not an independent trust anchor. Compare with a hash obtained separately from a trusted source, inspect the tagged source or build it yourself.

Download the application ZIP and SHA256SUMS.txt from the same release. Compare the entire ZIP hash before extracting and the EXE hash afterwards. In PowerShell, run `Get-FileHash -Algorithm SHA256 -LiteralPath 'path-to-file'` for each file. The updater does not update itself. Get newer builds from this repository's Releases page.

## How updates work

1. Close Easy Red 2. Run the updater outside the game directory on Windows 10/11 x64 with .NET Framework 4.8 and internet access. Check the detected folder, or use **Browse**. The saved folder takes priority over Steam detection. Hold Shift on startup to skip the saved path.
2. Check versions and click **Install update** only for an available upgrade. Keep the game and other installers closed until completion. No background service, token, automatic installation or downgrade.
3. The updater checks the existing game, BepInEx core and plugin folder, DLL identity and version. Missing or duplicate targets and linked plugin folders block the operation. Only the matching installed DLL is replaced. No configuration edits or first installs.
4. Release metadata must identify one stable release and one matching uploaded ZIP. HTTPS requests have timeouts and bounded size. API redirects are rejected. Asset redirects must stay on github.com, release-assets.githubusercontent.com or objects.githubusercontent.com with the default HTTPS port and no credentials. Size and full GitHub SHA-256 are checked before reading the ZIP.
5. The updater rejects unexpected DLLs, duplicate entries and unsafe paths. It checks the selected entry's headers, length and CRC, backs up the old DLL, stages the new one beside it, verifies identity and version, rechecks the target and game process, then replaces and verifies the installed file. A failed replacement triggers a recovery check and rollback when needed.

## Support and recovery

**Open log** shows the local log. Remove usernames and paths before sharing it. A later update replaces the single verified backup for that DLL. If recovery fails or power is lost, keep the game closed, check the exact paths in the log and restore the matching previous.bak to the original DLL location. GitHub rate limits can temporarily prevent checks.

## Development

Use .NET SDK 8.0.408 or compatible with .NET Framework 4.8 reference assemblies (restored via NuGet when needed). From the repository root run

```powershell
dotnet build -c Release
dotnet run --project tests -- (Get-ChildItem bin/Release/net48/*.exe).FullName
```

Tests load the specified EXE under .NET 8 and use temporary folders. They download pinned release fixtures and check them against the recorded GitHub digests. They never run the downloaded plugins. They simulate a running game and a failure after replacement. They do not exercise native Windows UI, Steam registry lookup or actual game interaction. Before release, also exercise browsing, Shift discovery, second launch, a running game, updating and reopening on Windows.

## License and origin

Copyright 2026 GobbyLab contributors. GPL-3.0-only, see [LICENSE](LICENSE). The GobbyLab updater code and icon were confirmed as original project work by the maintainer. The baseline C# was reconstructed with ILSpy from GobbyLab's own Battle Hardened Updater 1.0.0. No Battle Hardened source, game assets, plugin binaries, decompiler or third-party updater code are bundled. Plugin names identify compatibility only. This independent project is not an official game or Battle Hardened release.

---

*All I wanted was a minimap. With a black circle.*
