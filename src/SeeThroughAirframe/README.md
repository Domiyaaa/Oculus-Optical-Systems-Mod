# OculusOpticalSystem.01 - HMD FLIR Overlay

**Version:** OculusOpticalSystem.01  
**Authors:** Komi, Fujin  
**Game:** Nuclear Option 0.35  
**Loader:** BepInEx 5.4.x (x64)  
**Tested with:** Unity 6000.3.28f1 / URP 17.3.0

Helmet-projected FLIR/electro-optical overlay for Nuclear Option with Off, FLIR, CCTV, and Light Amp modes, a native-position HMD feed, target markers, contours, IR glow, auto exposure, an in-game settings UI, a crosshair editor, and diagnostic tools.

## Installation

1. Install **BepInEx 5.4.x (x64)** into Nuclear Option if it is not already installed.
2. Close Nuclear Option.
3. Choose **one** package:
   - `OculusOpticalSystem.01.zip` for DirectX 11
   - `OculusOpticalSystem.01-Vulkan.zip` for Vulkan
4. Extract the archive's `BepInEx` folder into the Nuclear Option game folder. The installed layout is:

```text
Nuclear Option/
  BepInEx/
    plugins/
      HMDFLIROverlay/
        HMDFLIROverlay.dll
        hmdfliroverlay.bundle
        BARLOW-LICENSE.txt
        BRASS-MONO-LICENSE.txt
        FONT-LICENSE.txt
```

5. Install only one graphics-API package at a time. Remove older or conflicting `HMDFLIROverlay` copies before installing.
6. Launch Nuclear Option, enter cockpit view, and press **F9** to cycle Off / FLIR / CCTV / Light Amp.

For Vulkan, launch Nuclear Option with `-force-vulkan`; for DirectX 11, use `-force-d3d11`.

## Controls

| Key | Action |
| --- | --- |
| **F9** | Cycle Off / FLIR / CCTV / Light Amp |
| **F10** | Open/close the settings window |
| **F1** | BepInEx Configuration Manager menu: Open Testers Menu, Open Settings, Cycle Vision Mode, Open Crosshair Editor |
| **F8** | Open/close the crosshair and contour editor |
| **F11** | Open/close the tester console (singleplayer only) |
| **F7** | Reload the configured PNG marker |
| **F6** | Reset managed colors to default green |
| **= / - / Home** | Zoom in / zoom out / reset zoom |

CCTV and Light Amp direct mode keys are unbound by default and can be assigned in **F10 > Controls**.

## Disclaimer and Known Limitations

- **Compatibility:** Built for Nuclear Option 0.35 with Unity 6000.3.28f1 / URP 17.3.0 and BepInEx 5.4.x (x64). Other game, Unity, BepInEx, or graphics-API versions are unsupported. Use the package matching the game's active graphics API.
- **Performance:** The mod renders an additional feed camera. CCTV and Light Amp also use HDR and shadows, which can reduce FPS in heavy missions, at high feed resolutions/update rates, or with many targets and effects. Use the performance profile, lower feed resolution/rate, or disable optional effects if needed. The Vulkan build uses a performance-first profile with adaptive 30/15 Hz feed throttling.
- **HUD behavior:** The game's Physical3D HUD stays at its native positions. The mod does not move, mask, cut out, or crop it, so HUD elements may overlap the HMD feed window.
- **Configuration UI:** **F1** opens the BepInEx Configuration Manager menu with Open Testers Menu (singleplayer only), Open Settings, Cycle Vision Mode, and Open Crosshair Editor. **F10** remains the full settings UI. The F11 Master Tester Console is singleplayer only and closes automatically on leaving singleplayer. Resetting all settings intentionally preserves keybinds, window layout, and crosshair preset files.
- **Feed clouds:** Volumetric clouds are intentionally not rendered on the vision feed to avoid a second cloud pass and preserve feed frame rate.
- **Ground cooling:** FLIR **Cloud Ground Cooling** is optional and off by default. It is FLIR-only and depends on the game main-light cloud-shadow cookie; it may do nothing when no cloud-shadow data is available. Snow terrain cooling and terrain-altitude cooling are not included.
- **Mode scope:** IR heat, thermal silhouettes, fireball shaping, and thermal masks are FLIR-only. CCTV and Light Amp are full-color camera modes and disable those thermal layers. Color presets do not tint CCTV/LightAmp feeds, but still affect the HUD, markers, and other symbology.
- **Light Amp:** Uses the original 4.3.4 tone controls with automatic runtime gain/gamma/brightness tuning (default 1-second interval). Tuning resets on mode/session changes and is separate from FLIR auto exposure. White balance, neutral sky, and neutral fog controls are not included.
- **FLIR auto exposure:** Uses a single global target and asynchronous GPU feed readback. Extreme mixed lighting may require manual exposure/gain/compensation or deadband tuning. On systems without supported readback, feed metering is unavailable and exposure falls back or holds.
- **Thermal and contour masks:** Silhouettes, contours, fire, and explosion layers are heuristic visual approximations, not authoritative hit/damage indicators. They rely on LOD0 hulls, material/mesh filters, always-enforced line-of-sight checks, and update budgets. Modded/custom units, transparent or interior parts, unknown effects, offscreen/occluded targets, or very large target sets may be omitted or imperfect. Caps include 64 target markers, 32 thermal sources, and limited mask resolution/update rates. Building hulls use their coarsest closed LOD. Flare overlays are not drawn.
- **Target reticles:** Target markers/reticles are intentionally rendered crisp without glow or blur. Custom PNG marker sharpness depends on the source image.
- **Explosion and sensor effects:** Large-explosion distortion/dead-pixel effects are threshold- and cap-based and may not trigger for every blast. Dead pixels persist until cleared by the user or entering a new aircraft.
- **Cockpit and VR:** Full overlay mode is the only cockpit overlay mode; legacy overlay modes, targeting pod, AR canopy, ODS, and turret gimbal limit UI are not included. VR support depends on NOVR and may require manual offset adjustment for a specific headset. TrackIR/HOTAS support depends on the game's Rewired setup and may vary by device.
- **No warranty:** Provided as-is with no warranty of any kind. Use at your own risk and back up settings and custom crosshair presets. This project is not affiliated with the developers of Nuclear Option or BepInEx.
