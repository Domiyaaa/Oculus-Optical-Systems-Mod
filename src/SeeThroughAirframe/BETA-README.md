# See-Through Airframe 6.7.0-beta.8 - Public Beta

This is a public beta. It replaces the stable 6.5.0 install; stable and beta
cannot be installed side by side.

## Before installing

Back up:

1. `BepInEx\config\com.yaeger.seethroughairframe.cfg`
2. `BepInEx\plugins\SeeThroughAirframe\` (the stable plugin folder)
3. `BepInEx\plugins\SeeThroughAirframe\Crosshairs\` (presets)
4. `BepInEx\plugins\SeeThroughAirframe\startupSFX\` (custom audio)

## Config

Beta.8 can use an existing beta.1 through beta.7 config. The removed
`Hide Base HUD Marker Sprites` key is ignored. Applying the performance profile
sets the target-mask collect rate to 15 Hz; mask rendering itself follows the
FLIR feed. Existing configs using the old Corner Brackets target style migrate
once to the Octagon/Ring/Caret CustomTexture marker.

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
5. Confirm the BepInEx log shows `See-Through Airframe 6.7.0-beta.8 loaded`.

DX11 and Vulkan packages are separate. Use the package matching the graphics
API you launch with.

## Beta.8 fixes

- Fixes the large white supernova after an aircraft shatters on impact.
  `airFire1Smoke`, `airFire1Flames`, `fire_ammo`, `fire_med`, `fire_ufo`,
  `smoulder`, and similar shattered-piece fire effects are excluded from the
  HMD mask and stay visible as normal scene fire.
- Adds a projected screen-size limit for engine heat blur. Heat blur that
  would cover a large part of the feed is skipped by the mask and left as
  normal heat distortion. `Effect Mask Max Heat Blur Size` defaults to 0.75.
- The projected size metric now includes the feed FOV, so close-range heat
  blur and fire quads are measured correctly.
- Effect mask names are deduplicated in F11/JSON reports and show up to 16
  unique names.

## Beta.7 fixes

- Fixes hollow and square smoke masks. Alpha-blended smoke now uses its alpha
  silhouette instead of multiplying by dark RGB; additive flames use RGB.
- Uses the correct particle main texture, with `mainTexture`/`_MainTex`
  preferred over `_BaseMap`.
- Uses max/soft mask coverage and adaptive mask resolution: half-resolution at
  low zoom, full-resolution above about 5x.
- Excludes damage, missile, rocket, explosion, flare, and chaff smoke from the
  HMD mask by default. Those effects stay visible as normal scene smoke instead
  of becoming giant thermal blobs. `Effect Mask Damage/Missile Smoke` enables
  masking them if wanted.
- Keeps own-aircraft damage smoke/fire hidden while FLIR is active.
- Adds texture, shape mode, excluded-source, hidden-mesh, and mask-resolution
  diagnostics to F11 and JSON reports.
- Makes target markers grow with world size and zoom instead of stopping at the
  0.14 screen-size clamp.
- Adds requested/effective zoom and feed-FOV diagnostics, and clamps requested
  zoom to the achievable feed FOV so the HUD cannot claim magnification the
  camera cannot render.
- Keeps hot/cold polarity: wingtip vortices and cool smoke are cold; afterburner,
  heat haze, flames, and fireballs are hot.
- Effects fade from 9 km and are hidden beyond 10 km.

Base HUD markers and mod markers may duplicate in beta.8. This is intentional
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
