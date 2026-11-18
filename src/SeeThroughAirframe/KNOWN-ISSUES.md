# Known Issues - 6.7.0-beta.8

- OGG and WAV are the recommended startup SFX formats. MP3 support depends on
  the Unity audio decoder and may fail on some systems.
- No audio file is bundled. Startup SFX is off by default.
- The beta uses the same plugin GUID/config as stable. Stable and beta cannot
  coexist. Keep a backup if you need rollback.
- Base HUD markers and mod markers may duplicate in beta.8. Alpha-only marker
  hiding was removed because it broke target selection and caused marker
  flicker.
- Silhouette membership and LOS refresh at `Contour Mask Update Rate`; the mask
  itself renders at feed rate. Very low collect rates can still make targets
  enter or leave the silhouette set in visible steps, but the shapes no longer
  freeze in screen space.
- KROP 1.1.2 can log a `NullReferenceException` from its own door/PCR Rewired registration. That is a KROP-side input issue; its particle effects are independent.
- `Hot Effects` renders the thermal effect mask only in the HMD FLIR view.
  Matched smoke, afterburner, heat haze, contrail, air-wake, and KROP effects
  are hidden from the normal cockpit and tacscreen while FLIR is active. Hot
  effects are white in WHOT and black in BHOT; wingtip vortices, air wake,
  contrails, and cool smoke are cold and use the opposite polarity. The effect
  mask uses a soft particle silhouette; it is not a depth-tested smoke volume,
  so very close terrain occlusion may look approximate.
- Damage, missile, rocket, explosion, flare, and chaff smoke is excluded from
  the HMD mask by default and remains visible as normal scene smoke. Enable
  `Effect Mask Damage/Missile Smoke` to include it.
- Shattered-aircraft fire (`airFire1Smoke`, `airFire1Flames`, `fire_ammo`,
  `fire_med`, `fire_ufo`, `smoulder`) is excluded from the mask and stays
  visible as normal scene fire. This prevents the large white supernova that
  appeared after an aircraft broke apart on impact.
- The effect mask adapts between half and full feed resolution around 5x zoom.
  At very high zoom the mask can still show particle-texture edges.
- The zoom HUD uses requested zoom, which is now clamped to the achievable feed
  FOV. If the target-pod camera is active, its own zoom readout takes priority.
- Own-aircraft smoke and fire are intentionally excluded from the HMD mask and
  are hidden from other views while FLIR is active. Own afterburner and heat
  haze remain in the HMD mask.
- The effect mask fades from 9 km and is hidden beyond 10 km. `Effect Fade Out`
  controls the post-emission tail.
- The removed `Hide Base HUD Marker Sprites` config key is ignored.
- F8 always opens in Simple mode on the Crosshair Editor page; this is intended
  beta behavior, not a bug.
- Startup animation/SFX play once per aircraft. `EveryEntry` only replays on an
  explicit FLIR mode entry, never on L camera-view changes or AR Canopy toggles.
