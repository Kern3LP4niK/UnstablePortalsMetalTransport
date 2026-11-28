# 1.3.0 development validation

The working tree now includes the later features from the supplied `UnstablePortalsMetalTransport-1.3.0-source.zip`, followed by the review fixes in the changelog. The supplied archives at the repository root and chat log are unchanged; those original archives do not contain the review fixes. Newly built packages are placed in `dist/`. Version 1.3.0 remains unpublished until uploaded by the maintainer.

## Local checks

On 2026-10-25, .NET SDK 8.0.427 built the revised mod with **0 warnings and 0 errors**. Both the mock regression suite and the Harmony patch-installation smoke tests passed. The SDK and downloaded packages are stored locally in ignored `.tools/` and `.nuget/` directories; `scripts/check.sh` discovers that SDK automatically.

Install the [.NET 8 SDK](https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script), then run:

```sh
bash scripts/check.sh
```

The mod builds for .NET Framework 4.6.2. `UseNuGetReferences=true` obtains BepInEx/Unity development references and Microsoft's framework reference assemblies without requiring a local game install. The default build continues to use the installed game's references.

The .NET 8 test executable loads the built net462 mod DLL. The normal regression run checks tolls, stable/unstable separation, rejected travel, portal damage, player-damage arithmetic, reserve boundaries, visual/audio state, and the review fixes. The separate `--harmony` process installs actual patches on managed game stand-ins and checks payment, source damage, naturally permitted metal travel, stable-toll scoping, and exception cleanup.

The test runner uses HarmonyX 2.16.1 because the original 2.7.0 detour runtime crashed under .NET 8 on this Linux environment. The NuGet mod build still compiles against the older BepInEx development references. Successful smoke tests establish that the patch declarations and control flow work on the stand-ins; they do not establish compatibility with Valheim's Mono runtime or real method signatures.

## Remaining game checks

- Build against your actual BepInEx/game references and record the game and BepInEx versions.
- Verify default free stable travel and paid restricted travel, with sufficient and insufficient tolls.
- Verify custom recipes across stacks, malformed recipes, and mod-added prefab names.
- Verify stable tolls on ordinary portals, allow-all portals, and worlds that already allow metal transport.
- Verify source destruction prevention, the exact reserve boundary, and the message when source health cannot be inspected.
- Verify player damage during teleportation, including game immunity/damage modifiers and the nonlethal option. The code caps the requested hit using a health snapshot; the mocks do not establish how the real game or other mods modify that hit.
- Verify repairing/damaging a portal during its pulse, disabling audio, unloading portals, and destroying an active portal.
- Test host/client and dedicated-server travel, especially destination loading, damage ownership, and multiple players.

If toll removal fails after the game accepts a teleport, inventory restoration is attempted and the error is logged; the already accepted trip is not reversed. Inventory snapshots cannot undo arbitrary external side effects from other mods' inventory callbacks.

Source protection checks current observed source health. It cannot reserve health against another player's simultaneous trip or damage arriving over the network. Destination damage remains outside source protection.

## Upload package review (2026-10-26)

Run `bash scripts/check.sh`, followed by `python3 scripts/package.py`. The package script validates the manifest, source/project/DLL version agreement, the 256×256 PNG header, the explicit BepInEx dependency, and the GitHub repository/issue links. It verifies ZIP integrity and checks every entry against its input bytes. The source ZIP uses an allowlist and excludes downloaded tools, package caches, build outputs, local configuration, and the chat log.

The compiled archive places the manifest, README, changelog, icon, license, and this validation record at the root. Its only DLL is `BepInEx/plugins/UnstablePortalsMetalTransport/UnstablePortalsMetalTransport.dll`. No BepInEx, Harmony, Unity, or test DLLs are bundled.

The manifest explicitly declares `denikson-BepInExPack_Valheim-5.4.2350`; the README states the requirement as well. [Hexium accepts Thunderstore-compatible ZIPs and automatically strips the BepInEx dependency on upload](https://hexium.gg/packaging), so its displayed dependency list may differ from the uploaded manifest. The minimum dependency remains unchanged from the existing package; a newer available pack is not evidence that the minimum must be raised.

Select client installation when publishing: installing only on the dedicated server is insufficient. On Thunderstore, select the `AI Generated` category as requested by the [Valheim community's upload notice](https://old.thunderstore.io/c/valheim/). Category selections are upload metadata, not manifest fields.
