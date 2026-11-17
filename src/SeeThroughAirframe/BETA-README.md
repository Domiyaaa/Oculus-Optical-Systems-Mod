# See-Through Airframe 6.7.0-beta.3 - Public Beta

This is a public beta. It replaces the stable 6.5.0 install; stable and beta
cannot be installed side by side.

## Before installing

Back up:

1. `BepInEx\config\com.yaeger.seethroughairframe.cfg`
2. `BepInEx\plugins\SeeThroughAirframe\` (the stable plugin folder)
3. `BepInEx\plugins\SeeThroughAirframe\Crosshairs\` (presets)
4. `BepInEx\plugins\SeeThroughAirframe\startupSFX\` (custom audio)

## Config

Beta.3 can use an existing beta.1 or beta.2 config. The removed
`Hide Base HUD Marker Sprites` key is ignored. Applying the performance profile
now sets the target-mask collect rate to 15 Hz; mask rendering itself follows
the FLIR feed.

For a completely clean test, move or delete the config file before launch:

```text
BepInEx\config\com.yaeger.seethroughairframe.cfg
```

Crosshair presets and startupSFX audio are not deleted.

## Install

1. Close Nuclear Option.
2. Remove or rename the existing `BepInEx\plugins\SeeThroughAirframe` folder.
3. Extract the beta package into the game folder.
4. Launch the game.
5. Confirm the BepInEx log shows `See-Through Airframe 6.7.0-beta.3 loaded`.

DX11 and Vulkan packages are separate. Use the package matching the graphics
API you launch with.

## Beta.3 fixes

- Re-renders the target mask at the feed rate using the camera matrices of the
  frame being displayed, so FLIR silhouettes and contours follow movement.
- Publishes crosshairs immediately before the feed camera renders.
- Holds silhouette LOS briefly, skips own-aircraft hits, and samples ground
  targets above their pivots to prevent movement-induced dropouts.
- Adds mask render/collect age and crosshair counts to F11 and JSON reports.

Base HUD markers and mod markers may duplicate in beta.3. This is intentional
until a target-selector-safe dedup path is implemented.

## Startup SFX

Place OGG, WAV, or MP3 files in:

```text
BepInEx\plugins\SeeThroughAirframe\startupSFX\
```

Enable it in F10 > Startup. Only relative filenames are accepted. The F11
Debug Center contains the Reload Startup SFX button.

## Reporting bugs

Include:

- aircraft, map, and graphics API
- vision mode and whether AR Canopy/Reference HUD was active
- exact reproduction steps
- `BepInEx\LogOutput.log`
- F11 tester/JSON report

## Rollback to stable 6.5.0

1. Close the game.
2. Remove the beta plugin folder.
3. Restore the stable 6.5.0 package.
4. Restore the backed-up stable config.
5. Keep Crosshairs and startupSFX folders.
6. Launch and confirm `See-Through Airframe 6.5.0 loaded`.
