# Known Issues - 6.7.0-beta.3

- OGG and WAV are the recommended startup SFX formats. MP3 support depends on
  the Unity audio decoder and may fail on some systems.
- No audio file is bundled. Startup SFX is off by default.
- The beta uses the same plugin GUID/config as stable. Stable and beta cannot
  coexist. Keep a backup if you need rollback.
- Base HUD markers and mod markers may duplicate in beta.3. Alpha-only marker
  hiding was removed because it broke target selection and caused marker
  flicker.
- Silhouette membership and LOS refresh at `Contour Mask Update Rate`; the mask
  itself renders at feed rate. Very low collect rates can still make targets
  enter or leave the silhouette set in visible steps, but the shapes no longer
  freeze in screen space.
- The removed `Hide Base HUD Marker Sprites` config key is ignored.
- F8 always opens in Simple mode on the Crosshair Editor page; this is intended
  beta behavior, not a bug.
- Startup animation/SFX play once per aircraft. `EveryEntry` only replays on an
  explicit FLIR mode entry, never on L camera-view changes or AR Canopy toggles.
