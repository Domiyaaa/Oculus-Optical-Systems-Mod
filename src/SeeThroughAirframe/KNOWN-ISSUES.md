# Known Issues — 6.7.0-beta.1

- OGG and WAV are the recommended startup SFX formats. MP3 support depends on
  the Unity audio decoder and may fail on some systems.
- No audio file is bundled. Startup SFX is off by default.
- The beta uses the same plugin GUID/config as stable. Stable and beta cannot
  coexist; use a fresh config and keep a backup.
- Base HUD marker sprites are hidden with alpha-only suppression so the base
  target selector keeps working. If target selection looks inconsistent,
  report the aircraft, target type, and view.
- Legacy contour/IR renderer cleanup may change tester diagnostics, but active
  contour and silhouette rendering should be unchanged.
- F8 always opens in Simple mode on the Crosshair Editor page; this is intended
  beta behavior, not a bug.
- Startup animation/SFX play once per aircraft. `EveryEntry` only replays on an
  explicit FLIR mode entry, never on L camera-view changes or AR Canopy toggles.
