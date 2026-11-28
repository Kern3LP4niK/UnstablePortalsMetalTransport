# Unstable Portals: Metal Transport

A client-side Valheim mod for BepInEx that lets players transport metal and other normally restricted items through portals by paying a configurable toll. The default is **1 Surtling Core and 5 Greydwarf Eyes per successful trip**, with portal damage and audiovisual instability warning of the risk.

## Behavior

- Ordinary portal travel remains free by default. An optional stable-travel toll can charge otherwise normal trips without triggering instability effects or damage.
- If the inventory contains one or more portal-restricted items, the player must also carry the configured toll. The default is 1 Surtling Core and 5 Greydwarf Eyes.
- The toll can be replaced with any combination of vanilla or mod-added inventory item prefabs and positive whole-number quantities.
- The toll is consumed only after Valheim accepts the teleport.
- The price is per trip, not per stack, item, or unit of metal.
- By default, the source and destination portals each take damage equal to 10% of their maximum health. They can be repaired normally.
- Optional player damage can combine a percentage of maximum HP, a percentage of current HP, and a flat HP amount. All three default to `0`, so updating does not damage players unless configured.
- Optional nonlethal player damage caps the requested combined unstable-travel hit at a 1 HP floor. It is disabled by default.
- An optional source-portal safety setting can reject the trip before payment when that trip's damage would destroy the entry portal. It is disabled by default and deliberately does not inspect or protect the destination portal, which may not be loaded before travel.
- Source protection can also preserve a configurable minimum percentage of source-portal health. A trip that would cross that reserve remains visibly unstable but is rejected before payment.
- When the toll is available, the portal's existing particle animation and light slowly pulse from dark orange to purple and back. By default, the glowing frame runes pulse in the opposite phase, suggesting unstable energy moving between the portal and its frame. No custom model or animation is added.
- By default, the instability pulse and pitch wobble accelerate as source-portal health falls. Critically damaged portals become increasingly dark-orange biased, and a trip that would violate source protection receives a strong orange warning.
- The portal's existing sound also wobbles at a slightly deeper pitch while that instability effect is active. This uses the built-in audio source; no sound file is added.
- Ordinary items flagged by Valheim as non-teleportable count. This includes metals and ores. Items marked by Valheim as absolutely blocked remain blocked.
- Toll items inside a cart or container do not count; they must be in the player's inventory.

## Installation

**Required dependency:** [BepInExPack for Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), version `5.4.2350` or newer. The package manifest explicitly declares `denikson-BepInExPack_Valheim-5.4.2350`. No additional library mod is required.

1. Install the current **BepInExPack for Valheim**.
2. If upgrading from version 1.2.0 or earlier, delete the pre-rename DLL first. Do not leave both DLLs installed.
3. Create `BepInEx\plugins\UnstablePortalsMetalTransport` in the Valheim game folder.
4. Copy `UnstablePortalsMetalTransport.dll` into that folder.
5. Start Valheim through the mod manager or BepInEx-enabled launcher.

For multiplayer, install the mod on every player's client. A dedicated-server-only installation is not sufficient because the player's client owns this portal interaction.

## Configuration

After the game starts once with the mod installed, edit:

`BepInEx/config/com.kernelpanik.unstableportalsmetaltransport.cfg`

**Upgrading from 1.2.2:** Replace the DLL and keep your existing config file. Your toll, portal damage, visual, and audio settings carry over automatically; missing settings are added on startup. Custom tolls default to blank, ordinary travel remains free, player damage defaults to zero, and source protection defaults to disabled. Health-sensitive effects are enabled by default; set `EnableHealthSensitiveEffects = false` to retain the previous pulse behavior.

**Upgrading from 1.2.1 or earlier:** Version 1.2.2 changed the internal plugin identity and config filename. After launching once, copy customized values from your previous config into the new file. Do not delete an existing 1.2.2 config when upgrading to 1.3.0.

The available settings are:

| Section | Setting | Default | Purpose |
|---|---|---:|---|
| Toll | `SurtlingCoreCost` | `1` | Fallback Surtling Core cost used when `CustomItemCosts` is blank. |
| Toll | `GreydwarfEyeCost` | `5` | Fallback Greydwarf Eye cost used when `CustomItemCosts` is blank. |
| Toll | `CustomItemCosts` | blank | Optional complete toll recipe using prefab names and quantities. When populated, it replaces both fallback costs. |
| Toll | `ChargeStableTravel` | `false` | Require a separate toll for normal travel and allow-all-items portals. |
| Toll | `StableTravelItemCosts` | `GreydwarfEye:5` | Complete stable-travel toll recipe using the same prefab-and-quantity syntax. |
| Portal Damage | `DamagePercent` | `10` | Percent of maximum portal health removed from each enabled side. |
| Portal Damage | `DamageSourcePortal` | `true` | Damage the portal the player enters. |
| Portal Damage | `DamageDestinationPortal` | `true` | Damage the linked portal the player arrives at. |
| Portal Damage | `PreventSourcePortalDestruction` | `false` | Enable source-health protection for restricted-item travel. The destination is not checked. |
| Portal Damage | `MinimumSourcePortalHealthPercent` | `0` | Also reject a trip that would leave the source below this percentage. At `0`, protection only prevents destruction. |
| Player Damage | `MaxHealthPercent` | `0` | Damage the player by this percentage of maximum HP after a successful paid trip. |
| Player Damage | `CurrentHealthPercent` | `0` | Damage the player by this percentage of current HP after a successful paid trip. |
| Player Damage | `FlatDamage` | `0` | Add this many points of flat player damage after a successful paid trip. |
| Player Damage | `PreventPlayerDeath` | `false` | Cap the requested unstable-travel hit at current HP minus 1. |
| Visuals | `InverseRunePulse` | `true` | Pulse the glowing frame runes opposite the portal particles and light. Set to `false` to synchronize them. |
| Visuals | `RuneBrightnessMultiplier` | `3` | HDR brightness of the pulsing frame runes. Increase if they appear dim; decrease if bloom is excessive. |
| Visuals | `EnableHealthSensitiveEffects` | `true` | Accelerate and dark-orange-bias the pulse and pitch wobble as source health falls. |
| Audio | `EnableUnstableSound` | `true` | Pitch-wobble the existing portal sound during the toll effect. |
| Audio | `MinimumPitchMultiplier` | `0.82` | Deeper endpoint of the pitch wobble. Values below `1` lower the pitch. |
| Audio | `MaximumPitchMultiplier` | `0.96` | Upper endpoint of the pitch wobble. Values above `1` raise the pitch. |

`CustomItemCosts` uses `PrefabName:Quantity` entries separated by commas or semicolons. For example:

```ini
CustomItemCosts = Coins:20,Ruby:2
```

Names are case-insensitive, duplicate entries are combined, and quantities must be positive whole numbers. The entire recipe must be present in the player's inventory; nothing is consumed when any component is missing. An invalid recipe blocks restricted-item travel instead of allowing it for free. Leave `CustomItemCosts` blank to retain the Core/Eye settings. To make restricted travel item-free, leave it blank and set both fallback costs to `0`.

Use the internal prefab name rather than the localized display name. Vanilla examples include `SurtlingCore`, `GreydwarfEye`, `Coins`, and `Ruby`; mod-added item prefabs can also be used when their defining mod is installed.

When `ChargeStableTravel` is enabled, `StableTravelItemCosts` applies to trips with no restricted cargo and to portals that already allow all items. Stable tolls are still charged only after a successful teleport and never cause the unstable pulse, pitch effect, player damage, or portal damage. A stable toll item should itself be normally teleportable; carrying a restricted toll item through a normal wooden portal makes the trip an unstable trip instead.

Set a damage value to `0` to disable that component. Set either portal-damage toggle to `false` to protect that side. Player-damage components are calculated from the same pre-damage health snapshot and added together, then passed through Valheim's normal damage method. `PreventPlayerDeath` caps the requested hit at the player's current health minus 1; the game and other mods may modify the applied damage. In multiplayer, use the same configuration on every player's client for consistent tolls and damage.

`MinimumSourcePortalHealthPercent` takes effect when `PreventSourcePortalDestruction = true` and source damage is enabled. It is evaluated against the portal's health after the pending trip damage. Leaving the portal at exactly the configured percentage is allowed; falling below it is blocked. If enabled protection cannot verify source health, travel is blocked with an explanation and no toll is consumed. Health-sensitive effects sample only currently unstable portals twice per second and reuse the cached result during frame animation.

For a higher, more strained sound, try `MinimumPitchMultiplier = 1.04` and `MaximumPitchMultiplier = 1.18`. Set both pitch values to the same number for a steady pitch shift instead of a wobble.

## Build from source

Requirements:

- The current PC version of Valheim
- BepInExPack for Valheim installed in the game directory
- .NET SDK capable of targeting .NET Framework 4.6.2

From PowerShell:

```powershell
.\build.ps1
```

If Valheim is not in the default Steam location:

```powershell
.\build.ps1 -ValheimPath "D:\SteamLibrary\steamapps\common\Valheim"
```

The output DLL is written to `bin\Release\net462\UnstablePortalsMetalTransport.dll`.

For development without a Valheim installation, install the .NET 8 SDK and build using pinned NuGet references:

```sh
dotnet build -c Release -p:UseNuGetReferences=true
dotnet run --project tests/MockPortalFlow.csproj -c Release -p:UseNuGetReferences=true
dotnet run --project tests/MockPortalFlow.csproj -c Release -p:UseNuGetReferences=true -- --harmony
```

On Linux/macOS, `bash scripts/check.sh` performs the restore, build, and both test runs. Set `UPMT_DOTNET` to a specific SDK executable if it is not on your PATH. Tests exercise the actual .NET Framework DLL using managed game stand-ins; the Harmony smoke test uses a newer detour runtime compatible with .NET 8. This does not verify Unity behavior or multiplayer networking. See [VALIDATION.md](VALIDATION.md) for the remaining in-game checks.

After a successful Release build and test run, `python3 scripts/package.py` validates metadata and creates the compiled upload ZIP, a matching source ZIP, and SHA-256 checksums in `dist/`. Upload the compiled ZIP to Hexium or Thunderstore.

## Compatibility notes

The mod uses BepInEx and Harmony but does not require Jötunn. It resolves Valheim gameplay types at runtime so moving those types between game assemblies does not by itself break the mod. Other mods that completely replace portal logic may conflict.

The source inherited a Valheim 1.0.14 compatibility target; the revised 1.3.0 build still requires in-game verification against your installed game version. The per-frame animation loop tracks only portals currently using the toll effect, and disabled unstable audio leaves portal pitch available to other mods. Keep a normal world/character backup before testing any new mod.

## Feedback and source

Source code, issue reports, and feedback are available on [GitHub](https://github.com/Kern3LP4niK/UnstablePortalsMetalTransport).

Report bugs or request features through [GitHub Issues](https://github.com/Kern3LP4niK/UnstablePortalsMetalTransport/issues). For a bug report, include the mod version, Valheim and BepInEx versions, steps to reproduce, relevant configuration, and the related messages from `BepInEx/LogOutput.log`.

## Uninstall

Delete `UnstablePortalsMetalTransport.dll` from `BepInEx\plugins`. The mod does not add items or save custom world data.
